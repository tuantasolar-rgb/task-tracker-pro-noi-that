using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R5 — S0 Việc hôm nay (viết lại sạch từ V2-15 TodayView, sửa sẵn F3/F6):
/// 3 thẻ số bấm để lọc (quá hạn đỏ RedText, hôm nay, chờ nghiệm thu) + dòng phụ
/// ngữ cảnh 13px (B4/U-S0-2); "Xem tất cả" lọc attention = quá hạn HOẶC chờ
/// nghiệm thu (F3); danh sách 4 nhóm (quá hạn / hôm nay / sắp tới / chờ nghiệm
/// thu — chờ nghiệm thu tách riêng nên không mất khỏi S0 kể cả hạn xa);
/// thanh tiến độ thẻ việc 10px, chip vàng "Thiếu vật tư" (TaskCard);
/// màn trống ẩn tiêu đề mục tĩnh, chỉ hiện empty text + nút "+ Tạo việc nhanh" (B2);
/// lỗi tải theo §A7: giữ tiêu đề, hiện lỗi thật + nút "Thử lại" (F6).
/// Là màn mở mặc định của Thợ (MainWindow route Navigation.Today).
/// </summary>
public sealed class TodayView : UserControl
{
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly Action<WorkTask> _openTask;
    private readonly Action _createTask;

    private string _filter = "all"; // all | overdue | today | waiting | attention

