// S7 — Dashboard (V1.2): 6 biểu đồ cố định + lọc + drill-down + xuất báo cáo in/PDF.
// Dữ liệu do TaskTrackerPro.Core.DashboardService tính (1 lần / lần Refresh, đồng bộ trên
// SQLite local — không có trạng thái "Đang tải…" riêng; lỗi tính toán bắt bằng try/catch
// và hiện theo mẫu V1 §5: giữ tiêu đề thẻ + câu lỗi + nút "Thử lại").
// Quyền xem: DashboardService tự phạm vi theo CurrentUser — view không tự lọc thêm.
// Drill-down S1 giữ đúng phạm vi: user không phải Quản lý thì preset thêm
// VisibleToUserId = CurrentUser.Id (xem ApplyScope).
// Nút "Thử lại" trong 1 thẻ tải lại CẢ MÀN (Refresh) — dữ liệu 6 thẻ tính chung 1 lần
// nên tải lại 1 thẻ riêng không rẻ hơn; ghi rõ để đội test khỏi tưởng lỗi.
// Polish S7 (việc 72): thẻ + dòng BĐ4/BĐ5 nhận focus bàn phím, Enter/Space drill-down;
// trạng thái nhấn làm bằng MouseDown/Up (Border KHÔNG có IsPressed; CaptureMouse sẽ
// đổi đích của MouseUp và làm hỏng Plot_Click nên KHÔNG dùng capture — chỉ đổi màu
// nền/viền lúc nhấn rồi trả lại bằng ClearValue).

