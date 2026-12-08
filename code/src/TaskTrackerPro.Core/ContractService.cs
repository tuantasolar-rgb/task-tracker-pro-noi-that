// V2 — Hợp đồng: 1 báo giá Đã duyệt → tối đa 1 hợp đồng (chặn bằng UNIQUE + kiểm tra).
// Giá trị hợp đồng = tổng cộng báo giá (không nhập tay).
// Lịch thanh toán sinh từ % đặt cọc (DepositPercent của báo giá — mặc định 50%):
// đợt 1 = đặt cọc %, hạn = ngày ký; đợt 2 = phần còn lại, hạn = ngày tạo + 30 ngày.
// KHÔNG có tỉ lệ cố định 40/40/20 (đã sửa trong thiết kế V2-10). Mỗi đợt sửa được
// tiền + hạn trước khi ký. Ký xong thì tiền/hạn khóa, chỉ ghi nhận thu tiền từng đợt.

using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

public sealed class ContractService
{
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly QuoteService _quotes;

    public ContractService(AppDb db, TaskService svc, QuoteService quotes)
    {
        _db = db;
        _svc = svc;
        _quotes = quotes;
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

    /// <summary>Mã hợp đồng HD-000001 tăng tuần tự theo MAX số hiện có (theo mẫu NextTaskCode).</summary>
    public string NextContractCode()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Code FROM Contracts WHERE Code LIKE 'HD-%' ORDER BY Id DESC LIMIT 1;";
        var last = cmd.ExecuteScalar() as string;
        var n = 0;
        if (last != null && last.Length > 3 && int.TryParse(last[3..], out var v)) n = v;
        return $"HD-{(n + 1):D6}";
    }

    private static Contract ReadContract(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Code = r.GetString(1),
        QuoteId = r.GetInt64(2),
        CustomerName = r.GetString(3),
        ProjectName = r.GetString(4),
        TotalValue = r.GetInt64(5),
        SignDate = r.IsDBNull(6) ? null : DateOnly.Parse(r.GetString(6)),
        Status = (ContractStatus)r.GetInt32(7),
        CancelReason = r.IsDBNull(8) ? null : r.GetString(8),
        CreatedById = r.GetInt64(9),
        CreatedAtUtc = DateTime.Parse(r.GetString(10))
    };

    private const string ContractCols =
        "Id, Code, QuoteId, CustomerName, ProjectName, TotalValue, SignDate, Status, CancelReason, CreatedById, CreatedAtUtc";

    public Contract? GetContract(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {ContractCols} FROM Contracts WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadContract(r) : null;
    }

    /// <summary>Hợp đồng của 1 báo giá (nếu có). 1 báo giá tối đa 1 hợp đồng.</summary>
    public Contract? GetContractByQuoteId(long quoteId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {ContractCols} FROM Contracts WHERE QuoteId=$q ORDER BY Id DESC LIMIT 1;";
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadContract(r) : null;
    }

