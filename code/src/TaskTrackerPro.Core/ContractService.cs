using System.Globalization;
using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

/// <summary>
/// R16 — S14 Hợp đồng (spec V2.1 §C-S14/§D3, kế hoạch §2.15): tạo HĐ từ báo giá
/// Đã duyệt (lịch N đợt chuyển từ S12, mặc định 40/40/20 đọc từ S6), 1 báo giá →
/// tối đa 1 HĐ (mã HD-000001), ký (ngày ký + đính kèm ảnh/scan), hủy (chỉ khi
/// Chưa ký → giải phóng giữ chỗ), [Đã thu tiền] từng đợt, lịch sửa được từng đợt.
/// Dùng lại: QuoteService (tổng tiền + lịch S12), PaymentScheduleSettings (lịch
/// mặc định + validate + đợt cuối "Nghiệm thu"), ReservationService.TransferSource /
/// ReleaseBySourceTx (R12), NumberToVietnameseWords + ContractTemplatePreview
/// (soạn HĐ A4), ZaloService.ComposeFromTemplate (tin phụ lục duyệt, mẫu 4 — KHÔNG tự gửi).
/// </summary>
public sealed class ContractService
{
    private const long MaxAttachmentBytes = 1_048_576; // 1MB/ảnh — như ảnh tiến độ V1

    private readonly AppDb _db;

    public ContractService(AppDb db) => _db = db;

    // ---------- Tạo HĐ từ báo giá Đã duyệt ----------

    /// <summary>Tạo HĐ từ báo giá Đã duyệt: tổng = tổng cộng báo giá (VAT theo dòng),
    /// lịch N đợt chuyển từ S12 (giữ % + mốc + ngày dự kiến thu), chưa có lịch thì
    /// lịch mặc định S6 (40/40/20); giữ chỗ Báo giá → HĐ trong cùng transaction.
    /// 1 báo giá → tối đa 1 HĐ (kiểm ở service + UNIQUE QuoteId ở DB).
    /// Việc 130, vòng W1 (STD-G2): mã HD- sinh trong transaction + thử lại khi
    /// UNIQUE — xem <see cref="CodeGenerator.RetryOnCodeConflict{T}"/>.</summary>
    public Contract CreateFromQuote(User actor, long quoteId) =>
        CodeGenerator.RetryOnCodeConflict(() => CreateFromQuoteCore(actor, quoteId), "Contracts");

    private Contract CreateFromQuoteCore(User actor, long quoteId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ContractCreate);
        var quotes = new QuoteService(_db);
        var quote = quotes.GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (quote.Status != QuoteStatus.Duyet)
            throw new RuleException("Chỉ tạo được hợp đồng từ báo giá Đã duyệt.");
        using (var check = _db.Conn.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(*) FROM Contracts WHERE QuoteId = $q;";
            check.Parameters.AddWithValue("$q", quoteId);
            if ((long)check.ExecuteScalar()! > 0)
                throw new RuleException("Báo giá này đã có hợp đồng — 1 báo giá chỉ có tối đa 1 hợp đồng.");
        }

