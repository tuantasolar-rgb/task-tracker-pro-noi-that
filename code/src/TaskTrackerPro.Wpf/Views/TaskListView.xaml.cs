// S1 — Danh sách việc: tìm theo mã/tiêu đề + lọc + phân trang.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>V2-15 T10 (§D5): 3 chế độ xem của S1 — Danh sách (mặc định) · Bảng · Eisenhower.
/// Dùng chung hàng lọc + phân trang, không viết lọc riêng.</summary>
public enum TaskListMode { List = 0, Table = 1, Eisenhower = 2 }

public partial class TaskListView : UserControl, IRefreshable
{
    private int _page = 1;
    private int _total = 0;
    private bool _reloadingFilters;
    private bool _applyingPreset;
    // V2-15 T10 (§D5): chế độ xem đang chọn + cột sắp xếp của chế độ Bảng.
    private TaskListMode _mode = TaskListMode.List;
    private TaskSortColumn _tableSort = TaskSortColumn.DueDate;
    private bool _tableSortDesc;
    // V1.2: preset drill-down từ Dashboard — các trường không có control lọc trên S1
    // (CompletedFrom/To, VisibleToUserId) lưu ở đây để Refresh() dùng khi build TaskFilter.
    // Bất kỳ Filter_Changed nào của người dùng cũng xóa _preset.
    private TaskFilter? _preset;

