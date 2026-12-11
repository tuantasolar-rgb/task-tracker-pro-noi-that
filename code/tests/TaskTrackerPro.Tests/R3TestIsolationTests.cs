using System.Collections.Concurrent;
using System.Reflection;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R3 — hồi quy race CI run 48299193423 attempt #2 (xem ghi chú đầy đủ ở
// AppState.InitializeForTests + AssemblyInfo.cs):
// StartTask_UnrelatedTho_Forbidden_403 NRE tại WebApiRouter.Viewer (WebApi.cs:73)
// trong khi attempt #1 cùng suite PASS hết (Failed: 1, Passed: 130).
// Gốc: AppState static dùng chung + dotnet test chạy các class song song +
// ctor test đọc lại static 2 lần → Tasks null đúng lúc capture _router.
// Sửa 2 lớp: (1) InitializeForTests nguyên tử + capture 1 lần;
// (2) tắt song song ở mức assembly. WebApiRouter còn fail-fast ở ctor
// (null tasks/db → ArgumentNullException) để NRE không bao giờ lọt tới Viewer.
public sealed class R3TestIsolationTests
{
    private static string FirstFrame(Exception ex) =>
        ex.StackTrace?.Split('\n')
            .Select(s => s.Trim())
            .FirstOrDefault(s => s.StartsWith("at ", StringComparison.Ordinal)) ?? "";

    [Fact]
    public void Assembly_DisablesTestParallelization()
    {
        var attr = typeof(R3TestIsolationTests).Assembly
            .GetCustomAttribute<CollectionBehaviorAttribute>();
        Assert.NotNull(attr);
        Assert.True(attr.DisableTestParallelization);
    }

    [Fact]
    public void InitializeForTests_ReturnsTasksBoundToGivenDb()
    {
        var p1 = TestDbHelper.NewTempPath();
        var db1 = new AppDb(p1);
        var p2 = TestDbHelper.NewTempPath();
        var db2 = new AppDb(p2);
        try
        {
            var t1 = AppState.InitializeForTests(db1);
            Assert.NotNull(t1);
            Assert.Same(t1, AppState.Tasks);
            Assert.Equal("Quản lý", t1.CurrentUser.Name);
            var t2 = AppState.InitializeForTests(db2);
            Assert.NotSame(t1, t2);
            Assert.Same(t2, AppState.Tasks);
            Assert.Equal("Quản lý", t2.CurrentUser.Name);
        }
        finally
        {
            AppState.ResetForTests();
            db1.Dispose();
            db2.Dispose();
            TestDbHelper.DeleteDbFiles(p1);
            TestDbHelper.DeleteDbFiles(p2);
        }
    }

    [Fact]
    public void WebApiRouter_NullTasks_ThrowsArgumentNull()
    {
        var path = TestDbHelper.NewTempPath();
        var db = new AppDb(path);
        try
        {
            var tasks = AppState.InitializeForTests(db);
            Assert.Throws<ArgumentNullException>(() => new WebApiRouter(db, null!));
            Assert.Throws<ArgumentNullException>(() => new WebApiRouter(null!, tasks));
        }
        finally
        {
            AppState.ResetForTests();
            db.Dispose();
            TestDbHelper.DeleteDbFiles(path);
        }
    }

    [Fact]
    public void ParallelSetup_WithHelper_NeverCapturesNullRouter()
    {
        // Cùng kịch bản race như mẫu cũ, nhưng worker dùng InitializeForTests
        // (capture giá trị trả về) trong khi luồng khuấy vẫn Reset/Initialize
        // liên tục kiểu cũ. Helper nguyên tử → không còn cửa sổ null giữa
        // Initialize và capture → 0 NRE dù bị khuấy mạnh.
        // Siết đúng spec hành vi (review trục Spec): Route phải trả đúng 403 +
        // "Không có quyền" (Thợ không liên quan start việc) — mọi exception
        // khác đều tính là fail, không nuốt.
        var failures = new ConcurrentBag<string>();
        var barrier = new Barrier(12);
        var workers = new List<Thread>();

        for (var t = 0; t < 8; t++)
        {
            workers.Add(new Thread(() =>
            {
                barrier.SignalAndWait();
                for (var i = 0; i < 10; i++)
                {
                    var path = TestDbHelper.NewTempPath();
                    var db = new AppDb(path);
                    try
                    {
                        var tasks = AppState.InitializeForTests(db);
                        var admin = tasks.CurrentUser;
                        var tho = new UserService(db).Add(admin, "Thợ", (long)Role.Tho);
                        new SampleDataV21(db).Seed(admin);
                        var router = new WebApiRouter(db, tasks);
                        long taskId;
                        using (var cmd = db.Conn.CreateCommand())
                        {
                            cmd.CommandText = "SELECT Id FROM Tasks ORDER BY Id LIMIT 1;";
                            taskId = (long)cmd.ExecuteScalar()!;
                        }

                        var r = router.Route("POST", $"/api/tasks/{taskId}/start",
                            TestDbHelper.Q(("userId", tho.Id.ToString())), null);
                        if (r.Status != 403 || !r.Json.Contains("Không có quyền"))
                            failures.Add($"Route trả {r.Status}: {r.Json}");
                    }
                    catch (Exception ex)
                    {
                        failures.Add(ex.GetType().Name + ": " + FirstFrame(ex));
                    }
                    finally
                    {
                        try { AppState.ResetForTests(); } catch { }
                        try { db.Dispose(); } catch { }
                        TestDbHelper.DeleteDbFiles(path);
                    }
                }
            }));
        }

        // 4 luồng khuấy: Reset/Initialize liên tục như ctor/dispose của class khác.
        for (var t = 0; t < 4; t++)
        {
            workers.Add(new Thread(() =>
            {
                barrier.SignalAndWait();
                for (var i = 0; i < 40; i++)
                {
                    var p = TestDbHelper.NewTempPath();
                    var db = new AppDb(p);
                    try
                    {
                        AppState.ResetForTests();
                        AppState.Initialize(db);
                    }
                    finally
                    {
                        try { AppState.ResetForTests(); } catch { }
                        try { db.Dispose(); } catch { }
                        TestDbHelper.DeleteDbFiles(p);
                    }
                }
            }));
        }

        workers.ForEach(w => w.Start());
        workers.ForEach(w => w.Join());
        Assert.Empty(failures);
    }
}
