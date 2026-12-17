using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R17 — S17 Tài chính (P&L) (spec V2.1 §C-S17, kế hoạch §2.16): lọc dự án + kỳ,
/// 4 KPI, bảng P&L theo dự án (biên % tăng dần — biên thấp nhất lên đầu), khối
/// "Giá trị tồn kho" + top 5, nút [Xuất báo cáo (in/PDF)] + [Xuất Excel].
/// Nối vào MainWindow.Show ở R18 (FinanceScreen, lazy — thay PlaceholderView tạm).
/// Ẩn theo vai trò: cột/bóng bị ẩn KHÔNG được thêm vào cây logic
/// (check đọc Descendants bất kể Visibility — bài học R10); quyền đã chặn ở tầng
/// service (<see cref="FinanceService.GetReport"/>), view chỉ không vẽ cột ẩn.
/// Bấm dòng → mở S14 của HĐ đó (callback showContract → MainWindow.ShowContract);
/// khi chưa nối callback thì mở danh sách HĐ chung (showScreen "Contracts").
/// [Xem kho] → S8. E-S17 (SPEC-N2): nhãn dòng dùng ProjectPlRow.DisplayName —
/// dự án nhiều HĐ hiện "Tên (N HĐ)" (SPEC-N11).
/// </summary>
public sealed class FinanceView : UserControl
{
    private readonly AppDb _db;
    private readonly Func<User> _currentUser;
    private readonly Action<string>? _showScreen;
    private readonly Action<long>? _showContract;
    private readonly FinanceService _svc;
    private readonly ComboBox _projectBox = new() { FontSize = 14, MinWidth = 220, Margin = new Thickness(0, 0, 12, 0) };
    private readonly ComboBox _periodBox = new() { FontSize = 14, MinWidth = 140 };
    private readonly StackPanel _kpiPanel = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
    private readonly TextBlock _warnText = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
    private readonly TextBlock _errorText = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _rowsPanel = new();
    private readonly StackPanel _unsignedPanel = new();
    private readonly StackPanel _stockPanel = new();
    private readonly StackPanel _buttonsPanel = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
    private List<(long? Id, string Name)> _projects = new();
    private bool _refreshing;

    /// <summary>Báo cáo đang hiển thị (để test đọc số thật không qua cây UI).</summary>
    public FinanceReport? CurrentReport { get; private set; }

    /// <summary>E-S17 (SPEC-N2): <paramref name="showContract"/> mở S14 đúng 1 HĐ
    /// (vòng nối dây nối sang MainWindow.ShowContract(long contractId)); bấm dòng
    /// gọi nó với ContractId của dòng, không mở danh sách HĐ chung nữa. Tham số
    /// tùy chọn để view cũ (chỉ truyền showScreen) vẫn chạy — khi đó bấm dòng giữ
    /// hành vi cũ (mở danh sách HĐ).</summary>
    public FinanceView(AppDb db, Func<User> currentUser, Action<string>? showScreen = null,
        Action<long>? showContract = null)
    {
        _db = db;
        _currentUser = currentUser;
        _showScreen = showScreen;
        _showContract = showContract;
        _svc = new FinanceService(db);
        Build();
        Refresh();
    }

    private static string Money(double v) => MoneyFormat.Vnd(v);

