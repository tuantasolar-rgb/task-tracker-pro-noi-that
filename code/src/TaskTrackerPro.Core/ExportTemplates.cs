namespace TaskTrackerPro.Core;

/// <summary>
/// R9 — Mẫu in phiếu kho (S9/S10): văn bản thuần để PrintService ở WPF render thành
/// FlowDocument (chữ đen trên nền trắng, ≥ 14px — cùng mẫu in của S4/S13, KHÔNG dùng
/// mẫu S12). Tách riêng khỏi WPF để test được nội dung in ở tầng Core.
/// </summary>
public static class ExportTemplates
{
    /// <summary>Nội dung in 1 phiếu kho: tiêu đề + từng dòng "Nhãn: giá trị".</summary>
    public static string SlipText(StockSlip slip, Material material, string? taskTitle,
        string createdByName, string? completedByName, double stockAfter)
    {
        var lines = new List<string>
        {
            slip.Type == SlipType.Nhap ? "PHIẾU NHẬP KHO" : "PHIẾU XUẤT KHO",
            $"Mã phiếu: {slip.Code}",
            $"Ngày: {slip.SlipDate:dd/MM/yyyy}",
            $"Trạng thái: {SlipStatusNames.NameOf(slip.Status)}",
            $"Vật tư: {material.Code} — {material.Name}",
            $"Số lượng: {StockService.FormatQty(slip.Quantity)} {material.Unit}",
        };
        if (slip.Type == SlipType.Nhap)
        {
            if (!string.IsNullOrWhiteSpace(slip.Supplier))
                lines.Add($"Nhà cung cấp: {slip.Supplier}");
            if (slip.UnitPrice.HasValue)
                lines.Add($"Đơn giá nhập: {MoneyFormat.Vnd(slip.UnitPrice.Value)}");
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(taskTitle))
                lines.Add($"Việc thi công: {taskTitle}");
            if (slip.UnitCost.HasValue)
                lines.Add($"Giá vốn xuất: {MoneyFormat.Vnd(slip.UnitCost.Value)}");
        }

        lines.Add($"Tồn sau phiếu: {StockService.FormatQty(stockAfter)} {material.Unit}");
        lines.Add($"Người tạo: {createdByName}");
        if (slip.CompletedAtUtc.HasValue)
            lines.Add($"Ngày hoàn thành: {slip.CompletedAtUtc.Value.ToLocalTime():dd/MM/yyyy HH:mm}");
        if (!string.IsNullOrWhiteSpace(completedByName))
            lines.Add($"Người hoàn thành: {completedByName}");
        if (!string.IsNullOrWhiteSpace(slip.Note))
            lines.Add($"Ghi chú: {slip.Note}");
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>R11 — nội dung in báo cáo Dashboard (S7): 4 KPI + giá trị tồn kho +
    /// tiến độ từng dự án (BĐ5). PrintService ở WPF render thành FlowDocument.</summary>
    public static string DashboardText(DashboardData data, DashboardFilter filter)
    {
        var lines = new List<string>
        {
            "BÁO CÁO DASHBOARD",
            $"Giai đoạn thi công: {(filter.Stage is null ? "Tất cả" : StageNames.NameOf(filter.Stage.Value))}",
            $"Kỳ báo cáo: {filter.Period switch { ReportPeriod.Ngay => "Ngày", ReportPeriod.Tuan => "Tuần", ReportPeriod.Thang => "Tháng", _ => "Tất cả" }}",
            $"Việc đang mở: {data.Kpis.OpenCount}",
            $"Việc trễ hạn: {data.Kpis.OverdueCount}",
            $"Việc chờ nghiệm thu: {data.Kpis.WaitingCount}",
            $"Việc hoàn thành: {data.Kpis.CompletedCount}",
            data.Kpis.StockValue is not null
                ? $"Giá trị tồn kho: {MoneyFormat.Vnd(data.Kpis.StockValue.Value)}"
                : "Giá trị tồn kho: Chưa đủ dữ liệu đơn giá nhập",
            "Tiến độ theo dự án:",
        };
        foreach (var p in data.ByProject)
            lines.Add($"- {p.ProjectName}: {p.Percent}% thực tế" +
                (p.PlannedPercent is null ? " (chưa chốt kế hoạch)" : $" / {p.PlannedPercent}% kế hoạch") +
                (p.Flag == GanttFlag.Late ? " — Trễ" : ""));
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>R11 — nội dung in báo cáo S4 (Tổng quan dự án): tiến độ + kế hoạch +
    /// dải tiền chi phí nhân công + 4 thẻ số + danh sách việc.</summary>
    public static string ProjectText(ProjectOverview ov)
    {
        var lines = new List<string>
        {
            $"TỔNG QUAN DỰ ÁN — {ov.Project.Name} ({ov.Project.Code})",
            $"Tiến độ tổng: {ov.ActualPercent}% ({ov.DoneCount}/{ov.TotalCount} việc hoàn thành)",
            ov.PlannedPercent is null
                ? "Kế hoạch: Chưa chốt kế hoạch."
                : $"Kế hoạch: {ov.PlannedPercent}%{(ov.Flag == GanttFlag.Late ? " — Trễ" : "")}",
            $"Chi phí nhân công: {MoneyFormat.Vnd(ov.LaborCostTotal)}",
            $"Việc quá hạn: {ov.Overdue} ({ov.OverdueSub})",
            $"Chờ nghiệm thu: {ov.Waiting} ({ov.WaitingSub})",
            $"Vật tư thiếu: {ov.MaterialShortage} ({ov.ShortageSub})",
            $"Hoàn thành tuần này: {ov.DoneThisWeek} ({ov.DoneWeekSub})",
            "Danh sách việc:",
        };
        foreach (var t in ov.Tasks)
            lines.Add($"- {t.Code} · {t.Title} · {TaskStatusNames.NameOf(t.Status)} · Hạn {t.DueDate:dd/MM/yyyy} · {t.ChecklistPercent}%");
        return string.Join(Environment.NewLine, lines);
    }
}
