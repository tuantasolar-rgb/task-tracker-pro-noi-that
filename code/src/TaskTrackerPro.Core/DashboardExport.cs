// R11 — Xuất báo cáo S7/S4 ra Excel qua ClosedXML 0.105.0 (MIT — đã kiểm chứng,
// xem docs/LICENSES.md). Workbook dựng trong bộ nhớ để test được nội dung mà
// không cần ghi file; view chỉ mở hộp lưu file rồi gọi wb.SaveAs(path).
using ClosedXML.Excel;

namespace TaskTrackerPro.Core;

public static class DashboardExport
{
    /// <summary>Báo cáo Dashboard: sheet KPI (4 KPI + giá trị tồn kho) + 1 sheet mỗi
    /// biểu đồ BĐ1–BĐ6. Hàng 1 là tiêu đề cột; tiền ghi dạng số (định dạng N0),
    /// đơn vị ghi ở tiêu đề cột.</summary>
    public static XLWorkbook BuildDashboardWorkbook(DashboardData data, DashboardFilter filter)
    {
        var wb = new XLWorkbook();
        var kpi = wb.AddWorksheet("KPI");
        kpi.Cell("A1").Value = "Chỉ tiêu";
        kpi.Cell("B1").Value = "Giá trị";
        kpi.Cell("A2").Value = "Việc đang mở";
        kpi.Cell("B2").Value = data.Kpis.OpenCount;
        kpi.Cell("A3").Value = "Việc trễ hạn";
        kpi.Cell("B3").Value = data.Kpis.OverdueCount;
        kpi.Cell("A4").Value = "Việc chờ nghiệm thu";
        kpi.Cell("B4").Value = data.Kpis.WaitingCount;
        kpi.Cell("A5").Value = "Việc hoàn thành";
        kpi.Cell("B5").Value = data.Kpis.CompletedCount;
        kpi.Cell("A6").Value = "Giá trị tồn kho (đ)";
        if (data.Kpis.StockValue is not null)
        {
            kpi.Cell("B6").Value = data.Kpis.StockValue.Value;
            kpi.Cell("B6").Style.NumberFormat.Format = "#,##0";
        }
        else
        {
            kpi.Cell("B6").Value = "Chưa đủ dữ liệu đơn giá nhập";
        }
        kpi.Cell("A7").Value = "Giai đoạn thi công";
        kpi.Cell("B7").Value = filter.Stage is null ? "Tất cả" : StageNames.NameOf(filter.Stage.Value);
        kpi.Cell("A8").Value = "Kỳ báo cáo";
        kpi.Cell("B8").Value = filter.Period switch
        {
            ReportPeriod.Ngay => "Ngày",
            ReportPeriod.Tuan => "Tuần",
            ReportPeriod.Thang => "Tháng",
            _ => "Tất cả",
        };
        kpi.Columns().AdjustToContents();

        var bd1 = wb.AddWorksheet("BĐ1 Trạng thái");
        bd1.Cell("A1").Value = "Trạng thái";
        bd1.Cell("B1").Value = "Số việc";
        bd1.Cell("C1").Value = "Tỉ lệ (%)";
        var r = 2;
        foreach (var s in data.ByStatus)
        {
            bd1.Cell(r, 1).Value = TaskStatusNames.NameOf(s.Status);
            bd1.Cell(r, 2).Value = s.Count;
            bd1.Cell(r, 3).Value = s.Percent;
            r++;
        }
        bd1.Columns().AdjustToContents();

        var bd2 = wb.AddWorksheet("BĐ2 Quá hạn");
        bd2.Cell("A1").Value = "Người làm";
        bd2.Cell("B1").Value = "Việc quá hạn";
        r = 2;
        foreach (var p in data.OverdueByPerson)
        {
            bd2.Cell(r, 1).Value = p.UserName;
            bd2.Cell(r, 2).Value = p.Count;
            r++;
        }
        bd2.Columns().AdjustToContents();

        var bd3 = wb.AddWorksheet("BĐ3 Hoàn thành theo tuần");
        bd3.Cell("A1").Value = "Tuần (từ thứ Hai)";
        bd3.Cell("B1").Value = "Việc hoàn thành";
        r = 2;
        foreach (var w in data.CompletedByWeek)
        {
            bd3.Cell(r, 1).Value = w.WeekStart.ToString("dd/MM/yyyy");
            bd3.Cell(r, 2).Value = w.Count;
            r++;
        }
        bd3.Columns().AdjustToContents();

        var bd4 = wb.AddWorksheet("BĐ4 Chờ nghiệm thu");
        bd4.Cell("A1").Value = "Việc";
        bd4.Cell("B1").Value = "Dự án";
        bd4.Cell("C1").Value = "Chờ (ngày)";
        r = 2;
        foreach (var w in data.WaitingTop)
        {
            bd4.Cell(r, 1).Value = w.Title;
            bd4.Cell(r, 2).Value = w.ProjectName;
            bd4.Cell(r, 3).Value = w.DaysWaiting;
            r++;
        }
        bd4.Columns().AdjustToContents();

        var bd5 = wb.AddWorksheet("BĐ5 Tiến độ dự án");
        bd5.Cell("A1").Value = "Dự án";
        bd5.Cell("B1").Value = "Thực tế (%)";
        bd5.Cell("C1").Value = "Kế hoạch (%)";
        bd5.Cell("D1").Value = "Việc quá hạn";
        bd5.Cell("E1").Value = "Cờ";
        r = 2;
        foreach (var p in data.ByProject)
        {
            bd5.Cell(r, 1).Value = p.ProjectName;
            bd5.Cell(r, 2).Value = p.Percent;
            if (p.PlannedPercent is not null) bd5.Cell(r, 3).Value = p.PlannedPercent.Value;
            bd5.Cell(r, 4).Value = p.OverdueCount;
            bd5.Cell(r, 5).Value = GanttFlagNames.NameOf(p.Flag);
            r++;
        }
        bd5.Columns().AdjustToContents();

        var bd6 = wb.AddWorksheet("BĐ6 Vật tư thiếu");
        bd6.Cell("A1").Value = "Vật tư";
        bd6.Cell("B1").Value = "Số đề xuất thiếu";
        r = 2;
        foreach (var s in data.Shortages)
        {
            bd6.Cell(r, 1).Value = s.Name;
            bd6.Cell(r, 2).Value = s.Count;
            r++;
        }
        bd6.Columns().AdjustToContents();

        return wb;
    }

