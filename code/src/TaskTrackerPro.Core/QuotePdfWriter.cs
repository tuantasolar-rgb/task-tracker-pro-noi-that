// V2 — PDF báo giá + biên bản nghiệm thu + hợp đồng, viết tay theo pattern
// DashboardPdfWriter (V1.2): chữ đen trên nền trắng, cỡ chữ ≥ 14px ở phần chính,
// bảng số đầy đủ để đọc được cả khi in đen trắng. Không thư viện ngoài.
// GIỚI HẠN NHƯ V1.2: chữ không dấu (WinAnsi). PDF tự viết không nhúng được ảnh —
// biên bản nghiệm thu liệt kê ảnh theo tên/loại/giờ, ảnh thật xem trong app/Web.

using static TaskTrackerPro.Core.SimplePdfWriter;

namespace TaskTrackerPro.Core;

/// <summary>V2-3: PDF báo giá theo mẫu (tiêu đề + bảng hạng mục theo nhóm có tổng nhóm +
/// chiết khấu + VAT + tổng cộng + hiệu lực + điều khoản + không bao gồm + dòng ký chấp nhận).
/// Thông tin công ty lấy từ Cài đặt (S6); trống thì hiện câu "Chưa nhập thông tin công ty —
/// vào Cài đặt", không tự bịa.</summary>
public static class QuotePdfWriter
{
    public static byte[] Build(Quote quote, IReadOnlyList<QuoteGroup> groups,
        IReadOnlyList<QuoteItem> items, QuoteTotals totals, AppSettings settings, DateTime exportedAt)
    {
        var lines = new List<Line>();
        void Add(string text, int size = 12, bool bold = false) => lines.Add(L(text, size, bold));

        Add("BAO GIA", 18, true);
        if (settings.HasCompanyInfo)
        {
            Add(settings.CompanyName, 14, true);
            if (!string.IsNullOrWhiteSpace(settings.CompanyAddress)) Add(settings.CompanyAddress);
            if (!string.IsNullOrWhiteSpace(settings.CompanyContact)) Add(settings.CompanyContact);
        }
        else
        {
            Add("Chua nhap thong tin cong ty - vao Cai dat", 12, true);
        }
        Add("");
        Add($"Ma bao gia: {quote.Code}    Ngay bao gia: {quote.QuoteDate:dd/MM/yyyy}");
        Add($"Khach hang: {quote.CustomerName}" + (string.IsNullOrWhiteSpace(quote.CustomerPhone) ? "" : $" - {quote.CustomerPhone}"));
        if (!string.IsNullOrWhiteSpace(quote.CustomerAddress)) Add($"Dia chi: {quote.CustomerAddress}");
        Add($"Cong trinh: {quote.ProjectName}");
        Add($"Trang thai: {QuoteStatusNames.NameOf(quote.Status)}");
        Add("");

        foreach (var g in groups)
        {
            var gItems = items.Where(i => i.GroupId == g.Id).OrderBy(i => i.Order).ThenBy(i => i.Id).ToList();
            var gt = totals.GroupTotals.FirstOrDefault(x => x.GroupId == g.Id);
            Add($"{g.Name} - Giai doan: {TemplateStepNames.NameOf(g.Step)}", 13, true);
            foreach (var it in gItems)
                Add($"  {it.Description} - {InventoryService.FormatQty(it.Quantity)} {it.Unit} x {MoneyFormat.Vnd(it.UnitPrice)} = {MoneyFormat.Vnd(it.Amount)} ({QuoteItemTypeNames.NameOf(it.Type)})");
            if (gt is not null)
                Add($"  Tong nhom: Vat lieu {MoneyFormat.Vnd(gt.MaterialTotal)} + Nhan cong {MoneyFormat.Vnd(gt.LaborTotal)} = {MoneyFormat.Vnd(gt.Total)}", 12, true);
            Add("");
        }
        if (groups.Count == 0) Add("Chua co hang muc nao.", 12, true);

        Add($"Tam tinh: {MoneyFormat.Vnd(totals.Subtotal)}");
        if (totals.Discount > 0)
        {
            var pct = quote.DiscountPercent.HasValue ? $" ({quote.DiscountPercent.Value:0.##}%)" : "";
            Add($"Chiet khau{pct}: -{MoneyFormat.Vnd(totals.Discount)}");
        }
        Add($"VAT ({quote.VatPercent:0.##}%): {MoneyFormat.Vnd(totals.Vat)}");
        Add($"TONG CONG: {MoneyFormat.Vnd(totals.GrandTotal)}", 16, true);
        Add("");
        Add($"Hieu luc: {quote.ValidDays} ngay (den {quote.ValidUntil:dd/MM/yyyy})");
        if (!string.IsNullOrWhiteSpace(quote.TermsText)) Add($"Dieu khoan thanh toan: {quote.TermsText}");
        if (!string.IsNullOrWhiteSpace(quote.Exclusions)) Add($"Khong bao gom: {quote.Exclusions}");
        if (!string.IsNullOrWhiteSpace(quote.ExtraUnitPriceNote)) Add($"Don gia phat sinh them: {quote.ExtraUnitPriceNote}");
        Add("");
        Add("Khach hang ky chap nhan:", 12, true);
        Add("(Ky tay tren giay — khong ky dien tu o pha 1)");
        Add("");
        Add($"Xuat luc: {exportedAt:dd/MM/yyyy HH:mm}");

        return SimplePdfWriter.Build(lines);
    }
}

