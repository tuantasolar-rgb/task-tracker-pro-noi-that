using System.Globalization;
using ClosedXML.Excel;

namespace TaskTrackerPro.Core;

/// <summary>R17 — Kỳ báo cáo S17 (kế hoạch §2.16): Tháng này / Quý này / Năm nay / Tất cả.</summary>
public enum FinancePeriod { ThangNay = 0, QuyNay = 1, NamNay = 2, TatCa = 3 }

/// <summary>R17 — Bộ lọc S17: dự án (null = tất cả) + kỳ báo cáo.</summary>
public sealed record FinanceFilter(long? ProjectId, FinancePeriod Period)
{
    public static FinanceFilter All => new(null, FinancePeriod.TatCa);
}

/// <summary>R17 — 1 dòng bảng P&L theo dự án (Q-F1). Các cột tiền là null khi vai trò
/// hiện tại không được xem (Sale ẩn giá vốn/Lãi-Lỗ; Thủ kho ẩn biên — xem
/// <see cref="FinanceVisibility"/>): null = ẨN, không phải 0.
/// MarginPercent null khi doanh thu = 0 (biên không xác định — không chia cho 0).
/// E-S17 (SPEC-N11): 1 dự án có thể gom nhiều HĐ — <see cref="ProjectPlRow.ContractCount"/>
/// đếm số HĐ đã ký của dự án, <see cref="ProjectPlRow.DisplayName"/> hiện "Tên (N HĐ)"
/// khi N &gt; 1 để không ai đọc nhầm doanh thu tổng là của 1 HĐ; 1 HĐ thì vẫn "Tên (Mã HĐ)".</summary>
public sealed record ProjectPlRow(
    long? ProjectId, string ProjectName, long ContractId, string ContractCode, int ContractCount,
    long Revenue, double? MaterialCost, double? LaborCost, double? Cost, double? Profit,
    double? MarginPercent, string Flag)
{
    /// <summary>Nhãn dự án hiện ở bảng P&L / bản in / Excel (SPEC-N11).</summary>
    public string DisplayName => ContractCount > 1
        ? $"{ProjectName} ({ContractCount} HĐ)"
        : $"{ProjectName} ({ContractCode})";
}

/// <summary>R17 — 1 dòng bảng riêng "Chưa có hợp đồng — chưa tính P&L": doanh thu dự
/// kiến từ báo giá Đã duyệt, không cộng vào tổng.</summary>
public sealed record UnsignedProjectRow(long ProjectId, string ProjectName, string QuoteCode, long ExpectedRevenue);

/// <summary>R17 — 1 dòng top 5 mã tồn kho theo giá trị (Tồn × AvgCost).</summary>
public sealed record StockTopRow(long MaterialId, string Code, string Name, string Unit, double Stock, double Value);

/// <summary>R17 — Báo cáo P&L S17: 4 KPI + bảng theo dự án (sắp xếp biên % tăng dần,
/// biên không xác định xếp cuối) + bảng riêng chưa ký HĐ + khối giá trị tồn kho.
/// TotalCost/TotalProfit/AvgMarginPercent null khi vai trò không được xem.</summary>
public sealed record FinanceReport(
    FinanceVisibility Visibility,
    long TotalRevenue, double? TotalCost, double? TotalProfit, double? AvgMarginPercent,
    List<ProjectPlRow> Rows, List<UnsignedProjectRow> UnsignedProjects,
    double? TotalStockValue, List<StockTopRow> TopStock, int BelowThresholdCount);

