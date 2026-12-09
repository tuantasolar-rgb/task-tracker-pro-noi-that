// R4 — DashboardWebProbe (Web thợ HttpListener + wwwroot).
// Chạy được trên VM Linux tại chỗ: KHÔNG mở socket (sandbox chặn loopback) —
// kiểm wwwroot thật trong output + điều phối qua WebApiRouter thuần (như xUnit R3).
// HttpListener Start thật chỉ chứng minh được trên Windows/CI.
// Seam: exit code — 0 = mọi check PASS, 1 = có check FAIL.
// Cách thêm check mới: thêm 1 dòng gọi Check trong khối try.
using TaskTrackerPro.Core;

var passed = 0;
var failed = 0;

void Check(string name, Func<bool> body)
{
    Console.WriteLine("START: " + name);
    try
    {
        if (body())
        {
            Console.WriteLine("PASS: " + name);
            passed++;
        }
        else
        {
            Console.WriteLine("FAIL: " + name + " (tra ve false)");
            failed++;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("FAIL: " + name + " (" + ex.GetType().Name + ": " + ex.Message + ")");
        failed++;
    }
}

var path = Path.Combine(Path.GetTempPath(), "ttpro-webprobe", Guid.NewGuid().ToString("N") + ".db");
Directory.CreateDirectory(Path.GetDirectoryName(path)!);
AppDb? db = null;
try
{
    db = new AppDb(path);
    AppState.ResetForTests();
    AppState.Initialize(db);
    var router = new WebApiRouter(db, AppState.Tasks!);

    Check("P1 wwwroot/index.html co trong output + du 7 tab", () =>
    {
        var htmlPath = Path.Combine(AppContext.BaseDirectory, "wwwroot", "index.html");
        if (!File.Exists(htmlPath)) return false;
        var html = File.ReadAllText(htmlPath);
        var tabs = new[] { "\"today\"", "\"dashboard\"", "\"detail\"", "\"inventory\"", "\"quotes\"", "\"contracts\"", "\"gantt\"" };
        return tabs.All(t => html.Contains(t, StringComparison.Ordinal));
    });
    Check("P2 Web router GET /api/dashboard tra 200 + co bieu do 7 ngay", () =>
    {
        var res = router.Route("GET", "/api/dashboard", new Dictionary<string, string?>(), null);
        return res.Status == 200 && res.Json.Contains("\"chart\"", StringComparison.Ordinal);
    });
    Check("P3 Web router GET /api/users tra 200 + co Quan ly", () =>
    {
        var res = router.Route("GET", "/api/users", new Dictionary<string, string?>(), null);
        return res.Status == 200 && res.Json.Contains("Quản lý", StringComparison.Ordinal);
    });
}
finally
{
    AppState.ResetForTests();
    db?.Dispose();
    foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" })
    {
        try
        {
            var f = path + suffix;
            if (File.Exists(f)) File.Delete(f);
        }
        catch
        {
            // File tạm, OS dọn sau.
        }
    }
}

Console.WriteLine($"DashboardWebProbe: {passed} pass, {failed} fail");
return failed == 0 ? 0 : 1;
