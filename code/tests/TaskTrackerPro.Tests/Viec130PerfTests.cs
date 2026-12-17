using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// Việc 130 W2 — hiệu năng STD-G7: ContractService.HasContractForQuote thay cho
// QuoteEditView.HasContract() quét ContractService.List() toàn bảng.
// Test viết TRƯỚC code (đỏ): service-level qua AppDb thật trên DB tạm.
// Ghi chú: GetReport/SelectMaterial chỉ tối ưu hiệu năng, không đổi hành vi UI
// (WPF không chạy được trên VM) nên khóa bằng đọc code trước/sau, xem BAN-GIAO-W2.
public sealed class Viec130PerfTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly User _manager;

    public Viec130PerfTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private long SeedQuote(string code)
    {
        var now = DateTime.UtcNow.ToString("o");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
            $"VALUES ('Nguyễn Văn Mẫu', 'Căn hộ mẫu', 0, '{now}', '{now}');");
        var dealId = TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Deals ORDER BY Id DESC LIMIT 1;");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, ValidDays,
                Status, CreatedById, CreatedAtUtc, UpdatedAtUtc)
            VALUES ($code, $d, 'Nguyễn Văn Mẫu', 'Căn hộ mẫu', $q, 30, 0, $u, $now, $now);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$code", code);
        cmd.Parameters.AddWithValue("$d", dealId);
        cmd.Parameters.AddWithValue("$q", DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$u", _manager.Id);
        cmd.Parameters.AddWithValue("$now", now);
        return (long)cmd.ExecuteScalar()!;
    }

    private void SeedContract(long quoteId, string code = "HD-000001")
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue,
                Status, CreatedById, CreatedAtUtc)
            VALUES ($code, $q, 'Nguyễn Văn Mẫu', 'Căn hộ mẫu', 132000000, 0, $u, $now);
            """;
        cmd.Parameters.AddWithValue("$code", code);
        cmd.Parameters.AddWithValue("$q", quoteId);
        cmd.Parameters.AddWithValue("$u", _manager.Id);
        cmd.Parameters.AddWithValue("$now", now);
        cmd.ExecuteNonQuery();
    }

    [Fact]
    public void HasContractForQuote_NoContract_ReturnsFalse()
    {
        var quoteId = SeedQuote("BG-000001");
        Assert.False(new ContractService(_db).HasContractForQuote(quoteId));
    }

    [Fact]
    public void HasContractForQuote_WithContract_ReturnsTrue()
    {
        var quoteId = SeedQuote("BG-000001");
        SeedContract(quoteId);
        Assert.True(new ContractService(_db).HasContractForQuote(quoteId));
    }

    [Fact]
    public void HasContractForQuote_OtherQuote_ReturnsFalse()
    {
        var withContract = SeedQuote("BG-000001");
        var withoutContract = SeedQuote("BG-000002");
        SeedContract(withContract);
        Assert.True(new ContractService(_db).HasContractForQuote(withContract));
        Assert.False(new ContractService(_db).HasContractForQuote(withoutContract));
    }
}
