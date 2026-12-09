// S15 — Gantt (V2): lưới tuần (Canvas, 60px/tuần) + bảng việc, 2 thanh kế hoạch
// (viền tím, nền nhạt) / thực tế (nền cyan) + cờ Trễ đỏ (thực tế < kế hoạch − 10pp).
// Baseline chụp StartDate/DueDate từng việc; trước khi chốt chỉ hiện thanh thực tế +
// dòng "Chưa chốt baseline — bấm Chốt kế hoạch để so sánh.".
// Thợ chỉ xem (không sửa ngày/baseline, chỉ thấy việc của mình).

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class GanttView : UserControl, IRefreshable
{
    private GanttService Gantt => AppState.Gantt;
    private bool IsManager => AppState.Tasks.CurrentUser.Role == Role.QuanLy;
    private bool _reloadingPicker;
    private const double PxPerWeek = 60;

    public GanttView() => InitializeComponent();

    public void Refresh()
    {
        SetBaselineButton.Visibility = IsManager ? Visibility.Visible : Visibility.Collapsed;
        UpdateBaselineButton.Visibility = IsManager ? Visibility.Visible : Visibility.Collapsed;
        var svc = AppState.Tasks;
        var projects = svc.ListProjects();
        var sel = (ProjectPicker.SelectedItem as ComboBoxItem)?.Tag as long?;
        _reloadingPicker = true;
        ProjectPicker.Items.Clear();
        foreach (var p in projects) ProjectPicker.Items.Add(new ComboBoxItem { Content = $"{p.Code} — {p.Name}", Tag = p.Id });
        ProjectPicker.SelectedItem = ProjectPicker.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long)i.Tag! == sel)
            ?? (ProjectPicker.Items.Count > 0 ? ProjectPicker.Items[0] : null);
        _reloadingPicker = false;
        Render();
    }

    private void Render()
    {
        Body.Children.Clear();
        if (ProjectPicker.SelectedItem is not ComboBoxItem sel || sel.Tag is not long projectId)
        {
            BaselineNote.Text = "Chọn dự án để xem Gantt.";
            return;
        }
        var rows = Gantt.GetGantt(projectId);
        if (!IsManager)
        {
            var me = AppState.Tasks.CurrentUser.Id;
            rows = rows.Where(r => r.Task.AssigneeId == me || r.Task.AssignerId == me || r.Task.SupporterId == me).ToList();
        }
        var hasBaseline = Gantt.HasBaseline(projectId);
        BaselineNote.Text = hasBaseline
            ? "Đã chốt baseline — thanh viền tím là kế hoạch, thanh cyan là thực tế."
            : "Chưa chốt kế hoạch — bấm 'Chốt kế hoạch' để chụp baseline.";
        if (rows.Count == 0)
        {
            Body.Children.Add(new TextBlock { Text = "Dự án chưa có việc nào.", FontSize = 16, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
            return;
        }
        // Khoảng ngày vẽ: từ thứ 2 của tuần bắt đầu sớm nhất đến hết tuần kết thúc muộn nhất.
        var starts = rows.Select(r => r.BaselineStart ?? r.Task.StartDate).Where(d => d is not null).Select(d => d!.Value)
            .Concat(rows.Select(r => r.Task.DueDate.AddDays(-7))).ToList();
        var ends = rows.Select(r => r.BaselineEnd ?? r.Task.DueDate).ToList();
        var rangeStart = starts.Count > 0 ? starts.Min() : DateOnly.FromDateTime(DateTime.Today);
        rangeStart = rangeStart.AddDays(-(((int)rangeStart.DayOfWeek + 6) % 7)); // Về thứ 2 đầu tuần.
        var rangeEnd = ends.Count > 0 ? ends.Max() : rangeStart.AddDays(7);
        var totalDays = Math.Max(7, rangeEnd.DayNumber - rangeStart.DayNumber + 1);
        var weeks = (int)Math.Ceiling(totalDays / 7.0);
        var width = weeks * PxPerWeek;
        double X(DateOnly d) => (d.DayNumber - rangeStart.DayNumber) * PxPerWeek / 7.0;

        // Đầu lưới: nhãn tuần (dd/MM của thứ 2 đầu tuần).
        var header = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width) });
        var headerCanvas = new Canvas { Width = width, Height = 20 };
        for (var w = 0; w < weeks; w++)
        {
            var label = new TextBlock
            {
                Text = rangeStart.AddDays(w * 7).ToString("dd/MM"),
                FontSize = 13,
                Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"]
            };
            Canvas.SetLeft(label, w * PxPerWeek + 2);
            headerCanvas.Children.Add(label);
        }
        Grid.SetColumn(headerCanvas, 1);
        header.Children.Add(headerCanvas);
        Body.Children.Add(header);

        foreach (var row in rows)
        {
            var t = row.Task;
            var rowGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width) });

            var info = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
            info.Children.Add(new TextBlock { Text = t.Title, FontSize = 14, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
            info.Children.Add(new TextBlock
            {
                Text = $"{t.Code} · {StageNames.NameOf(t.Stage)} · {AppState.Tasks.UserName(t.AssigneeId)}",
                FontSize = 13,
                Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                TextWrapping = TextWrapping.Wrap
            });
            var flagLine = row.Flag == GanttFlag.NotSet
                ? "Chưa chốt baseline"
                : $"Thực tế {row.ActualPercent}% · Kế hoạch {row.PlannedPercent}% · {GanttFlagNames.NameOf(row.Flag)}";
            info.Children.Add(new TextBlock
            {
                Text = flagLine,
                FontSize = 13,
                FontWeight = row.Flag == GanttFlag.Late ? FontWeights.Bold : FontWeights.Normal,
                Foreground = row.Flag switch
                {
                    // J3b: cờ "Trễ" dùng RedText theo theme (§A1), không dùng Red #EF4444 làm chữ.
                    GanttFlag.Late => (SolidColorBrush)Application.Current.Resources["RedText"],
                    // V2-15 T13: cờ "Vượt" dùng CyanText (§A1 — không dùng màu tô Cyan làm chữ).
                    GanttFlag.Ahead => (SolidColorBrush)Application.Current.Resources["CyanText"],
                    _ => (SolidColorBrush)Application.Current.Resources["TextSub"]
                }
            });
            Grid.SetColumn(info, 0);
            rowGrid.Children.Add(info);

            var canvas = new Canvas { Width = width, Height = 52 };
            // Lưới tuần (đường dọc mờ).
            for (var w = 0; w <= weeks; w++)
            {
                var line = new Line
                {
                    X1 = w * PxPerWeek,
                    Y1 = 0,
                    X2 = w * PxPerWeek,
                    Y2 = 52,
                    Stroke = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                    StrokeThickness = 1
                };
                canvas.Children.Add(line);
            }
            var purple = (SolidColorBrush)new BrushConverter().ConvertFromString("#7C3AED")!;
            var cyan = (SolidColorBrush)Application.Current.Resources["Cyan"];
            if (row.BaselineStart is not null || row.BaselineEnd is not null)
            {
                // Có baseline: thanh kế hoạch = khoảng baseline; thanh thực tế = % thực tế của khoảng đó.
                var bs = row.BaselineStart ?? row.BaselineEnd!.Value.AddDays(-7);
                var be = row.BaselineEnd!.Value;
                var px = X(bs);
                var pw = Math.Max(8, X(be) - X(bs));
                var planned = new Border
                {
                    Width = pw,
                    Height = 14,
                    BorderBrush = purple,
                    BorderThickness = new Thickness(2),
                    Background = new SolidColorBrush(Color.FromArgb(0x33, 0x7C, 0x3A, 0xED)),
                    CornerRadius = new CornerRadius(4)
                };
                Canvas.SetLeft(planned, px); Canvas.SetTop(planned, 6);
                canvas.Children.Add(planned);
                var actual = new Border
                {
                    Width = Math.Max(0, pw * row.ActualPercent / 100.0),
                    Height = 14,
                    Background = cyan,
                    CornerRadius = new CornerRadius(4)
                };
                Canvas.SetLeft(actual, px); Canvas.SetTop(actual, 30);
                canvas.Children.Add(actual);
            }
            else
            {
                // Chưa chốt: chỉ thanh thực tế theo StartDate → DueDate (không có ngày bắt đầu thì lấy DueDate − 7 ngày).
                var s = t.StartDate ?? t.DueDate.AddDays(-7);
                var px = X(s);
                var pw = Math.Max(8, X(t.DueDate) - X(s));
                var actual = new Border
                {
                    Width = Math.Max(0, pw * row.ActualPercent / 100.0),
                    Height = 14,
                    Background = cyan,
                    CornerRadius = new CornerRadius(4)
                };
                Canvas.SetLeft(actual, px); Canvas.SetTop(actual, 30);
                canvas.Children.Add(actual);
            }
            Grid.SetColumn(canvas, 1);
            rowGrid.Children.Add(canvas);
            Body.Children.Add(rowGrid);
        }
    }

    private void ProjectPicker_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_reloadingPicker) return;
        if (IsLoaded) Render();
    }

    private void SetBaseline_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectPicker.SelectedItem is not ComboBoxItem sel || sel.Tag is not long projectId) return;
        ViewHelper.Run(() =>
        {
            Gantt.SetBaseline(projectId);
            AppState.MarkSaved();
            MessageBox.Show("Đã chốt kế hoạch (baseline) cho dự án này.", "Gantt", MessageBoxButton.OK, MessageBoxImage.Information);
            Refresh();
        });
    }

    private void UpdateBaseline_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectPicker.SelectedItem is not ComboBoxItem sel || sel.Tag is not long projectId) return;
        // N10 (V2-13): hộp xác nhận riêng thay MessageBox (MessageBox không đổi được nhãn nút).
        var dlg = new BaselineConfirmDialog();
        dlg.Owner = Window.GetWindow(this);
        if (dlg.ShowDialog() != true) return;
        ViewHelper.Run(() =>
        {
            Gantt.SetBaseline(projectId);
            AppState.MarkSaved();
            Refresh();
        });
    }
}
