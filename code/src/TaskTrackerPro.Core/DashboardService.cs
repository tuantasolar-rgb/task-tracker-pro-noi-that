// Task Tracker Pro V1.2 — Dashboard (S7), Core.
// API chốt cho 2 agent WPF/Web code theo — KHÔNG đổi tên/chữ ký.
// Quy tắc tính theo THIET-KE-UI.md V1.2-2/V1.2-3/V1.2-5 (đã chốt 06/12/2026):
// - Quyền xem: Quản lý thấy toàn bộ; người khác chỉ việc mình tham gia
//   (AssigneeId / AssignerId / SupporterId) — áp cho cả 6 biểu đồ + vật tư.
// - ProjectId / AssigneeId lọc việc, áp cả 6 biểu đồ.
// - Khoảng ngày CHỈ áp cho BĐ3; BĐ1/BĐ2/BĐ4/BĐ5/BĐ6 không lọc theo ngày.
// - Ngày so sánh theo ngày UTC; tuần tính từ thứ Hai (TaskService.WeekStart).
// - Không migration, không đổi DB — chỉ đọc qua TaskService + 2 COUNT(*) trực tiếp.

namespace TaskTrackerPro.Core;

public enum DashboardDateRange { ThisWeek = 0, Last4Weeks = 1, Last8Weeks = 2, Custom = 3 }

public sealed class DashboardFilter
{
    public long? ProjectId { get; set; }
    public long? AssigneeId { get; set; }
    public DashboardDateRange Range { get; set; } = DashboardDateRange.Last4Weeks;
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public static DashboardFilter Default => new() { Range = DashboardDateRange.Last4Weeks };

    /// <summary>ThisWeek: thứ Hai tuần này..today; Last4Weeks: today-27..today;
    /// Last8Weeks: today-55..today; Custom: From..To (thiếu From/To thì fallback
    /// Last4Weeks; From &gt; To thì đổi chiều).</summary>
    public (DateOnly From, DateOnly To) ResolveRange(DateOnly today)
    {
        return Range switch
        {
            DashboardDateRange.ThisWeek => (TaskService.WeekStart(today), today),
            DashboardDateRange.Last8Weeks => (today.AddDays(-55), today),
            DashboardDateRange.Custom when From is not null && To is not null =>
                From.Value <= To.Value ? (From.Value, To.Value) : (To.Value, From.Value),
            _ => (today.AddDays(-27), today),
        };
    }
}

public sealed class StatusCount { public WorkTaskStatus Status { get; set; } public int Count { get; set; } public int Percent { get; set; } }
public sealed class PersonOverdue { public long UserId { get; set; } public string UserName { get; set; } = ""; public int Count { get; set; } }
public sealed class WeekCompleted { public DateOnly WeekStart { get; set; } public int Count { get; set; } }
public sealed class WaitingTask { public long TaskId { get; set; } public string Title { get; set; } = ""; public string ProjectName { get; set; } = ""; public int DaysWaiting { get; set; } public bool TooLong { get; set; } }
public sealed class ProjectProgress { public long ProjectId { get; set; } public string ProjectName { get; set; } = ""; public int Percent { get; set; } public int OverdueCount { get; set; } }
public sealed class MaterialShortageRow { public string Name { get; set; } = ""; public int Count { get; set; } public long TaskId { get; set; } }

public sealed class DashboardData
{
    public DateTime ComputedAtUtc { get; set; }
    public bool IsEmpty { get; set; }
    public bool HasActiveSampleBatch { get; set; }
    public List<StatusCount> ByStatus { get; set; } = new();
    public int OpenTotal { get; set; }
    public List<PersonOverdue> OverdueByPerson { get; set; } = new();
    public List<WeekCompleted> CompletedByWeek { get; set; } = new();
    public int WaitingTotal { get; set; }
    public List<WaitingTask> WaitingTop { get; set; } = new();
    public List<ProjectProgress> ByProject { get; set; } = new();
    public List<MaterialShortageRow> Shortages { get; set; } = new();
    public int MaterialProposed { get; set; }
    public int MaterialApproved { get; set; }
    public int MaterialShortage { get; set; }
}

public sealed class DashboardService
{
    private readonly AppDb _db;
    private readonly TaskService _svc;

    public DashboardService(AppDb db, TaskService svc)
    {
        _db = db;
        _svc = svc;
    }