/// <summary>
/// R17 — S17 Tài chính (P&L), spec V2.1 §C-S17/§D4/§F1, kế hoạch §2.16 (Q-F1/Q-F2):
/// Doanh thu = HĐ Đã ký + phụ lục Đã duyệt (qua <see cref="ContractService.RevenueForFinance"/>);
/// Giá vốn = phiếu xuất Hoàn thành × UnitCost snapshot + Σ LaborCost theo việc;
/// Lợi nhuận = Doanh thu − Giá vốn; Biên = Lợi nhuận / Doanh thu.
/// Chỉ tính dự án có HĐ Đã ký; dự án chưa ký → bảng riêng, không cộng vào tổng.
/// Cờ biên qua <see cref="MarginFlag.ForMargin"/> đọc ngưỡng từ AppSettings (S6) —
/// KHÔNG hard-code ngưỡng trong code tính toán. Ngưỡng đỏ vẫn TẠM (Q4): S17 không
/// tự bỏ nhãn "TẠM" ở S6, không tự chốt cứng.
/// Kỳ báo cáo cắt theo ngày: doanh thu theo ngày ký HĐ, vật tư theo ngày hoàn thành
/// phiếu, nhân công theo ngày hoàn thành việc — ngày tính theo giờ VN
/// (CompletedAtUtc +7 giờ, vòng F việc 129); việc/phiếu chưa hoàn thành chỉ tính
/// ở kỳ "Tất cả". Phiếu xuất không gắn việc (phiếu điều chỉnh ngược khi hủy) không
/// gắn được vào dự án nên không tính vào giá vốn.
/// </summary>
public sealed class FinanceService
{
    /// <summary>Cờ khi doanh thu = 0 (biên không xác định) — không phải vàng/đỏ.</summary>
    public const string NoMarginFlag = "Không xác định";

    private readonly AppDb _db;

    public FinanceService(AppDb db) => _db = db;

    /// <summary>Khoảng ngày của kỳ báo cáo (null = Tất cả — không cắt theo ngày).
    /// Quý: Q1 = T1–T3, Q2 = T4–T6, Q3 = T7–T9, Q4 = T10–T12.</summary>
    public static (DateOnly From, DateOnly To)? PeriodRange(FinancePeriod period, DateOnly today) =>
        period switch
        {
            FinancePeriod.ThangNay => (new DateOnly(today.Year, today.Month, 1), today),
            FinancePeriod.QuyNay => (new DateOnly(today.Year, ((today.Month - 1) / 3) * 3 + 1, 1), today),
            FinancePeriod.NamNay => (new DateOnly(today.Year, 1, 1), today),
            _ => null,
        };

    /// <summary>STD-N4 — "ngày hôm nay" mặc định của báo cáo: ngày theo giờ VN
    /// ứng với 1 thời điểm UTC cho trước. Tách thành hàm riêng để test khóa được
    /// mốc biên (LocalDate.Today() đọc DateTime.UtcNow trong hàm nên không ghim
    /// được mốc cố định); code chạy thật gọi DefaultToday(DateTime.UtcNow),
    /// tương đương LocalDate.Today().</summary>
    public static DateOnly DefaultToday(DateTime utcNow) => LocalDate.Today(utcNow);

