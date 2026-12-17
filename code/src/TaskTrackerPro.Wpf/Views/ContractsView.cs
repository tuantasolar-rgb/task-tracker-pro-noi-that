using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R16 — S14 Hợp đồng (spec V2.1 §C-S14, kế hoạch §2.15): bảng hợp đồng + chi tiết
/// (lịch thanh toán N đợt + đính kèm + phụ lục + giữ chỗ + nút [Soạn hợp đồng]).
/// Lịch sửa được từng đợt (%, mốc, ngày dự kiến thu); tổng ≠ 100% → chữ đỏ + nút
/// "Đã ký" mờ; đợt cuối gắn mốc "Nghiệm thu", không xóa được; ký yêu cầu ngày ký
/// + ít nhất 1 ảnh/scan; hủy chỉ khi Chưa ký (giải phóng giữ chỗ).
/// Nối vào MainWindow.Show ở R18 (ContractsScreen + ShowContract); tạo HĐ từ báo
/// giá làm ở màn báo giá (nút [Tạo hợp đồng] nối ở R18: MainWindow.OpenQuote →
/// ShowContract mở đúng HĐ vừa tạo).
/// Việc 128 (SPEC-N3): nút "Xem giữ chỗ" mở S8 đã lọc qua callback
/// <paramref name="onViewReservations"/> (mã vật tư — như BomView nhận callback;
/// nối vào MainWindow.ShowInventoryForMaterial thuộc về vòng nối dây).
/// HĐ giữ đúng 1 mã thì gọi callback với mã đó; HĐ giữ nhiều mã (hoặc chưa nối
/// callback) thì vẫn mở hộp liệt kê <see cref="ReservationListWindow"/> để chọn
/// mã trước — hộp chỉ giữ cho trường hợp nhiều mã này.
/// </summary>
public sealed class ContractsView : UserControl
{
    private readonly AppDb _db;
    private readonly Func<User> _currentUser;
    private readonly Action<long>? _onViewReservations;
    private readonly ContractService _svc;
    private readonly ChangeOrderService _coSvc;
    private readonly ListBox _contractList = new() { FontSize = 14, MinHeight = 120 };
    private readonly StackPanel _detailPanel = new();
    private readonly TextBlock _errorText = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };
    private readonly DatePicker _signDatePicker = new() { SelectedDate = DateTime.Today, FontSize = 14 };
    private List<Contract> _contracts = new();
    private long? _selectedId;

    public ContractsView(AppDb db, Func<User> currentUser, Action<long>? onViewReservations = null)
    {
        _db = db;
        _currentUser = currentUser;
        _onViewReservations = onViewReservations;
        _svc = new ContractService(db);
        _coSvc = new ChangeOrderService(db);
        Build();
        Refresh();
    }

    private static string Money(long v) => MoneyFormat.Vnd(v);

    private void Build()
    {
        var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var stack = new StackPanel { Margin = new Thickness(16) };
        root.Content = stack;
        Content = root;

        stack.Children.Add(new TextBlock { Text = "Hợp đồng", FontSize = 22, FontWeight = FontWeights.Bold });
        var desc = new TextBlock
        {
            Text = "Hợp đồng từ báo giá Đã duyệt — lịch thanh toán N đợt, soạn HĐ A4, phụ lục phát sinh, giữ chỗ vật tư.",
            FontSize = 14,
            Margin = new Thickness(0, 4, 0, 12),
        };
        desc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        stack.Children.Add(desc);

        _errorText.Foreground = TaskCard.Brush("RedText", "#DC2626");
        stack.Children.Add(_errorText);

        stack.Children.Add(new TextBlock { Text = "Danh sách hợp đồng", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 6) });
        _contractList.SelectionChanged += (_, _) =>
        {
            _selectedId = _contractList.SelectedIndex >= 0 && _contractList.SelectedIndex < _contracts.Count
                ? _contracts[_contractList.SelectedIndex].Id
                : null;
            RefreshDetail();
        };
        stack.Children.Add(_contractList);
        stack.Children.Add(_detailPanel);
    }

    public void Refresh()
    {
        _errorText.Text = "";
        _contracts = _svc.List();
        var selected = _selectedId;
        _contractList.Items.Clear();
        foreach (var c in _contracts)
            _contractList.Items.Add($"{c.Code} — {c.CustomerName} — {Money(c.TotalValue)} — {ContractStatusNames.NameOf(c.Status)}");
        var index = selected is null ? -1 : _contracts.FindIndex(c => c.Id == selected.Value);
        if (index < 0 && _contracts.Count > 0) index = 0;
        _contractList.SelectedIndex = index;
        _selectedId = index >= 0 ? _contracts[index].Id : null;
        RefreshDetail();
    }

    /// <summary>R18/nối màn — nút [Tạo hợp đồng] ở màn báo giá mở S14 đúng HĐ vừa tạo:
    /// chọn HĐ đó trong danh sách (Refresh giữ lựa chọn đã đặt).</summary>
    public void ShowContract(long contractId)
    {
        _selectedId = contractId;
        Refresh();
    }

    private void RefreshDetail()
    {
        _detailPanel.Children.Clear();
        if (_selectedId is null)
        {
            _detailPanel.Children.Add(new TextBlock
            {
                Text = "Chưa có hợp đồng nào — tạo từ một báo giá đã duyệt.",
                FontSize = 14,
                Margin = new Thickness(0, 12, 0, 0),
            });
            return;
        }

        var contract = _svc.Get(_selectedId.Value);
        if (contract is null) return;
        var user = _currentUser();
        var installments = _svc.ListInstallments(contract.Id);
        var attachments = _svc.ListAttachments(contract.Id);
        var changeOrders = _coSvc.ListByContract(contract.Id);

        _detailPanel.Children.Add(new TextBlock
        {
            Text = $"{contract.Code} — {contract.ProjectName}",
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 16, 0, 4),
        });
        _detailPanel.Children.Add(new TextBlock
        {
            Text = $"Khách hàng: {contract.CustomerName} · Tổng giá trị: {Money(contract.TotalValue)} " +
                $"({NumberToVietnameseWords.Convert(contract.TotalValue)}) · Trạng thái: {ContractStatusNames.NameOf(contract.Status)}" +
                (contract.SignDate is null ? "" : $" · Ngày ký: {contract.SignDate:dd/MM/yyyy}") +
                (contract.Status == ContractStatus.Huy ? $" · Lý do hủy: {contract.CancelReason}" : ""),
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12),
        });

        // ---------- Lịch thanh toán ----------
        _detailPanel.Children.Add(new TextBlock { Text = "Lịch thanh toán", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 6) });
        var totalPercent = installments.Sum(i => i.Percent);
        var totalLine = new TextBlock
        {
            Text = $"Tổng: {totalPercent.ToString("0.##", CultureInfo.InvariantCulture)}% (phải bằng 100% mới ký được)",
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 6),
        };
        if (Math.Abs(totalPercent - 100) > 0.001)
            totalLine.Foreground = TaskCard.Brush("RedText", "#DC2626");
        _detailPanel.Children.Add(totalLine);
        foreach (var inst in installments)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            row.Children.Add(new TextBlock
            {
                Text = $"Đợt {inst.Order + 1}: {inst.Milestone} — {inst.Percent.ToString("0.##", CultureInfo.InvariantCulture)}% " +
                    $"({Money(inst.Amount)}), hạn {inst.DueDate:dd/MM/yyyy}, {InstallmentStatusNames.NameOf(inst.Status)}" +
                    (inst.Status == InstallmentStatus.DaThu ? $" ({inst.PaidAtUtc:dd/MM/yyyy} · {inst.PaymentMethod})" : ""),
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
            });
            if (contract.Status == ContractStatus.ChuaKy && inst.Status == InstallmentStatus.ChuaThu)
            {
                var edit = new Button { Content = "Sửa", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 0) };
                edit.Click += (_, _) => EditInstallment(contract, inst);
                row.Children.Add(edit);
                if (inst.Order != installments.Max(i => i.Order))
                {
                    var remove = new Button { Content = "Xóa", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 0) };
                    remove.Click += (_, _) => Run(() => _svc.RemoveInstallment(user, inst.Id));
                    row.Children.Add(remove);
                }
            }

            if (inst.Status == InstallmentStatus.ChuaThu && contract.Status != ContractStatus.Huy)
            {
                var paid = new Button { Content = "Đã thu tiền", Padding = new Thickness(10, 4, 10, 4) };
                paid.Click += (_, _) => MarkPaid(contract, inst);
                row.Children.Add(paid);
            }

            _detailPanel.Children.Add(row);
        }

        if (contract.Status == ContractStatus.ChuaKy)
        {
            var add = new Button { Content = "+ Thêm đợt", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 0, 12) };
            add.Click += (_, _) => AddInstallment(contract);
            _detailPanel.Children.Add(add);
        }

        // ---------- Đính kèm + ký / hủy ----------
        _detailPanel.Children.Add(new TextBlock
        {
            Text = $"Đính kèm ảnh/scan: {attachments.Count} file (cần ít nhất 1 file để ký)" +
                (attachments.Count == 0 ? "" : " — " + string.Join(", ", attachments.Select(a => a.FileName))),
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 6),
        });
        var attachRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        var attach = new Button { Content = "Thêm đính kèm", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 8, 0) };
        attach.Click += (_, _) => AddAttachment(contract);
        attachRow.Children.Add(attach);
        if (contract.Status == ContractStatus.ChuaKy)
        {
            attachRow.Children.Add(new TextBlock
            {
                Text = "Ngày ký:",
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0),
            });
            // Việc 139 (R16f): _signDatePicker là field dùng chung, sống cùng view —
            // gỡ khỏi cha cũ trước khi thêm vào attachRow mới, nếu không lần
            // RefreshDetail() thứ 2 ném "already the logical child". Giữ nguyên
            // instance nên ngày ký đã chọn không bị reset.
            (_signDatePicker.Parent as Panel)?.Children.Remove(_signDatePicker);
            attachRow.Children.Add(_signDatePicker);
            var canSign = _svc.CanSign(contract.Id) && attachments.Count > 0;
            var sign = new Button { Content = "Đã ký", Padding = new Thickness(14, 4, 14, 4), Margin = new Thickness(8, 0, 8, 0), IsEnabled = canSign };
            sign.Click += (_, _) => Run(() =>
            {
                if (_signDatePicker.SelectedDate is null)
                    throw new RuleException("Chọn ngày ký trước.");
                _svc.Sign(user, contract.Id, DateOnly.FromDateTime(_signDatePicker.SelectedDate.Value));
            });
            attachRow.Children.Add(sign);
            if (!canSign)
            {
                attachRow.Children.Add(new TextBlock
                {
                    Text = _svc.ScheduleError(contract.Id) is { } err ? err
                        : "Chưa có ảnh/scan đính kèm — thêm file để ký.",
                    FontSize = 14,
                    VerticalAlignment = VerticalAlignment.Center,
                }.Also(t => t.Foreground = TaskCard.Brush("RedText", "#DC2626")));
            }

            var cancel = new Button { Content = "Hủy", Padding = new Thickness(10, 4, 10, 4) };
            cancel.Click += (_, _) => CancelContract(contract);
            attachRow.Children.Add(cancel);
        }

        _detailPanel.Children.Add(attachRow);

        // ---------- Soạn hợp đồng A4 ----------
        var draft = new Button { Content = "Soạn hợp đồng", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 0, 12) };
        draft.Click += (_, _) => new ContractDraftWindow(_db, _currentUser, contract.Id).Show();
        _detailPanel.Children.Add(draft);

        // ---------- Giữ chỗ ----------
        var heldCount = _svc.ReservationMaterialCount(contract.Id);
        var holdRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        holdRow.Children.Add(new TextBlock
        {
            Text = $"Vật tư đang giữ chỗ cho hợp đồng này: {heldCount} mã",
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
        });
        var viewHold = new Button { Content = "Xem giữ chỗ", Padding = new Thickness(10, 4, 10, 4) };
        // Việc 128 (SPEC-N3): HĐ giữ đúng 1 mã → gọi callback mở S8 đã lọc mã đó;
        // giữ nhiều mã (cần chọn mã trước) hoặc chưa nối callback → mở hộp liệt kê.
        viewHold.Click += (_, _) =>
        {
            var materialIds = _svc.ListReservations(contract.Id)
                .Select(r => r.MaterialId).Distinct().ToList();
            if (materialIds.Count == 1 && _onViewReservations is not null)
            {
                _onViewReservations(materialIds[0]);
                return;
            }

            new ReservationListWindow(_db, contract, _onViewReservations).Show();
        };
        holdRow.Children.Add(viewHold);
        _detailPanel.Children.Add(holdRow);

        // ---------- Phụ lục phát sinh ----------
        _detailPanel.Children.Add(new TextBlock { Text = "Phụ lục phát sinh", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 6) });
        foreach (var co in changeOrders)
        {
            // Việc 127 (STD-C5 + SPEC-N1): hiện số ĐÃ GỒM VAT (số khách thực trả / số
            // vào doanh thu) + lý do phát sinh, thống nhất với màn báo giá.
            var totalInclVat = _coSvc.TotalIncludingVat(co.Id);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            row.Children.Add(new TextBlock
            {
                Text = $"{co.Code} — {co.Title} — {(totalInclVat >= 0 ? "+" : "")}{Money(totalInclVat)} đã gồm VAT — {ChangeOrderStatusNames.NameOf(co.Status)}" +
                    (string.IsNullOrWhiteSpace(co.Reason) ? "" : $" · Lý do: {co.Reason}") +
                    (co.Status == ChangeOrderStatus.TuChoi ? $" (lý do từ chối: {co.RejectReason})" : ""),
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
            });
            // R18: đúng luồng §2.15 — Nháp chỉ có [Gửi duyệt]; Duyệt/Từ chối chỉ
            // hiện khi Chờ duyệt (service cũng chặn duyệt thẳng từ Nháp).
            if (co.Status == ChangeOrderStatus.Nhap)
            {
                var submit = new Button { Content = "Gửi duyệt", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 0) };
                submit.Click += (_, _) => Run(() => _coSvc.SubmitForApproval(user, co.Id));
                row.Children.Add(submit);
            }

            if (co.Status == ChangeOrderStatus.ChoDuyet)
            {
                var approve = new Button { Content = "Duyệt", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 0) };
                approve.Click += (_, _) => Run(() => _coSvc.Approve(user, co.Id));
                row.Children.Add(approve);
                var reject = new Button { Content = "Từ chối", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 0) };
                reject.Click += (_, _) => RejectChangeOrder(co);
                row.Children.Add(reject);
            }

            if (co.Status == ChangeOrderStatus.DaDuyet)
            {
                var zalo = new Button { Content = "Soạn tin Zalo", Padding = new Thickness(10, 4, 10, 4) };
                zalo.Click += (_, _) => ShowZaloDraft(co);
                row.Children.Add(zalo);
            }

            _detailPanel.Children.Add(row);
        }

        var addCo = new Button { Content = "+ Thêm phụ lục", Padding = new Thickness(10, 4, 10, 4) };
        addCo.Click += (_, _) => AddChangeOrder(contract);
        _detailPanel.Children.Add(addCo);
    }

    // STD-N10: bọc qua ViewServiceCall — mọi lệnh service đi qua Run (ký, hủy,
    // thu tiền, phụ lục, đính kèm, ...) đều hiện lỗi đỏ khi SQLite/IO lỗi,
    // không sập UI thread.
    private void Run(Action action)
    {
        _errorText.Text = "";
        if (ViewServiceCall.Run(action, msg => _errorText.Text = msg))
            Refresh();
    }

    private Window? OwnerWindow => Window.GetWindow(this);

    private void EditInstallment(Contract contract, PaymentInstallment inst)
    {
        var owner = OwnerWindow;
        if (owner is null) return;
        var edited = InstallmentEditDialog.Show(owner, "Sửa đợt thanh toán",
            inst.Percent, inst.Milestone, inst.DueDate);
        if (edited is null) return;
        Run(() => _svc.UpdateInstallment(_currentUser(), inst.Id,
            edited.Value.Percent, edited.Value.Milestone, edited.Value.DueDate));
    }

    private void AddInstallment(Contract contract)
    {
        var owner = OwnerWindow;
        if (owner is null) return;
        var added = InstallmentEditDialog.Show(owner, "Thêm đợt thanh toán",
            10, "", DateOnly.FromDateTime(DateTime.Today));
        if (added is null) return;
        Run(() => _svc.AddInstallment(_currentUser(), contract.Id,
            added.Value.Percent, added.Value.Milestone, added.Value.DueDate));
    }

    private void MarkPaid(Contract contract, PaymentInstallment inst)
    {
        var owner = OwnerWindow;
        if (owner is null) return;
        var method = PromptDialog.Show(owner, "Đã thu tiền",
            $"Phương thức thanh toán đợt {inst.Order + 1} ({Money(inst.Amount)}):", "Chuyển khoản");
        if (method is null) return;
        Run(() => _svc.MarkInstallmentPaid(_currentUser(), inst.Id,
            DateOnly.FromDateTime(DateTime.Today), method));
    }

    private void AddAttachment(Contract contract)
    {
        var dlg = new OpenFileDialog { Title = "Chọn ảnh/scan hợp đồng đã ký", Filter = "Ảnh|*.jpg;*.jpeg;*.png|Tất cả|*.*" };
        if (dlg.ShowDialog() != true) return;
        Run(() => _svc.RegisterAttachment(_currentUser(), contract.Id, dlg.FileName));
    }

    private void CancelContract(Contract contract)
    {
        var owner = OwnerWindow;
        if (owner is null) return;
        var reason = PromptDialog.Show(owner, "Hủy hợp đồng", "Lý do hủy:", "");
        if (reason is null) return;
        Run(() => _svc.Cancel(_currentUser(), contract.Id, reason));
    }

    private void AddChangeOrder(Contract contract)
    {
        var owner = OwnerWindow;
        if (owner is null) return;
        var created = ChangeOrderDialog.Show(owner);
        if (created is null) return;
        Run(() => _coSvc.CreateWithLines(_currentUser(), contract.Id,
            created.Value.Title, created.Value.Reason, created.Value.Lines));
    }

    private void RejectChangeOrder(ChangeOrder co)
    {
        var owner = OwnerWindow;
        if (owner is null) return;
        var reason = PromptDialog.Show(owner, "Từ chối phụ lục", "Lý do từ chối (bắt buộc):", "");
        if (reason is null) return;
        Run(() => _coSvc.Reject(_currentUser(), co.Id, reason));
    }

    // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
    private void ShowZaloDraft(ChangeOrder co)
    {
        var filled = ViewServiceCall.Run(() => _svc.ComposeChangeOrderApprovedMessage(
            _currentUser(), co.Id, DateOnly.FromDateTime(DateTime.Today)),
            msg => _errorText.Text = msg);
        if (filled is not null) new ZaloDraftWindow(filled.Text).Show();
    }
}

