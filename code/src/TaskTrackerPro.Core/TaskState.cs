namespace TaskTrackerPro.Core;

/// <summary>
/// R3 — Trạng thái người dùng đang đăng nhập: MỘT nguồn thật duy nhất (kế hoạch 110
/// §1.3-A1). Mọi view/service đọc <see cref="AppState.Tasks"/>.CurrentUser — KHÔNG tạo
/// TaskState/TaskService cục bộ mang trạng thái người dùng riêng (bài học CI lần 10:
/// check đặt user lên service cục bộ trong khi view đọc AppState.Tasks → T6/T7 đỏ).
/// </summary>
public sealed class TaskState
{
    private readonly AppDb _db;
    private User _current;

    public TaskState(AppDb db)
    {
        _db = db;
        _current = LoadDefaultUser();
    }

    /// <summary>Người dùng đang đăng nhập — nguồn thật duy nhất cho toàn app.</summary>
    public User CurrentUser => _current;

    public List<User> ListUsers()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Role, IsActive, RoleId FROM Users WHERE IsActive = 1 ORDER BY Id;";
        using var r = cmd.ExecuteReader();
        var list = new List<User>();
        while (r.Read()) list.Add(ReadUser(r));
        return list;
    }

    /// <summary>Đổi người dùng đang đăng nhập (thao tác thật của người dùng ở UserPicker).
    /// Gán ItemsSource/SelectedItem bằng code KHÔNG được gọi hàm này (bài học run #36).</summary>
    public void SwitchUser(long userId)
    {
        _current = GetUser(userId) ?? throw new RuleException("Người dùng không tồn tại.");
    }

    public User? GetUser(long userId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Role, IsActive, RoleId FROM Users WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", userId);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadUser(r) : null;
    }

    private User LoadDefaultUser()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Role, IsActive, RoleId FROM Users WHERE IsActive = 1 ORDER BY Id LIMIT 1;";
        using var r = cmd.ExecuteReader();
        if (!r.Read()) throw new InvalidOperationException("Chưa có người dùng nào — DB chưa seed người mặc định.");
        return ReadUser(r);
    }

    private static User ReadUser(System.Data.Common.DbDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Name = r.GetString(1),
        Role = (Role)r.GetInt32(2),
        IsActive = r.GetInt32(3) == 1,
        RoleId = r.IsDBNull(4) ? null : r.GetInt64(4),
    };
}
