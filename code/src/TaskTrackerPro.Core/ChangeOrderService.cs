namespace TaskTrackerPro.Core;

/// <summary>Việc 127 (SPEC-N1): 1 dòng nhập cho <see cref="ChangeOrderService.CreateWithLines"/>
/// — mô tả + số lượng + đơn vị + đơn giá + VAT theo dòng, như <see cref="QuoteItem"/>.</summary>
public sealed record ChangeOrderLineDraft(string Description, double Quantity, string Unit, long UnitPrice, double VatRate);

/// <summary>R1 — CRUD phụ lục phát sinh (S14). Chỉ CRUD: duyệt/từ chối + cộng doanh thu P&amp;L ở R16.
/// Mã PL-000001 dãy TOÀN CỤC (quyết việc 103 (3)), không khởi động lại theo từng hợp đồng.</summary>
public sealed class ChangeOrderService
{
    private readonly AppDb _db;

    public ChangeOrderService(AppDb db) => _db = db;

    /// <summary>Tạo phụ lục phát sinh. Vòng sửa F-A2: chỉ người có <c>changeorder.create</c>
    /// (Quản lý / Sale mặc định). Việc 127 (SPEC-N1): phụ lục 1 số cũ tự thành 1 dòng
    /// duy nhất (mô tả = tiêu đề, số tiền = Amount, VAT = VatRate) trong cùng transaction;
    /// Amount là tiền chưa VAT (STD-C5).</summary>
    public ChangeOrder Create(User actor, long contractId, string title, long amount, double vatRate)
    {
        title = (title ?? "").Trim();
        var created = CreateWithLines(actor, contractId, title, "",
            new[] { new ChangeOrderLineDraft(title, 1, "", amount, vatRate) });
        return created;
    }

    /// <summary>Việc 127 (SPEC-N1): tạo phụ lục có hạng mục dòng như S12 + lý do phát sinh.
    /// Amount (tổng cache, tiền chưa VAT) = Σ dòng; VAT theo từng dòng. Lý do được phép
    /// để trống (spec Q-B9 không ghi bắt buộc — chỉ lý do từ chối mới bắt buộc).
    /// Việc 128 (STD-N7): HĐ đã Hủy thì không tạo được (xem
    /// <see cref="RequireContractNotCancelled"/>).
    /// Việc 130, vòng W1 (STD-G2): mã PL- sinh trong transaction + thử lại khi
    /// UNIQUE — xem <see cref="CodeGenerator.RetryOnCodeConflict{T}"/>.</summary>
    public ChangeOrder CreateWithLines(User actor, long contractId, string title, string? reason,
        IReadOnlyList<ChangeOrderLineDraft> lines) =>
        CodeGenerator.RetryOnCodeConflict(
            () => CreateWithLinesCore(actor, contractId, title, reason, lines), "ChangeOrders");

