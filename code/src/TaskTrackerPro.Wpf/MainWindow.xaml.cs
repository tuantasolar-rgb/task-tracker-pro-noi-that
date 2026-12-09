// Khung chung (V2-15 T3, §B): top bar + sidebar 12 mục nhóm 5 nhóm + vùng làm việc.
// Điều hướng giữa các màn S0–S16 (Chi tiết/Tạo việc/S12/S13 mở từ các màn khác,
// không có nút sidebar riêng). Màn mở mặc định theo vai trò (hạng 1):
// Quản lý/Giám sát → S7 Dashboard, Thợ → S0 (xem DefaultScreen trong Core).

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf.Views;

namespace TaskTrackerPro.Wpf;

public partial class MainWindow : Window
{
    private readonly TodayView _today = new();
    private readonly DashboardView _dashboard = new();
    private readonly KanbanView _kanban = new();
    private readonly TaskListView _list = new();
    private readonly ProjectOverviewView _projects = new();
    private readonly InventoryView _inventory = new();
    private readonly SlipsView _slips = new();
    private readonly SlipEditView _slipEdit = new();
    private readonly QuotesView _quotes = new();
    private readonly QuoteEditView _quoteEdit = new();
    private readonly BomView _bom = new();
    private readonly ContractsView _contracts = new();
    private readonly ZaloView _zalo = new();
    private readonly GanttView _gantt = new();
    private readonly SettingsView _settings = new();
    // Chan SelectionChanged tai nhap khi RefreshUserPicker gán ItemsSource/
    // SelectedItem bằng code (xem RefreshUserPicker).
    private bool _refreshingUserPicker;
    private readonly TaskDetailView _detail = new();
    private readonly TaskEditView _edit = new();

    public MainWindow()
    {
        InitializeComponent();
        AppState.Main = this;
        RefreshUserPicker();
        // V2-15 T3 (§B3 hạng 1): màn mở mặc định theo vai trò của tài khoản
        // đang đăng nhập — Quản lý/Giám sát → S7 Dashboard, Thợ → S0.
        Show(AppState.Tasks is null ? DefaultScreen.Today : DefaultScreen.ForRole(AppState.Tasks.CurrentUser.Role));
        RefreshSaveStatus();
        RefreshNotificationBell();
        // V1.1: banner đợt mẫu đang bật phải hiện ngay khi mở app (trước đây chỉ
        // refresh khi đổi người dùng — mở lại app sau khi đã tạo đợt thì mất banner).
        RefreshSampleBanner();
    }

