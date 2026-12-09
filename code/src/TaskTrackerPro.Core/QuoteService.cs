// V2 — Báo giá / hợp đồng pha 1: thương vụ + báo giá + tạo dự án từ báo giá duyệt.
// Chỉ Quản lý (Role.QuanLy) được tạo/sửa/gửi/duyệt báo giá (V2-2, V2-5, V2-6);
// thợ không thấy báo giá/hợp đồng/BOM (ẩn hẳn, không hiện rồi báo không có quyền).
// Tổng tiền KHÔNG lưu — tính từ hạng mục lúc đọc (tạm tính → chiết khấu → VAT → tổng cộng).
// Tạo dự án từ báo giá: dự án + việc + phiếu xuất kho trong 1 transaction — lỗi giữa
// chừng rollback toàn bộ, không có dự án nửa vời (dùng các hàm *Tx của TaskService /
// InventoryService — cùng transaction, cùng kết nối).

using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

public sealed class QuoteFilter
{
    public QuoteStatus? Status { get; set; }
    public string? Search { get; set; }         // tìm theo mã / khách hàng / công trình
    public DateOnly? From { get; set; }         // ngày báo giá
    public DateOnly? To { get; set; }
    public static QuoteFilter Default => new();
}

public sealed class DealFilter
{
    public DealStage? Stage { get; set; }
    public string? Search { get; set; }
    public static DealFilter Default => new();
}

public sealed record GroupTotal(long GroupId, string Name, long MaterialTotal, long LaborTotal)
{
    public long Total => MaterialTotal + LaborTotal;
}

/// <summary>Tổng tiền báo giá (tính lúc đọc, tiền VNĐ nguyên, không thập phân):
/// tạm tính → chiết khấu → VAT → tổng cộng.</summary>
public sealed record QuoteTotals(long Subtotal, long Discount, long Vat, long GrandTotal,
    List<GroupTotal> GroupTotals);

public sealed record QuoteDetail(Quote Quote, List<QuoteGroup> Groups, List<QuoteItem> Items,
    QuoteTotals Totals, List<QuoteStatusHistory> History, Deal Deal);

/// <summary>Xem trước tạo dự án từ báo giá (để hộp xác nhận liệt kê đúng số từ dữ liệu thật).
/// Pure computation — không ghi gì.</summary>
public sealed record ProjectCreationPreview(int TaskCount, int SlipCount, int NeedCount,
    List<(string MaterialName, string Unit, double Required, double Stock, bool Enough)> Materials);

public sealed record ProjectCreationResult(Project Project, int TaskCount, int SlipCount, int NeedCount);

public sealed class QuoteService
{
    /// <summary>V2-3: điều khoản thanh toán + đặt cọc mặc định (50% khi ký + 50% khi nghiệm thu).
    /// % đặt cọc dùng để sinh lịch thanh toán lấy từ trường DepositPercent (mặc định 50%),
    /// không tự parse % từ chữ trong TermsText.</summary>
    public const string DefaultTermsText =
        "Đợt 1: đặt cọc 50% khi ký hợp đồng. Đợt 2: 50% còn lại khi nghiệm thu bàn giao.";

    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly InventoryService _inv;
    private readonly BomService _bom;

    public QuoteService(AppDb db, TaskService svc, InventoryService inv, BomService bom)
    {
        _db = db;
        _svc = svc;
        _inv = inv;
        _bom = bom;
    }

    private void RequireManager()
    {
        if (_svc.CurrentUser.Role != Role.QuanLy)
            throw new RuleException("Chỉ Quản lý mới soạn báo giá, hợp đồng và định mức vật tư.");
    }

    private void Audit(long? taskId, string action, string detail)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO AuditLog (TaskId, UserId, Action, Detail, AtUtc) VALUES ($t, $u, $a, $d, $now);";
        cmd.Parameters.AddWithValue("$t", (object?)taskId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$u", _svc.CurrentUser.Id);
        cmd.Parameters.AddWithValue("$a", action);
        cmd.Parameters.AddWithValue("$d", detail);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    // ---------- Mã tự sinh ----------

    /// <summary>Mã báo giá BG-000001 tăng tuần tự theo MAX số hiện có (theo mẫu NextTaskCode).</summary>
    public string NextQuoteCode()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Code FROM Quotes WHERE Code LIKE 'BG-%' ORDER BY Id DESC LIMIT 1;";
        var last = cmd.ExecuteScalar() as string;
        var n = 0;
        if (last != null && last.Length > 3 && int.TryParse(last[3..], out var v)) n = v;
        return $"BG-{(n + 1):D6}";
    }

    // ---------- Đọc ----------

    private static Quote ReadQuote(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Code = r.GetString(1),
        DealId = r.GetInt64(2),
        CustomerName = r.GetString(3),
        CustomerPhone = r.GetString(4),
        CustomerAddress = r.GetString(5),
        ProjectName = r.GetString(6),
        QuoteDate = DateOnly.Parse(r.GetString(7)),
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
        CreatedAtUtc = DateTime.Parse(r.GetString(18)),
        UpdatedAtUtc = DateTime.Parse(r.GetString(19)),
        ProjectId = r.IsDBNull(20) ? null : r.GetInt64(20)
    };

    private const string QuoteCols =
        "Id, Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName, " +
        "QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount, " +
        "TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId";

    public Quote? GetQuote(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {QuoteCols} FROM Quotes WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        var q = ReadQuote(r);
        ExpireIfNeeded(q);
        return q;
    }

    public Quote? GetQuoteByProjectId(long projectId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {QuoteCols} FROM Quotes WHERE ProjectId=$p ORDER BY Id DESC LIMIT 1;";
        cmd.Parameters.AddWithValue("$p", projectId);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadQuote(r) : null;
    }

    /// <summary>V2-4: báo giá Đã gửi mà quá ngày hiệu lực → tự chuyển Hết hạn khi mở màn
    /// (khi đọc/liệt kê). Ghi lịch sử "Tự động hết hạn". Không chạm báo giá Nháp/Duyệt/...</summary>
    private void ExpireIfNeeded(Quote q)
    {
        if (q.Status != QuoteStatus.DaGui || !q.IsExpired) return;
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Quotes SET Status=4, UpdatedAtUtc=$now WHERE Id=$id AND Status=1;";
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$id", q.Id);
        if (cmd.ExecuteNonQuery() == 0) return; // Đã có luồng khác chuyển trước.
        InsertHistory(q.Id, QuoteStatus.DaGui, QuoteStatus.HetHan, "Tự động hết hạn");
        q.Status = QuoteStatus.HetHan;
    }

