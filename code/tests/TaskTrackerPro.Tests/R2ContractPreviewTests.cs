using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R2 — seam: public API NumberToVietnameseWords + ContractTemplatePreview
// ([Xem trước] mẫu HĐ với dữ liệu mẫu cố định Q6). Test viết TRƯỚC code (đỏ).
public sealed class R2ContractPreviewTests
{
    [Fact]
    public void NumberWords_Zero()
    {
        Assert.Equal("Không đồng chẵn", NumberToVietnameseWords.Convert(0));
    }

    [Fact]
    public void NumberWords_120Million_Q6Sample()
    {
        Assert.Equal("Một trăm hai mươi triệu đồng chẵn", NumberToVietnameseWords.Convert(120_000_000));
    }

    [Fact]
    public void NumberWords_CommonCases()
    {
        Assert.Equal("Một nghìn đồng chẵn", NumberToVietnameseWords.Convert(1_000));
        Assert.Equal("Mười lăm đồng chẵn", NumberToVietnameseWords.Convert(15));
        Assert.Equal("Hai mươi mốt đồng chẵn", NumberToVietnameseWords.Convert(21));
        Assert.Equal("Một trăm lẻ năm đồng chẵn", NumberToVietnameseWords.Convert(105));
        Assert.Equal("Hai tỷ đồng chẵn", NumberToVietnameseWords.Convert(2_000_000_000));
    }

    [Fact]
    public void NumberWords_NonLeadingGroupBelow100_NeedsLe()
    {
        Assert.Equal("Một nghìn lẻ năm đồng chẵn", NumberToVietnameseWords.Convert(1_005));
        Assert.Equal("Một triệu lẻ năm đồng chẵn", NumberToVietnameseWords.Convert(1_000_005));
    }

    [Fact]
    public void NumberWords_MillionWithThousands()
    {
        Assert.Equal(
            "Một triệu hai trăm ba mươi bốn nghìn năm trăm sáu mươi bảy đồng chẵn",
            NumberToVietnameseWords.Convert(1_234_567));
    }

    [Fact]
    public void Preview_SampleData_IsFixed_Q6()
    {
        var sample = ContractTemplatePreview.Sample();
        Assert.Equal("Nguyễn Văn Mẫu", sample.CustomerName);
        Assert.Equal(120_000_000, sample.TotalValue);
        Assert.Equal(100, PaymentScheduleSettings.Sum(sample.Schedule));
        Assert.Equal(DateOnly.FromDateTime(DateTime.Now), sample.SignDate);
    }

    [Fact]
    public void Preview_ReplacesAllKnownPlaceholders()
    {
        var template = "KH: {Tên khách hàng}\nTổng: {Tổng giá trị}\nBằng chữ: {Tổng bằng chữ}\n" +
            "Lịch: {Lịch thanh toán}\nKý ngày {Ngày ký}.";
        var rendered = ContractTemplatePreview.Render(template, ContractTemplatePreview.Sample());
        Assert.Contains("KH: Nguyễn Văn Mẫu", rendered);
        Assert.Contains("Tổng: 120.000.000 đ", rendered);
        Assert.Contains("Bằng chữ: Một trăm hai mươi triệu đồng chẵn", rendered);
        Assert.Contains("Đợt 1: Tạm ứng — 40%", rendered);
        Assert.Contains("Đợt 2: Giao hàng tại xưởng — 40%", rendered);
        Assert.Contains("Đợt 3: Nghiệm thu — 20%", rendered);
        Assert.Contains("Ký ngày " + DateTime.Now.ToString("dd/MM/yyyy") + ".", rendered);
        Assert.DoesNotContain("{", rendered);
    }

    [Fact]
    public void Preview_UnknownPlaceholder_LeftAsIs()
    {
        var rendered = ContractTemplatePreview.Render(
            "Công trình {Tên công trình}, KH {Tên khách hàng}.",
            ContractTemplatePreview.Sample());
        Assert.Contains("{Tên công trình}", rendered);
        Assert.Contains("Nguyễn Văn Mẫu", rendered);
    }
}
