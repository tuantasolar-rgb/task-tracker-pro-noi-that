// S9 — Phiếu kho (V1.3): danh sách phiếu nhập/xuất, mới nhất trước.
// Lọc: loại / vật tư / việc / khoảng ngày (Tuần này / 4 tuần qua / Tất cả) / tìm theo mã.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class SlipsView : UserControl, IRefreshable
{
    private InventoryService Inv => AppState.Inventory;
    private TaskService Svc => AppState.Tasks;
    /// <summary>V1.3-6 (F1): chỉ Quản lý thấy nút "+ Tạo phiếu" — thợ không thấy nút,
    /// không bấm vào S10 rồi mới bị chặn. Theo mẫu InventoryView.Refresh() ở S8.</summary>
    private bool IsManager => Svc.CurrentUser.Role == Role.QuanLy;
    private bool _reloading;

    // V2-15 T6 (J1): ô lọc dựng trong code (không còn trong XAML) để dùng mẫu hàng lọc
    // chung ViewHelper.FilterRow (§A6) — ô tìm 220px · dropdown 200px · nút
    // "Xóa bộ lọc" TextButton cuối hàng · số kết quả 13px TextSub.
    private readonly ComboBox TypeFilter = new() { Width = ViewHelper.FilterComboWidth };
    private readonly ComboBox MaterialFilter = new() { Width = ViewHelper.FilterComboWidth };
    private readonly ComboBox TaskFilter = new() { Width = ViewHelper.FilterComboWidth };
    private readonly ComboBox RangeFilter = new() { Width = ViewHelper.FilterComboWidth };
    private readonly TextBox SearchBox = new() { Width = ViewHelper.FilterSearchWidth };
    private readonly TextBlock _resultCountText = new();

    public SlipsView()
    {
        InitializeComponent();
        TypeFilter.SelectionChanged += Filter_Changed;
        MaterialFilter.SelectionChanged += Filter_Changed;
        TaskFilter.SelectionChanged += Filter_Changed;
        RangeFilter.SelectionChanged += Filter_Changed;
        SearchBox.TextChanged += Filter_Changed;
        var clearButton = new Button { Content = "Xóa bộ lọc" };
        clearButton.Click += ClearFilter_Click;
        FilterRowHost.Content = ViewHelper.FilterRow(new UIElement[]
        {
            ViewHelper.FilterLabel("Loại:"), TypeFilter,
            ViewHelper.FilterLabel("Vật tư:"), MaterialFilter,
            ViewHelper.FilterLabel("Việc:"), TaskFilter,
            ViewHelper.FilterLabel("Khoảng ngày:"), RangeFilter,
            ViewHelper.FilterLabel("Tìm mã:"), SearchBox,
        }, clearButton, _resultCountText);
        TypeFilter.Items.Add(new ComboBoxItem { Content = "Tất cả", Tag = null });
        TypeFilter.Items.Add(new ComboBoxItem { Content = "Nhập", Tag = SlipType.Nhap });
        TypeFilter.Items.Add(new ComboBoxItem { Content = "Xuất", Tag = SlipType.Xuat });
        RangeFilter.Items.Add(new ComboBoxItem { Content = "Tuần này", Tag = "week" });
        RangeFilter.Items.Add(new ComboBoxItem { Content = "4 tuần qua", Tag = "4weeks" });
        RangeFilter.Items.Add(new ComboBoxItem { Content = "Tất cả", Tag = "all" });
        TypeFilter.SelectedIndex = 0;
        RangeFilter.SelectedIndex = 2; // Mặc định: tất cả phiếu.
    }

    public void Refresh()
    {
        // F1: ẩn cả 2 nút "+ Tạo phiếu" (chính + trạng thái trống) với thợ.
        CreateButton.Visibility = IsManager ? Visibility.Visible : Visibility.Collapsed;
        EmptyCreateButton.Visibility = IsManager ? Visibility.Visible : Visibility.Collapsed;
        _reloading = true;
        var selMat = (MaterialFilter.SelectedItem as ComboBoxItem)?.Tag as long?;
        var selTask = (TaskFilter.SelectedItem as ComboBoxItem)?.Tag as long?;
        MaterialFilter.Items.Clear();
        TaskFilter.Items.Clear();
        MaterialFilter.Items.Add(new ComboBoxItem { Content = "Tất cả vật tư", Tag = null });
        foreach (var (m, _, _) in Inv.ListMaterials(TaskTrackerPro.Core.MaterialFilter.Default))
            MaterialFilter.Items.Add(new ComboBoxItem { Content = $"{m.Code} — {m.Name}", Tag = m.Id });
        TaskFilter.Items.Add(new ComboBoxItem { Content = "Tất cả việc", Tag = null });
        foreach (var t in Svc.ListTasks(new TaskTrackerPro.Core.TaskFilter { PageSize = 1000 }).Items)
            TaskFilter.Items.Add(new ComboBoxItem { Content = $"{t.Code} — {t.Title}", Tag = t.Id });
        MaterialFilter.SelectedItem = MaterialFilter.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == selMat) ?? MaterialFilter.Items[0];
        TaskFilter.SelectedItem = TaskFilter.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == selTask) ?? TaskFilter.Items[0];
        _reloading = false;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (from, to) = ((RangeFilter.SelectedItem as ComboBoxItem)?.Tag as string) switch
        {
            "week" => (TaskService.WeekStart(today), today),
            "4weeks" => (today.AddDays(-27), today),
            _ => ((DateOnly?)null, (DateOnly?)null)
        };
        var filter = new SlipFilter
        {
            Type = (TypeFilter.SelectedItem as ComboBoxItem)?.Tag as SlipType?,
            MaterialId = (MaterialFilter.SelectedItem as ComboBoxItem)?.Tag as long?,
            TaskId = (TaskFilter.SelectedItem as ComboBoxItem)?.Tag as long?,
            From = from,
            To = to,
            Search = string.IsNullOrWhiteSpace(SearchBox.Text) ? null : SearchBox.Text,
        };
        var rows = Inv.ListSlips(filter);
        _resultCountText.Text = $"{rows.Count} phiếu";
        ListPanel.Children.Clear();
        if (rows.Count == 0)
        {
            var noFilter = filter.Type is null && filter.MaterialId is null && filter.TaskId is null
                && filter.From is null && string.IsNullOrWhiteSpace(SearchBox.Text);
            // V2-15 T6 (§C S9): chưa có phiếu → "Chưa có phiếu kho nào." + nút Tạo phiếu;
            // lọc không khớp → "Không tìm thấy phiếu nào khớp bộ lọc." + nút Xóa bộ lọc.
            // (Sửa sau code-review vòng việc 98: đúng chữ spec — trước đây "Chưa có phiếu nào.")
            EmptyText.Text = noFilter ? "Chưa có phiếu kho nào." : "Không tìm thấy phiếu nào khớp bộ lọc.";
            // Nút Tạo phiếu chỉ Quản lý thấy (như đầu Refresh); lọc không khớp thì ẩn.
            EmptyCreateButton.Visibility = noFilter && IsManager ? Visibility.Visible : Visibility.Collapsed;
            EmptyClearButton.Visibility = noFilter ? Visibility.Collapsed : Visibility.Visible;
            EmptyPanel.Visibility = Visibility.Visible;
        }
        else
        {
            EmptyPanel.Visibility = Visibility.Collapsed;
            ListPanel.Children.Add(BuildHeaderRow());
            foreach (var (slip, matName, unit, taskTitle, byName, _) in rows)
                ListPanel.Children.Add(BuildRow(slip, matName, unit, taskTitle, byName));
        }
    }

    private static Grid BuildHeaderRow()
    {
        // V2-15 T6 (J2): hàng tiêu đề cùng lề ngang 16px như hàng dữ liệu (hàng dữ liệu
        // nằm trong Border Padding 16) — cùng mẫu S8.
        var grid = new Grid { Margin = new Thickness(16, 0, 16, 4) };
        AddColumns(grid);
        grid.Children.Add(Cell("Mã phiếu", 0, bold: true));
        grid.Children.Add(Cell("Loại", 1, bold: true));
        grid.Children.Add(Cell("Ngày", 2, bold: true));
        grid.Children.Add(Cell("Vật tư", 3, bold: true));
        grid.Children.Add(Cell("Số lượng", 4, bold: true, right: true));
        grid.Children.Add(Cell("Việc / Nhà cung cấp", 5, bold: true));
        grid.Children.Add(Cell("Người tạo", 6, bold: true));
        grid.Children.Add(Cell("Ghi chú", 7, bold: true));
        return grid;
    }

    private Border BuildRow(StockSlip s, string matName, string unit, string? taskTitle, string byName)
    {
        var grid = new Grid();
        AddColumns(grid);
        grid.Children.Add(Cell(s.Code, 0));
        grid.Children.Add(Cell(SlipTypeNames.NameOf(s.Type), 1));
        grid.Children.Add(Cell(s.SlipDate.ToString("dd/MM/yyyy"), 2));
        grid.Children.Add(Cell(matName, 3));
        grid.Children.Add(Cell($"{InventoryService.FormatQty(s.Quantity)} {unit}", 4, right: true));
        grid.Children.Add(Cell(s.Type == SlipType.Xuat ? (taskTitle ?? "") : s.Supplier, 5));
        grid.Children.Add(Cell(byName, 6));
        grid.Children.Add(Cell(s.Note, 7));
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
        var slipId = s.Id;
        card.MouseLeftButtonUp += (_, _) =>
        {
            var dlg = new SlipDetailDialog(slipId) { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();
        };
        return card;
    }

    private static void AddColumns(Grid grid)
    {
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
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

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (_reloading) return;
        if (IsLoaded) Refresh();
    }

    private void ClearFilter_Click(object sender, RoutedEventArgs e)
    {
        TypeFilter.SelectedIndex = 0;
        MaterialFilter.SelectedIndex = 0;
        TaskFilter.SelectedIndex = 0;
        RangeFilter.SelectedIndex = 2;
        SearchBox.Text = "";
        Refresh();
    }

    private void Create_Click(object sender, RoutedEventArgs e) => AppState.Main.ShowSlip(SlipType.Nhap);
}
