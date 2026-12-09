namespace TaskTrackerPro.Core;

/// <summary>
/// R3 — Cờ biên lợi nhuận S17 (kế hoạch 110 §1.3-A6, §2.16 Q-F2): cờ vàng khi biên
/// dưới ngưỡng vàng, cờ đỏ khi dưới ngưỡng đỏ. Ngưỡng ĐỌC TỪ <see cref="AppSettings"/>
/// (S6, R2) — KHÔNG hard-code 22/10 trong code tính toán.
/// </summary>
public static class MarginFlag
{
    public const string Normal = "Bình thường";
    public const string Warn = "Vàng";
    public const string Red = "Đỏ";

    public static string ForMargin(double marginPercent, AppSettings settings) =>
        marginPercent < settings.MarginRedPercent ? Red
        : marginPercent < settings.MarginWarnPercent ? Warn
        : Normal;
}
