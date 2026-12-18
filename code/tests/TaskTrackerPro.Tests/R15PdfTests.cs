using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R15 — PDF có dấu tiếng Việt: writer tự viết + font DejaVu nhúng (hướng (a)).
// Test trích text từ PDF tạo ra rồi so với chuỗi gốc có dấu; test đọc hồ sơ
// giấy phép (không hard-code tên thư viện/font vào test — tên font lấy từ
// chính font nhúng, giấy phép lấy từ hồ sơ FONT-RECORD.txt).
public sealed class R15PdfTests
{
    public const string PocText = "Nguyễn Văn Mẫu — Báo giá BG-000001 — 120.000.000 đ";

    [Fact]
    public void Export_PocString_RoundTripsVietnamese()
    {
        var pdf = PdfExport.Export("Báo giá BG-000001", new[] { PocText });
        var extracted = PdfTextExtractor.Extract(pdf);
        // Trích ra cả tiêu đề (dòng đầu) rồi mới tới thân.
        Assert.Equal(Normalize("Báo giá BG-000001 " + PocText), Normalize(extracted));
        Assert.Contains("Nguyễn Văn Mẫu", extracted);
        Assert.Contains("120.000.000 đ", extracted);
    }

    [Fact]
    public void Export_EmbedsDejaVuFontWithToUnicode()
    {
        var pdf = PdfExport.Export("Báo giá BG-000001", new[] { PocText });
        var ascii = Encoding.ASCII.GetString(pdf);
        Assert.Contains("/FontFile2", ascii);
        Assert.Contains("/ToUnicode", ascii);
        Assert.Contains("/Identity-H", ascii);
        Assert.Contains("DejaVuSans", ascii);
        Assert.Contains("DejaVuSans-Bold", ascii);
    }

    [Fact]
    public void Export_ValidPdfStructureA4()
    {
        var pdf = PdfExport.Export("Báo giá BG-000001", new[] { PocText });
        var ascii = Encoding.ASCII.GetString(pdf);
        Assert.StartsWith("%PDF-", ascii);
        Assert.Contains("%%EOF", ascii);
        Assert.Contains("/Type /Page", ascii);
        Assert.Contains("/MediaBox [0 0 595 842]", ascii);
    }

    [Fact]
    public void Export_UnsupportedCharacter_ThrowsArgumentException()
    {
        // Emoji ngoài BMP, font DejaVu không có — phải báo rõ, không lặng lẽ mất dấu.
        var ex = Assert.Throws<ArgumentException>(() =>
            PdfExport.Export("Tiêu đề", new[] { "Có emoji 😀 ở đây" }));
        Assert.Contains("U+1F600", ex.Message);
    }

    [Fact]
    public void Export_LicenseRecord_MatchesEmbeddedFont()
    {
        var record = ReadFontRecord();
        Assert.True(record.TryGetValue("Font", out var fontName), "Hồ sơ giấy phép thiếu dòng 'Font:'.");
        Assert.True(record.TryGetValue("License", out var license), "Hồ sơ giấy phép thiếu dòng 'License:'.");
        // Chỉ chấp nhận giấy phép cho phép nhúng/bán kèm phần mềm — danh sách này là
        // chính sách (không phải tên thư viện/font đã chọn).
        Assert.Contains(license, new[] { "Bitstream Vera", "SIL Open Font License", "MIT", "Apache-2.0" });
        Assert.Equal(PdfExport.EmbeddedFontFamilyName, fontName);
    }

    [Fact]
    public void Export_LongLine_WrapsAndRoundTrips()
    {
        var longLine = string.Join(" ", Enumerable.Repeat("vật tư gỗ sồi nhập khẩu", 20));
        var pdf = PdfExport.Export("Báo giá dài", new[] { longLine });
        var extracted = PdfTextExtractor.Extract(pdf);
        Assert.Equal(Normalize("Báo giá dài " + longLine), Normalize(extracted));
    }

    [Fact]
    public void Export_EmptyTitleAndLines_StillValidPdf()
    {
        var pdf = PdfExport.Export("", Array.Empty<string>());
        var ascii = Encoding.ASCII.GetString(pdf);
        Assert.StartsWith("%PDF-", ascii);
        Assert.Contains("%%EOF", ascii);
        Assert.Equal("", Normalize(PdfTextExtractor.Extract(pdf)));
    }

