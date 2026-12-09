// Hệ thống thiết kế v3 (§A1, Q1): theme Sáng mặc định, Tối là tùy chọn.
// Lưu bằng AppDb Settings key "Theme" ("Light"/"Dark"); áp dụng khi khởi
// động lại app (không chuyển live — theo Q1). Giá trị lạ → Sáng.

namespace TaskTrackerPro.Core;

public static class ThemeSettings
{
    public const string Key = "Theme";
    public const string Light = "Light";
    public const string Dark = "Dark";

    /// <summary>Đọc theme đã lưu; chưa lưu hoặc giá trị lạ → Sáng (mặc định Q1).</summary>
    public static string GetTheme(AppDb db) =>
        db.GetSetting(Key, Light) == Dark ? Dark : Light;

    /// <summary>Ghi theme; giá trị khác "Dark" đều chuẩn hóa thành Sáng.</summary>
    public static void SetTheme(AppDb db, string theme) =>
        db.SetSetting(Key, theme == Dark ? Dark : Light);
}
