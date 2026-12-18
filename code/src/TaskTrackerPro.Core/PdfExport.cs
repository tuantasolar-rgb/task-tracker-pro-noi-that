using System.IO.Compression;
using System.Text;

namespace TaskTrackerPro.Core;

/// <summary>
/// R15 — Xuất PDF có dấu tiếng Việt (hướng (a), quyết xem viec-125/r15/QUYET-CHON-PDF.md):
/// font DejaVu Sans nhúng toàn bộ (giấy phép Bitstream Vera — xem Fonts/FONT-RECORD.txt
/// và Fonts/LICENSE-DejaVu.txt) + writer PDF tự viết (Type0/Identity-H + ToUnicode CMap).
/// Không dùng SimplePdfWriter cũ (Helvetica/WinAnsi + StripDiacritics nên mất dấu),
/// không thêm thư viện PDF ngoài (đúng quyết kiến trúc A-K6, kế hoạch §1.1).
///
/// Giới hạn giữ nguyên theo kế hoạch §1.2: PDF chỉ có chữ (không nhúng ảnh).
/// Ký tự nào font không có thì ném <see cref="ArgumentException"/> ghi rõ ký tự —
/// không lặng lẽ thay bằng dấu "?" hay bỏ dấu (không mất dữ liệu im lặng).
/// API cho R13 (S12) và R16 (S14) dùng sau: chỉ cần chuẩn bị các dòng text rồi gọi
/// <see cref="Export"/>; xuất PDF hợp đồng A4 đầy đủ (canh lề, bảng, nhiều trang
/// chi tiết) là việc của R16, không thuộc R15.
/// </summary>
public static class PdfExport
{
    // Khổ A4 theo điểm PDF (1pt = 1/72 inch).
    private const int PageWidth = 595;
    private const int PageHeight = 842;
    private const int Margin = 56;
    private const int TitleSize = 16;
    private const int BodySize = 12;

    private static readonly Lazy<TtfFont> RegularFont = new(() => TtfFont.Load("DejaVuSans.ttf"));
    private static readonly Lazy<TtfFont> BoldFont = new(() => TtfFont.Load("DejaVuSans-Bold.ttf"));

    /// <summary>Tên họ font đang nhúng (đọc từ bảng name của file TTF, không hard-code).</summary>
    public static string EmbeddedFontFamilyName => RegularFont.Value.FamilyName;

    /// <summary>
    /// Xuất PDF A4: tiêu đề in đậm, thân in thường, font DejaVu nhúng toàn bộ.
    /// Dòng dài tự ngắt theo lề; hết trang tự sang trang mới.
    /// </summary>
    public static byte[] Export(string title, IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(lines);

        var wrapped = new List<TextLine>();
        var titleText = NormalizeLine(title).Replace('\n', ' ');
        if (!string.IsNullOrWhiteSpace(titleText))
        {
            foreach (var part in Wrap(titleText, BoldFont.Value, TitleSize))
                wrapped.Add(new TextLine(BoldFont.Value, TitleSize, part));
        }

        foreach (var raw in lines)
        {
            ArgumentNullException.ThrowIfNull(raw);
            foreach (var part in NormalizeLine(raw).Split('\n'))
            {
                // Dòng trống vẫn giữ (xuống dòng trắng) — Wrap trả về 1 phần tử rỗng.
                foreach (var piece in Wrap(part, RegularFont.Value, BodySize))
                    wrapped.Add(new TextLine(RegularFont.Value, BodySize, piece));
            }
        }

        var pages = Paginate(wrapped);
        return BuildPdf(pages);
    }

    // Việc 157 (R13e): chuẩn hóa xuống dòng TRƯỚC khi Split — văn bản Windows
    // chứa "\r\n" (RenderPdfText nối Environment.NewLine; TextBox.Text luôn trả
    // "\r\n") làm GlyphId('\r') ném ở :385. Thay "\r\n"→"\n" rồi "\r" lẻ→"\n":
    // 1 chỗ chữa cả 3 màn S12/S14/S17 + tiêu đề + mọi caller sau này.
    private static string NormalizeLine(string line) =>
        line.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\t", "    ").TrimEnd('\r');

