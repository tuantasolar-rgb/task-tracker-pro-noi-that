// R11 — S7 Dashboard (viết lại sạch từ V2-15, GIỮ + BỔ SUNG V2.1): hàng KPI
// 4 thẻ (Việc đang mở · Việc trễ hạn · Việc chờ nghiệm thu · Việc hoàn thành) +
// dòng phụ giá trị tồn kho trên thẻ KPI 3 + lọc Giai đoạn thi công / Kỳ báo cáo
// + lưới 6 biểu đồ OxyPlot 2.2.0 (BĐ1–BĐ6, BĐ5 có thanh kế hoạch baseline) +
// drill-down mở S1 đã lọc + khối "Nhật ký nhắc gần đây" + nút Xuất báo cáo
// (Excel ClosedXML) / In báo cáo (PrintService).
// Mọi số đọc từ DashboardService tại thời điểm hiển thị (không hard-code).
// Code-behind thuần như R5–R10, không XAML mới. KPI kho KHÔNG chịu lọc
// (service đã tách riêng); dòng phụ tiền chỉ hiện với Quản lý + Thủ kho.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.Wpf;
using TaskTrackerPro.Core;
using FontWeights = System.Windows.FontWeights;

namespace TaskTrackerPro.Wpf.Views;

public sealed class DashboardView : UserControl
{
    private static readonly OxyColor Cyan = OxyColor.FromRgb(0x06, 0xB6, 0xD4);
    private static readonly OxyColor Red = OxyColor.FromRgb(0xEF, 0x44, 0x44);
    private static readonly OxyColor Gray = OxyColor.FromRgb(0x94, 0xA3, 0xB8);
    private static readonly OxyColor GridLine = OxyColor.FromRgb(0x2A, 0x2F, 0x3F);

    private readonly DashboardService _svc;
    private readonly TaskService _tasks;
    private readonly Func<User> _currentUser;
    private readonly Action<TaskFilter> _showTaskList;
    private readonly Action<long> _showProject;
    private readonly Action<WorkTask> _openTask;

    private DashboardFilter _filter = DashboardFilter.Default;
    private DashboardData? _data;
    private bool _reloadingFilters;

    private readonly ComboBox _stageFilter = new() { Width = 200 };
    private readonly ComboBox _periodFilter = new() { Width = 150 };
    private readonly TextBlock _kpiOpen = new();
    private readonly TextBlock _kpiOverdue = new();
    private readonly TextBlock _kpiWaiting = new();
    private readonly TextBlock _kpiCompleted = new();
    private readonly TextBlock _kpiStockSub = new();
    private readonly TextBlock _emptyText = new();
    private readonly StackPanel _reminderPanel = new();
    private readonly PlotView _plot1 = new() { Name = "Plot1", Height = 210 };
    private readonly PlotView _plot2 = new() { Name = "Plot2", Height = 210 };
    private readonly PlotView _plot3 = new() { Name = "Plot3", Height = 210 };
    private readonly PlotView _plot4 = new() { Name = "Plot4", Height = 210 };
    private readonly PlotView _plot5 = new() { Name = "Plot5", Height = 210 };
    private readonly PlotView _plot6 = new() { Name = "Plot6", Height = 210 };
    private readonly TextBlock _empty1 = new();
    private readonly TextBlock _empty2 = new();
    private readonly TextBlock _empty3 = new();
    private readonly TextBlock _empty4 = new();
    private readonly TextBlock _empty5 = new();
    private readonly TextBlock _empty6 = new();
    private PlotModel? _model1, _model2, _model3, _model4, _model5, _model6;