    public DashboardData GetDashboard(DashboardFilter filter, User? viewerOverride = null)
    {
        var viewer = viewerOverride ?? _svc.CurrentUser;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (from, to) = filter.ResolveRange(today);

        // Phạm vi việc: dự án + người làm + quyền xem. Không lọc theo ngày ở đây —
        // chỉ BĐ3 dùng khoảng ngày, các biểu đồ còn lại tính trên toàn bộ việc trong phạm vi.
        var tf = new TaskFilter { ProjectId = filter.ProjectId, AssigneeId = filter.AssigneeId, PageSize = 200 };
        if (viewer.Role != Role.QuanLy) tf.VisibleToUserId = viewer.Id;
        var tasks = ListAll(tf);

        var data = new DashboardData
        {
            ComputedAtUtc = DateTime.UtcNow,
            IsEmpty = CountTable("Tasks") == 0,
            HasActiveSampleBatch = CountWhere("SampleBatches", "Status = 0") > 0,
        };

        // ---------- BĐ1: việc mở theo trạng thái ----------
        // Đủ 4 dòng theo đúng thứ tự Mới/Đang làm/Chờ nghiệm thu/Hoàn thành (kể cả 0);
        // KHÔNG tính Hủy; Percent = Count*100/tổng 4 trạng thái (làm tròn số nguyên).
        var order = new[] { WorkTaskStatus.Moi, WorkTaskStatus.DangLam, WorkTaskStatus.ChoNghiemThu, WorkTaskStatus.HoanThanh };
        var byStatusCount = order.ToDictionary(s => s, _ => 0);
        foreach (var t in tasks)
            if (byStatusCount.ContainsKey(t.Status)) byStatusCount[t.Status]++;
        var statusTotal = byStatusCount.Values.Sum();
        data.ByStatus = order.Select(s => new StatusCount
        {
            Status = s,
            Count = byStatusCount[s],
            Percent = statusTotal == 0 ? 0 : (int)Math.Round(100.0 * byStatusCount[s] / statusTotal),
        }).ToList();
        data.OpenTotal = byStatusCount[WorkTaskStatus.Moi] + byStatusCount[WorkTaskStatus.DangLam]
            + byStatusCount[WorkTaskStatus.ChoNghiemThu];

        // ---------- BĐ2: quá hạn theo người ----------
        // Việc còn mở (không Hoàn thành/Hủy) mà DueDate < ngày UTC hôm nay; nhóm theo
        // AssigneeId; chỉ người có Count > 0; giảm dần theo Count, rồi tên người.
        data.OverdueByPerson = tasks
            .Where(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy) && t.DueDate < today)
            .GroupBy(t => t.AssigneeId)
            .Select(g => new PersonOverdue { UserId = g.Key, UserName = _svc.UserName(g.Key), Count = g.Count() })
            .Where(p => p.Count > 0)
            .OrderByDescending(p => p.Count).ThenBy(p => p.UserName, StringComparer.Ordinal)
            .ToList();

        // ---------- BĐ3: hoàn thành mỗi tuần ----------
        // Việc Hoàn thành có ngày CompletedAtUtc (UTC) trong khoảng đã chọn; gom theo tuần
        // (thứ Hai). Đủ các tuần trong khoảng kể cả Count = 0; tối đa 8 tuần (khoảng dài
        // hơn thì lấy 8 tuần gần nhất), tuần cuối khoảng ở cuối danh sách.
        // Số tuần = (số ngày trong khoảng)/7 + 1: 28 ngày → 4 tuần, 56 ngày → 8 tuần,
        // tuần này → 1 tuần — đúng mọi ngày trong tuần, không lệch như khi đếm từ
        // WeekStart(From) (khoảng 28 ngày bắt đầu thứ 3–Chủ nhật sẽ ra 5 tuần).
        var completedByWeek = tasks
            .Where(t => t.Status == WorkTaskStatus.HoanThanh && t.CompletedAtUtc.HasValue)
            .Select(t => t.CompletedAtUtc!.Value)
            .Select(d => DateOnly.FromDateTime(d))
            .Where(d => d >= from && d <= to)
            .GroupBy(TaskService.WeekStart)
            .ToDictionary(g => g.Key, g => g.Count());
        var weekCount = Math.Min((to.DayNumber - from.DayNumber) / 7 + 1, 8);
        var lastWeek = TaskService.WeekStart(to);
        data.CompletedByWeek = Enumerable.Range(0, weekCount)
            .Select(i => lastWeek.AddDays(-7 * (weekCount - 1 - i)))
            .Select(w => new WeekCompleted
            {
                WeekStart = w,
                Count = completedByWeek.TryGetValue(w, out var c) ? c : 0,
            })
            .ToList();