    /// <summary>Báo cáo S4: sheet Tổng quan (tiến độ + kế hoạch + cờ + dải tiền nhân
    /// công + 4 thẻ số) + sheet Danh sách việc (tối đa 10, việc tắc trước).</summary>
    public static XLWorkbook BuildProjectWorkbook(ProjectOverview ov)
    {
        var wb = new XLWorkbook();
        var s = wb.AddWorksheet("Tổng quan");
        s.Cell("A1").Value = "Dự án";
        s.Cell("B1").Value = ov.Project.Name;
        s.Cell("A2").Value = "Tiến độ thực tế (%)";
        s.Cell("B2").Value = ov.ActualPercent;
        s.Cell("A3").Value = "Kế hoạch (%)";
        if (ov.PlannedPercent is not null) s.Cell("B3").Value = ov.PlannedPercent.Value;
        else s.Cell("B3").Value = "Chưa chốt kế hoạch";
        s.Cell("A4").Value = "Cờ";
        s.Cell("B4").Value = GanttFlagNames.NameOf(ov.Flag);
        s.Cell("A5").Value = "Chi phí nhân công (đ)";
        s.Cell("B5").Value = ov.LaborCostTotal;
        s.Cell("B5").Style.NumberFormat.Format = "#,##0";
        s.Cell("A6").Value = "Việc quá hạn";
        s.Cell("B6").Value = ov.Overdue;
        s.Cell("A7").Value = "Việc chờ nghiệm thu";
        s.Cell("B7").Value = ov.Waiting;
        s.Cell("A8").Value = "Vật tư thiếu";
        s.Cell("B8").Value = ov.MaterialShortage;
        s.Cell("A9").Value = "Hoàn thành tuần này";
        s.Cell("B9").Value = ov.DoneThisWeek;
        s.Columns().AdjustToContents();

        var t = wb.AddWorksheet("Danh sách việc");
        t.Cell("A1").Value = "Mã việc";
        t.Cell("B1").Value = "Tên việc";
        t.Cell("C1").Value = "Trạng thái";
        t.Cell("D1").Value = "Hạn";
        t.Cell("E1").Value = "Tiến độ (%)";
        t.Cell("F1").Value = "Chi phí nhân công (đ)";
        var r = 2;
        foreach (var task in ov.Tasks)
        {
            t.Cell(r, 1).Value = task.Code;
            t.Cell(r, 2).Value = task.Title;
            t.Cell(r, 3).Value = TaskStatusNames.NameOf(task.Status);
            t.Cell(r, 4).Value = task.DueDate.ToString("dd/MM/yyyy");
            t.Cell(r, 5).Value = task.ChecklistPercent;
            t.Cell(r, 6).Value = task.LaborCost;
            t.Cell(r, 6).Style.NumberFormat.Format = "#,##0";
            r++;
        }
        t.Columns().AdjustToContents();

        return wb;
    }
}