        var grandTotal = QuoteService.ComputeTotals(quote, quotes.ListItems(quoteId)).GrandTotal;
        var now = DateTime.UtcNow.ToString("o");
        using var tx = _db.Conn.BeginTransaction();
        // STD-G2: sinh mã trong transaction (đọc max đã commit tại thời điểm này).
        var code = CodeGenerator.NextCode(_db, tx, "Contracts", "HD");
        try
        {
            long contractId;
            using (var ins = _db.Conn.CreateCommand())
            {
                ins.Transaction = tx;
                ins.CommandText = """
                    INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc)
                    VALUES ($code, $q, $cu, $p, $t, 0, $u, $now); SELECT last_insert_rowid();
                    """;
                ins.Parameters.AddWithValue("$code", code);
                ins.Parameters.AddWithValue("$q", quoteId);
                ins.Parameters.AddWithValue("$cu", quote.CustomerName);
                ins.Parameters.AddWithValue("$p", quote.ProjectName);
                ins.Parameters.AddWithValue("$t", grandTotal);
                ins.Parameters.AddWithValue("$u", actor.Id);
                ins.Parameters.AddWithValue("$now", now);
                contractId = (long)ins.ExecuteScalar()!;
            }

            var stored = LoadStoredQuoteSchedule(tx, quoteId);
            if (stored.Count == 0)
            {
                var defaults = PaymentScheduleSettings.Parse(
                    _db.GetSetting(PaymentScheduleSettings.SettingsKey, ""));
                var amounts = QuoteService.InstallmentAmounts(grandTotal, defaults);
                for (var i = 0; i < defaults.Count; i++)
                    InsertInstallmentTx(tx, contractId, i, defaults[i].Percent, defaults[i].Milestone,
                        amounts[i], quote.QuoteDate.AddDays(30 * i));
            }
            else
            {
                using var move = _db.Conn.CreateCommand();
                move.Transaction = tx;
                move.CommandText = """
                    UPDATE PaymentInstallments SET ContractId = $c, QuoteId = NULL WHERE QuoteId = $q;
                    """;
                move.Parameters.AddWithValue("$c", contractId);
                move.Parameters.AddWithValue("$q", quoteId);
                move.ExecuteNonQuery();
            }

            new ReservationService(_db).TransferSource(tx,
                ReservationSource.BaoGia, quoteId, ReservationSource.HopDong, contractId);
            tx.Commit();
            return Get(contractId)!;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    // ---------- Đọc ----------

    public Contract? Get(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, Code, QuoteId, CustomerName, ProjectName, TotalValue, SignDate, Status, CancelReason, CreatedById, CreatedAtUtc
            FROM Contracts WHERE Id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadContract(r) : null;
    }

    public List<Contract> List()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, Code, QuoteId, CustomerName, ProjectName, TotalValue, SignDate, Status, CancelReason, CreatedById, CreatedAtUtc
            FROM Contracts ORDER BY Id;
            """;
        using var r = cmd.ExecuteReader();
        var list = new List<Contract>();
        while (r.Read()) list.Add(ReadContract(r));
        return list;
    }

    /// <summary>STD-G7 (việc 130 W2): báo giá đã có HĐ chưa — 1 câu SELECT 1 ...
    /// LIMIT 1, không đọc toàn bảng như <see cref="List"/> (đường cũ của
    /// <c>QuoteEditView.HasContract()</c>).</summary>
    public bool HasContractForQuote(long quoteId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT 1 FROM Contracts WHERE QuoteId = $q LIMIT 1;";
        cmd.Parameters.AddWithValue("$q", quoteId);
        return cmd.ExecuteScalar() is not null;
    }

    public List<PaymentInstallment> ListInstallments(long contractId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, ContractId, QuoteId, [Order], Percent, Milestone, Amount, DueDate, Status, PaidAtUtc, PaymentMethod
            FROM PaymentInstallments WHERE ContractId = $c ORDER BY [Order], Id;
            """;
        cmd.Parameters.AddWithValue("$c", contractId);
        using var r = cmd.ExecuteReader();
        var list = new List<PaymentInstallment>();
        while (r.Read()) list.Add(ReadInstallment(r));
        return list;
    }

