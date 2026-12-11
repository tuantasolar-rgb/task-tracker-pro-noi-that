namespace TaskTrackerPro.Core;

/// <summary>R1 — CRUD nhà cung cấp (S6/S8/S10). Chỉ CRUD: không logic trừ tồn, không gợi ý PO.
/// Xóa chặn khi còn phiếu kho tham chiếu theo tên (StockSlips.Supplier vẫn là TEXT tự do ở R1;
/// chuyển sang SupplierId + chặn theo Id ở R3/R4 khi S10 dùng dropdown).</summary>
public sealed class SupplierService
{
    private readonly AppDb _db;

    public SupplierService(AppDb db) => _db = db;

    public List<Supplier> List()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Phone, Note FROM Suppliers ORDER BY Name;";
        using var r = cmd.ExecuteReader();
        var list = new List<Supplier>();
        while (r.Read())
        {
            list.Add(new Supplier
            {
                Id = r.GetInt64(0),
                Name = r.GetString(1),
                Phone = r.GetString(2),
                Note = r.GetString(3),
            });
        }

        return list;
    }

    public Supplier? Get(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Phone, Note FROM Suppliers WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Supplier { Id = r.GetInt64(0), Name = r.GetString(1), Phone = r.GetString(2), Note = r.GetString(3) };
    }

    /// <summary>Thêm nhà cung cấp. Vòng sửa F-A2: chỉ người có <c>settings.manage</c>.</summary>
    public Supplier Add(User actor, string name, string phone, string note)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        name = (name ?? "").Trim();
        if (name.Length == 0) throw new RuleException("Tên nhà cung cấp không được để trống.");
        if (List().Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new RuleException($"Đã có nhà cung cấp tên “{name}”.");
        }

        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = "INSERT INTO Suppliers (Name, Phone, Note) VALUES ($n, $p, $t); SELECT last_insert_rowid();";
        ins.Parameters.AddWithValue("$n", name);
        ins.Parameters.AddWithValue("$p", (phone ?? "").Trim());
        ins.Parameters.AddWithValue("$t", (note ?? "").Trim());
        var id = (long)ins.ExecuteScalar()!;
        return Get(id)!;
    }

    /// <summary>Sửa nhà cung cấp. Vòng sửa F-A2: chỉ người có <c>settings.manage</c>.</summary>
    public void Update(User actor, long id, string name, string phone, string note)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        if (Get(id) is null) throw new RuleException("Nhà cung cấp không tồn tại.");
        name = (name ?? "").Trim();
        if (name.Length == 0) throw new RuleException("Tên nhà cung cấp không được để trống.");
        if (List().Any(s => s.Id != id && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new RuleException($"Đã có nhà cung cấp tên “{name}”.");
        }

        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE Suppliers SET Name = $n, Phone = $p, Note = $t WHERE Id = $id;";
        upd.Parameters.AddWithValue("$n", name);
        upd.Parameters.AddWithValue("$p", (phone ?? "").Trim());
        upd.Parameters.AddWithValue("$t", (note ?? "").Trim());
        upd.Parameters.AddWithValue("$id", id);
        upd.ExecuteNonQuery();
    }

    /// <summary>Xóa nhà cung cấp. Vòng sửa F-A2: chỉ người có <c>settings.manage</c>.</summary>
    public void Delete(User actor, long id)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        var existing = Get(id) ?? throw new RuleException("Nhà cung cấp không tồn tại.");
        using var count = _db.Conn.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM StockSlips WHERE TRIM(Supplier) = $n COLLATE NOCASE;";
        count.Parameters.AddWithValue("$n", existing.Name.Trim());
        var references = (long)count.ExecuteScalar()!;
        if (references > 0)
        {
            // R2 (S6): báo đúng số phiếu tham chiếu — "Không xóa được vì còn N phiếu tham chiếu".
            throw new RuleException($"Không xóa được vì còn {references} phiếu tham chiếu.");
        }

        using var del = _db.Conn.CreateCommand();
        del.CommandText = "DELETE FROM Suppliers WHERE Id = $id;";
        del.Parameters.AddWithValue("$id", id);
        del.ExecuteNonQuery();
    }
}
