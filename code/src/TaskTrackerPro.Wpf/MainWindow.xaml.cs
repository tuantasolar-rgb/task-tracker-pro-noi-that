// Khung chung: thanh trên + sidebar 6 mục + vùng làm việc 1 nhiệm vụ.
// Điều hướng giữa 8 màn S0–S7 (Chi tiết/Tạo việc mở từ các màn khác, không có nút sidebar riêng).

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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
        Show("Today");
        RefreshSaveStatus();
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

    public void RefreshAll()
    {
        RefreshUserPicker();
        RefreshSaveStatus();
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
                MainContent.Content = _today; ScreenTitle.Text = "Việc hôm nay"; NavToday.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _today.Refresh(); break;
            case "Dashboard":
                MainContent.Content = _dashboard; ScreenTitle.Text = "Dashboard"; NavDashboard.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _dashboard.Refresh(); break;
            case "Kanban":
                MainContent.Content = _kanban; ScreenTitle.Text = "Bảng tiến độ"; NavKanban.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _kanban.Refresh(); break;
            case "Gantt":
                MainContent.Content = _gantt; ScreenTitle.Text = "Gantt"; NavGantt.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _gantt.Refresh(); break;
            case "List":
                MainContent.Content = _list; ScreenTitle.Text = "Danh sách việc"; NavList.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _list.Refresh(); break;
            case "Projects":
                MainContent.Content = _projects; ScreenTitle.Text = "Dự án"; NavProjects.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _projects.Refresh(projectId); break;
            case "Inventory":
                MainContent.Content = _inventory; ScreenTitle.Text = "Kho"; NavInventory.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _inventory.Refresh(); break;
            case "Slips":
                MainContent.Content = _slips; ScreenTitle.Text = "Phiếu kho"; NavSlips.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _slips.Refresh(); break;
            case "Quotes":
                MainContent.Content = _quotes; ScreenTitle.Text = "Báo giá"; NavQuotes.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _quotes.Refresh(); break;
            case "QuoteEdit":
                MainContent.Content = _quoteEdit; ScreenTitle.Text = "Soạn báo giá"; _quoteEdit.Refresh(taskId); break;
            case "Bom":
                MainContent.Content = _bom; ScreenTitle.Text = "Định mức vật tư (BOM)"; _bom.Refresh(taskId); break;
            case "Contracts":
                MainContent.Content = _contracts; ScreenTitle.Text = "Hợp đồng"; NavContracts.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _contracts.Refresh(); break;
            case "ZaloHub":
                MainContent.Content = _zalo; ScreenTitle.Text = "Zalo Hub"; NavZaloHub.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _zalo.Refresh(); break;
            case "Settings":
                MainContent.Content = _settings; ScreenTitle.Text = "Cài đặt & Sao lưu"; NavSettings.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _settings.Refresh(); break;
            case "Detail":
                MainContent.Content = _detail; ScreenTitle.Text = "Chi tiết việc"; _detail.Refresh(taskId!.Value); break;
            case "Edit":
                MainContent.Content = _edit; ScreenTitle.Text = taskId is null ? "Tạo việc" : "Sửa việc"; _edit.Refresh(taskId, projectId, quickCreate); break;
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
        ScreenTitle.Text = "Kho";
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
        ScreenTitle.Text = "Tạo phiếu kho";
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
        ScreenTitle.Text = "Hợp đồng";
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
        ScreenTitle.Text = "Zalo Hub";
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
        ScreenTitle.Text = "Danh sách việc";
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
