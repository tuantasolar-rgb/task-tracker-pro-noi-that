using System.Windows;
using System.Windows.Controls;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>R2 — Hộp nhập 1 dòng chữ (đổi tên vai trò). Trả null khi bấm Hủy/đóng hộp.</summary>
public sealed class PromptDialog : Window
{
    private readonly TextBox _box;
    private string? _result;

    private PromptDialog(string title, string label, string initial)
    {
        Title = title;
        Width = 420;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        var root = new StackPanel { Margin = new Thickness(16) };
        root.Children.Add(new TextBlock { Text = label, FontSize = 14, Margin = new Thickness(0, 0, 0, 8) });
        _box = new TextBox { Text = initial, FontSize = 14, Margin = new Thickness(0, 0, 0, 12) };
        _box.SelectAll();
        root.Children.Add(_box);
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var ok = new Button { Content = "Lưu", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
        ok.Click += (_, _) => { _result = _box.Text; Close(); };
        var cancel = new Button { Content = "Hủy", Padding = new Thickness(14, 6, 14, 6) };
        cancel.Click += (_, _) => Close();
        row.Children.Add(ok);
        row.Children.Add(cancel);
        root.Children.Add(row);
        Content = root;
        Loaded += (_, _) => _box.Focus();
    }

    public static string? Show(Window owner, string title, string label, string initial)
    {
        var dlg = new PromptDialog(title, label, initial) { Owner = owner };
        dlg.ShowDialog();
        return dlg._result;
    }
}
