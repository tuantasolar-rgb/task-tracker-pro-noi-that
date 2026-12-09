// S5 — Tạo / sửa việc. Form 1 cột. Mã việc tự sinh TT-000001, không sửa tay.
// Người giao tự lấy từ tài khoản đăng nhập. Tạo nhanh (từ S0) chỉ hiện 4 trường bắt buộc.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class TaskEditView : UserControl, IRefreshable
{
    private long? _taskId;
    private bool _quick;
    private ComboBox _projectBox = new();
    private TextBox _locationBox = new();
    private TextBox _titleBox = new();
    private ComboBox _assigneeBox = new();
    private ComboBox _supporterBox = new();
    private DatePicker _dueBox = new();
    private DatePicker _startBox = new();
    private ComboBox _priorityBox = new();
    private ComboBox _stageBox = new();
    private TextBox _descBox = new();
    private TextBox _stepsBox = new();
    private ComboBox _templateBox = new();
    private TextBlock _saveError = new();

    public TaskEditView() => InitializeComponent();

    public void Refresh() { }

    public void Refresh(long? taskId, long? projectId, bool quickCreate)
    {
        _taskId = taskId;
        _quick = quickCreate;
        var svc = AppState.Tasks;
        var task = taskId is null ? null : svc.GetTask(taskId.Value);
        FormTitle.Text = task is null ? "Tạo việc" : $"Sửa việc {task.Code}";
        Form.Children.Clear();

        _projectBox = FieldCombo("Dự án (bắt buộc)");
        foreach (var p in svc.ListProjects()) _projectBox.Items.Add(new ComboBoxItem { Content = $"{p.Code} — {p.Name}", Tag = p.Id });
        _projectBox.SelectedItem = _projectBox.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long)i.Tag! == (task?.ProjectId ?? projectId));
        if (_projectBox.SelectedItem is null && _projectBox.Items.Count > 0) _projectBox.SelectedIndex = 0;

        _locationBox = FieldText("Vị trí — phòng / khu vực (bắt buộc)", task?.Location ?? "");
        _titleBox = FieldText("Tiêu đề — động từ + đối tượng, VD “Lắp tủ bếp dưới” (bắt buộc)", task?.Title ?? "");
        _assigneeBox = FieldCombo("Người làm chính (bắt buộc — chọn tài khoản, không gõ text)");
        _supporterBox = FieldCombo("Người hỗ trợ (tùy chọn)");
        _supporterBox.Items.Add(new ComboBoxItem { Content = "— Không có —", Tag = null });
        foreach (var u in svc.ListUsers())
        {
            _assigneeBox.Items.Add(new ComboBoxItem { Content = $"{u.Name} ({RoleNames.NameOf(u.Role)})", Tag = u.Id });
            _supporterBox.Items.Add(new ComboBoxItem { Content = $"{u.Name} ({RoleNames.NameOf(u.Role)})", Tag = u.Id });
        }
        _assigneeBox.SelectedItem = _assigneeBox.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == task?.AssigneeId)
            ?? _assigneeBox.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == svc.CurrentUser.Id);
        _supporterBox.SelectedItem = _supporterBox.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == task?.SupporterId) ?? _supporterBox.Items[0];

        _dueBox = FieldDate("Hạn xong (bắt buộc)");
        _dueBox.SelectedDate = task?.DueDate.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today.AddDays(3);
        if (!_quick)
        {
            _startBox = FieldDate("Hạn bắt đầu (tùy chọn)");
            _startBox.SelectedDate = task?.StartDate?.ToDateTime(TimeOnly.MinValue);
            _priorityBox = FieldCombo("Ưu tiên");
            foreach (var p in Enum.GetValues<Priority>()) _priorityBox.Items.Add(new ComboBoxItem { Content = PriorityNames.NameOf(p), Tag = p });
            _priorityBox.SelectedItem = _priorityBox.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (Priority)i.Tag! == (task?.Priority ?? Priority.Thuong));
            _stageBox = FieldCombo("Giai đoạn thi công");
            foreach (var (s, n) in StageNames.All) _stageBox.Items.Add(new ComboBoxItem { Content = n, Tag = s });
            _stageBox.SelectedItem = _stageBox.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (Stage)i.Tag! == (task?.Stage ?? Stage.KhaoSat));
            _descBox = FieldText("Mô tả ngắn (tùy chọn)", task?.Description ?? "");
            _stepsBox = FieldText("Checklist mẫu — mỗi bước 1 dòng (tùy chọn)", "");
            _stepsBox.Height = 96;
            _stepsBox.AcceptsReturn = true;
            // V2-7: "Dùng mẫu việc" — chọn 1 trong 5 mẫu theo từng bước thì điền checklist
            // mặc định vào ô bước + đặt giai đoạn theo bước đó. Chỉ khi tạo việc mới (không sửa).
            if (task is null)
            {
                _templateBox = FieldCombo("Dùng mẫu việc (tùy chọn — chọn mẫu thì điền checklist + giai đoạn)");
                _templateBox.Items.Add(new ComboBoxItem { Content = "— Không dùng mẫu —", Tag = null });
                foreach (var (step, checklist) in TemplateSteps.All)
                    _templateBox.Items.Add(new ComboBoxItem { Content = $"{TemplateStepNames.NameOf(step)} ({checklist.Length} bước)", Tag = step });
                _templateBox.SelectedIndex = 0;
                _templateBox.SelectionChanged += (_, _) =>
                {
                    if (_templateBox.SelectedItem is ComboBoxItem sel && sel.Tag is TemplateStep step)
                    {
                        _stepsBox.Text = string.Join("\n", TemplateSteps.All.First(a => a.Step == step).Checklist);
                        _stageBox.SelectedItem = _stageBox.Items.Cast<ComboBoxItem>()
                            .FirstOrDefault(i => (Stage)i.Tag! == TemplateSteps.ToStage(step));
                    }
                };
            }
        }
        var note = new TextBlock
        {
            Text = $"Người giao: {svc.CurrentUser.Name} (tự lấy từ tài khoản đăng nhập). Mã việc tự sinh TT-000001, không sửa tay.",
            FontSize = 14,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            Margin = new Thickness(0, 8, 0, 0),
            TextWrapping = TextWrapping.Wrap
        };
        Form.Children.Add(note);
        // J13: nút Lưu/Hủy nằm CÙNG NHAU ở cuối form (cũ: Lưu ở đầu form, Hủy ở cuối).
        // Thứ tự nút chính trước, nút phụ sau (cùng quy tắc J11).
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        var save = new Button { Content = "Lưu việc", Style = (Style)Application.Current.Resources["PrimaryButton"], Margin = new Thickness(0, 0, 12, 0) };
        save.Click += Save_Click;
        var cancel = new Button { Content = "Hủy", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        cancel.Click += (_, _) => AppState.Main.Show("Today");
        buttons.Children.Add(save);
        buttons.Children.Add(cancel);
        Form.Children.Add(buttons);
        // §A7 (S5): lỗi lưu hiện đúng lỗi DƯỚI nút Lưu (RedText), giữ nguyên dữ liệu
        // đã nhập — không xóa form, không hiện hộp thoại rồi mất dữ liệu.
        _saveError = new TextBlock
        {
            FontSize = 14,
            Foreground = (SolidColorBrush)Application.Current.Resources["RedText"],
            Margin = new Thickness(0, 12, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed
        };
        Form.Children.Add(_saveError);
    }

    private ComboBox FieldCombo(string label)
    {
        Form.Children.Add(new TextBlock { Text = label, FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4) });
        var cb = new ComboBox { Margin = new Thickness(0, 0, 0, 12) };
        Form.Children.Add(cb);
        return cb;
    }

    private TextBox FieldText(string label, string value)
    {
        Form.Children.Add(new TextBlock { Text = label, FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4) });
        var tb = new TextBox { Text = value, Margin = new Thickness(0, 0, 0, 12) };
        Form.Children.Add(tb);
        return tb;
    }

    private DatePicker FieldDate(string label)
    {
        Form.Children.Add(new TextBlock { Text = label, FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4) });
        var dp = new DatePicker { Margin = new Thickness(0, 0, 0, 12) };
        Form.Children.Add(dp);
        return dp;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var svc = AppState.Tasks;
        // §A7 (S5): lỗi lưu → "Không lưu được." + giữ nguyên dữ liệu đã nhập.
        // Lỗi hiện dưới nút Lưu (RedText), KHÔNG dùng hộp thoại — form không bị xóa.
        _saveError.Visibility = Visibility.Collapsed;
        try
        {
            if (_projectBox.SelectedItem is not ComboBoxItem pj || pj.Tag is not long projectId)
                throw new RuleException("Chọn dự án trước khi lưu.");
            if (_assigneeBox.SelectedItem is not ComboBoxItem ae || ae.Tag is not long assigneeId)
                throw new RuleException("Chọn người làm chính trước khi lưu.");
            if (_dueBox.SelectedDate is null) throw new RuleException("Hạn xong là bắt buộc.");
            var due = DateOnly.FromDateTime(_dueBox.SelectedDate.Value);
            var start = !_quick && _startBox.SelectedDate is not null ? DateOnly.FromDateTime(_startBox.SelectedDate.Value) : (DateOnly?)null;
            var priority = !_quick && _priorityBox.SelectedItem is ComboBoxItem pr ? (Priority)pr.Tag! : Priority.Thuong;
            var stage = !_quick && _stageBox.SelectedItem is ComboBoxItem st ? (Stage)st.Tag! : Stage.KhaoSat;
            var supporter = !_quick && _supporterBox.SelectedItem is ComboBoxItem sp ? sp.Tag as long? : null;
            var steps = !_quick ? _stepsBox.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) : Array.Empty<string>();
            if (_taskId is null)
            {
                var t = svc.AddTask(_titleBox.Text, projectId, _locationBox.Text, assigneeId, due, start,
                    priority, stage, _quick ? "" : _descBox.Text, supporter, steps);
                AppState.MarkSaved();
                AppState.Main.Show("Detail", t.Id);
            }
            else
            {
                svc.UpdateTask(_taskId.Value, _titleBox.Text, _locationBox.Text, assigneeId, due, start,
                    priority, stage, _quick ? "" : _descBox.Text, supporter);
                AppState.MarkSaved();
                AppState.Main.Show("Detail", _taskId.Value);
            }
        }
        catch (RuleException ex)
        {
            _saveError.Text = "Không lưu được. " + ex.Message;
            _saveError.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            _saveError.Text = "Không lưu được. " + ex.Message;
            _saveError.Visibility = Visibility.Visible;
        }
    }
}
