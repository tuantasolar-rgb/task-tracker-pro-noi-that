using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R2 — seam: public API ThemeSettings (nhóm "Giao diện" S6: theme Sáng/Tối, mặc định Sáng).
// Test viết TRƯỚC code (đỏ).
public sealed class R2ThemeSettingsTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R2ThemeSettingsTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
    }

    public void Dispose()
    {
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    [Fact]
    public void GetTheme_Default_IsLight()
    {
        Assert.Equal(ThemeSettings.Light, ThemeSettings.GetTheme(_db));
    }

    [Fact]
    public void SetTheme_Dark_ThenLight_RoundTrip()
    {
        ThemeSettings.SetTheme(_db, ThemeSettings.Dark);
        Assert.Equal(ThemeSettings.Dark, ThemeSettings.GetTheme(_db));
        ThemeSettings.SetTheme(_db, ThemeSettings.Light);
        Assert.Equal(ThemeSettings.Light, ThemeSettings.GetTheme(_db));
    }

    [Fact]
    public void SetTheme_Invalid_Throws()
    {
        Assert.Throws<RuleException>(() => ThemeSettings.SetTheme(_db, "Sepia"));
        Assert.Equal(ThemeSettings.Light, ThemeSettings.GetTheme(_db));
    }

    [Fact]
    public void GetTheme_UnknownStoredValue_FallsBackToLight()
    {
        _db.SetSetting(ThemeSettings.SettingsKey, "Xanh lá");
        Assert.Equal(ThemeSettings.Light, ThemeSettings.GetTheme(_db));
    }
}
