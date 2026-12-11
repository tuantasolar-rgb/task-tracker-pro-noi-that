using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf.Views;

namespace TaskTrackerPro.Wpf;

/// <summary>
/// R3 — Khung chung (spec V2-15 §B): top bar + sidebar nhóm theo <see cref="Navigation"/>
/// + vùng làm việc. Màn mở mặc định theo vai trò (Q7); UserPicker đổi người dùng qua
/// <see cref="AppState.Tasks"/> — nguồn thật duy nhất (fix10: đặt user lên AppState.Tasks,
/// KHÔNG tạo service cục bộ). Màn S0–S17 chưa có ở đợt 1 hiện PlaceholderView; S6 là
/// SettingsView (R2) đã nối Web thợ.
/// </summary>
public partial class MainWindow : Window
{
    private readonly AppDb _db;
    private readonly TaskState _tasks;
    private readonly WebApi? _web;
    private readonly Dictionary<string, Button> _navButtons = new();
    private SettingsView? _settingsView;
    private string _currentScreen = "";
    private bool _refreshingUserPicker;

    /// <summary>Tiêu đề + mô tả 1 dòng từng màn (§B2/§B4) + nhãn ticket xây màn thật.</summary>
    private static readonly Dictionary<string, (string Title, string Description)> ScreenInfo = new()
    {
        [Navigation.Today] = ("Việc hôm nay", "Việc của tôi hôm nay — xem việc cần làm và xử lý ngay."),
        [Navigation.Dashboard] = ("Dashboard", "Sức khỏe toàn công ty: số lớn, tiến độ, tiền (khi có)."),
        [Navigation.Kanban] = ("Bảng tiến độ", "Kéo-thả việc qua các giai đoạn."),
        [Navigation.Gantt] = ("Gantt", "Tiến độ dự án theo thời gian."),
        [Navigation.TaskList] = ("Danh sách việc", "Tìm, lọc và mở việc."),
        [Navigation.Projects] = ("Dự án", "Sức khỏe 1 dự án: tiến độ, tiền, việc tắc."),
        [Navigation.Inventory] = ("Kho", "Tồn kho, cảnh báo và đề xuất mua hàng."),
        [Navigation.Slips] = ("Phiếu kho", "Phiếu nhập/xuất kho."),
        [Navigation.Quotes] = ("Báo giá", "Báo giá cho khách hàng."),
        [Navigation.Contracts] = ("Hợp đồng", "Hợp đồng đã ký và lịch thanh toán."),
        [Navigation.Finance] = ("Tài chính", "Lãi/lỗ từng công trình — doanh thu, giá vốn, biên lợi nhuận."),
        [Navigation.Zalo] = ("Zalo Hub", "Soạn tin nhắn Zalo cho khách hàng."),
        [Navigation.Settings] = ("Cài đặt", "Cài đặt app, người dùng & quyền, dữ liệu mẫu, sao lưu."),
    };

    public MainWindow(AppDb db, TaskState tasks, WebApi? web)
    {
        _db = db;
        _tasks = tasks;
        _web = web;
        InitializeComponent();
        BuildSidebar();
        RefreshUserPicker();
        SettingsButton.Click += (_, _) => Show(Navigation.Settings);
        UserPicker.SelectionChanged += UserPicker_SelectionChanged;
        Show(Navigation.DefaultScreenFor(_tasks.CurrentUser.Role));
    }

    private void BuildSidebar()
    {
        SidebarPanel.Children.Clear();
        _navButtons.Clear();
        foreach (var group in Navigation.Groups)
        {
            var title = new TextBlock { Text = group.Title, Style = (Style)FindResource("GroupTitle") };
            if (SidebarPanel.Children.Count == 0) title.Margin = new Thickness(12, 8, 12, 4);
            SidebarPanel.Children.Add(title);
            foreach (var item in group.Items)
            {
                var button = new Button { Content = item.Title, Style = (Style)FindResource("NavButton") };
                var screenId = item.ScreenId;
                button.Click += (_, _) => Show(screenId);
                SidebarPanel.Children.Add(button);
                _navButtons[screenId] = button;
            }
        }
        RefreshNavVisibility();
    }

    /// <summary>Hiện/ẩn mục sidebar theo quyền của người đang đăng nhập (K7/§B3).</summary>
    private void RefreshNavVisibility()
    {
        var visible = Navigation.VisibleItems(_tasks.CurrentUser.Role)
            .Select(i => i.ScreenId).ToHashSet();
        foreach (var (screenId, button) in _navButtons)
            button.Visibility = visible.Contains(screenId) ? Visibility.Visible : Visibility.Collapsed;
        if (_currentScreen.Length > 0 && !_navButtons[_currentScreen].IsVisible)
            Show(Navigation.DefaultScreenFor(_tasks.CurrentUser.Role));
    }

    private void RefreshUserPicker()
    {
        if (UserPicker is null) return;
        // Chặn SelectionChanged tái nhập (run #36): ComboBox tự chọn mục đầu khi gán
        // ItemsSource — nếu để handler chạy, nó đổi CurrentUser lặng lẽ ngay lúc dựng
        // MainWindow, khiến nút Báo giá/Hợp đồng/Zalo Hub hiện ra cho Thợ.
        _refreshingUserPicker = true;
        try
        {
            UserPicker.ItemsSource = _tasks.ListUsers();
            UserPicker.DisplayMemberPath = "Name";
            UserPicker.SelectedItem = _tasks.CurrentUser;
        }
        finally { _refreshingUserPicker = false; }
    }

    private void UserPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_refreshingUserPicker) return;
        if (UserPicker.SelectedItem is not User selected) return;
        if (selected.Id == _tasks.CurrentUser.Id) return;
        _tasks.SwitchUser(selected.Id);
        RefreshNavVisibility();
        Show(Navigation.DefaultScreenFor(_tasks.CurrentUser.Role));
    }

    /// <summary>Đổi màn: tên màn + mô tả ở top bar + tiêu đề cửa sổ (§B1/B2).</summary>
    public void Show(string screenId)
    {
        if (!ScreenInfo.TryGetValue(screenId, out var info)) screenId = Navigation.Today;
        info = ScreenInfo[screenId];
        _currentScreen = screenId;
        ScreenTitle.Text = info.Title;
        ScreenDescription.Text = info.Description;
        Title = "Task Tracker Pro — " + info.Title;
        foreach (var (id, button) in _navButtons)
            button.Background = id == screenId
                ? (System.Windows.Media.Brush)FindResource("SelectedBg")
                : System.Windows.Media.Brushes.Transparent;
        ContentHost.Content = screenId == Navigation.Settings ? SettingsScreen() : new PlaceholderView(info.Title, info.Description, "R5–R17");
    }

    private SettingsView SettingsScreen()
    {
        _settingsView ??= new SettingsView(_db);
        // Vòng sửa F-A2: truyền provider người dùng hiện tại — SettingsView đọc live
        // AppState.Tasks.CurrentUser mỗi lần gọi (không snapshot), vì view này được cache
        // và UserPicker đổi người trong lúc app chạy.
        _settingsView.CurrentUser = () => _tasks.CurrentUser;
        // Nối Web thợ (R3): dòng "Web thợ (LAN)" trong S6 đọc WebApi.IsRunning thật.
        _settingsView.Web = _web;
        _settingsView.Refresh();
        return _settingsView;
    }
}
