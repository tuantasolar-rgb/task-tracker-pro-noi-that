namespace TaskTrackerPro.Core;

/// <summary>Mức tải 1 ô Workload so với ngưỡng: Bình thường · Vượt ngưỡng (vàng) ·
/// Quá tải nặng — vượt 1,5× ngưỡng (đỏ).</summary>
public enum WorkloadLevel
{
    Normal = 0,
    Over = 1,
    Severe = 2
}

/// <summary>
/// R5 — S2 Workload: lưới tải theo người (§D5 spec V2-15).
/// Hàng = từng người, cột = 7 ngày tới (từ hôm nay); ô = số việc ĐANG LÀM
/// của người đó hạn ngày đó. Chỉ đếm thuần, không chạm DB
/// (viết lại sạch từ V2-15, giữ nguyên ý).
/// </summary>
public static class Workload
{
    /// <summary>Ngưỡng tải mặc định: 3 việc/ngày (§D5). Đổi được trong S6
    /// (AppSettings.WorkloadDailyThreshold).</summary>
    public const int DefaultDailyThreshold = 3;

    /// <summary>Số ngày hiện trong lưới Workload: hôm nay + 6 ngày tới.</summary>
    public const int DaysShown = 7;

    /// <summary>Hệ số quá tải nặng: vượt 1,5× ngưỡng → nền đỏ nhạt (§D5).</summary>
    public const double SevereMultiplier = 1.5;

    /// <summary>Số việc ĐANG LÀM của 1 người hạn đúng 1 ngày. Chỉ trạng thái DangLam;
    /// Mới / Chờ nghiệm thu / Hoàn thành / Hủy không tính.</summary>
    public static int CountForDay(IEnumerable<WorkTask> tasks, long userId, DateOnly day) =>
        tasks.Count(t => t.AssigneeId == userId && t.Status == WorkTaskStatus.DangLam && t.DueDate == day);

    /// <summary>Mức tải: ≤ ngưỡng → Bình thường; &gt; ngưỡng → Vượt (vàng);
    /// &gt; 1,5× ngưỡng → Quá tải nặng (đỏ). Ngưỡng &lt; 1 kẹp về 1.</summary>
    public static WorkloadLevel LevelOf(int count, int threshold)
    {
        threshold = Math.Max(1, threshold);
        if (count > threshold * SevereMultiplier) return WorkloadLevel.Severe;
        if (count > threshold) return WorkloadLevel.Over;
        return WorkloadLevel.Normal;
    }
}
