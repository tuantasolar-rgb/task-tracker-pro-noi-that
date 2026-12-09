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

    /// <summary>§A1: màu CHỮ theo trạng thái — dùng token *Text theo theme.
    /// Không bao giờ dùng màu tô (#06B6D4/#F59E0B/#EF4444/#22C55E) làm chữ
    /// trên nền sáng (tương phản dưới 4,5:1). StatusBrush giữ nguyên cho tô/fill.</summary>
    public static SolidColorBrush StatusTextBrush(WorkTaskStatus s) =>
        (SolidColorBrush)Application.Current.Resources[s switch
        {
            WorkTaskStatus.DangLam => "CyanText",
            WorkTaskStatus.ChoNghiemThu => "YellowText",
            WorkTaskStatus.HoanThanh => "GreenText",
            _ => "TextSub"
        }];

    // Sửa sau code-review (vòng việc 98, spec §3.1): chữ chip RIÊNG cho theme sáng —
    // sắc tối hơn token *Text 1 nấc, đo được ≥ 4,5:1 trên nền chip alpha 0x33 (nền thẻ trắng):
    // cyan #155E75 6,02:1 · vàng #854D0E 5,89:1 · xanh lá #166534 5,99:1 · xám #475569 6,95:1.
    // (Cùng đợt sửa chip S11/S14/S8; đỏ #B91C1C 4,99:1 không có trạng thái việc nào
    // dùng — StatusChip không có trạng thái đỏ — nên không khai ở đây.)
    // Token trong LightTheme/DarkTheme.xaml KHÔNG đổi; theme tối giữ token *Text
    // (đã đủ trên nền tối).
    private static readonly Color ChipCyanTextLight = Color.FromRgb(0x15, 0x5E, 0x75);
    private static readonly Color ChipYellowTextLight = Color.FromRgb(0x85, 0x4D, 0x0E);
    private static readonly Color ChipGreenTextLight = Color.FromRgb(0x16, 0x65, 0x34);
    private static readonly Color ChipGrayTextLight = Color.FromRgb(0x47, 0x55, 0x69);

    /// <summary>Chữ chip theo theme: sáng → sắc tối riêng ở trên (đủ 4,5:1 trên nền
    /// chip alpha); tối → token *Text (đã đủ trên nền tối). Nhận biết theme sáng
    /// bằng nền thẻ trắng; không có Application thì về màu sáng (mặc định).</summary>
    private static SolidColorBrush ChipText(string tokenKey, Color lightColor)
    {
        var app = Application.Current;
        if (app is not null)
        {
            try
            {
                if (app.Resources["CardBg"] is SolidColorBrush card
                    && card.Color.R == 0xFF && card.Color.G == 0xFF && card.Color.B == 0xFF)
                    return new SolidColorBrush(lightColor);
                return (SolidColorBrush)app.Resources[tokenKey];
            }
            catch { /* về màu sáng bên dưới */ }
        }
        return new SolidColorBrush(lightColor);
    }

    public static Border StatusChip(WorkTaskStatus s)
    {
        // Sửa sau code-review (vòng việc 98, §3.1): token *Text trên nền chip alpha
        // 0x33 vẫn dưới 4,5:1 ở theme sáng (cyan 4,44:1 · vàng 4,32:1 ·
        // xanh lá 4,22:1 · xám 4,36:1) nên chữ chip dùng sắc tối riêng (ChipText).
        var foreground = s switch
        {
            WorkTaskStatus.DangLam => ChipText("CyanText", ChipCyanTextLight),
            WorkTaskStatus.ChoNghiemThu => ChipText("YellowText", ChipYellowTextLight),
            WorkTaskStatus.HoanThanh => ChipText("GreenText", ChipGreenTextLight),
            _ => ChipText("TextSub", ChipGrayTextLight)
        };
        var chip = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0x33, (byte)((StatusColor(s) >> 16) & 0xFF), (byte)((StatusColor(s) >> 8) & 0xFF), (byte)(StatusColor(s) & 0xFF))),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 4, 10, 4),
            Child = new TextBlock { Text = TaskStatusNames.NameOf(s), FontSize = 13, FontWeight = FontWeights.Bold, Foreground = foreground }
        };
        return chip;
    }

    /// <summary>V1.1: chip "MẪU" — nền vàng #F59E0B, chữ đen #0F1117, 13px đậm, bo 6px (§A2).
    /// Chữ mẫu KHÔNG nhạt hơn chữ thật (giữ màu chuẩn) — chip là dấu hiệu duy nhất.</summary>
    public static Border SampleChip()
    {
        return new Border
        {
            Background = new SolidColorBrush(Rgb(0xF59E0B)),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(6, 2, 6, 2),
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = "MẪU", FontSize = 13, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Rgb(0x0F1117)) }
        };
    }

    /// <summary>V2-15 T4 (I3): chip vàng riêng "Thiếu vật tư" — chữ YellowText theo theme
    /// trên nền vàng mờ, 13px đậm, bo 6px (§A2). Tách khỏi chip đỏ "Quá hạn".</summary>
    public static Border MaterialShortageChip()
    {
        return new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0x33, 0xF5, 0x9E, 0x0B)),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(6, 2, 6, 2),
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = "Thiếu vật tư", FontSize = 13, FontWeight = FontWeights.Bold, Foreground = (SolidColorBrush)Application.Current.Resources["YellowText"] }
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
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        // V2-15 T4 (U-S0-2): ngữ cảnh hạn của từng việc — "Hạn hôm nay" / "Hạn ngày mai"
        // (quá hạn đã có "Quá hạn N ngày" trong meta; việc xong/hủy không ghi ngữ cảnh hạn).
        var dueContext = t.Status is WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy ? ""
            : t.IsOverdue ? ""
            : t.DueDate == today ? " · Hạn hôm nay"
            : t.DueDate == today.AddDays(1) ? " · Hạn ngày mai" : "";
        var meta = new TextBlock
        {
            Text = $"{svc.UserName(t.AssigneeId)} · Hạn {t.DueDate:dd/MM/yyyy} · Checklist {t.ChecklistPercent}%" +
                   (t.IsOverdue ? $" · Quá hạn {(DateOnly.FromDateTime(DateTime.UtcNow).DayNumber - t.DueDate.DayNumber)} ngày" : "") +
                   dueContext,
            FontSize = 14,
            // B3: meta quá hạn dùng RedText theo theme (không dùng #EF4444 làm chữ).
            Foreground = t.IsOverdue
                ? (SolidColorBrush)Application.Current.Resources["RedText"]
                : (SolidColorBrush)Application.Current.Resources["TextSub"]
        };
        // I3: cờ "Thiếu vật tư" là chip vàng RIÊNG ở cuối dòng meta, không nhét chung
        // vào TextBlock meta (cách cũ khiến cờ không bao giờ hiện vàng, lại trộn 2 lỗi
        // "Quá hạn" + "Thiếu vật tư" vào 1 dòng chữ).
        var metaRow = new StackPanel { Orientation = Orientation.Horizontal };
        metaRow.Children.Add(meta);
        if (t.HasMaterialShortage) metaRow.Children.Add(MaterialShortageChip());
        var left = new StackPanel { Children = { titleRow, sub, metaRow } };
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
                Height = 10,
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
            CornerRadius = new CornerRadius(12),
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

    // §A6 — mẫu hàng lọc chung (96-2): cỡ ô chuẩn cho mọi màn có lọc.
    public const double FilterSearchWidth = 220;
    public const double FilterComboWidth = 200;
    public const double FilterDateWidth = 150;

    /// <summary>Nhãn trước ô lọc ("Tìm:", "Nhóm:"...) — 14px, căn giữa theo ô.</summary>
    public static TextBlock FilterLabel(string text) => new()
    {
        Text = text,
        FontSize = 14,
        VerticalAlignment = VerticalAlignment.Center
    };

    /// <summary>Mẫu hàng lọc chung (§A6): WrapPanel, khoảng ngang 12px, khoảng dọc
    /// giữa 2 hàng 8px; nút "Xóa bộ lọc" (TextButton) luôn là phần tử cuối cùng
    /// của hàng lọc (tự xuống hàng 2 khi hết chỗ); số kết quả 13px TextSub cuối
    /// hàng. Các màn áp dụng helper này ở ticket màn (T4/T6/T7) — không tự viết
    /// StackPanel ngang cho hàng lọc nữa.</summary>
    public static WrapPanel FilterRow(IEnumerable<UIElement> fields, Button clearFilterButton, TextBlock? resultCount = null)
    {
        var panel = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (var field in fields)
        {
            if (field is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 12, 8);
            panel.Children.Add(field);
        }
        clearFilterButton.Style = (Style)Application.Current.Resources["TextButton"];
        clearFilterButton.Margin = new Thickness(0, 0, 12, 8);
        panel.Children.Add(clearFilterButton);
        if (resultCount is not null)
        {
            resultCount.FontSize = 13;
            resultCount.Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"];
            resultCount.VerticalAlignment = VerticalAlignment.Center;
            resultCount.Margin = new Thickness(0, 0, 12, 8);
            panel.Children.Add(resultCount);
        }
        return panel;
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