// STD-G10 (việc 130, vòng W1): Also<T> chuyển sang Views/ViewExtensions.cs
// (dùng chung ContractsView + FinanceView).

/// <summary>Hộp xem trước bản HĐ A4 (khổ A4, lề 20mm — text, xem §C-S14): [Sửa mẫu] /
/// [Xuất PDF] / [Đóng]. Không tự ký, không tự gửi.</summary>
public sealed class ContractDraftWindow : Window
{
    private readonly AppDb _db;
    private readonly Func<User> _currentUser;
    private readonly long _contractId;
    private readonly TextBox _box;
    private readonly TextBlock _status = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };

    public ContractDraftWindow(AppDb db, Func<User> currentUser, long contractId)
    {
        _db = db;
        _currentUser = currentUser;
        _contractId = contractId;
        Title = "Soạn hợp đồng — xem trước bản A4";
        Width = 760;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var root = new Grid { Margin = new Thickness(16) };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _box = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontSize = 14,
            FontFamily = new FontFamily("Consolas"),
        };
        Grid.SetRow(_box, 0);
        root.Children.Add(_box);
        Grid.SetRow(_status, 1);
        _status.Margin = new Thickness(0, 8, 0, 0);
        root.Children.Add(_status);
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0),
        };
        var editTemplate = new Button { Content = "Sửa mẫu", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
        editTemplate.Click += (_, _) => EditTemplate();
        var exportPdf = new Button { Content = "Xuất PDF", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
        exportPdf.Click += (_, _) => ExportPdf();
        var close = new Button { Content = "Đóng", Padding = new Thickness(14, 6, 14, 6) };
        close.Click += (_, _) => Close();
        row.Children.Add(editTemplate);
        row.Children.Add(exportPdf);
        row.Children.Add(close);
        Grid.SetRow(row, 2);
        root.Children.Add(row);
        Content = root;
        Render();
    }

    public string RenderedText => _box.Text;

    // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
    private void Render()
    {
        var text = ViewServiceCall.Run(
            () => new ContractService(_db).RenderContract(_contractId),
            msg => _status.Text = msg);
        if (text is null)
        {
            _box.Text = "";
            return;
        }

        _box.Text = text;
        _status.Text = "";
    }

    private void EditTemplate()
    {
        var template = new ContractTemplateService(_db).GetDefault();
        if (template is null)
        {
            _status.Text = "Chưa có mẫu hợp đồng mặc định.";
            return;
        }

        var saved = TemplateEditWindow.Show(this, _db, _currentUser, template);
        if (saved) Render();
    }

    private void ExportPdf()
    {
        var contract = new ContractService(_db).Get(_contractId);
        var dlg = new SaveFileDialog
        {
            Title = "Xuất hợp đồng PDF",
            FileName = $"Hop-dong-{contract?.Code ?? "HD"}.pdf",
            Filter = "PDF|*.pdf",
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            PrintService.ExportPdf($"Hợp đồng {contract?.Code}", _box.Text, dlg.FileName);
            _status.Text = $"Đã xuất PDF: {dlg.FileName}";
        }
        catch (Exception ex)
        {
            _status.Text = $"Không xuất được PDF: {ex.Message}";
        }
    }
}

