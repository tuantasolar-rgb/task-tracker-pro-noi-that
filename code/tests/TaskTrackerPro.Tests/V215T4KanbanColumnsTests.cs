// V2-15 T4 — S2 Kanban: gộp 8 giai đoạn thi công thành 4 cột hiển thị (§C S2).
// Chỉ test hàm map thuần trong Core, không test UI bằng xUnit.
// Cột theo bảng §C: Chuẩn bị (Khảo sát + Thiết kế) · Sản xuất (Báo giá + Đặt hàng)
// · Thi công (Thi công thô + Lắp đặt gỗ) · Hoàn thiện & bàn giao (Hoàn thiện + Nghiệm thu).
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class V215T4KanbanColumnsTests
{
    [Fact]
    public void ColumnOf_KhaoSatVaThietKe_ChuanBi()
    {
        Assert.Equal(KanbanColumn.ChuanBi, KanbanColumns.ColumnOf(Stage.KhaoSat));
        Assert.Equal(KanbanColumn.ChuanBi, KanbanColumns.ColumnOf(Stage.ThietKe));
    }

    [Fact]
    public void ColumnOf_BaoGiaVaDatHang_SanXuat()
    {
        Assert.Equal(KanbanColumn.SanXuat, KanbanColumns.ColumnOf(Stage.BaoGia));
        Assert.Equal(KanbanColumn.SanXuat, KanbanColumns.ColumnOf(Stage.DatHang));
    }

    [Fact]
    public void ColumnOf_ThiCongThoVaLapDatGo_ThiCong()
    {
        Assert.Equal(KanbanColumn.ThiCong, KanbanColumns.ColumnOf(Stage.ThiCongTho));
        Assert.Equal(KanbanColumn.ThiCong, KanbanColumns.ColumnOf(Stage.LapDatGo));
    }

    [Fact]
    public void ColumnOf_HoanThienVaNghiemThu_HoanThienVaBanGiao()
    {
        Assert.Equal(KanbanColumn.HoanThienVaBanGiao, KanbanColumns.ColumnOf(Stage.HoanThien));
        Assert.Equal(KanbanColumn.HoanThienVaBanGiao, KanbanColumns.ColumnOf(Stage.NghiemThu));
    }

    [Fact]
    public void All_FourColumns_TwoStagesEach_NoStageLost()
    {
        Assert.Equal(4, KanbanColumns.All.Length);
        foreach (var (_, _, stages) in KanbanColumns.All)
            Assert.Equal(2, stages.Length);
        var allStages = KanbanColumns.All.SelectMany(c => c.Stages).ToList();
        Assert.Equal(8, allStages.Count);
        Assert.Equal(8, allStages.Distinct().Count());
        Assert.Equal(Enum.GetValues<Stage>().OrderBy(s => s).ToList(), allStages.OrderBy(s => s).ToList());
    }

    [Fact]
    public void NameOf_FourColumns_VietnameseNames()
    {
        Assert.Equal("Chuẩn bị", KanbanColumns.NameOf(KanbanColumn.ChuanBi));
        Assert.Equal("Sản xuất", KanbanColumns.NameOf(KanbanColumn.SanXuat));
        Assert.Equal("Thi công", KanbanColumns.NameOf(KanbanColumn.ThiCong));
        Assert.Equal("Hoàn thiện & bàn giao", KanbanColumns.NameOf(KanbanColumn.HoanThienVaBanGiao));
    }

    [Fact]
    public void DefaultStage_EachColumn_IsFirstStageOfColumn()
    {
        Assert.Equal(Stage.KhaoSat, KanbanColumns.DefaultStage(KanbanColumn.ChuanBi));
        Assert.Equal(Stage.BaoGia, KanbanColumns.DefaultStage(KanbanColumn.SanXuat));
        Assert.Equal(Stage.ThiCongTho, KanbanColumns.DefaultStage(KanbanColumn.ThiCong));
        Assert.Equal(Stage.HoanThien, KanbanColumns.DefaultStage(KanbanColumn.HoanThienVaBanGiao));
    }
}
