// S0 — Việc hôm nay (màn mở mặc định). Đã lọc sẵn theo người đăng nhập.

using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class TodayView : UserControl, IRefreshable
{
    private string _filter = "all";

    public TodayView() => InitializeComponent();

    public void Refresh()
    {
        var svc = AppState.Tasks;
        var userId = svc.CurrentUser.Id;
        var (over, today, upcoming) = svc.TodayFor(userId);
        // F6: tách việc Chờ nghiệm thu (kể cả hạn xa) ra nhóm riêng; 3 thẻ đếm đúng tập đang hiện.
        var waiting = upcoming.Where(t => t.Status == WorkTaskStatus.ChoNghiemThu).ToList();
        var upcomingRest = upcoming.Where(t => t.Status != WorkTaskStatus.ChoNghiemThu).ToList();
        NumOverdue.Text = over.Count.ToString();
        NumToday.Text = today.Count.ToString();
        NumWaiting.Text = waiting.Count.ToString();

        OverdueList.Children.Clear();
        TodayList.Children.Clear();
        UpcomingList.Children.Clear();
        WaitingList.Children.Clear();
        void Add(StackPanel p, WorkTask t)
        {
            if (_filter == "overdue" && !t.IsOverdue) return;
            if (_filter == "today" && t.DueDate != DateOnly.FromDateTime(DateTime.UtcNow)) return;
            if (_filter == "waiting" && t.Status != WorkTaskStatus.ChoNghiemThu) return;
            p.Children.Add(ViewHelper.TaskRow(t, svc, onOpen: x => AppState.Main.Show("Detail", x.Id), showActions: true));
        }
        foreach (var t in over) Add(OverdueList, t);
        foreach (var t in today) Add(TodayList, t);
        foreach (var t in upcomingRest) Add(UpcomingList, t);
        foreach (var t in waiting) Add(WaitingList, t);
        EmptyText.Visibility = over.Count + today.Count + upcomingRest.Count + waiting.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void QuickCreate_Click(object sender, RoutedEventArgs e) => AppState.Main.Show("Edit", null, null, quickCreate: true);
    private void CardOverdue_Click(object sender, RoutedEventArgs e) { _filter = _filter == "overdue" ? "all" : "overdue"; Refresh(); }
    private void CardToday_Click(object sender, RoutedEventArgs e) { _filter = _filter == "today" ? "all" : "today"; Refresh(); }
    private void CardWaiting_Click(object sender, RoutedEventArgs e) { _filter = _filter == "waiting" ? "all" : "waiting"; Refresh(); }
}
