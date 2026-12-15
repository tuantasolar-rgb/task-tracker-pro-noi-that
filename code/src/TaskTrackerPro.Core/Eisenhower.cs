namespace TaskTrackerPro.Core;

/// <summary>4 ô Eisenhower (§D5): Q1 Khẩn cấp &amp; Quan trọng · Q2 Quan trọng,
/// không khẩn · Q3 Khẩn cấp, không quan trọng · Q4 Còn lại.</summary>
public enum EisenhowerQuadrant
{
    Q1 = 0,
    Q2 = 1,
    Q3 = 2,
    Q4 = 3
}

/// <summary>
/// R5 — S1 Eisenhower: 4 ô = Ưu tiên × mức gấp (§D5 spec V2-15).
/// Gấp = quá hạn hoặc hạn ≤ 2 ngày tới (kể cả hôm nay).
/// Chỉ phân loại thuần, không chạm DB — kéo-thả đổi ưu tiên, không đổi hạn
/// (viết lại sạch từ V2-15, giữ nguyên ý).
/// </summary>
public static class Eisenhower
{
    /// <summary>Ngưỡng gấp: hạn trong vòng 2 ngày tới (kể cả hôm nay) hoặc đã quá hạn.</summary>
    public const int UrgentWithinDays = 2;

    /// <summary>Việc có gấp không: quá hạn hoặc hạn ≤ hôm nay + 2 ngày.</summary>
    public static bool IsUrgent(WorkTask task, DateOnly today) =>
        task.DueDate <= today.AddDays(UrgentWithinDays);

    /// <summary>Ô của 1 việc: Ưu tiên Cao = Quan trọng; gấp theo IsUrgent.</summary>
    public static EisenhowerQuadrant QuadrantOf(WorkTask task, DateOnly today)
    {
        var important = task.Priority == Priority.Cao;
        var urgent = IsUrgent(task, today);
        return (important, urgent) switch
        {
            (true, true) => EisenhowerQuadrant.Q1,
            (true, false) => EisenhowerQuadrant.Q2,
            (false, true) => EisenhowerQuadrant.Q3,
            _ => EisenhowerQuadrant.Q4
        };
    }

    /// <summary>Ưu tiên đích khi kéo-thả thẻ sang ô khác (hạn không đổi).
    /// Q1/Q2 → Cao; Q3 → Thường; Q4 → Thấp.</summary>
    public static Priority PriorityForQuadrant(EisenhowerQuadrant quadrant) => quadrant switch
    {
        EisenhowerQuadrant.Q1 or EisenhowerQuadrant.Q2 => Priority.Cao,
        EisenhowerQuadrant.Q3 => Priority.Thuong,
        _ => Priority.Thap
    };

    public static string TitleOf(EisenhowerQuadrant quadrant) => quadrant switch
    {
        EisenhowerQuadrant.Q1 => "Q1 · Khẩn cấp & Quan trọng",
        EisenhowerQuadrant.Q2 => "Q2 · Quan trọng, không khẩn",
        EisenhowerQuadrant.Q3 => "Q3 · Khẩn cấp, không quan trọng",
        _ => "Q4 · Còn lại"
    };
}
