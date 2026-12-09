// S2 — Bảng tiến độ (Kanban). Cột = giai đoạn thi công (8 giai đoạn), chip = trạng thái.
// Kéo-thả thẻ sang cột khác để đổi giai đoạn (desktop, có xác nhận + ghi lịch sử).

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class KanbanView : UserControl, IRefreshable
{
    private bool _reloadingPicker;
    // V2-15 T10 (§D5): chế độ xem — Kanban (mặc định, 4 cột của T4) · Tải theo người.
    private bool _workloadMode;

    public KanbanView() => InitializeComponent();

    public void Refresh()
    {
        // V2-15 T10 (§D5): nút chế độ đang chọn tô màu (mẫu S11/D2).
        KanbanModeButton.Style = (Style)Application.Current.Resources[_workloadMode ? "SecondaryButton" : "PrimaryButton"];
        WorkloadModeButton.Style = (Style)Application.Current.Resources[_workloadMode ? "PrimaryButton" : "SecondaryButton"];
        var svc = AppState.Tasks;
        var projects = svc.ListProjects();
        // O3: nạp lại danh sách dự án mỗi lần Refresh (giữ lựa chọn đang chọn).
        var sel = (ProjectPicker.SelectedItem as ComboBoxItem)?.Tag as long?;
        _reloadingPicker = true;
        ProjectPicker.Items.Clear();
        foreach (var p in projects) ProjectPicker.Items.Add(new ComboBoxItem { Content = p.Name, Tag = p.Id });
        ProjectPicker.SelectedItem = ProjectPicker.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long)i.Tag! == sel)
            ?? (ProjectPicker.Items.Count > 0 ? ProjectPicker.Items[0] : null);
        _reloadingPicker = false;
        if (ProjectPicker.SelectedItem is not ComboBoxItem selItem || selItem.Tag is not long projectId)
        {
            EmptyPanel.Visibility = Visibility.Visible;
            ColumnsScroll.Visibility = Visibility.Collapsed;
            WorkloadScroll.Visibility = Visibility.Collapsed;
            ColumnsPanel.Children.Clear();
            WorkloadPanel.Children.Clear();
            return;
        }
        if (_workloadMode)
        {
            // Workload: lưới vẫn hiện khi dự án chưa có việc nào (toàn ô "–") —
            // đó chính là thông tin (không ai quá tải), không hiện EmptyPanel.
            EmptyPanel.Visibility = Visibility.Collapsed;
            ColumnsScroll.Visibility = Visibility.Collapsed;
            WorkloadScroll.Visibility = Visibility.Visible;
            RenderWorkload(projectId);
            return;
        }
        WorkloadScroll.Visibility = Visibility.Collapsed;
        var (tasks, _) = svc.ListTasks(new TaskFilter { ProjectId = projectId, PageSize = 1000 });
        // §A7: dự án chưa có việc nào → 1 câu + nút Tạo việc mới (không hiện 4 cột trống).
        EmptyPanel.Visibility = tasks.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ColumnsScroll.Visibility = tasks.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        ColumnsPanel.Children.Clear();
        // V2-15 T4 (§C S2, hạng 10): 8 giai đoạn gộp hiển thị thành 4 cột — mỗi cột
        // chứa 2 giai đoạn, mỗi giai đoạn là 1 nhóm con trong cột (tiêu đề nhóm
        // 13px TextSub + số việc). Giai đoạn thật vẫn giữ 8 giá trị trong DB.
        foreach (var (column, columnName, stages) in KanbanColumns.All)
        {
            var colTasks = tasks.Where(t => KanbanColumns.ColumnOf(t.Stage) == column).ToList();
            var col = new Border
            {
                // I6: nền cột dùng nền cột token (§A1: #EDEFF2 sáng / #0F1117 tối),
                // thẻ dùng nền thẻ trắng (TaskRow CardBg) — thẻ nổi khỏi cột.
                Background = (SolidColorBrush)Application.Current.Resources["KanbanColumnBg"],
                BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Width = 280,
                Margin = new Thickness(0, 0, 16, 0),
                Padding = new Thickness(16),
                AllowDrop = true,
                Tag = column
            };
            col.Drop += Column_Drop;
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = columnName, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
            stack.Children.Add(new TextBlock
            {
                Text = colTasks.Count + " việc",
                FontSize = 13,
                // V2-15 T13: số việc trên nền cột dùng TextMain (TextSub trên nền
                // cột #EDEFF2 chỉ 4,13:1 — cùng lý do I7 của T4).
                Foreground = (SolidColorBrush)Application.Current.Resources["TextMain"],
                Margin = new Thickness(0, 0, 0, 12)
            });
            foreach (var stage in stages)
            {
                var stageTasks = colTasks.Where(t => t.Stage == stage).ToList();
                // Nhóm con = 1 giai đoạn: tiêu đề nhóm 13px TextSub + số việc,
                // là đích thả chính xác (thả vào nhóm nào → đổi đúng giai đoạn đó).
                var group = new Border
                {
                    AllowDrop = true,
                    Tag = stage,
                    Margin = new Thickness(0, 0, 0, 12),
                    Padding = new Thickness(8),
                    Background = Brushes.Transparent
                };
                group.Drop += StageGroup_Drop;
                var groupStack = new StackPanel();
                groupStack.Children.Add(new TextBlock
                {
                    Text = $"{StageNames.NameOf(stage)} · {stageTasks.Count} việc",
                    FontSize = 13,
                    // V2-15 T13: tiêu đề nhóm trên nền cột dùng TextMain (TextSub
                    // trên nền cột #EDEFF2 chỉ 4,13:1 — cùng lý do I7 của T4).
                    Foreground = (SolidColorBrush)Application.Current.Resources["TextMain"],
                    Margin = new Thickness(0, 0, 0, 8)
                });
                if (stageTasks.Count == 0)
                {
                    // I7: nhóm trống hiện gợi ý kéo thẻ. Dùng TextMain thay vì TextSub:
                    // T2 đo TextSub #64748B trên nền cột #EDEFF2 chỉ 4,13:1 (< 4,5:1),
                    // TextMain đạt 15,5:1 — xem Completion summary của ticket T4.
                    groupStack.Children.Add(new TextBlock
                    {
                        Text = "Kéo thẻ vào đây.",
                        FontSize = 13,
                        Foreground = (SolidColorBrush)Application.Current.Resources["TextMain"],
                        Margin = new Thickness(0, 0, 0, 8)
                    });
                }
                foreach (var t in stageTasks)
                {
                    var card = ViewHelper.TaskRow(t, svc, onOpen: x => AppState.Main.Show("Detail", x.Id));
                    card.Tag = t;
                    card.MouseMove += Card_MouseMove;
                    groupStack.Children.Add(card);
                }
                group.Child = groupStack;
                stack.Children.Add(group);
            }
            col.Child = new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            ColumnsPanel.Children.Add(col);
        }
    }

    private void Card_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        if (sender is Border card && card.Tag is WorkTask t)
            DragDrop.DoDragDrop(card, t.Id.ToString(), DragDropEffects.Move);
    }

    /// <summary>Thả vào nhóm giai đoạn trong cột → đổi đúng giai đoạn của nhóm đó.</summary>
    private void StageGroup_Drop(object sender, DragEventArgs e)
    {
        if (sender is not Border group || group.Tag is not Stage stage) return;
        e.Handled = true;
        DropToStage(e, stage);
    }

    /// <summary>Thả vào khoảng trống của cột → đổi về giai đoạn đầu của cột
    /// (VD cột "Thi công" → "Thi công thô").</summary>
    private void Column_Drop(object sender, DragEventArgs e)
    {
        if (sender is not Border col || col.Tag is not KanbanColumn column) return;
        DropToStage(e, KanbanColumns.DefaultStage(column));
    }

    private void DropToStage(DragEventArgs e, Stage stage)
    {
        if (!e.Data.GetDataPresent(DataFormats.Text)) return;
        var taskId = long.Parse((string)e.Data.GetData(DataFormats.Text));
        var svc = AppState.Tasks;
        var task = svc.GetTask(taskId);
        if (task is null || task.Stage == stage) return;
        if (MessageBox.Show($"Chuyển {task.Code} sang giai đoạn “{StageNames.NameOf(stage)}”?",
                "Đổi giai đoạn", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        ViewHelper.Run(() =>
        {
            svc.UpdateTask(task.Id, task.Title, task.Location, task.AssigneeId, task.DueDate,
                task.StartDate, task.Priority, stage, task.Description, task.SupporterId);
            AppState.MarkSaved();
            Refresh();
        });
    }

    private void ProjectPicker_Changed(object sender, SelectionChangedEventArgs e) { if (_reloadingPicker) return; if (IsLoaded) Refresh(); }
    private void Create_Click(object sender, RoutedEventArgs e)
    {
        var projectId = (ProjectPicker.SelectedItem as ComboBoxItem)?.Tag as long?;
        AppState.Main.Show("Edit", null, projectId);
    }

    // ---------- V2-15 T10 (§D5): chế độ Tải theo người (Workload) ----------

    /// <summary>Lưới Workload: hàng = từng người đang hoạt động, cột = 7 ngày tới
    /// (từ hôm nay); ô = số việc ĐANG LÀM của người đó hạn ngày đó. Dùng chung bộ
    /// chọn dự án với Kanban (chỉ tính việc của dự án đang chọn). Ô vượt ngưỡng →
    /// nền vàng nhạt (ChipYellowBg), vượt 1,5× ngưỡng → nền đỏ nhạt (ChipRedBg),
    /// ô trống hiện "–". Bấm ô → mở S1 đã lọc theo người + ngày đó.</summary>
    private void RenderWorkload(long projectId)
    {
        var svc = AppState.Tasks;
        var users = svc.ListUsers();
        var (tasks, _) = svc.ListTasks(new TaskFilter { ProjectId = projectId, PageSize = 1000 });
        var threshold = svc.Settings.WorkloadDailyThreshold;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        WorkloadPanel.Children.Clear();
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        for (var d = 0; d < Workload.DaysShown; d++)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
        foreach (var _ in users) grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
        AddWorkloadCell(grid, 0, 0, "Người", bold: true);
        for (var d = 0; d < Workload.DaysShown; d++)
        {
            var day = today.AddDays(d);
            AddWorkloadCell(grid, d + 1, 0, $"{WeekdayShort(day)} {day:dd/MM}", bold: d == 0);
        }
        for (var r = 0; r < users.Count; r++)
        {
            var user = users[r];
            AddWorkloadCell(grid, 0, r + 1, user.Name, alignLeft: true);
            for (var d = 0; d < Workload.DaysShown; d++)
            {
                var day = today.AddDays(d);
                var count = Workload.CountForDay(tasks, user.Id, day);
                var level = Workload.LevelOf(count, threshold);
                var cell = AddWorkloadCell(grid, d + 1, r + 1,
                    count == 0 ? "–" : count.ToString(),
                    backgroundKey: level switch
                    {
                        WorkloadLevel.Over => "ChipYellowBg",
                        WorkloadLevel.Severe => "ChipRedBg",
                        _ => "CardBg"
                    },
                    dimmed: count == 0);
                cell.Cursor = Cursors.Hand;
                cell.ToolTip = $"{user.Name} — {day:dd/MM/yyyy}: {count} việc đang làm (ngưỡng {threshold}/ngày)";
                cell.MouseLeftButtonUp += (_, _) => AppState.Main.ShowList(new TaskFilter
                {
                    ProjectId = projectId,
                    AssigneeId = user.Id,
                    DueDate = day
                });
            }
        }
        // Khung ngoài cấp viền trên + trái; mỗi ô cấp viền phải + dưới → lưới liền mạch.
        WorkloadPanel.Children.Add(new Border
        {
            BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
            BorderThickness = new Thickness(1, 1, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = grid
        });
        WorkloadPanel.Children.Add(new TextBlock
        {
            Text = $"Ngưỡng tải: {threshold} việc/ngày (đổi trong Cài đặt → Chung) — ô vàng = vượt ngưỡng, ô đỏ = vượt 1,5× ngưỡng. Bấm ô để xem việc của người đó hạn ngày đó.",
            FontSize = 13,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            Margin = new Thickness(0, 12, 0, 0),
            TextWrapping = TextWrapping.Wrap
        });
    }

    /// <summary>1 ô lưới Workload: viền phải + dưới, chữ 13px căn giữa (tên người
    /// căn trái), cao 36px. Trả về Border để gắn bấm/tooltip.</summary>
    private static Border AddWorkloadCell(Grid grid, int column, int row, string text,
        bool bold = false, bool alignLeft = false, string backgroundKey = "CardBg", bool dimmed = false)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = 13,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            Foreground = (SolidColorBrush)Application.Current.Resources[dimmed ? "TextSub" : "TextMain"],
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = alignLeft ? HorizontalAlignment.Left : HorizontalAlignment.Center,
            Margin = new Thickness(8, 0, 8, 0)
        };
        var cell = new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources[backgroundKey],
            BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
            BorderThickness = new Thickness(0, 0, 1, 1),
            Child = label
        };
        Grid.SetColumn(cell, column);
        Grid.SetRow(cell, row);
        grid.Children.Add(cell);
        return cell;
    }

    private static string WeekdayShort(DateOnly day) => day.DayOfWeek switch
    {
        DayOfWeek.Monday => "T2",
        DayOfWeek.Tuesday => "T3",
        DayOfWeek.Wednesday => "T4",
        DayOfWeek.Thursday => "T5",
        DayOfWeek.Friday => "T6",
        DayOfWeek.Saturday => "T7",
        _ => "CN"
    };

    private void KanbanMode_Click(object sender, RoutedEventArgs e) { _workloadMode = false; Refresh(); }
    private void WorkloadMode_Click(object sender, RoutedEventArgs e) { _workloadMode = true; Refresh(); }
}