    private void InsertHistory(long quoteId, QuoteStatus from, QuoteStatus to, string reason)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO QuoteStatusHistory (QuoteId, FromStatus, ToStatus, ChangedById, ChangedAtUtc, Reason) VALUES ($q, $f, $t, $by, $now, $r);";
        cmd.Parameters.AddWithValue("$q", quoteId);
        cmd.Parameters.AddWithValue("$f", (int)from);
        cmd.Parameters.AddWithValue("$t", (int)to);
        cmd.Parameters.AddWithValue("$by", _svc.CurrentUser.Id);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$r", reason.Trim());
        cmd.ExecuteNonQuery();
    }

    public List<Quote> ListQuotes(QuoteFilter f)
    {
        using var cmd = _db.Conn.CreateCommand();
        var where = new List<string>();
        if (f.Status is not null) { where.Add("Status = $s"); cmd.Parameters.AddWithValue("$s", (int)f.Status.Value); }
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            where.Add("(Code LIKE $q COLLATE NOCASE OR CustomerName LIKE $q COLLATE NOCASE OR ProjectName LIKE $q COLLATE NOCASE)");
            cmd.Parameters.AddWithValue("$q", "%" + f.Search.Trim() + "%");
        }
        if (f.From is not null) { where.Add("QuoteDate >= $from"); cmd.Parameters.AddWithValue("$from", f.From.Value.ToString("yyyy-MM-dd")); }
        if (f.To is not null) { where.Add("QuoteDate <= $to"); cmd.Parameters.AddWithValue("$to", f.To.Value.ToString("yyyy-MM-dd")); }
        cmd.CommandText = $"SELECT {QuoteCols} FROM Quotes" +
            (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "") +
            " ORDER BY QuoteDate DESC, Id DESC;";
        var list = new List<Quote>();
        using (var r = cmd.ExecuteReader())
            while (r.Read()) list.Add(ReadQuote(r));
        // Tự chuyển Hết hạn khi mở màn (như GetQuote).
        foreach (var q in list) ExpireIfNeeded(q);
        return list;
    }

    /// <summary>V2-2: dòng nhật ký S11 — "Đã gửi X · Khách duyệt Y · Tỉ lệ thắng Z%"
    /// (X = số báo giá đã gửi ít nhất 1 lần: Đã gửi + Duyệt + Từ chối + Hết hạn;
    /// Y = số Duyệt; Z = Y/X, 0% khi chưa gửi báo giá nào).</summary>
    public (int Sent, int Approved, int WinRate) Summary()
    {
        var all = ListQuotes(QuoteFilter.Default);
        var sent = all.Count(q => q.Status is QuoteStatus.DaGui or QuoteStatus.Duyet or QuoteStatus.TuChoi or QuoteStatus.HetHan);
        var approved = all.Count(q => q.Status == QuoteStatus.Duyet);
        return (sent, approved, sent == 0 ? 0 : (int)Math.Round(100.0 * approved / sent));
    }

    public List<QuoteGroup> ListGroups(long quoteId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, QuoteId, Name, Step, [Order] FROM QuoteGroups WHERE QuoteId=$q ORDER BY [Order], Id;";
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        var list = new List<QuoteGroup>();
        while (r.Read()) list.Add(new QuoteGroup
        {
            Id = r.GetInt64(0),
            QuoteId = r.GetInt64(1),
            Name = r.GetString(2),
            Step = (TemplateStep)r.GetInt32(3),
            Order = r.GetInt32(4)
        });
        return list;
    }

    public QuoteGroup? GetGroup(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, QuoteId, Name, Step, [Order] FROM QuoteGroups WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new QuoteGroup { Id = r.GetInt64(0), QuoteId = r.GetInt64(1), Name = r.GetString(2), Step = (TemplateStep)r.GetInt32(3), Order = r.GetInt32(4) };
    }

    public List<QuoteItem> ListItems(long quoteId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order] FROM QuoteItems WHERE QuoteId=$q ORDER BY GroupId, [Order], Id;";
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        var list = new List<QuoteItem>();
        while (r.Read()) list.Add(new QuoteItem
        {
            Id = r.GetInt64(0),
            QuoteId = r.GetInt64(1),
            GroupId = r.GetInt64(2),
            Description = r.GetString(3),
            Quantity = r.GetDouble(4),
            Unit = r.GetString(5),
            UnitPrice = r.GetInt64(6),
            Type = (QuoteItemType)r.GetInt32(7),
            Order = r.GetInt32(8)
        });
        return list;
    }

    public QuoteItem? GetItem(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order] FROM QuoteItems WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new QuoteItem
        {
            Id = r.GetInt64(0),
            QuoteId = r.GetInt64(1),
            GroupId = r.GetInt64(2),
            Description = r.GetString(3),
            Quantity = r.GetDouble(4),
            Unit = r.GetString(5),
            UnitPrice = r.GetInt64(6),
            Type = (QuoteItemType)r.GetInt32(7),
            Order = r.GetInt32(8)
        };
    }

    public List<QuoteStatusHistory> ListHistory(long quoteId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, QuoteId, FromStatus, ToStatus, ChangedById, ChangedAtUtc, Reason FROM QuoteStatusHistory WHERE QuoteId=$q ORDER BY ChangedAtUtc, Id;";
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        var list = new List<QuoteStatusHistory>();
        while (r.Read()) list.Add(new QuoteStatusHistory
        {
            Id = r.GetInt64(0),
            QuoteId = r.GetInt64(1),
            FromStatus = (QuoteStatus)r.GetInt32(2),
            ToStatus = (QuoteStatus)r.GetInt32(3),
            ChangedById = r.GetInt64(4),
            ChangedAtUtc = DateTime.Parse(r.GetString(5)),
            Reason = r.GetString(6)
        });
        return list;
    }

    /// <summary>N6 (V2-13): ngày gửi lần đầu — lần đầu tiên đổi trạng thái Nháp→Đã gửi
    /// trong QuoteStatusHistory (ChangedAtUtc → giờ địa phương → ngày). Thu hồi rồi
    /// gửi lại vẫn lấy lần gửi đầu. Chưa gửi (không có dòng Nháp→Đã gửi) thì null.</summary>
    public DateOnly? GetSentDate(long quoteId)
    {
        var first = ListHistory(quoteId)
            .FirstOrDefault(h => h.FromStatus == QuoteStatus.Nhap && h.ToStatus == QuoteStatus.DaGui);
        if (first is null) return null;
        var utc = first.ChangedAtUtc.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(first.ChangedAtUtc, DateTimeKind.Utc)
            : first.ChangedAtUtc;
        return DateOnly.FromDateTime(utc.ToLocalTime());
    }

    public Deal? GetDeal(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, CustomerName, CustomerPhone, CustomerAddress, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc FROM Deals WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Deal
        {
            Id = r.GetInt64(0),
            CustomerName = r.GetString(1),
            CustomerPhone = r.GetString(2),
            CustomerAddress = r.GetString(3),
            ProjectName = r.GetString(4),
            Stage = (DealStage)r.GetInt32(5),
            StageChangedAtUtc = DateTime.Parse(r.GetString(6)),
            CreatedAtUtc = DateTime.Parse(r.GetString(7))
        };
    }

    /// <summary>Báo giá mới nhất của 1 thương vụ (để hiện giá trị + chip trạng thái trên thẻ pipeline).
    /// Nhân bản báo giá giữ cùng DealId nên 1 thương vụ có thể có nhiều báo giá — lấy mới nhất.</summary>
    public Quote? GetDealQuote(long dealId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {QuoteCols} FROM Quotes WHERE DealId=$d ORDER BY Id DESC LIMIT 1;";
        cmd.Parameters.AddWithValue("$d", dealId);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        var q = ReadQuote(r);
        ExpireIfNeeded(q);
        return q;
    }

    public List<(Deal Deal, Quote? LatestQuote, int DaysInStage)> ListDeals(DealFilter f)
    {
        using var cmd = _db.Conn.CreateCommand();
        var where = new List<string>();
        if (f.Stage is not null) { where.Add("Stage = $s"); cmd.Parameters.AddWithValue("$s", (int)f.Stage.Value); }
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            where.Add("(CustomerName LIKE $q COLLATE NOCASE OR ProjectName LIKE $q COLLATE NOCASE)");
            cmd.Parameters.AddWithValue("$q", "%" + f.Search.Trim() + "%");
        }
        cmd.CommandText = "SELECT Id, CustomerName, CustomerPhone, CustomerAddress, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc FROM Deals" +
            (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "") +
            " ORDER BY CreatedAtUtc DESC, Id DESC;";
        var deals = new List<Deal>();
        using (var r = cmd.ExecuteReader())
            while (r.Read()) deals.Add(new Deal
            {
                Id = r.GetInt64(0),
                CustomerName = r.GetString(1),
                CustomerPhone = r.GetString(2),
                CustomerAddress = r.GetString(3),
                ProjectName = r.GetString(4),
                Stage = (DealStage)r.GetInt32(5),
                StageChangedAtUtc = DateTime.Parse(r.GetString(6)),
                CreatedAtUtc = DateTime.Parse(r.GetString(7))
            });
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return deals.Select(d => (d, GetDealQuote(d.Id),
            Math.Max(0, today.DayNumber - DateOnly.FromDateTime(d.StageChangedAtUtc).DayNumber))).ToList();
    }

    /// <summary>Tính tổng tiền báo giá (tạm tính → chiết khấu → VAT → tổng cộng).
    /// Chiết khấu: ưu tiên DiscountAmount đã lưu; nếu chỉ có % thì tính từ tạm tính.</summary>
    public QuoteTotals ComputeTotals(long quoteId)
    {
        var q = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        var groups = ListGroups(quoteId);
        var items = ListItems(quoteId);
        var groupTotals = groups.Select(g =>
        {
            var gi = items.Where(i => i.GroupId == g.Id).ToList();
            return new GroupTotal(g.Id, g.Name,
                gi.Where(i => i.Type == QuoteItemType.VatLieu).Sum(i => i.Amount),
                gi.Where(i => i.Type == QuoteItemType.NhanCong).Sum(i => i.Amount));
        }).ToList();
        var subtotal = groupTotals.Sum(g => g.Total);
        var discount = q.DiscountAmount ?? (q.DiscountPercent.HasValue
            ? (long)Math.Round(subtotal * q.DiscountPercent.Value / 100.0) : 0);
        discount = Math.Clamp(discount, 0, subtotal);
        var afterDiscount = subtotal - discount;
        var vat = (long)Math.Round(afterDiscount * q.VatPercent / 100.0);
        return new QuoteTotals(subtotal, discount, vat, afterDiscount + vat, groupTotals);
    }

    public QuoteDetail GetQuoteDetail(long quoteId)
    {
        var q = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        var deal = GetDeal(q.DealId) ?? throw new RuleException("Thương vụ không tồn tại.");
        return new QuoteDetail(q, ListGroups(quoteId), ListItems(quoteId),
            ComputeTotals(quoteId), ListHistory(quoteId), deal);
    }

    // ---------- Tạo / sửa (chỉ Nháp — đã gửi thì khóa sửa, muốn sửa phải Thu hồi) ----------

    /// <summary>Tạo báo giá mới = tạo 1 thương vụ ở giai đoạn Tư vấn + 1 báo giá Nháp,
    /// trong 1 transaction. VAT mặc định 10%, hiệu lực 30 ngày, đặt cọc 50%.</summary>
    public Quote CreateQuote(string customerName, string customerPhone, string customerAddress, string projectName)
    {
        RequireManager();
        if (string.IsNullOrWhiteSpace(customerName)) throw new RuleException("Tên khách hàng không được để trống.");
        if (string.IsNullOrWhiteSpace(projectName)) throw new RuleException("Tên công trình không được để trống.");
        var now = DateTime.UtcNow.ToString("o");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        using var tx = _db.Conn.BeginTransaction();
        long dealId;
        using (var ins = _db.Conn.CreateCommand())
        {
            ins.Transaction = tx;
            ins.CommandText = """
                INSERT INTO Deals (CustomerName, CustomerPhone, CustomerAddress, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc)
                VALUES ($n, $p, $a, $pj, 0, $now, $now); SELECT last_insert_rowid();
                """;
            ins.Parameters.AddWithValue("$n", customerName.Trim());
            ins.Parameters.AddWithValue("$p", customerPhone.Trim());
            ins.Parameters.AddWithValue("$a", customerAddress.Trim());
            ins.Parameters.AddWithValue("$pj", projectName.Trim());
            ins.Parameters.AddWithValue("$now", now);
            dealId = (long)ins.ExecuteScalar()!;
        }
        var code = NextQuoteCode();
        long quoteId;
        using (var ins = _db.Conn.CreateCommand())
        {
            ins.Transaction = tx;
            ins.CommandText = """
                INSERT INTO Quotes (Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                    QuoteDate, ValidDays, VatPercent, DepositPercent, TermsText, Exclusions, ExtraUnitPriceNote,
                    Status, CreatedById, CreatedAtUtc, UpdatedAtUtc)
                VALUES ($c, $d, $n, $p, $a, $pj, $qd, 30, 10, 50, $terms, '', '', 0, $by, $now, $now);
                SELECT last_insert_rowid();
                """;
            ins.Parameters.AddWithValue("$c", code);
            ins.Parameters.AddWithValue("$d", dealId);
            ins.Parameters.AddWithValue("$n", customerName.Trim());
            ins.Parameters.AddWithValue("$p", customerPhone.Trim());
            ins.Parameters.AddWithValue("$a", customerAddress.Trim());
            ins.Parameters.AddWithValue("$pj", projectName.Trim());
            ins.Parameters.AddWithValue("$qd", today.ToString("yyyy-MM-dd"));
            ins.Parameters.AddWithValue("$terms", DefaultTermsText);
            ins.Parameters.AddWithValue("$by", _svc.CurrentUser.Id);
            ins.Parameters.AddWithValue("$now", now);
            quoteId = (long)ins.ExecuteScalar()!;
        }
        tx.Commit();
        Audit(null, "tạo báo giá", $"{code} — {customerName.Trim()} / {projectName.Trim()}");
        return GetQuote(quoteId)!;
    }

    private Quote RequireDraft(long quoteId)
    {
        var q = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (q.Status != QuoteStatus.Nhap)
            throw new RuleException("Báo giá đã gửi thì khóa sửa — muốn sửa thì Thu hồi về nháp trước.");
        return q;
    }

    /// <summary>Tự động lưu nháp: mỗi lần sửa trong S12 gọi 1 lần là lưu ngay, không có nút "Lưu".
    /// Chiết khấu: giao diện truyền đúng 1 bên đã sửa (bên kia null) — service tự tính bên còn lại
    /// từ tạm tính hiện tại; truyền cả 2 null thì xóa chiết khấu.</summary>
    public Quote UpdateQuote(long quoteId, string customerName, string customerPhone, string customerAddress,
        string projectName, DateOnly quoteDate, int validDays, double vatPercent, double depositPercent,
        double? discountPercent, long? discountAmount, string termsText, string exclusions, string extraUnitPriceNote)
    {
        RequireManager();
        var q = RequireDraft(quoteId);
        if (string.IsNullOrWhiteSpace(customerName)) throw new RuleException("Tên khách hàng không được để trống.");
        if (string.IsNullOrWhiteSpace(projectName)) throw new RuleException("Tên công trình không được để trống.");
        if (validDays <= 0) throw new RuleException("Hiệu lực báo giá phải lớn hơn 0 ngày.");
        if (vatPercent < 0 || vatPercent > 100) throw new RuleException("% VAT phải từ 0 đến 100.");
        if (depositPercent < 0 || depositPercent > 100) throw new RuleException("% đặt cọc phải từ 0 đến 100.");
        if (discountPercent is not null && (discountPercent < 0 || discountPercent > 100))
            throw new RuleException("% chiết khấu phải từ 0 đến 100.");
        if (discountAmount is not null && discountAmount < 0)
            throw new RuleException("Số tiền chiết khấu không được âm.");
        var subtotal = ComputeTotals(quoteId).Subtotal;
        long? finalAmount = null;
        double? finalPercent = null;
        if (discountPercent.HasValue)
        {
            finalPercent = discountPercent.Value;
            finalAmount = (long)Math.Round(subtotal * discountPercent.Value / 100.0);
        }
        else if (discountAmount.HasValue)
        {
            finalAmount = Math.Min(discountAmount.Value, subtotal);
            finalPercent = subtotal > 0 ? Math.Round(100.0 * finalAmount.Value / subtotal, 2) : 0;
        }
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            UPDATE Quotes SET CustomerName=$n, CustomerPhone=$p, CustomerAddress=$a, ProjectName=$pj,
                QuoteDate=$qd, ValidDays=$vd, VatPercent=$vat, DepositPercent=$dep,
                DiscountPercent=$dp, DiscountAmount=$da, TermsText=$terms, Exclusions=$ex,
                ExtraUnitPriceNote=$extra, UpdatedAtUtc=$now WHERE Id=$id;
            """;
        cmd.Parameters.AddWithValue("$n", customerName.Trim());
        cmd.Parameters.AddWithValue("$p", customerPhone.Trim());
        cmd.Parameters.AddWithValue("$a", customerAddress.Trim());
        cmd.Parameters.AddWithValue("$pj", projectName.Trim());
        cmd.Parameters.AddWithValue("$qd", quoteDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$vd", validDays);
        cmd.Parameters.AddWithValue("$vat", vatPercent);
        cmd.Parameters.AddWithValue("$dep", depositPercent);
        cmd.Parameters.AddWithValue("$dp", (object?)finalPercent ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$da", (object?)finalAmount ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$terms", termsText.Trim());
        cmd.Parameters.AddWithValue("$ex", exclusions.Trim());
        cmd.Parameters.AddWithValue("$extra", extraUnitPriceNote.Trim());
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$id", quoteId);
        cmd.ExecuteNonQuery();
        // Thương vụ gương theo báo giá mới nhất của nó (khách/công trình đổi thì pipeline đổi theo).
        if (GetDealQuote(q.DealId)?.Id == quoteId)
        {
            using var du = _db.Conn.CreateCommand();
            du.CommandText = "UPDATE Deals SET CustomerName=$n, CustomerPhone=$p, CustomerAddress=$a, ProjectName=$pj WHERE Id=$d;";
            du.Parameters.AddWithValue("$n", customerName.Trim());
            du.Parameters.AddWithValue("$p", customerPhone.Trim());
            du.Parameters.AddWithValue("$a", customerAddress.Trim());
            du.Parameters.AddWithValue("$pj", projectName.Trim());
            du.Parameters.AddWithValue("$d", q.DealId);
            du.ExecuteNonQuery();
        }
        return GetQuote(quoteId)!;
    }

    public QuoteGroup AddGroup(long quoteId, string name, TemplateStep step = TemplateStep.LapDat)
    {
        RequireManager();
        var q = RequireDraft(quoteId);
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên nhóm không được để trống.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(MAX([Order]), -1) + 1 FROM QuoteGroups WHERE QuoteId=$q;";
        cmd.Parameters.AddWithValue("$q", quoteId);
        var order = Convert.ToInt32(cmd.ExecuteScalar());
        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order]) VALUES ($q, $n, $s, $o); SELECT last_insert_rowid();";
        ins.Parameters.AddWithValue("$q", quoteId);
        ins.Parameters.AddWithValue("$n", name.Trim());
        ins.Parameters.AddWithValue("$s", (int)step);
        ins.Parameters.AddWithValue("$o", order);
        var id = (long)ins.ExecuteScalar()!;
        Audit(null, "thêm nhóm báo giá", $"{q.Code} — {name.Trim()}");
        return GetGroup(id)!;
    }

    public void UpdateGroup(long groupId, string name, TemplateStep step)
    {
        RequireManager();
        var g = GetGroup(groupId) ?? throw new RuleException("Nhóm không tồn tại.");
        RequireDraft(g.QuoteId);
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên nhóm không được để trống.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE QuoteGroups SET Name=$n, Step=$s WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$n", name.Trim());
        cmd.Parameters.AddWithValue("$s", (int)step);
        cmd.Parameters.AddWithValue("$id", groupId);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Xóa nhóm: xóa luôn hạng mục trong nhóm + dòng BOM gắn vào hạng mục đó (1 transaction).
    /// Không xóa được nhóm là nhóm duy nhất còn hạng mục? — không chặn, cho xóa hết (báo giá rỗng vẫn là nháp hợp lệ).</summary>
    public void DeleteGroup(long groupId)
    {
        RequireManager();
        var g = GetGroup(groupId) ?? throw new RuleException("Nhóm không tồn tại.");
        RequireDraft(g.QuoteId);
        using var tx = _db.Conn.BeginTransaction();
        using (var del = _db.Conn.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM BomLines WHERE QuoteItemId IN (SELECT Id FROM QuoteItems WHERE GroupId=$g);";
            del.Parameters.AddWithValue("$g", groupId);
            del.ExecuteNonQuery();
        }
        using (var del = _db.Conn.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM QuoteItems WHERE GroupId=$g;";
            del.Parameters.AddWithValue("$g", groupId);
            del.ExecuteNonQuery();
        }
        using (var del = _db.Conn.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM QuoteGroups WHERE Id=$g;";
            del.Parameters.AddWithValue("$g", groupId);
            del.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public QuoteItem AddItem(long quoteId, long groupId, string description, double quantity,
        string unit, long unitPrice, QuoteItemType type)
    {
        RequireManager();
        var q = RequireDraft(quoteId);
        var g = GetGroup(groupId) ?? throw new RuleException("Nhóm không tồn tại.");
        if (g.QuoteId != quoteId) throw new RuleException("Nhóm không thuộc báo giá này.");
        if (string.IsNullOrWhiteSpace(description)) throw new RuleException("Mô tả hạng mục không được để trống.");
        if (quantity <= 0) throw new RuleException("Số lượng hạng mục phải lớn hơn 0.");
        if (unitPrice < 0) throw new RuleException("Đơn giá không được âm.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(MAX([Order]), -1) + 1 FROM QuoteItems WHERE GroupId=$g;";
        cmd.Parameters.AddWithValue("$g", groupId);
        var order = Convert.ToInt32(cmd.ExecuteScalar());
        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = """
            INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order])
            VALUES ($q, $g, $d, $qty, $u, $p, $t, $o); SELECT last_insert_rowid();
            """;
        ins.Parameters.AddWithValue("$q", quoteId);
        ins.Parameters.AddWithValue("$g", groupId);
        ins.Parameters.AddWithValue("$d", description.Trim());
        ins.Parameters.AddWithValue("$qty", quantity);
        ins.Parameters.AddWithValue("$u", unit.Trim());
        ins.Parameters.AddWithValue("$p", unitPrice);
        ins.Parameters.AddWithValue("$t", (int)type);
        ins.Parameters.AddWithValue("$o", order);
        var id = (long)ins.ExecuteScalar()!;
        Audit(null, "thêm hạng mục báo giá", $"{q.Code} — {description.Trim()}");
        return GetItem(id)!;
    }

    public void UpdateItem(long itemId, string description, double quantity, string unit, long unitPrice, QuoteItemType type)
    {
        RequireManager();
        var it = GetItem(itemId) ?? throw new RuleException("Hạng mục không tồn tại.");
        RequireDraft(it.QuoteId);
        if (string.IsNullOrWhiteSpace(description)) throw new RuleException("Mô tả hạng mục không được để trống.");
        if (quantity <= 0) throw new RuleException("Số lượng hạng mục phải lớn hơn 0.");
        if (unitPrice < 0) throw new RuleException("Đơn giá không được âm.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE QuoteItems SET Description=$d, Quantity=$qty, Unit=$u, UnitPrice=$p, Type=$t WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$d", description.Trim());
        cmd.Parameters.AddWithValue("$qty", quantity);
        cmd.Parameters.AddWithValue("$u", unit.Trim());
        cmd.Parameters.AddWithValue("$p", unitPrice);
        cmd.Parameters.AddWithValue("$t", (int)type);
        cmd.Parameters.AddWithValue("$id", itemId);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Xóa hạng mục: xóa luôn dòng BOM gắn vào hạng mục đó (1 transaction).</summary>
    public void DeleteItem(long itemId)
    {
        RequireManager();
        var it = GetItem(itemId) ?? throw new RuleException("Hạng mục không tồn tại.");
        RequireDraft(it.QuoteId);
        using var tx = _db.Conn.BeginTransaction();
        using (var del = _db.Conn.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM BomLines WHERE QuoteItemId=$i;";
            del.Parameters.AddWithValue("$i", itemId);
            del.ExecuteNonQuery();
        }
        using (var del = _db.Conn.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM QuoteItems WHERE Id=$i;";
            del.Parameters.AddWithValue("$i", itemId);
            del.ExecuteNonQuery();
        }
        tx.Commit();
    }

    /// <summary>Đổi thứ tự dòng trong nhóm (kéo-thả ở S12): đổi Order với dòng kề trên/dưới.</summary>
    public void MoveItem(long itemId, bool up)
    {
        RequireManager();
        var it = GetItem(itemId) ?? throw new RuleException("Hạng mục không tồn tại.");
        RequireDraft(it.QuoteId);
        var items = ListItems(it.QuoteId).Where(i => i.GroupId == it.GroupId).OrderBy(i => i.Order).ThenBy(i => i.Id).ToList();
        var idx = items.FindIndex(i => i.Id == itemId);
        var swap = up ? idx - 1 : idx + 1;
        if (idx < 0 || swap < 0 || swap >= items.Count) return; // Đã ở đầu/cuối — không làm gì.
        using var tx = _db.Conn.BeginTransaction();
        using (var upd = _db.Conn.CreateCommand())
        {
            upd.Transaction = tx;
            upd.CommandText = "UPDATE QuoteItems SET [Order]=$o WHERE Id=$id;";
            upd.Parameters.AddWithValue("$o", items[swap].Order);
            upd.Parameters.AddWithValue("$id", itemId);
            upd.ExecuteNonQuery();
        }
        using (var upd = _db.Conn.CreateCommand())
        {
            upd.Transaction = tx;
            upd.CommandText = "UPDATE QuoteItems SET [Order]=$o WHERE Id=$id;";
            upd.Parameters.AddWithValue("$o", it.Order);
            upd.Parameters.AddWithValue("$id", items[swap].Id);
            upd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    // ---------- Luồng trạng thái ----------

    private void ChangeStatus(Quote q, QuoteStatus to, string reason)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Quotes SET Status=$s, UpdatedAtUtc=$now WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$s", (int)to);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$id", q.Id);
        cmd.ExecuteNonQuery();
        InsertHistory(q.Id, q.Status, to, reason);
        Audit(null, "đổi trạng thái báo giá", $"{q.Code}: {QuoteStatusNames.NameOf(q.Status)} → {QuoteStatusNames.NameOf(to)}" +
            (string.IsNullOrWhiteSpace(reason) ? "" : $" — {reason.Trim()}"));
    }

    private void MoveDealTo(long dealId, DealStage stage)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Deals SET Stage=$s, StageChangedAtUtc=$now WHERE Id=$d;";
        cmd.Parameters.AddWithValue("$s", (int)stage);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$d", dealId);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Nháp → Đã gửi. Gửi xong khóa sửa hạng mục/tổng tiền (chỉ sửa được ghi chú —
    /// ở đây là điều khoản/exclusions vẫn sửa được? KHÔNG: đã gửi thì khóa toàn bộ form,
    /// chỉ còn nút Thu hồi/Xuất PDF/Nhân bản). Thương vụ tự sang cột "Báo giá".</summary>
    public Quote SendQuote(long quoteId)
    {
        RequireManager();
        var q = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (q.Status != QuoteStatus.Nhap) throw new RuleException("Chỉ báo giá Nháp mới gửi được.");
        if (ListItems(quoteId).Count == 0)
            throw new RuleException("Báo giá chưa có hạng mục nào — thêm hạng mục rồi gửi.");
        ChangeStatus(q, QuoteStatus.DaGui, "");
        MoveDealTo(q.DealId, DealStage.BaoGia);
        return GetQuote(quoteId)!;
    }

    /// <summary>Đã gửi → Nháp (lý do bắt buộc, 1 dòng). Thương vụ về lại cột "Tư vấn"
    /// (giai đoạn trước khi gửi) để pipeline phản ánh đúng.</summary>
    public Quote RecallQuote(long quoteId, string reason)
    {
        RequireManager();
        var q = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (q.Status != QuoteStatus.DaGui) throw new RuleException("Chỉ báo giá Đã gửi mới thu hồi về nháp được.");
        if (string.IsNullOrWhiteSpace(reason)) throw new RuleException("Thu hồi về nháp phải nhập lý do.");
        ChangeStatus(q, QuoteStatus.Nhap, reason);
        MoveDealTo(q.DealId, DealStage.TuVan);
        return GetQuote(quoteId)!;
    }

    /// <summary>Đã gửi → Khách duyệt (quản lý bấm khi khách đồng ý). Thương vụ tự sang cột "Ký hợp đồng".</summary>
    public Quote MarkApproved(long quoteId)
    {
        RequireManager();
        var q = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (q.Status != QuoteStatus.DaGui) throw new RuleException("Chỉ báo giá Đã gửi mới ghi nhận khách duyệt được.");
        ChangeStatus(q, QuoteStatus.Duyet, "");
        MoveDealTo(q.DealId, DealStage.KyHopDong);
        return GetQuote(quoteId)!;
    }

    /// <summary>Đã gửi → Từ chối (lý do bắt buộc, 1 dòng). Thương vụ giữ nguyên giai đoạn.</summary>
    public Quote MarkRejected(long quoteId, string reason)
    {
        RequireManager();
        var q = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (q.Status != QuoteStatus.DaGui) throw new RuleException("Chỉ báo giá Đã gửi mới ghi nhận khách từ chối được.");
        if (string.IsNullOrWhiteSpace(reason)) throw new RuleException("Khách từ chối phải nhập lý do.");
        ChangeStatus(q, QuoteStatus.TuChoi, reason);
        return GetQuote(quoteId)!;
    }

    /// <summary>Nhân bản báo giá sang nháp mới sao y nội dung (nhóm + hạng mục + điều khoản),
    /// mã mới, cùng thương vụ (cùng 1 cơ hội bán hàng — thẻ pipeline hiện báo giá mới nhất).
    /// Hết hạn thì nhân bản sang nháp mới để báo giá lại, không sửa trực tiếp báo giá đã hết hạn.</summary>
    public Quote DuplicateQuote(long quoteId)
    {
        RequireManager();
        var src = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        var now = DateTime.UtcNow.ToString("o");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        using var tx = _db.Conn.BeginTransaction();
        var code = NextQuoteCode();
        long newId;
        using (var ins = _db.Conn.CreateCommand())
        {
            ins.Transaction = tx;
            ins.CommandText = """
                INSERT INTO Quotes (Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                    QuoteDate, ValidDays, VatPercent, DepositPercent, TermsText, Exclusions, ExtraUnitPriceNote,
                    Status, CreatedById, CreatedAtUtc, UpdatedAtUtc)
                VALUES ($c, $d, $n, $p, $a, $pj, $qd, $vd, $vat, $dep, $terms, $ex, $extra, 0, $by, $now, $now);
                SELECT last_insert_rowid();
                """;
            ins.Parameters.AddWithValue("$c", code);
            ins.Parameters.AddWithValue("$d", src.DealId);
            ins.Parameters.AddWithValue("$n", src.CustomerName);
            ins.Parameters.AddWithValue("$p", src.CustomerPhone);
            ins.Parameters.AddWithValue("$a", src.CustomerAddress);
            ins.Parameters.AddWithValue("$pj", src.ProjectName);
            ins.Parameters.AddWithValue("$qd", today.ToString("yyyy-MM-dd"));
            ins.Parameters.AddWithValue("$vd", src.ValidDays);
            ins.Parameters.AddWithValue("$vat", src.VatPercent);
            ins.Parameters.AddWithValue("$dep", src.DepositPercent);
            ins.Parameters.AddWithValue("$terms", src.TermsText);
            ins.Parameters.AddWithValue("$ex", src.Exclusions);
            ins.Parameters.AddWithValue("$extra", src.ExtraUnitPriceNote);
            ins.Parameters.AddWithValue("$by", _svc.CurrentUser.Id);
            ins.Parameters.AddWithValue("$now", now);
            newId = (long)ins.ExecuteScalar()!;
        }
        // Q1 (quyết Giám đốc 08/12): nhân bản sao y cả BOM — "sao y nội dung" gồm cả BOM
        // (nhân bản là để khỏi nhập lại, mà BOM là phần nhập lâu nhất). Ánh xạ lại theo
        // hạng mục mới của bản nhân bản; bản nhân bản là Nháp nên BOM sao y sửa được.
        var itemMap = new Dictionary<long, long>();
        foreach (var g in ListGroups(quoteId))
        {
            long newGroupId;
            using (var ins = _db.Conn.CreateCommand())
            {
                ins.Transaction = tx;
                ins.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order]) VALUES ($q, $n, $s, $o); SELECT last_insert_rowid();";
                ins.Parameters.AddWithValue("$q", newId);
                ins.Parameters.AddWithValue("$n", g.Name);
                ins.Parameters.AddWithValue("$s", (int)g.Step);
                ins.Parameters.AddWithValue("$o", g.Order);
                newGroupId = (long)ins.ExecuteScalar()!;
            }
            foreach (var it in ListItems(quoteId).Where(i => i.GroupId == g.Id))
            {
                using var ins = _db.Conn.CreateCommand();
                ins.Transaction = tx;
                ins.CommandText = """
                    INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order])
                    VALUES ($q, $g, $d, $qty, $u, $p, $t, $o);
                    SELECT last_insert_rowid();
                    """;
                ins.Parameters.AddWithValue("$q", newId);
                ins.Parameters.AddWithValue("$g", newGroupId);
                ins.Parameters.AddWithValue("$d", it.Description);
                ins.Parameters.AddWithValue("$qty", it.Quantity);
                ins.Parameters.AddWithValue("$u", it.Unit);
                ins.Parameters.AddWithValue("$p", it.UnitPrice);
                ins.Parameters.AddWithValue("$t", (int)it.Type);
                ins.Parameters.AddWithValue("$o", it.Order);
                itemMap[it.Id] = (long)ins.ExecuteScalar()!;
            }
        }
        var bomCount = 0;
        foreach (var line in _bom.ListBomLines(quoteId))
        {
            // Không xảy ra trong thực tế: DeleteItem xóa kèm dòng BOM gắn vào.
            if (!itemMap.TryGetValue(line.QuoteItemId, out var newItemId)) continue;
            using var ins = _db.Conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = """
                INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice)
                VALUES ($q, $i, $m, $qty, $wp, $u, $p);
                """;
            ins.Parameters.AddWithValue("$q", newId);
            ins.Parameters.AddWithValue("$i", newItemId);
            ins.Parameters.AddWithValue("$m", line.MaterialId);
            ins.Parameters.AddWithValue("$qty", line.NetQty);
            ins.Parameters.AddWithValue("$wp", line.WastePercent);
            ins.Parameters.AddWithValue("$u", line.Unit);
            ins.Parameters.AddWithValue("$p", line.UnitPrice);
            ins.ExecuteNonQuery();
            bomCount++;
        }
        tx.Commit();
        Audit(null, "nhân bản báo giá", $"{src.Code} → {code} (sao y {bomCount} dòng BOM)");
        return GetQuote(newId)!;
    }

    /// <summary>Kéo-thả thẻ thương vụ sang cột khác (như kéo-thả thẻ Kanban V1).
    /// Mọi giai đoạn đều đổi được bằng kéo-thả (kể cả "Bàn giao" — kéo sang khi đã bàn giao xong,
    /// app không tự đoán). Đổi giai đoạn tự động (gửi/duyệt) không đi qua hàm này.</summary>
    public void MoveDealStage(long dealId, DealStage stage)
    {
        RequireManager();
        var d = GetDeal(dealId) ?? throw new RuleException("Thương vụ không tồn tại.");
        if (d.Stage == stage) return;
        MoveDealTo(dealId, stage);
        Audit(null, "đổi giai đoạn thương vụ", $"{d.CustomerName} / {d.ProjectName}: {DealStageNames.NameOf(d.Stage)} → {DealStageNames.NameOf(stage)}");
    }

    // ---------- Tạo dự án từ báo giá đã duyệt (V2-4) ----------

    /// <summary>Xem trước tạo dự án (để hộp xác nhận liệt kê đúng số từ dữ liệu thật):
    /// N việc (1 việc/nhóm) + M phiếu xuất (vật tư đủ tồn) + K vật tư thiếu → Cần mua.
    /// Gom theo mã vật tư: tổng định mức cần − tồn kho.</summary>
    public ProjectCreationPreview PreviewProjectCreation(long quoteId)
    {
        var q = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        var groups = ListGroups(quoteId);
        var materials = new List<(string, string, double, double, bool)>();
        var slipCount = 0;
        var needCount = 0;
        foreach (var (materialId, required) in _bom.AggregateRequired(quoteId))
        {
            var mat = _inv.GetMaterial(materialId);
            if (mat is null) continue; // Vật tư đã bị xóa khỏi danh mục sau khi lập BOM — bỏ qua dòng này.
            var stock = _inv.CurrentStock(materialId);
            var enough = stock >= required;
            if (enough) slipCount++; else needCount++;
            materials.Add((mat.Name, mat.Unit, required, stock, enough));
        }
        return new ProjectCreationPreview(groups.Count, slipCount, needCount, materials);
    }

    /// <summary>Tạo dự án từ báo giá Đã duyệt, trong 1 transaction: dự án + việc + phiếu xuất kho.
    /// Lỗi giữa chừng → rollback toàn bộ, không có dự án nửa vời. Tạo 1 lần duy nhất
    /// (đã có ProjectId thì chặn). Xong đặt Quote.ProjectId + trả tóm tắt.
    /// - 1 nhóm = 1 việc; tiêu đề việc = tên nhóm; giai đoạn = giai đoạn của nhóm (map TemplateStep→Stage);
    ///   người làm mặc định = quản lý đang tạo; vị trí = tên công trình; hạn xong mặc định = ngày tạo + 30 ngày
    ///   (quyết Giám đốc bổ sung 08/12 — khớp hiệu lực báo giá mặc định 30 ngày; quản lý sửa trong S4/Gantt).
    /// - Tự sinh phiếu XK từ BOM (gom theo mã vật tư): tồn đủ thì tạo phiếu XK gắn việc đầu tiên
    ///   dùng vật tư đó (người nhận mặc định: quản lý); tồn thiếu thì KHÔNG tạo phiếu cho vật tư đó
    ///   (không chặn cả đợt) và tạo đề xuất Thiếu với tổng nhu cầu theo BOM → Cần mua ở S8 tính
    ///   số còn thiếu = tổng cần − tồn (quy tắc mới V2).</summary>
    public ProjectCreationResult CreateProjectFromQuote(long quoteId)
    {
        RequireManager();
        var q = GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (q.Status != QuoteStatus.Duyet)
            throw new RuleException("Chỉ báo giá Đã duyệt mới tạo dự án được.");
        if (q.ProjectId is not null)
            throw new RuleException("Báo giá này đã tạo dự án rồi — bấm \"Xem dự án đã tạo\".");
        var groups = ListGroups(quoteId);
        if (groups.Count == 0)
            throw new RuleException("Báo giá chưa có nhóm hạng mục nào — thêm nhóm rồi tạo dự án.");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var due = today.AddDays(30);
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            var project = _svc.AddProjectTx(q.ProjectName, q.CustomerName, q.CustomerAddress, today, null, _svc.CurrentUser.Name, tx);
            // 1 nhóm = 1 việc. Ghi lại taskId từng nhóm để gắn phiếu xuất theo vật tư.
            var groupTaskIds = new Dictionary<long, long>();
            foreach (var g in groups)
            {
                var code = _svc.NextTaskCode();
                var taskId = _svc.AddTaskTx(g.Name, project.Id, q.ProjectName, _svc.CurrentUser.Id,
                    due, null, Priority.Thuong, TemplateSteps.ToStage(g.Step), "", null, null, tx, code);
                groupTaskIds[g.Id] = taskId;
            }
            // BOM gom theo vật tư: phiếu XK cho phần đủ tồn, đề xuất Thiếu cho phần còn thiếu.
            var slipCount = 0;
            var needCount = 0;
            foreach (var (materialId, required) in _bom.AggregateRequired(quoteId))
            {
                var mat = _inv.GetMaterial(materialId);
                if (mat is null) continue;
                var stock = mat.OpeningStock + SlipSumTx(tx, materialId);
                // Việc gắn phiếu/đề xuất: việc của nhóm chứa dòng BOM đầu tiên của vật tư này.
                var firstLine = _bom.ListBomLines(quoteId).FirstOrDefault(l => l.MaterialId == materialId);
                var taskId = firstLine is null ? groupTaskIds.Values.First()
                    : groupTaskIds.TryGetValue(_bom.GetItemGroupId(firstLine.QuoteItemId), out var gid) ? gid : groupTaskIds.Values.First();
                // groupTasks cũ key theo GroupId, còn taskId là Id việc — tra
                // trực tiếp bằng Id việc (sửa lỗi run #36: groupTasks[taskId]
                // ném KeyNotFoundException key '11' khi Id việc != Id nhóm,
                // làm cả CreateProjectFromQuote rollback).
                var task = _svc.GetTask(taskId)!;
                if (stock >= required)
                {
                    // V2-14-1: phiếu XK tự sinh từ V2-4 ghi QuoteId của báo giá.
                    _inv.CreateSlipTx(SlipType.Xuat, materialId, required, today, taskId,
                        _svc.CurrentUser.Id, "", null, $"Tự sinh từ báo giá {q.Code}", task, tx, q.Id);
                    slipCount++;
                }
                else
                {
                    // Đề xuất Thiếu ghi TỔNG NHU CẦU theo BOM (không phải số còn thiếu): ngữ nghĩa
                    // của ReportMaterial trong toàn app là "việc cần bao nhiêu" (V1.3-6) — Cần mua ở
                    // S8 tự tính số còn thiếu = tổng cần − tồn (quy tắc mới V2, quyết Giám đốc 08/12).
                    // Ghi số còn thiếu vào đây sẽ khiến Cần mua trừ tồn 2 lần (VD sơn cần 10,4 / tồn 4
                    // mà ghi 6,4 thì Cần mua chỉ hiện 2,4).
                    _svc.ReportMaterialTx(taskId, mat.Name, required, mat.Unit, shortage: true, tx);
                    needCount++;
                }
            }
            using (var upd = _db.Conn.CreateCommand())
            {
                upd.Transaction = tx;
                upd.CommandText = "UPDATE Quotes SET ProjectId=$p, UpdatedAtUtc=$now WHERE Id=$id;";
                upd.Parameters.AddWithValue("$p", project.Id);
                upd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
                upd.Parameters.AddWithValue("$id", quoteId);
                upd.ExecuteNonQuery();
            }
            _svc.AuditTx(tx, null, "tạo dự án từ báo giá",
                $"{q.Code} → {project.Code}: {groups.Count} việc + {slipCount} phiếu xuất · {needCount} vật tư cần mua");
            tx.Commit();
            return new ProjectCreationResult(project, groups.Count, slipCount, needCount);
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>Tồn tính trong transaction đang chạy (nhìn thấy cả phiếu vừa tạo trong cùng transaction).</summary>
    private double SlipSumTx(SqliteTransaction tx, long materialId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT COALESCE(SUM(CASE WHEN Type=0 THEN Quantity ELSE -Quantity END),0) FROM StockSlips WHERE MaterialId=$m;";
        cmd.Parameters.AddWithValue("$m", materialId);
        return Convert.ToDouble(cmd.ExecuteScalar());
    }
}
