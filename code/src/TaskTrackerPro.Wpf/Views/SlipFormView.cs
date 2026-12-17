using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R9 — S10 Tạo phiếu kho (spec V2.1 §C-S10, kế hoạch §2.11): form 1 cột, MaxWidth 760px.
/// Phiếu mới luôn Lưu tạm, nút chính "Lưu phiếu tạm". Phiếu nhập bắt buộc đơn giá nhập
/// &gt; 0 (không có đơn giá thì nút Lưu mờ + dòng lỗi đúng câu §C-S10); phiếu xuất
/// không có ô đơn giá. NCC dropdown từ S6 (R2) + nhập tay tên mới (thêm vào danh sách
/// khi lưu nếu người tạo có quyền settings.manage, không thì chỉ ghi tên lên phiếu).
/// Chặn xuất quá tồn ở lúc Hoàn thành (S9) — form chỉ cảnh báo, không cấm tạo phiếu
/// Lưu tạm vượt tồn (quy tắc K3: Lưu tạm chưa trừ tồn).
/// </summary>
public sealed class SlipFormView : UserControl
{
    private readonly AppDb _db;
    private readonly Func<User> _currentUser;
    private readonly Action _onSaved;
    private readonly Action _onCancel;
    private readonly StockService _svc;
    private readonly TaskService _tasks;
    private readonly SupplierService _suppliers;
    private SlipType _type = SlipType.Nhap;
    private readonly Button _inButton = new() { Content = "Nhập kho", Height = 40, Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _outButton = new() { Content = "Xuất kho", Height = 40 };
    private readonly ComboBox _materialBox = new() { FontSize = 14, Height = 48 };
    private readonly TextBox _qtyBox = new() { FontSize = 14, Height = 48 };
    private readonly DatePicker _datePicker = new() { FontSize = 14, Height = 48 };
    private readonly ComboBox _taskBox = new() { FontSize = 14, Height = 48 };
    private readonly ComboBox _receiverBox = new() { FontSize = 14, Height = 48 };
    private readonly ComboBox _supplierBox = new() { FontSize = 14, Height = 48, IsEditable = true };
    private readonly TextBox _priceBox = new() { FontSize = 14, Height = 48 };
    private readonly TextBox _noteBox = new() { FontSize = 14, Height = 96, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _errorText = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _warnText = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };
    private readonly Button _saveButton = new() { Content = "Lưu phiếu tạm", Style = TaskCard.TryStyle("PrimaryButton") };
    private readonly StackPanel _taskRow = new() { Margin = new Thickness(0, 0, 0, 12) };
    private readonly StackPanel _receiverRow = new() { Margin = new Thickness(0, 0, 0, 12) };
    private readonly StackPanel _supplierRow = new() { Margin = new Thickness(0, 0, 0, 12) };
    private readonly StackPanel _priceRow = new() { Margin = new Thickness(0, 0, 0, 12) };
    private List<Material> _materials = new();
    private List<WorkTask> _tasksList = new();
    private List<User> _users = new();

    /// <summary>R10 — prefill từ khối PO ở S8: mở S10 đã chọn sẵn vật tư + số lượng
    /// đề xuất; người dùng vẫn phải nhập đơn giá + bấm Lưu (không tự tạo phiếu).
    /// Việc 129 vòng nối dây (S13): prefillType mặc định Nhập (đường PO không đổi);
    /// mở từ nút "Tạo phiếu XK" ở S13 thì truyền Xuat để form mở sẵn loại Xuất kho.</summary>
    public SlipFormView(AppDb db, Func<User> currentUser, Action onSaved, Action onCancel,
        long? prefillMaterialId = null, double? prefillQty = null, SlipType prefillType = SlipType.Nhap)
    {
        _db = db;
        _currentUser = currentUser;
        _onSaved = onSaved;
        _onCancel = onCancel;
        _svc = new StockService(db);
        _tasks = new TaskService(db);
        _suppliers = new SupplierService(db);
        Build();
        LoadData();
        SetType(prefillType);
        if (prefillMaterialId is not null)
        {
            var idx = _materials.FindIndex(m => m.Id == prefillMaterialId.Value);
            if (idx >= 0) _materialBox.SelectedIndex = idx;
        }

        if (prefillQty is not null && prefillQty.Value > 0)
            _qtyBox.Text = StockService.FormatQty(prefillQty.Value);
    }

    private void Build()
    {
        var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var stack = new StackPanel { Margin = new Thickness(16), MaxWidth = 760 };
        root.Content = stack;
        Content = root;

        stack.Children.Add(new TextBlock { Text = "Tạo phiếu kho", FontSize = 22, FontWeight = FontWeights.Bold });
        var desc = new TextBlock
        {
            Text = "Phiếu mới lưu ở trạng thái Lưu tạm (chưa trừ/cộng tồn) — bấm [Hoàn thành] ở màn Phiếu kho để ghi nhận thật.",
            FontSize = 14,
            Margin = new Thickness(0, 4, 0, 12),
        };
        desc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        stack.Children.Add(desc);

        var typeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        _inButton.Click += (_, _) => SetType(SlipType.Nhap);
        _outButton.Click += (_, _) => SetType(SlipType.Xuat);
        typeRow.Children.Add(_inButton);
        typeRow.Children.Add(_outButton);
        stack.Children.Add(typeRow);

        stack.Children.Add(Field("Vật tư", _materialBox));
        stack.Children.Add(Field("Số lượng", _qtyBox));
        stack.Children.Add(Field("Ngày phiếu", _datePicker));
        _taskRow.Children.Add(Label("Việc thi công"));
        _taskRow.Children.Add(_taskBox);
        stack.Children.Add(_taskRow);
        _receiverRow.Children.Add(Label("Người nhận"));
        _receiverRow.Children.Add(_receiverBox);
        stack.Children.Add(_receiverRow);
        _supplierRow.Children.Add(Label("Nhà cung cấp"));
        _supplierRow.Children.Add(_supplierBox);
        stack.Children.Add(_supplierRow);
        _priceRow.Children.Add(Label("Đơn giá nhập (VNĐ)"));
        _priceRow.Children.Add(_priceBox);
        stack.Children.Add(_priceRow);
        stack.Children.Add(Field("Ghi chú", _noteBox));

        _errorText.Foreground = TaskCard.Brush("RedText", "#DC2626");
        _errorText.Margin = new Thickness(0, 0, 0, 8);
        stack.Children.Add(_errorText);
        _warnText.Foreground = TaskCard.Brush("YellowText", "#B45309");
        _warnText.Margin = new Thickness(0, 0, 0, 8);
        stack.Children.Add(_warnText);

        var buttonRow = new StackPanel { Orientation = Orientation.Horizontal };
        _saveButton.Click += (_, _) => Save();
        var cancel = new Button { Content = "Hủy", Style = TaskCard.TryStyle("SecondaryButton"), Margin = new Thickness(8, 0, 0, 0) };
        cancel.Click += (_, _) => _onCancel();
        buttonRow.Children.Add(_saveButton);
        buttonRow.Children.Add(cancel);
        stack.Children.Add(buttonRow);

        _materialBox.SelectionChanged += (_, _) => ValidateForm();
        _qtyBox.TextChanged += (_, _) => ValidateForm();
        _priceBox.TextChanged += (_, _) => ValidateForm();
        _taskBox.SelectionChanged += (_, _) => ValidateForm();
        _receiverBox.SelectionChanged += (_, _) => ValidateForm();
    }

    private static TextBlock Label(string text) => new()
    {
        Text = text,
        FontSize = 14,
        Margin = new Thickness(0, 0, 0, 4),
    };

    private static StackPanel Field(string label, Control input)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var lb = Label(label);
        lb.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        panel.Children.Add(lb);
        panel.Children.Add(input);
        return panel;
    }