    [Fact]
    public void Export_MultiLineWindowsText_DoesNotThrow_AndRoundTrips()
    {
        // Việc 157 (R13e): văn bản Windows dùng "\r\n" LITERAL — KHÔNG dùng
        // Environment.NewLine (harness chạy trên Linux sẽ mù nếu dùng helper:
        // trên Linux Environment.NewLine = "\n", test pass cả với code cũ).
        var windowsText = "Khách hàng: Nguyễn Văn Mẫu\r\nDự án: Công trình R13e\r\nTổng cộng: 120.000.000 đ";
        var pdf = PdfExport.Export("Báo giá BG-R13E\r\n(mẫu)", new[] { windowsText });
        var extracted = PdfTextExtractor.Extract(pdf);
        Assert.Contains("Báo giá BG-R13E (mẫu)", extracted);
        Assert.Contains("Khách hàng: Nguyễn Văn Mẫu", extracted);
        Assert.Contains("Dự án: Công trình R13e", extracted);
        Assert.Contains("Tổng cộng: 120.000.000 đ", extracted);
        // Biến thể '\r' lẻ (Mac cổ điển) cũng phải xuất được, không ném.
        var loneCrPdf = PdfExport.Export("Tiêu đề", new[] { "Dòng một\rDòng hai" });
        var loneCrExtracted = PdfTextExtractor.Extract(loneCrPdf);
        Assert.Contains("Dòng một", loneCrExtracted);
        Assert.Contains("Dòng hai", loneCrExtracted);
    }

    private static Dictionary<string, string> ReadFontRecord()
    {
        var assembly = typeof(PdfExport).Assembly;
        var names = assembly.GetManifestResourceNames();
        var resourceName = Assert.Single(names, n => n.EndsWith("FONT-RECORD.txt", StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var record = new Dictionary<string, string>(StringComparer.Ordinal);
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            var colon = line.IndexOf(':');
            if (colon > 0) record[line[..colon].Trim()] = line[(colon + 1)..].Trim();
        }

        return record;
    }

    private static string Normalize(string text) =>
        Regex.Replace(text, "\\s+", " ").Trim();

    /// <summary>
    /// Trích text tối thiểu, chỉ dùng trong test: giải nén các stream FlateDecode,
    /// đọc ToUnicode CMap (bfchar) rồi giải mã các chuỗi hex trong toán tử Tj.
    /// Không dùng chung code với writer (độc lập, để bắt lỗi writer).
    /// </summary>
    private static class PdfTextExtractor
    {
        public static string Extract(byte[] pdf)
        {
            var cmap = new Dictionary<int, string>();
            var output = new StringBuilder();
            var text = Encoding.Latin1.GetString(pdf);
            var pos = 0;
            while (true)
            {
                var streamAt = text.IndexOf("stream\n", pos, StringComparison.Ordinal);
                if (streamAt < 0) break;
                var dataStart = streamAt + "stream\n".Length;
                var lengthAt = text.LastIndexOf("/Length ", dataStart, Math.Min(dataStart, 300), StringComparison.Ordinal);
                if (lengthAt < 0) break;
                var lengthEnd = lengthAt + "/Length ".Length;
                var digits = new string(text[lengthEnd..].TakeWhile(char.IsDigit).ToArray());
                if (!int.TryParse(digits, out var length)) break;
                var raw = pdf.AsSpan(dataStart, Math.Min(length, pdf.Length - dataStart)).ToArray();
                var endAt = text.IndexOf("\nendstream", dataStart, StringComparison.Ordinal);
                pos = endAt < 0 ? pdf.Length : endAt + 1 + "endstream".Length;
                var plain = InflateOrRaw(raw);
                // Bỏ stream nhị phân (FontFile2): dữ liệu font giải nén chứa byte
                // điều khiển/byte cao, không bao giờ là content stream hay CMap.
                if (plain.Any(b => (b < 0x20 && b != 0x0A && b != 0x0D && b != 0x09) || b >= 0x7F))
                    continue;
                var decoded = Encoding.Latin1.GetString(plain);
                if (decoded.Contains("begincmap", StringComparison.Ordinal))
                {
                    foreach (Match m in Regex.Matches(decoded, "<([0-9A-Fa-f]+)>\\s+<([0-9A-Fa-f]+)>"))
                    {
                        var cid = Convert.ToInt32(m.Groups[1].Value, 16);
                        var code = Convert.ToInt32(m.Groups[2].Value, 16);
                        cmap[cid] = char.ConvertFromUtf32(code);
                    }
                }
                else if (decoded.Contains("Tj", StringComparison.Ordinal))
                {
                    foreach (Match m in Regex.Matches(decoded, "<([0-9A-Fa-f]+)>\\s*Tj"))
                    {
                        var hex = m.Groups[1].Value;
                        for (var i = 0; i + 1 < hex.Length; i += 4)
                        {
                            var cid = int.Parse(hex.AsSpan(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                            output.Append(cmap.TryGetValue(cid, out var ch) ? ch : "?");
                        }

                        output.Append('\n');
                    }
                }
            }

            return output.ToString();
        }

        private static byte[] InflateOrRaw(byte[] raw)
        {
            try
            {
                using var input = new MemoryStream(raw);
                using var zlib = new ZLibStream(input, CompressionMode.Decompress);
                using var output = new MemoryStream();
                zlib.CopyTo(output);
                return output.ToArray();
            }
            catch
            {
                return raw;
            }
        }
    }
}
