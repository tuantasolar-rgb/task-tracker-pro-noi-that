// S13 — Định mức vật tư (BOM) (V2): bảng BOM theo hạng mục + % hao hụt sửa được
// từng dòng + gợi ý đổi tấm + khối Nhu cầu mua cuối màn (gom theo mã vật tư).
// % hao hụt mặc định theo nhóm vật tư (quyết Giám đốc bổ sung 08/12 — xem BomService);
// sửa tay từng dòng không bị ghi đè. Chỉ sửa được khi báo giá còn Nháp.

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class BomView : UserControl, IRefreshable
{
    private QuoteService Quotes => AppState.Quotes;
    private BomService Bom => AppState.Bom;
    private InventoryService Inv => AppState.Inventory;
    private long? _quoteId;
    private QuoteDetail? _detail;
    private bool _locked;
    // N9 (V2-13): ô chọn vật tư + lựa chọn trước đó (để hủy hộp thì về đúng chỗ cũ).
    private ComboBox? _matBox;
    private long? _prevMatId;
    private bool _reloadingMatBox;

    public BomView() => InitializeComponent();

    public void Refresh() { if (_quoteId is not null) Refresh(_quoteId); }

    public void Refresh(long? quoteId)
    {
        _quoteId = quoteId;
        Body.Children.Clear();
        if (quoteId is null)
        {
            TitleText.Text = "Định mức vật tư (BOM)";
            SubText.Text = "Chọn báo giá ở màn Báo giá trước.";
            return;
        }
        QuoteDetail detail;
        try { detail = Quotes.GetQuoteDetail(quoteId.Value); }
        catch (RuleException ex) { SubText.Text = ex.Message; return; }
        _detail = detail;
        var q = detail.Quote;
        _locked = q.Status != QuoteStatus.Nhap;
        TitleText.Text = $"Định mức vật tư (BOM) — {q.Code}";
        SubText.Text = $"{q.CustomerName} · {q.ProjectName} · {QuoteStatusNames.NameOf(q.Status)}" +
            (_locked ? " · Báo giá đã gửi — định mức đã khóa, muốn sửa thì Thu hồi về nháp." : "");
        RenderBody();
    }

    private void RenderBody()
    {
        var d = _detail!;
        var q = d.Quote;
        var lines = Bom.ListBomLines(q.Id);
        Body.Children.Clear();

        foreach (var g in d.Groups)
        {
            var groupCard = new StackPanel();
            groupCard.Children.Add(new TextBlock { Text = g.Name, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
            foreach (var it in d.Items.Where(i => i.GroupId == g.Id).OrderBy(i => i.Order).ThenBy(i => i.Id))
            {
                var itemLines = lines.Where(l => l.QuoteItemId == it.Id).ToList();
                var itemHead = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 4) };
                itemHead.Children.Add(new TextBlock
                {
                    Text = $"{it.Description} — {InventoryService.FormatQty(it.Quantity)} {it.Unit} · {MoneyFormat.Vnd(it.Amount)}",
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Center
                });
                groupCard.Children.Add(itemHead);
                if (itemLines.Count == 0)
                {
                    groupCard.Children.Add(new TextBlock { Text = "Chưa có dòng BOM nào cho hạng mục này.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4) });
                }
                foreach (var l in itemLines)
                    groupCard.Children.Add(BuildLineRow(l));
            }
            Body.Children.Add(Card(groupCard));
        }
        if (d.Groups.Count == 0)
            Body.Children.Add(new TextBlock { Text = "Báo giá chưa có nhóm hạng mục nào — về S12 thêm nhóm/hạng mục trước.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });

        // Thêm dòng BOM (chỉ khi còn Nháp).
        if (!_locked && d.Items.Count > 0)
        {
            var addCard = new StackPanel();
            addCard.Children.Add(new TextBlock { Text = "Thêm dòng BOM", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            var itemBox = new ComboBox { Width = 300, Margin = new Thickness(0, 0, 8, 0) };
            foreach (var it in d.Items)
                itemBox.Items.Add(new ComboBoxItem { Content = $"{it.Description} ({MoneyFormat.Vnd(it.Amount)})", Tag = it.Id });
            itemBox.SelectedIndex = 0;
            var matBox = new ComboBox { Name = "MatBox", Width = 260, Margin = new Thickness(0, 0, 8, 0) };
            _matBox = matBox;
            PopulateMatBox(null);
            matBox.SelectionChanged += MatBox_SelectionChanged;
            var qtyBox = new TextBox { Width = 90, Text = "1", Margin = new Thickness(0, 0, 8, 0) };
            row.Children.Add(itemBox); row.Children.Add(matBox); row.Children.Add(qtyBox);
            row.Children.Add(ViewHelper.ActionButton("Thêm dòng BOM", () => ViewHelper.Run(() =>
            {
                if (itemBox.SelectedItem is not ComboBoxItem itemSel || itemSel.Tag is not long itemId)
                    throw new RuleException("Chọn hạng mục trước.");
                if (matBox.SelectedItem is not ComboBoxItem matSel || matSel.Tag is not long materialId)
                    throw new RuleException("Chọn vật tư trong kho trước (thêm vật tư ở S8 nếu chưa có).");
                if (!double.TryParse(qtyBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var qty))
                    throw new RuleException("Lượng tinh không đúng định dạng.");
                var line = Bom.AddBomLine(q.Id, itemId, materialId, qty);
                AppState.MarkSaved();
                MessageBox.Show($"Đã thêm dòng BOM: {Inv.GetMaterial(materialId)?.Name} — định mức {InventoryService.FormatQty(line.NormQty)} {line.Unit} (hao hụt {line.WastePercent:0.##}% theo nhóm vật tư).",
                    "BOM", MessageBoxButton.OK, MessageBoxImage.Information);
                Refresh();
            })));
            addCard.Children.Add(row);
            addCard.Children.Add(new TextBlock
            {
                Text = "% hao hụt mặc định theo nhóm vật tư (Gỗ 10% · Phụ kiện 0% · Sơn 4% · Keo 5% TẠM · Điện nước 5% TẠM · Khác 0%) — sửa được từng dòng.",
                FontSize = 13,
                Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                TextWrapping = TextWrapping.Wrap
            });
            Body.Children.Add(Card(addCard));
        }

        // Khối Nhu cầu mua cuối màn (gom theo mã vật tư: tổng định mức − tồn kho).
        var needs = Bom.NeedsSummary(q.Id);
        var needsCard = new StackPanel();
        needsCard.Children.Add(new TextBlock { Text = "Nhu cầu mua", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
        if (needs.Count == 0)
        {
            needsCard.Children.Add(new TextBlock { Text = "Chưa có dòng BOM nào nên chưa tính được nhu cầu mua.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
        }
        foreach (var (mat, required, stock, shortfall) in needs)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            line.Children.Add(new TextBlock
            {
                Text = $"{mat.Name} — cần {InventoryService.FormatQty(required)} {mat.Unit} · kho còn {InventoryService.FormatQty(stock)} {mat.Unit} · " +
                       (shortfall > 0 ? $"THIẾU {InventoryService.FormatQty(shortfall)} {mat.Unit}" : "Đủ"),
                FontSize = 15,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = shortfall > 0
                    ? (SolidColorBrush)Application.Current.Resources["Red"]
                    : (SolidColorBrush)Application.Current.Resources["TextSub"]
            });
            if (shortfall > 0)
            {
                var viewBtn = ViewHelper.ActionButton("Xem kho", () => AppState.Main.ShowInventory(mat.Name));
                viewBtn.Margin = new Thickness(12, 0, 0, 0);
                line.Children.Add(viewBtn);
            }
            needsCard.Children.Add(line);
        }
        Body.Children.Add(Card(needsCard));
    }

    // N9 (V2-13): nạp lại danh sách vật tư vào ô chọn S13 (kèm mục
    // "＋ Thêm vật tư mới…" ở cuối). selectId: chọn sẵn vật tư đó; null = chọn vật tư
    // đầu tiên nếu có; không có vật tư nào thì để trống (không chọn sẵn mục thêm mới,
    // để người dùng bấm vào mới mở hộp).
    private void PopulateMatBox(long? selectId)
    {
        if (_matBox is null) return;
        _reloadingMatBox = true;
        try
        {
            _matBox.Items.Clear();
            var materials = Inv.ListMaterials(new MaterialFilter()).Select(x => x.Material).ToList();
            foreach (var m in materials)
                _matBox.Items.Add(new ComboBoxItem { Content = $"{m.Code} — {m.Name} ({m.Unit})", Tag = m.Id });
            _matBox.Items.Add(new ComboBoxItem { Content = "＋ Thêm vật tư mới…", Tag = null });
            ComboBoxItem? sel = null;
            if (selectId is not null)
                sel = _matBox.Items.OfType<ComboBoxItem>().FirstOrDefault(i => i.Tag is long id && id == selectId.Value);
            sel ??= materials.Count > 0 ? (ComboBoxItem)_matBox.Items[0] : null;
            _matBox.SelectedItem = sel;
            _prevMatId = sel?.Tag as long?;
        }
        finally { _reloadingMatBox = false; }
    }

    /// <summary>N9 (V2-13): chọn mục "＋ Thêm vật tư mới…" thì mở ngay MaterialDialog
    /// của S8. Lưu xong nạp lại ô chọn + chọn sẵn vật tư vừa thêm; hủy thì về lựa chọn trước đó.</summary>
    private void MatBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_reloadingMatBox) return;
        if (sender is not ComboBox box || box.SelectedItem is not ComboBoxItem sel) return;
        if (sel.Tag is long id)
        {
            _prevMatId = id;
            return;
        }
        // Mục "＋ Thêm vật tư mới…" (Tag null) — không bao giờ coi là vật tư.
        var dlg = new MaterialDialog(null);
        dlg.Owner = Window.GetWindow(this);
        if (dlg.ShowDialog() == true && dlg.SavedMaterial is not null)
            PopulateMatBox(dlg.SavedMaterial.Id);
        else
            RestoreMatSelection();
    }

    private void RestoreMatSelection()
    {
        if (_matBox is null) return;
        _reloadingMatBox = true;
        try
        {
            _matBox.SelectedItem = _prevMatId is null ? null
                : _matBox.Items.OfType<ComboBoxItem>().FirstOrDefault(i => i.Tag is long id && id == _prevMatId.Value);
        }
        finally { _reloadingMatBox = false; }
    }

    private StackPanel BuildLineRow(BomLine l)
    {
        var mat = Inv.GetMaterial(l.MaterialId);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        row.Children.Add(new TextBlock { Text = mat?.Name ?? $"Vật tư #{l.MaterialId}", FontSize = 15, VerticalAlignment = VerticalAlignment.Center, Width = 220, TextWrapping = TextWrapping.Wrap });
        var netBox = new TextBox { Text = l.NetQty.ToString("0.##", CultureInfo.InvariantCulture), Width = 80, Margin = new Thickness(0, 0, 8, 0), IsEnabled = !_locked, ToolTip = "Lượng tinh" };
        var wasteBox = new TextBox { Text = l.WastePercent.ToString("0.##", CultureInfo.InvariantCulture), Width = 60, Margin = new Thickness(0, 0, 8, 0), IsEnabled = !_locked, ToolTip = "% hao hụt (sửa được từng dòng)" };
        var unitBox = new TextBox { Text = l.Unit, Width = 60, Margin = new Thickness(0, 0, 8, 0), IsEnabled = !_locked };
        var priceBox = new TextBox { Text = l.UnitPrice.ToString(), Width = 120, Margin = new Thickness(0, 0, 8, 0), IsEnabled = !_locked, ToolTip = "Đơn giá (VNĐ)" };
        var normText = new TextBlock { Text = $"Định mức: {InventoryService.FormatQty(l.NormQty)} {l.Unit} · {MoneyFormat.Vnd(l.Amount)}", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Width = 260 };
        row.Children.Add(netBox); row.Children.Add(wasteBox); row.Children.Add(unitBox); row.Children.Add(priceBox); row.Children.Add(normText);
        var hint = SheetSizes.Hint(l.NormQty, l.Unit);
        if (!string.IsNullOrEmpty(hint))
            row.Children.Add(new TextBlock { Text = hint, FontSize = 13, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) });
        void SaveLine() => ViewHelper.Run(() =>
        {
            if (!double.TryParse(netBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var net))
                throw new RuleException("Lượng tinh không đúng định dạng.");
            if (!double.TryParse(wasteBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var waste))
                throw new RuleException("% hao hụt không đúng định dạng.");
            if (!long.TryParse(priceBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
                throw new RuleException("Đơn giá không đúng định dạng.");
            Bom.UpdateBomLine(l.Id, net, waste, unitBox.Text, price);
            AppState.MarkSaved();
            Refresh();
        });
        netBox.LostFocus += (_, _) => SaveLine();
        wasteBox.LostFocus += (_, _) => SaveLine();
        unitBox.LostFocus += (_, _) => SaveLine();
        priceBox.LostFocus += (_, _) => SaveLine();
        if (!_locked)
        {
            var delBtn = new Button { Content = "Xóa", Style = (Style)Application.Current.Resources["DangerTextButton"] };
            delBtn.Click += (_, _) =>
            {
                if (MessageBox.Show($"Xóa dòng BOM “{mat?.Name}”?", "Xóa dòng BOM", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                ViewHelper.Run(() => { Bom.DeleteBomLine(l.Id); AppState.MarkSaved(); Refresh(); });
            };
            row.Children.Add(delBtn);
        }
        return row;
    }

    private static Border Card(StackPanel inner) => new()
    {
        Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
        BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(16),
        Margin = new Thickness(0, 0, 0, 16),
        Child = inner
    };

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (_quoteId is not null) AppState.Main.ShowQuote(_quoteId.Value);
        else AppState.Main.Show("Quotes");
    }
}
