// V2-15 T2 (việc 98): theme hệ thống thiết kế v3 (§A1, Q1) — Sáng mặc định,
// Tối tùy chọn, lưu bằng Settings key "Theme" ("Light"/"Dark"), áp dụng khi
// khởi động lại app (không chuyển live). Giá trị lạ → Sáng.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class ThemeSettingsTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;

    public ThemeSettingsTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v215-t2-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    [Fact]
    public void GetTheme_Default_IsLight()
    {
        Assert.Equal(ThemeSettings.Light, ThemeSettings.GetTheme(_db));
    }

    [Fact]
    public void SetTheme_Dark_RoundTrips()
    {
        ThemeSettings.SetTheme(_db, ThemeSettings.Dark);
        Assert.Equal(ThemeSettings.Dark, ThemeSettings.GetTheme(_db));
    }

    [Fact]
    public void SetTheme_Light_RoundTrips()
    {
        ThemeSettings.SetTheme(_db, ThemeSettings.Dark);
        ThemeSettings.SetTheme(_db, ThemeSettings.Light);
        Assert.Equal(ThemeSettings.Light, ThemeSettings.GetTheme(_db));
    }

    [Fact]
    public void GetTheme_UnknownValue_FallsBackToLight()
    {
        _db.SetSetting(ThemeSettings.Key, "Sepia");
        Assert.Equal(ThemeSettings.Light, ThemeSettings.GetTheme(_db));
    }

    [Fact]
    public void SetTheme_InvalidValue_NormalizesToLight()
    {
        ThemeSettings.SetTheme(_db, "Sepia");
        Assert.Equal(ThemeSettings.Light, ThemeSettings.GetTheme(_db));
        Assert.Equal(ThemeSettings.Light, _db.GetSetting(ThemeSettings.Key, "?"));
    }
}
