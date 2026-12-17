using Microsoft.Data.Sqlite;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// W3 (việc 130, S12): đơn giá đề xuất = SuggestedPrice khi > 0, fallback AvgCost.
// Test viết TRƯỚC code (đỏ): cột SuggestedPrice chưa có trên đĩa nên seed SQL lỗi.
public sealed class R13SuggestedPriceTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R13SuggestedPriceTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        AppState.InitializeForTests(_db);
        TestDbHelper.SeededManager(_db);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private QuoteService Svc() => new(_db);

    private long SeedMaterial(string code, string name, double avgCost, long? suggestedPrice)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel,
                AvgCost, SuggestedPrice, CreatedAtUtc)
            VALUES ($c, $n, 'tấm', 0, 10, 0, 0, $a, $s, '2026-12-15T00:00:00Z');
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$a", avgCost);
        cmd.Parameters.AddWithValue("$s", suggestedPrice is null ? DBNull.Value : suggestedPrice.Value);
        return (long)cmd.ExecuteScalar()!;
    }

    [Fact]
    public void SuggestMaterials_SuggestedPricePositive_UsesSuggestedPrice()
    {
        SeedMaterial("GO-SUG1", "Gỗ đề xuất", 250_000, 300_000);
        var found = Svc().SuggestMaterials("đề xuất");
        Assert.Single(found);
        Assert.Equal(300_000, found[0].SuggestedUnitPrice);
    }

    [Fact]
    public void SuggestMaterials_SuggestedPriceNull_FallsBackToAvgCost()
    {
        SeedMaterial("GO-SUG2", "Gỗ chưa nhập giá bán", 250_000, null);
        var found = Svc().SuggestMaterials("chưa nhập");
        Assert.Single(found);
        Assert.Equal(250_000, found[0].SuggestedUnitPrice);
    }

    [Fact]
    public void SuggestMaterials_SuggestedPriceZero_FallsBackToAvgCost()
    {
        SeedMaterial("GO-SUG3", "Gỗ giá bán bằng không", 250_000, 0);
        var found = Svc().SuggestMaterials("bằng không");
        Assert.Single(found);
        Assert.Equal(250_000, found[0].SuggestedUnitPrice);
    }

    [Fact]
    public void SuggestMaterials_SuggestedPriceNegative_FallsBackToAvgCost()
    {
        SeedMaterial("GO-SUG4", "Gỗ giá bán âm", 250_000, -5);
        var found = Svc().SuggestMaterials("giá bán âm");
        Assert.Single(found);
        Assert.Equal(250_000, found[0].SuggestedUnitPrice);
    }
}
