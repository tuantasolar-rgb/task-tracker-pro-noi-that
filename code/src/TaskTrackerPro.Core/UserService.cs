namespace TaskTrackerPro.Core;

/// <summary>R2 — 1 dòng trong danh sách người dùng S6: tên + tên vai trò đã giải từ Roles.</summary>
public sealed record UserListItem(long Id, string Name, string RoleName, bool IsActive);

/// <summary>
/// R2 — Người dùng cho hàng "Thêm người" ở S6 (spec V2.1 §C-S6): dropdown vai trò đọc
/// từ bảng Roles; gán vào vai trò tự thêm ghi Users.RoleId. Cột Role enum cũ vẫn ghi:
/// vai trò built-in (Id 0–4) ghi đúng enum; vai trò tự thêm (Id &gt; 4, không có enum)
/// ghi Role = Thợ làm giá trị dự phòng — RoleId mới là nguồn thật, Role chỉ để tương
/// thích dữ liệu cũ (migration R1 backfill RoleId = Role).
/// </summary>
public sealed class UserService
{
    private readonly AppDb _db;

    public UserService(AppDb db) => _db = db;

    /// <summary>Danh sách người dùng + tên vai trò (từ Roles theo RoleId; dòng RoleId NULL
    /// thì theo cột Role enum cũ).</summary>
    public List<UserListItem> List()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT u.Id, u.Name, u.Role, u.IsActive, r.Name
            FROM Users u LEFT JOIN Roles r ON r.Id = u.RoleId ORDER BY u.Name;
            """;
        using var r = cmd.ExecuteReader();
        var list = new List<UserListItem>();
        while (r.Read())
        {
            var roleName = r.IsDBNull(4) ? RoleNames.NameOf((Role)r.GetInt32(2)) : r.GetString(4);
            list.Add(new UserListItem(r.GetInt64(0), r.GetString(1), roleName, r.GetInt32(3) == 1));
        }

        return list;
    }

    public User? Get(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Role, IsActive, RoleId FROM Users WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new User
        {
            Id = r.GetInt64(0),
            Name = r.GetString(1),
            Role = (Role)r.GetInt32(2),
            IsActive = r.GetInt32(3) == 1,
            RoleId = r.IsDBNull(4) ? null : r.GetInt64(4),
        };
    }

    /// <summary>Thêm người dùng mới. Vòng sửa F-A2: chỉ người có
    /// <c>settings.manage</c> mới thêm được người dùng (kể cả thêm với vai trò Quản lý).</summary>
    public User Add(User actor, string name, long roleId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        name = (name ?? "").Trim();
        if (name.Length == 0) throw new RuleException("Tên người dùng không được để trống.");
        if (new RoleService(_db).Get(roleId) is null) throw new RuleException("Vai trò không tồn tại.");
        var legacyRole = roleId is >= 0 and <= 4 ? (Role)roleId : Role.Tho;
        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = """
            INSERT INTO Users (Name, Role, RoleId, IsActive) VALUES ($n, $r, $rid, 1);
            SELECT last_insert_rowid();
            """;
        ins.Parameters.AddWithValue("$n", name);
        ins.Parameters.AddWithValue("$r", (int)legacyRole);
        ins.Parameters.AddWithValue("$rid", roleId);
        var id = (long)ins.ExecuteScalar()!;
        return Get(id)!;
    }
}
