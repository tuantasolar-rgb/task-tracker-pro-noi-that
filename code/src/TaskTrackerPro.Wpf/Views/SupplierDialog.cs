using System.Windows;
using System.Windows.Controls;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>R2 — Hộp thêm/sửa nhà cung cấp (tên + SĐT + ghi chú). Tên bắt buộc (service kiểm).
/// Trả null khi bấm Hủy/đóng hộp.</summary>
public sealed class SupplierDialog : Window
{
    private readonly TextBox _nameBox;
    private readonly TextBox _phoneBox;
    private readonly TextBox _noteBox;
    private (string Name, string Phone, string Note)? _result;

    private SupplierDialog(string title, string name, string phone, string note)
    {
        Title = title;
        Width = 460;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        var root = new StackPanel { Margin = new Thickness(16) };
        root.Children.Add(new TextBlock { Text = "Tên nhà cung cấp:", FontSize = 14 });
        _nameBox = new TextBox { Text = name, FontSize = 14, Margin = new Thickness(0, 4, 0, 8) };
        root.Children.Add(_nameBox);
        root.Children.Add(new TextBlock { Text = "Số điện thoại:", FontSize = 14 });
        _phoneBox = new TextBox { Text = phone, FontSize = 14, Margin = new Thickness(0, 4, 0, 8) };
        root.Children.Add(_phoneBox);
        root.Children.Add(new TextBlock { Text = "Ghi chú:", FontSize = 14 });
        _noteBox = new TextBox { Text = note, FontSize = 14, Margin = new Thickness(0, 4, 0, 12) };
        root.Children.Add(_noteBox);
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var ok = new Button { Content = "Lưu", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
        ok.Click += (_, _) =>
        {
            _result = (_nameBox.Text, _phoneBox.Text, _noteBox.Text);
            Close();
        };
        var cancel = new Button { Content = "Hủy", Padding = new Thickness(14, 6, 14, 6) };
        cancel.Click += (_, _) => Close();
        row.Children.Add(ok);
        row.Children.Add(cancel);
        root.Children.Add(row);
        Content = root;
        Loaded += (_, _) => _nameBox.Focus();
    }

    public static (string Name, string Phone, string Note)? Show(
        Window owner, string title, string name, string phone, string note)
    {
        var dlg = new SupplierDialog(title, name, phone, note) { Owner = owner };
        dlg.ShowDialog();
        return dlg._result;
    }
}
