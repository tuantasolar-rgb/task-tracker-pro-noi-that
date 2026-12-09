// Nghiệp vụ V1 — KE-HOACH.md 7.1 (đúng 10 mục) + THIET-KE-UI.md.
// Mọi đổi trạng thái đều ghi AuditLog. Không xóa việc — chỉ Hủy, giữ lịch sử.
// Quyền tối thiểu (7.1.10): ai cũng xem được việc của mình; chỉ người giao /
// quản lý mới giao/sửa việc của người khác; người nhận tự bắt đầu/hoàn thành
// việc của mình; chỉ Giám sát/Quản lý được nghiệm thu.

using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

public sealed class RuleException : Exception
{
    public RuleException(string message) : base(message) { }
}

/// <summary>V1.1: lọc dữ liệu mẫu trong S1. Mặc định All = hiện cả thật lẫn mẫu (đang test).</summary>
public enum SampleFilter { All = 0, OnlySamples = 1, OnlyReal = 2 }

/// <summary>V2-15 T10 (§D5): cột sắp xếp của chế độ Bảng (S1). Mặc định Hạn —
/// trùng thứ tự mặc định cũ của ListTasks (Hạn tăng dần).
/// F4 (việc 104): thêm Tiêu đề/Dự án/Người — đúng chữ spec §D5 (sắp xếp được
/// mọi cột); Người sắp xếp theo TÊN HIỂN THỊ (join Users), không theo AssigneeId;
/// Trạng thái giữ theo thứ tự pipeline (giá trị enum = thứ tự pipeline).</summary>
public enum TaskSortColumn { DueDate = 0, Code = 1, Status = 2, Percent = 3, Title = 4, Project = 5, Assignee = 6 }

public sealed class TaskFilter
{
    public long? ProjectId { get; set; }
    public long? AssigneeId { get; set; }
    public WorkTaskStatus? Status { get; set; }
    public Priority? Priority { get; set; }
    public bool? Overdue { get; set; }
    public bool? WaitingApproval { get; set; }
    public bool? MaterialShortage { get; set; }
    public string? Search { get; set; }
    /// <summary>V2-15 T10 (§D5): lọc việc hạn đúng 1 ngày — bấm ô Workload (S2)
    /// mở S1 đã lọc theo người + ngày đó. Null = không lọc.</summary>
    public DateOnly? DueDate { get; set; }
    /// <summary>V2-15 T10 (§D5): sắp xếp chế độ Bảng (S1) — bấm tiêu đề cột.
    /// Mặc định Hạn tăng dần (giữ thứ tự cũ).</summary>
    public TaskSortColumn SortBy { get; set; } = TaskSortColumn.DueDate;
    public bool SortDescending { get; set; }
    public SampleFilter Sample { get; set; } = SampleFilter.All;
    /// <summary>V1.2 (drill-down BĐ3): lọc theo ngày hoàn thành (date(CompletedAtUtc)).
    /// Việc chưa hoàn thành (CompletedAtUtc NULL) tự loại. Null = không lọc.</summary>
    public DateOnly? CompletedFrom { get; set; }
    public DateOnly? CompletedTo { get; set; }
    /// <summary>V1.2 (drill-down + phạm vi quyền dashboard): chỉ việc user tham gia
    /// (AssigneeId / AssignerId / SupporterId). Null = không lọc.</summary>
    public long? VisibleToUserId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

/// <summary>V1.1: tiền tố hiển thị của dữ liệu mẫu. Chỉ là hiển thị thêm — khóa phạm vi là SampleBatchId.</summary>
public static class SamplePrefix
{
    public const string Text = "[MẪU] ";
    public static string Ensure(string name) =>
        string.IsNullOrWhiteSpace(name) ? name
        : name.StartsWith(Text, StringComparison.Ordinal) ? name : Text + name.TrimStart();
}

public sealed class TaskService
{
    private readonly AppDb _db;
    public AppSettings Settings { get; private set; }
    public User CurrentUser { get; set; }

    public TaskService(AppDb db, User currentUser)
    {
        _db = db;
        Settings = db.LoadSettings();
        CurrentUser = currentUser;
    }

    public void ReloadSettings() => Settings = _db.LoadSettings();
    public void SaveSettings(AppSettings s) { _db.SaveSettings(s); Settings = s; }

    // ---------- Mã tự sinh ----------

    /// <summary>Mã việc TT-000001 tăng tuần tự theo MAX số hiện có. Không cho sửa tay.</summary>
    public string NextTaskCode()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Code FROM Tasks WHERE Code LIKE 'TT-%' ORDER BY Id DESC LIMIT 1;";
        var last = cmd.ExecuteScalar() as string;
        var n = 0;
        if (last != null && last.Length > 3 && int.TryParse(last[3..], out var v)) n = v;
        return $"TT-{(n + 1):D6}";
    }

