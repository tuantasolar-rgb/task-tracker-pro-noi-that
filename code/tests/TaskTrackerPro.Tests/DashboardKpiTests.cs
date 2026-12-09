// Lát T6 (việc 90, V2-14-5): S7 hàng KPI 4 thẻ + khối nhật ký nhắc.
// KPI 1 = Σ TotalValue hợp đồng DaKy/HoanTatThanhToan (lọc theo dự án qua Quote.ProjectId);
// KPI 2 = số nhóm Zalo (lọc theo dự án); KPI 3 = số mã Hết hàng/Nguy cấp/Tồn thấp
// theo đúng quy tắc S8, BỎ QUA lọc dự án; KPI 4 = trung bình % tiến độ theo dự án
// (mỗi dự án = % như BĐ5: việc xong/tổng việc không tính Hủy) + số việc quá hạn.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class DashboardKpiTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly ZaloService _zalo;
    private readonly InventoryService _inv;
    private readonly QuoteService _quotes;
    private readonly ContractService _contracts;
    private readonly DashboardService _dash;
    private readonly User _admin;
    private readonly Project _projectA;
    private readonly Project _projectB;

    public DashboardKpiTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v214-t6-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        _admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        _svc = new TaskService(_db, _admin);
        _inv = new InventoryService(_db, _svc);
        _zalo = new ZaloService(_db, _svc);
        _quotes = new QuoteService(_db, _svc, _inv, new BomService(_db, _svc, _inv));
        _contracts = new ContractService(_db, _svc, _quotes);
        _dash = new DashboardService(_db, _svc);
        _projectA = _svc.AddProject("Biệt thự Thảo Điền", "A.Minh", "Thảo Điền", null, null, "Quản lý");
        _projectB = _svc.AddProject("Căn hộ Quận 7", "B.Lan", "Quận 7", null, null, "Quản lý");
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    /// <summary>Tạo hợp đồng từ báo giá mới: báo giá → duyệt → tạo dự án → hợp đồng → ký.
    /// Trả (hợp đồng, Id dự án tạo từ báo giá). payAll = true thì trả đủ các đợt.</summary>
    private (Contract Contract, long ProjectId) MakeContract(string projectName, long unitPrice, bool sign, bool payAll = false)
    {
        var q = _quotes.CreateQuote("Khách " + projectName, "0900000000", "Địa chỉ", projectName);
        var g = _quotes.AddGroup(q.Id, "Tủ bếp");
        _quotes.AddItem(q.Id, g.Id, "Tủ bếp gỗ", 1, "cái", unitPrice, QuoteItemType.VatLieu);
        _quotes.SendQuote(q.Id); // Nháp → Đã gửi, rồi mới duyệt được
        _quotes.MarkApproved(q.Id);
        _quotes.CreateProjectFromQuote(q.Id);
        var c = _contracts.CreateContract(q.Id);
        if (sign)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            _contracts.MarkSigned(c.Id, today);
            if (payAll)
                foreach (var inst in _contracts.ListInstallments(c.Id))
                    _contracts.RecordPayment(inst.Id, today, "Tiền mặt");
        }
        return (_contracts.GetContract(c.Id)!, _quotes.GetQuote(q.Id)!.ProjectId!.Value);
    }

    private WorkTask AddTask(Project p, string title, DateOnly due, WorkTaskStatus? forceStatus = null)
    {
        var t = _svc.AddTask(title, p.Id, "Phòng khách", _admin.Id, due, null,
            Priority.Thuong, Stage.LapDatGo, "", null, null);
        if (forceStatus is not null) _svc.ForceStatus(t.Id, forceStatus.Value);
        return _svc.GetTask(t.Id)!;
    }

    [Fact]
    public void Revenue_SumsSignedContractsOnly()
    {
        var (signed, _) = MakeContract("Nhà ký", 10_000_000, sign: true);
        var (paid, _) = MakeContract("Nhà trả đủ", 20_000_000, sign: true, payAll: true);
        MakeContract("Nhà chưa ký", 30_000_000, sign: false);

        var k = _dash.GetKpis(null);

        Assert.Equal(signed.TotalValue + paid.TotalValue, k.RevenueTotal);
        Assert.Equal(1, k.ActiveContracts); // chỉ DaKy; HoanTatThanhToan không tính là "đang triển khai"
        Assert.Equal(ContractStatus.DaKy, signed.Status);
        Assert.Equal(ContractStatus.HoanTatThanhToan, paid.Status);
    }

    [Fact]
    public void Revenue_FilteredByProject()
    {
        var (a, pA) = MakeContract("Nhà A", 10_000_000, sign: true);
        var (b, _) = MakeContract("Nhà B", 20_000_000, sign: true);

        Assert.Equal(a.TotalValue, _dash.GetKpis(pA).RevenueTotal);
        Assert.Equal(a.TotalValue + b.TotalValue, _dash.GetKpis(null).RevenueTotal);
        Assert.Equal(0, _dash.GetKpis(_projectA.Id).RevenueTotal); // dự án tay không có hợp đồng
    }

    [Fact]
    public void ZaloGroups_CountsByProject()
    {
        _zalo.CreateGroup(_projectA.Id, "Nhóm A", "A.Minh", "0900000001");
        _zalo.CreateGroup(_projectB.Id, "Nhóm B", "B.Lan", "0900000002");

        Assert.Equal(2, _dash.GetKpis(null).ZaloGroupCount);
        Assert.Equal(1, _dash.GetKpis(_projectA.Id).ZaloGroupCount);
        Assert.Equal(0, _dash.GetKpis(999999).ZaloGroupCount);
    }

    [Fact]
    public void Stock_CountsByStatus_IgnoresProjectFilter()
    {
        _inv.AddMaterial("M-01", "Gỗ MDF", "tấm", MaterialGroup.Go, 0, 10, 5);      // Hết hàng
        _inv.AddMaterial("M-02", "Bản lề", "cái", MaterialGroup.PhuKien, 5, 20, 10); // Nguy cấp
        _inv.AddMaterial("M-03", "Sơn PU", "lít", MaterialGroup.Son, 15, 20, 10);    // Tồn thấp
        _inv.AddMaterial("M-04", "Keo", "chai", MaterialGroup.Keo, 100, 20, 10);     // Đủ

        var k = _dash.GetKpis(null);
        Assert.Equal(1, k.OutOfStock);
        Assert.Equal(1, k.Critical);
        Assert.Equal(1, k.Low);
        Assert.Equal(3, k.BelowLevelCount);

        // Nhập thêm 20 bản lề → tồn 25, đủ mức → Nguy cấp giảm; KPI 3 không đổi theo lọc dự án.
        var hinge = _inv.ListMaterials(new MaterialFilter { Search = "Bản lề" })[0].Material;
        _inv.CreateSlip(SlipType.Nhap, hinge.Id, 20, DateOnly.FromDateTime(DateTime.Today));
        Assert.Equal(0, _dash.GetKpis(_projectA.Id).Critical);
        Assert.Equal(1, _dash.GetKpis(_projectA.Id).OutOfStock);
        Assert.Equal(1, _dash.GetKpis(_projectA.Id).Low);
    }

    [Fact]
    public void Progress_AveragesProjectPercents_AndCountsOverdue()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        // Dự án A: 2 việc, 1 xong → 50%, 1 quá hạn chưa xong.
        AddTask(_projectA, "Xong", today.AddDays(2), WorkTaskStatus.HoanThanh);
        AddTask(_projectA, "Quá hạn", today.AddDays(-1));
        // Dự án B: 1 việc chưa xong → 0%, không quá hạn.
        AddTask(_projectB, "Chưa xong", today.AddDays(2));

        var k = _dash.GetKpis(null);
        Assert.Equal(25, k.AvgProgress); // (50 + 0) / 2
        Assert.Equal(1, k.OverdueCount);

        var ka = _dash.GetKpis(_projectA.Id);
        Assert.Equal(50, ka.AvgProgress);
        Assert.Equal(1, ka.OverdueCount);
    }

    [Fact]
    public void Progress_NoProjectWithTasks_ReturnsNull()
    {
        var k = _dash.GetKpis(null);
        Assert.Null(k.AvgProgress);
        Assert.Equal(0, k.OverdueCount);
    }

    [Fact]
    public void RecentLogs_ReturnsNewestFirst_WithGroupKindState()
    {
        var g = _zalo.CreateGroup(_projectA.Id, "Nhóm A", "A.Minh", "0900000001");
        var templates = _zalo.ListTemplates();
        _zalo.UseTemplate(g.Id, templates[0].Id);
        _zalo.UseTemplate(g.Id, templates[1].Id);
        var second = _zalo.ListMessages(g.Id)[2];
        _zalo.MarkMessageSent(second.Id);

        var rows = _dash.GetRecentReminderLogs(5);
        Assert.Equal(2, rows.Count);
        Assert.Equal(second.Id, rows[0].MessageId);
        Assert.Equal("Nhóm A", rows[0].GroupName);
        Assert.Equal(ReminderLogKind.Template, rows[0].Kind);
        Assert.Equal(ZaloMessageState.Sent, rows[0].MessageState);
        Assert.Equal(ZaloMessageState.Draft, rows[1].MessageState);
        // Summary của log = dòng đầu (≤ 80 ký tự) của nội dung mẫu, không phải tên mẫu.
        Assert.Contains(rows[1].Summary, templates[0].Text);
    }

    [Fact]
    public void RecentLogs_Empty_ReturnsEmpty()
    {
        Assert.Empty(_dash.GetRecentReminderLogs(5));
    }
}
