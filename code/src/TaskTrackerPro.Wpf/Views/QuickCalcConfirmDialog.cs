// Hộp xác nhận tạo phiếu XK từ máy tính BOM (S13, V2-14-4): liệt kê phiếu sẽ tạo
// (vật tư × số lượng × việc gắn) + số vật tư thiếu sẽ vào Cần mua + cảnh báo % chung
// (nếu đã nhập) — J11 (V2-15): nút chính trước, nút phụ/hủy sau: [Tạo phiếu] [Hủy].
// Focus mặc định ở Hủy, Esc = Hủy (nhờ IsCancel, như BaselineConfirmDialog N10).
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public sealed class QuickCalcConfirmDialog : Window
{
    public QuickCalcConfirmDialog(List<BomService.QuickCalcPlanItem> plan, double? commonWastePercent)
    {
        Title = "Tạo phiếu xuất kho";
        Width = 560; Height = 460; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock
        {
            Text = "Phiếu sẽ tạo:",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 8),
        });
        var items = new StackPanel();
        foreach (var item in plan.Where(p => !p.Shortage))
            items.Children.Add(new TextBlock
            {
                Text = $"• {item.Material.Name} × {InventoryService.FormatQty(item.Remaining)} {item.Material.Unit} — việc {item.Task.Title}",
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 4),
            });
        if (plan.All(p => p.Shortage))
            items.Children.Add(new TextBlock
            {
                Text = "Không có phiếu nào đủ tồn để tạo — tất cả vật tư thiếu sẽ vào Cần mua.",
                FontSize = 14,
                Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                TextWrapping = TextWrapping.Wrap,
            });
        stack.Children.Add(new ScrollViewer { Content = items, MaxHeight = 220, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var shortageCount = plan.Count(p => p.Shortage);
        if (shortageCount > 0)
            stack.Children.Add(new TextBlock
            {
                Text = $"{shortageCount} vật tư thiếu sẽ vào Cần mua.",
                FontSize = 14,
                Margin = new Thickness(0, 12, 0, 0),
                TextWrapping = TextWrapping.Wrap,
            });
        if (commonWastePercent.HasValue)
            stack.Children.Add(new TextBlock
            {
                Text = $"Áp dụng {commonWastePercent.Value:0.##}% hao hụt cho tất cả dòng BOM của báo giá này rồi mới tạo phiếu.",
                FontSize = 14,
                Foreground = (SolidColorBrush)Application.Current.Resources["YellowText"],
                Margin = new Thickness(0, 12, 0, 0),
                TextWrapping = TextWrapping.Wrap,
            });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 24, 0, 0) };
        var confirm = ViewHelper.ActionButton("Tạo phiếu", () => DialogResult = true, primary: true);
        buttons.Children.Add(confirm);
        var cancel = new Button { Content = "Hủy", Style = (Style)Application.Current.Resources["SecondaryButton"], IsCancel = true };
        cancel.Click += (_, _) => DialogResult = false;
        buttons.Children.Add(cancel);
        stack.Children.Add(buttons);
        Content = stack;
        FocusManager.SetFocusedElement(this, cancel);
    }
}
