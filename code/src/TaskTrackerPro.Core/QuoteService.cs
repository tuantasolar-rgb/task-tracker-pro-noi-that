using System.Globalization;
using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

/// <summary>Tổng tiền báo giá tính theo VAT từng dòng (R13, spec V2.1 §C-S12):
/// tạm tính → chiết khấu → VAT theo tỉ lệ từng dòng → tổng cộng.
/// LineTotals[i] là thành tiền đã gồm VAT của dòng i (cùng thứ tự đầu vào).</summary>
public sealed record QuoteTotals(long Subtotal, long Discount, long VatTotal, long GrandTotal, List<long> LineTotals);

/// <summary>R13 — 1 gợi ý vật tư khi gõ mô tả hạng mục (Q-B4): tối đa 5 gợi ý,
/// gồm mã kho + tên + đơn vị + tồn khả dụng + đơn giá đề xuất.</summary>
public sealed record MaterialSuggestion(long MaterialId, string Code, string Name, string Unit,
    double AvailableStock, long SuggestedUnitPrice);

/// <summary>SPEC-N4 (việc 129) — Xem trước tạo dự án từ báo giá (để hộp xác nhận
/// liệt kê đúng số từ dữ liệu thật). Pure computation — không ghi gì.</summary>
public sealed record ProjectCreationPreview(int TaskCount, int SlipCount, int NeedCount,
    List<(string MaterialName, string Unit, double Required, double Stock, bool Enough)> Materials);

/// <summary>SPEC-N4 (việc 129) — Kết quả tạo dự án từ báo giá.</summary>
public sealed record ProjectCreationResult(Project Project, int TaskCount, int SlipCount, int NeedCount);

/// <summary>R13 — 1 nhóm hạng mục + các dòng của nhóm, dùng khi lưu nháp S12.</summary>
public sealed record QuoteGroupDraft(QuoteGroup Group, List<QuoteItem> Items);

/// <summary>R13 — toàn bộ dữ liệu form S12 lưu trong 1 lần: báo giá + nhóm/dòng + lịch N đợt.</summary>
public sealed record QuoteDraft(Quote Quote, List<QuoteGroupDraft> Groups,
    List<PaymentInstallmentDraft> Schedule);

/// <summary>
/// R12 — bộ lọc gộp S11 (spec V2.1 §C-S11 / D5): chỉ là bộ lọc, mô hình 5 trạng thái giữ nguyên.
/// Chưa chốt = Nháp + Đã gửi; Đã chốt = Khách duyệt + Từ chối + Hết hạn.
/// (KE-HOACH §2.12 ghi "Đã chốt (Khách duyệt)" — ticket việc 125 chốt thêm Từ chối +
/// Hết hạn vào Đã chốt; làm theo ticket, ghi vào bàn giao.)
/// </summary>
public enum QuoteListFilter { All = 0, ChuaChot = 1, DaChot = 2 }

/// <summary>
/// R13 — S12 Soạn báo giá (spec V2.1 §C-S12, kế hoạch §2.12/§0-K1/§0-K2).
/// VAT theo từng dòng (10%/8%, mặc định 10); chiết khấu cấp báo giá chia theo tỉ trọng
/// dòng rồi tính VAT trên phần sau chiết khấu; lịch N đợt đọc từ S6
/// (<see cref="PaymentScheduleSettings"/>) — KHÔNG hard-code 40/40/20 ở đây.
/// VatPercent/DepositPercent cấp báo giá chỉ còn là dữ liệu migration/backfill:
/// logic S12 KHÔNG đọc chúng nữa (F7 — xem test ComputeTotals_IgnoresQuoteLevelVatAndDeposit_F7).
/// Xuất PDF dùng đường xuất hiện có (R15) — service này chỉ quyết NHÓM NÀO được xuất
/// (ShowInPdf) và ẩn tình trạng kho/chip mã VT khỏi dữ liệu xuất.
/// </summary>
public sealed class QuoteService
{
    /// <summary>Ghi chú dòng VAT 8% (NQ 204/2025/QH15 + NĐ 174/2025/NĐ-CP).</summary>
    public const string Vat8Note =
        "Mức giảm 8% theo NQ 204/2025/QH15 + NĐ 174/2025/NĐ-CP, hết hạn 31/12/2026 — " +
        "từ 01/01/2027 quay lại 10% nếu không có văn bản gia hạn.";

    /// <summary>Ngày cuối mức VAT 8% còn hiệu lực (K1).</summary>
    public static readonly DateOnly Vat8Expiry = new(2026, 12, 31);

    /// <summary>Gợi ý kho: gõ tối thiểu 2 ký tự, tối đa 5 gợi ý.</summary>
    public const int MinSuggestChars = 2;
    public const int MaxSuggestions = 5;

    private readonly AppDb _db;
    private readonly StockService _stock;

    public QuoteService(AppDb db)
    {
        _db = db;
        _stock = new StockService(db);
    }

    /// <summary>Cảnh báo khi ngày hiện tại đã qua hạn VAT 8% mà dòng vẫn chọn 8%
    /// (không chặn lưu — chỉ cảnh báo, theo spec §C-S12). Null khi còn hạn.</summary>
    public static string? Vat8ExpiryWarning(DateOnly today) =>
        today > Vat8Expiry ? "Mức 8% đã hết hạn — kiểm tra lại trước khi gửi." : null;

    /// <summary>
    /// Tổng tiền theo VAT từng dòng. Chiết khấu cấp báo giá (số tiền thắng % khi cả 2 có —
    /// cùng quy ước với AppDb.ComputeQuoteGrandTotal V2) chia theo tỉ trọng từng dòng
    /// bằng phân bổ phần dư lớn nhất (largest-remainder), kẹp mỗi dòng trong
    /// [0, Amount] — tổng chiết khấu phân bổ đúng số yêu cầu và không dòng nào âm
    /// sau chiết khấu (STD-C2, việc 127). VAT tính trên phần sau chiết khấu của từng dòng.
    /// </summary>
    public static QuoteTotals ComputeTotals(Quote quote, IEnumerable<QuoteItem> items)
    {
        var list = items.ToList();
        foreach (var item in list)
        {
            if (item.VatRate is not (8 or 10))
                throw new RuleException("VAT theo dòng chỉ nhận 8% hoặc 10%.");
            if (item.Quantity <= 0)
                throw new RuleException("Số lượng hạng mục phải lớn hơn 0.");
            if (item.UnitPrice < 0)
                throw new RuleException("Đơn giá hạng mục không được âm.");
        }

        var subtotal = list.Sum(i => i.Amount);
        var discount = quote.DiscountAmount ?? (quote.DiscountPercent.HasValue
            ? (long)Math.Round(subtotal * quote.DiscountPercent.Value / 100.0) : 0);
        discount = Math.Clamp(discount, 0, subtotal);

        var lineDiscounts = AllocateDiscount(discount, list);
        var lineTotals = new List<long>(list.Count);
        for (var i = 0; i < list.Count; i++)
        {
            var afterDiscount = list[i].Amount - lineDiscounts[i];
            lineTotals.Add((long)Math.Round(afterDiscount * (1 + list[i].VatRate / 100.0)));
        }

        var grandTotal = lineTotals.Sum();
        return new QuoteTotals(subtotal, discount, grandTotal - (subtotal - discount), grandTotal, lineTotals);
    }

