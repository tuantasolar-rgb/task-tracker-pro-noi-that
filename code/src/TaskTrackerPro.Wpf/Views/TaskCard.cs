using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R5 — Thẻ việc dùng chung cho S0/S1/S2 (viết lại sạch từ V2-15 ViewHelper.TaskRow,
/// giữ nguyên ý): tiêu đề 16px đậm + chip MẪU, dòng phụ mã/dự án/vị trí, dòng meta
/// người/hạn/checklist (quá hạn đỏ RedText theo theme), chip vàng "Thiếu vật tư"
/// tách riêng (I3), chip trạng thái phải, thanh tiến độ 10px (I2), 3 nút hành động
/// (Bắt đầu / Chụp ảnh / Gửi nghiệm thu — theo trạng thái).
/// Bấm thẻ → mở S3 (R6 chưa có: MainWindow mở PlaceholderView S3 tạm).
/// Màu chữ/nền chỉ dùng token theme đã kiểm tương phản (check_contrast.py).
/// </summary>
public static class TaskCard
{
    public static SolidColorBrush Brush(string key, string fallbackHex)
    {
        var app = Application.Current;
        if (app is not null)
        {
            try
            {
                if (app.Resources[key] is SolidColorBrush b) return b;
            }
            catch
            {
                // Resource chưa nạp (VD test headless) → dùng màu dự phòng.
            }
        }

        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(fallbackHex));
    }

    public static Style? TryStyle(string key)
    {
        var app = Application.Current;
        if (app is null) return null;
        try
        {
            return app.Resources[key] as Style;
        }
        catch
        {
            return null;
        }
    }

    private static Border Chip(string text, string bgKey, string bgFallback, string fgKey, string fgFallback, bool bold = true) => new()
    {
        Background = Brush(bgKey, bgFallback),
        CornerRadius = new CornerRadius(6),
        Padding = new Thickness(6, 2, 6, 2),
        VerticalAlignment = VerticalAlignment.Center,
        Child = new TextBlock
        {
            Text = text,
            FontSize = 13,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            Foreground = Brush(fgKey, fgFallback),
        },
    };

    /// <summary>Chip trạng thái: nền chip mờ đặc + chữ *Text theo theme (cặp đã kiểm ≥ 4,5:1).</summary>
    public static Border StatusChip(WorkTaskStatus s) => s switch
    {
        WorkTaskStatus.DangLam => Chip(TaskStatusNames.NameOf(s), "ChipCyanBg", "#ECFEFF", "CyanText", "#0E7490"),
        WorkTaskStatus.ChoNghiemThu => Chip(TaskStatusNames.NameOf(s), "ChipYellowBg", "#FFFBEB", "YellowText", "#B45309"),
        WorkTaskStatus.HoanThanh => Chip(TaskStatusNames.NameOf(s), "ChipGreenBg", "#F0FDF4", "GreenText", "#15803D"),
        _ => Chip(TaskStatusNames.NameOf(s), "AppBg", "#F8FAFC", "TextSub", "#5E6E83"),
    };

    /// <summary>Chip "MẪU" — nền vàng #F59E0B, chữ đen #0F1117, 13px đậm (§A2).</summary>
    public static Border SampleChip()
    {
        var chip = Chip("MẪU", "Yellow", "#F59E0B", "TextMain", "#0F172A");
        chip.Margin = new Thickness(8, 0, 0, 0);
        return chip;
    }

    /// <summary>Chip vàng riêng "Thiếu vật tư" (I3) — tách khỏi dòng meta.</summary>
    public static Border MaterialShortageChip()
    {
        var chip = Chip("Thiếu vật tư", "ChipYellowBg", "#FFFBEB", "YellowText", "#B45309");
        chip.Margin = new Thickness(8, 0, 0, 0);
        return chip;
    }

    public static Button ActionButton(string text, Action onClick, bool primary = false)
    {
        var b = new Button
        {
            Content = text,
            Margin = new Thickness(0, 0, 12, 0),
            Style = TryStyle(primary ? "PrimaryButton" : "SecondaryButton"),
        };
        b.Click += (_, _) => onClick();
        return b;
    }

    /// <summary>Chạy thao tác việc: RuleException → hộp cảnh báo tiếng Việt; lỗi khác → hộp lỗi.</summary>
    public static void Run(Action action)
    {
        try
        {
            action();
        }
        catch (RuleException ex)
        {
            MessageBox.Show(ex.Message, "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Lỗi: " + ex.Message, "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public static Border Build(WorkTask t, TaskService svc, Action<WorkTask> onOpen, bool showActions, Action refresh)
    {
        var title = new TextBlock { Text = t.Title, FontSize = 16, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap };
        if (t.Status == WorkTaskStatus.Huy) title.TextDecorations = TextDecorations.Strikethrough;
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(title);
        if (t.IsSample) titleRow.Children.Add(SampleChip());
        var projectName = t.ProjectName.Length > 0 ? t.ProjectName : svc.GetProject(t.ProjectId)?.Name ?? "";
        var sub = new TextBlock
        {
            Text = $"{t.Code} · {projectName} — {t.Location}",
            FontSize = 14,
            Foreground = Brush("TextSub", "#5E6E83"),
        };
        // Việc 150 (F9/R11): nhãn "Hạn hôm nay / Hạn ngày mai" và "Quá hạn N ngày"
        // tính theo ngày VN (cùng ngày với IsOverdue).
        var today = LocalDate.Today();
        var dueContext = t.Status is WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy ? ""
            : t.IsOverdue ? ""
            : t.DueDate == today ? " · Hạn hôm nay"
            : t.DueDate == today.AddDays(1) ? " · Hạn ngày mai" : "";
        var meta = new TextBlock
        {
            Text = $"{(t.AssigneeName.Length > 0 ? t.AssigneeName : svc.UserName(t.AssigneeId))} · Hạn {t.DueDate:dd/MM/yyyy} · Checklist {t.ChecklistPercent}%" +
                   (t.IsOverdue ? $" · Quá hạn {today.DayNumber - t.DueDate.DayNumber} ngày" : "") + dueContext,
            FontSize = 14,
            // B3: meta quá hạn dùng RedText theo theme (không dùng #EF4444 làm chữ).
            Foreground = t.IsOverdue ? Brush("RedText", "#DC2626") : Brush("TextSub", "#5E6E83"),
        };
        var metaRow = new StackPanel { Orientation = Orientation.Horizontal };
        metaRow.Children.Add(meta);
        if (t.HasMaterialShortage) metaRow.Children.Add(MaterialShortageChip());
        var left = new StackPanel();
        left.Children.Add(titleRow);
        left.Children.Add(sub);
        left.Children.Add(metaRow);
        var top = new DockPanel { LastChildFill = true };
        var chip = StatusChip(t.Status);
        DockPanel.SetDock(chip, Dock.Right);
        top.Children.Add(chip);
        top.Children.Add(left);

        var body = new StackPanel { Margin = new Thickness(16) };
        body.Children.Add(top);
        if (t.ChecklistTotal > 0)
        {
            var bar = new ProgressBar
            {
                Height = 10,
                Margin = new Thickness(0, 10, 0, 0),
                Value = t.ChecklistPercent,
                Maximum = 100,
                Foreground = Brush("Cyan", "#06B6D4"),
                Background = Brush("CardBorder", "#E2E8F0"),
                BorderThickness = new Thickness(0),
            };
            body.Children.Add(bar);
        }

        if (showActions)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
            if (t.Status == WorkTaskStatus.Moi)
                row.Children.Add(ActionButton("Bắt đầu", () => Run(() =>
                {
                    svc.StartTask(AppState.Tasks!.CurrentUser, t.Id);
                    refresh();
                })));
            row.Children.Add(ActionButton("Chụp ảnh", () => PickAndStorePhoto(t, svc, refresh)));
            if (t.Status == WorkTaskStatus.DangLam)
                row.Children.Add(ActionButton("Gửi nghiệm thu", () => Run(() =>
                {
                    var reason = svc.SubmitApprovalBlockReason(t.Id);
                    if (reason is not null)
                    {
                        MessageBox.Show(reason, "Chưa gửi được nghiệm thu", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    svc.SubmitForApproval(AppState.Tasks!.CurrentUser, t.Id);
                    refresh();
                }), primary: true));
            body.Children.Add(row);
        }

        var card = new Border
        {
            Background = Brush("CardBg", "#FFFFFF"),
            BorderBrush = Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Margin = new Thickness(0, 0, 0, 16),
            Child = body,
            Cursor = Cursors.Hand,
        };
        card.MouseLeftButtonUp += (_, _) => onOpen(t);
        return card;
    }

    /// <summary>
    /// "Chụp ảnh" nhanh từ thẻ việc: chọn file ảnh → chọn loại ảnh (Trước/Trong/Sau)
    /// → copy vào thư mục ảnh (Photos/&lt;mã việc&gt;/) → ghi metadata qua
    /// TaskService.AddPhoto (kiểm giới hạn MaxPhotoBytes + quyền đóng góp).
    /// R6: S3 gọi lại với <paramref name="presetKind"/> để thêm đúng loại ảnh của
    /// từng nhóm (không hiện hộp chọn loại nữa).
    /// </summary>
    public static void PickAndStorePhoto(WorkTask task, TaskService svc, Action refresh, PhotoKind? presetKind = null)
    {
        var dlg = new OpenFileDialog { Filter = "Ảnh (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png", Title = "Chọn ảnh tiến độ" };
        if (dlg.ShowDialog() != true) return;
        var kind = presetKind ?? PhotoKindDialog.Show(Window.GetWindow(Application.Current.MainWindow));
        if (kind is null) return;
        Run(() =>
        {
            var settings = svc.Settings;
            var file = new FileInfo(dlg.FileName);
            if (file.Length > settings.MaxPhotoBytes)
                throw new RuleException($"Ảnh {file.Length / 1024} KB vượt giới hạn {settings.MaxPhotoBytes / 1024} KB — nén lại rồi chụp/lưu lại.");
            var folder = string.IsNullOrWhiteSpace(settings.PhotoFolder) ? AppPaths.PhotoDir : settings.PhotoFolder;
            var dir = Path.Combine(folder, task.Code);
            Directory.CreateDirectory(dir);
            var name = Guid.NewGuid().ToString("N") + file.Extension.ToLowerInvariant();
            File.Copy(dlg.FileName, Path.Combine(dir, name));
            svc.AddPhoto(AppState.Tasks!.CurrentUser, task.Id, task.Code + "/" + name, kind.Value, file.Length, "", DateTime.UtcNow);
            MessageBox.Show("Đã lưu ảnh.", "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Information);
            refresh();
        });
    }

    /// <summary>Hộp chọn loại ảnh (Trước/Trong/Sau) — code-behind thuần, không XAML.</summary>
    private sealed class PhotoKindDialog : Window
    {
        private PhotoKind? _result;

        private PhotoKindDialog()
        {
            Title = "Chọn loại ảnh";
            Width = 320;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            var root = new StackPanel { Margin = new Thickness(16) };
            root.Children.Add(new TextBlock { Text = "Ảnh này là:", FontSize = 14, Margin = new Thickness(0, 0, 0, 8) });
            var kinds = new[] { (PhotoKind.Truoc, "Trước — hiện trạng trước khi làm"), (PhotoKind.Trong, "Trong — đang thi công"), (PhotoKind.Sau, "Sau — đã xong, để nghiệm thu") };
            var group = new StackPanel();
            RadioButton? first = null;
            foreach (var (kind, label) in kinds)
            {
                var radio = new RadioButton { Content = label, FontSize = 14, Margin = new Thickness(0, 0, 0, 4), Tag = kind, GroupName = "PhotoKind" };
                if (first is null) { first = radio; radio.IsChecked = true; }
                group.Children.Add(radio);
            }

            root.Children.Add(group);
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            var ok = new Button { Content = "Lưu", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
            ok.Click += (_, _) =>
            {
                _result = group.Children.OfType<RadioButton>().First(r => r.IsChecked == true).Tag as PhotoKind?
                    ?? PhotoKind.Trong;
                Close();
            };
            var cancel = new Button { Content = "Hủy", Padding = new Thickness(14, 6, 14, 6) };
            cancel.Click += (_, _) => Close();
            row.Children.Add(ok);
            row.Children.Add(cancel);
            root.Children.Add(row);
            Content = root;
        }

        public static PhotoKind? Show(Window? owner)
        {
            var dlg = new PhotoKindDialog();
            if (owner is not null) dlg.Owner = owner;
            dlg.ShowDialog();
            return dlg._result;
        }
    }
}
