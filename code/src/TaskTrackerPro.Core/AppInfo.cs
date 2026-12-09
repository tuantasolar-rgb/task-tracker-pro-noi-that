namespace TaskTrackerPro.Core;

/// <summary>
/// Thông tin sản phẩm bản xây lại (R0) — nguồn thật duy nhất cho số phiên bản.
/// Mọi nơi hiển thị phiên bản (app, bộ cài, selfcheck) đọc từ đây, không hard-code
/// số phiên bản ở chỗ khác. Đổi phiên bản ở đợt sau thì đổi 1 chỗ này + iss +
/// version.txt (build_package.py kiểm tra 3 chỗ khớp nhau).
/// </summary>
public static class AppInfo
{
    public const string ProductName = "Task Tracker Pro";
    public const string Version = "3.0.0";
    public const string VersionInfo = "3.0.0.0";
    public const string InstallerFileName = "CaiDat-TaskTrackerPro-v3.0.0.exe";
}