/// <summary>V2-7: biên bản nghiệm thu điện tử (file PDF, lưu như tài liệu của việc).
/// KHÔNG có GPS/ID thiết bị, KHÔNG chữ ký gõ tên/ảnh dán (Đợt 6 đã kết luận không đủ
/// giá trị pháp lý; chữ ký số để V2.1+). Ảnh tiến độ liệt kê theo tên/loại/giờ —
/// PDF tự viết không nhúng được ảnh (xem SimplePdfWriter).</summary>
public static class AcceptancePdfWriter
{
    public static byte[] Build(Project project, WorkTask task, IReadOnlyList<ChecklistItem> checklist,
        IReadOnlyList<Photo> photos, Acceptance acceptance, string managerName, DateTime exportedAt)
    {
        var lines = new List<Line>();
        void Add(string text, int size = 12, bool bold = false) => lines.Add(L(text, size, bold));

        Add("BIEN BAN NGHIEM THU", 18, true);
        Add($"Cong trinh: {project.Name} ({project.Code})");
        Add($"Khach hang: {project.Customer}");
        Add($"Viec: {task.Code} - {task.Title}");
        Add($"Vi tri: {task.Location} - Giai doan: {StageNames.NameOf(task.Stage)}");
        Add($"Ngay gio nghiem thu: {acceptance.ConfirmedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm}");
        Add("");
        Add("Ket qua checklist:", 13, true);
        if (checklist.Count == 0) Add("  Chua co buoc checklist nao.");
        foreach (var c in checklist)
            Add($"  [{(c.IsDone ? "x" : " ")}] {c.Title}");
        Add("");
        Add("Anh tien do (Truoc / Trong / Sau):", 13, true);
        if (photos.Count == 0) Add("  Chua co anh nao.");
        foreach (var p in photos)
            Add($"  Anh {PhotoKindNames.NameOf(p.Kind)} - {p.RelativePath} - {p.TakenAtUtc.ToLocalTime():dd/MM/yyyy HH:mm}");
        Add("");
        Add($"Khach hang xac nhan: {acceptance.CustomerName}" + (string.IsNullOrWhiteSpace(acceptance.CustomerPhone) ? "" : $" - {acceptance.CustomerPhone}"));
        Add($"Gio khach xac nhan: {acceptance.ConfirmedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm}");
        Add($"Quan ly xac nhan: {managerName}");
        Add("");
        Add("Bien ban co gia tri lam bang chung theo Luat Giao dich dien tu 2023 (Dieu 8, 11).");
        Add($"Xuat luc: {exportedAt:dd/MM/yyyy HH:mm}");

        return SimplePdfWriter.Build(lines);
    }
}

/// <summary>V2-6: PDF hợp đồng (thông tin + giá trị + lịch thanh toán + dòng ký).
/// Chữ đen trên nền trắng, ≥ 14px ở phần chính, như PDF báo giá.</summary>
public static class ContractPdfWriter
{
    public static byte[] Build(Contract contract, Quote quote, IReadOnlyList<PaymentInstallment> installments,
        AppSettings settings, DateTime exportedAt)
    {
        var lines = new List<Line>();
        void Add(string text, int size = 12, bool bold = false) => lines.Add(L(text, size, bold));

        Add("HOP DONG", 18, true);
        if (settings.HasCompanyInfo)
        {
            Add(settings.CompanyName, 14, true);
            if (!string.IsNullOrWhiteSpace(settings.CompanyAddress)) Add(settings.CompanyAddress);
            if (!string.IsNullOrWhiteSpace(settings.CompanyContact)) Add(settings.CompanyContact);
        }
        else
        {
            Add("Chua nhap thong tin cong ty - vao Cai dat", 12, true);
        }
        Add("");
        Add($"Ma hop dong: {contract.Code}    Bao gia goc: {quote.Code}");
        Add($"Khach hang: {contract.CustomerName}");
        Add($"Cong trinh: {contract.ProjectName}");
        Add($"Gia tri hop dong: {MoneyFormat.Vnd(contract.TotalValue)}", 14, true);
        Add($"Trang thai: {ContractStatusNames.NameOf(contract.Status)}" +
            (contract.SignDate is not null ? $" - Ngay ky: {contract.SignDate:dd/MM/yyyy}" : ""));
        Add("");
        Add("Lich thanh toan theo dot:", 13, true);
        if (installments.Count == 0) Add("  Chua co dot thanh toan nao.");
        foreach (var inst in installments.OrderBy(i => i.Order))
        {
            var paid = inst.Status == InstallmentStatus.DaThu
                ? $" - Da thu {(inst.PaidAtUtc is not null ? inst.PaidAtUtc.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm") : "")}" +
                  (string.IsNullOrWhiteSpace(inst.PaymentMethod) ? "" : $" ({inst.PaymentMethod})")
                : " - Chua thu";
            Add($"  Dot {inst.Order}: {MoneyFormat.Vnd(inst.Amount)} - Han tra {inst.DueDate:dd/MM/yyyy}{paid}");
        }
        var paidTotal = installments.Where(i => i.Status == InstallmentStatus.DaThu).Sum(i => i.Amount);
        Add($"Da thu: {MoneyFormat.Vnd(paidTotal)} - Con lai: {MoneyFormat.Vnd(contract.TotalValue - paidTotal)}", 12, true);
        Add("");
        if (!string.IsNullOrWhiteSpace(quote.TermsText)) Add($"Dieu khoan thanh toan: {quote.TermsText}");
        if (!string.IsNullOrWhiteSpace(quote.Exclusions)) Add($"Khong bao gom: {quote.Exclusions}");
        Add("");
        Add("Khach hang ky chap nhan:", 12, true);
        Add("(Ky tay tren giay — khong ky dien tu o pha 1)");
        Add("");
        Add($"Xuat luc: {exportedAt:dd/MM/yyyy HH:mm}");

        return SimplePdfWriter.Build(lines);
    }
}
