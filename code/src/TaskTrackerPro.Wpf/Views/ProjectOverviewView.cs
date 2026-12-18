// R11 — S4 Tổng quan dự án (viết lại sạch từ V2-15, GIỮ + BỔ SUNG V2.1): đầu dự
// án + thanh tiến độ tổng cao 10px có vạch kế hoạch (baseline S15 qua
// GanttService.ProjectPlannedPercent) + cờ "Trễ" khi thực tế thấp hơn kế hoạch
// trên 10pp + 4 thẻ số có dòng phụ ngữ cảnh + dải tiền "Chi phí nhân công: {X} đ"
// (mới V2.1 — tổng Tasks.LaborCost qua TaskService.TotalLaborCostByProject) +
// danh sách việc tối đa 10 dòng, việc tắc trước + nút Xuất báo cáo (Excel
// ClosedXML) / In báo cáo (PrintService).
// Dải tiền ẩn với vai trò không được xem tiền (Thợ/Giám sát/Sale —
// FinanceVisibility.CanSeeCost). Code-behind thuần như R5–R10, không XAML mới.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public sealed class ProjectOverviewView : UserControl
{
    private readonly DashboardService _svc;
    private readonly TaskService _tasks;
    private readonly Func<User> _currentUser;
    private readonly Action<WorkTask> _openTask;
    private readonly Action _createTask;

    private long? _projectId;
    private bool _reloadingPicker;
    private ProjectOverview? _ov;

    private readonly ComboBox _projectPicker = new() { Width = 300 };
    private readonly StackPanel _body = new();

    public ProjectOverviewView(AppDb db, Func<User> currentUser, Action<WorkTask> openTask, Action createTask)
    {
        _svc = new DashboardService(db);
        _tasks = new TaskService(db);
        _currentUser = currentUser;
        _openTask = openTask;
        _createTask = createTask;
        Background = TaskCard.Brush("AppBg", "#F8FAFC");

        var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var panel = new StackPanel { Margin = new Thickness(24) };
        root.Content = panel;
        Content = root;

        panel.Children.Add(new TextBlock { Text = "Dự án", FontSize = 22, FontWeight = FontWeights.Bold });
        panel.Children.Add(new TextBlock
        {
            Text = "Sức khỏe 1 dự án: tiến độ, tiền, việc tắc.",
            FontSize = 14,
            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            Margin = new Thickness(0, 4, 0, 0),
        });

        var pickerRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        pickerRow.Children.Add(new TextBlock { Text = "Dự án:", VerticalAlignment = System.Windows.VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        _projectPicker.SelectionChanged += (_, _) => ProjectPicker_Changed();
        pickerRow.Children.Add(_projectPicker);
        var exportButton = new Button { Content = "Xuất báo cáo", Style = TaskCard.TryStyle("PrimaryButton"), Margin = new Thickness(16, 0, 0, 0) };
        exportButton.Click += (_, _) => ExportExcel();
        pickerRow.Children.Add(exportButton);
        var printButton = new Button { Content = "In báo cáo", Style = TaskCard.TryStyle("SecondaryButton"), Margin = new Thickness(8, 0, 0, 0) };
        printButton.Click += (_, _) => PrintReport();
        pickerRow.Children.Add(printButton);
        panel.Children.Add(pickerRow);
        panel.Children.Add(_body);
    }

    public void Refresh() => Refresh(null);

    public void Refresh(long? projectId)
    {
        _projectId = projectId ?? _projectId;
        var projects = _tasks.ListProjects();
        _reloadingPicker = true;
        _projectPicker.Items.Clear();
        foreach (var p in projects)
            _projectPicker.Items.Add(new ComboBoxItem { Content = $"{p.Code} — {p.Name}", Tag = p.Id });
        if (_projectId is null && projects.Count > 0) _projectId = projects[0].Id;
        _projectPicker.SelectedItem = _projectPicker.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(i => (long)i.Tag! == _projectId);
        _reloadingPicker = false;

        _body.Children.Clear();
        if (_projectId is null)
        {
            _body.Children.Add(new TextBlock
            {
                Text = "Chưa có dự án nào.",
                FontSize = 14,
                Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                Margin = new Thickness(0, 16, 0, 0),
            });
            return;
        }

        _ov = _svc.GetProjectOverview(_projectId.Value, _currentUser());
        var ov = _ov;
        var project = ov.Project;

        _body.Children.Add(new TextBlock
        {
            Text = project.Name,
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 16, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        });
        _body.Children.Add(new TextBlock
        {
            Text = $"Khách hàng: {project.Customer} · Địa chỉ: {project.Address} · Người phụ trách: {project.Manager}",
            FontSize = 14,
            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            Margin = new Thickness(0, 4, 0, 12),
            TextWrapping = TextWrapping.Wrap,
        });

        // Thanh tiến độ tổng cao 10px + vạch kế hoạch (2 cột star nên không cần đo
        // chiều rộng thật) + dòng "% kế hoạch" 13px TextSub + cờ Trễ > 10pp.
        var barGrid = new Grid { Height = 14, Margin = new Thickness(0, 0, 0, 4) };
        var totalBar = new ProgressBar
        {
            Height = 10,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Value = ov.ActualPercent,
            Maximum = 100,
            Foreground = TaskCard.Brush("Cyan", "#06B6D4"),
            Background = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(0),
        };
        barGrid.Children.Add(totalBar);
        if (ov.PlannedPercent is not null)
        {
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ov.PlannedPercent.Value, GridUnitType.Star) });
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100 - ov.PlannedPercent.Value, GridUnitType.Star) });
            Grid.SetColumnSpan(totalBar, 2);
            var marker = new Border
            {
                Width = 2,
                Height = 14,
                Background = TaskCard.Brush("TextMain", "#0F172A"),
                HorizontalAlignment = HorizontalAlignment.Right,
            };
            Grid.SetColumn(marker, 0);
            barGrid.Children.Add(marker);
        }
        _body.Children.Add(barGrid);
        var progressLine = new TextBlock
        {
            FontSize = 14,
            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            Margin = new Thickness(0, 0, 0, 8),
        };
        progressLine.Inlines.Add(new Run($"Tiến độ tổng: {ov.ActualPercent}% ({ov.DoneCount}/{ov.TotalCount} việc hoàn thành)"));
        if (ov.PlannedPercent is null)
        {
            progressLine.Inlines.Add(new Run(" · Chưa chốt kế hoạch.") { FontSize = 13 });
        }
        else
        {
            progressLine.Inlines.Add(new Run($" · Kế hoạch {ov.PlannedPercent}%") { FontSize = 13 });
            if (ov.Flag == GanttFlag.Late)
                progressLine.Inlines.Add(new Run(" · Trễ")
                {
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = TaskCard.Brush("RedText", "#DC2626"),
                });
        }
        _body.Children.Add(progressLine);

        // Dải tiền chi phí nhân công (mới V2.1) — ẩn với vai trò không được xem tiền.
        var moneyLine = new TextBlock
        {
            Text = $"Chi phí nhân công: {MoneyFormat.Vnd(ov.LaborCostTotal)}",
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 16),
            Visibility = ov.CanSeeLaborCost ? Visibility.Visible : Visibility.Collapsed,
        };
        _body.Children.Add(moneyLine);

        // 4 thẻ số (cao 96px, số 24px bold) + dòng phụ ngữ cảnh 13px TextSub.
        var grid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 16) };
        grid.Children.Add(StatCard("Việc quá hạn", ov.Overdue.ToString(),
            TaskCard.Brush("RedText", "#DC2626"), ov.OverdueSub));
        grid.Children.Add(StatCard("Chờ nghiệm thu", ov.Waiting.ToString(),
            TaskCard.Brush("YellowText", "#B45309"), ov.WaitingSub));
        grid.Children.Add(StatCard("Vật tư thiếu", ov.MaterialShortage.ToString(),
            TaskCard.Brush("YellowText", "#B45309"), ov.ShortageSub));
        grid.Children.Add(StatCard("Hoàn thành tuần này", ov.DoneThisWeek.ToString(),
            TaskCard.Brush("GreenText", "#15803D"), ov.DoneWeekSub));
        _body.Children.Add(grid);

        // Danh sách việc tối đa 10 dòng, việc tắc trước; chưa có việc thì hiện
        // trạng thái trống + nút "Tạo việc đầu tiên".
        if (ov.Tasks.Count == 0)
        {
            _body.Children.Add(new TextBlock
            {
                Text = "Dự án chưa có việc nào.",
                FontSize = 14,
                Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                Margin = new Thickness(0, 0, 0, 8),
            });
            var createButton = new Button { Content = "Tạo việc đầu tiên", Style = TaskCard.TryStyle("PrimaryButton") };
            createButton.Click += (_, _) => _createTask();
            _body.Children.Add(createButton);
            return;
        }

        _body.Children.Add(new TextBlock
        {
            Text = "Danh sách việc (việc tắc trước):",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 8),
        });
        foreach (var t in ov.Tasks)
        {
            // Việc 154 (b): dùng WorkTask.IsOverdue (đã về ngày VN ở việc 150)
            // — 1 nguồn sự thật duy nhất cho "quá hạn", không viết lại điều
            // kiện inline bằng ngày UTC rồi để 2 nơi định nghĩa khác nhau.
            var isOverdue = t.IsOverdue;
            var row = new Border
            {
                Background = TaskCard.Brush("CardBg", "#FFFFFF"),
                BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 8, 16, 8),
                Margin = new Thickness(0, 0, 0, 8),
                Cursor = Cursors.Hand,
            };
            var line = new TextBlock { FontSize = 14, TextWrapping = TextWrapping.Wrap };
            line.Inlines.Add(new Run($"{t.Code} · {t.Title} · "));
            line.Inlines.Add(new Run(TaskStatusNames.NameOf(t.Status))
            {
                Foreground = isOverdue
                    ? TaskCard.Brush("RedText", "#DC2626")
                    : TaskCard.Brush("TextSub", "#5E6E83"),
                FontWeight = isOverdue ? FontWeights.Bold : FontWeights.Normal,
            });
            line.Inlines.Add(new Run($" · Hạn {t.DueDate:dd/MM/yyyy} · {t.ChecklistPercent}%"));
            row.Child = line;
            var task = t;
            row.MouseLeftButtonUp += (_, _) => _openTask(task);
            row.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Return || e.Key == Key.Space) { _openTask(task); e.Handled = true; }
            };
            row.Focusable = true;
            _body.Children.Add(row);
        }
    }

    private static Border StatCard(string label, string value, SolidColorBrush color, string sub) => new()
    {
        Background = TaskCard.Brush("CardBg", "#FFFFFF"),
        BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(16),
        Margin = new Thickness(0, 0, 8, 0),
        Height = 96,
        Child = new StackPanel
        {
            Children =
            {
                new TextBlock { Text = label, Foreground = TaskCard.Brush("TextSub", "#5E6E83"), FontSize = 14, HorizontalAlignment = System.Windows.HorizontalAlignment.Center },
                new TextBlock { Text = value, Foreground = color, FontSize = 24, FontWeight = FontWeights.Bold, HorizontalAlignment = System.Windows.HorizontalAlignment.Center },
                new TextBlock { Text = sub, Foreground = TaskCard.Brush("TextSub", "#5E6E83"), FontSize = 13, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) },
            },
        },
    };

    private void ProjectPicker_Changed()
    {
        if (_reloadingPicker) return;
        if (_projectPicker.SelectedItem is ComboBoxItem sel && sel.Tag is long id) Refresh(id);
    }

    private void ExportExcel()
    {
        if (_ov is null) return;
        var dialog = new SaveFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = $"bao-cao-du-an-{_ov.Project.Code}-{DateTime.Now:yyyyMMdd}.xlsx",
        };
        if (dialog.ShowDialog() != true) return;
        using var wb = DashboardExport.BuildProjectWorkbook(_ov);
        wb.SaveAs(dialog.FileName);
        MessageBox.Show("Đã lưu báo cáo dự án ra file:\n" + dialog.FileName,
            "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void PrintReport()
    {
        if (_ov is null) return;
        PrintService.Print($"Tổng quan dự án — {_ov.Project.Name}", ExportTemplates.ProjectText(_ov));
    }
}
