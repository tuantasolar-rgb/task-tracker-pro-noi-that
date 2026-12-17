using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

/// <summary>R5 — lọc dữ liệu mẫu trong S1. Mặc định All = hiện cả thật lẫn mẫu.</summary>
public enum SampleFilter { All = 0, OnlySamples = 1, OnlyReal = 2 }

/// <summary>
/// R5 — cột sắp xếp của chế độ Bảng (S1, §D5). Mặc định Hạn — trùng thứ tự mặc
/// định cũ của ListTasks (Hạn tăng dần). F4: Người sắp xếp theo TÊN HIỂN THỊ
/// (join Users), không theo AssigneeId; Trạng thái giữ theo thứ tự pipeline
/// (giá trị enum = thứ tự pipeline).
/// </summary>
public enum TaskSortColumn { DueDate = 0, Code = 1, Status = 2, Percent = 3, Title = 4, Project = 5, Assignee = 6 }

/// <summary>R5 — bộ lọc S1/S2 (dùng chung cho Danh sách/Bảng/Eisenhower/Kanban/Workload).</summary>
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
    /// <summary>R5 (F3): attention = quá hạn HOẶC chờ nghiệm thu — nút "Xem tất cả" ở S0.</summary>
    public bool? Attention { get; set; }
    /// <summary>Lọc việc hạn đúng 1 ngày — bấm ô Workload (S2) mở S1 đã lọc theo người + ngày đó.</summary>
    public DateOnly? DueDate { get; set; }
    /// <summary>Sắp xếp chế độ Bảng (S1) — bấm tiêu đề cột. Mặc định Hạn tăng dần.</summary>
    public TaskSortColumn SortBy { get; set; } = TaskSortColumn.DueDate;
    public bool SortDescending { get; set; }
    public SampleFilter Sample { get; set; } = SampleFilter.All;
    /// <summary>Lọc theo ngày hoàn thành (ngày theo giờ VN —
    /// date(CompletedAtUtc, '+7 hours'), vòng W6 việc 130). Việc chưa hoàn thành tự loại.</summary>
    public DateOnly? CompletedFrom { get; set; }
    public DateOnly? CompletedTo { get; set; }
    /// <summary>Chỉ việc user tham gia (AssigneeId / AssignerId / SupporterId).</summary>
    public long? VisibleToUserId { get; set; }
    /// <summary>R11 — chỉ việc còn mở (Mới/Đang làm/Chờ nghiệm thu — không tính Hoàn
    /// thành/Hủy). Drill-down thẻ KPI "Việc đang mở" ở S7.</summary>
    public bool? Open { get; set; }
    /// <summary>R11 — lọc theo giai đoạn thi công (S7: dropdown Giai đoạn; drill-down
    /// S7 → S1 giữ phạm vi giai đoạn).</summary>
    public Stage? Stage { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

/// <summary>
/// R6 — dữ liệu form S5 (Tạo/sửa việc). Mã việc tự sinh (TT-######), trạng thái
/// Mới, người giao = người tạo. LaborCost nhập tổng tiền trực tiếp theo việc
/// (V2.1 §C-S3/S5 — không chấm công theo giờ).
/// </summary>
public sealed record TaskInput
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public long ProjectId { get; set; }
    public string Location { get; set; } = "";
    public Stage Stage { get; set; } = Stage.KhaoSat;
    public long AssigneeId { get; set; }
    public long? SupporterId { get; set; }
    public Priority Priority { get; set; } = Priority.Thuong;
    public DateOnly? StartDate { get; set; }
    public DateOnly DueDate { get; set; }
    public double LaborCost { get; set; }
}

/// <summary>
/// R5 — Nghiệp vụ việc S0/S1/S2 (viết lại sạch từ V2-15, giữ nguyên ý + sửa sẵn
/// F3/F6/F4): đọc/lọc/sắp xếp/phân trang việc; đổi giai đoạn (Kanban kéo-thả);
/// đổi ưu tiên (Eisenhower kéo-thả); Bắt đầu / Gửi nghiệm thu / Chụp ảnh (3 nút
/// hành động S0). Mọi đổi trạng thái đều ghi AuditLog. Không xóa việc — chỉ Hủy,
/// giữ lịch sử (Hủy thuộc S3/R6, không ở đây).
///
/// Service KHÔNG giữ trạng thái người dùng: thao tác đổi trạng thái nhận
/// <c>User actor</c> tường minh (mẫu F-A2); view đọc người hiện tại từ
/// <c>AppState.Tasks.CurrentUser</c> và truyền vào. Quyền sửa việc giữ quy tắc
/// cũ: chỉ người giao / Quản lý mới sửa việc của người khác; người nhận tự
/// Bắt đầu việc của mình.
/// </summary>
public sealed class TaskService
{
    private readonly AppDb _db;

    public TaskService(AppDb db) => _db = db;

    /// <summary>Cài đặt hiện tại (đọc mới mỗi lần — S6 đổi là có hiệu lực ngay).</summary>
    public AppSettings Settings => _db.LoadSettings();

