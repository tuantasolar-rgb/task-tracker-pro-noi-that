// Hộp chi tiết phiếu (V1.3-3): toàn bộ trường đã nhập + tồn của vật tư ngay sau khi
// phiếu này được lưu (để đối chiếu). Phiếu đã lưu KHÔNG sửa, KHÔNG xóa trong pha 1 —
// nhập sai thì tạo phiếu ngược điều chỉnh (xuất bù nếu nhập thừa, nhập bù nếu xuất thừa).

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public sealed class SlipDetailDialog : Window
{
    public SlipDetailDialog(long slipId)
    {
        var inv = AppState.Inventory;
        var svc = AppState.Tasks;
        var slip = inv.GetSlip(slipId) ?? throw new RuleException("Phiếu không tồn tại.");
        var mat = inv.GetMaterial(slip.MaterialId);
        Title = "Chi tiết phiếu";
        Width = 520; Height = 560; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];

        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock { Text = $"{slip.Code} — {SlipTypeNames.NameOf(slip.Type)} kho", FontSize = 20, FontWeight = FontWeights.Bold });
        AddLine(stack, "Vật tư", $"{mat?.Name ?? "?"} ({mat?.Code ?? ""})");
        AddLine(stack, "Số lượng", $"{InventoryService.FormatQty(slip.Quantity)} {mat?.Unit ?? ""}");
        AddLine(stack, "Ngày", slip.SlipDate.ToString("dd/MM/yyyy"));
        if (slip.Type == SlipType.Xuat)
        {
            AddLine(stack, "Việc thi công", slip.TaskId is null ? "" : svc.GetTask(slip.TaskId.Value)?.Title ?? "");
            AddLine(stack, "Người nhận", slip.ReceiverId is null ? "" : svc.UserName(slip.ReceiverId.Value));
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(slip.Supplier)) AddLine(stack, "Nhà cung cấp", slip.Supplier);
            if (slip.UnitPrice is not null) AddLine(stack, "Đơn giá nhập", $"{slip.UnitPrice.Value:N0} VND");
        }
        AddLine(stack, "Người tạo", svc.UserName(slip.CreatedById));
        if (!string.IsNullOrWhiteSpace(slip.Note)) AddLine(stack, "Ghi chú", slip.Note);
        AddLine(stack, "Tồn sau phiếu", $"{InventoryService.FormatQty(inv.StockAfterSlip(slip))} {mat?.Unit ?? ""}");
        stack.Children.Add(new TextBlock
        {
            Text = "Phiếu đã lưu không sửa, không xóa — nhập sai thì tạo phiếu ngược điều chỉnh kèm ghi chú rõ lý do.",
            FontSize = 13,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            Margin = new Thickness(0, 16, 0, 0),
            TextWrapping = TextWrapping.Wrap
        });
        var closeBtn = new Button { Content = "Đóng", Style = (Style)Application.Current.Resources["SecondaryButton"], Margin = new Thickness(0, 24, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        closeBtn.Click += (_, _) => DialogResult = false;
        stack.Children.Add(closeBtn);
        Content = new ScrollViewer { Content = stack };
    }

    private static void AddLine(StackPanel stack, string label, string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        stack.Children.Add(new TextBlock
        {
            Text = $"{label}: {value}",
            FontSize = 14,
            Margin = new Thickness(0, 8, 0, 0),
            TextWrapping = TextWrapping.Wrap
        });
    }
}
