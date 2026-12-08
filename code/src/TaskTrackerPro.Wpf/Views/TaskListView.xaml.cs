// S1 — Danh sách việc: tìm theo mã/tiêu đề + lọc + phân trang.

using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class TaskListView : UserControl, IRefreshable
{
    private int _page = 1;
    private int _total = 0;
    private bool _reloadingFilters;
    private bool _applyingPreset;
    // V1.2: preset drill-down từ Dashboard — các trường không có control lọc trên S1
    // (CompletedFrom/To, VisibleToUserId) lưu ở đây để Refresh() dùng khi build TaskFilter.
    // Bất kỳ Filter_Changed nào của người dùng cũng xóa _preset.
    private TaskFilter? _preset;

    public TaskListView()
    {
        InitializeComponent();
        SearchBox.Text = "";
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
        var svc = AppState.Tasks;
        // O3: nạp lại danh sách dự án/người vào bộ lọc mỗi lần Refresh — thêm dự án/người mới
        // xong không cần khởi động lại app thì bộ lọc mới thấy. Giữ lại lựa chọn đang chọn.
        var selProject = (ProjectFilter.SelectedItem as ComboBoxItem)?.Tag as long?;
        var selUser = (UserFilter.SelectedItem as ComboBoxItem)?.Tag as long?;
        _reloadingFilters = true;
        ProjectFilter.Items.Clear();
        UserFilter.Items.Clear();
        ProjectFilter.Items.Add(new ComboBoxItem { Content = "Mọi dự án", Tag = null });
        UserFilter.Items.Add(new ComboBoxItem { Content = "Mọi người", Tag = null });
        foreach (var p in svc.ListProjects()) ProjectFilter.Items.Add(new ComboBoxItem { Content = p.Name, Tag = p.Id });
        foreach (var u in svc.ListUsers()) UserFilter.Items.Add(new ComboBoxItem { Content = u.Name, Tag = u.Id });
        ProjectFilter.SelectedItem = ProjectFilter.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == selProject) ?? ProjectFilter.Items[0];
        UserFilter.SelectedItem = UserFilter.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == selUser) ?? UserFilter.Items[0];
        _reloadingFilters = false;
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
            Page = _page,
            PageSize = 50
        };
        var (items, total) = svc.ListTasks(f);
        _total = total;
        ListPanel.Children.Clear();
        foreach (var t in items)
            ListPanel.Children.Add(ViewHelper.TaskRow(t, svc, onOpen: x => AppState.Main.Show("Detail", x.Id)));
        EmptyPanel.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        PageText.Text = $"Trang {_page} — tổng {_total} việc";
    }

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
