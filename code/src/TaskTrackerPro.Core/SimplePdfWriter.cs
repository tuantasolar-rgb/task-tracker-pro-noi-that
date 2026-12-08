// V2 — Lắp PDF từ danh sách dòng chữ, KHÔNG thư viện ngoài.
// Tái dùng đúng cấu trúc đã kiểm chứng của DashboardPdfWriter (V1.2):
// Catalog/Pages/Page/Font Helvetica + xref đúng chuẩn, không nén stream để nội dung
// text đọc được trực tiếp. DashboardPdfWriter giữ nguyên cho báo cáo Dashboard V1.2;
// các writer V2 (báo giá / hợp đồng / biên bản nghiệm thu) dùng chung lớp này.
// GIỚI HẠN NHƯ V1.2: font Helvetica/WinAnsi KHÔNG có dấu tiếng Việt — mọi chuỗi đều
// qua DashboardPdfWriter.StripDiacritics() trước khi ghi. PDF tự viết KHÔNG nhúng
// được ảnh — biên bản nghiệm thu chỉ liệt kê ảnh theo tên/loại/giờ (xem V2-7),
// ảnh thật xem trong app / trên Web.

using System.Text;

namespace TaskTrackerPro.Core;

public static class SimplePdfWriter
{
    public sealed record Line(string Text, int Size, bool Bold);

    public static Line L(string text, int size = 12, bool bold = false) =>
        new(DashboardPdfWriter.StripDiacritics((text ?? "").Replace("\r", " ").Replace("\n", " ")), size, bold);

    public static byte[] Build(IReadOnlyList<Line> lines) => AssemblePdf(Paginate(lines));

    /// <summary>Chia dòng thành các trang A4 (595×842pt): lề trái 40, bắt đầu y=800,
    /// đáy 40. Mỗi dòng cao Size+6pt. (Sao đúng DashboardPdfWriter.Paginate.)</summary>
    private static List<List<(Line Line, int Y)>> Paginate(IReadOnlyList<Line> lines)
    {
        var pages = new List<List<(Line, int)>>();
        var page = new List<(Line, int)>();
        var y = 800;
        foreach (var line in lines)
        {
            var height = line.Size + 6;
            if (y - height < 40 && page.Count > 0)
            {
                pages.Add(page);
                page = new List<(Line, int)>();
                y = 800;
            }
            page.Add((line, y));
            y -= height;
        }
        if (page.Count > 0) pages.Add(page);
        return pages;
    }

    private static string Escape(string s) =>
        s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

    /// <summary>Lắp PDF: 1 Catalog, 2 Pages, 3/4 Font Helvetica (thường/đậm), mỗi trang
    /// 1 đối tượng Page + 1 stream nội dung; bảng xref ghi đúng offset từng đối tượng.
    /// (Sao đúng DashboardPdfWriter.AssemblePdf.)</summary>
    private static byte[] AssemblePdf(List<List<(Line Line, int Y)>> pages)
    {
        var objects = new List<byte[]>();
        void AddObj(string s) => objects.Add(Encoding.ASCII.GetBytes(s));

        AddObj("<< /Type /Catalog /Pages 2 0 R >>");
        var kids = string.Join(" ", Enumerable.Range(0, pages.Count).Select(i => $"{5 + 2 * i} 0 R"));
        AddObj($"<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>");
        AddObj("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        AddObj("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");

        for (var i = 0; i < pages.Count; i++)
        {
            AddObj($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] " +
                   $"/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {6 + 2 * i} 0 R >>");
            var content = new StringBuilder();
            foreach (var (line, y) in pages[i])
            {
                var font = line.Bold ? "F2" : "F1";
                content.Append($"BT /{font} {line.Size} Tf 40 {y} Td ({Escape(line.Text)}) Tj ET\n");
            }
            var contentBytes = Encoding.ASCII.GetBytes(content.ToString());
            AddObj($"<< /Length {contentBytes.Length} >>\nstream\n" +
                   content + "endstream");
        }

        using var ms = new MemoryStream();
        void WriteAscii(string s)
        {
            var b = Encoding.ASCII.GetBytes(s);
            ms.Write(b, 0, b.Length);
        }
        WriteAscii("%PDF-1.4\n");
        var offsets = new List<long>();
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(ms.Position);
            WriteAscii($"{i + 1} 0 obj\n");
            ms.Write(objects[i], 0, objects[i].Length);
            WriteAscii("\nendobj\n");
        }
        var xrefPos = ms.Position;
        WriteAscii($"xref\n0 {objects.Count + 1}\n");
        WriteAscii("0000000000 65535 f \n");
        foreach (var off in offsets) WriteAscii($"{off:D10} 00000 n \n");
        WriteAscii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF\n");
        return ms.ToArray();
    }
}
