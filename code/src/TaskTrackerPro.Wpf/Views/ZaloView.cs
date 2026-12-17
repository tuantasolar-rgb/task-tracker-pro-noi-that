using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R14 — S16 Zalo Hub (spec V2.1 §C-S16, kế hoạch §2.17): 3 cột 4/5/3
/// (nhóm · khung chat · thành viên); tầng MIỄN PHÍ — soạn + sao chép tay,
/// KHÔNG tự gửi, KHÔNG tự tạo nhóm khi ký HĐ (K8). Tên nhóm chuẩn Q-Z3
/// (nhóm cũ hiện nút [Đổi tên]); 5 mẫu Q-Z5 (placeholder tự điền, thiếu dữ
/// liệu → để trống + tô vàng, không gửi tin còn {...}); mẫu 5 cuối ngày Q-T3;
/// phân quyền thành viên Q-Z4 (KTS 3D ẩn khỏi danh sách chọn; Khách hàng chỉ xem).
/// R6 17:30: khi có thông báo báo cáo cuối ngày hôm nay thì mở màn là soạn sẵn
/// mẫu 5 đủ 5 mục qua ComposeEndOfDayReport cho nhóm đầu tiên còn bật quét
/// (engine R8 mở S16; xem <see cref="OpenEndOfDayReport"/>).
/// SPEC-N7 (việc 129): ô tìm trong khung chat + ô lọc thành viên + toggle quét
/// &amp; nhắc theo từng nhóm (mặc định BẬT).
/// Nối vào MainWindow.Show ở R18 (ZaloScreen, thay PlaceholderView tạm).
/// </summary>
public sealed class ZaloView : UserControl
{
    private readonly AppDb _db;
    private readonly Func<User> _currentUser;
    private readonly ZaloService _svc;
    private readonly TaskService _tasks;

    private ZaloGroup? _selectedGroup;
    private ReminderTemplate? _selectedTemplate;
    private ZaloMessage? _currentDraft;

