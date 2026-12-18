using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R5 — S2 Bảng tiến độ (viết lại sạch từ V2-15 KanbanView):
/// 4 cột gộp 8 giai đoạn (chỉ gộp hiển thị, dữ liệu Stage giữ 8 giá trị);
/// mỗi cột 2 nhóm giai đoạn, nhóm trống có dòng "Kéo thẻ vào đây.";
/// kéo-thả đổi giai đoạn có xác nhận + ghi lịch sử (TaskService.MoveStage);
/// chế độ [Kanban | Tải theo người];
/// Workload: lưới người × 7 ngày từ hôm nay, ô = số việc Đang làm hạn ngày đó,
/// ngưỡng mặc định 3 việc/ngày (đổi được ở Cài đặt → Chung), vượt ngưỡng nền vàng,
/// vượt 1,5× nền đỏ, ô trống "–", bấm ô mở S1 đã lọc người + ngày;
/// dự án chưa có việc nào → "Chưa có việc nào trong dự án này." + nút "Tạo việc".
/// </summary>
public sealed class KanbanView : UserControl
{
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly Action<WorkTask> _openTask;
    private readonly Action<TaskFilter> _showTaskList;
    private readonly Action _createTask;

    private bool _reloadingPicker;
    private bool _workloadMode;

