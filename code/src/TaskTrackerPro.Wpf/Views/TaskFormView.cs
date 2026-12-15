using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R6 — S5 Tạo / sửa việc (V2-15 §S5 + V2.1 §C-S3/S5): form 1 cột, MaxWidth
/// 760px căn giữa; nhãn 14px TextSub; nút [Lưu việc] + [Hủy] cùng nhau ở cuối
/// form; lỗi lưu hiện dưới nút (RedText) + giữ toàn bộ dữ liệu đã nhập.
/// Ô "Chi phí nhân công" sau ô "Người thực hiện" (cùng quy tắc S3: Quản lý /
/// Giám sát sửa được, Thợ chỉ xem). Màu chữ/nền chỉ dùng token theme đã kiểm
/// tương phản (check_contrast.py).
/// </summary>
public sealed class TaskFormView : UserControl
{
    private static readonly CultureInfo ViVn = CultureInfo.GetCultureInfo("vi-VN");

    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly long? _taskId;
    private readonly Action<long> _onSaved;
    private readonly Action _onCancel;

    private readonly TextBox _titleBox = new() { FontSize = 14, Height = 48, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly ComboBox _projectBox = new() { FontSize = 14, Height = 48, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly ComboBox _assigneeBox = new() { FontSize = 14, Height = 48, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly TextBox _laborBox = new() { FontSize = 14, Height = 48, VerticalContentAlignment = VerticalAlignment.Center, Text = "0" };
    private readonly TextBox _locationBox = new() { FontSize = 14, Height = 48, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly ComboBox _stageBox = new() { FontSize = 14, Height = 48, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly ComboBox _priorityBox = new() { FontSize = 14, Height = 48, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly DatePicker _duePicker = new() { FontSize = 14, Height = 48, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly DatePicker _startPicker = new() { FontSize = 14, Height = 48, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly TextBox _descBox = new() { FontSize = 14, AcceptsReturn = true, Height = 96, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly TextBlock _errorText = new() { FontSize = 14, Foreground = TaskCard.Brush("RedText", "#DC2626"), TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 12, 0, 0) };
    private readonly Button _saveButton = new() { Content = "Lưu việc", Style = TaskCard.TryStyle("PrimaryButton") };

    public TaskFormView(AppDb db, long? taskId, Action<long> onSaved, Action onCancel)
    {
        _db = db;
        _svc = new TaskService(db);
        _taskId = taskId;
        _onSaved = onSaved;
        _onCancel = onCancel;
        Background = TaskCard.Brush("AppBg", "#F8FAFC");

        var user = AppState.Tasks!.CurrentUser;
        var existing = taskId is null ? null : _svc.GetTask(taskId.Value);

        var form = new StackPanel();
        form.Children.Add(new TextBlock
        {
            Text = existing is null ? "Tạo việc mới" : $"Sửa việc — {existing.Code}",
            FontSize = 22,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 16),
        });

        _projectBox.DisplayMemberPath = "Name";
        _projectBox.ItemsSource = _svc.ListProjects();
        _assigneeBox.DisplayMemberPath = "Name";
        _assigneeBox.ItemsSource = _svc.ListUsers();
        _stageBox.ItemsSource = StageNames.All.Select(a => a.Name).ToArray();
        _priorityBox.ItemsSource = new[] { "Thấp", "Thường", "Cao" };

        AddField(form, "Tiêu đề:", _titleBox);
        AddField(form, "Dự án:", _projectBox);
        AddField(form, "Người thực hiện:", _assigneeBox);
        AddField(form, "Chi phí nhân công (VNĐ):", _laborBox);
        if (!TaskService.CanEditLaborCost(user))
        {
            _laborBox.IsEnabled = false;
            form.Children.Add(new TextBlock
            {
                Text = "Thợ chỉ xem chi phí nhân công — chỉ Quản lý / Giám sát sửa được.",
                FontSize = 13,
                Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                Margin = new Thickness(0, -12, 0, 16),
            });
        }

        AddField(form, "Vị trí (phòng / khu vực):", _locationBox);
        AddField(form, "Giai đoạn:", _stageBox);
        AddField(form, "Ưu tiên:", _priorityBox);
        AddField(form, "Hạn xong:", _duePicker);
        AddField(form, "Ngày bắt đầu:", _startPicker);
        AddField(form, "Mô tả:", _descBox);

        // J13: nút Lưu/Hủy cùng nhau ở cuối form (sau ô ghi chú).
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        _saveButton.Margin = new Thickness(0, 0, 12, 0);
        _saveButton.Click += (_, _) => Save();
        var cancel = new Button { Content = "Hủy", Style = TaskCard.TryStyle("SecondaryButton") };
        cancel.Click += (_, _) => _onCancel();
        buttons.Children.Add(_saveButton);
        buttons.Children.Add(cancel);
        form.Children.Add(buttons);
        form.Children.Add(_errorText);

        if (existing is not null) FillFrom(existing);
        else
        {
            _stageBox.SelectedItem = StageNames.NameOf(Stage.KhaoSat);
            _priorityBox.SelectedItem = "Thường";
            _duePicker.SelectedDate = DateTime.Today.AddDays(7);
        }

        if (existing is null && _projectBox.Items.Count > 0) _projectBox.SelectedIndex = 0;
        if (existing is null) _assigneeBox.SelectedItem = _assigneeBox.Items.Cast<User>().FirstOrDefault(u => u.Id == user.Id);

        if (existing is null && _projectBox.Items.Count == 0)
            ShowError("Chưa có dự án nào — tạo dự án trước rồi mới tạo việc được.");
        if (taskId is not null && existing is null)
        {
            ShowError("Không mở được việc này — việc không tồn tại.");
            _saveButton.IsEnabled = false;
        }

        var root = new Grid { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(24) };
        root.Children.Add(form);
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = root };
    }

    private void AddField(StackPanel form, string label, Control input)
    {
        form.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 14,
            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            Margin = new Thickness(0, 0, 0, 4),
        });
        input.Margin = new Thickness(0, 0, 0, 16);
        form.Children.Add(input);
    }

    private void FillFrom(WorkTask task)
    {
        _titleBox.Text = task.Title;
        _projectBox.SelectedItem = _projectBox.Items.Cast<Project>().FirstOrDefault(p => p.Id == task.ProjectId);
        _assigneeBox.SelectedItem = _assigneeBox.Items.Cast<User>().FirstOrDefault(u => u.Id == task.AssigneeId);
        _laborBox.Text = task.LaborCost.ToString("N0", ViVn);
        _locationBox.Text = task.Location;
        _stageBox.SelectedItem = StageNames.NameOf(task.Stage);
        _priorityBox.SelectedItem = PriorityNames.NameOf(task.Priority);
        _duePicker.SelectedDate = task.DueDate.ToDateTime(TimeOnly.MinValue);
        _startPicker.SelectedDate = task.StartDate?.ToDateTime(TimeOnly.MinValue);
        _descBox.Text = task.Description;
    }

    private void ShowError(string message)
    {
        _errorText.Text = message;
        _errorText.Visibility = Visibility.Visible;
    }

    private void Save()
    {
        _errorText.Visibility = Visibility.Collapsed;
        var user = AppState.Tasks!.CurrentUser;
        double laborCost = 0;
        if (TaskService.CanEditLaborCost(user))
        {
            var raw = new string(_laborBox.Text.Where(char.IsDigit).ToArray());
            if (raw.Length > 0 && !double.TryParse(raw, NumberStyles.Integer, ViVn, out laborCost))
            {
                ShowError("Chi phí nhân công phải là số (VNĐ).");
                return;
            }
        }
        else if (_taskId is not null)
        {
            // Thợ chỉ xem: giữ nguyên giá trị cũ, không lấy từ ô đã khóa.
            laborCost = _svc.GetTask(_taskId.Value)?.LaborCost ?? 0;
        }

        var input = new TaskInput
        {
            Title = _titleBox.Text,
            Description = _descBox.Text,
            ProjectId = (_projectBox.SelectedItem as Project)?.Id ?? 0,
            Location = _locationBox.Text,
            Stage = _stageBox.SelectedItem is string stageName
                ? StageNames.All.First(a => a.Name == stageName).Stage
                : Stage.KhaoSat,
            AssigneeId = (_assigneeBox.SelectedItem as User)?.Id ?? 0,
            Priority = PriorityNames.FromName(_priorityBox.SelectedItem as string ?? "Thường"),
            StartDate = _startPicker.SelectedDate is null ? null : DateOnly.FromDateTime(_startPicker.SelectedDate.Value),
            DueDate = _duePicker.SelectedDate is null ? default : DateOnly.FromDateTime(_duePicker.SelectedDate.Value),
            LaborCost = laborCost,
        };
        try
        {
            // Lỗi lưu hiện dưới nút + GIỮ toàn bộ dữ liệu đã nhập (không xóa form).
            var id = _taskId is null
                ? _svc.CreateTask(user, input).Id
                : _taskId.Value;
            if (_taskId is not null) _svc.UpdateTask(user, _taskId.Value, input);
            _onSaved(id);
        }
        catch (RuleException ex)
        {
            ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            ShowError("Lỗi: " + ex.Message);
        }
    }
}