    /// <summary>Chia chiết khấu theo tỉ trọng từng dòng (largest-remainder, STD-C2):
    /// phần nguyên của tỉ trọng + từng đồng dư cho dòng có phần lẻ lớn nhất,
    /// bỏ qua dòng đã chạm trần Amount. Giữ Σ = discount, 0 ≤ d_i ≤ Amount_i
    /// (discount đã kẹp ≤ subtotal nên luôn đủ chỗ nhận phần dư).</summary>
    private static List<long> AllocateDiscount(long discount, List<QuoteItem> items)
    {
        var result = items.Select(_ => 0L).ToList();
        var subtotal = items.Sum(i => i.Amount);
        if (discount <= 0 || subtotal <= 0) return result;
        var shares = items.Select(i => (decimal)discount * i.Amount / subtotal).ToList();
        long allocated = 0;
        for (var i = 0; i < items.Count; i++)
        {
            result[i] = (long)Math.Floor(shares[i]);
            allocated += result[i];
        }

        var remaining = discount - allocated;
        var order = Enumerable.Range(0, items.Count)
            .OrderByDescending(i => shares[i] - Math.Floor(shares[i]))
            .ThenBy(i => i);
        foreach (var i in order)
        {
            if (remaining <= 0) break;
            if (result[i] >= items[i].Amount) continue;
            result[i]++;
            remaining--;
        }

        return result;
    }

    /// <summary>Gắn gợi ý kho đã chọn vào dòng: MaterialId + đơn giá đề xuất (sửa được sau).</summary>
    public static void ApplySuggestion(QuoteItem item, MaterialSuggestion suggestion)
    {
        item.MaterialId = suggestion.MaterialId;
        item.UnitPrice = suggestion.SuggestedUnitPrice;
    }

    /// <summary>
    /// Gợi ý kho khi gõ mô tả (Q-B4): khớp tên hoặc mã, tối đa 5, xếp theo tên.
    /// Chưa đủ 2 ký tự → không gợi ý. Đơn giá đề xuất = SuggestedPrice khi > 0,
    /// fallback AvgCost khi chưa nhập SuggestedPrice (null/0/âm) — L-09 R13:
    /// không điền giá vốn làm đơn giá bán nữa.
    /// </summary>
    public List<MaterialSuggestion> SuggestMaterials(string? text, int maxSuggestions = MaxSuggestions)
    {
        var query = text?.Trim() ?? "";
        if (query.Length < MinSuggestChars) return new List<MaterialSuggestion>();
        return _stock.ListMaterials()
            .Where(m => m.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || m.Code.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(maxSuggestions)
            .Select(m => new MaterialSuggestion(m.Id, m.Code, m.Name, m.Unit,
                _stock.AvailableStock(m.Id),
                (long)Math.Round(m.SuggestedPrice is > 0 ? m.SuggestedPrice.Value : m.AvgCost)))
            .ToList();
    }

    // ---------- Đọc báo giá ----------

    public Quote? GetQuote(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount,
                TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc,
                UpdatedAtUtc, ProjectId
            FROM Quotes WHERE Id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadQuote(r) : null;
    }

    private static Quote ReadQuote(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Code = r.GetString(1),
        DealId = r.GetInt64(2),
        CustomerName = r.GetString(3),
        CustomerPhone = r.GetString(4),
        CustomerAddress = r.GetString(5),
        ProjectName = r.GetString(6),
        QuoteDate = DateOnly.Parse(r.GetString(7), CultureInfo.InvariantCulture),
        ValidDays = r.GetInt32(8),
        VatPercent = r.GetDouble(9),
        DepositPercent = r.GetDouble(10),
        DiscountPercent = r.IsDBNull(11) ? null : r.GetDouble(11),
        DiscountAmount = r.IsDBNull(12) ? null : r.GetInt64(12),
        TermsText = r.GetString(13),
        Exclusions = r.GetString(14),
        ExtraUnitPriceNote = r.GetString(15),
        Status = (QuoteStatus)r.GetInt32(16),
        CreatedById = r.GetInt64(17),
        CreatedAtUtc = DateTime.Parse(r.GetString(18), CultureInfo.InvariantCulture),
        UpdatedAtUtc = DateTime.Parse(r.GetString(19), CultureInfo.InvariantCulture),
        ProjectId = r.IsDBNull(20) ? null : r.GetInt64(20),
    };

    // ---------- Thương vụ / Pipeline (SPEC-N5, việc 129 vòng nối dây) ----------

    /// <summary>1 thương vụ theo Id (port V2-15 GetDeal) — để Pipeline tra giai đoạn
    /// qua service thay vì view tự đọc bảng Deals.</summary>
    public Deal? GetDeal(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, CustomerName, CustomerPhone, CustomerAddress, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc FROM Deals WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadDeal(r) : null;
    }

    private static Deal ReadDeal(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        CustomerName = r.GetString(1),
        CustomerPhone = r.GetString(2),
        CustomerAddress = r.GetString(3),
        ProjectName = r.GetString(4),
        Stage = (DealStage)r.GetInt32(5),
        StageChangedAtUtc = DateTime.Parse(r.GetString(6), CultureInfo.InvariantCulture),
        CreatedAtUtc = DateTime.Parse(r.GetString(7), CultureInfo.InvariantCulture),
    };

    /// <summary>Toàn bộ thương vụ, mới nhất trước (port tối thiểu V2-15 ListDeals —
    /// không kèm báo giá mới nhất/số ngày ở giai đoạn vì Pipeline chỉ cần map
    /// DealId → Stage; view dựng map từ danh sách này).</summary>
    public List<Deal> ListDeals()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, CustomerName, CustomerPhone, CustomerAddress, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc FROM Deals ORDER BY CreatedAtUtc DESC, Id DESC;";
        using var r = cmd.ExecuteReader();
        var list = new List<Deal>();
        while (r.Read()) list.Add(ReadDeal(r));
        return list;
    }