    private readonly TextBlock _numOverdue = new() { FontSize = 36, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock _subOverdue = new() { FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock _numToday = new() { FontSize = 36, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock _subToday = new() { FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock _numWaiting = new() { FontSize = 36, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock _subWaiting = new() { FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock _emptyText = new() { FontSize = 16, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 24, 0, 0) };
    private readonly TextBlock _headerOverdue = new() { Text = "Quá hạn", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 8, 0, 8) };
    private readonly TextBlock _headerToday = new() { Text = "Hôm nay", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 8, 0, 8) };
    private readonly TextBlock _headerUpcoming = new() { Text = "Sắp tới (1–3 ngày)", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 8, 0, 8) };
    private readonly TextBlock _headerWaiting = new() { Text = "Chờ nghiệm thu", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 8, 0, 8) };
    private readonly StackPanel _overdueList = new();
    private readonly StackPanel _todayList = new();
    private readonly StackPanel _upcomingList = new();
    private readonly StackPanel _waitingList = new();
    private readonly StackPanel _errorPanel = new() { Visibility = Visibility.Collapsed, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _errorText = new() { FontSize = 14, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxWidth = 480 };
    private readonly StackPanel _listsStack = new();

    public TodayView(AppDb db, Action<WorkTask> openTask, Action createTask)
    {
        _db = db;
        _svc = new TaskService(db);
        _openTask = openTask;
        _createTask = createTask;
        Background = TaskCard.Brush("AppBg", "#F8FAFC");

        var root = new Grid { Margin = new Thickness(24) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var titleRow = new DockPanel();
        titleRow.Children.Add(new TextBlock { Text = "Việc hôm nay của tôi", FontSize = 22, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
        var quickCreate = new Button { Content = "+ Tạo việc nhanh", Style = TaskCard.TryStyle("PrimaryButton"), HorizontalAlignment = HorizontalAlignment.Right };
        quickCreate.Click += (_, _) => _createTask();
        DockPanel.SetDock(quickCreate, Dock.Right);
        titleRow.Children.Add(quickCreate);
        root.Children.Add(titleRow);

        var desc = new TextBlock { Text = "Việc hôm nay: việc của bạn chưa xong, quá hạn lên đầu.", FontSize = 13, Margin = new Thickness(0, 4, 0, 0) };
        desc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        Grid.SetRow(desc, 1);
        root.Children.Add(desc);

        var cards = new UniformGrid { Columns = 3, Margin = new Thickness(0, 16, 0, 16) };
        cards.Children.Add(CardButton("Việc quá hạn", _numOverdue, _subOverdue, "overdue", TaskCard.Brush("RedText", "#DC2626")));
        cards.Children.Add(CardButton("Việc hôm nay", _numToday, _subToday, "today", TaskCard.Brush("TextMain", "#0F172A")));
        cards.Children.Add(CardButton("Việc chờ nghiệm thu", _numWaiting, _subWaiting, "waiting", TaskCard.Brush("TextMain", "#0F172A")));
        Grid.SetRow(cards, 2);
        root.Children.Add(cards);

        _emptyText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _headerOverdue.Foreground = TaskCard.Brush("RedText", "#DC2626");
        _errorText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        var retry = new Button { Content = "Thử lại", Style = TaskCard.TryStyle("SecondaryButton"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
        retry.Click += (_, _) => Refresh();
        _errorPanel.Children.Add(_errorText);
        _errorPanel.Children.Add(retry);
        Grid.SetRow(_errorPanel, 3);

        var viewAll = new Button { Content = "Xem tất cả (quá hạn + chờ nghiệm thu)", Style = TaskCard.TryStyle("TextButton"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8) };
        viewAll.Click += (_, _) => { _filter = "attention"; Refresh(); };
        _listsStack.Children.Add(viewAll);
        _listsStack.Children.Add(_emptyText);
        _listsStack.Children.Add(_headerOverdue);
        _listsStack.Children.Add(_overdueList);
        _listsStack.Children.Add(_headerToday);
        _listsStack.Children.Add(_todayList);
        _listsStack.Children.Add(_headerUpcoming);
        _listsStack.Children.Add(_upcomingList);
        _listsStack.Children.Add(_headerWaiting);
        _listsStack.Children.Add(_waitingList);
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _listsStack };
        Grid.SetRow(scroll, 3);
        root.Children.Add(scroll);
        root.Children.Add(_errorPanel);
        Content = root;
    }

    private Button CardButton(string label, TextBlock num, TextBlock sub, string filter, System.Windows.Media.SolidColorBrush numColor)
    {
        num.Foreground = numColor;
        sub.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = label, FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, Foreground = TaskCard.Brush("TextSub", "#5E6E83") });
        stack.Children.Add(num);
        stack.Children.Add(sub);
        var b = new Button
        {
            Margin = new Thickness(0, 0, 8, 0),
            Padding = new Thickness(16),
            Content = stack,
            Background = TaskCard.Brush("CardBg", "#FFFFFF"),
            BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(1),
        };
        b.Click += (_, _) => { _filter = _filter == filter ? "all" : filter; Refresh(); };
        return b;
    }

    /// <summary>R8: mở S0 đã lọc attention (quá hạn HOẶC chờ nghiệm thu) —
    /// đích của "Xem tất cả" ở panel chuông (cùng đích với nút "Xem tất cả" ở S0).</summary>
    public void ShowAttention()
    {
        _filter = "attention";
        Refresh();
    }

    public void Refresh()
    {
        try
        {
            var user = AppState.Tasks!.CurrentUser;
            var groups = _svc.TodayFor(user.Id);
            // TodayFor gộp việc chờ nghiệm thu vào Upcoming (kể cả hạn xa) — S0
            // tách riêng thành nhóm Chờ nghiệm thu để không mất khỏi màn (F6).
            var waiting = groups.Upcoming.Where(t => t.Status == WorkTaskStatus.ChoNghiemThu).ToList();
            var upcomingOnly = groups.Upcoming.Where(t => t.Status != WorkTaskStatus.ChoNghiemThu).ToList();
            // Việc 150 (F9/R11): số "quá hạn lâu nhất N ngày" tính theo ngày VN.
            var today = LocalDate.Today();
            var maxOverdue = groups.Overdue.Count > 0 ? today.DayNumber - groups.Overdue.Min(t => t.DueDate.DayNumber) : 0;
            _numOverdue.Text = groups.Overdue.Count.ToString();
            _subOverdue.Text = groups.Overdue.Count > 0 ? $"Việc quá hạn lâu nhất {maxOverdue} ngày" : "Không có việc quá hạn";
            _numToday.Text = groups.Today.Count.ToString();
            _subToday.Text = $"{groups.Today.Count(t => t.Status == WorkTaskStatus.Moi)} việc chưa bắt đầu";
            var maxWaiting = waiting.Count > 0
                ? waiting.Max(t => Math.Max(0, today.DayNumber - DateOnly.FromDateTime(t.UpdatedAtUtc).DayNumber))
                : 0;
            _numWaiting.Text = waiting.Count.ToString();
            _subWaiting.Text = waiting.Count > 0 ? $"Chờ lâu nhất {maxWaiting} ngày" : "Không có việc chờ nghiệm thu";

            _overdueList.Children.Clear();
            _todayList.Children.Clear();
            _upcomingList.Children.Clear();
            _waitingList.Children.Clear();
            var lists = new Dictionary<string, (StackPanel Panel, TextBlock Header, List<WorkTask> Tasks)>
            {
                ["overdue"] = (_overdueList, _headerOverdue, groups.Overdue),
                ["today"] = (_todayList, _headerToday, groups.Today),
                ["upcoming"] = (_upcomingList, _headerUpcoming, upcomingOnly),
                ["waiting"] = (_waitingList, _headerWaiting, waiting),
            };
            var total = 0;
            foreach (var (key, (panel, header, tasks)) in lists)
            {
                var show = _filter switch
                {
                    "all" => true,
                    "overdue" => key == "overdue",
                    "today" => key == "today",
                    "waiting" => key == "waiting",
                    "attention" => key is "overdue" or "waiting",
                    _ => true,
                };
                header.Visibility = show && tasks.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                panel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                if (!show) continue;
                foreach (var t in tasks)
                {
                    panel.Children.Add(TaskCard.Build(t, _svc, _openTask, showActions: true, Refresh));
                    total++;
                }
            }

            // B2: trống → ẩn mọi tiêu đề mục tĩnh, chỉ hiện empty text + nút tạo nhanh trên đầu màn.
            var isEmpty = total == 0;
            _emptyText.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
            _emptyText.Text = _filter == "all"
                ? "Chưa có việc nào hôm nay. Bấm + Tạo việc nhanh để thêm."
                : "Không có việc nào khớp bộ lọc đã chọn.";
            _listsStack.Visibility = Visibility.Visible;
            _errorPanel.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            // F6 / §A7: giữ tiêu đề màn, hiện lỗi thật + "Thử lại" (không lặng lẽ hiện trống).
            _listsStack.Visibility = Visibility.Collapsed;
            _errorText.Text = "Không tải được việc hôm nay — " + ex.Message + ".";
            _errorPanel.Visibility = Visibility.Visible;
        }
    }
}
