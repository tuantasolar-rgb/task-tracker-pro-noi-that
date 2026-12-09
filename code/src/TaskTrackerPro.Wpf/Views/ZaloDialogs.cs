// Hộp tạo nhóm Zalo mới (S16, V2-14-2): chọn công trình (bắt buộc) — tên nhóm,
// tên chủ đầu tư, SĐT tự điền từ gợi ý của công trình, sửa được.
// Sau khi tạo: nhóm mới có đúng 1 thành viên là khách hàng + tin Hệ thống đầu tiên
// (do ZaloService.CreateGroup làm trong 1 transaction).
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public sealed class CreateZaloGroupDialog : Window
{
    public ZaloGroup? CreatedGroup { get; private set; }

    private readonly ComboBox _projectBox;
    private readonly TextBox _nameBox;
    private readonly TextBox _customerBox;
    private readonly TextBox _phoneBox;

    public CreateZaloGroupDialog()
    {
        Title = "Tạo nhóm Zalo";
        Width = 520; Height = 420; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock { Text = "Công trình", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        _projectBox = new ComboBox
        {
            DisplayMemberPath = "Name",
            ItemsSource = AppState.Tasks.ListProjects(),
            Margin = new Thickness(0, 0, 0, 12),
        };
        _projectBox.SelectionChanged += (_, _) => FillDefaults();
        stack.Children.Add(_projectBox);
        stack.Children.Add(new TextBlock { Text = "Tên nhóm", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        _nameBox = new TextBox { Margin = new Thickness(0, 0, 0, 12) };
        stack.Children.Add(_nameBox);
        stack.Children.Add(new TextBlock { Text = "Tên chủ đầu tư", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        _customerBox = new TextBox { Margin = new Thickness(0, 0, 0, 12) };
        stack.Children.Add(_customerBox);
        stack.Children.Add(new TextBlock { Text = "SĐT Zalo khách hàng", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        _phoneBox = new TextBox { Margin = new Thickness(0, 0, 0, 16) };
        stack.Children.Add(_phoneBox);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        var cancel = new Button { Content = "Hủy", Style = (Style)Application.Current.Resources["SecondaryButton"], IsCancel = true };
        cancel.Click += (_, _) => DialogResult = false;
        buttons.Children.Add(cancel);
        buttons.Children.Add(ViewHelper.ActionButton("Tạo nhóm", Save, primary: true));
        stack.Children.Add(buttons);
        Content = stack;
    }

    private void FillDefaults()
    {
        if (_projectBox.SelectedItem is not Project p) return;
        var d = AppState.Zalo.SuggestGroupDefaults(p.Id);
        _nameBox.Text = d.Name;
        _customerBox.Text = d.CustomerName;
        _phoneBox.Text = d.CustomerPhone;
    }

    private void Save()
    {
        if (_projectBox.SelectedItem is not Project p)
        {
            MessageBox.Show("Chọn công trình cho nhóm.", "Tạo nhóm Zalo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (string.IsNullOrWhiteSpace(_nameBox.Text))
        {
            MessageBox.Show("Tên nhóm không được để trống.", "Tạo nhóm Zalo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        ViewHelper.Run(() =>
        {
            CreatedGroup = AppState.Zalo.CreateGroup(p.Id, _nameBox.Text, _customerBox.Text, _phoneBox.Text);
            DialogResult = true;
        });
    }
}

/// <summary>Hộp thêm thành viên vào nhóm Zalo (S16, V2-14-2): họ tên + vai trò
/// (đúng 5 lựa chọn) + SĐT — cả 3 bắt buộc (SĐT chỉ kiểm tra không trống).</summary>
public sealed class AddZaloMemberDialog : Window
{
    public ZaloGroupMember? AddedMember { get; private set; }

    private readonly long _groupId;
    private readonly TextBox _nameBox;
    private readonly ComboBox _roleBox;
    private readonly TextBox _phoneBox;

    private static readonly ZaloMemberRole[] Roles =
    {
        ZaloMemberRole.Customer, ZaloMemberRole.Sales, ZaloMemberRole.Designer3D,
        ZaloMemberRole.ProductionSupervisor, ZaloMemberRole.Construction,
    };

    public AddZaloMemberDialog(long groupId)
    {
        _groupId = groupId;
        Title = "Thêm thành viên";
        Width = 480; Height = 380; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock { Text = "Họ tên", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        _nameBox = new TextBox { Margin = new Thickness(0, 0, 0, 12) };
        stack.Children.Add(_nameBox);
        stack.Children.Add(new TextBlock { Text = "Vai trò", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        _roleBox = new ComboBox
        {
            Margin = new Thickness(0, 0, 0, 12),
            ItemsSource = Roles.Select(r => ZaloMemberRoleNames.NameOf(r)).ToArray(),
        };
        _roleBox.SelectedIndex = 0;
        stack.Children.Add(_roleBox);
        stack.Children.Add(new TextBlock { Text = "SĐT", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        _phoneBox = new TextBox { Margin = new Thickness(0, 0, 0, 16) };
        stack.Children.Add(_phoneBox);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        var cancel = new Button { Content = "Hủy", Style = (Style)Application.Current.Resources["SecondaryButton"], IsCancel = true };
        cancel.Click += (_, _) => DialogResult = false;
        buttons.Children.Add(cancel);
        buttons.Children.Add(ViewHelper.ActionButton("Thêm", Save, primary: true));
        stack.Children.Add(buttons);
        Content = stack;
    }

    private void Save()
    {
        if (_roleBox.SelectedIndex < 0) return;
        var role = Roles[_roleBox.SelectedIndex];
        ViewHelper.Run(() =>
        {
            AddedMember = AppState.Zalo.AddMember(_groupId, _nameBox.Text, role, _phoneBox.Text);
            DialogResult = true;
        });
    }
}

/// <summary>Hộp quản lý mẫu nhắc (S16, V2-14-3): danh sách mẫu (tên + nội dung,
/// mỗi mẫu "Sửa"/"Xóa") + "+ Thêm mẫu mới" + "Khôi phục mẫu mặc định" (chỉ đưa lại
/// mẫu đang thiếu, không ghi đè mẫu đã sửa) + "Đóng".</summary>
public sealed class ManageTemplatesDialog : Window
{
    private readonly StackPanel _listPanel;

    public ManageTemplatesDialog()
    {
        Title = "Quản lý mẫu nhắc";
        Width = 640; Height = 520; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock
        {
            Text = "Mẫu nhắc dùng chung toàn app — bấm 1 mẫu trong Zalo Hub là soạn ngay tin vào nhóm đang mở.",
            FontSize = 13,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12),
        });
        _listPanel = new StackPanel();
        stack.Children.Add(new ScrollViewer { Content = _listPanel, MaxHeight = 300, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        buttons.Children.Add(ViewHelper.ActionButton("+ Thêm mẫu mới", AddNew, primary: true));
        var restore = new Button { Content = "Khôi phục mẫu mặc định", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        restore.Click += (_, _) => ViewHelper.Run(() =>
        {
            AppState.Zalo.RestoreDefaultTemplates();
            RenderList();
        });
        buttons.Children.Add(restore);
        var close = new Button { Content = "Đóng", Style = (Style)Application.Current.Resources["SecondaryButton"], IsCancel = true };
        close.Click += (_, _) => Close();
        buttons.Children.Add(close);
        stack.Children.Add(buttons);
        Content = stack;
        RenderList();
    }

    private void RenderList()
    {
        _listPanel.Children.Clear();
        foreach (var t in AppState.Zalo.ListTemplates())
        {
            var inner = new StackPanel();
            inner.Children.Add(new TextBlock { Text = t.Name, FontSize = 14, FontWeight = FontWeights.Bold });
            inner.Children.Add(new TextBlock
            {
                Text = t.Text,
                FontSize = 13,
                Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 8),
            });
            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            var edit = new Button { Content = "Sửa", Style = (Style)Application.Current.Resources["SecondaryButton"] };
            edit.Click += (_, _) =>
            {
                var dlg = new EditTemplateDialog(t) { Owner = this };
                if (dlg.ShowDialog() == true) RenderList();
            };
            var del = new Button { Content = "Xóa", Style = (Style)Application.Current.Resources["DangerTextButton"], Foreground = (SolidColorBrush)Application.Current.Resources["RedText"] };
            del.Click += (_, _) => ViewHelper.Run(() =>
            {
                AppState.Zalo.DeleteTemplate(t.Id);
                RenderList();
            });
            actions.Children.Add(edit);
            actions.Children.Add(del);
            inner.Children.Add(actions);
            _listPanel.Children.Add(new Border
            {
                Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
                BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 8),
                Child = inner,
            });
        }
    }

    private void AddNew()
    {
        var dlg = new EditTemplateDialog(null) { Owner = this };
        if (dlg.ShowDialog() == true) RenderList();
    }
}

/// <summary>Hộp thêm/sửa 1 mẫu nhắc (V2-14-3): tên ngắn (hiện trên nút) + nội dung —
/// cả 2 bắt buộc. Lưu xong đóng hộp, hộp quản lý nạp lại danh sách.</summary>
public sealed class EditTemplateDialog : Window
{
    private readonly ReminderTemplate? _existing;
    private readonly TextBox _nameBox;
    private readonly TextBox _textBox;

    public EditTemplateDialog(ReminderTemplate? existing)
    {
        _existing = existing;
        Title = existing is null ? "Thêm mẫu mới" : "Sửa mẫu";
        Width = 520; Height = 420; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock { Text = "Tên ngắn (hiện trên nút)", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        _nameBox = new TextBox { Text = existing?.Name ?? "", Margin = new Thickness(0, 0, 0, 12) };
        stack.Children.Add(_nameBox);
        stack.Children.Add(new TextBlock { Text = "Nội dung", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        _textBox = new TextBox
        {
            Text = existing?.Text ?? "",
            Margin = new Thickness(0, 0, 0, 16),
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            Height = 120,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        };
        stack.Children.Add(_textBox);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        var cancel = new Button { Content = "Hủy", Style = (Style)Application.Current.Resources["SecondaryButton"], IsCancel = true };
        cancel.Click += (_, _) => DialogResult = false;
        buttons.Children.Add(cancel);
        buttons.Children.Add(ViewHelper.ActionButton("Lưu", Save, primary: true));
        stack.Children.Add(buttons);
        Content = stack;
    }

    private void Save()
    {
        ViewHelper.Run(() =>
        {
            if (_existing is null)
                AppState.Zalo.AddTemplate(_nameBox.Text, _textBox.Text);
            else
                AppState.Zalo.UpdateTemplate(_existing.Id, _nameBox.Text, _textBox.Text);
            DialogResult = true;
        });
    }
}

/// <summary>Hộp xem trước báo cáo tiến độ (S16, V2-15, T11 — D3): khung giả điện
/// thoại rộng 320px + bong bóng chứa ĐÚNG nội dung báo cáo (13px) + tên người gửi.
/// Nút theo J11 (§A5): nút chính trước — [Sao chép để gửi] sao chép nội dung vào
/// clipboard rồi đóng (trả true để hộp soạn lưu Draft); [Sửa lại] quay về hộp soạn,
/// giữ nguyên nội dung. Focus mặc định ở "Sửa lại", Esc = Sửa lại (mẫu J11 như
/// BaselineConfirmDialog).</summary>
public sealed class PreviewReportDialog : Window
{
    private readonly string _text;

    public PreviewReportDialog(string senderName, string text)
    {
        _text = text;
        Title = "Xem trước báo cáo";
        Width = 420; Height = 640; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock
        {
            Text = "Khách sẽ nhận đúng tin nhắn này trong Zalo — kiểm tra rồi sao chép để gửi.",
            FontSize = 13,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 16),
        });
        // Khung giả điện thoại 320px.
        var phoneBody = new StackPanel();
        phoneBody.Children.Add(new TextBlock
        {
            Text = senderName,
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 8),
        });
        phoneBody.Children.Add(new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x7C, 0x3A, 0xED)),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Child = new TextBlock
            {
                Text = text,
                FontSize = 13,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
            },
        });
        stack.Children.Add(new Border
        {
            Width = 320,
            HorizontalAlignment = HorizontalAlignment.Center,
            Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
            BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(24),
            Padding = new Thickness(16),
            Child = phoneBody,
        });
        stack.Children.Add(new TextBlock
        {
            Text = "Sau khi sao chép, tin được lưu vào khung chat dạng Đã soạn — bấm \"Đánh dấu đã gửi\" sau khi đã gửi bằng Zalo.",
            FontSize = 13,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 16, 0, 16),
        });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        // J11: nút chính trước, nút phụ sau.
        buttons.Children.Add(ViewHelper.ActionButton("Sao chép để gửi", Copy, primary: true));
        var edit = new Button { Content = "Sửa lại", Style = (Style)Application.Current.Resources["SecondaryButton"], IsCancel = true };
        edit.Click += (_, _) => DialogResult = false;
        buttons.Children.Add(edit);
        stack.Children.Add(buttons);
        Content = new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        FocusManager.SetFocusedElement(this, edit);
    }

    private void Copy()
    {
        try
        {
            Clipboard.SetText(_text);
            DialogResult = true;
        }
        catch
        {
            MessageBox.Show("Không sao chép được — thử lại.", "Xem trước báo cáo", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}

/// <summary>Hộp soạn báo cáo tiến độ (S16, V2-14-2, T4; luồng D3 sửa ở V2-15,
/// T11): chọn nhóm (ComboBox, mặc định nhóm đang mở) + ô nội dung ĐÃ ĐIỀN SẴN báo
/// cáo sinh từ việc thật của công trình đó. Đổi nhóm thì điền lại nội dung theo
/// nhóm mới. "Xem trước" mở hộp xem trước thay cho lưu thẳng; chỉ sau khi bấm
/// [Sao chép để gửi] trong hộp xem trước thì tin mới được lưu vào khung chat
/// (Kind = Báo cáo tiến độ, State = Đã soạn) + 1 dòng ReminderLog rồi đóng hộp;
/// [Sửa lại] quay về hộp soạn với nội dung giữ nguyên.</summary>
public sealed class ProgressReportDialog : Window
{
    public long? SavedGroupId { get; private set; }
    private readonly List<ZaloGroupSummary> _groups;
    private readonly ComboBox _groupBox;
    private readonly TextBox _textBox;

    public ProgressReportDialog(long? initialGroupId)
    {
        Title = "Soạn Báo Cáo Tiến Độ";
        Width = 640; Height = 520; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        _groups = AppState.Zalo.ListGroups();
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock { Text = "Nhóm Zalo", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        _groupBox = new ComboBox { Margin = new Thickness(0, 0, 0, 12) };
        foreach (var g in _groups) _groupBox.Items.Add(g.Group.Name);
        _groupBox.SelectedIndex = initialGroupId is null
            ? (_groups.Count > 0 ? 0 : -1)
            : Math.Max(0, _groups.FindIndex(g => g.Group.Id == initialGroupId.Value));
        _groupBox.SelectionChanged += (_, _) => Refill();
        stack.Children.Add(_groupBox);
        stack.Children.Add(new TextBlock { Text = "Nội dung (sửa được)", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        _textBox = new TextBox
        {
            Margin = new Thickness(0, 0, 0, 16),
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            Height = 280,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        };
        stack.Children.Add(_textBox);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        // D3 (V2-15) + J11: nút chính trước — [Xem trước] mở hộp xem trước thay cho lưu thẳng.
        var preview = ViewHelper.ActionButton("Xem trước", Preview, primary: true);
        preview.IsDefault = true;
        buttons.Children.Add(preview);
        var cancel = new Button { Content = "Hủy", Style = (Style)Application.Current.Resources["SecondaryButton"], IsCancel = true };
        cancel.Click += (_, _) => DialogResult = false;
        buttons.Children.Add(cancel);
        stack.Children.Add(buttons);
        Content = stack;
        Refill();
    }

    private long? SelectedGroupId => _groupBox.SelectedIndex >= 0 && _groupBox.SelectedIndex < _groups.Count
        ? _groups[_groupBox.SelectedIndex].Group.Id
        : null;

    private void Refill()
    {
        var id = SelectedGroupId;
        _textBox.Text = id is null ? "" : AppState.Zalo.BuildProgressReport(id.Value);
    }

    /// <summary>D3: mở hộp xem trước với nội dung đang soạn. [Sao chép để gửi]
    /// trong hộp xem trước → sao chép xong mới lưu tin vào khung chat dạng Draft
    /// (để "Đánh dấu đã gửi" có đối tượng) rồi đóng hộp soạn. [Sửa lại] → ở lại
    /// hộp soạn, nội dung giữ nguyên.</summary>
    private void Preview()
    {
        var id = SelectedGroupId;
        if (id is null) return;
        if (string.IsNullOrWhiteSpace(_textBox.Text))
        {
            MessageBox.Show("Nội dung báo cáo không được để trống.", "Soạn Báo Cáo Tiến Độ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var dlg = new PreviewReportDialog(AppState.Tasks.CurrentUser.Name, _textBox.Text) { Owner = this };
        if (dlg.ShowDialog() == true)
            ViewHelper.Run(() =>
            {
                AppState.Zalo.SaveProgressReport(id.Value, _textBox.Text);
                SavedGroupId = id;
                DialogResult = true;
            });
    }
}
