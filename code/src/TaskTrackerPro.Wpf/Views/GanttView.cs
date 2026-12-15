using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R7 — S15 Gantt (viết lại sạch từ V2-15): chọn 1 dự án + 2 thanh/việc
/// (baseline viền tím + thực tế cyan) + cờ "Trễ" khi thực tế thấp hơn kế hoạch
/// TRÊN 10pp (thấp hơn đúng 10pp thì không cờ) + nút chính "Chốt kế hoạch" chụp
/// baseline vào <see cref="ProjectBaseline"/>; nhãn tuần "dd/MM" 13px;
/// hàng việc cao 48px (2 thanh, mỗi thanh cao 10px, khoảng giữa thanh 4px),
/// khoảng giữa hàng 8px. Màu thanh dùng token *-Text (PrimaryText tím /
/// CyanText) thay cho token fill (Primary/Cyan) để đạt ≥ 4,5:1 với nền thẻ
/// ở cả 2 theme (fill #06B6D4 chỉ 2,43:1 trên nền sáng; viền #7C3AED chỉ
/// 2,79:1 trên nền tối) — vẫn đúng màu tím/cyan theo spec, chỉ đậm hơn 1 nấc.
/// Trạng thái trống đúng chữ spec: chưa có baseline →
/// "Chưa chốt kế hoạch — bấm 'Chốt kế hoạch' để chụp baseline."; dự án chưa
/// có việc → "Dự án chưa có việc nào." + nút "Tạo việc".
/// </summary>
public sealed class GanttView : UserControl
{
    private const double TimelineWidth = 640;
    private const double RowHeight = 48;
    private const double BarHeight = 10;
    private const double BarGap = 4;

    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly GanttService _gantt;
    private readonly Action<WorkTask> _openTask;
    private readonly Action _createTask;