    public string NextProjectCode()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Code FROM Projects WHERE Code LIKE 'DA-%' ORDER BY Id DESC LIMIT 1;";
        var last = cmd.ExecuteScalar() as string;
        var n = 0;
        if (last != null && last.Length > 3 && int.TryParse(last[3..], out var v)) n = v;
        return $"DA-{(n + 1):D6}";
    }

    // ---------- Người dùng / Dự án ----------

    public List<User> ListUsers(bool activeOnly = true)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Role, IsActive FROM Users " +
                          (activeOnly ? "WHERE IsActive = 1 " : "") + "ORDER BY Name;";
        using var r = cmd.ExecuteReader();
        var list = new List<User>();
        while (r.Read()) list.Add(new User { Id = r.GetInt64(0), Name = r.GetString(1), Role = (Role)r.GetInt32(2), IsActive = r.GetInt32(3) == 1 });
        return list;
    }

    /// <summary>Người dùng mặc định khi mở app: tài khoản Quản lý khi có. ListUsers xếp
    /// theo Tên nên First() có thể là thợ (vd. "An" xếp trước "Quản lý") — khi đó nhóm
    /// Dữ liệu mẫu (V1.1, chỉ Admin thấy) biến mất và không có đường nào tạo đợt mẫu.
    /// Không có Quản lý thì lấy người đầu tiên như trước.</summary>
    public static User PickDefaultUser(List<User> users) =>
        users.FirstOrDefault(u => u.Role == Role.QuanLy) ?? users.First();

    public User AddUser(string name, Role role)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên người dùng không được để trống.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Users (Name, Role, IsActive) VALUES ($n, $r, 1); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$n", name.Trim());
        cmd.Parameters.AddWithValue("$r", (int)role);
        var id = (long)cmd.ExecuteScalar()!;
        return new User { Id = id, Name = name.Trim(), Role = role, IsActive = true };
    }

    public Project AddProject(string name, string customer, string address, DateOnly? start, DateOnly? end, string manager)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên dự án không được để trống.");
        using var tx = _db.Conn.BeginTransaction();
        var p = AddProjectTx(name, customer, address, start, end, manager, tx);
        tx.Commit();
        return p;
    }

    /// <summary>Tạo dự án trong 1 transaction có sẵn (dùng khi tạo dự án từ báo giá V2:
    /// dự án + việc + phiếu xuất kho phải commit hoặc rollback cùng nhau).
    /// Ghi AuditLog trong cùng transaction. Không commit — caller commit.</summary>
    internal Project AddProjectTx(string name, string customer, string address, DateOnly? start, DateOnly? end, string manager, SqliteTransaction tx)
    {
        var code = NextProjectCode();
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO Projects (Code, Name, Customer, Address, StartDate, EndDate, Manager)
            VALUES ($c, $n, $cu, $a, $s, $e, $m); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name.Trim());
        cmd.Parameters.AddWithValue("$cu", customer.Trim());
        cmd.Parameters.AddWithValue("$a", address.Trim());
        cmd.Parameters.AddWithValue("$s", (object?)start?.ToString("yyyy-MM-dd") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$e", (object?)end?.ToString("yyyy-MM-dd") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$m", manager.Trim());
        var id = (long)cmd.ExecuteScalar()!;
        AuditTx(tx, null, "tạo dự án", $"{code} — {name.Trim()}");
        return new Project { Id = id, Code = code, Name = name.Trim(), Customer = customer.Trim(), Address = address.Trim(), StartDate = start, EndDate = end, Manager = manager.Trim() };
    }

    /// <summary>Ghi AuditLog trong 1 transaction có sẵn (bản trong-transaction của Audit).
    /// Dùng khi tạo dự án từ báo giá V2 — lịch sử phải rollback cùng dữ liệu.</summary>
    internal void AuditTx(SqliteTransaction tx, long? taskId, string action, string detail)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO AuditLog (TaskId, UserId, Action, Detail, AtUtc) VALUES ($t, $u, $a, $d, $now);";
        cmd.Parameters.AddWithValue("$t", (object?)taskId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$u", CurrentUser.Id);
        cmd.Parameters.AddWithValue("$a", action);
        cmd.Parameters.AddWithValue("$d", detail);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    public List<Project> ListProjects()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Code, Name, Customer, Address, StartDate, EndDate, Manager, Status, SampleBatchId FROM Projects ORDER BY Id DESC;";
        using var r = cmd.ExecuteReader();
        var list = new List<Project>();
        while (r.Read()) list.Add(new Project
        {
            Id = r.GetInt64(0),
            Code = r.GetString(1),
            Name = r.GetString(2),
            Customer = r.GetString(3),
            Address = r.GetString(4),
            StartDate = r.IsDBNull(5) ? null : DateOnly.Parse(r.GetString(5)),
            EndDate = r.IsDBNull(6) ? null : DateOnly.Parse(r.GetString(6)),
            Manager = r.GetString(7),
            Status = r.GetString(8),
            SampleBatchId = r.IsDBNull(9) ? null : r.GetInt64(9)
        });
        return list;
    }

    public Project? GetProject(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Code, Name, Customer, Address, StartDate, EndDate, Manager, Status, SampleBatchId FROM Projects WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Project
        {
            Id = r.GetInt64(0),
            Code = r.GetString(1),
            Name = r.GetString(2),
            Customer = r.GetString(3),
            Address = r.GetString(4),
            StartDate = r.IsDBNull(5) ? null : DateOnly.Parse(r.GetString(5)),
            EndDate = r.IsDBNull(6) ? null : DateOnly.Parse(r.GetString(6)),
            Manager = r.GetString(7),
            Status = r.GetString(8),
            SampleBatchId = r.IsDBNull(9) ? null : r.GetInt64(9)
        };
    }

    /// <summary>Người dùng có tồn tại không — kiểm tra trước khi insert để lỗi là RuleException tiếng Việt, không phải lỗi FK thô (F11).</summary>
    private void RequireUserExists(long userId, string message)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Users WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", userId);
        if ((long)cmd.ExecuteScalar()! == 0) throw new RuleException(message);
    }

    /// <summary>Sửa dự án (7.1.1: tạo/xem/sửa dự án). Chỉ người giao / quản lý mới sửa — giữ cùng quy tắc với sửa việc.
    /// V1.1: dự án mẫu giữ lại tiền tố [MẪU] khi lưu (người dùng gỡ tay thì hệ thống thêm lại).</summary>
    public void UpdateProject(long projectId, string name, string customer, string address, DateOnly? start, DateOnly? end, string manager)
    {
        var existing = GetProject(projectId) ?? throw new RuleException("Dự án không tồn tại.");
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên dự án không được để trống.");
        if (existing.IsSample) name = SamplePrefix.Ensure(name);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Projects SET Name=$n, Customer=$cu, Address=$a, StartDate=$s, EndDate=$e, Manager=$m WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$n", name.Trim());
        cmd.Parameters.AddWithValue("$cu", customer.Trim());
        cmd.Parameters.AddWithValue("$a", address.Trim());
        cmd.Parameters.AddWithValue("$s", (object?)start?.ToString("yyyy-MM-dd") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$e", (object?)end?.ToString("yyyy-MM-dd") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$m", manager.Trim());
        cmd.Parameters.AddWithValue("$id", projectId);
        cmd.ExecuteNonQuery();
        Audit(null, "sửa dự án", name.Trim());
    }

    // ---------- Việc ----------

    /// <summary>Tạo việc. Người giao tự lấy từ tài khoản đăng nhập — không cho chọn người giao khác.</summary>
    public WorkTask AddTask(string title, long projectId, string location, long assigneeId,
        DateOnly dueDate, DateOnly? startDate, Priority priority, Stage stage,
        string description, long? supporterId, IEnumerable<string>? checklistSteps, string? codeOverride = null)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new RuleException("Tiêu đề việc không được để trống.");
        if (string.IsNullOrWhiteSpace(location)) throw new RuleException("Vị trí (phòng/khu vực) không được để trống.");
        if (GetProject(projectId) is null) throw new RuleException("Dự án không tồn tại.");
        RequireUserExists(assigneeId, "Người làm không tồn tại.");
        if (supporterId is not null) RequireUserExists(supporterId.Value, "Người hỗ trợ không tồn tại.");
        if (dueDate < DateOnly.FromDateTime(DateTime.UtcNow) && startDate is null)
        {
            // Cho tạo việc quá hạn (VD nhập lại việc cũ) — chỉ cảnh báo ở UI, không chặn ở đây.
        }

        var code = codeOverride is { Length: > 0 } ? codeOverride.Trim() : NextTaskCode();
        if (codeOverride is { Length: > 0 })
        {
            using var chk = _db.Conn.CreateCommand();
            chk.CommandText = "SELECT COUNT(*) FROM Tasks WHERE Code = $c;";
            chk.Parameters.AddWithValue("$c", code);
            if ((long)chk.ExecuteScalar()! > 0) throw new RuleException($"Mã việc {code} đã tồn tại.");
        }
        using var tx = _db.Conn.BeginTransaction();
        var id = AddTaskTx(title, projectId, location, assigneeId, dueDate, startDate,
            priority, stage, description, supporterId, checklistSteps, tx, code);
        tx.Commit();
        return GetTask(id)!;
    }

    /// <summary>Tạo việc trong 1 transaction có sẵn (dùng khi tạo dự án từ báo giá V2
    /// hoặc từ mẫu 5 bước: nhiều việc phải commit hoặc rollback cùng nhau).
    /// Mã việc đã được chốt trước (NextTaskCode nhìn thấy cả dòng chưa commit trên cùng
    /// kết nối nên mã tăng tuần tự đúng). Ghi AuditLog trong cùng transaction.
    /// Không commit — caller commit. Không kiểm tra lại tiêu đề/dự án/người làm
    /// (caller đã kiểm tra) — chỉ chèn + checklist.</summary>
    internal long AddTaskTx(string title, long projectId, string location, long assigneeId,
        DateOnly dueDate, DateOnly? startDate, Priority priority, Stage stage,
        string description, long? supporterId, IEnumerable<string>? checklistSteps,
        SqliteTransaction tx, string code)
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage,
                AssignerId, AssigneeId, SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc)
            VALUES ($c, $t, $d, $p, $l, $s, $ag, $ae, $sp, $pr, 0, $sd, $dd, $now, $now);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$t", title.Trim());
        cmd.Parameters.AddWithValue("$d", description.Trim());
        cmd.Parameters.AddWithValue("$p", projectId);
        cmd.Parameters.AddWithValue("$l", location.Trim());
        cmd.Parameters.AddWithValue("$s", (int)stage);
        cmd.Parameters.AddWithValue("$ag", CurrentUser.Id);
        cmd.Parameters.AddWithValue("$ae", assigneeId);
        cmd.Parameters.AddWithValue("$sp", (object?)supporterId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$pr", (int)priority);
        cmd.Parameters.AddWithValue("$sd", (object?)startDate?.ToString("yyyy-MM-dd") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$dd", dueDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$now", now);
        var id = (long)cmd.ExecuteScalar()!;

        var order = 0;
        foreach (var step in checklistSteps ?? Enumerable.Empty<string>())
        {
            if (string.IsNullOrWhiteSpace(step)) continue;
            using var ci = _db.Conn.CreateCommand();
            ci.Transaction = tx;
            ci.CommandText = "INSERT INTO ChecklistItems (TaskId, Title, [Order]) VALUES ($t, $ti, $o);";
            ci.Parameters.AddWithValue("$t", id);
            ci.Parameters.AddWithValue("$ti", step.Trim());
            ci.Parameters.AddWithValue("$o", order++);
            ci.ExecuteNonQuery();
        }
        AuditTx(tx, id, "tạo việc", $"{code} — {title.Trim()}");
        return id;
    }

    public void UpdateTask(long taskId, string title, string location, long assigneeId,
        DateOnly dueDate, DateOnly? startDate, Priority priority, Stage stage, string description, long? supporterId)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        RequireCanEdit(task);
        if (string.IsNullOrWhiteSpace(title)) throw new RuleException("Tiêu đề việc không được để trống.");
        // V1.1: việc mẫu giữ lại tiền tố [MẪU] khi lưu (người dùng gỡ tay thì hệ thống thêm lại).
        if (task.IsSample) title = SamplePrefix.Ensure(title);
        if (string.IsNullOrWhiteSpace(location)) throw new RuleException("Vị trí (phòng/khu vực) không được để trống.");
        RequireUserExists(assigneeId, "Người làm không tồn tại.");
        if (supporterId is not null) RequireUserExists(supporterId.Value, "Người hỗ trợ không tồn tại.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            UPDATE Tasks SET Title=$t, Location=$l, AssigneeId=$ae, DueDate=$dd, StartDate=$sd,
                Priority=$pr, Stage=$s, Description=$d, SupporterId=$sp, UpdatedAtUtc=$now WHERE Id=$id;
            """;
        cmd.Parameters.AddWithValue("$t", title.Trim());
        cmd.Parameters.AddWithValue("$l", location.Trim());
        cmd.Parameters.AddWithValue("$ae", assigneeId);
        cmd.Parameters.AddWithValue("$dd", dueDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$sd", (object?)startDate?.ToString("yyyy-MM-dd") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$pr", (int)priority);
        cmd.Parameters.AddWithValue("$s", (int)stage);
        cmd.Parameters.AddWithValue("$d", description.Trim());
        cmd.Parameters.AddWithValue("$sp", (object?)supporterId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$id", taskId);
        cmd.ExecuteNonQuery();
        Audit(taskId, "sửa việc", $"{task.Code} — {title.Trim()}");
    }

    /// <summary>V2-15 T10 (§D5): đổi ưu tiên của 1 việc — dùng cho kéo-thả Eisenhower (S1).
    /// Chỉ người giao / quản lý (cùng quyền sửa việc — RequireCanEdit). Đã đúng ưu tiên
    /// thì không ghi gì (không spam AuditLog khi kéo thẻ sang ô cùng ưu tiên, VD Q1→Q2).</summary>
    public void UpdatePriority(long taskId, Priority priority)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        if (task.Priority == priority) return;
        RequireCanEdit(task);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Tasks SET Priority=$p, UpdatedAtUtc=$now WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$p", (int)priority);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$id", taskId);
        cmd.ExecuteNonQuery();
        Audit(taskId, "đổi ưu tiên", $"{task.Code}: {PriorityNames.NameOf(task.Priority)} → {PriorityNames.NameOf(priority)}");
    }

    /// <summary>V2-15 (§D4, sửa sau code-review vòng việc 98, N-1): 2 mảnh SQL dùng
    /// chung cho % checklist có trọng số — tổng trọng số và tổng trọng số đã tick.
    /// Dùng ở cả 3 chỗ: SELECT trong GetTask, hằng TaskSelect, ORDER BY
    /// (PercentOrderExpr). Cả 3 cùng ngữ cảnh (bảng Tasks bí danh t, ChecklistItems
    /// bí danh c) nên biểu thức giống hệt nhau, an toàn khi dùng chung.</summary>
    private const string ChecklistTotalExpr =
        "(SELECT COALESCE(SUM(c.Weight), 0) FROM ChecklistItems c WHERE c.TaskId = t.Id)";
    private const string ChecklistDoneExpr =
        "(SELECT COALESCE(SUM(CASE WHEN c.IsDone = 1 THEN c.Weight ELSE 0 END), 0) FROM ChecklistItems c WHERE c.TaskId = t.Id)";

    public WorkTask? GetTask(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText =
            "SELECT t.Id, t.Code, t.Title, t.Description, t.ProjectId, t.Location, t.Stage,\n" +
            "    t.AssignerId, t.AssigneeId, t.SupporterId, t.Priority, t.Status,\n" +
            "    t.StartDate, t.DueDate, t.CreatedAtUtc, t.UpdatedAtUtc, t.CompletedAtUtc,\n" +
            "    " + ChecklistTotalExpr + ",\n" +
            "    " + ChecklistDoneExpr + ",\n" +
            "    (SELECT COUNT(*) FROM Photos p WHERE p.TaskId = t.Id),\n" +
            "    EXISTS (SELECT 1 FROM MaterialRequests m WHERE m.TaskId = t.Id AND m.Status = 3),\n" +
            "    t.SampleBatchId\n" +
            "FROM Tasks t WHERE t.Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return ReadTask(r);
    }

    private static WorkTask ReadTask(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Code = r.GetString(1),
        Title = r.GetString(2),
        Description = r.GetString(3),
        ProjectId = r.GetInt64(4),
        Location = r.GetString(5),
        Stage = (Stage)r.GetInt32(6),
        AssignerId = r.GetInt64(7),
        AssigneeId = r.GetInt64(8),
        SupporterId = r.IsDBNull(9) ? null : r.GetInt64(9),
        Priority = (Priority)r.GetInt32(10),
        Status = (WorkTaskStatus)r.GetInt32(11),
        StartDate = r.IsDBNull(12) ? null : DateOnly.Parse(r.GetString(12)),
        DueDate = DateOnly.Parse(r.GetString(13)),
        CreatedAtUtc = DateTime.Parse(r.GetString(14)),
        UpdatedAtUtc = DateTime.Parse(r.GetString(15)),
        CompletedAtUtc = r.IsDBNull(16) ? null : DateTime.Parse(r.GetString(16)),
        ChecklistTotal = r.GetInt32(17),
        ChecklistDone = r.GetInt32(18),
        PhotoCount = r.GetInt32(19),
        HasMaterialShortage = r.GetInt32(20) == 1,
        SampleBatchId = r.IsDBNull(21) ? null : r.GetInt64(21)
    };

    private const string TaskSelect =
        "SELECT t.Id, t.Code, t.Title, t.Description, t.ProjectId, t.Location, t.Stage,\n" +
        "    t.AssignerId, t.AssigneeId, t.SupporterId, t.Priority, t.Status,\n" +
        "    t.StartDate, t.DueDate, t.CreatedAtUtc, t.UpdatedAtUtc, t.CompletedAtUtc,\n" +
        "    " + ChecklistTotalExpr + ",\n" +
        "    " + ChecklistDoneExpr + ",\n" +
        "    (SELECT COUNT(*) FROM Photos p WHERE p.TaskId = t.Id),\n" +
        "    EXISTS (SELECT 1 FROM MaterialRequests m WHERE m.TaskId = t.Id AND m.Status = 3),\n" +
        "    t.SampleBatchId\n" +
        "FROM Tasks t\n";

    /// <summary>V2-15 T10 (§D5): biểu thức % checklist có trọng số (§D4) để ORDER BY
    /// khi sắp xếp theo cột % ở chế độ Bảng: 100 × Σ(đã tick × trọng số) / Σ(trọng
    /// số), 0 khi chưa có bước nào (khớp WorkTask.ChecklistPercent).</summary>
    private const string PercentOrderExpr =
        "COALESCE(" + ChecklistDoneExpr + " * 100.0 / NULLIF(" + ChecklistTotalExpr + ", 0), 0)";

    /// <summary>Danh sách việc có lọc + tìm + phân trang (7.1.8). Không tải vô hạn.</summary>
    public (List<WorkTask> Items, int Total) ListTasks(TaskFilter f)
    {
        var where = new List<string>();
        var p = new List<(string, object)>();
        if (f.ProjectId is not null) { where.Add("t.ProjectId = $pj"); p.Add(("$pj", f.ProjectId.Value)); }
        if (f.AssigneeId is not null) { where.Add("t.AssigneeId = $ae"); p.Add(("$ae", f.AssigneeId.Value)); }
        if (f.Status is not null) { where.Add("t.Status = $st"); p.Add(("$st", (int)f.Status.Value)); }
        if (f.Priority is not null) { where.Add("t.Priority = $pr"); p.Add(("$pr", (int)f.Priority.Value)); }
        if (f.Overdue == true) { where.Add("t.Status NOT IN (3,4) AND t.DueDate < $today"); p.Add(("$today", DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd"))); }
        if (f.WaitingApproval == true) { where.Add("t.Status = 2"); }
        if (f.MaterialShortage == true) { where.Add("EXISTS (SELECT 1 FROM MaterialRequests m WHERE m.TaskId = t.Id AND m.Status = 3)"); }
        // V2-15 T10 (§D5): lọc hạn đúng ngày (bấm ô Workload → S1).
        if (f.DueDate is not null) { where.Add("t.DueDate = $dd"); p.Add(("$dd", f.DueDate.Value.ToString("yyyy-MM-dd"))); }
        if (f.Sample == SampleFilter.OnlySamples) { where.Add("t.SampleBatchId IS NOT NULL"); }
        if (f.Sample == SampleFilter.OnlyReal) { where.Add("t.SampleBatchId IS NULL"); }
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            where.Add("(t.Code LIKE $q OR t.Title LIKE $q)");
            p.Add(("$q", "%" + f.Search.Trim() + "%"));
        }
        // V1.2: date(NULL) = NULL nên việc chưa hoàn thành tự loại khỏi cả 2 chiều.
        if (f.CompletedFrom is not null) { where.Add("date(t.CompletedAtUtc) >= $cf"); p.Add(("$cf", f.CompletedFrom.Value.ToString("yyyy-MM-dd"))); }
        if (f.CompletedTo is not null) { where.Add("date(t.CompletedAtUtc) <= $ct"); p.Add(("$ct", f.CompletedTo.Value.ToString("yyyy-MM-dd"))); }
        if (f.VisibleToUserId is not null) { where.Add("(t.AssigneeId = $vu OR t.AssignerId = $vu OR t.SupporterId = $vu)"); p.Add(("$vu", f.VisibleToUserId.Value)); }
        var w = where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "";

        using var cnt = _db.Conn.CreateCommand();
        cnt.CommandText = "SELECT COUNT(*) FROM Tasks t" + w + ";";
        foreach (var (k, v) in p) cnt.Parameters.AddWithValue(k, v);
        var total = Convert.ToInt32(cnt.ExecuteScalar());

        var page = Math.Max(1, f.Page);
        var size = Math.Clamp(f.PageSize, 1, 200);
        using var cmd = _db.Conn.CreateCommand();
        // V2-15 T10 (§D5): sắp xếp chế độ Bảng (S1). Mặc định Hạn tăng dần — giữ
        // đúng thứ tự cũ (DueDate ASC, Id ASC). % = ChecklistPercent có trọng số
        // (§D4): 100 × Σ(đã tick × trọng số) / Σ(trọng số), 0 khi chưa có bước.
        var dir = f.SortDescending ? "DESC" : "ASC";
        var order = f.SortBy switch
        {
            TaskSortColumn.Code => $"t.Code {dir}, t.Id ASC",
            TaskSortColumn.Status => $"t.Status {dir}, t.DueDate ASC, t.Id ASC",
            TaskSortColumn.Percent => $"{PercentOrderExpr} {dir}, t.DueDate ASC, t.Id ASC",
            // F4 (việc 104): Tiêu đề theo tên việc; Dự án theo tên dự án; Người theo
            // TÊN HIỂN THỊ (join Users), không theo AssigneeId số.
            TaskSortColumn.Title => $"t.Title {dir}, t.Id ASC",
            TaskSortColumn.Project => $"(SELECT p.Name FROM Projects p WHERE p.Id = t.ProjectId) {dir}, t.Id ASC",
            TaskSortColumn.Assignee => $"(SELECT u.Name FROM Users u WHERE u.Id = t.AssigneeId) {dir}, t.Id ASC",
            _ => $"t.DueDate {dir}, t.Id ASC"
        };
        cmd.CommandText = TaskSelect + w + " ORDER BY " + order + " LIMIT $lim OFFSET $off;";
        foreach (var (k, v) in p) cmd.Parameters.AddWithValue(k, v);
        cmd.Parameters.AddWithValue("$lim", size);
        cmd.Parameters.AddWithValue("$off", (page - 1) * size);
        using var r = cmd.ExecuteReader();
        var list = new List<WorkTask>();
        while (r.Read()) list.Add(ReadTask(r));
        return (list, total);
    }

    /// <summary>Việc hôm nay của người đăng nhập: quá hạn lên đầu (đỏ), rồi hôm nay, rồi sắp tới 1–3 ngày.
    /// F6: việc Chờ nghiệm thu được đưa vào nhóm Sắp tới BẤT KỂ hạn (kể cả hạn xa) để không bị mất khỏi S0 —
    /// giao diện tách chúng ra thành nhóm "Chờ nghiệm thu" riêng khi hiển thị. Việc chờ nghiệm thu trong
    /// cửa sổ ngày vẫn nằm đúng nhóm ngày của nó; việc hạn xa chỉ xuất hiện qua nhóm chờ.</summary>
    public (List<WorkTask> Overdue, List<WorkTask> Today, List<WorkTask> Upcoming) TodayFor(long userId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (all, _) = ListTasks(new TaskFilter { AssigneeId = userId, PageSize = 500 });
        var open = all.Where(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)).ToList();
        var waiting = open.Where(t => t.Status == WorkTaskStatus.ChoNghiemThu).ToList();
        var rest = open.Where(t => t.Status != WorkTaskStatus.ChoNghiemThu).ToList();
        var upcoming = rest.Where(t => t.DueDate > today && t.DueDate <= today.AddDays(3)).OrderBy(t => t.DueDate).ToList();
        // Mọi việc Chờ nghiệm thu đều nằm trong Upcoming để không mất khỏi S0; giao diện tách chúng
        // ra thành nhóm "Chờ nghiệm thu" riêng khi hiển thị (chúng không nằm trong Quá hạn/Hôm nay).
        upcoming.AddRange(waiting.OrderBy(t => t.DueDate));
        return (
            rest.Where(t => t.DueDate < today).OrderBy(t => t.DueDate).ToList(),
            rest.Where(t => t.DueDate == today).OrderBy(t => t.DueDate).ToList(),
            upcoming);
    }

    // ---------- Chuyển trạng thái ----------

    /// <summary>Đặt trạng thái trực tiếp, bỏ qua cổng kiểm tra — CHỈ dùng khi nhập cầu nối P3
    /// (dữ liệu đã được duyệt ở bên xuất). Không dùng cho thao tác thường ngày.</summary>
    public void ForceStatus(long taskId, WorkTaskStatus to)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        SetStatus(taskId, to, "nhập cầu nối", $"{task.Code}: giữ trạng thái {TaskStatusNames.NameOf(to)} từ file nhập");
    }

    private void SetStatus(long taskId, WorkTaskStatus to, string action, string? detail = null)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Tasks SET Status=$s, UpdatedAtUtc=$now, CompletedAtUtc=$done WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$s", (int)to);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$done", (object?)(to == WorkTaskStatus.HoanThanh ? DateTime.UtcNow.ToString("o") : null) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$id", taskId);
        cmd.ExecuteNonQuery();
        Audit(taskId, action, detail ?? $"{task.Code}: {TaskStatusNames.NameOf(task.Status)} → {TaskStatusNames.NameOf(to)}");
    }

    public void StartTask(long taskId)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        if (task.Status != WorkTaskStatus.Moi) throw new RuleException("Chỉ việc Mới mới bấm Bắt đầu được.");
        if (task.AssigneeId != CurrentUser.Id && CurrentUser.Role != Role.QuanLy && task.AssignerId != CurrentUser.Id)
            throw new RuleException("Chỉ người làm việc này (hoặc người giao / quản lý) mới bắt đầu được.");
        SetStatus(taskId, WorkTaskStatus.DangLam, "bắt đầu");
    }

    /// <summary>Kiểm tra điều kiện gửi nghiệm thu (THIET-KE-UI mục 6). Trả về lý do chặn, null nếu đủ điều kiện.</summary>
    public string? SubmitApprovalBlockReason(long taskId)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        if (task.Status != WorkTaskStatus.DangLam) return "Chỉ việc Đang làm mới gửi nghiệm thu được.";
        var photos = ListPhotos(taskId);
        if (!photos.Any(p => p.Kind == PhotoKind.Sau))
            return "Chưa có ảnh sau khi xong — chụp ít nhất 1 ảnh rồi gửi nghiệm thu.";
        if (StageNames.IsHiddenWork(task.Stage) && !photos.Any(p => p.Kind == PhotoKind.Truoc))
            return "Việc ẩn (thi công thô) chưa có ảnh Trước khi lấp — chụp ít nhất 1 ảnh Trước rồi gửi nghiệm thu.";
        return null;
    }

    public void SubmitForApproval(long taskId)
    {
        var reason = SubmitApprovalBlockReason(taskId);
        if (reason is not null) throw new RuleException(reason);
        SetStatus(taskId, WorkTaskStatus.ChoNghiemThu, "gửi nghiệm thu");
    }

    /// <summary>Nghiệm thu: Duyệt → Hoàn thành; Trả lại sửa → về Đang làm, giữ lịch sử. Lý do bắt buộc khi trả lại.</summary>
    public void DecideApproval(long taskId, bool approved, string reason)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        if (CurrentUser.Role == Role.Tho)
            throw new RuleException("Chỉ Giám sát / Quản lý mới được nghiệm thu.");
        if (task.Status != WorkTaskStatus.ChoNghiemThu) throw new RuleException("Chỉ việc Chờ nghiệm thu mới duyệt / trả lại được.");
        if (!approved && string.IsNullOrWhiteSpace(reason)) throw new RuleException("Trả lại sửa phải nhập lý do.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Approvals (TaskId, ApproverId, Approved, Reason, DecidedAtUtc) VALUES ($t, $a, $ap, $r, $now);";
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$a", CurrentUser.Id);
        cmd.Parameters.AddWithValue("$ap", approved ? 1 : 0);
        cmd.Parameters.AddWithValue("$r", reason.Trim());
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
        SetStatus(taskId, approved ? WorkTaskStatus.HoanThanh : WorkTaskStatus.DangLam,
            approved ? "nghiệm thu: Duyệt" : "nghiệm thu: Trả lại sửa", reason.Trim());
    }

    public void CancelTask(long taskId, string reason)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        if (task.Status == WorkTaskStatus.HoanThanh) throw new RuleException("Việc đã Hoàn thành thì dùng Mở lại, không Hủy.");
        if (task.Status == WorkTaskStatus.Huy) throw new RuleException("Việc đã Hủy rồi.");
        RequireCanEdit(task);
        SetStatus(taskId, WorkTaskStatus.Huy, "hủy việc", reason.Trim());
    }

    /// <summary>Mở lại từ Hoàn thành → Đang làm khi làm nhầm. Người làm cũng được mở lại việc
    /// của chính mình (kẻo nút "Mở lại việc" trên Web hiện ra mà bấm thì bị chặn — F8).</summary>
    public void ReopenTask(long taskId)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        if (task.Status != WorkTaskStatus.HoanThanh) throw new RuleException("Chỉ việc Hoàn thành mới mở lại được.");
        if (CurrentUser.Role != Role.QuanLy && task.AssignerId != CurrentUser.Id && task.AssigneeId != CurrentUser.Id)
            throw new RuleException("Chỉ người làm / người giao / quản lý mới mở lại việc này.");
        SetStatus(taskId, WorkTaskStatus.DangLam, "mở lại việc");
    }

    private void RequireCanEdit(WorkTask task)
    {
        if (CurrentUser.Role == Role.QuanLy || task.AssignerId == CurrentUser.Id) return;
        throw new RuleException("Chỉ người giao / quản lý mới sửa việc của người khác.");
    }

    /// <summary>F5: chỉ người làm / người hỗ trợ / người giao / quản lý mới được tick checklist,
    /// thêm bước, thêm ảnh, báo vật tư cho việc đó. Người khác thì chặn bằng RuleException tiếng Việt.</summary>
    private void RequireCanContribute(WorkTask task)
    {
        if (CurrentUser.Role == Role.QuanLy
            || task.AssigneeId == CurrentUser.Id
            || task.SupporterId == CurrentUser.Id
            || task.AssignerId == CurrentUser.Id) return;
        throw new RuleException("Chỉ người làm / người giao / quản lý mới cập nhật việc này.");
    }

    // ---------- Checklist ----------

    public List<ChecklistItem> ListChecklist(long taskId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, TaskId, Title, [Order], IsDone, DoneAtUtc, DoneById, SampleBatchId, Weight FROM ChecklistItems WHERE TaskId=$t ORDER BY [Order], Id;";
        cmd.Parameters.AddWithValue("$t", taskId);
        using var r = cmd.ExecuteReader();
        var list = new List<ChecklistItem>();
        while (r.Read()) list.Add(new ChecklistItem
        {
            Id = r.GetInt64(0),
            TaskId = r.GetInt64(1),
            Title = r.GetString(2),
            Order = r.GetInt32(3),
            IsDone = r.GetInt32(4) == 1,
            DoneAtUtc = r.IsDBNull(5) ? null : DateTime.Parse(r.GetString(5)),
            DoneById = r.IsDBNull(6) ? null : r.GetInt64(6),
            SampleBatchId = r.IsDBNull(7) ? null : r.GetInt64(7),
            Weight = r.GetInt32(8)
        });
        return list;
    }

    public ChecklistItem AddChecklistStep(long taskId, string title, int weight = 1)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new RuleException("Tên bước không được để trống.");
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        RequireCanContribute(task);
        weight = Math.Clamp(weight, 1, 5);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(MAX([Order]), -1) + 1 FROM ChecklistItems WHERE TaskId=$t;";
        cmd.Parameters.AddWithValue("$t", taskId);
        var order = Convert.ToInt32(cmd.ExecuteScalar());
        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = "INSERT INTO ChecklistItems (TaskId, Title, [Order], Weight) VALUES ($t, $ti, $o, $w); SELECT last_insert_rowid();";
        ins.Parameters.AddWithValue("$t", taskId);
        ins.Parameters.AddWithValue("$ti", title.Trim());
        ins.Parameters.AddWithValue("$o", order);
        ins.Parameters.AddWithValue("$w", weight);
        var id = (long)ins.ExecuteScalar()!;
        return new ChecklistItem { Id = id, TaskId = taskId, Title = title.Trim(), Order = order, Weight = weight };
    }

    /// <summary>V2-15 (§D4): đổi trọng số 1 bước checklist (chip "×N" ở S3, ticket T5).
    /// Trọng số kẹp 1–5; ngoài khoảng thì kẹp, không ném lỗi.
    /// Sửa sau code-review (vòng việc 98, C-1 CHẶN): thêm guard quyền như
    /// SetChecklistDone — chỉ người làm / người hỗ trợ / người giao / quản lý
    /// mới đổi được trọng số của việc đó.</summary>
    public void SetChecklistWeight(long itemId, int weight)
    {
        long taskId;
        using (var q = _db.Conn.CreateCommand())
        {
            q.CommandText = "SELECT TaskId FROM ChecklistItems WHERE Id = $id;";
            q.Parameters.AddWithValue("$id", itemId);
            var v = q.ExecuteScalar() ?? throw new RuleException("Bước checklist không tồn tại.");
            taskId = (long)v;
        }
        RequireCanContribute(GetTask(taskId)!);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE ChecklistItems SET Weight = $w WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$w", Math.Clamp(weight, 1, 5));
        cmd.Parameters.AddWithValue("$id", itemId);
        if (cmd.ExecuteNonQuery() == 0) throw new RuleException("Bước checklist không tồn tại.");
    }

    public void SetChecklistDone(long itemId, bool done)
    {
        long taskId;
        using (var q = _db.Conn.CreateCommand())
        {
            q.CommandText = "SELECT TaskId FROM ChecklistItems WHERE Id = $id;";
            q.Parameters.AddWithValue("$id", itemId);
            var v = q.ExecuteScalar() ?? throw new RuleException("Bước checklist không tồn tại.");
            taskId = (long)v;
        }
        RequireCanContribute(GetTask(taskId)!);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE ChecklistItems SET IsDone=$d, DoneAtUtc=$at, DoneById=$by WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$d", done ? 1 : 0);
        cmd.Parameters.AddWithValue("$at", (object?)(done ? DateTime.UtcNow.ToString("o") : null) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$by", (object?)(done ? CurrentUser.Id : null) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$id", itemId);
        if (cmd.ExecuteNonQuery() == 0) throw new RuleException("Bước checklist không tồn tại.");
    }

    // ---------- Ảnh ----------

    public List<Photo> ListPhotos(long taskId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, TaskId, RelativePath, ThumbnailPath, Kind, TakenAtUtc, TakenById, Note, FileSizeBytes, SampleBatchId FROM Photos WHERE TaskId=$t ORDER BY TakenAtUtc;";
        cmd.Parameters.AddWithValue("$t", taskId);
        using var r = cmd.ExecuteReader();
        var list = new List<Photo>();
        while (r.Read()) list.Add(new Photo
        {
            Id = r.GetInt64(0),
            TaskId = r.GetInt64(1),
            RelativePath = r.GetString(2),
            ThumbnailPath = r.GetString(3),
            Kind = (PhotoKind)r.GetInt32(4),
            TakenAtUtc = DateTime.Parse(r.GetString(5)),
            TakenById = r.GetInt64(6),
            Note = r.GetString(7),
            FileSizeBytes = r.GetInt64(8),
            SampleBatchId = r.IsDBNull(9) ? null : r.GetInt64(9)
        });
        return list;
    }

    /// <summary>Ghi metadata ảnh đã lưu file ngoài DB. File phải tồn tại và ≤ giới hạn đã chốt.</summary>
    public Photo AddPhoto(long taskId, string relativePath, string thumbnailPath, PhotoKind kind, long fileSizeBytes, string note, DateTime takenAtUtc)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        RequireCanContribute(task);
        if (fileSizeBytes > Settings.MaxPhotoBytes)
            throw new RuleException($"Ảnh {fileSizeBytes / 1024} KB vượt giới hạn {Settings.MaxPhotoBytes / 1024} KB — nén lại rồi chụp/lưu lại.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Photos (TaskId, RelativePath, ThumbnailPath, Kind, TakenAtUtc, TakenById, Note, FileSizeBytes)
            VALUES ($t, $p, $th, $k, $at, $by, $n, $s); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$p", relativePath);
        cmd.Parameters.AddWithValue("$th", thumbnailPath);
        cmd.Parameters.AddWithValue("$k", (int)kind);
        cmd.Parameters.AddWithValue("$at", takenAtUtc.ToString("o"));
        cmd.Parameters.AddWithValue("$by", CurrentUser.Id);
        cmd.Parameters.AddWithValue("$n", note.Trim());
        cmd.Parameters.AddWithValue("$s", fileSizeBytes);
        var id = (long)cmd.ExecuteScalar()!;
        return new Photo { Id = id, TaskId = taskId, RelativePath = relativePath, ThumbnailPath = thumbnailPath, Kind = kind, TakenAtUtc = takenAtUtc, TakenById = CurrentUser.Id, Note = note.Trim(), FileSizeBytes = fileSizeBytes };
    }

    public void DeletePhoto(long photoId)
    {
        long taskId;
        using (var q = _db.Conn.CreateCommand())
        {
            q.CommandText = "SELECT TaskId FROM Photos WHERE Id = $id;";
            q.Parameters.AddWithValue("$id", photoId);
            var v = q.ExecuteScalar() ?? throw new RuleException("Ảnh không tồn tại.");
            taskId = (long)v;
        }
        RequireCanContribute(GetTask(taskId)!);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Photos WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", photoId);
        if (cmd.ExecuteNonQuery() == 0) throw new RuleException("Ảnh không tồn tại.");
    }

    /// <summary>Tổng dung lượng ảnh của 1 dự án (để cảnh báo khi vượt ngưỡng Cài đặt).</summary>
    public long ProjectPhotoBytes(long projectId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(SUM(p.FileSizeBytes),0) FROM Photos p JOIN Tasks t ON t.Id=p.TaskId WHERE t.ProjectId=$p;";
        cmd.Parameters.AddWithValue("$p", projectId);
        return (long)cmd.ExecuteScalar()!;
    }

    // ---------- Vật tư ----------

    public List<MaterialRequest> ListMaterials(long taskId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, TaskId, Name, Quantity, Unit, Status, RequestedById, RequestedAtUtc, SampleBatchId FROM MaterialRequests WHERE TaskId=$t ORDER BY RequestedAtUtc;";
        cmd.Parameters.AddWithValue("$t", taskId);
        using var r = cmd.ExecuteReader();
        var list = new List<MaterialRequest>();
        while (r.Read()) list.Add(new MaterialRequest
        {
            Id = r.GetInt64(0),
            TaskId = r.GetInt64(1),
            Name = r.GetString(2),
            Quantity = r.GetDouble(3),
            Unit = r.GetString(4),
            Status = (MaterialStatus)r.GetInt32(5),
            RequestedById = r.GetInt64(6),
            RequestedAtUtc = DateTime.Parse(r.GetString(7)),
            SampleBatchId = r.IsDBNull(8) ? null : r.GetInt64(8)
        });
        return list;
    }

    /// <summary>Đề xuất / báo thiếu vật tư nhanh từ công trường. V1 chỉ đề xuất/báo thiếu, không sửa kho.</summary>
    public MaterialRequest ReportMaterial(long taskId, string name, double quantity, string unit, bool shortage)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên vật tư không được để trống.");
        if (quantity <= 0) throw new RuleException("Số lượng vật tư phải lớn hơn 0.");
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        RequireCanContribute(task);
        using var tx = _db.Conn.BeginTransaction();
        var r = ReportMaterialTx(taskId, name, quantity, unit, shortage, tx);
        tx.Commit();
        return r;
    }

    /// <summary>Đề xuất/báo thiếu trong 1 transaction có sẵn (dùng khi tạo dự án từ báo giá V2:
    /// vật tư thiếu phải vào Cần mua cùng transaction với dự án + việc + phiếu).
    /// Ghi AuditLog trong cùng transaction. Không commit — caller commit.</summary>
    internal MaterialRequest ReportMaterialTx(long taskId, string name, double quantity, string unit, bool shortage, SqliteTransaction tx)
    {
        var status = shortage ? MaterialStatus.Thieu : MaterialStatus.DeXuat;
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO MaterialRequests (TaskId, Name, Quantity, Unit, Status, RequestedById, RequestedAtUtc)
            VALUES ($t, $n, $q, $u, $s, $by, $at); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$n", name.Trim());
        cmd.Parameters.AddWithValue("$q", quantity);
        cmd.Parameters.AddWithValue("$u", unit.Trim());
        cmd.Parameters.AddWithValue("$s", (int)status);
        cmd.Parameters.AddWithValue("$by", CurrentUser.Id);
        cmd.Parameters.AddWithValue("$at", DateTime.UtcNow.ToString("o"));
        var id = (long)cmd.ExecuteScalar()!;
        AuditTx(tx, taskId, shortage ? "báo thiếu vật tư" : "đề xuất vật tư", $"{name.Trim()} x{quantity} {unit.Trim()}");
        return new MaterialRequest { Id = id, TaskId = taskId, Name = name.Trim(), Quantity = quantity, Unit = unit.Trim(), Status = status, RequestedById = CurrentUser.Id, RequestedAtUtc = DateTime.UtcNow };
    }

    // ---------- Nghiệm thu / Lịch sử ----------

    public List<Approval> ListApprovals(long taskId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, TaskId, ApproverId, Approved, Reason, DecidedAtUtc, SampleBatchId FROM Approvals WHERE TaskId=$t ORDER BY DecidedAtUtc;";
        cmd.Parameters.AddWithValue("$t", taskId);
        using var r = cmd.ExecuteReader();
        var list = new List<Approval>();
        while (r.Read()) list.Add(new Approval
        {
            Id = r.GetInt64(0),
            TaskId = r.GetInt64(1),
            ApproverId = r.GetInt64(2),
            Approved = r.GetInt32(3) == 1,
            Reason = r.GetString(4),
            DecidedAtUtc = DateTime.Parse(r.GetString(5)),
            SampleBatchId = r.IsDBNull(6) ? null : r.GetInt64(6)
        });
        return list;
    }

    public List<AuditLog> ListHistory(long? taskId, int limit = 100)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, TaskId, UserId, Action, Detail, AtUtc FROM AuditLog " +
                          (taskId is null ? "" : "WHERE TaskId = $t ") +
                          "ORDER BY Id DESC LIMIT $lim;";
        if (taskId is not null) cmd.Parameters.AddWithValue("$t", taskId.Value);
        cmd.Parameters.AddWithValue("$lim", limit);
        using var r = cmd.ExecuteReader();
        var list = new List<AuditLog>();
        while (r.Read()) list.Add(new AuditLog
        {
            Id = r.GetInt64(0),
            TaskId = r.IsDBNull(1) ? null : r.GetInt64(1),
            UserId = r.GetInt64(2),
            Action = r.GetString(3),
            Detail = r.GetString(4),
            AtUtc = DateTime.Parse(r.GetString(5))
        });
        return list;
    }

    // ---------- Nghiệm thu trong app (V2-7) ----------

    /// <summary>V2-7: khách xác nhận nghiệm thu tại hiện trường — quản lý bấm CÙNG khách
    /// (khách không có tài khoản app, không tự bấm trên Web). Chỉ việc Chờ nghiệm thu;
    /// chỉ Giám sát/Quản lý. 1 việc chỉ có 1 biên bản — ghi lại thì cập nhật bản cũ
    /// (giờ + người xác nhận mới). Tên + SĐT khách lấy từ dự án/báo giá, sửa được tay.</summary>
    public Acceptance RecordAcceptance(long taskId, string customerName, string customerPhone)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        if (task.Status != WorkTaskStatus.ChoNghiemThu)
            throw new RuleException("Chỉ việc Chờ nghiệm thu mới ghi nhận khách xác nhận được.");
        if (CurrentUser.Role == Role.Tho)
            throw new RuleException("Chỉ Giám sát / Quản lý mới ghi nhận khách xác nhận.");
        if (string.IsNullOrWhiteSpace(customerName)) throw new RuleException("Tên khách hàng không được để trống.");
        var existing = GetAcceptance(taskId);
        var now = DateTime.UtcNow.ToString("o");
        if (existing is not null)
        {
            using var upd = _db.Conn.CreateCommand();
            upd.CommandText = "UPDATE Acceptances SET CustomerName=$n, CustomerPhone=$p, ConfirmedByManagerId=$m, ConfirmedAtUtc=$at WHERE Id=$id;";
            upd.Parameters.AddWithValue("$n", customerName.Trim());
            upd.Parameters.AddWithValue("$p", customerPhone.Trim());
            upd.Parameters.AddWithValue("$m", CurrentUser.Id);
            upd.Parameters.AddWithValue("$at", now);
            upd.Parameters.AddWithValue("$id", existing.Id);
            upd.ExecuteNonQuery();
            Audit(taskId, "khách xác nhận nghiệm thu", $"{customerName.Trim()} — {CurrentUser.Name} ghi nhận lúc {DateTime.UtcNow.ToLocalTime():dd/MM/yyyy HH:mm}");
            return GetAcceptance(taskId)!;
        }
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Acceptances (TaskId, CustomerName, CustomerPhone, ConfirmedByManagerId, ConfirmedAtUtc)
            VALUES ($t, $n, $p, $m, $at); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$n", customerName.Trim());
        cmd.Parameters.AddWithValue("$p", customerPhone.Trim());
        cmd.Parameters.AddWithValue("$m", CurrentUser.Id);
        cmd.Parameters.AddWithValue("$at", now);
        var id = (long)cmd.ExecuteScalar()!;
        Audit(taskId, "khách xác nhận nghiệm thu", $"{customerName.Trim()} — {CurrentUser.Name} ghi nhận lúc {DateTime.UtcNow.ToLocalTime():dd/MM/yyyy HH:mm}");
        return new Acceptance { Id = id, TaskId = taskId, CustomerName = customerName.Trim(), CustomerPhone = customerPhone.Trim(), ConfirmedByManagerId = CurrentUser.Id, ConfirmedAtUtc = DateTime.UtcNow };
    }

    public Acceptance? GetAcceptance(long taskId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, TaskId, CustomerName, CustomerPhone, ConfirmedByManagerId, ConfirmedAtUtc FROM Acceptances WHERE TaskId=$t ORDER BY Id DESC LIMIT 1;";
        cmd.Parameters.AddWithValue("$t", taskId);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Acceptance
        {
            Id = r.GetInt64(0),
            TaskId = r.GetInt64(1),
            CustomerName = r.GetString(2),
            CustomerPhone = r.GetString(3),
            ConfirmedByManagerId = r.GetInt64(4),
            ConfirmedAtUtc = DateTime.Parse(r.GetString(5))
        };
    }

    // ---------- Mẫu dự án 5 bước (V2-7) ----------

    /// <summary>V2-7: tạo dự án từ mẫu "Nội thất 5 bước" — dự án + 5 việc (1 việc mỗi bước:
    /// Đo đạc → Sản xuất → Vận chuyển → Lắp đặt → Nghiệm thu) + checklist mặc định từng bước,
    /// trong 1 transaction. Mẫu chỉ tạo cấu trúc, KHÔNG gán ngày: việc vẫn cần DueDate
    /// (bắt buộc) nên dùng hạn giữ chỗ hôm nay + 30 ngày — quản lý đặt ngày thật trong S4/Gantt
    /// (cùng hạn giữ chỗ với tạo dự án từ báo giá, quyết Giám đốc bổ sung 08/12).
    /// Người làm mặc định = quản lý đang tạo, sửa lại trong S4/Gantt.</summary>
    public Project CreateProjectFromTemplate(string name, string customer, string address,
        DateOnly? start, DateOnly? end, string manager)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên dự án không được để trống.");
        var due = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30);
        using var tx = _db.Conn.BeginTransaction();
        var project = AddProjectTx(name, customer, address, start, end, manager, tx);
        foreach (var (step, checklist) in TemplateSteps.All)
        {
            var code = NextTaskCode();
            AddTaskTx(TemplateStepNames.NameOf(step), project.Id, name.Trim(), CurrentUser.Id,
                due, null, Priority.Thuong, TemplateSteps.ToStage(step), "", null, checklist, tx, code);
        }
        tx.Commit();
        Audit(null, "tạo dự án từ mẫu 5 bước", $"{project.Code} — {name.Trim()} (5 việc)");
        return project;
    }

    // ---------- Nhắc việc trong app (7.1.5) ----------

    public sealed record Reminders(
        List<WorkTask> Overdue, List<WorkTask> Today, List<WorkTask> Soon,
        List<WorkTask> WaitingTooLong, List<WorkTask> MyAssignedOverdue, List<WorkTask> MaterialShortage);

    public Reminders GetReminders(long userId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (all, _) = ListTasks(new TaskFilter { PageSize = 500 });
        var open = all.Where(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)).ToList();
        return new Reminders(
            open.Where(t => t.DueDate < today).ToList(),
            open.Where(t => t.DueDate == today).ToList(),
            open.Where(t => t.DueDate > today && t.DueDate <= today.AddDays(3)).ToList(),
            open.Where(t => t.Status == WorkTaskStatus.ChoNghiemThu && t.UpdatedAtUtc < DateTime.UtcNow.AddDays(-3)).ToList(),
            open.Where(t => t.AssignerId == userId && t.DueDate < today).ToList(),
            open.Where(t => t.HasMaterialShortage).ToList());
    }

    // ---------- Tổng quan dự án (S4) ----------

    /// <summary>Đầu tuần (thứ 2) của ngày cho trước — F12: công thức cũ sai vào Chủ nhật
    /// (Chủ nhật 06/12/2026 tính ra 07/12). Công thức này đúng cả 7 ngày.</summary>
    public static DateOnly WeekStart(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    public sealed record ProjectStats(int Total, int Done, int Overdue, int Waiting, int MaterialShortage, int DoneThisWeek, int Percent);

    public ProjectStats GetProjectStats(long projectId)
    {
        var (tasks, _) = ListTasks(new TaskFilter { ProjectId = projectId, PageSize = 1000 });
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var weekStart = WeekStart(today);
        var done = tasks.Count(t => t.Status == WorkTaskStatus.HoanThanh);
        // Sửa sau code-review (vòng việc 98, §C S4): Percent theo công thức BĐ5 —
        // việc xong / tổng việc KHÔNG tính Hủy (trước đây chia cho tổng gồm cả Hủy
        // nên dự án có việc Hủy có thể Trễ ở S4 mà không Trễ ở BĐ5; doc GetKpis
        // cũng ghi đây là công thức chung). Total giữ nguyên = tổng mọi việc.
        var denom = tasks.Count(t => t.Status != WorkTaskStatus.Huy);
        return new ProjectStats(
            tasks.Count, done,
            tasks.Count(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy) && t.DueDate < today),
            tasks.Count(t => t.Status == WorkTaskStatus.ChoNghiemThu),
            tasks.Count(t => t.HasMaterialShortage),
            tasks.Count(t => t.Status == WorkTaskStatus.HoanThanh && t.CompletedAtUtc.HasValue
                && DateOnly.FromDateTime(t.CompletedAtUtc.Value) >= weekStart),
            denom == 0 ? 0 : (int)Math.Round(100.0 * done / denom));
    }

    // ---------- Sao lưu / xuất danh sách ----------

    /// <summary>Sao lưu F1: checkpoint WAL trước khi copy (dữ liệu mới nằm trong file -wal,
    /// copy mỗi file .db sẽ ra file rỗng), rồi MỞ FILE SAO LƯU đọc lại để kiểm tra đủ số việc
    /// và số người dùng — không chỉ kiểm tra file tồn tại. Thiếu dữ liệu thì xóa file lỗi và ném RuleException.</summary>
    public string BackupNow()
    {
        _db.WalCheckpoint();
        var dir = string.IsNullOrWhiteSpace(Settings.BackupFolder) ? AppPaths.BackupDir : Settings.BackupFolder;
        Directory.CreateDirectory(dir);
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var dest = Path.Combine(dir, $"tasktracker-backup-{stamp}.db");
        File.Copy(AppPaths.DbPath, dest, overwrite: false);
        var (liveTasks, liveUsers) = (CountTable("Tasks"), CountTable("Users"));
        var (backTasks, backUsers) = CountBackup(dest);
        if (backTasks != liveTasks || backUsers != liveUsers)
        {
            try { File.Delete(dest); } catch { /* bỏ qua khi dọn file lỗi */ }
            throw new RuleException($"Sao lưu thiếu dữ liệu (file sao lưu có {backTasks}/{liveTasks} việc, {backUsers}/{liveUsers} người dùng) — chưa sao lưu được, thử lại.");
        }
        Settings.LastBackupAtUtc = DateTime.UtcNow;
        SaveSettings(Settings);
        return dest;
    }

    private long CountTable(string table)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(*) FROM {table};";
        return (long)cmd.ExecuteScalar()!;
    }

    /// <summary>Đếm dữ liệu trong 1 file DB bằng kết nối chỉ đọc — không dùng AppDb để tránh seed thêm dữ liệu vào file sao lưu.</summary>
    private static (long Tasks, long Users) CountBackup(string dbPath)
    {
        using var conn = new SqliteConnection($"Data Source={dbPath};Mode=ReadOnly");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT (SELECT COUNT(*) FROM Tasks), (SELECT COUNT(*) FROM Users);";
        using var r = cmd.ExecuteReader();
        r.Read();
        return (r.GetInt64(0), r.GetInt64(1));
    }

    public bool BackupOverdue() =>
        Settings.LastBackupAtUtc is null ||
        (DateTime.UtcNow - Settings.LastBackupAtUtc.Value).TotalDays >= Settings.BackupWarnDays;

    public int BackupOverdueDays() =>
        Settings.LastBackupAtUtc is null ? -1
        : (int)(DateTime.UtcNow - Settings.LastBackupAtUtc.Value).TotalDays;

    /// <summary>Xuất danh sách việc của dự án ra CSV (bản in S4 dùng WPF Print; CSV để đối chiếu tại công trình).</summary>
    public string ExportProjectCsv(long projectId, string path)
    {
        var project = GetProject(projectId) ?? throw new RuleException("Dự án không tồn tại.");
        var (tasks, _) = ListTasks(new TaskFilter { ProjectId = projectId, PageSize = 1000 });
        using var w = new StreamWriter(path, false, System.Text.Encoding.UTF8);
        w.WriteLine("Mã,Tiêu đề,Dự án,Vị trí,Người làm,Hạn,Trạng thái,% checklist,Ưu tiên,Giai đoạn");
        string Esc(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        foreach (var t in tasks)
            w.WriteLine(string.Join(",", Esc(t.Code), Esc(t.Title), Esc(project.Name), Esc(t.Location),
                Esc(UserName(t.AssigneeId)), Esc(t.DueDate.ToString("dd/MM/yyyy")),
                Esc(TaskStatusNames.NameOf(t.Status)), t.ChecklistPercent.ToString(),
                Esc(PriorityNames.NameOf(t.Priority)), Esc(StageNames.NameOf(t.Stage))));
        return path;
    }

    public string UserName(long userId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Name FROM Users WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", userId);
        return cmd.ExecuteScalar() as string ?? "?";
    }

    private void Audit(long? taskId, string action, string detail)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO AuditLog (TaskId, UserId, Action, Detail, AtUtc) VALUES ($t, $u, $a, $d, $now);";
        cmd.Parameters.AddWithValue("$t", (object?)taskId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$u", CurrentUser.Id);
        cmd.Parameters.AddWithValue("$a", action);
        cmd.Parameters.AddWithValue("$d", detail);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }
}