/// <summary>Hộp sửa mẫu HĐ (S6): sửa toàn văn mẫu mặc định rồi render lại bản A4.
/// Chỉ người có settings.manage (Quản lý mặc định) mới lưu được.</summary>
public sealed class TemplateEditWindow : Window
{
    private readonly TextBox _box;
    private readonly TextBlock _error = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };

    private TemplateEditWindow(AppDb db, Func<User> currentUser, ContractTemplate template)
    {
        Title = $"Sửa mẫu hợp đồng — {template.Name}";
        Width = 720;
        Height = 640;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var root = new Grid { Margin = new Thickness(16) };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _box = new TextBox
        {
            Text = template.BodyText,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontSize = 14,
            FontFamily = new FontFamily("Consolas"),
        };
        Grid.SetRow(_box, 0);
        root.Children.Add(_box);
        _error.Foreground = TaskCard.Brush("RedText", "#DC2626");
        _error.Margin = new Thickness(0, 8, 0, 0);
        Grid.SetRow(_error, 1);
        root.Children.Add(_error);
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0),
        };
        var save = new Button { Content = "Lưu mẫu", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
        // STD-N10: bọc qua ViewServiceCall — lỗi SQLite/IO cũng hiện đỏ, không sập UI.
        save.Click += (_, _) =>
        {
            if (!ViewServiceCall.Run(() =>
                new ContractTemplateService(db).Update(currentUser(), template.Id, template.Name, _box.Text),
                msg => _error.Text = msg))
                return;
            DialogResult = true;
            Close();
        };
        var cancel = new Button { Content = "Hủy", Padding = new Thickness(14, 6, 14, 6) };
        cancel.Click += (_, _) => Close();
        row.Children.Add(save);
        row.Children.Add(cancel);
        Grid.SetRow(row, 2);
        root.Children.Add(row);
        Content = root;
    }

    public static bool Show(Window owner, AppDb db, Func<User> currentUser, ContractTemplate template)
    {
        var w = new TemplateEditWindow(db, currentUser, template) { Owner = owner };
        return w.ShowDialog() == true;
    }
}

