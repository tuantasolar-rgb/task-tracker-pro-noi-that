// Lát O-3 (việc 83, V2-13): tìm vật tư chuẩn hóa không dấu.
// Test qua interface public theo skill mattpocock-tdd; giá trị kỳ vọng là
// literal độc lập lấy từ V2-13 (không tính lại bằng code).
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class MaterialSearchTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly InventoryService _inv;

    public MaterialSearchTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-o3-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        var admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        var svc = new TaskService(_db, admin);
        _inv = new InventoryService(_db, svc);
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    [Fact]
    public void TextNormalize_StripsDiacritics_AndLowercases()
    {
        Assert.Equal("giam", TextNormalize.Normalize("GIẢM"));
        Assert.Equal("ong", TextNormalize.Normalize("Ống"));
        Assert.Equal("dinh", TextNormalize.Normalize("ĐINH"));
        Assert.Equal("mdf", TextNormalize.Normalize("MDF"));
    }

    [Fact]
    public void ListMaterials_SearchIgnoresDiacritics_AndCase()
    {
        _inv.AddMaterial("GC-01", "giảm chấn", "cái", MaterialGroup.PhuKien, 10, 5, 2);
        _inv.AddMaterial("ON-01", "Ống nước", "m", MaterialGroup.DienNuoc, 10, 5, 2);
        _inv.AddMaterial("D-01", "ĐINH", "cái", MaterialGroup.PhuKien, 10, 5, 2);
        _inv.AddMaterial("MDF-01", "Ván MDF", "tấm", MaterialGroup.Go, 10, 5, 2);

        Assert.Contains(_inv.ListMaterials(new MaterialFilter { Search = "GIẢM" }), x => x.Material.Name == "giảm chấn");
        Assert.Contains(_inv.ListMaterials(new MaterialFilter { Search = "ONG" }), x => x.Material.Name == "Ống nước");
        Assert.Contains(_inv.ListMaterials(new MaterialFilter { Search = "dinh" }), x => x.Material.Name == "ĐINH");
        Assert.Contains(_inv.ListMaterials(new MaterialFilter { Search = "MDF" }), x => x.Material.Name == "Ván MDF");
    }
}
