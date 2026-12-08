// S11 — Báo giá (V2): danh sách + pipeline 5 cột Tư vấn → Khảo sát → Báo giá →
// Ký hợp đồng → Bàn giao. Kéo-thả thẻ đổi giai đoạn như Kanban V1 (có xác nhận).
// Chỉ Quản lý thấy màn này (sidebar ẩn với thợ; nút "+ Tạo báo giá" cũng chỉ Quản lý).

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class QuotesView : UserControl, IRefreshable
{
    private QuoteService Quotes => AppState.Quotes;
    private bool IsManager => AppState.Tasks.CurrentUser.Role == Role.QuanLy;
    private bool _pipelineMode;
    // N5 (V2-13): tooltip khi 2 ô ngày bị mờ ở Pipeline (dùng chung cho cả 2 ô).
    private const string DateFilterPipelineTooltip = "Lọc khoảng ngày chỉ áp dụng ở chế độ Danh sách.";

    public QuotesView()
    {
        InitializeComponent();
        StatusFilter.Items.Add(new ComboBoxItem { Content = "Tất cả trạng thái", Tag = null });
        foreach (QuoteStatus s in Enum.GetValues<QuoteStatus>())
            StatusFilter.Items.Add(new ComboBoxItem { Content = QuoteStatusNames.NameOf(s), Tag = s });
        StatusFilter.SelectedIndex = 0;
    }

    public void Refresh()
    {
        CreateButton.Visibility = IsManager ? Visibility.Visible : Visibility.Collapsed;
        ListModeButton.Style = (Style)Application.Current.Resources[_pipelineMode ? "SecondaryButton" : "PrimaryButton"];
        PipelineModeButton.Style = (Style)Application.Current.Resources[_pipelineMode ? "PrimaryButton" : "SecondaryButton"];
        if (!IsManager)
        {
            SummaryText.Text = "";
            ContentPanel.Children.Clear();
            EmptyText.Text = "Chỉ Quản lý mới xem được báo giá.";
            EmptyPanel.Visibility = Visibility.Visible;
            EmptyClearButton.Visibility = Visibility.Collapsed;
            return;
        }
        var (sent, approved, winRate) = Quotes.Summary();
        SummaryText.Text = $"Đã gửi {sent} · Khách duyệt {approved} · Tỉ lệ thắng {winRate}%";
        // N5 (V2-13): lọc khoảng ngày theo ngày báo giá. Ở Pipeline, 2 ô ngày bị mờ
        // + tooltip (pipeline hiện thương vụ, thương vụ không có ngày riêng); ngày đã
        // chọn vẫn giữ khi đổi chế độ (Q3).
        FromPicker.IsEnabled = !_pipelineMode;
        ToPicker.IsEnabled = !_pipelineMode;
        FromPicker.ToolTip = _pipelineMode ? DateFilterPipelineTooltip : null;
        ToPicker.ToolTip = _pipelineMode ? DateFilterPipelineTooltip : null;
        var filter = new QuoteFilter
        {
            Status = (StatusFilter.SelectedItem as ComboBoxItem)?.Tag as QuoteStatus?,
            Search = string.IsNullOrWhiteSpace(SearchBox.Text) ? null : SearchBox.Text,
            From = FromPicker.SelectedDate is DateTime fd ? DateOnly.FromDateTime(fd) : null,
            To = ToPicker.SelectedDate is DateTime td ? DateOnly.FromDateTime(td) : null,
        };
        ContentPanel.Children.Clear();
        if (_pipelineMode) RenderPipeline();
        else RenderList(filter);
    }

    private void RenderList(QuoteFilter filter)
    {
        var list = Quotes.ListQuotes(filter);
        if (list.Count == 0)
        {
            // N5 (V2-13): Từ > Đến — không hiện MessageBox, vùng danh sách hiện câu lỗi.
            if (filter.From is not null && filter.To is not null && filter.From > filter.To)
            {
                EmptyText.Text = "Khoảng ngày chưa đúng — ngày bắt đầu phải trước ngày kết thúc.";
                EmptyPanel.Visibility = Visibility.Visible;
                EmptyClearButton.Visibility = Visibility.Visible;
                return;
            }
            EmptyText.Text = string.IsNullOrWhiteSpace(SearchBox.Text) && filter.Status is null
                ? "Chưa có báo giá nào — bấm “+ Tạo báo giá”."
                : "Không có báo giá theo bộ lọc hiện tại.";
            EmptyPanel.Visibility = Visibility.Visible;
            // N5: nút "Xóa bộ lọc" trong trạng thái trống hiện khi bất kỳ 1 trong 4 bộ lọc đang bật.
            EmptyClearButton.Visibility = filter.Status is not null || !string.IsNullOrWhiteSpace(SearchBox.Text)
                || filter.From is not null || filter.To is not null
                ? Visibility.Visible : Visibility.Collapsed;
            return;
        }
        EmptyPanel.Visibility = Visibility.Collapsed;
        ContentPanel.Children.Add(BuildListHeader());
        foreach (var q in list)
            ContentPanel.Children.Add(BuildListRow(q));
    }

    private static Grid BuildListHeader()
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        AddListColumns(grid);
        grid.Children.Add(Cell("Mã", 0, bold: true));
        grid.Children.Add(Cell("Khách hàng", 1, bold: true));
        grid.Children.Add(Cell("Công trình", 2, bold: true));
        grid.Children.Add(Cell("Tổng cộng", 3, bold: true, right: true));
        grid.Children.Add(Cell("Trạng thái", 4, bold: true));
        grid.Children.Add(Cell("Ngày gửi", 5, bold: true));
        grid.Children.Add(Cell("Hiệu lực đến", 6, bold: true));
        return grid;
    }

    private Border BuildListRow(Quote q)
    {
        var grid = new Grid();
        AddListColumns(grid);
        var totals = Quotes.ComputeTotals(q.Id);
        grid.Children.Add(Cell(q.Code, 0));
        grid.Children.Add(Cell(q.CustomerName, 1));
        grid.Children.Add(Cell(q.ProjectName, 2));
        grid.Children.Add(Cell(MoneyFormat.Vnd(totals.GrandTotal), 3, right: true));
        grid.Children.Add(StatusCell(q.Status, 4));
        // N6 (V2-13): cột "Ngày gửi" = ngày gửi lần đầu trong history (chưa gửi thì "—").
        grid.Children.Add(Cell(Quotes.GetSentDate(q.Id) is DateOnly sent ? sent.ToString("dd/MM/yyyy") : "—", 5));
        grid.Children.Add(Cell(q.ValidUntil.ToString("dd/MM/yyyy"), 6));
        var card = new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
            BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 10, 16, 10),
            Margin = new Thickness(0, 0, 0, 8),
            Child = grid,
            Cursor = Cursors.Hand,
            ToolTip = "Bấm để soạn báo giá"
        };
        var quoteId = q.Id;
        card.MouseLeftButtonUp += (_, _) => AppState.Main.ShowQuote(quoteId);
        return card;
    }

    private static void AddListColumns(Grid grid)
    {
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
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

    /// <summary>Chip trạng thái báo giá: Nháp xám · Đã gửi cyan · Duyệt xanh · Từ chối đỏ · Hết hạn xám đậm.</summary>
    internal static UIElement StatusCell(QuoteStatus status, int col)
    {
        var hex = status switch
        {
            QuoteStatus.DaGui => 0x06B6D4,
            QuoteStatus.Duyet => 0x22C55E,
            QuoteStatus.TuChoi => 0xEF4444,
            _ => 0xC6CBD8
        };
        var chip = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0x33, (byte)((hex >> 16) & 0xFF), (byte)((hex >> 8) & 0xFF), (byte)(hex & 0xFF))),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 4, 10, 4),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = QuoteStatusNames.NameOf(status),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb((byte)((hex >> 16) & 0xFF), (byte)((hex >> 8) & 0xFF), (byte)(hex & 0xFF)))
            }
        };
        Grid.SetColumn(chip, col);
        return chip;
    }

    private void RenderPipeline()
    {
        var deals = Quotes.ListDeals(DealFilter.Default);
        if (deals.Count == 0)
        {
            EmptyText.Text = "Chưa có thương vụ nào — bấm “+ Tạo báo giá”.";
            EmptyPanel.Visibility = Visibility.Visible;
            EmptyClearButton.Visibility = Visibility.Collapsed;
            return;
        }
        EmptyPanel.Visibility = Visibility.Collapsed;
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (stage, stageName) in DealStageNames.All)
        {
            var col = new Border
            {
                Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
                BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Width = 300,
                Margin = new Thickness(0, 0, 16, 0),
                Padding = new Thickness(16),
                AllowDrop = true,
                Tag = stage
            };
            col.Drop += Column_Drop;
            var stack = new StackPanel();
            var inStage = deals.Where(d => d.Deal.Stage == stage).ToList();
            stack.Children.Add(new TextBlock { Text = stageName, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
            stack.Children.Add(new TextBlock
            {
                Text = inStage.Count + " thương vụ",
                FontSize = 13,
                Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                Margin = new Thickness(0, 0, 0, 12)
            });
            // N7 (V2-13): cột trống hiện "Kéo thương vụ vào đây." ngay dưới dòng đếm.
            // Chỉ là dòng chữ (không viền/nền, không bấm được); thả lên chữ vẫn rơi vào cột.
            if (inStage.Count == 0)
                stack.Children.Add(new TextBlock
                {
                    Text = "Kéo thương vụ vào đây.",
                    FontSize = 13,
                    Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"]
                });
            foreach (var (deal, quote, days) in inStage)
            {
                var card = new Border
                {
                    Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
                    BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 0, 12),
                    Cursor = Cursors.Hand,
                    Tag = deal.Id,
                    ToolTip = "Bấm để soạn báo giá · Kéo sang cột khác để đổi giai đoạn"
                };
                var inner = new StackPanel();
                inner.Children.Add(new TextBlock { Text = deal.CustomerName, FontSize = 15, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
                inner.Children.Add(new TextBlock { Text = deal.ProjectName, FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], TextWrapping = TextWrapping.Wrap });
                if (quote is not null)
                {
                    inner.Children.Add(new TextBlock
                    {
                        Text = $"{quote.Code} · {MoneyFormat.Vnd(Quotes.ComputeTotals(quote.Id).GrandTotal)} · {QuoteStatusNames.NameOf(quote.Status)}",
                        FontSize = 13,
                        Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                        Margin = new Thickness(0, 4, 0, 0),
                        TextWrapping = TextWrapping.Wrap
                    });
                }
                inner.Children.Add(new TextBlock
                {
                    Text = $"Ở giai đoạn này {days} ngày",
                    FontSize = 13,
                    Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                    Margin = new Thickness(0, 4, 0, 0)
                });
                card.Child = inner;
                card.MouseMove += Card_MouseMove;
                var dealId = deal.Id;
                var quoteId = quote?.Id;
                card.MouseLeftButtonUp += (_, _) =>
                {
                    if (quoteId is not null) AppState.Main.ShowQuote(quoteId.Value);
                    else MessageBox.Show("Thương vụ này chưa có báo giá — tạo báo giá mới từ nút “+ Tạo báo giá”.",
                        "Báo giá", MessageBoxButton.OK, MessageBoxImage.Information);
                };
                stack.Children.Add(card);
            }
            col.Child = new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            row.Children.Add(col);
        }
        ContentPanel.Children.Add(row);
    }

    private void Card_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        if (sender is Border card && card.Tag is long dealId)
            DragDrop.DoDragDrop(card, "deal:" + dealId, DragDropEffects.Move);
    }

    private void Column_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.Text)) return;
        if (sender is not Border col || col.Tag is not DealStage stage) return;
        var text = (string)e.Data.GetData(DataFormats.Text);
        if (!text.StartsWith("deal:", StringComparison.Ordinal) || !long.TryParse(text[5..], out var dealId)) return;
        var deal = Quotes.GetDeal(dealId);
        if (deal is null || deal.Stage == stage) return;
        if (MessageBox.Show($"Chuyển thương vụ “{deal.CustomerName} / {deal.ProjectName}” sang giai đoạn “{DealStageNames.NameOf(stage)}”?",
                "Đổi giai đoạn", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        ViewHelper.Run(() =>
        {
            Quotes.MoveDealStage(dealId, stage);
            AppState.MarkSaved();
            Refresh();
        });
    }

    private void ListMode_Click(object sender, RoutedEventArgs e) { _pipelineMode = false; Refresh(); }

    private void PipelineMode_Click(object sender, RoutedEventArgs e) { _pipelineMode = true; Refresh(); }

    private void Filter_Changed(object sender, RoutedEventArgs e) { if (IsLoaded) Refresh(); }

    private void ClearFilter_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        StatusFilter.SelectedIndex = 0;
        // N5: "Xóa bộ lọc" xóa cả 4 thứ: Trạng thái + Tìm + Từ ngày + Đến ngày.
        FromPicker.SelectedDate = null;
        ToPicker.SelectedDate = null;
        Refresh();
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new QuoteCreateDialog();
        dlg.Owner = Window.GetWindow(this);
        if (dlg.ShowDialog() != true) return;
        ViewHelper.Run(() =>
        {
            var q = Quotes.CreateQuote(dlg.CustomerName, dlg.CustomerPhone, dlg.CustomerAddress, dlg.ProjectName);
            AppState.MarkSaved();
            AppState.Main.ShowQuote(q.Id);
        });
    }
}

