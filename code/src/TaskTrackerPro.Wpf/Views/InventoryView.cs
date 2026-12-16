using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R10 — S8 Kho (spec V2.1 §C-S8, §D3; quyết việc 103 (11)/(12)): bảng vật tư với
/// cột "Đang giữ chỗ" + "Tồn khả dụng" (Tồn cuối − Giữ chỗ; ≤ 0 thì RedText, tồn âm
/// tạm thời hiện đỏ, không chặn) + "Giá trị tồn" (Tồn × AvgCost, chỉ Quản lý/Admin +
/// Thủ kho — các vai trò khác ẩn cột) + khối "Cần mua — Đề xuất mua hàng (PO)" chỉ
/// GỢI Ý (tồn khả dụng &lt; nhu cầu hợp đồng Đã ký, cả thiếu một phần; nút
/// [Tạo phiếu nhập] mở S10 đã điền sẵn mã + số còn thiếu, không tự tạo đơn) +
/// ô chi tiết vật tư 3 tab (Thông tin · Phiếu nhập/xuất · Giữ chỗ) + AvgCost +
/// 2 mức cảnh báo (thiếu một phần / thiếu hẳn) + xác nhận khi xóa vật tư còn tồn.
/// </summary>
public sealed class InventoryView : UserControl
{
    private readonly AppDb _db;
    private readonly Func<User> _currentUser;
    private readonly Action<long, double> _onCreateSlip;
    private readonly StockService _svc;
    private readonly ReservationService _reservations;
    private readonly TextBox _searchBox = new() { FontSize = 14, Height = 40, Width = 200 };
    private readonly ComboBox _filterBox = new() { FontSize = 14, Height = 40, Width = 180 };
    private readonly StackPanel _rowsPanel = new();
    private readonly StackPanel _poPanel = new();
    private readonly TextBlock _countText = new() { FontSize = 14 };
    private readonly TextBlock _poCountText = new() { FontSize = 14 };
    private readonly TextBlock _errorText = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };
    private readonly TabControl _detailTabs = new() { Margin = new Thickness(0, 8, 0, 0) };
    private readonly StackPanel _infoLines = new();
    private readonly StackPanel _slipLines = new();
    private readonly StackPanel _reservationLines = new();
    private readonly Button _deleteButton = new() { Content = "Xóa vật tư", Style = TaskCard.TryStyle("SecondaryButton") };
    private readonly TextBlock _detailTitle = new() { FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 16, 0, 0) };
    private MaterialStockRow? _selected;
    private bool _canSeeValue;
    private Grid _headerGrid = null!;

    public InventoryView(AppDb db, Func<User> currentUser, Action<long, double> onCreateSlip)
    {
        _db = db;
        _currentUser = currentUser;
        _onCreateSlip = onCreateSlip;
        _svc = new StockService(db);
        _reservations = new ReservationService(db);
        Build();
        Refresh();
    }

    private static string Money(double v) =>
        string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:N0} đ", v);

    private void Build()
    {
        var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var stack = new StackPanel { Margin = new Thickness(16) };
        root.Content = stack;
        Content = root;

        var title = new TextBlock { Text = "Kho", FontSize = 22, FontWeight = FontWeights.Bold };
        stack.Children.Add(title);
        var desc = new TextBlock
        {
            Text = "Tồn kho vật tư — số hiện là số có thể dùng (tồn khả dụng = tồn cuối − đang giữ chỗ). Phiếu Lưu tạm chưa trừ/cộng tồn.",
            FontSize = 14,
            Margin = new Thickness(0, 4, 0, 12),
        };
        desc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        stack.Children.Add(desc);

        var filterRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        filterRow.Children.Add(FilterLabel("Tìm mã/tên:"));
        _searchBox.TextChanged += (_, _) => Refresh();
        filterRow.Children.Add(_searchBox);
        filterRow.Children.Add(FilterLabel("Lọc:"));
        _filterBox.ItemsSource = new[] { "Tất cả", "Thiếu hàng (khả dụng < nhu cầu)", "Dưới định mức" };
        _filterBox.SelectedIndex = 0;
        _filterBox.SelectionChanged += (_, _) => Refresh();
        filterRow.Children.Add(_filterBox);
        stack.Children.Add(filterRow);

        _countText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _countText.Margin = new Thickness(0, 0, 0, 8);
        stack.Children.Add(_countText);

        _headerGrid = BuildHeaderRow();
        stack.Children.Add(_headerGrid);
        stack.Children.Add(_rowsPanel);

        var poTitle = new TextBlock { Text = "Cần mua — Đề xuất mua hàng (PO)", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 16, 0, 4) };
        stack.Children.Add(poTitle);
        var poDesc = new TextBlock
        {
            Text = "Chỉ gợi ý — không tự tạo đơn đặt hàng. Bấm [Tạo phiếu nhập] để mở phiếu nhập nháp đã điền sẵn mã + số còn thiếu (vẫn phải nhập đơn giá + xác nhận).",
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 8),
        };
        poDesc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        stack.Children.Add(poDesc);
        _poCountText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _poCountText.Margin = new Thickness(0, 0, 0, 8);
        stack.Children.Add(_poCountText);
        stack.Children.Add(_poPanel);

        stack.Children.Add(_detailTitle);
        var infoTab = new TabItem { Header = "Thông tin", Content = new ScrollViewer { Content = _infoLines, MaxHeight = 260 } };
        var slipTab = new TabItem { Header = "Phiếu nhập/xuất", Content = new ScrollViewer { Content = _slipLines, MaxHeight = 260 } };
        var resTab = new TabItem { Header = "Giữ chỗ", Content = new ScrollViewer { Content = _reservationLines, MaxHeight = 260 } };
        _detailTabs.Items.Add(infoTab);
        _detailTabs.Items.Add(slipTab);
        _detailTabs.Items.Add(resTab);
        stack.Children.Add(_detailTabs);

        var actionRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        _deleteButton.Click += (_, _) => DoDelete();
        actionRow.Children.Add(_deleteButton);
        stack.Children.Add(actionRow);

        _errorText.Foreground = TaskCard.Brush("RedText", "#DC2626");
        _errorText.Margin = new Thickness(0, 8, 0, 0);
        stack.Children.Add(_errorText);
    }

    private static TextBlock FilterLabel(string text) => new()
    {
        Text = text,
        FontSize = 14,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(0, 0, 6, 0),
    };

    private Grid BuildHeaderRow()
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        AddColumns(grid);
        return grid;
    }

    /// <summary>Dựng lại các ô tiêu đề trong Refresh() — _canSeeValue chỉ có sau
    /// Refresh() (:182). Khi không được xem tiền thì KHÔNG thêm ô "Giá trị tồn":
    /// chỉ đặt Visibility.Collapsed là không đủ, vì check R10d đọc cây logic
    /// (UiChecks.Descendants, không xét Visibility) nên vẫn thấy TextBlock đã
    /// Collapse. Đồng thời thu cột 6 về Width 0 để không để lại khoảng trống 130px.</summary>
    private void RefreshHeaderRow()
    {
        _headerGrid.Children.Clear();
        _headerGrid.ColumnDefinitions[6].Width =
            _canSeeValue ? new GridLength(130) : new GridLength(0);
        _headerGrid.Children.Add(Cell("Mã", 0, bold: true));
        _headerGrid.Children.Add(Cell("Tên vật tư", 1, bold: true));
        _headerGrid.Children.Add(Cell("ĐVT", 2, bold: true));
        _headerGrid.Children.Add(Cell("Tồn cuối", 3, bold: true, right: true));
        _headerGrid.Children.Add(Cell("Đang giữ chỗ", 4, bold: true, right: true));
        _headerGrid.Children.Add(Cell("Tồn khả dụng", 5, bold: true, right: true));
        if (_canSeeValue)
            _headerGrid.Children.Add(Cell("Giá trị tồn", 6, bold: true, right: true));
        _headerGrid.Children.Add(Cell("Cảnh báo", 7, bold: true));
    }

    private void AddColumns(Grid grid)
    {
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
    }

    private TextBlock Cell(string text, int col, bool bold = false, bool right = false, bool red = false)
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
        if (red) tb.Foreground = TaskCard.Brush("RedText", "#DC2626");
        Grid.SetColumn(tb, col);
        return tb;
    }

    public void Refresh()
    {
        _errorText.Text = "";
        _canSeeValue = _svc.CanSeeStockValue(_currentUser());
        List<MaterialStockRow> rows;
        List<PurchaseSuggestion> suggestions;
        try
        {
            rows = _svc.ListMaterialStock(_currentUser());
            suggestions = _svc.ListPurchaseSuggestions();
        }
        catch (Exception ex)
        {
            _errorText.Text = "Không tải được kho: " + ex.Message;
            rows = new List<MaterialStockRow>();
            suggestions = new List<PurchaseSuggestion>();
        }

        var query = string.IsNullOrWhiteSpace(_searchBox.Text) ? null : _searchBox.Text.Trim();
        if (query is not null)
            rows = rows.Where(r => r.Material.Code.Contains(query, StringComparison.OrdinalIgnoreCase)
                || r.Material.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        if (_filterBox.SelectedIndex == 1)
            rows = rows.Where(r => _svc.NeedStatus(r.Material.Id) != PurchaseNeed.Du).ToList();
        else if (_filterBox.SelectedIndex == 2)
            rows = rows.Where(r => _svc.StockStatusFor(r.Material.Id) != StockStatus.Du).ToList();

        var totalValue = rows.Where(r => r.Value.HasValue).Sum(r => r.Value!.Value);
        _countText.Text = _canSeeValue
            ? $"{rows.Count} vật tư · Giá trị tồn kho: {Money(totalValue)}"
            : $"{rows.Count} vật tư";

        RefreshHeaderRow();

        _rowsPanel.Children.Clear();
        foreach (var row in rows)
        {
            var grid = new Grid { MinHeight = 40, Cursor = Cursors.Hand };
            AddColumns(grid);
            grid.ColumnDefinitions[6].Width =
                _canSeeValue ? new GridLength(130) : new GridLength(0);
            var m = row.Material;
            grid.Children.Add(Cell(m.Code, 0));
            grid.Children.Add(Cell(m.Name, 1));
            grid.Children.Add(Cell(m.Unit, 2));
            // Tồn âm tạm thời (quyết việc 103 (11)) hiện đỏ, không chặn.
            grid.Children.Add(Cell(StockService.FormatQty(row.Stock), 3, right: true, red: row.Stock < 0));
            grid.Children.Add(Cell(StockService.FormatQty(row.Reserved), 4, right: true));
            grid.Children.Add(Cell(StockService.FormatQty(row.Available), 5, bold: true, right: true, red: row.Available <= 0));
            if (_canSeeValue)
                grid.Children.Add(Cell(Money(row.Value!.Value), 6, right: true));
            var status = _svc.StockStatusFor(m.Id);
            var need = _svc.NeedStatus(m.Id);
            var warn = status == StockStatus.Du
                ? (need == PurchaseNeed.ThieuMotPhan ? "Thiếu một phần" : need == PurchaseNeed.ThieuHan ? "Thiếu hẳn" : "")
                : StockStatusNames.NameOf(status) +
                    (need == PurchaseNeed.ThieuMotPhan ? " · Thiếu một phần" : need == PurchaseNeed.ThieuHan ? " · Thiếu hẳn" : "");
            grid.Children.Add(Cell(warn, 7, red: status != StockStatus.Du || need != PurchaseNeed.Du));
            var captured = row;
            grid.MouseLeftButtonUp += (_, _) => Select(captured);
            if (_selected?.Material.Id == row.Material.Id)
                grid.Background = TaskCard.Brush("SelectedBg", "#E8EAF6");
            _rowsPanel.Children.Add(grid);
        }

        _poCountText.Text = suggestions.Count == 0
            ? "Không có vật tư thiếu hàng."
            : $"{suggestions.Count} vật tư cần mua";
        _poPanel.Children.Clear();
        foreach (var s in suggestions)
        {
            var line = new Grid { MinHeight = 40 };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            line.Children.Add(Cell(s.Code, 0));
            line.Children.Add(Cell(s.Name, 1));
            line.Children.Add(Cell($"Khả dụng: {StockService.FormatQty(s.Available)}", 2, red: s.Available <= 0));
            line.Children.Add(Cell($"Nhu cầu: {StockService.FormatQty(s.Demand)}", 3));
            line.Children.Add(Cell($"Còn thiếu: {StockService.FormatQty(s.Shortage)}", 4, bold: true, red: true));
            line.Children.Add(Cell(string.IsNullOrWhiteSpace(s.LastSupplier) ? "" : $"NCC gần nhất: {s.LastSupplier}", 5));
            var create = new Button { Content = "Tạo phiếu nhập", Style = TaskCard.TryStyle("SecondaryButton") };
            var captured = s;
            create.Click += (_, _) => _onCreateSlip(captured.MaterialId, captured.Shortage);
            Grid.SetColumn(create, 6);
            line.Children.Add(create);
            _poPanel.Children.Add(line);
        }

        if (_selected is not null && rows.All(r => r.Material.Id != _selected.Material.Id))
            _selected = null;
        RefreshDetail();
    }

    private void Select(MaterialStockRow row)
    {
        _selected = row;
        Refresh();
    }

    private void RefreshDetail()
    {
        _infoLines.Children.Clear();
        _slipLines.Children.Clear();
        _reservationLines.Children.Clear();
        _deleteButton.IsEnabled = _selected is not null;
        if (_selected is null)
        {
            _detailTitle.Text = "Chi tiết vật tư";
            _infoLines.Children.Add(DetailLine("Chọn 1 vật tư trong bảng để xem chi tiết."));
            return;
        }

        var row = _selected;
        var m = row.Material;
        _detailTitle.Text = $"Chi tiết vật tư — {m.Code} · {m.Name}";
        AddInfo($"Mã: {m.Code} · Tên: {m.Name} · ĐVT: {m.Unit} · Nhóm: {MaterialGroupNames.NameOf(m.Group)}");
        AddInfo($"Tồn cuối: {StockService.FormatQty(row.Stock)} {m.Unit}");
        var reservations = _reservations.ListByMaterial(m.Id);
        var resText = reservations.Count == 0
            ? "Không giữ chỗ."
            : string.Join("; ", reservations.Select(r =>
                $"{StockService.FormatQty(r.Qty)} {m.Unit} (cho {ReservationSourceNames.NameOf(r.SourceType)} #{r.SourceId})"));
        AddInfo($"Đang giữ chỗ: {StockService.FormatQty(row.Reserved)} {m.Unit} — {resText}");
        AddInfo($"Tồn khả dụng: {StockService.FormatQty(row.Available)} {m.Unit}" +
            (row.Available <= 0 ? " — đã hết số có thể dùng" : ""));
        if (_canSeeValue)
            AddInfo($"Giá trị tồn: {Money(row.Value!.Value)}");
        if (_canSeeValue)
            AddInfo(m.AvgCost > 0
                ? $"Giá vốn bình quân: {Money(m.AvgCost)}/{m.Unit}"
                : "Giá vốn bình quân: Chưa đủ dữ liệu đơn giá nhập");
        AddInfo($"Mức cảnh báo: {(m.WarnLevel > 0 ? StockService.FormatQty(m.WarnLevel) : "chưa đặt")} · " +
            $"Mức nguy cấp: {(m.CriticalLevel > 0 ? StockService.FormatQty(m.CriticalLevel) : "chưa đặt")}");
        AddInfo($"Cảnh báo tồn: {StockStatusNames.NameOf(_svc.StockStatusFor(m.Id))}");
        var need = _svc.NeedStatus(m.Id);
        var demand = _svc.DemandQty(m.Id);
        AddInfo(need == PurchaseNeed.Du
            ? "Nhu cầu hợp đồng Đã ký: đủ"
            : need == PurchaseNeed.ThieuMotPhan
                ? $"Nhu cầu hợp đồng Đã ký: thiếu một phần (cần {StockService.FormatQty(demand)}, khả dụng {StockService.FormatQty(row.Available)})"
                : $"Nhu cầu hợp đồng Đã ký: thiếu hẳn (cần {StockService.FormatQty(demand)}, khả dụng {StockService.FormatQty(row.Available)})");

        var slips = _svc.ListSlips(new SlipFilter { MaterialId = m.Id });
        if (slips.Count == 0)
            _slipLines.Children.Add(DetailLine("Chưa có phiếu nhập/xuất nào cho vật tư này."));
        foreach (var s in slips)
            _slipLines.Children.Add(DetailLine(
                $"{s.Slip.Code} · {SlipTypeNames.NameOf(s.Slip.Type)} · {s.Slip.SlipDate:dd/MM/yyyy} · " +
                $"{StockService.FormatQty(s.Slip.Quantity)} {s.MaterialUnit} · {SlipStatusNames.NameOf(s.Slip.Status)} · " +
                $"Tồn sau phiếu: {StockService.FormatQty(s.StockAfter)}"));

        if (reservations.Count == 0)
            _reservationLines.Children.Add(DetailLine("Không có giữ chỗ nào cho vật tư này."));
        foreach (var r in reservations)
            _reservationLines.Children.Add(DetailLine(
                $"{StockService.FormatQty(r.Qty)} {m.Unit} · {ReservationSourceNames.NameOf(r.SourceType)} #{r.SourceId} · " +
                $"{r.CreatedAtUtc:dd/MM/yyyy}"));
    }

    private void AddInfo(string text) => _infoLines.Children.Add(DetailLine(text));

    private static TextBlock DetailLine(string text) => new()
    {
        Text = text,
        FontSize = 14,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 0, 0, 6),
    };

    private void DoDelete()
    {
        if (_selected is null) return;
        var row = _selected;
        var m = row.Material;
        _errorText.Text = "";
        // Hộp thoại xác nhận khi xóa vật tư còn tồn.
        if (row.Stock > 0)
        {
            var answer = MessageBox.Show(
                $"Vật tư {m.Code} — {m.Name} còn tồn {StockService.FormatQty(row.Stock)} {m.Unit}. Xóa vật tư này?",
                "Task Tracker Pro", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes) return;
        }

        try
        {
            _svc.DeleteMaterial(_currentUser(), m.Id);
            _selected = null;
            Refresh();
        }
        catch (RuleException ex)
        {
            _errorText.Text = ex.Message;
        }
    }
}
