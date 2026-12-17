using System;
using System.IO;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// STD-N10 (việc 128, vòng N10+L08) — 1 điểm bọc duy nhất cho mọi lệnh gọi
/// service từ view: bắt mọi Exception (SQLite/IO, không chỉ RuleException) →
/// hiện lỗi đỏ qua callback, không sập UI thread, không mất trạng thái form
/// đang sửa. Theo đúng chữ task: bắt Exception (cả lỗi lập trình cũng hiện
/// lỗi đỏ thay vì crash — đánh đổi đã ghi ở bàn giao).
/// Việc 129, bổ sung (d) — quyết Giám đốc lúc chấp nhận việc 128: Exception
/// KHÔNG phải RuleException phải được ghi log đầy đủ (message + stack trace)
/// rồi mới hiện đỏ, để lỗi lập trình không bị giấu; RuleException là lỗi
/// nghiệp vụ đã biết nên chỉ hiện đỏ, không ghi log. Log ghi theo đúng mẫu
/// append best-effort đã có trong codebase (App.TraceStartup,
/// MainWindow ttpro_notify_errors.log): %TEMP%\ttpro_view_errors.log.
/// Chỉ chứa logic thuần (không dùng kiểu WPF) để test xUnit chạy được trên VM
/// qua file liên kết trong TaskTrackerPro.Tests (xem ViewServiceCallTests).
/// </summary>
internal static class ViewServiceCall
{
    /// <summary>Tên file log lỗi không phải RuleException (nằm trong %TEMP%,
    /// Windows dọn dẹp định kỳ như các file ttpro_*.log khác).</summary>
    private const string LogFileName = "ttpro_view_errors.log";

    /// <summary>W6 (việc 130, bổ sung (d)): giới hạn file log trước khi xoay (1 MB).</summary>
    private const long MaxLogBytes = 1024 * 1024;

    /// <summary>Chạy <paramref name="action"/>; thành công trả true, lỗi →
    /// gọi <paramref name="showError"/> với message rồi trả false (không ném).</summary>
    public static bool Run(Action action, Action<string> showError)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception ex)
        {
            HandleError(ex, showError);
            return false;
        }
    }

    /// <summary>Như <see cref="Run(Action, Action{string})"/> nhưng trả kết quả
    /// của <paramref name="func"/> khi thành công, default khi lỗi.</summary>
    public static T? Run<T>(Func<T> func, Action<string> showError)
    {
        try
        {
            return func();
        }
        catch (Exception ex)
        {
            HandleError(ex, showError);
            return default;
        }
    }

    private static void HandleError(Exception ex, Action<string> showError)
    {
        if (ex is not RuleException)
            LogUnexpected(ex);
        showError(ex.Message);
    }

    /// <summary>Ghi 1 khối log best-effort: dòng thời gian + loại lỗi, rồi
    /// <see cref="Exception.ToString"/> (kiểu + message + stack trace đầy đủ).
    /// Ghi lỗi cũng thất bại thì bỏ qua — đường hiện đỏ vẫn chạy, app không sập.</summary>
    private static void LogUnexpected(Exception ex)
    {
        try
        {
            var path = Path.Combine(Path.GetTempPath(), LogFileName);
            RotateLogIfOversize(path);
            File.AppendAllText(
                path,
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                + " ViewServiceCall lỗi không phải RuleException:" + Environment.NewLine
                + ex + Environment.NewLine);
        }
        catch
        {
            // Ghi log lỗi cũng thất bại thì bỏ qua — đường hiện đỏ vẫn chạy.
        }
    }

    /// <summary>W6 (việc 130, bổ sung (d)): xoay file log theo kích thước — file đã
    /// &gt; 1 MB thì đổi tên thành .old (ghi đè file .old cũ nếu có) rồi viết mới,
    /// để log không phình vô hạn trong %TEMP%. Xoay lỗi thì bỏ qua, vẫn append
    /// như cũ — đường hiện đỏ không bị ảnh hưởng.</summary>
    private static void RotateLogIfOversize(string path)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length <= MaxLogBytes) return;
            File.Move(path, path + ".old", overwrite: true);
        }
        catch
        {
            // Xoay lỗi thì bỏ qua — đường append + hiện đỏ vẫn chạy.
        }
    }
}
