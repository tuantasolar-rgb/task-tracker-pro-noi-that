using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R6 — S3 Chi tiết việc (viết lại sạch từ V2-15 §S3 + V2.1 §C-S3/S5):
/// bố cục 2 cột desktop, MaxWidth 1.100px căn giữa; trái = đầu việc + checklist
/// có trọng số + ảnh Trước/Trong/Sau; phải = vật tư + nghiệm thu + lịch sử.
/// % checklist dùng công thức chung duy nhất của TaskService (không tính lại ở UI).
/// Nghiệm thu bắt buộc ảnh: gọi SubmitApprovalBlockReason (luật ảnh DUY NHẤT ở
/// tầng service) — còn lý do thì hiện lý do + không cho gửi.
/// F6-S3: việc không tồn tại → xóa Body, hiện lỗi + "Thử lại" về S1 (không return
/// lặng lẽ). Nút "Kiểm tra kho" là CompactButton, mở S8 tạm (R10 chưa có).
/// Màu chữ/nền chỉ dùng token theme đã kiểm tương phản (check_contrast.py).
/// </summary>
public sealed class TaskDetailView : UserControl
{
    private static readonly CultureInfo ViVn = CultureInfo.GetCultureInfo("vi-VN");

    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly long _taskId;
    private readonly Action _backToList;
    private readonly Action<long> _openTaskForm;
    private readonly Action _checkInventory;

    private readonly Grid _body = new();
    private readonly StackPanel _left = new();
    private readonly StackPanel _right = new();
    // Việc 139 (S3): Grid cha DUY NHẤT của _left/_right, tạo 1 lần ở ctor.
    // Build() chạy lại ở mọi Refresh() — tạo Grid mới mỗi lần rồi Add lại
    // _left/_right sẽ ném "already the logical child" ở lần Build() thứ 2.
    private readonly Grid _contentGrid = new() { Margin = new Thickness(0, 16, 0, 0) };
    private readonly StackPanel _errorPanel = new() { Visibility = Visibility.Collapsed, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _errorText = new() { FontSize = 14, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxWidth = 480 };
    private TextBox? _laborBox;

    /// <summary>R6 (F6-S3): true khi việc yêu cầu không tồn tại (hoặc tải lỗi) — màn đang hiện lỗi thay cho Body.</summary>
    public bool IsNotFound { get; private set; }

    public long TaskId => _taskId;

    public TaskDetailView(AppDb db, long taskId, Action backToList, Action<long> openTaskForm, Action checkInventory)
    {
        _db = db;
        _svc = new TaskService(db);
        _taskId = taskId;
        _backToList = backToList;
        _openTaskForm = openTaskForm;
        _checkInventory = checkInventory;
        Background = TaskCard.Brush("AppBg", "#F8FAFC");

        _errorText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        var retry = new Button { Content = "Thử lại", Style = TaskCard.TryStyle("SecondaryButton"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
        retry.Click += (_, _) => _backToList();
        _errorPanel.Children.Add(_errorText);
        _errorPanel.Children.Add(retry);

        _body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Việc 139 (S3): gắn _left/_right vào _contentGrid CHỈ 1 LẦN ở ctor —
        // Build() chạy lại bao nhiêu lần cũng không Add lại 2 panel này nữa.
        _contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(640, GridUnitType.Star) });
        _contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(440, GridUnitType.Star) });
        _left.Margin = new Thickness(0, 0, 8, 0);
        _right.Margin = new Thickness(8, 0, 0, 0);
        _contentGrid.Children.Add(_left);
        _contentGrid.Children.Add(_right);
        Grid.SetColumn(_right, 1);
        Grid.SetRow(_contentGrid, 1);

