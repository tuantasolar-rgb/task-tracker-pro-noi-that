using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R13 — S12 Soạn báo giá (spec V2.1 §C-S12, kế hoạch §2.12/§0-K1/§0-K2):
/// VAT theo từng dòng (dropdown 10%/8%, mặc định 10 — không có ô VAT cấp báo giá,
/// không còn logic cọc 50%), gợi ý kho khi gõ mô tả, checkbox "Hiện khi xuất PDF" từng nhóm,
/// khối "Lịch thanh toán" N đợt dưới khối tổng tiền (mặc định 40/40/20 từ S6).
/// Hàng hạng mục = 996px theo spec (250+70+60+130+110+130+70 + lề 6×8 + nút 128).
/// Xuất PDF dùng đường xuất R15 (PdfExport / PrintService.ExportPdf — font DejaVu
/// nhúng toàn bộ, có dấu): màn này chỉ quyết nhóm nào được xuất (ShowInPdf) và ẩn
/// tình trạng kho/chip mã VT khỏi dữ liệu xuất; nút "Xuất PDF" sáng từ Đã gửi trở đi
/// (riêng Đã duyệt xuống Secondary để "Tạo dự án" là nút chính duy nhất — quyết §H #2, việc 130 W3).
/// View mở theo báo giá đã có (S11 tạo báo giá trước) — quoteId không tìm thấy
/// thì chỉ hiện lỗi, không tự tạo báo giá mới (tạo mới thuộc luồng S11/R12).
/// R18/nối màn: báo giá Đã duyệt hiện nút [Tạo hợp đồng] → tạo HĐ qua
/// ContractService.CreateFromQuote rồi mở S14 của HĐ vừa tạo (callback
/// onContractCreated — MainWindow nối sang ShowContract).
/// SPEC-N4 (việc 129): tự lưu nháp khi rời khỏi ô nhập (LostFocus) + khi đổi
/// ngày/chiết khấu — chỉ cho báo giá đang soạn (Nháp), qua ViewServiceCall;
/// nút chính ở Đã duyệt là [Tạo dự án] (Primary), [Tạo hợp đồng] xuống Secondary.
/// </summary>
public sealed class QuoteEditView : UserControl
{
    // Cỡ cột hàng hạng mục (spec §C-S12): 7 cột + 6 lề 8px + nút ↑/↓/Xóa = 996px.
    private static readonly double[] RowColumnWidths =
        { 250, 8, 70, 8, 60, 8, 130, 8, 110, 8, 130, 8, 70, 32, 4, 32, 4, 56 };

    private const double RowWidth = 996;

    private readonly AppDb _db;
    private readonly Func<User> _currentUser;
    private readonly Action<long>? _onContractCreated;
    private readonly Action<long>? _onOpenBom;
    private readonly Action<long>? _onOpenProject;
    private readonly Action? _onOpenInventory;
    private readonly QuoteService _svc;
    private readonly StockService _stock;
    private readonly long _quoteId;
    private Quote? _quote;
    private readonly List<GroupState> _groups = new();
    private List<PaymentInstallmentDraft> _schedule = new();
    private string? _scheduleParseError;
    private bool _applyingSuggestion;