    /// <summary>Số mã vật tư distinct đang giữ chỗ cho HĐ này (dòng "Vật tư đang giữ chỗ
    /// cho hợp đồng này: {N} mã" trên S14).</summary>
    public int ReservationMaterialCount(long contractId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT COUNT(DISTINCT MaterialId) FROM Reservations
            WHERE SourceType = 1 AND SourceId = $c;
            """;
        cmd.Parameters.AddWithValue("$c", contractId);
        return Convert.ToInt32(cmd.ExecuteScalar()!);
    }

    public List<Reservation> ListReservations(long contractId) =>
        new ReservationService(_db).ListBySource(ReservationSource.HopDong, contractId);

    // ---------- Lịch N đợt: validate + sửa từng đợt ----------

    /// <summary>Lỗi lịch (null = hợp lệ): tổng % phải = 100% + đợt cuối gắn mốc
    /// "Nghiệm thu". Lịch SAI vẫn lưu được (đang sửa) — chỉ chặn ký (nút "Đã ký" mờ).</summary>
    public string? ScheduleError(long contractId)
    {
        var drafts = ListInstallments(contractId)
            .Select(i => new PaymentInstallmentDraft(i.Percent, i.Milestone)).ToList();
        return PaymentScheduleSettings.Validate(drafts);
    }

    public bool CanSign(long contractId) => ScheduleError(contractId) is null;

    /// <summary>Sửa 1 đợt (chỉ khi HĐ Chưa ký + đợt chưa thu): % + mốc + ngày dự kiến
    /// thu; đợt cuối bắt buộc giữ mốc "Nghiệm thu"; tiền các đợt chia lại từ tổng.
    /// Việc 128 (STD-N1): chia lại tiền trong cùng transaction với câu UPDATE.</summary>
    public PaymentInstallment UpdateInstallment(User actor, long installmentId,
        double percent, string milestone, DateOnly dueDate)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ContractCreate);
        var (installment, contract) = LoadInstallmentWithContract(installmentId);
        if (contract.Status != ContractStatus.ChuaKy)
            throw new RuleException("Chỉ sửa được lịch thanh toán khi hợp đồng Chưa ký.");
        if (installment.Status != InstallmentStatus.ChuaThu)
            throw new RuleException("Đợt đã thu tiền thì không sửa được.");
        ValidateInstallmentInput(percent, milestone, dueDate);
        var installments = ListInstallments(contract.Id);
        if (installment.Order == installments.Max(i => i.Order)
            && !string.Equals(milestone.Trim(), PaymentScheduleSettings.FinalMilestone, StringComparison.Ordinal))
            throw new RuleException($"Đợt cuối phải gắn mốc “{PaymentScheduleSettings.FinalMilestone}”.");
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            using (var upd = _db.Conn.CreateCommand())
            {
                upd.Transaction = tx;
                upd.CommandText = """
                    UPDATE PaymentInstallments SET Percent = $p, Milestone = $m, DueDate = $d WHERE Id = $id;
                    """;
                upd.Parameters.AddWithValue("$p", percent);
                upd.Parameters.AddWithValue("$m", milestone.Trim());
                upd.Parameters.AddWithValue("$d", dueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                upd.Parameters.AddWithValue("$id", installmentId);
                upd.ExecuteNonQuery();
            }

            RecomputeAmountsTx(tx, contract.Id, contract.TotalValue);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }

        return ListInstallments(contract.Id).First(i => i.Id == installmentId);
    }

    /// <summary>Thêm 1 đợt trước đợt cuối (chỉ khi HĐ Chưa ký). Đợt mới không được
    /// mang mốc "Nghiệm thu" (mốc đó thuộc về đợt cuối). Việc 128 (STD-N1):
    /// chia lại tiền trong cùng transaction với câu INSERT.</summary>
    public PaymentInstallment AddInstallment(User actor, long contractId,
        double percent, string milestone, DateOnly dueDate)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ContractCreate);
        var contract = Get(contractId) ?? throw new RuleException("Hợp đồng không tồn tại.");
        if (contract.Status != ContractStatus.ChuaKy)
            throw new RuleException("Chỉ thêm được đợt khi hợp đồng Chưa ký.");
        ValidateInstallmentInput(percent, milestone, dueDate);
        if (string.Equals(milestone.Trim(), PaymentScheduleSettings.FinalMilestone, StringComparison.Ordinal))
            throw new RuleException($"Mốc “{PaymentScheduleSettings.FinalMilestone}” chỉ dành cho đợt cuối.");
        var installments = ListInstallments(contractId);
        var lastOrder = installments.Count == 0 ? 0 : installments.Max(i => i.Order);
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            if (installments.Count > 0)
            {
                using var shift = _db.Conn.CreateCommand();
                shift.Transaction = tx;
                shift.CommandText = "UPDATE PaymentInstallments SET [Order] = [Order] + 1 WHERE ContractId = $c AND [Order] = $o;";
                shift.Parameters.AddWithValue("$c", contractId);
                shift.Parameters.AddWithValue("$o", lastOrder);
                shift.ExecuteNonQuery();
            }

            var amount = (long)Math.Round(contract.TotalValue * percent / 100.0);
            long newId;
            using (var ins = _db.Conn.CreateCommand())
            {
                ins.Transaction = tx;
                ins.CommandText = """
                    INSERT INTO PaymentInstallments (ContractId, [Order], Percent, Milestone, Amount, DueDate, Status)
                    VALUES ($c, $o, $p, $m, $a, $d, 0); SELECT last_insert_rowid();
                    """;
                ins.Parameters.AddWithValue("$c", contractId);
                ins.Parameters.AddWithValue("$o", lastOrder);
                ins.Parameters.AddWithValue("$p", percent);
                ins.Parameters.AddWithValue("$m", milestone.Trim());
                ins.Parameters.AddWithValue("$a", amount);
                ins.Parameters.AddWithValue("$d", dueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                newId = (long)ins.ExecuteScalar()!;
            }

            RecomputeAmountsTx(tx, contractId, contract.TotalValue);
            tx.Commit();
            return ListInstallments(contractId).First(i => i.Id == newId);
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>Xóa 1 đợt (chỉ khi HĐ Chưa ký + đợt chưa thu). Đợt cuối KHÔNG xóa
    /// được — chỉ sửa % (quy tắc PaymentScheduleSettings.RemoveAt). Việc 128
    /// (STD-N1): đánh lại số thứ tự + chia lại tiền trong cùng transaction
    /// với câu DELETE.</summary>
    public void RemoveInstallment(User actor, long installmentId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ContractCreate);
        var (installment, contract) = LoadInstallmentWithContract(installmentId);
        if (contract.Status != ContractStatus.ChuaKy)
            throw new RuleException("Chỉ xóa được đợt khi hợp đồng Chưa ký.");
        if (installment.Status != InstallmentStatus.ChuaThu)
            throw new RuleException("Đợt đã thu tiền thì không xóa được.");
        var installments = ListInstallments(contract.Id);
        if (installment.Order == installments.Max(i => i.Order))
            throw new RuleException($"Không xóa được đợt cuối — đợt cuối luôn gắn mốc “{PaymentScheduleSettings.FinalMilestone}”, chỉ sửa %.");
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            using (var del = _db.Conn.CreateCommand())
            {
                del.Transaction = tx;
                del.CommandText = "DELETE FROM PaymentInstallments WHERE Id = $id;";
                del.Parameters.AddWithValue("$id", installmentId);
                del.ExecuteNonQuery();
            }

            RenumberOrdersTx(tx, contract.Id);
            RecomputeAmountsTx(tx, contract.Id, contract.TotalValue);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>[Đã thu tiền] 1 đợt: ghi ngày thu + phương thức. Thu đủ mọi đợt →
    /// HĐ tự chuyển Hoàn tất thanh toán (chỉ khi HĐ đang Đã ký).</summary>
    public PaymentInstallment MarkInstallmentPaid(User actor, long installmentId,
        DateOnly paidDate, string paymentMethod)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ContractCreate);
        var (installment, contract) = LoadInstallmentWithContract(installmentId);
        if (installment.Status != InstallmentStatus.ChuaThu)
            throw new RuleException("Đợt này đã thu tiền rồi.");
        if (paidDate == default)
            throw new RuleException("Ngày thu tiền không được để trống.");
        paymentMethod = (paymentMethod ?? "").Trim();
        if (paymentMethod.Length == 0)
            throw new RuleException("Phải nhập phương thức thanh toán (tiền mặt/chuyển khoản).");
        var paidAt = new DateTime(paidDate.Year, paidDate.Month, paidDate.Day, 0, 0, 0, DateTimeKind.Utc)
            .ToString("o");
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            using var upd = _db.Conn.CreateCommand();
            upd.Transaction = tx;
            upd.CommandText = """
                UPDATE PaymentInstallments SET Status = 1, PaidAtUtc = $p, PaymentMethod = $m WHERE Id = $id;
                """;
            upd.Parameters.AddWithValue("$p", paidAt);
            upd.Parameters.AddWithValue("$m", paymentMethod);
            upd.Parameters.AddWithValue("$id", installmentId);
            upd.ExecuteNonQuery();
            if (contract.Status == ContractStatus.DaKy
                && ListInstallmentsTx(tx, contract.Id).All(i => i.Id == installmentId || i.Status == InstallmentStatus.DaThu))
            {
                using var done = _db.Conn.CreateCommand();
                done.Transaction = tx;
                done.CommandText = "UPDATE Contracts SET Status = 2 WHERE Id = $id;";
                done.Parameters.AddWithValue("$id", contract.Id);
                done.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }

        return ListInstallments(contract.Id).First(i => i.Id == installmentId);
    }

    // ---------- Ký / hủy ----------

    /// <summary>Ký HĐ (Chưa ký → Đã ký): yêu cầu ngày ký + ít nhất 1 ảnh/scan đính
    /// kèm + lịch tổng đúng 100%. Không tự ký điện tử, không tự gửi (V2.1+).
    /// Việc 127 (STD-C4, quyết Sóng 0 số 2, phương án b): nếu mọi đợt đã thu đủ
    /// trước khi ký thì chuyển thẳng sang Hoàn tất thanh toán trong cùng transaction
    /// (tái dùng đúng điều kiện đã có ở <see cref="MarkInstallmentPaid"/>).</summary>
    public Contract Sign(User actor, long contractId, DateOnly signDate)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ContractCreate);
        var contract = Get(contractId) ?? throw new RuleException("Hợp đồng không tồn tại.");
        if (contract.Status != ContractStatus.ChuaKy)
            throw new RuleException("Chỉ ký được hợp đồng đang Chưa ký.");
        if (signDate == default)
            throw new RuleException("Ngày ký không được để trống.");
        var scheduleError = ScheduleError(contractId);
        if (scheduleError is not null)
            throw new RuleException($"Không ký được: {scheduleError}");
        if (ListAttachments(contractId).Count == 0)
            throw new RuleException("Chưa có ảnh/scan hợp đồng đính kèm — cần ít nhất 1 file để ký.");
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            using (var upd = _db.Conn.CreateCommand())
            {
                upd.Transaction = tx;
                upd.CommandText = "UPDATE Contracts SET Status = 1, SignDate = $d WHERE Id = $id;";
                upd.Parameters.AddWithValue("$d", signDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                upd.Parameters.AddWithValue("$id", contractId);
                upd.ExecuteNonQuery();
            }

            // Lịch đã validate tổng 100% nên luôn có ≥ 1 đợt — All() trên danh sách
            // rỗng không xảy ra ở đây.
            if (ListInstallmentsTx(tx, contract.Id).All(i => i.Status == InstallmentStatus.DaThu))
            {
                using var done = _db.Conn.CreateCommand();
                done.Transaction = tx;
                done.CommandText = "UPDATE Contracts SET Status = 2 WHERE Id = $id;";
                done.Parameters.AddWithValue("$id", contract.Id);
                done.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }

        return Get(contractId)!;
    }

    /// <summary>Việc 127 (STD-C4) — backfill 1 lần cho HĐ đã kẹt (Đã ký + thu đủ
    /// 100%): chuyển sang Hoàn tất thanh toán. Idempotent: chạy lại trả 0.
    /// AppDb gọi 1 lần có cờ setting (xem EnsureViec127Backfills).</summary>
    public static int BackfillStuckSignedContracts(AppDb db)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = """
            UPDATE Contracts SET Status = 2 WHERE Status = 1 AND NOT EXISTS (
                SELECT 1 FROM PaymentInstallments WHERE ContractId = Contracts.Id AND Status = 0);
            """;
        return cmd.ExecuteNonQuery();
    }

    /// <summary>Hủy HĐ (chỉ khi Chưa ký): giải phóng toàn bộ giữ chỗ của HĐ (§D3.4).
    /// Lý do hủy bắt buộc (ghi vào hồ sơ).</summary>
    public Contract Cancel(User actor, long contractId, string reason)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ContractCreate);
        var contract = Get(contractId) ?? throw new RuleException("Hợp đồng không tồn tại.");
        if (contract.Status != ContractStatus.ChuaKy)
            throw new RuleException("Chỉ hủy được hợp đồng đang Chưa ký.");
        reason = (reason ?? "").Trim();
        if (reason.Length == 0)
            throw new RuleException("Hủy hợp đồng phải nhập lý do.");
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            using var upd = _db.Conn.CreateCommand();
            upd.Transaction = tx;
            upd.CommandText = "UPDATE Contracts SET Status = 3, CancelReason = $r WHERE Id = $id;";
            upd.Parameters.AddWithValue("$r", reason);
            upd.Parameters.AddWithValue("$id", contractId);
            upd.ExecuteNonQuery();
            new ReservationService(_db).ReleaseBySourceTx(tx, ReservationSource.HopDong, contractId);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }

        return Get(contractId)!;
    }

    // ---------- Đính kèm ảnh/scan ----------

    /// <summary>Đăng ký 1 file ảnh/scan đã ký: chỉ nhận ảnh .jpg/.jpeg/.png —
    /// kiểm cả đuôi và magic bytes ở service (dialog ở view chỉ lọc hiển thị).
    /// Ghi dòng ContractAttachment TRƯỚC rồi mới chép file; chép lỗi thì xóa
    /// dòng (không để file mồ côi trong Photos/HD-.../). File &gt; 1MB bị chặn.
    /// Việc 128 (STD-N9).</summary>
    public ContractAttachment RegisterAttachment(User actor, long contractId, string sourceFilePath)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ContractCreate);
        var contract = Get(contractId) ?? throw new RuleException("Hợp đồng không tồn tại.");
        if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
            throw new RuleException("File đính kèm không tồn tại.");
        var info = new FileInfo(sourceFilePath);
        if (info.Length > MaxAttachmentBytes)
            throw new RuleException("File đính kèm tối đa 1MB/ảnh.");
        var ext = Path.GetExtension(info.Name).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png"))
            throw new RuleException("Chỉ nhận file ảnh .jpg/.jpeg/.png.");
        if (!HasImageMagicBytes(sourceFilePath, ext))
            throw new RuleException("Nội dung file không phải ảnh JPG/PNG.");
        var photoFolder = _db.GetSetting("PhotoFolder", AppPaths.PhotoDir);
        var dir = Path.Combine(photoFolder, contract.Code);
        var target = Path.Combine(dir, info.Name);
        var n = 1;
        while (File.Exists(target))
        {
            target = Path.Combine(dir,
                Path.GetFileNameWithoutExtension(info.Name) + $" ({n})" + info.Extension);
            n++;
        }

        var now = DateTime.UtcNow.ToString("o");
        long id;
        using (var ins = _db.Conn.CreateCommand())
        {
            ins.CommandText = """
                INSERT INTO ContractAttachments (ContractId, RelativePath, FileName, FileSizeBytes, UploadedById, UploadedAtUtc)
                VALUES ($c, $r, $f, $s, $u, $now); SELECT last_insert_rowid();
                """;
            ins.Parameters.AddWithValue("$c", contractId);
            ins.Parameters.AddWithValue("$r", Path.Combine(contract.Code, Path.GetFileName(target)));
            ins.Parameters.AddWithValue("$f", Path.GetFileName(target));
            ins.Parameters.AddWithValue("$s", info.Length);
            ins.Parameters.AddWithValue("$u", actor.Id);
            ins.Parameters.AddWithValue("$now", now);
            id = (long)ins.ExecuteScalar()!;
        }

        try
        {
            Directory.CreateDirectory(dir);
            File.Copy(sourceFilePath, target);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            using var del = _db.Conn.CreateCommand();
            del.CommandText = "DELETE FROM ContractAttachments WHERE Id = $id;";
            del.Parameters.AddWithValue("$id", id);
            del.ExecuteNonQuery();
            throw new RuleException("Không lưu được file đính kèm — thử lại sau.");
        }

        return new ContractAttachment
        {
            Id = id,
            ContractId = contractId,
            RelativePath = Path.Combine(contract.Code, Path.GetFileName(target)),
            FileName = Path.GetFileName(target),
            FileSizeBytes = info.Length,
            UploadedById = actor.Id,
            UploadedAtUtc = DateTime.Parse(now, CultureInfo.InvariantCulture),
        };
    }

    /// <summary>Việc 128 (STD-N9): magic bytes ảnh — JPEG bắt đầu FF D8 FF,
    /// PNG bắt đầu 89 50 4E 47 0D 0A 1A 0A.</summary>
    private static bool HasImageMagicBytes(string path, string ext)
    {
        Span<byte> head = stackalloc byte[8];
        using var stream = File.OpenRead(path);
        var read = stream.Read(head);
        if (ext is ".jpg" or ".jpeg")
            return read >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF;
        return read >= 8 && head[0] == 0x89 && head[1] == 0x50 && head[2] == 0x4E && head[3] == 0x47
            && head[4] == 0x0D && head[5] == 0x0A && head[6] == 0x1A && head[7] == 0x0A;
    }

    public List<ContractAttachment> ListAttachments(long contractId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, ContractId, RelativePath, FileName, FileSizeBytes, UploadedById, UploadedAtUtc
            FROM ContractAttachments WHERE ContractId = $c ORDER BY Id;
            """;
        cmd.Parameters.AddWithValue("$c", contractId);
        using var r = cmd.ExecuteReader();
        var list = new List<ContractAttachment>();
        while (r.Read())
        {
            list.Add(new ContractAttachment
            {
                Id = r.GetInt64(0),
                ContractId = r.GetInt64(1),
                RelativePath = r.GetString(2),
                FileName = r.GetString(3),
                FileSizeBytes = r.GetInt64(4),
                UploadedById = r.GetInt64(5),
                UploadedAtUtc = DateTime.Parse(r.GetString(6), CultureInfo.InvariantCulture),
            });
        }

        return list;
    }

