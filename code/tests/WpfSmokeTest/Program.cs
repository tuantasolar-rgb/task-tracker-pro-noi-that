// R4 — WpfSmokeTest: khung chạy được trên Windows thật (CI runner hoặc máy thật).
// CHỈ BUILD TRÊN VM LINUX (WPF cần Windows — không chạy thật trên VM).
// Khung: watchdog 5 phút trong Main + chó canh MessageBox trên luồng riêng +
// Check() in START trước mỗi check (bài học việc 92, xem WpfDriver.cs).
// Check tracer bullet W1: app mở được + màn mở mặc định đúng vai trò — dùng
// PlaceholderView của R3, KHÔNG viết test màn cụ thể (test màn thuộc ticket màn).
// Cách thêm check mới (ticket sau): thêm 1 dòng gọi runner.Check trong
// RunChecks — check màn mới lái hộp thoại thì dùng WpfDriver (BeginInvoke /
// ClickClose + chờ Closed 10s), KHÔNG dùng CloseOpenWindows bắn-quên.
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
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
        Console.WriteLine("Task Tracker Pro 3.0.0 - WpfSmokeTest (R4)");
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
            AppState.Initialize(db);

            var app = new Application();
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

            var window = new MainWindow(db, AppState.Tasks!, null);
            window.Show();
            window.Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    try
                    {
                        RunChecks(window, runner);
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
                        app.Shutdown();
                    }
                }),
                DispatcherPriority.Background);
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

    private static void RunChecks(MainWindow window, CheckRunner runner)
    {
        runner.Check("W1 App mo duoc + man mo mac dinh dung vai tro (Quan ly -> Dashboard)", () =>
        {
            if (!window.IsVisible) return false;
            if (AppState.Tasks!.CurrentUser.Role != Role.QuanLy) return false;
            if (Navigation.DefaultScreenFor(Role.QuanLy) != Navigation.Dashboard) return false;
            var title = WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle");
            if (title is null || title.Text != "Dashboard") return false;
            var host = WpfDriver.FindNamed<ContentControl>(window, "ContentHost");
            return host?.Content is PlaceholderView;
        });
    }
}