    public DashboardView(AppDb db, Func<User> currentUser, Action<TaskFilter> showTaskList,
        Action<long> showProject, Action<WorkTask> openTask)
    {
        _svc = new DashboardService(db);
        _tasks = new TaskService(db);
        _currentUser = currentUser;
        _showTaskList = showTaskList;
        _showProject = showProject;
        _openTask = openTask;
        Background = TaskCard.Brush("AppBg", "#F8FAFC");

        var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var panel = new StackPanel { Margin = new Thickness(24) };
        root.Content = panel;
        Content = root;

        panel.Children.Add(new TextBlock { Text = "Dashboard", FontSize = 22, FontWeight = FontWeights.Bold });
        panel.Children.Add(new TextBlock
        {
            Text = "Sức khỏe toàn công ty: số lớn, tiến độ, tiền (khi có).",
            FontSize = 14,
            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            Margin = new Thickness(0, 4, 0, 0),
        });

        // Hàng lọc (mẫu chung §A6: WrapPanel — thêm ô thì xuống hàng, không cắt nút).
        var filterRow = new WrapPanel { Margin = new Thickness(0, 16, 0, 0), Style = TaskCard.TryStyle("FilterRow") };
        filterRow.Children.Add(new TextBlock { Text = "Giai đoạn thi công:", VerticalAlignment = System.Windows.VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        _stageFilter.Items.Add(new ComboBoxItem { Content = "Tất cả", Tag = null });
        foreach (var (stage, name) in StageNames.All)
            _stageFilter.Items.Add(new ComboBoxItem { Content = name, Tag = stage });
        _stageFilter.SelectedIndex = 0;
        _stageFilter.SelectionChanged += (_, _) => OnFilterChanged();
        filterRow.Children.Add(_stageFilter);
        filterRow.Children.Add(new TextBlock { Text = "Kỳ báo cáo:", VerticalAlignment = System.Windows.VerticalAlignment.Center, Margin = new Thickness(16, 0, 8, 0) });
        _periodFilter.Items.Add(new ComboBoxItem { Content = "Ngày", Tag = ReportPeriod.Ngay });
        _periodFilter.Items.Add(new ComboBoxItem { Content = "Tuần", Tag = ReportPeriod.Tuan });
        _periodFilter.Items.Add(new ComboBoxItem { Content = "Tháng", Tag = ReportPeriod.Thang });
        _periodFilter.Items.Add(new ComboBoxItem { Content = "Tất cả", Tag = ReportPeriod.TatCa });
        _periodFilter.SelectedIndex = 2;
        _periodFilter.SelectionChanged += (_, _) => OnFilterChanged();
        filterRow.Children.Add(_periodFilter);
        var clearButton = new Button { Content = "Xóa bộ lọc", Style = TaskCard.TryStyle("TextButton"), Margin = new Thickness(16, 0, 0, 0) };
        clearButton.Click += (_, _) => ClearFilter();
        filterRow.Children.Add(clearButton);
        panel.Children.Add(filterRow);

        // Hàng KPI 4 thẻ (spec: cao 110px, số 24px bold; TabIndex riêng 9–12).
        var kpiGrid = new UniformGrid { Columns = 4, Margin = new Thickness(-8, 16, -8, 0) };
        kpiGrid.Children.Add(KpiCard("Việc đang mở", _kpiOpen, null, 9, () =>
            _showTaskList(DashboardService.FilterForOpen(_filter))));
        kpiGrid.Children.Add(KpiCard("Việc trễ hạn", _kpiOverdue, null, 10, () =>
            _showTaskList(DashboardService.FilterForOverdue(_filter))));
        kpiGrid.Children.Add(KpiCard("Việc chờ nghiệm thu", _kpiWaiting, _kpiStockSub, 11, () =>
            _showTaskList(DashboardService.FilterForWaiting(_filter))));
        kpiGrid.Children.Add(KpiCard("Việc hoàn thành", _kpiCompleted, null, 12, () =>
            _showTaskList(DashboardService.FilterForCompleted(_filter))));
        panel.Children.Add(kpiGrid);

        // Khối "Nhật ký nhắc gần đây" (đọc từ R8 ListReminderLog).
        panel.Children.Add(new TextBlock { Text = "Nhật ký nhắc gần đây", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 24, 0, 8) });
        panel.Children.Add(_reminderPanel);

        // Lưới 6 biểu đồ cố định 2 cột × 3 hàng, thẻ cao ~260px, lề ngoài = 24px.
        var chartGrid = new UniformGrid { Columns = 2, Margin = new Thickness(-8, 16, -8, 0) };
        chartGrid.Children.Add(ChartCard("BĐ1 — Việc mở theo trạng thái", _plot1, _empty1));
        chartGrid.Children.Add(ChartCard("BĐ2 — Việc quá hạn theo người", _plot2, _empty2));
        chartGrid.Children.Add(ChartCard("BĐ3 — Việc hoàn thành mỗi tuần", _plot3, _empty3));
        chartGrid.Children.Add(ChartCard("BĐ4 — Việc chờ nghiệm thu", _plot4, _empty4));
        chartGrid.Children.Add(ChartCard("BĐ5 — Tiến độ theo dự án", _plot5, _empty5, "■ Kế hoạch ■ Thực tế"));
        chartGrid.Children.Add(ChartCard("BĐ6 — Vật tư báo thiếu", _plot6, _empty6));
        panel.Children.Add(chartGrid);
        foreach (var plot in new[] { _plot1, _plot2, _plot3, _plot4, _plot5, _plot6 })
            plot.MouseLeftButtonUp += Plot_Click;

        // Nút Xuất báo cáo (Excel) + In báo cáo (PrintService).
        var actionRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 24, 0, 0) };
        var exportButton = new Button { Content = "Xuất báo cáo", Style = TaskCard.TryStyle("PrimaryButton") };
        exportButton.Click += (_, _) => ExportExcel();
        actionRow.Children.Add(exportButton);
        var printButton = new Button { Content = "In báo cáo", Style = TaskCard.TryStyle("SecondaryButton"), Margin = new Thickness(8, 0, 0, 0) };
        printButton.Click += (_, _) => PrintReport();
        actionRow.Children.Add(printButton);
        panel.Children.Add(actionRow);