    // V2-15 T4 (I4): control lọc tạo trong code để dùng mẫu hàng lọc chung
    // ViewHelper.FilterRow (§A6) — như InventoryView (T2).
    private readonly TextBox SearchBox = new() { Width = ViewHelper.FilterSearchWidth };
    private readonly ComboBox ProjectFilter = new() { Width = ViewHelper.FilterComboWidth };
    private readonly ComboBox UserFilter = new() { Width = ViewHelper.FilterComboWidth };
    private readonly ComboBox StatusFilter = new() { Width = ViewHelper.FilterComboWidth };
    private readonly ComboBox PriorityFilter = new() { Width = ViewHelper.FilterComboWidth };
    private readonly ComboBox SampleFilterBox = new() { Width = ViewHelper.FilterComboWidth };
    private readonly CheckBox OverdueOnly = new() { Content = "Quá hạn", VerticalAlignment = VerticalAlignment.Center };
    private readonly CheckBox WaitingOnly = new() { Content = "Chờ nghiệm thu", VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _resultCountText = new();
    // I5: placeholder cho ô tìm (WPF TextBox không có placeholder sẵn — phủ TextBlock
    // lên trên ô, ẩn khi đã gõ, cùng mẫu ZaloView.InputPlaceholder).
    private readonly TextBlock _searchPlaceholder = new()
    {
        Text = "Tìm theo tiêu đề, mã việc, tên thợ…",
        FontSize = 13,
        Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(8, 0, 0, 0),
        IsHitTestVisible = false
    };

    public TaskListView()
    {
        InitializeComponent();
        SearchBox.Text = "";
        SearchBox.TextChanged += Filter_Changed;
        SearchBox.TextChanged += (_, _) => _searchPlaceholder.Visibility =
            string.IsNullOrWhiteSpace(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        ProjectFilter.SelectionChanged += Filter_Changed;
        UserFilter.SelectionChanged += Filter_Changed;
        StatusFilter.SelectionChanged += Filter_Changed;
        PriorityFilter.SelectionChanged += Filter_Changed;
        SampleFilterBox.SelectionChanged += Filter_Changed;
        OverdueOnly.Checked += Filter_Changed;
        OverdueOnly.Unchecked += Filter_Changed;
        WaitingOnly.Checked += Filter_Changed;
        WaitingOnly.Unchecked += Filter_Changed;
        // Ô tìm + placeholder chồng lên nhau trong 1 Grid (placeholder trên, không bắt chuột).
        var searchGrid = new Grid { Width = ViewHelper.FilterSearchWidth };
        searchGrid.Children.Add(SearchBox);
        searchGrid.Children.Add(_searchPlaceholder);
        var clearButton = new Button { Content = "Xóa bộ lọc" };
        clearButton.Click += ClearFilter_Click;
        FilterRowHost.Content = ViewHelper.FilterRow(new UIElement[]
        {
            ViewHelper.FilterLabel("Tìm:"), searchGrid,
            ViewHelper.FilterLabel("Dự án:"), ProjectFilter,
            ViewHelper.FilterLabel("Người:"), UserFilter,
            ViewHelper.FilterLabel("Trạng thái:"), StatusFilter,
            ViewHelper.FilterLabel("Ưu tiên:"), PriorityFilter,
            ViewHelper.FilterLabel("Dữ liệu mẫu:"), SampleFilterBox,
            OverdueOnly, WaitingOnly,
        }, clearButton, _resultCountText);
        ProjectFilter.Items.Add(new ComboBoxItem { Content = "Mọi dự án", Tag = null });
        UserFilter.Items.Add(new ComboBoxItem { Content = "Mọi người", Tag = null });
        StatusFilter.Items.Add(new ComboBoxItem { Content = "Mọi trạng thái", Tag = null });
        PriorityFilter.Items.Add(new ComboBoxItem { Content = "Mọi ưu tiên", Tag = null });
        foreach (var s in Enum.GetValues<WorkTaskStatus>())
            StatusFilter.Items.Add(new ComboBoxItem { Content = TaskStatusNames.NameOf(s), Tag = s });
        foreach (var p in Enum.GetValues<Priority>())
            PriorityFilter.Items.Add(new ComboBoxItem { Content = PriorityNames.NameOf(p), Tag = p });
        ProjectFilter.SelectedIndex = 0; UserFilter.SelectedIndex = 0; StatusFilter.SelectedIndex = 0; PriorityFilter.SelectedIndex = 0;
        // V1.1: lọc dữ liệu mẫu — mặc định hiện cả thật lẫn mẫu.
        SampleFilterBox.Items.Add(new ComboBoxItem { Content = "Hiện cả thật và mẫu", Tag = SampleFilter.All });
        SampleFilterBox.Items.Add(new ComboBoxItem { Content = "Chỉ hiện dữ liệu mẫu", Tag = SampleFilter.OnlySamples });
        SampleFilterBox.Items.Add(new ComboBoxItem { Content = "Ẩn dữ liệu mẫu", Tag = SampleFilter.OnlyReal });
        SampleFilterBox.SelectedIndex = 0;
    }

    public void Refresh()
    {
        try
        {
            RefreshCore();
        }
        catch (Exception ex)
        {
            // §A7: lỗi tải → giữ tiêu đề, ghi đúng lỗi, nút "Tải lại"
            // (không lặng lẽ hiện "không có dữ liệu").
            ErrorText.Text = $"Không tải được danh sách. {ex.Message}";
            ErrorPanel.Visibility = Visibility.Visible;
            EmptyPanel.Visibility = Visibility.Collapsed;
            ListPanel.Children.Clear();
            TablePanel.Children.Clear();
            EisenhowerPanel.Children.Clear();
            _resultCountText.Text = "";
        }
    }

    private void RefreshCore()
    {
        ErrorPanel.Visibility = Visibility.Collapsed;
        // V2-15 T10 (§D5): nút chế độ đang chọn tô màu (mẫu S11/D2).
        ListModeButton.Style = (Style)Application.Current.Resources[_mode == TaskListMode.List ? "PrimaryButton" : "SecondaryButton"];
        TableModeButton.Style = (Style)Application.Current.Resources[_mode == TaskListMode.Table ? "PrimaryButton" : "SecondaryButton"];
        EisenhowerModeButton.Style = (Style)Application.Current.Resources[_mode == TaskListMode.Eisenhower ? "PrimaryButton" : "SecondaryButton"];
        var svc = AppState.Tasks;
        // O3: nạp lại danh sách dự án/người vào bộ lọc mỗi lần Refresh — thêm dự án/người mới
        // xong không cần khởi động lại app thì bộ lọc mới thấy. Giữ lại lựa chọn đang chọn.
        var selProject = (ProjectFilter.SelectedItem as ComboBoxItem)?.Tag as long?;
        var selUser = (UserFilter.SelectedItem as ComboBoxItem)?.Tag as long?;
        _reloadingFilters = true;
        try
        {
            ProjectFilter.Items.Clear();
            UserFilter.Items.Clear();
            ProjectFilter.Items.Add(new ComboBoxItem { Content = "Mọi dự án", Tag = null });
            UserFilter.Items.Add(new ComboBoxItem { Content = "Mọi người", Tag = null });
            foreach (var p in svc.ListProjects()) ProjectFilter.Items.Add(new ComboBoxItem { Content = p.Name, Tag = p.Id });
            foreach (var u in svc.ListUsers()) UserFilter.Items.Add(new ComboBoxItem { Content = u.Name, Tag = u.Id });
            ProjectFilter.SelectedItem = ProjectFilter.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == selProject) ?? ProjectFilter.Items[0];
            UserFilter.SelectedItem = UserFilter.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == selUser) ?? UserFilter.Items[0];
        }
        finally { _reloadingFilters = false; }
        var f = new TaskFilter
        {
            ProjectId = (ProjectFilter.SelectedItem as ComboBoxItem)?.Tag as long?,
            AssigneeId = (UserFilter.SelectedItem as ComboBoxItem)?.Tag as long?,
            Status = (StatusFilter.SelectedItem as ComboBoxItem)?.Tag as WorkTaskStatus?,
            Priority = (PriorityFilter.SelectedItem as ComboBoxItem)?.Tag as Priority?,
            Overdue = OverdueOnly.IsChecked == true ? true : null,
            WaitingApproval = WaitingOnly.IsChecked == true ? true : null,
            Search = SearchBox.Text,
            Sample = (SampleFilterBox.SelectedItem as ComboBoxItem)?.Tag as SampleFilter? ?? SampleFilter.All,
            // V1.2: trường chỉ có trong preset drill-down (không có control trên S1).
            CompletedFrom = _preset?.CompletedFrom,
            CompletedTo = _preset?.CompletedTo,
            VisibleToUserId = _preset?.VisibleToUserId,
            // V2-15 T10 (§D5): hạn đúng ngày — bấm ô Workload (S2) mở S1 lọc người + ngày.
            DueDate = _preset?.DueDate,
            // V2-15 T10 (§D5): sắp xếp chỉ áp dụng ở chế độ Bảng; Danh sách/Eisenhower
            // giữ thứ tự mặc định cũ (Hạn tăng dần).
            SortBy = _mode == TaskListMode.Table ? _tableSort : TaskSortColumn.DueDate,
            SortDescending = _mode == TaskListMode.Table && _tableSortDesc,
            Page = _page,
            PageSize = 50
        };
        var (items, total) = svc.ListTasks(f);
        _total = total;
        _resultCountText.Text = $"{_total} việc";
        ListPanel.Children.Clear();
        TablePanel.Children.Clear();
        EisenhowerPanel.Children.Clear();
        ListPanel.Visibility = _mode == TaskListMode.List ? Visibility.Visible : Visibility.Collapsed;
        TablePanel.Visibility = _mode == TaskListMode.Table ? Visibility.Visible : Visibility.Collapsed;
        EisenhowerPanel.Visibility = _mode == TaskListMode.Eisenhower ? Visibility.Visible : Visibility.Collapsed;
        if (_mode == TaskListMode.Table) RenderTable(items, svc);
        else if (_mode == TaskListMode.Eisenhower) RenderEisenhower(items);
        else
        {
            foreach (var t in items)
                ListPanel.Children.Add(ViewHelper.TaskRow(t, svc, onOpen: x => AppState.Main.Show("Detail", x.Id)));
        }
        // §A7: trống hẳn → "Không có việc nào." + nút Tạo việc mới;
        // trống do lọc → "Không tìm thấy việc nào khớp bộ lọc." + nút "Xóa bộ lọc".
        var hasFilter = HasActiveFilter();
        EmptyPanel.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = hasFilter ? "Không tìm thấy việc nào khớp bộ lọc." : "Không có việc nào.";
        EmptyCreateButton.Visibility = hasFilter ? Visibility.Collapsed : Visibility.Visible;
        EmptyClearButton.Visibility = hasFilter ? Visibility.Visible : Visibility.Collapsed;
        PageText.Text = $"Trang {_page} — tổng {_total} việc";
    }

