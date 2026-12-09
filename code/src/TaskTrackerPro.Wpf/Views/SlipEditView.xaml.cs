// S10 — Tạo phiếu kho (V1.3-4): form 1 cột, tối đa 8 trường.
// Đổi loại Nhập/Xuất thì form đổi trường theo, dữ liệu trường chung được giữ lại.
// Kiểm tra trước khi lưu báo lỗi đỏ đúng trường; xuất quá tồn thì CHẶN + nút lưu mờ.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class SlipEditView : UserControl, IRefreshable
{
    private InventoryService Inv => AppState.Inventory;
    private TaskService Svc => AppState.Tasks;

    private SlipType _type = SlipType.Nhap;
    private List<Material> _allMaterials = new();
    private bool _filtering;

    public SlipEditView()
    {
        InitializeComponent();
        DateBox.SelectedDate = DateTime.Today;
        // Ô tìm vật tư: gõ mã/tên để lọc danh sách trong ComboBox (PART_EditableTextBox).
        MaterialBox.Loaded += (_, _) =>
        {
            if (MaterialBox.Template.FindName("PART_EditableTextBox", MaterialBox) is TextBox tb)
                tb.TextChanged += (_, _) => FilterMaterials(tb.Text);
        };
    }

    public void Refresh() => Refresh(SlipType.Nhap, null, null);

    /// <summary>Mở S10 với loại + vật tư + việc chọn sẵn (từ S8/S9 hoặc luồng báo thiếu V1.3-6).</summary>
    public void Refresh(SlipType type, long? materialId, long? taskId)
    {
        _type = type;
        _allMaterials = Inv.ListMaterials(MaterialFilter.Default).Select(x => x.Material).ToList();
        FormPanel.Visibility = Visibility.Visible;
        ResultPanel.Visibility = Visibility.Collapsed;
        ErrorText.Text = "";
        SaveButton.IsEnabled = true;

        // Việc thi công: chỉ việc chưa hoàn thành, chưa hủy.
        TaskBox.Items.Clear();
        foreach (var t in Svc.ListTasks(new TaskFilter { PageSize = 1000 }).Items
                     .Where(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)))
            TaskBox.Items.Add(new ComboBoxItem { Content = $"{t.Code} — {t.Title}", Tag = t.Id });
        ReceiverBox.Items.Clear();
        foreach (var u in Svc.ListUsers())
            ReceiverBox.Items.Add(new ComboBoxItem { Content = u.Name, Tag = u.Id });

        QtyBox.Text = "";
        DateBox.SelectedDate = DateTime.Today;
        SupplierBox.Text = "";
        PriceBox.Text = "";
        NoteBox.Text = "";
        TaskBox.SelectedItem = TaskBox.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(i => taskId is not null && (long)i.Tag! == taskId.Value);
        ReceiverBox.SelectedItem = ReceiverBox.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(i => (long)i.Tag! == Svc.CurrentUser.Id) ?? ReceiverBox.Items.Cast<ComboBoxItem>().FirstOrDefault();

        RebuildMaterialItems("");
        if (materialId is not null)
            MaterialBox.SelectedItem = MaterialBox.Items.Cast<ComboBoxItem>()
                .FirstOrDefault(i => (long)i.Tag! == materialId.Value);
        else
            MaterialBox.SelectedIndex = -1;
        ApplyType();
        UpdateStockText();
    }

    private void RebuildMaterialItems(string filter)
    {
        _filtering = true;
        try
        {
            MaterialBox.Items.Clear();
            foreach (var m in _allMaterials.Where(m =>
                         string.IsNullOrWhiteSpace(filter) ||
                         m.Code.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                         m.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)))
                MaterialBox.Items.Add(new ComboBoxItem { Content = $"{m.Code} — {m.Name}", Tag = m.Id });
        }
        finally { _filtering = false; }
    }

    private void FilterMaterials(string text)
    {
        if (_filtering) return;
        // Chọn 1 mục cũng đổi text của ô edit → TextChanged chạy lại: giữ lựa chọn
        // theo Id vật tư (ComboBoxItem được tạo mới mỗi lần rebuild nên không giữ
        // được theo instance). Đặt lại SelectedItem cùng text cũ thì không phát
        // sinh TextChanged nữa nên không lặp.
        var selectedId = SelectedMaterialId;
        RebuildMaterialItems(text.Trim());
        if (selectedId is not null)
        {
            var item = MaterialBox.Items.Cast<ComboBoxItem>()
                .FirstOrDefault(i => (long)i.Tag! == selectedId.Value);
            if (item is not null) MaterialBox.SelectedItem = item;
        }
        MaterialBox.IsDropDownOpen = true;
    }

    private void ApplyType()
    {
        TypeInButton.Style = (Style)Application.Current.Resources[_type == SlipType.Nhap ? "PrimaryButton" : "SecondaryButton"];
        TypeOutButton.Style = (Style)Application.Current.Resources[_type == SlipType.Xuat ? "PrimaryButton" : "SecondaryButton"];
        InPanel.Visibility = _type == SlipType.Nhap ? Visibility.Visible : Visibility.Collapsed;
        OutPanel.Visibility = _type == SlipType.Xuat ? Visibility.Visible : Visibility.Collapsed;
        CodeText.Text = $"Mã phiếu: {Inv.NextSlipCode(_type)} (tự sinh, không sửa được)";
        ValidateOverStock();
    }

    private long? SelectedMaterialId => (MaterialBox.SelectedItem as ComboBoxItem)?.Tag as long?;

    private void UpdateStockText()
    {
        var id = SelectedMaterialId;
        if (id is null) { StockText.Text = ""; return; }
        var m = Inv.GetMaterial(id.Value);
        if (m is null) { StockText.Text = ""; return; }
        StockText.Text = $"Tồn hiện tại: {InventoryService.FormatQty(Inv.CurrentStock(m.Id))} {m.Unit}";
    }

    /// <summary>V1.3-4: xuất quá tồn → báo đúng câu chữ thiết kế + nút lưu mờ (không cho lưu).</summary>
    private void ValidateOverStock()
    {
        ErrorText.Text = "";
        SaveButton.IsEnabled = true;
        if (_type != SlipType.Xuat) return;
        var id = SelectedMaterialId;
        if (id is null) return;
        if (!MaterialDialog.TryParseQty(QtyBox.Text, out var qty) || qty <= 0) return;
        var m = Inv.GetMaterial(id.Value);
        if (m is null) return;
        var stock = Inv.CurrentStock(m.Id);
        if (qty > stock)
        {
            ErrorText.Text = $"Tồn chỉ còn {InventoryService.FormatQty(stock)} {m.Unit}, không xuất được {InventoryService.FormatQty(qty)}.";
            SaveButton.IsEnabled = false;
        }
    }

    private void TypeIn_Click(object sender, RoutedEventArgs e)
    {
        _type = SlipType.Nhap;
        ApplyType();
    }

    private void TypeOut_Click(object sender, RoutedEventArgs e)
    {
        _type = SlipType.Xuat;
        ApplyType();
    }

    private void Material_Changed(object sender, SelectionChangedEventArgs e)
    {
        UpdateStockText();
        ValidateOverStock();
    }

    private void Qty_Changed(object sender, TextChangedEventArgs e) => ValidateOverStock();

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var materialId = SelectedMaterialId;
        if (materialId is null) { ErrorText.Text = "Chưa chọn vật tư."; return; }
        if (!MaterialDialog.TryParseQty(QtyBox.Text, out var qty) || qty <= 0)
        {
            ErrorText.Text = "Số lượng phải là số lớn hơn 0.";
            return;
        }
        long? taskId = null;
        long? receiverId = null;
        string supplier = "";
        double? price = null;
        if (_type == SlipType.Nhap)
        {
            supplier = SupplierBox.Text.Trim();
            if (!string.IsNullOrWhiteSpace(PriceBox.Text))
            {
                if (!long.TryParse(PriceBox.Text.Trim(), out var p) || p < 0)
                {
                    ErrorText.Text = "Đơn giá nhập phải là số nguyên (VND), không âm.";
                    return;
                }
                price = p;
            }
        }
        else
        {
            taskId = (TaskBox.SelectedItem as ComboBoxItem)?.Tag as long?;
            if (taskId is null) { ErrorText.Text = "Phiếu xuất phải chọn việc thi công."; return; }
            receiverId = (ReceiverBox.SelectedItem as ComboBoxItem)?.Tag as long?;
            if (receiverId is null) { ErrorText.Text = "Phiếu xuất phải chọn người nhận."; return; }
        }
        var date = DateBox.SelectedDate is DateTime d ? DateOnly.FromDateTime(d) : DateOnly.FromDateTime(DateTime.Today);
        StockSlip slip;
        try
        {
            slip = Inv.CreateSlip(_type, materialId.Value, qty, date, taskId, receiverId, supplier, price, NoteBox.Text);
        }
        catch (RuleException ex)
        {
            ErrorText.Text = ex.Message;
            if (ex.Message.StartsWith("Tồn chỉ còn", StringComparison.Ordinal)) SaveButton.IsEnabled = false;
            return;
        }
        catch (Exception)
        {
            // V2-15 T6 (§C S10): lỗi lưu ngoài luật → "Không lưu được." + GIỮ toàn bộ
            // dữ liệu đã nhập (không xóa form, không chuyển màn).
            ErrorText.Text = "Không lưu được.";
            return;
        }
        var mat = Inv.GetMaterial(materialId.Value)!;
        var newStock = Inv.CurrentStock(mat.Id);
        ResultText.Text = _type == SlipType.Nhap
            ? $"Đã nhập {InventoryService.FormatQty(qty)} {mat.Unit} {mat.Name} — tồn mới {InventoryService.FormatQty(newStock)} {mat.Unit}"
            : $"Đã xuất {InventoryService.FormatQty(qty)} {mat.Unit} {mat.Name} — tồn mới {InventoryService.FormatQty(newStock)} {mat.Unit}";
        AppState.MarkSaved();
        FormPanel.Visibility = Visibility.Collapsed;
        ResultPanel.Visibility = Visibility.Visible;
    }

    private void ViewInventory_Click(object sender, RoutedEventArgs e) => AppState.Main.Show("Inventory");

    private void CreateAnother_Click(object sender, RoutedEventArgs e) => Refresh(_type, null, null);
}
