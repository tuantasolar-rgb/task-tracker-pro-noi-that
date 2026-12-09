using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R2 — seam: public API PaymentScheduleSettings (lịch thanh toán mặc định S6, dùng chung R13).
// Test viết TRƯỚC code (đỏ): 40/40/20 đúng, tổng 90 sai, xóa đợt cuối bị chặn.
public sealed class R2PaymentScheduleTests
{
    [Fact]
    public void Default_Is_40_40_20_WithMilestones()
    {
        var def = PaymentScheduleSettings.Default();
        Assert.Equal(3, def.Count);
        Assert.Equal(40, def[0].Percent);
        Assert.Equal("Tạm ứng", def[0].Milestone);
        Assert.Equal(40, def[1].Percent);
        Assert.Equal("Giao hàng tại xưởng", def[1].Milestone);
        Assert.Equal(20, def[2].Percent);
        Assert.Equal("Nghiệm thu", def[2].Milestone);
    }

    [Fact]
    public void Parse_RoundTrip_PreservesSchedule()
    {
        var json = PaymentScheduleSettings.ToJson(PaymentScheduleSettings.Default());
        var parsed = PaymentScheduleSettings.Parse(json);
        Assert.Equal(3, parsed.Count);
        Assert.Equal(40, parsed[0].Percent);
        Assert.Equal("Nghiệm thu", parsed[2].Milestone);
    }

    [Fact]
    public void Parse_Invalid_ReturnsDefault()
    {
        Assert.Equal(3, PaymentScheduleSettings.Parse(null).Count);
        Assert.Equal(3, PaymentScheduleSettings.Parse("").Count);
        Assert.Equal(3, PaymentScheduleSettings.Parse("khong-phai-json").Count);
        Assert.Equal(3, PaymentScheduleSettings.Parse("[]").Count);
        Assert.Equal(100, PaymentScheduleSettings.Sum(PaymentScheduleSettings.Parse("???")));
    }

    [Fact]
    public void Sum_Default_Is100()
    {
        Assert.Equal(100, PaymentScheduleSettings.Sum(PaymentScheduleSettings.Default()));
    }

    [Fact]
    public void Validate_Accepts_Default()
    {
        Assert.Null(PaymentScheduleSettings.Validate(PaymentScheduleSettings.Default()));
    }

    [Fact]
    public void Validate_Rejects_Sum90()
    {
        var bad = new List<PaymentInstallmentDraft>
        {
            new(40, "Tạm ứng"),
            new(30, "Giao hàng tại xưởng"),
            new(20, "Nghiệm thu"),
        };
        var error = PaymentScheduleSettings.Validate(bad);
        Assert.NotNull(error);
        Assert.Contains("100%", error);
    }

    [Fact]
    public void Validate_Rejects_LastMilestoneNotNghiemThu()
    {
        var bad = new List<PaymentInstallmentDraft>
        {
            new(50, "Tạm ứng"),
            new(50, "Bàn giao"),
        };
        Assert.NotNull(PaymentScheduleSettings.Validate(bad));
    }

    [Fact]
    public void Validate_Rejects_EmptyMilestone_And_NonPositivePercent()
    {
        Assert.NotNull(PaymentScheduleSettings.Validate(new List<PaymentInstallmentDraft>
        {
            new(50, "Tạm ứng"),
            new(50, "  "),
        }));
        Assert.NotNull(PaymentScheduleSettings.Validate(new List<PaymentInstallmentDraft>
        {
            new(100, "Nghiệm thu"),
            new(0, "Nghiệm thu"),
        }));
        Assert.NotNull(PaymentScheduleSettings.Validate(new List<PaymentInstallmentDraft>()));
    }

    [Fact]
    public void RemoveAt_RemovesMiddle_KeepsLast()
    {
        var list = PaymentScheduleSettings.Default();
        PaymentScheduleSettings.RemoveAt(list, 1);
        Assert.Equal(2, list.Count);
        Assert.Equal("Nghiệm thu", list[1].Milestone);
        Assert.Equal(60, PaymentScheduleSettings.Sum(list));
    }

    [Fact]
    public void RemoveAt_LastInstallment_Blocked()
    {
        var list = PaymentScheduleSettings.Default();
        Assert.Throws<RuleException>(() => PaymentScheduleSettings.RemoveAt(list, 2));
        Assert.Equal(3, list.Count);
        var single = new List<PaymentInstallmentDraft> { new(100, "Nghiệm thu") };
        Assert.Throws<RuleException>(() => PaymentScheduleSettings.RemoveAt(single, 0));
    }
}