    private ChangeOrder CreateWithLinesCore(User actor, long contractId, string title, string? reason,
        IReadOnlyList<ChangeOrderLineDraft> lines)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ChangeOrderCreate);
        RequireContractNotCancelled(contractId);

        title = (title ?? "").Trim();
        if (title.Length == 0) throw new RuleException("Tiêu đề phụ lục không được để trống.");
        reason = (reason ?? "").Trim();
        if (lines is null || lines.Count == 0)
            throw new RuleException("Phụ lục phải có ít nhất 1 hạng mục dòng.");
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line.Description))
                throw new RuleException($"Dòng {i + 1}: mô tả hạng mục không được để trống.");
            if (line.Quantity <= 0)
                throw new RuleException($"Dòng {i + 1}: số lượng phải lớn hơn 0.");
            if (line.VatRate is < 0 or > 100)
                throw new RuleException($"Dòng {i + 1}: VAT phải từ 0 đến 100%.");
        }

        var amount = lines.Sum(l => (long)Math.Round(l.Quantity * l.UnitPrice));
        var now = DateTime.UtcNow.ToString("o");
        using var tx = _db.Conn.BeginTransaction();
        // STD-G2: sinh mã trong transaction (đọc max đã commit tại thời điểm này).
        var code = CodeGenerator.NextCode(_db, tx, "ChangeOrders", "PL");
        long id;
        try
        {
            using (var ins = _db.Conn.CreateCommand())
            {
                ins.Transaction = tx;
                ins.CommandText = """
                    INSERT INTO ChangeOrders (ContractId, Code, Title, Amount, VatRate, Status, RejectReason, Reason, CreatedAtUtc)
                    VALUES ($c, $code, $t, $a, $v, 0, '', $reason, $now); SELECT last_insert_rowid();
                    """;
                ins.Parameters.AddWithValue("$c", contractId);
                ins.Parameters.AddWithValue("$code", code);
                ins.Parameters.AddWithValue("$t", title);
                ins.Parameters.AddWithValue("$a", amount);
                // VatRate ở đầu phụ lục giữ VAT của dòng đầu (phụ lục 1 dòng = đúng VAT đó;
                // phụ lục nhiều dòng thì VAT tính theo từng dòng, xem TotalIncludingVat).
                ins.Parameters.AddWithValue("$v", lines[0].VatRate);
                ins.Parameters.AddWithValue("$reason", reason);
                ins.Parameters.AddWithValue("$now", now);
                id = (long)ins.ExecuteScalar()!;
            }

            InsertLinesTx(tx, id, lines);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }

        return new ChangeOrder
        {
            Id = id,
            ContractId = contractId,
            Code = code,
            Title = title,
            Amount = amount,
            VatRate = lines[0].VatRate,
            Status = ChangeOrderStatus.Nhap,
            Reason = reason,
            CreatedAtUtc = DateTime.Parse(now, System.Globalization.CultureInfo.InvariantCulture),
        };
    }

    /// <summary>Việc 127 (SPEC-N1): hạng mục dòng của 1 phụ lục, theo thứ tự dòng.</summary>
    public List<ChangeOrderLine> ListLines(long changeOrderId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, ChangeOrderId, Description, Quantity, Unit, UnitPrice, VatRate, [Order]
            FROM ChangeOrderLines WHERE ChangeOrderId = $c ORDER BY [Order], Id;
            """;
        cmd.Parameters.AddWithValue("$c", changeOrderId);
        using var r = cmd.ExecuteReader();
        var list = new List<ChangeOrderLine>();
        while (r.Read())
        {
            list.Add(new ChangeOrderLine
            {
                Id = r.GetInt64(0),
                ChangeOrderId = r.GetInt64(1),
                Description = r.GetString(2),
                Quantity = r.GetDouble(3),
                Unit = r.GetString(4),
                UnitPrice = r.GetInt64(5),
                VatRate = r.GetDouble(6),
                Order = r.GetInt32(7),
            });
        }

        return list;
    }

    /// <summary>Việc 127 (STD-C5 + SPEC-N1): tổng 1 phụ lục đã gồm VAT — Σ dòng
    /// (số lượng × đơn giá × (1 + VAT/100), làm tròn từng dòng như ComputeTotals);
    /// phụ lục cũ chưa có dòng thì Amount × (1 + VatRate/100).</summary>
    public long TotalIncludingVat(long changeOrderId)
    {
        var co = GetById(changeOrderId) ?? throw new RuleException("Phụ lục không tồn tại.");
        var lines = ListLines(changeOrderId);
        if (lines.Count == 0)
            return (long)Math.Round(co.Amount * (1 + co.VatRate / 100.0));
        return lines.Sum(l => (long)Math.Round(l.Amount * (1 + l.VatRate / 100.0)));
    }

    /// <summary>Việc 127 (SPEC-N1) — backfill 1 lần: phụ lục cũ (1 số + 1 VAT, chưa có
    /// dòng) chuyển thành 1 dòng duy nhất (mô tả = tiêu đề, số tiền = Amount, VAT =
    /// VatRate) — không mất dữ liệu. Idempotent: chỉ chạm phụ lục chưa có dòng nào.
    /// AppDb gọi 1 lần có cờ setting (xem EnsureViec127Backfills).</summary>
    public static int BackfillLegacyLines(AppDb db)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO ChangeOrderLines (ChangeOrderId, Description, Quantity, Unit, UnitPrice, VatRate, [Order])
            SELECT Id, Title, 1, '', Amount, VatRate, 0 FROM ChangeOrders
            WHERE NOT EXISTS (SELECT 1 FROM ChangeOrderLines WHERE ChangeOrderId = ChangeOrders.Id);
            """;
        return cmd.ExecuteNonQuery();
    }

    public List<ChangeOrder> ListByContract(long contractId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, ContractId, Code, Title, Amount, VatRate, Status, RejectReason, Reason, CreatedAtUtc, ApprovedAtUtc
            FROM ChangeOrders WHERE ContractId = $c ORDER BY Id;
            """;
        cmd.Parameters.AddWithValue("$c", contractId);
        using var r = cmd.ExecuteReader();
        var list = new List<ChangeOrder>();
        while (r.Read())
        {
            list.Add(new ChangeOrder
            {
                Id = r.GetInt64(0),
                ContractId = r.GetInt64(1),
                Code = r.GetString(2),
                Title = r.GetString(3),
                Amount = r.GetInt64(4),
                VatRate = r.GetDouble(5),
                Status = (ChangeOrderStatus)r.GetInt32(6),
                RejectReason = r.GetString(7),
                Reason = r.GetString(8),
                CreatedAtUtc = DateTime.Parse(r.GetString(9), System.Globalization.CultureInfo.InvariantCulture),
                ApprovedAtUtc = r.IsDBNull(10) ? null : DateTime.Parse(r.GetString(10), System.Globalization.CultureInfo.InvariantCulture),
            });
        }

        return list;
    }

    /// <summary>R18 — Gửi duyệt phụ lục (Nháp → Chờ duyệt, kế hoạch §2.15):
    /// người tạo phụ lục (key <c>changeorder.create</c> — Quản lý/Sale mặc định)
    /// gửi lên để Quản lý/Admin duyệt. Duyệt/Từ chối chỉ đi từ Chờ duyệt.</summary>
    public ChangeOrder SubmitForApproval(User actor, long changeOrderId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ChangeOrderCreate);
        var co = GetById(changeOrderId) ?? throw new RuleException("Phụ lục không tồn tại.");
        if (co.Status != ChangeOrderStatus.Nhap)
            throw new RuleException("Chỉ gửi duyệt được phụ lục đang Nháp.");
        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE ChangeOrders SET Status = 1 WHERE Id = $id;";
        upd.Parameters.AddWithValue("$id", changeOrderId);
        upd.ExecuteNonQuery();
        co.Status = ChangeOrderStatus.ChoDuyet;
        return co;
    }

    /// <summary>R16 — Duyệt phụ lục (chỉ Quản lý/Admin — key <c>changeorder.approve</c>):
    /// R18 siết về đúng luồng §2.15 — CHỈ Chờ duyệt → Đã duyệt, ghi ApprovedAtUtc.
    /// Duyệt thẳng từ Nháp bị chặn (phải [Gửi duyệt] trước). Việc 128 (STD-N7):
    /// HĐ đã Hủy thì không duyệt được.</summary>
    public ChangeOrder Approve(User actor, long changeOrderId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ChangeOrderApprove);
        var co = GetById(changeOrderId) ?? throw new RuleException("Phụ lục không tồn tại.");
        RequireContractNotCancelled(co.ContractId);
        if (co.Status != ChangeOrderStatus.ChoDuyet)
            throw new RuleException("Chỉ duyệt được phụ lục đang Chờ duyệt.");
        var now = DateTime.UtcNow.ToString("o");
        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE ChangeOrders SET Status = 2, ApprovedAtUtc = $now WHERE Id = $id;";
        upd.Parameters.AddWithValue("$now", now);
        upd.Parameters.AddWithValue("$id", changeOrderId);
        upd.ExecuteNonQuery();
        co.Status = ChangeOrderStatus.DaDuyet;
        co.ApprovedAtUtc = DateTime.Parse(now, System.Globalization.CultureInfo.InvariantCulture);
        return co;
    }

    /// <summary>R16 — Từ chối phụ lục (chỉ Quản lý/Admin): R18 siết về đúng luồng
    /// §2.15 — CHỈ Chờ duyệt → Từ chối. Lý do bắt buộc (ghi RejectReason).
    /// Việc 128 (STD-N7): HĐ đã Hủy thì không từ chối được.</summary>
    public ChangeOrder Reject(User actor, long changeOrderId, string reason)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ChangeOrderApprove);
        reason = (reason ?? "").Trim();
        if (reason.Length == 0)
            throw new RuleException("Từ chối phụ lục phải nhập lý do.");
        var co = GetById(changeOrderId) ?? throw new RuleException("Phụ lục không tồn tại.");
        RequireContractNotCancelled(co.ContractId);
        if (co.Status != ChangeOrderStatus.ChoDuyet)
            throw new RuleException("Chỉ từ chối được phụ lục đang Chờ duyệt.");
        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE ChangeOrders SET Status = 3, RejectReason = $r WHERE Id = $id;";
        upd.Parameters.AddWithValue("$r", reason);
        upd.Parameters.AddWithValue("$id", changeOrderId);
        upd.ExecuteNonQuery();
        co.Status = ChangeOrderStatus.TuChoi;
        co.RejectReason = reason;
        return co;
    }

    /// <summary>Việc 128 (STD-N7): phụ lục chỉ được thêm/duyệt/từ chối khi HĐ
    /// chưa bị hủy — HĐ đã Hủy là hồ sơ đóng, mọi thao tác phụ lục trên đó đều
    /// là lỗi âm thầm (doanh thu không cộng vì <see cref="ContractService.RevenueForFinance"/>
    /// chỉ tính HĐ Đã ký/Hoàn tất thanh toán). HĐ Chưa ký vẫn được soạn phụ lục
    /// Nháp (quy ước R18: "Phụ lục không cần HĐ đã ký" — R1/R3/R18 khóa lại);
    /// HĐ Hoàn tất thanh toán vẫn nhận phụ lục (phát sinh thêm → khách trả thêm).
    /// Ném <see cref="RuleException"/> khi HĐ không tồn tại hoặc đã Hủy.</summary>
    private ContractStatus RequireContractNotCancelled(long contractId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Status FROM Contracts WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", contractId);
        var value = cmd.ExecuteScalar();
        if (value is null) throw new RuleException("Hợp đồng không tồn tại.");
        var status = (ContractStatus)Convert.ToInt32(value);
        if (status == ContractStatus.Huy)
            throw new RuleException("Hợp đồng đã hủy — không thêm/duyệt/từ chối phụ lục được.");
        return status;
    }

    /// <summary>Việc 130, vòng W1 (STD-G1): đọc 1 phụ lục — mở public để
    /// <see cref="ContractService.ComposeChangeOrderApprovedMessage"/> dùng chung,
    /// không map tay lại.</summary>
    public ChangeOrder? GetById(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, ContractId, Code, Title, Amount, VatRate, Status, RejectReason, Reason, CreatedAtUtc, ApprovedAtUtc
            FROM ChangeOrders WHERE Id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new ChangeOrder
        {
            Id = r.GetInt64(0),
            ContractId = r.GetInt64(1),
            Code = r.GetString(2),
            Title = r.GetString(3),
            Amount = r.GetInt64(4),
            VatRate = r.GetDouble(5),
            Status = (ChangeOrderStatus)r.GetInt32(6),
            RejectReason = r.GetString(7),
            Reason = r.GetString(8),
            CreatedAtUtc = DateTime.Parse(r.GetString(9), System.Globalization.CultureInfo.InvariantCulture),
            ApprovedAtUtc = r.IsDBNull(10) ? null : DateTime.Parse(r.GetString(10), System.Globalization.CultureInfo.InvariantCulture),
        };
    }

    private void InsertLinesTx(Microsoft.Data.Sqlite.SqliteTransaction tx, long changeOrderId,
        IReadOnlyList<ChangeOrderLineDraft> lines)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            using var ins = _db.Conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = """
                INSERT INTO ChangeOrderLines (ChangeOrderId, Description, Quantity, Unit, UnitPrice, VatRate, [Order])
                VALUES ($c, $d, $q, $u, $p, $v, $o);
                """;
            ins.Parameters.AddWithValue("$c", changeOrderId);
            ins.Parameters.AddWithValue("$d", lines[i].Description.Trim());
            ins.Parameters.AddWithValue("$q", lines[i].Quantity);
            ins.Parameters.AddWithValue("$u", (lines[i].Unit ?? "").Trim());
            ins.Parameters.AddWithValue("$p", lines[i].UnitPrice);
            ins.Parameters.AddWithValue("$v", lines[i].VatRate);
            ins.Parameters.AddWithValue("$o", i);
            ins.ExecuteNonQuery();
        }
    }
}
