using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R12 — S11 Báo giá (spec V2.1 §C-S11, kế hoạch §2.12): danh sách báo giá với
/// lọc gộp 3 nút [Tất cả | Chưa chốt | Đã chốt] (Chưa chốt = Nháp + Đã gửi;
/// Đã chốt = Khách duyệt + Từ chối + Hết hạn — theo ticket việc 125) + nút
/// "Xóa bộ lọc" về "Tất cả" (D-S11, L-07) + dòng tồn khả dụng trên thẻ (chỉ hiện
/// khi báo giá đã có BOM) + nút Duyệt/Từ chối/Hết hạn trên thẻ (gọi QuoteService
/// — giữ chỗ tự tạo/giải phóng theo §D3).
/// D-S11 (SPEC-N5, việc 129 Sóng 3): 1 dữ liệu, 2 cách nhìn — nút chuyển chế độ
/// [Danh sách | Pipeline] (nút đang chọn PrimaryButton tím, ngoại lệ §C-S11);
/// Pipeline 5 cột theo giai đoạn thương vụ (Tư vấn → Khảo sát → Báo giá → Ký
/// hợp đồng → Bàn giao), kéo-thả thẻ đổi giai đoạn (mẫu Kanban R5); lọc khoảng
/// ngày theo QuoteDate (chỉ ở Danh sách); dòng tỉ lệ thắng theo công thức V2-15
/// (Đã gửi = đã gửi trở đi, tỉ lệ = Duyệt / Đã gửi); tự hết hạn khi mở màn:
/// quét Nháp/Đã gửi quá hạn (QuoteDate + ValidDays &lt; hôm nay giờ VN) → gọi
/// Expire + hiện dòng đếm "Đã chuyển N báo giá sang Hết hạn".
/// Việc 129 vòng nối dây: đổi giai đoạn khi kéo-thả đã lưu được thật qua
/// QuoteService.MoveDealStage (ghi audit, chặn quyền quote.create); tra cứu
/// giai đoạn dời vào service qua ListDeals (xem TryMoveDealStage).
/// Quyền: Sale thấy S11 (quote.view); Thợ/Giám sát/Thủ kho không thấy.
/// Nối vào MainWindow.Show ở R18 (QuotesScreen, lazy + Refresh — mở lại giữ bộ
/// lọc); mở báo giá qua callback OpenQuote (MainWindow.OpenQuote → S12).
/// </summary>
public sealed class QuoteListView : UserControl
{
    private readonly AppDb _db;
    private readonly Func<User> _currentUser;
    private readonly Action<long>? _onOpenQuote;
    private readonly QuoteService _svc;
    private readonly BomService _bom;
    private readonly StackPanel _cardsPanel = new();
    private readonly TextBlock _countText = new() { FontSize = 14 };
    private readonly TextBlock _errorText = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap, Tag = "ErrorText" };
    private readonly Button _listButton = new() { Content = "Danh sách" };
    private readonly Button _pipelineButton = new() { Content = "Pipeline" };
    private readonly TextBlock _summaryText = new() { FontSize = 14, Tag = "WinRateLine" };
    private readonly TextBlock _expireNotice = new() { FontSize = 14, Tag = "ExpireNotice", TextWrapping = TextWrapping.Wrap };
    private readonly DatePicker _fromPicker = new() { Width = 150, Tag = "DateFrom" };
    private readonly DatePicker _toPicker = new() { Width = 150, Tag = "DateTo" };
    private readonly StackPanel _pipelineRow = new() { Orientation = Orientation.Horizontal };
    private readonly ScrollViewer _pipelineScroll = new()
    {
        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
    };
    private bool _pipelineMode;
    private Dictionary<long, DealStage> _dealStages = new();
    private const string DateFilterPipelineTooltip = "Lọc khoảng ngày chỉ áp dụng ở chế độ Danh sách.";
    private readonly Button _allButton = new() { Content = "Tất cả", Tag = QuoteListFilter.All };
    private readonly Button _openButton = new() { Content = "Chưa chốt", Tag = QuoteListFilter.ChuaChot };
    private readonly Button _closedButton = new() { Content = "Đã chốt", Tag = QuoteListFilter.DaChot };
    private QuoteListFilter _filter = QuoteListFilter.All;

    public QuoteListView(AppDb db, Func<User> currentUser, Action<long>? onOpenQuote = null)
    {
        _db = db;
        _currentUser = currentUser;
        _onOpenQuote = onOpenQuote;
        _svc = new QuoteService(db);
        _bom = new BomService(db);
        Build();
        Refresh();
    }

    private void Build()
    {
        var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var stack = new StackPanel { Margin = new Thickness(16) };
        root.Content = stack;
        Content = root;

        stack.Children.Add(new TextBlock { Text = "Báo giá", FontSize = 22, FontWeight = FontWeights.Bold });
        var desc = new TextBlock
        {
            Text = "Danh sách báo giá — lọc gộp: Chưa chốt (Nháp + Đã gửi), Đã chốt (Khách duyệt + Từ chối + Hết hạn). Chuyển sang Pipeline để xem theo giai đoạn bán hàng.",
            FontSize = 14,
            Margin = new Thickness(0, 4, 0, 12),
        };
        desc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        stack.Children.Add(desc);

        if (!_svc.CanView(_currentUser()))
        {
            var denied = new TextBlock
            {
                Text = "Bạn không có quyền xem báo giá.",
                FontSize = 14,
                Margin = new Thickness(0, 12, 0, 0),
            };
            denied.Foreground = TaskCard.Brush("RedText", "#DC2626");
            stack.Children.Add(denied);
            return;
        }

        var modeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        foreach (var b in new[] { _listButton, _pipelineButton })
        {
            b.FontSize = 14;
            b.Height = 40;
            b.Margin = new Thickness(0, 0, 8, 0);
            b.Padding = new Thickness(16, 0, 16, 0);
            b.Click += (_, _) => { _pipelineMode = b == _pipelineButton; Refresh(); };
            modeRow.Children.Add(b);
        }
        stack.Children.Add(modeRow);
        _summaryText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _summaryText.Margin = new Thickness(0, 0, 0, 12);
        stack.Children.Add(_summaryText);

        var filterRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        foreach (var b in new[] { _allButton, _openButton, _closedButton })
        {
            b.FontSize = 14;
            b.Height = 40;
            b.Margin = new Thickness(0, 0, 8, 0);
            b.Padding = new Thickness(16, 0, 16, 0);
            b.Click += (_, _) => { _filter = (QuoteListFilter)b.Tag!; Refresh(); };
            filterRow.Children.Add(b);
        }

        // SPEC-N5 (D-S11): lọc khoảng ngày theo QuoteDate (mẫu V2-15: DatePicker
        // 150px; chỉ áp dụng ở chế độ Danh sách — pipeline hiện theo giai đoạn nên
        // 2 ô bị mờ + tooltip khi sang Pipeline, ngày đã chọn vẫn giữ khi đổi chế độ).
        filterRow.Children.Add(new TextBlock { Text = "Từ ngày:", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 4, 0) });
        _fromPicker.SelectedDateChanged += (_, _) => { if (IsLoaded) Refresh(); };
        filterRow.Children.Add(_fromPicker);
        filterRow.Children.Add(new TextBlock { Text = "Đến ngày:", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 4, 0) });
        _toPicker.SelectedDateChanged += (_, _) => { if (IsLoaded) Refresh(); };
        filterRow.Children.Add(_toPicker);

        // L-07 (D-S11): nút "Xóa bộ lọc" đặt lại về "Tất cả" (mẫu S7/S1, TextButton
        // cuối hàng lọc). Khác với giữ nguyên bộ lọc khi mở lại — đó là nhờ view
        // được giữ lại (lazy + Refresh ở MainWindow), không phải nút này.
        // D-S11: "Xóa bộ lọc" xóa cả khoảng ngày (V2-15 N5: xóa cả 4 thứ).
        var clearButton = new Button { Content = "Xóa bộ lọc", Style = TaskCard.TryStyle("TextButton"), Margin = new Thickness(16, 0, 0, 0) };
        clearButton.Click += (_, _) => { _filter = QuoteListFilter.All; _fromPicker.SelectedDate = null; _toPicker.SelectedDate = null; Refresh(); };
        filterRow.Children.Add(clearButton);

        stack.Children.Add(filterRow);
        _countText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _countText.Margin = new Thickness(0, 0, 0, 8);
        stack.Children.Add(_countText);
        _errorText.Foreground = TaskCard.Brush("RedText", "#DC2626");
        _errorText.Margin = new Thickness(0, 0, 0, 8);
        stack.Children.Add(_errorText);
        _expireNotice.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _expireNotice.Margin = new Thickness(0, 0, 0, 8);
        stack.Children.Add(_expireNotice);
        stack.Children.Add(_cardsPanel);
        _pipelineScroll.Content = _pipelineRow;
        _pipelineScroll.Visibility = Visibility.Collapsed;
        stack.Children.Add(_pipelineScroll);
    }

    public void Refresh()
    {
        if (!_svc.CanView(_currentUser())) return;
        _errorText.Text = "";
        _expireNotice.Text = "";
        foreach (var b in new[] { _allButton, _openButton, _closedButton })
            b.Style = (QuoteListFilter)b.Tag! == _filter
                ? TaskCard.TryStyle("PrimaryButton")
                : TaskCard.TryStyle("SecondaryButton");
        // SPEC-N5: nút chế độ đang chọn dùng PrimaryButton tím (ngoại lệ §C-S11
        // đã được Giám đốc ghi nhận, không tính vi phạm §H #2).
        _listButton.Style = TaskCard.TryStyle(_pipelineMode ? "SecondaryButton" : "PrimaryButton");
        _pipelineButton.Style = TaskCard.TryStyle(_pipelineMode ? "PrimaryButton" : "SecondaryButton");
        // Lọc ngày chỉ áp dụng ở Danh sách (V2-15 N5): sang Pipeline thì mờ 2 ô.
        _fromPicker.IsEnabled = !_pipelineMode;
        _toPicker.IsEnabled = !_pipelineMode;
        _fromPicker.ToolTip = _pipelineMode ? DateFilterPipelineTooltip : null;
        _toPicker.ToolTip = _pipelineMode ? DateFilterPipelineTooltip : null;

        var all = _svc.ListQuotes(QuoteListFilter.All);
        var expired = ExpireOverdueQuotes(all);
        if (expired > 0) _expireNotice.Text = $"Đã chuyển {expired} báo giá sang Hết hạn";

        // Dòng tỉ lệ thắng (công thức V2-15 Summary): Đã gửi = đã gửi trở đi
        // (Đã gửi/Duyệt/Từ chối/Hết hạn, trừ Nháp); tỉ lệ = Duyệt / Đã gửi.
        var sent = all.Count(q => q.Status is QuoteStatus.DaGui or QuoteStatus.Duyet
            or QuoteStatus.TuChoi or QuoteStatus.HetHan);
        var approved = all.Count(q => q.Status == QuoteStatus.Duyet);
        var winRate = sent == 0 ? 0 : (int)Math.Round(100.0 * approved / sent);
        _summaryText.Text = $"Đã gửi {sent} · Khách duyệt {approved} · Tỉ lệ thắng {winRate}%";

        var quotes = _filter switch
        {
            QuoteListFilter.ChuaChot => all.Where(q => q.Status is QuoteStatus.Nhap or QuoteStatus.DaGui).ToList(),
            QuoteListFilter.DaChot => all.Where(q => q.Status is QuoteStatus.Duyet or QuoteStatus.TuChoi or QuoteStatus.HetHan).ToList(),
            _ => all,
        };
        if (_pipelineMode) RenderPipeline(quotes);
        else RenderList(quotes);
    }

    private void RenderList(List<Quote> quotes)
    {
        _cardsPanel.Visibility = Visibility.Visible;
        _pipelineScroll.Visibility = Visibility.Collapsed;
        DateOnly? from = _fromPicker.SelectedDate is DateTime fd ? DateOnly.FromDateTime(fd) : null;
        DateOnly? to = _toPicker.SelectedDate is DateTime td ? DateOnly.FromDateTime(td) : null;
        if (from is not null && to is not null && from > to)
        {
            // V2-15 N5: khoảng sai không hiện MessageBox, vùng danh sách hiện câu lỗi.
            _errorText.Text = "Khoảng ngày chưa đúng — ngày bắt đầu phải trước ngày kết thúc.";
            _countText.Text = "0 báo giá.";
            _cardsPanel.Children.Clear();
            return;
        }
        var filtered = quotes
            .Where(q => (from is null || q.QuoteDate >= from) && (to is null || q.QuoteDate <= to))
            .ToList();
        _countText.Text = $"{filtered.Count} báo giá.";
        _cardsPanel.Children.Clear();
        foreach (var quote in filtered) _cardsPanel.Children.Add(BuildCard(quote));
    }

    private void RenderPipeline(List<Quote> quotes)
    {
        _cardsPanel.Visibility = Visibility.Collapsed;
        _pipelineScroll.Visibility = Visibility.Visible;
        _countText.Text = $"{quotes.Count} báo giá.";
        _dealStages = LoadDealStages();
        _pipelineRow.Children.Clear();
        foreach (var (stage, stageName) in DealStageNames.All)
        {
            var inStage = quotes.Where(q => StageOf(q) == stage).ToList();
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = stageName, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
            var count = new TextBlock { Text = inStage.Count + " báo giá", FontSize = 13, Margin = new Thickness(0, 0, 0, 12) };
            count.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            stack.Children.Add(count);
            if (inStage.Count == 0)
            {
                // V2-15 N7: cột trống hiện "Kéo thẻ vào đây." ngay dưới dòng đếm.
                var empty = new TextBlock { Text = "Kéo thẻ vào đây.", FontSize = 13, Margin = new Thickness(0, 0, 0, 8) };
                empty.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
                stack.Children.Add(empty);
            }
            foreach (var quote in inStage)
            {
                var card = BuildCard(quote);
                var quoteId = quote.Id;
                card.MouseMove += (_, e) => CardMouseMove(e, card, quoteId);
                stack.Children.Add(card);
            }
            var col = new Border
            {
                BorderBrush = TaskCard.Brush("Border", "#D9DEE5"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Width = 300,
                Margin = new Thickness(0, 0, 16, 0),
                Padding = new Thickness(12),
                AllowDrop = true,
                Tag = stage,
            };
            col.Drop += ColumnDrop;
            col.Child = new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _pipelineRow.Children.Add(col);
        }
    }

    private DealStage StageOf(Quote quote) =>
        _dealStages.TryGetValue(quote.DealId, out var stage) ? stage : DealStage.TuVan;

    /// <summary>Tra giai đoạn thương vụ của từng báo giá qua service
    /// (QuoteService.ListDeals — việc 129 vòng nối dây dời tra cứu này khỏi view;
    /// trước đây view tự đọc bảng Deals trực tiếp). Báo giá không tra được thương
    /// vụ (không xảy ra với FK) thì về cột Tư vấn để thẻ không biến mất khỏi pipeline.</summary>
    private Dictionary<long, DealStage> LoadDealStages()
    {
        var map = new Dictionary<long, DealStage>();
        foreach (var deal in _svc.ListDeals()) map[deal.Id] = deal.Stage;
        return map;
    }

    /// <summary>SPEC-N5 (D-S11) — tự hết hạn khi mở màn (BỔ SUNG, chưa từng có cả
    /// ở V2-15: ExpireIfNeeded cũ chỉ hết hạn Đã gửi, theo UTC, khi đọc; vòng này
    /// hết hạn cả Nháp/Đã gửi, "hôm nay" theo giờ VN): quét báo giá Nháp/Đã gửi
    /// có QuoteDate + ValidDays &lt; hôm nay (giờ VN, <see cref="LocalDate"/>) →
    /// gọi service Expire (giải phóng giữ chỗ §D3 + ghi lịch sử) + trả số lượng
    /// để hiện dòng thông báo — KHÔNG hết hạn lặng lẽ. Chỉ chạy khi người dùng
    /// có quyền quote.create (cùng quyền nút [Hết hạn] bấm tay). Trạng thái trong
    /// bộ nhớ được cập nhật theo (như ExpireIfNeeded cũ) để danh sách + dòng tỉ
    /// lệ thắng hiện đúng ngay trong lần mở này.</summary>
    private int ExpireOverdueQuotes(List<Quote> quotes)
    {
        if (!Authorization.HasPermission(_db, _currentUser(), PermissionKeys.QuoteCreate)) return 0;
        var today = LocalDate.Today();
        var expired = 0;
        foreach (var quote in quotes)
        {
            if (quote.Status is not (QuoteStatus.Nhap or QuoteStatus.DaGui)) continue;
            if (quote.ValidUntil >= today) continue;
            var actor = _currentUser();
            if (ViewServiceCall.Run(() => _svc.Expire(actor, quote.Id), msg => _errorText.Text = msg))
            {
                quote.Status = QuoteStatus.HetHan;
                expired++;
            }
        }
        return expired;
    }

    private void CardMouseMove(MouseEventArgs e, Border card, long quoteId)
    {
        // Mẫu kéo-thả Kanban R5 (KanbanView.CardMouseMove): dữ liệu kéo là id dạng text.
        if (e.LeftButton != MouseButtonState.Pressed) return;
        DragDrop.DoDragDrop(card, "quote:" + quoteId, DragDropEffects.Move);
    }

    private void ColumnDrop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.Text)) return;
        if (sender is not Border col || col.Tag is not DealStage stage) return;
        if (!TryParseDragData(e.Data.GetData(DataFormats.Text), out var quoteId)) return;
        _dealStages = LoadDealStages();
        var quote = _svc.GetQuote(quoteId);
        if (quote is null || StageOf(quote) == stage) return;
        if (MessageBox.Show($"Chuyển báo giá “{quote.Code} / {quote.ProjectName}” sang giai đoạn “{DealStageNames.NameOf(stage)}”?",
                "Đổi giai đoạn", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        if (TryMoveDealStage(quoteId, stage)) Refresh();
    }

    /// <summary>Định dạng dữ liệu kéo-thả của thẻ pipeline: "quote:{QuoteId}"
    /// (V2-15 dùng "deal:{DealId}"; cây rebuild kéo thẻ báo giá nên dùng quote).</summary>
    public static bool TryParseDragData(object? data, out long quoteId)
    {
        quoteId = 0;
        if (data is not string text) return false;
        if (!text.StartsWith("quote:", StringComparison.Ordinal)) return false;
        return long.TryParse(text[6..], out quoteId);
    }

    /// <summary>Điểm nối duy nhất cho đổi giai đoạn thương vụ khi kéo-thả —
    /// việc 129 vòng nối dây: gọi QuoteService.MoveDealStage (đổi thật trong DB +
    /// ghi audit, chặn quyền ở service); lỗi hiện đỏ qua ViewServiceCall, không
    /// sập UI. Không sửa ColumnDrop.</summary>
    public bool TryMoveDealStage(long quoteId, DealStage stage)
    {
        var quote = _svc.GetQuote(quoteId);
        if (quote is null)
        {
            _errorText.Text = "Báo giá không tồn tại.";
            return false;
        }
        return ViewServiceCall.Run(
            () => _svc.MoveDealStage(_currentUser(), quote.DealId, stage),
            msg => _errorText.Text = msg);
    }

    private Border BuildCard(Quote quote)
    {
        var card = new Border
        {
            Tag = "QuoteCard",
            BorderBrush = TaskCard.Brush("Border", "#D9DEE5"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 12),
        };
        var stack = new StackPanel();
        card.Child = stack;

        var head = new TextBlock
        {
            Text = $"{quote.Code} — {quote.CustomerName}",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
        };
        stack.Children.Add(head);
        var project = new TextBlock
        {
            Text = quote.ProjectName,
            FontSize = 14,
            Margin = new Thickness(0, 2, 0, 0),
        };
        project.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        stack.Children.Add(project);
        var status = new TextBlock
        {
            Text = $"Trạng thái: {QuoteStatusNames.NameOf(quote.Status)}",
            FontSize = 14,
            Margin = new Thickness(0, 2, 0, 0),
        };
        stack.Children.Add(status);

        string totalText;
        var totalError = false;
        try
        {
            var totals = QuoteService.ComputeTotals(quote, _svc.ListItems(quote.Id));
            totalText = $"Tổng cộng: {MoneyFormat.Vnd(totals.GrandTotal)}";
        }
        catch (RuleException)
        {
            // STD-N11 (D-S11): báo giá lỗi tính tổng phải hiện cảnh báo đỏ, không
            // được nuốt thành "—" rồi chìm trong danh sách.
            totalText = "Tổng cộng: lỗi dữ liệu";
            totalError = true;
        }

        var total = new TextBlock { Text = totalText, FontSize = 14, Margin = new Thickness(0, 2, 0, 0) };
        if (totalError) total.Foreground = TaskCard.Brush("RedText", "#DC2626");
        stack.Children.Add(total);

        // Dòng tồn khả dụng (§C-S11): chỉ hiện khi báo giá đã có BOM.
        var availability = _bom.AvailabilityLine(quote.Id);
        if (availability is not null)
        {
            var avail = new TextBlock
            {
                Tag = "AvailabilityLine",
                Text = availability,
                FontSize = 13,
                Margin = new Thickness(0, 2, 0, 0),
            };
            avail.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            stack.Children.Add(avail);
        }

        var actionRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        if (_onOpenQuote is not null)
        {
            var open = new Button { Content = "Mở báo giá", Style = TaskCard.TryStyle("CompactButton"), Margin = new Thickness(0, 0, 8, 0) };
            open.Click += (_, _) => _onOpenQuote(quote.Id);
            actionRow.Children.Add(open);
        }

        if (quote.Status is QuoteStatus.Nhap or QuoteStatus.DaGui)
        {
            var approve = new Button { Content = "Duyệt", Style = TaskCard.TryStyle("PrimaryButton"), Margin = new Thickness(0, 0, 8, 0) };
            approve.Click += (_, _) => DoStatus(() => _svc.Approve(_currentUser(), quote.Id));
            actionRow.Children.Add(approve);
        }

        if (quote.Status is QuoteStatus.Nhap or QuoteStatus.DaGui or QuoteStatus.Duyet)
        {
            var reject = new Button { Content = "Từ chối", Style = TaskCard.TryStyle("SecondaryButton"), Margin = new Thickness(0, 0, 8, 0) };
            reject.Click += (_, _) => DoStatus(() => _svc.Reject(_currentUser(), quote.Id));
            actionRow.Children.Add(reject);
        }

        if (quote.Status is QuoteStatus.Nhap or QuoteStatus.DaGui)
        {
            var expire = new Button { Content = "Hết hạn", Style = TaskCard.TryStyle("TextButton") };
            expire.Click += (_, _) => DoStatus(() => _svc.Expire(_currentUser(), quote.Id));
            actionRow.Children.Add(expire);
        }

        if (actionRow.Children.Count > 0) stack.Children.Add(actionRow);
        return card;
    }

    // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
    private void DoStatus(Action action)
    {
        if (ViewServiceCall.Run(action, msg => _errorText.Text = msg))
            Refresh();
    }
}
