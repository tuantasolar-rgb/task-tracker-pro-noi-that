// A-S12 (việc 128, STD-N4 phần S12) — helper ngày local giờ VN (UTC+7 cố định).
// Mốc biên: 00:30 UTC 01/01/2027 = 07:30 VN 01/01/2027; 16:30 UTC 31/12/2026
// = 23:30 VN 31/12/2026. VM không có zoneinfo Asia/Saigon nên helper dùng
// UTC+7 cố định, KHÔNG dùng TimeZoneInfo.FindSystemTimeZoneById("Asia/Saigon").
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

public sealed class LocalDateTests
{
    [Fact]
    public void Today_0030Utc_Jan1_2027_IsJan1_2027_Vietnam()
    {
        var utc = new DateTime(2027, 1, 1, 0, 30, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2027, 1, 1), LocalDate.Today(utc));
    }

    [Fact]
    public void Today_1630Utc_Dec31_2026_IsDec31_2026_Vietnam()
    {
        var utc = new DateTime(2026, 12, 31, 16, 30, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2026, 12, 31), LocalDate.Today(utc));
    }

    [Fact]
    public void Today_1659Utc_Dec31_2026_IsStillDec31_2026_Vietnam()
    {
        // 16:59 UTC = 23:59 VN ngày 31/12 — chưa sang ngày mới.
        var utc = new DateTime(2026, 12, 31, 16, 59, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2026, 12, 31), LocalDate.Today(utc));
    }

    [Fact]
    public void Today_1700Utc_Dec31_2026_IsJan1_2027_Vietnam()
    {
        // 17:00 UTC = 00:00 VN ngày 01/01 — vừa sang ngày mới.
        var utc = new DateTime(2026, 12, 31, 17, 0, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2027, 1, 1), LocalDate.Today(utc));
    }

    [Fact]
    public void Now_0030Utc_Jan1_2027_Is0730_Vietnam()
    {
        var utc = new DateTime(2027, 1, 1, 0, 30, 0, DateTimeKind.Utc);
        Assert.Equal(new DateTime(2027, 1, 1, 7, 30, 0, DateTimeKind.Unspecified), LocalDate.Now(utc));
    }

    [Fact]
    public void Today_NoArg_MatchesUtcPlus7()
    {
        // Không truyền mốc: Today() phải bằng ngày UTC+7 tại thời điểm gọi
        // (đọc UTC 1 lần để tránh lệch biên phút: so trong cùng 1 giây là đủ
        // vì test chỉ kiểm ngày, không kiểm giờ).
        var before = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var today = LocalDate.Today();
        var after = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        Assert.True(today == before || today == after,
            $"Today() = {today}, kỳ vọng {before} hoặc {after}");
    }
}