    private readonly ListBox _groupList = new();
    private readonly Button _renameButton = new() { Content = "Đổi tên", Visibility = Visibility.Collapsed };
    private readonly Button _createGroupButton = new() { Content = "+ Tạo nhóm Zalo" };
    private readonly StackPanel _createPanel = new() { Visibility = Visibility.Collapsed };
    private readonly ComboBox _projectBox = new();
    private readonly TextBox _groupNameBox = new();
    private readonly TextBlock _customerWarning = new() { FontSize = 13, Visibility = Visibility.Collapsed };
    private readonly WrapPanel _templateButtons = new();
    private readonly RichTextBox _preview = new() { IsReadOnly = true, MinHeight = 120 };
    // R18e (việc 128, vòng N10+L08): ô soạn tin gắn Tag cố định "ZaloComposeBox"
    // để check R18e tìm ô theo Tag thay vì tìm theo MinHeight ≥ 400 (vòng
    // Wiring+G viết check theo Tag này; giữ nguyên MinHeight 400).
    private readonly TextBox _editor = new()
    {
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        MinHeight = 400,
        Tag = "ZaloComposeBox",
    };
    private readonly TextBlock _missingWarning = new()
    {
        FontSize = 13,
        TextWrapping = TextWrapping.Wrap,
        Visibility = Visibility.Collapsed,
        // STD-N13: nền cảnh báo theo token theme (dark: vàng hổ phách mờ),
        // không dùng màu vàng hard-code.
        Background = TaskCard.Brush("ChipYellowBg", "#FFFBEB"),
        Padding = new Thickness(8, 4, 8, 4),
    };
    private readonly TextBlock _errorText = new()
    {
        FontSize = 13,
        TextWrapping = TextWrapping.Wrap,
        Visibility = Visibility.Collapsed,
        // STD-N13: chữ lỗi theo token theme, như các view khác.
        Foreground = TaskCard.Brush("RedText", "#DC2626"),
    };
    private readonly Button _copyButton = new() { Content = "Sao chép" };
    // L-02: nút chính khi đã có nhóm — chỉ hiện khi đã có nhóm (xem RefreshPrimaryButtons).
    private readonly Button _reportButton = new() { Content = "Soạn Báo Cáo Tiến Độ", Visibility = Visibility.Collapsed };
    private readonly Button _saveDraftButton = new() { Content = "Lưu nháp" };
    // Bổ sung (c) việc 128: "Đánh dấu đã gửi" là TextButton 32px 13px (kế hoạch §2.17).
    private readonly Button _markSentButton = new() { Content = "Đánh dấu đã gửi", FontSize = 13 };
    private readonly ListBox _messageList = new() { Tag = "ZaloMessageList" };
    private readonly ListBox _memberList = new() { Tag = "ZaloMemberList" };
    // SPEC-N7: ô tìm chat + ô lọc thành viên (32px) + toggle quét theo nhóm đang mở.
    private readonly TextBox _chatSearchBox = new() { Height = 32, FontSize = 13, Tag = "ZaloChatSearchBox" };
    private readonly TextBlock _chatSearchPlaceholder = new()
    {
        Text = "Tìm trong đoạn chat…",
        FontSize = 13,
        IsHitTestVisible = false,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly TextBox _memberSearchBox = new() { Height = 32, FontSize = 13, Tag = "ZaloMemberSearchBox" };
    private readonly TextBlock _memberSearchPlaceholder = new()
    {
        Text = "Lọc thành viên theo tên…",
        FontSize = 13,
        IsHitTestVisible = false,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly ToggleButton _scanToggle = new()
    {
        Height = 32,
        FontSize = 13,
        Content = "Bật quét & nhắc",
        IsEnabled = false,
        HorizontalAlignment = HorizontalAlignment.Left,
    };
    private string _chatSearch = "";
    private string _memberSearch = "";
    private readonly TextBox _memberNameBox = new();
    private readonly ComboBox _memberRoleBox = new();
    private readonly Button _addMemberButton = new() { Content = "+ Thêm thành viên" };
    private readonly Button _removeMemberButton = new() { Content = "Xóa thành viên", IsEnabled = false };

    public ZaloView(AppDb db, Func<User> currentUser)
    {
        _db = db;
        _currentUser = currentUser;
        _svc = new ZaloService(db);
        _tasks = new TaskService(db);
        Background = TaskCard.Brush("AppBg", "#F8FAFC");

        var root = new Grid { Margin = new Thickness(24) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.Children.Add(new TextBlock
        {
            Text = "Zalo Hub",
            FontSize = 22,
            FontWeight = FontWeights.Bold,
        });
        var desc = new TextBlock
        {
            Text = "Soạn tin nhắn Zalo cho khách hàng — soạn + sao chép tay, không tự gửi.",
            FontSize = 13,
            Margin = new Thickness(0, 4, 0, 0),
        };
        desc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        Grid.SetRow(desc, 1);
        root.Children.Add(desc);

        var cols = new Grid { Margin = new Thickness(0, 16, 0, 0) };
        cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4, GridUnitType.Star) });
        cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5, GridUnitType.Star) });
        cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
        cols.Children.Add(BuildGroupColumn());
        cols.Children.Add(BuildChatColumn());
        cols.Children.Add(BuildMemberColumn());
        Grid.SetColumn(cols.Children[1], 1);
        Grid.SetColumn(cols.Children[2], 2);
        Grid.SetRow(cols, 2);
        root.Children.Add(cols);
        Content = root;

        RefreshGroups();
        RefreshTemplates();
        // R6: có nhắc cuối ngày hôm nay → mở màn là soạn sẵn mẫu 5 (Q-Z6).
        if (new NotificationService(_db).HasToday(NotificationKind.EndOfDayReport, null))
            OpenEndOfDayReport();
    }

    /// <summary>R6 wiring + bổ sung (b) việc 129: chọn nhóm đầu tiên còn bật quét +
    /// soạn sẵn mẫu 5 đủ 5 mục qua <see cref="ComposeReport"/> (ComposeEndOfDayReport),
    /// thay cho Compose(template5) cũ (để trống mục 2/3/5). Mọi nhóm đã tắt quét thì
    /// không soạn cho nhóm nào (R6 cũng không bắn nhắc — xem NotificationEngine).</summary>
    public void OpenEndOfDayReport()
    {
        var group = ZaloService.FirstIncludedGroup(_svc.ListGroups(_currentUser()));
        if (group is null) return;
        SelectGroup(group);
        ComposeReport();
    }

    /// <summary>Mẫu 5 "Báo cáo tiến độ cuối ngày" (Slug <c>bao-cao-cuoi-ngay</c>,
    /// xem <see cref="ZaloDefaults.EndOfDaySlug"/>) — dùng chung
    /// cho R6 17:30 (<see cref="OpenEndOfDayReport"/>) và nút chính L-02 (chỉ để
    /// ghi <c>_selectedTemplate</c> khi lưu nháp; nội dung soạn qua
    /// <see cref="ZaloService.ComposeEndOfDayReport"/>).</summary>
    private ReminderTemplate? EndOfDayTemplate() =>
        _svc.ListTemplates(_currentUser()).FirstOrDefault(t => t.Slug == ZaloDefaults.EndOfDaySlug);

    /// <summary>L-02 + bổ sung (b) việc 128: nút chính gọi
    /// <see cref="ZaloService.ComposeEndOfDayReport"/> — điền đủ 5 mục (mục 4
    /// để trống cho người dùng điền tay), thay cho Compose(template5) cũ
    /// (chỉ điền placeholder chung, mục 2/3/5 để trống). 'Đã có nhóm' = DB có
    /// ≥1 nhóm — giữ nguyên, không sửa (xem RefreshPrimaryButtons).</summary>
    private void ComposeReport()
    {
        var group = _selectedGroup;
        if (group is null)
        {
            ShowError("Chọn nhóm trước khi soạn tin.");
            return;
        }
        // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
        _selectedTemplate = EndOfDayTemplate();
        var filled = ViewServiceCall.Run(() => _svc.ComposeEndOfDayReport(_currentUser(), group.Id,
            DateOnly.FromDateTime(DateTime.Now)), ShowError);
        if (filled is null) return;
        ShowFilled(filled);
        ClearError();
    }

    /// <summary>L-02 (§H #2: đúng 1 nút chính mỗi trạng thái): panel tạo nhóm mở →
    /// chỉ "Lưu nhóm" là Primary; chưa có nhóm → "+ Tạo nhóm Zalo"; đã có nhóm →
    /// "Soạn Báo Cáo Tiến Độ". Nút chính còn lại hạ xuống Secondary (vẫn bấm được).</summary>
    private void RefreshPrimaryButtons()
    {
        var hasGroups = _groupList.Items.Count > 0;
        var panelOpen = _createPanel.Visibility == Visibility.Visible;
        _reportButton.Visibility = hasGroups ? Visibility.Visible : Visibility.Collapsed;
        _reportButton.Style = panelOpen
            ? TaskCard.TryStyle("SecondaryButton")
            : TaskCard.TryStyle("PrimaryButton");
        _createGroupButton.Style = panelOpen || hasGroups
            ? TaskCard.TryStyle("SecondaryButton")
            : TaskCard.TryStyle("PrimaryButton");
    }

    private void ToggleCreatePanel()
    {
        _createPanel.Visibility = _createPanel.Visibility == Visibility.Visible
            ? Visibility.Collapsed
            : Visibility.Visible;
        RefreshPrimaryButtons();
    }

    private StackPanel BuildGroupColumn()
    {
        var col = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        col.Children.Add(new TextBlock { Text = "Nhóm Zalo", FontSize = 16, FontWeight = FontWeights.Bold });
        _groupList.Margin = new Thickness(0, 8, 0, 8);
        _groupList.SelectionChanged += (_, _) =>
        {
            if (_groupList.SelectedItem is ListBoxItem item && item.Tag is ZaloGroup g) SelectGroup(g);
        };
        col.Children.Add(_groupList);
        _renameButton.Style = TaskCard.TryStyle("TextButton");
        _renameButton.Margin = new Thickness(0, 0, 0, 8);
        _renameButton.Click += (_, _) => RenameSelectedGroup();
        col.Children.Add(_renameButton);
        _createGroupButton.Style = TaskCard.TryStyle("PrimaryButton");
        _createGroupButton.Click += (_, _) => ToggleCreatePanel();
        col.Children.Add(_createGroupButton);
        BuildCreatePanel();
        col.Children.Add(_createPanel);
        return col;
    }

    private void BuildCreatePanel()
    {
        _createPanel.Margin = new Thickness(0, 12, 0, 0);
        _createPanel.Children.Add(new TextBlock { Text = "Dự án", FontSize = 13 });
        _projectBox.Margin = new Thickness(0, 4, 0, 8);
        _projectBox.DisplayMemberPath = "Name";
        foreach (var p in _tasks.ListProjects()) _projectBox.Items.Add(p);
        _projectBox.SelectionChanged += (_, _) => FillStandardName();
        _createPanel.Children.Add(_projectBox);
        _createPanel.Children.Add(new TextBlock { Text = "Tên nhóm", FontSize = 13 });
        _groupNameBox.Margin = new Thickness(0, 4, 0, 8);
        _createPanel.Children.Add(_groupNameBox);
        _customerWarning.Foreground = TaskCard.Brush("YellowText", "#B45309");
        _customerWarning.TextWrapping = TextWrapping.Wrap;
        _createPanel.Children.Add(_customerWarning);
        var save = new Button { Content = "Lưu nhóm", Style = TaskCard.TryStyle("PrimaryButton") };
        save.Click += (_, _) => SaveNewGroup();
        _createPanel.Children.Add(save);
    }

    private void FillStandardName()
    {
        if (_projectBox.SelectedItem is not Project p) return;
        _groupNameBox.Text = ZaloService.StandardGroupName(p.Name, p.Customer, DateTime.Now.Year);
        var warn = ZaloService.MissingCustomerWarning(p.Customer);
        _customerWarning.Text = warn ?? "";
        _customerWarning.Visibility = warn is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void SaveNewGroup()
    {
        if (_projectBox.SelectedItem is not Project p)
        {
            ShowError("Chọn dự án trước khi tạo nhóm.");
            return;
        }
        // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
        var g = ViewServiceCall.Run(
            () => _svc.CreateGroup(_currentUser(), p.Id, _groupNameBox.Text, p.Customer, ""), ShowError);
        if (g is null) return;
        ClearError();
        _createPanel.Visibility = Visibility.Collapsed;
        RefreshGroups();
        SelectGroup(g);
    }

    private void RenameSelectedGroup()
    {
        var group = _selectedGroup;
        if (group is null) return;
        var owner = Window.GetWindow(this);
        if (owner is null) return;
        var standard = ZaloService.StandardGroupName(
            _tasks.GetProject(group.ProjectId)?.Name ?? "",
            group.CustomerName, DateTime.Now.Year);
        var name = PromptDialog.Show(owner, "Đổi tên nhóm", "Tên nhóm mới (đúng chuẩn):", standard);
        if (string.IsNullOrWhiteSpace(name)) return;
        // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
        var renamed = ViewServiceCall.Run(
            () => _svc.RenameGroup(_currentUser(), group.Id, name), ShowError);
        if (renamed is null) return;
        ClearError();
        RefreshGroups();
        SelectGroup(renamed);
    }

    private StackPanel BuildChatColumn()
    {
        var col = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        col.Children.Add(new TextBlock { Text = "Soạn tin", FontSize = 16, FontWeight = FontWeights.Bold });
        var hint = new TextBlock
        {
            Text = "Placeholder {…} tự điền từ dữ liệu dự án — kiểm tra lại trước khi gửi.",
            FontSize = 13,
            Margin = new Thickness(0, 4, 0, 8),
        };
        hint.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        col.Children.Add(hint);
        // SPEC-N7: toggle quét & nhắc theo nhóm đang mở — nhãn ghi rõ nghĩa,
        // không dùng chữ "tự động"; mặc định BẬT (khớp hành vi quét hiện tại).
        _scanToggle.Margin = new Thickness(0, 0, 0, 8);
        _scanToggle.Click += (_, _) => ToggleScan();
        col.Children.Add(_scanToggle);
        _templateButtons.Margin = new Thickness(0, 0, 0, 8);
        col.Children.Add(_templateButtons);
        col.Children.Add(new TextBlock { Text = "Tin đã soạn (chỗ trống tô vàng):", FontSize = 13 });
        _preview.Margin = new Thickness(0, 4, 0, 8);
        col.Children.Add(_preview);
        _missingWarning.Margin = new Thickness(0, 0, 0, 8);
        col.Children.Add(_missingWarning);
        col.Children.Add(new TextBlock { Text = "Sửa tin trước khi sao chép:", FontSize = 13 });
        _editor.Margin = new Thickness(0, 4, 0, 8);
        col.Children.Add(_editor);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        // L-02: "Sao chép" là TextButton 32px 13px (kế hoạch §2.17), không phải nút chính.
        _copyButton.Style = TaskCard.TryStyle("TextButton");
        _copyButton.Height = 32;
        _copyButton.FontSize = 13;
        _copyButton.Margin = new Thickness(0, 0, 8, 0);
        _copyButton.Click += (_, _) => CopyEditor();
        _reportButton.Style = TaskCard.TryStyle("PrimaryButton");
        _reportButton.Margin = new Thickness(0, 0, 8, 0);
        _reportButton.Click += (_, _) => ComposeReport();
        _saveDraftButton.Style = TaskCard.TryStyle("CompactButton");
        _saveDraftButton.Margin = new Thickness(0, 0, 8, 0);
        _saveDraftButton.Click += (_, _) => SaveDraft();
        _markSentButton.Style = TaskCard.TryStyle("TextButton");
        _markSentButton.Click += (_, _) => MarkSent();
        buttons.Children.Add(_reportButton);
        buttons.Children.Add(_copyButton);
        buttons.Children.Add(_saveDraftButton);
        buttons.Children.Add(_markSentButton);
        col.Children.Add(buttons);
        _errorText.Margin = new Thickness(0, 8, 0, 0);
        col.Children.Add(_errorText);
        var restore = new Button
        {
            Content = "Khôi phục mẫu mặc định",
            Style = TaskCard.TryStyle("TextButton"),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 8, 0, 0),
        };
        restore.Click += (_, _) =>
        {
            // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
            if (!ViewServiceCall.Run(() => _svc.RestoreDefaultTemplates(_currentUser()), ShowError)) return;
            ClearError();
            RefreshTemplates();
        };
        col.Children.Add(restore);
        // SPEC-N7: ô tìm trong khung chat (32px, lọc theo nội dung hoặc tên người gửi).
        var chatSearchGrid = new Grid { Margin = new Thickness(0, 12, 0, 4) };
        chatSearchGrid.Children.Add(_chatSearchBox);
        _chatSearchPlaceholder.Margin = new Thickness(8, 0, 0, 0);
        _chatSearchPlaceholder.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        chatSearchGrid.Children.Add(_chatSearchPlaceholder);
        _chatSearchBox.TextChanged += (_, _) =>
        {
            _chatSearch = _chatSearchBox.Text;
            _chatSearchPlaceholder.Visibility = string.IsNullOrEmpty(_chatSearchBox.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
            RefreshMessages();
        };
        col.Children.Add(chatSearchGrid);
        col.Children.Add(new TextBlock { Text = "Tin đã lưu:", FontSize = 13, Margin = new Thickness(0, 0, 0, 4) });
        _messageList.SelectionChanged += (_, _) =>
        {
            if (_messageList.SelectedItem is ListBoxItem item && item.Tag is ZaloMessage m)
            {
                _currentDraft = m;
                _editor.Text = m.Text;
                RenderPreview(new FilledMessage(m.Text, Array.Empty<string>(),
                    new[] { (m.Text, false) }));
            }
        };
        col.Children.Add(_messageList);
        return col;
    }

    private StackPanel BuildMemberColumn()
    {
        var col = new StackPanel();
        col.Children.Add(new TextBlock { Text = "Thành viên", FontSize = 16, FontWeight = FontWeights.Bold });
        // SPEC-N7: ô lọc thành viên theo tên (32px).
        var memberSearchGrid = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        memberSearchGrid.Children.Add(_memberSearchBox);
        _memberSearchPlaceholder.Margin = new Thickness(8, 0, 0, 0);
        _memberSearchPlaceholder.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        memberSearchGrid.Children.Add(_memberSearchPlaceholder);
        _memberSearchBox.TextChanged += (_, _) =>
        {
            _memberSearch = _memberSearchBox.Text;
            _memberSearchPlaceholder.Visibility = string.IsNullOrEmpty(_memberSearchBox.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
            RefreshMembers();
        };
        col.Children.Add(memberSearchGrid);
        _memberList.Margin = new Thickness(0, 8, 0, 8);
        _memberList.SelectionChanged += (_, _) => RefreshRemoveButton();
        col.Children.Add(_memberList);
        col.Children.Add(new TextBlock { Text = "Tên", FontSize = 13 });
        _memberNameBox.Margin = new Thickness(0, 4, 0, 8);
        col.Children.Add(_memberNameBox);
        col.Children.Add(new TextBlock { Text = "Vai trò", FontSize = 13 });
        _memberRoleBox.Margin = new Thickness(0, 4, 0, 8);
        foreach (var r in ZaloService.SelectableRoles())
            _memberRoleBox.Items.Add(ZaloMemberRoleNames.NameOf(r));
        _memberRoleBox.SelectedIndex = 0;
        col.Children.Add(_memberRoleBox);
        // L-02: "+ Thêm thành viên" là nút phụ trong cột thành viên — Secondary, không Primary.
        _addMemberButton.Style = TaskCard.TryStyle("SecondaryButton");
        _addMemberButton.Click += (_, _) => AddMember();
        col.Children.Add(_addMemberButton);
        _removeMemberButton.Style = TaskCard.TryStyle("TextButton");
        _removeMemberButton.Margin = new Thickness(0, 8, 0, 0);
        _removeMemberButton.Click += (_, _) => RemoveSelectedMember();
        col.Children.Add(_removeMemberButton);
        return col;
    }

    private void AddMember()
    {
        var group = _selectedGroup;
        if (group is null)
        {
            ShowError("Chọn nhóm trước khi thêm thành viên.");
            return;
        }
        var role = ZaloService.RoleFromDisplayName(_memberRoleBox.SelectedItem as string);
        if (role is null)
        {
            ShowError("Chọn vai trò cho thành viên.");
            return;
        }
        // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
        // AddMember trả ZaloGroupMember nên dùng statement-lambda để chọn overload Run(Action, ...).
        if (!ViewServiceCall.Run(
            () => { _svc.AddMember(_currentUser(), group.Id, _memberNameBox.Text, role.Value, ""); }, ShowError))
            return;
        ClearError();
        _memberNameBox.Text = "";
        RefreshMembers();
    }

    private void RemoveSelectedMember()
    {
        if (_memberList.SelectedItem is not ListBoxItem item || item.Tag is not ZaloGroupMember m) return;
        if (m.Role == ZaloMemberRole.Customer) return; // Khách hàng chỉ xem, không sửa.
        // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
        if (!ViewServiceCall.Run(() => _svc.RemoveMember(_currentUser(), m.Id), ShowError)) return;
        ClearError();
        RefreshMembers();
    }

    private void RefreshRemoveButton()
    {
        if (_memberList.SelectedItem is ListBoxItem item && item.Tag is ZaloGroupMember m)
            _removeMemberButton.IsEnabled = m.Role != ZaloMemberRole.Customer;
        else
            _removeMemberButton.IsEnabled = false;
    }

    private void SelectGroup(ZaloGroup g)
    {
        _selectedGroup = g;
        _currentDraft = null;
        _selectedTemplate = null;
        _editor.Text = "";
        RenderPreview(new FilledMessage("", Array.Empty<string>(), Array.Empty<(string, bool)>()));
        _missingWarning.Visibility = Visibility.Collapsed;
        // Nhóm cũ không đúng chuẩn → hiện nút [Đổi tên].
        _renameButton.Visibility = ZaloService.NeedsRename(g.Name) ? Visibility.Visible : Visibility.Collapsed;
        RefreshScanToggle();
        foreach (var item in _groupList.Items.OfType<ListBoxItem>())
            item.IsSelected = item.Tag is ZaloGroup gg && gg.Id == g.Id;
        RefreshMembers();
        RefreshMessages();
    }

    /// <summary>SPEC-N7: toggle hiện đúng trạng thái nhóm đang mở — nhãn ghi rõ nghĩa,
    /// không dùng chữ "tự động"; chưa chọn nhóm thì tắt nút.</summary>
    private void RefreshScanToggle()
    {
        var g = _selectedGroup;
        _scanToggle.IsChecked = g?.IncludeInScan ?? false;
        _scanToggle.Content = g is null
            ? "Bật quét & nhắc"
            : g.IncludeInScan ? "Đã bật quét & nhắc" : "Bật quét & nhắc";
        _scanToggle.IsEnabled = g is not null;
    }

    /// <summary>SPEC-N7: bật/tắt quét &amp; nhắc của nhóm đang mở — trạng thái mới đọc
    /// lại từ DB (không tin IsChecked của nút: Click chạy sau khi IsChecked đổi).</summary>
    private void ToggleScan()
    {
        var group = _selectedGroup;
        if (group is null) return;
        // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
        if (!ViewServiceCall.Run(
            () => _svc.SetIncludeInScan(_currentUser(), group.Id, !group.IncludeInScan), ShowError))
            return;
        ClearError();
        var fresh = ViewServiceCall.Run(() => _svc.GetGroup(_currentUser(), group.Id), ShowError);
        if (fresh is not null) _selectedGroup = fresh;
        RefreshScanToggle();
    }

    private void Compose(ReminderTemplate template)
    {
        var group = _selectedGroup;
        if (group is null)
        {
            ShowError("Chọn nhóm trước khi soạn tin.");
            return;
        }
        // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
        _selectedTemplate = template;
        var filled = ViewServiceCall.Run(() => _svc.ComposeFromTemplate(_currentUser(), group.Id, template.Id,
            DateOnly.FromDateTime(DateTime.Now)), ShowError);
        if (filled is null) return;
        ShowFilled(filled);
        ClearError();
    }

    private void ShowFilled(FilledMessage filled)
    {
        _editor.Text = filled.Text;
        RenderPreview(filled);
        if (filled.MissingPlaceholders.Count == 0)
        {
            _missingWarning.Visibility = Visibility.Collapsed;
        }
        else
        {
            _missingWarning.Text = "Chưa có dữ liệu (để trống, tô vàng): "
                + string.Join(", ", filled.MissingPlaceholders)
                + " — điền tay trước khi sao chép.";
            _missingWarning.Visibility = Visibility.Visible;
        }
    }

    private void RenderPreview(FilledMessage filled)
    {
        var doc = new FlowDocument();
        var para = new Paragraph();
        foreach (var (text, isMissing) in filled.Segments)
        {
            if (text.Length == 0) continue;
            var run = new Run(text);
            // STD-N13: chỗ trống tô vàng theo token theme, như chip vàng các view khác.
            if (isMissing) run.Background = TaskCard.Brush("ChipYellowBg", "#FFFBEB");
            para.Inlines.Add(run);
        }
        doc.Blocks.Add(para);
        _preview.Document = doc;
    }

    private void CopyEditor()
    {
        if (ZaloService.ContainsUnresolvedPlaceholder(_editor.Text))
        {
            ShowError("Tin còn placeholder {…} chưa điền — điền đủ trước khi sao chép.");
            return;
        }
        try
        {
            Clipboard.SetText(_editor.Text);
            ClearError();
        }
        catch (Exception ex)
        {
            ShowError("Không sao chép được: " + ex.Message);
        }
    }

    private void SaveDraft()
    {
        var group = _selectedGroup;
        if (group is null)
        {
            ShowError("Chọn nhóm trước khi lưu nháp.");
            return;
        }
        // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
        // Việc 130, vòng W1 (STD-G3): SaveDraft không còn nhận templateId.
        var draft = ViewServiceCall.Run(() => _svc.SaveDraft(_currentUser(), group.Id, _editor.Text,
            _selectedTemplate is null ? ZaloMessageKind.Manual : ZaloMessageKind.Template), ShowError);
        if (draft is null) return;
        _currentDraft = draft;
        ClearError();
        RefreshMessages();
    }

    private void MarkSent()
    {
        var draft = _currentDraft;
        if (draft is null)
        {
            ShowError("Chưa có tin nháp — bấm [Lưu nháp] trước.");
            return;
        }
        // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
        var sent = ViewServiceCall.Run(() => _svc.MarkSent(_currentUser(), draft.Id), ShowError);
        if (sent is null) return;
        _currentDraft = sent;
        ClearError();
        RefreshMessages();
    }

    private void RefreshGroups()
    {
        _groupList.Items.Clear();
        foreach (var g in _svc.ListGroups(_currentUser()))
        {
            _groupList.Items.Add(new ListBoxItem
            {
                Content = g.Name + (ZaloService.NeedsRename(g.Name) ? " (chưa đúng chuẩn)" : ""),
                Tag = g,
            });
        }
        if (_selectedGroup is not null)
        {
            var still = _svc.GetGroup(_currentUser(), _selectedGroup.Id);
            if (still is not null) _selectedGroup = still;
        }
        RefreshPrimaryButtons();
    }

    private void RefreshTemplates()
    {
        _templateButtons.Children.Clear();
        foreach (var t in _svc.ListTemplates(_currentUser()))
        {
            var b = new Button
            {
                Content = t.Name,
                Style = TaskCard.TryStyle("CompactButton"),
                Margin = new Thickness(0, 0, 8, 8),
            };
            b.Click += (_, _) => Compose(t);
            _templateButtons.Children.Add(b);
        }
    }

    private void RefreshMembers()
    {
        _memberList.Items.Clear();
        if (_selectedGroup is null) return;
        // SPEC-N7: lọc thành viên theo tên (ô lọc ở cột phải).
        foreach (var m in ZaloService.FilterMembers(_svc.ListMembers(_currentUser(), _selectedGroup.Id), _memberSearch))
        {
            var suffix = m.Role == ZaloMemberRole.Customer ? " (chỉ xem)" : "";
            _memberList.Items.Add(new ListBoxItem
            {
                Content = $"{m.Name} — {ZaloMemberRoleNames.NameOf(m.Role)}{suffix}",
                Tag = m,
            });
        }
        RefreshRemoveButton();
    }

    private void RefreshMessages()
    {
        _messageList.Items.Clear();
        if (_selectedGroup is null) return;
        // SPEC-N7: lọc tin nhắn theo nội dung hoặc tên người gửi (ô tìm trong khung chat).
        var shown = ZaloService.FilterMessages(_svc.ListMessages(_currentUser(), _selectedGroup.Id), _chatSearch);
        foreach (var m in shown)
        {
            var state = m.State == ZaloMessageState.Sent ? "Đã gửi" : "Nháp";
            _messageList.Items.Add(new ListBoxItem
            {
                Content = $"[{state}] {m.Text}",
                Tag = m,
            });
        }
        if (shown.Count == 0 && !string.IsNullOrWhiteSpace(_chatSearch))
        {
            _messageList.Items.Add(new ListBoxItem
            {
                Content = new TextBlock
                {
                    Text = "Không tìm thấy tin nhắn nào khớp.",
                    FontSize = 13,
                    Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                },
                IsEnabled = false,
            });
        }
    }

    private void ShowError(string message)
    {
        _errorText.Text = message;
        _errorText.Visibility = Visibility.Visible;
    }

    private void ClearError() => _errorText.Visibility = Visibility.Collapsed;
}