    private readonly Button _kanbanModeButton = new() { Content = "Kanban" };
    private readonly Button _workloadModeButton = new() { Content = "Tải theo người", Margin = new Thickness(8, 0, 0, 0) };
    private readonly ComboBox _projectPicker = new() { Width = 300 };
    private readonly StackPanel _emptyPanel = new() { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 24, 0, 0) };
    private readonly ScrollViewer _columnsScroll = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
    private readonly StackPanel _columnsPanel = new() { Orientation = Orientation.Horizontal };
    private readonly ScrollViewer _workloadScroll = new() { Visibility = Visibility.Collapsed, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly StackPanel _workloadPanel = new();

    public KanbanView(AppDb db, Action<WorkTask> openTask, Action<TaskFilter> showTaskList, Action createTask)
    {
        _db = db;
        _svc = new TaskService(db);
        _openTask = openTask;
        _showTaskList = showTaskList;
        _createTask = createTask;
        Background = TaskCard.Brush("AppBg", "#F8FAFC");

        var root = new Grid { Margin = new Thickness(24) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var titleRow = new DockPanel();
        titleRow.Children.Add(new TextBlock { Text = "Bảng tiến độ", FontSize = 22, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
        var create = new Button { Content = "+ Tạo việc", Style = TaskCard.TryStyle("PrimaryButton"), HorizontalAlignment = HorizontalAlignment.Right };
        create.Click += (_, _) => _createTask();
        DockPanel.SetDock(create, Dock.Right);
        titleRow.Children.Add(create);
        root.Children.Add(titleRow);

        var desc = new TextBlock { Text = "Kéo-thả thẻ sang cột khác để đổi giai đoạn thi công.", FontSize = 14, Margin = new Thickness(0, 4, 0, 0) };
        desc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        Grid.SetRow(desc, 1);
        root.Children.Add(desc);

        var modes = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        modes.Children.Add(_kanbanModeButton);
        modes.Children.Add(_workloadModeButton);
        _kanbanModeButton.Click += (_, _) => { _workloadMode = false; Refresh(); };
        _workloadModeButton.Click += (_, _) => { _workloadMode = true; Refresh(); };
        Grid.SetRow(modes, 2);
        root.Children.Add(modes);

        var pickerRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 16) };
        pickerRow.Children.Add(new TextBlock { Text = "Dự án:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        pickerRow.Children.Add(_projectPicker);
        var hint = new TextBlock { Text = "4 cột gộp 8 giai đoạn thi công, chip trên thẻ = trạng thái. Thả thẻ vào nhóm giai đoạn trong cột để đổi giai đoạn.", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
        hint.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        pickerRow.Children.Add(hint);
        _projectPicker.SelectionChanged += (_, _) => { if (_reloadingPicker) return; if (IsLoaded) Refresh(); };
        Grid.SetRow(pickerRow, 3);
        root.Children.Add(pickerRow);

        var emptyText = new TextBlock { Text = "Chưa có việc nào trong dự án này.", FontSize = 16 };
        emptyText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        var emptyCreate = new Button { Content = "+ Tạo việc mới", Style = TaskCard.TryStyle("SecondaryButton"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) };
        emptyCreate.Click += (_, _) => _createTask();
        _emptyPanel.Children.Add(emptyText);
        _emptyPanel.Children.Add(emptyCreate);
        Grid.SetRow(_emptyPanel, 4);
        root.Children.Add(_emptyPanel);

        _columnsScroll.Content = _columnsPanel;
        Grid.SetRow(_columnsScroll, 4);
        root.Children.Add(_columnsScroll);
        _workloadScroll.Content = _workloadPanel;
        Grid.SetRow(_workloadScroll, 4);
        root.Children.Add(_workloadScroll);
        Content = root;
    }

    public void Refresh()
    {
        _kanbanModeButton.Style = TaskCard.TryStyle(_workloadMode ? "SecondaryButton" : "PrimaryButton");
        _workloadModeButton.Style = TaskCard.TryStyle(_workloadMode ? "PrimaryButton" : "SecondaryButton");
        var sel = (_projectPicker.SelectedItem as ComboBoxItem)?.Tag as long?;
        _reloadingPicker = true;
        _projectPicker.Items.Clear();
        foreach (var p in _svc.ListProjects()) _projectPicker.Items.Add(new ComboBoxItem { Content = p.Name, Tag = p.Id });
        _projectPicker.SelectedItem = _projectPicker.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long)i.Tag! == sel)
            ?? (_projectPicker.Items.Count > 0 ? _projectPicker.Items[0] : null);
        _reloadingPicker = false;
        if (_projectPicker.SelectedItem is not ComboBoxItem selItem || selItem.Tag is not long projectId)
        {
            _emptyPanel.Visibility = Visibility.Visible;
            _columnsScroll.Visibility = Visibility.Collapsed;
            _workloadScroll.Visibility = Visibility.Collapsed;
            _columnsPanel.Children.Clear();
            _workloadPanel.Children.Clear();
            return;
        }

        if (_workloadMode)
        {
            _emptyPanel.Visibility = Visibility.Collapsed;
            _columnsScroll.Visibility = Visibility.Collapsed;
            _workloadScroll.Visibility = Visibility.Visible;
            RenderWorkload(projectId);
            return;
        }

        _workloadScroll.Visibility = Visibility.Collapsed;
        var (tasks, _) = _svc.ListTasks(new TaskFilter { ProjectId = projectId, PageSize = 1000 });
        _emptyPanel.Visibility = tasks.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        _columnsScroll.Visibility = tasks.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        _columnsPanel.Children.Clear();
        foreach (var (column, columnName, stages) in KanbanColumns.All)
        {
            var colTasks = tasks.Where(t => KanbanColumns.ColumnOf(t.Stage) == column).ToList();
            var col = new Border
            {
                Background = TaskCard.Brush("KanbanColumnBg", "#EDEFF2"),
                BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Width = 280,
                Margin = new Thickness(0, 0, 16, 0),
                Padding = new Thickness(16),
                AllowDrop = true,
                Tag = column,
            };
            col.Drop += ColumnDrop;
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = columnName, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
            var countText = new TextBlock { Text = colTasks.Count + " việc", FontSize = 13, Margin = new Thickness(0, 0, 0, 12) };
            countText.Foreground = TaskCard.Brush("TextMain", "#0F172A");
            stack.Children.Add(countText);
            foreach (var stage in stages)
            {
                var stageTasks = colTasks.Where(t => t.Stage == stage).ToList();
                var group = new Border { AllowDrop = true, Tag = stage, Margin = new Thickness(0, 0, 0, 12), Padding = new Thickness(8), Background = System.Windows.Media.Brushes.Transparent };
                group.Drop += StageGroupDrop;
                var groupStack = new StackPanel();
                var groupTitle = new TextBlock { Text = $"{StageNames.NameOf(stage)} · {stageTasks.Count} việc", FontSize = 13, Margin = new Thickness(0, 0, 0, 8) };
                groupTitle.Foreground = TaskCard.Brush("TextMain", "#0F172A");
                groupStack.Children.Add(groupTitle);
                if (stageTasks.Count == 0)
                {
                    var empty = new TextBlock { Text = "Kéo thẻ vào đây.", FontSize = 13, Margin = new Thickness(0, 0, 0, 8) };
                    empty.Foreground = TaskCard.Brush("TextMain", "#0F172A");
                    groupStack.Children.Add(empty);
                }

                foreach (var t in stageTasks)
                {
                    var card = TaskCard.Build(t, _svc, _openTask, showActions: false, Refresh);
                    card.Tag = t;
                    card.MouseMove += CardMouseMove;
                    groupStack.Children.Add(card);
                }

                group.Child = groupStack;
                stack.Children.Add(group);
            }

            col.Child = new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _columnsPanel.Children.Add(col);
        }
    }

    private void CardMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        if (sender is Border card && card.Tag is WorkTask t)
            DragDrop.DoDragDrop(card, t.Id.ToString(), DragDropEffects.Move);
    }

    private void StageGroupDrop(object sender, DragEventArgs e)
    {
        if (sender is not Border group || group.Tag is not Stage stage) return;
        e.Handled = true;
        DropToStage(e, stage);
    }

    private void ColumnDrop(object sender, DragEventArgs e)
    {
        if (sender is not Border col || col.Tag is not KanbanColumn column) return;
        DropToStage(e, KanbanColumns.DefaultStage(column));
    }

    private void DropToStage(DragEventArgs e, Stage stage)
    {
        if (!e.Data.GetDataPresent(DataFormats.Text)) return;
        if (!long.TryParse((string)e.Data.GetData(DataFormats.Text), out var taskId)) return;
        var task = _svc.GetTask(taskId);
        if (task is null || task.Stage == stage) return;
        if (MessageBox.Show($"Chuyển {task.Code} sang giai đoạn “{StageNames.NameOf(stage)}”?",
                "Đổi giai đoạn", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        TaskCard.Run(() =>
        {
            _svc.MoveStage(AppState.Tasks!.CurrentUser, task.Id, stage);
            Refresh();
        });
    }

    // ---------- Chế độ Tải theo người (Workload) ----------

    private void RenderWorkload(long projectId)
    {
        var users = _svc.ListUsers();
        var (tasks, _) = _svc.ListTasks(new TaskFilter { ProjectId = projectId, PageSize = 1000 });
        var threshold = _svc.Settings.WorkloadDailyThreshold;
        // Việc 154 (a): mốc "hôm nay" của lưới Workload = ngày VN (STD-N4).
        // Ngày UTC lệch 1 ngày trong khung 00:00–07:00 VN → cả 7 cột lệch.
        var today = LocalDate.Today();
        _workloadPanel.Children.Clear();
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
                        _ => "CardBg",
                    },
                    dimmed: count == 0);
                cell.Cursor = Cursors.Hand;
                cell.ToolTip = $"{user.Name} — {day:dd/MM/yyyy}: {count} việc đang làm (ngưỡng {threshold}/ngày)";
                cell.MouseLeftButtonUp += (_, _) => _showTaskList(new TaskFilter
                {
                    ProjectId = projectId,
                    AssigneeId = user.Id,
                    DueDate = day,
                });
            }
        }

        _workloadPanel.Children.Add(new Border
        {
            BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(1, 1, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = grid,
        });
        var note = new TextBlock
        {
            Text = $"Ngưỡng tải: {threshold} việc/ngày (đổi trong Cài đặt → Chung) — ô vàng = vượt ngưỡng, ô đỏ = vượt 1,5× ngưỡng. Bấm ô để xem việc của người đó hạn ngày đó.",
            FontSize = 13,
            Margin = new Thickness(0, 12, 0, 0),
        };
        note.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _workloadPanel.Children.Add(note);
    }

    private static TextBlock AddWorkloadCell(Grid grid, int col, int row, string text, bool bold = false, bool alignLeft = false, string? backgroundKey = null, bool dimmed = false)
    {
        var cell = new TextBlock
        {
            Text = text,
            FontSize = 13,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = alignLeft ? HorizontalAlignment.Left : HorizontalAlignment.Center,
            Padding = new Thickness(8, 0, 8, 0),
            Background = backgroundKey is null ? null : TaskCard.Brush(backgroundKey, "#FFFFFF"),
            Foreground = TaskCard.Brush(dimmed ? "TextSub" : "TextMain", dimmed ? "#5E6E83" : "#0F172A"),
        };
        var wrap = new Border
        {
            BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(0, 0, 1, 1),
            Child = cell,
        };
        Grid.SetColumn(wrap, col);
        Grid.SetRow(wrap, row);
        grid.Children.Add(wrap);
        return cell;
    }

    private static string WeekdayShort(DateOnly day) => day.DayOfWeek switch
    {
        DayOfWeek.Sunday => "CN",
        DayOfWeek.Monday => "T2",
        DayOfWeek.Tuesday => "T3",
        DayOfWeek.Wednesday => "T4",
        DayOfWeek.Thursday => "T5",
        DayOfWeek.Friday => "T6",
        _ => "T7",
    };
}
