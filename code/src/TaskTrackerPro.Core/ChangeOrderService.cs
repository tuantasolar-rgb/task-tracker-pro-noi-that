namespace TaskTrackerPro.Core;

/// <summary>R1 — CRUD phụ lục phát sinh (S14). Chỉ CRUD: duyệt/từ chối + cộng doanh thu P&amp;L ở R16.
/// Mã PL-000001 dãy TOÀN CỤC (quyết việc 103 (3)), không khởi động lại theo từng hợp đồng.</summary>
public sealed class ChangeOrderService
{
    private readonly AppDb _db;

    public ChangeOrderService(AppDb db) => _db = db;

    /// <summary>Tạo phụ lục phát sinh. Vòng sửa F-A2: chỉ người có <c>changeorder.create</c>
    /// (Quản lý / Sale mặc định).</summary>
    public ChangeOrder Create(User actor, long contractId, string title, long amount, double vatRate)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ChangeOrderCreate);
        using (var check = _db.Conn.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(*) FROM Contracts WHERE Id = $id;";
            check.Parameters.AddWithValue("$id", contractId);
            if ((long)check.ExecuteScalar()! == 0) throw new RuleException("Hợp đồng không tồn tại.");
        }

        title = (title ?? "").Trim();
        if (title.Length == 0) throw new RuleException("Tiêu đề phụ lục không được để trống.");
        if (vatRate is < 0 or > 100) throw new RuleException("VAT phụ lục phải từ 0 đến 100%.");
        var code = NextCode();
        var now = DateTime.UtcNow.ToString("o");
        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = """
            INSERT INTO ChangeOrders (ContractId, Code, Title, Amount, VatRate, Status, RejectReason, CreatedAtUtc)
            VALUES ($c, $code, $t, $a, $v, 0, '', $now); SELECT last_insert_rowid();
            """;
        ins.Parameters.AddWithValue("$c", contractId);
        ins.Parameters.AddWithValue("$code", code);
        ins.Parameters.AddWithValue("$t", title);
        ins.Parameters.AddWithValue("$a", amount);
        ins.Parameters.AddWithValue("$v", vatRate);
        ins.Parameters.AddWithValue("$now", now);
        var id = (long)ins.ExecuteScalar()!;
        return new ChangeOrder
        {
            Id = id,
            ContractId = contractId,
            Code = code,
            Title = title,
            Amount = amount,
            VatRate = vatRate,
            Status = ChangeOrderStatus.Nhap,
            CreatedAtUtc = DateTime.Parse(now, System.Globalization.CultureInfo.InvariantCulture),
        };
    }

    public List<ChangeOrder> ListByContract(long contractId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, ContractId, Code, Title, Amount, VatRate, Status, RejectReason, CreatedAtUtc, ApprovedAtUtc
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
                CreatedAtUtc = DateTime.Parse(r.GetString(8), System.Globalization.CultureInfo.InvariantCulture),
                ApprovedAtUtc = r.IsDBNull(9) ? null : DateTime.Parse(r.GetString(9), System.Globalization.CultureInfo.InvariantCulture),
            });
        }

        return list;
    }

    /// <summary>Mã phụ lục tiếp theo trong dãy toàn cục: PL-000001, PL-000002, ...
    /// Lấy max hậu tố số trong mọi mã PL- đã có (kể cả mã tạo tay lệch chuẩn cũng tính nếu parse được).</summary>
    private string NextCode()
    {
        var max = 0;
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Code FROM ChangeOrders WHERE Code LIKE 'PL-%';";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var code = r.GetString(0);
            if (code.Length > 3 && int.TryParse(code.AsSpan(3), out var n) && n > max) max = n;
        }

        return $"PL-{max + 1:D6}";
    }
}
