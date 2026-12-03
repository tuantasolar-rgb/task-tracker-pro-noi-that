// S6 — Cài đặt & Sao lưu: chung / người dùng & quyền / cầu nối P3 (chưa nối) / sao lưu.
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
    public SettingsView() => InitializeComponent();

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
        Body.Children.Add(Card(general));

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

        // 3. Cầu nối InteriorERP (P3) — chưa nối ở V1, ghi rõ, không hiện như đã nối.
        var bridge = new StackPanel();
        bridge.Children.Add(GroupTitle("Cầu nối InteriorERP (P3)"));
        bridge.Children.Add(Info("Trạng thái: Chưa nối — dùng độc lập. V1 chỉ xuất / nhập việc theo định dạng chung, không đồng bộ 2 chiều."));
        var bridgeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        bridgeRow.Children.Add(ViewHelper.ActionButton("Xuất việc (JSON cầu nối)", () =>
        {
            var dlg = new SaveFileDialog { Filter = "JSON (*.json)|*.json", FileName = "tasktracker-bridge-export.json" };
            if (dlg.ShowDialog() != true) return;
            var (items, _) = svc.ListTasks(new TaskFilter { PageSize = 1000 });
            BridgeExport.ExportTasks(svc, items, dlg.FileName);
            MessageBox.Show("Đã xuất " + items.Count + " việc ra:\n" + dlg.FileName, "Cầu nối P3", MessageBoxButton.OK, MessageBoxImage.Information);
        }));
        // F4: nhập việc từ file JSON cầu nối (trước đây chỉ có xuất).
        bridgeRow.Children.Add(ViewHelper.ActionButton("Nhập việc (JSON cầu nối)", () =>
        {
            var dlg = new OpenFileDialog { Filter = "JSON cầu nối (*.json)|*.json" };
            if (dlg.ShowDialog() != true) return;
            ViewHelper.Run(() =>
            {
                var (imported, skipped) = BridgeExport.ImportTasks(svc, dlg.FileName);
                AppState.MarkSaved();
                MessageBox.Show($"Đã nhập {imported} việc, bỏ qua {skipped} việc (đã có mã hoặc thiếu dữ liệu).", "Cầu nối P3", MessageBoxButton.OK, MessageBoxImage.Information);
                AppState.Main.RefreshAll();
            });
        }));
        bridge.Children.Add(bridgeRow);
        Body.Children.Add(Card(bridge));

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

    private static TextBlock GroupTitle(string t) => new() { Text = t, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) };
    private static TextBlock Info(string t) => new() { Text = t, FontSize = 15, Margin = new Thickness(0, 0, 0, 4), TextWrapping = TextWrapping.Wrap, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] };

    private static Border Card(StackPanel inner) => new()
    {
        Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
        BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
        BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
        Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 16), Child = inner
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