    /// <summary>Báo cáo P&L. Giám sát/Thợ (không có finance.view lẫn quote.view) bị chặn
    /// ở đây (<see cref="RuleException"/>), không chỉ ẩn ở UI.</summary>
    public FinanceReport GetReport(User actor, FinanceFilter filter, DateOnly? today = null)
    {
        var visibility = FinanceVisibility.ForKeys(Authorization.PermissionsFor(_db, actor));
        if (!visibility.Revenue)
            throw new RuleException("Bạn không có quyền xem Tài chính.");
        var day = today ?? DefaultToday(DateTime.UtcNow);
        var range = PeriodRange(filter.Period, day);
        var settings = _db.LoadSettings();
        var contracts = new ContractService(_db);
        var quotes = new QuoteService(_db);
        var stock = new StockService(_db);

        var materialByProject = MaterialCostByProject(range);
        var laborByProject = LaborCostByProject(range);

        // Doanh thu theo dự án: gom các HĐ Đã ký theo dự án (qua Quote.ProjectId;
        // HĐ không gắn dự án thì gom theo chính HĐ đó, tên lấy từ HĐ).
        // E-S17 (SPEC-N11): giữ số HĐ gom vào dòng (ContractCount) — ContractId/Code
        // vẫn là HĐ đầu tiên (cú bấm dòng S17 mở HĐ đó, xem SPEC-N2).
        var byKey = new Dictionary<long, (long? ProjectId, string Name, long ContractId, string Code, int Count, long Revenue)>();
        foreach (var contract in contracts.List())
        {
            if (contract.Status is not (ContractStatus.DaKy or ContractStatus.HoanTatThanhToan))
                continue;
            if (range is not null && (contract.SignDate is null
                || contract.SignDate.Value < range.Value.From || contract.SignDate.Value > range.Value.To))
                continue;
            var quote = quotes.GetQuote(contract.QuoteId);
            var projectId = quote?.ProjectId;
            var key = projectId ?? -contract.Id;
            var name = projectId is null ? contract.ProjectName : ProjectName(projectId.Value) ?? contract.ProjectName;
            var revenue = contracts.RevenueForFinance(contract.Id);
            if (byKey.TryGetValue(key, out var acc))
                byKey[key] = acc with { Revenue = acc.Revenue + revenue, Count = acc.Count + 1 };
            else
                byKey[key] = (projectId, name, contract.Id, contract.Code, 1, revenue);
        }

        var rows = new List<ProjectPlRow>();
        foreach (var (projectId, name, contractId, code, count, revenue) in byKey.Values)
        {
            var material = projectId is null ? 0 : materialByProject.GetValueOrDefault(projectId.Value);
            var labor = projectId is null ? 0 : laborByProject.GetValueOrDefault(projectId.Value);
            var cost = material + labor;
            var profit = revenue - cost;
            // Kỳ có chọn: dự án chỉ hiện khi có doanh thu hoặc giá vốn trong kỳ.
            if (range is not null && revenue == 0 && cost == 0)
                continue;
            if (filter.ProjectId is not null && projectId != filter.ProjectId.Value)
                continue;
            double? margin = revenue == 0 ? null : profit / revenue * 100;
            var flag = margin is null
                ? NoMarginFlag
                : visibility.Margin ? MarginFlag.ForMargin(margin.Value, settings) : "";
            rows.Add(new ProjectPlRow(projectId, name, contractId, code, count, revenue,
                visibility.Cost ? material : null,
                visibility.Cost ? labor : null,
                visibility.Cost ? cost : null,
                visibility.Cost ? profit : null,
                visibility.Margin ? margin : null,
                flag));
        }

        // Sắp xếp biên % tăng dần (biên thấp nhất lên đầu); biên không xác định xếp cuối.
        rows = rows
            .OrderBy(r => r.MarginPercent ?? double.MaxValue)
            .ThenBy(r => r.ProjectName, StringComparer.Ordinal)
            .ToList();

        var totalRevenue = rows.Sum(r => r.Revenue);
        double? totalCost = visibility.Cost ? rows.Sum(r => r.Cost!.Value) : null;
        double? totalProfit = visibility.Cost ? rows.Sum(r => r.Profit!.Value) : null;
        double? avgMargin = visibility.Margin && totalRevenue > 0 && totalProfit is not null
            ? totalProfit.Value / totalRevenue * 100
            : null;
        var belowThreshold = visibility.Margin
            ? rows.Count(r => r.Flag is MarginFlag.Warn or MarginFlag.Red)
            : 0;

        var unsigned = UnsignedProjects();
        var totalStock = stock.TotalStockValue();
        var topStock = stock.ListMaterials()
            .Select(m => new StockTopRow(m.Id, m.Code, m.Name, m.Unit,
                stock.CurrentStock(m.Id), stock.StockValue(m.Id)))
            .Where(r => r.Value > 0)
            .OrderByDescending(r => r.Value)
            .ThenBy(r => r.Code, StringComparer.Ordinal)
            .Take(5)
            .ToList();

        return new FinanceReport(visibility, totalRevenue, totalCost, totalProfit, avgMargin,
            rows, unsigned, totalStock, topStock, belowThreshold);
    }

