// V2-15 T6 (việc 98): cột/khối "Cần mua" S8 — Cần mua = Nhu cầu − Tồn kho hiện có.
// Viết ĐỎ trước (TDD): 3 trường hợp — đủ tồn / thiếu một phần / hết hàng.
// Công thức sống trong InventoryService.GetNeedsToBuy (đã có từ quyết Giám đốc
// 08/12); test này khóa công thức lại để vòng sau không quay về định nghĩa cũ
// (chỉ hiện khi tồn = 0).
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class V215T6NeedsToBuyTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly InventoryService _inv;
    private readonly WorkTask _task;

    public V215T6NeedsToBuyTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v215-t6-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        var admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        _svc = new TaskService(_db, admin);
        _inv = new InventoryService(_db, _svc);
        var project = _svc.AddProject("Nhà mẫu", "Khách A", "Hà Nội", null, null, "Quản lý");
        _task = _svc.AddTask("Lắp đặt tủ bếp", project.Id, "Phòng khách", admin.Id,
            DateOnly.FromDateTime(DateTime.Today), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    private NeedToBuy? FindNeed(string name) =>
        _inv.GetNeedsToBuy().FirstOrDefault(n => n.Name == name);

    [Fact]
    public void NeedsToBuy_PartialShortage_ShowsRemainingNeed()
    {
        // VD trong ticket: cần 10, tồn 4 → Cần mua 6 (không phải 10, không phải 0).
        _inv.AddMaterial("SON-PU", "Sơn PU", "lít", MaterialGroup.Son, 4, 0, 0);
        _svc.ReportMaterial(_task.Id, "Sơn PU", 10, "lít", shortage: true);
        var need = FindNeed("Sơn PU");
        Assert.NotNull(need);
        Assert.Equal(6, need!.TotalQuantity, 6);
    }

    [Fact]
    public void NeedsToBuy_EnoughStock_NotListed()
    {
        // Cần 5, tồn 5 → đủ, không hiện trong Cần mua (không hiện 0).
        _inv.AddMaterial("KEO-DAN", "Keo dán", "lọ", MaterialGroup.Keo, 5, 0, 0);
        _svc.ReportMaterial(_task.Id, "Keo dán", 5, "lọ", shortage: true);
        Assert.Null(FindNeed("Keo dán"));
    }

    [Fact]
    public void NeedsToBuy_OutOfStock_ShowsFullNeed()
    {
        // Cần 4, tồn 0 → Cần mua 4.
        _inv.AddMaterial("BAN-LE", "Bản lề giảm chấn", "cái", MaterialGroup.PhuKien, 0, 0, 0);
        _svc.ReportMaterial(_task.Id, "Bản lề giảm chấn", 4, "cái", shortage: true);
        var need = FindNeed("Bản lề giảm chấn");
        Assert.NotNull(need);
        Assert.Equal(4, need!.TotalQuantity, 6);
    }

    [Fact]
    public void NeedsToBuy_MoreStockThanNeed_NotListed()
    {
        // Cần 5, tồn 6 → thừa, không hiện.
        _inv.AddMaterial("DAY-DIEN", "Dây điện", "m", MaterialGroup.DienNuoc, 6, 0, 0);
        _svc.ReportMaterial(_task.Id, "Dây điện", 5, "m", shortage: true);
        Assert.Null(FindNeed("Dây điện"));
    }
}
