// Khung chung: thanh trên + sidebar 5 mục + vùng làm việc 1 nhiệm vụ.
// Điều hướng giữa 7 màn S0–S6 (Chi tiết/Tạo việc mở từ các màn khác, không có nút sidebar riêng).

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf.Views;

namespace TaskTrackerPro.Wpf;

public partial class MainWindow : Window
{
    private readonly TodayView _today = new();
    private readonly KanbanView _kanban = new();
    private readonly TaskListView _list = new();
    private readonly ProjectOverviewView _projects = new();
    private readonly SettingsView _settings = new();
    private readonly TaskDetailView _detail = new();
    private readonly TaskEditView _edit = new();

    public MainWindow()
    {
        InitializeComponent();
        AppState.Main = this;
        UserPicker.ItemsSource = AppState.Tasks.ListUsers();
        UserPicker.DisplayMemberPath = "Name";
        UserPicker.SelectedItem = AppState.Tasks.CurrentUser;
        Show("Today");
        RefreshSaveStatus();
    }

    public void RefreshAll()
    {
        UserPicker.ItemsSource = AppState.Tasks.ListUsers();
        UserPicker.SelectedItem = AppState.Tasks.CurrentUser;
        RefreshSaveStatus();
        (_today as IRefreshable)?.Refresh();
        (_kanban as IRefreshable)?.Refresh();
        (_list as IRefreshable)?.Refresh();
        (_projects as IRefreshable)?.Refresh();
        (_settings as IRefreshable)?.Refresh();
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
        foreach (var b in new[] { NavToday, NavKanban, NavList, NavProjects, NavSettings })
            b.Background = Brushes.Transparent;
        switch (screen)
        {
            case "Today":
                MainContent.Content = _today; ScreenTitle.Text = "Việc hôm nay"; NavToday.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _today.Refresh(); break;
            case "Kanban":
                MainContent.Content = _kanban; ScreenTitle.Text = "Bảng tiến độ"; NavKanban.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _kanban.Refresh(); break;
            case "List":
                MainContent.Content = _list; ScreenTitle.Text = "Danh sách việc"; NavList.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _list.Refresh(); break;
            case "Projects":
                MainContent.Content = _projects; ScreenTitle.Text = "Dự án"; NavProjects.Background = (Brush)new BrushConverter().ConvertFromString("#7C3AED")!; _projects.Refresh(projectId); break;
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

    private void Nav_Click(object sender, RoutedEventArgs e) => Show(((Button)sender).Tag!.ToString()!);

    private void UserPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (UserPicker.SelectedItem is User u && u.Id != AppState.Tasks.CurrentUser.Id)
            AppState.SwitchUser(u);
    }

    private void CancelTask_Click(object sender, RoutedEventArgs e) => ProgressBar.Visibility = Visibility.Collapsed;

    public void ShowProgress(bool show)
    {
        ProgressBar.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (show) TaskProgress.IsIndeterminate = true;
    }
}
