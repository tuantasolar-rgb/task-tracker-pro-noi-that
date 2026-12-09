// Hộp import Excel danh mục vật tư (V1.3-7) — 4 bước trong 1 hộp thoại:
// 1. Chọn file .xlsx (tối đa 2.000 dòng/lần) + link "Tải file mẫu".
// 2. Xem trước: 10 dòng đầu hợp lệ + toàn bộ dòng lỗi tô đỏ.
// 3. Xác nhận: nút "Nhập N dòng hợp lệ" — dòng lỗi bị bỏ qua, không chặn cả đợt.
// 4. Kết quả: "Đã nhập N vật tư · Bỏ qua M dòng lỗi" + danh sách dòng lỗi.

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public sealed class ImportDialog : Window
{
    private readonly InventoryService _inv = AppState.Inventory;
    private ImportPreview? _preview;
    private string _path = "";

    private readonly StackPanel _step1 = new();
    private readonly StackPanel _step2 = new() { Visibility = Visibility.Collapsed };
    private readonly StackPanel _step3 = new() { Visibility = Visibility.Collapsed };
    private readonly TextBlock _fileText = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
    private readonly TextBlock _previewText = new() { FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _previewList = new();
    private Button _confirmButton = null!;
    private readonly TextBlock _resultText = new() { FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _resultList = new();

    public ImportDialog()
    {
        Title = "Import Excel — danh mục vật tư";
        Width = 640; Height = 640; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (SolidColorBrush)Application.Current.Resources["AppBg"];
        var stack = new StackPanel { Margin = new Thickness(24) };

        // Bước 1: chọn file + tải file mẫu.
        _step1.Children.Add(new TextBlock { Text = "Bước 1 — Chọn file .xlsx", FontSize = 16, FontWeight = FontWeights.Bold });
        _step1.Children.Add(new TextBlock
        {
            Text = "File đúng 7 cột: Mã | Tên | Đơn vị | Nhóm | Tồn đầu | Mức cảnh báo | Mức nguy cấp. Tối đa 2.000 dòng/lần.",
            FontSize = 14,
            Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"],
            Margin = new Thickness(0, 4, 0, 12),
            TextWrapping = TextWrapping.Wrap
        });
        var row1 = new StackPanel { Orientation = Orientation.Horizontal };
        row1.Children.Add(ViewHelper.ActionButton("Chọn file .xlsx", ChooseFile, primary: true));
        row1.Children.Add(ViewHelper.ActionButton("Tải file mẫu", DownloadTemplate));
        _step1.Children.Add(row1);
        _step1.Children.Add(_fileText);

        // Bước 2: xem trước + xác nhận.
        _step2.Children.Add(new TextBlock { Text = "Bước 2 — Xem trước", FontSize = 16, FontWeight = FontWeights.Bold });
        _step2.Children.Add(_previewText);
        var scroll = new ScrollViewer { MaxHeight = 320, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        scroll.Content = _previewList;
        _step2.Children.Add(scroll);
        var row2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        _confirmButton = ViewHelper.ActionButton("Nhập 0 dòng hợp lệ", ConfirmImport, primary: true);
        row2.Children.Add(_confirmButton);
        var backBtn = new Button { Content = "Chọn file khác", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        backBtn.Click += (_, _) => ChooseFile();
        row2.Children.Add(backBtn);
        _step2.Children.Add(row2);

        // Bước 4: kết quả (bước 3 là nút xác nhận ở trên).
        _step3.Children.Add(new TextBlock { Text = "Kết quả", FontSize = 16, FontWeight = FontWeights.Bold });
        _step3.Children.Add(_resultText);
        var scroll3 = new ScrollViewer { MaxHeight = 320, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        scroll3.Content = _resultList;
        _step3.Children.Add(scroll3);
        var closeBtn = new Button { Content = "Xem kho", Style = (Style)Application.Current.Resources["PrimaryButton"], Margin = new Thickness(0, 16, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        closeBtn.Click += (_, _) => DialogResult = true;
        _step3.Children.Add(closeBtn);

        stack.Children.Add(_step1);
        stack.Children.Add(_step2);
        stack.Children.Add(_step3);
        Content = new ScrollViewer { Content = stack };
    }

    private void ChooseFile()
    {
        var dlg = new OpenFileDialog { Filter = "File Excel (*.xlsx)|*.xlsx", Title = "Chọn file danh mục vật tư" };
        if (dlg.ShowDialog() != true) return;
        _path = dlg.FileName;
        _fileText.Text = "Đã chọn: " + _path;
        try
        {
            using var stream = File.OpenRead(_path);
            _preview = _inv.PreviewImport(stream);
        }
        catch (RuleException ex)
        {
            MessageBox.Show(ex.Message, "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        ShowPreview();
    }

    private void ShowPreview()
    {
        var p = _preview!;
        _previewText.Text = $"{p.ValidRows.Count} dòng hợp lệ · {p.Errors.Count} dòng lỗi";
        _previewList.Children.Clear();
        foreach (var row in p.ValidRows.Take(10))
            _previewList.Children.Add(new TextBlock
            {
                Text = $"Dòng {row.RowNumber}: {row.Code} — {row.Name} ({row.Unit}) · Nhóm {MaterialGroupNames.NameOf(row.Group)} · Tồn đầu {InventoryService.FormatQty(row.OpeningStock)}",
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 4),
                TextWrapping = TextWrapping.Wrap
            });
        if (p.ValidRows.Count > 10)
            _previewList.Children.Add(new TextBlock { Text = $"…và {p.ValidRows.Count - 10} dòng hợp lệ nữa.", FontSize = 14, Foreground = (SolidColorBrush)Application.Current.Resources["TextSub"] });
        foreach (var e in p.Errors)
            _previewList.Children.Add(new TextBlock
            {
                Text = $"Dòng {e.RowNumber} (mã “{e.Code}”): {e.Reason}",
                FontSize = 14,
                Foreground = (SolidColorBrush)Application.Current.Resources["RedText"],
                Margin = new Thickness(0, 0, 0, 4),
                TextWrapping = TextWrapping.Wrap
            });
        _confirmButton.Content = $"Nhập {p.ValidRows.Count} dòng hợp lệ" +
            (p.Errors.Count > 0 ? $", bỏ qua {p.Errors.Count} dòng lỗi" : "");
        _confirmButton.IsEnabled = p.ValidRows.Count > 0;
        _step1.Visibility = Visibility.Collapsed;
        _step3.Visibility = Visibility.Collapsed;
        _step2.Visibility = Visibility.Visible;
    }

    private void ConfirmImport()
    {
        var p = _preview!;
        var (inserted, skipped) = _inv.ImportValidRows(p.ValidRows);
        AppState.MarkSaved();
        var totalErrors = p.Errors.Count + skipped;
        _resultText.Text = $"Đã nhập {inserted} vật tư · Bỏ qua {totalErrors} dòng lỗi";
        _resultList.Children.Clear();
        foreach (var e in p.Errors)
            _resultList.Children.Add(new TextBlock
            {
                Text = $"Dòng {e.RowNumber} (mã “{e.Code}”): {e.Reason}",
                FontSize = 14,
                Foreground = (SolidColorBrush)Application.Current.Resources["RedText"],
                Margin = new Thickness(0, 0, 0, 4),
                TextWrapping = TextWrapping.Wrap
            });
        if (skipped > 0)
            _resultList.Children.Add(new TextBlock
            {
                Text = $"{skipped} dòng bị bỏ qua vì mã đã có trong kho từ lúc xem trước tới lúc nhập.",
                FontSize = 14,
                Foreground = (SolidColorBrush)Application.Current.Resources["RedText"],
                TextWrapping = TextWrapping.Wrap
            });
        _step2.Visibility = Visibility.Collapsed;
        _step3.Visibility = Visibility.Visible;
    }

    private void DownloadTemplate()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "File Excel (*.xlsx)|*.xlsx",
            FileName = "mau-danh-muc-vat-tu.xlsx",
            Title = "Lưu file mẫu danh mục vật tư"
        };
        if (dlg.ShowDialog() != true) return;
        _inv.BuildTemplate(dlg.FileName);
        MessageBox.Show("Đã tạo file mẫu: " + dlg.FileName, "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