/// <summary>Hộp sửa/thêm 1 đợt thanh toán: % + mốc thi công + ngày dự kiến thu.
/// Trả null khi bấm Hủy.</summary>
public sealed class InstallmentEditDialog : Window
{
    private readonly TextBox _percentBox;
    private readonly TextBox _milestoneBox;
    private readonly DatePicker _duePicker;
    private readonly TextBlock _error = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };
    private (double Percent, string Milestone, DateOnly DueDate)? _result;

    private InstallmentEditDialog(string title, double percent, string milestone, DateOnly dueDate)
    {
        Title = title;
        Width = 420;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        var root = new StackPanel { Margin = new Thickness(16) };
        root.Children.Add(new TextBlock { Text = "% đợt:", FontSize = 14 });
        _percentBox = new TextBox { Text = percent.ToString("0.##", CultureInfo.InvariantCulture), FontSize = 14, Margin = new Thickness(0, 4, 0, 12) };
        root.Children.Add(_percentBox);
        root.Children.Add(new TextBlock { Text = "Mốc thi công:", FontSize = 14 });
        _milestoneBox = new TextBox { Text = milestone, FontSize = 14, Margin = new Thickness(0, 4, 0, 12) };
        root.Children.Add(_milestoneBox);
        root.Children.Add(new TextBlock { Text = "Ngày dự kiến thu:", FontSize = 14 });
        _duePicker = new DatePicker { SelectedDate = dueDate.ToDateTime(TimeOnly.MinValue), FontSize = 14, Margin = new Thickness(0, 4, 0, 12) };
        root.Children.Add(_duePicker);
        _error.Foreground = TaskCard.Brush("RedText", "#DC2626");
        root.Children.Add(_error);
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var ok = new Button { Content = "Lưu", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
        ok.Click += (_, _) =>
        {
            if (!NumberParsing.TryParseVn(_percentBox.Text, out var p))
            {
                _error.Text = "% đợt phải là số.";
                return;
            }

            if (string.IsNullOrWhiteSpace(_milestoneBox.Text))
            {
                _error.Text = "Mốc thi công không được để trống.";
                return;
            }

            if (_duePicker.SelectedDate is null)
            {
                _error.Text = "Chọn ngày dự kiến thu.";
                return;
            }

            _result = (p, _milestoneBox.Text.Trim(), DateOnly.FromDateTime(_duePicker.SelectedDate.Value));
            Close();
        };
        var cancel = new Button { Content = "Hủy", Padding = new Thickness(14, 6, 14, 6) };
        cancel.Click += (_, _) => Close();
        row.Children.Add(ok);
        row.Children.Add(cancel);
        root.Children.Add(row);
        Content = root;
    }

    public static (double Percent, string Milestone, DateOnly DueDate)? Show(
        Window owner, string title, double percent, string milestone, DateOnly dueDate)
    {
        var w = new InstallmentEditDialog(title, percent, milestone, dueDate) { Owner = owner };
        w.ShowDialog();
        return w._result;
    }
}

