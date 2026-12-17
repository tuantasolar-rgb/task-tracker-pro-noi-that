using System.Globalization;

namespace TaskTrackerPro.Core;

/// <summary>R2 — Dữ liệu mẫu cố định cho [Xem trước] mẫu hợp đồng ở S6 (Q6):
/// KH "Nguyễn Văn Mẫu", tổng 120.000.000đ, lịch 40/40/20, ngày ký hôm nay.</summary>
public sealed record ContractPreviewData(
    string CustomerName, long TotalValue, List<PaymentInstallmentDraft> Schedule, DateOnly SignDate);

/// <summary>
/// R16 — Dữ liệu HĐ thật để render bản A4 (§C-S14): hợp đồng + báo giá + hạng mục
/// + lịch N đợt. SignDate null = HĐ chưa ký → placeholder {Ngày ký} giữ nguyên.
/// </summary>
public sealed record ContractRenderData(
    string ContractCode, string QuoteCode, string CustomerName, string CustomerPhone,
    string CustomerAddress, string ProjectName, long TotalValue,
    List<PaymentInstallment> Schedule, DateOnly? SignDate, DateOnly QuoteDate,
    List<QuoteItem> Items);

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

    /// <summary>R16 — Render bản HĐ A4 từ dữ liệu HĐ thật (S14, nút [Soạn hợp đồng]):
    /// thay thêm {Mã hợp đồng}, {Mã báo giá}, {Tên công trình}, {Ngày báo giá},
    /// {Số điện thoại khách hàng}, {Địa chỉ khách hàng}, {Bảng hạng mục}; lịch đợt
    /// ghi cả tiền + hạn + trạng thái. Placeholder "— điền tay" (bên A, ngày bắt đầu,
    /// ngày bàn giao...) và placeholder không có dữ liệu ({Ngày ký} khi chưa ký)
    /// vẫn giữ nguyên chữ để người xem thấy còn thiếu.</summary>
    public static string RenderContract(string? template, ContractRenderData data)
    {
        if (string.IsNullOrEmpty(template)) return "";
        var scheduleText = string.Join("\n", data.Schedule.Select((d, i) =>
            $"Đợt {i + 1}: {d.Milestone} — {d.Percent.ToString("0.##", CultureInfo.InvariantCulture)}% " +
            $"({MoneyFormat.Vnd(d.Amount)}), hạn {d.DueDate:dd/MM/yyyy}, " +
            $"{InstallmentStatusNames.NameOf(d.Status)}"));
        var itemsText = data.Items.Count == 0
            ? ""
            : string.Join("\n", data.Items.Select((item, i) =>
                $"{i + 1}. {item.Description} — {item.Quantity.ToString("0.##", CultureInfo.InvariantCulture)} " +
                $"{item.Unit} × {MoneyFormat.Vnd(item.UnitPrice)} = {MoneyFormat.Vnd(item.Amount)}"));
        var rendered = template
            .Replace("{Mã hợp đồng}", data.ContractCode)
            .Replace("{Mã báo giá}", data.QuoteCode)
            .Replace("{Tên khách hàng}", data.CustomerName)
            .Replace("{Số điện thoại khách hàng}", data.CustomerPhone)
            .Replace("{Địa chỉ khách hàng}", data.CustomerAddress)
            .Replace("{Tên công trình}", data.ProjectName)
            .Replace("{Ngày báo giá}", data.QuoteDate.ToString("dd/MM/yyyy"))
            .Replace("{Tổng giá trị}", MoneyFormat.Vnd(data.TotalValue))
            .Replace("{Tổng bằng chữ}", NumberToVietnameseWords.Convert(data.TotalValue))
            .Replace("{Lịch thanh toán}", scheduleText)
            .Replace("{Bảng hạng mục}", itemsText);
        if (data.SignDate is not null)
            rendered = rendered.Replace("{Ngày ký}", data.SignDate.Value.ToString("dd/MM/yyyy"));
        return rendered;
    }
}
