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

    public KanbanView() => InitializeComponent();

    public void Refresh()
    {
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
        if (ProjectPicker.SelectedItem is not ComboBoxItem selItem || selItem.Tag is not long projectId) return;
        var (tasks, _) = svc.ListTasks(new TaskFilter { ProjectId = projectId, PageSize = 1000 });
        ColumnsPanel.Children.Clear();
        foreach (var (stage, name) in StageNames.All)
        {
            var col = new Border
            {
                Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
                BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Width = 300,
                Margin = new Thickness(0, 0, 16, 0),
                Padding = new Thickness(16),
                AllowDrop = true,
                Tag = stage
            };
            col.Drop += Column_Drop;
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = name, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
            stack.Children.Add(new TextBlock
            {
                Text = tasks.Count(t => t.Stage == stage) + " việc",
                FontSize = 13,
                Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                Margin = new Thickness(0, 0, 0, 12)
            });
            foreach (var t in tasks.Where(t => t.Stage == stage))
            {
                var card = ViewHelper.TaskRow(t, svc, onOpen: x => AppState.Main.Show("Detail", x.Id));
                card.Tag = t;
                card.MouseMove += Card_MouseMove;
                stack.Children.Add(card);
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

    private void Column_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.Text)) return;
        if (sender is not Border col || col.Tag is not Stage stage) return;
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
}