    private void Build()
    {
        var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var stack = new StackPanel { Margin = new Thickness(16) };
        root.Content = stack;
        Content = root;

        stack.Children.Add(new TextBlock { Text = "Tài chính", FontSize = 22, FontWeight = FontWeights.Bold });
        var desc = new TextBlock
        {
            Text = "Lãi/lỗ từng công trình — doanh thu, giá vốn, biên lợi nhuận.",
            FontSize = 14,
            Margin = new Thickness(0, 4, 0, 12),
        };
        desc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        // W6 (việc 130, bổ sung (c)): dòng mô tả nhắc giá vốn/Lãi-Lỗ/biên — chỉ
        // thêm vào cây khi user thấy được giá vốn hoặc biên (cùng điều kiện
        // FinanceService.GetReport đã dùng: Cost/Margin); Sale chỉ xem doanh thu
        // nên không thấy dòng này. KHÔNG dùng Visibility=Collapsed: check R17c
        // đọc Descendants (cây logic) bất kể Visibility — bài học R10 ở header.
        var descVisibility = FinanceVisibility.ForKeys(Authorization.PermissionsFor(_db, _currentUser()));
        if (descVisibility.Cost || descVisibility.Margin)
            stack.Children.Add(desc);

        _errorText.Foreground = TaskCard.Brush("RedText", "#DC2626");
        stack.Children.Add(_errorText);

        var filterRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        filterRow.Children.Add(new TextBlock
        {
            Text = "Dự án:",
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0),
        });
        _projectBox.SelectionChanged += (_, _) => Refresh();
        filterRow.Children.Add(_projectBox);
        filterRow.Children.Add(new TextBlock
        {
            Text = "Kỳ báo cáo:",
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0),
        });
        foreach (var label in new[] { "Tháng này", "Quý này", "Năm nay", "Tất cả" })
            _periodBox.Items.Add(label);
        _periodBox.SelectedIndex = 3;
        _periodBox.SelectionChanged += (_, _) => Refresh();
        filterRow.Children.Add(_periodBox);
        stack.Children.Add(filterRow);

        stack.Children.Add(_kpiPanel);
        _warnText.Foreground = TaskCard.Brush("YellowText", "#B45309");
        stack.Children.Add(_warnText);
        stack.Children.Add(_rowsPanel);
        stack.Children.Add(_unsignedPanel);
        stack.Children.Add(_stockPanel);
        stack.Children.Add(_buttonsPanel);
    }

    private FinancePeriod SelectedPeriod() => _periodBox.SelectedIndex switch
    {
        0 => FinancePeriod.ThangNay,
        1 => FinancePeriod.QuyNay,
        2 => FinancePeriod.NamNay,
        _ => FinancePeriod.TatCa,
    };

    private long? SelectedProjectId()
    {
        var index = _projectBox.SelectedIndex;
        if (index <= 0 || index > _projects.Count) return null;
        return _projects[index - 1].Id;
    }

    public void Refresh()
    {
        // Chống đệ quy: dựng lại Items của _projectBox đổi SelectedIndex → bắn
        // SelectionChanged → Refresh() lần nữa (mẫu _reloadingFilters ở DashboardView).
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            RefreshCore();
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void RefreshCore()
    {
        _errorText.Text = "";
        var user = _currentUser();
        var period = SelectedPeriod();
        // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO ở GetReport hiện đỏ,
        // không sập UI thread. Khối lệnh giữ nguyên thứ tự như trước.
        var report = ViewServiceCall.Run(() =>
        {
            // STD-G7 (việc 130 W2): chỉ gọi GetReport 1 lần — báo cáo hiển thị
            // suy ra từ báo cáo chưa lọc dự án (cùng kỳ) bằng FilterByProject,
            // thay cho lần gọi thứ 2 với FinanceFilter(selected, period).
            var forCombo = _svc.GetReport(user, new FinanceFilter(null, period));
            _projects = forCombo.Rows
                .Where(r => r.ProjectId is not null)
                .Select(r => (r.ProjectId, r.ProjectName))
                .Distinct()
                .OrderBy(p => p.ProjectName, StringComparer.Ordinal)
                .ToList();
            var selected = SelectedProjectId();
            _projectBox.Items.Clear();
            _projectBox.Items.Add("Tất cả dự án");
            foreach (var (_, name) in _projects) _projectBox.Items.Add(name);
            _projectBox.SelectedIndex = selected is null ? 0
                : _projects.FindIndex(p => p.Id == selected.Value) + 1;
            if (_projectBox.SelectedIndex < 0) _projectBox.SelectedIndex = 0;
            return selected is null
                ? forCombo
                : FilterByProject(forCombo, selected.Value);
        }, msg => _errorText.Text = msg);
        if (report is null)
        {
            CurrentReport = null;
            _kpiPanel.Children.Clear();
            _warnText.Text = "";
            _rowsPanel.Children.Clear();
            _unsignedPanel.Children.Clear();
            _stockPanel.Children.Clear();
            _buttonsPanel.Children.Clear();
            return;
        }

        CurrentReport = report;
        RefreshKpis(report);
        _warnText.Text = report.BelowThresholdCount > 0
            ? $"{report.BelowThresholdCount} dự án dưới ngưỡng biên — xem chi tiết."
            : "";
        RefreshRows(report);
        RefreshUnsigned(report);
        RefreshStock(report);
        RefreshButtons(report);
    }

    /// <summary>STD-G7 (việc 130 W2): báo cáo đã lọc 1 dự án, suy ra từ báo cáo
    /// chưa lọc (cùng kỳ) mà không gọi lại <see cref="FinanceService.GetReport"/>.
    /// Chỉ khác ở phần lọc theo dự án — công thức tổng/biên/cờ sao y
    /// <see cref="FinanceService.GetReport"/> (dòng đã sắp biên tăng dần nên lọc
    /// giữ nguyên thứ tự; UnsignedProjects/Tổng tồn kho/Top 5 không lọc theo dự
    /// án nên giữ nguyên; dòng ProjectId null bị loại như khi lọc ở service).</summary>
    private static FinanceReport FilterByProject(FinanceReport report, long projectId)
    {
        var rows = report.Rows.Where(r => r.ProjectId == projectId).ToList();
        var totalRevenue = rows.Sum(r => r.Revenue);
        double? totalCost = report.Visibility.Cost ? rows.Sum(r => r.Cost!.Value) : null;
        double? totalProfit = report.Visibility.Cost ? rows.Sum(r => r.Profit!.Value) : null;
        double? avgMargin = report.Visibility.Margin && totalRevenue > 0 && totalProfit is not null
            ? totalProfit.Value / totalRevenue * 100
            : null;
        var belowThreshold = report.Visibility.Margin
            ? rows.Count(r => r.Flag is MarginFlag.Warn or MarginFlag.Red)
            : 0;
        return report with
        {
            TotalRevenue = totalRevenue,
            TotalCost = totalCost,
            TotalProfit = totalProfit,
            AvgMarginPercent = avgMargin,
            Rows = rows,
            BelowThresholdCount = belowThreshold,
        };
    }

    private void RefreshKpis(FinanceReport report)
    {
        _kpiPanel.Children.Clear();
        AddKpi("Tổng doanh thu", Money(report.TotalRevenue));
        if (report.Visibility.Cost)
        {
            AddKpi("Tổng giá vốn", report.TotalCost is null ? "—" : Money(report.TotalCost.Value));
            AddKpi("Lợi nhuận gộp", report.TotalProfit is null ? "—" : Money(report.TotalProfit.Value));
        }

        if (report.Visibility.Margin)
            AddKpi("Biên lợi nhuận TB",
                report.AvgMarginPercent is null ? "—" : FinanceService.FormatPercent(report.AvgMarginPercent.Value));
    }

    private void AddKpi(string label, string value)
    {
        var card = new Border
        {
            BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 12, 16, 12),
            MinHeight = 110,
            MinWidth = 180,
            Margin = new Thickness(0, 0, 12, 0),
        };
        var inner = new StackPanel();
        var labelText = new TextBlock { Text = label, FontSize = 13 };
        labelText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        inner.Children.Add(labelText);
        inner.Children.Add(new TextBlock
        {
            Text = value,
            FontSize = 24,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 8, 0, 0),
        });
        card.Child = inner;
        _kpiPanel.Children.Add(card);
    }

    private void RefreshRows(FinanceReport report)
    {
        _rowsPanel.Children.Clear();
        if (report.Rows.Count == 0)
        {
            _rowsPanel.Children.Add(new TextBlock
            {
                Text = "Chưa có dự án nào ký hợp đồng — P&L sẽ hiện khi có hợp đồng đã ký.",
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12),
            });
            var openQuotes = new Button { Content = "Mở Báo giá", Padding = new Thickness(14, 6, 14, 6) };
            openQuotes.Click += (_, _) => _showScreen?.Invoke(Navigation.Quotes);
            _rowsPanel.Children.Add(openQuotes);
            return;
        }

        var header = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        AddPlColumns(header, report.Visibility);
        header.Children.Add(PlCell("Dự án", 0, bold: true));
        header.Children.Add(PlCell("Doanh thu", 1, bold: true, right: true));
        if (report.Visibility.Cost)
        {
            header.Children.Add(PlCell("Giá vốn", 2, bold: true, right: true));
            header.Children.Add(PlCell("Lợi nhuận gộp", 3, bold: true, right: true));
        }

        if (report.Visibility.Margin)
        {
            header.Children.Add(PlCell("Biên %", 4, bold: true, right: true));
            header.Children.Add(PlCell("Cờ", 5, bold: true));
        }

        _rowsPanel.Children.Add(header);

        foreach (var row in report.Rows)
        {
            var grid = new Grid { MinHeight = 56, Cursor = Cursors.Hand };
            AddPlColumns(grid, report.Visibility);
            grid.Children.Add(PlCell(row.DisplayName, 0));
            grid.Children.Add(PlCell(Money(row.Revenue), 1, right: true));
            if (report.Visibility.Cost)
            {
                grid.Children.Add(PlCell(row.Cost is null ? "—" : Money(row.Cost.Value), 2, right: true));
                grid.Children.Add(PlCell(row.Profit is null ? "—" : Money(row.Profit.Value), 3, right: true));
            }

            if (report.Visibility.Margin)
            {
                grid.Children.Add(PlCell(
                    row.MarginPercent is null ? "—" : FinanceService.FormatPercent(row.MarginPercent.Value),
                    4, right: true));
                var flagCell = PlCell(row.Flag, 5);
                if (row.Flag == MarginFlag.Red)
                    flagCell.Foreground = TaskCard.Brush("RedText", "#DC2626");
                else if (row.Flag == MarginFlag.Warn)
                    flagCell.Foreground = TaskCard.Brush("YellowText", "#B45309");
                grid.Children.Add(flagCell);
            }

            // E-S17 (SPEC-N2): bấm dòng mở S14 của HĐ của dự án đó (ContractId của
            // dòng), không mở danh sách HĐ chung. Chưa nối callback thì giữ hành vi cũ.
            grid.MouseLeftButtonUp += (_, _) =>
            {
                if (_showContract is not null) _showContract(row.ContractId);
                else _showScreen?.Invoke(Navigation.Contracts);
            };
            _rowsPanel.Children.Add(grid);
        }

        if (report.Visibility.Cost && report.Rows.All(r => r.MaterialCost is 0))
        {
            _rowsPanel.Children.Add(new TextBlock
            {
                Text = "Chưa có phiếu xuất hoàn thành.",
                FontSize = 14,
                Margin = new Thickness(0, 8, 0, 0),
            }.Also(t => t.Foreground = TaskCard.Brush("TextSub", "#5E6E83")));
        }
    }

    private static void AddPlColumns(Grid grid, FinanceVisibility visibility)
    {
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = visibility.Cost ? new GridLength(150) : new GridLength(0) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = visibility.Cost ? new GridLength(150) : new GridLength(0) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = visibility.Margin ? new GridLength(90) : new GridLength(0) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = visibility.Margin ? new GridLength(80) : new GridLength(0) });
    }

    private static TextBlock PlCell(string text, int col, bool bold = false, bool right = false)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontSize = 14,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        if (right) tb.TextAlignment = TextAlignment.Right;
        Grid.SetColumn(tb, col);
        return tb;
    }

    private void RefreshUnsigned(FinanceReport report)
    {
        _unsignedPanel.Children.Clear();
        if (report.UnsignedProjects.Count == 0) return;
        _unsignedPanel.Children.Add(new TextBlock
        {
            Text = "Chưa có hợp đồng — chưa tính P&L",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 16, 0, 6),
        });
        foreach (var u in report.UnsignedProjects)
        {
            var line = new TextBlock
            {
                Text = $"{u.ProjectName} ({u.QuoteCode}) — doanh thu dự kiến {Money(u.ExpectedRevenue)}",
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 4),
            };
            line.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            _unsignedPanel.Children.Add(line);
        }
    }

    private void RefreshStock(FinanceReport report)
    {
        _stockPanel.Children.Clear();
        if (!report.Visibility.Cost) return;
        _stockPanel.Children.Add(new TextBlock
        {
            Text = "Giá trị tồn kho",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 16, 0, 6),
        });
        var total = new TextBlock
        {
            Text = report.TotalStockValue is null
                ? "Chưa đủ dữ liệu đơn giá nhập"
                : $"Tổng giá trị tồn kho: {Money(report.TotalStockValue.Value)}",
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 6),
        };
        total.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _stockPanel.Children.Add(total);
        foreach (var top in report.TopStock)
        {
            _stockPanel.Children.Add(new TextBlock
            {
                Text = $"{top.Code} — {top.Name}: {StockService.FormatQty(top.Stock)} {top.Unit} — {Money(top.Value)}",
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 4),
            });
        }

        var viewStock = new Button { Content = "Xem kho", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 6, 0, 0) };
        viewStock.Click += (_, _) => _showScreen?.Invoke(Navigation.Inventory);
        _stockPanel.Children.Add(viewStock);
    }

    private void RefreshButtons(FinanceReport report)
    {
        _buttonsPanel.Children.Clear();
        if (report.Rows.Count == 0) return;
        var print = new Button { Content = "Xuất báo cáo (in/PDF)", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
        print.Click += (_, _) => ExportPdf(report);
        var excel = new Button { Content = "Xuất Excel", Padding = new Thickness(14, 6, 14, 6) };
        excel.Click += (_, _) => ExportExcel(report);
        _buttonsPanel.Children.Add(print);
        _buttonsPanel.Children.Add(excel);
    }

    private void ExportPdf(FinanceReport report)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Xuất báo cáo tài chính PDF",
            FileName = $"bao-cao-tai-chinh-{DateTime.Now:yyyyMMdd}.pdf",
            Filter = "PDF|*.pdf",
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            PrintService.ExportPdf("Báo cáo Tài chính (P&L)", FinanceService.RenderText(report), dialog.FileName);
            _errorText.Text = $"Đã xuất PDF: {dialog.FileName}";
        }
        catch (Exception ex)
        {
            _errorText.Text = $"Không xuất được PDF: {ex.Message}";
        }
    }

    private void ExportExcel(FinanceReport report)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Xuất báo cáo tài chính Excel",
            FileName = $"bao-cao-tai-chinh-{DateTime.Now:yyyyMMdd}.xlsx",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            var period = SelectedPeriod();
            var projectId = SelectedProjectId();
            using var wb = FinanceExport.BuildWorkbook(report, new FinanceFilter(projectId, period));
            wb.SaveAs(dialog.FileName);
            _errorText.Text = $"Đã xuất Excel: {dialog.FileName}";
        }
        catch (Exception ex)
        {
            _errorText.Text = $"Không xuất được Excel: {ex.Message}";
        }
    }
}