        var root = new Grid { MaxWidth = 1100, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(24) };
        root.Children.Add(_body);
        root.Children.Add(_errorPanel);
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = root };
        Refresh();
    }

    public void Refresh()
    {
        WorkTask? task;
        try
        {
            task = _svc.GetTask(_taskId);
        }
        catch (Exception ex)
        {
            ShowError("Không mở được việc này — " + ex.Message + ".");
            return;
        }

        if (task is null)
        {
            ShowError("Không mở được việc này — việc không tồn tại.");
            return;
        }

        IsNotFound = false;
        _errorPanel.Visibility = Visibility.Collapsed;
        _body.Visibility = Visibility.Visible;
        Build(task);
    }

    private void ShowError(string message)
    {
        IsNotFound = true;
        _body.Visibility = Visibility.Collapsed;
        _errorText.Text = message;
        _errorPanel.Visibility = Visibility.Visible;
    }

    private void Build(WorkTask task)
    {
        _left.Children.Clear();
        _right.Children.Clear();
        _laborBox = null;
        _body.Children.Clear();
        _body.Children.Add(BuildHeader(task));
        // Việc 139 (S3): _contentGrid đã chứa _left/_right từ ctor; Clear()
        // ở trên đã gỡ grid khỏi _body nên thêm lại được — _left/_right vẫn
        // nằm trong grid, chỉ Clear() con của chúng rồi dựng lại block.
        _body.Children.Add(_contentGrid);

        BuildProgressBlock(task);
        BuildChecklistBlock(task);
        BuildPhotosBlock(task);
        BuildMaterialsBlock(task);
        BuildApprovalBlock(task);
        BuildHistoryBlock(task);
    }

    private StackPanel BuildHeader(WorkTask task)
    {
        var header = new StackPanel();
        var titleRow = new DockPanel();
        var title = new TextBlock { Text = task.Title, FontSize = 22, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap };
        if (task.Status == WorkTaskStatus.Huy) title.TextDecorations = TextDecorations.Strikethrough;
        titleRow.Children.Add(title);
        var edit = new Button { Content = "Sửa", Style = TaskCard.TryStyle("SecondaryButton"), HorizontalAlignment = HorizontalAlignment.Right };
        edit.Click += (_, _) => _openTaskForm(task.Id);
        DockPanel.SetDock(edit, Dock.Right);
        titleRow.Children.Add(edit);
        header.Children.Add(titleRow);
        var projectName = task.ProjectName.Length > 0 ? task.ProjectName : _svc.GetProject(task.ProjectId)?.Name ?? "";
        var sub = new TextBlock
        {
            Text = $"{task.Code} · {projectName} — {task.Location}",
            FontSize = 14,
            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            Margin = new Thickness(0, 4, 0, 0),
        };
        header.Children.Add(sub);
        var metaRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        var meta = new TextBlock
        {
            Text = $"{(task.AssigneeName.Length > 0 ? task.AssigneeName : _svc.UserName(task.AssigneeId))} · Hạn {task.DueDate:dd/MM/yyyy} · {StageNames.NameOf(task.Stage)} · Ưu tiên {PriorityNames.NameOf(task.Priority)}",
            FontSize = 14,
            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            VerticalAlignment = VerticalAlignment.Center,
        };
        metaRow.Children.Add(meta);
        metaRow.Children.Add(TaskCard.StatusChip(task.Status));
        header.Children.Add(metaRow);
        if (task.Description.Length > 0)
        {
            header.Children.Add(new TextBlock
            {
                Text = task.Description,
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0),
            });
        }

        return header;
    }

    private static Border Block(string title, UIElement content)
    {
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });
        body.Children.Add(content);
        return new Border
        {
            Background = TaskCard.Brush("CardBg", "#FFFFFF"),
            BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            Margin = new Thickness(0, 0, 0, 16),
            Child = body,
        };
    }

    private void BuildProgressBlock(WorkTask task)
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = $"Tiến độ: {task.ChecklistPercent}% ({task.ChecklistDone}/{task.ChecklistTotal} trọng số)",
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 8),
        });
        stack.Children.Add(new ProgressBar
        {
            Height = 10,
            Value = task.ChecklistPercent,
            Maximum = 100,
            Foreground = TaskCard.Brush("Cyan", "#06B6D4"),
            Background = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(0),
        });

        // V2.1 §C-S3: chi phí nhân công (VNĐ, tổng tiền trực tiếp) dưới dòng % tiến độ.
        var laborRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        laborRow.Children.Add(new TextBlock
        {
            Text = "Chi phí nhân công:",
            FontSize = 14,
            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            VerticalAlignment = VerticalAlignment.Center,
        });
        var user = AppState.Tasks!.CurrentUser;
        if (TaskService.CanEditLaborCost(user))
        {
            _laborBox = new TextBox
            {
                Text = task.LaborCost.ToString("N0", ViVn),
                FontSize = 14,
                Width = 160,
                Margin = new Thickness(8, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            laborRow.Children.Add(_laborBox);
            laborRow.Children.Add(new TextBlock { Text = "đ", FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
            var save = new Button { Content = "Lưu", Style = TaskCard.TryStyle("SecondaryButton"), Margin = new Thickness(8, 0, 0, 0) };
            save.Click += (_, _) => TaskCard.Run(() =>
            {
                var raw = new string(_laborBox!.Text.Where(char.IsDigit).ToArray());
                if (!double.TryParse(raw, NumberStyles.Integer, ViVn, out var value))
                    throw new RuleException("Chi phí nhân công phải là số (VNĐ).");
                _svc.UpdateLaborCost(user, task.Id, value);
                Refresh();
            });
            laborRow.Children.Add(save);
        }
        else
        {
            // Thợ chỉ xem: hiện "Chi phí nhân công: {X} đ" (13px TextSub).
            laborRow.Children.Add(new TextBlock
            {
                Text = $"{task.LaborCost.ToString("N0", ViVn)} đ",
                FontSize = 13,
                Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0),
            });
        }

        stack.Children.Add(laborRow);
        _left.Children.Add(Block("Tiến độ", stack));
    }

    private void BuildChecklistBlock(WorkTask task)
    {
        var stack = new StackPanel();
        var items = _svc.ListChecklist(task.Id);
        if (items.Count == 0)
        {
            stack.Children.Add(new TextBlock
            {
                Text = "Chưa có bước nào — thêm bước đầu tiên.",
                FontSize = 14,
                Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            });
        }

        foreach (var item in items)
        {
            var row = new DockPanel { Height = 40 };
            var check = new CheckBox { IsChecked = item.IsDone, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            var captured = item;
            check.Click += (_, _) => TaskCard.Run(() =>
            {
                _svc.SetChecklistDone(AppState.Tasks!.CurrentUser, captured.Id, check.IsChecked == true);
                Refresh();
            });
            DockPanel.SetDock(check, Dock.Left);
            row.Children.Add(check);
            var title = new TextBlock
            {
                Text = item.Title,
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
            };
            if (item.IsDone) title.TextDecorations = TextDecorations.Strikethrough;
            row.Children.Add(title);
            // §D4: trọng số hiện dạng chip "×N" khi N > 1; bấm chip đổi 1–5 (quay vòng).
            if (item.Weight > 1)
            {
                var chip = new Button
                {
                    Content = "×" + item.Weight,
                    FontSize = 13,
                    Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                    Style = TaskCard.TryStyle("CompactButton"),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(8, 0, 0, 0),
                    Padding = new Thickness(8, 0, 8, 0),
                };
                chip.Click += (_, _) => TaskCard.Run(() =>
                {
                    var next = captured.Weight >= 5 ? 1 : captured.Weight + 1;
                    _svc.SetChecklistWeight(AppState.Tasks!.CurrentUser, captured.Id, next);
                    Refresh();
                });
                DockPanel.SetDock(chip, Dock.Right);
                row.Children.Add(chip);
            }

            stack.Children.Add(row);
        }

        var add = new Button { Content = "Thêm bước", Style = TaskCard.TryStyle("SecondaryButton"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0) };
        add.Click += (_, _) =>
        {
            var name = PromptDialog.Show(Window.GetWindow(this), "Thêm bước checklist", "Tên bước:", "");
            if (string.IsNullOrWhiteSpace(name)) return;
            TaskCard.Run(() =>
            {
                _svc.AddChecklistItem(AppState.Tasks!.CurrentUser, task.Id, name);
                Refresh();
            });
        };
        stack.Children.Add(add);
        _left.Children.Add(Block($"Checklist — {task.ChecklistPercent}%", stack));
    }

    private void BuildPhotosBlock(WorkTask task)
    {
        var stack = new StackPanel();
        var photos = _svc.ListPhotos(task.Id);
        var folder = string.IsNullOrWhiteSpace(_svc.Settings.PhotoFolder) ? AppPaths.PhotoDir : _svc.Settings.PhotoFolder;
        foreach (var kind in new[] { PhotoKind.Truoc, PhotoKind.Trong, PhotoKind.Sau })
        {
            var group = photos.Where(p => p.Kind == kind).ToList();
            var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 8) };
            head.Children.Add(new TextBlock { Text = $"Ảnh {PhotoKindNames.NameOf(kind)} ({group.Count})", FontSize = 14, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
            var add = new Button { Content = "Chụp/Thêm ảnh", Style = TaskCard.TryStyle("SecondaryButton"), Margin = new Thickness(12, 0, 0, 0) };
            add.Click += (_, _) => TaskCard.PickAndStorePhoto(task, _svc, Refresh, kind);
            head.Children.Add(add);
            stack.Children.Add(head);
            if (group.Count == 0)
            {
                stack.Children.Add(new TextBlock
                {
                    Text = $"Chưa có ảnh {PhotoKindNames.NameOf(kind)}.",
                    FontSize = 14,
                    Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                });
            }
            else
            {
                var wrap = new WrapPanel();
                foreach (var photo in group)
                {
                    var full = Path.Combine(folder, photo.RelativePath);
                    try
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.UriSource = new Uri(full);
                        bmp.EndInit();
                        wrap.Children.Add(new Image
                        {
                            Source = bmp,
                            Width = 160,
                            Height = 90,
                            Stretch = System.Windows.Media.Stretch.UniformToFill,
                            Margin = new Thickness(0, 0, 8, 8),
                        });
                    }
                    catch
                    {
                        wrap.Children.Add(new TextBlock
                        {
                            Text = photo.RelativePath,
                            FontSize = 13,
                            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                            Margin = new Thickness(0, 0, 8, 8),
                        });
                    }
                }

                stack.Children.Add(wrap);
            }
        }

        _left.Children.Add(Block("Ảnh", stack));
    }

    private void BuildMaterialsBlock(WorkTask task)
    {
        var stack = new StackPanel();
        var head = new DockPanel();
        head.Children.Add(new TextBlock { Text = "Vật tư", FontSize = 16, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
        // I10: nút "Kiểm tra kho" CompactButton 32px — mở S8 tạm (R10 chưa có).
        var checkStock = new Button { Content = "Kiểm tra kho", Style = TaskCard.TryStyle("CompactButton"), HorizontalAlignment = HorizontalAlignment.Right };
        checkStock.Click += (_, _) => _checkInventory();
        DockPanel.SetDock(checkStock, Dock.Right);
        head.Children.Add(checkStock);
        stack.Children.Add(head);

        var materials = _svc.ListMaterials(task.Id);
        if (materials.Count == 0)
        {
            stack.Children.Add(new TextBlock
            {
                Text = "Chưa gắn vật tư cho việc này.",
                FontSize = 14,
                Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                Margin = new Thickness(0, 12, 0, 0),
            });
        }

        foreach (var m in materials)
        {
            stack.Children.Add(new TextBlock
            {
                Text = $"{m.Name} — {m.Quantity} {m.Unit} · {MaterialStatusNames.NameOf(m.Status)}",
                FontSize = 14,
                Margin = new Thickness(0, 8, 0, 0),
            });
        }

        var add = new Button { Content = "Thêm vật tư", Style = TaskCard.TryStyle("SecondaryButton"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) };
        add.Click += (_, _) =>
        {
            var result = AddMaterialDialog.Show(Window.GetWindow(this));
            if (result is null) return;
            TaskCard.Run(() =>
            {
                _svc.AddMaterialRequest(AppState.Tasks!.CurrentUser, task.Id, result.Value.Name, result.Value.Quantity, result.Value.Unit);
                Refresh();
            });
        };
        stack.Children.Add(add);
        _right.Children.Add(BlockNoTitle(stack));
    }

    /// <summary>Khối thẻ như Block() nhưng không có tiêu đề riêng — tiêu đề nằm trong nội dung (khối Vật tư).</summary>
    private static Border BlockNoTitle(UIElement content) => new()
    {
        Background = TaskCard.Brush("CardBg", "#FFFFFF"),
        BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(16),
        Margin = new Thickness(0, 0, 0, 16),
        Child = content,
    };

    private void BuildApprovalBlock(WorkTask task)
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = $"Trạng thái: {TaskStatusNames.NameOf(task.Status)}",
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 8),
        });
        switch (task.Status)
        {
            case WorkTaskStatus.Moi:
                stack.Children.Add(new TextBlock
                {
                    Text = "Việc chưa bắt đầu — bấm Bắt đầu để làm.",
                    FontSize = 14,
                    Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                    Margin = new Thickness(0, 0, 0, 8),
                });
                var start = new Button { Content = "Bắt đầu", Style = TaskCard.TryStyle("PrimaryButton"), HorizontalAlignment = HorizontalAlignment.Left };
                start.Click += (_, _) => TaskCard.Run(() =>
                {
                    _svc.StartTask(AppState.Tasks!.CurrentUser, task.Id);
                    Refresh();
                });
                stack.Children.Add(start);
                break;
            case WorkTaskStatus.DangLam:
                // Luật ảnh DUY NHẤT ở tầng service — S3 chỉ hiện lý do + khóa nút khi còn lý do.
                var reason = _svc.SubmitApprovalBlockReason(task.Id);
                if (reason is not null)
                {
                    stack.Children.Add(new TextBlock
                    {
                        Text = reason,
                        FontSize = 14,
                        Foreground = TaskCard.Brush("RedText", "#DC2626"),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 0, 0, 8),
                    });
                }

                var submit = new Button { Content = "Gửi nghiệm thu", Style = TaskCard.TryStyle("PrimaryButton"), HorizontalAlignment = HorizontalAlignment.Left, IsEnabled = reason is null };
                submit.Click += (_, _) => TaskCard.Run(() =>
                {
                    _svc.SubmitForApproval(AppState.Tasks!.CurrentUser, task.Id);
                    Refresh();
                });
                stack.Children.Add(submit);
                break;
            case WorkTaskStatus.ChoNghiemThu:
                stack.Children.Add(new TextBlock
                {
                    Text = "Đang chờ nghiệm thu.",
                    FontSize = 14,
                    Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                });
                break;
            case WorkTaskStatus.HoanThanh:
                stack.Children.Add(new TextBlock
                {
                    Text = "Đã hoàn thành.",
                    FontSize = 14,
                    Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                });
                break;
            case WorkTaskStatus.Huy:
                stack.Children.Add(new TextBlock
                {
                    Text = "Việc đã hủy — giữ lịch sử, không xóa.",
                    FontSize = 14,
                    Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                });
                break;
        }

        _right.Children.Add(Block("Nghiệm thu", stack));
    }

    private void BuildHistoryBlock(WorkTask task)
    {
        var stack = new StackPanel();
        var history = _svc.ListHistory(task.Id);
        if (history.Count == 0)
        {
            stack.Children.Add(new TextBlock
            {
                Text = "Chưa có lịch sử.",
                FontSize = 14,
                Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            });
        }

        foreach (var entry in history)
        {
            var when = entry.AtUtc.ToLocalTime().ToString("dd/MM HH:mm", ViVn);
            stack.Children.Add(new TextBlock
            {
                Text = $"{when} — {entry.UserName}: {entry.Action} — {entry.Detail}",
                FontSize = 13,
                Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6),
            });
        }

        _right.Children.Add(Block("Lịch sử", stack));
    }

    /// <summary>Hộp thêm vật tư (tên + số lượng + đơn vị) — code-behind thuần, không XAML.</summary>
    private sealed class AddMaterialDialog : Window
    {
        private readonly TextBox _nameBox = new() { FontSize = 14, Margin = new Thickness(0, 0, 0, 12) };
        private readonly TextBox _qtyBox = new() { FontSize = 14, Margin = new Thickness(0, 0, 0, 12), Text = "1" };
        private readonly TextBox _unitBox = new() { FontSize = 14, Margin = new Thickness(0, 0, 0, 12), Text = "cái" };
        private (string Name, double Quantity, string Unit)? _result;

        private AddMaterialDialog()
        {
            Title = "Thêm vật tư";
            Width = 420;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            var root = new StackPanel { Margin = new Thickness(16) };
            root.Children.Add(new TextBlock { Text = "Tên vật tư:", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
            root.Children.Add(_nameBox);
            root.Children.Add(new TextBlock { Text = "Số lượng:", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
            root.Children.Add(_qtyBox);
            root.Children.Add(new TextBlock { Text = "Đơn vị:", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
            root.Children.Add(_unitBox);
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            var ok = new Button { Content = "Lưu", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
            ok.Click += (_, _) =>
            {
                if (!double.TryParse(_qtyBox.Text, NumberStyles.Float, ViVn, out var qty) && !double.TryParse(_qtyBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out qty))
                    return;
                _result = (_nameBox.Text.Trim(), qty, _unitBox.Text.Trim());
                Close();
            };
            var cancel = new Button { Content = "Hủy", Padding = new Thickness(14, 6, 14, 6) };
            cancel.Click += (_, _) => Close();
            row.Children.Add(ok);
            row.Children.Add(cancel);
            root.Children.Add(row);
            Content = root;
            Loaded += (_, _) => _nameBox.Focus();
        }

        public static (string Name, double Quantity, string Unit)? Show(Window? owner)
        {
            var dlg = new AddMaterialDialog();
            if (owner is not null) dlg.Owner = owner;
            dlg.ShowDialog();
            return dlg._result;
        }
    }
}
