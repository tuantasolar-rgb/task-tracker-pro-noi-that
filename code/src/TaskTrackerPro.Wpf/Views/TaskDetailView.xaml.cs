// S3 — Chi tiết việc (màn quan trọng nhất). V2-15 (T5, I9): 2 cột desktop —
// trái 640px (đầu việc + checklist + ảnh), phải 440px (vật tư + nghiệm thu +
// lịch sử), MaxWidth 1100 căn giữa (XAML). Web giữ 1 cột.
// KHÔNG có khối "Ghi chú thay đổi" ở V1 (để V2 — KE-HOACH mục 11).

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class TaskDetailView : UserControl, IRefreshable
{
    private WorkTask? _task;

    public TaskDetailView() => InitializeComponent();

    /// <summary>P-6 (V1.2): số lượng không thập phân thừa — 2 → "2", 1.5 → "1,5".</summary>
    private static string FormatQty(double q) =>
        q == Math.Truncate(q) ? ((long)q).ToString() : q.ToString("0.##");

    public void Refresh() { if (_task is not null) Refresh(_task.Id); }

    public void Refresh(long taskId)
    {
        var svc = AppState.Tasks;
        _task = svc.GetTask(taskId);
        if (_task is null)
        {
            // F6 (việc 104): việc không tồn tại → xóa nội dung cũ + hiện lỗi inline
            // theo §A7 ("Không mở được việc này — {lỗi}." + "Thử lại" về S1), không
            // return lặng lẽ (trước đây giữ nội dung việc cũ gây nhầm sang việc khác).
            HeaderTitle.Text = "Chi tiết việc";
            SampleChip.Visibility = Visibility.Collapsed;
            Body.Children.Clear();
            var err = new StackPanel { Margin = new Thickness(0, 24, 0, 0) };
            err.Children.Add(new TextBlock { Text = "Không mở được việc này — việc không tồn tại.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], TextWrapping = TextWrapping.Wrap });
            var retry = new Button { Content = "Thử lại", Style = (Style)Application.Current.Resources["SecondaryButton"], HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) };
            retry.Click += (_, _) => AppState.Main.Show("List");
            err.Children.Add(retry);
            Body.Children.Add(err);
            return;
        }
        var t = _task;
        HeaderTitle.Text = $"{t.Code} — {t.Title}";
        // V1.1: chip MẪU ở đầu màn chi tiết khi việc là mẫu.
        SampleChip.Visibility = t.IsSample ? Visibility.Visible : Visibility.Collapsed;
        Body.Children.Clear();

        // V2-15 (T5, I9): 2 cột desktop — trái 640* (đầu việc + checklist + ảnh),
        // phải 440* (vật tư + nghiệm thu + lịch sử). Dùng * để không tràn khi cửa
        // sổ hẹp hơn 1100px (MinWidth 1024); đủ rộng thì đúng 640/440.
        var columns = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(640, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(16) },
                new ColumnDefinition { Width = new GridLength(440, GridUnitType.Star) }
            }
        };
        var left = new StackPanel();
        var right = new StackPanel();
        Grid.SetColumn(left, 0);
        Grid.SetColumn(right, 2);
        columns.Children.Add(left);
        columns.Children.Add(right);
        Body.Children.Add(columns);

        // 1. Đầu việc
        left.Children.Add(Section("Đầu việc", new[]
        {
            $"{svc.GetProject(t.ProjectId)?.Name ?? ""} — {t.Location}",
            $"Người làm: {svc.UserName(t.AssigneeId)} · Người giao: {svc.UserName(t.AssignerId)}",
            $"Hạn: {t.DueDate:dd/MM/yyyy}" + (t.StartDate is not null ? $" · Bắt đầu: {t.StartDate:dd/MM/yyyy}" : ""),
            $"Ưu tiên: {PriorityNames.NameOf(t.Priority)} · Giai đoạn: {StageNames.NameOf(t.Stage)}",
            string.IsNullOrWhiteSpace(t.Description) ? "" : "Mô tả: " + t.Description
        }));
        var headBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
        headBtns.Children.Add(ViewHelper.ActionButton("Sửa", () => AppState.Main.Show("Edit", t.Id)));
        if (t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy))
        {
            var cancelBtn = new Button { Content = "Hủy việc", Style = (Style)Application.Current.Resources["DangerTextButton"] };
            cancelBtn.Click += (_, _) =>
            {
                if (MessageBox.Show("Hủy việc này? Lịch sử vẫn giữ lại.", "Hủy việc", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                ViewHelper.Run(() => { svc.CancelTask(t.Id, "Hủy từ màn chi tiết"); AppState.MarkSaved(); AppState.Main.RefreshAll(); });
            };
            headBtns.Children.Add(cancelBtn);
        }
        left.Children.Add(headBtns);

        // Nút chính theo trạng thái
        PrimaryAction.Visibility = Visibility.Visible;
        PrimaryAction.Content = t.Status switch
        {
            WorkTaskStatus.Moi => "Bắt đầu làm",
            WorkTaskStatus.DangLam => "Gửi nghiệm thu",
            WorkTaskStatus.ChoNghiemThu => "Duyệt",
            WorkTaskStatus.HoanThanh => "Mở lại việc",
            _ => ""
        };
        if (t.Status == WorkTaskStatus.Huy) PrimaryAction.Visibility = Visibility.Collapsed;

        // 2. Checklist
        var cl = new StackPanel();
        cl.Children.Add(new TextBlock { Text = $"Checklist — {t.ChecklistPercent}% xong", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
        cl.Children.Add(new ProgressBar { Height = 6, Value = t.ChecklistPercent, Maximum = 100, Foreground = (SolidColorBrush)Application.Current.Resources["Cyan"], Background = (SolidColorBrush)Application.Current.Resources["CardBorder"], BorderThickness = new Thickness(0), Margin = new Thickness(0, 0, 0, 12) });
        var steps = svc.ListChecklist(t.Id);
        if (steps.Count == 0)
            cl.Children.Add(new TextBlock { Text = "Chưa có bước nào. Bấm + Thêm bước.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap });
        foreach (var item in steps)
        {
            // V2-15 (§D4): chip "×N" cạnh mục khi trọng số > 1; bấm chip → chọn 1–5.
            // Mục Weight = 1 không hiện chip (giao diện không đổi với dữ liệu cũ).
            var row = new StackPanel { Orientation = Orientation.Horizontal, MinHeight = 40, Margin = new Thickness(0, 0, 0, 8) };
            var cb = new CheckBox { Content = item.Title, IsChecked = item.IsDone, FontSize = 16, VerticalAlignment = VerticalAlignment.Center, Tag = item.Id };
            cb.Checked += (_, _) => ViewHelper.Run(() => { svc.SetChecklistDone(item.Id, true); AppState.MarkSaved(); Refresh(); });
            cb.Unchecked += (_, _) => ViewHelper.Run(() => { svc.SetChecklistDone(item.Id, false); AppState.MarkSaved(); Refresh(); });
            row.Children.Add(cb);
            if (item.Weight > 1)
                row.Children.Add(WeightChip(item));
            cl.Children.Add(row);
        }
        var addRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        var stepBox = new TextBox { Width = 320, Margin = new Thickness(0, 0, 12, 0) };
        // §A7: lưu lỗi → "Không lưu được." + giữ dữ liệu đã nhập (không Refresh).
        var addBtn = ViewHelper.ActionButton("Thêm bước", () =>
        {
            try { svc.AddChecklistStep(t.Id, stepBox.Text); AppState.MarkSaved(); Refresh(); }
            catch (Exception ex) { MessageBox.Show("Không lưu được. " + ex.Message, "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Warning); }
        });
        addRow.Children.Add(stepBox); addRow.Children.Add(addBtn);
        cl.Children.Add(addRow);
        left.Children.Add(Card(cl));

        // 3. Ảnh Trước / Trong / Sau
        var photos = svc.ListPhotos(t.Id);
        foreach (var kind in new[] { PhotoKind.Truoc, PhotoKind.Trong, PhotoKind.Sau })
        {
            var group = new StackPanel();
            group.Children.Add(new TextBlock { Text = "Ảnh " + PhotoKindNames.NameOf(kind), FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
            var kindPhotos = photos.Where(p => p.Kind == kind).ToList();
            if (kindPhotos.Count == 0)
                group.Children.Add(new TextBlock { Text = "Chưa có ảnh " + PhotoKindNames.NameOf(kind) + ".", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 8) });
            var thumbs = new WrapPanel();
            foreach (var p in kindPhotos)
            {
                var full = AppState.Photos.FullPath(p);
                var img = new Image { Width = 160, Height = 90, Stretch = Stretch.UniformToFill, Margin = new Thickness(0, 0, 12, 12) };
                if (File.Exists(full))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit(); bmp.UriSource = new Uri(full); bmp.DecodePixelWidth = 320; bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.EndInit();
                    img.Source = bmp;
                }
                // V1.1: ảnh mẫu ghi rõ "Ảnh mẫu — giữ chỗ" (không phải ảnh thật).
                // P-6 (V1.2): ngày giờ cùng dạng dd/MM/yyyy HH:mm như mọi màn.
                var cap = new TextBlock { Text = $"{PhotoKindNames.NameOf(p.Kind)} · {p.TakenAtUtc:dd/MM/yyyy HH:mm} · {svc.UserName(p.TakenById)}" + (p.IsSample ? " · Ảnh mẫu — giữ chỗ" : ""), FontSize = 13, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] };
                // O4: xóa ảnh (thiết kế §5 có nhắc hộp xác nhận "Xóa ảnh") — chỉ người làm/giao/quản lý (luật F5 trong Core).
                var delBtn = new Button { Content = "Xóa ảnh", Style = (Style)Application.Current.Resources["DangerTextButton"], HorizontalAlignment = HorizontalAlignment.Left };
                delBtn.Click += (_, _) =>
                {
                    if (MessageBox.Show("Xóa ảnh này? Không hoàn tác được.", "Xóa ảnh", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                    ViewHelper.Run(() => { svc.DeletePhoto(p.Id); AppState.MarkSaved(); Refresh(); });
                };
                var cell = new StackPanel { Children = { img, cap, delBtn } };
                thumbs.Children.Add(cell);
            }
            group.Children.Add(thumbs);
            group.Children.Add(ViewHelper.ActionButton("Chụp ảnh " + PhotoKindNames.NameOf(kind), () => ViewHelper.PickAndStorePhoto(t)));
            // Cảnh báo chặn gửi nghiệm thu ngay dưới nhóm ảnh (THIET-KE-UI mục 6)
            // V2-15 (T5, I8): chữ đỏ dùng RedText theo theme.
            if (kind == PhotoKind.Sau && t.Status == WorkTaskStatus.DangLam && !photos.Any(p => p.Kind == PhotoKind.Sau))
                group.Children.Add(new TextBlock { Text = "Chưa có ảnh sau khi xong — chụp ít nhất 1 ảnh rồi gửi nghiệm thu.", Foreground = (SolidColorBrush)Application.Current.Resources["RedText"], FontSize = 14, Margin = new Thickness(0, 8, 0, 0) });
            if (kind == PhotoKind.Truoc && t.Status == WorkTaskStatus.DangLam && StageNames.IsHiddenWork(t.Stage) && !photos.Any(p => p.Kind == PhotoKind.Truoc))
                group.Children.Add(new TextBlock { Text = "Việc ẩn (thi công thô) chưa có ảnh Trước khi lấp.", Foreground = (SolidColorBrush)Application.Current.Resources["RedText"], FontSize = 14, Margin = new Thickness(0, 8, 0, 0) });
            left.Children.Add(Card(group));
        }

        // 4. Vật tư (chỉ xem + đề xuất / báo thiếu, không sửa kho)
        var mat = new StackPanel();
        mat.Children.Add(new TextBlock { Text = "Vật tư", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
        var materials = svc.ListMaterials(t.Id);
        if (materials.Count == 0)
            mat.Children.Add(new TextBlock { Text = "Chưa gắn vật tư cho việc này.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 8) });
        foreach (var m in materials)
        {
            // P-6 (V1.2): số lượng không thập phân thừa — số nguyên thì không hiện .0.
            var matLine = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            matLine.Children.Add(new TextBlock { Text = $"{m.Name} x{FormatQty(m.Quantity)} {m.Unit} — {MaterialStatusNames.NameOf(m.Status)}", FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
            // V1.3-6: mỗi dòng đề xuất trạng thái Thiếu có thêm nút phụ "Kiểm tra kho" →
            // sang S8 đã lọc đúng vật tư đó (tìm theo tên). Không sửa kho từ S3.
            // V2-15 (T5, I10): CompactButton 32px (không đội chiều cao dòng).
            if (m.Status == MaterialStatus.Thieu)
            {
                var checkBtn = new Button { Content = "Kiểm tra kho", Style = (Style)Application.Current.Resources["CompactButton"], Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                checkBtn.Click += (_, _) => AppState.Main.ShowInventory(m.Name, t.Id);
                matLine.Children.Add(checkBtn);
            }
            mat.Children.Add(matLine);
        }
        var matRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        var matName = new TextBox { Width = 220, Margin = new Thickness(0, 0, 12, 0) };
        var matQty = new TextBox { Width = 80, Text = "1", Margin = new Thickness(0, 0, 12, 0) };
        matRow.Children.Add(matName); matRow.Children.Add(matQty);
        // §A7: lưu lỗi → "Không lưu được." + giữ dữ liệu đã nhập (không Refresh).
        matRow.Children.Add(ViewHelper.ActionButton("Báo thiếu vật tư", () =>
        {
            try
            {
                svc.ReportMaterial(t.Id, matName.Text, double.TryParse(matQty.Text, out var q) ? q : 1, "", shortage: true);
                AppState.MarkSaved(); Refresh();
            }
            catch (Exception ex) { MessageBox.Show("Không lưu được. " + ex.Message, "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }));
        mat.Children.Add(matRow);
        right.Children.Add(Card(mat));

        // 5. Nghiệm thu (chỉ hiện khi Chờ nghiệm thu hoặc đã nghiệm thu)
        if (t.Status is WorkTaskStatus.ChoNghiemThu or WorkTaskStatus.HoanThanh)
        {
            var ap = new StackPanel();
            ap.Children.Add(new TextBlock { Text = "Nghiệm thu", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
            foreach (var a in svc.ListApprovals(t.Id))
                ap.Children.Add(new TextBlock { Text = $"{(a.Approved ? "Duyệt" : "Trả lại sửa")} — {svc.UserName(a.ApproverId)} · {a.DecidedAtUtc:dd/MM/yyyy HH:mm}" + (string.IsNullOrWhiteSpace(a.Reason) ? "" : $" · Lý do: {a.Reason}"), FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
            // V2-7: nhóm "Khách hàng xác nhận" — quản lý bấm cùng khách tại hiện trường
            // (khách không có tài khoản app, không tự bấm trên Web). Tên + SĐT mặc định lấy
            // từ báo giá/dự án, sửa được tay. 1 việc 1 biên bản — ghi lại thì cập nhật bản cũ.
            var quote = AppState.Quotes?.GetQuoteByProjectId(t.ProjectId);
            var acc = svc.GetAcceptance(t.Id);
            var custName = acc?.CustomerName ?? quote?.CustomerName ?? svc.GetProject(t.ProjectId)?.Customer ?? "";
            var custPhone = acc?.CustomerPhone ?? quote?.CustomerPhone ?? "";
            ap.Children.Add(new TextBlock { Text = "Khách hàng xác nhận", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 12, 0, 8) });
            ap.Children.Add(new TextBlock { Text = "Tên khách hàng:", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
            var accNameBox = new TextBox { Text = custName, Margin = new Thickness(0, 0, 0, 8) };
            ap.Children.Add(accNameBox);
            ap.Children.Add(new TextBlock { Text = "Số điện thoại:", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
            var accPhoneBox = new TextBox { Text = custPhone, Margin = new Thickness(0, 0, 0, 8) };
            ap.Children.Add(accPhoneBox);
            if (acc is not null)
            {
                ap.Children.Add(new TextBlock
                {
                    Text = $"Đã xác nhận: {acc.CustomerName} lúc {acc.ConfirmedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm} — quản lý {svc.UserName(acc.ConfirmedByManagerId)} ghi nhận cùng khách tại hiện trường.",
                    FontSize = 14,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 8)
                });
                ap.Children.Add(ViewHelper.ActionButton("Xuất biên bản nghiệm thu (PDF)", () => ExportAcceptancePdf(t, acc)));
            }
            else if (t.Status == WorkTaskStatus.ChoNghiemThu && svc.CurrentUser.Role != Role.Tho)
            {
                ap.Children.Add(ViewHelper.ActionButton("Khách đã xác nhận", () => ViewHelper.Run(() =>
                {
                    svc.RecordAcceptance(t.Id, accNameBox.Text, accPhoneBox.Text);
                    AppState.MarkSaved(); Refresh();
                }), primary: true));
            }
            else
            {
                ap.Children.Add(new TextBlock { Text = "Chưa ghi nhận khách xác nhận.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
            }
            if (t.Status == WorkTaskStatus.ChoNghiemThu)
            {
                var reasonBox = new TextBox { Margin = new Thickness(0, 8, 0, 8) };
                ap.Children.Add(new TextBlock { Text = "Lý do (bắt buộc khi trả lại sửa):", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
                ap.Children.Add(reasonBox);
                var ret = ViewHelper.ActionButton("Trả lại sửa", () => ViewHelper.Run(() =>
                {
                    svc.DecideApproval(t.Id, approved: false, reasonBox.Text);
                    AppState.MarkSaved(); AppState.Main.RefreshAll();
                }));
                ap.Children.Add(ret);
            }
            right.Children.Add(Card(ap));
        }

        // 6. Lịch sử
        var hist = new StackPanel();
        hist.Children.Add(new TextBlock { Text = "Lịch sử", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
        foreach (var h in svc.ListHistory(t.Id, 50))
            hist.Children.Add(new TextBlock { Text = $"{h.AtUtc:dd/MM/yyyy HH:mm} · {svc.UserName(h.UserId)} — {h.Action} {h.Detail}", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4), TextWrapping = TextWrapping.Wrap });
        right.Children.Add(Card(hist));
    }

    /// <summary>V2-15 (§D4): chip trọng số "×N" (13px TextSub) — bấm mở menu chọn 1–5,
    /// chỉ hiện khi Weight &gt; 1 (mặc định 1 không hiện chip, giao diện không đổi).</summary>
    private Button WeightChip(ChecklistItem item)
    {
        var chip = new Button
        {
            Content = "×" + item.Weight,
            FontSize = 13,
            Height = 24,
            Padding = new Thickness(8, 0, 8, 0),
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            Style = (Style)Application.Current.Resources["CompactButton"]
        };
        var menu = new ContextMenu();
        for (var w = 1; w <= 5; w++)
        {
            var weight = w;
            var mi = new MenuItem { Header = "Trọng số " + weight, IsCheckable = true, IsChecked = weight == item.Weight };
            mi.Click += (_, _) => ViewHelper.Run(() => { AppState.Tasks.SetChecklistWeight(item.Id, weight); AppState.MarkSaved(); Refresh(); });
            menu.Items.Add(mi);
        }
        chip.ContextMenu = menu;
        chip.Click += (_, _) => { menu.PlacementTarget = chip; menu.IsOpen = true; };
        return chip;
    }

    private static Border Card(StackPanel inner) => new()
    {
        Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
        BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(16),
        Margin = new Thickness(0, 0, 0, 16),
        Child = inner
    };

    /// <summary>V2-7: xuất biên bản nghiệm thu PDF (viết tay theo pattern DashboardPdfWriter).
    /// Có giá trị làm bằng chứng theo Luật Giao dịch điện tử 2023 (Điều 8, 11); không GPS/ID
    /// thiết bị, không chữ ký gõ tên/ảnh dán. Ảnh liệt kê theo tên/loại/giờ (PDF không nhúng được ảnh).</summary>
    private static void ExportAcceptancePdf(WorkTask t, Acceptance acc)
    {
        var dlg = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = $"bien-ban-nghiem-thu-{t.Code}.pdf" };
        if (dlg.ShowDialog() != true) return;
        ViewHelper.Run(() =>
        {
            var svc = AppState.Tasks;
            var project = svc.GetProject(t.ProjectId)!;
            File.WriteAllBytes(dlg.FileName, AcceptancePdfWriter.Build(project, t, svc.ListChecklist(t.Id), svc.ListPhotos(t.Id),
                acc, svc.UserName(acc.ConfirmedByManagerId), DateTime.Now));
            MessageBox.Show("Đã xuất biên bản nghiệm thu ra:\n" + dlg.FileName, "Nghiệm thu", MessageBoxButton.OK, MessageBoxImage.Information);
        });
    }

    private static StackPanel Section(string title, IEnumerable<string> lines)
    {
        var s = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
        s.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
        foreach (var l in lines.Where(x => !string.IsNullOrWhiteSpace(x)))
            s.Children.Add(new TextBlock { Text = l, FontSize = 14, Margin = new Thickness(0, 0, 0, 4), TextWrapping = TextWrapping.Wrap });
        return s;
    }

    private void Primary_Click(object sender, RoutedEventArgs e)
    {
        if (_task is null) return;
        var t = _task;
        var svc = AppState.Tasks;
        ViewHelper.Run(() =>
        {
            switch (t.Status)
            {
                case WorkTaskStatus.Moi: svc.StartTask(t.Id); break;
                case WorkTaskStatus.DangLam:
                    {
                        var reason = svc.SubmitApprovalBlockReason(t.Id);
                        if (reason is not null) { MessageBox.Show(reason, "Chưa gửi được nghiệm thu", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
                        svc.SubmitForApproval(t.Id);
                        break;
                    }
                case WorkTaskStatus.ChoNghiemThu: svc.DecideApproval(t.Id, approved: true, reason: ""); break;
                case WorkTaskStatus.HoanThanh: svc.ReopenTask(t.Id); break;
            }
            AppState.MarkSaved();
            AppState.Main.RefreshAll();
        });
    }
}