using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.Wpf;
// OxyPlot cũng có kiểu FontWeights — bí danh này để FontWeights trong file luôn là của WPF.
using FontWeights = System.Windows.FontWeights;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class DashboardView : UserControl, IRefreshable
{
    private readonly DashboardService _svc = new(AppState.Db, AppState.Tasks);
    private DashboardData? _data;
    private KpiData? _kpis;
    private List<ReminderLogRow> _logRows = new();
    private string? _kpiError;
    private bool _loadFailed;
    private bool _reloading;
    private bool _exporting;
    private bool _exportCancelled;

    // Dữ liệu đang hiển thị trên từng biểu đồ — dùng để map cú bấm (HitTest Index) sang hàng dữ liệu.
    private List<StatusCount> _statusRows = new();
    private List<PersonOverdue> _overdueRows = new();
    private List<WeekCompleted> _weekRows = new();
    private List<MaterialShortageRow> _shortageRows = new();
    private PlotModel? _model1, _model2, _model3, _model6;

    private static readonly OxyColor Cyan = OxyColor.FromRgb(0x06, 0xB6, 0xD4);
    private static readonly OxyColor Red = OxyColor.FromRgb(0xEF, 0x44, 0x44);
    private static readonly OxyColor GridLine = OxyColor.FromRgb(0x2A, 0x2F, 0x3F);

    // Sửa sau code-review (vòng việc 98, §A1): màu chữ trục theo theme — theme sáng
    // dùng token TextMain #0F172A (≥ 4,5:1 trên nền sáng; hardcode cũ #C6CBD8 chỉ
    // 1,62:1); theme tối giữ #C6CBD8 (TextSub tối, đủ tương phản trên nền tối).
    // Nhận biết theme sáng bằng nền thẻ trắng (cùng mẫu ChipText ở S11/S14/S8);
    // không có Application thì về màu tối (mặc định).
    private static OxyColor AxisTextColor()
    {
        var app = Application.Current;
        if (app is not null)
        {
            try
            {
                if (app.Resources["CardBg"] is SolidColorBrush card
                    && card.Color.R == 0xFF && card.Color.G == 0xFF && card.Color.B == 0xFF
                    && app.Resources["TextMain"] is SolidColorBrush main)
                    return OxyColor.FromRgb(main.Color.R, main.Color.G, main.Color.B);
            }
            catch { /* về màu tối bên dưới */ }
        }
        return OxyColor.FromRgb(0xC6, 0xCB, 0xD8);
    }

    // M-6: viền lúc nhấn = màu viền khi hover (#3A415A). Nền lúc nhấn lấy từ resource AppBg.
    private static readonly SolidColorBrush PressedBorderBrush =
        new(Color.FromRgb(0x3A, 0x41, 0x5A));

    // V2-15 T6 (C1): ô lọc dựng trong code (không còn trong XAML) để dùng mẫu hàng lọc
    // chung ViewHelper.FilterRow (§A6) — dropdown 200px · Từ/Đến 150px · nút
    // "Xóa bộ lọc" TextButton cuối hàng · số kết quả 13px TextSub.
    private readonly ComboBox ProjectFilter = new() { Width = ViewHelper.FilterComboWidth, TabIndex = 2 };
    private readonly ComboBox UserFilter = new() { Width = ViewHelper.FilterComboWidth, TabIndex = 3 };
    private readonly ComboBox RangeFilter = new() { Width = ViewHelper.FilterComboWidth, TabIndex = 4 };
    private readonly DatePicker FromPicker = new() { Width = ViewHelper.FilterDateWidth, TabIndex = 5 };
    private readonly DatePicker ToPicker = new() { Width = ViewHelper.FilterDateWidth, TabIndex = 6 };
    private readonly StackPanel FromWrap = new() { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed };
    private readonly StackPanel ToWrap = new() { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed };
    private readonly TextBlock _resultCountText = new();

    public DashboardView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => ApplyResponsiveLayout(e.NewSize.Width);
        ProjectFilter.SelectionChanged += Filter_Changed;
        UserFilter.SelectionChanged += Filter_Changed;
        RangeFilter.SelectionChanged += Range_Changed;
        FromPicker.SelectedDateChanged += Filter_Changed;
        ToPicker.SelectedDateChanged += Filter_Changed;
        FromWrap.Children.Add(new TextBlock { Text = "Từ:", VerticalAlignment = System.Windows.VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        FromWrap.Children.Add(FromPicker);
        ToWrap.Children.Add(new TextBlock { Text = "Đến:", VerticalAlignment = System.Windows.VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        ToWrap.Children.Add(ToPicker);
        var clearButton = new Button { Content = "Xóa bộ lọc", TabIndex = 7 };
        clearButton.Click += ClearFilter_Click;
        FilterRowHost.Content = ViewHelper.FilterRow(new UIElement[]
        {
            ViewHelper.FilterLabel("Dự án:"), ProjectFilter,
            ViewHelper.FilterLabel("Người làm:"), UserFilter,
            ViewHelper.FilterLabel("Khoảng ngày:"), RangeFilter,
            FromWrap, ToWrap,
        }, clearButton, _resultCountText);
        ProjectFilter.Items.Add(new ComboBoxItem { Content = "Tất cả dự án", Tag = null });
        UserFilter.Items.Add(new ComboBoxItem { Content = "Tất cả người làm", Tag = null });
        RangeFilter.Items.Add(new ComboBoxItem { Content = "Tuần này", Tag = DashboardDateRange.ThisWeek });
        RangeFilter.Items.Add(new ComboBoxItem { Content = "4 tuần qua", Tag = DashboardDateRange.Last4Weeks });
        RangeFilter.Items.Add(new ComboBoxItem { Content = "8 tuần qua", Tag = DashboardDateRange.Last8Weeks });
        RangeFilter.Items.Add(new ComboBoxItem { Content = "Tùy chọn", Tag = DashboardDateRange.Custom });
        ProjectFilter.SelectedIndex = 0;
        UserFilter.SelectedIndex = 0;
        RangeFilter.SelectedIndex = 1; // Mặc định: 4 tuần qua (V1.2-11).
    }

    public void Refresh()
    {
        var svc = AppState.Tasks;
        var selProject = (ProjectFilter.SelectedItem as ComboBoxItem)?.Tag as long?;
        var selUser = (UserFilter.SelectedItem as ComboBoxItem)?.Tag as long?;
        _reloading = true;
        ProjectFilter.Items.Clear();
        UserFilter.Items.Clear();
        ProjectFilter.Items.Add(new ComboBoxItem { Content = "Tất cả dự án", Tag = null });
        UserFilter.Items.Add(new ComboBoxItem { Content = "Tất cả người làm", Tag = null });
        foreach (var p in svc.ListProjects()) ProjectFilter.Items.Add(new ComboBoxItem { Content = p.Name, Tag = p.Id });
        foreach (var u in svc.ListUsers()) UserFilter.Items.Add(new ComboBoxItem { Content = u.Name, Tag = u.Id });
        ProjectFilter.SelectedItem = ProjectFilter.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == selProject) ?? ProjectFilter.Items[0];
        UserFilter.SelectedItem = UserFilter.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (long?)i.Tag == selUser) ?? UserFilter.Items[0];
        _reloading = false;

        var filter = new DashboardFilter
        {
            ProjectId = (ProjectFilter.SelectedItem as ComboBoxItem)?.Tag as long?,
            AssigneeId = (UserFilter.SelectedItem as ComboBoxItem)?.Tag as long?,
            Range = (RangeFilter.SelectedItem as ComboBoxItem)?.Tag as DashboardDateRange? ?? DashboardDateRange.Last4Weeks,
            From = FromPicker.SelectedDate is DateTime fd ? DateOnly.FromDateTime(fd) : null,
            To = ToPicker.SelectedDate is DateTime td ? DateOnly.FromDateTime(td) : null,
        };
        try
        {
            _data = _svc.GetDashboard(filter);
            _loadFailed = false;
        }
        catch (Exception)
        {
            // Lỗi tải: giữ dữ liệu cũ là null, các thẻ hiện câu lỗi + nút Thử lại (không hiện "không có dữ liệu").
            _data = null;
            _loadFailed = true;
        }
        // T6: hàng KPI + khối nhật ký chỉ Quản lý thấy; lỗi KPI/log không làm hỏng 6 biểu đồ —
        // T7: hiện lỗi thật + nút "Thử lại" tải lại cả màn (chuẩn nhà).
        var isManager = svc.CurrentUser.Role == Role.QuanLy;
        _kpiError = null;
        try
        {
            _kpis = isManager ? _svc.GetKpis(filter.ProjectId) : null;
            _logRows = isManager ? _svc.GetRecentReminderLogs(5) : new();
        }
        catch (Exception ex)
        {
            _kpis = null;
            _logRows = new();
            _kpiError = ex.Message;
        }
        Render();
    }

    private void Render()
    {
        var d = _data;
        StatusLine.Text = d is null
            ? "Không tải được dữ liệu."
            : $"Dữ liệu tính tới {d.ComputedAtUtc.ToLocalTime():HH:mm} hôm nay · Đã lưu trên máy";
        // V2-15 T6 (C1): số kết quả ở cuối hàng lọc (§A6) — tổng việc trong phạm vi lọc.
        _resultCountText.Text = d is null ? "" : $"{d.ByStatus.Sum(s => s.Count)} việc";
        // F7 (việc 104): tách 2 trạng thái trống — chưa có dự án → EmptyText + nút
        // "Tạo dự án đầu tiên"; đã có dự án nhưng chưa có việc → "+ Tạo việc đầu tiên".
        var isEmpty = d is { IsEmpty: true };
        EmptyPanel.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Visibility = isEmpty && d is { HasProjects: false } ? Visibility.Visible : Visibility.Collapsed;
        CreateFirstButton.Content = isEmpty && d is { HasProjects: false } ? "Tạo dự án đầu tiên" : "+ Tạo việc đầu tiên";

        RenderChart1(d);
        RenderChart2(d);
        RenderChart3(d);
        RenderChart4(d);
        RenderChart5(d);
        RenderChart6(d);
        RenderKpis();
        RenderLogs();
    }

    // ---------- T6 (V2-14-5): hàng KPI 4 thẻ + khối nhật ký nhắc ----------
    private void RenderKpis()
    {
        var isManager = AppState.Tasks.CurrentUser.Role == Role.QuanLy;
        // T7: tải KPI lỗi → ẩn hàng KPI, hiện thẻ lỗi (lỗi thật + nút Thử lại); Thợ/Giám sát
        // không thấy cả 2 (hàng KPI + khối nhật ký đều chỉ Quản lý).
        KpiGrid.Visibility = isManager && _kpiError is null ? Visibility.Visible : Visibility.Collapsed;
        KpiErrorCard.Visibility = isManager && _kpiError is not null ? Visibility.Visible : Visibility.Collapsed;
        LogCard.Visibility = isManager ? Visibility.Visible : Visibility.Collapsed;
        if (!isManager) return;
        if (_kpiError is not null)
        {
            KpiErrorText.Text = _kpiError;
            return;
        }
        var k = _kpis;
        var red = (SolidColorBrush)Application.Current.Resources["RedText"];
        var green = (SolidColorBrush)Application.Current.Resources["GreenText"];
        var sub = (SolidColorBrush)Application.Current.Resources["TextSub"];
        // KPI 1: "0đ" đúng chữ spec khi chưa có hợp đồng; có doanh thu thì dùng MoneyFormat
        // của app (như S14: "11.000.000 đ").
        Kpi1Value.Text = k is null ? "—" : k.RevenueTotal == 0 ? "0đ" : MoneyFormat.Vnd(k.RevenueTotal);
        Kpi1Sub.Text = k is null ? "Không tải được dữ liệu." : k.ActiveContracts > 0 ? $"{k.ActiveContracts} hợp đồng đang triển khai" : "Chưa có hợp đồng đã ký";
        Kpi1Sub.Foreground = sub;
        // KPI 2.
        Kpi2Value.Text = k is null ? "—" : k.ZaloGroupCount.ToString();
        Kpi2Sub.Text = k is null ? "Không tải được dữ liệu." : k.ZaloGroupCount > 0 ? "Soạn sẵn tin nhắn — tự gửi bằng Zalo" : "Chưa có nhóm Zalo";
        Kpi2Sub.Foreground = sub;
        // KPI 3: KHÔNG hiện "giá trị tồn kho" ở đâu (quyết 2).
        Kpi3Value.Text = k is null ? "—" : k.BelowLevelCount.ToString();
        if (k is null) { Kpi3Sub.Text = "Không tải được dữ liệu."; Kpi3Sub.Foreground = sub; }
        else if (k.BelowLevelCount == 0) { Kpi3Sub.Text = "✓ Tồn kho an toàn"; Kpi3Sub.Foreground = green; }
        else
        {
            var parts = new List<string>();
            if (k.OutOfStock > 0) parts.Add($"{k.OutOfStock} mã Hết hàng");
            if (k.Critical > 0) parts.Add($"{k.Critical} mã Nguy cấp");
            if (k.Low > 0) parts.Add($"{k.Low} mã Tồn thấp");
            Kpi3Sub.Text = string.Join(" · ", parts);
            Kpi3Sub.Foreground = red;
        }
        // KPI 4: trung bình % tiến độ theo dự án (cùng công thức BĐ5 — xem DashboardService).
        Kpi4Value.Text = k is null ? "—" : k.AvgProgress is null ? "—" : $"{k.AvgProgress}%";
        if (k is null) { Kpi4Sub.Text = "Không tải được dữ liệu."; Kpi4Sub.Foreground = sub; }
        else if (k.AvgProgress is null) { Kpi4Sub.Text = "Chưa có dự án"; Kpi4Sub.Foreground = sub; }
        else if (k.OverdueCount > 0) { Kpi4Sub.Text = $"{k.OverdueCount} việc quá hạn"; Kpi4Sub.Foreground = red; }
        else { Kpi4Sub.Text = "Không có việc quá hạn"; Kpi4Sub.Foreground = green; }
    }

    private void RenderLogs()
    {
        LogPanel.Children.Clear();
        var rows = _logRows;
        // T7: tải nhật ký lỗi (cùng lần tải với KPI) → hiện lỗi thật trong khối; nút Thử lại
        // ở thẻ lỗi KPI tải lại cả màn, không cần nút riêng trong khối này.
        LogError.Visibility = _kpiError is null ? Visibility.Collapsed : Visibility.Visible;
        if (_kpiError is not null) LogError.Text = $"Không tải được nhật ký nhắc: {_kpiError}";
        LogEmpty.Visibility = _kpiError is null && rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        var i = 0;
        foreach (var row in rows)
        {
            var state = row.MessageState == ZaloMessageState.Sent ? "✓ Đã gửi bằng Zalo" : "Đã soạn";
            var tb = new TextBlock
            {
                Text = $"{row.CreatedAtUtc.ToLocalTime():HH:mm dd/MM} — {row.GroupName} · {ReminderLogKindNames.NameOf(row.Kind)} · {row.Summary} · {state}",
                FontSize = 13,
                Foreground = (SolidColorBrush)Application.Current.Resources["TextMain"],
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8),
            };
            // Dòng bấm được như dòng BĐ4/BĐ5: focus bàn phím, TabIndex 30+, Enter/Space mở S16.
            var border = new Border
            {
                Child = tb,
                Cursor = Cursors.Hand,
                ToolTip = "Bấm để mở nhóm trong Zalo Hub",
                Background = Brushes.Transparent,
                Focusable = true,
                FocusVisualStyle = (Style)Application.Current.Resources["PurpleFocusVisual"]
            };
            KeyboardNavigation.SetTabIndex(border, 30 + i);
            var groupId = row.GroupId;
            border.MouseLeftButtonUp += (_, _) => AppState.Main.ShowZaloHub(groupId);
            border.KeyDown += (_, e) =>
            {
                if (IsActivationKey(e)) { AppState.Main.ShowZaloHub(groupId); e.Handled = true; }
            };
            LogPanel.Children.Add(border);
            i++;
        }
    }

    private void OpenZaloHub_Click(object sender, RoutedEventArgs e) => AppState.Main.ShowZaloHub();

    // T7: nút "Thử lại" trong thẻ lỗi KPI tải lại cả màn (cả 6 biểu đồ + KPI + nhật ký).
    private void KpiRetry_Click(object sender, RoutedEventArgs e) => Refresh();

    // ---------- Trạng thái thẻ (V1.2-5): lỗi / trống toàn DB / lọc ra 0 / có dữ liệu ----------
    private void SetCardState(StackPanel panel, TextBlock text, Button retry, FrameworkElement? content,
        string? message, bool showRetry)
    {
        if (message is null)
        {
            panel.Visibility = Visibility.Collapsed;
            if (content is not null) content.Visibility = Visibility.Visible;
            return;
        }
        text.Text = message;
        retry.Visibility = showRetry ? Visibility.Visible : Visibility.Collapsed;
        panel.Visibility = Visibility.Visible;
        if (content is not null) content.Visibility = Visibility.Collapsed;
    }

    private string? CardMessage(bool hasRows)
    {
        if (_loadFailed) return "Không tải được dữ liệu — Thử lại";
        if (_data is { IsEmpty: true }) return "Chưa có việc nào để thống kê.";
        // V2-15 T6 (§C S7): từng biểu đồ trống → đúng câu này, 13px TextSub (XAML),
        // không để khung trống.
        if (!hasRows) return "Không có dữ liệu trong khoảng đã chọn.";
        return null;
    }

    // ---------- BĐ1: Việc mở theo trạng thái (cột ngang, giảm dần, số + %) ----------
    private void RenderChart1(DashboardData? d)
    {
        _statusRows = d?.ByStatus.OrderByDescending(s => s.Count).ToList() ?? new();
        var msg = CardMessage(_statusRows.Count > 0);
        SetCardState(StatePanel1, State1, Retry1, Plot1, msg, _loadFailed);
        // M-4: dòng tóm tắt dưới tiêu đề — số chính ngay dưới câu hỏi; trống/lỗi thì xóa.
        // "Mở" chỉ tính việc chưa hoàn thành (Mới/Đang làm/Chờ nghiệm thu) — ByStatus
        // có đủ 4 dòng kể cả Hoàn thành nên KHÔNG cộng tổng 4 dòng (sẽ tính cả việc
        // đã xong — lỗi này test CI bắt được ở run 2.0.1 #26). _statusRows đã xếp giảm
        // dần theo Count nên dòng mở đầu tiên sau khi lọc là "nhiều nhất".
        var openRows = _statusRows.Where(s => s.Status != WorkTaskStatus.HoanThanh).ToList();
        var topOpen = openRows.FirstOrDefault();
        Summary1.Text = msg is null && topOpen is not null && openRows.Sum(s => s.Count) > 0
            ? $"Mở {openRows.Sum(s => s.Count)} việc — nhiều nhất {TaskStatusNames.NameOf(topOpen.Status)} ({topOpen.Count})"
            : "";
        if (msg is not null) { Plot1.Model = null; _model1 = null; return; }
        // M-2: nhãn danh mục chỉ còn tên — số + % đã hiện ngoài cột bằng LabelFormatString.
        _model1 = BuildBarModel(_statusRows.Select(s => s.Count).ToList(),
            _statusRows.Select(s => TaskStatusNames.NameOf(s.Status)).ToList(),
            Cyan, forPrint: false);
        Plot1.Model = _model1;
    }

    // ---------- BĐ2: Quá hạn theo người (cột ngang, cột quá hạn đỏ) ----------
    private void RenderChart2(DashboardData? d)
    {
        _overdueRows = d?.OverdueByPerson.OrderByDescending(p => p.Count).ToList() ?? new();
        var msg = CardMessage(_overdueRows.Count > 0);
        SetCardState(StatePanel2, State2, Retry2, Plot2, msg, _loadFailed);
        Summary2.Text = msg is null && _overdueRows.Count > 0
            ? $"Quá hạn {_overdueRows.Sum(p => p.Count)} việc — nhiều nhất {_overdueRows[0].UserName} ({_overdueRows[0].Count})"
            : "";
        if (msg is not null) { Plot2.Model = null; _model2 = null; return; }
        _model2 = BuildBarModel(_overdueRows.Select(p => p.Count).ToList(),
            _overdueRows.Select(p => p.UserName).ToList(),
            Red, forPrint: false);
        Plot2.Model = _model2;
    }

    // ---------- BĐ3: Hoàn thành mỗi tuần (cột đứng, 8 tuần gần nhất) ----------
    private void RenderChart3(DashboardData? d)
    {
        _weekRows = d?.CompletedByWeek.OrderBy(w => w.WeekStart).ToList() ?? new();
        // Tuần 0 việc hoàn thành vẫn hiện cột 0 (thiết kế V1.2-2) — chỉ thiếu hẳn danh sách
        // tuần mới là "không có dữ liệu".
        var msg = CardMessage(_weekRows.Count > 0);
        SetCardState(StatePanel3, State3, Retry3, Plot3, msg, _loadFailed);
        Summary3.Text = msg is null && _weekRows.Count > 0
            ? $"Xong {_weekRows.Sum(w => w.Count)} việc trong {_weekRows.Count} tuần — tuần cao nhất {_weekRows.Max(w => w.Count)} ({_weekRows.OrderByDescending(w => w.Count).First().WeekStart:dd/MM})"
            : "";
        if (msg is not null) { Plot3.Model = null; _model3 = null; return; }
        _model3 = BuildColumnModel(_weekRows.Select(w => w.Count).ToList(),
            _weekRows.Select(w => w.WeekStart.ToString("dd/MM")).ToList(), forPrint: false);
        Plot3.Model = _model3;
    }

    // ---------- BĐ4: Việc chờ nghiệm thu — số lớn + tối đa 5 dòng (không phải biểu đồ) ----------
    private void RenderChart4(DashboardData? d)
    {
        var rows = d?.WaitingTop ?? new();
        var msg = CardMessage(d is not null && d.WaitingTotal > 0);
        WaitingPanel.Visibility = msg is null ? Visibility.Visible : Visibility.Collapsed;
        SetCardState(StatePanel4, State4, Retry4, null, msg, _loadFailed);
        if (msg is not null) { WaitingPanel.Children.Clear(); Summary4.Text = ""; return; }
        WaitingPanel.Children.Clear();
        WaitingPanel.Children.Add(new TextBlock
        {
            Text = d!.WaitingTotal.ToString(),
            FontSize = 36,
            FontWeight = FontWeights.Bold,
            Foreground = (SolidColorBrush)Application.Current.Resources["YellowText"],
            Margin = new Thickness(0, 0, 0, 4)
        });
        WaitingPanel.Children.Add(new TextBlock
        {
            Text = "việc đang chờ nghiệm thu",
            FontSize = 13,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            Margin = new Thickness(0, 0, 0, 8)
        });
        // M-4: tóm tắt — chờ lâu nhất bao nhiêu ngày (số việc đã có ở số lớn phía trên).
        Summary4.Text = rows.Count > 0
            ? $"Chờ lâu nhất {rows.Max(w => w.DaysWaiting)} ngày"
            : "";
        var rowIndex = 0;
        foreach (var w in rows.Take(5))
        {
            var waitText = new TextBlock
            {
                // M-1: mốc "quá 3 ngày" thêm chữ, không chỉ khác màu (giữ màu vàng).
                Text = w.TooLong
                    ? $"chờ {w.DaysWaiting} ngày — quá 3 ngày"
                    : $"chờ {w.DaysWaiting} ngày",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = w.TooLong
                    ? (SolidColorBrush)Application.Current.Resources["YellowText"]
                    : (SolidColorBrush)Application.Current.Resources["TextSub"]
            };
            var line = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
            line.Children.Add(new TextBlock { Text = w.Title, FontSize = 14, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
            var sub = new DockPanel { LastChildFill = true };
            sub.Children.Add(waitText);
            DockPanel.SetDock(waitText, Dock.Right);
            sub.Children.Add(new TextBlock { Text = w.ProjectName, FontSize = 13, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
            line.Children.Add(sub);
            var row = new Border
            {
                Child = line,
                Cursor = Cursors.Hand,
                ToolTip = "Bấm để xem chi tiết",
                Background = Brushes.Transparent,
                // H-2: dòng nhận focus bàn phím — TabIndex 17–21, theo thứ tự đọc sau thẻ BĐ4
                // (V2-15 T6: dời từ 14–18 vì KPI nay chiếm 9–12, Card1–Card4 chiếm 13–16).
                // (Border không có thuộc tính TabIndex riêng — dùng attached property.)
                Focusable = true,
                FocusVisualStyle = (Style)Application.Current.Resources["PurpleFocusVisual"]
            };
            KeyboardNavigation.SetTabIndex(row, 17 + rowIndex);
            var taskId = w.TaskId;
            row.MouseLeftButtonUp += (_, _) => DrillDownWaiting(taskId);
            row.KeyDown += (_, e) =>
            {
                if (IsActivationKey(e)) { DrillDownWaiting(taskId); e.Handled = true; }
            };
            WaitingPanel.Children.Add(row);
            rowIndex++;
        }
    }

    // ---------- BĐ5: Tiến độ theo dự án — thanh tiến độ ngang cyan + % + số quá hạn đỏ ----------
    private void RenderChart5(DashboardData? d)
    {
        var rows = d?.ByProject ?? new();
        var msg = CardMessage(rows.Count > 0);
        ProjectPanel.Visibility = msg is null ? Visibility.Visible : Visibility.Collapsed;
        SetCardState(StatePanel5, State5, Retry5, null, msg, _loadFailed);
        if (msg is not null) { ProjectPanel.Children.Clear(); Summary5.Text = ""; return; }
        ProjectPanel.Children.Clear();
        // M-4: tóm tắt — tiến độ trung bình + số dự án có việc quá hạn.
        Summary5.Text = rows.Count > 0
            ? $"Tiến độ trung bình {(int)Math.Round(rows.Average(p => p.Percent))}% — {rows.Count(p => p.OverdueCount > 0)} dự án có việc quá hạn"
            : "";
        var rowIndex = 0;
        foreach (var p in rows)
        {
            var head = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 4) };
            var pct = new TextBlock { FontSize = 14, FontWeight = FontWeights.Bold };
            pct.Inlines.Add(new Run($"{p.Percent}%"));
            if (p.HasBaseline && p.PlannedPercent is not null)
                pct.Inlines.Add(new Run($" · KH {p.PlannedPercent}%")
                { Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], FontSize = 13, FontWeight = FontWeights.Normal });
            if (p.OverdueCount > 0)
                pct.Inlines.Add(new Run($" · Quá hạn {p.OverdueCount}")
                // H-1: chữ đỏ dùng RedText #F87171 (5,74:1 trên nền thẻ); Red #EF4444
                // chỉ còn dùng cho tô cột BĐ2 (4,22:1 làm chữ thì dưới chuẩn 4,5:1).
                { Foreground = (SolidColorBrush)Application.Current.Resources["RedText"] });
            DockPanel.SetDock(pct, Dock.Right);
            head.Children.Add(pct);
            var name = new TextBlock { FontSize = 14, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap };
            name.Inlines.Add(new Run(p.ProjectName));
            // V2-15 T9 (§D2): cờ "Trễ" khi thực tế thấp hơn kế hoạch trên 10pp.
            if (p.Flag == GanttFlag.Late)
                name.Inlines.Add(new Run(" · Trễ")
                { Foreground = (SolidColorBrush)Application.Current.Resources["RedText"] });
            head.Children.Add(name);
            var line = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            line.Children.Add(head);
            if (p.HasBaseline && p.PlannedPercent is not null)
            {
                // V2-15 T9 (§D2): 2 thanh/dự án — kế hoạch (xám, viền 1px) trên,
                // thực tế (cyan) dưới.
                line.Children.Add(new ProgressBar
                {
                    Height = 10,
                    Value = p.PlannedPercent.Value,
                    Maximum = 100,
                    Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                    Background = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                    BorderBrush = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                    BorderThickness = new Thickness(1),
                    Margin = new Thickness(0, 0, 0, 4)
                });
                line.Children.Add(new ProgressBar
                {
                    Height = 10,
                    Value = p.Percent,
                    Maximum = 100,
                    Foreground = (SolidColorBrush)Application.Current.Resources["Cyan"],
                    Background = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                    BorderThickness = new Thickness(0)
                });
            }
            else
            {
                line.Children.Add(new ProgressBar
                {
                    Height = 10,
                    Value = p.Percent,
                    Maximum = 100,
                    Foreground = (SolidColorBrush)Application.Current.Resources["Cyan"],
                    Background = (SolidColorBrush)Application.Current.Resources["CardBorder"],
                    BorderThickness = new Thickness(0)
                });
                line.Children.Add(new TextBlock { Text = "Chưa chốt kế hoạch.", FontSize = 13, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 4, 0, 0) });
            }
            var row = new Border
            {
                Child = line,
                Cursor = Cursors.Hand,
                ToolTip = "Bấm để xem chi tiết",
                Background = Brushes.Transparent,
                // H-2: dòng nhận focus bàn phím — TabIndex 23–27, theo thứ tự đọc sau thẻ BĐ5
                // (V2-15 T6: dời từ 20–24 vì KPI nay chiếm 9–12, Card1–Card5 chiếm 13–22).
                Focusable = true,
                FocusVisualStyle = (Style)Application.Current.Resources["PurpleFocusVisual"]
            };
            KeyboardNavigation.SetTabIndex(row, 23 + rowIndex);
            var projectId = p.ProjectId;
            row.MouseLeftButtonUp += (_, _) => DrillDownProject(projectId);
            row.KeyDown += (_, e) =>
            {
                if (IsActivationKey(e)) { DrillDownProject(projectId); e.Handled = true; }
            };
            ProjectPanel.Children.Add(row);
            rowIndex++;
        }
        // V2-15 T9 (§D2): chú giải dưới biểu đồ — kế hoạch xám, thực tế cyan.
        if (rows.Count > 0)
        {
            var legend = new TextBlock { FontSize = 13, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 4, 0, 0) };
            legend.Inlines.Add(new Run("■ ") { Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
            legend.Inlines.Add(new Run("Kế hoạch  "));
            legend.Inlines.Add(new Run("■ ") { Foreground = (SolidColorBrush)Application.Current.Resources["Cyan"] });
            legend.Inlines.Add(new Run("Thực tế"));
            ProjectPanel.Children.Add(legend);
        }
    }

    // ---------- BĐ6: Vật tư báo thiếu (cột ngang, tối đa 5 hàng) ----------
    private void RenderChart6(DashboardData? d)
    {
        _shortageRows = d?.Shortages.Take(5).ToList() ?? new();
        var msg = CardMessage(_shortageRows.Count > 0);
        SetCardState(StatePanel6, State6, Retry6, Plot6, msg, _loadFailed);
        Summary6.Text = d is null ? "" : $"Đề xuất {d.MaterialProposed} · Đã duyệt {d.MaterialApproved} · Thiếu {d.MaterialShortage}";
        if (msg is not null) { Plot6.Model = null; _model6 = null; return; }
        _model6 = BuildBarModel(_shortageRows.Select(s => s.Count).ToList(),
            _shortageRows.Select(s => s.Name).ToList(),
            Cyan, forPrint: false);
        Plot6.Model = _model6;
    }

    // ---------- Xây PlotModel: cột ngang / cột đứng, màu chuẩn app ----------
    // OxyPlot 2.2 không có ColumnSeries riêng — BarSeries vẽ cột đứng khi trục danh mục
    // nằm ngang (Bottom), cột ngang khi trục danh mục nằm dọc (Left).
    // CategoryAxis.Labels chỉ đọc (get-only) nên nạp nhãn bằng Add, không gán danh sách.
    // M-2: nhãn trục 13px (12px dưới mức tối thiểu desktop) — áp cho cả trục danh mục
    // lẫn trục số, cả cột ngang lẫn cột đứng, cả màn hình lẫn bản in.
    private static CategoryAxis MakeCategoryAxis(AxisPosition position, List<string> labels, OxyColor text, OxyColor grid)
    {
        var axis = new CategoryAxis
        {
            Position = position,
            TextColor = text,
            FontSize = 13,
            TicklineColor = grid,
            AxislineColor = grid,
            GapWidth = 0.5
        };
        foreach (var l in labels) axis.Labels.Add(l);
        return axis;
    }

    private static PlotModel BuildBarModel(List<int> values, List<string> labels, OxyColor fill, bool forPrint)
    {
        var text = forPrint ? OxyColors.Black : AxisTextColor();
        var grid = forPrint ? OxyColor.FromRgb(0xDD, 0xDD, 0xDD) : GridLine;
        var model = new PlotModel
        {
            Background = forPrint ? OxyColors.White : OxyColors.Transparent,
            PlotAreaBackground = forPrint ? OxyColors.White : OxyColors.Transparent,
            TextColor = text
        };
        model.Axes.Add(MakeCategoryAxis(AxisPosition.Left, labels, text, grid));
        model.Axes.Add(new LinearAxis
        {
            Position = AxisPosition.Bottom,
            Minimum = 0,
            AbsoluteMinimum = 0,
            MinimumPadding = 0,
            TextColor = text,
            FontSize = 13,
            TicklineColor = grid,
            AxislineColor = grid,
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = grid
        });
        model.Series.Add(new BarSeries
        {
            ItemsSource = values.Select(v => new BarItem { Value = v }).ToList(),
            FillColor = fill,
            LabelPlacement = LabelPlacement.Outside,
            LabelFormatString = "{0}"
        });
        return model;
    }

    private static PlotModel BuildColumnModel(List<int> values, List<string> labels, bool forPrint)
    {
        var text = forPrint ? OxyColors.Black : AxisTextColor();
        var grid = forPrint ? OxyColor.FromRgb(0xDD, 0xDD, 0xDD) : GridLine;
        var model = new PlotModel
        {
            Background = forPrint ? OxyColors.White : OxyColors.Transparent,
            PlotAreaBackground = forPrint ? OxyColors.White : OxyColors.Transparent,
            TextColor = text
        };
        model.Axes.Add(MakeCategoryAxis(AxisPosition.Bottom, labels, text, grid));
        model.Axes.Add(new LinearAxis
        {
            Position = AxisPosition.Left,
            Minimum = 0,
            AbsoluteMinimum = 0,
            MinimumPadding = 0,
            TextColor = text,
            FontSize = 13,
            TicklineColor = grid,
            AxislineColor = grid,
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = grid
        });
        model.Series.Add(new BarSeries
        {
            ItemsSource = values.Select(v => new BarItem { Value = v }).ToList(),
            FillColor = Cyan,
            LabelPlacement = LabelPlacement.Outside,
            LabelFormatString = "{0}"
        });
        return model;
    }

    // ---------- Drill-down: bấm 1 cột/hàng → sang màn đã lọc sẵn, không sửa tại chỗ ----------
    private void Plot_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not PlotView plot || _data is null || _loadFailed) return;
        var pos = e.GetPosition(plot);
        // HitTest trên series trả về Index = chỉ số hàng/cột vừa bấm (đúng cả khi trục đảo thứ tự).
        var args = new HitTestArguments(new ScreenPoint(pos.X, pos.Y), 10);
        switch (plot.Name)
        {
            case "Plot1":
                {
                    var hit = _model1?.Series.OfType<BarSeries>().FirstOrDefault()?.HitTest(args);
                    if (hit is null) return;
                    DrillDownStatus((int)Math.Round(hit.Index));
                    break;
                }
            case "Plot2":
                {
                    var hit = _model2?.Series.OfType<BarSeries>().FirstOrDefault()?.HitTest(args);
                    if (hit is null) return;
                    DrillDownOverdue((int)Math.Round(hit.Index));
                    break;
                }
            case "Plot3":
                {
                    var hit = _model3?.Series.OfType<BarSeries>().FirstOrDefault()?.HitTest(args);
                    if (hit is null) return;
                    DrillDownWeek((int)Math.Round(hit.Index));
                    break;
                }
            case "Plot6":
                {
                    var hit = _model6?.Series.OfType<BarSeries>().FirstOrDefault()?.HitTest(args);
                    if (hit is null) return;
                    DrillDownShortage((int)Math.Round(hit.Index));
                    break;
                }
        }
    }

    // Mỗi hàm drill-down dùng chung cho chuột (Plot_Click / dòng) và bàn phím (Card_KeyDown).
    private void DrillDownStatus(int index)
    {
        if (index < 0 || index >= _statusRows.Count) return;
        AppState.Main.ShowList(ApplyScope(new TaskFilter { Status = _statusRows[index].Status }));
    }

    private void DrillDownOverdue(int index)
    {
        if (index < 0 || index >= _overdueRows.Count) return;
        AppState.Main.ShowList(ApplyScope(new TaskFilter
        {
            Overdue = true,
            AssigneeId = _overdueRows[index].UserId
        }));
    }

    private void DrillDownWeek(int index)
    {
        if (index < 0 || index >= _weekRows.Count) return;
        var week = _weekRows[index];
        AppState.Main.ShowList(ApplyScope(new TaskFilter
        {
            Status = WorkTaskStatus.HoanThanh,
            CompletedFrom = week.WeekStart,
            CompletedTo = week.WeekStart.AddDays(6)
        }));
    }

    private void DrillDownShortage(int index)
    {
        if (index < 0 || index >= _shortageRows.Count) return;
        // V1.3-6: BĐ6 đổi đích drill-down — bấm 1 hàng vật tư → S8 Kho đã lọc vật tư đó
        // (trước đây → S3). Đường sang S3 vẫn còn ở dòng tóm tắt trên Web.
        AppState.Main.ShowInventory(_shortageRows[index].Name);
    }

    private void DrillDownWaiting(long taskId) => AppState.Main.Show("Detail", taskId);

    private void DrillDownProject(long projectId) => AppState.Main.Show("Projects", null, projectId);

    // ---------- H-2: drill-down bằng bàn phím — Enter/Space trên thẻ/dòng ----------
    private static bool IsActivationKey(KeyEventArgs e) => e.Key == Key.Return || e.Key == Key.Space;

    private void Card_KeyDown(object sender, KeyEventArgs e)
    {
        if (!IsActivationKey(e)) return;
        if (sender is not Border card) return;
        DrillDownCard(card.Name);
        e.Handled = true;
    }

    /// <summary>Drill-down cấp thẻ (không có vị trí bấm nên không HitTest hàng):
    /// vào đích chung của cả thẻ, đã lọc đúng phạm vi của biểu đồ đó.
    /// BĐ1 không có bộ lọc "việc mở" riêng nên vào nhóm lớn nhất (hàng đầu tiên,
    /// đã sắp giảm dần) — giống như bấm vào cột đầu tiên của biểu đồ.</summary>
    public void DrillDownCard(string cardName)
    {
        // T6: thẻ KPI drill-down không phụ thuộc dữ liệu 6 biểu đồ (kể cả khi GetDashboard lỗi).
        switch (cardName)
        {
            case "KpiCard1": AppState.Main.Show("Contracts"); return;
            case "KpiCard2": AppState.Main.ShowZaloHub(); return;
            case "KpiCard3": AppState.Main.ShowInventory(); return;
            case "KpiCard4": AppState.Main.Show("Projects"); return;
        }
        if (_data is null || _loadFailed) return;
        switch (cardName)
        {
            case "Card1": DrillDownStatus(0); break;
            case "Card2":
                AppState.Main.ShowList(ApplyScope(new TaskFilter { Overdue = true }));
                break;
            case "Card3":
                if (_weekRows.Count == 0) return;
                AppState.Main.ShowList(ApplyScope(new TaskFilter
                {
                    Status = WorkTaskStatus.HoanThanh,
                    CompletedFrom = _weekRows[0].WeekStart,
                    CompletedTo = _weekRows[^1].WeekStart.AddDays(6)
                }));
                break;
            case "Card4":
                AppState.Main.ShowList(ApplyScope(new TaskFilter { WaitingApproval = true }));
                break;
            case "Card5": AppState.Main.Show("Projects"); break;
            case "Card6": AppState.Main.ShowInventory(); break;
        }
    }

    // ---------- M-6: trạng thái nhấn của thẻ (Border không có IsPressed; CaptureMouse
    // sẽ đổi đích của MouseUp và làm hỏng Plot_Click nên không dùng capture) ----------
    private void Card_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border card) return;
        card.Background = (Brush)Application.Current.Resources["AppBg"];
        card.BorderBrush = PressedBorderBrush;
    }

    private void Card_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border card) return;
        card.ClearValue(Border.BackgroundProperty);
        card.ClearValue(Border.BorderBrushProperty);
    }

    private void Card_MouseLeave(object sender, MouseEventArgs e)
    {
        if (sender is not Border card) return;
        card.ClearValue(Border.BackgroundProperty);
        card.ClearValue(Border.BorderBrushProperty);
    }

    // ---------- T6: bấm thẻ KPI thì drill-down (khác thẻ biểu đồ: drill-down qua Plot_Click).
    private void KpiCard_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border card) return;
        card.ClearValue(Border.BackgroundProperty);
        card.ClearValue(Border.BorderBrushProperty);
        DrillDownCard(card.Name);
    }

    // ---------- M-3: breakpoint responsive — dưới ~900px lưới 2 cột → 1 cột, 6 thẻ xếp dọc,
    // giữ thứ tự BĐ1–BĐ6 và đủ chức năng. Gọi từ SizeChanged + gọi trực tiếp khi test. ----------
    public void ApplyResponsiveLayout(double width)
    {
        var narrow = width > 0 && width < 900;
        // Hàng KPI (T6): rộng 4 cột × 1 hàng, hẹp 2 cột × 2 hàng (cùng breakpoint 900px).
        KpiGrid.ColumnDefinitions.Clear();
        KpiGrid.RowDefinitions.Clear();
        if (narrow)
        {
            for (var i = 0; i < 2; i++)
                KpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (var i = 0; i < 2; i++)
                KpiGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(110) });
        }
        else
        {
            for (var i = 0; i < 4; i++)
                KpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            KpiGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(110) });
        }
        var kpiCards = new[] { KpiCard1, KpiCard2, KpiCard3, KpiCard4 };
        for (var i = 0; i < kpiCards.Length; i++)
        {
            Grid.SetRow(kpiCards[i], narrow ? i / 2 : 0);
            Grid.SetColumn(kpiCards[i], narrow ? i % 2 : i);
        }
        ChartGrid.ColumnDefinitions.Clear();
        ChartGrid.RowDefinitions.Clear();
        if (narrow)
        {
            ChartGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (var i = 0; i < 6; i++)
                ChartGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(260) });
        }
        else
        {
            for (var i = 0; i < 2; i++)
                ChartGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (var i = 0; i < 3; i++)
                ChartGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(260) });
        }
        var cards = new[] { Card1, Card2, Card3, Card4, Card5, Card6 };
        for (var i = 0; i < cards.Length; i++)
        {
            Grid.SetRow(cards[i], narrow ? i : i / 2);
            Grid.SetColumn(cards[i], narrow ? 0 : i % 2);
        }
    }

    /// <summary>Drill-down S1 giữ đúng phạm vi: user không phải Quản lý chỉ thấy việc mình tham gia.</summary>
    private static TaskFilter ApplyScope(TaskFilter f)
    {
        if (AppState.Tasks.CurrentUser.Role != Role.QuanLy)
            f.VisibleToUserId = AppState.Tasks.CurrentUser.Id;
        return f;
    }

    // ---------- Hàng lọc ----------
    // V2-15 T6: sender nullable (object?) để gán được cho SelectionChangedEventHandler
    // (CS8622: EventHandler<T> khai sender object?) khi móc trong code thay vì XAML.
    private void Filter_Changed(object? sender, RoutedEventArgs e)
    {
        if (_reloading) return;
        if (IsLoaded) Refresh();
    }

    private void Range_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_reloading) return;
        var custom = (RangeFilter.SelectedItem as ComboBoxItem)?.Tag as DashboardDateRange? == DashboardDateRange.Custom;
        FromWrap.Visibility = custom ? Visibility.Visible : Visibility.Collapsed;
        ToWrap.Visibility = custom ? Visibility.Visible : Visibility.Collapsed;
        if (IsLoaded) Refresh();
    }

    private void ClearFilter_Click(object sender, RoutedEventArgs e)
    {
        _reloading = true;
        ProjectFilter.SelectedIndex = 0;
        UserFilter.SelectedIndex = 0;
        RangeFilter.SelectedIndex = 1;
        FromPicker.SelectedDate = null;
        ToPicker.SelectedDate = null;
        FromWrap.Visibility = Visibility.Collapsed;
        ToWrap.Visibility = Visibility.Collapsed;
        _reloading = false;
        Refresh();
    }

    private void Retry_Click(object sender, RoutedEventArgs e) => Refresh(); // Tải lại cả màn (xem ghi chú đầu file).

    // F7 (việc 104): chưa có dự án → mở S4 (nơi đã có "+ Tạo dự án"); đã có dự án
    // nhưng chưa có việc → mở form tạo việc (lúc này form hoàn thành được vì đã có dự án).
    private void CreateFirst_Click(object sender, RoutedEventArgs e)
    {
        if (_data is { IsEmpty: true, HasProjects: false }) AppState.Main.Show("Projects");
        else AppState.Main.Show("Edit");
    }

    // ---------- VIỆC 4: Xuất báo cáo (in/PDF) ----------
    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        if (_exporting) return;
        var d = _data;
        if (d is null || _loadFailed)
        {
            MessageBox.Show("Chưa có dữ liệu để xuất báo cáo — bấm “Thử lại” trong thẻ rồi thử lại.",
                "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        _exporting = true;
        _exportCancelled = false;
        var prevCancel = AppState.Main.OnProgressCancel;
        AppState.Main.OnProgressCancel = () => _exportCancelled = true;
        try
        {
            var doc = BuildReportDocument(d);
            // Render ảnh 6 biểu đồ (BĐ4/BĐ5 không phải biểu đồ vẽ → chỉ bảng số liệu).
            var charts = new (string Title, PlotModel? Model, string[][] Rows, string[] Headers)[]
            {
                ("1. Việc mở theo trạng thái", _model1, _statusRows.Select(s => new[] { TaskStatusNames.NameOf(s.Status), s.Count.ToString(), $"{s.Percent}%" }).ToArray(), new[] { "Trạng thái", "Số việc", "Tỉ lệ" }),
                ("2. Quá hạn theo người", _model2, _overdueRows.Select(p => new[] { p.UserName, p.Count.ToString() }).ToArray(), new[] { "Người làm", "Số việc quá hạn" }),
                ("3. Hoàn thành mỗi tuần", _model3, _weekRows.Select(w => new[] { $"Tuần từ {w.WeekStart:dd/MM/yyyy}", w.Count.ToString() }).ToArray(), new[] { "Tuần", "Số việc hoàn thành" }),
                ("4. Việc chờ nghiệm thu", null, d.WaitingTop.Take(5).Select(w => new[] { w.Title, w.ProjectName, $"{w.DaysWaiting} ngày" }).ToArray(), new[] { "Việc", "Dự án", "Chờ" }),
                ("5. Tiến độ theo dự án", null, d.ByProject.Select(p => new[] { p.ProjectName, $"{p.Percent}%", p.PlannedPercent is null ? "Chưa chốt" : $"{p.PlannedPercent}%", p.OverdueCount.ToString() }).ToArray(), new[] { "Dự án", "Thực tế", "Kế hoạch", "Quá hạn" }),
                ("6. Vật tư báo thiếu", _model6, _shortageRows.Select(s => new[] { s.Name, s.Count.ToString() }).ToArray(), new[] { "Vật tư", "Số đề xuất thiếu" }),
            };
            for (var i = 0; i < charts.Length; i++)
            {
                var pct = (i + 1) * 100 / charts.Length;
                AppState.Main.ShowProgress(true, $"Đang xuất báo cáo… {pct}%", pct);
                await Task.Delay(10); // Nhường dispatcher để thanh tiến độ vẽ lại; kiểm tra hủy sau mỗi biểu đồ.
                if (_exportCancelled) return;
                var (title, model, rows, headers) = charts[i];
                doc.Blocks.Add(new Paragraph(new Run(title)) { FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 16, 0, 4) });
                if (model is not null)
                {
                    var printModel = RebuildForPrint(title);
                    var exporter = new PngExporter { Width = 900, Height = 300, Resolution = 96 };
                    var bitmap = exporter.ExportToBitmap(printModel);
                    doc.Blocks.Add(new BlockUIContainer(new System.Windows.Controls.Image
                    {
                        Source = bitmap,
                        Width = 640,
                        Stretch = Stretch.Uniform,
                        Margin = new Thickness(0, 4, 0, 4)
                    }));
                }
                if (i == 3)
                    doc.Blocks.Add(new Paragraph(new Run($"Tổng việc chờ nghiệm thu: {d.WaitingTotal}")) { FontSize = 14 });
                if (i == 5)
                    doc.Blocks.Add(new Paragraph(new Run($"Đề xuất {d.MaterialProposed} · Đã duyệt {d.MaterialApproved} · Thiếu {d.MaterialShortage}")) { FontSize = 14 });
                AddTable(doc, headers, rows);
            }
            if (_exportCancelled) return;
            AppState.Main.ShowProgress(false);
            var dlg = new PrintDialog();
            if (dlg.ShowDialog() != true) return;
            dlg.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, "Báo cáo Dashboard — Task Tracker Pro");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Không xuất được báo cáo: " + ex.Message,
                "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            AppState.Main.ShowProgress(false);
            AppState.Main.OnProgressCancel = prevCancel;
            _exporting = false;
        }
    }

    private FlowDocument BuildReportDocument(DashboardData d)
    {
        var doc = new FlowDocument
        {
            Background = Brushes.White,
            Foreground = Brushes.Black,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 14,
            PagePadding = new Thickness(48),
        };
        doc.Blocks.Add(new Paragraph(new Run("Báo cáo Dashboard — Task Tracker Pro")) { FontSize = 22, FontWeight = FontWeights.Bold });
        doc.Blocks.Add(new Paragraph(new Run($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}")) { FontSize = 14 });
        doc.Blocks.Add(new Paragraph(new Run(FilterDescription())) { FontSize = 14 });
        if (d.HasActiveSampleBatch)
            doc.Blocks.Add(new Paragraph(new Run("BẢN MẪU — KHÔNG CÓ GIÁ TRỊ THẬT")) { FontSize = 16, FontWeight = FontWeights.Bold });
        return doc;
    }

    private string FilterDescription()
    {
        var project = (ProjectFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tất cả dự án";
        var user = (UserFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tất cả người làm";
        var range = (RangeFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "4 tuần qua";
        var custom = (RangeFilter.SelectedItem as ComboBoxItem)?.Tag as DashboardDateRange? == DashboardDateRange.Custom
            ? $" ({FromPicker.SelectedDate:dd/MM/yyyy} – {ToPicker.SelectedDate:dd/MM/yyyy})" : "";
        return $"Bộ lọc: Dự án: {project} · Người làm: {user} · Khoảng ngày: {range}{custom}";
    }

    /// <summary>Bản in chữ đen nền trắng: dựng lại model với nền trắng/chữ đen từ cùng dữ liệu
    /// (không đổi model đang hiển thị trên màn hình tối).</summary>
    private PlotModel RebuildForPrint(string title)
    {
        if (title.StartsWith("1.", StringComparison.Ordinal))
            return BuildBarModel(_statusRows.Select(s => s.Count).ToList(),
                _statusRows.Select(s => TaskStatusNames.NameOf(s.Status)).ToList(), Cyan, forPrint: true);
        if (title.StartsWith("2.", StringComparison.Ordinal))
            return BuildBarModel(_overdueRows.Select(p => p.Count).ToList(),
                _overdueRows.Select(p => p.UserName).ToList(), Red, forPrint: true);
        if (title.StartsWith("3.", StringComparison.Ordinal))
            return BuildColumnModel(_weekRows.Select(w => w.Count).ToList(),
                _weekRows.Select(w => w.WeekStart.ToString("dd/MM")).ToList(), forPrint: true);
        return BuildBarModel(_shortageRows.Select(s => s.Count).ToList(),
            _shortageRows.Select(s => s.Name).ToList(), Cyan, forPrint: true);
    }

    private static void AddTable(FlowDocument doc, string[] headers, string[][] rows)
    {
        var table = new Table { FontSize = 14, Margin = new Thickness(0, 4, 0, 8) };
        for (var c = 0; c < headers.Length; c++)
            table.Columns.Add(new TableColumn());
        var group = new TableRowGroup();
        var headerRow = new TableRow { FontWeight = FontWeights.Bold };
        foreach (var h in headers)
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run(h))));
        group.Rows.Add(headerRow);
        foreach (var row in rows)
        {
            var tr = new TableRow();
            foreach (var cell in row)
                tr.Cells.Add(new TableCell(new Paragraph(new Run(cell))));
            group.Rows.Add(tr);
        }
        if (rows.Length == 0)
        {
            var tr = new TableRow();
            tr.Cells.Add(new TableCell(new Paragraph(new Run("Không có dữ liệu theo bộ lọc hiện tại."))));
            group.Rows.Add(tr);
        }
        table.RowGroups.Add(group);
        doc.Blocks.Add(table);
    }
}
