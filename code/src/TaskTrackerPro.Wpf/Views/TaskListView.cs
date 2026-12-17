using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>3 chế độ xem của S1 — Danh sách (mặc định) · Bảng · Eisenhower (§D5).</summary>
public enum TaskListMode { List = 0, Table = 1, Eisenhower = 2 }

/// <summary>
/// R5 — S1 Danh sách việc (viết lại sạch từ V2-15 TaskListView):
/// hàng lọc mẫu chung §A6 (WrapPanel, khoảng ngang 12px, dọc 8px; ô tìm 220px,
/// dropdown 200px; nút "Xóa bộ lọc" TextButton cuối hàng; số kết quả 13px);
/// SearchBox placeholder đúng "Tìm mã / tiêu đề việc…"; phân trang 50/trang;
/// 3 chế độ [Danh sách | Bảng | Eisenhower] dùng chung hàng lọc + phân trang;
/// Bảng 7 cột đều sắp xếp được, hàng 36px, Người sắp xếp theo tên hiển thị (F4);
/// Eisenhower 4 ô theo Ưu tiên × Hạn (khẩn cấp = quá hạn hoặc hạn ≤ 2 ngày),
/// kéo-thả đổi ưu tiên, không đổi hạn;
/// trạng thái trống/lỗi theo §A7 (trống hẳn / trống do lọc / lỗi tải + "Thử lại").
/// </summary>
public sealed class TaskListView : UserControl
{
    private const int PageSize = 50;

    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly Action<WorkTask> _openTask;
    private readonly Action _createTask;

    private int _page = 1;
    private int _total;
    private bool _reloadingFilters;
    private bool _applyingPreset;
    private TaskListMode _mode = TaskListMode.List;
    private TaskSortColumn _tableSort = TaskSortColumn.DueDate;
    private bool _tableSortDesc;
    private TaskFilter? _preset;

