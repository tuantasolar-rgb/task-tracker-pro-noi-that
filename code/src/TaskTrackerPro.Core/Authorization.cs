namespace TaskTrackerPro.Core;

/// <summary>
/// R3 — Chặn quyền ở TẦNG SERVICE (kế hoạch 110 §1.3-A2): mọi thao tác nhạy cảm
/// (Zalo, kho, báo giá, tài chính) kiểm quyền ở đây trước khi chạy, không chỉ ẩn nút
/// ở UI (code cũ: ZaloService không kiểm Role nào — ghi chú N1 việc 100).
/// Quyền đọc từ bảng RolePermissions theo vai trò hiệu lực của người dùng
/// (RoleId, fallback cột Role enum) — Admin sửa ở S6 có hiệu lực ngay.
/// </summary>
public static class Authorization
{
    /// <summary>Quyền đã cấp cho người dùng (từ DB, không dùng seed mặc định cứng).</summary>
    public static HashSet<string> PermissionsFor(AppDb db, User user)
    {
        var roleId = user.RoleId ?? (long)user.Role;
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "SELECT PermissionKey FROM RolePermissions WHERE RoleId = $r AND Granted = 1;";
        cmd.Parameters.AddWithValue("$r", roleId);
        using var r = cmd.ExecuteReader();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        while (r.Read()) keys.Add(r.GetString(0));
        return keys;
    }

    public static bool HasPermission(AppDb db, User user, string permissionKey) =>
        PermissionsFor(db, user).Contains(permissionKey);

    /// <summary>Chặn thao tác nhạy cảm ở tầng service — thiếu quyền thì ném RuleException.</summary>
    public static void RequirePermission(AppDb db, User user, string permissionKey)
    {
        if (!HasPermission(db, user, permissionKey))
            throw new RuleException($"Không có quyền thực hiện thao tác này ({permissionKey}).");
    }
}
