// R15 — WpfSmokeTest: xuất PDF có dấu tiếng Việt (PrintService.ExportPdf):
// file ghi được, header %PDF, font DejaVu nhúng, kích thước lớn do nhúng font.
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// Trích text đầy đủ được kiểm ở xUnit (R15PdfTests) + PoC bằng pdftotext trên VM.
using System.IO;
using System.Text;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R15UiChecks
{
    public static void RunR15Checks(CheckRunner runner, string tempDir)
    {
        runner.Check("R15a ExportPdf ghi duoc file PDF co dau (header %PDF + font DejaVu nhung)", () =>
        {
            var path = Path.Combine(tempDir, "R15-PoC.pdf");
            var ok = PrintService.ExportPdf(
                "Báo giá BG-000001",
                "Nguyễn Văn Mẫu — Báo giá BG-000001 — 120.000.000 đ",
                path);
            if (!ok) return false;
            if (!File.Exists(path)) return false;
            var bytes = File.ReadAllBytes(path);
            // Font nhúng toàn bộ (Regular + Bold) nên file phải lớn hơn 100KB.
            if (bytes.Length < 100_000) return false;
            if (Encoding.ASCII.GetString(bytes, 0, 5) != "%PDF-") return false;
            var ascii = Encoding.ASCII.GetString(bytes);
            return ascii.Contains("DejaVuSans", StringComparison.Ordinal)
                && ascii.Contains("/ToUnicode", StringComparison.Ordinal)
                && ascii.Contains("/FontFile2", StringComparison.Ordinal);
        });
    }
}
