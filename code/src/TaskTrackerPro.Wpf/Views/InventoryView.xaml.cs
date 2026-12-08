// S8 — Kho (V1.3): bảng tồn kho + danh mục vật tư + khối Cần mua.
// Tồn tính tại chỗ (Tồn đầu + nhập − xuất), không lưu. Bấm 1 dòng → hộp chi tiết vật tư.
// Nút nhập/xuất/thêm/import chỉ Quản lý thấy (ẩn hẳn với thợ — V1.3-6).

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class InventoryView : UserControl, IRefreshable
{
    private InventoryService Inv => AppState.Inventory;
    private TaskService Svc => AppState.Tasks;
    private bool IsManager => Svc.CurrentUser.Role == Role.QuanLy;

    // Luồng S3 → S8 (V1.3-6): tên vật tư vừa báo thiếu + việc gắn đề xuất đó.
    // Dùng để hiện câu "Chưa có vật tư này trong kho." khi tên chưa có trong danh mục
    // và dòng kết quả kiểm tra tồn trong hộp chi tiết vật tư. Xóa sau khi hộp chi tiết đóng.
    private string? _checkName;
    private long? _checkTaskId;
    private bool _needsCollapsed;

    public InventoryView()
    {
        InitializeComponent();
        GroupFilter.Items.Add(new ComboBoxItem { Content = "Tất cả nhóm", Tag = null });
        foreach (MaterialGroup g in Enum.GetValues<MaterialGroup>())
            GroupFilter.Items.Add(new ComboBoxItem { Content = MaterialGroupNames.NameOf(g), Tag = g });
        StatusFilter.Items.Add(new ComboBoxItem { Content = "Tất cả trạng thái", Tag = null });
        StatusFilter.Items.Add(new ComboBoxItem { Content = "Tồn thấp", Tag = StockStatus.TonThap });
        StatusFilter.Items.Add(new ComboBoxItem { Content = "Nguy cấp", Tag = StockStatus.NguyCap });
        StatusFilter.Items.Add(new ComboBoxItem { Content = "Hết hàng", Tag = StockStatus.HetHang });
        StatusFilter.Items.Add(new ComboBoxItem { Content = "Đủ", Tag = StockStatus.Du });
        GroupFilter.SelectedIndex = 0;
        StatusFilter.SelectedIndex = 0;
    }

    public void Refresh()
    {
        // Nút quản lý ẩn hẳn với thợ (không hiện rồi báo "không có quyền").
        ImportButton.Visibility = IsManager ? Visibility.Visible : Visibility.Collapsed;
        ManagerButtons.Visibility = IsManager ? Visibility.Visible : Visibility.Collapsed;

        var filter = new MaterialFilter
        {
            Search = string.IsNullOrWhiteSpace(SearchBox.Text) ? null : SearchBox.Text,
            Group = (GroupFilter.SelectedItem as ComboBoxItem)?.Tag as MaterialGroup?,
            Status = (StatusFilter.SelectedItem as ComboBoxItem)?.Tag as StockStatus?,
        };
        var rows = Inv.ListMaterials(filter);
        var (total, low, criticalOrOut) = Inv.Summary();
        SummaryText.Text = $"{total} vật tư · {low} tồn thấp · {criticalOrOut} nguy cấp/hết hàng";

        ListPanel.Children.Clear();
        if (rows.Count == 0)
        {
            var noFilter = string.IsNullOrWhiteSpace(SearchBox.Text)
                && filter.Group is null && filter.Status is null;
            if (total == 0 && noFilter)
            {
                EmptyText.Text = "Chưa có vật tư nào trong kho.";
                EmptyButtons.Visibility = IsManager ? Visibility.Visible : Visibility.Collapsed;
                EmptyImportButton.Visibility = Visibility.Visible;
                EmptyClearButton.Visibility = Visibility.Collapsed;
            }
            else if (_checkName is not null && Inv.FindMaterialByName(_checkName) is null)
            {
                // V1.3-6: tên báo thiếu chưa có trong danh mục.
                EmptyText.Text = "Chưa có vật tư này trong kho.";
                EmptyButtons.Visibility = IsManager ? Visibility.Visible : Visibility.Collapsed;
                EmptyImportButton.Visibility = Visibility.Collapsed;
                EmptyClearButton.Visibility = Visibility.Visible;
            }
            else
            {
                EmptyText.Text = "Không có vật tư theo bộ lọc hiện tại.";
                EmptyButtons.Visibility = Visibility.Collapsed;
                EmptyClearButton.Visibility = Visibility.Visible;
            }
            EmptyPanel.Visibility = Visibility.Visible;
        }
        else
        {
            EmptyPanel.Visibility = Visibility.Collapsed;
            ListPanel.Children.Add(BuildHeaderRow());
            foreach (var (mat, stock, status) in rows)
                ListPanel.Children.Add(BuildRow(mat, stock, status));
        }

        RenderNeeds();
    }

    private void RenderNeeds()
    {
        var needs = Inv.GetNeedsToBuy();
        if (needs.Count == 0) { NeedsPanel.Visibility = Visibility.Collapsed; return; }
        NeedsPanel.Visibility = Visibility.Visible;
        NeedsTitle.Text = $"Cần mua ({needs.Count})";
        NeedsToggle.Content = _needsCollapsed ? "Mở rộng" : "Thu gọn";
        NeedsList.Children.Clear();
        if (_needsCollapsed) return;
        foreach (var n in needs)
        {
            var tasks = string.Join(", ", n.Tasks.Select(t => t.Title));
            if (n.MoreTaskCount > 0) tasks += $" (+{n.MoreTaskCount} việc nữa)";
            var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            line.Children.Add(new TextBlock
            {
                Text = $"{n.Name} — thiếu {InventoryService.FormatQty(n.TotalQuantity)} {n.Unit} · {tasks}",
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap
            });
            NeedsList.Children.Add(line);
        }
    }

    private static Grid BuildHeaderRow()
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        AddColumns(grid);
        grid.Children.Add(Cell("Mã", 0, bold: true));
        grid.Children.Add(Cell("Tên", 1, bold: true));
        grid.Children.Add(Cell("Nhóm", 2, bold: true));
        grid.Children.Add(Cell("Đơn vị", 3, bold: true));
        grid.Children.Add(Cell("Tồn hiện tại", 4, bold: true, right: true));
        grid.Children.Add(Cell("Trạng thái", 5, bold: true));
        return grid;
    }

    private Border BuildRow(Material m, double stock, StockStatus status)
    {
        var grid = new Grid();
        AddColumns(grid);
        grid.Children.Add(Cell(m.Code, 0));
        grid.Children.Add(Cell(m.Name, 1));
        grid.Children.Add(Cell(MaterialGroupNames.NameOf(m.Group), 2));
        grid.Children.Add(Cell(m.Unit, 3));
        grid.Children.Add(Cell($"{InventoryService.FormatQty(stock)} {m.Unit}", 4, right: true));
        grid.Children.Add(StatusCell(status, 5));
        var card = new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
            BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 10, 16, 10),
            Margin = new Thickness(0, 0, 0, 8),
            Child = grid,
            Cursor = System.Windows.Input.Cursors.Hand,
            ToolTip = "Bấm để xem chi tiết"
        };
        var materialId = m.Id;
        card.MouseLeftButtonUp += (_, _) => OpenDetail(materialId);
        return card;
    }

    private static void AddColumns(Grid grid)
    {
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
    }

    private static TextBlock Cell(string text, int col, bool bold = false, bool right = false)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            HorizontalAlignment = right ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0)
        };
        Grid.SetColumn(tb, col);
        return tb;
    }

    /// <summary>V1.3-5: vật tư đủ tồn KHÔNG gắn chip — chỉ cảnh báo mới gắn chip vàng/đỏ.</summary>
    private static UIElement StatusCell(StockStatus status, int col)
    {
        if (status == StockStatus.Du)
        {
            var none = new TextBlock { Text = "Đủ", FontSize = 14, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(none, col);
            return none;
        }
        var color = status == StockStatus.TonThap ? 0xF59E0B : 0xEF4444;
        var chip = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0x33, (byte)((color >> 16) & 0xFF), (byte)((color >> 8) & 0xFF), (byte)(color & 0xFF))),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 4, 10, 4),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = StockStatusNames.NameOf(status),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb((byte)((color >> 16) & 0xFF), (byte)((color >> 8) & 0xFF), (byte)(color & 0xFF)))
            }
        };
        Grid.SetColumn(chip, col);
        return chip;
    }

    private void OpenDetail(long materialId)
    {
        var dlg = new MaterialDetailDialog(materialId, _checkTaskId, _checkName);
        dlg.Owner = Window.GetWindow(this);
        dlg.ShowDialog();
        // Luồng kiểm tra tồn đã hiện xong trong hộp chi tiết — xóa trạng thái chờ.
        _checkName = null;
        _checkTaskId = null;
        if (dlg.SlipAction is SlipType type)
            AppState.Main.ShowSlip(type, materialId, dlg.SlipTaskId);
        else if (dlg.EditRequested)
            OpenMaterialDialog(materialId);
        else
            Refresh();
    }

    private void OpenMaterialDialog(long? materialId)
    {
        var dlg = new MaterialDialog(materialId);
        dlg.Owner = Window.GetWindow(this);
        if (dlg.ShowDialog() != true) return;
        AppState.MarkSaved();
        Refresh();
    }

    /// <summary>V1.3-6: S3 "Kiểm tra kho" / BĐ6 drill-down → S8 đã lọc đúng vật tư đó.
    /// taskId = việc gắn đề xuất báo thiếu (để hộp chi tiết gợi ý Xuất kho cho việc đó).</summary>
    public void ShowForMaterial(string name, long? taskId = null)
    {
        _checkName = name;
        _checkTaskId = taskId;
        SearchBox.Text = name;
        GroupFilter.SelectedIndex = 0;
        StatusFilter.SelectedIndex = 0;
        Refresh();
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) Refresh();
    }

    private void ClearFilter_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        GroupFilter.SelectedIndex = 0;
        StatusFilter.SelectedIndex = 0;
        _checkName = null;
        _checkTaskId = null;
        Refresh();
    }

    private void NeedsToggle_Click(object sender, RoutedEventArgs e)
    {
        _needsCollapsed = !_needsCollapsed;
        RenderNeeds();
    }

    private void Import_Click(object sender, RoutedEventArgs e) => AppState.Main.ShowSlip(SlipType.Nhap);

    private void Export_Click(object sender, RoutedEventArgs e) => AppState.Main.ShowSlip(SlipType.Xuat);

    private void AddMaterial_Click(object sender, RoutedEventArgs e) => OpenMaterialDialog(null);

    private void ImportExcel_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new ImportDialog();
        dlg.Owner = Window.GetWindow(this);
        dlg.ShowDialog();
        Refresh();
    }
}
