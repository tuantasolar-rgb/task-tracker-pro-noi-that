namespace TaskTrackerPro.Core;

/// <summary>
/// R2 — Theme giao diện (nhóm "Giao diện" S6, spec V2-15 §B2): Sáng/Tối, mặc định Sáng,
/// đổi theme áp dụng khi khởi động lại app. Chỉ lưu lựa chọn ở đây; việc áp theme lên
/// ResourceDictionary thuộc khung app (R3).
/// </summary>
public static class ThemeSettings
{
    public const string SettingsKey = "Theme";
    public const string Light = "Light";
    public const string Dark = "Dark";

    /// <summary>Theme đang lưu; giá trị lạ/không có → Sáng (mặc định).</summary>
    public static string GetTheme(AppDb db) =>
        db.GetSetting(SettingsKey, Light) == Dark ? Dark : Light;

    public static void SetTheme(AppDb db, string theme)
    {
        if (theme is not (Light or Dark)) throw new RuleException("Theme không hợp lệ — chỉ có Sáng hoặc Tối.");
        db.SetSetting(SettingsKey, theme);
    }
}