/// <summary>Hộp thêm phụ lục phát sinh (việc 127, SPEC-N1 — đúng chữ Q-B9): tiêu đề +
/// lý do phát sinh + hạng mục dòng (mô tả + số lượng + đơn vị + đơn giá + VAT theo
/// dòng, như màn báo giá) + nút [Lưu nháp]. Nút [Gửi duyệt] đã có ở dòng phụ lục sau khi
/// tạo nên không thêm vào dialog. Trả null khi bấm Hủy.</summary>
public sealed class ChangeOrderDialog : Window
{
    private readonly TextBox _titleBox;
    private readonly TextBox _reasonBox;
    private readonly StackPanel _lineRows = new();
    private readonly List<ChangeOrderLineRow> _lines = new();
    private readonly TextBlock _error = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };
    private (string Title, string Reason, List<ChangeOrderLineDraft> Lines)? _result;

    private ChangeOrderDialog()
    {
        Title = "Thêm phụ lục phát sinh";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        var root = new StackPanel { Margin = new Thickness(16) };
        root.Children.Add(new TextBlock { Text = "Tiêu đề:", FontSize = 14 });
        _titleBox = new TextBox { FontSize = 14, Margin = new Thickness(0, 4, 0, 12) };
        root.Children.Add(_titleBox);
        root.Children.Add(new TextBlock { Text = "Lý do phát sinh:", FontSize = 14 });
        _reasonBox = new TextBox { FontSize = 14, Margin = new Thickness(0, 4, 0, 12) };
        root.Children.Add(_reasonBox);
        root.Children.Add(new TextBlock { Text = "Hạng mục (dòng tiền như báo giá, có VAT theo dòng):", FontSize = 14 });
        root.Children.Add(_lineRows);
        var addLine = new Button { Content = "+ Thêm dòng", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 4, 0, 12), HorizontalAlignment = HorizontalAlignment.Left };
        addLine.Click += (_, _) => AddLineRow();
        root.Children.Add(addLine);
        _error.Foreground = TaskCard.Brush("RedText", "#DC2626");
        root.Children.Add(_error);
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var ok = new Button { Content = "Lưu nháp", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
        ok.Click += (_, _) => Save();
        var cancel = new Button { Content = "Hủy", Padding = new Thickness(14, 6, 14, 6) };
        cancel.Click += (_, _) => Close();
        row.Children.Add(ok);
        row.Children.Add(cancel);
        root.Children.Add(row);
        Content = root;
        AddLineRow();
    }

    private void AddLineRow()
    {
        var lineRow = new ChangeOrderLineRow(_lines.Count + 1);
        lineRow.RemoveRequested += () =>
        {
            if (_lines.Count <= 1)
            {
                _error.Text = "Phụ lục phải có ít nhất 1 hạng mục dòng.";
                return;
            }

            _lines.Remove(lineRow);
            _lineRows.Children.Remove(lineRow.Panel);
            RenumberRows();
        };
        _lines.Add(lineRow);
        _lineRows.Children.Add(lineRow.Panel);
    }

    private void RenumberRows()
    {
        for (var i = 0; i < _lines.Count; i++) _lines[i].SetNumber(i + 1);
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_titleBox.Text))
        {
            _error.Text = "Tiêu đề phụ lục không được để trống.";
            return;
        }

        var lines = new List<ChangeOrderLineDraft>();
        foreach (var lineRow in _lines)
        {
            if (!lineRow.TryRead(out var draft, out var error))
            {
                _error.Text = error;
                return;
            }

            lines.Add(draft);
        }

        if (lines.Count == 0)
        {
            _error.Text = "Phụ lục phải có ít nhất 1 hạng mục dòng.";
            return;
        }

        _result = (_titleBox.Text.Trim(), _reasonBox.Text.Trim(), lines);
        Close();
    }

    public static (string Title, string Reason, List<ChangeOrderLineDraft> Lines)? Show(Window owner)
    {
        var w = new ChangeOrderDialog { Owner = owner };
        w.ShowDialog();
        return w._result;
    }
}

