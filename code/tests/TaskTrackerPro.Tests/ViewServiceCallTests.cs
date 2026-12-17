// STD-N10 (việc 128, vòng N10+L08) — khóa helper ViewServiceCall (tầng view):
// mọi Exception từ service (RuleException, SQLite/IO, ...) đều hiện lỗi đỏ
// qua callback thay vì ném ra ngoài làm sập UI thread giữa thao tác.
// Helper là logic thuần (không dùng kiểu WPF) nên test xUnit chạy được trên VM
// qua file liên kết trong TaskTrackerPro.Tests.csproj.
// Test viết TRƯỚC code (đỏ): helper chưa tồn tại khi viết test này.
using System.IO;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf.Views;
using Xunit;

namespace TaskTrackerPro.Tests;

public sealed class ViewServiceCallTests
{
    [Fact]
    public void Run_ActionSucceeds_ReturnsTrue_AndShowsNothing()
    {
        var shown = new List<string>();
        var ran = false;
        var ok = ViewServiceCall.Run(() => { ran = true; }, shown.Add);
        Assert.True(ok);
        Assert.True(ran);
        Assert.Empty(shown);
    }

    [Fact]
    public void Run_RuleException_ShowsMessage_ReturnsFalse_WithoutThrowing()
    {
        var shown = new List<string>();
        var ok = ViewServiceCall.Run(
            () => throw new RuleException("Báo giá chưa có hạng mục nào."),
            shown.Add);
        Assert.False(ok);
        Assert.Single(shown);
        Assert.Equal("Báo giá chưa có hạng mục nào.", shown[0]);
    }

    [Fact]
    public void Run_UnexpectedException_ShowsMessage_ReturnsFalse_WithoutThrowing()
    {
        var shown = new List<string>();
        var ok = ViewServiceCall.Run(
            () => throw new IOException("Không đọc được file dữ liệu."),
            shown.Add);
        Assert.False(ok);
        Assert.Single(shown);
        Assert.Equal("Không đọc được file dữ liệu.", shown[0]);
    }

    [Fact]
    public void RunFunc_Success_ReturnsValue()
    {
        var shown = new List<string>();
        var value = ViewServiceCall.Run(() => "BG-001", shown.Add);
        Assert.Equal("BG-001", value);
        Assert.Empty(shown);
    }

    [Fact]
    public void RunFunc_Exception_ReturnsDefault_AndShowsMessage()
    {
        var shown = new List<string>();
        var value = ViewServiceCall.Run<string>(
            () => throw new InvalidOperationException("Lỗi kết nối CSDL."),
            shown.Add);
        Assert.Null(value);
        Assert.Single(shown);
        Assert.Equal("Lỗi kết nối CSDL.", shown[0]);
    }

    // Vòng G-LOG (việc 129, bổ sung (d) — quyết Giám đốc lúc chấp nhận việc 128):
    // Exception KHÔNG phải RuleException phải được ghi log đầy đủ (message +
    // stack) rồi mới hiện đỏ như cũ; RuleException là lỗi nghiệp vụ đã biết
    // nên không ghi log stack. File log: %TEMP%\ttpro_view_errors.log, theo
    // đúng mẫu append best-effort đã có trong codebase (App.TraceStartup,
    // MainWindow ttpro_notify_errors.log).
    private static string LogPath =>
        Path.Combine(Path.GetTempPath(), "ttpro_view_errors.log");

    [Fact]
    public void Run_UnexpectedException_LogsMessageAndStack_ReturnsFalse()
    {
        if (File.Exists(LogPath)) File.Delete(LogPath);
        var shown = new List<string>();
        var ok = ViewServiceCall.Run(
            () => throw new InvalidOperationException("Lỗi kết nối CSDL — vòng G-LOG."),
            shown.Add);
        Assert.False(ok);
        Assert.Single(shown);
        Assert.Equal("Lỗi kết nối CSDL — vòng G-LOG.", shown[0]);
        Assert.True(File.Exists(LogPath));
        var log = File.ReadAllText(LogPath);
        Assert.Contains("Lỗi kết nối CSDL — vòng G-LOG.", log);
        Assert.Contains("System.InvalidOperationException", log);
        Assert.Contains("ViewServiceCallTests", log);
    }

