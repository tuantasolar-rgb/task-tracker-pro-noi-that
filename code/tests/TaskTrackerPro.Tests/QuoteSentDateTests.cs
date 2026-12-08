// Lát N6 (việc 83, V2-13): cột "Ngày gửi" = ngày gửi lần đầu trong history.
// Test qua interface public theo skill mattpocock-tdd; ngày kỳ vọng lấy từ
// đồng hồ hệ thống (nguồn độc lập), không tính lại bằng code.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class QuoteSentDateTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly QuoteService _quotes;

    public QuoteSentDateTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-n6-" + Guid.NewGuid().ToString("N")[..8]);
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

    private Quote NewQuoteWithItem()
    {
        var q = _quotes.CreateQuote("Khách A", "0900000000", "Hà Nội", "Nhà mẫu");
        var g = _quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
        _quotes.AddItem(q.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
        return q;
    }

    [Fact]
    public void GetSentDate_NeverSent_ReturnsNull()
    {
        var q = NewQuoteWithItem();
        Assert.Null(_quotes.GetSentDate(q.Id));
    }

    [Fact]
    public void GetSentDate_AfterSend_ReturnsLocalSendDate()
    {
        var q = NewQuoteWithItem();
        _quotes.SendQuote(q.Id);
        Assert.Equal(DateOnly.FromDateTime(DateTime.Now), _quotes.GetSentDate(q.Id));
    }

    [Fact]
    public void GetSentDate_RecallAndResend_ReturnsFirstSendDate()
    {
        var q = NewQuoteWithItem();
        _quotes.SendQuote(q.Id);
        // Dời lần gửi đầu về 3 ngày trước (ghi đúng định dạng UTC có "Z" như
        // InsertHistory) để phân biệt "lần đầu" với "lần mới nhất".
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE QuoteStatusHistory SET ChangedAtUtc = strftime('%Y-%m-%dT%H:%M:%SZ', 'now', '-3 days') WHERE QuoteId = $q AND ToStatus = $s";
            cmd.Parameters.AddWithValue("$q", q.Id);
            cmd.Parameters.AddWithValue("$s", (int)QuoteStatus.DaGui);
            cmd.ExecuteNonQuery();
        }
        _quotes.RecallQuote(q.Id, "Sửa lại giá");
        _quotes.SendQuote(q.Id);
        Assert.Equal(DateOnly.FromDateTime(DateTime.Now.AddDays(-3)), _quotes.GetSentDate(q.Id));
    }
}