        // ---------- BĐ4: việc chờ nghiệm thu ----------
        // DaysWaiting = ngày UTC hôm nay − ngày UTC của UpdatedAtUtc (đúng quy ước sẵn có
        // trong GetReminders); TooLong = DaysWaiting > 3; chờ lâu nhất trước, tối đa 5;
        // WaitingTotal = tổng số việc chờ (không giới hạn 5).
        var waiting = tasks
            .Where(t => t.Status == WorkTaskStatus.ChoNghiemThu)
            .Select(t =>
            {
                var days = today.DayNumber - DateOnly.FromDateTime(t.UpdatedAtUtc).DayNumber;
                return new WaitingTask
                {
                    TaskId = t.Id,
                    Title = t.Title,
                    ProjectName = ProjectName(t.ProjectId),
                    DaysWaiting = days,
                    TooLong = days > 3,
                };
            })
            .OrderByDescending(w => w.DaysWaiting).ThenBy(w => w.TaskId)
            .ToList();
        data.WaitingTotal = waiting.Count;
        data.WaitingTop = waiting.Take(5).ToList();

        // ---------- BĐ5: tiến độ theo dự án ----------
        // Mỗi dự án có việc trong phạm vi+lọc: Percent = Hoàn thành*100/tổng việc
        // (không tính Hủy), 0 khi tổng = 0; OverdueCount = việc còn mở quá hạn của dự án;
        // xếp Percent tăng dần, rồi tên dự án.
        data.ByProject = tasks
            .GroupBy(t => t.ProjectId)
            .Select(g =>
            {
                var list = g.ToList();
                var denom = list.Count(t => t.Status != WorkTaskStatus.Huy);
                var done = list.Count(t => t.Status == WorkTaskStatus.HoanThanh);
                return new ProjectProgress
                {
                    ProjectId = g.Key,
                    ProjectName = ProjectName(g.Key),
                    Percent = denom == 0 ? 0 : (int)Math.Round(100.0 * done / denom),
                    OverdueCount = list.Count(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)
                        && t.DueDate < today),
                };
            })
            .OrderBy(p => p.Percent).ThenBy(p => p.ProjectName, StringComparer.Ordinal)
            .ToList();

        // ---------- BĐ6: vật tư báo thiếu + tóm tắt ----------
        // Đề xuất vật tư Status = Thiếu của việc trong phạm vi+lọc; nhóm theo Name chính
        // xác (kể cả tiền tố [MẪU]); giảm dần theo Count, tối đa 5; TaskId = Id nhỏ nhất
        // của việc có đề xuất Thiếu tên đó. Tóm tắt đếm theo trạng thái, không giới hạn 5.
        var materials = tasks.SelectMany(t => _svc.ListMaterials(t.Id)).ToList();
        data.MaterialProposed = materials.Count(m => m.Status == MaterialStatus.DeXuat);
        data.MaterialApproved = materials.Count(m => m.Status == MaterialStatus.DaDuyet);
        data.MaterialShortage = materials.Count(m => m.Status == MaterialStatus.Thieu);
        data.Shortages = materials
            .Where(m => m.Status == MaterialStatus.Thieu)
            .GroupBy(m => m.Name, StringComparer.Ordinal)
            .Select(g => new MaterialShortageRow { Name = g.Key, Count = g.Count(), TaskId = g.Min(m => m.TaskId) })
            .OrderByDescending(r => r.Count).ThenBy(r => r.Name, StringComparer.Ordinal)
            .Take(5)
            .ToList();

        return data;
    }

    /// <summary>Lấy toàn bộ việc khớp lọc, qua từng trang ListTasks (PageSize kẹp tối đa 200).</summary>
    private List<WorkTask> ListAll(TaskFilter f)
    {
        var all = new List<WorkTask>();
        var page = 1;
        while (true)
        {
            f.Page = page;
            var (items, total) = _svc.ListTasks(f);
            all.AddRange(items);
            if (all.Count >= total || items.Count == 0) break;
            page++;
        }
        return all;
    }

    private string ProjectName(long projectId) => _svc.GetProject(projectId)?.Name ?? "?";

    private long CountTable(string table)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(*) FROM {table};";
        return (long)cmd.ExecuteScalar()!;
    }

    private long CountWhere(string table, string where)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(*) FROM {table} WHERE {where};";
        return (long)cmd.ExecuteScalar()!;
    }
}