    private bool _reloadingPicker;
    private readonly ComboBox _projectPicker = new() { Width = 300 };
    private readonly Button _setBaselineButton = new() { Content = "Chốt kế hoạch", Style = TaskCard.TryStyle("PrimaryButton") };
    private readonly TextBlock _noBaselineText = new()
    {
        Text = "Chưa chốt kế hoạch — bấm 'Chốt kế hoạch' để chụp baseline.",
        FontSize = 13,
        Margin = new Thickness(0, 12, 0, 0),
        Visibility = Visibility.Collapsed,
    };
    private readonly Canvas _weekHeader = new() { Width = TimelineWidth, Height = 20, Margin = new Thickness(260, 12, 0, 0) };
    private readonly StackPanel _rowsPanel = new();
    private readonly StackPanel _emptyPanel = new() { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 24, 0, 0) };

    public GanttView(AppDb db, Action<WorkTask> openTask, Action createTask)
    {
        _db = db;
        _svc = new TaskService(db);
        _gantt = new GanttService(db, _svc);
        _openTask = openTask;
        _createTask = createTask;
        Background = TaskCard.Brush("AppBg", "#F8FAFC");

        var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var panel = new StackPanel { Margin = new Thickness(24) };
        root.Content = panel;
        Content = root;

        panel.Children.Add(new TextBlock { Text = "Gantt", FontSize = 22, FontWeight = FontWeights.Bold });
        var desc = new TextBlock
        {
            Text = "So sánh tiến độ thực tế với kế hoạch (baseline) theo dự án.",
            FontSize = 14,
            Margin = new Thickness(0, 4, 0, 0),
        };
        desc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        panel.Children.Add(desc);

        var pickerRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        pickerRow.Children.Add(new TextBlock { Text = "Dự án:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        pickerRow.Children.Add(_projectPicker);
        _setBaselineButton.Margin = new Thickness(16, 0, 0, 0);
        _setBaselineButton.Click += (_, _) => SetBaseline();
        pickerRow.Children.Add(_setBaselineButton);
        var legend = new TextBlock { Text = "■ Kế hoạch  ■ Thực tế", FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
        legend.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        pickerRow.Children.Add(legend);
        panel.Children.Add(pickerRow);
        _projectPicker.SelectionChanged += (_, _) =>
        {
            if (!_reloadingPicker) Refresh();
        };

        _noBaselineText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        panel.Children.Add(_noBaselineText);
        panel.Children.Add(_weekHeader);
        panel.Children.Add(_rowsPanel);

        var emptyText = new TextBlock { Text = "Dự án chưa có việc nào.", FontSize = 14 };
        emptyText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _emptyPanel.Children.Add(emptyText);
        var createButton = new Button { Content = "Tạo việc", Style = TaskCard.TryStyle("PrimaryButton"), Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        createButton.Click += (_, _) => _createTask();
        _emptyPanel.Children.Add(createButton);
        panel.Children.Add(_emptyPanel);

        Refresh();
    }

    private void SetBaseline()
    {
        if (_projectPicker.SelectedItem is not Project project) return;
        try
        {
            _gantt.SetBaseline(AppState.Tasks!.CurrentUser, project.Id);
        }
        catch (RuleException ex)
        {
            _noBaselineText.Text = ex.Message;
            _noBaselineText.Visibility = Visibility.Visible;
            return;
        }
        Refresh();
    }

    public void Refresh()
    {
        var projects = _svc.ListProjects();
        _reloadingPicker = true;
        try
        {
            _projectPicker.ItemsSource = projects;
            _projectPicker.DisplayMemberPath = "Name";
            if (_projectPicker.SelectedItem is null && projects.Count > 0)
                _projectPicker.SelectedItem = projects[0];
        }
        finally { _reloadingPicker = false; }

        _rowsPanel.Children.Clear();
        _weekHeader.Children.Clear();
        _emptyPanel.Visibility = Visibility.Collapsed;
        _noBaselineText.Visibility = Visibility.Collapsed;

        if (_projectPicker.SelectedItem is not Project project)
        {
            _emptyPanel.Visibility = Visibility.Visible;
            _setBaselineButton.IsEnabled = false;
            return;
        }

        var rows = _gantt.GetGantt(project.Id);
        _setBaselineButton.IsEnabled = AppState.Tasks!.CurrentUser.Role == Role.QuanLy;
        if (rows.Count == 0)
        {
            _emptyPanel.Visibility = Visibility.Visible;
            return;
        }

        var hasBaseline = _gantt.HasBaseline(project.Id);
        if (!hasBaseline)
        {
            _noBaselineText.Text = "Chưa chốt kế hoạch — bấm 'Chốt kế hoạch' để chụp baseline.";
            _noBaselineText.Visibility = Visibility.Visible;
        }

        var min = rows.Min(r => r.BaselineStart ?? r.Task.StartDate ?? r.Task.DueDate);
        var max = rows.Max(r => r.BaselineEnd ?? r.Task.DueDate);
        if (min == max) max = min.AddDays(7);
        var totalDays = Math.Max(1, max.DayNumber - min.DayNumber);
        double X(DateOnly d) => (d.DayNumber - min.DayNumber) * TimelineWidth / totalDays;

        // Nhãn tuần "dd/MM" 13px (J5 — sàn chữ §A3).
        var monday = min.AddDays(-((int)min.DayOfWeek + 6) % 7);
        var anyWeek = false;
        for (var d = monday; d <= max; d = d.AddDays(7))
        {
            if (d < min) continue;
            anyWeek = true;
            var label = new TextBlock { Text = d.ToString("dd/MM"), FontSize = 13 };
            label.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            Canvas.SetLeft(label, X(d));
            _weekHeader.Children.Add(label);
        }
        if (!anyWeek)
        {
            var label = new TextBlock { Text = min.ToString("dd/MM"), FontSize = 13 };
            label.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            Canvas.SetLeft(label, 0);
            _weekHeader.Children.Add(label);
        }

        foreach (var row in rows)
        {
            var grid = new Grid { Height = RowHeight, Margin = new Thickness(0, 0, 0, 8) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(260) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(TimelineWidth) });

            var namePanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var name = new TextBlock { Text = row.Task.Title, FontSize = 14, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            namePanel.Children.Add(name);
            var percents = new TextBlock
            {
                Text = $"Thực tế {row.ActualPercent}% · Kế hoạch {row.PlannedPercent}%",
                FontSize = 13,
            };
            percents.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            namePanel.Children.Add(percents);
            if (row.Flag == GanttFlag.Late)
            {
                var flag = new TextBlock { Text = "Trễ", FontSize = 13, FontWeight = FontWeights.Bold };
                flag.Foreground = TaskCard.Brush("RedText", "#DC2626");
                namePanel.Children.Add(flag);
            }
            else if (row.Flag == GanttFlag.Ahead)
            {
                var flag = new TextBlock { Text = "Vượt", FontSize = 13, FontWeight = FontWeights.Bold };
                flag.Foreground = TaskCard.Brush("CyanText", "#0E7490");
                namePanel.Children.Add(flag);
            }
            else if (row.Flag == GanttFlag.NotSet)
            {
                var flag = new TextBlock { Text = "Chưa chốt", FontSize = 13 };
                flag.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
                namePanel.Children.Add(flag);
            }
            grid.Children.Add(namePanel);

            var canvas = new Canvas { Width = TimelineWidth, Height = RowHeight };
            Grid.SetColumn(canvas, 1);
            var barStart = row.BaselineStart ?? row.Task.StartDate ?? row.Task.DueDate;
            var barEnd = row.BaselineEnd ?? row.Task.DueDate;
            if (row.BaselineStart is not null || row.BaselineEnd is not null)
            {
                var baselineBar = new Border
                {
                    Height = BarHeight,
                    BorderThickness = new Thickness(1),
                    BorderBrush = TaskCard.Brush("PrimaryText", "#7C3AED"),
                    Background = System.Windows.Media.Brushes.Transparent,
                    Width = Math.Max(4, X(barEnd) - X(barStart)),
                };
                Canvas.SetLeft(baselineBar, X(barStart));
                Canvas.SetTop(baselineBar, 8);
                canvas.Children.Add(baselineBar);
            }
            var actualBar = new Border
            {
                Height = BarHeight,
                Background = TaskCard.Brush("CyanText", "#0E7490"),
                Width = Math.Max(4, X(row.Task.DueDate) - X(row.Task.StartDate ?? row.Task.DueDate)),
            };
            Canvas.SetLeft(actualBar, X(row.Task.StartDate ?? row.Task.DueDate));
            Canvas.SetTop(actualBar, 8 + BarHeight + BarGap);
            canvas.Children.Add(actualBar);
            grid.Children.Add(canvas);

            // Bấm hàng việc mở S3 chi tiết việc (như S0/S1/S2).
            var task = row.Task;
            grid.Cursor = System.Windows.Input.Cursors.Hand;
            grid.MouseLeftButtonUp += (_, _) => _openTask(task);

            _rowsPanel.Children.Add(grid);
        }
    }
}