/// <summary>1 dòng hạng mục trong <see cref="ChangeOrderDialog"/>: mô tả + số lượng +
/// đơn vị + đơn giá + VAT. Đơn giá nhập số nguyên (âm được — dòng giảm tiền).</summary>
internal sealed class ChangeOrderLineRow
{
    private readonly TextBlock _numberLabel;
    private readonly TextBox _descBox = new() { FontSize = 14, Width = 180 };
    private readonly TextBox _qtyBox = new() { FontSize = 14, Width = 56, Text = "1" };
    private readonly TextBox _unitBox = new() { FontSize = 14, Width = 48 };
    private readonly TextBox _priceBox = new() { FontSize = 14, Width = 110 };
    private readonly TextBox _vatBox = new() { FontSize = 14, Width = 48, Text = "10" };

    public ChangeOrderLineRow(int number)
    {
        _numberLabel = new TextBlock { Text = $"{number}.", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) };
        var remove = new Button { Content = "Xóa", Padding = new Thickness(8, 4, 8, 4) };
        remove.Click += (_, _) => RemoveRequested?.Invoke();
        Panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        Panel.Children.Add(_numberLabel);
        Panel.Children.Add(_descBox);
        Panel.Children.Add(new TextBlock { Text = "SL:", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 2, 0) });
        Panel.Children.Add(_qtyBox);
        Panel.Children.Add(_unitBox);
        Panel.Children.Add(new TextBlock { Text = "Đơn giá:", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 2, 0) });
        Panel.Children.Add(_priceBox);
        Panel.Children.Add(new TextBlock { Text = "VAT %:", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 2, 0) });
        Panel.Children.Add(_vatBox);
        Panel.Children.Add(remove);
    }

    public StackPanel Panel { get; }

    public event Action? RemoveRequested;

    public void SetNumber(int number) => _numberLabel.Text = $"{number}.";

    public bool TryRead(out ChangeOrderLineDraft draft, out string error)
    {
        draft = null!;
        error = "";
        if (string.IsNullOrWhiteSpace(_descBox.Text))
        {
            error = "Mô tả hạng mục không được để trống.";
            return false;
        }

        if (!NumberParsing.TryParseVn(_qtyBox.Text, out var qty) || qty <= 0)
        {
            error = "Số lượng hạng mục phải là số lớn hơn 0.";
            return false;
        }

        if (!NumberParsing.TryParseVnLong(_priceBox.Text, out var price))
        {
            error = "Đơn giá hạng mục phải là số nguyên (VNĐ).";
            return false;
        }

        if (!double.TryParse(_vatBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var vat) || vat is < 0 or > 100)
        {
            error = "VAT theo dòng phải từ 0 đến 100%.";
            return false;
        }

        draft = new ChangeOrderLineDraft(_descBox.Text.Trim(), qty, _unitBox.Text.Trim(), price, vat);
        return true;
    }
}

