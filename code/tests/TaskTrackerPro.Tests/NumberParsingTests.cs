using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// W3 (việc 130, S12 + parse số VN): parse số kiểu VN "1,5" — helper NumberParsing
// đã có sẵn do W4 tạo trong Models.cs (đúng quy tắc đã chốt) nên W3 dùng chung,
// KHÔNG tạo lại; test khóa quy tắc + TryParseVnLong (ô tiền VNĐ, thêm ở W3).
public sealed class NumberParsingTests
{
    [Fact]
    public void TryParseVn_CommaDecimal_ReturnsDotDecimal()
    {
        Assert.True(NumberParsing.TryParseVn("1,5", out var value));
        Assert.Equal(1.5, value);
    }

    [Fact]
    public void TryParseVn_DotDecimal_Unchanged()
    {
        Assert.True(NumberParsing.TryParseVn("1.5", out var value));
        Assert.Equal(1.5, value);
    }

    [Fact]
    public void TryParseVn_ThousandsDotAndCommaDecimal()
    {
        Assert.True(NumberParsing.TryParseVn("1.500,5", out var value));
        Assert.Equal(1500.5, value);
    }

    [Fact]
    public void TryParseVn_Empty_ReturnsFalse()
    {
        Assert.False(NumberParsing.TryParseVn("", out _));
        Assert.False(NumberParsing.TryParseVn("   ", out _));
    }

    [Fact]
    public void TryParseVn_NonNumeric_ReturnsFalse()
    {
        Assert.False(NumberParsing.TryParseVn("abc", out _));
    }

    [Fact]
    public void TryParseVn_Null_ReturnsFalse()
    {
        Assert.False(NumberParsing.TryParseVn(null, out _));
    }

    [Fact]
    public void TryParseVn_DotOnlyThousands_ParsesAsThousands()
    {
        // Việc 134 (quyết Giám đốc): "1.500" chỉ có "." và nhóm sau dấu chấm
        // đúng 3 chữ số → dấu chấm là phân cách nghìn kiểu VN → 1500.
        // Quy tắc cũ (W4, việc 130) parse thành 1.5 đã bị quyết này thay thế.
        Assert.True(NumberParsing.TryParseVn("1.500", out var value));
        Assert.Equal(1500, value);
    }

    [Fact]
    public void TryParseVn_MultipleThousandsDots()
    {
        // Việc 134: "1.500.000" → mọi nhóm sau dấu chấm đầu đều 3 chữ số.
        Assert.True(NumberParsing.TryParseVn("1.500.000", out var value));
        Assert.Equal(1500000, value);
    }

    [Fact]
    public void TryParseVn_DotDecimalTwoDigits()
    {
        // Việc 134: "1.50" → nhóm sau dấu chấm chỉ 2 chữ số → giữ parse
        // Invariant (thập phân), không phải phân cách nghìn.
        Assert.True(NumberParsing.TryParseVn("1.50", out var value));
        Assert.Equal(1.5, value);
    }

    [Fact]
    public void TryParseVn_MixedDotGroups_ReturnsFalse()
    {
        // Việc 134: "1.500.5" → nhóm sau dấu chấm đầu là "500" (3 chữ số)
        // nhưng nhóm cuối "5" chỉ 1 chữ số → không phải phân cách nghìn,
        // rơi về parse Invariant thì "1.500.5" không parse được → báo đỏ.
        Assert.False(NumberParsing.TryParseVn("1.500.5", out _));
        Assert.False(NumberParsing.TryParseVnLong("1.500.5", out _));
    }

    [Fact]
    public void TryParseVn_TrimsWhitespace()
    {
        Assert.True(NumberParsing.TryParseVn(" 1,5 ", out var value));
        Assert.Equal(1.5, value);
    }

    [Fact]
    public void TryParseVnLong_DotOnlyThousands()
    {
        // Việc 134 (quyết Giám đốc): "1.500" → 1500 (số nguyên) nên ô tiền
        // nhận. Quy tắc cũ parse thành 1.5 (số lẻ) nên ô tiền từ chối — đã
        // bị quyết này thay thế.
        Assert.True(NumberParsing.TryParseVnLong("1.500", out var value));
        Assert.Equal(1500, value);
    }

    [Fact]
    public void TryParseVnLong_MultipleThousandsDots()
    {
        // Việc 134: "1.500.000" → 1500000 (số nguyên) nên ô tiền nhận.
        Assert.True(NumberParsing.TryParseVnLong("1.500.000", out var value));
        Assert.Equal(1500000, value);
    }

    [Fact]
    public void TryParseVnLong_Fractional_ReturnsFalse()
    {
        // Ô tiền là số nguyên (VNĐ): "1,5" không thành 15 cũng không làm tròn thành 2,
        // mà không hợp lệ để ô nhập báo lỗi đỏ như "1.5" hiện nay.
        Assert.False(NumberParsing.TryParseVnLong("1,5", out _));
        Assert.False(NumberParsing.TryParseVnLong("1.5", out _));
    }

    [Fact]
    public void TryParseVnLong_PlainInteger()
    {
        Assert.True(NumberParsing.TryParseVnLong("15", out var value));
        Assert.Equal(15, value);
    }

    [Fact]
    public void TryParseVnLong_PlainThousands()
    {
        Assert.True(NumberParsing.TryParseVnLong("1500", out var value));
        Assert.Equal(1500, value);
    }
}