    /// <summary>Sắp xếp: hợp đồng có đợt tới hạn gần nhất lên trước; không có đợt chưa thu thì theo ngày tạo mới nhất.</summary>
    public List<(Contract Contract, DateOnly? NextDueDate, long PaidTotal, long RemainingTotal)> ListContracts()
    {
        var list = new List<Contract>();
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = $"SELECT {ContractCols} FROM Contracts ORDER BY CreatedAtUtc DESC, Id DESC;";
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(ReadContract(r));
        }
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var withNext = list.Select(c =>
        {
            var inst = ListInstallments(c.Id);
            var next = inst.Where(i => i.Status == InstallmentStatus.ChuaThu)
                .OrderBy(i => i.DueDate).Select(i => (DateOnly?)i.DueDate).FirstOrDefault();
            return (c, next, inst.Where(i => i.Status == InstallmentStatus.DaThu).Sum(i => i.Amount),
                inst.Where(i => i.Status == InstallmentStatus.ChuaThu).Sum(i => i.Amount));
        }).ToList();
        return withNext
            .OrderBy(x => x.next is null ? 1 : 0)
            .ThenBy(x => x.next ?? DateOnly.MaxValue)
            .ThenByDescending(x => x.c.CreatedAtUtc)
            .ToList();
    }

    public List<PaymentInstallment> ListInstallments(long contractId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, ContractId, [Order], Amount, DueDate, Status, PaidAtUtc, PaymentMethod FROM PaymentInstallments WHERE ContractId=$c ORDER BY [Order], Id;";
        cmd.Parameters.AddWithValue("$c", contractId);
        using var r = cmd.ExecuteReader();
        var list = new List<PaymentInstallment>();
        while (r.Read()) list.Add(new PaymentInstallment
        {
            Id = r.GetInt64(0),
            ContractId = r.GetInt64(1),
            Order = r.GetInt32(2),
            Amount = r.GetInt64(3),
            DueDate = DateOnly.Parse(r.GetString(4)),
            Status = (InstallmentStatus)r.GetInt32(5),
            PaidAtUtc = r.IsDBNull(6) ? null : DateTime.Parse(r.GetString(6)),
            PaymentMethod = r.IsDBNull(7) ? null : r.GetString(7)
        });
        return list;
    }

    public List<ContractAttachment> ListAttachments(long contractId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, ContractId, RelativePath, FileName, FileSizeBytes, UploadedById, UploadedAtUtc FROM ContractAttachments WHERE ContractId=$c ORDER BY UploadedAtUtc, Id;";
        cmd.Parameters.AddWithValue("$c", contractId);
        using var r = cmd.ExecuteReader();
        var list = new List<ContractAttachment>();
        while (r.Read()) list.Add(new ContractAttachment
        {
            Id = r.GetInt64(0),
            ContractId = r.GetInt64(1),
            RelativePath = r.GetString(2),
            FileName = r.GetString(3),
            FileSizeBytes = r.GetInt64(4),
            UploadedById = r.GetInt64(5),
            UploadedAtUtc = DateTime.Parse(r.GetString(6))
        });
        return list;
    }

    /// <summary>Tạo hợp đồng từ báo giá Đã duyệt (1 báo giá tối đa 1 hợp đồng — chặn bằng
    /// UNIQUE trên Contracts.QuoteId + kiểm tra trước). Giá trị = tổng cộng báo giá.
    /// Lịch thanh toán: đợt 1 = đặt cọc % (hạn = ngày tạo, sẽ cập nhật = ngày ký khi ký);
    /// đợt 2 = phần còn lại (hạn = ngày tạo + 30 ngày). Cả 2 đợt sửa được trước khi ký.
    /// Nếu % đặt cọc = 0 hoặc 100% thì chỉ sinh 1 đợt duy nhất.</summary>
    public Contract CreateContract(long quoteId)
    {
        RequireManager();
        var quote = _quotes.GetQuote(quoteId) ?? throw new RuleException("Báo giá không tồn tại.");
        if (quote.Status != QuoteStatus.Duyet)
            throw new RuleException("Chỉ báo giá Đã duyệt mới tạo hợp đồng được.");
        if (GetContractByQuoteId(quoteId) is not null)
            throw new RuleException("Báo giá này đã có hợp đồng rồi — mỗi báo giá chỉ có 1 hợp đồng.");
        var total = _quotes.ComputeTotals(quoteId).GrandTotal;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var code = NextContractCode();
        using var tx = _db.Conn.BeginTransaction();
        long contractId;
        using (var ins = _db.Conn.CreateCommand())
        {
            ins.Transaction = tx;
            ins.CommandText = """
                INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue, SignDate, Status, CreatedById, CreatedAtUtc)
                VALUES ($c, $q, $n, $pj, $v, NULL, 0, $by, $now); SELECT last_insert_rowid();
                """;
            ins.Parameters.AddWithValue("$c", code);
            ins.Parameters.AddWithValue("$q", quoteId);
            ins.Parameters.AddWithValue("$n", quote.CustomerName);
            ins.Parameters.AddWithValue("$pj", quote.ProjectName);
            ins.Parameters.AddWithValue("$v", total);
            ins.Parameters.AddWithValue("$by", _svc.CurrentUser.Id);
            ins.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
            contractId = (long)ins.ExecuteScalar()!;
        }
        var deposit = (long)Math.Round(total * quote.DepositPercent / 100.0);
        var installments = new List<(int Order, long Amount, DateOnly Due)>();
        if (deposit <= 0 || deposit >= total)
        {
            // Đặt cọc 0% hoặc 100% thì chỉ 1 đợt duy nhất cho toàn bộ giá trị.
            installments.Add((1, total, today));
        }
        else
        {
            installments.Add((1, deposit, today));
            installments.Add((2, total - deposit, today.AddDays(30)));
        }
        foreach (var (order, amount, due) in installments)
        {
            using var ins = _db.Conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = "INSERT INTO PaymentInstallments (ContractId, [Order], Amount, DueDate, Status) VALUES ($c, $o, $a, $d, 0);";
            ins.Parameters.AddWithValue("$c", contractId);
            ins.Parameters.AddWithValue("$o", order);
            ins.Parameters.AddWithValue("$a", amount);
            ins.Parameters.AddWithValue("$d", due.ToString("yyyy-MM-dd"));
            ins.ExecuteNonQuery();
        }
        tx.Commit();
        Audit(null, "tạo hợp đồng", $"{code} — {quote.CustomerName} / {quote.ProjectName}, giá trị {total:N0} đ");
        return GetContract(contractId)!;
    }

    /// <summary>Sửa 1 đợt thanh toán (chỉ khi hợp đồng Chưa ký): tiền + hạn.
    /// Tổng các đợt không bắt buộc bằng giá trị hợp đồng — quản lý chịu trách nhiệm,
    /// nhưng đợt sửa không được âm.</summary>
    public void UpdateInstallment(long installmentId, long amount, DateOnly dueDate)
    {
        RequireManager();
        PaymentInstallment inst;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT Id, ContractId, [Order], Amount, DueDate, Status, PaidAtUtc, PaymentMethod FROM PaymentInstallments WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$id", installmentId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) throw new RuleException("Đợt thanh toán không tồn tại.");
            inst = new PaymentInstallment
            {
                Id = r.GetInt64(0),
                ContractId = r.GetInt64(1),
                Order = r.GetInt32(2),
                Amount = r.GetInt64(3),
                DueDate = DateOnly.Parse(r.GetString(4)),
                Status = (InstallmentStatus)r.GetInt32(5),
                PaidAtUtc = r.IsDBNull(6) ? null : DateTime.Parse(r.GetString(6)),
                PaymentMethod = r.IsDBNull(7) ? null : r.GetString(7)
            };
        }
        var c = GetContract(inst.ContractId) ?? throw new RuleException("Hợp đồng không tồn tại.");
        if (c.Status != ContractStatus.ChuaKy)
            throw new RuleException("Hợp đồng đã ký thì không sửa lịch thanh toán nữa.");
        if (amount <= 0) throw new RuleException("Số tiền đợt thanh toán phải lớn hơn 0.");
        using var cmd2 = _db.Conn.CreateCommand();
        cmd2.CommandText = "UPDATE PaymentInstallments SET Amount=$a, DueDate=$d WHERE Id=$id;";
        cmd2.Parameters.AddWithValue("$a", amount);
        cmd2.Parameters.AddWithValue("$d", dueDate.ToString("yyyy-MM-dd"));
        cmd2.Parameters.AddWithValue("$id", installmentId);
        cmd2.ExecuteNonQuery();
    }

    /// <summary>Đánh dấu đã ký (Chưa ký → Đã ký + ngày ký). Hạn đợt 1 cập nhật = ngày ký
    /// (đợt đặt cọc đến hạn đúng ngày ký). Thiếu ảnh/scan hợp đồng đã ký thì chỉ cảnh báo
    /// "Chưa đính kèm hợp đồng đã ký." — vẫn cho lưu (theo thiết kế V2-6).</summary>
    public (Contract Contract, string? Warning) MarkSigned(long contractId, DateOnly signDate)
    {
        RequireManager();
        var c = GetContract(contractId) ?? throw new RuleException("Hợp đồng không tồn tại.");
        if (c.Status != ContractStatus.ChuaKy)
            throw new RuleException("Chỉ hợp đồng Chưa ký mới đánh dấu đã ký được.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Contracts SET Status=1, SignDate=$d WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$d", signDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$id", contractId);
        cmd.ExecuteNonQuery();
        // Hạn đợt 1 (đặt cọc) = ngày ký.
        using (var upd = _db.Conn.CreateCommand())
        {
            upd.CommandText = "UPDATE PaymentInstallments SET DueDate=$d WHERE ContractId=$c AND [Order]=1;";
            upd.Parameters.AddWithValue("$d", signDate.ToString("yyyy-MM-dd"));
            upd.Parameters.AddWithValue("$c", contractId);
            upd.ExecuteNonQuery();
        }
        Audit(null, "ký hợp đồng", $"{c.Code} — ngày ký {signDate:dd/MM/yyyy}");
        var warning = ListAttachments(contractId).Count == 0 ? "Chưa đính kèm hợp đồng đã ký." : null;
        return (GetContract(contractId)!, warning);
    }

    /// <summary>Ghi nhận đã thu 1 đợt (ngày thu + phương thức: tiền mặt/chuyển khoản).
    /// Tự chuyển hợp đồng sang "Hoàn tất thanh toán" khi mọi đợt đã thu đủ.</summary>
    public Contract RecordPayment(long installmentId, DateOnly paidDate, string paymentMethod)
    {
        RequireManager();
        PaymentInstallment inst;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT Id, ContractId, [Order], Amount, DueDate, Status, PaidAtUtc, PaymentMethod FROM PaymentInstallments WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$id", installmentId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) throw new RuleException("Đợt thanh toán không tồn tại.");
            inst = new PaymentInstallment
            {
                Id = r.GetInt64(0),
                ContractId = r.GetInt64(1),
                Order = r.GetInt32(2),
                Amount = r.GetInt64(3),
                DueDate = DateOnly.Parse(r.GetString(4)),
                Status = (InstallmentStatus)r.GetInt32(5),
                PaidAtUtc = r.IsDBNull(6) ? null : DateTime.Parse(r.GetString(6)),
                PaymentMethod = r.IsDBNull(7) ? null : r.GetString(7)
            };
        }
        var c = GetContract(inst.ContractId) ?? throw new RuleException("Hợp đồng không tồn tại.");
        if (c.Status is ContractStatus.Huy)
            throw new RuleException("Hợp đồng đã hủy thì không ghi nhận thu tiền được.");
        if (c.Status == ContractStatus.ChuaKy)
            throw new RuleException("Hợp đồng chưa ký thì chưa thu tiền — ký hợp đồng trước.");
        if (inst.Status == InstallmentStatus.DaThu)
            throw new RuleException("Đợt này đã thu rồi — không thu 2 lần.");
        if (string.IsNullOrWhiteSpace(paymentMethod)) throw new RuleException("Chọn phương thức thanh toán (tiền mặt/chuyển khoản).");
        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE PaymentInstallments SET Status=1, PaidAtUtc=$now, PaymentMethod=$m WHERE Id=$id;";
        upd.Parameters.AddWithValue("$now", paidDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).ToString("o"));
        upd.Parameters.AddWithValue("$m", paymentMethod.Trim());
        upd.Parameters.AddWithValue("$id", installmentId);
        upd.ExecuteNonQuery();
        Audit(null, "ghi nhận thu tiền", $"{c.Code} — đợt {inst.Order}: {inst.Amount:N0} đ ({paymentMethod.Trim()})");
        if (ListInstallments(c.Id).All(i => i.Status == InstallmentStatus.DaThu))
        {
            using var complete = _db.Conn.CreateCommand();
            complete.CommandText = "UPDATE Contracts SET Status=2 WHERE Id=$id;";
            complete.Parameters.AddWithValue("$id", c.Id);
            complete.ExecuteNonQuery();
        }
        return GetContract(c.Id)!;
    }

    /// <summary>Hủy hợp đồng: chỉ khi Chưa ký + lý do bắt buộc (1 dòng).</summary>
    public Contract CancelContract(long contractId, string reason)
    {
        RequireManager();
        var c = GetContract(contractId) ?? throw new RuleException("Hợp đồng không tồn tại.");
        if (c.Status != ContractStatus.ChuaKy)
            throw new RuleException("Chỉ hợp đồng Chưa ký mới hủy được.");
        if (string.IsNullOrWhiteSpace(reason)) throw new RuleException("Hủy hợp đồng phải nhập lý do.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Contracts SET Status=3, CancelReason=$r WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$r", reason.Trim());
        cmd.Parameters.AddWithValue("$id", contractId);
        cmd.ExecuteNonQuery();
        Audit(null, "hủy hợp đồng", $"{c.Code} — {reason.Trim()}");
        return GetContract(contractId)!;
    }

    /// <summary>Đính kèm ảnh/scan hợp đồng đã ký (file ngoài DB, thư mục ảnh của hợp đồng).
    /// Tối đa 1MB/ảnh (giống ảnh tiến độ V1). Lưu file trước, ghi DB sau — lỗi DB thì xóa file.</summary>
    public ContractAttachment AddAttachment(long contractId, string sourcePath, string fileName, string basePath)
    {
        RequireManager();
        var c = GetContract(contractId) ?? throw new RuleException("Hợp đồng không tồn tại.");
        var info = new FileInfo(sourcePath);
        if (!info.Exists) throw new RuleException("File đính kèm không tồn tại.");
        if (info.Length > 1_048_576) throw new RuleException("Ảnh đính kèm tối đa 1MB/ảnh.");
        var subDir = Path.Combine(basePath, c.Code);
        Directory.CreateDirectory(subDir);
        var ext = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(ext)) ext = ".jpg";
        var targetName = $"{Guid.NewGuid():N}{ext}";
        var targetPath = Path.Combine(subDir, targetName);
        File.Copy(sourcePath, targetPath);
        try
        {
            using var ins = _db.Conn.CreateCommand();
            ins.CommandText = """
                INSERT INTO ContractAttachments (ContractId, RelativePath, FileName, FileSizeBytes, UploadedById, UploadedAtUtc)
                VALUES ($c, $r, $f, $s, $by, $now); SELECT last_insert_rowid();
                """;
            ins.Parameters.AddWithValue("$c", contractId);
            ins.Parameters.AddWithValue("$r", $"{c.Code}/{targetName}");
            ins.Parameters.AddWithValue("$f", fileName);
            ins.Parameters.AddWithValue("$s", info.Length);
            ins.Parameters.AddWithValue("$by", _svc.CurrentUser.Id);
            ins.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
            var id = (long)ins.ExecuteScalar()!;
            Audit(null, "đính kèm hợp đồng", $"{c.Code} — {fileName}");
            return ListAttachments(contractId).First(a => a.Id == id);
        }
        catch
        {
            File.Delete(targetPath);
            throw;
        }
    }

    /// <summary>Xóa đính kèm: xóa file trên đĩa + dòng DB. Xóa file theo cùng quy tắc chống
    /// path traversal của PhotoService.DeleteFileByRelativePath (đường dẫn phải nằm trong
    /// kho ảnh) — không đụng DB nếu file đã mất.</summary>
    public void DeleteAttachment(long attachmentId, string basePath)
    {
        RequireManager();
        ContractAttachment? att = null;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT Id, ContractId, RelativePath, FileName, FileSizeBytes, UploadedById, UploadedAtUtc FROM ContractAttachments WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$id", attachmentId);
            using var r = cmd.ExecuteReader();
            if (r.Read()) att = new ContractAttachment
            {
                Id = r.GetInt64(0),
                ContractId = r.GetInt64(1),
                RelativePath = r.GetString(2),
                FileName = r.GetString(3),
                FileSizeBytes = r.GetInt64(4),
                UploadedById = r.GetInt64(5),
                UploadedAtUtc = DateTime.Parse(r.GetString(6))
            };
        }
        if (att is null) throw new RuleException("Đính kèm không tồn tại.");
        if (!string.IsNullOrWhiteSpace(att.RelativePath) && !string.IsNullOrWhiteSpace(basePath))
        {
            var full = Path.GetFullPath(Path.Combine(basePath, att.RelativePath));
            if (full.StartsWith(basePath + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                || string.Equals(full, basePath, StringComparison.Ordinal))
            {
                try { File.Delete(full); }
                catch (IOException) { /* file đang mở — bỏ qua, DB vẫn xóa */ }
                catch (UnauthorizedAccessException) { /* không có quyền xóa file — bỏ qua, DB vẫn xóa */ }
            }
        }
        using var del = _db.Conn.CreateCommand();
        del.CommandText = "DELETE FROM ContractAttachments WHERE Id=$id;";
        del.Parameters.AddWithValue("$id", attachmentId);
        del.ExecuteNonQuery();
    }
}