    /// <summary>07/12/2026 — phòng thủ lỗi thoáng qua (1 lần, 08:34:01, bản 1.2.1):
    /// UserPicker null sau InitializeComponent nên dòng gán ItemsSource ném
    /// NullReferenceException ở MainWindow.xaml.cs:27. Không tìm được đường code xác định
    /// nào gây ra: AppState.Tasks luôn được gán trong StartApp trước khi DoStartup tạo
    /// MainWindow (cùng code chạy lại 5 giây sau thì qua được dòng 27); cùng BAML, cùng
    /// dữ liệu, cùng máy — chỉ xảy ra đúng 1 lần trong 5 lần mở. Nếu tái hiện, app vẫn mở
    /// (chỉ mất chọn người dùng ở thanh trên) và log ghi rõ bên nào null để chẩn đoán tiếp.
    /// Không dùng ở đây để giấu lỗi thật: Tasks null vẫn để lộ ở Show() ngay sau đó.</summary>
    private void RefreshUserPicker()
    {
        if (UserPicker is null || AppState.Tasks is null)
        {
            App.LogStartupError($"MainWindow: UserPicker null={UserPicker is null}, AppState.Tasks null={AppState.Tasks is null} sau InitializeComponent — bỏ qua chọn người dùng (app vẫn mở).");
            return;
        }
        // Chặn SelectionChanged tái nhập (run #36): ComboBox tự chọn mục đầu
        // (Quản lý) khi gán ItemsSource — nếu để handler chạy, nó gọi
        // SwitchUser(Quản lý) và lặng lẽ đổi CurrentUser đang là Thợ về Quản lý
        // ngay trong lúc dựng MainWindow, khiến nút Báo giá/Hợp đồng/Zalo Hub
        // hiện ra cho Thợ. Gán chọn bằng code không phải thao tác người dùng.
        _refreshingUserPicker = true;
        try
        {
            UserPicker.ItemsSource = AppState.Tasks.ListUsers();
            UserPicker.DisplayMemberPath = "Name";
            UserPicker.SelectedItem = AppState.Tasks.CurrentUser;
        }
        finally { _refreshingUserPicker = false; }
        // V2: Báo giá/Hợp đồng chỉ Quản lý (thợ không thấy — ẩn hẳn khỏi sidebar như
        // InventoryView ẩn nút theo quyền). Gantt thì thợ vẫn thấy (chỉ việc của mình).
        // V2-14: Zalo Hub cũng chỉ Quản lý (liên quan nhắn tin khách hàng/thanh toán).
        var isManager = AppState.Tasks.CurrentUser.Role == Role.QuanLy;
        NavQuotes.Visibility = isManager ? Visibility.Visible : Visibility.Collapsed;
        NavContracts.Visibility = isManager ? Visibility.Visible : Visibility.Collapsed;
        NavZaloHub.Visibility = isManager ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>V2-15 T3 (§B1/B2): tên màn + mô tả 1 dòng ở top bar + tiêu đề cửa sổ
    /// "Task Tracker Pro — {Tên màn hình}", đổi theo màn đang mở. Mọi chỗ đổi màn
    /// đều đi qua đây thay vì gán ScreenTitle.Text trực tiếp.</summary>
    private void SetScreenHeader(string screenName, string description)
    {
        ScreenTitle.Text = screenName;
        ScreenDescription.Text = description;
        Title = $"Task Tracker Pro — {screenName}";
    }

    /// <summary>V2-15 T3 (§B2): nút Cài đặt (icon) ở đầu phải top bar mở S6.</summary>
    private void SettingsButton_Click(object sender, RoutedEventArgs e) => Show("Settings");

    // ---------- V2-15 T8 (§B2/§D1): chuông thông báo + panel 360px ----------

    /// <summary>Badge = số thông báo CHƯA ĐỌC của tài khoản đang đăng nhập
    /// (thông báo đã đọc không đếm). Panel dựng lại 5 thông báo mới nhất.</summary>
    public void RefreshNotificationBell()
    {
        if (AppState.Tasks is null || AppState.Notifications is null) return;
        var userId = AppState.Tasks.CurrentUser.Id;
        var unread = AppState.Notifications.ListUnread(userId).Count;
        NotificationBadgeText.Text = unread > 99 ? "99+" : unread.ToString();
        NotificationBadge.Visibility = unread == 0 ? Visibility.Collapsed : Visibility.Visible;
        RefreshNotificationPanel();
    }

    private void RefreshNotificationPanel()
    {
        if (AppState.Tasks is null || AppState.Notifications is null) return;
        var items = AppState.Notifications.ListRecent(AppState.Tasks.CurrentUser.Id, 5);
        NotificationPanelItems.Children.Clear();
        NotificationEmptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var n in items)
            NotificationPanelItems.Children.Add(BuildNotificationItem(n));
    }

    private static string NotificationIconData(NotificationKind kind) => kind switch
    {
        NotificationKind.PendingAcceptance => "M8,1.5 A6.5,6.5 0 1 1 8,14.5 A6.5,6.5 0 1 1 8,1.5 Z M5,8 L7,10 L11,6",
        NotificationKind.QuoteExpiring => "M4,1.5 H10.5 L13.5,4.5 V14.5 H4 Z M10.5,1.5 V4.5 H13.5 M6.5,8 H11 M6.5,11 H11",
        NotificationKind.StockCritical => "M2,5 L8,2 L14,5 V13 H2 Z M2,5 L8,8 L14,5 M8,8 V13",
        NotificationKind.BackupReminder => "M8,2 A6,6 0 1 1 2,8 M2,4 V8 H6 M8,5.5 V8 L10.5,9.5",
        _ => "M8,1.5 A6.5,6.5 0 1 1 8,14.5 A6.5,6.5 0 1 1 8,1.5 Z M8,4.5 V8 L10.5,9.5",
    };