/// <summary>Hộp xem giữ chỗ của 1 HĐ: mã vật tư + tên + số lượng đang giữ.
/// Chỉ giữ cho HĐ giữ nhiều mã (cần chọn mã trước khi mở S8); HĐ giữ đúng 1 mã
/// thì nút "Xem giữ chỗ" gọi thẳng callback mở S8 (việc 128, SPEC-N3).
/// Việc 128 (vòng nối dây quyết): mỗi dòng trong hộp có nút "Xem ở kho" mở S8
/// đã lọc mã của dòng đó — không có nút này thì hộp là ngõ cụt (xem được mã mà
/// không đường nào sang S8, đúng trường hợp nhiều mã mà hộp tồn tại để phục vụ).
/// Chưa nối callback thì hộp giữ nguyên dạng liệt kê (không nút chết).</summary>
public sealed class ReservationListWindow : Window
{
    public ReservationListWindow(AppDb db, Contract contract, Action<long>? onViewReservations = null)
    {
        Title = $"Giữ chỗ — {contract.Code}";
        Width = 520;
        Height = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var root = new StackPanel { Margin = new Thickness(16) };
        root.Children.Add(new TextBlock
        {
            Text = $"Vật tư đang giữ chỗ cho hợp đồng {contract.Code}:",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 12),
        });
        var names = new StockService(db).ListMaterials().ToDictionary(m => m.Id, m => m);
        var reservations = new ContractService(db).ListReservations(contract.Id);
        if (reservations.Count == 0)
        {
            root.Children.Add(new TextBlock { Text = "Không còn vật tư nào đang giữ chỗ.", FontSize = 14 });
        }

