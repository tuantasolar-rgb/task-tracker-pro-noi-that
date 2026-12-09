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
        try
        {
            RefreshCore();
            LoadErrorPanel.Visibility = Visibility.Collapsed;
            CardsRow.Visibility = Visibility.Visible;
            ListsScroll.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            // F6 (việc 104): lỗi tải → panel lỗi inline theo §A7 (không văng lên handler toàn cục).
            LoadErrorText.Text = $"Không tải được danh sách việc — {ex.Message}.";
            LoadErrorPanel.Visibility = Visibility.Visible;
            CardsRow.Visibility = Visibility.Collapsed;
            ListsScroll.Visibility = Visibility.Collapsed;
        }
    }

    private void Retry_Click(object sender, RoutedEventArgs e) => Refresh();

    private void RefreshCore()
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
        // U-S0-2: dòng phụ ngữ cảnh 13px TextSub dưới mỗi số lớn (§C S0).
        var todayDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var maxOverdueDays = over.Count == 0 ? 0 : over.Max(t => todayDate.DayNumber - t.DueDate.DayNumber);
        SubOverdue.Text = over.Count == 0 ? "Chưa có việc quá hạn" : $"Việc quá hạn lâu nhất {maxOverdueDays} ngày";
        var notStarted = today.Count(t => t.Status == WorkTaskStatus.Moi);
        SubToday.Text = today.Count == 0 ? "Chưa có việc hôm nay" : $"{notStarted} việc chưa bắt đầu";
        // "Chờ lâu nhất" = số ngày từ lần cập nhật gần nhất của việc chờ nghiệm thu
        // (không có mốc "vào chờ nghiệm thu" riêng trong DB — dùng UpdatedAtUtc làm mốc).
        var maxWaitingDays = waiting.Count == 0 ? 0 : waiting.Max(t => Math.Max(0, todayDate.DayNumber - DateOnly.FromDateTime(t.UpdatedAtUtc).DayNumber));
        SubWaiting.Text = waiting.Count == 0 ? "Chưa có việc chờ nghiệm thu" : $"Chờ lâu nhất {maxWaitingDays} ngày";

        OverdueList.Children.Clear();
        TodayList.Children.Clear();
        UpcomingList.Children.Clear();
        WaitingList.Children.Clear();
        void Add(StackPanel p, WorkTask t)
        {
            if (_filter == "overdue" && !t.IsOverdue) return;
            if (_filter == "today" && t.DueDate != DateOnly.FromDateTime(DateTime.UtcNow)) return;
            if (_filter == "waiting" && t.Status != WorkTaskStatus.ChoNghiemThu) return;
            // F3 (việc 104): "attention" = quá hạn HOẶC chờ nghiệm thu (hợp 2 nhóm).
            if (_filter == "attention" && !(t.IsOverdue || t.Status == WorkTaskStatus.ChoNghiemThu)) return;
            p.Children.Add(ViewHelper.TaskRow(t, svc, onOpen: x => AppState.Main.Show("Detail", x.Id), showActions: true));
        }
        foreach (var t in over) Add(OverdueList, t);
        foreach (var t in today) Add(TodayList, t);
        foreach (var t in upcomingRest) Add(UpcomingList, t);
        foreach (var t in waiting) Add(WaitingList, t);
        // B2: trống → ẩn cả 4 tiêu đề mục tĩnh, chỉ hiện EmptyText (§A7).
        var isEmpty = over.Count + today.Count + upcomingRest.Count + waiting.Count == 0;
        EmptyText.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
        var headers = isEmpty ? Visibility.Collapsed : Visibility.Visible;
        HeaderOverdue.Visibility = headers;
        HeaderToday.Visibility = headers;
        HeaderUpcoming.Visibility = headers;
        HeaderWaiting.Visibility = headers;
    }

    /// <summary>F3 (việc 104): đặt bộ lọc từ ngoài (nút "Xem tất cả" ở panel thông báo).
    /// "attention" = quá hạn HOẶC chờ nghiệm thu. Không đổi hành vi 3 thẻ số.</summary>
    public void SetFilter(string filter)
    {
        _filter = filter;
        Refresh();
    }

    private void QuickCreate_Click(object sender, RoutedEventArgs e) => AppState.Main.Show("Edit", null, null, quickCreate: true);
    private void CardOverdue_Click(object sender, RoutedEventArgs e) { _filter = _filter == "overdue" ? "all" : "overdue"; Refresh(); }
    private void CardToday_Click(object sender, RoutedEventArgs e) { _filter = _filter == "today" ? "all" : "today"; Refresh(); }
    private void CardWaiting_Click(object sender, RoutedEventArgs e) { _filter = _filter == "waiting" ? "all" : "waiting"; Refresh(); }
}
