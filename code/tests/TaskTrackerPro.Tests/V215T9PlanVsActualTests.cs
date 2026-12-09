// V2-15 T9 (việc 98, §D2): % kế hoạch cấp dự án (1 hàm dùng chung cho BĐ5 + S4)
// + cờ Trễ > 10pp. % kế hoạch = (hôm nay − min PlannedStart) / (max PlannedEnd
// − min PlannedStart), kẹp 0–100%; không baseline → không có % (null).
// Test viết ĐỎ trước, code cho xanh sau.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class V215T9PlanVsActualTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly GanttService _gantt;
    private readonly DashboardService _dash;
    private readonly User _admin;
    private readonly Project _project;

    public V215T9PlanVsActualTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v215-t9-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        _admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        _svc = new TaskService(_db, _admin);
        _gantt = new GanttService(_db, _svc);
        _dash = new DashboardService(_db, _svc);
        _project = _svc.AddProject("Nhà mẫu T9", "Khách A", "Hà Nội", null, null, "Quản lý");
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private WorkTask AddTask(Project p, string title, DateOnly start, DateOnly due)
    {
        return _svc.AddTask(title, p.Id, "Phòng khách", _admin.Id, due, start,
            Priority.Thuong, Stage.LapDatGo, "", null, null);
    }

    [Fact]
    public void NoBaseline_ReturnsNull()
    {
        Assert.Null(_gantt.ProjectPlannedPercent(_project.Id));
        Assert.Null(GanttService.PlannedPercentForRange(Array.Empty<(DateOnly? Start, DateOnly End)>(), Today));
        Assert.Null(_gantt.ProjectPlannedRange(_project.Id));
    }

    [Fact]
    public void BeforeStart_ReturnsZero()
    {
        AddTask(_project, "Việc tương lai", Today.AddDays(10), Today.AddDays(20));
        _gantt.SetBaseline(_project.Id);
        Assert.Equal(0, _gantt.ProjectPlannedPercent(_project.Id));
    }

    [Fact]
    public void MidPeriod_ReturnsFifty()
    {
        AddTask(_project, "Việc giữa kỳ", Today.AddDays(-10), Today.AddDays(10));
        _gantt.SetBaseline(_project.Id);
        Assert.Equal(50, _gantt.ProjectPlannedPercent(_project.Id));
    }

    [Fact]
    public void AfterEnd_ReturnsHundred()
    {
        AddTask(_project, "Việc đã qua", Today.AddDays(-20), Today.AddDays(-10));
        _gantt.SetBaseline(_project.Id);
        Assert.Equal(100, _gantt.ProjectPlannedPercent(_project.Id));
    }

    [Fact]
    public void Range_UsesMinStartAndMaxEnd()
    {
        AddTask(_project, "Việc hẹp", Today.AddDays(-10), Today.AddDays(10));
        AddTask(_project, "Việc rộng", Today.AddDays(-20), Today.AddDays(20));
        _gantt.SetBaseline(_project.Id);
        // Khoảng kế hoạch dự án = min start (−20) .. max end (+20) → đã qua 20/40 = 50%.
        Assert.Equal(50, _gantt.ProjectPlannedPercent(_project.Id));
        var range = _gantt.ProjectPlannedRange(_project.Id);
        Assert.NotNull(range);
        Assert.Equal(Today.AddDays(-20), range!.Value.Start);
        Assert.Equal(Today.AddDays(20), range.Value.End);
    }

    [Fact]
    public void StaticRange_MatchesInstanceMethod()
    {
        var baselines = new (DateOnly? Start, DateOnly End)[]
        {
            (Today.AddDays(-10), Today.AddDays(10)),
            (Today.AddDays(-20), Today.AddDays(20)),
        };
        Assert.Equal(50, GanttService.PlannedPercentForRange(baselines, Today));
        Assert.Equal(0, GanttService.PlannedPercentForRange(baselines, Today.AddDays(-30)));
        Assert.Equal(100, GanttService.PlannedPercentForRange(baselines, Today.AddDays(30)));
    }

    [Fact]
    public void LateFlag_Boundary_TenPoints_IsNotLate()
    {
        // Chênh đúng 10pp → không Trễ (cùng ngưỡng cờ Trễ Gantt V2).
        Assert.Equal(GanttFlag.OnTrack, GanttService.FlagOf(50, 60));
        Assert.Equal(GanttFlag.OnTrack, GanttService.FlagOf(60, 50));
    }

    [Fact]
    public void LateFlag_ElevenPoints_IsLate()
    {
        Assert.Equal(GanttFlag.Late, GanttService.FlagOf(49, 60));
        Assert.Equal(GanttFlag.Ahead, GanttService.FlagOf(61, 50));
    }

    [Fact]
    public void Dashboard_Bd5_HasPlannedPercentAndFlag()
    {
        // Kế hoạch đã qua hết (100%), thực tế 0% → Trễ.
        AddTask(_project, "Việc trễ", Today.AddDays(-20), Today.AddDays(-10));
        _gantt.SetBaseline(_project.Id);
        var data = _dash.GetDashboard(DashboardFilter.Default);
        var row = Assert.Single(data.ByProject);
        Assert.True(row.HasBaseline);
        Assert.Equal(100, row.PlannedPercent);
        Assert.Equal(0, row.Percent);
        Assert.Equal(GanttFlag.Late, row.Flag);
    }

    [Fact]
    public void Dashboard_Bd5_NoBaseline_HasNoPlannedPercent()
    {
        AddTask(_project, "Việc chưa chốt", Today, Today.AddDays(10));
        var data = _dash.GetDashboard(DashboardFilter.Default);
        var row = Assert.Single(data.ByProject);
        Assert.False(row.HasBaseline);
        Assert.Null(row.PlannedPercent);
        Assert.Equal(GanttFlag.NotSet, row.Flag);
    }

    [Fact]
    public void Dashboard_Bd5_OnTrack_WhenWithinTenPoints()
    {
        // Kế hoạch chưa bắt đầu (0%), thực tế 0% → Đúng tiến độ.
        AddTask(_project, "Việc mới", Today.AddDays(10), Today.AddDays(20));
        _gantt.SetBaseline(_project.Id);
        var data = _dash.GetDashboard(DashboardFilter.Default);
        var row = Assert.Single(data.ByProject);
        Assert.True(row.HasBaseline);
        Assert.Equal(0, row.PlannedPercent);
        Assert.Equal(GanttFlag.OnTrack, row.Flag);
    }

    [Fact]
    public void ProjectStats_Percent_ExcludesCancelledTasks()
    {
        // Sửa sau code-review (vòng việc 98, §C S4): % thực tế S4 theo công thức BĐ5 —
        // việc xong / tổng việc KHÔNG tính Hủy (trước đây tính cả Hủy: 1 xong / 3
        // việc = 33%, trong khi BĐ5 ra 50% — dự án có thể Trễ ở S4 mà không Trễ ở BĐ5).
        var done = AddTask(_project, "Việc xong", Today.AddDays(-5), Today.AddDays(-1));
        _svc.ForceStatus(done.Id, WorkTaskStatus.HoanThanh);
        AddTask(_project, "Việc mở", Today, Today.AddDays(5));
        var cancelled = AddTask(_project, "Việc hủy", Today, Today.AddDays(5));
        _svc.ForceStatus(cancelled.Id, WorkTaskStatus.Huy);
        var stats = _svc.GetProjectStats(_project.Id);
        Assert.Equal(3, stats.Total);
        Assert.Equal(1, stats.Done);
        Assert.Equal(50, stats.Percent);
        // S4 khớp đúng số BĐ5 của cùng dự án.
        var row = Assert.Single(_dash.GetDashboard(DashboardFilter.Default).ByProject);
        Assert.Equal(50, row.Percent);
    }

    // ---------- F7 (việc 104): cờ HasProjects tách 2 trạng thái trống S7 ----------

    [Fact]
    public void GetDashboard_HasProjects_TrueWhenProjectExists_FalseOnEmptyDb()
    {
        // DB của ctor đã có 1 dự án (_project) → HasProjects = true.
        Assert.True(_dash.GetDashboard(DashboardFilter.Default).HasProjects);
        // DB mới toanh (không dự án, không việc) → HasProjects = false, IsEmpty = true.
        var tmp2 = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v215-t9-empty-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tmp2);
        try
        {
            using var db2 = new AppDb(Path.Combine(tmp2, "test.db"));
            var admin2 = new TaskService(db2, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
            var dash2 = new DashboardService(db2, new TaskService(db2, admin2));
            var data2 = dash2.GetDashboard(DashboardFilter.Default);
            Assert.False(data2.HasProjects);
            Assert.True(data2.IsEmpty);
        }
        finally { try { Directory.Delete(tmp2, true); } catch { /* bỏ qua khi dọn */ } }
    }
}
