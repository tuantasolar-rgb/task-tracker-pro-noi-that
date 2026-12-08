// V2 — Xuất báo giá ra Excel bằng ClosedXML 0.105.0 (đã có trong app từ V1.3,
// LICENSE MIT đã kiểm chứng — không thêm thư viện mới). Đủ dữ liệu cho kế toán:
// tiêu đề + khách hàng + bảng hạng mục theo nhóm có tổng nhóm + chiết khấu + VAT +
// tổng cộng + hiệu lực + điều khoản.

using ClosedXML.Excel;

namespace TaskTrackerPro.Core;

public static class QuoteExcelWriter
{
    public static byte[] Build(Quote quote, IReadOnlyList<QuoteGroup> groups,
        IReadOnlyList<QuoteItem> items, QuoteTotals totals, AppSettings settings)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("BaoGia");

        var row = 1;
        ws.Cell(row++, 1).Value = "BÁO GIÁ";
        ws.Cell(row - 1, 1).Style.Font.Bold = true;
        ws.Cell(row - 1, 1).Style.Font.FontSize = 18;
        if (settings.HasCompanyInfo)
        {
            ws.Cell(row++, 1).Value = settings.CompanyName;
            if (!string.IsNullOrWhiteSpace(settings.CompanyAddress)) ws.Cell(row++, 1).Value = settings.CompanyAddress;
            if (!string.IsNullOrWhiteSpace(settings.CompanyContact)) ws.Cell(row++, 1).Value = settings.CompanyContact;
        }
        row++;
        ws.Cell(row++, 1).Value = $"Mã báo giá: {quote.Code}";
        ws.Cell(row++, 1).Value = $"Ngày báo giá: {quote.QuoteDate:dd/MM/yyyy}";
        ws.Cell(row++, 1).Value = $"Khách hàng: {quote.CustomerName}" + (string.IsNullOrWhiteSpace(quote.CustomerPhone) ? "" : $" — {quote.CustomerPhone}");
        if (!string.IsNullOrWhiteSpace(quote.CustomerAddress)) ws.Cell(row++, 1).Value = $"Địa chỉ: {quote.CustomerAddress}";
        ws.Cell(row++, 1).Value = $"Công trình: {quote.ProjectName}";
        ws.Cell(row++, 1).Value = $"Trạng thái: {QuoteStatusNames.NameOf(quote.Status)}";
        row++;

        // Bảng hạng mục: STT | Nhóm | Mô tả | Số lượng | Đơn vị | Đơn giá | Thành tiền | Loại | Giai đoạn
        var headers = new[] { "STT", "Nhóm", "Mô tả", "Số lượng", "Đơn vị", "Đơn giá (VNĐ)", "Thành tiền (VNĐ)", "Loại", "Giai đoạn" };
        for (var c = 0; c < headers.Length; c++)
        {
            ws.Cell(row, c + 1).Value = headers[c];
            ws.Cell(row, c + 1).Style.Font.Bold = true;
        }
        row++;
        var stt = 0;
        foreach (var g in groups)
        {
            var gItems = items.Where(i => i.GroupId == g.Id).OrderBy(i => i.Order).ThenBy(i => i.Id).ToList();
            foreach (var it in gItems)
            {
                stt++;
                ws.Cell(row, 1).Value = stt;
                ws.Cell(row, 2).Value = g.Name;
                ws.Cell(row, 3).Value = it.Description;
                ws.Cell(row, 4).Value = it.Quantity;
                ws.Cell(row, 5).Value = it.Unit;
                ws.Cell(row, 6).Value = it.UnitPrice;
                ws.Cell(row, 7).Value = it.Amount;
                ws.Cell(row, 8).Value = QuoteItemTypeNames.NameOf(it.Type);
                ws.Cell(row, 9).Value = TemplateStepNames.NameOf(g.Step);
                row++;
            }
            var gt = totals.GroupTotals.FirstOrDefault(x => x.GroupId == g.Id);
            if (gt is not null)
            {
                ws.Cell(row, 3).Value = $"Tổng nhóm {g.Name}: Vật liệu {MoneyFormat.Vnd(gt.MaterialTotal)} + Nhân công {MoneyFormat.Vnd(gt.LaborTotal)}";
                ws.Cell(row, 3).Style.Font.Bold = true;
                ws.Cell(row, 7).Value = gt.Total;
                ws.Cell(row, 7).Style.Font.Bold = true;
                row++;
            }
        }
        row++;
        ws.Cell(row, 3).Value = "Tạm tính";
        ws.Cell(row, 7).Value = totals.Subtotal;
        ws.Cell(row, 7).Style.Font.Bold = true;
        row++;
        if (totals.Discount > 0)
        {
            ws.Cell(row, 3).Value = "Chiết khấu" + (quote.DiscountPercent.HasValue ? $" ({quote.DiscountPercent.Value:0.##}%)" : "");
            ws.Cell(row, 7).Value = -totals.Discount;
            row++;
        }
        ws.Cell(row, 3).Value = $"VAT ({quote.VatPercent:0.##}%)";
        ws.Cell(row, 7).Value = totals.Vat;
        row++;
        ws.Cell(row, 3).Value = "TỔNG CỘNG";
        ws.Cell(row, 3).Style.Font.Bold = true;
        ws.Cell(row, 7).Value = totals.GrandTotal;
        ws.Cell(row, 7).Style.Font.Bold = true;
        row++;
        row++;
        ws.Cell(row++, 1).Value = $"Hiệu lực: {quote.ValidDays} ngày (đến {quote.ValidUntil:dd/MM/yyyy})";
        if (!string.IsNullOrWhiteSpace(quote.TermsText)) ws.Cell(row++, 1).Value = $"Điều khoản thanh toán: {quote.TermsText}";
        if (!string.IsNullOrWhiteSpace(quote.Exclusions)) ws.Cell(row++, 1).Value = $"Không bao gồm: {quote.Exclusions}";
        if (!string.IsNullOrWhiteSpace(quote.ExtraUnitPriceNote)) ws.Cell(row++, 1).Value = $"Đơn giá phát sinh thêm: {quote.ExtraUnitPriceNote}";

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
