// Lát T5 (việc 90, V2-14-4): khối "Tính nhanh" S13 — ước tính theo % hao hụt
// chung, nhu cầu còn lại trừ phiếu XK đã tạo (QuoteId), tạo phiếu 1 transaction.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class QuickCalcTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly InventoryService _inv;
    private readonly BomService _bom;
    private readonly QuoteService _quotes;
    private readonly Quote _quote;
    private readonly Material _matA;
    private readonly Material _matB;

    public QuickCalcTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v214-t5-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        var admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        _svc = new TaskService(_db, admin);
        _inv = new InventoryService(_db, _svc);
        _bom = new BomService(_db, _svc, _inv);
        _quotes = new QuoteService(_db, _svc, _inv, _bom);
        // Vật tư A tồn 0 lúc tạo dự án (để V2-4 không sinh phiếu XK trước),
        // rồi nhập 100 sau — máy tính BOM mới là lần xuất đầu tiên cho A.
        // Vật tư B tồn 0 suốt (để kiểm đường thiếu → Cần mua).
        _matA = _inv.AddMaterial("GO-SOI", "Gỗ sồi", "m3", MaterialGroup.Go, 0, 2, 1);
        _matB = _inv.AddMaterial("SON-PU", "Sơn PU", "lít", MaterialGroup.Son, 0, 0, 0);
        _quote = _quotes.CreateQuote("Khách A", "0900000000", "Hà Nội", "Nhà mẫu");
        var g = _quotes.AddGroup(_quote.Id, "Lắp đặt", TemplateStep.LapDat);
        var item = _quotes.AddItem(_quote.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
        // Dòng BOM (khi báo giá còn Nháp): A lượng tinh 10 hao hụt lưu 10% (= 11),
        // B lượng tinh 5 hao hụt lưu 0% (= 5).
        _bom.AddBomLine(_quote.Id, item.Id, _matA.Id, 10, 10, "m3", 0);
        _bom.AddBomLine(_quote.Id, item.Id, _matB.Id, 5, 0, "lít", 0);
        // Duyệt + tạo dự án (V2-4): cả A và B đều tồn 0 nên chỉ sinh đề xuất Thiếu,
        // không sinh phiếu XK nào.
        _quotes.SendQuote(_quote.Id);
        _quotes.MarkApproved(_quote.Id);
        _quotes.CreateProjectFromQuote(_quote.Id);
        // Nhập kho 100 m3 gỗ sồi sau khi tạo dự án.
        _inv.CreateSlip(SlipType.Nhap, _matA.Id, 100, DateOnly.FromDateTime(DateTime.UtcNow));
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    [Fact]
    public void PreviewEstimate_CommonPercentOverridesAllLines()
    {
        var withCommon = _bom.PreviewEstimate(_quote.Id, 20);
        Assert.Equal(12, withCommon.First(x => x.Material.Id == _matA.Id).Estimated, 6); // 10 × 1,2
        Assert.Equal(6, withCommon.First(x => x.Material.Id == _matB.Id).Estimated, 6);  // 5 × 1,2
        var stored = _bom.PreviewEstimate(_quote.Id, null);
        Assert.Equal(11, stored.First(x => x.Material.Id == _matA.Id).Estimated, 6); // % đã lưu 10%
        Assert.Equal(5, stored.First(x => x.Material.Id == _matB.Id).Estimated, 6);  // % đã lưu 0%
    }

    [Fact]
    public void PreviewEstimate_StockAndShortfall()
    {
        var preview = _bom.PreviewEstimate(_quote.Id, null);
        var a = preview.First(x => x.Material.Id == _matA.Id);
        Assert.Equal(100, a.Stock, 6);
        Assert.Equal(0, a.Shortfall, 6); // 11 ≤ 100 → đủ
        var b = preview.First(x => x.Material.Id == _matB.Id);
        Assert.Equal(0, b.Stock, 6);
        Assert.Equal(5, b.Shortfall, 6); // 5 − 0 → thiếu 5
    }

    [Fact]
    public void PreviewEstimate_InvalidCommonPercentThrows()
    {
        Assert.Throws<RuleException>(() => _bom.PreviewEstimate(_quote.Id, 101));
        Assert.Throws<RuleException>(() => _bom.PreviewEstimate(_quote.Id, -1));
    }

    private int SlipCountForQuote() =>
        _inv.ListSlips(SlipFilter.Default)
            .Count(s => s.Slip.Type == SlipType.Xuat && s.Slip.Note == $"Tự sinh từ báo giá {_quote.Code}");

    private (int Count, double Quantity) ShortageProposal(string materialName)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*), COALESCE(SUM(Quantity), 0) FROM MaterialRequests WHERE Status = 3 AND Name = $n;";
        cmd.Parameters.AddWithValue("$n", materialName);
        using var r = cmd.ExecuteReader();
        r.Read();
        return ((int)(long)r.GetValue(0), r.GetDouble(1));
    }

    [Fact]
    public void CreateSlipsFromEstimate_FirstRun_CreatesSlipWithQuoteIdAndShortageWithTotalNeed()
    {
        var (slips, shortage) = _bom.CreateSlipsFromEstimate(_quote.Id, null);
        Assert.Equal(1, slips);     // chỉ A đủ tồn
        Assert.Equal(1, shortage);  // B thiếu → Cần mua
        Assert.Equal(1, SlipCountForQuote());
        // Phiếu XK ghi QuoteId + đúng ghi chú.
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT QuoteId, Quantity FROM StockSlips WHERE QuoteId = $q AND Type = 1;";
        cmd.Parameters.AddWithValue("$q", _quote.Id);
        using var r = cmd.ExecuteReader();
        Assert.True(r.Read());
        Assert.Equal(11, r.GetDouble(1), 6);
        // Đề xuất Thiếu ghi TỔNG nhu cầu còn lại (5), không phải số còn thiếu.
        var (count, qty) = ShortageProposal("Sơn PU");
        Assert.Equal(1, count);
        Assert.Equal(5, qty, 6);
    }

    [Fact]
    public void CreateSlipsFromEstimate_SecondRun_NoDuplicateSlipOrProposal()
    {
        _bom.CreateSlipsFromEstimate(_quote.Id, null);
        var (slips, shortage) = _bom.CreateSlipsFromEstimate(_quote.Id, null);
        Assert.Equal(0, slips);
        // B vẫn thiếu (tồn 0, chưa xuất được) nên đề xuất Thiếu được cập nhật lại
        // tại chỗ — không phải phiếu trùng, không tạo dòng đề xuất mới.
        Assert.Equal(1, shortage);
        Assert.Equal(1, SlipCountForQuote());
        var (count, _) = ShortageProposal("Sơn PU");
        Assert.Equal(1, count); // cập nhật tại chỗ, không tạo dòng mới
    }

    [Fact]
    public void CreateSlipsFromEstimate_CommonPercent_WritesToBomLines()
    {
        _bom.CreateSlipsFromEstimate(_quote.Id, 20);
        var lines = _bom.ListBomLines(_quote.Id);
        Assert.All(lines, l => Assert.Equal(20, l.WastePercent, 6));
        // Phiếu A tạo theo % chung: 10 × 1,2 = 12.
        Assert.Equal(1, SlipCountForQuote());
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Quantity FROM StockSlips WHERE QuoteId = $q AND Type = 1;";
        cmd.Parameters.AddWithValue("$q", _quote.Id);
        Assert.Equal(12, Convert.ToDouble(cmd.ExecuteScalar()), 6);
    }

    [Fact]
    public void CreateSlipsFromEstimate_NoProject_Throws()
    {
        var q2 = _quotes.CreateQuote("Khách C", "0900000001", "Hà Nội", "Nhà khác");
        var ex = Assert.Throws<RuleException>(() => _bom.CreateSlipsFromEstimate(q2.Id, null));
        Assert.Contains("chưa tạo dự án", ex.Message);
    }
}
