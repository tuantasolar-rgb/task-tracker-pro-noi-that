// Lát N5 service (việc 83, V2-13): ListQuotes lọc theo ngày báo giá (QuoteDate).
// Service đã có From/To + lọc trong ListQuotes từ V2 — test này KHÓA hành vi
// sẵn có (không đòi code mới), để lát UI nối vào đúng chỗ đã kiểm chứng.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class QuoteDateFilterTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly QuoteService _quotes;

    public QuoteDateFilterTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-n5-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        var admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        var svc = new TaskService(_db, admin);
        var inv = new InventoryService(_db, svc);
        var bom = new BomService(_db, svc, inv);
        _quotes = new QuoteService(_db, svc, inv, bom);
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    private void SetQuoteDate(long quoteId, DateOnly date)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Quotes SET QuoteDate = $d WHERE Id = $q";
        cmd.Parameters.AddWithValue("$d", date.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$q", quoteId);
        cmd.ExecuteNonQuery();
    }

    [Fact]
    public void ListQuotes_DateRange_FiltersByQuoteDate()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var old = _quotes.CreateQuote("Khách cũ", "0900000001", "Hà Nội", "Nhà cũ");
        var cur = _quotes.CreateQuote("Khách nay", "0900000002", "Hà Nội", "Nhà nay");
        var fut = _quotes.CreateQuote("Khách sau", "0900000003", "Hà Nội", "Nhà sau");
        SetQuoteDate(old.Id, today.AddDays(-10));
        SetQuoteDate(cur.Id, today);
        SetQuoteDate(fut.Id, today.AddDays(10));

        var inRange = _quotes.ListQuotes(new QuoteFilter { From = today.AddDays(-5), To = today.AddDays(5) });
        Assert.Single(inRange);
        Assert.Equal(cur.Id, inRange[0].Id);

        // Mở 1 đầu: Từ -5 ngày lấy cả báo giá hôm nay + tương lai (2);
        // Đến -5 ngày chỉ lấy báo giá cũ (1).
        var fromOnly = _quotes.ListQuotes(new QuoteFilter { From = today.AddDays(-5) });
        Assert.Equal(2, fromOnly.Count);

        var toOnly = _quotes.ListQuotes(new QuoteFilter { To = today.AddDays(-5) });
        Assert.Single(toOnly);
        Assert.Equal(old.Id, toOnly[0].Id);
    }
}