    /// <summary>Có bộ lọc đang bật không (để phân biệt trống hẳn / trống do lọc, §A7).
    /// Preset drill-down (VD bấm ô Workload) cũng tính là đang lọc.</summary>
    private bool HasActiveFilter() =>
        !string.IsNullOrWhiteSpace(SearchBox.Text)
        || ProjectFilter.SelectedIndex > 0 || UserFilter.SelectedIndex > 0
        || StatusFilter.SelectedIndex > 0 || PriorityFilter.SelectedIndex > 0
        || SampleFilterBox.SelectedIndex > 0
        || OverdueOnly.IsChecked == true || WaitingOnly.IsChecked == true
        || _preset is not null;

    // ---------- V2-15 T10 (§D5): chế độ Bảng ----------

    /// <summary>Cỡ cột Bảng: Mã 100 · Tiêu đề * · Dự án 180 · Người 130 · Hạn 100 ·
    /// Trạng thái 120 · % 60. Tổng cột cố định 690px + tiêu đề co giãn, vừa vùng
    /// làm việc ~1.032px ở cửa sổ 1280.</summary>
    private static void SetTableColumns(Grid grid)
    {
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
    }

    private void RenderTable(List<WorkTask> items, TaskService svc)
    {
        var header = new Grid { Margin = new Thickness(0, 16, 0, 0) };
        SetTableColumns(header);
        AddTableHeaderCell(header, 0, "Mã", TaskSortColumn.Code);
        AddTableHeaderCell(header, 1, "Tiêu đề", TaskSortColumn.Title);
        AddTableHeaderCell(header, 2, "Dự án", TaskSortColumn.Project);
        AddTableHeaderCell(header, 3, "Người", TaskSortColumn.Assignee);
        AddTableHeaderCell(header, 4, "Hạn", TaskSortColumn.DueDate);
        AddTableHeaderCell(header, 5, "Trạng thái", TaskSortColumn.Status);
        AddTableHeaderCell(header, 6, "%", TaskSortColumn.Percent);
        TablePanel.Children.Add(header);
        foreach (var t in items)
        {
            var row = new Grid { Height = 36 };
            SetTableColumns(row);
            AddTableCell(row, 0, t.Code);
            AddTableCell(row, 1, t.Title);
            AddTableCell(row, 2, svc.GetProject(t.ProjectId)?.Name ?? "");
            AddTableCell(row, 3, svc.UserName(t.AssigneeId));
            AddTableCell(row, 4, t.DueDate.ToString("dd/MM/yyyy"));
            AddTableCell(row, 5, TaskStatusNames.NameOf(t.Status));
            AddTableCell(row, 6, t.ChecklistPercent + "%");
            // Không sửa inline (§D5): bấm hàng → mở S3.
            var wrap = new Border
            {
                BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = row,
                Cursor = Cursors.Hand
            };
            var task = t;
            wrap.MouseLeftButtonUp += (_, _) => AppState.Main.Show("Detail", task.Id);
            TablePanel.Children.Add(wrap);
        }
    }