    [Fact]
    public void RunFunc_UnexpectedException_LogsMessageAndStack_ReturnsDefault()
    {
        if (File.Exists(LogPath)) File.Delete(LogPath);
        var shown = new List<string>();
        var value = ViewServiceCall.Run<string>(
            () => throw new InvalidOperationException("Lỗi đọc file — vòng G-LOG."),
            shown.Add);
        Assert.Null(value);
        Assert.Single(shown);
        Assert.Equal("Lỗi đọc file — vòng G-LOG.", shown[0]);
        Assert.True(File.Exists(LogPath));
        var log = File.ReadAllText(LogPath);
        Assert.Contains("Lỗi đọc file — vòng G-LOG.", log);
        Assert.Contains("System.InvalidOperationException", log);
        Assert.Contains("ViewServiceCallTests", log);
    }

    [Fact]
    public void Run_RuleException_DoesNotWriteLog()
    {
        if (File.Exists(LogPath)) File.Delete(LogPath);
        var shown = new List<string>();
        var ok = ViewServiceCall.Run(
            () => throw new RuleException("Báo giá chưa có hạng mục nào — vòng G-LOG."),
            shown.Add);
        Assert.False(ok);
        Assert.Single(shown);
        Assert.Equal("Báo giá chưa có hạng mục nào — vòng G-LOG.", shown[0]);
        Assert.False(File.Exists(LogPath));
    }

    // W6 (việc 130, bổ sung (d)): xoay file log theo kích thước — file đã
    // > 1 MB thì đổi tên thành .old (ghi đè .old cũ) rồi viết mới, để log
    // không phình vô hạn trong %TEMP%.
    private static string OldLogPath => LogPath + ".old";

    private static void DeleteLogFiles()
    {
        if (File.Exists(LogPath)) File.Delete(LogPath);
        if (File.Exists(OldLogPath)) File.Delete(OldLogPath);
    }

    [Fact]
    public void Run_UnexpectedException_RotatesLogOver1Mb_OldKept_NewHasOnlyNewLog()
    {
        DeleteLogFiles();
        var oldMarker = "NOI-DUNG-CU-W6-" + new string('O', 1024 * 1024 + 1 - "NOI-DUNG-CU-W6-".Length);
        File.WriteAllText(LogPath, oldMarker);
        var shown = new List<string>();
        var ok = ViewServiceCall.Run(
            () => throw new InvalidOperationException("Lỗi mới sau xoay log — vòng W6."),
            shown.Add);
        Assert.False(ok);
        Assert.Single(shown);
        Assert.Equal("Lỗi mới sau xoay log — vòng W6.", shown[0]);
        Assert.True(File.Exists(OldLogPath));
        Assert.Equal(oldMarker, File.ReadAllText(OldLogPath));
        var fresh = File.ReadAllText(LogPath);
        Assert.Contains("Lỗi mới sau xoay log — vòng W6.", fresh);
        Assert.DoesNotContain("NOI-DUNG-CU-W6-", fresh);
        Assert.True(new FileInfo(LogPath).Length < 1024 * 1024);
    }

    [Fact]
    public void Run_UnexpectedException_LogUnder1Mb_AppendsWithoutRotating()
    {
        DeleteLogFiles();
        File.WriteAllText(LogPath, "LOG-CU-NHO-W6.\n");
        var shown = new List<string>();
        var ok = ViewServiceCall.Run(
            () => throw new InvalidOperationException("Lỗi ghi thêm — vòng W6."),
            shown.Add);
        Assert.False(ok);
        Assert.Single(shown);
        Assert.Equal("Lỗi ghi thêm — vòng W6.", shown[0]);
        Assert.False(File.Exists(OldLogPath));
        var log = File.ReadAllText(LogPath);
        Assert.Contains("LOG-CU-NHO-W6.", log);
        Assert.Contains("Lỗi ghi thêm — vòng W6.", log);
    }
}
