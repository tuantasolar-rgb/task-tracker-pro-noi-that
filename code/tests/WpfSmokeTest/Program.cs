// R4 + kiểm lại đợt 1 — WpfSmokeTest: khung chạy được trên Windows thật
// (CI runner hoặc máy thật). CHỈ BUILD TRÊN VM LINUX (WPF cần Windows —
// không chạy thật trên VM; check chạy thật trên runner sau khi push).
// Khung: watchdog 5 phút trong Main + chó canh MessageBox trên luồng riêng +
// Check() in START trước mỗi check (bài học việc 92, xem WpfDriver.cs).
// W1: app mở được + màn mở mặc định đúng vai trò (DashboardView thật từ R11).
// W2–W6 (UiChecks.cs, kiểm lại đợt 1 F-A2 theo kế hoạch 11/12/2026 đã duyệt):
// S6 gating theo vai trò + đổi UserPicker đọc live + CRUD qua nút bấm S6 +
// sao lưu/khôi phục mở hộp chọn file thật (R5) + app mở trên DB đã migrate có dữ liệu cũ.
// R5 (R5UiChecks.cs): S0/S1/S2 mở được + AddRoleDialog đủ 12 key +
// gating nút xóa đợt mẫu + lưu ngưỡng Workload qua UI.
// R6 (R6UiChecks.cs): S3 chi tiết việc + S5 tạo/sửa việc + F6-S3.
// R7 (R7UiChecks.cs): S15 Gantt (baseline + cờ Trễ 10pp + trạng thái trống).
// R8 (R8UiChecks.cs): N1 chuông + badge + panel 360px + "Mở" đi đúng màn +
// "Xem tất cả" mở S0 lọc attention + "Đánh dấu đã đọc" xóa badge.
// LUỒNG: check chạy trên luồng driver riêng (Task.Run), KHÔNG chạy trên luồng
// UI — driver bấm nút mở hộp con/MessageBox modal rồi chờ hộp đóng; chạy ngay
// trên luồng UI rồi tự chờ sẽ chặn dispatcher và deadlock. Mọi đọc/ghi control
// + DB trong check đều qua Dispatcher.Invoke về luồng UI (xem UiChecks.cs).
using System.IO;
using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class Program
{
    private static volatile bool _finished;

    [STAThread]
    public static int Main()
    {
        Console.WriteLine("Task Tracker Pro 3.0.0 - WpfSmokeTest (R4 + kiem lai dot 1 F-A2)");
        // Watchdog 5 phút: treo ở check nào thì thoát mã 2 thay vì kẹt mãi.
        var watchdog = new Thread(() =>
        {
            Thread.Sleep(TimeSpan.FromMinutes(5));
            if (!_finished)
            {
                Console.WriteLine("WATCHDOG: WpfSmokeTest qua 5 phut chua xong — thoat 2.");
                Environment.Exit(2);
            }
        })
        { IsBackground = true, Name = "WpfWatchdog" };
        watchdog.Start();

        var messageBoxWatchdog = new MessageBoxWatchdog();
        messageBoxWatchdog.Start();

        var dir = Path.Combine(Path.GetTempPath(), "ttpro-wpf-smoke");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".db");
        var runner = new CheckRunner();
        var runError = false;
        AppDb? db = null;
        try
        {
            db = new AppDb(path);
            AppState.ResetForTests();
            var tasks = AppState.InitializeForTests(db);
            // DB mới chỉ seed 1 người Quản lý — tạo sẵn Anh Thợ (vai trò Thợ, Id 2)
            // TRƯỚC khi dựng MainWindow để UserPicker có đủ người cho W2/W4.
            // Đây là dữ liệu chuẩn bị, không phải thao tác được kiểm (thêm người
            // qua UI được kiểm riêng ở W5).
            new UserService(db).Add(tasks.CurrentUser, "Anh Thợ", (long)Role.Tho);

            var app = new Application
            {
                // W6 mở cửa sổ thứ hai trên DB đã migrate rồi đóng cửa sổ đó —
                // không để đóng cửa sổ làm tắt app giữa chừng; Main tắt tường minh.
                ShutdownMode = ShutdownMode.OnExplicitShutdown,
            };
            // Pack URI dùng TÊN ASSEMBLY (TaskTrackerPro — xem TaskTrackerPro.Wpf.csproj
            // AssemblyName), không phải tên project/namespace (TaskTrackerPro.Wpf):
            // dùng sai tên gây FileNotFoundException trên CI Windows (run 48307703867,
            // step 9, Program.cs:57). App thật dùng URI tương đối nên không dính.
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/TaskTrackerPro;component/Themes/LightTheme.xaml", UriKind.Relative),
            });
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/TaskTrackerPro;component/Themes/Controls.xaml", UriKind.Relative),
            });

            var window = new MainWindow(db, tasks, null);
            window.Show();
            // Luồng driver riêng lái UI (xem ghi chú đầu file) — luồng UI chỉ chạy
            // dispatcher + các vòng modal của hộp thoại/MessageBox.
            _ = Task.Run(() =>
            {
                try
                {
                    RunChecks(window, runner, db, dir);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("FAIL: RunChecks (" + ex.GetType().Name + ": " + ex.Message + ")");
                    runError = true;
                }
                finally
                {
                    _finished = true;
                    messageBoxWatchdog.Stop();
                    window.Dispatcher.BeginInvoke(new Action(() => app.Shutdown()));
                }
            });
            app.Run(window);
        }
        finally
        {
            AppState.ResetForTests();
            db?.Dispose();
            foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" })
            {
                try
                {
                    var f = path + suffix;
                    if (File.Exists(f)) File.Delete(f);
                }
                catch
                {
                    // File tạm, OS dọn sau.
                }
            }
        }

        runner.Summary();
        return runner.Failed == 0 && !runError ? 0 : 1;
    }

    private static void RunChecks(MainWindow window, CheckRunner runner, AppDb db, string tempDir)
    {
        runner.Check("W1 App mo duoc + man mo mac dinh dung vai tro (Quan ly -> Dashboard)", () =>
            window.Dispatcher.Invoke(() =>
            {
                if (!window.IsVisible) return false;
                if (AppState.Tasks!.CurrentUser.Role != Role.QuanLy) return false;
                if (Navigation.DefaultScreenFor(Role.QuanLy) != Navigation.Dashboard) return false;
                var title = WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle");
                if (title is null || title.Text != "Dashboard") return false;
                var host = WpfDriver.FindNamed<ContentControl>(window, "ContentHost");
                return host?.Content is DashboardView;
            }));
        UiChecks.RunSettingsChecks(window, runner, db);
        R5UiChecks.RunR5Checks(window, runner, db);
        R6UiChecks.RunR6Checks(window, runner, db);
        R7UiChecks.RunR7Checks(window, runner, db);
        R8UiChecks.RunR8Checks(window, runner, db);
        R9UiChecks.RunR9Checks(window, runner, db);
        R10UiChecks.RunR10Checks(window, runner, db);
        R11UiChecks.RunR11Checks(window, runner, db);
        R13UiChecks.RunR13Checks(window, runner, db);
        R14UiChecks.RunR14Checks(window, runner, db);
        R16UiChecks.RunR16Checks(window, runner, db);
        R16SignDateChecks.RunR16SignDateChecks(window, runner, db); // Việc 139 (R16g): test khóa S14 giữ ngày ký qua refresh.
        R17UiChecks.RunR17Checks(window, runner, db);
        R12UiChecks.RunR12Checks(window, runner, db);
        R18UiChecks.RunR18Checks(window, runner, db);
        R15UiChecks.RunR15Checks(runner, tempDir);
        UiChecks.RunMigratedDbCheck(window, runner, tempDir);
    }
}
