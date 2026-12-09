// S14 — Hợp đồng (V2): bảng hợp đồng + chi tiết trong cùng màn.
// Bấm 1 dòng → chi tiết (nhóm thu gọn như S3): thông tin + link báo giá gốc/dự án +
// lịch thanh toán theo đợt + nút "Ghi nhận đã thu" từng đợt + đính kèm ảnh/scan.
// Nút chính theo trạng thái: Chưa ký → "Đánh dấu đã ký" · Đã ký → "Ghi nhận đã thu"
// (đợt tới hạn gần nhất) · Hoàn tất → chỉ nút phụ "Xuất hợp đồng (PDF)".

using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class ContractsView : UserControl, IRefreshable
{
    private ContractService Contracts => AppState.Contracts;
    private QuoteService Quotes => AppState.Quotes;
    private bool IsManager => AppState.Tasks.CurrentUser.Role == Role.QuanLy;
    private long? _selectedContractId;

    public ContractsView() => InitializeComponent();

    public void Refresh() => Refresh(null);

    public void Refresh(long? contractId)
    {
        try
        {
            RefreshCore(contractId);
            LoadErrorPanel.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            // F6 (việc 104): lỗi tải → panel lỗi inline theo §A7 (không văng lên handler toàn cục).
            ListPanel.Children.Clear();
            DetailPanel.Children.Clear();
            DetailPanel.Visibility = Visibility.Collapsed;
            EmptyPanel.Visibility = Visibility.Collapsed;
            LoadErrorText.Text = $"Không tải được hợp đồng — {ex.Message}.";
            LoadErrorPanel.Visibility = Visibility.Visible;
        }
    }

    private void Retry_Click(object sender, RoutedEventArgs e) => Refresh();

    private void RefreshCore(long? contractId)
    {
        _selectedContractId = contractId ?? _selectedContractId;
        ListPanel.Children.Clear();
        DetailPanel.Children.Clear();
        DetailPanel.Visibility = Visibility.Collapsed;
        if (!IsManager)
        {
            EmptyText.Text = "Chỉ Quản lý mới xem được hợp đồng.";
            EmptyPanel.Visibility = Visibility.Visible;
            return;
        }
        var search = string.IsNullOrWhiteSpace(SearchBox.Text) ? null : SearchBox.Text.Trim();
        var list = Contracts.ListContracts();
        if (search is not null)
            list = list.Where(x => x.Contract.Code.Contains(search, StringComparison.OrdinalIgnoreCase)
                || x.Contract.CustomerName.Contains(search, StringComparison.OrdinalIgnoreCase)
                || x.Contract.ProjectName.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
        if (list.Count == 0)
        {
            EmptyText.Text = search is null
                ? "Chưa có hợp đồng nào — tạo từ một báo giá đã duyệt."
                : "Không có hợp đồng theo bộ lọc hiện tại.";
            EmptyPanel.Visibility = Visibility.Visible;
            return;
        }
        EmptyPanel.Visibility = Visibility.Collapsed;
        ListPanel.Children.Add(BuildHeaderRow());
        foreach (var (c, nextDue, paid, remaining) in list)
            ListPanel.Children.Add(BuildRow(c, nextDue, paid, remaining));
        if (_selectedContractId is not null)
            RenderDetail(_selectedContractId.Value);
    }

    private static Grid BuildHeaderRow()
    {
        // J2: hàng tiêu đề cùng lề ngang 16px như hàng dữ liệu (cùng mẫu S8/S9/S11).
        var grid = new Grid { Margin = new Thickness(16, 0, 16, 4) };
        AddColumns(grid);
        grid.Children.Add(Cell("Mã HĐ", 0, bold: true));
        grid.Children.Add(Cell("Khách hàng", 1, bold: true));
        grid.Children.Add(Cell("Công trình", 2, bold: true));
        grid.Children.Add(Cell("Giá trị", 3, bold: true, right: true));
        grid.Children.Add(Cell("Ngày ký", 4, bold: true));
        grid.Children.Add(Cell("Trạng thái", 5, bold: true));
        grid.Children.Add(Cell("Đã thu / Còn lại", 6, bold: true, right: true));
        grid.Children.Add(Cell("Đợt tới hạn", 7, bold: true));
        return grid;
    }

    private Border BuildRow(Contract c, DateOnly? nextDue, long paid, long remaining)
    {
        var grid = new Grid();
        AddColumns(grid);
        grid.Children.Add(Cell(c.Code, 0));
        grid.Children.Add(Cell(c.CustomerName, 1));
        grid.Children.Add(Cell(c.ProjectName, 2));
        grid.Children.Add(Cell(MoneyFormat.Vnd(c.TotalValue), 3, right: true));
        grid.Children.Add(Cell(c.SignDate?.ToString("dd/MM/yyyy") ?? "—", 4));
        grid.Children.Add(StatusCell(c.Status, 5));
        grid.Children.Add(Cell($"{MoneyFormat.Vnd(paid)} / {MoneyFormat.Vnd(remaining)}", 6, right: true));
        grid.Children.Add(Cell(nextDue?.ToString("dd/MM/yyyy") ?? "—", 7));
        var card = new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
            BorderBrush = _selectedContractId == c.Id
                ? (SolidColorBrush)Application.Current.Resources["Cyan"]
                : (SolidColorBrush)Application.Current.Resources["CardBorder"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 10, 16, 10),
            Margin = new Thickness(0, 0, 0, 8),
            Child = grid,
            Cursor = System.Windows.Input.Cursors.Hand,
            ToolTip = "Bấm để xem chi tiết"
        };
        var contractId = c.Id;
        card.MouseLeftButtonUp += (_, _) => { _selectedContractId = contractId; Refresh(); };
        return card;
    }

    private static void AddColumns(Grid grid)
    {
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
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

    private static UIElement StatusCell(ContractStatus status, int col)
    {
        var hex = status switch
        {
            ContractStatus.DaKy => 0x06B6D4,
            ContractStatus.HoanTatThanhToan => 0x22C55E,
            ContractStatus.Huy => 0xEF4444,
            _ => 0xC6CBD8
        };
        // J3c: chip "Hủy" dùng RedText theo theme (§A1) — không dùng #EF4444 làm chữ.
        // Nền mờ chip vẫn lấy từ màu tô (fill) như các chip khác.
        // V2-15 T13: các chip còn lại cũng dùng token *Text (Đã ký cyan / Hoàn tất
        // xanh lá dùng màu tô làm chữ đều dưới 4,5:1; Nháp dùng TextSub thay xám nhạt).
        // Sửa sau code-review (vòng việc 98, §3.1): token *Text trên nền chip alpha
        // 0x33 vẫn dưới 4,5:1 ở theme sáng (đỏ 3,72:1 · cyan 4,44:1 · xanh lá 4,22:1 ·
        // xám 4,36:1) nên chữ chip dùng sắc tối riêng (ChipText).
        var foreground = status switch
        {
            ContractStatus.DaKy => ChipText("CyanText", ChipCyanTextLight),
            ContractStatus.HoanTatThanhToan => ChipText("GreenText", ChipGreenTextLight),
            ContractStatus.Huy => ChipText("RedText", ChipRedTextLight),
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
                Text = ContractStatusNames.NameOf(status),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = foreground
            }
        };
        Grid.SetColumn(chip, col);
        return chip;
    }

    // ---------- Chi tiết ----------

    private void RenderDetail(long contractId)
    {
        var c = Contracts.GetContract(contractId);
        if (c is null) { _selectedContractId = null; return; }
        var quote = Quotes.GetQuote(c.QuoteId);
        var installments = Contracts.ListInstallments(c.Id);
        var attachments = Contracts.ListAttachments(c.Id);
        var detail = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        head.Children.Add(new TextBlock { Text = $"Hợp đồng {c.Code}", FontSize = 18, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
        var closeBtn = new Button { Content = "Đóng chi tiết", Style = (Style)Application.Current.Resources["TextButton"], Margin = new Thickness(16, 0, 0, 0) };
        closeBtn.Click += (_, _) => { _selectedContractId = null; Refresh(); };
        head.Children.Add(closeBtn);
        detail.Children.Add(head);

        detail.Children.Add(new TextBlock
        {
            Text = $"Khách hàng: {c.CustomerName} · Công trình: {c.ProjectName} · Giá trị: {MoneyFormat.Vnd(c.TotalValue)} · " +
                   $"Trạng thái: {ContractStatusNames.NameOf(c.Status)}" +
                   (c.SignDate is not null ? $" · Ngày ký: {c.SignDate:dd/MM/yyyy}" : "") +
                   (c.Status == ContractStatus.Huy && !string.IsNullOrWhiteSpace(c.CancelReason) ? $" · Lý do hủy: {c.CancelReason}" : ""),
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        });
        var links = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        if (quote is not null)
            links.Children.Add(ViewHelper.ActionButton($"Xem báo giá gốc ({quote.Code})", () => AppState.Main.ShowQuote(quote.Id)));
        if (quote?.ProjectId is not null)
            links.Children.Add(ViewHelper.ActionButton("Xem dự án", () => AppState.Main.Show("Projects", projectId: quote.ProjectId)));
        detail.Children.Add(links);

        // Lịch thanh toán theo đợt.
        detail.Children.Add(new TextBlock { Text = "Lịch thanh toán theo đợt", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
        // F8 (việc 104): hợp đồng chưa có đợt thanh toán — cùng mẫu câu đính kèm trống.
        if (installments.Count == 0)
            detail.Children.Add(new TextBlock { Text = "Chưa có đợt thanh toán nào.", FontSize = 13, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 8) });
        foreach (var inst in installments)
            detail.Children.Add(BuildInstallmentRow(c, inst));
        var paidTotal = installments.Where(i => i.Status == InstallmentStatus.DaThu).Sum(i => i.Amount);
        detail.Children.Add(new TextBlock
        {
            Text = $"Đã thu: {MoneyFormat.Vnd(paidTotal)} · Còn lại: {MoneyFormat.Vnd(c.TotalValue - paidTotal)}",
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 8, 0, 12)
        });

        // Đính kèm ảnh/scan hợp đồng đã ký.
        detail.Children.Add(new TextBlock { Text = "Đính kèm (ảnh/scan hợp đồng đã ký, tối đa 1MB/ảnh)", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
        if (attachments.Count == 0)
            detail.Children.Add(new TextBlock { Text = "Chưa đính kèm file nào.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 8) });
        foreach (var a in attachments)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            row.Children.Add(new TextBlock
            {
                Text = $"{a.FileName} ({a.FileSizeBytes / 1024} KB) · {a.UploadedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm} · {AppState.Tasks.UserName(a.UploadedById)}",
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center
            });
            var openBtn = ViewHelper.ActionButton("Mở file", () =>
            {
                var full = Path.Combine(AppState.Photos.PhotoRoot, a.RelativePath);
                if (!File.Exists(full)) { MessageBox.Show("Không thấy file trên đĩa:\n" + full); return; }
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(full) { UseShellExecute = true });
            });
            openBtn.Margin = new Thickness(12, 0, 0, 0);
            row.Children.Add(openBtn);
            var delBtn = new Button { Content = "Xóa", Style = (Style)Application.Current.Resources["DangerTextButton"] };
            delBtn.Click += (_, _) =>
            {
                if (MessageBox.Show($"Xóa đính kèm “{a.FileName}”?", "Xóa đính kèm", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                ViewHelper.Run(() => { Contracts.DeleteAttachment(a.Id, AppState.Photos.PhotoRoot); AppState.MarkSaved(); Refresh(); });
            };
            row.Children.Add(delBtn);
            detail.Children.Add(row);
        }
        var attachBtn = ViewHelper.ActionButton("Đính kèm ảnh/scan", () =>
        {
            var dlg = new OpenFileDialog { Filter = "Ảnh/scan (*.jpg;*.jpeg;*.png;*.pdf)|*.jpg;*.jpeg;*.png;*.pdf", Title = "Chọn ảnh/scan hợp đồng đã ký" };
            if (dlg.ShowDialog() != true) return;
            ViewHelper.Run(() =>
            {
                Contracts.AddAttachment(c.Id, dlg.FileName, Path.GetFileName(dlg.FileName), AppState.Photos.PhotoRoot);
                AppState.MarkSaved(); Refresh();
            });
        });
        attachBtn.Margin = new Thickness(0, 8, 0, 0);
        detail.Children.Add(attachBtn);

        // Nút chính theo trạng thái.
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        if (c.Status == ContractStatus.ChuaKy)
        {
            var signDateBox = new DatePicker { SelectedDate = DateTime.Today, Width = 160, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            actions.Children.Add(new TextBlock { Text = "Ngày ký:", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            actions.Children.Add(signDateBox);
            var signBtn = new Button { Content = "Đánh dấu đã ký", Style = (Style)Application.Current.Resources["PrimaryButton"] };
            signBtn.Click += (_, _) => ViewHelper.Run(() =>
            {
                var (_, warning) = Contracts.MarkSigned(c.Id, signDateBox.SelectedDate is null
                    ? DateOnly.FromDateTime(DateTime.Today) : DateOnly.FromDateTime(signDateBox.SelectedDate.Value));
                AppState.MarkSaved();
                if (warning is not null)
                    MessageBox.Show(warning + "\nĐã lưu trạng thái Đã ký — đính kèm ảnh/scan hợp đồng đã ký sau.", "Hợp đồng", MessageBoxButton.OK, MessageBoxImage.Warning);
                Refresh();
            });
            actions.Children.Add(signBtn);
            var cancelBtn = ViewHelper.ActionButton("Hủy hợp đồng", () =>
            {
                var dlg = new ReasonDialog("Hủy hợp đồng — lý do");
                dlg.Owner = Window.GetWindow(this);
                if (dlg.ShowDialog() != true) return;
                ViewHelper.Run(() => { Contracts.CancelContract(c.Id, dlg.Reason); AppState.MarkSaved(); Refresh(); });
            });
            actions.Children.Add(cancelBtn);
        }
        else if (c.Status == ContractStatus.DaKy)
        {
            var next = installments.Where(i => i.Status == InstallmentStatus.ChuaThu).OrderBy(i => i.DueDate).FirstOrDefault();
            if (next is not null)
            {
                var payBtn = new Button { Content = $"Ghi nhận đã thu (đợt {next.Order})", Style = (Style)Application.Current.Resources["PrimaryButton"] };
                payBtn.Click += (_, _) => RecordPayment_Click(c, next);
                actions.Children.Add(payBtn);
            }
        }
        var exportBtn = ViewHelper.ActionButton("Xuất hợp đồng (PDF)", () =>
        {
            var dlg = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = $"{c.Code}.pdf" };
            if (dlg.ShowDialog() != true) return;
            ViewHelper.Run(() =>
            {
                var q2 = Quotes.GetQuote(c.QuoteId);
                File.WriteAllBytes(dlg.FileName, ContractPdfWriter.Build(c, q2!, Contracts.ListInstallments(c.Id), AppState.Tasks.Settings, DateTime.Now));
                MessageBox.Show("Đã xuất PDF hợp đồng ra:\n" + dlg.FileName, "Hợp đồng", MessageBoxButton.OK, MessageBoxImage.Information);
            });
        });
        actions.Children.Add(exportBtn);
        detail.Children.Add(actions);

        DetailPanel.Children.Add(new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources["CardBg"],
            BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Margin = new Thickness(0, 16, 0, 0),
            Child = detail
        });
        DetailPanel.Visibility = Visibility.Visible;
    }

    private StackPanel BuildInstallmentRow(Contract c, PaymentInstallment inst)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        row.Children.Add(new TextBlock
        {
            Text = $"Đợt {inst.Order}:",
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            VerticalAlignment = VerticalAlignment.Center,
            Width = 70
        });
        if (c.Status == ContractStatus.ChuaKy)
        {
            // Sửa được tiền + hạn trước khi ký.
            var amountBox = new TextBox { Text = inst.Amount.ToString(), Width = 140, Margin = new Thickness(0, 0, 8, 0) };
            var dueBox = new DatePicker { SelectedDate = inst.DueDate.ToDateTime(TimeOnly.MinValue), Width = 150, Margin = new Thickness(0, 0, 8, 0) };
            void SaveInst() => ViewHelper.Run(() =>
            {
                if (!long.TryParse(amountBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var amount))
                    throw new RuleException("Số tiền đợt không đúng định dạng.");
                Contracts.UpdateInstallment(inst.Id, amount,
                    dueBox.SelectedDate is null ? inst.DueDate : DateOnly.FromDateTime(dueBox.SelectedDate.Value));
                AppState.MarkSaved(); Refresh();
            });
            amountBox.LostFocus += (_, _) => SaveInst();
            dueBox.SelectedDateChanged += (_, _) => SaveInst();
            row.Children.Add(amountBox);
            row.Children.Add(new TextBlock { Text = "đ · Hạn:", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            row.Children.Add(dueBox);
        }
        else
        {
            row.Children.Add(new TextBlock
            {
                Text = $"{MoneyFormat.Vnd(inst.Amount)} · Hạn {inst.DueDate:dd/MM/yyyy}",
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Width = 320
            });
        }
        var statusText = inst.Status == InstallmentStatus.DaThu
            ? $"Đã thu {(inst.PaidAtUtc is not null ? inst.PaidAtUtc.Value.ToLocalTime().ToString("dd/MM/yyyy") : "")}" +
              (string.IsNullOrWhiteSpace(inst.PaymentMethod) ? "" : $" ({inst.PaymentMethod})")
            : "Chưa thu";
        row.Children.Add(new TextBlock
        {
            Text = statusText,
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = inst.Status == InstallmentStatus.DaThu
                ? (SolidColorBrush)Application.Current.Resources["GreenText"]
                : (SolidColorBrush)Application.Current.Resources["TextSub"]
        });
        if (c.Status == ContractStatus.DaKy && inst.Status == InstallmentStatus.ChuaThu)
        {
            var payBtn = ViewHelper.ActionButton("Ghi nhận đã thu", () => RecordPayment_Click(c, inst));
            payBtn.Margin = new Thickness(12, 0, 0, 0);
            row.Children.Add(payBtn);
        }
        return row;
    }

    private void RecordPayment_Click(Contract c, PaymentInstallment inst)
    {
        var dlg = new PaymentDialog(inst);
        dlg.Owner = Window.GetWindow(this);
        if (dlg.ShowDialog() != true) return;
        ViewHelper.Run(() =>
        {
            Contracts.RecordPayment(inst.Id, dlg.PaidDate, dlg.Method);
            AppState.MarkSaved();
            Refresh();
        });
    }

    private void Filter_Changed(object sender, RoutedEventArgs e) { if (IsLoaded) Refresh(); }

    private void ClearFilter_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        Refresh();
    }
}

/// <summary>Hộp ghi nhận đã thu 1 đợt: ngày thu + phương thức (tiền mặt/chuyển khoản).</summary>
public sealed class PaymentDialog : Window
{
    public DateOnly PaidDate { get; private set; } = DateOnly.FromDateTime(DateTime.Today);
    public string Method { get; private set; } = "Chuyển khoản";

    public PaymentDialog(PaymentInstallment inst)
    {
        Title = $"Ghi nhận đã thu — đợt {inst.Order} ({MoneyFormat.Vnd(inst.Amount)})";
        Width = 440; Height = 300; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock { Text = "Ngày thu", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4) });
        var dateBox = new DatePicker { SelectedDate = DateTime.Today, Margin = new Thickness(0, 0, 0, 12) };
        stack.Children.Add(dateBox);
        stack.Children.Add(new TextBlock { Text = "Phương thức", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 0, 0, 4) });
        var methodBox = new ComboBox { Margin = new Thickness(0, 0, 0, 12) };
        methodBox.Items.Add(new ComboBoxItem { Content = "Chuyển khoản" });
        methodBox.Items.Add(new ComboBoxItem { Content = "Tiền mặt" });
        methodBox.SelectedIndex = 0;
        stack.Children.Add(methodBox);
        var save = new Button { Content = "Ghi nhận đã thu", Style = (Style)Application.Current.Resources["PrimaryButton"] };
        save.Click += (_, _) =>
        {
            PaidDate = dateBox.SelectedDate is null ? DateOnly.FromDateTime(DateTime.Today) : DateOnly.FromDateTime(dateBox.SelectedDate.Value);
            Method = ((ComboBoxItem)methodBox.SelectedItem).Content!.ToString()!;
            DialogResult = true;
        };
        stack.Children.Add(save);
        Content = stack;
    }
}
