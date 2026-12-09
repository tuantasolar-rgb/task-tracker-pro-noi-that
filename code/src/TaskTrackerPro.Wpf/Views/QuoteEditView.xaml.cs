// S12 — Soạn báo giá (V2): form 1 cột, 4 nhóm thu gọn (Expander) như S6.
// Tự động lưu nháp: sửa xong rời khỏi ô (LostFocus) / đổi lựa chọn là lưu ngay,
// không có nút "Lưu" — dòng "Đã lưu tự động lúc HH:MM" cập nhật sau mỗi lần lưu.
// Báo giá đã gửi thì khóa sửa toàn bộ form (chỉ còn nút Thu hồi/Xuất PDF/Nhân bản);
// muốn sửa phải Thu hồi về nháp trước (theo V2-4).
// Nút chính theo trạng thái: Nháp → "Gửi báo giá" · Đã gửi → "Xuất PDF" ·
// Đã duyệt → "Tạo dự án" · Từ chối/Hết hạn → "Nhân bản báo giá".

using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class QuoteEditView : UserControl, IRefreshable
{
    private QuoteService Quotes => AppState.Quotes;
    private ContractService Contracts => AppState.Contracts;
    private long? _quoteId;
    private QuoteDetail? _detail;
    private bool _saving;
    private bool _locked; // Đã gửi/Duyệt/... → khóa sửa form

    // Ô nhập nhóm Thông tin chung + Điều khoản (giữ tham chiếu để gom khi lưu nháp).
    private TextBox _customerNameBox = new();
    private TextBox _customerPhoneBox = new();
    private TextBox _customerAddressBox = new();
    private TextBox _projectNameBox = new();
    private DatePicker _quoteDateBox = new();
    private TextBox _validDaysBox = new();
    private TextBox _vatBox = new();
    private TextBox _depositBox = new();
    private TextBox _termsBox = new();
    private TextBox _exclusionsBox = new();
    private TextBox _extraNoteBox = new();
    // Ô nhập nhóm Tổng tiền.
    private TextBox _discountPercentBox = new();
    private TextBox _discountAmountBox = new();
    private TextBlock _totalsText = new();
    // Khối hạng mục (vẽ lại riêng khi thêm/xóa nhóm/dòng).
    private StackPanel _itemsPanel = new();

    public QuoteEditView() => InitializeComponent();

    public void Refresh() { if (_quoteId is not null) Refresh(_quoteId); }

    public void Refresh(long? quoteId)
    {
        _quoteId = quoteId;
        Body.Children.Clear();
        ButtonsPanel.Children.Clear();
        SavedText.Text = "";
        // V2-15 T13 (§E): S12 chỉ Quản lý — Thợ mở bằng điều hướng trực tiếp cũng
        // bị chặn (cùng mẫu S11/S14), không lộ giá/chiết khấu.
        if (AppState.Tasks.CurrentUser.Role != Role.QuanLy)
        {
            TitleText.Text = "Soạn báo giá";
            SubText.Text = "Chỉ Quản lý mới xem được báo giá.";
            return;
        }
        if (quoteId is null)
        {
            TitleText.Text = "Soạn báo giá";
            SubText.Text = "Chọn báo giá ở màn Báo giá trước.";
            return;
        }
        QuoteDetail detail;
        try { detail = Quotes.GetQuoteDetail(quoteId.Value); }
        catch (RuleException ex) { SubText.Text = ex.Message; return; }
        _detail = detail;
        var q = detail.Quote;
        _locked = q.Status != QuoteStatus.Nhap;
        TitleText.Text = $"Soạn báo giá {q.Code}";
        SubText.Text = $"{q.CustomerName} · {q.ProjectName} · {QuoteStatusNames.NameOf(q.Status)}" +
            (q.ProjectId is not null ? " · Đã tạo dự án" : "");
        BuildButtons(q);
        if (!_locked) SavedText.Text = $"Đã lưu tự động lúc {q.UpdatedAtUtc.ToLocalTime():HH:mm}";
        RenderBody();
    }

    private void BuildButtons(Quote q)
    {
        ButtonsPanel.Children.Clear();
        var primaryText = q.Status switch
        {
            QuoteStatus.Nhap => "Gửi báo giá",
            QuoteStatus.DaGui => "Xuất PDF",
            QuoteStatus.Duyet => "Tạo dự án",
            _ => "Nhân bản báo giá",
        };
        var primary = new Button { Content = primaryText, Style = (Style)Application.Current.Resources["PrimaryButton"] };
        primary.Click += (_, _) => Primary_Click(q);
        ButtonsPanel.Children.Add(primary);

        ButtonsPanel.Children.Add(ViewHelper.ActionButton("Xuất PDF", () => ExportPdf(q)));
        ButtonsPanel.Children.Add(ViewHelper.ActionButton("Xuất Excel", () => ExportExcel(q)));
        if (q.Status == QuoteStatus.DaGui)
        {
            ButtonsPanel.Children.Add(ViewHelper.ActionButton("Khách duyệt", () => ViewHelper.Run(() =>
            {
                Quotes.MarkApproved(q.Id);
                AppState.MarkSaved(); Refresh();
            })));
            ButtonsPanel.Children.Add(ViewHelper.ActionButton("Khách từ chối", () =>
            {
                var dlg = new ReasonDialog("Khách từ chối — lý do");
                dlg.Owner = Window.GetWindow(this);
                if (dlg.ShowDialog() != true) return;
                ViewHelper.Run(() => { Quotes.MarkRejected(q.Id, dlg.Reason); AppState.MarkSaved(); Refresh(); });
            }));
            ButtonsPanel.Children.Add(ViewHelper.ActionButton("Thu hồi về nháp", () =>
            {
                var dlg = new ReasonDialog("Thu hồi về nháp — lý do");
                dlg.Owner = Window.GetWindow(this);
                if (dlg.ShowDialog() != true) return;
                ViewHelper.Run(() => { Quotes.RecallQuote(q.Id, dlg.Reason); AppState.MarkSaved(); Refresh(); });
            }));
        }
        ButtonsPanel.Children.Add(ViewHelper.ActionButton("Nhân bản báo giá", () => ViewHelper.Run(() =>
        {
            var copy = Quotes.DuplicateQuote(q.Id);
            AppState.MarkSaved();
            AppState.Main.ShowQuote(copy.Id);
        })));
        if (q.Status == QuoteStatus.Duyet)
        {
            ButtonsPanel.Children.Add(ViewHelper.ActionButton("Tạo hợp đồng", () => ViewHelper.Run(() =>
            {
                var c = Contracts.CreateContract(q.Id);
                AppState.MarkSaved();
                AppState.Main.ShowContract(c.Id);
            })));
        }
        ButtonsPanel.Children.Add(ViewHelper.ActionButton("Định mức vật tư (BOM)", () => AppState.Main.ShowBom(q.Id)));
        if (q.ProjectId is not null)
            ButtonsPanel.Children.Add(ViewHelper.ActionButton("Xem dự án đã tạo", () => AppState.Main.Show("Projects", projectId: q.ProjectId)));
    }

    private void Primary_Click(Quote q)
    {
        switch (q.Status)
        {
            case QuoteStatus.Nhap:
                ViewHelper.Run(() => { Quotes.SendQuote(q.Id); AppState.MarkSaved(); Refresh(); });
                break;
            case QuoteStatus.DaGui:
                ExportPdf(q);
                break;
            case QuoteStatus.Duyet:
                CreateProject_Click(q);
                break;
            default: // Từ chối / Hết hạn → nhân bản sang nháp mới để báo giá lại.
                ViewHelper.Run(() =>
                {
                    var copy = Quotes.DuplicateQuote(q.Id);
                    AppState.MarkSaved();
                    AppState.Main.ShowQuote(copy.Id);
                });
                break;
        }
    }

    // ---------- Vẽ form ----------

    private void RenderBody()
    {
        var d = _detail!;
        var q = d.Quote;
        Body.Children.Clear();

        // Nhóm 1 — Thông tin chung.
        var info = new StackPanel();
        _customerNameBox = FieldText(info, "Tên khách hàng (bắt buộc)", q.CustomerName);
        _customerPhoneBox = FieldText(info, "Số điện thoại", q.CustomerPhone);
        _customerAddressBox = FieldText(info, "Địa chỉ", q.CustomerAddress);
        _projectNameBox = FieldText(info, "Tên công trình (bắt buộc)", q.ProjectName);
        info.Children.Add(new TextBlock { Text = "Ngày báo giá", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4) });
        _quoteDateBox = new DatePicker { SelectedDate = q.QuoteDate.ToDateTime(TimeOnly.MinValue), Margin = new Thickness(0, 0, 0, 12), IsEnabled = !_locked };
        _quoteDateBox.SelectedDateChanged += (_, _) => SaveDraft();
        info.Children.Add(_quoteDateBox);
        _validDaysBox = FieldText(info, "Hiệu lực (ngày)", q.ValidDays.ToString());
        _vatBox = FieldText(info, "% VAT", q.VatPercent.ToString("0.##", CultureInfo.InvariantCulture));
        _depositBox = FieldText(info, "% đặt cọc (sinh lịch thanh toán hợp đồng)", q.DepositPercent.ToString("0.##", CultureInfo.InvariantCulture));
        // F1 (sửa theo báo cáo kiểm thử độc lập V2): thông tin công ty + lịch sử đổi trạng thái
        // trong nhóm Thông tin chung (thiết kế V2-3 nhóm (1) + V2-4).
        var settings = AppState.Tasks.Settings;
        info.Children.Add(new TextBlock { Text = "Thông tin công ty", FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 4, 0, 4) });
        if (settings.HasCompanyInfo)
        {
            info.Children.Add(new TextBlock { Text = settings.CompanyName, FontSize = 14, FontWeight = FontWeights.Bold });
            if (!string.IsNullOrWhiteSpace(settings.CompanyAddress))
                info.Children.Add(new TextBlock { Text = settings.CompanyAddress, FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
            if (!string.IsNullOrWhiteSpace(settings.CompanyContact))
                info.Children.Add(new TextBlock { Text = settings.CompanyContact, FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 12) });
        }
        else
        {
            var noCompanyRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            noCompanyRow.Children.Add(new TextBlock { Text = "Chưa nhập thông tin công ty — vào Cài đặt", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], VerticalAlignment = VerticalAlignment.Center });
            var goSettings = ViewHelper.ActionButton("Vào Cài đặt", () => AppState.Main.Show("Settings"));
            goSettings.Margin = new Thickness(12, 0, 0, 0);
            noCompanyRow.Children.Add(goSettings);
            info.Children.Add(noCompanyRow);
        }
        // Lịch sử đổi trạng thái: ngày giờ + người đổi cho mọi lần gửi/thu hồi/duyệt/từ chối/hết hạn.
        // Báo giá mới tạo chưa có lần đổi trạng thái nào (tạo mới không ghi lịch sử) → hiện câu trống.
        info.Children.Add(new TextBlock { Text = "Lịch sử đổi trạng thái", FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 4, 0, 4) });
        if (d.History.Count == 0)
        {
            info.Children.Add(new TextBlock { Text = "Chưa có lần đổi trạng thái nào.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
        }
        else
        {
            foreach (var h in d.History)
            {
                var line = $"{h.ChangedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm} — {AppState.Tasks.UserName(h.ChangedById)}: " +
                    $"{QuoteStatusNames.NameOf(h.FromStatus)} → {QuoteStatusNames.NameOf(h.ToStatus)}" +
                    (string.IsNullOrWhiteSpace(h.Reason) ? "" : $" — {h.Reason.Trim()}");
                info.Children.Add(new TextBlock { Text = line, FontSize = 14, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 2) });
            }
        }
        Body.Children.Add(GroupExpander("Thông tin chung", info, isExpanded: true));

        // Nhóm 2 — Hạng mục theo nhóm.
        _itemsPanel = new StackPanel();
        RenderItems();
        Body.Children.Add(GroupExpander("Hạng mục", _itemsPanel, isExpanded: true));

        // Nhóm 3 — Tổng tiền (tự tính).
        var totals = new StackPanel();
        _discountPercentBox = FieldText(totals, "Chiết khấu (%) — nhập 1 bên, bên kia tự tính", q.DiscountPercent?.ToString("0.##", CultureInfo.InvariantCulture) ?? "", autoSave: false);
        _discountAmountBox = FieldText(totals, "Chiết khấu (đồng)", q.DiscountAmount?.ToString() ?? "", autoSave: false);
        // Lưu chiết khấu khi rời khỏi ô (không lưu khi gõ từng ký tự — tránh tính lại giữa chừng).
        // CHỈ gắn handler riêng này (không gắn handler chung của FieldText — handler chung
        // chạy trước sẽ ghi đè lại giá trị vừa gõ bằng giá trị cũ rồi handler riêng mới đọc).
        _discountPercentBox.LostFocus += (_, _) => SaveDraft(discountPercentEdited: true);
        _discountAmountBox.LostFocus += (_, _) => SaveDraft(discountAmountEdited: true);
        _totalsText = new TextBlock { FontSize = 14, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        totals.Children.Add(_totalsText);
        Body.Children.Add(GroupExpander("Tổng tiền", totals, isExpanded: true));
        UpdateTotalsText();

        // Nhóm 4 — Điều khoản.
        var terms = new StackPanel();
        _termsBox = FieldText(terms, "Điều khoản thanh toán", q.TermsText);
        _termsBox.Height = 72; _termsBox.AcceptsReturn = true; _termsBox.TextWrapping = TextWrapping.Wrap;
        _exclusionsBox = FieldText(terms, "Không bao gồm", q.Exclusions);
        _extraNoteBox = FieldText(terms, "Đơn giá phát sinh thêm (ghi chú)", q.ExtraUnitPriceNote);
        Body.Children.Add(GroupExpander("Điều khoản", terms, isExpanded: false));
    }

    private TextBox FieldText(StackPanel parent, string label, string value, bool autoSave = true)
    {
        parent.Children.Add(new TextBlock { Text = label, FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4) });
        var tb = new TextBox { Text = value, Margin = new Thickness(0, 0, 0, 12), IsEnabled = !_locked };
        if (autoSave) tb.LostFocus += (_, _) => SaveDraft();
        parent.Children.Add(tb);
        return tb;
    }

    private static Expander GroupExpander(string title, StackPanel content, bool isExpanded) => new()
    {
        Header = new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.Bold },
        IsExpanded = isExpanded,
        Content = new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
            BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Margin = new Thickness(0, 8, 0, 16),
            Child = content
        }
    };

    private void RenderItems()
    {
        var d = _detail!;
        var q = d.Quote;
        _itemsPanel.Children.Clear();
        foreach (var g in d.Groups)
        {
            var card = new Border
            {
                Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
                BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 12)
            };
            var inner = new StackPanel();
            // Đầu nhóm: tên + giai đoạn + xóa nhóm.
            var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            var nameBox = new TextBox { Text = g.Name, Width = 300, Margin = new Thickness(0, 0, 12, 0), IsEnabled = !_locked };
            nameBox.LostFocus += (_, _) => ViewHelper.Run(() => { Quotes.UpdateGroup(g.Id, nameBox.Text, g.Step); });
            head.Children.Add(nameBox);
            var stepBox = new ComboBox { Width = 150, Margin = new Thickness(0, 0, 12, 0), IsEnabled = !_locked };
            foreach (var s in Enum.GetValues<TemplateStep>())
                stepBox.Items.Add(new ComboBoxItem { Content = TemplateStepNames.NameOf(s), Tag = s });
            stepBox.SelectedItem = stepBox.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (TemplateStep)i.Tag! == g.Step);
            stepBox.SelectionChanged += (_, _) =>
            {
                if (stepBox.SelectedItem is ComboBoxItem sel && sel.Tag is TemplateStep step)
                    ViewHelper.Run(() => { Quotes.UpdateGroup(g.Id, nameBox.Text, step); RenderItems(); });
            };
            head.Children.Add(stepBox);
            if (!_locked)
            {
                var delGroup = new Button { Content = "Xóa nhóm", Style = (Style)Application.Current.Resources["DangerTextButton"] };
                delGroup.Click += (_, _) =>
                {
                    if (MessageBox.Show($"Xóa nhóm “{g.Name}” cùng toàn bộ hạng mục trong nhóm?", "Xóa nhóm", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                    ViewHelper.Run(() => { Quotes.DeleteGroup(g.Id); AppState.MarkSaved(); Refresh(); });
                };
                head.Children.Add(delGroup);
            }
            inner.Children.Add(head);
            // Dòng hạng mục.
            var groupItems = d.Items.Where(i => i.GroupId == g.Id).OrderBy(i => i.Order).ThenBy(i => i.Id).ToList();
            // E2 — hàng tiêu đề cột (13px TextSub, cùng cỡ cột với hàng nhập).
            if (groupItems.Count > 0)
                inner.Children.Add(BuildItemsHeader());
            for (var i = 0; i < groupItems.Count; i++)
                inner.Children.Add(BuildItemRow(g, groupItems[i], i == 0, i == groupItems.Count - 1));
            // Thêm hạng mục trong nhóm.
            if (!_locked)
            {
                var addRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
                var descBox = new TextBox { Width = QuoteItemRowLayout.DescriptionWidth, Margin = new Thickness(0, 0, QuoteItemRowLayout.ColumnGap, 0) };
                var qtyBox = new TextBox { Width = QuoteItemRowLayout.QuantityWidth, Text = "1", Margin = new Thickness(0, 0, QuoteItemRowLayout.ColumnGap, 0) };
                var unitBox = new TextBox { Width = QuoteItemRowLayout.UnitWidth, Text = "cái", Margin = new Thickness(0, 0, QuoteItemRowLayout.ColumnGap, 0) };
                var priceBox = new TextBox { Width = QuoteItemRowLayout.UnitPriceWidth, Text = "0", Margin = new Thickness(0, 0, QuoteItemRowLayout.ColumnGap, 0) };
                var typeBox = new ComboBox { Width = QuoteItemRowLayout.TypeWidth, Margin = new Thickness(0, 0, QuoteItemRowLayout.ColumnGap, 0) };
                foreach (var t in Enum.GetValues<QuoteItemType>())
                    typeBox.Items.Add(new ComboBoxItem { Content = QuoteItemTypeNames.NameOf(t), Tag = t });
                typeBox.SelectedIndex = 0;
                addRow.Children.Add(descBox); addRow.Children.Add(qtyBox); addRow.Children.Add(unitBox);
                addRow.Children.Add(priceBox); addRow.Children.Add(typeBox);
                var addBtn = ViewHelper.ActionButton("Thêm hạng mục", () => ViewHelper.Run(() =>
                {
                    if (!double.TryParse(qtyBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var qty))
                        throw new RuleException("Số lượng hạng mục không đúng định dạng.");
                    if (!long.TryParse(priceBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
                        throw new RuleException("Đơn giá hạng mục không đúng định dạng.");
                    Quotes.AddItem(q.Id, g.Id, descBox.Text, qty, unitBox.Text, price,
                        (QuoteItemType)((ComboBoxItem)typeBox.SelectedItem).Tag!);
                    AppState.MarkSaved(); Refresh();
                }));
                addRow.Children.Add(addBtn);
                inner.Children.Add(addRow);
            }
            // Tổng nhóm.
            var gt = d.Totals.GroupTotals.FirstOrDefault(x => x.GroupId == g.Id);
            if (gt is not null)
                inner.Children.Add(new TextBlock
                {
                    Text = $"Tổng nhóm: Vật liệu {MoneyFormat.Vnd(gt.MaterialTotal)} + Nhân công {MoneyFormat.Vnd(gt.LaborTotal)} = {MoneyFormat.Vnd(gt.Total)}",
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 8, 0, 0)
                });
            card.Child = inner;
            _itemsPanel.Children.Add(card);
        }
        if (!_locked)
        {
            var addGroupRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            var nameBox = new TextBox { Width = 300, Margin = new Thickness(0, 0, 12, 0) };
            var stepBox = new ComboBox { Width = 150, Margin = new Thickness(0, 0, 12, 0) };
            foreach (var s in Enum.GetValues<TemplateStep>())
                stepBox.Items.Add(new ComboBoxItem { Content = TemplateStepNames.NameOf(s), Tag = s });
            stepBox.SelectedIndex = 3; // Mặc định: Lắp đặt.
            addGroupRow.Children.Add(nameBox); addGroupRow.Children.Add(stepBox);
            addGroupRow.Children.Add(ViewHelper.ActionButton("Thêm nhóm", () => ViewHelper.Run(() =>
            {
                Quotes.AddGroup(q.Id, nameBox.Text, (TemplateStep)((ComboBoxItem)stepBox.SelectedItem).Tag!);
                AppState.MarkSaved(); Refresh();
            })));
            _itemsPanel.Children.Add(addGroupRow);
        }
        if (d.Groups.Count == 0)
            _itemsPanel.Children.Add(new TextBlock { Text = "Chưa có nhóm hạng mục nào — thêm nhóm rồi thêm hạng mục.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
    }

    /// <summary>E2 — hàng tiêu đề cột cho bảng hạng mục (13px TextSub, cùng cỡ cột
    /// với hàng nhập; cột nút để trống). Cột 110 là "Loại" — xem ghi chú ở
    /// QuoteItemRowLayout (spec §C S12 ghi "% hao hụt" là nhầm nhãn).</summary>
    private static StackPanel BuildItemsHeader()
    {
        var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        var sub = (SolidColorBrush)Application.Current.Resources["TextSub"];
        void Add(string text, double width, bool last = false) => header.Children.Add(new TextBlock
        {
            Text = text,
            FontSize = 13,
            Foreground = sub,
            Width = width,
            Margin = new Thickness(0, 0, last ? 0 : QuoteItemRowLayout.ColumnGap, 0)
        });
        Add("Mô tả", QuoteItemRowLayout.DescriptionWidth);
        Add("Số lượng", QuoteItemRowLayout.QuantityWidth);
        Add("Đơn vị", QuoteItemRowLayout.UnitWidth);
        Add("Đơn giá", QuoteItemRowLayout.UnitPriceWidth);
        Add("Loại", QuoteItemRowLayout.TypeWidth);
        Add("Thành tiền", QuoteItemRowLayout.AmountWidth, last: true);
        return header;
    }

    /// <summary>U-S12-1 — chip loại dòng: Vật liệu = chữ cyan trên nền cyan nhạt;
    /// Nhân công = chữ xanh lá trên nền xanh lá nhạt (token *Text + Chip*Bg theo
    /// theme, §A1 — không dùng màu tô làm chữ trên nền sáng).</summary>
    private static Border TypeChip(QuoteItemType type)
    {
        var isMaterial = type == QuoteItemType.VatLieu;
        return new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources[isMaterial ? "ChipCyanBg" : "ChipGreenBg"],
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 4, 10, 4),
            Width = QuoteItemRowLayout.TypeWidth,
            Margin = new Thickness(0, 0, QuoteItemRowLayout.ColumnGap, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = QuoteItemTypeNames.NameOf(type),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = (SolidColorBrush)Application.Current.Resources[isMaterial ? "CyanText" : "GreenText"]
            }
        };
    }

    private StackPanel BuildItemRow(QuoteGroup g, QuoteItem it, bool isFirst, bool isLast)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        // E1 — cỡ cột theo QuoteItemRowLayout (tổng 978px ≤ 1.000px, §H-8).
        var descBox = new TextBox { Text = it.Description, Width = QuoteItemRowLayout.DescriptionWidth, Margin = new Thickness(0, 0, QuoteItemRowLayout.ColumnGap, 0), IsEnabled = !_locked };
        var qtyBox = new TextBox { Text = it.Quantity.ToString("0.##", CultureInfo.InvariantCulture), Width = QuoteItemRowLayout.QuantityWidth, Margin = new Thickness(0, 0, QuoteItemRowLayout.ColumnGap, 0), IsEnabled = !_locked };
        var unitBox = new TextBox { Text = it.Unit, Width = QuoteItemRowLayout.UnitWidth, Margin = new Thickness(0, 0, QuoteItemRowLayout.ColumnGap, 0), IsEnabled = !_locked };
        var priceBox = new TextBox { Text = it.UnitPrice.ToString(), Width = QuoteItemRowLayout.UnitPriceWidth, Margin = new Thickness(0, 0, QuoteItemRowLayout.ColumnGap, 0), IsEnabled = !_locked };
        var amountText = new TextBlock { Text = MoneyFormat.Vnd(it.Amount), FontSize = 14, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Width = QuoteItemRowLayout.AmountWidth };
        row.Children.Add(descBox); row.Children.Add(qtyBox); row.Children.Add(unitBox);
        row.Children.Add(priceBox);
        ComboBox? typeBox = null;
        if (_locked)
        {
            // Báo giá đã khóa: loại dòng hiện dạng chip (U-S12-1), không sửa được.
            row.Children.Add(TypeChip(it.Type));
        }
        else
        {
            typeBox = new ComboBox { Width = QuoteItemRowLayout.TypeWidth, Margin = new Thickness(0, 0, QuoteItemRowLayout.ColumnGap, 0) };
            foreach (var t in Enum.GetValues<QuoteItemType>())
                typeBox.Items.Add(new ComboBoxItem { Content = QuoteItemTypeNames.NameOf(t), Tag = t });
            typeBox.SelectedItem = typeBox.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (QuoteItemType)i.Tag! == it.Type);
            row.Children.Add(typeBox);
        }
        row.Children.Add(amountText);
        void SaveItem() => ViewHelper.Run(() =>
        {
            if (!double.TryParse(qtyBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var qty))
                throw new RuleException("Số lượng hạng mục không đúng định dạng.");
            if (!long.TryParse(priceBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
                throw new RuleException("Đơn giá hạng mục không đúng định dạng.");
            Quotes.UpdateItem(it.Id, descBox.Text, qty, unitBox.Text, price,
                typeBox?.SelectedItem is ComboBoxItem sel ? (QuoteItemType)sel.Tag! : it.Type);
            AppState.MarkSaved();
            _detail = Quotes.GetQuoteDetail(_quoteId!.Value);
            amountText.Text = MoneyFormat.Vnd(_detail.Items.First(i => i.Id == it.Id).Amount);
            UpdateTotalsText();
            SavedText.Text = $"Đã lưu tự động lúc {DateTime.Now:HH:mm}";
        });
        descBox.LostFocus += (_, _) => SaveItem();
        qtyBox.LostFocus += (_, _) => SaveItem();
        unitBox.LostFocus += (_, _) => SaveItem();
        priceBox.LostFocus += (_, _) => SaveItem();
        if (typeBox is not null)
            typeBox.SelectionChanged += (_, _) => SaveItem();
        if (!_locked)
        {
            // N8 (V2-13): nut ↑ dong dau va nut ↓ dong cuoi trong moi nhom mo di
            // (MoveItem o dau/cuoi khong lam gi — bam ma khong thay doi thi tuong nut hong).
            // E1: nút ↑/↓ dùng CompactButton 32×32 (MinWidth 0).
            var upBtn = new Button { Content = "↑", Style = (Style)Application.Current.Resources["CompactButton"], Width = QuoteItemRowLayout.MoveButtonSize, Height = QuoteItemRowLayout.MoveButtonSize, Margin = new Thickness(0, 0, QuoteItemRowLayout.MoveButtonGap, 0), ToolTip = "Chuyển lên", IsEnabled = !isFirst };
            upBtn.Click += (_, _) => ViewHelper.Run(() => { Quotes.MoveItem(it.Id, up: true); Refresh(); });
            var downBtn = new Button { Content = "↓", Style = (Style)Application.Current.Resources["CompactButton"], Width = QuoteItemRowLayout.MoveButtonSize, Height = QuoteItemRowLayout.MoveButtonSize, Margin = new Thickness(0, 0, QuoteItemRowLayout.MoveButtonGap, 0), ToolTip = "Chuyển xuống", IsEnabled = !isLast };
            downBtn.Click += (_, _) => ViewHelper.Run(() => { Quotes.MoveItem(it.Id, up: false); Refresh(); });
            // E1: nút "Xóa" dùng TextButton.
            var delBtn = new Button { Content = "Xóa", Style = (Style)Application.Current.Resources["TextButton"] };
            delBtn.Click += (_, _) =>
            {
                if (MessageBox.Show($"Xóa hạng mục “{it.Description}” (cùng dòng BOM gắn vào)?", "Xóa hạng mục", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                ViewHelper.Run(() => { Quotes.DeleteItem(it.Id); AppState.MarkSaved(); Refresh(); });
            };
            row.Children.Add(upBtn); row.Children.Add(downBtn); row.Children.Add(delBtn);
        }
        return row;
    }

    // ---------- Lưu nháp / tổng tiền ----------

    /// <summary>Tự động lưu nháp: gom toàn bộ trường Thông tin chung + Điều khoản + chiết khấu
    /// rồi gọi UpdateQuote 1 lần. Chiết khấu: chỉ truyền bên vừa sửa (bên kia null để
    /// service tự tính từ tạm tính); không sửa chiết khấu thì truyền cả 2 giá trị hiện có.</summary>
    private void SaveDraft(bool discountPercentEdited = false, bool discountAmountEdited = false)
    {
        if (_saving || _detail is null || _locked) return;
        _saving = true;
        try
        {
            var q = _detail.Quote;
            double? pct = null;
            long? amt = null;
            if (discountPercentEdited)
            {
                if (double.TryParse(_discountPercentBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var p)) pct = p;
            }
            else if (discountAmountEdited)
            {
                if (long.TryParse(_discountAmountBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var a)) amt = a;
            }
            else
            {
                pct = q.DiscountPercent;
                amt = q.DiscountAmount;
            }
            var updated = Quotes.UpdateQuote(q.Id,
                _customerNameBox.Text, _customerPhoneBox.Text, _customerAddressBox.Text, _projectNameBox.Text,
                _quoteDateBox.SelectedDate is null ? q.QuoteDate : DateOnly.FromDateTime(_quoteDateBox.SelectedDate.Value),
                int.TryParse(_validDaysBox.Text, out var vd) ? vd : q.ValidDays,
                double.TryParse(_vatBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var vat) ? vat : q.VatPercent,
                double.TryParse(_depositBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var dep) ? dep : q.DepositPercent,
                pct, amt, _termsBox.Text, _exclusionsBox.Text, _extraNoteBox.Text);
            _detail = Quotes.GetQuoteDetail(q.Id);
            // Đồng bộ lại 2 ô chiết khấu (bên không sửa được tính lại từ tạm tính).
            _discountPercentBox.Text = updated.DiscountPercent?.ToString("0.##", CultureInfo.InvariantCulture) ?? "";
            _discountAmountBox.Text = updated.DiscountAmount?.ToString() ?? "";
            UpdateTotalsText();
            AppState.MarkSaved();
            SavedText.Text = $"Đã lưu tự động lúc {DateTime.Now:HH:mm}";
            SaveErrorText.Visibility = Visibility.Collapsed;
        }
        // F6 (việc 104): lỗi lưu nháp hiện inline dưới nút chính (RedText) + giữ dữ liệu,
        // không MessageBox (đúng §C S12).
        catch (RuleException ex) { SaveErrorText.Text = ex.Message; SaveErrorText.Visibility = Visibility.Visible; }
        catch (Exception ex) { SaveErrorText.Text = "Lỗi: " + ex.Message; SaveErrorText.Visibility = Visibility.Visible; }
        finally { _saving = false; }
    }

    private void UpdateTotalsText()
    {
        if (_detail is null) return;
        var t = Quotes.ComputeTotals(_detail.Quote.Id);
        _totalsText.Text = $"Tạm tính: {MoneyFormat.Vnd(t.Subtotal)}" +
            (t.Discount > 0 ? $" · Chiết khấu: −{MoneyFormat.Vnd(t.Discount)}" : "") +
            $" · VAT ({_detail.Quote.VatPercent:0.##}%): {MoneyFormat.Vnd(t.Vat)}" +
            $" · TỔNG CỘNG: {MoneyFormat.Vnd(t.GrandTotal)}";
    }

    // ---------- Xuất file / tạo dự án ----------

    private void ExportPdf(Quote q)
    {
        var dlg = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = $"{q.Code}.pdf" };
        if (dlg.ShowDialog() != true) return;
        ViewHelper.Run(() =>
        {
            var d = Quotes.GetQuoteDetail(q.Id);
            File.WriteAllBytes(dlg.FileName, QuotePdfWriter.Build(d.Quote, d.Groups, d.Items, d.Totals, AppState.Tasks.Settings, DateTime.Now));
            MessageBox.Show("Đã xuất PDF báo giá ra:\n" + dlg.FileName, "Báo giá", MessageBoxButton.OK, MessageBoxImage.Information);
        });
    }

    private void ExportExcel(Quote q)
    {
        var dlg = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"{q.Code}.xlsx" };
        if (dlg.ShowDialog() != true) return;
        ViewHelper.Run(() =>
        {
            var d = Quotes.GetQuoteDetail(q.Id);
            File.WriteAllBytes(dlg.FileName, QuoteExcelWriter.Build(d.Quote, d.Groups, d.Items, d.Totals, AppState.Tasks.Settings));
            MessageBox.Show("Đã xuất Excel báo giá ra:\n" + dlg.FileName, "Báo giá", MessageBoxButton.OK, MessageBoxImage.Information);
        });
    }

    private void CreateProject_Click(Quote q)
    {
        if (q.ProjectId is not null)
        {
            MessageBox.Show("Báo giá này đã tạo dự án rồi — bấm “Xem dự án đã tạo”.", "Báo giá", MessageBoxButton.OK, MessageBoxImage.Information);
            AppState.Main.Show("Projects", projectId: q.ProjectId);
            return;
        }
        var preview = Quotes.PreviewProjectCreation(q.Id);
        var msg = $"Tạo dự án “{q.ProjectName}” từ báo giá {q.Code}?\n\n" +
            $"• {preview.TaskCount} việc (1 việc/nhóm hạng mục)\n" +
            $"• {preview.SlipCount} phiếu xuất kho (vật tư đủ tồn)\n" +
            $"• {preview.NeedCount} vật tư thiếu → đưa vào Cần mua\n\n" +
            "Hạn xong mặc định: hôm nay + 30 ngày (quản lý sửa được trong Dự án/Gantt). " +
            "Tạo trong 1 lần — lỗi giữa chừng thì không tạo gì cả.";
        if (MessageBox.Show(msg, "Tạo dự án từ báo giá", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        ViewHelper.Run(() =>
        {
            var result = Quotes.CreateProjectFromQuote(q.Id);
            AppState.MarkSaved();
            var dlg = new ProjectCreatedDialog(q, result);
            dlg.Owner = Window.GetWindow(this);
            dlg.ShowDialog();
            if (dlg.Choice == ProjectCreatedChoice.Inventory) AppState.Main.ShowInventory();
            else if (dlg.Choice == ProjectCreatedChoice.Project) AppState.Main.Show("Projects", projectId: result.Project.Id);
            else Refresh();
        });
    }
}

/// <summary>Hộp nhập lý do 1 dòng (thu hồi báo giá / khách từ chối / hủy hợp đồng).</summary>
public sealed class ReasonDialog : Window
{
    public string Reason { get; private set; } = "";

    public ReasonDialog(string title)
    {
        Title = title;
        Width = 480; Height = 220; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock { Text = "Lý do (1 dòng, bắt buộc):", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4) });
        var box = new TextBox { Margin = new Thickness(0, 0, 0, 12) };
        stack.Children.Add(box);
        var save = new Button { Content = "Xác nhận", Style = (Style)Application.Current.Resources["PrimaryButton"] };
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(box.Text)) { MessageBox.Show("Nhập lý do trước khi xác nhận."); return; }
            Reason = box.Text;
            DialogResult = true;
        };
        stack.Children.Add(save);
        Content = stack;
    }
}