    private Button BuildNotificationItem(Notification n)
    {
        var local = n.CreatedAtUtc.ToLocalTime();
        var time = local.Date == DateTime.Today
            ? local.ToString("HH:mm")
            : local.ToString("dd/MM HH:mm");
        var icon = new Path
        {
            Width = 16,
            Height = 16,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 2, 0, 0),
            Stroke = (Brush)FindResource("TextSub"),
            StrokeThickness = 1.5,
            Fill = Brushes.Transparent,
            Data = (Geometry)new GeometryConverter().ConvertFromString(NotificationIconData(n.Kind))!
        };
        var title = new TextBlock
        {
            Text = n.Title,
            FontSize = 14,
            FontWeight = n.IsRead ? FontWeights.Normal : FontWeights.Bold,
            TextWrapping = TextWrapping.Wrap
        };
        var body = new TextBlock
        {
            Text = n.Body,
            FontSize = 13,
            Foreground = (Brush)FindResource("TextSub"),
            TextWrapping = TextWrapping.Wrap
        };
        var meta = new TextBlock
        {
            Text = time,
            FontSize = 13,
            Foreground = (Brush)FindResource("TextSub")
        };
        var texts = new StackPanel();
        texts.Children.Add(title);
        texts.Children.Add(body);
        texts.Children.Add(meta);
        var row = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(icon, 0);
        Grid.SetColumn(texts, 1);
        row.Children.Add(icon);
        row.Children.Add(texts);
        var button = new Button
        {
            Content = row,
            Tag = n,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(4)
        };
        button.Click += OnNotificationItemClick;
        return button;
    }

    private void NotificationBellButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshNotificationPanel();
        NotificationPopup.IsOpen = !NotificationPopup.IsOpen;
    }

    private void MarkAllReadButton_Click(object sender, RoutedEventArgs e)
    {
        if (AppState.Tasks is null || AppState.Notifications is null) return;
        AppState.Notifications.MarkAllRead(AppState.Tasks.CurrentUser.Id);
        RefreshNotificationBell();
    }

    private void ViewAllNotificationsButton_Click(object sender, RoutedEventArgs e)
    {
        NotificationPopup.IsOpen = false;
        Show("Today");
        // F3 (việc 104): "Xem tất cả" mở S0 đã lọc quá hạn/chờ nghiệm thu.
        _today.SetFilter("attention");
    }

    private void OnNotificationItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || b.Tag is not Notification n) return;
        NotificationPopup.IsOpen = false;
        try { AppState.Notifications?.MarkRead(n.Id); } catch { /* thông báo đã xóa thì thôi */ }
        RefreshNotificationBell();
        OpenNotification(n);
    }

    /// <summary>Bấm thông báo → mở đúng màn liên quan (§D1): R1/R2 → S3 chi tiết việc,
    /// R3 → S12 soạn báo giá, R4 → S8 kho (đã lọc đúng vật tư), R5 → S6 cài đặt.</summary>
    private void OpenNotification(Notification n)
    {
        switch (n.Kind)
        {
            case NotificationKind.Overdue:
            case NotificationKind.PendingAcceptance:
                if (n.RelatedId is not null) Show("Detail", n.RelatedId.Value);
                else Show("Today");
                break;
            case NotificationKind.QuoteExpiring:
                if (n.RelatedId is not null) ShowQuote(n.RelatedId.Value);
                else Show("Quotes");
                break;
            case NotificationKind.StockCritical:
                var name = n.RelatedId is not null
                    ? AppState.Inventory?.GetMaterial(n.RelatedId.Value)?.Name
                    : null;
                if (name is null) Show("Inventory");
                else ShowInventory(name);
                break;
            case NotificationKind.BackupReminder:
                Show("Settings");
                break;
        }
    }

    public void RefreshAll()
    {
        RefreshUserPicker();
        RefreshSaveStatus();
        RefreshNotificationBell();
        RefreshSampleBanner();
        (_today as IRefreshable)?.Refresh();
        (_dashboard as IRefreshable)?.Refresh();
        (_kanban as IRefreshable)?.Refresh();
        (_list as IRefreshable)?.Refresh();
        (_projects as IRefreshable)?.Refresh();
        (_inventory as IRefreshable)?.Refresh();
        (_slips as IRefreshable)?.Refresh();
        (_quotes as IRefreshable)?.Refresh();
        (_contracts as IRefreshable)?.Refresh();
        (_zalo as IRefreshable)?.Refresh();
        (_gantt as IRefreshable)?.Refresh();
        (_settings as IRefreshable)?.Refresh();
    }

    /// <summary>V1.1: banner dữ liệu mẫu — hiện trên mọi màn khi có đợt mẫu đang bật.
    /// Chữ: "Đang hiển thị dữ liệu mẫu — đợt MAU-YYYYMMDD-01 (18 bản ghi) — [Xóa dữ liệu mẫu]".</summary>
    public void RefreshSampleBanner()
    {
        var batch = AppState.Samples?.GetActiveBatch();
        if (batch is null)
        {
            SampleBanner.Visibility = Visibility.Collapsed;
            return;
        }
        SampleBannerText.Text = $"Đang hiển thị dữ liệu mẫu — đợt {batch.Code} ({batch.RootCount} bản ghi) — ";
        SampleBanner.Visibility = Visibility.Visible;
    }

    private void SampleBannerDelete_Click(object sender, RoutedEventArgs e)
    {
        Show("Settings");
        _settings.FocusSampleGroup();
    }

    public void RefreshSaveStatus()
    {
        SaveStatus.Text = "Đã lưu trên máy · " + AppState.LastSavedAt.ToString("HH:mm");
        var days = AppState.Tasks.BackupOverdueDays();
        BackupWarn.Text = AppState.Tasks.BackupOverdue()
            ? (days < 0 ? "Chưa sao lưu lần nào — vào Cài đặt để sao lưu." : $"Chưa sao lưu {days} ngày — vào Cài đặt để sao lưu.")
            : "";
    }

    public void Show(string screen, long? taskId = null, long? projectId = null, bool quickCreate = false)
    {
        foreach (var b in new[] { NavToday, NavDashboard, NavKanban, NavGantt, NavList, NavProjects, NavInventory, NavSlips, NavQuotes, NavContracts, NavZaloHub, NavSettings })
            b.Background = Brushes.Transparent;
        switch (screen)
        {
            case "Today":
                MainContent.Content = _today; SetScreenHeader("Việc hôm nay", "Việc của tôi hôm nay"); NavToday.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _today.Refresh(); break;
            case "Dashboard":
                MainContent.Content = _dashboard; SetScreenHeader("Dashboard", "Sức khỏe toàn công ty"); NavDashboard.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _dashboard.Refresh(); break;
            case "Kanban":
                MainContent.Content = _kanban; SetScreenHeader("Bảng tiến độ", "Dòng chảy thi công theo giai đoạn"); NavKanban.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _kanban.Refresh(); break;
            case "Gantt":
                MainContent.Content = _gantt; SetScreenHeader("Gantt", "Tiến độ thực tế so với kế hoạch"); NavGantt.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _gantt.Refresh(); break;
            case "List":
                MainContent.Content = _list; SetScreenHeader("Danh sách việc", "Tìm, lọc và mở việc"); NavList.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _list.Refresh(); break;
            case "Projects":
                MainContent.Content = _projects; SetScreenHeader("Dự án", "Sức khỏe 1 dự án"); NavProjects.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _projects.Refresh(projectId); break;
            case "Inventory":
                MainContent.Content = _inventory; SetScreenHeader("Kho", "Tồn kho, cảnh báo thiếu và cần mua"); NavInventory.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _inventory.Refresh(); break;
            case "Slips":
                MainContent.Content = _slips; SetScreenHeader("Phiếu kho", "Lịch sử phiếu nhập/xuất kho"); NavSlips.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _slips.Refresh(); break;
            case "Quotes":
                MainContent.Content = _quotes; SetScreenHeader("Báo giá", "Pipeline bán hàng"); NavQuotes.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _quotes.Refresh(); break;
            case "QuoteEdit":
                MainContent.Content = _quoteEdit; SetScreenHeader("Soạn báo giá", "Soạn một báo giá"); _quoteEdit.Refresh(taskId); break;
            case "Bom":
                MainContent.Content = _bom; SetScreenHeader("Định mức vật tư (BOM)", "Định mức vật tư theo báo giá"); _bom.Refresh(taskId); break;
            case "Contracts":
                MainContent.Content = _contracts; SetScreenHeader("Hợp đồng", "Hợp đồng và lịch thanh toán"); NavContracts.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _contracts.Refresh(); break;
            case "ZaloHub":
                MainContent.Content = _zalo; SetScreenHeader("Zalo Hub", "Soạn tin Zalo và nhắc việc quá hạn"); NavZaloHub.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _zalo.Refresh(); break;
            case "Settings":
                MainContent.Content = _settings; SetScreenHeader("Cài đặt & Sao lưu", "Cài đặt, người dùng và sao lưu"); NavSettings.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _settings.Refresh(); break;
            case "Detail":
                MainContent.Content = _detail; SetScreenHeader("Chi tiết việc", "Xem và xử lý một việc"); _detail.Refresh(taskId!.Value); break;
            case "Edit":
                MainContent.Content = _edit; SetScreenHeader(taskId is null ? "Tạo việc" : "Sửa việc", "Tạo hoặc sửa một việc"); _edit.Refresh(taskId, projectId, quickCreate); break;
        }
        AppState.MarkSaved();
        RefreshSaveStatus();
    }

    /// <summary>V1.3-6: sang S8 đã lọc đúng vật tư đó (từ nút "Kiểm tra kho" ở S3 hoặc
    /// drill-down BĐ6). name = tên vật tư vừa báo thiếu; taskId = việc gắn đề xuất đó
    /// (để hộp chi tiết gợi ý Xuất kho cho việc đó). Không tên thì mở S8 bình thường.</summary>
    public void ShowInventory(string? name = null, long? taskId = null)
    {
        foreach (var b in new[] { NavToday, NavDashboard, NavKanban, NavGantt, NavList, NavProjects, NavInventory, NavSlips, NavQuotes, NavContracts, NavZaloHub, NavSettings })
            b.Background = Brushes.Transparent;
        MainContent.Content = _inventory;
        SetScreenHeader("Kho", "Tồn kho, cảnh báo thiếu và cần mua");
        NavInventory.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!;
        if (name is null) _inventory.Refresh();
        else _inventory.ShowForMaterial(name, taskId);
        AppState.MarkSaved();
        RefreshSaveStatus();
    }

    /// <summary>V2-4: mở S10 tạo phiếu (không có trong sidebar — chỉ vào từ nút).
    /// type/materialId/taskId chọn sẵn theo nút đã bấm (mặc định Nhập kho).</summary>
    public void ShowSlip(SlipType type, long? materialId = null, long? taskId = null)
    {
        foreach (var b in new[] { NavToday, NavDashboard, NavKanban, NavGantt, NavList, NavProjects, NavInventory, NavSlips, NavQuotes, NavContracts, NavZaloHub, NavSettings })
            b.Background = Brushes.Transparent;
        MainContent.Content = _slipEdit;
        SetScreenHeader("Tạo phiếu kho", "Tạo phiếu nhập/xuất kho");
        _slipEdit.Refresh(type, materialId, taskId);
        AppState.MarkSaved();
        RefreshSaveStatus();
    }

    /// <summary>V2: mở S12 soạn báo giá (không có trong sidebar — chỉ vào từ nút ở S11).
    /// quoteId truyền qua tham số taskId của Show() (như Detail dùng taskId).</summary>
    public void ShowQuote(long quoteId) => Show("QuoteEdit", quoteId);

    /// <summary>V2: mở S13 định mức vật tư (BOM) của 1 báo giá (không có trong sidebar).</summary>
    public void ShowBom(long quoteId) => Show("Bom", quoteId);

    /// <summary>V2: mở S14 hợp đồng, đã chọn sẵn hợp đồng đó (không có trong sidebar —
    /// chỉ vào từ nút ở S12/S4). Dùng Refresh(contractId) để mở đúng chi tiết.</summary>
    public void ShowContract(long contractId)
    {
        foreach (var b in new[] { NavToday, NavDashboard, NavKanban, NavGantt, NavList, NavProjects, NavInventory, NavSlips, NavQuotes, NavContracts, NavZaloHub, NavSettings })
            b.Background = Brushes.Transparent;
        MainContent.Content = _contracts;
        SetScreenHeader("Hợp đồng", "Hợp đồng và lịch thanh toán");
        NavContracts.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!;
        _contracts.Refresh(contractId);
        AppState.MarkSaved();
        RefreshSaveStatus();
    }

    /// <summary>V2-14: mở S16 Zalo Hub, đã chọn sẵn nhóm đó (không có trong sidebar —
    /// chỉ vào từ drill-down KPI S7 / dòng nhật ký nhắc). groupId null = mở Hub bình thường.</summary>
    public void ShowZaloHub(long? groupId = null)
    {
        foreach (var b in new[] { NavToday, NavDashboard, NavKanban, NavGantt, NavList, NavProjects, NavInventory, NavSlips, NavQuotes, NavContracts, NavZaloHub, NavSettings })
            b.Background = Brushes.Transparent;
        MainContent.Content = _zalo;
        SetScreenHeader("Zalo Hub", "Soạn tin Zalo và nhắc việc quá hạn");
        NavZaloHub.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!;
        _zalo.Refresh(groupId);
        AppState.MarkSaved();
        RefreshSaveStatus();
    }

    /// <summary>V1.2: hiện S1 Danh sách việc với bộ lọc preset sẵn (drill-down từ Dashboard).
    /// Mở S1 từ sidebar vẫn đi qua Show("List") — không preset, hành vi cũ giữ nguyên.</summary>
    public void ShowList(TaskFilter preset)
    {
        foreach (var b in new[] { NavToday, NavDashboard, NavKanban, NavGantt, NavList, NavProjects, NavInventory, NavSlips, NavQuotes, NavContracts, NavZaloHub, NavSettings })
            b.Background = Brushes.Transparent;
        MainContent.Content = _list;
        SetScreenHeader("Danh sách việc", "Tìm, lọc và mở việc");
        NavList.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!;
        _list.ApplyPreset(preset);
        AppState.MarkSaved();
        RefreshSaveStatus();
    }

    private void Nav_Click(object sender, RoutedEventArgs e) => Show(((Button)sender).Tag!.ToString()!);

    private void UserPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_refreshingUserPicker) return;
        if (UserPicker.SelectedItem is User u && u.Id != AppState.Tasks.CurrentUser.Id)
            AppState.SwitchUser(u);
    }

    private void CancelTask_Click(object sender, RoutedEventArgs e)
    {
        // V1.1: tác vụ đang chạy (VD tạo dữ liệu mẫu) nhận tín hiệu hủy qua hook này.
        OnProgressCancel?.Invoke();
        ProgressBar.Visibility = Visibility.Collapsed;
    }

    /// <summary>V1.1: hook hủy tác vụ đang chạy ở thanh trạng thái dưới (VD hủy tạo dữ liệu mẫu → rollback).</summary>
    public Action? OnProgressCancel { get; set; }

    public void ShowProgress(bool show)
    {
        ProgressBar.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (show) TaskProgress.IsIndeterminate = true;
    }

    /// <summary>V1.1: thanh trạng thái dưới có chữ + % (dùng khi tạo dữ liệu mẫu). percent &lt; 0 = không xác định.</summary>
    public void ShowProgress(bool show, string text, int percent = -1)
    {
        ProgressBar.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show) return;
        ProgressText.Text = text;
        if (percent < 0)
        {
            TaskProgress.IsIndeterminate = true;
        }
        else
        {
            TaskProgress.IsIndeterminate = false;
            TaskProgress.Value = percent;
            TaskProgress.Maximum = 100;
        }
    }
}
