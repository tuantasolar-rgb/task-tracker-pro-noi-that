using System.Windows;
using System.Windows.Controls;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>R2 — Hộp [Xem trước] mẫu hợp đồng: hiển thị bản render với dữ liệu mẫu cố định Q6
/// (KH Nguyễn Văn Mẫu, 120.000.000đ, lịch 40/40/20, ngày ký hôm nay). Chỉ xem, không sửa.</summary>
public sealed class ContractPreviewWindow : Window
{
    public ContractPreviewWindow(string renderedText)
    {
        Title = "Xem trước mẫu hợp đồng";
        Width = 720;
        Height = 640;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var root = new Grid { Margin = new Thickness(16) };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var box = new TextBox
        {
            Text = renderedText,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontSize = 14,
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
        };
        Grid.SetRow(box, 0);
        root.Children.Add(box);
        var close = new Button { Content = "Đóng", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, _) => Close();
        Grid.SetRow(close, 1);
        root.Children.Add(close);
        Content = root;
    }
}