    /// <summary>Giá vốn vật tư theo dự án: Σ(Qty × UnitCost snapshot) của phiếu xuất
    /// Hoàn thành gắn việc (JOIN Tasks loại phiếu không gắn việc — phiếu điều chỉnh
    /// ngược khi hủy). UnitCost null (phiếu cũ migration) thì lấy AvgCost hiện tại.
    /// Ngày hoàn thành cắt theo giờ VN: date(CompletedAtUtc, '+7 hours')
    /// (vòng F việc 129) — phiếu hoàn thành 00:00–06:59 VN ngày mùng 1 thuộc kỳ mới.
    /// Việc 130, W5 (SPEC-G8): trừ lại phiếu ngược Nhập Hoàn thành có ReversesSlipId
    /// trỏ tới phiếu xuất gốc gắn việc — số trừ là Qty × UnitPrice của phiếu ngược
    /// (= UnitCost snapshot lúc xuất; phiếu ngược Nhập KHÔNG snapshot UnitCost nên
    /// COALESCE(UnitCost, UnitPrice, AvgCost) lấy đúng UnitPrice đó, không lấy
    /// AvgCost hiện tại — đã khóa bằng test R9). Kỳ có chọn: phiếu ngược tính theo
    /// ngày hoàn thành của CHÍNH nó (hủy tháng nào thì trừ ở tháng đó); kỳ "Tất cả"
    /// thì gốc trừ ngược = 0. Phiếu ngược cũ ReversesSlipId NULL không được trừ.</summary>
    private Dictionary<long, double> MaterialCostByProject((DateOnly From, DateOnly To)? range)
    {
        // Nối chuỗi thô kiểu """...""" + """...""" làm mất khoảng trắng ở chỗ nối
        // ("...Status = 1" + "GROUP BY..." → "1GROUP") nên dùng 1 chuỗi nội suy duy nhất.
        var dateFilter = range is null
            ? ""
            : " AND date(s.CompletedAtUtc, '+7 hours') >= $from AND date(s.CompletedAtUtc, '+7 hours') <= $to";
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"""
            SELECT t.ProjectId, COALESCE(SUM(s.Quantity * COALESCE(s.UnitCost, m.AvgCost)), 0)
            FROM StockSlips s JOIN Tasks t ON t.Id = s.TaskId JOIN Materials m ON m.Id = s.MaterialId
            WHERE s.Type = 1 AND s.Status = 1{dateFilter}
            GROUP BY t.ProjectId;
            """;
        if (range is not null)
        {
            cmd.Parameters.AddWithValue("$from", range.Value.From.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$to", range.Value.To.ToString("yyyy-MM-dd"));
        }

        using var r = cmd.ExecuteReader();
        var map = new Dictionary<long, double>();
        while (r.Read()) map[r.GetInt64(0)] = Convert.ToDouble(r.GetValue(1));

        // SPEC-G8: phiếu ngược Nhập của phiếu xuất đã hủy — trừ Qty × UnitPrice
        // (snapshot lúc xuất) khỏi dự án của phiếu gốc. Phiếu ngược của phiếu NHẬP
        // là loại Xuất, không vào đây (đã không tính từ trước).
        var reversalDateFilter = range is null
            ? ""
            : " AND date(r.CompletedAtUtc, '+7 hours') >= $from AND date(r.CompletedAtUtc, '+7 hours') <= $to";
        using var revCmd = _db.Conn.CreateCommand();
        revCmd.CommandText = $"""
            SELECT t.ProjectId, COALESCE(SUM(r.Quantity * COALESCE(r.UnitCost, r.UnitPrice, m.AvgCost)), 0)
            FROM StockSlips r JOIN StockSlips o ON o.Id = r.ReversesSlipId
                JOIN Tasks t ON t.Id = o.TaskId JOIN Materials m ON m.Id = r.MaterialId
            WHERE r.Type = 0 AND r.Status = 1 AND o.Type = 1 AND o.Status = 1{reversalDateFilter}
            GROUP BY t.ProjectId;
            """;
        if (range is not null)
        {
            revCmd.Parameters.AddWithValue("$from", range.Value.From.ToString("yyyy-MM-dd"));
            revCmd.Parameters.AddWithValue("$to", range.Value.To.ToString("yyyy-MM-dd"));
        }

        using var rr = revCmd.ExecuteReader();
        while (rr.Read())
        {
            var projectId = rr.GetInt64(0);
            map[projectId] = map.GetValueOrDefault(projectId) - Convert.ToDouble(rr.GetValue(1));
        }

        return map;
    }

    /// <summary>Chi phí nhân công theo dự án: Σ Tasks.LaborCost. Kỳ có chọn: chỉ việc
    /// hoàn thành trong kỳ (ngày hoàn thành theo giờ VN —
    /// date(CompletedAtUtc, '+7 hours'), vòng F việc 129); việc chưa hoàn thành chỉ tính
    /// ở kỳ "Tất cả".</summary>
    private Dictionary<long, double> LaborCostByProject((DateOnly From, DateOnly To)? range)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT ProjectId, COALESCE(SUM(LaborCost), 0) FROM Tasks WHERE LaborCost <> 0"
            + (range is null ? "" : " AND date(CompletedAtUtc, '+7 hours') >= $from AND date(CompletedAtUtc, '+7 hours') <= $to")
            + " GROUP BY ProjectId;";
        if (range is not null)
        {
            cmd.Parameters.AddWithValue("$from", range.Value.From.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$to", range.Value.To.ToString("yyyy-MM-dd"));
        }

        using var r = cmd.ExecuteReader();
        var map = new Dictionary<long, double>();
        while (r.Read()) map[r.GetInt64(0)] = Convert.ToDouble(r.GetValue(1));
        return map;
    }

    /// <summary>Bảng riêng "Chưa có hợp đồng": dự án có báo giá Đã duyệt mà chưa có HĐ
    /// Đã ký nào (kể cả HĐ Chưa ký/Hủy) — doanh thu dự kiến = tổng cộng báo giá.</summary>
    private List<UnsignedProjectRow> UnsignedProjects()
    {
        var quotes = new QuoteService(_db);
        var list = new List<UnsignedProjectRow>();
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT q.Id, q.Code, q.ProjectId, p.Name FROM Quotes q JOIN Projects p ON p.Id = q.ProjectId
            WHERE q.Status = 2 AND q.ProjectId IS NOT NULL
            AND NOT EXISTS (
                SELECT 1 FROM Contracts c JOIN Quotes q2 ON q2.Id = c.QuoteId
                WHERE q2.ProjectId = q.ProjectId AND c.Status IN (1, 2));
            """;
        using var r = cmd.ExecuteReader();
        var found = new List<(long QuoteId, string Code, long ProjectId, string Name)>();
        while (r.Read()) found.Add((r.GetInt64(0), r.GetString(1), r.GetInt64(2), r.GetString(3)));
        foreach (var (quoteId, code, projectId, name) in found)
        {
            var quote = quotes.GetQuote(quoteId)!;
            var expected = QuoteService.ComputeTotals(quote, quotes.ListItems(quoteId)).GrandTotal;
            list.Add(new UnsignedProjectRow(projectId, name, code, expected));
        }

        return list;
    }

    private string? ProjectName(long projectId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Name FROM Projects WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", projectId);
        return cmd.ExecuteScalar() as string;
    }

    /// <summary>Bản text báo cáo P&L (in/PDF qua PrintService.ExportPdf — text thuần,
    /// không cần WPF). Cột bị ẩn theo vai trò hiện "—".</summary>
    public static string RenderText(FinanceReport report)
    {
        var lines = new List<string>
        {
            "BÁO CÁO TÀI CHÍNH (P&L)",
            $"Tổng doanh thu: {MoneyFormat.Vnd(report.TotalRevenue)}",
            $"Tổng giá vốn: {(report.TotalCost is null ? "—" : MoneyFormat.Vnd(report.TotalCost.Value))}",
            $"Lợi nhuận gộp: {(report.TotalProfit is null ? "—" : MoneyFormat.Vnd(report.TotalProfit.Value))}",
            $"Biên lợi nhuận TB: {(report.AvgMarginPercent is null ? "—" : FormatPercent(report.AvgMarginPercent.Value))}",
        };
        if (report.BelowThresholdCount > 0)
            lines.Add($"{report.BelowThresholdCount} dự án dưới ngưỡng biên — xem chi tiết.");
        lines.Add("");
        lines.Add("Dự án | Doanh thu | Giá vốn | Lợi nhuận | Biên % | Cờ");
        foreach (var row in report.Rows)
        {
            lines.Add($"{row.DisplayName} | {MoneyFormat.Vnd(row.Revenue)} | " +
                $"{(row.Cost is null ? "—" : MoneyFormat.Vnd(row.Cost.Value))} | " +
                $"{(row.Profit is null ? "—" : MoneyFormat.Vnd(row.Profit.Value))} | " +
                $"{(row.MarginPercent is null ? "—" : FormatPercent(row.MarginPercent.Value))} | {row.Flag}");
        }

        if (report.UnsignedProjects.Count > 0)
        {
            lines.Add("");
            lines.Add("Chưa có hợp đồng — chưa tính P&L:");
            foreach (var u in report.UnsignedProjects)
                lines.Add($"- {u.ProjectName} ({u.QuoteCode}) — doanh thu dự kiến {MoneyFormat.Vnd(u.ExpectedRevenue)}");
        }

        lines.Add("");
        lines.Add(report.TotalStockValue is null
            ? "Giá trị tồn kho: Chưa đủ dữ liệu đơn giá nhập"
            : $"Giá trị tồn kho: {MoneyFormat.Vnd(report.TotalStockValue.Value)}");
        foreach (var top in report.TopStock)
            lines.Add($"- {top.Code} — {top.Name}: {MoneyFormat.Vnd(top.Value)}");
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>Biên % hiển thị: 2 chữ số thập phân tối đa, không dấu % thừa.</summary>
    public static string FormatPercent(double marginPercent) =>
        marginPercent.ToString("0.##", CultureInfo.InvariantCulture) + "%";
}

/// <summary>
/// R17 — Xuất báo cáo P&L ra Excel qua ClosedXML (mẫu <see cref="DashboardExport"/>):
/// sheet P&L (4 KPI) + sheet P&L theo dự án (đúng thứ tự sắp xếp biên tăng dần) +
/// sheet Chưa ký hợp đồng + sheet Tồn kho. Tiền ghi dạng số (định dạng #,##0).
/// Cột bị ẩn theo vai trò ghi "—" (không ghi số).
/// </summary>
public static class FinanceExport
{
    public static XLWorkbook BuildWorkbook(FinanceReport report, FinanceFilter filter)
    {
        var wb = new XLWorkbook();
        var kpi = wb.AddWorksheet("P&L");
        kpi.Cell("A1").Value = "Chỉ tiêu";
        kpi.Cell("B1").Value = "Giá trị";
        kpi.Cell("A2").Value = "Tổng doanh thu (đ)";
        kpi.Cell("B2").Value = report.TotalRevenue;
        kpi.Cell("B2").Style.NumberFormat.Format = "#,##0";
        kpi.Cell("A3").Value = "Tổng giá vốn (đ)";
        if (report.TotalCost is null) kpi.Cell("B3").Value = "—";
        else { kpi.Cell("B3").Value = report.TotalCost.Value; kpi.Cell("B3").Style.NumberFormat.Format = "#,##0"; }
        kpi.Cell("A4").Value = "Lợi nhuận gộp (đ)";
        if (report.TotalProfit is null) kpi.Cell("B4").Value = "—";
        else { kpi.Cell("B4").Value = report.TotalProfit.Value; kpi.Cell("B4").Style.NumberFormat.Format = "#,##0"; }
        kpi.Cell("A5").Value = "Biên lợi nhuận TB (%)";
        if (report.AvgMarginPercent is null) kpi.Cell("B5").Value = "—";
        else kpi.Cell("B5").Value = report.AvgMarginPercent.Value;
        kpi.Cell("A6").Value = "Kỳ báo cáo";
        kpi.Cell("B6").Value = filter.Period switch
        {
            FinancePeriod.ThangNay => "Tháng này",
            FinancePeriod.QuyNay => "Quý này",
            FinancePeriod.NamNay => "Năm nay",
            _ => "Tất cả",
        };
        kpi.Cell("A7").Value = "Dự án dưới ngưỡng biên";
        kpi.Cell("B7").Value = report.BelowThresholdCount;
        kpi.Columns().AdjustToContents();

        var rows = wb.AddWorksheet("P&L theo dự án");
        foreach (var (title, col) in new[] { ("Dự án", 1), ("Doanh thu (đ)", 2), ("Giá vốn (đ)", 3), ("Lợi nhuận (đ)", 4), ("Biên (%)", 5), ("Cờ", 6) })
            rows.Cell(1, col).Value = title;
        var r = 2;
        foreach (var row in report.Rows)
        {
            rows.Cell(r, 1).Value = row.DisplayName;
            rows.Cell(r, 2).Value = row.Revenue;
            rows.Cell(r, 2).Style.NumberFormat.Format = "#,##0";
            if (row.Cost is null) rows.Cell(r, 3).Value = "—";
            else { rows.Cell(r, 3).Value = row.Cost.Value; rows.Cell(r, 3).Style.NumberFormat.Format = "#,##0"; }
            if (row.Profit is null) rows.Cell(r, 4).Value = "—";
            else { rows.Cell(r, 4).Value = row.Profit.Value; rows.Cell(r, 4).Style.NumberFormat.Format = "#,##0"; }
            if (row.MarginPercent is null) rows.Cell(r, 5).Value = "—";
            else rows.Cell(r, 5).Value = row.MarginPercent.Value;
            rows.Cell(r, 6).Value = row.Flag;
            r++;
        }

        rows.Columns().AdjustToContents();

        var unsigned = wb.AddWorksheet("Chưa ký hợp đồng");
        unsigned.Cell("A1").Value = "Dự án";
        unsigned.Cell("B1").Value = "Báo giá";
        unsigned.Cell("C1").Value = "Doanh thu dự kiến (đ)";
        r = 2;
        foreach (var u in report.UnsignedProjects)
        {
            unsigned.Cell(r, 1).Value = u.ProjectName;
            unsigned.Cell(r, 2).Value = u.QuoteCode;
            unsigned.Cell(r, 3).Value = u.ExpectedRevenue;
            unsigned.Cell(r, 3).Style.NumberFormat.Format = "#,##0";
            r++;
        }

        unsigned.Columns().AdjustToContents();

        var stock = wb.AddWorksheet("Tồn kho");
        stock.Cell("A1").Value = "Giá trị tồn kho (đ)";
        if (report.TotalStockValue is null) stock.Cell("B1").Value = "Chưa đủ dữ liệu đơn giá nhập";
        else { stock.Cell("B1").Value = report.TotalStockValue.Value; stock.Cell("B1").Style.NumberFormat.Format = "#,##0"; }
        stock.Cell("A2").Value = "Mã";
        stock.Cell("B2").Value = "Tên vật tư";
        stock.Cell("C2").Value = "Tồn";
        stock.Cell("D2").Value = "Giá trị (đ)";
        r = 3;
        foreach (var top in report.TopStock)
        {
            stock.Cell(r, 1).Value = top.Code;
            stock.Cell(r, 2).Value = top.Name;
            stock.Cell(r, 3).Value = top.Stock;
            stock.Cell(r, 4).Value = top.Value;
            stock.Cell(r, 4).Style.NumberFormat.Format = "#,##0";
            r++;
        }

        stock.Columns().AdjustToContents();
        return wb;
    }
}
