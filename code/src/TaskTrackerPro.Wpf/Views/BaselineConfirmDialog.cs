// Hộp xác nhận cập nhật baseline (N10, V2-13): MessageBox không đổi được nhãn nút
// nên dùng Window nhỏ riêng theo mẫu MaterialDialog — J11 (V2-15): nút chính
// trước, nút phụ/hủy sau: [Chốt lại] [Hủy]. Focus mặc định ở Hủy, Esc = Hủy
// (nhờ IsCancel).
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TaskTrackerPro.Wpf.Views;

public sealed class BaselineConfirmDialog : Window
{
    public BaselineConfirmDialog()
    {
        Title = "Cập nhật baseline";
        Width = 480; Height = 220; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock
        {
            Text = "Chốt lại sẽ thay baseline cũ — các so sánh trước đây mất hiệu lực.",
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap
        });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 24, 0, 0) };
        var confirm = ViewHelper.ActionButton("Chốt lại", () => DialogResult = true, primary: true);
        buttons.Children.Add(confirm);
        var cancel = new Button { Content = "Hủy", Style = (Style)Application.Current.Resources["SecondaryButton"], IsCancel = true };
        cancel.Click += (_, _) => DialogResult = false;
        buttons.Children.Add(cancel);
        stack.Children.Add(buttons);
        Content = stack;
        // Focus mặc định ở Hủy (Esc = Hủy nhờ IsCancel).
        FocusManager.SetFocusedElement(this, cancel);
    }
}
