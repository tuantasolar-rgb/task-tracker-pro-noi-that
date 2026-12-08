// Test tối thiểu chứng minh dự án xUnit chạy (áp dụng skill addyosmani,
// việc bản đồ id 61). Chỉ test hàm thuần trong Core, không DB, không UI.
// KHÔNG làm tính năng cảnh báo trùng lịch ở đây — đó là việc thử lại TDD
// của Đội Nghiên cứu sau (code thử chỉ nằm trong dự án test này).
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class CoreNamesTests
{
    [Fact]
    public void QuoteStatusNames_NameOf_Nhap_ReturnsVietnameseName()
    {
        // Arrange + Act
        var name = QuoteStatusNames.NameOf(QuoteStatus.Nhap);

        // Assert
        Assert.Equal("Nháp", name);
    }

    [Fact]
    public void MoneyFormat_Vnd_FormatsWithThousandsSeparator()
    {
        // Arrange + Act
        var text = MoneyFormat.Vnd(125_000_000);

        // Assert
        Assert.Equal("125.000.000 đ", text);
    }
}
