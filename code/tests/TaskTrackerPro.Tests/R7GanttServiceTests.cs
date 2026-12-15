using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R7 — S15 Gantt (baseline + cờ Trễ 10pp): cờ đúng ngưỡng (thấp hơn đúng 10pp
// → không cờ; hơn 10pp → cờ), chốt baseline chụp đúng ngày/tỷ lệ lúc chốt
// (đổi ngày/tiến độ sau khi chốt không đổi baseline đã chụp), trạng thái trống
// (chưa có baseline / dự án chưa có việc), hàm đọc baseline dùng chung cho
// BĐ5 (S7, R11) và S4. Test viết TRƯỚC code (đỏ).
public sealed class R7GanttServiceTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly TaskState _tasks;
    private readonly User _manager;
    private readonly User _tho;

    public R7GanttServiceTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        _tasks = AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        _tho = new UserService(_db).Add(_manager, "Anh Thợ", (long)Role.Tho);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private long InsertProject(string code, string name)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer) VALUES ($c, $n, 'KH'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        return (long)cmd.ExecuteScalar()!;
    }

    private long InsertTask(string code, string title, long projectId, DateOnly? start, DateOnly due,
        Stage stage = Stage.KhaoSat)
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc,
                LaborCost, SampleBatchId)
            VALUES ($c, $t, '', $p, 'Bếp', $st, $ag, $ae, NULL, 1, 0, $sd, $dd, $now, $now, NULL, 0, NULL);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$t", title);
        cmd.Parameters.AddWithValue("$p", projectId);
        cmd.Parameters.AddWithValue("$st", (int)stage);
        cmd.Parameters.AddWithValue("$ag", _manager.Id);
        cmd.Parameters.AddWithValue("$ae", _tho.Id);
        cmd.Parameters.AddWithValue("$sd", start is null ? DBNull.Value : start.Value.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$dd", due.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$now", now);
        return (long)cmd.ExecuteScalar()!;
    }

    private void InsertChecklist(long taskId, string title, int order, bool done, int weight = 1)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO ChecklistItems (TaskId, Title, [Order], IsDone, Weight) VALUES ($t, $ti, $o, $d, $w);";
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$ti", title);
        cmd.Parameters.AddWithValue("$o", order);
        cmd.Parameters.AddWithValue("$d", done ? 1 : 0);
        cmd.Parameters.AddWithValue("$w", weight);
        cmd.ExecuteNonQuery();
    }

    private GanttService Svc() => new(_db, new TaskService(_db));

    [Fact]
    public void Flag_ThapHonDung10pp_KhongCo() =>
        Assert.Equal(GanttFlag.OnTrack, GanttService.FlagOf(40, 50));

    [Fact]
    public void Flag_ThapHonHon10pp_CoTre() =>
        Assert.Equal(GanttFlag.Late, GanttService.FlagOf(39, 50));

    [Fact]
    public void Flag_ThucTeBangKeHoach_KhongCo() =>
        Assert.Equal(GanttFlag.OnTrack, GanttService.FlagOf(50, 50));

    [Fact]
    public void Flag_ThucTeVuotHon10pp_Vuot() =>
        Assert.Equal(GanttFlag.Ahead, GanttService.FlagOf(61, 50));

    [Fact]
    public void PlannedPercent_TruocNgayBatDau_0()
    {
        var start = Today.AddDays(5);
        Assert.Equal(0, GanttService.PlannedPercent(start, start.AddDays(10), Today));
    }

    [Fact]
    public void PlannedPercent_SauNgayKetThuc_100()
    {
        var start = Today.AddDays(-20);
        Assert.Equal(100, GanttService.PlannedPercent(start, start.AddDays(10), Today));
    }

    [Fact]
    public void PlannedPercent_KhongCoNgayBatDau_ChuaToiHan_0() =>
        Assert.Equal(0, GanttService.PlannedPercent(null, Today.AddDays(5), Today));

    [Fact]
    public void PlannedPercent_KhongCoNgayBatDau_QuaHan_100() =>
        Assert.Equal(100, GanttService.PlannedPercent(null, Today.AddDays(-1), Today));

    [Fact]
    public void ChuaBaseline_HasBaselineFalse_PlannedNull_CoChuaChot()
    {
        var projectId = InsertProject("DA-R7-1", "Công trình R7 chưa chốt");
        InsertTask("V-1", "Lắp tủ bếp", projectId, Today.AddDays(-10), Today.AddDays(10));
        var svc = Svc();
        Assert.False(svc.HasBaseline(projectId));
        Assert.Null(svc.ProjectPlannedPercent(projectId, Today));
        Assert.Null(svc.ProjectPlannedRange(projectId));
        var rows = svc.GetGantt(projectId, Today);
        Assert.Single(rows);
        Assert.Equal(GanttFlag.NotSet, rows[0].Flag);
        Assert.Null(rows[0].BaselineStart);
        Assert.Equal(0, rows[0].PlannedPercent);
    }

    [Fact]
    public void DuAnChuaCoViec_GetGanttRong()
    {
        var projectId = InsertProject("DA-R7-2", "Công trình R7 trống");
        var svc = Svc();
        Assert.False(svc.HasBaseline(projectId));
        Assert.Empty(svc.GetGantt(projectId, Today));
        Assert.Null(svc.ProjectPlannedPercent(projectId, Today));
    }

    [Fact]
    public void ChotBaseline_ChupDungNgayLucChot_DoiNgaySauKhongDoiBaseline()
    {
        var projectId = InsertProject("DA-R7-3", "Công trình R7 chốt");
        var start = Today.AddDays(-10);
        var due = Today.AddDays(10);
        var taskId = InsertTask("V-1", "Lắp tủ bếp", projectId, start, due);
        InsertChecklist(taskId, "Bước 1", 1, true);
        InsertChecklist(taskId, "Bước 2", 2, false);
        var svc = Svc();
        svc.SetBaseline(_manager, projectId);
        Assert.True(svc.HasBaseline(projectId));
        // Đổi ngày + tiến độ SAU khi chốt: baseline đã chụp không đổi.
        TestDbHelper.Exec(_db.Conn,
            $"UPDATE Tasks SET StartDate = '{Today.AddDays(-2):yyyy-MM-dd}', DueDate = '{Today.AddDays(30):yyyy-MM-dd}' WHERE Id = {taskId};");
        new TaskService(_db).SetChecklistDone(_manager,
            new TaskService(_db).ListChecklist(taskId)[1].Id, true);
        var rows = svc.GetGantt(projectId, Today);
        Assert.Single(rows);
        Assert.Equal(start, rows[0].BaselineStart);
        Assert.Equal(due, rows[0].BaselineEnd);
        Assert.Equal(50, rows[0].PlannedPercent);
        Assert.Equal(100, rows[0].ActualPercent);
        Assert.Equal(GanttFlag.Ahead, rows[0].Flag);
    }

    [Fact]
    public void ChotBaseline_CoTre_KhiThucTeThapHonHon10pp()
    {
        var projectId = InsertProject("DA-R7-4", "Công trình R7 trễ");
        var taskId = InsertTask("V-1", "Lắp tủ bếp", projectId, Today.AddDays(-10), Today.AddDays(10));
        InsertChecklist(taskId, "Bước 1", 1, false);
        InsertChecklist(taskId, "Bước 2", 2, false);
        InsertChecklist(taskId, "Bước 3", 3, false);
        InsertChecklist(taskId, "Bước 4", 4, false);
        InsertChecklist(taskId, "Bước 5", 5, true);
        var svc = Svc();
        svc.SetBaseline(_manager, projectId);
        var rows = svc.GetGantt(projectId, Today);
        Assert.Single(rows);
        Assert.Equal(50, rows[0].PlannedPercent);
        Assert.Equal(20, rows[0].ActualPercent);
        Assert.Equal(GanttFlag.Late, rows[0].Flag);
    }

    [Fact]
    public void ChotBaseline_ThapHonDung10pp_KhongCoTre()
    {
        var projectId = InsertProject("DA-R7-5", "Công trình R7 đúng ngưỡng");
        var taskId = InsertTask("V-1", "Lắp tủ bếp", projectId, Today.AddDays(-10), Today.AddDays(10));
        // 10 mục checklist, tick 4/10 = 40% thực tế; kế hoạch 50% → thấp hơn đúng 10pp.
        for (var i = 1; i <= 10; i++) InsertChecklist(taskId, $"Bước {i}", i, i <= 4);
        var svc = Svc();
        svc.SetBaseline(_manager, projectId);
        var rows = svc.GetGantt(projectId, Today);
        Assert.Single(rows);
        Assert.Equal(50, rows[0].PlannedPercent);
        Assert.Equal(40, rows[0].ActualPercent);
        Assert.Equal(GanttFlag.OnTrack, rows[0].Flag);
    }

    [Fact]
    public void ProjectPlannedPercent_DungChungChoBD5VaS4()
    {
        var projectId = InsertProject("DA-R7-6", "Công trình R7 đọc chung");
        InsertTask("V-1", "Lắp tủ bếp", projectId, Today.AddDays(-10), Today.AddDays(10));
        InsertTask("V-2", "Lắp tủ áo", projectId, Today.AddDays(-20), Today.AddDays(20), Stage.LapDatGo);
        var svc = Svc();
        svc.SetBaseline(_manager, projectId);
        // Khoảng kế hoạch dự án = min start (−20) .. max end (+20) → hôm nay = 50%.
        Assert.Equal(50, svc.ProjectPlannedPercent(projectId, Today));
        var range = svc.ProjectPlannedRange(projectId);
        Assert.NotNull(range);
        Assert.Equal(Today.AddDays(-20), range!.Value.Start);
        Assert.Equal(Today.AddDays(20), range.Value.End);
    }

    [Fact]
    public void ChotBaseline_Lai_CapNhatBaselineCu()
    {
        var projectId = InsertProject("DA-R7-7", "Công trình R7 chốt lại");
        var taskId = InsertTask("V-1", "Lắp tủ bếp", projectId, Today.AddDays(-10), Today.AddDays(10));
        var svc = Svc();
        svc.SetBaseline(_manager, projectId);
        TestDbHelper.Exec(_db.Conn,
            $"UPDATE Tasks SET DueDate = '{Today.AddDays(30):yyyy-MM-dd}' WHERE Id = {taskId};");
        svc.SetBaseline(_manager, projectId);
        var rows = svc.GetGantt(projectId, Today);
        Assert.Single(rows);
        Assert.Equal(Today.AddDays(30), rows[0].BaselineEnd);
        Assert.Equal(1, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT COUNT(*) FROM ProjectBaselines WHERE ProjectId = {projectId};"));
    }

    [Fact]
    public void ChotBaseline_KhongPhaiQuanLy_Loi()
    {
        var projectId = InsertProject("DA-R7-8", "Công trình R7 quyền");
        InsertTask("V-1", "Lắp tủ bếp", projectId, Today.AddDays(-10), Today.AddDays(10));
        Assert.Throws<RuleException>(() => Svc().SetBaseline(_tho, projectId));
        Assert.False(Svc().HasBaseline(projectId));
    }

    [Fact]
    public void ChotBaseline_DuAnKhongTonTai_Loi()
    {
        Assert.Throws<RuleException>(() => Svc().SetBaseline(_manager, 999999));
    }

    [Fact]
    public void GetGantt_DuAnKhongTonTai_Loi()
    {
        Assert.Throws<RuleException>(() => Svc().GetGantt(999999, Today));
    }
}