    private void LoadData()
    {
        _materials = _svc.ListMaterials();
        _materialBox.ItemsSource = _materials.Select(m => $"{m.Code} — {m.Name}").ToList();
        _tasksList = _tasks.ListTasks(new TaskFilter { PageSize = 200 }).Items
            .Where(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy))
            .ToList();
        _taskBox.ItemsSource = _tasksList.Select(t => $"{t.Code} — {t.Title}").ToList();
        _users = _tasks.ListUsers();
        _receiverBox.ItemsSource = _users.Select(u => u.Name).ToList();
        _supplierBox.ItemsSource = _suppliers.List().Select(s => s.Name).ToList();
        _datePicker.SelectedDate = DateTime.Today;
    }

    private void SetType(SlipType type)
    {
        _type = type;
        _inButton.Style = TaskCard.TryStyle(type == SlipType.Nhap ? "PrimaryButton" : "SecondaryButton");
        _outButton.Style = TaskCard.TryStyle(type == SlipType.Xuat ? "PrimaryButton" : "SecondaryButton");
        _taskRow.Visibility = type == SlipType.Xuat ? Visibility.Visible : Visibility.Collapsed;
        _receiverRow.Visibility = type == SlipType.Xuat ? Visibility.Visible : Visibility.Collapsed;
        _supplierRow.Visibility = type == SlipType.Nhap ? Visibility.Visible : Visibility.Collapsed;
        _priceRow.Visibility = type == SlipType.Nhap ? Visibility.Visible : Visibility.Collapsed;
        ValidateForm();
    }

    private bool TryQty(out double qty) =>
        NumberParsing.TryParseVn(_qtyBox.Text.Trim(), out qty) && qty > 0;

    private bool TryPrice(out double price) =>
        // W3 (việc 130, S12): bỏ đoạn Replace(",", ".") rồi Replace(".", "") cũ —
        // nó biến "1,5" thành "15". Parse kiểu VN qua helper dùng chung.
        NumberParsing.TryParseVn(_priceBox.Text.Trim(), out price) && price > 0;

    private void ValidateForm()
    {
        _warnText.Text = "";
        if (_type == SlipType.Nhap)
        {
            if (!TryPrice(out _))
            {
                _errorText.Text = "Phiếu nhập phải ghi đơn giá nhập để tính giá vốn bình quân.";
                _saveButton.IsEnabled = false;
                return;
            }
        }

        _errorText.Text = "";
        _saveButton.IsEnabled = true;
        // Cảnh báo vượt tồn (không cấm — phiếu Lưu tạm chưa trừ tồn; chặn ở lúc Hoàn thành).
        if (_type == SlipType.Xuat && _materialBox.SelectedIndex >= 0 && TryQty(out var qty))
        {
            var m = _materials[_materialBox.SelectedIndex];
            var stock = _svc.CurrentStock(m.Id);
            if (qty > stock)
                _warnText.Text = $"Tồn chỉ còn {StockService.FormatQty(stock)} {m.Unit} — phiếu Lưu tạm chưa trừ tồn, sẽ kiểm tra lại khi bấm Hoàn thành ở màn Phiếu kho.";
        }
    }

    private void Save()
    {
        var user = _currentUser();
        try
        {
            if (_materialBox.SelectedIndex < 0) throw new RuleException("Chọn vật tư.");
            if (!TryQty(out var qty)) throw new RuleException("Số lượng phải lớn hơn 0.");
            var material = _materials[_materialBox.SelectedIndex];
            var date = _datePicker.SelectedDate.HasValue
                ? DateOnly.FromDateTime(_datePicker.SelectedDate.Value)
                : DateOnly.FromDateTime(DateTime.Today);
            long? taskId = null;
            long? receiverId = null;
            var supplier = "";
            double? price = null;
            if (_type == SlipType.Xuat)
            {
                if (_taskBox.SelectedIndex < 0) throw new RuleException("Phiếu xuất phải chọn việc thi công.");
                if (_receiverBox.SelectedIndex < 0) throw new RuleException("Phiếu xuất phải chọn người nhận.");
                taskId = _tasksList[_taskBox.SelectedIndex].Id;
                receiverId = _users[_receiverBox.SelectedIndex].Id;
            }
            else
            {
                if (!TryPrice(out var p))
                    throw new RuleException("Phiếu nhập phải ghi đơn giá nhập để tính giá vốn bình quân.");
                price = p;
                supplier = _supplierBox.Text.Trim();
                AddNewSupplierIfNeeded(user, supplier);
            }

            _svc.Create(user, _type, material.Id, qty, date,
                taskId: taskId, receiverId: receiverId, supplier: supplier,
                unitPrice: price, note: _noteBox.Text);
            _onSaved();
        }
        catch (RuleException ex)
        {
            _errorText.Text = ex.Message;
        }
    }

    /// <summary>Nhập tay tên NCC mới ở S10 → thêm vào danh sách S6 khi người tạo có quyền
    /// settings.manage; không có quyền thì chỉ ghi tên lên phiếu (không chặn lưu phiếu).</summary>
    private void AddNewSupplierIfNeeded(User user, string supplier)
    {
        if (string.IsNullOrWhiteSpace(supplier)) return;
        if (_suppliers.List().Any(s => string.Equals(s.Name, supplier, StringComparison.OrdinalIgnoreCase))) return;
        try
        {
            _suppliers.Add(user, supplier, "", "");
        }
        catch (RuleException)
        {
            // Không có quyền settings.manage (VD Thủ kho): tên mới chỉ ghi lên phiếu.
        }
    }
}
