using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>R2 — Hộp [+ Thêm vai trò]: nhập tên + checklist quyền (các key RolePermissions
/// của R1). Nhãn tiếng Việt cho từng key — chỉ để hiển thị, key lưu vào DB không đổi.
/// Trả null khi bấm Hủy/đóng hộp.</summary>
public sealed class AddRoleDialog : Window
{
    public static readonly (string Key, string Label)[] PermissionLabels =
    {
        (PermissionKeys.QuoteView, "Xem báo giá"),
        (PermissionKeys.QuoteCreate, "Lập báo giá"),
        (PermissionKeys.ContractCreate, "Chốt hợp đồng"),
        (PermissionKeys.ChangeOrderCreate, "Tạo phụ lục phát sinh"),
        (PermissionKeys.ChangeOrderApprove, "Duyệt phụ lục phát sinh"),
        (PermissionKeys.BomView, "Xem BOM"),
        (PermissionKeys.FinanceView, "Xem tài chính"),
        (PermissionKeys.InventoryCostView, "Xem giá vốn / giá nhập"),
        (PermissionKeys.InventoryManage, "Quản lý kho"),
        (PermissionKeys.MarginView, "Xem biên lợi nhuận"),
        (PermissionKeys.ZaloManage, "Quản lý nhóm Zalo"),
        // R5: thêm settings.manage — đủ 12 key, khớp PermissionKeys.All.
        (PermissionKeys.SettingsManage, "Quản lý cài đặt"),
    };

    private readonly TextBox _nameBox;
    private readonly List<CheckBox> _checks = new();
    private (string Name, List<string> Keys)? _result;

    private AddRoleDialog()
    {
        Title = "Thêm vai trò";
        Width = 460;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        var root = new StackPanel { Margin = new Thickness(16) };
        root.Children.Add(new TextBlock { Text = "Tên vai trò:", FontSize = 14 });
        _nameBox = new TextBox { FontSize = 14, Margin = new Thickness(0, 4, 0, 12) };
        root.Children.Add(_nameBox);
        root.Children.Add(new TextBlock { Text = "Quyền:", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        foreach (var (key, label) in PermissionLabels)
        {
            var check = new CheckBox { Content = $"{label} ({key})", FontSize = 14, Margin = new Thickness(0, 0, 0, 4), Tag = key };
            _checks.Add(check);
            root.Children.Add(check);
        }

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var ok = new Button { Content = "Lưu", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
        ok.Click += (_, _) =>
        {
            _result = (_nameBox.Text, _checks.Where(c => c.IsChecked == true).Select(c => (string)c.Tag!).ToList());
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

    public static (string Name, List<string> Keys)? Show(Window owner)
    {
        var dlg = new AddRoleDialog { Owner = owner };
        dlg.ShowDialog();
        return dlg._result;
    }
}