    private readonly StackPanel _groupsPanel = new();
    private readonly StackPanel _scheduleRows = new();
    private readonly TextBlock _scheduleTotalText = new() { FontSize = 14, Margin = new Thickness(0, 4, 0, 0) };
    private readonly TextBlock _exportSummaryText = new() { FontSize = 14, Margin = new Thickness(0, 4, 0, 0) };
    private readonly TextBlock _subtotalText = new() { FontSize = 14 };
    private readonly TextBlock _discountText = new() { FontSize = 14 };
    private readonly TextBlock _vatText = new() { FontSize = 14 };
    private readonly TextBlock _grandTotalText = new() { FontSize = 16, FontWeight = FontWeights.Bold };
    private readonly TextBlock _wordsText = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _statusText = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
    private readonly Button _sendButton = new() { Content = "Gửi báo giá", Style = TaskCard.TryStyle("PrimaryButton") };
    private readonly Button _exportButton = new() { Content = "Xuất PDF", Style = TaskCard.TryStyle("PrimaryButton") };
    private readonly Button _saveButton = new() { Content = "Lưu nháp", Style = TaskCard.TryStyle("SecondaryButton"), Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _createContractButton = new() { Content = "Tạo hợp đồng", Style = TaskCard.TryStyle("SecondaryButton") };
    private readonly Button _createProjectButton = new() { Content = "Tạo dự án", Style = TaskCard.TryStyle("PrimaryButton") };

    private sealed class GroupState
    {
        public required QuoteGroup Group { get; init; }
        public required StackPanel ItemsPanel { get; init; }
        public required CheckBox PdfCheck { get; init; }
        public List<ItemState> Items { get; } = new();
    }

    private sealed class ItemState
    {
        public required QuoteItem Item { get; init; }
        public required TextBox DescBox { get; init; }
        public required TextBox QtyBox { get; init; }
        public required TextBox UnitBox { get; init; }
        public required TextBox PriceBox { get; init; }
        public required ComboBox TypeBox { get; init; }
        public required TextBlock AmountText { get; init; }
        public required ComboBox VatBox { get; init; }
        public required ListBox SuggestBox { get; init; }
        public required TextBlock ChipText { get; init; }
        public required TextBlock StockText { get; init; }
        public required TextBlock VatNoteText { get; init; }
        public required TextBlock VatWarnText { get; init; }
        // STD-N12 — dòng báo lỗi số nhập sai (số lượng/đơn giá), hiện ngay dưới dòng.
        public required TextBlock NumErrorText { get; init; }
        public required Button UpButton { get; init; }
        public required Button DownButton { get; init; }
        public required Button DeleteButton { get; init; }
    }

    public QuoteEditView(AppDb db, Func<User> currentUser, long quoteId, Action<long>? onContractCreated = null, Action<long>? onOpenBom = null,
        Action<long>? onOpenProject = null, Action? onOpenInventory = null)
    {
        _db = db;
        _currentUser = currentUser;
        _onContractCreated = onContractCreated;
        _onOpenBom = onOpenBom;
        _onOpenProject = onOpenProject;
        _onOpenInventory = onOpenInventory;
        _quoteId = quoteId;
        _svc = new QuoteService(db);
        _stock = new StockService(db);
        _quote = _svc.GetQuote(quoteId);
        Build();
        if (_quote is not null) LoadFromService();
    }

    /// <summary>Tổng chiều rộng hàng hạng mục theo spec (đo bằng code ở cửa sổ 1280).</summary>
    public static double ItemRowWidth => RowWidth;

    private User Actor() => _currentUser();

    private void Build()
    {
        var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var stack = new StackPanel { Margin = new Thickness(16) };
        root.Content = stack;
        Content = root;

        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(new TextBlock { Text = "Soạn báo giá", FontSize = 22, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
        titleRow.Children.Add(new TextBlock
        {
            Text = _quote is null ? "" : "  " + _quote.Code,
            FontSize = 22,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
        });
        stack.Children.Add(titleRow);

        if (_quote is null)
        {
            var err = new TextBlock
            {
                Text = "Không tìm thấy báo giá — mở từ danh sách báo giá (S11) để soạn.",
                FontSize = 14,
                Margin = new Thickness(0, 12, 0, 0),
            };
            err.Foreground = TaskCard.Brush("RedText", "#DC2626");
            stack.Children.Add(err);
            return;
        }

        stack.Children.Add(Info("VAT theo từng dòng (mặc định 10%). Dòng 8% chỉ dùng cho hạng mục thuộc diện giảm theo Nghị định 174/2025."));
        stack.Children.Add(BuildHeaderFields());
        stack.Children.Add(BuildDiscountRow());

        var groupsTitle = new TextBlock { Text = "Hạng mục theo nhóm", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 16, 0, 8) };
        stack.Children.Add(groupsTitle);
        stack.Children.Add(_groupsPanel);
        var addGroupButton = new Button { Content = "[+ Thêm nhóm]", Style = TaskCard.TryStyle("CompactButton"), Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        addGroupButton.Click += (_, _) =>
        {
            _groups.Add(NewGroupState(new QuoteGroup { QuoteId = _quoteId, Name = "Nhóm mới", ShowInPdf = true }));
            RenderGroups();
            RecalcTotals();
        };
        stack.Children.Add(addGroupButton);

        stack.Children.Add(BuildTotalsBlock());
        stack.Children.Add(BuildScheduleBlock());

        var exportTitle = new TextBlock { Text = "Xuất PDF", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 16, 0, 4) };
        stack.Children.Add(exportTitle);
        stack.Children.Add(_exportSummaryText);
        var pdfNote = new TextBlock
        {
            Text = "Nhóm bỏ tick “Hiện khi xuất PDF” sẽ ẩn khỏi PDF (vẫn tính vào tổng); tình trạng kho và chip mã VT không xuất ra PDF.",
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0),
        };
        pdfNote.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        stack.Children.Add(pdfNote);

        var actionRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        _saveButton.Click += (_, _) => DoSaveDraft();
        actionRow.Children.Add(_saveButton);
        if (_quote.Status == QuoteStatus.Nhap)
        {
            _sendButton.Click += (_, _) => DoSend();
            actionRow.Children.Add(_sendButton);
        }
        else
        {
            // W3 (việc 130, S12 — bổ sung (a), quyết §H #2): Đã duyệt đã có nút
            // chính "Tạo dự án" (Primary) nên "Xuất PDF" xuống Secondary; các trạng
            // thái khác giữ nguyên như việc 127 (Đã gửi trở đi Primary).
            if (_quote.Status == QuoteStatus.Duyet)
                _exportButton.Style = TaskCard.TryStyle("SecondaryButton");
            _exportButton.Click += (_, _) => ExportPdf();
            actionRow.Children.Add(_exportButton);
        }

        // R18/nối màn: S13 chỉ mở được từ đây (S11 không có nút BOM — file ngoài
        // ranh giới R18); nút chỉ mở màn, không tự tạo dòng BOM.
        if (_onOpenBom is not null)
        {
            var bomButton = new Button { Content = "Xem định mức (BOM)", Style = TaskCard.TryStyle("SecondaryButton"), Margin = new Thickness(8, 0, 0, 0) };
            bomButton.Click += (_, _) => _onOpenBom(_quoteId);
            actionRow.Children.Add(bomButton);
        }

        // R18/nối màn: chỉ báo giá Khách duyệt mới tạo được HĐ; đã có HĐ thì
        // nút không hiện (chặn HĐ thứ 2 đã có ở ContractService.CreateFromQuote).
        // Quyền contract.create kiểm ở tầng service, lỗi hiện ở _statusText.
        // SPEC-N4 (quyết Sóng 0 phương án a): nút chính ở Đã duyệt là "Tạo dự án"
        // (Primary, thêm trước); "Tạo hợp đồng" là Secondary, vẫn 1 cú bấm.
        if (_quote.Status == QuoteStatus.Duyet && _quote.ProjectId is null)
        {
            _createProjectButton.Margin = new Thickness(8, 0, 0, 0);
            _createProjectButton.Click += (_, _) => DoCreateProject();
            actionRow.Children.Add(_createProjectButton);
        }

        if (_quote.Status == QuoteStatus.Duyet && !HasContract())
        {
            _createContractButton.Margin = new Thickness(8, 0, 0, 0);
            _createContractButton.Click += (_, _) => DoCreateContract();
            actionRow.Children.Add(_createContractButton);
        }

        stack.Children.Add(actionRow);
        stack.Children.Add(_statusText);
    }

    private static TextBlock Info(string text)
    {
        var tb = new TextBlock { Text = text, FontSize = 14, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        tb.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        return tb;
    }

    private StackPanel BuildHeaderFields()
    {
        var q = _quote!;
        var panel = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        var row1 = new StackPanel { Orientation = Orientation.Horizontal };
        row1.Children.Add(FieldLabel("Khách hàng:"));
        var customerBox = new TextBox { Text = q.CustomerName, Width = 280, FontSize = 14, Margin = new Thickness(0, 0, 16, 0), Tag = "CustomerName" };
        customerBox.TextChanged += (_, _) => { q.CustomerName = customerBox.Text.Trim(); };
        WireAutoSave(customerBox);
        row1.Children.Add(customerBox);
        row1.Children.Add(FieldLabel("Dự án:"));
        var projectBox = new TextBox { Text = q.ProjectName, Width = 280, FontSize = 14, Tag = "ProjectName" };
        projectBox.TextChanged += (_, _) => { q.ProjectName = projectBox.Text.Trim(); };
        WireAutoSave(projectBox);
        row1.Children.Add(projectBox);
        panel.Children.Add(row1);

        var row2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        row2.Children.Add(FieldLabel("Ngày báo giá:"));
        var dateBox = new TextBox { Text = q.QuoteDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Width = 140, FontSize = 14, Margin = new Thickness(0, 0, 16, 0), Tag = "QuoteDate" };
        dateBox.TextChanged += (_, _) =>
        {
            if (DateOnly.TryParseExact(dateBox.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                q.QuoteDate = d;
        };
        WireAutoSave(dateBox);
        row2.Children.Add(dateBox);
        row2.Children.Add(FieldLabel("Hiệu lực (ngày):"));
        var validBox = new TextBox { Text = q.ValidDays.ToString(CultureInfo.InvariantCulture), Width = 80, FontSize = 14, Tag = "ValidDays" };
        validBox.TextChanged += (_, _) =>
        {
            if (int.TryParse(validBox.Text.Trim(), out var v) && v > 0) q.ValidDays = v;
        };
        WireAutoSave(validBox);
        row2.Children.Add(validBox);
        panel.Children.Add(row2);
        return panel;
    }

    private static TextBlock FieldLabel(string text) =>
        new() { Text = text, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };

    private StackPanel BuildDiscountRow()
    {
        var q = _quote!;
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        panel.Children.Add(FieldLabel("Chiết khấu %:"));
        var pctBox = new TextBox { Text = q.DiscountPercent?.ToString(CultureInfo.InvariantCulture) ?? "", Width = 80, FontSize = 14, Margin = new Thickness(0, 0, 16, 0), Tag = "DiscountPct" };
        pctBox.TextChanged += (_, _) =>
        {
            q.DiscountPercent = NumberParsing.TryParseVn(pctBox.Text.Trim(), out var v) ? v : null;
            if (string.IsNullOrWhiteSpace(pctBox.Text)) q.DiscountPercent = null;
            RecalcTotals();
        };
        WireAutoSave(pctBox);
        panel.Children.Add(pctBox);
        panel.Children.Add(FieldLabel("Chiết khấu (đ):"));
        var amtBox = new TextBox { Text = q.DiscountAmount?.ToString(CultureInfo.InvariantCulture) ?? "", Width = 130, FontSize = 14, Margin = new Thickness(0, 0, 16, 0), Tag = "DiscountAmt" };
        amtBox.TextChanged += (_, _) =>
        {
            q.DiscountAmount = NumberParsing.TryParseVnLong(amtBox.Text.Trim(), out var v) ? v : null;
            if (string.IsNullOrWhiteSpace(amtBox.Text)) q.DiscountAmount = null;
            RecalcTotals();
        };
        WireAutoSave(amtBox);
        panel.Children.Add(amtBox);
        panel.Children.Add(Info("Nhập 1 bên — nếu cả 2 có thì số tiền được dùng."));
        return panel;
    }

    private Border BuildTotalsBlock()
    {
        var box = new Border
        {
            Background = TaskCard.Brush("CardBg", "#FFFFFF"),
            BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Margin = new Thickness(0, 16, 0, 0),
        };
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = "Tổng tiền", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
        stack.Children.Add(TotalRow("Tạm tính:", _subtotalText));
        stack.Children.Add(TotalRow("Chiết khấu:", _discountText));
        stack.Children.Add(TotalRow("VAT (theo dòng):", _vatText));
        stack.Children.Add(TotalRow("Tổng cộng:", _grandTotalText));
        _wordsText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        _wordsText.Margin = new Thickness(0, 4, 0, 0);
        stack.Children.Add(_wordsText);
        box.Child = stack;
        return box;
    }

    private static StackPanel TotalRow(string label, TextBlock value)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
        row.Children.Add(new TextBlock { Text = label, FontSize = 14, Width = 160 });
        row.Children.Add(value);
        return row;
    }

    private StackPanel BuildScheduleBlock()
    {
        var panel = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
        panel.Children.Add(new TextBlock { Text = "Lịch thanh toán", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
        panel.Children.Add(Info("Đợt cuối luôn gắn mốc “Nghiệm thu” — không xóa được, chỉ sửa %. Tổng các đợt phải bằng 100% thì mới gửi được báo giá."));
        panel.Children.Add(_scheduleRows);
        panel.Children.Add(_scheduleTotalText);
        var addButton = new Button { Content = "[+ Thêm đợt]", Style = TaskCard.TryStyle("CompactButton"), Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        addButton.Click += (_, _) =>
        {
            // Chèn trước đợt cuối để đợt cuối vẫn gắn mốc "Nghiệm thu".
            var at = Math.Max(0, _schedule.Count - 1);
            _schedule.Insert(at, new PaymentInstallmentDraft(0, ""));
            RenderScheduleRows();
            ValidateScheduleLive();
        };
        panel.Children.Add(addButton);
        return panel;
    }

    /// <summary>Tạo trạng thái nhóm mới — handler checkbox gắn 1 lần duy nhất ở đây
    /// (RenderGroups chạy lại nhiều lần, gắn lại sẽ dồn handler).</summary>
    private GroupState NewGroupState(QuoteGroup group)
    {
        var state = new GroupState
        {
            Group = group,
            ItemsPanel = new StackPanel(),
            PdfCheck = new CheckBox
            {
                Content = "Hiện khi xuất PDF",
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                IsChecked = group.ShowInPdf,
            },
        };
        state.PdfCheck.Checked += (_, _) => { state.Group.ShowInPdf = true; UpdateExportSummary(); };
        state.PdfCheck.Unchecked += (_, _) => { state.Group.ShowInPdf = false; UpdateExportSummary(); };
        return state;
    }

    private void LoadFromService()
    {
        var groups = _svc.ListGroups(_quoteId);
        var items = _svc.ListItems(_quoteId);
        foreach (var g in groups)
        {
            var state = NewGroupState(g);
            foreach (var item in items.Where(i => i.GroupId == g.Id))
                state.Items.Add(BuildItemState(state, item));
            _groups.Add(state);
        }

        _schedule = _svc.LoadSchedule(_quoteId);
        RenderGroups();
        RenderScheduleRows();
        RecalcTotals();
    }

    private void RenderGroups()
    {
        _groupsPanel.Children.Clear();
        foreach (var group in _groups)
        {
            var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 4) };
            var nameBox = new TextBox { Text = group.Group.Name, Width = 300, FontSize = 14, Margin = new Thickness(0, 0, 16, 0), Tag = "GroupName" };
            nameBox.TextChanged += (_, _) => { group.Group.Name = nameBox.Text.Trim(); };
            WireAutoSave(nameBox);
            header.Children.Add(nameBox);
            group.PdfCheck.IsChecked = group.Group.ShowInPdf;
            header.Children.Add(group.PdfCheck);
            var addItemButton = new Button { Content = "[+ Thêm hạng mục]", Style = TaskCard.TryStyle("CompactButton"), Margin = new Thickness(16, 0, 0, 0) };
            addItemButton.Click += (_, _) =>
            {
                group.Items.Add(BuildItemState(group, new QuoteItem
                {
                    QuoteId = _quoteId,
                    Description = "",
                    Quantity = 1,
                    Unit = "",
                    UnitPrice = 0,
                    VatRate = 10,
                }));
                RenderGroups();
                RecalcTotals();
            };
            header.Children.Add(addItemButton);
            _groupsPanel.Children.Add(header);
            _groupsPanel.Children.Add(BuildItemHeaderRow());
            _groupsPanel.Children.Add(group.ItemsPanel);
            foreach (var item in group.Items) group.ItemsPanel.Children.Add(BuildItemPanel(group, item));
        }

        UpdateExportSummary();
    }

    private static Grid BuildItemHeaderRow()
    {
        var grid = new Grid { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 2) };
        AddRowColumns(grid);
        var titles = new[] { "Mô tả", "Số lượng", "Đơn vị", "Đơn giá", "Loại", "Thành tiền", "VAT" };
        var col = 0;
        foreach (var title in titles)
        {
            var tb = new TextBlock { Text = title, FontSize = 13, FontWeight = FontWeights.Bold };
            tb.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            Grid.SetColumn(tb, col);
            grid.Children.Add(tb);
            col += 2;
        }

        return grid;
    }

    private static void AddRowColumns(Grid grid)
    {
        foreach (var w in RowColumnWidths)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w) });
    }

