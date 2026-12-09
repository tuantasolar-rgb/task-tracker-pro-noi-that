// Lát T2 (việc 90, V2-14): gợi ý mặc định khi tạo nhóm Zalo — tên nhóm
// "[CT-yyyy] {tên công trình}" (yyyy = năm hiện tại), tên/SĐT khách lấy từ
// báo giá của công trình nếu có, không thì từ công trình (SĐT công trình không
// có sẵn thì để trống).
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class ZaloGroupDefaultsTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly ZaloService _zalo;
    private readonly Project _project;

    public ZaloGroupDefaultsTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v214-t2-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        var admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        _svc = new TaskService(_db, admin);
        _zalo = new ZaloService(_db, _svc);
        _project = _svc.AddProject("Biệt thự Thảo Điền", "A.Minh", "Thảo Điền", null, null, "Quản lý");
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    [Fact]
    public void SuggestGroupDefaults_NoQuote_UsesProjectCustomerAndEmptyPhone()
    {
        var d = _zalo.SuggestGroupDefaults(_project.Id);
        Assert.Equal($"[CT-{DateTime.Now.Year}] Biệt thự Thảo Điền", d.Name);
        Assert.Equal("A.Minh", d.CustomerName);
        Assert.Equal("", d.CustomerPhone);
    }

    [Fact]
    public void SuggestGroupDefaults_WithQuote_UsesQuoteCustomer()
    {
        var inv = new InventoryService(_db, _svc);
        var bom = new BomService(_db, _svc, inv);
        var quotes = new QuoteService(_db, _svc, inv, bom);
        var q = quotes.CreateQuote("Khách B", "0900000009", "Hà Nội", "Nhà mẫu");
        // Gắn báo giá vào công trình (như CreateProjectFromQuote làm) để kiểm gợi ý.
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE Quotes SET ProjectId = $p WHERE Id = $q;";
            cmd.Parameters.AddWithValue("$p", _project.Id);
            cmd.Parameters.AddWithValue("$q", q.Id);
            cmd.ExecuteNonQuery();
        }
        var d = _zalo.SuggestGroupDefaults(_project.Id);
        Assert.Equal($"[CT-{DateTime.Now.Year}] Biệt thự Thảo Điền", d.Name);
        Assert.Equal("Khách B", d.CustomerName);
        Assert.Equal("0900000009", d.CustomerPhone);
    }
}
