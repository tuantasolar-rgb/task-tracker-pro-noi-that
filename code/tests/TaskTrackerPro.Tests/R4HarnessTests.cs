using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R4 — seam: TestDbHelper dùng chung (DB tạm + seed mẫu V2.1 + dọn sau test).
// Test viết TRƯỚC helper (đỏ): SeedSampleV21 chưa tồn tại.
public sealed class R4HarnessTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R4HarnessTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        AppState.ResetForTests();
        AppState.Initialize(_db);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    [Fact]
    public void SeedSampleV21_ReturnsBatch_WithExpectedCode()
    {
        var batch = TestDbHelper.SeedSampleV21(_db);
        Assert.NotNull(batch);
        Assert.StartsWith("MAU-V21-", batch!.Code);
        Assert.Equal(batch.Id, new SampleDataV21(_db).GetActiveBatch()!.Id);
    }

    [Fact]
    public void NewTempPath_ReturnsDistinctPaths()
    {
        Assert.NotEqual(TestDbHelper.NewTempPath(), TestDbHelper.NewTempPath());
    }

    [Fact]
    public void DeleteDbFiles_RemovesDbAndSidecars()
    {
        var path = TestDbHelper.NewTempPath();
        File.WriteAllText(path, "x");
        File.WriteAllText(path + "-wal", "x");
        File.WriteAllText(path + "-shm", "x");
        TestDbHelper.DeleteDbFiles(path);
        Assert.False(File.Exists(path));
        Assert.False(File.Exists(path + "-wal"));
        Assert.False(File.Exists(path + "-shm"));
    }
}
