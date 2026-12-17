using ClosedXML.Excel;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R11 — S7 Dashboard + S4 Tổng quan dự án (KPI + lọc Giai đoạn/Kỳ + biểu đồ +
// drill-down + dải tiền LaborCost). Test viết TRƯỚC code (đỏ): service-level qua
// AppDb thật trên DB tạm (mẫu TestDbHelper). Ngữ nghĩa lọc đã chốt (quyết việc
// 103 (10)): Kỳ báo cáo thay ô "Khoảng ngày", chỉ áp cho BĐ3 (+ KPI Việc hoàn
// thành — KPI duy nhất gắn với kỳ); Giai đoạn áp cho mọi số việc; KPI kho
// (giá trị tồn) KHÔNG chịu lọc nào.
public sealed class R11DashboardTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly TaskState _tasks;
    private readonly User _manager;
    private readonly User _tho;
    private readonly User _thukho;
    private readonly User _giamsat;

    public R11DashboardTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        _tasks = AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        var users = new UserService(_db);
        _tho = users.Add(_manager, "Anh Thợ R11", (long)Role.Tho);
        _thukho = users.Add(_manager, "Thủ kho R11", (long)Role.ThuKho);
        _giamsat = users.Add(_manager, "Giám sát R11", (long)Role.GiamSat);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    // Việc 150 (F9/R11): "hôm nay" của test = ngày VN (LocalDate.Today()) —
    // sản phẩm nay tính "hôm nay" theo ngày VN (STD-N4); seed bằng ngày UTC
    // sẽ lệch 1 ngày trong khung 00:00–07:00 VN (KPI quá hạn, BĐ4/BĐ5, S4 vỡ).
    private static DateOnly Today => LocalDate.Today();

    private DashboardService Svc() => new(_db);

    private long InsertProject(string code, string name)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer) VALUES ($c, $n, 'KH'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        return (long)cmd.ExecuteScalar()!;
    }

    private long InsertTask(string code, long projectId, Stage stage, WorkTaskStatus status,
        DateOnly due, double laborCost = 0, DateOnly? start = null,
        DateTime? completedAtUtc = null, DateTime? updatedAtUtc = null, long? assigneeId = null)
    {
        var now = (updatedAtUtc ?? DateTime.UtcNow).ToString("o");
        var done = completedAtUtc?.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc,
                LaborCost, SampleBatchId)
            VALUES ($c, $t, '', $p, 'Bếp', $st, $ag, $ae, NULL, 1, $s, $sd, $dd, $now, $now, $done, $lc, NULL);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$t", "Việc " + code);
        cmd.Parameters.AddWithValue("$p", projectId);
        cmd.Parameters.AddWithValue("$st", (int)stage);
        cmd.Parameters.AddWithValue("$ag", _manager.Id);
        cmd.Parameters.AddWithValue("$ae", assigneeId ?? _tho.Id);
        cmd.Parameters.AddWithValue("$s", (int)status);
        cmd.Parameters.AddWithValue("$sd", start is null ? DBNull.Value : start.Value.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$dd", due.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$now", now);
        cmd.Parameters.AddWithValue("$done", done is null ? DBNull.Value : done);
        cmd.Parameters.AddWithValue("$lc", laborCost);
        return (long)cmd.ExecuteScalar()!;
    }

    private long SeedMaterial(string code, double openingStock, double avgCost = 0)
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) " +
            $"VALUES ('{code}', 'Vật tư {code}', 'tấm', 0, {openingStock.ToString(System.Globalization.CultureInfo.InvariantCulture)}, 0, 0, " +
            $"{avgCost.ToString(System.Globalization.CultureInfo.InvariantCulture)}, '2026-12-15T00:00:00Z');");
        return TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM Materials WHERE Code = '{code}';");
    }

    private void InsertMaterialRequest(long taskId, string name, MaterialStatus status)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO MaterialRequests (TaskId, Name, Quantity, Unit, Status, RequestedById, RequestedAtUtc) " +
            "VALUES ($t, $n, 1, 'cái', $s, $by, $now);";
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$s", (int)status);
        cmd.Parameters.AddWithValue("$by", _manager.Id);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    private void InsertNotification(long userId, string title, DateTime createdAtUtc)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Notifications (Kind, Title, Body, RelatedId, CreatedAtUtc, IsRead, UserId) " +
            "VALUES (1, $t, '', NULL, $at, 0, $u);";
        cmd.Parameters.AddWithValue("$t", title);
        cmd.Parameters.AddWithValue("$at", createdAtUtc.ToString("o"));
        cmd.Parameters.AddWithValue("$u", userId);
        cmd.ExecuteNonQuery();
    }

    // ---------- KPI: tính từ service, không hard-code ----------

    [Fact]
    public void Kpi_OpenCounts_FromService_ChangesWhenDataChanges()
    {
        var p = InsertProject("DA-R11A", "Dự án R11A");
        InsertTask("TT-R11A1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2));
        InsertTask("TT-R11A2", p, Stage.ThietKe, WorkTaskStatus.DangLam, Today.AddDays(2));
        InsertTask("TT-R11A3", p, Stage.BaoGia, WorkTaskStatus.ChoNghiemThu, Today.AddDays(2));
        InsertTask("TT-R11A4", p, Stage.DatHang, WorkTaskStatus.HoanThanh, Today.AddDays(-1),
            completedAtUtc: DateTime.UtcNow);
        InsertTask("TT-R11A5", p, Stage.DatHang, WorkTaskStatus.Huy, Today.AddDays(2));

        var before = Svc().GetKpis(DashboardFilter.Default, _manager);
        Assert.Equal(3, before.OpenCount);
        Assert.Equal(0, before.OverdueCount);
        Assert.Equal(1, before.WaitingCount);
        Assert.Equal(1, before.CompletedCount);

        InsertTask("TT-R11A6", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(3));
        var after = Svc().GetKpis(DashboardFilter.Default, _manager);
        Assert.Equal(4, after.OpenCount);
    }

    [Fact]
    public void Kpi_OverdueCounts_OpenTasksPastDue()
    {
        var p = InsertProject("DA-R11B", "Dự án R11B");
        InsertTask("TT-R11B1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(-3));
        InsertTask("TT-R11B2", p, Stage.ThietKe, WorkTaskStatus.DangLam, Today.AddDays(-1));
        InsertTask("TT-R11B3", p, Stage.BaoGia, WorkTaskStatus.HoanThanh, Today.AddDays(-5),
            completedAtUtc: DateTime.UtcNow.AddDays(-5));
        InsertTask("TT-R11B4", p, Stage.DatHang, WorkTaskStatus.Moi, Today);

        var k = Svc().GetKpis(DashboardFilter.Default, _manager);
        Assert.Equal(2, k.OverdueCount);
    }

    [Fact]
    public void Kpi_ViewerScope_NonManagerSeesOnlyOwnTasks()
    {
        var p = InsertProject("DA-R11C", "Dự án R11C");
        InsertTask("TT-R11C1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2), assigneeId: _tho.Id);
        InsertTask("TT-R11C2", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2), assigneeId: _manager.Id);

        var forTho = Svc().GetKpis(DashboardFilter.Default, _tho);
        Assert.Equal(1, forTho.OpenCount);
        var forManager = Svc().GetKpis(DashboardFilter.Default, _manager);
        Assert.Equal(2, forManager.OpenCount);
    }

    // ---------- Lọc Giai đoạn / Kỳ báo cáo ----------

    [Fact]
    public void Filter_Stage_ChangesKpiCounts()
    {
        var p = InsertProject("DA-R11D", "Dự án R11D");
        InsertTask("TT-R11D1", p, Stage.LapDatGo, WorkTaskStatus.Moi, Today.AddDays(2));
        InsertTask("TT-R11D2", p, Stage.LapDatGo, WorkTaskStatus.DangLam, Today.AddDays(2));
        InsertTask("TT-R11D3", p, Stage.HoanThien, WorkTaskStatus.Moi, Today.AddDays(2));

        var all = Svc().GetKpis(DashboardFilter.Default, _manager);
        Assert.Equal(3, all.OpenCount);
        var stage = Svc().GetKpis(new DashboardFilter { Stage = Stage.LapDatGo }, _manager);
        Assert.Equal(2, stage.OpenCount);
    }

    [Fact]
    public void Filter_Period_ChangesCompletedKpi_OnlyCompleted()
    {
        var p = InsertProject("DA-R11E", "Dự án R11E");
        InsertTask("TT-R11E1", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, Today.AddDays(-1),
            completedAtUtc: DateTime.UtcNow);
        InsertTask("TT-R11E2", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, Today.AddDays(-40),
            completedAtUtc: DateTime.UtcNow.AddDays(-40));
        InsertTask("TT-R11E3", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2));

        var month = Svc().GetKpis(new DashboardFilter { Period = ReportPeriod.Thang }, _manager);
        Assert.Equal(1, month.CompletedCount);
        Assert.Equal(1, month.OpenCount);
        var all = Svc().GetKpis(new DashboardFilter { Period = ReportPeriod.TatCa }, _manager);
        Assert.Equal(2, all.CompletedCount);
        Assert.Equal(1, all.OpenCount);
        var today = Svc().GetKpis(new DashboardFilter { Period = ReportPeriod.Ngay }, _manager);
        Assert.Equal(1, today.CompletedCount);
    }

    [Fact]
    public void Filter_Period_ResolveRange()
    {
        var today = new DateOnly(2026, 12, 15); // Thứ Ba
        Assert.Equal((today, today), new DashboardFilter { Period = ReportPeriod.Ngay }.ResolveRange(today)!.Value);
        Assert.Equal((new DateOnly(2026, 12, 14), today), new DashboardFilter { Period = ReportPeriod.Tuan }.ResolveRange(today)!.Value);
        Assert.Equal((new DateOnly(2026, 12, 1), today), new DashboardFilter { Period = ReportPeriod.Thang }.ResolveRange(today)!.Value);
        Assert.Null(new DashboardFilter { Period = ReportPeriod.TatCa }.ResolveRange(today));
        Assert.Equal(ReportPeriod.Thang, DashboardFilter.Default.Period);
    }

    // ---------- KPI kho: không chịu lọc, Σ tồn × AvgCost ----------

    [Fact]
    public void StockValue_SumStockTimesAvgCost()
    {
        SeedMaterial("GO-R11A", 10, 100_000);
        SeedMaterial("GO-R11B", 5, 200_000);
        SeedMaterial("GO-R11C", 7, 0);

        Assert.Equal(2_000_000, new StockService(_db).TotalStockValue()!.Value);
        var k = Svc().GetKpis(DashboardFilter.Default, _manager);
        Assert.Equal(2_000_000, k.StockValue!.Value);
        Assert.True(k.CanSeeStockValue);
    }

    [Fact]
    public void StockValue_NotAffectedByStageOrPeriodFilter()
    {
        var p = InsertProject("DA-R11F", "Dự án R11F");
        InsertTask("TT-R11F1", p, Stage.LapDatGo, WorkTaskStatus.Moi, Today.AddDays(2));
        SeedMaterial("GO-R11D", 4, 250_000);

        var unfiltered = Svc().GetKpis(DashboardFilter.Default, _manager);
        var filtered = Svc().GetKpis(new DashboardFilter { Stage = Stage.LapDatGo, Period = ReportPeriod.Ngay }, _manager);
        Assert.Equal(unfiltered.StockValue, filtered.StockValue);
        Assert.Equal(1_000_000, filtered.StockValue!.Value);
    }

    [Fact]
    public void StockValue_NoAvgCost_ReturnsNull_NotZero()
    {
        SeedMaterial("GO-R11E", 10, 0);
        Assert.Null(new StockService(_db).TotalStockValue());
        var k = Svc().GetKpis(DashboardFilter.Default, _manager);
        Assert.Null(k.StockValue);
    }

    [Fact]
    public void StockValue_Visibility_ByRole()
    {
        SeedMaterial("GO-R11F", 2, 100_000);
        Assert.True(Svc().GetKpis(DashboardFilter.Default, _manager).CanSeeStockValue);
        Assert.True(Svc().GetKpis(DashboardFilter.Default, _thukho).CanSeeStockValue);
        Assert.False(Svc().GetKpis(DashboardFilter.Default, _tho).CanSeeStockValue);
        Assert.False(Svc().GetKpis(DashboardFilter.Default, _giamsat).CanSeeStockValue);
    }

    // ---------- BĐ1–BĐ6 ----------

    [Fact]
    public void Chart_Bd1_ByStatus_FourRows_ExcludesCancelled()
    {
        var p = InsertProject("DA-R11G", "Dự án R11G");
        InsertTask("TT-R11G1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2));
        InsertTask("TT-R11G2", p, Stage.KhaoSat, WorkTaskStatus.DangLam, Today.AddDays(2));
        InsertTask("TT-R11G3", p, Stage.KhaoSat, WorkTaskStatus.ChoNghiemThu, Today.AddDays(2));
        InsertTask("TT-R11G4", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, Today, completedAtUtc: DateTime.UtcNow);
        InsertTask("TT-R11G5", p, Stage.KhaoSat, WorkTaskStatus.Huy, Today.AddDays(2));

        var d = Svc().GetDashboard(DashboardFilter.Default, _manager);
        Assert.Equal(4, d.ByStatus.Count);
        Assert.Equal(1, d.ByStatus.Single(s => s.Status == WorkTaskStatus.Moi).Count);
        Assert.Equal(1, d.ByStatus.Single(s => s.Status == WorkTaskStatus.DangLam).Count);
        Assert.Equal(1, d.ByStatus.Single(s => s.Status == WorkTaskStatus.ChoNghiemThu).Count);
        Assert.Equal(1, d.ByStatus.Single(s => s.Status == WorkTaskStatus.HoanThanh).Count);
        Assert.Equal(3, d.OpenTotal);
    }

    [Fact]
    public void Chart_Bd2_OverdueByPerson()
    {
        var p = InsertProject("DA-R11H", "Dự án R11H");
        InsertTask("TT-R11H1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(-2), assigneeId: _tho.Id);
        InsertTask("TT-R11H2", p, Stage.KhaoSat, WorkTaskStatus.DangLam, Today.AddDays(-1), assigneeId: _tho.Id);
        InsertTask("TT-R11H3", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(-1), assigneeId: _manager.Id);
        InsertTask("TT-R11H4", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, Today.AddDays(-3),
            completedAtUtc: DateTime.UtcNow.AddDays(-3), assigneeId: _tho.Id);

        var d = Svc().GetDashboard(DashboardFilter.Default, _manager);
        Assert.Equal(2, d.OverdueByPerson.Single(x => x.UserId == _tho.Id).Count);
        Assert.Equal(1, d.OverdueByPerson.Single(x => x.UserId == _manager.Id).Count);
    }

    [Fact]
    public void Chart_Bd3_CompletedByWeek_RespectsPeriod()
    {
        var p = InsertProject("DA-R11I", "Dự án R11I");
        var monday = DashboardService.WeekStart(Today);
        InsertTask("TT-R11I1", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, monday,
            completedAtUtc: monday.ToDateTime(TimeOnly.MinValue));
        InsertTask("TT-R11I2", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, monday.AddDays(-14),
            completedAtUtc: monday.AddDays(-14).ToDateTime(TimeOnly.MinValue));

        var week = Svc().GetDashboard(new DashboardFilter { Period = ReportPeriod.Tuan }, _manager);
        Assert.Single(week.CompletedByWeek);
        Assert.Equal(1, week.CompletedByWeek[0].Count);
        var all = Svc().GetDashboard(new DashboardFilter { Period = ReportPeriod.TatCa }, _manager);
        Assert.Equal(2, all.CompletedByWeek.Sum(w => w.Count));
    }

    [Fact]
    public void Chart_Bd4_WaitingTop_LongestFirst_MaxFive()
    {
        var p = InsertProject("DA-R11J", "Dự án R11J");
        for (var i = 0; i < 7; i++)
            InsertTask($"TT-R11J{i}", p, Stage.KhaoSat, WorkTaskStatus.ChoNghiemThu, Today.AddDays(2),
                updatedAtUtc: DateTime.UtcNow.AddDays(-(i + 1)));

        var d = Svc().GetDashboard(DashboardFilter.Default, _manager);
        Assert.Equal(7, d.WaitingTotal);
        Assert.Equal(5, d.WaitingTop.Count);
        Assert.Equal(7, d.WaitingTop[0].DaysWaiting);
        Assert.True(d.WaitingTop[0].TooLong);
    }

    [Fact]
    public void Chart_Bd5_PlannedFromBaseline_UsesGanttService()
    {
        var p = InsertProject("DA-R11K", "Dự án R11K");
        var start = Today.AddDays(-10);
        var due = Today.AddDays(10);
        InsertTask("TT-R11K1", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, due, start: start,
            completedAtUtc: DateTime.UtcNow);
        InsertTask("TT-R11K2", p, Stage.ThietKe, WorkTaskStatus.Moi, due, start: start);
        new GanttService(_db, new TaskService(_db)).SetBaseline(_manager, p);

        var d = Svc().GetDashboard(DashboardFilter.Default, _manager);
        var row = Assert.Single(d.ByProject);
        Assert.Equal(50, row.Percent);
        Assert.Equal(new GanttService(_db, new TaskService(_db)).ProjectPlannedPercent(p), row.PlannedPercent);
        Assert.True(row.HasBaseline);
        Assert.Equal(50, row.PlannedPercent!.Value);
        Assert.Equal(GanttFlag.OnTrack, row.Flag);
    }

    [Fact]
    public void Chart_Bd5_LateFlag_WhenActualBelowPlannedByMoreThan10()
    {
        var p = InsertProject("DA-R11L", "Dự án R11L");
        var start = Today.AddDays(-18);
        var due = Today.AddDays(2);
        InsertTask("TT-R11L1", p, Stage.KhaoSat, WorkTaskStatus.Moi, due, start: start);
        InsertTask("TT-R11L2", p, Stage.ThietKe, WorkTaskStatus.Moi, due, start: start);
        new GanttService(_db, new TaskService(_db)).SetBaseline(_manager, p);

        var d = Svc().GetDashboard(DashboardFilter.Default, _manager);
        var row = Assert.Single(d.ByProject);
        Assert.Equal(0, row.Percent);
        Assert.Equal(90, row.PlannedPercent!.Value);
        Assert.Equal(GanttFlag.Late, row.Flag);
    }

    [Fact]
    public void Chart_Bd5_NoBaseline_NullPlanned_NotSet()
    {
        var p = InsertProject("DA-R11M", "Dự án R11M");
        InsertTask("TT-R11M1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2));

        var d = Svc().GetDashboard(DashboardFilter.Default, _manager);
        var row = Assert.Single(d.ByProject);
        Assert.Null(row.PlannedPercent);
        Assert.False(row.HasBaseline);
        Assert.Equal(GanttFlag.NotSet, row.Flag);
    }

    [Fact]
    public void Chart_Bd6_ShortageGroupedByName()
    {
        var p = InsertProject("DA-R11N", "Dự án R11N");
        var t1 = InsertTask("TT-R11N1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2));
        var t2 = InsertTask("TT-R11N2", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2));
        InsertMaterialRequest(t1, "Gỗ sồi", MaterialStatus.Thieu);
        InsertMaterialRequest(t2, "Gỗ sồi", MaterialStatus.Thieu);
        InsertMaterialRequest(t1, "Bản lề", MaterialStatus.Thieu);
        InsertMaterialRequest(t1, "Keo", MaterialStatus.DeXuat);

        var d = Svc().GetDashboard(DashboardFilter.Default, _manager);
        Assert.Equal(3, d.MaterialShortage);
        Assert.Equal(1, d.MaterialProposed);
        var go = d.Shortages.Single(s => s.Name == "Gỗ sồi");
        Assert.Equal(2, go.Count);
        Assert.Equal(Math.Min(t1, t2), go.TaskId);
    }

    [Fact]
    public void Dashboard_EmptyState_NoProjects()
    {
        var d = Svc().GetDashboard(DashboardFilter.Default, _manager);
        Assert.True(d.IsEmpty);
        Assert.False(d.HasProjects);
        Assert.Empty(d.ByProject);
    }

    [Fact]
    public void Dashboard_ReminderLog_RecentFirst()
    {
        InsertNotification(_manager.Id, "Nhắc cũ", DateTime.UtcNow.AddDays(-2));
        InsertNotification(_manager.Id, "Nhắc mới", DateTime.UtcNow);
        InsertNotification(_tho.Id, "Nhắc của thợ", DateTime.UtcNow);

        var rows = Svc().RecentReminders(_manager.Id, 5);
        Assert.Equal(2, rows.Count);
        Assert.Equal("Nhắc mới", rows[0].Title);
        Assert.Equal("Nhắc cũ", rows[1].Title);
    }

    // ---------- Drill-down: bộ lọc S1 đúng ----------

    [Fact]
    public void DrillDown_StatusFilter_KeepsStageScope()
    {
        var scope = new DashboardFilter { Stage = Stage.LapDatGo };
        var f = DashboardService.FilterForStatus(WorkTaskStatus.ChoNghiemThu, scope);
        Assert.Equal(WorkTaskStatus.ChoNghiemThu, f.Status);
        Assert.Equal(Stage.LapDatGo, f.Stage);
    }

    [Fact]
    public void DrillDown_OpenOverdueWaitingFilters()
    {
        var scope = DashboardFilter.Default;
        Assert.True(DashboardService.FilterForOpen(scope).Open == true);
        Assert.True(DashboardService.FilterForOverdue(scope).Overdue == true);
        Assert.True(DashboardService.FilterForWaiting(scope).WaitingApproval == true);
        Assert.Equal(WorkTaskStatus.HoanThanh, DashboardService.FilterForCompleted(scope).Status);
    }

    [Fact]
    public void DrillDown_OverduePersonFilter()
    {
        var f = DashboardService.FilterForOverduePerson(_tho.Id, DashboardFilter.Default);
        Assert.True(f.Overdue == true);
        Assert.Equal(_tho.Id, f.AssigneeId);
    }

    [Fact]
    public void DrillDown_WeekFilter_CompletedWithinWeek()
    {
        var monday = new DateOnly(2026, 12, 14);
        var f = DashboardService.FilterForWeek(monday, DashboardFilter.Default);
        Assert.Equal(WorkTaskStatus.HoanThanh, f.Status);
        Assert.Equal(monday, f.CompletedFrom);
        Assert.Equal(new DateOnly(2026, 12, 20), f.CompletedTo);
    }

    [Fact]
    public void DrillDown_ShortageFilter()
    {
        var f = DashboardService.FilterForShortage(DashboardFilter.Default);
        Assert.True(f.MaterialShortage == true);
    }

    // ---------- TaskFilter mở rộng (Stage / Open) ----------

    [Fact]
    public void TaskFilter_Stage_And_Open_WorkInListTasks()
    {
        var p = InsertProject("DA-R11O", "Dự án R11O");
        InsertTask("TT-R11O1", p, Stage.LapDatGo, WorkTaskStatus.Moi, Today.AddDays(2));
        InsertTask("TT-R11O2", p, Stage.HoanThien, WorkTaskStatus.Moi, Today.AddDays(2));
        InsertTask("TT-R11O3", p, Stage.LapDatGo, WorkTaskStatus.HoanThanh, Today, completedAtUtc: DateTime.UtcNow);

        var svc = new TaskService(_db);
        var (_, totalStage) = svc.ListTasks(new TaskFilter { Stage = Stage.LapDatGo });
        Assert.Equal(2, totalStage);
        var (_, totalOpen) = svc.ListTasks(new TaskFilter { Open = true });
        Assert.Equal(2, totalOpen);
        var (_, totalBoth) = svc.ListTasks(new TaskFilter { Stage = Stage.LapDatGo, Open = true });
        Assert.Equal(1, totalBoth);
    }

    // ---------- S4: Tổng quan dự án ----------

    [Fact]
    public void ProjectOverview_Progress_Planned_AndFlag()
    {
        var p = InsertProject("DA-R11P", "Dự án R11P");
        var start = Today.AddDays(-10);
        var due = Today.AddDays(10);
        InsertTask("TT-R11P1", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, due, start: start,
            completedAtUtc: DateTime.UtcNow);
        InsertTask("TT-R11P2", p, Stage.ThietKe, WorkTaskStatus.Moi, due, start: start);
        InsertTask("TT-R11P3", p, Stage.BaoGia, WorkTaskStatus.Huy, due, start: start);
        new GanttService(_db, new TaskService(_db)).SetBaseline(_manager, p);

        var ov = Svc().GetProjectOverview(p, _manager);
        Assert.Equal("Dự án R11P", ov.Project.Name);
        Assert.Equal(50, ov.ActualPercent);
        Assert.Equal(1, ov.DoneCount);
        Assert.Equal(2, ov.TotalCount);
        Assert.Equal(50, ov.PlannedPercent!.Value);
        Assert.True(ov.HasBaseline);
        Assert.Equal(GanttFlag.OnTrack, ov.Flag);
    }

    [Fact]
    public void ProjectOverview_NoBaseline_PlannedNull()
    {
        var p = InsertProject("DA-R11Q", "Dự án R11Q");
        InsertTask("TT-R11Q1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2));

        var ov = Svc().GetProjectOverview(p, _manager);
        Assert.Null(ov.PlannedPercent);
        Assert.False(ov.HasBaseline);
        Assert.Equal(GanttFlag.NotSet, ov.Flag);
    }

    [Fact]
    public void ProjectOverview_LaborCost_SumByProject()
    {
        var p = InsertProject("DA-R11R", "Dự án R11R");
        var other = InsertProject("DA-R11R2", "Dự án R11R2");
        InsertTask("TT-R11R1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2), laborCost: 1_500_000);
        InsertTask("TT-R11R2", p, Stage.ThietKe, WorkTaskStatus.Moi, Today.AddDays(2), laborCost: 2_500_000);
        InsertTask("TT-R11R3", other, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2), laborCost: 9_000_000);

        var ov = Svc().GetProjectOverview(p, _manager);
        Assert.Equal(4_000_000, ov.LaborCostTotal);
        Assert.True(ov.CanSeeLaborCost);
    }

    [Fact]
    public void ProjectOverview_LaborCost_Visibility_ByRole()
    {
        var p = InsertProject("DA-R11S", "Dự án R11S");
        InsertTask("TT-R11S1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2), laborCost: 100_000);

        Assert.True(Svc().GetProjectOverview(p, _manager).CanSeeLaborCost);
        Assert.True(Svc().GetProjectOverview(p, _thukho).CanSeeLaborCost);
        Assert.False(Svc().GetProjectOverview(p, _tho).CanSeeLaborCost);
        Assert.False(Svc().GetProjectOverview(p, _giamsat).CanSeeLaborCost);
    }

    [Fact]
    public void ProjectOverview_Stats_And_SubLines()
    {
        var p = InsertProject("DA-R11T", "Dự án R11T");
        var monday = DashboardService.WeekStart(Today);
        var t1 = InsertTask("TT-R11T1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(-5));
        var t2 = InsertTask("TT-R11T2", p, Stage.ThietKe, WorkTaskStatus.ChoNghiemThu, Today.AddDays(-2));
        InsertTask("TT-R11T3", p, Stage.BaoGia, WorkTaskStatus.HoanThanh, monday,
            completedAtUtc: DateTime.UtcNow);
        InsertMaterialRequest(t1, "Gỗ sồi", MaterialStatus.Thieu);
        InsertMaterialRequest(t2, "Bản lề", MaterialStatus.Thieu);

        var ov = Svc().GetProjectOverview(p, _manager);
        // T2 chờ nghiệm thu nhưng đã quá hạn 2 ngày nên cũng tính vào quá hạn.
        Assert.Equal(2, ov.Overdue);
        Assert.Equal("Việc quá hạn lâu nhất 5 ngày", ov.OverdueSub);
        Assert.Equal(1, ov.Waiting);
        Assert.Equal("Chờ lâu nhất 2 ngày", ov.WaitingSub);
        Assert.Equal(2, ov.MaterialShortage);
        Assert.Equal("2 mã dưới định mức", ov.ShortageSub);
        Assert.Equal(1, ov.DoneThisWeek);
    }

    [Fact]
    public void ProjectOverview_Tasks_BlockedFirst_MaxTen()
    {
        var p = InsertProject("DA-R11U", "Dự án R11U");
        for (var i = 0; i < 12; i++)
            InsertTask($"TT-R11U{i:D2}", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(i + 1));
        InsertTask("TT-R11U90", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(-1));
        InsertTask("TT-R11U91", p, Stage.KhaoSat, WorkTaskStatus.ChoNghiemThu, Today.AddDays(5));

        var ov = Svc().GetProjectOverview(p, _manager);
        Assert.Equal(10, ov.Tasks.Count);
        Assert.True(ov.Tasks[0].IsOverdue);
        Assert.Equal(WorkTaskStatus.ChoNghiemThu, ov.Tasks[1].Status);
    }

    [Fact]
    public void ProjectOverview_UnknownProject_Throws()
    {
        Assert.Throws<RuleException>(() => Svc().GetProjectOverview(999999, _manager));
    }

    // ---------- Xuất báo cáo (Excel ClosedXML + text in) ----------

    [Fact]
    public void Export_DashboardWorkbook_HasSheets_AndKpiValues()
    {
        var p = InsertProject("DA-R11V", "Dự án R11V");
        InsertTask("TT-R11V1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2));
        InsertTask("TT-R11V2", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, Today, completedAtUtc: DateTime.UtcNow);
        SeedMaterial("GO-R11G", 3, 100_000);

        var data = Svc().GetDashboard(DashboardFilter.Default, _manager);
        using var wb = DashboardExport.BuildDashboardWorkbook(data, DashboardFilter.Default);
        Assert.Contains("KPI", wb.Worksheets.Select(w => w.Name));
        Assert.Contains("BĐ1 Trạng thái", wb.Worksheets.Select(w => w.Name));
        Assert.Contains("BĐ5 Tiến độ dự án", wb.Worksheets.Select(w => w.Name));
        var kpi = wb.Worksheet("KPI");
        Assert.Equal(1, kpi.Cell("B2").GetDouble());
        Assert.Equal(300_000, kpi.Cell("B6").GetDouble());
    }

    [Fact]
    public void Export_ProjectWorkbook_HasSheets_AndLaborCost()
    {
        var p = InsertProject("DA-R11W", "Dự án R11W");
        InsertTask("TT-R11W1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2), laborCost: 750_000);

        var ov = Svc().GetProjectOverview(p, _manager);
        using var wb = DashboardExport.BuildProjectWorkbook(ov);
        Assert.Contains("Tổng quan", wb.Worksheets.Select(w => w.Name));
        Assert.Contains("Danh sách việc", wb.Worksheets.Select(w => w.Name));
        var sheet = wb.Worksheet("Tổng quan");
        Assert.Equal(750_000, sheet.Cell("B5").GetDouble());
    }

    [Fact]
    public void Export_DashboardText_ContainsKpiAndProjectLines()
    {
        var p = InsertProject("DA-R11X", "Dự án R11X");
        InsertTask("TT-R11X1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2));

        var data = Svc().GetDashboard(DashboardFilter.Default, _manager);
        var text = ExportTemplates.DashboardText(data, DashboardFilter.Default);
        Assert.Contains("Việc đang mở: 1", text);
        Assert.Contains("Dự án R11X", text);
    }

    [Fact]
    public void Export_ProjectText_ContainsLaborCostLine()
    {
        var p = InsertProject("DA-R11Y", "Dự án R11Y");
        InsertTask("TT-R11Y1", p, Stage.KhaoSat, WorkTaskStatus.Moi, Today.AddDays(2), laborCost: 123_000);

        var ov = Svc().GetProjectOverview(p, _manager);
        var text = ExportTemplates.ProjectText(ov);
        Assert.Contains("Chi phí nhân công: 123.000 đ", text);
    }

    // ---------- W6 (việc 130, bổ sung (b)): 3 chỗ DashboardService cắt ngày
    // hoàn thành theo giờ VN (cùng họ với S1) — mốc biên như vòng F việc 129:
    // 17:00 UTC 31/12/2026 = 00:00 VN 01/01/2027; 23:59 UTC 31/12 = 06:59 VN
    // 01/01; 16:59 UTC 31/12 = 23:59 VN 31/12. Code cũ
    // DateOnly.FromDateTime(CompletedAtUtc) xếp cả 3 mốc vào 31/12 (UTC).

    [Fact]
    public void Kpi_CompletedCount_VnBoundary()
    {
        var p = InsertProject("DA-W6B", "Dự án W6B");
        InsertTask("TT-W6B1", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, Today.AddDays(-1),
            completedAtUtc: new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc));
        InsertTask("TT-W6B2", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, Today.AddDays(-1),
            completedAtUtc: new DateTime(2026, 12, 31, 16, 59, 0, DateTimeKind.Utc));

        var jan1 = Svc().GetKpis(
            new DashboardFilter { Period = ReportPeriod.Ngay }, _manager, new DateOnly(2027, 1, 1));
        Assert.Equal(1, jan1.CompletedCount);
        var dec31 = Svc().GetKpis(
            new DashboardFilter { Period = ReportPeriod.Ngay }, _manager, new DateOnly(2026, 12, 31));
        Assert.Equal(1, dec31.CompletedCount);
    }

    [Fact]
    public void Chart_Bd3_CompletedByWeek_VnBoundary_CrossesWeek()
    {
        // 23:59 UTC Chủ nhật 27/12/2026 = 06:59 VN Thứ hai 28/12 → sang tuần mới;
        // 16:59 UTC Chủ nhật 27/12 = 23:59 VN Chủ nhật 27/12 → ở lại tuần cũ.
        var p = InsertProject("DA-W6C", "Dự án W6C");
        InsertTask("TT-W6C1", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, Today.AddDays(-1),
            completedAtUtc: new DateTime(2026, 12, 27, 23, 59, 0, DateTimeKind.Utc));
        InsertTask("TT-W6C2", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, Today.AddDays(-1),
            completedAtUtc: new DateTime(2026, 12, 27, 16, 59, 0, DateTimeKind.Utc));

        var data = Svc().GetDashboard(
            new DashboardFilter { Period = ReportPeriod.TatCa }, _manager, new DateOnly(2027, 1, 1));
        Assert.Equal(1, data.CompletedByWeek.Single(w => w.WeekStart == new DateOnly(2026, 12, 28)).Count);
        Assert.Equal(1, data.CompletedByWeek.Single(w => w.WeekStart == new DateOnly(2026, 12, 21)).Count);
    }

    [Fact]
    public void Overview_DoneThisWeek_VnBoundary()
    {
        var p = InsertProject("DA-W6D", "Dự án W6D");
        InsertTask("TT-W6D1", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, Today.AddDays(-1),
            completedAtUtc: new DateTime(2026, 12, 27, 23, 59, 0, DateTimeKind.Utc));
        InsertTask("TT-W6D2", p, Stage.KhaoSat, WorkTaskStatus.HoanThanh, Today.AddDays(-1),
            completedAtUtc: new DateTime(2026, 12, 27, 16, 59, 0, DateTimeKind.Utc));

        // Tuần bắt đầu Thứ hai 28/12/2026: chỉ việc xong 06:59 VN 28/12 mới tính.
        var ov = Svc().GetProjectOverview(p, _manager, new DateOnly(2026, 12, 28));
        Assert.Equal(1, ov.DoneThisWeek);
    }
}