        foreach (var r in reservations)
        {
            var label = names.TryGetValue(r.MaterialId, out var m)
                ? $"{m.Code} — {m.Name}: {r.Qty.ToString("0.##", CultureInfo.InvariantCulture)} {m.Unit}"
                : $"Vật tư #{r.MaterialId}: {r.Qty.ToString("0.##", CultureInfo.InvariantCulture)}";
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            row.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
            });
            if (onViewReservations is not null)
            {
                var materialId = r.MaterialId;
                var open = new Button { Content = "Xem ở kho", Padding = new Thickness(10, 4, 10, 4) };
                open.Click += (_, _) =>
                {
                    onViewReservations(materialId);
                    Close();
                };
                row.Children.Add(open);
            }

            root.Children.Add(row);
        }

        var close = new Button { Content = "Đóng", Padding = new Thickness(14, 6, 14, 6), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        close.Click += (_, _) => Close();
        root.Children.Add(close);
        Content = root;
    }
}

/// <summary>Hộp xem tin Zalo đã soạn sẵn cho phụ lục duyệt (mẫu 4): chỉ xem + sao
/// chép tay, KHÔNG tự gửi (tầng miễn phí).</summary>
public sealed class ZaloDraftWindow : Window
{
    public ZaloDraftWindow(string text)
    {
        Title = "Tin Zalo đã soạn sẵn — phụ lục đã duyệt";
        Width = 640;
        Height = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var root = new Grid { Margin = new Thickness(16) };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var box = new TextBox
        {
            Text = text,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontSize = 14,
            FontFamily = new FontFamily("Consolas"),
        };
        Grid.SetRow(box, 0);
        root.Children.Add(box);
        var close = new Button { Content = "Đóng", Padding = new Thickness(14, 6, 14, 6), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        close.Click += (_, _) => Close();
        Grid.SetRow(close, 1);
        root.Children.Add(close);
        Content = root;
    }
}
