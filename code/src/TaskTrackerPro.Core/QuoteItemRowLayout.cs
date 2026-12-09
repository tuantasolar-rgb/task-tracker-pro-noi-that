// V2-15 T7 (S12/E1, §H-8): hằng số layout hàng hạng mục — nguồn duy nhất cho
// QuoteEditView.BuildItemRow; xUnit đo tổng rộng từ đây (không test UI).
// Cột: Mô tả 300 · Số lượng 70 · Đơn vị 70 · Đơn giá 130 · Loại 110 ·
// Thành tiền 130; khoảng giữa các ô 8px (Margin phải mỗi ô, trừ Thành tiền);
// nút ↑/↓ CompactButton 32×32, khoảng sau mỗi nút 4px; nút "Xóa" TextButton
// ~56px. Tổng = 978px ≤ 1.000px — hàng vừa màn 1280×720, không cắt nút.
// Lưu ý: cột 110 là cột Loại (Vật liệu/Nhân công — QuoteItem không có trường
// % hao hụt; % hao hụt nằm ở dòng BOM, S13). Spec §C S12 ghi "% hao hụt 110"
// cho cột này là nhầm nhãn — giữ đúng độ rộng 110, nhãn tiêu đề là "Loại".
namespace TaskTrackerPro.Core;

public static class QuoteItemRowLayout
{
    public const double DescriptionWidth = 300;
    public const double QuantityWidth = 70;
    public const double UnitWidth = 70;
    public const double UnitPriceWidth = 130;
    public const double TypeWidth = 110;
    public const double AmountWidth = 130;

    /// <summary>Khoảng giữa các ô nhập (Margin phải mỗi ô, trừ Thành tiền).</summary>
    public const double ColumnGap = 8;

    /// <summary>Nút ↑/↓ CompactButton 32×32 (MinWidth 0, §A5).</summary>
    public const double MoveButtonSize = 32;

    /// <summary>Khoảng sau mỗi nút ↑/↓ (Margin phải).</summary>
    public const double MoveButtonGap = 4;

    /// <summary>Nút "Xóa" (TextButton) — ước tính ~56px (§C S12).</summary>
    public const double DeleteButtonWidth = 56;

    /// <summary>Tổng rộng 1 hàng hạng mục, tính cả khoảng cách + nút: 978px.</summary>
    public static double TotalWidth =>
        DescriptionWidth + ColumnGap +
        QuantityWidth + ColumnGap +
        UnitWidth + ColumnGap +
        UnitPriceWidth + ColumnGap +
        TypeWidth + ColumnGap +
        AmountWidth +
        MoveButtonSize + MoveButtonGap +
        MoveButtonSize + MoveButtonGap +
        DeleteButtonWidth;
}
