// S4 — Tổng quan dự án: sức khỏe dự án + xuất danh sách (in/PDF) để đối chiếu tại công trình.

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class ProjectOverviewView : UserControl, IRefreshable
{
    private long? _projectId;
    private bool _reloadingPicker;

    public ProjectOverviewView() => InitializeComponent();

    public void Refresh() => Refresh(null);

    public void Refresh(long? projectId)
    {
        _projectId = projectId ?? _projectId;
        var svc = AppState.Tasks;
        var projects = svc.ListProjects();
        _reloadingPicker = true;
        ProjectPicker.Items.Clear();
        foreach (var p in projects) ProjectPicker.Items.Add(new ComboBoxItem { Content = $"{p.Code} — {p.Name}", Tag = p.Id });
        if (_projectId is null && projects.Count > 0) _projectId = projects[0].Id;
        ProjectPicker.SelectedItem = ProjectPicker.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long)i.Tag! == _projectId);
        _reloadingPicker = false;
        Body.Children.Clear();
        if (_projectId is null)
        {
            Body.Children.Add(new TextBlock { Text = "Chưa có dự án nào — bấm “+ Tạo dự án”.", FontSize = 16, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
            return;
        }
        var project = svc.GetProject(_projectId.Value)!;
        var stats = svc.GetProjectStats(_projectId.Value);
        // V2-15 (T5, U-S4-1): dòng phụ ngữ cảnh cho 4 thẻ số (13px TextSub, §C S4).
        var (tasks, _) = svc.ListTasks(new TaskFilter { ProjectId = _projectId.Value, PageSize = 1000 });
        // Sửa sau code-review (vòng việc 98, §C S4): mẫu số của % thực tế theo BĐ5 —
        // tổng việc KHÔNG tính Hủy (cùng mẫu số với stats.Percent).
        var denom = tasks.Count(t => t.Status != WorkTaskStatus.Huy);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var overdueTasks = tasks.Where(t => t.IsOverdue).ToList();
        var waitingTasks = tasks.Where(t => t.Status == WorkTaskStatus.ChoNghiemThu).ToList();
        // "Mã dưới định mức": đếm dòng vật tư trạng thái Thiếu trong toàn dự án.
        var shortageCodes = tasks.Sum(t => svc.ListMaterials(t.Id).Count(m => m.Status == MaterialStatus.Thieu));
        var weekStart = TaskService.WeekStart(today);
        var weekTasks = tasks.Count(t => t.DueDate >= weekStart && t.DueDate <= weekStart.AddDays(6));
        var overdueSub = stats.Overdue > 0
            ? $"Việc quá hạn lâu nhất {overdueTasks.Max(t => today.DayNumber - t.DueDate.DayNumber)} ngày"
            : "Không có việc quá hạn";
        // "Chờ lâu nhất": chưa lưu thời điểm gửi nghiệm thu nên tính theo hạn —
        // số ngày đã quá hạn của việc chờ lâu nhất (0 nếu chưa quá hạn).
        var waitingSub = stats.Waiting > 0
            ? $"Chờ lâu nhất {waitingTasks.Max(t => Math.Max(0, today.DayNumber - t.DueDate.DayNumber))} ngày"
            : "Không có việc chờ nghiệm thu";
        var shortageSub = stats.MaterialShortage > 0 ? $"{shortageCodes} mã dưới định mức" : "Không có vật tư thiếu";
        var doneWeekSub = $"Trong {weekTasks} việc của tuần";
        // V1.1: chip MẪU cạnh tên dự án mẫu.
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(new TextBlock { Text = project.Name, FontSize = 20, FontWeight = FontWeights.Bold });
        if (project.IsSample) titleRow.Children.Add(ViewHelper.SampleChip());
        Body.Children.Add(titleRow);
        Body.Children.Add(new TextBlock { Text = $"Khách hàng: {project.Customer} · Địa chỉ: {project.Address} · Người phụ trách: {project.Manager}", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 4, 0, 12), TextWrapping = TextWrapping.Wrap });
        // V2-15 T9 (§D2, U-S4-1): thanh tiến độ tổng có vạch kế hoạch (cùng hàm %
        // kế hoạch dùng chung với BĐ5 — GanttService.ProjectPlannedPercent) +
        // dòng "% kế hoạch" 13px TextSub + cờ "Trễ" khi thực tế thấp hơn kế hoạch
        // trên 10pp. Vạch đặt bằng 2 cột star (kế hoạch / còn lại) nên không cần
        // đo chiều rộng thật của thanh.
        var planned = AppState.Gantt.ProjectPlannedPercent(_projectId.Value);
        var barGrid = new Grid { Height = 14, Margin = new Thickness(0, 0, 0, 4) };
        var totalBar = new ProgressBar { Height = 10, VerticalAlignment = VerticalAlignment.Center, Value = stats.Percent, Maximum = 100, Foreground = (SolidColorBrush)Application.Current.Resources["Cyan"], Background = (SolidColorBrush)Application.Current.Resources["CardBorder"], BorderThickness = new Thickness(0) };
        barGrid.Children.Add(totalBar);
        if (planned is not null)
        {
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(planned.Value, GridUnitType.Star) });
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100 - planned.Value, GridUnitType.Star) });
            Grid.SetColumnSpan(totalBar, 2);
            var marker = new Border { Width = 2, Height = 14, Background = (SolidColorBrush)Application.Current.Resources["TextMain"], HorizontalAlignment = HorizontalAlignment.Right };
            Grid.SetColumn(marker, 0);
            barGrid.Children.Add(marker);
        }
        Body.Children.Add(barGrid);
        var progressLine = new TextBlock { FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 16) };
        progressLine.Inlines.Add(new Run($"Tiến độ tổng: {stats.Percent}% ({stats.Done}/{denom} việc hoàn thành)"));
        if (planned is null)
        {
            progressLine.Inlines.Add(new Run(" · Chưa chốt kế hoạch.") { FontSize = 13 });
        }
        else
        {
            progressLine.Inlines.Add(new Run($" · Kế hoạch {planned.Value}%") { FontSize = 13 });
            if (GanttService.FlagOf(stats.Percent, planned.Value) == GanttFlag.Late)
                progressLine.Inlines.Add(new Run(" · Trễ") { FontSize = 13, FontWeight = FontWeights.Bold, Foreground = (SolidColorBrush)Application.Current.Resources["RedText"] });
        }
        Body.Children.Add(progressLine);

        var grid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 16) };
        grid.Children.Add(StatCard("Việc quá hạn", stats.Overdue.ToString(), (SolidColorBrush)Application.Current.Resources["RedText"], overdueSub));
        grid.Children.Add(StatCard("Chờ nghiệm thu", stats.Waiting.ToString(), (SolidColorBrush)Application.Current.Resources["YellowText"], waitingSub));
        grid.Children.Add(StatCard("Vật tư thiếu", stats.MaterialShortage.ToString(), (SolidColorBrush)Application.Current.Resources["YellowText"], shortageSub));
        grid.Children.Add(StatCard("Hoàn thành tuần này", stats.DoneThisWeek.ToString(), (SolidColorBrush)Application.Current.Resources["GreenText"], doneWeekSub));
        Body.Children.Add(grid);

        // V2-15 (T5): không việc → "Chưa có việc nào."; không việc quá hạn → ẩn khối.
        if (tasks.Count == 0)
        {
            Body.Children.Add(new TextBlock { Text = "Chưa có việc nào.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 8) });
        }
        else if (overdueTasks.Count > 0)
        {
            Body.Children.Add(new TextBlock { Text = "Việc quá hạn (10 việc đầu):", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
            foreach (var t in overdueTasks.OrderBy(t => t.DueDate).Take(10))
                Body.Children.Add(ViewHelper.TaskRow(t, svc, onOpen: x => AppState.Main.Show("Detail", x.Id)));
        }
    }

    private static Border StatCard(string label, string value, SolidColorBrush color, string sub) => new()
    {
        Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
        BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(16),
        Margin = new Thickness(0, 0, 8, 0),
        Child = new StackPanel
        {
            Children =
            {
                new TextBlock { Text = label, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center },
                new TextBlock { Text = value, Foreground = color, FontSize = 36, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center },
                new TextBlock { Text = sub, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) }
            }
        }
    };

    private void ProjectPicker_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_reloadingPicker) return;
        if (ProjectPicker.SelectedItem is ComboBoxItem sel && sel.Tag is long id) Refresh(id);
    }

    private void CreateProject_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new ProjectCreateDialog();
        if (dlg.ShowDialog() != true) return;
        ViewHelper.Run(() =>
        {
            // V2-7: chọn mẫu "Nội thất 5 bước" thì tạo sẵn 5 việc + checklist mặc định
            // (không gán ngày — quản lý đặt ngày trong S4/Gantt), ngược lại tạo dự án trống.
            var p = dlg.UseTemplate
                ? AppState.Tasks.CreateProjectFromTemplate(dlg.ProjectName, dlg.Customer, dlg.Address, dlg.Start, dlg.End, dlg.Manager)
                : AppState.Tasks.AddProject(dlg.ProjectName, dlg.Customer, dlg.Address, dlg.Start, dlg.End, dlg.Manager);
            AppState.MarkSaved();
            Refresh(p.Id);
        });
    }

    private void EditProject_Click(object sender, RoutedEventArgs e)
    {
        if (_projectId is null) return;
        var project = AppState.Tasks.GetProject(_projectId.Value);
        if (project is null) return;
        var dlg = new ProjectCreateDialog(project);
        if (dlg.ShowDialog() != true) return;
        ViewHelper.Run(() =>
        {
            AppState.Tasks.UpdateProject(project.Id, dlg.ProjectName, dlg.Customer, dlg.Address, dlg.Start, dlg.End, dlg.Manager);
            AppState.MarkSaved();
            Refresh(project.Id);
        });
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        if (_projectId is null) return;
        var svc = AppState.Tasks;
        var project = svc.GetProject(_projectId.Value)!;
        // In qua FlowDocument (chữ đen trên nền trắng, ≥14px) + lưu CSV cùng lúc để đối chiếu tại công trình.
        var doc = new FlowDocument { FontFamily = new FontFamily("Segoe UI"), FontSize = 14, Background = Brushes.White, Foreground = Brushes.Black };
        doc.Blocks.Add(new Paragraph(new Run($"Danh sách việc — {project.Name} ({project.Code})")) { FontSize = 18, FontWeight = FontWeights.Bold });
        var (tasks, _) = svc.ListTasks(new TaskFilter { ProjectId = _projectId.Value, PageSize = 1000 });
        // V1.1: bản in có dòng mẫu thì in thêm dòng cảnh báo ở đầu trang.
        if (tasks.Any(t => t.IsSample))
            doc.Blocks.Add(new Paragraph(new Run("BẢN MẪU — KHÔNG CÓ GIÁ TRỊ THẬT")) { FontSize = 16, FontWeight = FontWeights.Bold });
        foreach (var t in tasks)
            doc.Blocks.Add(new Paragraph(new Run($"{t.Code} · {t.Title} · {t.Location} · {svc.UserName(t.AssigneeId)} · Hạn {t.DueDate:dd/MM/yyyy} · {TaskStatusNames.NameOf(t.Status)} · {t.ChecklistPercent}%")));
        var pd = new PrintDialog();
        if (pd.ShowDialog() == true) pd.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, $"Danh sách việc {project.Code}");
        var csv = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"danh-sach-viec-{project.Code}.csv");
        svc.ExportProjectCsv(_projectId.Value, csv);
        MessageBox.Show("Đã lưu bản CSV đối chiếu ra Desktop:\n" + csv, "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

/// <summary>Hộp tạo dự án nhanh: tên + khách hàng + địa chỉ + ngày + người phụ trách.
/// V2-7: khi tạo mới (không phải sửa) có thêm ô "Chọn mẫu dự án" — chọn "Nội thất 5 bước"
/// thì tạo sẵn 5 việc theo 5 bước + checklist mặc định, KHÔNG gán ngày.
/// LƯU Ý NHÃN MÀN: thiết kế V2-7 viết "khi tạo dự án mới ở S5" nhưng trong code thật,
/// tạo dự án nằm ở S4 (hộp này) còn S5 là tạo/sửa việc — ô mẫu đặt ở đây cho đúng chỗ.</summary>
public sealed class ProjectCreateDialog : Window
{
    public string ProjectName { get; private set; } = "";
    public string Customer { get; private set; } = "";
    public string Address { get; private set; } = "";
    public string Manager { get; private set; } = "";
    public DateOnly? Start { get; private set; }
    public DateOnly? End { get; private set; }
    /// <summary>V2-7: true = tạo dự án từ mẫu "Nội thất 5 bước". Chỉ có khi tạo mới.</summary>
    public bool UseTemplate { get; private set; }

    public ProjectCreateDialog(Project? existing = null)
    {
        Title = existing is null ? "Tạo dự án" : "Sửa dự án";
        Width = 480; Height = 560; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        TextBox AddField(string label, string value = "")
        {
            stack.Children.Add(new TextBlock { Text = label, FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4) });
            var tb = new TextBox { Text = value, Margin = new Thickness(0, 0, 0, 12) };
            stack.Children.Add(tb);
            return tb;
        }
        var nameBox = AddField("Tên dự án (bắt buộc)", existing?.Name ?? "");
        var custBox = AddField("Khách hàng", existing?.Customer ?? "");
        var addrBox = AddField("Địa chỉ công trình", existing?.Address ?? "");
        var mgrBox = AddField("Người phụ trách", existing?.Manager ?? "");
        ComboBox? templateBox = null;
        if (existing is null)
        {
            stack.Children.Add(new TextBlock { Text = "Chọn mẫu dự án", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4) });
            templateBox = new ComboBox { Margin = new Thickness(0, 0, 0, 12) };
            templateBox.Items.Add(new ComboBoxItem { Content = "Trống — tự tạo việc sau" });
            templateBox.Items.Add(new ComboBoxItem { Content = "Nội thất 5 bước (Đo đạc → Sản xuất → Vận chuyển → Lắp đặt → Nghiệm thu)" });
            templateBox.SelectedIndex = 0;
            stack.Children.Add(templateBox);
        }
        var save = new Button { Content = existing is null ? "Lưu dự án" : "Lưu thay đổi", Style = (Style)Application.Current.Resources["PrimaryButton"] };
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(nameBox.Text)) { MessageBox.Show("Tên dự án không được để trống."); return; }
            ProjectName = nameBox.Text; Customer = custBox.Text; Address = addrBox.Text; Manager = mgrBox.Text;
            UseTemplate = templateBox?.SelectedIndex == 1;
            DialogResult = true;
        };
        stack.Children.Add(save);
        Content = stack;
    }
}
