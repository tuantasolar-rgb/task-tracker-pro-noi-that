using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R9 — S9 Phiếu kho (spec V2.1 §C-S9, kế hoạch §2.10): bảng phiếu + lọc theo loại /
/// trạng thái / mã + hộp chi tiết (trạng thái + ngày/người hoàn thành + tồn sau phiếu)
/// + nút [Hoàn thành] / [Hủy] trên phiếu Lưu tạm (Hoàn thành → [Hủy] tạo phiếu điều
/// chỉnh ngược, phiếu gốc giữ nguyên) + [Xuất phiếu] in qua PrintService.
/// Phiếu đã lưu không sửa/không xóa (không có nút Sửa/Xóa).
/// </summary>
public sealed class SlipsView : UserControl
{
    private readonly AppDb _db;
    private readonly Func<User> _currentUser;
    private readonly Action _onCreateSlip;
    private readonly StockService _svc;
    private readonly ComboBox _typeFilter = new() { FontSize = 14, Height = 40, Width = 140 };
    private readonly ComboBox _statusFilter = new() { FontSize = 14, Height = 40, Width = 160 };
    private readonly TextBox _searchBox = new() { FontSize = 14, Height = 40, Width = 200 };
    private readonly StackPanel _rowsPanel = new();
    private readonly TextBlock _countText = new() { FontSize = 14 };
    private readonly TextBlock _errorText = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _detailLines = new();
    private readonly Button _completeButton = new() { Content = "Hoàn thành", Style = TaskCard.TryStyle("PrimaryButton"), Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _cancelButton = new() { Content = "Hủy", Style = TaskCard.TryStyle("SecondaryButton"), Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _printButton = new() { Content = "Xuất phiếu", Style = TaskCard.TryStyle("SecondaryButton") };
    private SlipRow? _selected;

    public SlipsView(AppDb db, Func<User> currentUser, Action onCreateSlip)
    {
        _db = db;
        _currentUser = currentUser;
        _onCreateSlip = onCreateSlip;
        _svc = new StockService(db);
        Build();
        Refresh();
    }

    private void Build()
    {
        var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var stack = new StackPanel { Margin = new Thickness(16) };
        root.Content = stack;
        Content = root;

        var titleRow = new Grid();
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = new TextBlock { Text = "Phiếu kho", FontSize = 22, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(title, 0);
        titleRow.Children.Add(title);
        var create = new Button { Content = "+ Tạo phiếu", Style = TaskCard.TryStyle("PrimaryButton") };
        create.Click += (_, _) => _onCreateSlip();
        Grid.SetColumn(create, 1);
        titleRow.Children.Add(create);
        stack.Children.Add(titleRow);

        var desc = new TextBlock
        {
            Text = "Lịch sử phiếu nhập/xuất — phiếu Lưu tạm chưa trừ/cộng tồn; chỉ phiếu Hoàn thành mới ghi kho. Phiếu đã lưu không sửa, không xóa.",
            FontSize = 14,
            Margin = new Thickness(0, 4, 0, 12),
        };
        desc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        stack.Children.Add(desc);

        var filterRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        filterRow.Children.Add(FilterLabel("Loại:"));
        _typeFilter.ItemsSource = new[] { "Tất cả", "Nhập", "Xuất" };
        _typeFilter.SelectedIndex = 0;
        _typeFilter.SelectionChanged += (_, _) => Refresh();
        filterRow.Children.Add(_typeFilter);
        filterRow.Children.Add(FilterLabel("Trạng thái:"));
        _statusFilter.ItemsSource = new[] { "Tất cả", "Lưu tạm", "Hoàn thành", "Đã hủy" };
        _statusFilter.SelectedIndex = 0;
        _statusFilter.SelectionChanged += (_, _) => Refresh();
        filterRow.Children.Add(_statusFilter);
        filterRow.Children.Add(FilterLabel("Tìm mã:"));
        _searchBox.TextChanged += (_, _) => Refresh();
        filterRow.Children.Add(_searchBox);
        stack.Children.Add(filterRow);

        _countText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _countText.Margin = new Thickness(0, 0, 0, 8);
        stack.Children.Add(_countText);

        stack.Children.Add(BuildHeaderRow());
        stack.Children.Add(_rowsPanel);

        var detailTitle = new TextBlock { Text = "Chi tiết phiếu", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 16, 0, 8) };
        stack.Children.Add(detailTitle);
        var detailBox = new Border
        {
            Background = TaskCard.Brush("CardBg", "#FFFFFF"),
            BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Child = _detailLines,
        };
        stack.Children.Add(detailBox);

        var actionRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        _completeButton.Click += (_, _) => DoComplete();
        _cancelButton.Click += (_, _) => DoCancel();
        _printButton.Click += (_, _) => DoPrint();
        actionRow.Children.Add(_completeButton);
        actionRow.Children.Add(_cancelButton);
        actionRow.Children.Add(_printButton);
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

    private static Grid BuildHeaderRow()
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        AddColumns(grid);
        grid.Children.Add(Cell("Mã phiếu", 0, bold: true));
        grid.Children.Add(Cell("Loại", 1, bold: true));
        grid.Children.Add(Cell("Ngày", 2, bold: true));
        grid.Children.Add(Cell("Vật tư", 3, bold: true));
        grid.Children.Add(Cell("Số lượng", 4, bold: true, right: true));
        grid.Children.Add(Cell("Trạng thái", 5, bold: true));
        grid.Children.Add(Cell("Việc / Nhà cung cấp", 6, bold: true));
        grid.Children.Add(Cell("Người tạo", 7, bold: true));
        return grid;
    }

    private static void AddColumns(Grid grid)
    {
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
    }

    private static TextBlock Cell(string text, int col, bool bold = false, bool right = false)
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

    public void Refresh()
    {
        _errorText.Text = "";
        var filter = new SlipFilter
        {
            Type = _typeFilter.SelectedIndex switch { 1 => SlipType.Nhap, 2 => SlipType.Xuat, _ => null },
            Status = _statusFilter.SelectedIndex switch
            {
                1 => SlipStatus.LuuTam,
                2 => SlipStatus.HoanThanh,
                3 => SlipStatus.DaHuy,
                _ => null,
            },
            Search = string.IsNullOrWhiteSpace(_searchBox.Text) ? null : _searchBox.Text,
        };
        List<SlipRow> rows;
        try
        {
            rows = _svc.ListSlips(filter);
        }
        catch (Exception ex)
        {
            _errorText.Text = "Không tải được phiếu kho: " + ex.Message;
            rows = new List<SlipRow>();
        }

        _countText.Text = $"{rows.Count} phiếu";
        _rowsPanel.Children.Clear();
        foreach (var row in rows)
        {
            var grid = new Grid { MinHeight = 40, Cursor = Cursors.Hand };
            AddColumns(grid);
            grid.Children.Add(Cell(row.Slip.Code, 0));
            grid.Children.Add(Cell(SlipTypeNames.NameOf(row.Slip.Type), 1));
            grid.Children.Add(Cell(row.Slip.SlipDate.ToString("dd/MM/yyyy"), 2));
            grid.Children.Add(Cell(row.MaterialName, 3));
            grid.Children.Add(Cell($"{StockService.FormatQty(row.Slip.Quantity)} {row.MaterialUnit}", 4, right: true));
            grid.Children.Add(Cell(SlipStatusNames.NameOf(row.Slip.Status), 5));
            grid.Children.Add(Cell(row.Slip.Type == SlipType.Xuat ? (row.TaskTitle ?? "") : row.Slip.Supplier, 6));
            grid.Children.Add(Cell(row.CreatedByName, 7));
            var captured = row;
            grid.MouseLeftButtonUp += (_, _) => Select(captured);
            if (_selected?.Slip.Id == row.Slip.Id)
                grid.Background = TaskCard.Brush("SelectedBg", "#E8EAF6");
            _rowsPanel.Children.Add(grid);
        }

        if (_selected is not null && rows.All(r => r.Slip.Id != _selected.Slip.Id))
            _selected = null;
        if (_selected is null && rows.Count > 0)
            _selected = rows[0];
        ShowDetail();
    }

    private void Select(SlipRow row)
    {
        _selected = row;
        _errorText.Text = "";
        Refresh();
    }

    private void ShowDetail()
    {
        _detailLines.Children.Clear();
        var canManage = Authorization.HasPermission(_db, _currentUser(), PermissionKeys.InventoryManage);
        if (_selected is null)
        {
            _detailLines.Children.Add(new TextBlock { Text = "Chưa có phiếu nào.", FontSize = 14 });
            _completeButton.IsEnabled = false;
            _cancelButton.IsEnabled = false;
            _printButton.IsEnabled = false;
            return;
        }

        var row = _selected;
        var s = row.Slip;
        var mat = _svc.GetMaterial(s.MaterialId);
        void Line(string label, string value) => _detailLines.Children.Add(new TextBlock
        {
            Text = $"{label}: {value}",
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 4),
            TextWrapping = TextWrapping.Wrap,
        });
        Line("Mã phiếu", s.Code);
        Line("Loại", SlipTypeNames.NameOf(s.Type));
        Line("Ngày", s.SlipDate.ToString("dd/MM/yyyy"));
        Line("Vật tư", $"{row.MaterialName} ({mat?.Code ?? ""})");
        Line("Số lượng", $"{StockService.FormatQty(s.Quantity)} {row.MaterialUnit}");
        Line("Trạng thái", SlipStatusNames.NameOf(s.Status));
        if (s.Type == SlipType.Xuat)
        {
            if (!string.IsNullOrWhiteSpace(row.TaskTitle)) Line("Việc thi công", row.TaskTitle);
            if (s.UnitCost.HasValue) Line("Giá vốn xuất", MoneyFormat.Vnd(s.UnitCost.Value));
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(s.Supplier)) Line("Nhà cung cấp", s.Supplier);
            if (s.UnitPrice.HasValue) Line("Đơn giá nhập", MoneyFormat.Vnd(s.UnitPrice.Value));
        }

        Line("Tồn sau phiếu", $"{StockService.FormatQty(row.StockAfter)} {row.MaterialUnit}");
        Line("Người tạo", row.CreatedByName);
        if (s.CompletedAtUtc.HasValue)
            Line("Ngày hoàn thành", s.CompletedAtUtc.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm"));
        if (s.CompletedById.HasValue)
            Line("Người hoàn thành", UserName(s.CompletedById.Value));
        if (!string.IsNullOrWhiteSpace(s.Note)) Line("Ghi chú", s.Note);

        _completeButton.IsEnabled = canManage && s.Status == SlipStatus.LuuTam;
        _completeButton.Visibility = s.Status == SlipStatus.LuuTam ? Visibility.Visible : Visibility.Collapsed;
        _cancelButton.IsEnabled = canManage && s.Status != SlipStatus.DaHuy;
        _cancelButton.Visibility = s.Status == SlipStatus.DaHuy ? Visibility.Collapsed : Visibility.Visible;
        _printButton.IsEnabled = true;
    }

    private string UserName(long userId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Name FROM Users WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", userId);
        return cmd.ExecuteScalar() as string ?? "?";
    }

    private void DoComplete()
    {
        if (_selected is null) return;
        try
        {
            _svc.Complete(_currentUser(), _selected.Slip.Id);
            _errorText.Text = "";
            Refresh();
        }
        catch (RuleException ex)
        {
            _errorText.Text = ex.Message;
        }
    }

    private void DoCancel()
    {
        if (_selected is null) return;
        try
        {
            _svc.Cancel(_currentUser(), _selected.Slip.Id);
            _errorText.Text = "";
            Refresh();
        }
        catch (RuleException ex)
        {
            _errorText.Text = ex.Message;
        }
    }

    private void DoPrint()
    {
        if (_selected is null) return;
        try
        {
            var row = _selected;
            var mat = _svc.GetMaterial(row.Slip.MaterialId);
            if (mat is null) return;
            var completedBy = row.Slip.CompletedById.HasValue ? UserName(row.Slip.CompletedById.Value) : null;
            var text = ExportTemplates.SlipText(row.Slip, mat, row.TaskTitle, row.CreatedByName, completedBy, row.StockAfter);
            var title = $"{(row.Slip.Type == SlipType.Nhap ? "Phiếu nhập kho" : "Phiếu xuất kho")} — {row.Slip.Code}";
            PrintService.Print(title, text);
        }
        catch (Exception ex)
        {
            _errorText.Text = "Không in được phiếu: " + ex.Message;
        }
    }
}