    private ItemState BuildItemState(GroupState group, QuoteItem item)
    {
        var descBox = new TextBox { Text = item.Description, FontSize = 14, Tag = "Desc" };
        var qtyBox = new TextBox { Text = item.Quantity.ToString(CultureInfo.InvariantCulture), FontSize = 14, Tag = "Qty" };
        var unitBox = new TextBox { Text = item.Unit, FontSize = 14, Tag = "Unit" };
        var priceBox = new TextBox { Text = item.UnitPrice.ToString(CultureInfo.InvariantCulture), FontSize = 14, Tag = "Price" };
        var typeBox = new ComboBox { ItemsSource = new[] { "Vật liệu", "Nhân công" }, SelectedIndex = (int)item.Type, FontSize = 14, Tag = "Type" };
        var amountText = new TextBlock { FontSize = 14, VerticalAlignment = VerticalAlignment.Center };
        var vatBox = new ComboBox { ItemsSource = new[] { "10%", "8%" }, SelectedIndex = item.VatRate == 8 ? 1 : 0, FontSize = 14, Tag = "Vat" };
        var upButton = new Button { Content = "↑", Style = TaskCard.TryStyle("CompactButton"), Width = 32 };
        var downButton = new Button { Content = "↓", Style = TaskCard.TryStyle("CompactButton"), Width = 32 };
        var deleteButton = new Button { Content = "Xóa", Style = TaskCard.TryStyle("CompactButton"), Width = 56 };

        var state = new ItemState
        {
            Item = item,
            DescBox = descBox,
            QtyBox = qtyBox,
            UnitBox = unitBox,
            PriceBox = priceBox,
            TypeBox = typeBox,
            AmountText = amountText,
            VatBox = vatBox,
            SuggestBox = new ListBox { MaxHeight = 160, Visibility = Visibility.Collapsed, Tag = "Suggestions", FontSize = 14 },
            ChipText = new TextBlock { FontSize = 13, FontWeight = FontWeights.Bold, Visibility = Visibility.Collapsed },
            StockText = new TextBlock { FontSize = 13, Visibility = Visibility.Collapsed },
            VatNoteText = new TextBlock { Text = QuoteService.Vat8Note, FontSize = 13, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed },
            VatWarnText = new TextBlock { FontSize = 13, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed },
            NumErrorText = new TextBlock { FontSize = 13, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed, Tag = "NumError" },
            UpButton = upButton,
            DownButton = downButton,
            DeleteButton = deleteButton,
        };
        state.ChipText.Foreground = TaskCard.Brush("CyanText", "#0891B2");
        state.VatNoteText.Foreground = TaskCard.Brush("YellowText", "#B45309");
        state.VatWarnText.Foreground = TaskCard.Brush("RedText", "#DC2626");
        state.NumErrorText.Foreground = TaskCard.Brush("RedText", "#DC2626");

        descBox.TextChanged += (_, _) =>
        {
            item.Description = descBox.Text;
            ShowSuggestions(state);
        };
        WireAutoSave(descBox);
        qtyBox.TextChanged += (_, _) =>
        {
            if (IsValidQuantity(qtyBox.Text) && NumberParsing.TryParseVn(qtyBox.Text.Trim(), out var qv))
                item.Quantity = qv;
            RefreshNumberErrors(state);
            RefreshItemDerived(state);
            RecalcTotals();
        };
        WireAutoSave(qtyBox);
        unitBox.TextChanged += (_, _) => { item.Unit = unitBox.Text.Trim(); };
        WireAutoSave(unitBox);
        priceBox.TextChanged += (_, _) =>
        {
            if (IsValidUnitPrice(priceBox.Text) && NumberParsing.TryParseVnLong(priceBox.Text.Trim(), out var pv))
                item.UnitPrice = pv;
            RefreshNumberErrors(state);
            RefreshItemDerived(state);
            RecalcTotals();
        };
        WireAutoSave(priceBox);
        typeBox.SelectionChanged += (_, _) =>
        {
            item.Type = (QuoteItemType)typeBox.SelectedIndex;
            RecalcTotals();
        };
        WireAutoSave(typeBox);
        vatBox.SelectionChanged += (_, _) =>
        {
            item.VatRate = vatBox.SelectedIndex == 1 ? 8 : 10;
            RefreshItemDerived(state);
            RecalcTotals();
        };
        WireAutoSave(vatBox);
        state.SuggestBox.SelectionChanged += (_, _) =>
        {
            if (state.SuggestBox.SelectedItem is ListBoxItem picked && picked.Tag is MaterialSuggestion s)
                ApplySuggestionToRow(state, s);
        };
        upButton.Click += (_, _) => MoveItem(group, state, -1);
        downButton.Click += (_, _) => MoveItem(group, state, 1);
        deleteButton.Click += (_, _) =>
        {
            group.Items.Remove(state);
            RenderGroups();
            RecalcTotals();
        };
        RefreshItemDerived(state);
        RefreshNumberErrors(state);
        return state;
    }