public enum ProjectCreatedChoice { Close, Project, Inventory }

/// <summary>Hộp tóm tắt sau khi tạo dự án từ báo giá: N việc + M phiếu XK + K vật tư cần mua,
/// kèm 2 nút "Xem dự án" / "Xem kho" (theo V2-4).</summary>
public sealed class ProjectCreatedDialog : Window
{
    public ProjectCreatedChoice Choice { get; private set; } = ProjectCreatedChoice.Close;

    public ProjectCreatedDialog(Quote q, ProjectCreationResult result)
    {
        Title = "Đã tạo dự án";
        Width = 520; Height = 340; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock
        {
            Text = $"Đã tạo dự án {result.Project.Code} — {result.Project.Name} từ báo giá {q.Code}.",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        });
        stack.Children.Add(new TextBlock
        {
            Text = $"• {result.TaskCount} việc (1 việc/nhóm hạng mục)\n" +
                   $"• {result.SlipCount} phiếu xuất kho đã tự sinh\n" +
                   $"• {result.NeedCount} vật tư thiếu → đã đưa vào Cần mua",
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 16)
        });
        var viewProject = new Button { Content = "Xem dự án", Style = (Style)Application.Current.Resources["PrimaryButton"], Margin = new Thickness(0, 0, 0, 12) };
        viewProject.Click += (_, _) => { Choice = ProjectCreatedChoice.Project; DialogResult = true; };
        var viewInventory = new Button { Content = "Xem kho", Style = (Style)Application.Current.Resources["SecondaryButton"], Margin = new Thickness(0, 0, 0, 12) };
        viewInventory.Click += (_, _) => { Choice = ProjectCreatedChoice.Inventory; DialogResult = true; };
        var close = new Button { Content = "Đóng", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        close.Click += (_, _) => { Choice = ProjectCreatedChoice.Close; DialogResult = true; };
        stack.Children.Add(viewProject); stack.Children.Add(viewInventory); stack.Children.Add(close);
        Content = stack;
    }
}