    // ---------- Soạn HĐ A4 từ dữ liệu thật ----------

    /// <summary>Render bản HĐ A4 từ dữ liệu thật (mẫu mặc định S6 + HĐ + báo giá +
    /// hạng mục + lịch N đợt). Ném RuleException khi chưa có mẫu mặc định.</summary>
    public string RenderContract(long contractId)
    {
        var contract = Get(contractId) ?? throw new RuleException("Hợp đồng không tồn tại.");
        var quotes = new QuoteService(_db);
        var quote = quotes.GetQuote(contract.QuoteId) ?? throw new RuleException("Báo giá của hợp đồng không tồn tại.");
        var template = new ContractTemplateService(_db).GetDefault()
            ?? throw new RuleException("Chưa có mẫu hợp đồng mặc định.");
        var data = new ContractRenderData(
            contract.Code, quote.Code, contract.CustomerName, quote.CustomerPhone,
            quote.CustomerAddress, contract.ProjectName, contract.TotalValue,
            ListInstallments(contractId), contract.SignDate, quote.QuoteDate,
            quotes.ListItems(contract.QuoteId));
        return ContractTemplatePreview.RenderContract(template.BodyText, data);
    }

    // ---------- Phụ lục duyệt → doanh thu S17 + tin Zalo (R17 đọc sau) ----------