    /// <summary>Tiêu đề cột 13px đậm. Mọi cột đều sắp xếp được (F4, việc 104 — đúng chữ
    /// spec §D5); cột đang sắp xếp hiện mũi tên ↑/↓ 13px, bấm để đổi chiều.</summary>
    private void AddTableHeaderCell(Grid grid, int column, string text, TaskSortColumn? sortColumn)
    {
        var arrow = sortColumn is not null && _tableSort == sortColumn ? (_tableSortDesc ? " ↓" : " ↑") : "";
        var label = new TextBlock
        {
            Text = text + arrow,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };
        if (sortColumn is null)
        {
            Grid.SetColumn(label, column);
            grid.Children.Add(label);
            return;
        }
        label.Cursor = Cursors.Hand;
        label.ToolTip = "Bấm để sắp xếp";
        var col = sortColumn.Value;
        label.MouseLeftButtonUp += (_, _) => TableSort_Click(col);
        Grid.SetColumn(label, column);
        grid.Children.Add(label);
    }

    private static void AddTableCell(Grid grid, int column, string text)
    {
        var cell = new TextBlock
        {
            Text = text,
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        Grid.SetColumn(cell, column);
        grid.Children.Add(cell);
    }

    /// <summary>Bấm tiêu đề cột: cùng cột → đảo chiều; cột mới → chiều mặc định
    /// (tăng dần, riêng % thì giảm dần — % cao lên đầu).</summary>
    private void TableSort_Click(TaskSortColumn column)
    {
        if (_tableSort == column) _tableSortDesc = !_tableSortDesc;
        else { _tableSort = column; _tableSortDesc = column == TaskSortColumn.Percent; }
        Refresh();
    }

    // ---------- V2-15 T10 (§D5): chế độ Eisenhower ----------

    private void RenderEisenhower(List<WorkTask> items)
    {
        EisenhowerPanel.ColumnDefinitions.Clear();
        EisenhowerPanel.RowDefinitions.Clear();
        EisenhowerPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        EisenhowerPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        EisenhowerPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        EisenhowerPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var quadrants = new[] { EisenhowerQuadrant.Q1, EisenhowerQuadrant.Q2, EisenhowerQuadrant.Q3, EisenhowerQuadrant.Q4 };
        for (var i = 0; i < quadrants.Length; i++)
        {
            var q = quadrants[i];
            var qTasks = items.Where(t => Eisenhower.QuadrantOf(t, today) == q).ToList();
            var panel = new Border
            {
                Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
                BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12),
                Margin = new Thickness(i % 2 == 0 ? 0 : 8, 16, i % 2 == 0 ? 8 : 0, 0),
                AllowDrop = true,
                Tag = q
            };
            panel.Drop += Quadrant_Drop;
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = $"{Eisenhower.TitleOf(q)} ({qTasks.Count})",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 12)
            });
            if (qTasks.Count == 0)
                stack.Children.Add(new TextBlock
                {
                    Text = "Kéo thẻ vào đây.",
                    FontSize = 13,
                    Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                    Margin = new Thickness(0, 0, 0, 8)
                });
            foreach (var t in qTasks) stack.Children.Add(EisenhowerCard(t));
            panel.Child = stack;
            Grid.SetColumn(panel, i % 2);
            Grid.SetRow(panel, i / 2);
            EisenhowerPanel.Children.Add(panel);
        }
    }

    /// <summary>Thẻ việc trong ô Eisenhower: Mã + tiêu đề + hạn (13px). Bấm → mở S3;
    /// kéo → đổi ưu tiên.</summary>
    private Border EisenhowerCard(WorkTask t)
    {
        var card = new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources["AppBg"],
            BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            Margin = new Thickness(0, 0, 0, 8),
            Cursor = Cursors.Hand,
            Tag = t
        };
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = $"{t.Code} — {t.Title}", FontSize = 13, TextWrapping = TextWrapping.Wrap });
        stack.Children.Add(new TextBlock
        {
            Text = $"Hạn {t.DueDate:dd/MM/yyyy}",
            FontSize = 13,
            // B3: hạn quá ghi đỏ RedText theo theme (không dùng #EF4444 làm chữ).
            Foreground = t.IsOverdue
                ? (SolidColorBrush)Application.Current.Resources["RedText"]
                : (SolidColorBrush)Application.Current.Resources["TextSub"],
            Margin = new Thickness(0, 2, 0, 0)
        });
        card.Child = stack;
        card.MouseLeftButtonUp += (_, _) => AppState.Main.Show("Detail", t.Id);
        card.MouseMove += EisenhowerCard_MouseMove;
        return card;
    }

    private void EisenhowerCard_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        if (sender is Border card && card.Tag is WorkTask t)
            DragDrop.DoDragDrop(card, t.Id.ToString(), DragDropEffects.Move);
    }

    /// <summary>Thả thẻ sang ô khác → đổi độ ưu tiên theo ô đích, KHÔNG đổi hạn (§D5).
    /// Hỏi xác nhận như kéo-thả Kanban (T4). Kéo sang ô cùng ưu tiên (VD Q1→Q2)
    /// thì không đổi gì, không hỏi.</summary>
    private void Quadrant_Drop(object sender, DragEventArgs e)
    {
        if (sender is not Border panel || panel.Tag is not EisenhowerQuadrant quadrant) return;
        if (!e.Data.GetDataPresent(DataFormats.Text)) return;
        e.Handled = true;
        var taskId = long.Parse((string)e.Data.GetData(DataFormats.Text));
        var svc = AppState.Tasks;
        var task = svc.GetTask(taskId);
        if (task is null) return;
        var priority = Eisenhower.PriorityForQuadrant(quadrant);
        if (task.Priority == priority) return;
        if (MessageBox.Show($"Đổi ưu tiên của {task.Code} thành “{PriorityNames.NameOf(priority)}”? (Hạn không đổi.)",
                "Đổi ưu tiên", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        ViewHelper.Run(() =>
        {
            svc.UpdatePriority(task.Id, priority);
            AppState.MarkSaved();
            Refresh();
        });
    }

    // ---------- Chuyển chế độ xem ----------

    private void ListMode_Click(object sender, RoutedEventArgs e) { _mode = TaskListMode.List; _page = 1; Refresh(); }
    private void TableMode_Click(object sender, RoutedEventArgs e) { _mode = TaskListMode.Table; _page = 1; Refresh(); }
    private void EisenhowerMode_Click(object sender, RoutedEventArgs e) { _mode = TaskListMode.Eisenhower; _page = 1; Refresh(); }

    private void ClearFilter_Click(object sender, RoutedEventArgs e)
    {
        _reloadingFilters = true;
        try
        {
            _preset = null;
            SearchBox.Text = "";
            ProjectFilter.SelectedIndex = 0;
            UserFilter.SelectedIndex = 0;
            StatusFilter.SelectedIndex = 0;
            PriorityFilter.SelectedIndex = 0;
            SampleFilterBox.SelectedIndex = 0;
            OverdueOnly.IsChecked = false;
            WaitingOnly.IsChecked = false;
            _page = 1;
        }
        finally { _reloadingFilters = false; }
        Refresh();
    }

    private void Reload_Click(object sender, RoutedEventArgs e) => Refresh();

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (_reloadingFilters || _applyingPreset) return;
        _preset = null; // Người dùng lọc tay → bỏ preset drill-down, lọc theo tay như bình thường.
        _page = 1; if (IsLoaded) Refresh();
    }

    /// <summary>V1.2: hiện S1 với bộ lọc preset sẵn (drill-down từ Dashboard S7).
    /// Đặt các control lọc khớp preset; trường không có control thì giữ trong _preset.
    /// Không đổi hành vi S1 khi mở từ sidebar (không preset).</summary>
    public void ApplyPreset(TaskFilter preset)
    {
        _preset = preset;
        _applyingPreset = true;
        try
        {
            SelectByTag(ProjectFilter, preset.ProjectId, id => AppState.Tasks.GetProject(id)?.Name);
            SelectByTag(UserFilter, preset.AssigneeId, id => AppState.Tasks.UserName(id));
            SelectByTag(StatusFilter, preset.Status, null);
            OverdueOnly.IsChecked = preset.Overdue == true;
            WaitingOnly.IsChecked = preset.WaitingApproval == true;
            _page = 1;
        }
        finally { _applyingPreset = false; }
        Refresh();
    }

    /// <summary>Chọn item theo Tag; nếu chưa có trong danh sách (VD Refresh chưa nạp dự án/người
    /// mới) thì thêm tạm 1 item — Refresh() nạp lại danh sách và giữ lựa chọn theo Tag.</summary>
    private static void SelectByTag(ComboBox box, object? tag, Func<long, string?>? nameForId)
    {
        foreach (var item in box.Items.Cast<ComboBoxItem>())
            if (Equals(item.Tag, tag)) { box.SelectedItem = item; return; }
        if (tag is long id && nameForId?.Invoke(id) is string name)
        {
            var temp = new ComboBoxItem { Content = name, Tag = tag };
            box.Items.Add(temp);
            box.SelectedItem = temp;
            return;
        }
        box.SelectedIndex = 0;
    }

    private void Create_Click(object sender, RoutedEventArgs e) => AppState.Main.Show("Edit");
    private void Prev_Click(object sender, RoutedEventArgs e) { if (_page > 1) { _page--; Refresh(); } }
    private void Next_Click(object sender, RoutedEventArgs e) { if (_page * 50 < _total) { _page++; Refresh(); } }
}
