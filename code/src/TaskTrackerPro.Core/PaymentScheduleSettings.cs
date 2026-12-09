using System.Text.Json;

namespace TaskTrackerPro.Core;

/// <summary>R2 — 1 đợt trong lịch thanh toán mặc định (S6). Percent là % trên tổng giá trị
/// (VD 40); Milestone là mốc thi công (VD "Tạm ứng" / "Giao hàng tại xưởng" / "Nghiệm thu").</summary>
public sealed record PaymentInstallmentDraft(double Percent, string Milestone);

/// <summary>
/// R2 — Lịch thanh toán mặc định (S6, spec V2.1 §C-S6/§D1), dùng chung cho R13 (S12).
/// Lưu JSON vào Settings key DefaultPaymentSchedule; đọc qua Parse (JSON hỏng/rỗng →
/// lịch mặc định). Đợt cuối LUÔN gắn mốc "Nghiệm thu": Validate chặn mốc khác,
/// RemoveAt chặn xóa đợt cuối (chỉ sửa %).
/// </summary>
public static class PaymentScheduleSettings
{
    public const string SettingsKey = "DefaultPaymentSchedule";

    /// <summary>Mốc bắt buộc của đợt cuối — đợt cuối luôn gắn mốc này, không xóa được.</summary>
    public const string FinalMilestone = "Nghiệm thu";

    /// <summary>Lịch mặc định 40/40/20: Tạm ứng 40% / Giao hàng tại xưởng 40% / Nghiệm thu 20%.</summary>
    public static List<PaymentInstallmentDraft> Default() => new()
    {
        new PaymentInstallmentDraft(40, "Tạm ứng"),
        new PaymentInstallmentDraft(40, "Giao hàng tại xưởng"),
        new PaymentInstallmentDraft(20, FinalMilestone),
    };

    public static string ToJson(IEnumerable<PaymentInstallmentDraft> installments) =>
        JsonSerializer.Serialize(installments.ToList());

    /// <summary>Đọc lịch từ JSON; JSON hỏng/rỗng/danh sách rỗng → lịch mặc định.</summary>
    public static List<PaymentInstallmentDraft> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Default();
        try
        {
            var parsed = JsonSerializer.Deserialize<List<PaymentInstallmentDraft>>(json);
            return parsed is null or { Count: 0 } ? Default() : parsed;
        }
        catch (JsonException)
        {
            return Default();
        }
    }

    public static double Sum(IEnumerable<PaymentInstallmentDraft> installments) =>
        installments.Sum(i => i.Percent);

    /// <summary>Quy tắc lịch hợp lệ: ít nhất 1 đợt; mỗi đợt 0 &lt; % ≤ 100, có mốc;
    /// đợt cuối gắn mốc "Nghiệm thu"; tổng đúng 100%. Trả null khi hợp lệ,
    /// ngược lại trả thông báo lỗi tiếng Việt.</summary>
    public static string? Validate(IEnumerable<PaymentInstallmentDraft> installments)
    {
        var list = installments.ToList();
        if (list.Count == 0) return "Lịch thanh toán phải có ít nhất 1 đợt.";
        foreach (var item in list)
        {
            if (item.Percent <= 0 || item.Percent > 100)
                return "Mỗi đợt phải từ 1% đến 100%.";
            if (string.IsNullOrWhiteSpace(item.Milestone))
                return "Mỗi đợt phải có mốc thi công.";
        }

        if (!string.Equals(list[^1].Milestone.Trim(), FinalMilestone, StringComparison.Ordinal))
            return $"Đợt cuối phải gắn mốc “{FinalMilestone}”.";
        var sum = Sum(list);
        if (Math.Abs(sum - 100) > 0.001)
            return $"Tổng các đợt phải bằng 100% (hiện tại {sum:0.##}%).";
        return null;
    }

    /// <summary>Xóa 1 đợt khỏi danh sách đang sửa. Đợt cuối KHÔNG xóa được — ném RuleException.</summary>
    public static void RemoveAt(List<PaymentInstallmentDraft> installments, int index)
    {
        if (index < 0 || index >= installments.Count) throw new ArgumentOutOfRangeException(nameof(index));
        if (index == installments.Count - 1)
            throw new RuleException($"Không xóa được đợt cuối — đợt cuối luôn gắn mốc “{FinalMilestone}”, chỉ sửa %.");
        installments.RemoveAt(index);
    }
}