    private StackPanel BuildItemPanel(GroupState group, ItemState state)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 2, 0, 0) };
        var row = new Grid { HorizontalAlignment = HorizontalAlignment.Left, Tag = "ItemRow" };
        AddRowColumns(row);
        Grid.SetColumn(state.DescBox, 0);
        Grid.SetColumn(state.QtyBox, 2);
        Grid.SetColumn(state.UnitBox, 4);
        Grid.SetColumn(state.PriceBox, 6);
        Grid.SetColumn(state.TypeBox, 8);
        Grid.SetColumn(state.AmountText, 10);
        Grid.SetColumn(state.VatBox, 12);
        Grid.SetColumn(state.UpButton, 13);
        Grid.SetColumn(state.DownButton, 15);
        Grid.SetColumn(state.DeleteButton, 17);
        row.Children.Add(state.DescBox);
        row.Children.Add(state.QtyBox);
        row.Children.Add(state.UnitBox);
        row.Children.Add(state.PriceBox);
        row.Children.Add(state.TypeBox);
        row.Children.Add(state.AmountText);
        row.Children.Add(state.VatBox);
        row.Children.Add(state.UpButton);
        row.Children.Add(state.DownButton);
        row.Children.Add(state.DeleteButton);
        panel.Children.Add(row);
        panel.Children.Add(state.SuggestBox);
        panel.Children.Add(state.ChipText);
        panel.Children.Add(state.StockText);
        panel.Children.Add(state.VatNoteText);
        panel.Children.Add(state.VatWarnText);
        panel.Children.Add(state.NumErrorText);
        return panel;
    }

    /// <summary>STD-N12 — số nhập sai ở S12: tô đỏ ô + hiện lỗi ngay dưới dòng,
    /// không lặng lẽ giữ giá trị cũ. Giá trị tính vẫn là số cũ cho tới khi nhập
    /// đúng (không tự ghi 0, không tự sửa số người dùng đã gõ); lỗi biến mất
    /// ngay khi cả 2 ô đều hợp lệ. Cùng điều kiện parse như handler TextChanged
    /// (số lượng &gt; 0, đơn giá &gt;= 0, parse kiểu VN qua NumberParsing).</summary>
    private static void RefreshNumberErrors(ItemState state)
    {
        var qtyError = IsValidQuantity(state.QtyBox.Text) ? null : "Số lượng phải là số lớn hơn 0.";
        var priceError = IsValidUnitPrice(state.PriceBox.Text) ? null : "Đơn giá phải là số không âm.";
        MarkNumberBox(state.QtyBox, qtyError is not null);
        MarkNumberBox(state.PriceBox, priceError is not null);
        var messages = new[] { qtyError, priceError }.Where(m => m is not null).ToList();
        state.NumErrorText.Text = string.Join(" ", messages);
        state.NumErrorText.Visibility = messages.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private static bool IsValidQuantity(string text) =>
        NumberParsing.TryParseVn(text.Trim(), out var v) && v > 0;

    private static bool IsValidUnitPrice(string text) =>
        NumberParsing.TryParseVnLong(text.Trim(), out var v) && v >= 0;

    /// <summary>Tô đỏ ô nhập sai (viền đỏ 2px); ô đúng thì trả viền về mặc định
    /// của style (ClearValue, không gán màu nền/viền cứng).</summary>
    private static void MarkNumberBox(TextBox box, bool invalid)
    {
        if (invalid)
        {
            box.BorderBrush = TaskCard.Brush("RedText", "#DC2626");
            box.BorderThickness = new Thickness(2);
        }
        else
        {
            box.ClearValue(Control.BorderBrushProperty);
            box.ClearValue(Control.BorderThicknessProperty);
        }
    }

    private void MoveItem(GroupState group, ItemState state, int delta)
    {
        var index = group.Items.IndexOf(state);
        var target = index + delta;
        if (index < 0 || target < 0 || target >= group.Items.Count) return;
        (group.Items[index], group.Items[target]) = (group.Items[target], group.Items[index]);
        RenderGroups();
        RecalcTotals();
    }

    private void ShowSuggestions(ItemState state)
    {
        var text = state.DescBox.Text;
        state.SuggestBox.Items.Clear();
        state.SuggestBox.Visibility = Visibility.Collapsed;
        if (_applyingSuggestion) return;
        if (text.Trim().Length < QuoteService.MinSuggestChars) return;
        var found = _svc.SuggestMaterials(text);
        if (found.Count == 0) return;
        foreach (var s in found)
        {
            var available = _stock.AvailableStock(s.MaterialId);
            var item = new ListBoxItem
            {
                Content = $"{s.Code} · {s.Name} · {s.Unit} · Tồn khả dụng {available:0.##} · {MoneyFormat.Vnd(s.SuggestedUnitPrice)}",
                Tag = s,
            };
            state.SuggestBox.Items.Add(item);
        }

        state.SuggestBox.Visibility = Visibility.Visible;
    }

    private void ApplySuggestionToRow(ItemState state, MaterialSuggestion s)
    {
        QuoteService.ApplySuggestion(state.Item, s);
        state.PriceBox.Text = s.SuggestedUnitPrice.ToString(CultureInfo.InvariantCulture);
        _applyingSuggestion = true;
        try
        {
            state.DescBox.Text = s.Name;
            state.Item.Description = s.Name;
        }
        finally
        {
            _applyingSuggestion = false;
        }

        state.SuggestBox.Visibility = Visibility.Collapsed;
        RefreshItemDerived(state);
        RecalcTotals();
    }

    private void RefreshItemDerived(ItemState state)
    {
        var item = state.Item;
        // Thành tiền dòng (đã gồm VAT, chưa trừ chiết khấu cấp báo giá — chiết khấu
        // chia theo tỉ trọng khi tính tổng, xem QuoteService.ComputeTotals).
        state.AmountText.Text = MoneyFormat.Vnd((long)Math.Round(item.Amount * (1 + item.VatRate / 100.0)));
        if (item.MaterialId is long materialId)
        {
            var material = _stock.GetMaterial(materialId);
            state.ChipText.Text = material is null ? "Mã VT: ?" : $"Mã VT: {material.Code}";
            state.ChipText.Visibility = Visibility.Visible;
            var available = _stock.AvailableStock(materialId);
            if (item.Quantity > available)
            {
                state.StockText.Text = $"Tồn khả dụng chỉ còn {available:0.##} — cân nhắc giữ chỗ hoặc đề xuất mua.";
                state.StockText.Foreground = TaskCard.Brush("YellowText", "#B45309");
            }
            else
            {
                state.StockText.Text = $"Tồn khả dụng: {available:0.##} {item.Unit}";
                state.StockText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            }

            state.StockText.Visibility = Visibility.Visible;
        }
        else
        {
            state.ChipText.Visibility = Visibility.Collapsed;
            state.StockText.Visibility = Visibility.Collapsed;
        }

        var showNote = item.VatRate == 8;
        state.VatNoteText.Visibility = showNote ? Visibility.Visible : Visibility.Collapsed;
        // STD-N4 (phần S12): "ngày hôm nay" theo giờ VN (LocalDate), không dùng UTC —
        // 00:00–07:00 VN ngày 01/01/2027 vẫn phải cảnh báo hết hạn VAT 8%.
        var warning = showNote ? QuoteService.Vat8ExpiryWarning(LocalDate.Today()) : null;
        state.VatWarnText.Text = warning ?? "";
        state.VatWarnText.Visibility = warning is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void RenderScheduleRows()
    {
        _scheduleRows.Children.Clear();
        for (var i = 0; i < _schedule.Count; i++)
        {
            var index = i;
            var isLast = i == _schedule.Count - 1;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            row.Children.Add(new TextBlock { Text = $"Đợt {index + 1}:", FontSize = 14, Width = 64, VerticalAlignment = VerticalAlignment.Center });
            var pctBox = new TextBox { Text = _schedule[index].Percent.ToString(CultureInfo.InvariantCulture), Width = 80, FontSize = 14, Tag = "SchedPct" };
            pctBox.TextChanged += (_, _) =>
            {
                if (NumberParsing.TryParseVn(pctBox.Text.Trim(), out var v))
                {
                    _schedule[index] = _schedule[index] with { Percent = v };
                    _scheduleParseError = null;
                }
                else
                {
                    _scheduleParseError = "Mỗi đợt phải nhập % là số.";
                }

                ValidateScheduleLive();
            };
            WireAutoSave(pctBox);
            row.Children.Add(pctBox);
            row.Children.Add(new TextBlock { Text = "%", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 16, 0) });
            var milestoneBox = new TextBox
            {
                Text = _schedule[index].Milestone,
                Width = 220,
                FontSize = 14,
                Tag = "SchedMilestone",
                IsReadOnly = isLast,
            };
            milestoneBox.TextChanged += (_, _) =>
            {
                if (!isLast) _schedule[index] = _schedule[index] with { Milestone = milestoneBox.Text.Trim() };
                ValidateScheduleLive();
            };
            WireAutoSave(milestoneBox);
            row.Children.Add(milestoneBox);
            var amountText = new TextBlock { FontSize = 14, Width = 160, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
            amountText.Tag = "SchedAmount";
            row.Children.Add(amountText);
            var deleteButton = new Button { Content = "Xóa", Style = TaskCard.TryStyle("CompactButton"), Margin = new Thickness(8, 0, 0, 0), IsEnabled = !isLast };
            deleteButton.Click += (_, _) =>
            {
                try
                {
                    PaymentScheduleSettings.RemoveAt(_schedule, index);
                }
                catch (RuleException ex)
                {
                    ShowError(ex.Message);
                    return;
                }

                RenderScheduleRows();
                ValidateScheduleLive();
            };
            row.Children.Add(deleteButton);
            _scheduleRows.Children.Add(row);
        }

        UpdateScheduleAmounts();
    }

    private void UpdateScheduleAmounts()
    {
        var amounts = new List<long>();
        try
        {
            var totals = QuoteService.ComputeTotals(_quote!, _groups.SelectMany(g => g.Items).Select(s => s.Item));
            amounts = QuoteService.InstallmentAmounts(totals.GrandTotal, _schedule);
        }
        catch (RuleException)
        {
            amounts = _schedule.Select(_ => 0L).ToList();
        }

        var amountBlocks = _scheduleRows.Children.OfType<StackPanel>()
            .SelectMany(p => p.Children.OfType<TextBlock>())
            .Where(t => t.Tag as string == "SchedAmount")
            .ToList();
        for (var i = 0; i < amountBlocks.Count && i < amounts.Count; i++)
            amountBlocks[i].Text = MoneyFormat.Vnd(amounts[i]);
    }

    private void ValidateScheduleLive()
    {
        var error = _scheduleParseError ?? PaymentScheduleSettings.Validate(_schedule);
        var sum = PaymentScheduleSettings.Sum(_schedule);
        _scheduleTotalText.Text = $"Tổng: {sum:0.##}%";
        _scheduleTotalText.Foreground = error is null
            ? TaskCard.Brush("TextSub", "#5E6E83")
            : TaskCard.Brush("RedText", "#DC2626");
        if (_quote?.Status == QuoteStatus.Nhap)
            _sendButton.IsEnabled = error is null;
        UpdateScheduleAmounts();
    }

    private void RecalcTotals()
    {
        if (_quote is null) return;
        try
        {
            var totals = QuoteService.ComputeTotals(_quote, _groups.SelectMany(g => g.Items).Select(s => s.Item));
            _subtotalText.Text = MoneyFormat.Vnd(totals.Subtotal);
            _discountText.Text = MoneyFormat.Vnd(-totals.Discount);
            _vatText.Text = MoneyFormat.Vnd(totals.VatTotal);
            _grandTotalText.Text = MoneyFormat.Vnd(totals.GrandTotal);
            _wordsText.Text = "Bằng chữ: " + NumberToVietnameseWords.Convert(totals.GrandTotal);
            _statusText.Text = "";
            foreach (var group in _groups)
                foreach (var item in group.Items)
                    item.AmountText.Text = MoneyFormat.Vnd((long)Math.Round(item.Item.Amount * (1 + item.Item.VatRate / 100.0)));
        }
        catch (RuleException ex)
        {
            ShowError(ex.Message);
        }

        ValidateScheduleLive();
        UpdateScheduleAmounts();
    }

    private void UpdateExportSummary()
    {
        var total = _groups.Count;
        var visible = _groups.Count(g => g.Group.ShowInPdf);
        _exportSummaryText.Text = $"Xuất {visible}/{total} nhóm hạng mục.";
    }

    private void ShowError(string message)
    {
        _statusText.Text = message;
        _statusText.Foreground = TaskCard.Brush("RedText", "#DC2626");
    }

    private void ShowOk(string message)
    {
        _statusText.Text = message;
        _statusText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
    }

    private QuoteDraft BuildDraft()
    {
        var groups = _groups.Select(g => new QuoteGroupDraft(g.Group, g.Items.Select(s => s.Item).ToList())).ToList();
        return new QuoteDraft(_quote!, groups, _schedule.ToList());
    }

    // SPEC-N4 — tự lưu nháp (đúng cơ chế V2-15: lưu khi rời khỏi ô nhập + khi đổi
    // ngày/chiết khấu; KHÔNG timer/debounce — tránh race với nút Lưu nháp tay).
    // Chỉ gắn cho báo giá đang soạn (Nháp): báo giá Đã gửi trở đi chỉ lưu bằng nút
    // bấm tay, tránh tự ghi đè dữ liệu đã chốt. Lỗi lưu hiện đỏ qua ViewServiceCall.
    private void WireAutoSave(Control control)
    {
        if (_quote?.Status == QuoteStatus.Nhap)
            control.LostFocus += (_, _) => AutoSaveDraft();
    }

    private void AutoSaveDraft()
    {
        if (_quote is null || _quote.Status != QuoteStatus.Nhap) return;
        DoSaveDraft(auto: true);
    }

    // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
    private void DoSaveDraft(bool auto = false)
    {
        // SaveDraft trả long (id) nên dùng statement-lambda để chọn overload Run(Action, ...).
        if (ViewServiceCall.Run(() => { _svc.SaveDraft(Actor(), BuildDraft()); }, ShowError))
            ShowOk(auto ? $"Đã tự lưu nháp lúc {DateTime.Now:HH:mm}." : $"Đã lưu nháp lúc {DateTime.Now:HH:mm}.");
    }

    private void DoSend()
    {
        var ok = ViewServiceCall.Run(() =>
        {
            _svc.SaveDraft(Actor(), BuildDraft());
            _svc.SendQuote(Actor(), _quoteId);
            _quote = _svc.GetQuote(_quoteId);
        }, ShowError);
        if (!ok) return;
        _sendButton.IsEnabled = false;
        ShowOk("Đã gửi báo giá.");
    }

    /// <summary>L-01 — Nội dung PDF của báo giá (Q-B4/Q-B3): chỉ nhóm có ShowInPdf;
    /// mỗi dòng chỉ có mô tả + số lượng + đơn vị + đơn giá + thành tiền (đã gồm VAT),
    /// KHÔNG chip mã VT, KHÔNG tồn khả dụng. Tổng tiền tính trên TOÀN BỘ hạng mục
    /// (nhóm tắt ShowInPdf vẫn tính vào tổng). Tiêu đề truyền riêng cho ExportPdf.
    /// Bổ sung (a) việc 129 — Lịch thanh toán: in lịch N đợt CỦA CHÍNH BÁO GIÁ này
    /// (PaymentInstallments gắn QuoteId, mặc định S6 40/40/20 — cùng lịch khối
    /// "Lịch thanh toán" trên màn), tiền từng đợt chia từ tổng cộng bằng
    /// <see cref="QuoteService.InstallmentAmounts"/> (cùng hàm màn hình dùng nên
    /// số trên PDF khớp số trên màn; đợt cuối nhận phần dư để Σ đợt = tổng cộng).
    /// Không lấy lịch HĐ — HĐ chưa tồn tại lúc báo giá còn soạn, và lịch HĐ được
    /// tạo ra bằng cách CHUYỂN lịch báo giá sang khi tạo HĐ (CreateFromQuote).</summary>
    public string RenderPdfText()
    {
        if (_quote is null) return "";
        var q = _quote;
        var lines = new List<string>
        {
            $"Khách hàng: {q.CustomerName}",
            $"Dự án: {q.ProjectName}",
            $"Ngày báo giá: {q.QuoteDate:dd/MM/yyyy} — Hiệu lực: {q.ValidDays} ngày",
            "",
        };
        foreach (var group in _groups.Where(g => g.Group.ShowInPdf))
        {
            lines.Add(group.Group.Name);
            foreach (var item in group.Items)
            {
                var amount = (long)Math.Round(item.Item.Amount * (1 + item.Item.VatRate / 100.0));
                lines.Add($"  {item.Item.Description} — {item.Item.Quantity:0.##} {item.Item.Unit} × {MoneyFormat.Vnd(item.Item.UnitPrice)} = {MoneyFormat.Vnd(amount)}");
            }
        }

        var totals = QuoteService.ComputeTotals(q, _groups.SelectMany(g => g.Items).Select(s => s.Item));
        lines.Add("");
        lines.Add($"Tạm tính: {MoneyFormat.Vnd(totals.Subtotal)}");
        lines.Add($"Chiết khấu: {MoneyFormat.Vnd(-totals.Discount)}");
        lines.Add($"VAT (theo dòng): {MoneyFormat.Vnd(totals.VatTotal)}");
        lines.Add($"Tổng cộng: {MoneyFormat.Vnd(totals.GrandTotal)}");
        lines.Add("Bằng chữ: " + NumberToVietnameseWords.Convert(totals.GrandTotal));
        lines.Add("");
        lines.Add("Lịch thanh toán:");
        var amounts = QuoteService.InstallmentAmounts(totals.GrandTotal, _schedule);
        for (var i = 0; i < _schedule.Count; i++)
            lines.Add($"Đợt {i + 1}: {_schedule[i].Milestone} — {_schedule[i].Percent:0.##}% — {MoneyFormat.Vnd(amounts[i])}");
        // Việc 157 (R13e, tùy chọn — ý đồ rõ): nối bằng "\n". Một mình KHÔNG đủ
        // (S14 TextBox luôn trả "\r\n") nên NormalizeLine vẫn là lưới an toàn chính.
        return string.Join("\n", lines);
    }

    /// <summary>L-01 — Nối nút [Xuất PDF] vào đường xuất R15, theo đúng mẫu
    /// ContractsView/FinanceView: hộp lưu file → PrintService.ExportPdf → báo kết quả
    /// ở dòng trạng thái; lỗi ghi file hiện đỏ, không sập UI.</summary>
    private void ExportPdf()
    {
        var dlg = new SaveFileDialog
        {
            Title = "Xuất báo giá PDF",
            FileName = $"Bao-gia-{_quote?.Code ?? "BG"}.pdf",
            Filter = "PDF|*.pdf",
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            PrintService.ExportPdf($"Báo giá {_quote?.Code}", RenderPdfText(), dlg.FileName);
            ShowOk($"Đã xuất PDF: {dlg.FileName}");
        }
        catch (Exception ex)
        {
            ShowError($"Không xuất được PDF: {ex.Message}");
        }
    }

    /// <summary>R18/nối màn: tạo HĐ từ báo giá Đã duyệt rồi mở S14 của HĐ vừa tạo
    /// (qua callback — MainWindow nối sang ShowContract). Tạo xong thì ẩn nút
    /// để không bấm tạo HĐ thứ 2 trên cùng màn (service cũng chặn).</summary>
    // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
    private void DoCreateContract()
    {
        var contract = ViewServiceCall.Run(
            () => new ContractService(_db).CreateFromQuote(Actor(), _quoteId), ShowError);
        if (contract is null) return;
        _createContractButton.Visibility = Visibility.Collapsed;
        ShowOk($"Đã tạo hợp đồng {contract.Code}.");
        _onContractCreated?.Invoke(contract.Id);
    }

    /// <summary>SPEC-N4: tạo dự án từ báo giá Đã duyệt — xem trước (số việc/phiếu/
    /// thiếu từ dữ liệu thật qua PreviewProjectCreation) → hộp xác nhận → tạo
    /// trong 1 transaction → hộp kết quả (chọn mở Kho/Dự án/đóng). Tạo xong thì
    /// ẩn nút (service cũng chặn tạo lần 2). Lỗi hiện đỏ qua ViewServiceCall.</summary>
    private void DoCreateProject()
    {
        if (_quote is null) return;
        if (_quote.ProjectId is not null)
        {
            ShowError("Báo giá này đã tạo dự án rồi.");
            return;
        }

        var preview = ViewServiceCall.Run(() => _svc.PreviewProjectCreation(_quoteId), ShowError);
        if (preview is null) return;
        var msg = $"Tạo dự án “{_quote.ProjectName}” từ báo giá {_quote.Code}?\n\n" +
            $"• {preview.TaskCount} việc (1 việc/nhóm hạng mục)\n" +
            $"• {preview.SlipCount} phiếu xuất kho (vật tư đủ tồn)\n" +
            $"• {preview.NeedCount} vật tư thiếu → đưa vào Cần mua\n\n" +
            "Hạn xong mặc định: hôm nay + 30 ngày (quản lý sửa được trong Dự án/Gantt). " +
            "Tạo trong 1 lần — lỗi giữa chừng thì không tạo gì cả.";
        if (MessageBox.Show(msg, "Tạo dự án từ báo giá", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        var result = ViewServiceCall.Run(() => _svc.CreateProjectFromQuote(Actor(), _quoteId), ShowError);
        if (result is null) return;
        _quote = _svc.GetQuote(_quoteId);
        _createProjectButton.Visibility = Visibility.Collapsed;
        ShowOk($"Đã tạo dự án {result.Project.Code}.");
        var dlg = new ProjectCreatedDialog(_quote!, result) { Owner = Window.GetWindow(this) };
        dlg.ShowDialog();
        if (dlg.Choice == ProjectCreatedChoice.Project) _onOpenProject?.Invoke(result.Project.Id);
        else if (dlg.Choice == ProjectCreatedChoice.Inventory) _onOpenInventory?.Invoke();
    }

    private bool HasContract() =>
        new ContractService(_db).HasContractForQuote(_quoteId);
}

public enum ProjectCreatedChoice { Close, Project, Inventory }

/// <summary>SPEC-N4 — Hộp tóm tắt sau khi tạo dự án từ báo giá: N việc + M phiếu XK
/// + K vật tư cần mua, kèm 3 lựa chọn "Xem dự án" / "Xem kho" / "Đóng" (theo V2-15).
/// Mở Kho/Dự án qua callback của view — MainWindow nối 2 callback này ở OpenQuote
/// (việc 129 vòng nối dây): "Xem dự án" mở S4 của dự án vừa tạo, "Xem kho" mở S8.</summary>
public sealed class ProjectCreatedDialog : Window
{
    public ProjectCreatedChoice Choice { get; private set; } = ProjectCreatedChoice.Close;

    public ProjectCreatedDialog(Quote q, ProjectCreationResult result)
    {
        Title = "Đã tạo dự án";
        Width = 520;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock
        {
            Text = $"Đã tạo dự án {result.Project.Code} — {result.Project.Name} từ báo giá {q.Code}.",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8),
        });
        stack.Children.Add(new TextBlock
        {
            Text = $"• {result.TaskCount} việc (1 việc/nhóm hạng mục)\n" +
                   $"• {result.SlipCount} phiếu xuất kho đã tự sinh\n" +
                   $"• {result.NeedCount} vật tư thiếu → đã đưa vào Cần mua",
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 16),
        });
        var viewProject = new Button { Content = "Xem dự án", Style = TaskCard.TryStyle("PrimaryButton"), Margin = new Thickness(0, 0, 0, 12) };
        viewProject.Click += (_, _) => { Choice = ProjectCreatedChoice.Project; DialogResult = true; };
        var viewInventory = new Button { Content = "Xem kho", Style = TaskCard.TryStyle("SecondaryButton"), Margin = new Thickness(0, 0, 0, 12) };
        viewInventory.Click += (_, _) => { Choice = ProjectCreatedChoice.Inventory; DialogResult = true; };
        var close = new Button { Content = "Đóng", Style = TaskCard.TryStyle("SecondaryButton") };
        close.Click += (_, _) => { Choice = ProjectCreatedChoice.Close; DialogResult = true; };
        stack.Children.Add(viewProject);
        stack.Children.Add(viewInventory);
        stack.Children.Add(close);
        Content = stack;
    }
}