    private readonly TextBox _searchBox = new() { Width = 220 };
    private readonly TextBlock _searchPlaceholder = new()
    {
        Text = "Tìm mã / tiêu đề việc…",
        FontSize = 13,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(8, 0, 0, 0),
        IsHitTestVisible = false,
    };
    private readonly ComboBox _projectFilter = new() { Width = 200 };
    private readonly ComboBox _userFilter = new() { Width = 200 };
    private readonly ComboBox _statusFilter = new() { Width = 200 };
    private readonly ComboBox _priorityFilter = new() { Width = 200 };
    private readonly ComboBox _sampleFilterBox = new() { Width = 200 };
    private readonly CheckBox _overdueOnly = new() { Content = "Quá hạn", VerticalAlignment = VerticalAlignment.Center };
    private readonly CheckBox _waitingOnly = new() { Content = "Chờ nghiệm thu", VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _resultCountText = new();

    private readonly Button _listModeButton = new() { Content = "Danh sách" };
    private readonly Button _tableModeButton = new() { Content = "Bảng", Margin = new Thickness(8, 0, 0, 0) };
    private readonly Button _eisenhowerModeButton = new() { Content = "Eisenhower", Margin = new Thickness(8, 0, 0, 0) };
    private readonly StackPanel _emptyPanel = new() { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 24, 0, 0) };
    private readonly TextBlock _emptyText = new() { FontSize = 16 };
    private readonly Button _emptyCreateButton = new() { Content = "+ Tạo việc mới", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) };
    private readonly Button _emptyClearButton = new() { Content = "Xóa bộ lọc", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0), Visibility = Visibility.Collapsed };
    private readonly StackPanel _errorPanel = new() { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 24, 0, 0) };
    private readonly TextBlock _errorText = new() { FontSize = 16 };
    private readonly StackPanel _listPanel = new();
    private readonly StackPanel _tablePanel = new() { Visibility = Visibility.Collapsed };
    private readonly Grid _eisenhowerPanel = new() { Visibility = Visibility.Collapsed };
    private readonly TextBlock _pageText = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 16, 0) };

    public TaskListView(AppDb db, Action<WorkTask> openTask, Action createTask)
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
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var titleRow = new DockPanel();
        titleRow.Children.Add(new TextBlock { Text = "Danh sách việc", FontSize = 22, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
        var create = new Button { Content = "+ Tạo việc", Style = TaskCard.TryStyle("PrimaryButton"), HorizontalAlignment = HorizontalAlignment.Right };
        create.Click += (_, _) => _createTask();
        DockPanel.SetDock(create, Dock.Right);
        titleRow.Children.Add(create);
        root.Children.Add(titleRow);

        var desc = new TextBlock { Text = "Tìm và lọc mọi việc theo dự án, người làm, trạng thái và ưu tiên.", FontSize = 14, Margin = new Thickness(0, 4, 0, 0) };
        desc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        Grid.SetRow(desc, 1);
        root.Children.Add(desc);

        var modes = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        modes.Children.Add(_listModeButton);
        modes.Children.Add(_tableModeButton);
        modes.Children.Add(_eisenhowerModeButton);
        _listModeButton.Click += (_, _) => { _mode = TaskListMode.List; _page = 1; Refresh(); };
        _tableModeButton.Click += (_, _) => { _mode = TaskListMode.Table; _page = 1; Refresh(); };
        _eisenhowerModeButton.Click += (_, _) => { _mode = TaskListMode.Eisenhower; _page = 1; Refresh(); };
        Grid.SetRow(modes, 2);
        root.Children.Add(modes);

        _searchPlaceholder.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _searchBox.TextChanged += (_, _) =>
        {
            _searchPlaceholder.Visibility = string.IsNullOrWhiteSpace(_searchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            FilterChanged();
        };
        _projectFilter.SelectionChanged += (_, _) => FilterChanged();
        _userFilter.SelectionChanged += (_, _) => FilterChanged();
        _statusFilter.SelectionChanged += (_, _) => FilterChanged();
        _priorityFilter.SelectionChanged += (_, _) => FilterChanged();
        _sampleFilterBox.SelectionChanged += (_, _) => FilterChanged();
        _overdueOnly.Checked += (_, _) => FilterChanged();
        _overdueOnly.Unchecked += (_, _) => FilterChanged();
        _waitingOnly.Checked += (_, _) => FilterChanged();
        _waitingOnly.Unchecked += (_, _) => FilterChanged();
        var searchGrid = new Grid { Width = 220 };
        searchGrid.Children.Add(_searchBox);
        searchGrid.Children.Add(_searchPlaceholder);
        var clearButton = new Button { Content = "Xóa bộ lọc" };
        clearButton.Click += (_, _) => ClearFilter();
        var filterRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        foreach (var el in new UIElement[]
        {
            FilterLabel("Tìm:"), searchGrid,
            FilterLabel("Dự án:"), _projectFilter,
            FilterLabel("Người:"), _userFilter,
            FilterLabel("Trạng thái:"), _statusFilter,
            FilterLabel("Ưu tiên:"), _priorityFilter,
            FilterLabel("Dữ liệu mẫu:"), _sampleFilterBox,
            _overdueOnly, _waitingOnly,
        })
        {
            if (el is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 12, 8);
            filterRow.Children.Add(el);
        }

        clearButton.Style = TaskCard.TryStyle("TextButton");
        clearButton.Margin = new Thickness(0, 0, 12, 8);
        filterRow.Children.Add(clearButton);
        _resultCountText.FontSize = 13;
        _resultCountText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _resultCountText.VerticalAlignment = VerticalAlignment.Center;
        _resultCountText.Margin = new Thickness(0, 0, 12, 8);
        filterRow.Children.Add(_resultCountText);
        Grid.SetRow(filterRow, 3);
        root.Children.Add(filterRow);

        _emptyText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _emptyCreateButton.Style = TaskCard.TryStyle("SecondaryButton");
        _emptyCreateButton.Click += (_, _) => _createTask();
        _emptyClearButton.Style = TaskCard.TryStyle("TextButton");
        _emptyClearButton.Click += (_, _) => ClearFilter();
        _emptyPanel.Children.Add(_emptyText);
        _emptyPanel.Children.Add(_emptyCreateButton);
        _emptyPanel.Children.Add(_emptyClearButton);
        _errorText.Foreground = TaskCard.Brush("RedText", "#DC2626");
        var reload = new Button { Content = "Tải lại", Style = TaskCard.TryStyle("SecondaryButton"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) };
        reload.Click += (_, _) => Refresh();
        _errorPanel.Children.Add(_errorText);
        _errorPanel.Children.Add(reload);
        var content = new StackPanel();
        content.Children.Add(_emptyPanel);
        content.Children.Add(_errorPanel);
        content.Children.Add(_listPanel);
        content.Children.Add(_tablePanel);
        content.Children.Add(_eisenhowerPanel);
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = content };
        Grid.SetRow(scroll, 4);
        root.Children.Add(scroll);

        var pager = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        var prev = new Button { Content = "← Trước", Style = TaskCard.TryStyle("SecondaryButton") };
        prev.Click += (_, _) => { if (_page > 1) { _page--; Refresh(); } };
        var next = new Button { Content = "Sau →", Style = TaskCard.TryStyle("SecondaryButton") };
        next.Click += (_, _) => { if (_page * PageSize < _total) { _page++; Refresh(); } };
        pager.Children.Add(prev);
        pager.Children.Add(_pageText);
        pager.Children.Add(next);
        Grid.SetRow(pager, 5);
        root.Children.Add(pager);
        Content = root;

        _projectFilter.Items.Add(new ComboBoxItem { Content = "Mọi dự án", Tag = null });
        _userFilter.Items.Add(new ComboBoxItem { Content = "Mọi người", Tag = null });
        _statusFilter.Items.Add(new ComboBoxItem { Content = "Mọi trạng thái", Tag = null });
        _priorityFilter.Items.Add(new ComboBoxItem { Content = "Mọi ưu tiên", Tag = null });
        foreach (var s in Enum.GetValues<WorkTaskStatus>())
            _statusFilter.Items.Add(new ComboBoxItem { Content = TaskStatusNames.NameOf(s), Tag = s });
        foreach (var p in Enum.GetValues<Priority>())
            _priorityFilter.Items.Add(new ComboBoxItem { Content = PriorityNames.NameOf(p), Tag = p });
        _sampleFilterBox.Items.Add(new ComboBoxItem { Content = "Hiện cả thật và mẫu", Tag = SampleFilter.All });
        _sampleFilterBox.Items.Add(new ComboBoxItem { Content = "Chỉ hiện dữ liệu mẫu", Tag = SampleFilter.OnlySamples });
        _sampleFilterBox.Items.Add(new ComboBoxItem { Content = "Ẩn dữ liệu mẫu", Tag = SampleFilter.OnlyReal });
        _projectFilter.SelectedIndex = 0;
        _userFilter.SelectedIndex = 0;
        _statusFilter.SelectedIndex = 0;
        _priorityFilter.SelectedIndex = 0;
        _sampleFilterBox.SelectedIndex = 0;
    }

    private static TextBlock FilterLabel(string text) => new()
    {
        Text = text,
        FontSize = 13,
        Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
        VerticalAlignment = VerticalAlignment.Center,
    };

    public void Refresh()
    {
        try
        {
            RefreshCore();
        }
        catch (Exception ex)
        {
            // §A7: lỗi tải → giữ tiêu đề, ghi đúng lỗi, nút "Tải lại" (không lặng lẽ hiện trống).
            _errorText.Text = "Không tải được danh sách việc — " + ex.Message + ".";
            _errorPanel.Visibility = Visibility.Visible;
            _emptyPanel.Visibility = Visibility.Collapsed;
            _listPanel.Children.Clear();
            _tablePanel.Children.Clear();
            _eisenhowerPanel.Children.Clear();
            _resultCountText.Text = "";
        }
    }

    private void RefreshCore()
    {
        _errorPanel.Visibility = Visibility.Collapsed;
        _listModeButton.Style = TaskCard.TryStyle(_mode == TaskListMode.List ? "PrimaryButton" : "SecondaryButton");
        _tableModeButton.Style = TaskCard.TryStyle(_mode == TaskListMode.Table ? "PrimaryButton" : "SecondaryButton");
        _eisenhowerModeButton.Style = TaskCard.TryStyle(_mode == TaskListMode.Eisenhower ? "PrimaryButton" : "SecondaryButton");
        var selProject = (_projectFilter.SelectedItem as ComboBoxItem)?.Tag as long?;
        var selUser = (_userFilter.SelectedItem as ComboBoxItem)?.Tag as long?;
        _reloadingFilters = true;
        try
        {
            _projectFilter.Items.Clear();
            _userFilter.Items.Clear();
            _projectFilter.Items.Add(new ComboBoxItem { Content = "Mọi dự án", Tag = null });
            _userFilter.Items.Add(new ComboBoxItem { Content = "Mọi người", Tag = null });
            foreach (var p in _svc.ListProjects()) _projectFilter.Items.Add(new ComboBoxItem { Content = p.Name, Tag = p.Id });
            foreach (var u in _svc.ListUsers()) _userFilter.Items.Add(new ComboBoxItem { Content = u.Name, Tag = u.Id });
            _projectFilter.SelectedItem = _projectFilter.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == selProject) ?? _projectFilter.Items[0];
            _userFilter.SelectedItem = _userFilter.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == selUser) ?? _userFilter.Items[0];
        }
        finally { _reloadingFilters = false; }

        var f = new TaskFilter
        {
            ProjectId = (_projectFilter.SelectedItem as ComboBoxItem)?.Tag as long?,
            AssigneeId = (_userFilter.SelectedItem as ComboBoxItem)?.Tag as long?,
            Status = (_statusFilter.SelectedItem as ComboBoxItem)?.Tag as WorkTaskStatus?,
            Priority = (_priorityFilter.SelectedItem as ComboBoxItem)?.Tag as Priority?,
            Overdue = _overdueOnly.IsChecked == true ? true : null,
            WaitingApproval = _waitingOnly.IsChecked == true ? true : null,
            Search = _searchBox.Text,
            Sample = (_sampleFilterBox.SelectedItem as ComboBoxItem)?.Tag as SampleFilter? ?? SampleFilter.All,
            CompletedFrom = _preset?.CompletedFrom,
            CompletedTo = _preset?.CompletedTo,
            VisibleToUserId = _preset?.VisibleToUserId,
            DueDate = _preset?.DueDate,
            // R11: drill-down S7 → S1 giữ phạm vi Giai đoạn + cờ Mở/Thiếu vật tư
            // (preset mang theo; nút "Xóa bộ lọc" null preset nên không dính lại).
            Stage = _preset?.Stage,
            Open = _preset?.Open,
            MaterialShortage = _preset?.MaterialShortage,
            SortBy = _mode == TaskListMode.Table ? _tableSort : TaskSortColumn.DueDate,
            SortDescending = _mode == TaskListMode.Table && _tableSortDesc,
            Page = _page,
            PageSize = PageSize,
        };
        var (items, total) = _svc.ListTasks(f);
        _total = total;
        _resultCountText.Text = $"{_total} việc";
        _listPanel.Children.Clear();
        _tablePanel.Children.Clear();
        _eisenhowerPanel.Children.Clear();
        _listPanel.Visibility = _mode == TaskListMode.List ? Visibility.Visible : Visibility.Collapsed;
        _tablePanel.Visibility = _mode == TaskListMode.Table ? Visibility.Visible : Visibility.Collapsed;
        _eisenhowerPanel.Visibility = _mode == TaskListMode.Eisenhower ? Visibility.Visible : Visibility.Collapsed;
        if (_mode == TaskListMode.Table) RenderTable(items);
        else if (_mode == TaskListMode.Eisenhower) RenderEisenhower(items);
        else foreach (var t in items) _listPanel.Children.Add(TaskCard.Build(t, _svc, _openTask, showActions: false, Refresh));
        var hasFilter = HasActiveFilter();
        _emptyPanel.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        _emptyText.Text = hasFilter ? "Không tìm thấy việc nào khớp bộ lọc." : "Chưa có việc nào.";
        _emptyCreateButton.Visibility = hasFilter ? Visibility.Collapsed : Visibility.Visible;
        _emptyClearButton.Visibility = hasFilter ? Visibility.Visible : Visibility.Collapsed;
        _pageText.Text = $"Trang {_page} — tổng {_total} việc";
    }

    private bool HasActiveFilter() =>
        !string.IsNullOrWhiteSpace(_searchBox.Text)
        || _projectFilter.SelectedIndex > 0 || _userFilter.SelectedIndex > 0
        || _statusFilter.SelectedIndex > 0 || _priorityFilter.SelectedIndex > 0
        || _sampleFilterBox.SelectedIndex > 0
        || _overdueOnly.IsChecked == true || _waitingOnly.IsChecked == true
        || _preset is not null;

    private void FilterChanged()
    {
        if (_reloadingFilters || _applyingPreset) return;
        _preset = null;
        _page = 1;
        if (IsLoaded) Refresh();
    }

    private void ClearFilter()
    {
        _reloadingFilters = true;
        try
        {
            _preset = null;
            _searchBox.Text = "";
            _projectFilter.SelectedIndex = 0;
            _userFilter.SelectedIndex = 0;
            _statusFilter.SelectedIndex = 0;
            _priorityFilter.SelectedIndex = 0;
            _sampleFilterBox.SelectedIndex = 0;
            _overdueOnly.IsChecked = false;
            _waitingOnly.IsChecked = false;
            _page = 1;
        }
        finally { _reloadingFilters = false; }
        Refresh();
    }

    /// <summary>Bấm ô Workload (S2) → mở S1 đã lọc người + ngày (§D5).</summary>
    public void ApplyPreset(TaskFilter preset)
    {
        _preset = preset;
        _applyingPreset = true;
        try
        {
            SelectByTag(_projectFilter, preset.ProjectId, id => _svc.GetProject(id)?.Name);
            SelectByTag(_userFilter, preset.AssigneeId, id => _svc.UserName(id));
            SelectByTag(_statusFilter, preset.Status, null);
            _overdueOnly.IsChecked = preset.Overdue == true;
            _waitingOnly.IsChecked = preset.WaitingApproval == true;
            _page = 1;
        }
        finally { _applyingPreset = false; }
        Refresh();
    }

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

    // ---------- Chế độ Bảng (§D5) ----------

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

    private void RenderTable(List<WorkTask> items)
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
        _tablePanel.Children.Add(header);
        foreach (var t in items)
        {
            var row = new Grid { Height = 36 };
            SetTableColumns(row);
            AddTableCell(row, 0, t.Code);
            AddTableCell(row, 1, t.Title);
            AddTableCell(row, 2, t.ProjectName.Length > 0 ? t.ProjectName : _svc.GetProject(t.ProjectId)?.Name ?? "");
            AddTableCell(row, 3, t.AssigneeName.Length > 0 ? t.AssigneeName : _svc.UserName(t.AssigneeId));
            AddTableCell(row, 4, t.DueDate.ToString("dd/MM/yyyy"));
            AddTableCell(row, 5, TaskStatusNames.NameOf(t.Status));
            AddTableCell(row, 6, t.ChecklistPercent + "%");
            var wrap = new Border
            {
                BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = row,
                Cursor = Cursors.Hand,
            };
            var task = t;
            wrap.MouseLeftButtonUp += (_, _) => _openTask(task);
            _tablePanel.Children.Add(wrap);
        }
    }

    private void AddTableHeaderCell(Grid grid, int column, string text, TaskSortColumn? sortColumn)
    {
        var arrow = sortColumn is not null && _tableSort == sortColumn ? (_tableSortDesc ? " ↓" : " ↑") : "";
        var label = new TextBlock
        {
            Text = text + arrow,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
            Cursor = sortColumn is null ? Cursors.Arrow : Cursors.Hand,
            ToolTip = sortColumn is null ? null : "Bấm để sắp xếp",
        };
        if (sortColumn is not null)
        {
            var col = sortColumn.Value;
            label.MouseLeftButtonUp += (_, _) =>
            {
                if (_tableSort == col) _tableSortDesc = !_tableSortDesc;
                else { _tableSort = col; _tableSortDesc = col == TaskSortColumn.Percent; }
                Refresh();
            };
        }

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
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Grid.SetColumn(cell, column);
        grid.Children.Add(cell);
    }

    // ---------- Chế độ Eisenhower (§D5) ----------

    private void RenderEisenhower(List<WorkTask> items)
    {
        _eisenhowerPanel.ColumnDefinitions.Clear();
        _eisenhowerPanel.RowDefinitions.Clear();
        _eisenhowerPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _eisenhowerPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _eisenhowerPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _eisenhowerPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        // Việc 150 (F9/R11): xếp ô Eisenhower theo ngày VN.
        var today = LocalDate.Today();
        var quadrants = new[] { EisenhowerQuadrant.Q1, EisenhowerQuadrant.Q2, EisenhowerQuadrant.Q3, EisenhowerQuadrant.Q4 };
        for (var i = 0; i < quadrants.Length; i++)
        {
            var q = quadrants[i];
            var qTasks = items.Where(t => Eisenhower.QuadrantOf(t, today) == q).ToList();
            var panel = new Border
            {
                Background = TaskCard.Brush("CardBg", "#FFFFFF"),
                BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12),
                Margin = new Thickness(i % 2 == 0 ? 0 : 8, 16, i % 2 == 0 ? 8 : 0, 0),
                AllowDrop = true,
                Tag = q,
            };
            panel.Drop += QuadrantDrop;
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = $"{Eisenhower.TitleOf(q)} ({qTasks.Count})",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 12),
            });
            if (qTasks.Count == 0)
                stack.Children.Add(new TextBlock
                {
                    Text = "Kéo thẻ vào đây.",
                    FontSize = 13,
                    Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                    Margin = new Thickness(0, 0, 0, 8),
                });
            foreach (var t in qTasks) stack.Children.Add(EisenhowerCard(t));
            panel.Child = stack;
            Grid.SetColumn(panel, i % 2);
            Grid.SetRow(panel, i / 2);
            _eisenhowerPanel.Children.Add(panel);
        }
    }

    private Border EisenhowerCard(WorkTask t)
    {
        var card = new Border
        {
            Background = TaskCard.Brush("AppBg", "#F8FAFC"),
            BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            Margin = new Thickness(0, 0, 0, 8),
            Cursor = Cursors.Hand,
            Tag = t,
        };
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = $"{t.Code} — {t.Title}", FontSize = 13, TextWrapping = TextWrapping.Wrap });
        stack.Children.Add(new TextBlock
        {
            Text = $"Hạn {t.DueDate:dd/MM/yyyy}",
            FontSize = 13,
            Foreground = t.IsOverdue ? TaskCard.Brush("RedText", "#DC2626") : TaskCard.Brush("TextSub", "#5E6E83"),
            Margin = new Thickness(0, 2, 0, 0),
        });
        card.Child = stack;
        card.MouseLeftButtonUp += (_, _) => _openTask(t);
        card.MouseMove += (_, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragDrop.DoDragDrop(card, t.Id.ToString(), DragDropEffects.Move);
        };
        return card;
    }

    /// <summary>Thả thẻ sang ô khác → đổi độ ưu tiên theo ô đích, KHÔNG đổi hạn (§D5);
    /// hỏi xác nhận như kéo-thả Kanban; cùng ưu tiên thì không hỏi, không đổi.</summary>
    private void QuadrantDrop(object sender, DragEventArgs e)
    {
        if (sender is not Border panel || panel.Tag is not EisenhowerQuadrant quadrant) return;
        if (!e.Data.GetDataPresent(DataFormats.Text)) return;
        e.Handled = true;
        if (!long.TryParse((string)e.Data.GetData(DataFormats.Text), out var taskId)) return;
        var task = _svc.GetTask(taskId);
        if (task is null) return;
        var priority = Eisenhower.PriorityForQuadrant(quadrant);
        if (task.Priority == priority) return;
        if (MessageBox.Show($"Đổi ưu tiên của {task.Code} thành “{PriorityNames.NameOf(priority)}”? (Hạn không đổi.)",
                "Đổi ưu tiên", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        TaskCard.Run(() =>
        {
            _svc.UpdatePriority(AppState.Tasks!.CurrentUser, task.Id, priority);
            Refresh();
        });
    }
}
