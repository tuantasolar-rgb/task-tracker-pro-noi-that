// Dùng chung cho các màn: chip trạng thái, dòng việc, chọn + nén ảnh, báo lỗi luật.

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public interface IRefreshable { void Refresh(); }

public static class ViewHelper
{
    private static Color Rgb(int hex) => Color.FromRgb((byte)((hex >> 16) & 0xFF), (byte)((hex >> 8) & 0xFF), (byte)(hex & 0xFF));

    public static SolidColorBrush StatusBrush(WorkTaskStatus s) => new(Rgb(s switch
    {
        WorkTaskStatus.Moi => 0xC6CBD8,
        WorkTaskStatus.DangLam => 0x06B6D4,
        WorkTaskStatus.ChoNghiemThu => 0xF59E0B,
        WorkTaskStatus.HoanThanh => 0x22C55E,
        WorkTaskStatus.Huy => 0xC6CBD8,
        _ => 0xC6CBD8
    }));

    public static uint StatusColor(WorkTaskStatus s) => s switch
    {
        WorkTaskStatus.Moi => 0xFFC6CBD8,
        WorkTaskStatus.DangLam => 0xFF06B6D4,
        WorkTaskStatus.ChoNghiemThu => 0xFFF59E0B,
        WorkTaskStatus.HoanThanh => 0xFF22C55E,
        WorkTaskStatus.Huy => 0xFFC6CBD8,
        _ => 0xFFC6CBD8
    };

