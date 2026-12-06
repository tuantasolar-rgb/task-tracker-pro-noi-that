// Task Tracker Pro V1.2 — Xuất báo cáo Dashboard (S7) ra file PDF thật, không thư viện ngoài.
// Cấu trúc PDF viết tay: Catalog/Pages/Page/Font Helvetica + xref đúng chuẩn, không nén
// stream để nội dung text đọc được trực tiếp.
//
// GIỚI HẠN ĐÃ BIẾT (ghi rõ theo thiết kế V1.2-7): font Helvetica chuẩn chỉ có
// WinAnsiEncoding, KHÔNG có dấu tiếng Việt — mọi chuỗi đều qua StripDiacritics()
// trước khi ghi vào PDF (VD "Nghiệm thu" → "Nghiem thu", "BẢN MẪU" → "BAN MAU").
// Mỗi biểu đồ in kèm bảng số liệu để đọc được cả khi in đen trắng.

using System.Globalization;
using System.Text;

namespace TaskTrackerPro.Core;

public static class DashboardPdfWriter
{
    /// <summary>Bỏ dấu tiếng Việt (và mọi ký tự ngoài ASCII) để ghi được bằng font
    /// Helvetica/WinAnsi. 'đ' không tách dấu được bằng FormD nên map tay.</summary>
    public static string StripDiacritics(string s)
    {
        if (string.IsNullOrEmpty(s)) return s ?? "";
        var sb = new StringBuilder(s.Length);
        foreach (var c in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            switch (c)
            {
                case 'đ': sb.Append('d'); break;
                case 'Đ': sb.Append('D'); break;
                case '–':
                case '—': sb.Append('-'); break;
                case '‘':
                case '’': sb.Append('\''); break;
                case '“':
                case '”': sb.Append('"'); break;
                case '…': sb.Append("..."); break;
                case '×': sb.Append('x'); break;
                case '²': sb.Append('2'); break;
                case '³': sb.Append('3'); break;
                default:
                    // Ký tự ngoài ASCII còn lại thì bỏ — WinAnsi không hiển thị đúng.
                    if (c < 128) sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }

    public static byte[] Build(DashboardData data, string filterDescription, DateTime exportedAt)
    {
        var lines = new List<Line>();
        void Add(string text, int size = 12, bool bold = false) =>
            lines.Add(new Line(StripDiacritics(text.Replace("\r", " ").Replace("\n", " ")), size, bold));

        Add("Báo cáo Dashboard", 18, true);
        Add("Ngày xuất: " + exportedAt.ToString("dd/MM/yyyy HH:mm"));
        Add("Bộ lọc: " + filterDescription);
        if (data.HasActiveSampleBatch) Add("BẢN MẪU - KHÔNG CÓ GIÁ TRỊ THẬT", 12, true);
        Add("");

        Add("1. Việc mở theo trạng thái", 13, true);
        foreach (var r in data.ByStatus)
            Add($"  {TaskStatusNames.NameOf(r.Status)}: {r.Count} ({r.Percent}%)");
        Add($"  Tổng việc mở: {data.OpenTotal}");
        Add("");

        Add("2. Quá hạn theo người", 13, true);
        if (data.OverdueByPerson.Count == 0) Add("  Không có việc quá hạn.");
        foreach (var p in data.OverdueByPerson)
            Add($"  {p.UserName}: {p.Count}");
        Add("");

        Add("3. Hoàn thành mỗi tuần", 13, true);
        if (data.CompletedByWeek.Count == 0) Add("  Không có tuần nào trong khoảng đã chọn.");
        foreach (var w in data.CompletedByWeek)
            Add($"  Tuần {w.WeekStart:dd/MM/yyyy}: {w.Count}");
        Add($"  Tổng hoàn thành: {data.CompletedByWeek.Sum(w => w.Count)}");
        Add("");

        Add("4. Việc chờ nghiệm thu", 13, true);
        Add($"  Tổng chờ: {data.WaitingTotal}");
        if (data.WaitingTop.Count == 0) Add("  Không có việc chờ nghiệm thu.");
        foreach (var w in data.WaitingTop)
            Add($"  {w.Title} - {w.ProjectName} ({w.DaysWaiting} ngày)" + (w.TooLong ? " - chờ quá 3 ngày" : ""));
        Add("");

        Add("5. Tiến độ theo dự án", 13, true);
        if (data.ByProject.Count == 0) Add("  Không có dự án nào trong phạm vi đã chọn.");
        foreach (var p in data.ByProject)
            Add($"  {p.ProjectName}: {p.Percent}% (quá hạn: {p.OverdueCount})");
        Add("");

        Add("6. Vật tư báo thiếu", 13, true);
        if (data.Shortages.Count == 0) Add("  Không có vật tư báo thiếu.");
        foreach (var r in data.Shortages)
            Add($"  {r.Name}: {r.Count}");
        Add($"  Đề xuất {data.MaterialProposed} - Đã duyệt {data.MaterialApproved} - Thiếu {data.MaterialShortage}");

        return AssemblePdf(Paginate(lines));
    }

    private sealed record Line(string Text, int Size, bool Bold);

    /// <summary>Chia dòng thành các trang A4 (595×842pt): lề trái 40, bắt đầu y=800,
    /// đáy 40. Mỗi dòng cao Size+6pt.</summary>
    private static List<List<(Line Line, int Y)>> Paginate(List<Line> lines)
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
    /// 1 đối tượng Page + 1 stream nội dung; bảng xref ghi đúng offset từng đối tượng.</summary>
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
