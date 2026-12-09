// R4 — SmokeTest (logic + API service) qua public API của Core.
// Chạy được trên VM Linux tại chỗ (không socket — router thuần, không HttpListener).
// Seam: exit code — 0 = mọi check PASS, 1 = có check FAIL.
// Cách thêm check mới (ticket sau): thêm 1 dòng gọi Check trong khối try dưới
// đây — Check in START trước mỗi check, đếm PASS/FAIL ở cuối.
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

long Scalar(AppDb db, string sql)
{
    using var cmd = db.Conn.CreateCommand();
    cmd.CommandText = sql;
    return Convert.ToInt64(cmd.ExecuteScalar()!);
}

var path = Path.Combine(Path.GetTempPath(), "ttpro-smoke", Guid.NewGuid().ToString("N") + ".db");
Directory.CreateDirectory(Path.GetDirectoryName(path)!);
AppDb? db = null;
try
{
    db = new AppDb(path);
    AppState.ResetForTests();
    AppState.Initialize(db);
    var batch = new SampleDataV21(db).Seed(AppState.Tasks!.CurrentUser);
    var router = new WebApiRouter(db, AppState.Tasks!);

    Check("S1 AppInfo.Version = 3.0.0", () => AppInfo.Version == "3.0.0");
    Check("S2 Seed V2.1: KH Nguyen Van Mau + 120M + 3 viec + 3 dot 40/40/20", () =>
        Scalar(db, "SELECT COUNT(*) FROM Projects WHERE SampleBatchId = " + batch.Id + ";") == 1
        && Scalar(db, "SELECT COALESCE(SUM(UnitPrice), 0) FROM QuoteItems WHERE QuoteId IN (SELECT Id FROM Quotes WHERE ProjectId IN (SELECT Id FROM Projects WHERE SampleBatchId = " + batch.Id + "));") == 120_000_000
        && Scalar(db, "SELECT COUNT(*) FROM Tasks WHERE SampleBatchId = " + batch.Id + ";") == 3
        && Scalar(db, "SELECT COUNT(*) FROM PaymentInstallments WHERE QuoteId IN (SELECT Id FROM Quotes WHERE ProjectId IN (SELECT Id FROM Projects WHERE SampleBatchId = " + batch.Id + ")) AND Percent IN (40, 40, 20);") == 3);
    Check("S3 Web router GET /api/today tra 200", () =>
        router.Route("GET", "/api/today", new Dictionary<string, string?>(), null).Status == 200);
    Check("S4 Web router POST /api/quotes tra 403 (Web chi xem)", () =>
        router.Route("POST", "/api/quotes", new Dictionary<string, string?>(), "{}").Status == 403);
    Check("S5 Web router GET /api/dashboard tra 200 + co bieu do 7 ngay", () =>
    {
        var res = router.Route("GET", "/api/dashboard", new Dictionary<string, string?>(), null);
        return res.Status == 200 && res.Json.Contains("\"chart\"", StringComparison.Ordinal);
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

Console.WriteLine($"SmokeTest: {passed} pass, {failed} fail");
return failed == 0 ? 0 : 1;
