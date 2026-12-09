// S16 — Zalo Hub (V2-14-2): 3 cột danh sách nhóm | khung chat | thành viên + mẫu nhắc.
// App KHÔNG gửi Zalo thật: tin chỉ được soạn sẵn (State = Đã soạn), người dùng tự gửi
// bằng Zalo của mình rồi bấm "Đánh dấu đã gửi". Không dùng chữ "Gửi" ở đâu trong Hub.
// Mẫu nhắc (T3) và Quét & Nhắc / Soạn Báo Cáo Tiến Độ (T4) đặt chỗ ở T2, hành vi làm ở ticket sau.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class ZaloView : UserControl, IRefreshable
{
    private List<ZaloGroupSummary> _groups = new();
    private long? _selectedId;

    public ZaloView()
    {
        InitializeComponent();
    }

    public void Refresh() => Refresh(null);

    /// <summary>Mở Hub, chọn sẵn nhóm selectGroupId nếu có (drill-down từ S7 / nhật ký nhắc).</summary>
    public void Refresh(long? selectGroupId)
    {
        try
        {
            _groups = AppState.Zalo.ListGroups();
            if (selectGroupId is not null && _groups.Any(g => g.Group.Id == selectGroupId.Value))
                _selectedId = selectGroupId;
            else if (_selectedId is null || _groups.All(g => g.Group.Id != _selectedId.Value))
                _selectedId = _groups.Count > 0 ? _groups[0].Group.Id : null;
            RenderGroups();
            RenderChat();
            RenderMembers();
            RenderTemplates();
            ToastLine.Visibility = Visibility.Collapsed; // toast chỉ hiện sau hành động vừa làm
            MainGrid.Visibility = Visibility.Visible;
            ToolbarGrid.Visibility = Visibility.Visible;
            LoadErrorPanel.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            // T7: tải lỗi → giữ tiêu đề màn, hiện lỗi thật, nút "Thử lại" tải lại cả màn.
            LoadErrorText.Text = ex.Message;
            MainGrid.Visibility = Visibility.Collapsed;
            ToolbarGrid.Visibility = Visibility.Collapsed;
            LoadErrorPanel.Visibility = Visibility.Visible;
        }
    }

    private void Retry_Click(object sender, RoutedEventArgs e) => Refresh();

    // T3: khối "Mẫu Nhắc việc Nhanh (1 chạm)" — các nút mẫu + chú thích trung thực
    // + nút "Quản lý mẫu...". Bấm 1 mẫu là soạn ngay tin vào nhóm đang mở.
    private void RenderTemplates()
    {
        TemplatesPanel.Children.Clear();
        var templates = AppState.Zalo.ListTemplates();
        foreach (var t in templates)
        {
            var btn = new Button
            {
                Content = t.Name,
                Style = (Style)Application.Current.Resources["SecondaryButton"],
                Margin = new Thickness(0, 0, 0, 8),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                IsEnabled = _selectedId is not null,
            };
            btn.Click += (_, _) => ViewHelper.Run(() =>
            {
                if (_selectedId is null) return;
                AppState.Zalo.UseTemplate(_selectedId.Value, t.Id);
                RenderChat();
                RenderGroups();
            });
            TemplatesPanel.Children.Add(btn);
        }
        if (templates.Count == 0)
        {
            TemplatesPanel.Children.Add(new TextBlock
            {
                Text = "Chưa có mẫu nhắc nào.",
                FontSize = 14,
                Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                Margin = new Thickness(0, 0, 0, 8),
            });
            var restore = new Button
            {
                Content = "Khôi phục mẫu mặc định",
                Style = (Style)Application.Current.Resources["SecondaryButton"],
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 8),
            };
            restore.Click += (_, _) => ViewHelper.Run(() =>
            {
                AppState.Zalo.RestoreDefaultTemplates();
                RenderTemplates();
            });
            TemplatesPanel.Children.Add(restore);
        }
        TemplatesPanel.Children.Add(new TextBlock
        {
            Text = "Kiểm tra lại nội dung trước khi gửi — số đợt/số tiền trong mẫu là chữ mặc định.",
            FontSize = 13,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8),
        });
        var manage = new Button
        {
            Content = "Quản lý mẫu...",
            Style = (Style)Application.Current.Resources["SecondaryButton"],
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        manage.Click += (_, _) =>
        {
            var dlg = new ManageTemplatesDialog { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();
            RenderTemplates();
        };
        TemplatesPanel.Children.Add(manage);
    }

    private void SelectGroup(long id)
    {
        _selectedId = id;
        RenderGroups();
        RenderChat();
        RenderMembers();
    }

    private void RenderGroups()
    {
        GroupListTitle.Text = $"Danh sách Nhóm Zalo ({_groups.Count})";
        GroupEmptyPanel.Visibility = _groups.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        GroupListPanel.Children.Clear();
        foreach (var s in _groups)
            GroupListPanel.Children.Add(GroupRow(s));
    }

    private Border GroupRow(ZaloGroupSummary s)
    {
        var nameRow = new StackPanel { Orientation = Orientation.Horizontal };
        nameRow.Children.Add(new TextBlock { Text = s.Group.Name, FontSize = 14, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
        nameRow.Children.Add(new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources["CardBorder"],
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(6, 2, 6, 2),
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = $"{s.MemberCount} TV", FontSize = 12, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] },
        });
        var body = new StackPanel();
        body.Children.Add(nameRow);
        if (s.LastMessageText is not null)
            body.Children.Add(new TextBlock
            {
                Text = Truncate(s.LastMessageText, 50),
                FontSize = 13,
                Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                Margin = new Thickness(0, 4, 0, 0),
            });
        var updatedAt = s.LastMessageAt ?? s.Group.CreatedAtUtc;
        body.Children.Add(new TextBlock
        {
            Text = $"Cập nhật: {updatedAt:dd/MM/yyyy HH:mm}",
            FontSize = 12,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            Margin = new Thickness(0, 4, 0, 0),
        });
        var selected = _selectedId == s.Group.Id;
        var row = new Border
        {
            Background = selected
                ? new SolidColorBrush(Color.FromRgb(0x2A, 0x2F, 0x3F))
                : (SolidColorBrush)Application.Current.Resources["CardBg"],
            BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 8),
            Child = body,
            Cursor = Cursors.Hand,
        };
        row.MouseLeftButtonUp += (_, _) => SelectGroup(s.Group.Id);
        return row;
    }

    private void RenderChat()
    {
        MessagesPanel.Children.Clear();
        var group = _selectedId is null ? null : _groups.FirstOrDefault(g => g.Group.Id == _selectedId.Value)?.Group;
        var hasGroup = group is not null;
        ChatGroupName.Text = group?.Name ?? "Chưa chọn nhóm";
        ChatScanToggle.Content = group is null ? "" : $"Đưa nhóm vào Quét & Nhắc: {(group.IncludeInScan ? "Bật" : "Tắt")}";
        ChatScanToggle.IsEnabled = hasGroup;
        ReportButton.IsEnabled = hasGroup;
        InputBox.IsEnabled = hasGroup;
        ComposeButton.IsEnabled = hasGroup && !string.IsNullOrWhiteSpace(InputBox.Text);
        if (!hasGroup) return;
        var messages = AppState.Zalo.ListMessages(group!.Id);
        foreach (var m in messages)
            MessagesPanel.Children.Add(MessageBubble(m));
        // T7: nhóm chưa có tin nhắn (bình thường không gặp vì tạo nhóm luôn kèm 1 tin Hệ
        // thống — phòng khi dữ liệu bị xóa tay): 1 câu, không nút.
        if (messages.Count == 0)
            MessagesPanel.Children.Add(new TextBlock
            {
                Text = "Chưa có tin nhắn — soạn tin nhắn đầu tiên hoặc bấm 1 mẫu nhắc.",
                FontSize = 14,
                Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                TextWrapping = TextWrapping.Wrap,
            });
        MessagesScroll.ScrollToEnd();
    }

    private Border MessageBubble(ZaloMessage m)
    {
        var isSystem = m.Kind == ZaloMessageKind.System;
        var header = new TextBlock
        {
            Text = $"{m.Sender} • {m.CreatedAtUtc:HH:mm}",
            FontSize = 12,
            Foreground = isSystem
                ? (SolidColorBrush)Application.Current.Resources["TextSub"]
                : Brushes.White,
            Opacity = isSystem ? 1 : 0.85,
            Margin = new Thickness(0, 0, 0, 4),
        };
        var text = new TextBlock
        {
            Text = m.Text,
            FontSize = 14,
            Foreground = isSystem ? (SolidColorBrush)Application.Current.Resources["TextMain"] : Brushes.White,
            TextWrapping = TextWrapping.Wrap,
        };
        var body = new StackPanel { Children = { header, text } };
        if (!isSystem)
        {
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            var copy = new Button { Content = "Sao chép", FontSize = 12, Style = (Style)Application.Current.Resources["SecondaryButton"] };
            copy.Click += (_, _) => CopyMessage(m);
            actions.Children.Add(copy);
            if (m.State == ZaloMessageState.Draft)
            {
                var mark = new Button { Content = "Đánh dấu đã gửi", FontSize = 12, Style = (Style)Application.Current.Resources["SecondaryButton"] };
                mark.Click += (_, _) => ViewHelper.Run(() => { AppState.Zalo.MarkMessageSent(m.Id); RenderChat(); });
                actions.Children.Add(mark);
            }
            else
            {
                actions.Children.Add(new TextBlock
                {
                    Text = "✓ Đã gửi bằng Zalo",
                    FontSize = 12,
                    Foreground = (SolidColorBrush)Application.Current.Resources["Green"],
                    VerticalAlignment = VerticalAlignment.Center,
                });
            }
            body.Children.Add(actions);
        }
        return new Border
        {
            Background = isSystem
                ? (SolidColorBrush)Application.Current.Resources["CardBg"]
                : new SolidColorBrush(Color.FromRgb(0x7C, 0x3A, 0xED)),
            BorderBrush = isSystem ? (SolidColorBrush)Application.Current.Resources["CardBorder"] : null,
            BorderThickness = isSystem ? new Thickness(1) : new Thickness(0),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 8),
            MaxWidth = 380,
            HorizontalAlignment = isSystem ? HorizontalAlignment.Left : HorizontalAlignment.Right,
            Child = body,
        };
    }

    private void CopyMessage(ZaloMessage m)
    {
        try { Clipboard.SetText(m.Text); }
        catch { MessageBox.Show("Không sao chép được — thử lại.", "Zalo Hub", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void RenderMembers()
    {
        var group = _selectedId is null ? null : _groups.FirstOrDefault(g => g.Group.Id == _selectedId.Value)?.Group;
        var members = group is null ? new List<ZaloGroupMember>() : AppState.Zalo.ListMembers(group.Id);
        MemberTitle.Text = $"Thành viên Nhóm ({members.Count})";
        AddMemberButton.IsEnabled = group is not null;
        MembersPanel.Children.Clear();
        foreach (var m in members)
            MembersPanel.Children.Add(MemberRow(m));
        // T3: khối "Mẫu Nhắc việc Nhanh (1 chạm)" điền vào TemplatesPanel.
    }

    private Border MemberRow(ZaloGroupMember m)
    {
        var left = new StackPanel();
        left.Children.Add(new TextBlock { Text = m.Name, FontSize = 14, FontWeight = FontWeights.Bold });
        left.Children.Add(new TextBlock
        {
            Text = $"{ZaloMemberRoleNames.NameOf(m.Role)} • {m.Phone}",
            FontSize = 13,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            Margin = new Thickness(0, 2, 0, 0),
        });
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(left);
        var del = new Button { Content = "Xóa", Style = (Style)Application.Current.Resources["DangerTextButton"], Foreground = (SolidColorBrush)Application.Current.Resources["RedText"] };
        del.Click += (_, _) => ViewHelper.Run(() => { AppState.Zalo.RemoveMember(m.Id); RenderMembers(); RenderGroups(); });
        Grid.SetColumn(del, 1);
        grid.Children.Add(del);
        return new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
            BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 8),
            Child = grid,
        };
    }

    private void CreateGroup_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new CreateZaloGroupDialog { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() == true && dlg.CreatedGroup is not null)
            Refresh(dlg.CreatedGroup.Id);
    }

    private void AddMember_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedId is null) return;
        var dlg = new AddZaloMemberDialog(_selectedId.Value) { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() == true && dlg.AddedMember is not null)
        {
            RenderMembers();
            RenderGroups();
            RenderChat(); // tin Hệ thống "Đã thêm ..." xuất hiện trong khung chat
        }
    }

    private void InputBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        InputPlaceholder.Visibility = string.IsNullOrWhiteSpace(InputBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        ComposeButton.IsEnabled = _selectedId is not null && !string.IsNullOrWhiteSpace(InputBox.Text);
    }

    private void InputBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Compose();
    }

    private void ComposeButton_Click(object sender, RoutedEventArgs e) => Compose();

    private void Compose()
    {
        if (_selectedId is null || string.IsNullOrWhiteSpace(InputBox.Text)) return;
        var text = InputBox.Text;
        ViewHelper.Run(() =>
        {
            AppState.Zalo.ComposeMessage(_selectedId.Value, AppState.Tasks.CurrentUser.Name, text, ZaloMessageKind.Manual);
            InputBox.Text = "";
            RenderChat();
            RenderGroups();
        });
    }

    // T4: quét việc quá hạn rồi soạn nháp nhắc — tóm tắt hiện bằng dòng xanh trong
    // khung chat (quy tắc toast thành công của Giám đốc), không dùng MessageBox.
    private void Scan_Click(object sender, RoutedEventArgs e)
    {
        ViewHelper.Run(() =>
        {
            var result = AppState.Zalo.ScanOverdue();
            Refresh();
            ShowToast(result.DraftsCreated == 0
                ? "Không có đầu việc nào quá hạn cần nhắc."
                : $"Đã soạn {result.DraftsCreated} bản nháp nhắc cho {result.GroupsTouched} nhóm — mở từng nhóm để sao chép và tự gửi bằng Zalo.");
        });
    }

    // T4: bật/tắt "Đưa nhóm vào Quét & Nhắc" của nhóm đang mở (quyết 8).
    private void ScanToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedId is null) return;
        ViewHelper.Run(() =>
        {
            var group = AppState.Zalo.GetGroup(_selectedId.Value);
            if (group is null) return;
            AppState.Zalo.SetIncludeInScan(group.Id, !group.IncludeInScan);
            Refresh(_selectedId);
        });
    }

    // T4: soạn báo cáo tiến độ từ việc thật của công trình — hộp thoại điền sẵn,
    // lưu xong chọn đúng nhóm vừa lưu + hiện dòng xanh.
    private void Report_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedId is null) return;
        var dlg = new ProgressReportDialog(_selectedId) { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() == true && dlg.SavedGroupId is not null)
        {
            Refresh(dlg.SavedGroupId);
            ShowToast("Đã soạn báo cáo vào nhóm — sao chép rồi tự gửi bằng Zalo.");
        }
    }

    private void ShowToast(string text)
    {
        ToastLine.Text = text;
        ToastLine.Visibility = Visibility.Visible;
    }

    private static string Truncate(string s, int max) =>
        s.Length <= max ? s : s[..max] + "…";
}
