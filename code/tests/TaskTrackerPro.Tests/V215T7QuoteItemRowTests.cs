// V2-15 T7 (S12/E1, §H-8): hàng hạng mục vừa 1.000px ở cửa sổ 1280×720 —
// đo bằng hằng số layout trong code (QuoteItemRowLayout), không test UI.
// Cột: Mô tả 300 · Số lượng 70 · Đơn vị 70 · Đơn giá 130 · Loại 110 ·
// Thành tiền 130 + khoảng cách + nút ↑/↓ 32×32 + Xóa ~56 → 978px.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class V215T7QuoteItemRowTests
{
    [Fact]
    public void ColumnWidths_MatchSpec_E1()
    {
        Assert.Equal(300, QuoteItemRowLayout.DescriptionWidth);
        Assert.Equal(70, QuoteItemRowLayout.QuantityWidth);
        Assert.Equal(70, QuoteItemRowLayout.UnitWidth);
        Assert.Equal(130, QuoteItemRowLayout.UnitPriceWidth);
        Assert.Equal(110, QuoteItemRowLayout.TypeWidth);
        Assert.Equal(130, QuoteItemRowLayout.AmountWidth);
    }

    [Fact]
    public void TotalWidth_Fits1000px_At1280Window()
    {
        Assert.Equal(978, QuoteItemRowLayout.TotalWidth);
        Assert.True(QuoteItemRowLayout.TotalWidth <= 1000);
    }
}
