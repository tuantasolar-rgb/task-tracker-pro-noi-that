namespace TaskTrackerPro.Core;

/// <summary>R2 — 1 dòng trong danh sách vai trò S6: định nghĩa vai trò + số người đang dùng.</summary>
public sealed record RoleListItem(long Id, string Name, bool IsBuiltIn, int UserCount);

/// <summary>
/// R2 — Vai trò đọc từ bảng Roles (spec V2.1 §C-S6/§B2, quyết việc 103 (9)):
/// KHÔNG hard-code 5 vai trò. Built-in (Id 0–4, seed từ enum Role) chỉ sửa tên,
/// không xóa. Vai trò tự thêm (Id &gt; 4) xóa được khi chưa có người nào gán —
/// có người gán thì CHẶN XÓA.
/// </summary>
public sealed class RoleService
{
    private readonly AppDb _db;

    public RoleService(AppDb db) => _db = db;

    /// <summary>Danh sách vai trò theo SortOrder + số người đang dùng mỗi vai trò.
    /// Người dùng đếm theo RoleId; dòng RoleId NULL (dữ liệu cũ) đếm theo cột Role enum.</summary>
    public List<RoleListItem> ListRoles()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT r.Id, r.Name, r.IsBuiltIn,
                (SELECT COUNT(*) FROM Users u
                  WHERE u.RoleId = r.Id OR (u.RoleId IS NULL AND u.Role = r.Id))
            FROM Roles r ORDER BY r.SortOrder, r.Id;
            """;
        using var r = cmd.ExecuteReader();
        var list = new List<RoleListItem>();
        while (r.Read())
        {
            list.Add(new RoleListItem(r.GetInt64(0), r.GetString(1), r.GetInt32(2) == 1, r.GetInt32(3)));
        }

        return list;
    }

    public RoleDefinition? Get(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, IsBuiltIn, SortOrder FROM Roles WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new RoleDefinition
        {
            Id = r.GetInt64(0),
            Name = r.GetString(1),
            IsBuiltIn = r.GetInt32(2) == 1,
            SortOrder = r.GetInt32(3),
        };
    }

    /// <summary>Thêm vai trò mới (Id &gt; 4, IsBuiltIn = 0) + quyền đã chọn vào RolePermissions.
    /// Vòng sửa F-A2: chỉ người có <c>settings.manage</c> mới thêm được vai trò.</summary>
    public RoleDefinition AddRole(User actor, string name, IEnumerable<string> permissionKeys)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        name = (name ?? "").Trim();
        if (name.Length == 0) throw new RuleException("Tên vai trò không được để trống.");
        if (ListRoles().Any(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new RuleException($"Đã có vai trò tên “{name}”.");
        }

        var keys = ValidateKeys(permissionKeys);
        long id;
        using (var ins = _db.Conn.CreateCommand())
        {
            ins.CommandText = """
                INSERT INTO Roles (Id, Name, IsBuiltIn, SortOrder)
                SELECT COALESCE(MAX(Id), -1) + 1, $n, 0, COALESCE(MAX(SortOrder), -1) + 1 FROM Roles;
                SELECT last_insert_rowid();
                """;
            ins.Parameters.AddWithValue("$n", name);
            id = (long)ins.ExecuteScalar()!;
        }

        SetPermissions(actor, id, keys);
        return Get(id)!;
    }

    /// <summary>Đổi tên vai trò — built-in chỉ sửa tên (không xóa), vai trò tự thêm cũng đổi tên được.
    /// Vòng sửa F-A2: chỉ người có <c>settings.manage</c> mới đổi tên được vai trò.</summary>
    public void RenameRole(User actor, long id, string newName)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        _ = Get(id) ?? throw new RuleException("Vai trò không tồn tại.");
        newName = (newName ?? "").Trim();
        if (newName.Length == 0) throw new RuleException("Tên vai trò không được để trống.");
        if (ListRoles().Any(r => r.Id != id && string.Equals(r.Name, newName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new RuleException($"Đã có vai trò tên “{newName}”.");
        }

        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE Roles SET Name = $n WHERE Id = $id;";
        upd.Parameters.AddWithValue("$n", newName);
        upd.Parameters.AddWithValue("$id", id);
        upd.ExecuteNonQuery();
    }

    /// <summary>Xóa vai trò tự thêm khi chưa có người gán. Built-in → chặn;
    /// còn người gán → chặn (quyết việc 103 (9)). Quyền của vai trò xóa theo.
    /// Vòng sửa F-A2: chỉ người có <c>settings.manage</c> mới xóa được vai trò.</summary>
    public void DeleteRole(User actor, long id)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        var role = Get(id) ?? throw new RuleException("Vai trò không tồn tại.");
        if (role.IsBuiltIn) throw new RuleException($"Không xóa được vai trò mặc định “{role.Name}” — chỉ sửa tên.");
        var users = ListRoles().First(r => r.Id == id).UserCount;
        if (users > 0)
        {
            throw new RuleException($"Không xóa được vai trò “{role.Name}” vì còn {users} người dùng đang gán.");
        }

        using var del = _db.Conn.CreateCommand();
        del.CommandText = "DELETE FROM RolePermissions WHERE RoleId = $id; DELETE FROM Roles WHERE Id = $id;";
        del.Parameters.AddWithValue("$id", id);
        del.ExecuteNonQuery();
    }

    /// <summary>Các key quyền đang bật của vai trò, xếp theo thứ tự PermissionKeys.All.</summary>
    public List<string> ListPermissions(long roleId)
    {
        _ = Get(roleId) ?? throw new RuleException("Vai trò không tồn tại.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT PermissionKey FROM RolePermissions WHERE RoleId = $r AND Granted = 1;";
        cmd.Parameters.AddWithValue("$r", roleId);
        using var r = cmd.ExecuteReader();
        var granted = new HashSet<string>(StringComparer.Ordinal);
        while (r.Read()) granted.Add(r.GetString(0));
        return PermissionKeys.All.Where(k => granted.Contains(k)).ToList();
    }

    /// <summary>Ghi đè toàn bộ quyền của vai trò bằng tập key đã cho (key lạ → lỗi).
    /// Vòng sửa F-A2: ghi quyền cũng là thao tác quản trị — cùng guard <c>settings.manage</c>
    /// như AddRole (AddRole gọi nội bộ qua đây nên truyền actor theo).</summary>
    public void SetPermissions(User actor, long roleId, IEnumerable<string> permissionKeys)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        _ = Get(roleId) ?? throw new RuleException("Vai trò không tồn tại.");
        var keys = ValidateKeys(permissionKeys);
        using var del = _db.Conn.CreateCommand();
        del.CommandText = "DELETE FROM RolePermissions WHERE RoleId = $r;";
        del.Parameters.AddWithValue("$r", roleId);
        del.ExecuteNonQuery();
        foreach (var key in keys)
        {
            using var ins = _db.Conn.CreateCommand();
            ins.CommandText = "INSERT INTO RolePermissions (RoleId, PermissionKey, Granted) VALUES ($r, $k, 1);";
            ins.Parameters.AddWithValue("$r", roleId);
            ins.Parameters.AddWithValue("$k", key);
            ins.ExecuteNonQuery();
        }
    }

    private static List<string> ValidateKeys(IEnumerable<string> permissionKeys)
    {
        var keys = (permissionKeys ?? Enumerable.Empty<string>()).Distinct(StringComparer.Ordinal).ToList();
        foreach (var key in keys)
        {
            if (!PermissionKeys.All.Contains(key, StringComparer.Ordinal))
            {
                throw new RuleException($"Quyền không hợp lệ: “{key}”.");
            }
        }

        return keys;
    }
}
