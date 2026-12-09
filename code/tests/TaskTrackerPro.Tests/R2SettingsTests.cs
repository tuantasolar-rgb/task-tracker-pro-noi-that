using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R2 — seam: public API AppSettings + AppDb.LoadSettings/SaveSettings (ngưỡng biên S6).
// Test viết TRƯỚC code (đỏ): ngưỡng vàng/đỏ là tham số, không hard-code ở code tính toán.
public sealed class R2SettingsTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R2SettingsTests()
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
    public void MarginThresholds_Default_Warn22_Red10()
    {
        var s = _db.LoadSettings();
        Assert.Equal(22, s.MarginWarnPercent);
        Assert.Equal(10, s.MarginRedPercent);
    }

    [Fact]
    public void MarginThresholds_Validate_Accepts_RedBelowWarn()
    {
        Assert.Null(AppSettings.ValidateMarginThresholds(22, 10));
        Assert.Null(AppSettings.ValidateMarginThresholds(30, 5));
        Assert.Null(AppSettings.ValidateMarginThresholds(100, 0));
    }

    [Fact]
    public void MarginThresholds_Validate_Rejects_RedNotBelowWarn()
    {
        Assert.NotNull(AppSettings.ValidateMarginThresholds(10, 10));
        Assert.NotNull(AppSettings.ValidateMarginThresholds(10, 22));
        Assert.NotNull(AppSettings.ValidateMarginThresholds(0, 0));
    }

    [Fact]
    public void MarginThresholds_Validate_Rejects_OutOfRange()
    {
        Assert.NotNull(AppSettings.ValidateMarginThresholds(-1, 10));
        Assert.NotNull(AppSettings.ValidateMarginThresholds(101, 10));
        Assert.NotNull(AppSettings.ValidateMarginThresholds(22, -1));
        Assert.NotNull(AppSettings.ValidateMarginThresholds(22, 101));
    }

    [Fact]
    public void MarginThresholds_SaveLoad_RoundTrip()
    {
        var s = _db.LoadSettings();
        s.MarginWarnPercent = 25;
        s.MarginRedPercent = 8;
        _db.SaveSettings(s);
        var reloaded = _db.LoadSettings();
        Assert.Equal(25, reloaded.MarginWarnPercent);
        Assert.Equal(8, reloaded.MarginRedPercent);
    }

    [Fact]
    public void MarginThresholds_NonNumericStoredValue_FallsBackToDefault()
    {
        _db.SetSetting("MarginWarnPercent", "abc");
        _db.SetSetting("MarginRedPercent", "150");
        var s = _db.LoadSettings();
        Assert.Equal(22, s.MarginWarnPercent);
        Assert.Equal(10, s.MarginRedPercent);
    }
}