    // ---------- Đọc ----------

    public List<User> ListUsers(bool activeOnly = true)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Role, IsActive, RoleId FROM Users " +
                          (activeOnly ? "WHERE IsActive = 1 " : "") + "ORDER BY Name;";
        using var r = cmd.ExecuteReader();
        var list = new List<User>();
        while (r.Read())
        {
            list.Add(new User
            {
                Id = r.GetInt64(0),
                Name = r.GetString(1),
                Role = (Role)r.GetInt32(2),
                IsActive = r.GetInt32(3) == 1,
                RoleId = r.IsDBNull(4) ? null : r.GetInt64(4),
            });
        }

        return list;
    }

    public string UserName(long userId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Name FROM Users WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", userId);
        return cmd.ExecuteScalar() as string ?? "";
    }

    public List<Project> ListProjects()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Code, Name, Customer, Address, StartDate, EndDate, Manager, Status, SampleBatchId FROM Projects ORDER BY Id DESC;";
        using var r = cmd.ExecuteReader();
        var list = new List<Project>();
        while (r.Read())
        {
            list.Add(new Project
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
                SampleBatchId = r.IsDBNull(9) ? null : r.GetInt64(9),
            });
        }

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
            SampleBatchId = r.IsDBNull(9) ? null : r.GetInt64(9),
        };
    }

    /// <summary>
    /// §D4: 2 mảnh SQL dùng chung cho % checklist có trọng số — tổng trọng số và
    /// tổng trọng số đã tick. Dùng ở SELECT trong GetTask, hằng TaskSelect và
    /// ORDER BY (PercentOrderExpr). Cả 3 cùng ngữ cảnh (bảng Tasks bí danh t,
    /// ChecklistItems bí danh c) nên biểu thức giống hệt nhau.
    /// </summary>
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
            "    t.LaborCost,\n" +
            "    " + ChecklistTotalExpr + ",\n" +
            "    " + ChecklistDoneExpr + ",\n" +
            "    (SELECT COUNT(*) FROM Photos p WHERE p.TaskId = t.Id),\n" +
            "    EXISTS (SELECT 1 FROM MaterialRequests m WHERE m.TaskId = t.Id AND m.Status = 3),\n" +
            "    t.SampleBatchId,\n" +
            "    (SELECT p.Name FROM Projects p WHERE p.Id = t.ProjectId),\n" +
            "    (SELECT u.Name FROM Users u WHERE u.Id = t.AssigneeId)\n" +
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
        LaborCost = r.GetDouble(17),
        ChecklistTotal = r.GetInt32(18),
        ChecklistDone = r.GetInt32(19),
        PhotoCount = r.GetInt32(20),
        HasMaterialShortage = r.GetInt32(21) == 1,
        SampleBatchId = r.IsDBNull(22) ? null : r.GetInt64(22),
        ProjectName = r.IsDBNull(23) ? "" : r.GetString(23),
        AssigneeName = r.IsDBNull(24) ? "" : r.GetString(24),
    };

    private const string TaskSelect =
        "SELECT t.Id, t.Code, t.Title, t.Description, t.ProjectId, t.Location, t.Stage,\n" +
        "    t.AssignerId, t.AssigneeId, t.SupporterId, t.Priority, t.Status,\n" +
        "    t.StartDate, t.DueDate, t.CreatedAtUtc, t.UpdatedAtUtc, t.CompletedAtUtc,\n" +
        "    t.LaborCost,\n" +
        "    " + ChecklistTotalExpr + ",\n" +
        "    " + ChecklistDoneExpr + ",\n" +
        "    (SELECT COUNT(*) FROM Photos p WHERE p.TaskId = t.Id),\n" +
        "    EXISTS (SELECT 1 FROM MaterialRequests m WHERE m.TaskId = t.Id AND m.Status = 3),\n" +
        "    t.SampleBatchId,\n" +
        "    (SELECT p.Name FROM Projects p WHERE p.Id = t.ProjectId),\n" +
        "    (SELECT u.Name FROM Users u WHERE u.Id = t.AssigneeId)\n" +
        "FROM Tasks t\n";

    /// <summary>Biểu thức % checklist có trọng số (§D4) để ORDER BY khi sắp xếp theo
    /// cột % ở chế độ Bảng: 100 × Σ(đã tick × trọng số) / Σ(trọng số), 0 khi chưa
    /// có bước nào (khớp WorkTask.ChecklistPercent).</summary>
    private const string PercentOrderExpr =
        "COALESCE(" + ChecklistDoneExpr + " * 100.0 / NULLIF(" + ChecklistTotalExpr + ", 0), 0)";

    /// <summary>Danh sách việc có lọc + tìm + sắp xếp + phân trang. Không tải vô hạn.</summary>
    public (List<WorkTask> Items, int Total) ListTasks(TaskFilter f)
    {
        var where = new List<string>();
        var p = new List<(string, object)>();
        if (f.ProjectId is not null) { where.Add("t.ProjectId = $pj"); p.Add(("$pj", f.ProjectId.Value)); }
        if (f.AssigneeId is not null) { where.Add("t.AssigneeId = $ae"); p.Add(("$ae", f.AssigneeId.Value)); }
        if (f.Status is not null) { where.Add("t.Status = $st"); p.Add(("$st", (int)f.Status.Value)); }
        if (f.Priority is not null) { where.Add("t.Priority = $pr"); p.Add(("$pr", (int)f.Priority.Value)); }
        // Việc 150 (F9/R11): "quá hạn" = hạn < hôm nay theo giờ VN (LocalDate.Today(),
        // STD-N4) — ngày UTC sai trong khung 00:00–07:00 VN (ngày VN đã sang ngày mới).
        if (f.Overdue == true) { where.Add("t.Status NOT IN (3,4) AND t.DueDate < $today"); p.Add(("$today", LocalDate.Today().ToString("yyyy-MM-dd"))); }
        if (f.WaitingApproval == true) { where.Add("t.Status = 2"); }
        if (f.MaterialShortage == true) { where.Add("EXISTS (SELECT 1 FROM MaterialRequests m WHERE m.TaskId = t.Id AND m.Status = 3)"); }
        // F3: attention = quá hạn HOẶC chờ nghiệm thu (hợp 2 nhóm, không phải 1 trong 2).
        if (f.Attention == true)
        {
            where.Add("((t.Status NOT IN (3,4) AND t.DueDate < $att) OR t.Status = 2)");
            p.Add(("$att", LocalDate.Today().ToString("yyyy-MM-dd")));
        }
        if (f.DueDate is not null) { where.Add("t.DueDate = $dd"); p.Add(("$dd", f.DueDate.Value.ToString("yyyy-MM-dd"))); }
        if (f.Open == true) { where.Add("t.Status NOT IN (3,4)"); }
        if (f.Stage is not null) { where.Add("t.Stage = $stg"); p.Add(("$stg", (int)f.Stage.Value)); }
        if (f.Sample == SampleFilter.OnlySamples) { where.Add("t.SampleBatchId IS NOT NULL"); }
        if (f.Sample == SampleFilter.OnlyReal) { where.Add("t.SampleBatchId IS NULL"); }
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            where.Add("(t.Code LIKE $q OR t.Title LIKE $q)");
            p.Add(("$q", "%" + f.Search.Trim() + "%"));
        }
        if (f.CompletedFrom is not null) { where.Add("date(t.CompletedAtUtc, '+7 hours') >= $cf"); p.Add(("$cf", f.CompletedFrom.Value.ToString("yyyy-MM-dd"))); }
        if (f.CompletedTo is not null) { where.Add("date(t.CompletedAtUtc, '+7 hours') <= $ct"); p.Add(("$ct", f.CompletedTo.Value.ToString("yyyy-MM-dd"))); }
        if (f.VisibleToUserId is not null) { where.Add("(t.AssigneeId = $vu OR t.AssignerId = $vu OR t.SupporterId = $vu)"); p.Add(("$vu", f.VisibleToUserId.Value)); }
        var w = where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "";

        using var cnt = _db.Conn.CreateCommand();
        cnt.CommandText = "SELECT COUNT(*) FROM Tasks t" + w + ";";
        foreach (var (k, v) in p) cnt.Parameters.AddWithValue(k, v);
        var total = Convert.ToInt32(cnt.ExecuteScalar());

        var page = Math.Max(1, f.Page);
        var size = Math.Clamp(f.PageSize, 1, 200);
        using var cmd = _db.Conn.CreateCommand();
        var dir = f.SortDescending ? "DESC" : "ASC";
        var order = f.SortBy switch
        {
            TaskSortColumn.Code => $"t.Code {dir}, t.Id ASC",
            TaskSortColumn.Status => $"t.Status {dir}, t.DueDate ASC, t.Id ASC",
            TaskSortColumn.Percent => $"{PercentOrderExpr} {dir}, t.DueDate ASC, t.Id ASC",
            // F4: Tiêu đề theo tên việc; Dự án theo tên dự án; Người theo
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

    /// <summary>
    /// Việc hôm nay của người đăng nhập: quá hạn lên đầu (đỏ), rồi hôm nay, rồi sắp
    /// tới 1–3 ngày. F6: việc Chờ nghiệm thu được đưa vào nhóm Sắp tới BẤT KỂ hạn
    /// (kể cả hạn xa) để không bị mất khỏi S0 — giao diện tách chúng ra thành nhóm
    /// "Chờ nghiệm thu" riêng khi hiển thị.
    /// </summary>
    public (List<WorkTask> Overdue, List<WorkTask> Today, List<WorkTask> Upcoming) TodayFor(long userId)
    {
        // Việc 150 (F9/R11): nhóm S0 theo ngày VN (xem comment ở filter Overdue trên).
        var today = LocalDate.Today();
        var (all, _) = ListTasks(new TaskFilter { AssigneeId = userId, PageSize = 500 });
        var open = all.Where(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)).ToList();
        var waiting = open.Where(t => t.Status == WorkTaskStatus.ChoNghiemThu).ToList();
        var rest = open.Where(t => t.Status != WorkTaskStatus.ChoNghiemThu).ToList();
        var upcoming = rest.Where(t => t.DueDate > today && t.DueDate <= today.AddDays(3)).OrderBy(t => t.DueDate).ToList();
        upcoming.AddRange(waiting.OrderBy(t => t.DueDate));
        return (
            rest.Where(t => t.DueDate < today).OrderBy(t => t.DueDate).ToList(),
            rest.Where(t => t.DueDate == today).OrderBy(t => t.DueDate).ToList(),
            upcoming);
    }

    // ---------- Đổi giai đoạn / ưu tiên (kéo-thả Kanban / Eisenhower) ----------

    /// <summary>
    /// Kéo-thả Kanban: đổi giai đoạn của việc (có xác nhận ở UI + ghi lịch sử ở đây).
    /// Cùng giai đoạn thì không ghi gì (không spam AuditLog). Chỉ người giao /
    /// Quản lý mới đổi được (cùng quy tắc sửa việc cũ).
    /// </summary>
    public void MoveStage(User actor, long taskId, Stage stage)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        if (task.Stage == stage) return;
        RequireCanEdit(actor, task);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Tasks SET Stage = $s, UpdatedAtUtc = $now WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$s", (int)stage);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$id", taskId);
        cmd.ExecuteNonQuery();
        Audit(actor, taskId, "đổi giai đoạn", $"{task.Code}: {StageNames.NameOf(task.Stage)} → {StageNames.NameOf(stage)}");
    }

    /// <summary>
    /// Kéo-thả Eisenhower: đổi ưu tiên của việc (hạn không đổi). Cùng ưu tiên thì
    /// không ghi gì. Chỉ người giao / Quản lý mới đổi được (cùng quy tắc sửa việc cũ).
    /// </summary>
    public void UpdatePriority(User actor, long taskId, Priority priority)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        if (task.Priority == priority) return;
        RequireCanEdit(actor, task);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Tasks SET Priority = $p, UpdatedAtUtc = $now WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$p", (int)priority);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$id", taskId);
        cmd.ExecuteNonQuery();
        Audit(actor, taskId, "đổi ưu tiên", $"{task.Code}: {PriorityNames.NameOf(task.Priority)} → {PriorityNames.NameOf(priority)}");
    }

    // ---------- 3 nút hành động S0 ----------

    /// <summary>Bắt đầu việc Mới → Đang làm. Chỉ người làm / người giao / Quản lý.</summary>
    public void StartTask(User actor, long taskId)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        if (task.Status != WorkTaskStatus.Moi) throw new RuleException("Chỉ việc Mới mới bấm Bắt đầu được.");
        if (task.AssigneeId != actor.Id && actor.Role != Role.QuanLy && task.AssignerId != actor.Id)
            throw new RuleException("Chỉ người làm việc này (hoặc người giao / quản lý) mới bắt đầu được.");
        SetStatus(actor, taskId, WorkTaskStatus.DangLam, "bắt đầu");
    }

    /// <summary>
    /// Kiểm tra điều kiện gửi nghiệm thu. Trả về lý do chặn, null nếu đủ điều kiện.
    /// Ảnh bắt buộc khi hoàn thành (acceptance chung màn việc, thực thi ở S3/R6 —
    /// cửa kiểm tra đặt ở tầng service để S0/S3 dùng chung 1 luật):
    /// nghiệm thu bắt buộc ≥ 1 ảnh 'Sau'; việc ẩn (thi công thô) thêm ≥ 1 ảnh 'Trước'.
    /// </summary>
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

    /// <summary>Gửi nghiệm thu: Đang làm → Chờ nghiệm thu (chỉ khi đủ điều kiện ảnh).</summary>
    public void SubmitForApproval(User actor, long taskId)
    {
        var reason = SubmitApprovalBlockReason(taskId);
        if (reason is not null) throw new RuleException(reason);
        SetStatus(actor, taskId, WorkTaskStatus.ChoNghiemThu, "gửi nghiệm thu");
    }

    /// <summary>Ghi metadata ảnh đã lưu file ngoài DB (UI copy file vào thư mục ảnh
    /// trước rồi gọi đây). File phải ≤ giới hạn đã chốt (AppSettings.MaxPhotoBytes).</summary>
    public Photo AddPhoto(User actor, long taskId, string relativePath, PhotoKind kind, long fileSizeBytes, string note, DateTime takenAtUtc)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        RequireCanContribute(actor, task);
        var max = _db.LoadSettings().MaxPhotoBytes;
        if (fileSizeBytes > max)
            throw new RuleException($"Ảnh {fileSizeBytes / 1024} KB vượt giới hạn {max / 1024} KB — nén lại rồi chụp/lưu lại.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Photos (TaskId, RelativePath, ThumbnailPath, Kind, TakenAtUtc, TakenById, Note, FileSizeBytes)
            VALUES ($t, $p, $p, $k, $at, $by, $n, $s); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$p", relativePath);
        cmd.Parameters.AddWithValue("$k", (int)kind);
        cmd.Parameters.AddWithValue("$at", takenAtUtc.ToString("o"));
        cmd.Parameters.AddWithValue("$by", actor.Id);
        cmd.Parameters.AddWithValue("$n", (note ?? "").Trim());
        cmd.Parameters.AddWithValue("$s", fileSizeBytes);
        var id = (long)cmd.ExecuteScalar()!;
        return new Photo
        {
            Id = id,
            TaskId = taskId,
            RelativePath = relativePath,
            ThumbnailPath = relativePath,
            Kind = kind,
            TakenAtUtc = takenAtUtc,
            TakenById = actor.Id,
            Note = (note ?? "").Trim(),
            FileSizeBytes = fileSizeBytes,
        };
    }

    public List<Photo> ListPhotos(long taskId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, TaskId, RelativePath, ThumbnailPath, Kind, TakenAtUtc, TakenById, Note, FileSizeBytes, SampleBatchId FROM Photos WHERE TaskId = $t ORDER BY TakenAtUtc;";
        cmd.Parameters.AddWithValue("$t", taskId);
        using var r = cmd.ExecuteReader();
        var list = new List<Photo>();
        while (r.Read())
        {
            list.Add(new Photo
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
                SampleBatchId = r.IsDBNull(9) ? null : r.GetInt64(9),
            });
        }

        return list;
    }

    // ---------- R6: S3/S5 — công thức % dùng chung + checklist + LaborCost ----------

    /// <summary>
    /// R6 — CÔNG THỨC CHUNG duy nhất cho % checklist có trọng số (§D4):
    /// 100 × Σ(đã tick × trọng số) / Σ(trọng số), làm tròn số nguyên; 0 khi chưa
    /// có bước nào. S0/S1/S2/S3/S4 đều dùng hàm này (qua
    /// <see cref="WorkTask.ChecklistPercent"/> hoặc trực tiếp) — không tính lại ở UI.
    /// </summary>
    public static int WeightedChecklistPercent(int doneWeight, int totalWeight) =>
        totalWeight == 0 ? 0 : (int)Math.Round(100.0 * doneWeight / totalWeight);

    public static int WeightedChecklistPercent(IEnumerable<ChecklistItem> items)
    {
        var list = items.ToList();
        return WeightedChecklistPercent(
            list.Where(i => i.IsDone).Sum(i => i.Weight),
            list.Sum(i => i.Weight));
    }

    /// <summary>R6 — checklist của 1 việc, theo thứ tự bước.</summary>
    public List<ChecklistItem> ListChecklist(long taskId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, TaskId, Title, [Order], IsDone, DoneAtUtc, DoneById, Weight FROM ChecklistItems WHERE TaskId = $t ORDER BY [Order], Id;";
        cmd.Parameters.AddWithValue("$t", taskId);
        using var r = cmd.ExecuteReader();
        var list = new List<ChecklistItem>();
        while (r.Read())
        {
            list.Add(new ChecklistItem
            {
                Id = r.GetInt64(0),
                TaskId = r.GetInt64(1),
                Title = r.GetString(2),
                Order = r.GetInt32(3),
                IsDone = r.GetInt32(4) == 1,
                DoneAtUtc = r.IsDBNull(5) ? null : DateTime.Parse(r.GetString(5)),
                DoneById = r.IsDBNull(6) ? null : r.GetInt64(6),
                Weight = r.GetInt32(7),
            });
        }

        return list;
    }

    /// <summary>R6 — thêm 1 bước checklist (trọng số 1–5, mặc định 1). Người đóng góp được thêm.</summary>
    public ChecklistItem AddChecklistItem(User actor, long taskId, string title, int weight = 1)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        RequireCanContribute(actor, task);
        if (string.IsNullOrWhiteSpace(title)) throw new RuleException("Tên bước không được để trống.");
        if (weight is < 1 or > 5) throw new RuleException("Trọng số bước phải từ 1 đến 5.");
        var order = ListChecklist(taskId).Count;
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO ChecklistItems (TaskId, Title, [Order], IsDone, Weight) VALUES ($t, $ti, $o, 0, $w); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$ti", title.Trim());
        cmd.Parameters.AddWithValue("$o", order);
        cmd.Parameters.AddWithValue("$w", weight);
        var id = (long)cmd.ExecuteScalar()!;
        Audit(actor, taskId, "thêm bước checklist", $"{task.Code}: {title.Trim()} (×{weight})");
        return new ChecklistItem { Id = id, TaskId = taskId, Title = title.Trim(), Order = order, Weight = weight };
    }

    /// <summary>R6 — tick/bỏ tick 1 bước checklist (ghi người + giờ tick).</summary>
    public void SetChecklistDone(User actor, long itemId, bool done)
    {
        var item = GetChecklistItem(itemId) ?? throw new RuleException("Bước checklist không tồn tại.");
        var task = GetTask(item.TaskId) ?? throw new RuleException("Việc không tồn tại.");
        RequireCanContribute(actor, task);
        if (item.IsDone == done) return;
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE ChecklistItems SET IsDone = $d, DoneAtUtc = $at, DoneById = $by WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$d", done ? 1 : 0);
        cmd.Parameters.AddWithValue("$at", done ? (object)DateTime.UtcNow.ToString("o") : DBNull.Value);
        cmd.Parameters.AddWithValue("$by", done ? (object)actor.Id : DBNull.Value);
        cmd.Parameters.AddWithValue("$id", itemId);
        cmd.ExecuteNonQuery();
        Audit(actor, item.TaskId, done ? "tick bước checklist" : "bỏ tick bước checklist",
            $"{task.Code}: {item.Title}");
    }

    /// <summary>R6 — đổi trọng số 1 bước checklist (1–5). % tiến độ tự tính lại theo công thức chung.</summary>
    public void SetChecklistWeight(User actor, long itemId, int weight)
    {
        var item = GetChecklistItem(itemId) ?? throw new RuleException("Bước checklist không tồn tại.");
        var task = GetTask(item.TaskId) ?? throw new RuleException("Việc không tồn tại.");
        RequireCanContribute(actor, task);
        if (weight is < 1 or > 5) throw new RuleException("Trọng số bước phải từ 1 đến 5.");
        if (item.Weight == weight) return;
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE ChecklistItems SET Weight = $w WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$w", weight);
        cmd.Parameters.AddWithValue("$id", itemId);
        cmd.ExecuteNonQuery();
        Audit(actor, item.TaskId, "đổi trọng số bước", $"{task.Code}: {item.Title} ×{item.Weight} → ×{weight}");
    }

    private ChecklistItem? GetChecklistItem(long itemId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, TaskId, Title, [Order], IsDone, DoneAtUtc, DoneById, Weight FROM ChecklistItems WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", itemId);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new ChecklistItem
        {
            Id = r.GetInt64(0),
            TaskId = r.GetInt64(1),
            Title = r.GetString(2),
            Order = r.GetInt32(3),
            IsDone = r.GetInt32(4) == 1,
            DoneAtUtc = r.IsDBNull(5) ? null : DateTime.Parse(r.GetString(5)),
            DoneById = r.IsDBNull(6) ? null : r.GetInt64(6),
            Weight = r.GetInt32(7),
        };
    }

    // ---------- R6: S3/S5 — chi phí nhân công ----------

    /// <summary>R6 — ai sửa được chi phí nhân công (V2.1 §C-S3/S5): Quản lý/Admin +
    /// Giám sát. Thợ (và các vai trò còn lại) chỉ xem.</summary>
    public static bool CanEditLaborCost(User actor) => actor.Role is Role.QuanLy or Role.GiamSat;

    private static void RequireCanEditLaborCost(User actor)
    {
        if (!CanEditLaborCost(actor))
            throw new RuleException("Chỉ Quản lý / Giám sát mới sửa được chi phí nhân công.");
    }

    /// <summary>R6 — sửa chi phí nhân công của 1 việc (VNĐ, tổng tiền trực tiếp, ≥ 0).</summary>
    public void UpdateLaborCost(User actor, long taskId, double laborCost)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        if (laborCost < 0) throw new RuleException("Chi phí nhân công không được âm.");
        RequireCanEditLaborCost(actor);
        if (Math.Abs(task.LaborCost - laborCost) < 0.0001) return;
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Tasks SET LaborCost = $lc, UpdatedAtUtc = $now WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$lc", laborCost);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$id", taskId);
        cmd.ExecuteNonQuery();
        Audit(actor, taskId, "đổi chi phí nhân công",
            $"{task.Code}: {task.LaborCost:N0} đ → {laborCost:N0} đ");
    }

    /// <summary>R6 — tổng chi phí nhân công của 1 dự án (cộng dồn theo việc — R17 đọc
    /// số này vào Giá vốn P&amp;L, §C-S17).</summary>
    public double TotalLaborCostByProject(long projectId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(SUM(LaborCost), 0) FROM Tasks WHERE ProjectId = $p;";
        cmd.Parameters.AddWithValue("$p", projectId);
        return Convert.ToDouble(cmd.ExecuteScalar()!);
    }

    // ---------- R6: S5 — tạo / sửa việc ----------

    /// <summary>R6 — tạo việc mới (S5): mã tự sinh TT-###### tăng tuần tự, trạng thái
    /// Mới, người giao = người tạo. LaborCost mặc định 0; đặt khác 0 thì người tạo
    /// phải có quyền sửa chi phí nhân công.</summary>
    public WorkTask CreateTask(User actor, TaskInput input)
    {
        ValidateTaskInput(input);
        if (input.LaborCost != 0) RequireCanEditLaborCost(actor);
        var now = DateTime.UtcNow.ToString("o");
        var code = NextTaskCode();
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc,
                LaborCost, SampleBatchId)
            VALUES ($c, $t, $d, $p, $loc, $st, $ag, $ae, $sp, $pr, 0, $sd, $dd, $now, $now, NULL, $lc, NULL);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$t", input.Title.Trim());
        cmd.Parameters.AddWithValue("$d", input.Description.Trim());
        cmd.Parameters.AddWithValue("$p", input.ProjectId);
        cmd.Parameters.AddWithValue("$loc", input.Location.Trim());
        cmd.Parameters.AddWithValue("$st", (int)input.Stage);
        cmd.Parameters.AddWithValue("$ag", actor.Id);
        cmd.Parameters.AddWithValue("$ae", input.AssigneeId);
        cmd.Parameters.AddWithValue("$sp", input.SupporterId is null ? DBNull.Value : input.SupporterId.Value);
        cmd.Parameters.AddWithValue("$pr", (int)input.Priority);
        cmd.Parameters.AddWithValue("$sd", input.StartDate is null ? DBNull.Value : input.StartDate.Value.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$dd", input.DueDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$now", now);
        cmd.Parameters.AddWithValue("$lc", input.LaborCost);
        var id = (long)cmd.ExecuteScalar()!;
        Audit(actor, id, "tạo việc", $"{code}: {input.Title.Trim()}");
        return GetTask(id)!;
    }

    /// <summary>R6 — sửa việc (S5): chỉ người giao / Quản lý (quy tắc sửa việc cũ).
    /// Đổi LaborCost thì người sửa phải có quyền sửa chi phí nhân công.</summary>
    public void UpdateTask(User actor, long taskId, TaskInput input)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        RequireCanEdit(actor, task);
        ValidateTaskInput(input);
        if (Math.Abs(input.LaborCost - task.LaborCost) > 0.0001) RequireCanEditLaborCost(actor);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            UPDATE Tasks SET Title = $t, Description = $d, ProjectId = $p, Location = $loc, Stage = $st,
                AssigneeId = $ae, SupporterId = $sp, Priority = $pr, StartDate = $sd, DueDate = $dd,
                LaborCost = $lc, UpdatedAtUtc = $now WHERE Id = $id;
            """;
        cmd.Parameters.AddWithValue("$t", input.Title.Trim());
        cmd.Parameters.AddWithValue("$d", input.Description.Trim());
        cmd.Parameters.AddWithValue("$p", input.ProjectId);
        cmd.Parameters.AddWithValue("$loc", input.Location.Trim());
        cmd.Parameters.AddWithValue("$st", (int)input.Stage);
        cmd.Parameters.AddWithValue("$ae", input.AssigneeId);
        cmd.Parameters.AddWithValue("$sp", input.SupporterId is null ? DBNull.Value : input.SupporterId.Value);
        cmd.Parameters.AddWithValue("$pr", (int)input.Priority);
        cmd.Parameters.AddWithValue("$sd", input.StartDate is null ? DBNull.Value : input.StartDate.Value.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$dd", input.DueDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$lc", input.LaborCost);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$id", taskId);
        cmd.ExecuteNonQuery();
        Audit(actor, taskId, "sửa việc", $"{task.Code}: {input.Title.Trim()}");
    }

    private void ValidateTaskInput(TaskInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title)) throw new RuleException("Tiêu đề việc không được để trống.");
        if (GetProject(input.ProjectId) is null) throw new RuleException("Dự án không tồn tại.");
        if (!UserExists(input.AssigneeId)) throw new RuleException("Người thực hiện không tồn tại.");
        if (input.SupporterId is not null && !UserExists(input.SupporterId.Value))
            throw new RuleException("Người hỗ trợ không tồn tại.");
        if (input.DueDate == default) throw new RuleException("Chưa chọn hạn xong.");
        if (input.LaborCost < 0) throw new RuleException("Chi phí nhân công không được âm.");
    }

    private bool UserExists(long userId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Users WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", userId);
        return (long)cmd.ExecuteScalar()! > 0;
    }

    private string NextTaskCode()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(MAX(CAST(SUBSTR(Code, 4) AS INTEGER)), 0) + 1 FROM Tasks WHERE Code LIKE 'TT-%';";
        var next = Convert.ToInt64(cmd.ExecuteScalar()!);
        return $"TT-{next:D6}";
    }

    // ---------- R6: S3 — vật tư + lịch sử của việc ----------

    /// <summary>R6 — vật tư gắn với việc (đề xuất / duyệt / xuất kho / thiếu).</summary>
    public List<MaterialRequest> ListMaterials(long taskId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, TaskId, Name, Quantity, Unit, Status, RequestedById, RequestedAtUtc FROM MaterialRequests WHERE TaskId = $t ORDER BY Id;";
        cmd.Parameters.AddWithValue("$t", taskId);
        using var r = cmd.ExecuteReader();
        var list = new List<MaterialRequest>();
        while (r.Read())
        {
            list.Add(new MaterialRequest
            {
                Id = r.GetInt64(0),
                TaskId = r.GetInt64(1),
                Name = r.GetString(2),
                Quantity = r.GetDouble(3),
                Unit = r.GetString(4),
                Status = (MaterialStatus)r.GetInt32(5),
                RequestedById = r.GetInt64(6),
                RequestedAtUtc = DateTime.Parse(r.GetString(7)),
            });
        }

        return list;
    }

    /// <summary>R6 — thêm vật tư cho việc (trạng thái Đề xuất). S3 chỉ gắn/đề xuất —
    /// phiếu kho (S9/S10) thuộc R9/R10, không làm ở đây.</summary>
    public MaterialRequest AddMaterialRequest(User actor, long taskId, string name, double quantity, string unit)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        RequireCanContribute(actor, task);
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên vật tư không được để trống.");
        if (quantity <= 0) throw new RuleException("Số lượng vật tư phải lớn hơn 0.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO MaterialRequests (TaskId, Name, Quantity, Unit, Status, RequestedById, RequestedAtUtc)
            VALUES ($t, $n, $q, $u, 0, $by, $now); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$n", name.Trim());
        cmd.Parameters.AddWithValue("$q", quantity);
        cmd.Parameters.AddWithValue("$u", (unit ?? "").Trim());
        cmd.Parameters.AddWithValue("$by", actor.Id);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        var id = (long)cmd.ExecuteScalar()!;
        Audit(actor, taskId, "thêm vật tư", $"{task.Code}: {name.Trim()} × {quantity} {(unit ?? "").Trim()}");
        return new MaterialRequest
        {
            Id = id,
            TaskId = taskId,
            Name = name.Trim(),
            Quantity = quantity,
            Unit = (unit ?? "").Trim(),
            Status = MaterialStatus.DeXuat,
            RequestedById = actor.Id,
            RequestedAtUtc = DateTime.UtcNow,
        };
    }

    /// <summary>R6 — lịch sử việc (AuditLog mới nhất trước), kèm tên người thực hiện.</summary>
    public List<AuditLog> ListHistory(long taskId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT a.Id, a.TaskId, a.UserId, a.Action, a.Detail, a.AtUtc,
                   (SELECT u.Name FROM Users u WHERE u.Id = a.UserId)
            FROM AuditLog a WHERE a.TaskId = $t ORDER BY a.AtUtc DESC, a.Id DESC;
            """;
        cmd.Parameters.AddWithValue("$t", taskId);
        using var r = cmd.ExecuteReader();
        var list = new List<AuditLog>();
        while (r.Read())
        {
            list.Add(new AuditLog
            {
                Id = r.GetInt64(0),
                TaskId = r.GetInt64(1),
                UserId = r.GetInt64(2),
                Action = r.GetString(3),
                Detail = r.GetString(4),
                AtUtc = DateTime.Parse(r.GetString(5)),
                UserName = r.IsDBNull(6) ? "" : r.GetString(6),
            });
        }

        return list;
    }

    // ---------- Đổi trạng thái + lịch sử ----------

    private void SetStatus(User actor, long taskId, WorkTaskStatus to, string action, string? detail = null)
    {
        var task = GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Tasks SET Status = $s, UpdatedAtUtc = $now, CompletedAtUtc = $done WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$s", (int)to);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$done", to == WorkTaskStatus.HoanThanh ? (object)DateTime.UtcNow.ToString("o") : DBNull.Value);
        cmd.Parameters.AddWithValue("$id", taskId);
        cmd.ExecuteNonQuery();
        Audit(actor, taskId, action, detail ?? $"{task.Code}: {TaskStatusNames.NameOf(task.Status)} → {TaskStatusNames.NameOf(to)}");
    }

    private void Audit(User actor, long? taskId, string action, string detail)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO AuditLog (TaskId, UserId, Action, Detail, AtUtc) VALUES ($t, $u, $a, $d, $now);";
        cmd.Parameters.AddWithValue("$t", taskId is null ? DBNull.Value : taskId.Value);
        cmd.Parameters.AddWithValue("$u", actor.Id);
        cmd.Parameters.AddWithValue("$a", action);
        cmd.Parameters.AddWithValue("$d", detail);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    private static void RequireCanEdit(User actor, WorkTask task)
    {
        if (actor.Role == Role.QuanLy || task.AssignerId == actor.Id) return;
        throw new RuleException("Chỉ người giao / quản lý mới sửa việc của người khác.");
    }

    private static void RequireCanContribute(User actor, WorkTask task)
    {
        if (actor.Role == Role.QuanLy
            || task.AssigneeId == actor.Id
            || task.SupporterId == actor.Id
            || task.AssignerId == actor.Id) return;
        throw new RuleException("Chỉ người làm / người giao / quản lý mới cập nhật việc này.");
    }
}
