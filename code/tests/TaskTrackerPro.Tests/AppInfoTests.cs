using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R0 — seam: public API của TaskTrackerPro.Core (AppInfo.Version).
// Test tracer bullet duy nhất của khung: phiên bản 3.0.0 phải đúng 1 nguồn thật.
// Viết TRƯỚC AppInfo.cs (red) rồi mới viết AppInfo.cs (green).
public sealed class AppInfoTests
{
    [Fact]
    public void Version_Is_3_0_0()
    {
        Assert.Equal("3.0.0", AppInfo.Version);
    }
}