    private sealed record TextLine(TtfFont Font, int Size, string Text);

    private sealed record PlacedLine(TtfFont Font, int Size, int Y, string Text);

    /// <summary>Ngắt dòng theo lề (tham lam theo từ; từ dài hơn lề thì chẻ theo ký tự).</summary>
    private static List<string> Wrap(string text, TtfFont font, int size)
    {
        // Độ rộng tính theo thang 1000 (như Width1000) — không dùng UnitsPerEm ở đây.
        var maxWidth = ((PageWidth - (2 * Margin)) * 1000) / size;
        var result = new List<string>();
        if (text.Length == 0)
        {
            result.Add("");
            return result;
        }

        var current = new StringBuilder();
        var currentWidth = 0;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var wordWidth = font.TextWidth1000(word);
            if (current.Length > 0 && currentWidth + font.SpaceWidth1000 + wordWidth > maxWidth)
            {
                result.Add(current.ToString());
                current.Clear();
                currentWidth = 0;
            }

            foreach (var rune in word.EnumerateRunes())
            {
                var glyphWidth = font.Width1000(font.GlyphId(rune));
                if (currentWidth + glyphWidth > maxWidth && current.Length > 0)
                {
                    result.Add(current.ToString());
                    current.Clear();
                    currentWidth = 0;
                }

                current.Append(rune.ToString());
                currentWidth += glyphWidth;
            }

            if (currentWidth + font.SpaceWidth1000 <= maxWidth)
            {
                current.Append(' ');
                currentWidth += font.SpaceWidth1000;
            }
        }