    public static Border StatusChip(WorkTaskStatus s)
    {
        var chip = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0x33, (byte)((StatusColor(s) >> 16) & 0xFF), (byte)((StatusColor(s) >> 8) & 0xFF), (byte)(StatusColor(s) & 0xFF))),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 4, 10, 4),
            Child = new TextBlock { Text = TaskStatusNames.NameOf(s), FontSize = 13, FontWeight = FontWeights.Bold, Foreground = StatusBrush(s) }
        };
        return chip;
    }

    /// <summary>V1.1: chip "MẪU" — nền vàng #F59E0B, chữ đen #0F1117, 13px đậm, bo 4px.
    /// Chữ mẫu KHÔNG nhạt hơn chữ thật (giữ màu chuẩn) — chip là dấu hiệu duy nhất.</summary>
    public static Border SampleChip()
    {
        return new Border
        {
            Background = new SolidColorBrush(Rgb(0xF59E0B)),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(6, 2, 6, 2),
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = "MẪU", FontSize = 13, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Rgb(0x0F1117)) }
        };
    }

    /// <summary>Dòng việc dùng chung (S0/S1/S2/S4): tiêu đề + mã + dự án + người làm + hạn + % + cờ.</summary>
    public static Border TaskRow(WorkTask t, TaskService svc, Action<WorkTask>? onOpen = null, bool showActions = false)
    {
        var title = new TextBlock { Text = t.Title, FontSize = 16, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap };
        if (t.Status == WorkTaskStatus.Huy) title.TextDecorations = TextDecorations.Strikethrough;
        // V1.1: chip MẪU ngay sau tiêu đề việc mẫu.
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(title);
        if (t.IsSample) titleRow.Children.Add(SampleChip());
        var sub = new TextBlock
        {
            Text = $"{t.Code} · {svc.GetProject(t.ProjectId)?.Name ?? ""} — {t.Location}",
            FontSize = 14,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"]
        };
        var meta = new TextBlock
        {
            Text = $"{svc.UserName(t.AssigneeId)} · Hạn {t.DueDate:dd/MM/yyyy} · Checklist {t.ChecklistPercent}%" +
                   (t.IsOverdue ? $" · Quá hạn {(DateOnly.FromDateTime(DateTime.UtcNow).DayNumber - t.DueDate.DayNumber)} ngày" : "") +
                   (t.HasMaterialShortage ? " · Thiếu vật tư" : ""),
            FontSize = 14,
            Foreground = t.IsOverdue
                ? (SolidColorBrush)Application.Current.Resources["Red"]
                : (SolidColorBrush)Application.Current.Resources["TextSub"]
        };
        var left = new StackPanel { Children = { titleRow, sub, meta } };
        // 07/12/2026 — XÓA biến chết `header`: dòng cũ `new StackPanel { Children = { left } }`
        // đã gán `left` làm con của `header`, rồi `top.Children.Add(left)` gán lại `left` cho
        // `top` → InvalidOperationException "already the logical child" mỗi khi TodayView
        // có việc để hiện (crash khi mở app trên máy thật 04/12, 06/12, 07/12 08:34:06).
        var top = new DockPanel { LastChildFill = true };
        // N2 (V2-13): tao chip 1 lan duy nhat roi gan Dock cho dung chip do
        // (truoc day SetDock gan cho 1 chip roi vo, chip duoc them la chip khac khong co Dock).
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
                Height = 6,
                Margin = new Thickness(0, 10, 0, 0),
                Value = t.ChecklistPercent,
                Maximum = 100,
                Foreground = (SolidColorBrush)Application.Current.Resources["Cyan"],
                Background = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                BorderThickness = new Thickness(0)
            };
            body.Children.Add(bar);
        }
        if (showActions)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
            if (t.Status == WorkTaskStatus.Moi)
                row.Children.Add(ActionButton("Bắt đầu", () => Run(() => { svc.StartTask(t.Id); AppState.MarkSaved(); AppState.Main.RefreshAll(); })));
            row.Children.Add(ActionButton("Chụp ảnh", () => PickAndStorePhoto(t)));
            if (t.Status == WorkTaskStatus.DangLam)
                row.Children.Add(ActionButton("Gửi nghiệm thu", () => Run(() =>
                {
                    var reason = svc.SubmitApprovalBlockReason(t.Id);
                    if (reason is not null) { MessageBox.Show(reason, "Chưa gửi được nghiệm thu", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
                    svc.SubmitForApproval(t.Id);
                    AppState.MarkSaved(); AppState.Main.RefreshAll();
                }), primary: true));
            body.Children.Add(row);
        }

        var card = new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
            BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Margin = new Thickness(0, 0, 0, 16),
            Child = body,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        if (onOpen is not null) card.MouseLeftButtonUp += (_, _) => onOpen(t);
        return card;
    }

    public static Button ActionButton(string text, Action onClick, bool primary = false)
    {
        var b = new Button
        {
            Content = text,
            Margin = new Thickness(0, 0, 12, 0),
            Style = (Style)Application.Current.Resources[primary ? "PrimaryButton" : "SecondaryButton"]
        };
        b.Click += (_, _) => onClick();
        return b;
    }

    /// <summary>Chạy 1 thao tác luật; lỗi luật hiện hộp thoại tiếng Việt, không crash app.</summary>
    public static void Run(Action action)
    {
        try { action(); }
        catch (RuleException ex) { MessageBox.Show(ex.Message, "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Warning); }
        catch (Exception ex) { MessageBox.Show("Lỗi: " + ex.Message, "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    /// <summary>Chọn ảnh → nén về ≤ giới hạn → lưu file ngoài DB → mở lại màn chi tiết.</summary>
    public static void PickAndStorePhoto(WorkTask task)
    {
        var dlg = new OpenFileDialog { Filter = "Ảnh (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png", Title = "Chọn ảnh tiến độ" };
        if (dlg.ShowDialog() != true) return;
        var kindDlg = new PhotoKindDialog();
        if (kindDlg.ShowDialog() != true) return;
        Run(() =>
        {
            var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".jpg");
            ImageCompressor.CompressToJpeg(dlg.FileName, tmp, AppState.Tasks.Settings.MaxPhotoBytes);
            try { AppState.Photos.Store(task.Id, tmp, kindDlg.Kind, ""); }
            finally { File.Delete(tmp); }
            AppState.MarkSaved();
            MessageBox.Show("Đã lưu ảnh.", "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Information);
            AppState.Main.RefreshAll();
        });
    }
}

/// <summary>Hộp chọn loại ảnh Trước / Trong / Sau — nhỏ, 1 nhiệm vụ.</summary>
public sealed class PhotoKindDialog : Window
{
    public PhotoKind Kind { get; private set; } = PhotoKind.Sau;
    public PhotoKindDialog()
    {
        Title = "Ảnh này là loại nào?";
        Width = 360; Height = 260; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        foreach (var k in new[] { PhotoKind.Truoc, PhotoKind.Trong, PhotoKind.Sau })
        {
            var b = new Button { Content = "Ảnh " + PhotoKindNames.NameOf(k), Margin = new Thickness(0, 0, 0, 12), Style = (Style)Application.Current.Resources["SecondaryButton"] };
            b.Click += (_, _) => { Kind = k; DialogResult = true; };
            stack.Children.Add(b);
        }
        Content = stack;
    }
}
