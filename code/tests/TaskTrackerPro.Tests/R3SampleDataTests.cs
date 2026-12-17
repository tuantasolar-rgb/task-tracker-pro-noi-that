using Microsoft.Data.Sqlite;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R3 — seam: SampleDataV21.Seed (dữ liệu mẫu mới V2.1, Q6: KH "Nguyễn Văn Mẫu",
// 120.000.000đ, lịch 40/40/20). Mẫu cũ không seed mặc định — chỉ tạo khi gọi Seed.
// Test viết TRƯỚC code (đỏ).
public sealed class R3SampleDataTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly TaskState _tasks;

    public R3SampleDataTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        _tasks = AppState.InitializeForTests(_db);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private long Count(string sql)
    {
        using var conn = new SqliteConnection($"Data Source={_path}");
        conn.Open();
        return TestDbHelper.ScalarLong(conn, sql);
    }

    private string? Text(string sql)
    {
        using var conn = new SqliteConnection($"Data Source={_path}");
        conn.Open();
        return TestDbHelper.ScalarString(conn, sql);
    }

    [Fact]
    public void NoSample_ByDefault_FreshDbHasNoBatch()
    {
        Assert.Null(new SampleDataV21(_db).GetActiveBatch());
        Assert.Equal(0, Count("SELECT COUNT(*) FROM SampleBatches;"));
    }

    [Fact]
    public void Seed_Creates_Customer_NguyenVanMau()
    {
        var admin = _tasks.CurrentUser;
        var batch = new SampleDataV21(_db).Seed(admin);
        Assert.NotNull(batch);
        Assert.Equal("Nguyễn Văn Mẫu", Text("SELECT Customer FROM Projects WHERE SampleBatchId = " + batch!.Id + ";"));
        Assert.Equal(1, Count("SELECT COUNT(*) FROM Projects WHERE SampleBatchId = " + batch.Id + ";"));
        Assert.Equal(3, Count("SELECT COUNT(*) FROM Tasks WHERE SampleBatchId = " + batch.Id + ";"));
    }

    [Fact]
    public void Seed_QuoteTotal_120M_Installments_40_40_20()
    {
        var admin = _tasks.CurrentUser;
        var batch = new SampleDataV21(_db).Seed(admin);
        using var conn = new SqliteConnection($"Data Source={_path}");
        conn.Open();
        var quoteId = TestDbHelper.ScalarLong(conn,
            "SELECT Id FROM Quotes WHERE ProjectId = (SELECT Id FROM Projects WHERE SampleBatchId = " + batch!.Id + ");");
        Assert.Equal(120_000_000, TestDbHelper.ScalarLong(conn,
            "SELECT CAST(SUM(Quantity * UnitPrice) AS INTEGER) FROM QuoteItems WHERE QuoteId = " + quoteId + ";"));
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Percent, Amount FROM PaymentInstallments WHERE QuoteId = $q ORDER BY [Order];";
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        var rows = new List<(double Percent, long Amount)>();
        while (r.Read()) rows.Add((r.GetDouble(0), r.GetInt64(1)));
        Assert.Equal(new[] { 40.0, 40.0, 20.0 }, rows.Select(x => x.Percent).ToArray());
        // E-S17 (L-04): lịch seed tính từ tổng cộng 132M (gồm VAT 10%), không phải
        // 120M chưa VAT như trước (48/48/24tr — HĐ mẫu thu đủ vẫn thiếu 12M).
        Assert.Equal(new[] { 52_800_000L, 52_800_000L, 26_400_000L }, rows.Select(x => x.Amount).ToArray());
    }

    [Fact]
    public void Seed_Twice_Throws()
    {
        var admin = _tasks.CurrentUser;
        new SampleDataV21(_db).Seed(admin);
        Assert.Throws<RuleException>(() => new SampleDataV21(_db).Seed(admin));
    }

    [Fact]
    public void Seed_ByTho_Throws()
    {
        var tho = new UserService(_db).Add(TestDbHelper.SeededManager(_db), "Anh Thợ", (long)Role.Tho);
        Assert.Throws<RuleException>(() => new SampleDataV21(_db).Seed(tho));
    }

    [Fact]
    public void Seed_ByCustomRoleWithSettingsManage_Succeeds()
    {
        var manager = TestDbHelper.SeededManager(_db);
        var role = new RoleService(_db).AddRole(manager, "Vai trò mẫu", new[] { PermissionKeys.SettingsManage });
        var user = new UserService(_db).Add(manager, "Người mẫu", role.Id);
        Assert.NotEqual(Role.QuanLy, user.Role);
        var batch = new SampleDataV21(_db).Seed(user);
        Assert.NotNull(batch);
    }

    [Fact]
    public void Seed_ByCustomRoleWithoutSettingsManage_Throws()
    {
        var manager = TestDbHelper.SeededManager(_db);
        var role = new RoleService(_db).AddRole(manager, "Vai trò kho", new[] { PermissionKeys.InventoryManage });
        var user = new UserService(_db).Add(manager, "Người kho", role.Id);
        Assert.Throws<RuleException>(() => new SampleDataV21(_db).Seed(user));
    }
}
