using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf.Views;

namespace TaskTrackerPro.Wpf;

/// <summary>
/// R3 — Khung chung (spec V2-15 §B): top bar + sidebar nhóm theo <see cref="Navigation"/>
/// + vùng làm việc. Màn mở mặc định theo vai trò (Q7); UserPicker đổi người dùng qua
/// <see cref="AppState.Tasks"/> — nguồn thật duy nhất (fix10: đặt user lên AppState.Tasks,
/// KHÔNG tạo service cục bộ). S0/S1/S2 là view thật (R5); S6 là SettingsView (R2);
/// S3 là TaskDetailView + S5 là TaskFormView (R6); S15 là GanttView (R7);
/// S9 là SlipsView + S10 là SlipFormView (R9);
/// S7 là DashboardView + S4 là ProjectOverviewView (R11);
/// S11/S12/S13/S14/S16/S17 nối thật ở R18 (Quotes/Contracts/Finance/Zalo +
/// OpenQuote/OpenBom) — không còn PlaceholderView nào.
/// R8 — chuông thông báo ở top bar (badge chưa đọc + panel 360px) + engine nhắc
/// R1–R6 chạy khi app mở + tick mỗi phút (17:30 mở S16, soạn sẵn mẫu 5).
/// R18 — S11/S12/S13/S14/S16/S17 nối thật (Quotes/Contracts/Finance/Zalo +
/// OpenQuote/OpenBom/ShowContract/ShowInventoryForMaterial).
/// </summary>
public partial class MainWindow : Window
{
    // _db/_tasks/_web không readonly: Restore (R5) thay DB đang dùng, MainWindow
    // phải nối lại toàn bộ service/view sang AppDb mới.
    private AppDb _db;
    private TaskState _tasks;
    private WebApi? _web;
    private readonly Dictionary<string, Button> _navButtons = new();
    private SettingsView? _settingsView;
    private TodayView? _todayView;
    private TaskListView? _taskListView;
    private KanbanView? _kanbanView;
    private TaskDetailView? _taskDetailView;
    private TaskFormView? _taskFormView;
    private GanttView? _ganttView;
    private SlipsView? _slipsView;
    private SlipFormView? _slipFormView;
    private InventoryView? _inventoryView;
    private DashboardView? _dashboardView;
    private ProjectOverviewView? _projectOverviewView;
    // R18: màn đợt 3–4 (lazy như các màn cũ; BomView/QuoteEditView mở theo
    // từng báo giá nên dựng mới mỗi lần, như TaskDetailView/SlipFormView).
    private QuoteListView? _quoteListView;
    private QuoteEditView? _quoteEditView;
    private BomView? _bomView;
    private ContractsView? _contractsView;
    private FinanceView? _financeView;
    private ZaloView? _zaloView;
    private string _currentScreen = "";
    private bool _refreshingUserPicker;
    // R8 — chuông + panel + engine nhắc (timer tick mỗi phút để bắt đúng 17:30).
    private NotificationEngine? _notifyEngine;
    private DispatcherTimer? _notifyTimer;
    private Button? _bellButton;
    private Border? _bellBadge;
    private TextBlock? _bellBadgeText;
    private Border? _notifyOverlay;
    private NotificationPanel? _notifyPanel;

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
        BuildNotificationBell();
        StartNotificationTimer();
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
        if (_notifyOverlay is not null) _notifyOverlay.Visibility = Visibility.Collapsed;
        RefreshNotificationBell();
    }

    // ---------- R8: chuông thông báo + engine nhắc R1–R6 ----------

    /// <summary>R8: chuông ở top bar (sau UserPicker) + badge số chưa đọc +
    /// panel 360px nổi góc phải trên vùng làm việc. Panel đọc DB qua provider
    /// () => _db nên sau Restore (R5) vẫn đúng DB mới.</summary>
    private void BuildNotificationBell()
    {
        _bellButton = new Button
        {
            Content = "Thông báo",
            Style = (Style)FindResource("CompactButton"),
            Margin = new Thickness(0, 0, 4, 0),
        };
        _bellButton.Click += (_, _) => ToggleNotificationPanel();
        _bellBadgeText = new TextBlock
        {
            FontSize = 12,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _bellBadge = new Border
        {
            Background = TaskCard.Brush("RedText", "#DC2626"),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(7, 1, 7, 1),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
            Child = _bellBadgeText,
            Visibility = Visibility.Collapsed,
        };
        TopBarActions.Children.Insert(1, _bellButton);
        TopBarActions.Children.Insert(2, _bellBadge);
        _notifyPanel = new NotificationPanel(() => _db, () => _tasks.CurrentUser.Id,
            OpenNotification, ViewAllNotifications, RefreshNotificationBell);
        _notifyOverlay = new Border
        {
            Width = NotificationPanel.PanelWidth,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 8, 16, 0),
            Background = TaskCard.Brush("CardBg", "#FFFFFF"),
            BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Visibility = Visibility.Collapsed,
            Child = _notifyPanel,
        };
        Grid.SetRow(_notifyOverlay, 1);
        Panel.SetZIndex(_notifyOverlay, 10);
        RootGrid.Children.Add(_notifyOverlay);
        RefreshNotificationBell();
    }

    /// <summary>R8: cập nhật badge số chưa đọc của người đang đăng nhập.
    /// Public để WpfSmokeTest gọi sau khi seed thông báo. Lỗi đọc thì ẩn
    /// badge (không chặn app).</summary>
    public void RefreshNotificationBell()
    {
        if (_bellBadge is null || _bellBadgeText is null) return;
        try
        {
            var count = new NotificationService(_db).UnreadCount(_tasks.CurrentUser.Id);
            _bellBadgeText.Text = count > 99 ? "99+" : count.ToString();
            _bellBadge.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch
        {
            _bellBadge.Visibility = Visibility.Collapsed;
        }
    }

    private void ToggleNotificationPanel()
    {
        if (_notifyOverlay is null || _notifyPanel is null) return;
        if (_notifyOverlay.Visibility == Visibility.Visible)
        {
            _notifyOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        _notifyPanel.Refresh();
        _notifyOverlay.Visibility = Visibility.Visible;
    }

    /// <summary>R8: bấm 1 mục trong panel → đóng panel + mở đúng màn
    /// (việc → S3 chi tiết việc, còn lại → màn đích theo NotificationTarget).</summary>
    private void OpenNotification(Notification n)
    {
        if (_notifyOverlay is not null) _notifyOverlay.Visibility = Visibility.Collapsed;
        RefreshNotificationBell();
        var target = NotificationTarget.For(n);
        if (target.TaskId is not null)
        {
            OpenTask(target.TaskId.Value);
            return;
        }

        Show(target.ScreenId);
    }

    /// <summary>R8: "Xem tất cả" trong panel → S0 đã lọc attention
    /// (quá hạn HOẶC chờ nghiệm thu).</summary>
    private void ViewAllNotifications()
    {
        if (_notifyOverlay is not null) _notifyOverlay.Visibility = Visibility.Collapsed;
        Show(Navigation.Today);
        _todayView?.ShowAttention();
    }

    /// <summary>R8: engine nhắc chạy khi app mở + tick mỗi phút — tick 1 phút
    /// để bắt đúng phút 17:30 của R6 (timer 60 phút có thể trượt qua).
    /// R6 kích hoạt thì mở S16 (Zalo Hub) + soạn sẵn mẫu 5: view mới dựng đã tự
    /// soạn trong ctor (R14), nhưng view đã mở sẵn từ trước 17:30 thì không chạy
    /// lại ctor nên gọi thẳng OpenEndOfDayReport() ở đây; gọi 2 lần cũng vô hại
    /// (chọn lại nhóm đầu + soạn lại mẫu 5).</summary>
    private void StartNotificationTimer()
    {
        _notifyEngine = new NotificationEngine(_db, new TaskService(_db), new NotificationService(_db));
        RunNotificationScan();
        _notifyTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _notifyTimer.Tick += (_, _) => RunNotificationScan();
        _notifyTimer.Start();
    }

    private void RunNotificationScan()
    {
        try
        {
            if (_notifyEngine is null) return;
            _notifyEngine.Run();
            if (_notifyEngine.EveningReminderFired)
            {
                Show(Navigation.Zalo);
                _zaloView?.OpenEndOfDayReport();
            }
            if (_notifyEngine.LastErrors.Count > 0)
            {
                try
                {
                    File.AppendAllText(Path.Combine(Path.GetTempPath(), "ttpro_notify_errors.log"),
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " "
                        + string.Join(" | ", _notifyEngine.LastErrors) + Environment.NewLine);
                }
                catch
                {
                    // Ghi log lỗi cũng thất bại thì bỏ qua — quét nền không sập app.
                }
            }
        }
        catch
        {
            // Quét nền không được làm sập app.
        }

        RefreshNotificationBell();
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
        ContentHost.Content = screenId switch
        {
            Navigation.Settings => SettingsScreen(),
            Navigation.Today => TodayScreen(),
            Navigation.Dashboard => DashboardScreen(),
            Navigation.Projects => ProjectScreen(),
            Navigation.TaskList => TaskListScreen(),
            Navigation.Kanban => KanbanScreen(),
            Navigation.Gantt => GanttScreen(),
            Navigation.Slips => SlipsScreen(),
            Navigation.Inventory => InventoryScreen(),
            Navigation.Quotes => QuotesScreen(),
            Navigation.Contracts => ContractsScreen(),
            Navigation.Finance => FinanceScreen(),
            Navigation.Zalo => ZaloScreen(),
            _ => TodayScreen(),
        };
    }

    /// <summary>R18: S11 Báo giá thật (QuoteListView) — thay PlaceholderView tạm.
    /// D-S11: lazy + Refresh (Refresh đã public) nên mở lại S11 giữ nguyên bộ lọc;
    /// danh sách vẫn tươi vì Refresh liệt kê lại — trạng thái đổi ở S12 (Gửi báo
    /// giá) sẽ thấy ngay khi quay lại S11.</summary>
    private QuoteListView QuotesScreen()
    {
        _quoteListView ??= new QuoteListView(_db, () => _tasks.CurrentUser, OpenQuote);
        _quoteListView.Refresh();
        return _quoteListView;
    }

    /// <summary>R18: S14 Hợp đồng thật (ContractsView) — thay PlaceholderView tạm.</summary>
    private ContractsView ContractsScreen()
    {
        _contractsView ??= new ContractsView(_db, () => _tasks.CurrentUser, ShowInventoryForMaterial);
        _contractsView.Refresh();
        return _contractsView;
    }

    /// <summary>R18: S17 Tài chính thật (FinanceView) — thay PlaceholderView tạm.
    /// Bấm dòng → S14, [Xem kho] → S8 qua callback Show.</summary>
    private FinanceView FinanceScreen()
    {
        _financeView ??= new FinanceView(_db, () => _tasks.CurrentUser, Show, ShowContract);
        _financeView.Refresh();
        return _financeView;
    }

    /// <summary>R18: S16 Zalo Hub thật (ZaloView) — thay PlaceholderView tạm.
    /// Không có Refresh public (view tự refresh sau thao tác của nó); ctor đã tự
    /// soạn sẵn mẫu 5 khi có nhắc cuối ngày hôm nay (R14/R6).</summary>
    private ZaloView ZaloScreen()
    {
        _zaloView ??= new ZaloView(_db, () => _tasks.CurrentUser);
        return _zaloView;
    }

    /// <summary>R18: mở S12 soạn báo giá của 1 báo giá (từ S11 "Mở báo giá") —
    /// dựng mới mỗi lần như OpenTask. [Tạo hợp đồng] trong S12 gọi lại
    /// ShowContract để mở S14 của HĐ vừa tạo.</summary>
    public void OpenQuote(long quoteId)
    {
        _currentScreen = "";
        ScreenTitle.Text = "Soạn báo giá";
        ScreenDescription.Text = "Soạn 1 báo giá — VAT theo dòng, lịch thanh toán N đợt.";
        Title = "Task Tracker Pro — Soạn báo giá";
        foreach (var (_, button) in _navButtons)
            button.Background = System.Windows.Media.Brushes.Transparent;
        _quoteEditView = new QuoteEditView(_db, () => _tasks.CurrentUser, quoteId, ShowContract, OpenBom,
            ShowProject, () => Show(Navigation.Inventory));
        ContentHost.Content = _quoteEditView;
    }

    /// <summary>R18: mở S13 BOM của 1 báo giá — dựng mới mỗi lần như OpenTask.
    /// Nút "Xem giữ chỗ" từng mã mở S8 đã lọc mã đó (ShowInventoryForMaterial).</summary>
    public void OpenBom(long quoteId)
    {
        _currentScreen = "";
        ScreenTitle.Text = "Định mức vật tư (BOM)";
        ScreenDescription.Text = "Định mức vật tư của báo giá — nhu cầu mua theo tồn khả dụng.";
        Title = "Task Tracker Pro — Định mức vật tư (BOM)";
        foreach (var (_, button) in _navButtons)
            button.Background = System.Windows.Media.Brushes.Transparent;
        _bomView = new BomView(_db, () => _tasks.CurrentUser, quoteId, ShowInventoryForMaterial,
            (id, qty) => OpenSlipForm(id, qty, SlipType.Xuat));
        ContentHost.Content = _bomView;
    }

    /// <summary>R18: mở S14 đúng 1 hợp đồng (từ S12 [Tạo hợp đồng] hoặc S17 bấm
    /// dòng) — ContractsView.ShowContract chọn HĐ đó trong danh sách.</summary>
    public void ShowContract(long contractId)
    {
        Show(Navigation.Contracts);
        _contractsView?.ShowContract(contractId);
    }

    /// <summary>R18: mở S8 đã lọc mã vật tư (từ S13 "Xem giữ chỗ") — đặt ô tìm
    /// kiếm theo mã + chọn dòng để mở tab "Giữ chỗ".</summary>
    public void ShowInventoryForMaterial(long materialId)
    {
        Show(Navigation.Inventory);
        _inventoryView?.SelectMaterial(materialId);
    }

    /// <summary>R11: S7 Dashboard thật (DashboardView) — thay PlaceholderView tạm.</summary>
    private DashboardView DashboardScreen()
    {
        _dashboardView ??= new DashboardView(_db, () => _tasks.CurrentUser,
            ShowTaskList, ShowProject, OpenTask);
        _dashboardView.Refresh();
        return _dashboardView;
    }

    /// <summary>R11: S4 Tổng quan dự án thật (ProjectOverviewView) — thay PlaceholderView tạm.</summary>
    private ProjectOverviewView ProjectScreen()
    {
        _projectOverviewView ??= new ProjectOverviewView(_db, () => _tasks.CurrentUser,
            OpenTask, () => OpenTaskForm(null, () => Show(Navigation.Projects)));
        _projectOverviewView.Refresh();
        return _projectOverviewView;
    }

    /// <summary>R11: bấm BĐ5 ở S7 → mở S4 của dự án đó.</summary>
    public void ShowProject(long projectId)
    {
        Show(Navigation.Projects);
        _projectOverviewView?.Refresh(projectId);
    }

    private TodayView TodayScreen()
    {
        _todayView ??= new TodayView(_db, OpenTask, () => OpenTaskForm(null, () => Show(Navigation.Today)));
        _todayView.Refresh();
        return _todayView;
    }

    private TaskListView TaskListScreen()
    {
        _taskListView ??= new TaskListView(_db, OpenTask, () => OpenTaskForm(null, () => Show(Navigation.TaskList)));
        _taskListView.Refresh();
        return _taskListView;
    }

    private KanbanView KanbanScreen()
    {
        _kanbanView ??= new KanbanView(_db, OpenTask, ShowTaskList, () => OpenTaskForm(null, () => Show(Navigation.Kanban)));
        _kanbanView.Refresh();
        return _kanbanView;
    }

    private GanttView GanttScreen()
    {
        _ganttView ??= new GanttView(_db, OpenTask, () => OpenTaskForm(null, () => Show(Navigation.Gantt)));
        _ganttView.Refresh();
        return _ganttView;
    }

    /// <summary>R10: S8 Kho thật (InventoryView) — thay PlaceholderView tạm.</summary>
    private InventoryView InventoryScreen()
    {
        _inventoryView ??= new InventoryView(_db, () => _tasks.CurrentUser,
            (materialId, qty) => OpenSlipForm(materialId, qty));
        _inventoryView.Refresh();
        return _inventoryView;
    }

    /// <summary>R9: S9 Phiếu kho thật (SlipsView) — thay PlaceholderView tạm.</summary>
    private SlipsView SlipsScreen()
    {
        _slipsView ??= new SlipsView(_db, () => _tasks.CurrentUser, () => OpenSlipForm());
        _slipsView.Refresh();
        return _slipsView;
    }

    /// <summary>R9: mở form S10 (Tạo phiếu kho). Lưu xong quay về S9; Hủy quay về S9.
    /// R10: prefill từ khối PO ở S8 (vật tư + số còn thiếu đã điền sẵn).
    /// Việc 129 vòng nối dây (S13): prefillType mặc định Nhập (không đổi đường PO);
    /// mở từ nút "Tạo phiếu XK" ở S13 thì truyền Xuat để form mở sẵn loại Xuất kho.</summary>
    public void OpenSlipForm(long? prefillMaterialId = null, double? prefillQty = null,
        SlipType prefillType = SlipType.Nhap)
    {
        _currentScreen = "";
        ScreenTitle.Text = "Tạo phiếu kho";
        ScreenDescription.Text = "Tạo 1 phiếu nhập/xuất — phiếu mới lưu ở trạng thái Lưu tạm.";
        Title = "Task Tracker Pro — Tạo phiếu kho";
        foreach (var (_, button) in _navButtons)
            button.Background = System.Windows.Media.Brushes.Transparent;
        _slipFormView = new SlipFormView(_db, () => _tasks.CurrentUser,
            () => Show(Navigation.Slips), () => Show(Navigation.Slips),
            prefillMaterialId, prefillQty, prefillType);
        ContentHost.Content = _slipFormView;
    }

    /// <summary>
    /// R6: bấm việc ở S0/S1/S2 mở S3 thật (TaskDetailView) — thay PlaceholderView
    /// tạm của R5. Top bar đổi sang "Chi tiết việc", không chọn mục sidebar.
    /// "Thử lại" trong S3 (F6-S3) quay về S1.
    /// </summary>
    public void OpenTask(WorkTask task) => OpenTask(task.Id);

    public void OpenTask(long taskId)
    {
        _currentScreen = "";
        ScreenTitle.Text = "Chi tiết việc";
        ScreenDescription.Text = "Xem và xử lý 1 việc — checklist, ảnh, vật tư, nghiệm thu, lịch sử.";
        Title = "Task Tracker Pro — Chi tiết việc";
        foreach (var (_, button) in _navButtons)
            button.Background = System.Windows.Media.Brushes.Transparent;
        _taskDetailView = new TaskDetailView(_db, taskId,
            () => Show(Navigation.TaskList),
            id => OpenTaskForm(id, () => OpenTask(id)),
            () => Show(Navigation.Inventory));
        ContentHost.Content = _taskDetailView;
    }

    /// <summary>
    /// R6: mở form S5 (Tạo việc mới khi <paramref name="taskId"/> null, Sửa việc
    /// khi có Id). Lưu xong mở S3 của việc vừa lưu; Hủy quay về màn gọi
    /// (<paramref name="onCancel"/>).
    /// </summary>
    public void OpenTaskForm(long? taskId, Action onCancel)
    {
        _currentScreen = "";
        ScreenTitle.Text = taskId is null ? "Tạo việc mới" : "Sửa việc";
        ScreenDescription.Text = taskId is null
            ? "Tạo 1 việc mới — form 1 cột."
            : "Sửa việc — lưu xong quay lại chi tiết việc.";
        Title = "Task Tracker Pro — " + ScreenTitle.Text;
        foreach (var (_, button) in _navButtons)
            button.Background = System.Windows.Media.Brushes.Transparent;
        _taskFormView = new TaskFormView(_db, taskId, savedId => OpenTask(savedId), onCancel);
        ContentHost.Content = _taskFormView;
    }

    /// <summary>R5: bấm ô Workload (S2) → mở S1 đã lọc người + ngày (§D5).</summary>
    public void ShowTaskList(TaskFilter preset)
    {
        Show(Navigation.TaskList);
        _taskListView?.ApplyPreset(preset);
    }

    /// <summary>
    /// R5: sau khi khôi phục DB từ file sao lưu — dừng Web cũ, thay DB/service,
    /// tạo lại Web thợ (best-effort, lỗi thì app vẫn mở, S6 hiện "dừng"),
    /// bỏ cache mọi view (chúng giữ AppDb cũ), rồi mở màn mặc định theo vai trò.
    /// </summary>
    public void ReopenAfterRestore(AppDb newDb)
    {
        try { _web?.Stop(); } catch { }
        _db = newDb;
        _tasks = AppState.Reinitialize(newDb);
        // R8: engine nhắc giữ AppDb cũ — nối lại sang DB mới.
        _notifyEngine = new NotificationEngine(newDb, new TaskService(newDb), new NotificationService(newDb));
        _web = null;
        try
        {
            var web = new WebApi(newDb, _tasks, AppPaths.WebRoot);
            web.Start();
            _web = web;
        }
        catch { }
        _settingsView = null;
        _todayView = null;
        _taskListView = null;
        _kanbanView = null;
        _taskDetailView = null;
        _taskFormView = null;
        _ganttView = null;
        _slipsView = null;
        _slipFormView = null;
        _inventoryView = null;
        _dashboardView = null;
        _projectOverviewView = null;
        // R18: bỏ cache màn đợt 3–4 (chúng giữ AppDb cũ).
        _quoteListView = null;
        _quoteEditView = null;
        _bomView = null;
        _contractsView = null;
        _financeView = null;
        _zaloView = null;
        if (_notifyOverlay is not null) _notifyOverlay.Visibility = Visibility.Collapsed;
        RefreshUserPicker();
        RefreshNavVisibility();
        Show(Navigation.DefaultScreenFor(_tasks.CurrentUser.Role));
        RefreshNotificationBell();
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
        // Nối khôi phục (R5): sau Restore thành công, SettingsView giao AppDb mới
        // để MainWindow mở lại toàn bộ app (xem ReopenAfterRestore).
        _settingsView.ReopenDatabase = ReopenAfterRestore;
        _settingsView.Refresh();
        return _settingsView;
    }
}
