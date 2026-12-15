using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R9 — mẫu in phiếu kho (ExportTemplates.cs): nội dung in của S9/S10 dùng chung mẫu
// in của S4/S13 (văn bản thuần, PrintService ở WPF chỉ render + gọi PrintDialog).
public sealed class R9ExportTemplatesTests
{
    private static StockSlip NhapSlip() => new()
    {
        Id = 1,
        Code = "NK-000001",
        Type = SlipType.Nhap,
        MaterialId = 1,
        Quantity = 10,
        SlipDate = new DateOnly(2026, 12, 15),
        Supplier = "NCC Gỗ An Phát",
        UnitPrice = 150_000,
        Status = SlipStatus.LuuTam,
        Note = "Nhập đợt 1",
        CreatedById = 1,
        CreatedAtUtc = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc),
    };

    private static Material Mat() => new()
    {
        Id = 1,
        Code = "GO-001",
        Name = "Gỗ sồi",
        Unit = "tấm",
        AvgCost = 150_000,
        OpeningStock = 0,
    };

    [Fact]
    public void SlipText_Nhap_ContainsCodeMaterialQtyStatus()
    {
        var text = ExportTemplates.SlipText(NhapSlip(), Mat(), null, "Quản lý", null, 10);
        Assert.Contains("NK-000001", text);
        Assert.Contains("Gỗ sồi", text);
        Assert.Contains("10 tấm", text);
        Assert.Contains("Lưu tạm", text);
        Assert.Contains("NCC Gỗ An Phát", text);
        Assert.Contains("150.000 đ", text);
    }

    [Fact]
    public void SlipText_XuatHoanThanh_ContainsUnitCostSnapshot()
    {
        var slip = new StockSlip
        {
            Id = 2,
            Code = "XK-000001",
            Type = SlipType.Xuat,
            MaterialId = 1,
            Quantity = 4,
            SlipDate = new DateOnly(2026, 12, 15),
            Status = SlipStatus.HoanThanh,
            UnitCost = 80_000,
            Note = "",
            CreatedById = 1,
            CreatedAtUtc = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc),
            CompletedAtUtc = new DateTime(2026, 12, 15, 7, 0, 0, DateTimeKind.Utc),
            CompletedById = 1,
        };
        var text = ExportTemplates.SlipText(slip, Mat(), "Lắp tủ bếp", "Quản lý", "Thủ kho", 6);
        Assert.Contains("XK-000001", text);
        Assert.Contains("Hoàn thành", text);
        Assert.Contains("80.000 đ", text);
        Assert.Contains("Lắp tủ bếp", text);
        Assert.Contains("Thủ kho", text);
    }

    [Fact]
    public void SlipText_Reversal_ContainsNote()
    {
        var slip = new StockSlip
        {
            Id = 3,
            Code = "XK-000002",
            Type = SlipType.Xuat,
            MaterialId = 1,
            Quantity = 10,
            SlipDate = new DateOnly(2026, 12, 15),
            Status = SlipStatus.HoanThanh,
            Note = "Hoàn tác phiếu NK-000001",
            CreatedById = 1,
            CreatedAtUtc = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc),
        };
        var text = ExportTemplates.SlipText(slip, Mat(), null, "Quản lý", "Thủ kho", 0);
        Assert.Contains("Hoàn tác phiếu NK-000001", text);
    }
}
