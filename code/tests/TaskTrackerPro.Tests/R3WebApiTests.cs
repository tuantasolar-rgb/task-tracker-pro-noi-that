using System.Text.Json;
using Microsoft.Data.Sqlite;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R3 — seam: WebApiRouter.Route (Web thợ, kế hoạch 110 §2.19) — test trực tiếp router,
// không cần socket (HttpListener chỉ là adapter mỏng, chạy thật trên Windows/CI).
// Thợ chỉ xem + cập nhật việc; báo giá/BOM/hợp đồng chỉ xem (quản lý/Sale), không sửa.
// Test viết TRƯỚC code (đỏ).
public sealed class R3WebApiTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly WebApiRouter _router;
    private readonly User _admin;
    private readonly User _tho;

    public R3WebApiTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        var tasks = AppState.InitializeForTests(_db);
        _admin = tasks.CurrentUser;
        _tho = new UserService(_db).Add(TestDbHelper.SeededManager(_db), "Anh Thợ", (long)Role.Tho);
        new SampleDataV21(_db).Seed(_admin);
        _router = new WebApiRouter(_db, tasks);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private static JsonElement Body(WebResponse r)
    {
        Assert.True(r.Status is >= 200 and < 300, $"HTTP {r.Status}: {r.Json}");
        return JsonDocument.Parse(r.Json).RootElement;
    }

    private long FirstTaskId()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id FROM Tasks ORDER BY Id LIMIT 1;";
        return (long)cmd.ExecuteScalar()!;
    }

    private void ReassignFirstTaskToTho()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Tasks SET AssigneeId = $u WHERE Id = $t;";
        cmd.Parameters.AddWithValue("$u", _tho.Id);
        cmd.Parameters.AddWithValue("$t", FirstTaskId());
        cmd.ExecuteNonQuery();
    }

    [Fact]
    public void Today_Returns_Overdue_Today_Upcoming_Groups()
    {
        var el = Body(_router.Route("GET", "/api/today", TestDbHelper.Q(), null));
        Assert.Equal(1, el.GetProperty("overdue").GetArrayLength());
        Assert.Equal(1, el.GetProperty("today").GetArrayLength());
        Assert.Equal(1, el.GetProperty("upcoming").GetArrayLength());
    }

    [Fact]
    public void Tasks_List_Returns_Sample_Tasks()
    {
        var el = Body(_router.Route("GET", "/api/tasks", TestDbHelper.Q(), null));
        Assert.Equal(3, el.GetProperty("total").GetInt32());
    }

    [Fact]
    public void TaskDetail_Includes_Checklist()
    {
        var el = Body(_router.Route("GET", "/api/tasks/" + FirstTaskId(), TestDbHelper.Q(), null));
        Assert.Equal(3, el.GetProperty("checklist").GetArrayLength());
        Assert.Equal("[MẪU V2.1] Căn hộ — Nguyễn Văn Mẫu", el.GetProperty("project").GetString());
    }

    [Fact]
    public void StartTask_Manager_Moi_To_DangLam()
    {
        var id = FirstTaskId();
        var el = Body(_router.Route("POST", $"/api/tasks/{id}/start", TestDbHelper.Q(), null));
        Assert.True(el.GetProperty("ok").GetBoolean());
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Status FROM Tasks WHERE Id = $t;";
        cmd.Parameters.AddWithValue("$t", id);
        Assert.Equal((int)WorkTaskStatus.DangLam, Convert.ToInt32(cmd.ExecuteScalar()!));
    }

    [Fact]
    public void StartTask_UnrelatedTho_Forbidden_403()
    {
        var r = _router.Route("POST", $"/api/tasks/{FirstTaskId()}/start",
            TestDbHelper.Q(("userId", _tho.Id.ToString())), null);
        Assert.Equal(403, r.Status);
        Assert.Contains("Không có quyền", r.Json);
    }

    [Fact]
    public void StartTask_AssigneeTho_Allowed()
    {
        ReassignFirstTaskToTho();
        var el = Body(_router.Route("POST", $"/api/tasks/{FirstTaskId()}/start",
            TestDbHelper.Q(("userId", _tho.Id.ToString())), null));
        Assert.True(el.GetProperty("ok").GetBoolean());
    }

    [Fact]
    public void Submit_Then_Reopen_RoundTrip()
    {
        var id = FirstTaskId();
        Body(_router.Route("POST", $"/api/tasks/{id}/start", TestDbHelper.Q(), null));
        Body(_router.Route("POST", $"/api/tasks/{id}/submit", TestDbHelper.Q(), null));
        var el = Body(_router.Route("GET", $"/api/tasks/{id}", TestDbHelper.Q(), null));
        Assert.Equal((int)WorkTaskStatus.ChoNghiemThu, el.GetProperty("statusId").GetInt32());
        Body(_router.Route("POST", $"/api/tasks/{id}/reopen", TestDbHelper.Q(), null));
        el = Body(_router.Route("GET", $"/api/tasks/{id}", TestDbHelper.Q(), null));
        Assert.Equal((int)WorkTaskStatus.DangLam, el.GetProperty("statusId").GetInt32());
    }

    [Fact]
    public void Checklist_Toggle_Updates_Done()
    {
        var id = FirstTaskId();
        long itemId;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT Id FROM ChecklistItems WHERE TaskId = $t ORDER BY [Order] LIMIT 1;";
            cmd.Parameters.AddWithValue("$t", id);
            itemId = (long)cmd.ExecuteScalar()!;
        }
        var el = Body(_router.Route("POST", $"/api/tasks/{id}/checklist", TestDbHelper.Q(),
            $"{{\"itemId\":{itemId},\"done\":true}}"));
        Assert.True(el.GetProperty("ok").GetBoolean());
        using var check = _db.Conn.CreateCommand();
        check.CommandText = "SELECT IsDone FROM ChecklistItems WHERE Id = $i;";
        check.Parameters.AddWithValue("$i", itemId);
        Assert.Equal(1, Convert.ToInt32(check.ExecuteScalar()!));
    }

    [Fact]
    public void Quotes_AsTho_Forbidden_403_AsManager_200()
    {
        var r = _router.Route("GET", "/api/quotes", TestDbHelper.Q(("userId", _tho.Id.ToString())), null);
        Assert.Equal(403, r.Status);
        var el = Body(_router.Route("GET", "/api/quotes", TestDbHelper.Q(), null));
        Assert.Equal(1, el.GetProperty("total").GetInt32());
    }

    [Fact]
    public void Quotes_Post_Forbidden_EvenManager()
    {
        var r = _router.Route("POST", "/api/quotes", TestDbHelper.Q(), "{}");
        Assert.Equal(403, r.Status);
        Assert.Contains("chỉ xem", r.Json);
    }

    [Fact]
    public void Contracts_And_Bom_AsTho_Forbidden()
    {
        Assert.Equal(403, _router.Route("GET", "/api/contracts", TestDbHelper.Q(("userId", _tho.Id.ToString())), null).Status);
        Assert.Equal(403, _router.Route("GET", "/api/bom", TestDbHelper.Q(("userId", _tho.Id.ToString())), null).Status);
    }

    [Fact]
    public void Inventory_HidesAvgCost_ForTho_Shows_ForThuKho()
    {
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) VALUES ('GO-001', 'Gỗ sồi', 'm3', 0, 10, 2, 0, 5000000, $t);";
            cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("O"));
            cmd.ExecuteNonQuery();
        }
        var thoEl = Body(_router.Route("GET", "/api/inventory", TestDbHelper.Q(("userId", _tho.Id.ToString())), null));
        Assert.False(thoEl.GetProperty("items")[0].TryGetProperty("avgCost", out _));
        var kho = new UserService(_db).Add(TestDbHelper.SeededManager(_db), "Thủ kho", (long)Role.ThuKho);
        var khoEl = Body(_router.Route("GET", "/api/inventory", TestDbHelper.Q(("userId", kho.Id.ToString())), null));
        Assert.Equal(5000000, khoEl.GetProperty("items")[0].GetProperty("avgCost").GetDouble());
    }

    [Fact]
    public void Dashboard_Counts_And_7DayChart()
    {
        var el = Body(_router.Route("GET", "/api/dashboard", TestDbHelper.Q(), null));
        Assert.Equal(3, el.GetProperty("open").GetInt32());
        Assert.Equal(1, el.GetProperty("overdue").GetInt32());
        Assert.Equal(0, el.GetProperty("done").GetInt32());
        Assert.Equal(7, el.GetProperty("chart").GetArrayLength());
    }

    // W6 (việc 130, bổ sung (b)): biểu đồ 7 ngày cắt ngày hoàn thành theo giờ VN.
    // Việc xong 17:00 UTC hôm qua = 00:00 VN hôm nay → cột hôm nay; việc xong
    // 16:59 UTC hôm qua = 23:59 VN hôm qua → cột hôm qua. Code cũ
    // substr(CompletedAtUtc, 1, 10) xếp cả 2 vào cột hôm qua (UTC).
    private void InsertCompletedTaskForChart(long projectId, string code, DateTime completedAtUtc)
    {
        using var taskCmd = _db.Conn.CreateCommand();
        taskCmd.CommandText = """
            INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc,
                LaborCost, SampleBatchId)
            VALUES ($c, $t, '', $p, 'Bếp', 0, $ag, $ae, NULL, 1, 3, NULL, $dd, $now, $now, $done, 0, NULL);
            """;
        taskCmd.Parameters.AddWithValue("$c", code);
        taskCmd.Parameters.AddWithValue("$t", "Việc " + code);
        taskCmd.Parameters.AddWithValue("$p", projectId);
        taskCmd.Parameters.AddWithValue("$ag", _admin.Id);
        taskCmd.Parameters.AddWithValue("$ae", _admin.Id);
        taskCmd.Parameters.AddWithValue("$dd", DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd"));
        taskCmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        taskCmd.Parameters.AddWithValue("$done", completedAtUtc.ToString("o"));
        taskCmd.ExecuteNonQuery();
    }

    [Fact]
    public void Dashboard_Chart_VnBoundary_1700UtcYesterday_IsToday()
    {
        var todayUtc = DateOnly.FromDateTime(DateTime.UtcNow);
        var yesterday1700Utc = DateTime.UtcNow.Date.AddDays(-1).AddHours(17);
        var yesterday1659Utc = yesterday1700Utc.AddMinutes(-1);
        long projectId;
        using (var projectCmd = _db.Conn.CreateCommand())
        {
            projectCmd.CommandText = "INSERT INTO Projects (Code, Name, Customer) VALUES ('DA-W6E', 'CT W6E', 'KH'); SELECT last_insert_rowid();";
            projectId = (long)projectCmd.ExecuteScalar()!;
        }

        InsertCompletedTaskForChart(projectId, "TT-W6E1", yesterday1700Utc);
        InsertCompletedTaskForChart(projectId, "TT-W6E2", yesterday1659Utc);

        var el = Body(_router.Route("GET", "/api/dashboard", TestDbHelper.Q(), null));
        var chart = el.GetProperty("chart");
        var todayDone = chart.EnumerateArray()
            .Single(e => e.GetProperty("date").GetString() == todayUtc.ToString("yyyy-MM-dd"))
            .GetProperty("done").GetInt32();
        var yesterdayDone = chart.EnumerateArray()
            .Single(e => e.GetProperty("date").GetString() == todayUtc.AddDays(-1).ToString("yyyy-MM-dd"))
            .GetProperty("done").GetInt32();
        Assert.Equal(1, todayDone);
        Assert.Equal(1, yesterdayDone);
    }

    [Fact]
    public void Users_List_Returns_Admin_And_Tho()
    {
        var el = Body(_router.Route("GET", "/api/users", TestDbHelper.Q(), null));
        Assert.Equal(2, el.GetProperty("total").GetInt32());
        Assert.Contains("Anh Thợ", el.GetProperty("items").EnumerateArray()
            .Select(u => u.GetProperty("name").GetString()).ToList());
    }

    [Fact]
    public void UnknownRoute_404_InvalidUserId_400()
    {
        Assert.Equal(404, _router.Route("GET", "/api/khong-co", TestDbHelper.Q(), null).Status);
        Assert.Equal(400, _router.Route("GET", "/api/today", TestDbHelper.Q(("userId", "abc")), null).Status);
    }
}
