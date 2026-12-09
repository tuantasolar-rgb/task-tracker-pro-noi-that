using System.Globalization;

namespace TaskTrackerPro.Core;

/// <summary>R2 — Dữ liệu mẫu cố định cho [Xem trước] mẫu hợp đồng ở S6 (Q6):
/// KH "Nguyễn Văn Mẫu", tổng 120.000.000đ, lịch 40/40/20, ngày ký hôm nay.</summary>
public sealed record ContractPreviewData(
    string CustomerName, long TotalValue, List<PaymentInstallmentDraft> Schedule, DateOnly SignDate);

/// <summary>
/// R2 — Xem trước mẫu hợp đồng A4 ở S6: thay placeholder bằng dữ liệu mẫu cố định Q6.
/// Chỉ thay 5 placeholder đã biết ({Tên khách hàng}, {Tổng giá trị}, {Tổng bằng chữ},
/// {Lịch thanh toán}, {Ngày ký}); placeholder khác (VD {Tên công trình}) giữ nguyên chữ
/// để Admin thấy mẫu còn thiếu dữ liệu nào. Render đầy đủ từ báo giá/hợp đồng thật ở R16.
/// </summary>
public static class ContractTemplatePreview
{
    public static ContractPreviewData Sample() => new(
        "Nguyễn Văn Mẫu",
        120_000_000,
        PaymentScheduleSettings.Default(),
        DateOnly.FromDateTime(DateTime.Now));

    public static ContractPreviewData SampleWithSchedule(List<PaymentInstallmentDraft> schedule) =>
        Sample() with { Schedule = schedule };

    public static string Render(string? template, ContractPreviewData data)
    {
        if (string.IsNullOrEmpty(template)) return "";
        var scheduleText = string.Join("\n", data.Schedule.Select((d, i) =>
            $"Đợt {i + 1}: {d.Milestone} — {d.Percent.ToString("0.##", CultureInfo.InvariantCulture)}%"));
        return template
            .Replace("{Tên khách hàng}", data.CustomerName)
            .Replace("{Tổng giá trị}", MoneyFormat.Vnd(data.TotalValue))
            .Replace("{Tổng bằng chữ}", NumberToVietnameseWords.Convert(data.TotalValue))
            .Replace("{Lịch thanh toán}", scheduleText)
            .Replace("{Ngày ký}", data.SignDate.ToString("dd/MM/yyyy"));
    }
}