/// <summary>Hộp tạo báo giá mới: khách hàng + công trình. Tạo xong mở S12 soạn luôn
/// (thương vụ tự tạo ở giai đoạn Tư vấn, báo giá ở trạng thái Nháp).</summary>
public sealed class QuoteCreateDialog : Window
{
    public string CustomerName { get; private set; } = "";
    public string CustomerPhone { get; private set; } = "";
    public string CustomerAddress { get; private set; } = "";
    public string ProjectName { get; private set; } = "";

    public QuoteCreateDialog()
    {
        Title = "Tạo báo giá";
        Width = 480; Height = 480; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        TextBox AddField(string label, string value = "")
        {
            stack.Children.Add(new TextBlock { Text = label, FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4) });
            var tb = new TextBox { Text = value, Margin = new Thickness(0, 0, 0, 12) };
            stack.Children.Add(tb);
            return tb;
        }
        var nameBox = AddField("Tên khách hàng (bắt buộc)");
        var phoneBox = AddField("Số điện thoại");
        var addrBox = AddField("Địa chỉ");
        var projBox = AddField("Tên công trình (bắt buộc)");
        var save = new Button { Content = "Tạo báo giá", Style = (Style)Application.Current.Resources["PrimaryButton"] };
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(nameBox.Text)) { MessageBox.Show("Tên khách hàng không được để trống."); return; }
            if (string.IsNullOrWhiteSpace(projBox.Text)) { MessageBox.Show("Tên công trình không được để trống."); return; }
            CustomerName = nameBox.Text; CustomerPhone = phoneBox.Text; CustomerAddress = addrBox.Text; ProjectName = projBox.Text;
            DialogResult = true;
        };
        stack.Children.Add(save);
        Content = stack;
    }
}
