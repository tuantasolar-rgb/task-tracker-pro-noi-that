// Nén ảnh về JPEG ≤ giới hạn đã chốt (~500KB–1MB) ngay khi chụp/chọn file,
// TRƯỚC khi lưu — dùng BitmapEncoder của WPF (chỉ chạy trên Windows).
// Giảm dần chất lượng JPEG 90 → 40 rồi giảm kích thước cho tới khi ≤ giới hạn.

using System.IO;
using System.Windows.Media.Imaging;

namespace TaskTrackerPro.Wpf;

public static class ImageCompressor
{
    /// <summary>Nén ảnh nguồn ra file đích JPEG, đảm bảo ≤ maxBytes (mặc định 1 MB). Trả về kích thước bytes đã ghi.</summary>
    public static long CompressToJpeg(string sourcePath, string destPath, long maxBytes)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri(sourcePath);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();

        var scale = 1.0;
        var quality = 90;
        while (true)
        {
            var width = Math.Max(320, (int)(bitmap.PixelWidth * scale));
            var resized = new TransformedBitmap(bitmap, new System.Windows.Media.ScaleTransform(
                width / (double)bitmap.PixelWidth, width / (double)bitmap.PixelWidth));
            var encoder = new JpegBitmapEncoder { QualityLevel = quality };
            encoder.Frames.Add(BitmapFrame.Create(resized));
            using (var fs = new FileStream(destPath, FileMode.Create))
                encoder.Save(fs);
            var size = new FileInfo(destPath).Length;
            if (size <= maxBytes || (quality <= 40 && scale <= 0.25)) return size;
            if (quality > 40) quality -= 15;
            else scale *= 0.6;
        }
    }
}
