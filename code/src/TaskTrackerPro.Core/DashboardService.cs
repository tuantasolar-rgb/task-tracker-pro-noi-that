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
public sealed class ProjectProgress { public long ProjectId { get; set; } public string ProjectName { get; set; } = ""; public int Percent { get; set; } public int OverdueCount { get; set; } public int? PlannedPercent { get; set; } public bool HasBaseline { get; set; } public GanttFlag Flag { get; set; } = GanttFlag.NotSet; }
public sealed class MaterialShortageRow { public string Name { get; set; } = ""; public int Count { get; set; } public long TaskId { get; set; } }

/// <summary>V2-14-5 (T6): 4 KPI trên cùng S7. KPI 1/2/4 theo bộ lọc Dự án;
/// KPI 3 (tồn kho toàn xưởng) bỏ qua lọc. Chỉ Quản lý thấy hàng KPI (view tự ẩn).</summary>
public sealed class KpiData
{
    public long RevenueTotal { get; set; }       // Σ TotalValue (DaKy/HoanTatThanhToan)
    public int ActiveContracts { get; set; }     // số hợp đồng DaKy
    public int ZaloGroupCount { get; set; }
    public int OutOfStock { get; set; }          // Hết hàng
    public int Critical { get; set; }            // Nguy cấp
    public int Low { get; set; }                 // Tồn thấp
    public int BelowLevelCount => OutOfStock + Critical + Low;
    public int? AvgProgress { get; set; }        // null = không có dự án nào có việc
    public int OverdueCount { get; set; }
}

/// <summary>V2-14-5 (T6): 1 dòng trong khối "Nhật ký nhắc gần đây" của S7.</summary>
public sealed class ReminderLogRow
{
    public long GroupId { get; set; }
    public string GroupName { get; set; } = "";
    public long MessageId { get; set; }
    public ReminderLogKind Kind { get; set; }
    public string Summary { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public ZaloMessageState MessageState { get; set; } = ZaloMessageState.Draft;
}

public sealed class DashboardData
{
    public DateTime ComputedAtUtc { get; set; }
    public bool IsEmpty { get; set; }
    /// <summary>F7 (việc 104): có dự án nào không — tách trạng thái trống S7 (chưa có
    /// dự án → "Tạo dự án đầu tiên"; đã có dự án nhưng chưa có việc → "+ Tạo việc đầu tiên").
    /// IsEmpty chỉ tính theo Tasks == 0 nên không phân biệt được 2 trạng thái.</summary>
    public bool HasProjects { get; set; }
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

    /// <summary>V2-14-5 (T6): 4 KPI. KPI 1 qua Contracts JOIN Quotes (dự án = Quote.ProjectId);
    /// KPI 2 đếm ZaloGroups; KPI 3 quét toàn bộ Materials với đúng quy tắc S8
    /// (InventoryService.StatusOf); KPI 4 trung bình % tiến độ theo dự án.
    /// % tiến độ của 1 dự án = đúng công thức BĐ5 (việc xong/tổng việc không tính Hủy) —
    /// KHÔNG phải trung bình % checklist: BĐ5 và GetProjectStats đều dùng công thức này,
    /// KPI 4 phải khớp đúng số BĐ5 đang hiện ngay dưới nó (spec ghi "% checklist như BĐ5"
    /// là cách nói của đội Thiết kế về "số tiến độ của BĐ5"; quyết này cần Giám đốc xác nhận).</summary>
    public KpiData GetKpis(long? projectId)
    {
        var k = new KpiData();

        // KPI 1: doanh thu hợp đồng đã ký (DaKy/HoanTatThanhToan).
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT c.TotalValue, c.Status FROM Contracts c
                LEFT JOIN Quotes q ON q.Id = c.QuoteId
                WHERE c.Status IN (1, 2) AND ($p IS NULL OR q.ProjectId = $p);
                """;
            cmd.Parameters.AddWithValue("$p", projectId is null ? DBNull.Value : projectId.Value);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                k.RevenueTotal += r.GetInt64(0);
                if ((ContractStatus)r.GetInt32(1) == ContractStatus.DaKy) k.ActiveContracts++;
            }
        }

        // KPI 2: nhóm Zalo đã tạo.
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM ZaloGroups WHERE ($p IS NULL OR ProjectId = $p);";
            cmd.Parameters.AddWithValue("$p", projectId is null ? DBNull.Value : projectId.Value);
            k.ZaloGroupCount = (int)(long)cmd.ExecuteScalar()!;
        }

        // KPI 3: vật tư dưới định mức — toàn xưởng, bỏ qua lọc dự án.
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT m.OpeningStock + COALESCE(
                    (SELECT SUM(CASE WHEN s.Type = 0 THEN s.Quantity ELSE -s.Quantity END)
                     FROM StockSlips s WHERE s.MaterialId = m.Id), 0),
                    m.WarnLevel, m.CriticalLevel
                FROM Materials m;
                """;
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var stock = Convert.ToDouble(r.GetValue(0));
                switch (InventoryService.StatusOf(stock, r.GetDouble(1), r.GetDouble(2)))
                {
                    case StockStatus.HetHang: k.OutOfStock++; break;
                    case StockStatus.NguyCap: k.Critical++; break;
                    case StockStatus.TonThap: k.Low++; break;
                }
            }
        }