        result.Add(current.ToString().TrimEnd());
        return result;
    }

    private static List<List<PlacedLine>> Paginate(List<TextLine> lines)
    {
        var pages = new List<List<PlacedLine>> { new() };
        var y = PageHeight - 72;
        foreach (var line in lines)
        {
            var leading = (line.Size * 3) / 2;
            if (y - leading < Margin && pages[^1].Count > 0)
            {
                pages.Add(new List<PlacedLine>());
                y = PageHeight - 72;
            }

            pages[^1].Add(new PlacedLine(line.Font, line.Size, y, line.Text));
            y -= leading;
        }

        return pages;
    }

    // Số object cố định: 1 Catalog, 2 Pages, 3–7 font thường, 8–12 font đậm,
    // từ 13 trở đi mỗi trang chiếm 2 object (Page, Contents).
    private static byte[] BuildPdf(List<List<PlacedLine>> pages)
    {
        var regular = RegularFont.Value;
        var bold = BoldFont.Value;
        var usedRegular = new HashSet<int>();
        var usedBold = new HashSet<int>();
        foreach (var page in pages)
        {
            foreach (var line in page)
            {
                var used = line.Font == bold ? usedBold : usedRegular;
                foreach (var rune in line.Text.EnumerateRunes())
                    used.Add(line.Font.GlyphId(rune));
            }
        }

        var objects = new Dictionary<int, byte[]>
        {
            [1] = Ascii("<< /Type /Catalog /Pages 2 0 R >>"),
            [2] = Ascii("<< /Type /Pages /Kids [" +
                string.Join(" ", pages.Select((_, i) => $"{13 + (i * 2)} 0 R")) +
                $"] /Count {pages.Count} >>"),
            [3] = Ascii(FontType0(regular, 4, 6)),
            [4] = Ascii(CidFont(regular, 5, usedRegular)),
            [5] = Ascii(FontDescriptor(regular, 7)),
            [6] = StreamObject(ToUnicodeCMap(regular)),
            [7] = FontFileObject(regular),
            [8] = Ascii(FontType0(bold, 9, 11)),
            [9] = Ascii(CidFont(bold, 10, usedBold)),
            [10] = Ascii(FontDescriptor(bold, 12)),
            [11] = StreamObject(ToUnicodeCMap(bold)),
            [12] = FontFileObject(bold),
        };

        for (var i = 0; i < pages.Count; i++)
        {
            var pageObj = 13 + (i * 2);
            var contentObj = pageObj + 1;
            objects[pageObj] = Ascii(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth} {PageHeight}] " +
                $"/Resources << /Font << /F1 3 0 R /F2 8 0 R >> >> /Contents {contentObj} 0 R >>");
            objects[contentObj] = StreamObject(ContentStream(pages[i], bold));
        }

        var buffer = new List<byte>();
        void WriteAscii(string text) => buffer.AddRange(Encoding.ASCII.GetBytes(text));
        void WriteBytes(byte[] bytes) => buffer.AddRange(bytes);

        WriteAscii("%PDF-1.4\n");
        var offsets = new List<long>();
        for (var n = 1; n <= objects.Count; n++)
        {
            offsets.Add(buffer.Count);
            WriteAscii($"{n} 0 obj\n");
            WriteBytes(objects[n]);
            WriteAscii("\nendobj\n");
        }

        var xrefAt = buffer.Count;
        WriteAscii($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
            WriteAscii($"{offset:D10} 00000 n \n");
        WriteAscii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefAt}\n%%EOF\n");
        return buffer.ToArray();
    }

    private static string FontType0(TtfFont font, int descendant, int toUnicode) =>
        $"<< /Type /Font /Subtype /Type0 /BaseFont /{font.PostScriptName} " +
        $"/Encoding /Identity-H /DescendantFonts [{descendant} 0 R] /ToUnicode {toUnicode} 0 R >>";

    private static string CidFont(TtfFont font, int descriptor, HashSet<int> usedGlyphs)
    {
        var widths = string.Join(" ", usedGlyphs.OrderBy(g => g)
            .Select(g => $"{g} [{font.Width1000(g)}]"));
        return $"<< /Type /Font /Subtype /CIDFontType2 /BaseFont /{font.PostScriptName} " +
            $"/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> " +
            $"/FontDescriptor {descriptor} 0 R /DW 500 /W [{widths}] >>";
    }

    private static string FontDescriptor(TtfFont font, int fontFile)
    {
        var bbox = font.BoundingBox1000;
        return $"<< /Type /FontDescriptor /FontName /{font.PostScriptName} /Flags 32 " +
            $"/FontBBox [{bbox[0]} {bbox[1]} {bbox[2]} {bbox[3]}] /ItalicAngle 0 " +
            $"/Ascent {font.Ascent1000} /Descent {font.Descent1000} " +
            $"/CapHeight {font.CapHeight1000} /StemV 80 /FontFile2 {fontFile} 0 R >>";
    }

    /// <summary>ToUnicode CMap: ánh xạ glyph ID → Unicode để trích text/ tìm kiếm được.</summary>
    private static byte[] ToUnicodeCMap(TtfFont font)
    {
        var text = new StringBuilder();
        text.Append("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n");
        text.Append("/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n");
        text.Append("/CMapName /Adobe-Identity-UCS def\n/CMapType 2 def\n");
        text.Append("1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n");
        var entries = font.GlyphToUnicode.OrderBy(e => e.Key).ToList();
        for (var i = 0; i < entries.Count; i += 100)
        {
            var chunk = entries.Skip(i).Take(100).ToList();
            text.Append($"{chunk.Count} beginbfchar\n");
            foreach (var (glyph, code) in chunk)
                text.Append($"<{glyph:X4}> <{code:X4}>\n");
            text.Append("endbfchar\n");
        }

        text.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n");
        return Encoding.ASCII.GetBytes(text.ToString());
    }

    private static byte[] ContentStream(List<PlacedLine> page, TtfFont bold)
    {
        var text = new StringBuilder();
        foreach (var line in page)
        {
            if (line.Text.Length == 0) continue;
            var fontRef = line.Font == bold ? "F2" : "F1";
            var hex = new StringBuilder(line.Text.Length * 4);
            foreach (var rune in line.Text.EnumerateRunes())
                hex.Append(line.Font.GlyphId(rune).ToString("X4"));
            text.Append($"BT /{fontRef} {line.Size} Tf {Margin} {line.Y} Td <{hex}> Tj ET\n");
        }

        return Encoding.ASCII.GetBytes(text.ToString());
    }

    private static byte[] StreamObject(byte[] plain)
    {
        var compressed = Compress(plain);
        var head = Encoding.ASCII.GetBytes(
            $"<< /Length {compressed.Length} /Filter /FlateDecode >>\nstream\n");
        var tail = Encoding.ASCII.GetBytes("\nendstream");
        return head.Concat(compressed).Concat(tail).ToArray();
    }

    private static byte[] FontFileObject(TtfFont font)
    {
        var compressed = Compress(font.RawBytes);
        var head = Encoding.ASCII.GetBytes(
            $"<< /Length {compressed.Length} /Filter /FlateDecode /Length1 {font.RawBytes.Length} >>\nstream\n");
        var tail = Encoding.ASCII.GetBytes("\nendstream");
        return head.Concat(compressed).Concat(tail).ToArray();
    }

    private static byte[] Compress(byte[] plain)
    {
        using var input = new MemoryStream(plain);
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Optimal, leaveOpen: true))
            input.CopyTo(zlib);
        return output.ToArray();
    }

    private static byte[] Ascii(string text) => Encoding.ASCII.GetBytes(text);

    /// <summary>
    /// Đọc tối thiểu file TTF: cmap (format 4, BMP) để ánh xạ Unicode → glyph,
    /// hmtx để lấy độ rộng, head/hhea/maxp/OS/2 để lấy chỉ số cho FontDescriptor.
    /// Không cần thư viện đọc font ngoài.
    /// </summary>
    private sealed class TtfFont
    {
        private readonly Dictionary<int, int> _cmap;
        private readonly int[] _advances;
        private readonly int _numberOfHMetrics;

        private TtfFont(
            byte[] raw,
            Dictionary<int, int> cmap,
            int[] advances,
            int numberOfHMetrics,
            int unitsPerEm,
            int numGlyphs,
            string familyName,
            string postScriptName,
            int ascent,
            int descent,
            int capHeight,
            int[] bbox)
        {
            RawBytes = raw;
            _cmap = cmap;
            _advances = advances;
            _numberOfHMetrics = numberOfHMetrics;
            UnitsPerEm = unitsPerEm;
            NumGlyphs = numGlyphs;
            FamilyName = familyName;
            PostScriptName = postScriptName;
            Ascent1000 = Scale(ascent);
            Descent1000 = Scale(descent);
            CapHeight1000 = Scale(capHeight);
            BoundingBox1000 = bbox.Select(Scale).ToArray();

            int Scale(int value) => (value * 1000) / unitsPerEm;
        }

        public byte[] RawBytes { get; }

        public int UnitsPerEm { get; }

        public int NumGlyphs { get; }

        public string FamilyName { get; }

        public string PostScriptName { get; }

        public int Ascent1000 { get; }

        public int Descent1000 { get; }

        public int CapHeight1000 { get; }

        public int[] BoundingBox1000 { get; }

        /// <summary>Ánh xạ glyph ID → Unicode (ký tự đầu tiên trỏ tới glyph đó).</summary>
        public IReadOnlyDictionary<int, int> GlyphToUnicode { get; private set; } = null!;

        public int SpaceWidth1000 => Width1000(GlyphId(new Rune(' ')));

        public static TtfFont Load(string resourceFile)
        {
            var resourceName = "TaskTrackerPro.Core.Fonts." + resourceFile;
            using var stream = typeof(PdfExport).Assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Không tìm thấy font nhúng '{resourceName}'.");
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            return Parse(copy.ToArray());
        }

        public int GlyphId(Rune rune)
        {
            if (rune.Value > 0xFFFF)
            {
                throw new ArgumentException(
                    $"Ký tự '{rune}' (U+{rune.Value:X4}) không có trong font {FamilyName} (chỉ hỗ trợ BMP).");
            }

            if (!_cmap.TryGetValue(rune.Value, out var glyph) || glyph == 0)
            {
                throw new ArgumentException(
                    $"Ký tự '{rune}' (U+{rune.Value:X4}) không có trong font {FamilyName} — PDF sẽ không ghi ký tự này.");
            }

            return glyph;
        }

        public int Width1000(int glyph)
        {
            var advance = glyph < _numberOfHMetrics
                ? _advances[glyph]
                : _advances[_numberOfHMetrics - 1];
            return (advance * 1000) / UnitsPerEm;
        }

        public int TextWidth1000(string text)
        {
            var total = 0;
            foreach (var rune in text.EnumerateRunes())
                total += Width1000(GlyphId(rune));
            return total;
        }

        private static TtfFont Parse(byte[] data)
        {
            var reader = new TtfReader(data);
            var tables = reader.ReadTableDirectory();
            var head = tables["head"];
            var hhea = tables["hhea"];
            var maxp = tables["maxp"];
            var hmtx = tables["hmtx"];
            var cmap = tables["cmap"];
            var name = tables["name"];
            var os2 = tables.TryGetValue("OS/2", out var os2Offset) ? os2Offset : (int?)null;

            var unitsPerEm = reader.UInt16(head + 18);
            var numGlyphs = reader.UInt16(maxp + 4);
            var numberOfHMetrics = reader.UInt16(hhea + 34);
            var ascent = reader.Int16(hhea + 4);
            var descent = reader.Int16(hhea + 6);
            var bbox = new int[]
            {
                reader.Int16(head + 36), reader.Int16(head + 38),
                reader.Int16(head + 40), reader.Int16(head + 42),
            };
            var capHeight = os2.HasValue && reader.TableLength("OS/2") >= 90
                ? reader.Int16(os2.Value + 88)
                : 700;

            var advances = new int[numberOfHMetrics];
            for (var i = 0; i < numberOfHMetrics; i++)
                advances[i] = reader.UInt16(hmtx + (i * 4));

            var (familyName, postScriptName) = reader.ReadNames(name);
            var cmapMap = reader.ReadCmapFormat4(cmap);
            var font = new TtfFont(
                data, cmapMap, advances, numberOfHMetrics, unitsPerEm, numGlyphs,
                familyName, postScriptName, ascent, descent, capHeight, bbox);
            var reverse = new Dictionary<int, int>();
            foreach (var (code, glyph) in cmapMap.OrderBy(e => e.Key))
            {
                if (glyph != 0 && !reverse.ContainsKey(glyph))
                    reverse[glyph] = code;
            }

            font.GlyphToUnicode = reverse;
            return font;
        }

        /// <summary>Đọc số big-endian trong file TTF (đọc theo offset tuyệt đối).</summary>
        private sealed class TtfReader
        {
            private readonly byte[] _data;
            private readonly Dictionary<string, (int Offset, int Length)> _tables = new();

            public TtfReader(byte[] data) => _data = data;

            public int TableLength(string tag) => _tables[tag].Length;

            public Dictionary<string, int> ReadTableDirectory()
            {
                var numTables = UInt16(4);
                var result = new Dictionary<string, int>();
                for (var i = 0; i < numTables; i++)
                {
                    var at = 12 + (i * 16);
                    var tag = Encoding.ASCII.GetString(_data, at, 4);
                    var offset = (int)UInt32(at + 8);
                    var length = (int)UInt32(at + 12);
                    _tables[tag] = (offset, length);
                    result[tag] = offset;
                }

                return result;
            }

            public ushort UInt16(int offset) =>
                (ushort)((_data[offset] << 8) | _data[offset + 1]);

            public short Int16(int offset) => (short)UInt16(offset);

            public uint UInt32(int offset) =>
                ((uint)_data[offset] << 24) | ((uint)_data[offset + 1] << 16) |
                ((uint)_data[offset + 2] << 8) | _data[offset + 3];

            public (string Family, string PostScript) ReadNames(int nameOffset)
            {
                var count = UInt16(nameOffset + 2);
                var stringOffset = UInt16(nameOffset + 4);
                string? family = null;
                string? postScript = null;
                string? familyFallback = null;
                string? postScriptFallback = null;
                for (var i = 0; i < count; i++)
                {
                    var at = nameOffset + 6 + (i * 12);
                    var platform = UInt16(at);
                    var nameId = UInt16(at + 6);
                    var length = UInt16(at + 8);
                    var offset = UInt16(at + 10);
                    if (nameId is not (1 or 6)) continue;
                    // Ưu tiên bản ghi Windows Unicode (platform 3); bản ghi MacRoman
                    // (platform 1) chỉ làm dự phòng.
                    var text = platform == 3
                        ? Encoding.BigEndianUnicode.GetString(_data, nameOffset + stringOffset + offset, length)
                        : Encoding.Latin1.GetString(_data, nameOffset + stringOffset + offset, length);
                    if (platform == 3)
                    {
                        if (nameId == 1) family ??= text;
                        else postScript ??= text;
                    }
                    else
                    {
                        if (nameId == 1) familyFallback ??= text;
                        else postScriptFallback ??= text;
                    }
                }

                family ??= familyFallback;
                postScript ??= postScriptFallback;

                if (family is null || postScript is null)
                    throw new InvalidOperationException("Font thiếu tên họ (name ID 1) hoặc tên PostScript (name ID 6).");
                return (family, SanitizePdfName(postScript));
            }

            public Dictionary<int, int> ReadCmapFormat4(int cmapOffset)
            {
                var numTables = UInt16(cmapOffset + 2);
                var fallback = -1;
                for (var i = 0; i < numTables; i++)
                {
                    var at = cmapOffset + 4 + (i * 8);
                    var platform = UInt16(at);
                    var encoding = UInt16(at + 2);
                    var offset = (int)UInt32(at + 4);
                    if (UInt16(cmapOffset + offset) != 4) continue;
                    if (platform == 3 && encoding == 1)
                        return ParseFormat4(cmapOffset + offset);
                    if (fallback < 0) fallback = cmapOffset + offset;
                }

                if (fallback >= 0) return ParseFormat4(fallback);
                throw new InvalidOperationException("Font không có bảng cmap format 4 (BMP).");
            }

            private Dictionary<int, int> ParseFormat4(int at)
            {
                var segCount = UInt16(at + 6) / 2;
                var endCodes = at + 14;
                var startCodes = endCodes + (segCount * 2) + 2;
                var idDeltas = startCodes + (segCount * 2);
                var idRangeOffsets = idDeltas + (segCount * 2);
                var glyphArray = idRangeOffsets + (segCount * 2);
                var map = new Dictionary<int, int>();
                for (var i = 0; i < segCount; i++)
                {
                    var end = UInt16(endCodes + (i * 2));
                    var start = UInt16(startCodes + (i * 2));
                    var delta = Int16(idDeltas + (i * 2));
                    var rangeOffset = UInt16(idRangeOffsets + (i * 2));
                    for (var code = start; code <= end; code++)
                    {
                        if (code == 0xFFFF) break;
                        int glyph;
                        if (rangeOffset == 0)
                        {
                            glyph = (code + delta) & 0xFFFF;
                        }
                        else
                        {
                            var glyphIndexAt = idRangeOffsets + (i * 2) + rangeOffset + ((code - start) * 2);
                            glyph = UInt16(glyphIndexAt);
                            if (glyph != 0) glyph = (glyph + delta) & 0xFFFF;
                        }

                        map[code] = glyph;
                    }
                }

                return map;
            }

            private static string SanitizePdfName(string name)
            {
                var clean = new string(name.Where(c => c is >= '!' and <= '~' && c is not ('#' or '/' or '(' or ')' or '<' or '>' or '[' or ']' or '{' or '}' or '%')).ToArray());
                return clean.Length == 0 ? "EmbeddedFont" : clean;
            }
        }
    }
}
