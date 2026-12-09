// Hộp chi tiết vật tư (V1.3-2): tên/mã/nhóm/đơn vị + Tồn = Tồn đầu + Đã nhập − Đã xuất
// (đủ 3 số) + 2 mức + 5 phiếu gần nhất + nút Nhập/Xuất đã chọn sẵn vật tư.
// Luồng S3 → S8 (V1.3-6): hiện thêm 1 dòng kết quả kiểm tra tồn theo đề xuất báo thiếu.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public sealed class MaterialDetailDialog : Window
{
    public SlipType? SlipAction { get; private set; }
    /// <summary>Việc gắn đề xuất báo thiếu (luồng S3 → S8) — S10 Xuất kho chọn sẵn việc này.</summary>
    public long? SlipTaskId { get; private set; }

    private readonly Material _material;
    private readonly InventoryService _inv = AppState.Inventory;
    private readonly bool _isManager = AppState.Tasks.CurrentUser.Role == Role.QuanLy;

    public MaterialDetailDialog(long materialId, long? checkTaskId = null, string? checkName = null)
    {
        _material = _inv.GetMaterial(materialId) ?? throw new RuleException("Vật tư không tồn tại.");
        SlipTaskId = checkTaskId;
        Title = "Chi tiết vật tư";
        Width = 560; Height = 640; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];

        var m = _material;
        var stock = _inv.CurrentStock(m.Id);
        var (totalIn, totalOut) = _inv.SlipTotals(m.Id);
        var status = InventoryService.StatusOf(stock, m.WarnLevel, m.CriticalLevel);

        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(new TextBlock { Text = m.Name, FontSize = 20, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
        stack.Children.Add(new TextBlock { Text = $"{m.Code} · {MaterialGroupNames.NameOf(m.Group)} · Đơn vị: {m.Unit}", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"], Margin = new Thickness(0, 4, 0, 0) });
        stack.Children.Add(new TextBlock
        {
            Text = $"Tồn hiện tại: {InventoryService.FormatQty(stock)} {m.Unit} = Tồn đầu {InventoryService.FormatQty(m.OpeningStock)} + Đã nhập {InventoryService.FormatQty(totalIn)} − Đã xuất {InventoryService.FormatQty(totalOut)}",
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 16, 0, 0),
            TextWrapping = TextWrapping.Wrap
        });
        stack.Children.Add(new TextBlock
        {
            Text = "Trạng thái: " + StockStatusNames.NameOf(status) +
                   (m.WarnLevel > 0 || m.CriticalLevel > 0
                       ? $" (cảnh báo ≤ {InventoryService.FormatQty(m.WarnLevel)} · nguy cấp ≤ {InventoryService.FormatQty(m.CriticalLevel)})" : ""),
            FontSize = 14,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            Margin = new Thickness(0, 4, 0, 0),
            TextWrapping = TextWrapping.Wrap
        });

        // V1.3-6: 1 dòng kết quả kiểm tra tồn theo đề xuất báo thiếu vừa bấm "Kiểm tra kho".
        if (checkTaskId is not null && checkName is not null)
        {
            var checkText = stock > 0
                ? $"Kho còn {InventoryService.FormatQty(stock)} {m.Unit} — bấm Xuất kho để xuất cho việc này."
                : "Kho đã hết — giữ nguyên báo thiếu, đã đưa vào danh sách Cần mua.";
            stack.Children.Add(new TextBlock
            {
                Text = checkText,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = stock > 0
                    ? (SolidColorBrush)Application.Current.Resources["CyanText"]
                    : (SolidColorBrush)Application.Current.Resources["RedText"],
                Margin = new Thickness(0, 12, 0, 0),
                TextWrapping = TextWrapping.Wrap
            });
        }

        stack.Children.Add(new TextBlock { Text = "5 phiếu gần nhất", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 20, 0, 8) });
        var slips = _inv.RecentSlips(m.Id, 5);
        if (slips.Count == 0)
            stack.Children.Add(new TextBlock { Text = "Chưa có phiếu nào.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
        foreach (var s in slips)
            stack.Children.Add(new TextBlock
            {
                Text = $"{s.Code} · {SlipTypeNames.NameOf(s.Type)} {InventoryService.FormatQty(s.Quantity)} {m.Unit} · {s.SlipDate:dd/MM/yyyy}" +
                       (s.TaskId is null ? "" : $" · Việc: {AppState.Tasks.GetTask(s.TaskId.Value)?.Title ?? ""}"),
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 4),
                TextWrapping = TextWrapping.Wrap
            });

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 24, 0, 0) };
        if (_isManager)
        {
            var inBtn = ViewHelper.ActionButton("Nhập kho", () => { SlipAction = SlipType.Nhap; SlipTaskId = null; DialogResult = true; }, primary: true);
            var outBtn = ViewHelper.ActionButton("Xuất kho", () => { SlipAction = SlipType.Xuat; DialogResult = true; });
            var editBtn = ViewHelper.ActionButton("Sửa", () => { EditRequested = true; DialogResult = true; });
            buttons.Children.Add(inBtn); buttons.Children.Add(outBtn); buttons.Children.Add(editBtn);
            // F2 (V1.3-5): vật tư đã dùng thì ẨN nút "Xóa", hiện đúng câu thiết kế —
            // không hiện rồi mới chặn bằng MessageBox. Kiểm tra bằng đúng 2 điều kiện
            // của InventoryService.DeleteMaterial (phiếu kho / đề xuất-báo thiếu).
            if (_inv.IsMaterialInUse(m.Id))
                stack.Children.Add(new TextBlock
                {
                    Text = "Đã có phiếu/báo thiếu gắn vào — không xóa được.",
                    FontSize = 14,
                    Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
                    Margin = new Thickness(0, 12, 0, 0),
                    TextWrapping = TextWrapping.Wrap
                });
            else
            {
                var delBtn = new Button { Content = "Xóa", Style = (Style)Application.Current.Resources["DangerTextButton"], Margin = new Thickness(0, 0, 12, 0) };
                delBtn.Click += (_, _) => DeleteMaterial();
                buttons.Children.Add(delBtn);
            }
        }
        var closeBtn = new Button { Content = "Đóng", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        closeBtn.Click += (_, _) => DialogResult = false;
        buttons.Children.Add(closeBtn);
        stack.Children.Add(buttons);
        Content = new ScrollViewer { Content = stack };
    }

    public bool EditRequested { get; private set; }

    private void DeleteMaterial()
    {
        if (MessageBox.Show($"Xóa vật tư “{_material.Name}” ({_material.Code})?", "Xóa vật tư",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            _inv.DeleteMaterial(_material.Id);
            AppState.MarkSaved();
            DialogResult = false;
        }
        catch (RuleException ex)
        {
            // V1.3-5: đã có phiếu/báo thiếu gắn vào → báo rõ, không xóa.
            MessageBox.Show(ex.Message, "Không xóa được", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
