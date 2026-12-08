// Hộp thêm/sửa vật tư (V1.3-5): 7 trường — Mã · Tên · Đơn vị · Nhóm · Tồn đầu ·
// Mức cảnh báo · Mức nguy cấp. Mã trùng thì báo "Mã này đã có (tên vật tư đó)."
// Sửa: không sửa được mã và tồn đầu (mã là khóa liên kết, tồn đầu đã chốt lúc tạo).

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public sealed class MaterialDialog : Window
{
    private readonly Material? _existing;
    private readonly InventoryService _inv = AppState.Inventory;
    private readonly TextBox _codeBox = new();
    private readonly TextBox _nameBox = new();
    private readonly TextBox _unitBox = new();
    private readonly ComboBox _groupBox = new();
    private readonly TextBox _openingBox = new() { Text = "0" };
    private readonly TextBox _warnBox = new() { Text = "0" };
    private readonly TextBox _criticalBox = new() { Text = "0" };

    /// <summary>N9 (V2-13): vật tư vừa tạo qua hộp này (null khi sửa hoặc chưa lưu) —
    /// S13 dùng để chọn sẵn vật tư vừa thêm sau khi hộp đóng.</summary>
    public Material? SavedMaterial { get; private set; }

    public MaterialDialog(long? materialId)
    {
        _existing = materialId is null ? null : _inv.GetMaterial(materialId.Value);
        Title = _existing is null ? "Thêm vật tư" : "Sửa vật tư";
        Width = 520; Height = 620; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];

        foreach (MaterialGroup g in Enum.GetValues<MaterialGroup>())
            _groupBox.Items.Add(new ComboBoxItem { Content = MaterialGroupNames.NameOf(g), Tag = g });
        _groupBox.SelectedIndex = 5; // Khác

        var stack = new StackPanel { Margin = new Thickness(24) };
        AddField(stack, "Mã vật tư (bắt buộc, duy nhất — VD GACH-6060):", _codeBox);
        AddField(stack, "Tên vật tư (bắt buộc):", _nameBox);
        AddField(stack, "Đơn vị (bắt buộc — m², tấm, lít, kg, cái…):", _unitBox);
        stack.Children.Add(new TextBlock { Text = "Nhóm:", FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        stack.Children.Add(_groupBox);
        AddField(stack, "Tồn đầu (chỉ nhập lúc tạo mới):", _openingBox);
        AddField(stack, "Mức cảnh báo — tồn thấp (0 = không đặt):", _warnBox);
        AddField(stack, "Mức nguy cấp (0 = không đặt):", _criticalBox);

        if (_existing is not null)
        {
            var m = _existing;
            _codeBox.Text = m.Code; _codeBox.IsEnabled = false;
            _nameBox.Text = m.Name;
            _unitBox.Text = m.Unit;
            _groupBox.SelectedItem = _groupBox.Items.Cast<ComboBoxItem>().First(i => (MaterialGroup)i.Tag! == m.Group);
            _openingBox.Text = InventoryService.FormatQty(m.OpeningStock); _openingBox.IsEnabled = false;
            _warnBox.Text = InventoryService.FormatQty(m.WarnLevel);
            _criticalBox.Text = InventoryService.FormatQty(m.CriticalLevel);
            stack.Children.Add(new TextBlock
            {
                Text = "Mã và tồn đầu không sửa được sau khi tạo (mã là khóa liên kết, tồn đầu đã chốt lúc tạo).",
                FontSize = 13,
                Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                Margin = new Thickness(0, 12, 0, 0),
                TextWrapping = TextWrapping.Wrap
            });
        }

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 24, 0, 0) };
        buttons.Children.Add(ViewHelper.ActionButton("Lưu vật tư", Save, primary: true));
        var cancel = new Button { Content = "Hủy", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        cancel.Click += (_, _) => DialogResult = false;
        buttons.Children.Add(cancel);
        stack.Children.Add(buttons);
        Content = new ScrollViewer { Content = stack };
    }

    private static void AddField(StackPanel stack, string label, TextBox box)
    {
        stack.Children.Add(new TextBlock { Text = label, FontSize = 14, Margin = new Thickness(0, 12, 0, 4) });
        stack.Children.Add(box);
    }

    /// <summary>Số lượng nhập tay: chấp nhận cả dấu phẩy (vi-VN) lẫn dấu chấm.</summary>
    public static bool TryParseQty(string text, out double value)
    {
        text = text.Trim();
        if (string.IsNullOrEmpty(text)) { value = 0; return true; }
        if (double.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out value)) return true;
        return double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
    }

    private void Save()
    {
        if (!TryParseQty(_openingBox.Text, out var opening) ||
            !TryParseQty(_warnBox.Text, out var warn) ||
            !TryParseQty(_criticalBox.Text, out var critical))
        {
            MessageBox.Show("Tồn đầu / mức cảnh báo / mức nguy cấp phải là số.",
                "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            var group = (_groupBox.SelectedItem as ComboBoxItem)?.Tag as MaterialGroup? ?? MaterialGroup.Khac;
            if (_existing is null)
                SavedMaterial = _inv.AddMaterial(_codeBox.Text, _nameBox.Text, _unitBox.Text, group, opening, warn, critical);
            else
                _inv.UpdateMaterial(_existing.Id, _nameBox.Text, _unitBox.Text, group, warn, critical);
            AppState.MarkSaved();
            DialogResult = true;
        }
        catch (RuleException ex)
        {
            MessageBox.Show(ex.Message, "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
