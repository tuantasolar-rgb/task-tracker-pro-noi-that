// V1.1: ảnh mẫu giữ chỗ — khung màu + chữ "[MẪU]" + nhãn loại ảnh (TRƯỚC/TRONG/SAU),
// render bằng WPF imaging (không dùng System.Drawing), ghi PNG vào thư mục ảnh.
// Hàm này được truyền vào SampleDataService qua delegate để Core không phụ thuộc WPF.

using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TaskTrackerPro.Wpf;

public static class SamplePlaceholderImage
{
    /// <summary>Tạo file ảnh giữ chỗ. Trả về đường dẫn tương đối trong kho ảnh (vd "mau/mau_truoc_01.png").</summary>
    public static string Create(string directory, string fileName, string kindLabel)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, fileName);
        // Khung màu theo loại ảnh: Trước = xanh dương, Trong = cam, Sau = xanh lá — nền tối, chữ sáng.
        var bg = kindLabel switch
        {
            "TRƯỚC" => Color.FromRgb(0x1E, 0x3A, 0x5F),
            "TRONG" => Color.FromRgb(0x5F, 0x3A, 0x1E),
            _ => Color.FromRgb(0x1E, 0x5F, 0x3A)
        };
        const int w = 640, h = 360;
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(bg), null, new Rect(0, 0, w, h));
            dc.DrawRectangle(null, new Pen(new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B)), 6), new Rect(3, 3, w - 6, h - 6));
            var title = new FormattedText("[MẪU]", System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                64, Brushes.White, 1.0);
            dc.DrawText(title, new Point((w - title.Width) / 2, 110));
            var label = new FormattedText("Ảnh " + kindLabel + " — giữ chỗ", System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                28, Brushes.White, 1.0);
            dc.DrawText(label, new Point((w - label.Width) / 2, 200));
            var note = new FormattedText("Không phải ảnh thật", System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                20, new SolidColorBrush(Color.FromRgb(0xC6, 0xCB, 0xD8)), 1.0);
            dc.DrawText(note, new Point((w - note.Width) / 2, 250));
        }
        var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(path);
        enc.Save(fs);
        // Đường dẫn tương đối trong kho ảnh: thư mục "mau" nằm ngay dưới thư mục gốc kho ảnh.
        return "mau/" + fileName;
    }
}