        _emptyText.FontSize = 14;
        _emptyText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _emptyText.Margin = new Thickness(0, 16, 0, 0);
        _emptyText.Visibility = Visibility.Collapsed;
        panel.Children.Add(_emptyText);
    }

    public void Refresh()
    {
        var user = _currentUser();
        _data = _svc.GetDashboard(_filter, user);
        var k = _data.Kpis;
        _kpiOpen.Text = k.OpenCount.ToString();
        _kpiOverdue.Text = k.OverdueCount.ToString();
        _kpiWaiting.Text = k.WaitingCount.ToString();
        _kpiCompleted.Text = k.CompletedCount.ToString();
        // Dòng phụ giá trị tồn kho trên thẻ KPI 3 — chỉ Quản lý + Thủ kho thấy;
        // chưa đủ dữ liệu đơn giá nhập thì hiện câu đó thay vì 0 đ.
        if (!k.CanSeeStockValue)
        {
            _kpiStockSub.Visibility = Visibility.Collapsed;
        }
        else
        {
            _kpiStockSub.Visibility = Visibility.Visible;
            _kpiStockSub.Text = k.StockValue is null
                ? "Chưa đủ dữ liệu đơn giá nhập"
                : $"Giá trị tồn kho: {MoneyFormat.Vnd(k.StockValue.Value)}";
        }

        _emptyText.Visibility = _data.HasProjects ? Visibility.Collapsed : Visibility.Visible;
        _emptyText.Text = "Chưa có dự án nào.";

        // Nhật ký nhắc gần đây (5 dòng mới nhất của người đang đăng nhập).
        _reminderPanel.Children.Clear();
        var reminders = _svc.RecentReminders(user.Id, 5);
        if (reminders.Count == 0)
        {
            _reminderPanel.Children.Add(new TextBlock
            {
                Text = "Chưa có nhắc nào gần đây.",
                FontSize = 14,
                Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            });
        }
        else
        {
            foreach (var n in reminders)
            {
                _reminderPanel.Children.Add(new TextBlock
                {
                    Text = $"{n.Title} — {n.CreatedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm}",
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 0, 4),
                    TextWrapping = TextWrapping.Wrap,
                });
            }
        }

        RenderCharts();
    }

    // ---------- Thẻ KPI / thẻ biểu đồ ----------

    private Border KpiCard(string label, TextBlock valueText, TextBlock? subText, int tabIndex, Action onDrillDown)
    {
        valueText.FontSize = 24;
        valueText.FontWeight = FontWeights.Bold;
        valueText.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = label,
            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            FontSize = 14,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
        });
        stack.Children.Add(valueText);
        if (subText is not null)
        {
            subText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            subText.FontSize = 13;
            subText.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
            subText.TextWrapping = TextWrapping.Wrap;
            subText.Margin = new Thickness(0, 4, 0, 0);
            stack.Children.Add(subText);
        }
        var card = new Border
        {
            Background = TaskCard.Brush("CardBg", "#FFFFFF"),
            BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Margin = new Thickness(8),
            Height = 110,
            Child = stack,
            Focusable = true,
            Cursor = Cursors.Hand,
        };
        KeyboardNavigation.SetTabIndex(card, tabIndex);
        card.MouseLeftButtonUp += (_, _) => onDrillDown();
        card.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Return || e.Key == Key.Space) { onDrillDown(); e.Handled = true; }
        };
        return card;
    }

    private static Border ChartCard(string title, PlotView plot, TextBlock emptyText, string? legend = null)
    {
        emptyText.Text = "Không có dữ liệu trong khoảng đã chọn.";
        emptyText.FontSize = 14;
        emptyText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        emptyText.Margin = new Thickness(0, 8, 0, 0);
        emptyText.Visibility = Visibility.Collapsed;
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.Bold });
        stack.Children.Add(plot);
        if (legend is not null)
            stack.Children.Add(new TextBlock
            {
                Text = legend,
                FontSize = 13,
                Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            });
        stack.Children.Add(emptyText);
        return new Border
        {
            Background = TaskCard.Brush("CardBg", "#FFFFFF"),
            BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Margin = new Thickness(8),
            Height = 260,
            Child = stack,
        };
    }

    // ---------- 6 biểu đồ OxyPlot ----------

    private void RenderCharts()
    {
        var d = _data;
        if (d is null) return;

        _model1 = BuildBarModel(
            d.ByStatus.Select(s => s.Count).ToList(),
            d.ByStatus.Select(s => TaskStatusNames.NameOf(s.Status)).ToList(), Cyan);
        SetChart(_plot1, _empty1, _model1, d.ByStatus.Count > 0 && d.ByStatus.Sum(s => s.Count) > 0);

        _model2 = BuildBarModel(
            d.OverdueByPerson.Select(p => p.Count).ToList(),
            d.OverdueByPerson.Select(p => p.UserName).ToList(), Red);
        SetChart(_plot2, _empty2, _model2, d.OverdueByPerson.Count > 0);

        _model3 = BuildColumnModel(
            d.CompletedByWeek.Select(w => w.Count).ToList(),
            d.CompletedByWeek.Select(w => w.WeekStart.ToString("dd/MM")).ToList());
        SetChart(_plot3, _empty3, _model3, d.CompletedByWeek.Sum(w => w.Count) > 0);

        _model4 = BuildBarModel(
            d.WaitingTop.Select(w => w.DaysWaiting).ToList(),
            d.WaitingTop.Select(w => w.Title).ToList(), Cyan);
        SetChart(_plot4, _empty4, _model4, d.WaitingTop.Count > 0);

        _model5 = BuildProjectModel(d.ByProject);
        SetChart(_plot5, _empty5, _model5, d.ByProject.Count > 0);

        _model6 = BuildBarModel(
            d.Shortages.Select(s => s.Count).ToList(),
            d.Shortages.Select(s => s.Name).ToList(), Cyan);
        SetChart(_plot6, _empty6, _model6, d.Shortages.Count > 0);
    }

    private static void SetChart(PlotView plot, TextBlock emptyText, PlotModel? model, bool hasData)
    {
        plot.Model = hasData ? model : null;
        plot.Visibility = hasData ? Visibility.Visible : Visibility.Collapsed;
        emptyText.Visibility = hasData ? Visibility.Collapsed : Visibility.Visible;
    }

    // OxyPlot 2.2 không có ColumnSeries riêng — BarSeries vẽ cột đứng khi trục danh
    // mục nằm ngang (Bottom), cột ngang khi trục danh mục nằm dọc (Left).
    // Nhãn trục 13px (tối thiểu desktop).
    private static CategoryAxis MakeCategoryAxis(AxisPosition position, List<string> labels, OxyColor text, OxyColor grid)
    {
        var axis = new CategoryAxis
        {
            Position = position,
            TextColor = text,
            FontSize = 13,
            TicklineColor = grid,
            AxislineColor = grid,
            GapWidth = 0.5,
        };
        foreach (var l in labels) axis.Labels.Add(l);
        return axis;
    }

    private static PlotModel BuildBarModel(List<int> values, List<string> labels, OxyColor fill)
    {
        var text = AxisTextColor();
        var model = new PlotModel
        {
            Background = OxyColors.Transparent,
            PlotAreaBackground = OxyColors.Transparent,
            TextColor = text,
        };
        model.Axes.Add(MakeCategoryAxis(AxisPosition.Left, labels, text, GridLine));
        model.Axes.Add(new LinearAxis
        {
            Position = AxisPosition.Bottom,
            Minimum = 0,
            AbsoluteMinimum = 0,
            MinimumPadding = 0,
            TextColor = text,
            FontSize = 13,
            TicklineColor = GridLine,
            AxislineColor = GridLine,
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = GridLine,
        });
        model.Series.Add(new BarSeries
        {
            ItemsSource = values.Select(v => new BarItem { Value = v }).ToList(),
            FillColor = fill,
            LabelPlacement = LabelPlacement.Outside,
            LabelFormatString = "{0}",
        });
        return model;
    }

    private static PlotModel BuildColumnModel(List<int> values, List<string> labels)
    {
        var text = AxisTextColor();
        var model = new PlotModel
        {
            Background = OxyColors.Transparent,
            PlotAreaBackground = OxyColors.Transparent,
            TextColor = text,
        };
        model.Axes.Add(MakeCategoryAxis(AxisPosition.Bottom, labels, text, GridLine));
        model.Axes.Add(new LinearAxis
        {
            Position = AxisPosition.Left,
            Minimum = 0,
            AbsoluteMinimum = 0,
            MinimumPadding = 0,
            TextColor = text,
            FontSize = 13,
            TicklineColor = GridLine,
            AxislineColor = GridLine,
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = GridLine,
        });
        model.Series.Add(new BarSeries
        {
            ItemsSource = values.Select(v => new BarItem { Value = v }).ToList(),
            FillColor = Cyan,
            LabelPlacement = LabelPlacement.Outside,
            LabelFormatString = "{0}",
        });
        return model;
    }

    /// <summary>BĐ5: mỗi dự án 2 cột — kế hoạch (xám, từ baseline S15) + thực tế (cyan).
    /// Chưa chốt baseline thì cột kế hoạch = 0 (chú giải dưới biểu đồ ghi rõ).</summary>
    private static PlotModel BuildProjectModel(List<ProjectProgress> rows)
    {
        var text = AxisTextColor();
        var model = new PlotModel
        {
            Background = OxyColors.Transparent,
            PlotAreaBackground = OxyColors.Transparent,
            TextColor = text,
        };
        model.Axes.Add(MakeCategoryAxis(AxisPosition.Bottom,
            rows.Select(p => p.ProjectName).ToList(), text, GridLine));
        model.Axes.Add(new LinearAxis
        {
            Position = AxisPosition.Left,
            Minimum = 0,
            AbsoluteMinimum = 0,
            Maximum = 100,
            TextColor = text,
            FontSize = 13,
            TicklineColor = GridLine,
            AxislineColor = GridLine,
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = GridLine,
        });
        model.Series.Add(new BarSeries
        {
            Title = "Kế hoạch",
            ItemsSource = rows.Select(p => new BarItem { Value = p.PlannedPercent ?? 0 }).ToList(),
            FillColor = Gray,
            LabelPlacement = LabelPlacement.Outside,
            LabelFormatString = "{0}",
        });
        model.Series.Add(new BarSeries
        {
            Title = "Thực tế",
            ItemsSource = rows.Select(p => new BarItem { Value = p.Percent }).ToList(),
            FillColor = Cyan,
            LabelPlacement = LabelPlacement.Outside,
            LabelFormatString = "{0}",
        });
        return model;
    }

    // Màu chữ trục theo theme — theme sáng dùng token TextMain (≥ 4,5:1 trên nền
    // sáng); theme tối giữ #C6CBD8 (đủ tương phản trên nền tối). Không có
    // Application thì về màu tối (mặc định).
    private static OxyColor AxisTextColor()
    {
        var app = Application.Current;
        if (app is not null)
        {
            try
            {
                if (app.Resources["CardBg"] is SolidColorBrush card
                    && card.Color.R == 0xFF && card.Color.G == 0xFF && card.Color.B == 0xFF
                    && app.Resources["TextMain"] is SolidColorBrush main)
                    return OxyColor.FromRgb(main.Color.R, main.Color.G, main.Color.B);
            }
            catch
            {
                // Về màu tối bên dưới.
            }
        }
        return OxyColor.FromRgb(0xC6, 0xCB, 0xD8);
    }

    // ---------- Drill-down: bấm 1 cột/hàng → sang S1 đã lọc / S4 ----------

    private void Plot_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not PlotView plot || _data is null) return;
        var pos = e.GetPosition(plot);
        var args = new HitTestArguments(new ScreenPoint(pos.X, pos.Y), 10);
        switch (plot.Name)
        {
            case "Plot1":
                {
                    var hit = _model1?.Series.OfType<BarSeries>().FirstOrDefault()?.HitTest(args);
                    if (hit is null) return;
                    DrillDownStatus((int)Math.Round(hit.Index));
                    break;
                }
            case "Plot2":
                {
                    var hit = _model2?.Series.OfType<BarSeries>().FirstOrDefault()?.HitTest(args);
                    if (hit is null) return;
                    DrillDownOverdue((int)Math.Round(hit.Index));
                    break;
                }
            case "Plot3":
                {
                    var hit = _model3?.Series.OfType<BarSeries>().FirstOrDefault()?.HitTest(args);
                    if (hit is null) return;
                    DrillDownWeek((int)Math.Round(hit.Index));
                    break;
                }
            case "Plot4":
                {
                    var hit = _model4?.Series.OfType<BarSeries>().FirstOrDefault()?.HitTest(args);
                    if (hit is null) return;
                    // Bấm 1 việc chờ → mở S3 của việc đó (như dòng chờ ở V2-15).
                    if (_data.WaitingTop.Count == 0) return;
                    var index = (int)Math.Round(hit.Index);
                    if (index < 0 || index >= _data.WaitingTop.Count) return;
                    var task = _tasks.GetTask(_data.WaitingTop[index].TaskId);
                    if (task is not null) _openTask(task);
                    break;
                }
            case "Plot5":
                {
                    var hit = _model5?.Series.OfType<BarSeries>().FirstOrDefault()?.HitTest(args);
                    if (hit is null) return;
                    var index = (int)Math.Round(hit.Index);
                    if (index < 0 || index >= _data.ByProject.Count) return;
                    _showProject(_data.ByProject[index].ProjectId);
                    break;
                }
            case "Plot6":
                {
                    var hit = _model6?.Series.OfType<BarSeries>().FirstOrDefault()?.HitTest(args);
                    if (hit is null) return;
                    _showTaskList(DashboardService.FilterForShortage(_filter));
                    break;
                }
        }
    }

    private void DrillDownStatus(int index)
    {
        if (_data is null || index < 0 || index >= _data.ByStatus.Count) return;
        _showTaskList(DashboardService.FilterForStatus(_data.ByStatus[index].Status, _filter));
    }

    private void DrillDownOverdue(int index)
    {
        if (_data is null || index < 0 || index >= _data.OverdueByPerson.Count) return;
        _showTaskList(DashboardService.FilterForOverduePerson(_data.OverdueByPerson[index].UserId, _filter));
    }

    private void DrillDownWeek(int index)
    {
        if (_data is null || index < 0 || index >= _data.CompletedByWeek.Count) return;
        _showTaskList(DashboardService.FilterForWeek(_data.CompletedByWeek[index].WeekStart, _filter));
    }

    // ---------- Lọc / xuất ----------

    private void OnFilterChanged()
    {
        if (_reloadingFilters) return;
        _filter = new DashboardFilter
        {
            Stage = (_stageFilter.SelectedItem as ComboBoxItem)?.Tag as Stage?,
            Period = (_periodFilter.SelectedItem as ComboBoxItem)?.Tag as ReportPeriod? ?? ReportPeriod.Thang,
        };
        Refresh();
    }

    private void ClearFilter()
    {
        _reloadingFilters = true;
        try
        {
            _stageFilter.SelectedIndex = 0;
            _periodFilter.SelectedIndex = 2;
        }
        finally { _reloadingFilters = false; }
        _filter = DashboardFilter.Default;
        Refresh();
    }

    private void ExportExcel()
    {
        if (_data is null) return;
        var dialog = new SaveFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = $"bao-cao-dashboard-{DateTime.Now:yyyyMMdd}.xlsx",
        };
        if (dialog.ShowDialog() != true) return;
        using var wb = DashboardExport.BuildDashboardWorkbook(_data, _filter);
        wb.SaveAs(dialog.FileName);
        MessageBox.Show("Đã lưu báo cáo Dashboard ra file:\n" + dialog.FileName,
            "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void PrintReport()
    {
        if (_data is null) return;
        PrintService.Print("Báo cáo Dashboard", ExportTemplates.DashboardText(_data, _filter));
    }
}
