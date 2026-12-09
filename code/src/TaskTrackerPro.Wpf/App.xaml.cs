using System;
using System.IO;
using System.Linq;
using System.Windows;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf;

/// <summary>
/// R0 — App skeleton: mở MainWindow skeleton, hoặc chạy --selfcheck (không mở cửa sổ).
/// --selfcheck dùng cho pipeline đóng gói: installer chạy app sau khi cài để chứng
/// minh app khởi động được; kết quả ghi vào %TEMP%\ttpro_selfcheck.log.
/// Launcher bọc lỗi: mọi exception lúc khởi động ghi log + MessageBox, không chết im
/// (bài học AGENTS.md — xem MainWindow + try/catch ở đây).
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            if (e.Args.Contains("--selfcheck", StringComparer.OrdinalIgnoreCase))
            {
                RunSelfCheck();
                Shutdown(0);
                return;
            }

            base.OnStartup(e);
        }
        catch (Exception ex)
        {
            try
            {
                File.WriteAllText(
                    Path.Combine(Path.GetTempPath(), "ttpro_startup_error.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + ex + Environment.NewLine);
            }
            catch
            {
                // Ghi log lỗi cũng thất bại thì vẫn phải báo cho người dùng, không im lặng.
            }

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

    private static void RunSelfCheck()
    {
        string log = Path.Combine(Path.GetTempPath(), "ttpro_selfcheck.log");
        File.WriteAllText(log,
            "SELFCHECK OK - " + AppInfo.ProductName + " " + AppInfo.Version
            + " - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine);
    }
}
