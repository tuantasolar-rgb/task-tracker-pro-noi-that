// R11 — S7 Dashboard + S4 Tổng quan dự án (viết lại sạch từ V2-15, GIỮ + BỔ SUNG
// V2.1): 4 KPI việc + dòng phụ giá trị tồn kho trên thẻ KPI 3 + lọc Giai đoạn
// thi công / Kỳ báo cáo + 6 biểu đồ BĐ1–BĐ6 + drill-down + nhật ký nhắc gần đây;
// S4: tiến độ + baseline + dải tiền chi phí nhân công.
// MỌI số tính ở đây (service), view chỉ hiển thị — không hard-code số đếm,
// không rải công thức ra UI (bài học việc 92). Ngữ nghĩa lọc đã chốt
// (quyết việc 103 (10) — T3):
// - Giai đoạn thi công áp cho mọi số việc (KPI + BĐ1–BĐ6).
// - Kỳ báo cáo THAY ô "Khoảng ngày" cũ, chỉ áp cho BĐ3 (hoàn thành theo tuần)
//   và KPI "Việc hoàn thành" (KPI duy nhất gắn với kỳ); việc đang mở / trễ hạn /
//   chờ nghiệm thu là trạng thái hiện tại nên không chịu kỳ.
// - KPI kho (giá trị tồn) KHÔNG chịu lọc Giai đoạn/Kỳ — luôn toàn xưởng.
// - BĐ5 + S4 đọc % kế hoạch qua GanttService.ProjectPlannedPercent (dùng chung
//   với S15 R7), cờ Trễ > 10pp (GanttService.FlagOf).
// - % tiến độ 1 dự án = việc xong / tổng việc không tính Hủy (cùng công thức BĐ5
//   của V2-15 — BĐ5 và S4 dùng chung 1 mẫu số).
// - Quyền xem tiền: dòng phụ giá trị tồn + dải tiền nhân công chỉ hiện khi
//   FinanceVisibility.CanSeeCost (Quản lý + Thủ kho; Thợ/Giám sát/Sale ẩn).

namespace TaskTrackerPro.Core;

/// <summary>Kỳ báo cáo S7 (Q-D3): Ngày / Tuần / Tháng / Tất cả — mặc định Tháng.
/// Thay ô "Khoảng ngày" cũ (quyết việc 103 (10)).</summary>
public enum ReportPeriod { Ngay = 0, Tuan = 1, Thang = 2, TatCa = 3 }

/// <summary>Bộ lọc S7: Giai đoạn thi công (null = Tất cả) + Kỳ báo cáo.</summary>
public sealed class DashboardFilter
{
    public Stage? Stage { get; set; }
    public ReportPeriod Period { get; set; } = ReportPeriod.Thang;
    public static DashboardFilter Default => new();

    /// <summary>Kỳ báo cáo → khoảng ngày; null khi Tất cả (không giới hạn).
    /// Tuần tính từ thứ Hai.</summary>
    public (DateOnly From, DateOnly To)? ResolveRange(DateOnly today) => Period switch
    {
        ReportPeriod.Ngay => (today, today),
        ReportPeriod.Tuan => (DashboardService.WeekStart(today), today),
        ReportPeriod.Thang => (new DateOnly(today.Year, today.Month, 1), today),
        _ => null,
    };
}

public sealed class StatusCount { public WorkTaskStatus Status { get; set; } public int Count { get; set; } public int Percent { get; set; } }
public sealed class PersonOverdue { public long UserId { get; set; } public string UserName { get; set; } = ""; public int Count { get; set; } }
public sealed class WeekCompleted { public DateOnly WeekStart { get; set; } public int Count { get; set; } }
public sealed class WaitingTask { public long TaskId { get; set; } public string Title { get; set; } = ""; public string ProjectName { get; set; } = ""; public int DaysWaiting { get; set; } public bool TooLong { get; set; } }
public sealed class ProjectProgress { public long ProjectId { get; set; } public string ProjectName { get; set; } = ""; public int Percent { get; set; } public int OverdueCount { get; set; } public int? PlannedPercent { get; set; } public bool HasBaseline { get; set; } public GanttFlag Flag { get; set; } = GanttFlag.NotSet; }
public sealed class MaterialShortageRow { public string Name { get; set; } = ""; public int Count { get; set; } public long TaskId { get; set; } }

/// <summary>4 KPI S7 — đếm từ service tại thời điểm hiển thị. StockValue là giá
/// trị tồn kho toàn xưởng (KHÔNG chịu lọc); null = chưa đủ dữ liệu đơn giá nhập.</summary>
public sealed class DashboardKpis
{
    public int OpenCount { get; set; }
    public int OverdueCount { get; set; }
    public int WaitingCount { get; set; }
    public int CompletedCount { get; set; }
    public double? StockValue { get; set; }
    public bool CanSeeStockValue { get; set; }
}