        // KPI 4: trung bình % tiến độ theo dự án + số việc quá hạn (cùng quy tắc BĐ5/BĐ2:
        // quá hạn = việc còn mở có hạn < ngày UTC hôm nay; chỉ dự án có việc mới tính).
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var tasks = ListAll(new TaskFilter { ProjectId = projectId, PageSize = 200 });
        var percents = new List<int>();
        foreach (var g in tasks.GroupBy(t => t.ProjectId))
        {
            var list = g.ToList();
            var denom = list.Count(t => t.Status != WorkTaskStatus.Huy);
            var done = list.Count(t => t.Status == WorkTaskStatus.HoanThanh);
            percents.Add(denom == 0 ? 0 : (int)Math.Round(100.0 * done / denom));
            k.OverdueCount += list.Count(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)
                && t.DueDate < today);
        }
        k.AvgProgress = percents.Count == 0 ? null : (int)Math.Round(percents.Average());

        return k;
    }

    /// <summary>V2-14-5 (T6): N dòng ReminderLog mới nhất toàn app (không theo bộ lọc S7),
    /// kèm tên nhóm + trạng thái tin nhắn trỏ tới. LEFT JOIN tin nhắn: tin đã xóa (không có
    /// đường xóa trong V2-14) thì mặc định Đã soạn.</summary>
    public List<ReminderLogRow> GetRecentReminderLogs(int count)
    {
        var rows = new List<ReminderLogRow>();
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT l.GroupId, g.Name, l.MessageId, l.Kind, l.Summary, l.CreatedAtUtc, m.State
            FROM ReminderLog l
            JOIN ZaloGroups g ON g.Id = l.GroupId
            LEFT JOIN ZaloMessages m ON m.Id = l.MessageId
            ORDER BY l.Id DESC LIMIT $n;
            """;
        cmd.Parameters.AddWithValue("$n", count);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            rows.Add(new ReminderLogRow
            {
                GroupId = r.GetInt64(0),
                GroupName = r.GetString(1),
                MessageId = r.IsDBNull(2) ? 0 : r.GetInt64(2),
                Kind = (ReminderLogKind)r.GetInt32(3),
                Summary = r.GetString(4),
                CreatedAtUtc = DateTime.Parse(r.GetString(5)),
                MessageState = r.IsDBNull(6) ? ZaloMessageState.Draft : (ZaloMessageState)r.GetInt32(6),
            });
        }
        return rows;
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
            HasProjects = CountTable("Projects") > 0,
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
        // V2-15 T9 (§D2): thêm % kế hoạch cấp dự án (1 hàm dùng chung
        // GanttService.PlannedPercentForRange — min PlannedStart / max PlannedEnd
        // từ ProjectBaselines) + cờ Trễ > 10pp (GanttService.FlagOf). Chưa chốt
        // baseline → PlannedPercent null, Flag NotSet.
        var plannedByProject = new Dictionary<long, (DateOnly? Start, DateOnly End)>();
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT ProjectId, MIN(PlannedStart), MAX(PlannedEnd) FROM ProjectBaselines GROUP BY ProjectId;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
                plannedByProject[r.GetInt64(0)] = (r.IsDBNull(1) ? null : DateOnly.Parse(r.GetString(1)), DateOnly.Parse(r.GetString(2)));
        }
        data.ByProject = tasks
            .GroupBy(t => t.ProjectId)
            .Select(g =>
            {
                var list = g.ToList();
                var denom = list.Count(t => t.Status != WorkTaskStatus.Huy);
                var done = list.Count(t => t.Status == WorkTaskStatus.HoanThanh);
                var percent = denom == 0 ? 0 : (int)Math.Round(100.0 * done / denom);
                var hasBaseline = plannedByProject.TryGetValue(g.Key, out var range);
                var planned = hasBaseline ? GanttService.PlannedPercent(range.Start, range.End, today) : (int?)null;
                return new ProjectProgress
                {
                    ProjectId = g.Key,
                    ProjectName = ProjectName(g.Key),
                    Percent = percent,
                    OverdueCount = list.Count(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)
                        && t.DueDate < today),
                    PlannedPercent = planned,
                    HasBaseline = hasBaseline,
                    Flag = planned is null ? GanttFlag.NotSet : GanttService.FlagOf(percent, planned.Value),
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
