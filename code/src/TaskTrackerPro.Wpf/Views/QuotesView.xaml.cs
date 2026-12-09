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

    // V2-15 T2/D1: ô lọc dựng trong code (không còn trong XAML) để dùng mẫu hàng lọc
    // chung ViewHelper.FilterRow (§A6) — ô tìm 220px · dropdown 200px · DatePicker 150px.
    private readonly ComboBox StatusFilter = new() { Width = ViewHelper.FilterComboWidth };
    private readonly TextBox SearchBox = new() { Width = ViewHelper.FilterSearchWidth };
    private readonly DatePicker FromPicker = new() { Width = ViewHelper.FilterDateWidth };
    private readonly DatePicker ToPicker = new() { Width = ViewHelper.FilterDateWidth };
    private readonly TextBlock _resultCountText = new();

    public QuotesView()
    {
        InitializeComponent();
        StatusFilter.Items.Add(new ComboBoxItem { Content = "Tất cả trạng thái", Tag = null });
        foreach (QuoteStatus s in Enum.GetValues<QuoteStatus>())
            StatusFilter.Items.Add(new ComboBoxItem { Content = QuoteStatusNames.NameOf(s), Tag = s });
        StatusFilter.SelectedIndex = 0;
        StatusFilter.SelectionChanged += Filter_Changed;
        SearchBox.TextChanged += Filter_Changed;
        FromPicker.SelectedDateChanged += Filter_Changed;
        ToPicker.SelectedDateChanged += Filter_Changed;
        var clearButton = new Button { Content = "Xóa bộ lọc" };
        clearButton.Click += ClearFilter_Click;
        // N5 (V2-13): lọc khoảng ngày theo ngày báo giá — như FromPicker/ToPicker của S7.
        FilterRowHost.Content = ViewHelper.FilterRow(new UIElement[]
        {
            ViewHelper.FilterLabel("Trạng thái:"), StatusFilter,
            ViewHelper.FilterLabel("Tìm:"), SearchBox,
            ViewHelper.FilterLabel("Từ ngày:"), FromPicker,
            ViewHelper.FilterLabel("Đến ngày:"), ToPicker,
        }, clearButton, _resultCountText);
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
            EmptyCreateButton.Visibility = Visibility.Collapsed;
            _resultCountText.Text = "";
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
        _resultCountText.Text = $"{list.Count} báo giá";
        if (list.Count == 0)
        {
            // N5 (V2-13): Từ > Đến — không hiện MessageBox, vùng danh sách hiện câu lỗi.
            if (filter.From is not null && filter.To is not null && filter.From > filter.To)
            {
                EmptyText.Text = "Khoảng ngày chưa đúng — ngày bắt đầu phải trước ngày kết thúc.";
                EmptyPanel.Visibility = Visibility.Visible;
                EmptyClearButton.Visibility = Visibility.Visible;
                EmptyCreateButton.Visibility = Visibility.Collapsed;
                return;
            }
            // §A7: trống = 1 câu + 1 nút. Chưa có báo giá nào → nút "Tạo báo giá";
            // lọc không khớp → nút "Xóa bộ lọc".
            var noFilter = string.IsNullOrWhiteSpace(SearchBox.Text) && filter.Status is null
                && filter.From is null && filter.To is null;
            EmptyText.Text = noFilter
                ? "Chưa có báo giá nào."
                : "Không tìm thấy báo giá nào khớp bộ lọc.";
            EmptyPanel.Visibility = Visibility.Visible;
            EmptyCreateButton.Visibility = noFilter ? Visibility.Visible : Visibility.Collapsed;
            // N5: nút "Xóa bộ lọc" trong trạng thái trống hiện khi bất kỳ 1 trong 4 bộ lọc đang bật.
            EmptyClearButton.Visibility = !noFilter ? Visibility.Visible : Visibility.Collapsed;
            return;
        }
        EmptyPanel.Visibility = Visibility.Collapsed;
        ContentPanel.Children.Add(BuildListHeader());
        foreach (var q in list)
            ContentPanel.Children.Add(BuildListRow(q));
    }

    private static Grid BuildListHeader()
    {
        // J2: hàng tiêu đề cùng lề ngang 16px như hàng dữ liệu (cùng mẫu S8/S9/S14).
        var grid = new Grid { Margin = new Thickness(16, 0, 16, 4) };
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
            // D3: nhịp hàng danh sách — Margin dưới 16, Padding dọc 16 (chuẩn nhà §A4).
            Padding = new Thickness(16),
            Margin = new Thickness(0, 0, 0, 16),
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

    // Sửa sau code-review (vòng việc 98, spec §3.1): chữ chip RIÊNG cho theme sáng —
    // sắc tối hơn token *Text 1 nấc, đo được ≥ 4,5:1 trên nền chip alpha 0x33 (nền thẻ trắng):
    // đỏ #B91C1C 4,99:1 · cyan #155E75 6,02:1 · vàng #854D0E 5,89:1 · xanh lá #166534 5,99:1 · xám #475569 6,95:1.
    // (Màu gợi ý trong handoff — cyan #0E7490 4,44:1, vàng #A16207 4,24:1, xanh lá #15803D 4,22:1 —
    // KHÔNG đạt trên nền alpha 0x33 nên đã đậm thêm 1 nấc; chỉ đỏ #B91C1C giữ nguyên gợi ý.)
    // Token trong LightTheme/DarkTheme.xaml KHÔNG đổi (chờ Giám đốc chốt); theme tối giữ
    // token *Text (đỏ 4,63:1 · cyan 4,59:1 · vàng 5,05:1 · xanh lá 4,81:1 trên nền alpha tối).
    private static readonly Color ChipRedTextLight = Color.FromRgb(0xB9, 0x1C, 0x1C);
    private static readonly Color ChipCyanTextLight = Color.FromRgb(0x15, 0x5E, 0x75);
    private static readonly Color ChipYellowTextLight = Color.FromRgb(0x85, 0x4D, 0x0E);
    private static readonly Color ChipGreenTextLight = Color.FromRgb(0x16, 0x65, 0x34);
    private static readonly Color ChipGrayTextLight = Color.FromRgb(0x47, 0x55, 0x69);

    /// <summary>Chữ chip theo theme: sáng → sắc tối riêng ở trên (đủ 4,5:1 trên nền
    /// chip alpha); tối → token *Text (đã đủ trên nền tối). Nhận biết theme sáng
    /// bằng nền thẻ trắng; không có Application thì về màu sáng (mặc định).</summary>
    private static SolidColorBrush ChipText(string tokenKey, Color lightColor)
    {
        var app = Application.Current;
        if (app is not null)
        {
            try
            {
                if (app.Resources["CardBg"] is SolidColorBrush card
                    && card.Color.R == 0xFF && card.Color.G == 0xFF && card.Color.B == 0xFF)
                    return new SolidColorBrush(lightColor);
                return (SolidColorBrush)app.Resources[tokenKey];
            }
            catch { /* về màu sáng bên dưới */ }
        }
        return new SolidColorBrush(lightColor);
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
        // V2-15 T13 (§A1): chữ chip dùng token *Text theo theme — không dùng màu tô
        // làm chữ (Từ chối dùng #EF4444 làm chữ chỉ 4,22:1; Nháp/Hết hạn dùng xám
        // #C6CBD8 còn tệ hơn). Nền mờ chip vẫn lấy từ màu tô (fill) như cũ.
        // Sửa sau code-review (vòng việc 98, §3.1): token *Text trên nền chip alpha
        // 0x33 vẫn dưới 4,5:1 ở theme sáng (đỏ 3,72:1 · cyan 4,44:1 · vàng 4,32:1 ·
        // xanh lá 4,22:1 · xám 4,36:1) nên chữ chip dùng sắc tối riêng (ChipText).
        var foreground = status switch
        {
            QuoteStatus.DaGui => ChipText("CyanText", ChipCyanTextLight),
            QuoteStatus.Duyet => ChipText("GreenText", ChipGreenTextLight),
            QuoteStatus.TuChoi => ChipText("RedText", ChipRedTextLight),
            _ => ChipText("TextSub", ChipGrayTextLight)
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
                Foreground = foreground
            }
        };
        Grid.SetColumn(chip, col);
        return chip;
    }

    private void RenderPipeline()
    {
        var deals = Quotes.ListDeals(DealFilter.Default);
        _resultCountText.Text = $"{deals.Count} thương vụ";
        if (deals.Count == 0)
        {
            // §A7: trống = 1 câu + 1 nút "Tạo báo giá".
            EmptyText.Text = "Chưa có thương vụ nào.";
            EmptyPanel.Visibility = Visibility.Visible;
            EmptyClearButton.Visibility = Visibility.Collapsed;
            EmptyCreateButton.Visibility = Visibility.Visible;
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
                inner.Children.Add(new TextBlock { Text = deal.CustomerName, FontSize = 14, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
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

    // V2-15 T7: sender nullable (object?) để gán được cho EventHandler<T>
    // (CS8622: EventHandler<T> khai sender object?) khi móc trong code thay vì XAML.
    private void Filter_Changed(object? sender, RoutedEventArgs e) { if (IsLoaded) Refresh(); }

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