public sealed class DashboardData
{
    public DateTime ComputedAtUtc { get; set; }
    public bool IsEmpty { get; set; }
    public bool HasProjects { get; set; }
    public DashboardKpis Kpis { get; set; } = new();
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

/// <summary>S4 — Tổng quan 1 dự án: tiến độ + kế hoạch + 4 thẻ số + dải tiền nhân
/// công + danh sách việc (tối đa 10, việc tắc trước).</summary>
public sealed class ProjectOverview
{
    public Project Project { get; set; } = new();
    public int ActualPercent { get; set; }
    public int DoneCount { get; set; }
    public int TotalCount { get; set; }
    public int? PlannedPercent { get; set; }
    public bool HasBaseline { get; set; }
    public GanttFlag Flag { get; set; } = GanttFlag.NotSet;
    public double LaborCostTotal { get; set; }
    public bool CanSeeLaborCost { get; set; }
    public int Overdue { get; set; }
    public int Waiting { get; set; }
    public int MaterialShortage { get; set; }
    public int DoneThisWeek { get; set; }
    public string OverdueSub { get; set; } = "";
    public string WaitingSub { get; set; } = "";
    public string ShortageSub { get; set; } = "";
    public string DoneWeekSub { get; set; } = "";
    public List<WorkTask> Tasks { get; set; } = new();
}

public sealed class DashboardService
{
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly StockService _stock;
    private readonly GanttService _gantt;
    private readonly NotificationService _notify;

    public DashboardService(AppDb db)
    {
        _db = db;
        _svc = new TaskService(db);
        _stock = new StockService(db);
        _gantt = new GanttService(db, _svc);
        _notify = new NotificationService(db);
    }

    /// <summary>Thứ Hai của tuần chứa ngày (tuần tính từ thứ Hai, như BĐ3 V2-15).</summary>
    public static DateOnly WeekStart(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));

    // ---------- KPI ----------

