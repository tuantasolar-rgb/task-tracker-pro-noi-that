using System;
using System.IO;
using System.Linq;
using System.Windows;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf;

/// <summary>
/// R3 — Composition root: mở AppDb → <see cref="AppState.Initialize"/> (NƠI DUY NHẤT
/// gán AppState.Tasks) → áp theme v3 (Sáng mặc định, Tối tùy chọn — S6) → khởi động
/// Web thợ (HttpListener 8080, lỗi thì app vẫn mở, S6 hiện "dừng") → mở MainWindow.
/// --selfcheck dùng cho pipeline đóng gói: mở DB thật + ghi log, không mở cửa sổ.
/// Launcher bọc lỗi: mọi exception lúc khởi động ghi log + MessageBox, không chết im
/// (bài học AGENTS.md).
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            // Vong 6 — trace khoi dong (chan doan ket step 15): ghi ngay khi vao
            // OnStartup, TRUOC khi kiem co --selfcheck, de log CI sau phan biet duoc
            // "chua toi OnStartup" / "khong co --selfcheck" / "ket trong RunSelfCheck".
            // Best-effort: ghi loi cung khong anh huong duong chay that.
            TraceStartup("OnStartup args=[" + string.Join(" ", e.Args) + "]");
            if (e.Args.Contains("--selfcheck", StringComparer.OrdinalIgnoreCase))
            {
                RunSelfCheckAndExit();
                return;
            }

            AppPaths.Ensure();
            var db = new AppDb(AppPaths.DbPath);
            AppState.Initialize(db);
            ApplyTheme(db);
            var web = StartWeb(db);
            var main = new MainWindow(db, AppState.Tasks!, web);
            main.Show();
            base.OnStartup(e);
        }
        catch (Exception ex)
        {
            LogStartupError(ex.ToString());
            MessageBox.Show(
                "Khong khoi dong duoc Task Tracker Pro 3.0.0." + Environment.NewLine
                + ex.GetType().Name + ": " + ex.Message + Environment.NewLine
                + "Xem %TEMP%\\ttpro_startup_error.log de biet chi tiet.",
                "Task Tracker Pro - Loi khoi dong",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private static void ApplyTheme(AppDb db)
    {
        var theme = ThemeSettings.GetTheme(db);
        var themeFile = theme == ThemeSettings.Dark ? "Themes/DarkTheme.xaml" : "Themes/LightTheme.xaml";
        Current.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri(themeFile, UriKind.Relative),
        });
        Current.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("Themes/Controls.xaml", UriKind.Relative),
        });
    }

    /// <summary>Khởi động Web thợ — lỗi (VD cổng 8080 đã có app khác giữ) thì ghi log
    /// riêng và app vẫn mở; S6 hiện trạng thái "dừng" theo <see cref="WebApi.IsRunning"/>.</summary>
    private static WebApi? StartWeb(AppDb db)
    {
        var web = new WebApi(db, AppState.Tasks!, AppPaths.WebRoot);
        try
        {
            web.Start();
            return web;
        }
        catch (Exception ex)
        {
            try
            {
                File.WriteAllText(
                    Path.Combine(Path.GetTempPath(), "ttpro_web_error.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " Web thợ không khởi động được: " + ex + Environment.NewLine);
            }
            catch
            {
                // Ghi log lỗi cũng thất bại thì app vẫn mở, S6 hiện "dừng".
            }
            return web;
        }
    }

    /// <summary>Self-check headless cho bộ cài: mở DB, ghi log, thoát mã 0/1.
    /// KHÔNG dùng Shutdown() ở đường này: Shutdown() gọi trong OnStartup (trước
    /// khi dispatcher chạy, chưa gọi base.OnStartup) có thể không thoát tiến
    /// trình thật — run 48322294399 kẹt step 15 vì TaskTrackerPro.exe (pid 7380)
    /// vẫn sống sau selfcheck (GitHub ghi "Terminate orphan process" lúc dọn
    /// dẹp). Dùng Environment.Exit để thoát chắc chắn, không phụ thuộc
    /// dispatcher. KHÔNG hiện MessageBox ở đường này: trên CI không có người
    /// bấm OK, MessageBox modal trong khối catch của OnStartup sẽ treo vĩnh
    /// viễn; lỗi ghi vào ttpro_selfcheck.log + ttpro_startup_error.log để
    /// step 15 in ra khi chẩn đoán.</summary>
    private static void RunSelfCheckAndExit()
    {
        try
        {
            TraceStartup("RunSelfCheckAndExit enter");
            RunSelfCheck();
            TraceStartup("RunSelfCheck OK, exiting 0");
            Environment.Exit(0);
        }
        catch (Exception ex)
        {
            try
            {
                File.WriteAllText(
                    Path.Combine(Path.GetTempPath(), "ttpro_selfcheck.log"),
                    "SELFCHECK FAIL: " + ex.GetType().FullName + ": " + ex.Message
                    + Environment.NewLine + ex.ToString() + Environment.NewLine);
            }
            catch
            {
                // Ghi log selfcheck cũng thất bại thì vẫn phải thoát mã 1, không treo.
            }
            LogStartupError("Self-check thất bại: " + ex);
            TraceStartup("RunSelfCheck FAIL, exiting 1: " + ex.GetType().FullName + ": " + ex.Message);
            Environment.Exit(1);
        }
    }

    /// <summary>Vong 6 — trace khoi dong best-effort ra %TEMP%\ttpro_startup_trace.log
    /// (append, khong bao gio nem): workflow step 15 in log nay trong nhanh timeout
    /// de phan biet 3 truong hop ket (xem HANDOFF-viec-112-sua-ket-step-15-vong-6.md).
    /// Ghi moi lan mo app (1 dong/lan) — file nam trong %TEMP%, Windows don dep
    /// dinh ky, khong anh huong duong chay that.</summary>
    private static void TraceStartup(string text)
    {
        try
        {
            File.AppendAllText(
                Path.Combine(Path.GetTempPath(), "ttpro_startup_trace.log"),
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + text + Environment.NewLine);
        }
        catch
        {
            // Ghi trace that bai thi bo qua — khong anh huong duong chay that.
        }
    }

    private static void RunSelfCheck()
    {
        using var db = new AppDb(AppPaths.DbPath);
        AppState.Initialize(db);
        string log = Path.Combine(Path.GetTempPath(), "ttpro_selfcheck.log");
        File.WriteAllText(log,
            "SELFCHECK OK - " + AppInfo.ProductName + " " + AppInfo.Version
            + " - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine);
    }

    private static void LogStartupError(string text)
    {
        try
        {
            File.WriteAllText(
                Path.Combine(Path.GetTempPath(), "ttpro_startup_error.log"),
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + text + Environment.NewLine);
        }
        catch
        {
            // Ghi log lỗi cũng thất bại thì vẫn phải báo cho người dùng, không im lặng.
        }
    }
}
