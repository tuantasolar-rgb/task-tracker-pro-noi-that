// S6 — Cài đặt & Sao lưu: chung / giao diện (theme) / thông tin công ty /
// người dùng & quyền / dữ liệu mẫu / sao lưu. P3 đã xóa (J14, V2-15 T5).
// Không có cửa hàng, gói Pro, đăng nhập cloud, đồng bộ cloud ở V1.

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class SettingsView : UserControl, IRefreshable
{
    // V1.1: nhóm Dữ liệu mẫu (chỉ Admin thấy). Expander giữ lại để banner "Xóa dữ liệu mẫu" nhảy tới được.
    private Expander? _sampleExpander;
    private bool _sampleCreating;
    private bool _sampleCreateCancelled;

    public SettingsView() => InitializeComponent();

    /// <summary>V1.1: mở màn Cài đặt tại nhóm Dữ liệu mẫu (gọi từ banner toàn app).</summary>
    public void FocusSampleGroup()
    {
        Refresh();
        if (_sampleExpander is null) return; // người dùng hiện tại không phải Admin — không có nhóm mẫu
        _sampleExpander.IsExpanded = true;
        _sampleExpander.BringIntoView();
    }

    public void Refresh()
    {
        var svc = AppState.Tasks;
        var s = svc.Settings;
        Body.Children.Clear();

        // 1. Chung
        var general = new StackPanel();
        general.Children.Add(GroupTitle("Chung"));
        general.Children.Add(Info($"Thư mục dữ liệu: {AppPaths.BaseDir}"));
        general.Children.Add(Info($"Thư mục lưu ảnh (file ngoài DB): {s.PhotoFolder}"));
        general.Children.Add(Info("Ngôn ngữ giao diện: tiếng Việt (mặc định, V1 chỉ tiếng Việt)."));
        general.Children.Add(Info($"Ảnh nén tối đa: {s.MaxPhotoBytes / 1024} KB/ảnh (đã chốt ~500KB–1MB). Cảnh báo tổng ảnh/dự án khi vượt {s.ProjectPhotoWarnBytes / 1024 / 1024} MB."));
        general.Children.Add(Info($"Nhắc sao lưu khi chưa sao lưu {s.BackupWarnDays} ngày. Lần sao lưu cuối: " +
            (s.LastBackupAtUtc is null ? "chưa sao lưu lần nào" : s.LastBackupAtUtc.Value.ToString("dd/MM/yyyy HH:mm") + " UTC")));
        // V2-15 (T5, §B2): thông tin Web thợ chuyển từ sidebar vào S6 (chỉ đọc).
        // F5 (việc 104): đúng chữ spec — "Web thợ (LAN): http://localhost:8080 — đang chạy/dừng"
        // theo trạng thái thật của listener (WebApi.IsRunning).
        general.Children.Add(new TextBlock { Text = $"Web thợ (LAN): http://localhost:8080 — {(AppState.Web.IsRunning ? "đang chạy" : "dừng")}", FontSize = 13, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4), TextWrapping = TextWrapping.Wrap });
        // V2-15 T10 (§D5): ngưỡng tải Workload (S2) — nhóm "Chung" (quyết Giám đốc).
        // Mặc định 3 việc/ngày; ô vượt ngưỡng nền vàng, vượt 1,5× ngưỡng nền đỏ.
        general.Children.Add(Info("Ngưỡng tải Workload (S2): số việc đang làm tối đa mỗi ngày của 1 người."));
        var thresholdRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        var thresholdBox = new TextBox { Text = s.WorkloadDailyThreshold.ToString(), Width = 80, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        thresholdRow.Children.Add(thresholdBox);
        thresholdRow.Children.Add(new TextBlock { Text = "việc/ngày", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) });
        thresholdRow.Children.Add(ViewHelper.ActionButton("Lưu ngưỡng tải", () => ViewHelper.Run(() =>
        {
            if (!int.TryParse(thresholdBox.Text.Trim(), out var v) || v < 1 || v > 99)
                throw new RuleException("Ngưỡng tải phải là số nguyên từ 1 đến 99.");
            s.WorkloadDailyThreshold = v;
            svc.SaveSettings(s);
            AppState.MarkSaved();
            MessageBox.Show($"Đã lưu ngưỡng tải: {v} việc/ngày.", "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
            Refresh();
        })));
        general.Children.Add(thresholdRow);
        Body.Children.Add(Card(general));

        // 1b. V2-15 (T5): Giao diện — chọn theme Sáng/Tối (Q1: mặc định Sáng,
        // áp dụng khi khởi động lại app) + 2 thẻ xem trước nhỏ (1 sáng + 1 tối).
        var uiGroup = new StackPanel();
        uiGroup.Children.Add(GroupTitle("Giao diện"));
        var themeNow = ThemeSettings.GetTheme(AppState.Db);
        var lightRadio = new RadioButton { Content = "Sáng", FontSize = 14, GroupName = "Theme", Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
        var darkRadio = new RadioButton { Content = "Tối", FontSize = 14, GroupName = "Theme", VerticalAlignment = VerticalAlignment.Center };
        lightRadio.IsChecked = themeNow == ThemeSettings.Light;
        darkRadio.IsChecked = themeNow == ThemeSettings.Dark;
        lightRadio.Checked += (_, _) => { ThemeSettings.SetTheme(AppState.Db, ThemeSettings.Light); AppState.MarkSaved(); };
        darkRadio.Checked += (_, _) => { ThemeSettings.SetTheme(AppState.Db, ThemeSettings.Dark); AppState.MarkSaved(); };
        var themeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        themeRow.Children.Add(lightRadio);
        themeRow.Children.Add(darkRadio);
        uiGroup.Children.Add(themeRow);
        uiGroup.Children.Add(new TextBlock { Text = "Đổi theme áp dụng khi khởi động lại app.", FontSize = 13, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 12), TextWrapping = TextWrapping.Wrap });
        var previews = new StackPanel { Orientation = Orientation.Horizontal };
        var lightPreview = ThemePreviewCard("Sáng", isDark: false);
        var darkPreview = ThemePreviewCard("Tối", isDark: true);
        lightPreview.MouseLeftButtonUp += (_, _) => lightRadio.IsChecked = true;
        darkPreview.MouseLeftButtonUp += (_, _) => darkRadio.IsChecked = true;
        previews.Children.Add(lightPreview);
        previews.Children.Add(darkPreview);
        uiGroup.Children.Add(previews);
        Body.Children.Add(Card(uiGroup));

        // 1c. V2: Thông tin công ty — in đầu báo giá/hợp đồng khi xuất PDF.
        // Trống thì PDF hiện "Chưa nhập thông tin công ty — vào Cài đặt", không tự bịa.
        var company = new StackPanel();
        company.Children.Add(GroupTitle("Thông tin công ty"));
        company.Children.Add(Info("In ở đầu báo giá/hợp đồng khi xuất PDF/Excel. Để trống thì PDF hiện câu “Chưa nhập thông tin công ty — vào Cài đặt”."));
        var companyNameBox = new TextBox { Text = s.CompanyName, Margin = new Thickness(0, 8, 0, 4) };
        var companyAddressBox = new TextBox { Text = s.CompanyAddress, Margin = new Thickness(0, 0, 0, 4) };
        var companyContactBox = new TextBox { Text = s.CompanyContact, Margin = new Thickness(0, 0, 0, 8) };
        company.Children.Add(new TextBlock { Text = "Tên công ty:", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
        company.Children.Add(companyNameBox);
        company.Children.Add(new TextBlock { Text = "Địa chỉ:", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
        company.Children.Add(companyAddressBox);
        company.Children.Add(new TextBlock { Text = "Liên hệ (điện thoại/email):", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
        company.Children.Add(companyContactBox);
        company.Children.Add(ViewHelper.ActionButton("Lưu thông tin công ty", () => ViewHelper.Run(() =>
        {
            s.CompanyName = companyNameBox.Text.Trim();
            s.CompanyAddress = companyAddressBox.Text.Trim();
            s.CompanyContact = companyContactBox.Text.Trim();
            svc.SaveSettings(s);
            AppState.MarkSaved();
            MessageBox.Show("Đã lưu thông tin công ty.", "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
            Refresh();
        })));
        Body.Children.Add(Card(company));

        // 2. Người dùng & quyền
        var users = new StackPanel();
        users.Children.Add(GroupTitle("Người dùng & quyền"));
        users.Children.Add(Info("Quyền tối thiểu: ai cũng xem được việc của mình; chỉ người giao / quản lý mới giao/sửa việc của người khác; người nhận tự bắt đầu/hoàn thành việc của mình; chỉ Giám sát/Quản lý được nghiệm thu."));
        foreach (var u in svc.ListUsers(activeOnly: false))
            users.Children.Add(Info($"• {u.Name} — {RoleNames.NameOf(u.Role)} — {(u.IsActive ? "đang hoạt động" : "đã khóa")}"));
        var addRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        var nameBox = new TextBox { Width = 240, Margin = new Thickness(0, 0, 12, 0) };
        var roleBox = new ComboBox { Width = 140, Margin = new Thickness(0, 0, 12, 0) };
        foreach (var r in Enum.GetValues<Role>()) roleBox.Items.Add(new ComboBoxItem { Content = RoleNames.NameOf(r), Tag = r });
        roleBox.SelectedIndex = 2;
        addRow.Children.Add(nameBox); addRow.Children.Add(roleBox);
        addRow.Children.Add(ViewHelper.ActionButton("Thêm người", () => ViewHelper.Run(() =>
        {
            svc.AddUser(nameBox.Text, (Role)((ComboBoxItem)roleBox.SelectedItem).Tag!);
            AppState.MarkSaved(); AppState.Main.RefreshAll();
        })));
        users.Children.Add(addRow);
        Body.Children.Add(Card(users));

        // 3. V1.1: Dữ liệu mẫu — chỉ Admin (Quản lý) thấy. Tạo/xóa duy nhất trên desktop WPF.
        if (svc.CurrentUser.Role == Role.QuanLy)
            Body.Children.Add(BuildSampleGroup());

        // 4. Sao lưu / khôi phục
        var backup = new StackPanel();
        backup.Children.Add(GroupTitle("Sao lưu / Khôi phục"));
        backup.Children.Add(Info("Sao lưu copy file DB + ghi rõ ngày giờ. Khôi phục sẽ GHI ĐÈ dữ liệu hiện tại — hỏi xác nhận trước."));
        var restoreBtn = ViewHelper.ActionButton("Khôi phục từ file sao lưu", () =>
        {
            if (MessageBox.Show("Khôi phục sẽ ghi đè toàn bộ dữ liệu hiện tại. Tiếp tục?", "Khôi phục", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            var dlg = new OpenFileDialog { Filter = "Sao lưu Task Tracker (*.db)|*.db" };
            if (dlg.ShowDialog() != true) return;
            ViewHelper.Run(() =>
            {
                // F1: checkpoint WAL vào file .db chính TRƯỚC khi đóng, rồi xóa file -wal/-shm cũ
                // (dữ liệu mới nằm trong WAL — copy đè mỗi file .db khi -wal cũ còn đó sẽ mất dữ liệu).
                AppState.Db.WalCheckpoint();
                AppState.Db.Dispose();
                foreach (var suffix in new[] { "-wal", "-shm" })
                {
                    var f = AppPaths.DbPath + suffix;
                    if (File.Exists(f)) File.Delete(f);
                }
                File.Copy(dlg.FileName, AppPaths.DbPath, overwrite: true);
                MessageBox.Show("Đã khôi phục. Khởi động lại app để dùng dữ liệu đã khôi phục.", "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Information);
                Application.Current.Shutdown();
            });
        });
        backup.Children.Add(restoreBtn);
        Body.Children.Add(Card(backup));
    }

    // ---------- V1.1: nhóm Dữ liệu mẫu ----------

    private Border BuildSampleGroup()
    {
        var svc = AppState.Tasks;
        var samples = AppState.Samples;
        var batch = samples.GetActiveBatch();
        var inner = new StackPanel();
        var expander = new Expander
        {
            Header = new TextBlock { Text = "Dữ liệu mẫu", FontSize = 16, FontWeight = FontWeights.Bold },
            IsExpanded = batch is not null
        };
        _sampleExpander = expander;
        var body = new StackPanel();
        expander.Content = body;
        inner.Children.Add(expander);

        if (batch is null)
        {
            // Trạng thái A: chưa có đợt — giải thích + bảng "Sẽ tạo" + nút tạo duy nhất.
            body.Children.Add(Info("Tạo dữ liệu mẫu để kiểm tra giao diện và luồng làm việc: 2 dự án, 12 việc đủ mọi trạng thái, vật tư và ảnh mẫu. Mọi dòng mẫu đều có tiền tố [MẪU] và huy hiệu MẪU, xóa sạch trong 1 lần khi test xong."));
            var lastDeleted = samples.ListBatches().FirstOrDefault(b => b.Status == SampleBatchStatus.Deleted);
            if (lastDeleted is not null)
                body.Children.Add(Info($"Đợt mẫu gần nhất đã xóa: {lastDeleted.Code} — xóa lúc {lastDeleted.DeletedAtUtc?.ToLocalTime():dd/MM/yyyy HH:mm}, {lastDeleted.DeletedCount} dòng."));
            body.Children.Add(CountsTable("Sẽ tạo", new[]
            {
                "Dự án: 2", "Việc: 12 (Mới 2 · Đang làm 4 · Chờ nghiệm thu 2 · Hoàn thành 3 · Hủy 1)",
                "Vật tư: 4 (Đề xuất 2 · Đã duyệt 1 · Thiếu 1)", "Ảnh mẫu: 9 (Trước 3 · Trong 3 · Sau 3)",
                "Checklist: ~36 (3 bước/việc)", "Nghiệm thu: 4 (Duyệt 3 · Trả lại rồi gửi lại 1)"
            }));
            var createBtn = new Button
            {
                Content = "Tạo dữ liệu mẫu",
                Height = 48,
                Margin = new Thickness(0, 8, 0, 0),
                Style = (Style)Application.Current.Resources["PrimaryButton"]
            };
            createBtn.Click += (_, _) => CreateSample_Click();
            body.Children.Add(createBtn);
        }
        else
        {
            // Trạng thái B: đang có 1 đợt — dòng trạng thái + bảng "Đã tạo" + nút xóa duy nhất.
            body.Children.Add(new TextBlock
            {
                Text = $"Đợt {batch.Code} · tạo lúc {batch.CreatedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm} · người tạo: {svc.UserName(batch.CreatedById)} · {batch.RootCount} bản ghi · Đang bật",
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 4),
                TextWrapping = TextWrapping.Wrap
            });
            body.Children.Add(CountsTable("Đã tạo", new[]
            {
                "Dự án: 2", "Việc: 12 (Mới 2 · Đang làm 4 · Chờ nghiệm thu 2 · Hoàn thành 3 · Hủy 1)",
                "Vật tư: 4 (Đề xuất 2 · Đã duyệt 1 · Thiếu 1)", "Ảnh mẫu: 9 (Trước 3 · Trong 3 · Sau 3)",
                "Checklist: ~36 (3 bước/việc)", "Nghiệm thu: 4 (Duyệt 3 · Trả lại rồi gửi lại 1)"
            }));
            // J3g (V2-15 T5): nút xóa chỉ dùng DangerTextButton (đỏ chỉ cho xóa/hủy).
            var deleteBtn = new Button
            {
                Content = "Xóa toàn bộ dữ liệu mẫu",
                Height = 48,
                Margin = new Thickness(0, 8, 0, 0),
                Style = (Style)Application.Current.Resources["DangerTextButton"]
            };
            deleteBtn.Click += (_, _) => DeleteSample_Click(batch);
            body.Children.Add(deleteBtn);
            var viewBtn = ViewHelper.ActionButton("Xem việc hôm nay", () => AppState.Main.Show("Today"));
            viewBtn.Margin = new Thickness(0, 12, 0, 0);
            body.Children.Add(viewBtn);
        }
        return Card(inner);
    }

    private static StackPanel CountsTable(string title, IEnumerable<string> rows)
    {
        var table = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        table.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
        foreach (var r in rows)
            table.Children.Add(new TextBlock { Text = "• " + r, FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 2), TextWrapping = TextWrapping.Wrap });
        return table;
    }

    /// <summary>V1.1-5: tạo đợt mẫu — hộp xác nhận đúng chữ thiết kế, tạo nền (có tiến độ + Hủy), xong báo tóm tắt.</summary>
    private void CreateSample_Click()
    {
        if (_sampleCreating) return;
        if (MessageBox.Show("Tạo dữ liệu mẫu? Sẽ tạo 18 bản ghi mẫu (2 dự án, 12 việc, 4 vật tư, 9 ảnh mẫu, checklist kèm theo) với tên có tiền tố [MẪU]. Dữ liệu mẫu chỉ dùng để test, có thể xóa toàn bộ trong 1 lần. Dữ liệu thật (nếu có) không bị ảnh hưởng.",
                "Tạo dữ liệu mẫu", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _sampleCreating = true;
        _sampleCreateCancelled = false;
        AppState.Main.OnProgressCancel = () => _sampleCreateCancelled = true;
        AppState.Main.ShowProgress(true, "Đang tạo dữ liệu mẫu… 0%", 0);
        var admin = AppState.Tasks.CurrentUser;
        System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                var batch = AppState.Samples.CreateBatch(admin, pct =>
                {
                    if (_sampleCreateCancelled) throw new OperationCanceledException();
                    Dispatcher.Invoke(() => AppState.Main.ShowProgress(true, $"Đang tạo dữ liệu mẫu… {pct}%", pct));
                });
                Dispatcher.Invoke(() =>
                {
                    AppState.Main.OnProgressCancel = null;
                    AppState.Main.ShowProgress(false, "", 0);
                    _sampleCreating = false;
                    AppState.MarkSaved();
                    AppState.Main.RefreshAll();
                    MessageBox.Show($"Đã tạo đợt {batch.Code} — {batch.RootCount} bản ghi mẫu lúc {batch.CreatedAtUtc.ToLocalTime():HH:mm}.",
                        "Dữ liệu mẫu", MessageBoxButton.OK, MessageBoxImage.Information);
                });
            }
            catch (OperationCanceledException)
            {
                Dispatcher.Invoke(() =>
                {
                    AppState.Main.OnProgressCancel = null;
                    AppState.Main.ShowProgress(false, "", 0);
                    _sampleCreating = false;
                    MessageBox.Show("Đã hủy tạo dữ liệu mẫu — không tạo dòng nào.", "Dữ liệu mẫu", MessageBoxButton.OK, MessageBoxImage.Information);
                    Refresh();
                });
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    AppState.Main.OnProgressCancel = null;
                    AppState.Main.ShowProgress(false, "", 0);
                    _sampleCreating = false;
                    MessageBox.Show("Không tạo được dữ liệu mẫu: " + ex.Message, "Dữ liệu mẫu", MessageBoxButton.OK, MessageBoxImage.Error);
                    Refresh();
                });
            }
        });
    }

    /// <summary>V1.1-6: xóa đợt mẫu — kiểm tra nhiễm trước (dữ liệu thật gắn vào thì từ chối + liệt kê),
    /// hộp xác nhận đúng chữ thiết kế, xóa 1 transaction, giữ header đợt làm vết audit.</summary>
    private void DeleteSample_Click(SampleBatch batch)
    {
        if (MessageBox.Show($"Xóa toàn bộ dữ liệu mẫu của đợt {batch.Code} ({batch.RootCount} bản ghi)? Hành động này không thể hoàn tác. Dữ liệu thật không bị ảnh hưởng.",
                "Xóa dữ liệu mẫu", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        ViewHelper.Run(() =>
        {
            var blocks = AppState.Samples.CheckContamination(batch.Id);
            if (blocks.Count > 0)
            {
                MessageBox.Show("Không thể xóa dữ liệu mẫu vì còn dữ liệu thật gắn vào:\n" + string.Join("\n", blocks),
                    "Dữ liệu mẫu", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var deleted = AppState.Samples.DeleteBatch(AppState.Tasks.CurrentUser, batch.Id);
            AppState.MarkSaved();
            AppState.Main.RefreshAll();
            MessageBox.Show($"Đã xóa {deleted} dòng mẫu của đợt {batch.Code} lúc {DateTime.Now:HH:mm}. Dữ liệu thật không bị ảnh hưởng.",
                "Dữ liệu mẫu", MessageBoxButton.OK, MessageBoxImage.Information);
        });
    }

    /// <summary>V2-15 (T5): 1 thẻ xem trước theme — màu ghi cứng theo theme được xem trước
    /// (không dùng resource theme hiện tại, để thẻ Tối vẫn tối khi app đang Sáng).</summary>
    private static Border ThemePreviewCard(string name, bool isDark)
    {
        var titleColor = new SolidColorBrush(isDark ? Color.FromRgb(0xF9, 0xFA, 0xFB) : Color.FromRgb(0x11, 0x18, 0x27));
        var subColor = new SolidColorBrush(isDark ? Color.FromRgb(0x9C, 0xA3, 0xAF) : Color.FromRgb(0x6B, 0x72, 0x80));
        return new Border
        {
            Background = new SolidColorBrush(isDark ? Color.FromRgb(0x1E, 0x22, 0x2D) : Colors.White),
            BorderBrush = new SolidColorBrush(isDark ? Color.FromRgb(0x37, 0x41, 0x51) : Color.FromRgb(0xD1, 0xD5, 0xDB)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 12, 0),
            Width = 220,
            Cursor = System.Windows.Input.Cursors.Hand,
            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = name, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = titleColor },
                    new TextBlock { Text = "Lắp tủ bếp — TT-000001", FontSize = 14, Foreground = titleColor, Margin = new Thickness(0, 8, 0, 2), TextWrapping = TextWrapping.Wrap },
                    new TextBlock { Text = "Hạn 12/12/2026 · Checklist 75%", FontSize = 13, Foreground = subColor, TextWrapping = TextWrapping.Wrap }
                }
            }
        };
    }

    private static TextBlock GroupTitle(string t) => new() { Text = t, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) };
    // J6 (V2-15 T5): chữ thường 15px → 14px.
    private static TextBlock Info(string t) => new() { Text = t, FontSize = 14, Margin = new Thickness(0, 0, 0, 4), TextWrapping = TextWrapping.Wrap, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] };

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

    private void Backup_Click(object sender, RoutedEventArgs e)
    {
        ViewHelper.Run(() =>
        {
            var path = AppState.Tasks.BackupNow();
            AppState.MarkSaved();
            AppState.Main.RefreshSaveStatus();
            MessageBox.Show("Đã sao lưu vào:\n" + path, "Sao lưu", MessageBoxButton.OK, MessageBoxImage.Information);
            Refresh();
        });
    }
}