    public DashboardKpis GetKpis(DashboardFilter filter, User viewer, DateOnly? today = null)
    {
        // Việc 150 (F9/R11): kỳ báo cáo + đếm quá hạn theo ngày VN (xem filter Overdue).
        var day = today ?? LocalDate.Today();
        var range = filter.ResolveRange(day);
        var tasks = ScopedTasks(filter, viewer);
        var open = tasks.Where(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)).ToList();
        return new DashboardKpis
        {
            OpenCount = open.Count,
            OverdueCount = open.Count(t => t.DueDate < day),
            WaitingCount = tasks.Count(t => t.Status == WorkTaskStatus.ChoNghiemThu),
            CompletedCount = tasks.Count(t => t.Status == WorkTaskStatus.HoanThanh
                && t.CompletedAtUtc.HasValue
                && (range is null
                    || (LocalDate.Today(t.CompletedAtUtc.Value) >= range.Value.From
                        && LocalDate.Today(t.CompletedAtUtc.Value) <= range.Value.To))),
            // KPI kho KHÔNG chịu lọc — luôn toàn xưởng (quyết việc 103 (10)).
            StockValue = _stock.TotalStockValue(),
            CanSeeStockValue = _stock.CanSeeStockValue(viewer),
        };
    }

    // ---------- S7: 6 biểu đồ ----------

    public DashboardData GetDashboard(DashboardFilter filter, User viewer, DateOnly? today = null)
    {
        var day = today ?? LocalDate.Today();
        var range = filter.ResolveRange(day) ?? (day.AddDays(-55), day);
        var tasks = ScopedTasks(filter, viewer);
        var data = new DashboardData
        {
            ComputedAtUtc = DateTime.UtcNow,
            IsEmpty = CountTable("Tasks") == 0,
            HasProjects = CountTable("Projects") > 0,
            Kpis = GetKpis(filter, viewer, day),
        };

        // BĐ1: việc mở theo trạng thái — đủ 4 dòng đúng thứ tự (kể cả 0), không tính Hủy.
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

        // BĐ2: quá hạn theo người — việc còn mở có hạn < hôm nay; giảm dần theo số lượng.
        data.OverdueByPerson = tasks
            .Where(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy) && t.DueDate < day)
            .GroupBy(t => t.AssigneeId)
            .Select(g => new PersonOverdue { UserId = g.Key, UserName = _svc.UserName(g.Key), Count = g.Count() })
            .Where(p => p.Count > 0)
            .OrderByDescending(p => p.Count).ThenBy(p => p.UserName, StringComparer.Ordinal)
            .ToList();

        // BĐ3: hoàn thành mỗi tuần — chỉ việc hoàn thành trong khoảng kỳ báo cáo;
        // đủ các tuần trong khoảng kể cả 0; tối đa 8 tuần (khoảng dài hơn thì lấy
        // 8 tuần gần nhất). Số tuần = (số ngày trong khoảng)/7 + 1.
        var completedByWeek = tasks
            .Where(t => t.Status == WorkTaskStatus.HoanThanh && t.CompletedAtUtc.HasValue)
            .Select(t => LocalDate.Today(t.CompletedAtUtc!.Value))
            .Where(d => d >= range.From && d <= range.To)
            .GroupBy(WeekStart)
            .ToDictionary(g => g.Key, g => g.Count());
        var weekCount = Math.Min((range.To.DayNumber - range.From.DayNumber) / 7 + 1, 8);
        var lastWeek = WeekStart(range.To);
        data.CompletedByWeek = Enumerable.Range(0, weekCount)
            .Select(i => lastWeek.AddDays(-7 * (weekCount - 1 - i)))
            .Select(w => new WeekCompleted
            {
                WeekStart = w,
                Count = completedByWeek.TryGetValue(w, out var c) ? c : 0,
            })
            .ToList();

        // BĐ4: việc chờ nghiệm thu — DaysWaiting = hôm nay − ngày cập nhật;
        // TooLong khi chờ > 3 ngày; chờ lâu nhất trước, tối đa 5.
        // Việc 150 (điểm 11, phát hiện thêm trong lúc sửa): ngày cập nhật cũng
        // phải theo ngày VN như `day` (điểm 7) — lấy ngày UTC của UpdatedAtUtc
        // sẽ thừa 1 ngày trong khung 00:00–07:00 VN. Cùng mẫu BĐ3 trên
        // (LocalDate.Today(CompletedAtUtc)).
        var waiting = tasks
            .Where(t => t.Status == WorkTaskStatus.ChoNghiemThu)
            .Select(t =>
            {
                var days = day.DayNumber - LocalDate.Today(t.UpdatedAtUtc).DayNumber;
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

        // BĐ5: tiến độ theo dự án — % thực tế = xong/tổng không tính Hủy; % kế hoạch
        // qua GanttService.ProjectPlannedPercent (dùng chung S15 R7); cờ Trễ > 10pp.
        data.ByProject = tasks
            .GroupBy(t => t.ProjectId)
            .Select(g =>
            {
                var list = g.ToList();
                var denom = list.Count(t => t.Status != WorkTaskStatus.Huy);
                var done = list.Count(t => t.Status == WorkTaskStatus.HoanThanh);
                var percent = denom == 0 ? 0 : (int)Math.Round(100.0 * done / denom);
                var hasBaseline = _gantt.HasBaseline(g.Key);
                var planned = hasBaseline ? _gantt.ProjectPlannedPercent(g.Key, day) : null;
                return new ProjectProgress
                {
                    ProjectId = g.Key,
                    ProjectName = ProjectName(g.Key),
                    Percent = percent,
                    OverdueCount = list.Count(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)
                        && t.DueDate < day),
                    PlannedPercent = planned,
                    HasBaseline = hasBaseline,
                    Flag = planned is null ? GanttFlag.NotSet : GanttService.FlagOf(percent, planned.Value),
                };
            })
            .OrderBy(p => p.Percent).ThenBy(p => p.ProjectName, StringComparer.Ordinal)
            .ToList();

        // BĐ6: vật tư báo thiếu — đề xuất Status = Thiếu của việc trong phạm vi;
        // nhóm theo tên, giảm dần theo số lượng, tối đa 5; TaskId = Id nhỏ nhất.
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

    // ---------- S4: Tổng quan dự án ----------

    public ProjectOverview GetProjectOverview(long projectId, User viewer, DateOnly? today = null)
    {
        var day = today ?? LocalDate.Today();
        var project = _svc.GetProject(projectId) ?? throw new RuleException("Dự án không tồn tại.");
        var tasks = ListAll(new TaskFilter { ProjectId = projectId, PageSize = 200 });
        var denom = tasks.Count(t => t.Status != WorkTaskStatus.Huy);
        var done = tasks.Count(t => t.Status == WorkTaskStatus.HoanThanh);
        var actual = denom == 0 ? 0 : (int)Math.Round(100.0 * done / denom);
        var hasBaseline = _gantt.HasBaseline(projectId);
        var planned = hasBaseline ? _gantt.ProjectPlannedPercent(projectId, day) : null;
        var overdueTasks = tasks.Where(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)
            && t.DueDate < day).ToList();
        var waitingTasks = tasks.Where(t => t.Status == WorkTaskStatus.ChoNghiemThu).ToList();
        var shortageCount = tasks.Sum(t => _svc.ListMaterials(t.Id).Count(m => m.Status == MaterialStatus.Thieu));
        var weekStart = WeekStart(day);
        var weekEnd = weekStart.AddDays(6);
        var weekTasks = tasks.Count(t => t.DueDate >= weekStart && t.DueDate <= weekEnd);
        var doneThisWeek = tasks.Count(t => t.Status == WorkTaskStatus.HoanThanh
            && t.CompletedAtUtc.HasValue
            && LocalDate.Today(t.CompletedAtUtc.Value) >= weekStart
            && LocalDate.Today(t.CompletedAtUtc.Value) <= weekEnd);

        return new ProjectOverview
        {
            Project = project,
            ActualPercent = actual,
            DoneCount = done,
            TotalCount = denom,
            PlannedPercent = planned,
            HasBaseline = hasBaseline,
            Flag = planned is null ? GanttFlag.NotSet : GanttService.FlagOf(actual, planned.Value),
            LaborCostTotal = _svc.TotalLaborCostByProject(projectId),
            CanSeeLaborCost = FinanceVisibility.CanSeeCost(Authorization.PermissionsFor(_db, viewer)),
            Overdue = overdueTasks.Count,
            Waiting = waitingTasks.Count,
            MaterialShortage = shortageCount,
            DoneThisWeek = doneThisWeek,
            OverdueSub = overdueTasks.Count > 0
                ? $"Việc quá hạn lâu nhất {overdueTasks.Max(t => day.DayNumber - t.DueDate.DayNumber)} ngày"
                : "Không có việc quá hạn",
            WaitingSub = waitingTasks.Count > 0
                ? $"Chờ lâu nhất {waitingTasks.Max(t => Math.Max(0, day.DayNumber - t.DueDate.DayNumber))} ngày"
                : "Không có việc chờ nghiệm thu",
            ShortageSub = shortageCount > 0 ? $"{shortageCount} mã dưới định mức" : "Không có vật tư thiếu",
            DoneWeekSub = $"Trong {weekTasks} việc của tuần",
            // Việc tắc (quá hạn) trước, rồi chờ nghiệm thu, rồi còn lại theo hạn; tối đa 10.
            Tasks = tasks
                .OrderBy(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy) && t.DueDate < day ? 0
                    : t.Status == WorkTaskStatus.ChoNghiemThu ? 1 : 2)
                .ThenBy(t => t.DueDate).ThenBy(t => t.Id)
                .Take(10)
                .ToList(),
        };
    }

    // ---------- Nhật ký nhắc gần đây (R8) ----------

    public List<Notification> RecentReminders(long userId, int count = 5) =>
        _notify.ListReminderLog(userId, count);

    // ---------- Drill-down: bộ lọc S1 tương ứng (kiểm ở tầng service) ----------

    private static TaskFilter WithScope(DashboardFilter scope, TaskFilter f)
    {
        f.Stage = scope.Stage;
        return f;
    }

    public static TaskFilter FilterForStatus(WorkTaskStatus status, DashboardFilter scope) =>
        WithScope(scope, new TaskFilter { Status = status });

    public static TaskFilter FilterForOpen(DashboardFilter scope) =>
        WithScope(scope, new TaskFilter { Open = true });

    public static TaskFilter FilterForOverdue(DashboardFilter scope) =>
        WithScope(scope, new TaskFilter { Overdue = true });

    public static TaskFilter FilterForOverduePerson(long userId, DashboardFilter scope) =>
        WithScope(scope, new TaskFilter { Overdue = true, AssigneeId = userId });

    public static TaskFilter FilterForWaiting(DashboardFilter scope) =>
        WithScope(scope, new TaskFilter { WaitingApproval = true });

    public static TaskFilter FilterForCompleted(DashboardFilter scope) =>
        WithScope(scope, new TaskFilter { Status = WorkTaskStatus.HoanThanh });

    public static TaskFilter FilterForWeek(DateOnly weekStart, DashboardFilter scope) =>
        WithScope(scope, new TaskFilter
        {
            Status = WorkTaskStatus.HoanThanh,
            CompletedFrom = weekStart,
            CompletedTo = weekStart.AddDays(6),
        });

    public static TaskFilter FilterForShortage(DashboardFilter scope) =>
        WithScope(scope, new TaskFilter { MaterialShortage = true });

    // ---------- Nội bộ ----------

    /// <summary>Việc trong phạm vi: Quản lý thấy toàn bộ; vai trò khác chỉ việc mình
    /// tham gia (AssigneeId / AssignerId / SupporterId) — cùng quy tắc V2-15.
    /// Giai đoạn lọc ở tầng service (không lọc ở view).</summary>
    private List<WorkTask> ScopedTasks(DashboardFilter filter, User viewer)
    {
        var tf = new TaskFilter { PageSize = 200 };
        if (viewer.Role != Role.QuanLy) tf.VisibleToUserId = viewer.Id;
        var tasks = ListAll(tf);
        if (filter.Stage is not null) tasks = tasks.Where(t => t.Stage == filter.Stage.Value).ToList();
        return tasks;
    }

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
}