    /// <summary>Tổng phụ lục Đã duyệt của HĐ, đã gồm VAT từng dòng (STD-C5, quyết
    /// Sóng 0 số 1: Amount là tiền chưa VAT — doanh thu cộng Amount × (1 + VatRate/100),
    /// làm tròn từng phụ lục về số nguyên như ComputeTotals). Phụ lục có dòng
    /// (SPEC-N1) thì cộng tổng các dòng đã gồm VAT; phụ lục cũ chưa có dòng thì
    /// dùng Amount × (1 + VatRate/100). Đầu vào công thức doanh thu S17 (Q-F1).</summary>
    public long ApprovedChangeOrderTotal(long contractId)
    {
        var coSvc = new ChangeOrderService(_db);
        var total = 0L;
        var ids = new List<long>();
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT Id FROM ChangeOrders WHERE ContractId = $c AND Status = 2;";
            cmd.Parameters.AddWithValue("$c", contractId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) ids.Add(r.GetInt64(0));
        }

        foreach (var id in ids) total += coSvc.TotalIncludingVat(id);
        return total;
    }

    /// <summary>Doanh thu thực tế của HĐ theo công thức S17: HĐ Đã ký/Hoàn tất thanh
    /// toán → Tổng giá trị + phụ lục Đã duyệt; HĐ Chưa ký/Hủy → 0 (không cộng vào tổng).</summary>
    public long RevenueForFinance(long contractId)
    {
        var contract = Get(contractId) ?? throw new RuleException("Hợp đồng không tồn tại.");
        if (contract.Status is not (ContractStatus.DaKy or ContractStatus.HoanTatThanhToan))
            return 0;
        return contract.TotalValue + ApprovedChangeOrderTotal(contractId);
    }

    /// <summary>Soạn sẵn tin Zalo cho phụ lục vừa duyệt (mẫu 4 "Gửi tóm tắt hợp đồng",
    /// R14): điền từ HĐ + lịch N đợt thật. CHỈ soạn — KHÔNG tự gửi (tầng miễn phí).
    /// Cần có nhóm Zalo của dự án (báo giá phải gắn ProjectId + đã có nhóm).
    /// Việc 130, vòng W1 (STD-G1): đọc phụ lục qua <see cref="ChangeOrderService.GetById"/>
    /// dùng chung, không map tay lại.</summary>
    public FilledMessage ComposeChangeOrderApprovedMessage(User actor, long changeOrderId, DateOnly today)
    {
        var co = new ChangeOrderService(_db).GetById(changeOrderId)
            ?? throw new RuleException("Phụ lục không tồn tại.");

        if (co.Status != ChangeOrderStatus.DaDuyet)
            throw new RuleException("Chỉ soạn tin Zalo cho phụ lục Đã duyệt.");
        var contract = Get(co.ContractId) ?? throw new RuleException("Hợp đồng của phụ lục không tồn tại.");
        var quote = new QuoteService(_db).GetQuote(contract.QuoteId)
            ?? throw new RuleException("Báo giá của hợp đồng không tồn tại.");
        if (quote.ProjectId is null)
            throw new RuleException("Báo giá chưa gắn dự án nên chưa có nhóm Zalo để soạn tin.");
        var zalo = new ZaloService(_db);
        var group = zalo.ListGroups().FirstOrDefault(g => g.ProjectId == quote.ProjectId.Value)
            ?? throw new RuleException("Chưa có nhóm Zalo cho dự án này — tạo nhóm trong S16 trước.");
        var template = zalo.ListTemplates().FirstOrDefault(t => t.Slug == ZaloDefaults.ContractSummarySlug)
            ?? throw new RuleException("Chưa có mẫu \"Gửi tóm tắt hợp đồng\".");
        return zalo.ComposeFromTemplate(actor, group.Id, template.Id, today);
    }

    // ---------- Helper ----------

    private static Contract ReadContract(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Code = r.GetString(1),
        QuoteId = r.GetInt64(2),
        CustomerName = r.GetString(3),
        ProjectName = r.GetString(4),
        TotalValue = r.GetInt64(5),
        SignDate = r.IsDBNull(6) ? null : DateOnly.Parse(r.GetString(6), CultureInfo.InvariantCulture),
        Status = (ContractStatus)r.GetInt32(7),
        CancelReason = r.IsDBNull(8) ? null : r.GetString(8),
        CreatedById = r.GetInt64(9),
        CreatedAtUtc = DateTime.Parse(r.GetString(10), CultureInfo.InvariantCulture),
    };

    private static PaymentInstallment ReadInstallment(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        ContractId = r.IsDBNull(1) ? null : r.GetInt64(1),
        QuoteId = r.IsDBNull(2) ? null : r.GetInt64(2),
        Order = r.GetInt32(3),
        Percent = r.GetDouble(4),
        Milestone = r.GetString(5),
        Amount = r.GetInt64(6),
        DueDate = DateOnly.Parse(r.GetString(7), CultureInfo.InvariantCulture),
        Status = (InstallmentStatus)r.GetInt32(8),
        PaidAtUtc = r.IsDBNull(9) ? null : DateTime.Parse(r.GetString(9), CultureInfo.InvariantCulture),
        PaymentMethod = r.IsDBNull(10) ? null : r.GetString(10),
    };

    private List<(int Order, double Percent, string Milestone)> LoadStoredQuoteSchedule(
        SqliteTransaction tx, long quoteId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            SELECT [Order], Percent, Milestone FROM PaymentInstallments
            WHERE QuoteId = $q ORDER BY [Order], Id;
            """;
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        var list = new List<(int, double, string)>();
        while (r.Read()) list.Add((r.GetInt32(0), r.GetDouble(1), r.GetString(2)));
        return list;
    }

    private void InsertInstallmentTx(SqliteTransaction tx, long contractId, int order,
        double percent, string milestone, long amount, DateOnly dueDate)
    {
        using var ins = _db.Conn.CreateCommand();
        ins.Transaction = tx;
        ins.CommandText = """
            INSERT INTO PaymentInstallments (ContractId, [Order], Percent, Milestone, Amount, DueDate, Status)
            VALUES ($c, $o, $p, $m, $a, $d, 0);
            """;
        ins.Parameters.AddWithValue("$c", contractId);
        ins.Parameters.AddWithValue("$o", order);
        ins.Parameters.AddWithValue("$p", percent);
        ins.Parameters.AddWithValue("$m", milestone);
        ins.Parameters.AddWithValue("$a", amount);
        ins.Parameters.AddWithValue("$d", dueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        ins.ExecuteNonQuery();
    }

    private (PaymentInstallment Installment, Contract Contract) LoadInstallmentWithContract(long installmentId)
    {
        PaymentInstallment installment;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT Id, ContractId, QuoteId, [Order], Percent, Milestone, Amount, DueDate, Status, PaidAtUtc, PaymentMethod
                FROM PaymentInstallments WHERE Id = $id;
                """;
            cmd.Parameters.AddWithValue("$id", installmentId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) throw new RuleException("Đợt thanh toán không tồn tại.");
            installment = ReadInstallment(r);
        }

        if (installment.ContractId is null)
            throw new RuleException("Đợt này thuộc báo giá, chưa thuộc hợp đồng nào.");
        var contract = Get(installment.ContractId.Value) ?? throw new RuleException("Hợp đồng không tồn tại.");
        return (installment, contract);
    }

    private static void ValidateInstallmentInput(double percent, string? milestone, DateOnly dueDate)
    {
        if (percent <= 0 || percent > 100)
            throw new RuleException("Mỗi đợt phải từ 1% đến 100%.");
        if (string.IsNullOrWhiteSpace(milestone))
            throw new RuleException("Mỗi đợt phải có mốc thi công.");
        if (dueDate == default)
            throw new RuleException("Ngày dự kiến thu không được để trống.");
    }

    /// <summary>Chia lại tiền các đợt từ % hiện tại (đợt cuối nhận phần dư để tổng khớp).
    /// Việc 128 (STD-N1): chạy trong transaction của thao tác gọi (cùng tx) —
    /// không còn N câu UPDATE autocommit riêng sau commit.</summary>
    private void RecomputeAmountsTx(SqliteTransaction tx, long contractId, long totalValue)
    {
        var installments = ListInstallmentsTx(tx, contractId);
        var drafts = installments.Select(i => new PaymentInstallmentDraft(i.Percent, i.Milestone)).ToList();
        var amounts = QuoteService.InstallmentAmounts(totalValue, drafts);
        for (var i = 0; i < installments.Count; i++)
        {
            using var upd = _db.Conn.CreateCommand();
            upd.Transaction = tx;
            upd.CommandText = "UPDATE PaymentInstallments SET Amount = $a WHERE Id = $id;";
            upd.Parameters.AddWithValue("$a", amounts[i]);
            upd.Parameters.AddWithValue("$id", installments[i].Id);
            upd.ExecuteNonQuery();
        }
    }

    /// <summary>Đánh lại số thứ tự các đợt thành 0..n-1 theo thứ tự hiện tại.
    /// Việc 128 (STD-N1): chạy trong transaction của thao tác gọi (cùng tx).</summary>
    private void RenumberOrdersTx(SqliteTransaction tx, long contractId)
    {
        var installments = ListInstallmentsTx(tx, contractId);
        for (var i = 0; i < installments.Count; i++)
        {
            using var upd = _db.Conn.CreateCommand();
            upd.Transaction = tx;
            upd.CommandText = "UPDATE PaymentInstallments SET [Order] = $o WHERE Id = $id;";
            upd.Parameters.AddWithValue("$o", i);
            upd.Parameters.AddWithValue("$id", installments[i].Id);
            upd.ExecuteNonQuery();
        }
    }

    private List<PaymentInstallment> ListInstallmentsTx(SqliteTransaction tx, long contractId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            SELECT Id, ContractId, QuoteId, [Order], Percent, Milestone, Amount, DueDate, Status, PaidAtUtc, PaymentMethod
            FROM PaymentInstallments WHERE ContractId = $c ORDER BY [Order], Id;
            """;
        cmd.Parameters.AddWithValue("$c", contractId);
        using var r = cmd.ExecuteReader();
        var list = new List<PaymentInstallment>();
        while (r.Read()) list.Add(ReadInstallment(r));
        return list;
    }
}