    /// <summary>Kéo-thả thẻ pipeline đổi giai đoạn thương vụ — port V2-15
    /// MoveDealStage + MoveDealTo. Quyền = quote.create (§B2: Quản lý + Sale lập
    /// báo giá; V2-15 RequireManager chỉ cho Quản lý — cây rebuild không kiểm Role
    /// cứng mà kiểm key, nên Sale có quote.create cũng đổi được, Thợ không có key
    /// nào thì bị chặn). GetDeal null → RuleException; cùng giai đoạn thì return
    /// (không ghi audit, không đổi StageChangedAtUtc); ngược lại UPDATE Deals SET
    /// Stage, StageChangedAtUtc + ghi audit "đổi giai đoạn thương vụ" trong cùng
    /// 1 transaction.</summary>
    public void MoveDealStage(User actor, long dealId, DealStage stage)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.QuoteCreate);
        var deal = GetDeal(dealId) ?? throw new RuleException("Thương vụ không tồn tại.");
        if (deal.Stage == stage) return;
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            using (var upd = _db.Conn.CreateCommand())
            {
                upd.Transaction = tx;
                upd.CommandText = "UPDATE Deals SET Stage = $s, StageChangedAtUtc = $now WHERE Id = $d;";
                upd.Parameters.AddWithValue("$s", (int)stage);
                upd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
                upd.Parameters.AddWithValue("$d", dealId);
                upd.ExecuteNonQuery();
            }

            AuditTx(tx, actor, null, "đổi giai đoạn thương vụ",
                $"{deal.CustomerName} / {deal.ProjectName}: {DealStageNames.NameOf(deal.Stage)} → {DealStageNames.NameOf(stage)}");
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public List<QuoteGroup> ListGroups(long quoteId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, QuoteId, Name, Step, [Order], ShowInPdf FROM QuoteGroups
            WHERE QuoteId = $q ORDER BY [Order], Id;
            """;
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        var list = new List<QuoteGroup>();
        while (r.Read())
        {
            list.Add(new QuoteGroup
            {
                Id = r.GetInt64(0),
                QuoteId = r.GetInt64(1),
                Name = r.GetString(2),
                Step = (TemplateStep)r.GetInt32(3),
                Order = r.GetInt32(4),
                ShowInPdf = r.GetInt32(5) != 0,
            });
        }

        return list;
    }

    public List<QuoteItem> ListItems(long quoteId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], VatRate, MaterialId
            FROM QuoteItems WHERE QuoteId = $q ORDER BY [Order], Id;
            """;
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        var list = new List<QuoteItem>();
        while (r.Read())
        {
            list.Add(new QuoteItem
            {
                Id = r.GetInt64(0),
                QuoteId = r.GetInt64(1),
                GroupId = r.GetInt64(2),
                Description = r.GetString(3),
                Quantity = r.GetDouble(4),
                Unit = r.GetString(5),
                UnitPrice = r.GetInt64(6),
                Type = (QuoteItemType)r.GetInt32(7),
                Order = r.GetInt32(8),
                VatRate = r.GetDouble(9),
                MaterialId = r.IsDBNull(10) ? null : r.GetInt64(10),
            });
        }

        return list;
    }

    // ---------- Ẩn/hiện nhóm khi xuất PDF ----------

    /// <summary>Số nhóm được xuất / tổng số nhóm của báo giá (Q-B3).</summary>
    public (int Visible, int Total) PdfGroupSummary(long quoteId)
    {
        var groups = ListGroups(quoteId);
        return (groups.Count(g => g.ShowInPdf), groups.Count);
    }

    /// <summary>Dòng tóm tắt hộp xuất PDF: "Xuất {N}/{M} nhóm hạng mục."</summary>
    public string PdfGroupSummaryText(long quoteId)
    {
        var (visible, total) = PdfGroupSummary(quoteId);
        return $"Xuất {visible}/{total} nhóm hạng mục.";
    }

    /// <summary>Bật/tắt cờ "Hiện khi xuất PDF" của 1 nhóm (chỉ đổi cờ, không đổi tổng tiền).</summary>
    public void SetGroupVisibleInPdf(User actor, long groupId, bool visible)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.QuoteCreate);
        using var check = _db.Conn.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM QuoteGroups WHERE Id = $id;";
        check.Parameters.AddWithValue("$id", groupId);
        if ((long)check.ExecuteScalar()! == 0) throw new RuleException("Nhóm hạng mục không tồn tại.");
        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE QuoteGroups SET ShowInPdf = $v WHERE Id = $id;";
        upd.Parameters.AddWithValue("$v", visible ? 1 : 0);
        upd.Parameters.AddWithValue("$id", groupId);
        upd.ExecuteNonQuery();
    }

    // ---------- Lịch thanh toán N đợt ----------

    /// <summary>Lịch mặc định đọc từ S6 (key DefaultPaymentSchedule); chưa đặt/hỏng → 40/40/20.</summary>
    public List<PaymentInstallmentDraft> DefaultSchedule() =>
        PaymentScheduleSettings.Parse(_db.GetSetting(PaymentScheduleSettings.SettingsKey, ""));

    /// <summary>Lịch đã lưu của báo giá; chưa lưu đợt nào → lịch mặc định S6.</summary>
    public List<PaymentInstallmentDraft> LoadSchedule(long quoteId)
    {
        var stored = LoadStoredSchedule(quoteId);
        return stored.Count == 0 ? DefaultSchedule() : stored;
    }

    private List<PaymentInstallmentDraft> LoadStoredSchedule(long quoteId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Percent, Milestone FROM PaymentInstallments
            WHERE QuoteId = $q ORDER BY [Order], Id;
            """;
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        var list = new List<PaymentInstallmentDraft>();
        while (r.Read()) list.Add(new PaymentInstallmentDraft(r.GetDouble(0), r.GetString(1)));
        return list;
    }

    /// <summary>
    /// Báo giá gửi được không — chỉ xét lịch ĐÃ LƯU (không fallback lịch mặc định:
    /// chưa lưu lịch = chưa sẵn sàng gửi). View dùng Validate trên lịch đang sửa
    /// để mờ nút "Gửi báo giá" theo thời gian thực; service dùng hàm này khi gửi.
    /// </summary>
    public bool CanSend(long quoteId)
    {
        var stored = LoadStoredSchedule(quoteId);
        return stored.Count > 0 && PaymentScheduleSettings.Validate(stored) is null;
    }

    /// <summary>Chia tổng tiền theo % từng đợt; đợt cuối nhận phần dư để tổng khớp.</summary>
    public static List<long> InstallmentAmounts(long grandTotal, IEnumerable<PaymentInstallmentDraft> schedule)
    {
        var list = schedule.ToList();
        var amounts = new List<long>(list.Count);
        long allocated = 0;
        for (var i = 0; i < list.Count; i++)
        {
            var amount = i == list.Count - 1
                ? grandTotal - allocated
                : (long)Math.Round(grandTotal * list[i].Percent / 100.0);
            allocated += amount;
            amounts.Add(amount);
        }

        return amounts;
    }

    /// <summary>Lưu lịch N đợt cho báo giá (ghi đè lịch cũ): validate tổng 100% +
    /// đợt cuối "Nghiệm thu" trước khi ghi; Amount từng đợt chia từ tổng tiền.
    /// Việc 130, vòng W1: báo giá đã Duyet thì không sửa lịch nữa — lịch đã chốt
    /// và đã chuyển sang HĐ, sửa lịch sau duyệt sẽ lệch HĐ.</summary>
    public void SaveSchedule(User actor, long quoteId, List<PaymentInstallmentDraft> schedule, long grandTotal)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.QuoteCreate);
        var error = PaymentScheduleSettings.Validate(schedule);
        if (error is not null) throw new RuleException(error);
        var quote = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (quote.Status == QuoteStatus.Duyet)
            throw new RuleException("Báo giá đã duyệt — lịch thanh toán đã chốt, không sửa được lịch sau duyệt.");
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            SaveScheduleTx(tx, quoteId, schedule, grandTotal, quote.QuoteDate);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private void SaveScheduleTx(SqliteTransaction tx, long quoteId, List<PaymentInstallmentDraft> schedule,
        long grandTotal, DateOnly quoteDate)
    {
        using (var del = _db.Conn.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM PaymentInstallments WHERE QuoteId = $q;";
            del.Parameters.AddWithValue("$q", quoteId);
            del.ExecuteNonQuery();
        }

        var amounts = InstallmentAmounts(grandTotal, schedule);
        for (var i = 0; i < schedule.Count; i++)
        {
            using var ins = _db.Conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = """
                INSERT INTO PaymentInstallments (ContractId, QuoteId, [Order], Percent, Milestone, Amount, DueDate, Status)
                VALUES (NULL, $q, $o, $p, $m, $a, $d, 0);
                """;
            ins.Parameters.AddWithValue("$q", quoteId);
            ins.Parameters.AddWithValue("$o", i);
            ins.Parameters.AddWithValue("$p", schedule[i].Percent);
            ins.Parameters.AddWithValue("$m", schedule[i].Milestone);
            ins.Parameters.AddWithValue("$a", amounts[i]);
            ins.Parameters.AddWithValue("$d", quoteDate.AddDays(30 * i).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            ins.ExecuteNonQuery();
        }
    }

    // ---------- Lưu nháp + gửi báo giá ----------

    /// <summary>
    /// STD-N5 (việc 128, vòng F-Guards): báo giá còn sửa được không — chưa Duyet
    /// và chưa có HĐ. Báo giá đã Duyet thì giữ chỗ đã tạo lúc duyệt + tổng HĐ đã
    /// chốt sẽ lệch nếu sửa thêm; đã có HĐ thì lịch quote đã chuyển sang HĐ.
    /// Chặn ở service để mọi đường gọi (S12 lưu nháp, S13 thêm BOM) đều bị chặn,
    /// không chỉ UI. Báo giá không tồn tại thì ném lỗi như trước.
    /// </summary>
    public void RequireEditable(long quoteId)
    {
        var quote = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (quote.Status == QuoteStatus.Duyet)
            throw new RuleException("Báo giá đã duyệt nên không sửa được — sửa sau duyệt làm lệch giữ chỗ đã tạo và tổng hợp đồng đã chốt.");
        using var check = _db.Conn.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM Contracts WHERE QuoteId = $q;";
        check.Parameters.AddWithValue("$q", quoteId);
        if ((long)check.ExecuteScalar()! > 0)
            throw new RuleException("Báo giá đã có hợp đồng nên không sửa được.");
    }

    /// <summary>
    /// Lưu nháp S12 trong 1 transaction: báo giá (tạo mới sinh mã BG-000001… hoặc
    /// cập nhật) + ghi đè toàn bộ nhóm/dòng + lưu lịch N đợt. Lưu lại báo giá đã có
    /// BOM (việc 131): snapshot dòng BOM cũ trong cùng transaction trước khi xóa,
    /// rồi chèn lại gắn với Id dòng hạng mục mới (remap theo Id dòng cũ — draft
    /// mang nguyên Id cũ nên đổi thứ tự dòng vẫn gắn đúng; dòng bị xóa khỏi draft
    /// thì BOM của nó bị bỏ, dòng mới Id=0 không có BOM cũ).
    /// Trả về Id báo giá.
    /// Việc 130, vòng W1 (STD-G2): thử lại khi mã BG- vừa tính bị transaction
    /// khác chiếm trước (UNIQUE) — xem <see cref="CodeGenerator.RetryOnCodeConflict{T}"/>.
    /// </summary>
    public long SaveDraft(User actor, QuoteDraft draft) =>
        CodeGenerator.RetryOnCodeConflict(() => SaveDraftCore(actor, draft), "Quotes");

    private long SaveDraftCore(User actor, QuoteDraft draft)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.QuoteCreate);
        // STD-N5 (việc 128): báo giá đã Duyet/đã có HĐ thì không lưu nháp nữa —
        // chặn TRƯỚC khi mở transaction, không ghi đè gì.
        if (draft.Quote.Id != 0) RequireEditable(draft.Quote.Id);
        var error = PaymentScheduleSettings.Validate(draft.Schedule);
        if (error is not null) throw new RuleException(error);
        var allItems = draft.Groups.SelectMany(g => g.Items).ToList();
        var totals = ComputeTotals(draft.Quote, allItems);

        using var tx = _db.Conn.BeginTransaction();
        try
        {
            var quoteId = draft.Quote.Id == 0
                ? InsertQuoteTx(tx, actor, draft.Quote)
                : UpdateQuoteTx(tx, draft.Quote);
            // Việc 131: snapshot dòng BOM cũ trong cùng transaction trước khi xóa
            // (báo giá mới Id==0 thì không có BOM cũ). Dùng SELECT trực tiếp thay vì
            // BomService.ListLines vì ListLines không nhận transaction.
            var bomSnapshot = new List<(long OldItemId, long MaterialId, double NetQty,
                double WastePercent, string Unit, long UnitPrice)>();
            if (draft.Quote.Id != 0)
            {
                using var snap = _db.Conn.CreateCommand();
                snap.Transaction = tx;
                snap.CommandText = """
                    SELECT QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice
                    FROM BomLines WHERE QuoteId = $q ORDER BY Id;
                    """;
                snap.Parameters.AddWithValue("$q", quoteId);
                using var r = snap.ExecuteReader();
                while (r.Read())
                    bomSnapshot.Add((r.GetInt64(0), r.GetInt64(1), r.GetDouble(2),
                        r.GetDouble(3), r.GetString(4), r.GetInt64(5)));
            }

            // STD-C1 (việc 127): xóa theo chiều phụ thuộc FK (BomLines → QuoteItems →
            // QuoteGroups), KHÔNG dùng ON DELETE CASCADE.
            using (var delBom = _db.Conn.CreateCommand())
            {
                delBom.Transaction = tx;
                delBom.CommandText = "DELETE FROM BomLines WHERE QuoteId = $q;";
                delBom.Parameters.AddWithValue("$q", quoteId);
                delBom.ExecuteNonQuery();
            }

            using (var delItems = _db.Conn.CreateCommand())
            {
                delItems.Transaction = tx;
                delItems.CommandText = "DELETE FROM QuoteItems WHERE QuoteId = $q;";
                delItems.Parameters.AddWithValue("$q", quoteId);
                delItems.ExecuteNonQuery();
            }

            using (var delGroups = _db.Conn.CreateCommand())
            {
                delGroups.Transaction = tx;
                delGroups.CommandText = "DELETE FROM QuoteGroups WHERE QuoteId = $q;";
                delGroups.Parameters.AddWithValue("$q", quoteId);
                delGroups.ExecuteNonQuery();
            }

            var itemIdMap = new Dictionary<long, long>();
            for (var gi = 0; gi < draft.Groups.Count; gi++)
            {
                var group = draft.Groups[gi];
                long groupId;
                using (var ins = _db.Conn.CreateCommand())
                {
                    ins.Transaction = tx;
                    ins.CommandText = """
                        INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order], ShowInPdf)
                        VALUES ($q, $n, $s, $o, $v); SELECT last_insert_rowid();
                        """;
                    ins.Parameters.AddWithValue("$q", quoteId);
                    ins.Parameters.AddWithValue("$n", group.Group.Name);
                    ins.Parameters.AddWithValue("$s", (int)group.Group.Step);
                    ins.Parameters.AddWithValue("$o", gi);
                    ins.Parameters.AddWithValue("$v", group.Group.ShowInPdf ? 1 : 0);
                    groupId = (long)ins.ExecuteScalar()!;
                }

                for (var ii = 0; ii < group.Items.Count; ii++)
                {
                    var item = group.Items[ii];
                    using var ins = _db.Conn.CreateCommand();
                    ins.Transaction = tx;
                    ins.CommandText = """
                        INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], VatRate, MaterialId)
                        VALUES ($q, $g, $d, $qty, $u, $p, $t, $o, $v, $m);
                        SELECT last_insert_rowid();
                        """;
                    ins.Parameters.AddWithValue("$q", quoteId);
                    ins.Parameters.AddWithValue("$g", groupId);
                    ins.Parameters.AddWithValue("$d", item.Description);
                    ins.Parameters.AddWithValue("$qty", item.Quantity);
                    ins.Parameters.AddWithValue("$u", item.Unit);
                    ins.Parameters.AddWithValue("$p", item.UnitPrice);
                    ins.Parameters.AddWithValue("$t", (int)item.Type);
                    ins.Parameters.AddWithValue("$o", ii);
                    ins.Parameters.AddWithValue("$v", item.VatRate);
                    ins.Parameters.AddWithValue("$m", item.MaterialId is null ? DBNull.Value : item.MaterialId.Value);
                    var newItemId = (long)ins.ExecuteScalar()!;
                    // Việc 131: chỉ dòng đã có Id cũ mới có BOM cũ để remap;
                    // dòng mới (Id=0) không sinh BOM.
                    if (item.Id != 0) itemIdMap[item.Id] = newItemId;
                }
            }

            // Việc 131: chèn lại dòng BOM đã snapshot gắn với Id dòng mới.
            // Dòng hạng mục bị xóa khỏi draft không có trong map → BOM của nó bị bỏ.
            foreach (var line in bomSnapshot)
            {
                if (!itemIdMap.TryGetValue(line.OldItemId, out var newItemId)) continue;
                using var ins = _db.Conn.CreateCommand();
                ins.Transaction = tx;
                ins.CommandText = """
                    INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice)
                    VALUES ($q, $i, $m, $n, $w, $u, $p);
                    """;
                ins.Parameters.AddWithValue("$q", quoteId);
                ins.Parameters.AddWithValue("$i", newItemId);
                ins.Parameters.AddWithValue("$m", line.MaterialId);
                ins.Parameters.AddWithValue("$n", line.NetQty);
                ins.Parameters.AddWithValue("$w", line.WastePercent);
                ins.Parameters.AddWithValue("$u", line.Unit);
                ins.Parameters.AddWithValue("$p", line.UnitPrice);
                ins.ExecuteNonQuery();
            }

            SaveScheduleTx(tx, quoteId, draft.Schedule, totals.GrandTotal, draft.Quote.QuoteDate);
            tx.Commit();
            return quoteId;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private long InsertQuoteTx(SqliteTransaction tx, User actor, Quote quote)
    {
        var now = DateTime.UtcNow.ToString("o");
        using var ins = _db.Conn.CreateCommand();
        ins.Transaction = tx;
        ins.CommandText = """
            INSERT INTO Quotes (Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount,
                TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId)
            VALUES ($c, $d, $cu, $ph, $ad, $pn, $q, $vd, $vp, $dp, $dpc, $da, $tt, $ex, $eu, $st, $u, $now, $now, $pj);
            SELECT last_insert_rowid();
            """;
        ins.Parameters.AddWithValue("$c", CodeGenerator.NextCode(_db, tx, "Quotes", "BG"));
        AddQuoteParams(ins, quote, actor.Id, null);
        ins.Parameters.AddWithValue("$now", now);
        return (long)ins.ExecuteScalar()!;
    }

    private long UpdateQuoteTx(SqliteTransaction tx, Quote quote)
    {
        using var check = _db.Conn.CreateCommand();
        check.Transaction = tx;
        check.CommandText = "SELECT COUNT(*) FROM Quotes WHERE Id = $id;";
        check.Parameters.AddWithValue("$id", quote.Id);
        if ((long)check.ExecuteScalar()! == 0) throw new RuleException("Báo giá không tồn tại.");
        using var upd = _db.Conn.CreateCommand();
        upd.Transaction = tx;
        upd.CommandText = """
            UPDATE Quotes SET CustomerName = $cu, CustomerPhone = $ph, CustomerAddress = $ad, ProjectName = $pn,
                QuoteDate = $q, ValidDays = $vd, VatPercent = $vp, DepositPercent = $dp,
                DiscountPercent = $dpc, DiscountAmount = $da, TermsText = $tt, Exclusions = $ex,
                ExtraUnitPriceNote = $eu, Status = $st, UpdatedAtUtc = $now, ProjectId = $pj
            WHERE Id = $id;
            """;
        AddQuoteParams(upd, quote, 0, quote.Id);
        upd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        upd.ExecuteNonQuery();
        return quote.Id;
    }

    private static void AddQuoteParams(SqliteCommand cmd, Quote quote, long createdById, long? id)
    {
        if (id is not null) cmd.Parameters.AddWithValue("$id", id.Value);
        cmd.Parameters.AddWithValue("$d", quote.DealId);
        cmd.Parameters.AddWithValue("$cu", quote.CustomerName);
        cmd.Parameters.AddWithValue("$ph", quote.CustomerPhone);
        cmd.Parameters.AddWithValue("$ad", quote.CustomerAddress);
        cmd.Parameters.AddWithValue("$pn", quote.ProjectName);
        cmd.Parameters.AddWithValue("$q", quote.QuoteDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$vd", quote.ValidDays);
        cmd.Parameters.AddWithValue("$vp", quote.VatPercent);
        cmd.Parameters.AddWithValue("$dp", quote.DepositPercent);
        cmd.Parameters.AddWithValue("$dpc", quote.DiscountPercent is null ? DBNull.Value : quote.DiscountPercent.Value);
        cmd.Parameters.AddWithValue("$da", quote.DiscountAmount is null ? DBNull.Value : quote.DiscountAmount.Value);
        cmd.Parameters.AddWithValue("$tt", quote.TermsText);
        cmd.Parameters.AddWithValue("$ex", quote.Exclusions);
        cmd.Parameters.AddWithValue("$eu", quote.ExtraUnitPriceNote);
        cmd.Parameters.AddWithValue("$st", (int)quote.Status);
        if (createdById != 0) cmd.Parameters.AddWithValue("$u", createdById);
        cmd.Parameters.AddWithValue("$pj", quote.ProjectId is null ? DBNull.Value : quote.ProjectId.Value);
    }

    /// <summary>
    /// Gửi báo giá: chỉ từ Nháp, phải có ít nhất 1 hạng mục và lịch đã lưu hợp lệ
    /// (tổng 100%, đợt cuối "Nghiệm thu"). Ghi lịch sử trạng thái.
    /// </summary>
    public void SendQuote(User actor, long quoteId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.QuoteCreate);
        var quote = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (quote.Status != QuoteStatus.Nhap)
            throw new RuleException("Chỉ gửi được báo giá đang ở trạng thái Nháp.");
        if (ListItems(quoteId).Count == 0)
            throw new RuleException("Báo giá chưa có hạng mục nào.");
        var stored = LoadStoredSchedule(quoteId);
        if (stored.Count == 0)
            throw new RuleException("Báo giá chưa có lịch thanh toán.");
        var error = PaymentScheduleSettings.Validate(stored);
        if (error is not null) throw new RuleException(error);

        using var tx = _db.Conn.BeginTransaction();
        try
        {
            using (var upd = _db.Conn.CreateCommand())
            {
                upd.Transaction = tx;
                upd.CommandText = "UPDATE Quotes SET Status = 1, UpdatedAtUtc = $now WHERE Id = $id;";
                upd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
                upd.Parameters.AddWithValue("$id", quoteId);
                upd.ExecuteNonQuery();
            }

            using var hist = _db.Conn.CreateCommand();
            hist.Transaction = tx;
            hist.CommandText = """
                INSERT INTO QuoteStatusHistory (QuoteId, FromStatus, ToStatus, ChangedById, ChangedAtUtc, Reason)
                VALUES ($q, 0, 1, $u, $now, '');
                """;
            hist.Parameters.AddWithValue("$q", quoteId);
            hist.Parameters.AddWithValue("$u", actor.Id);
            hist.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
            hist.ExecuteNonQuery();
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    // ---------- R12 — S11 danh sách + vòng đời giữ chỗ §D3 ----------

    /// <summary>Ai được xem S11: key <c>quote.view</c> (Quản lý + Sale mặc định — §B2).</summary>
    public bool CanView(User actor) =>
        Authorization.HasPermission(_db, actor, PermissionKeys.QuoteView);

    /// <summary>Danh sách báo giá S11 theo bộ lọc gộp (mới nhất trước).</summary>
    public List<Quote> ListQuotes(QuoteListFilter filter)
    {
        var where = filter switch
        {
            QuoteListFilter.ChuaChot => " WHERE Status IN (0, 1)",
            QuoteListFilter.DaChot => " WHERE Status IN (2, 3, 4)",
            _ => "",
        };
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount,
                TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc,
                UpdatedAtUtc, ProjectId
            FROM Quotes
            """ + where + " ORDER BY QuoteDate DESC, Id DESC;";
        using var r = cmd.ExecuteReader();
        var list = new List<Quote>();
        while (r.Read()) list.Add(ReadQuote(r));
        return list;
    }

    /// <summary>
    /// Duyệt báo giá (§D3.1): Nháp/Đã gửi → Khách duyệt + TỰ tạo giữ chỗ theo
    /// <see cref="BomService.AggregateRequired"/> (đủ nhu cầu, kể cả khi tồn khả dụng âm —
    /// số âm là tín hiệu thiếu cho PO, không chặn duyệt). Chỉ tạo khi báo giá chưa có
    /// giữ chỗ nào (backfill migration có thể đã giữ trước — tránh nhân đôi).
    /// </summary>
    public void Approve(User actor, long quoteId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.QuoteCreate);
        var quote = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (quote.Status is not (QuoteStatus.Nhap or QuoteStatus.DaGui))
            throw new RuleException("Chỉ duyệt được báo giá đang Nháp hoặc Đã gửi.");
        // STD-N6 (việc 128): như SendQuote — báo giá trống (0 hạng mục) không duyệt được.
        if (ListItems(quoteId).Count == 0)
            throw new RuleException("Báo giá chưa có hạng mục nào.");
        var requirements = new BomService(_db).AggregateRequired(quoteId);
        var alreadyHeld = new ReservationService(_db)
            .ListBySource(ReservationSource.BaoGia, quoteId).Count > 0;
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            ChangeStatusTx(tx, quote, QuoteStatus.Duyet, actor);
            if (!alreadyHeld)
            {
                var reservations = new ReservationService(_db);
                foreach (var req in requirements)
                    reservations.CreateTx(tx, req.MaterialId, req.RequiredQty,
                        ReservationSource.BaoGia, quoteId);
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Từ chối báo giá (§D3.4): Nháp/Đã gửi/Khách duyệt → Từ chối + giải phóng toàn bộ
    /// giữ chỗ của báo giá (nếu đã duyệt và giữ chỗ trước đó).
    /// </summary>
    public void Reject(User actor, long quoteId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.QuoteCreate);
        var quote = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (quote.Status is not (QuoteStatus.Nhap or QuoteStatus.DaGui or QuoteStatus.Duyet))
            throw new RuleException("Chỉ từ chối được báo giá chưa chốt hẳn (Nháp, Đã gửi, Khách duyệt).");
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            ChangeStatusTx(tx, quote, QuoteStatus.TuChoi, actor);
            new ReservationService(_db).ReleaseBySourceTx(tx, ReservationSource.BaoGia, quoteId);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Hết hạn báo giá (§D3.4): Nháp/Đã gửi → Hết hạn + giải phóng toàn bộ giữ chỗ
    /// của báo giá. Giữ chỗ KHÔNG tự hết hạn theo ngày (§D3.5) — chỉ giải phóng khi
    /// gọi Expire/Reject (hoặc hủy HĐ ở R16); không có job quét hạn giữ chỗ.
    /// </summary>
    public void Expire(User actor, long quoteId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.QuoteCreate);
        var quote = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (quote.Status is not (QuoteStatus.Nhap or QuoteStatus.DaGui))
            throw new RuleException("Chỉ hết hạn được báo giá đang Nháp hoặc Đã gửi.");
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            ChangeStatusTx(tx, quote, QuoteStatus.HetHan, actor);
            new ReservationService(_db).ReleaseBySourceTx(tx, ReservationSource.BaoGia, quoteId);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>Đổi trạng thái + ghi lịch sử trong transaction có sẵn (dùng chung cho
    /// Approve/Reject/Expire — không đụng SendQuote).</summary>
    private void ChangeStatusTx(SqliteTransaction tx, Quote quote, QuoteStatus to, User actor)
    {
        var now = DateTime.UtcNow.ToString("o");
        using (var upd = _db.Conn.CreateCommand())
        {
            upd.Transaction = tx;
            upd.CommandText = "UPDATE Quotes SET Status = $s, UpdatedAtUtc = $now WHERE Id = $id;";
            upd.Parameters.AddWithValue("$s", (int)to);
            upd.Parameters.AddWithValue("$now", now);
            upd.Parameters.AddWithValue("$id", quote.Id);
            upd.ExecuteNonQuery();
        }

        using var hist = _db.Conn.CreateCommand();
        hist.Transaction = tx;
        hist.CommandText = """
            INSERT INTO QuoteStatusHistory (QuoteId, FromStatus, ToStatus, ChangedById, ChangedAtUtc, Reason)
            VALUES ($q, $from, $to, $u, $now, '');
            """;
        hist.Parameters.AddWithValue("$q", quote.Id);
        hist.Parameters.AddWithValue("$from", (int)quote.Status);
        hist.Parameters.AddWithValue("$to", (int)to);
        hist.Parameters.AddWithValue("$u", actor.Id);
        hist.Parameters.AddWithValue("$now", now);
        hist.ExecuteNonQuery();
    }

    // ---------- SPEC-N4 (việc 129): Tạo dự án từ báo giá Đã duyệt ----------

    /// <summary>Xem trước tạo dự án (port V2-15): N việc (1 việc/nhóm) + M phiếu xuất
    /// (vật tư đủ tồn) + K vật tư thiếu → Cần mua. Gom theo mã vật tư: tổng định mức
    /// cần so với TỒN CUỐI (CurrentStock — như V2-15; giữ chỗ của chính báo giá này
    /// đã giữ hộ phần đó nên không trừ giữ chỗ ở đây, xem bàn giao việc 129).
    /// Vật tư đã bị xóa khỏi danh mục sau khi lập BOM thì bỏ qua dòng đó.</summary>
    public ProjectCreationPreview PreviewProjectCreation(long quoteId)
    {
        _ = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        var groups = ListGroups(quoteId);
        var materials = new List<(string, string, double, double, bool)>();
        var slipCount = 0;
        var needCount = 0;
        foreach (var (materialId, required) in new BomService(_db).AggregateRequired(quoteId))
        {
            var mat = _stock.GetMaterial(materialId);
            if (mat is null) continue;
            var stock = _stock.CurrentStock(materialId);
            var enough = stock >= required;
            if (enough) slipCount++; else needCount++;
            materials.Add((mat.Name, mat.Unit, required, stock, enough));
        }

        return new ProjectCreationPreview(groups.Count, slipCount, needCount, materials);
    }

    /// <summary>
    /// Tạo dự án từ báo giá Đã duyệt, trong 1 transaction: dự án + việc + phiếu xuất
    /// kho + đề xuất thiếu. Lỗi giữa chừng → rollback toàn bộ, không có dự án nửa vời.
    /// Tạo 1 lần duy nhất (đã có ProjectId thì chặn). Xong đặt Quote.ProjectId + trả
    /// tóm tắt. Port V2-15, khác 2 điểm theo quyết đã có trên cây rebuild: (1) phiếu
    /// XK tự sinh ở Lưu tạm, không trừ tồn ngay (quyết việc 103 (1); doc của
    /// <see cref="StockService.Create"/> cũng ghi vậy); (2) quyền = tương đương
    /// RequireManager của V2-15: cần cả quote.create lẫn inventory.manage.
    /// - 1 nhóm = 1 việc; tiêu đề việc = tên nhóm; giai đoạn = map TemplateStep→Stage;
    ///   người làm mặc định = người đang tạo; vị trí = tên công trình; hạn xong mặc
    ///   định = hôm nay (giờ VN, <see cref="LocalDate"/>) + 30 ngày.
    /// - Tự sinh phiếu XK từ BOM (gom theo mã vật tư): tồn cuối đủ thì tạo phiếu XK gắn
    ///   việc của nhóm chứa dòng BOM đầu tiên của vật tư đó (người nhận mặc định: người
    ///   đang tạo), ghi QuoteId của báo giá; tồn thiếu thì KHÔNG tạo phiếu cho vật tư đó
    ///   và ghi đề xuất Thiếu với TỔNG NHU CẦU theo BOM (Cần mua ở S8 tự tính số còn
    ///   thiếu = tổng cần − tồn — ghi số còn thiếu vào đây sẽ khiến Cần mua trừ tồn 2 lần).
    /// - Định mức ≤ 0 là dữ liệu hỏng (AddLine đã chặn ở biên) → ném lỗi để transaction
    ///   rollback, không tạo dự án nửa vời.
    /// </summary>
    public ProjectCreationResult CreateProjectFromQuote(User actor, long quoteId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.QuoteCreate);
        Authorization.RequirePermission(_db, actor, PermissionKeys.InventoryManage);
        var quote = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (quote.Status != QuoteStatus.Duyet)
            throw new RuleException("Chỉ báo giá Đã duyệt mới tạo dự án được.");
        if (quote.ProjectId is not null)
            throw new RuleException("Báo giá này đã tạo dự án rồi.");
        var groups = ListGroups(quoteId);
        if (groups.Count == 0)
            throw new RuleException("Báo giá chưa có nhóm hạng mục nào — thêm nhóm rồi tạo dự án.");
        var today = LocalDate.Today();
        var due = today.AddDays(30);
        var bom = new BomService(_db);
        // Đọc BOM trước transaction (dữ liệu đã commit; transaction chỉ ghi):
        // mọi command chạy trong lúc transaction đang mở trên cùng connection đều
        // phải gán Transaction — đọc không gán sẽ ném InvalidOperationException.
        var bomLines = bom.ListLines(quoteId);
        var requirements = bom.AggregateRequired(quoteId);
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            var project = InsertProjectTx(tx, quote, today, actor);
            var groupTaskIds = new Dictionary<long, long>();
            foreach (var g in groups)
                groupTaskIds[g.Id] = InsertTaskTx(tx, g, project.Id, quote.ProjectName, actor, due);
            var slipCount = 0;
            var needCount = 0;
            foreach (var (materialId, required) in requirements)
            {
                if (required <= 0)
                    throw new RuleException("Định mức vật tư phải lớn hơn 0.");
                var mat = MaterialStockTx(tx, materialId);
                if (mat is null) continue;
                var taskId = TaskIdForBomLine(tx, bomLines.FirstOrDefault(l => l.MaterialId == materialId), groupTaskIds);
                if (mat.Value.Stock >= required)
                {
                    InsertSlipTx(tx, materialId, required, today, taskId, actor, quote);
                    slipCount++;
                }
                else
                {
                    InsertMaterialRequestTx(tx, taskId, mat.Value.Name, required, mat.Value.Unit, actor);
                    needCount++;
                }
            }

            using (var upd = _db.Conn.CreateCommand())
            {
                upd.Transaction = tx;
                upd.CommandText = "UPDATE Quotes SET ProjectId = $p, UpdatedAtUtc = $now WHERE Id = $id;";
                upd.Parameters.AddWithValue("$p", project.Id);
                upd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
                upd.Parameters.AddWithValue("$id", quoteId);
                upd.ExecuteNonQuery();
            }

            AuditTx(tx, actor, null, "tạo dự án từ báo giá",
                $"{quote.Code} → {project.Code}: {groups.Count} việc + {slipCount} phiếu xuất · {needCount} vật tư cần mua");
            tx.Commit();
            return new ProjectCreationResult(project, groups.Count, slipCount, needCount);
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private Project InsertProjectTx(SqliteTransaction tx, Quote quote, DateOnly today, User actor)
    {
        var code = NextProjectCodeTx(tx);
        using var ins = _db.Conn.CreateCommand();
        ins.Transaction = tx;
        ins.CommandText = """
            INSERT INTO Projects (Code, Name, Customer, Address, StartDate, EndDate, Manager, Status, SampleBatchId)
            VALUES ($c, $n, $cu, $ad, $sd, NULL, $m, 'Đang làm', NULL); SELECT last_insert_rowid();
            """;
        ins.Parameters.AddWithValue("$c", code);
        ins.Parameters.AddWithValue("$n", quote.ProjectName);
        ins.Parameters.AddWithValue("$cu", quote.CustomerName);
        ins.Parameters.AddWithValue("$ad", quote.CustomerAddress);
        ins.Parameters.AddWithValue("$sd", today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        ins.Parameters.AddWithValue("$m", actor.Name);
        var id = (long)ins.ExecuteScalar()!;
        return new Project
        {
            Id = id,
            Code = code,
            Name = quote.ProjectName,
            Customer = quote.CustomerName,
            Address = quote.CustomerAddress,
            StartDate = today,
            Manager = actor.Name,
        };
    }

    private string NextProjectCodeTx(SqliteTransaction tx)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT COALESCE(MAX(CAST(SUBSTR(Code, 4) AS INTEGER)), 0) + 1 FROM Projects WHERE Code LIKE 'DA-%';";
        var next = Convert.ToInt64(cmd.ExecuteScalar()!);
        return $"DA-{next:D6}";
    }

    private long InsertTaskTx(SqliteTransaction tx, QuoteGroup group, long projectId,
        string location, User actor, DateOnly due)
    {
        var code = NextTaskCodeTx(tx);
        var now = DateTime.UtcNow.ToString("o");
        using var ins = _db.Conn.CreateCommand();
        ins.Transaction = tx;
        ins.CommandText = """
            INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc,
                LaborCost, SampleBatchId)
            VALUES ($c, $t, '', $p, $loc, $st, $ag, $ae, NULL, $pr, $s, NULL, $dd, $now, $now, NULL, 0, NULL);
            SELECT last_insert_rowid();
            """;
        ins.Parameters.AddWithValue("$c", code);
        ins.Parameters.AddWithValue("$t", group.Name);
        ins.Parameters.AddWithValue("$p", projectId);
        ins.Parameters.AddWithValue("$loc", location);
        ins.Parameters.AddWithValue("$st", (int)TemplateSteps.ToStage(group.Step));
        ins.Parameters.AddWithValue("$ag", actor.Id);
        ins.Parameters.AddWithValue("$ae", actor.Id);
        ins.Parameters.AddWithValue("$pr", (int)Priority.Thuong);
        ins.Parameters.AddWithValue("$s", (int)WorkTaskStatus.Moi);
        ins.Parameters.AddWithValue("$dd", due.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        ins.Parameters.AddWithValue("$now", now);
        return (long)ins.ExecuteScalar()!;
    }

    private string NextTaskCodeTx(SqliteTransaction tx)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT COALESCE(MAX(CAST(SUBSTR(Code, 4) AS INTEGER)), 0) + 1 FROM Tasks WHERE Code LIKE 'TT-%';";
        var next = Convert.ToInt64(cmd.ExecuteScalar()!);
        return $"TT-{next:D6}";
    }

    /// <summary>Tồn cuối của vật tư trong transaction đang chạy (như
    /// <see cref="StockService.CurrentStock"/>: Tồn đầu + nhập − xuất, chỉ phiếu
    /// Hoàn thành). Phiếu Lưu tạm tự sinh trong cùng transaction không đổi tồn nên
    /// đọc trong hay ngoài transaction cho cùng số. Null khi vật tư đã bị xóa.</summary>
    private (string Name, string Unit, double Stock)? MaterialStockTx(SqliteTransaction tx, long materialId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            SELECT Name, Unit, OpeningStock + (
                SELECT COALESCE(SUM(CASE WHEN Type = 0 THEN Quantity ELSE -Quantity END), 0)
                FROM StockSlips WHERE MaterialId = $m AND Status = 1)
            FROM Materials WHERE Id = $m;
            """;
        cmd.Parameters.AddWithValue("$m", materialId);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return (r.GetString(0), r.GetString(1), r.GetDouble(2));
    }

    /// <summary>Việc gắn phiếu/đề xuất: việc của nhóm chứa dòng BOM đầu tiên của vật tư
    /// này; không tìm được nhóm thì việc đầu tiên (như V2-15 — tránh KeyNotFoundException
    /// làm rollback cả đợt khi Id việc ≠ Id nhóm).</summary>
    private long TaskIdForBomLine(SqliteTransaction tx, BomLine? firstLine, Dictionary<long, long> groupTaskIds)
    {
        if (firstLine is null) return groupTaskIds.Values.First();
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT GroupId FROM QuoteItems WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", firstLine.QuoteItemId);
        var groupId = cmd.ExecuteScalar();
        if (groupId is null) return groupTaskIds.Values.First();
        return groupTaskIds.TryGetValue(Convert.ToInt64(groupId), out var taskId)
            ? taskId
            : groupTaskIds.Values.First();
    }

    /// <summary>Phiếu XK tự sinh trong transaction có sẵn: Lưu tạm (không trừ tồn —
    /// quyết việc 103 (1)), ghi QuoteId của báo giá. Kiểm lại như
    /// <see cref="StockService.Create"/>: việc phải tồn tại + chưa hoàn thành/hủy,
    /// người nhận (= người tạo) phải tồn tại.</summary>
    private void InsertSlipTx(SqliteTransaction tx, long materialId, double quantity, DateOnly slipDate,
        long taskId, User actor, Quote quote)
    {
        using (var check = _db.Conn.CreateCommand())
        {
            check.Transaction = tx;
            check.CommandText = "SELECT Status FROM Tasks WHERE Id = $id;";
            check.Parameters.AddWithValue("$id", taskId);
            var status = check.ExecuteScalar()
                ?? throw new RuleException("Việc không tồn tại.");
            if ((WorkTaskStatus)Convert.ToInt32(status) is WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)
                throw new RuleException("Chỉ xuất kho cho việc chưa hoàn thành, chưa hủy.");
        }

        var code = NextSlipCodeTx(tx);
        using var ins = _db.Conn.CreateCommand();
        ins.Transaction = tx;
        ins.CommandText = """
            INSERT INTO StockSlips (Code, Type, MaterialId, Quantity, SlipDate, TaskId, ReceiverId,
                Supplier, UnitPrice, Status, UnitCost, Note, CreatedById, CreatedAtUtc, QuoteId)
            VALUES ($c, $t, $m, $q, $d, $task, $recv, '', NULL, $st, NULL, $n, $by, $at, $qid);
            SELECT last_insert_rowid();
            """;
        ins.Parameters.AddWithValue("$c", code);
        ins.Parameters.AddWithValue("$t", (int)SlipType.Xuat);
        ins.Parameters.AddWithValue("$m", materialId);
        ins.Parameters.AddWithValue("$q", quantity);
        ins.Parameters.AddWithValue("$d", slipDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        ins.Parameters.AddWithValue("$task", taskId);
        ins.Parameters.AddWithValue("$recv", actor.Id);
        ins.Parameters.AddWithValue("$st", (int)SlipStatus.LuuTam);
        ins.Parameters.AddWithValue("$n", $"Tự sinh từ báo giá {quote.Code}");
        ins.Parameters.AddWithValue("$by", actor.Id);
        ins.Parameters.AddWithValue("$at", DateTime.UtcNow.ToString("o"));
        ins.Parameters.AddWithValue("$qid", quote.Id);
        ins.ExecuteNonQuery();
    }

    private string NextSlipCodeTx(SqliteTransaction tx)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT Code FROM StockSlips WHERE Code LIKE 'XK-%' ORDER BY Id DESC LIMIT 1;";
        var last = cmd.ExecuteScalar() as string;
        var n = 0;
        if (last != null && last.Length > 3 && int.TryParse(last[3..], out var v)) n = v;
        return $"XK-{(n + 1):D6}";
    }

    /// <summary>Đề xuất Thiếu trong transaction có sẵn (port ReportMaterialTx V2-15):
    /// ghi TỔNG NHU CẦU theo BOM, trạng thái Thiếu, người báo = người tạo.</summary>
    private void InsertMaterialRequestTx(SqliteTransaction tx, long taskId, string name,
        double quantity, string unit, User actor)
    {
        using var ins = _db.Conn.CreateCommand();
        ins.Transaction = tx;
        ins.CommandText = """
            INSERT INTO MaterialRequests (TaskId, Name, Quantity, Unit, Status, RequestedById, RequestedAtUtc)
            VALUES ($t, $n, $q, $u, $s, $by, $now);
            """;
        ins.Parameters.AddWithValue("$t", taskId);
        ins.Parameters.AddWithValue("$n", name.Trim());
        ins.Parameters.AddWithValue("$q", quantity);
        ins.Parameters.AddWithValue("$u", unit.Trim());
        ins.Parameters.AddWithValue("$s", (int)MaterialStatus.Thieu);
        ins.Parameters.AddWithValue("$by", actor.Id);
        ins.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        ins.ExecuteNonQuery();
    }

    private void AuditTx(SqliteTransaction tx, User actor, long? taskId, string action, string detail)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO AuditLog (TaskId, UserId, Action, Detail, AtUtc) VALUES ($t, $u, $a, $d, $now);";
        cmd.Parameters.AddWithValue("$t", taskId is null ? DBNull.Value : taskId.Value);
        cmd.Parameters.AddWithValue("$u", actor.Id);
        cmd.Parameters.AddWithValue("$a", action);
        cmd.Parameters.AddWithValue("$d", detail);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }
}
