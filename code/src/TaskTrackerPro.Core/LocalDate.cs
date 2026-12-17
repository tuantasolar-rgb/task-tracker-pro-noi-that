namespace TaskTrackerPro.Core;

/// <summary>
/// STD-N4 — "Ngày hôm nay" hướng người dùng, theo giờ Việt Nam (UTC+7 cố định).
/// VM không có zoneinfo Asia/Saigon nên KHÔNG dùng
/// TimeZoneInfo.FindSystemTimeZoneById("Asia/Saigon"); Việt Nam không đổi giờ
/// mùa hè nên UTC+7 cố định là đúng. UTC chỉ giữ cho CreatedAtUtc/lưu trữ;
/// mọi "hôm nay" hiển thị/cảnh báo (VD cảnh báo hết hạn VAT 8% ở S12, kỳ
/// "Tháng này" ở S17) đều dùng helper này. Các vòng khác dùng chung.
/// </summary>
public static class LocalDate
{
    /// <summary>Chênh giờ Việt Nam so với UTC (cố định +7 giờ).</summary>
    public static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    /// <summary>Ngày hiện tại theo giờ Việt Nam.</summary>
    public static DateOnly Today() => Today(DateTime.UtcNow);

    /// <summary>Ngày theo giờ Việt Nam ứng với 1 thời điểm UTC cho trước
    /// (dùng cho test mốc biên; code chạy thật dùng <see cref="Today()"/>).</summary>
    public static DateOnly Today(DateTime utcNow) => DateOnly.FromDateTime(utcNow + VietnamOffset);

    /// <summary>Thời điểm hiện tại theo giờ Việt Nam (Kind = Unspecified:
    /// giờ tường, không phải UTC).</summary>
    public static DateTime Now() => Now(DateTime.UtcNow);

    /// <summary>Thời điểm theo giờ Việt Nam ứng với 1 thời điểm UTC cho trước
    /// (dùng cho test mốc biên; code chạy thật dùng <see cref="Now()"/>).</summary>
    public static DateTime Now(DateTime utcNow) =>
        DateTime.SpecifyKind(utcNow + VietnamOffset, DateTimeKind.Unspecified);
}
