namespace TaskTrackerPro.Core;

/// <summary>
/// R2 — Đổi số tiền VNĐ (số nguyên, không âm) thành chữ tiếng Việt, VD 120.000.000 →
/// "Một trăm hai mươi triệu đồng chẵn" (spec V2.1 §C-S14 — hàm đổi số thành chữ viết
/// trong code, thuật toán xác định, không dùng thư viện ngoài). Dùng cho [Xem trước]
/// mẫu hợp đồng ở S6 (placeholder {Tổng bằng chữ}) và sau này ở S14.
/// </summary>
public static class NumberToVietnameseWords
{
    private static readonly string[] Digits =
        { "không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín" };

    private static readonly string[] Scales =
        { "", "nghìn", "triệu", "tỷ", "nghìn tỷ", "triệu tỷ", "tỷ tỷ" };

    public static string Convert(long amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Số tiền không được âm.");
        if (amount == 0) return "Không đồng chẵn";
        var groups = new List<(int Value, int Scale)>();
        var scale = 0;
        var rest = amount;
        while (rest > 0)
        {
            groups.Add(((int)(rest % 1000), scale));
            rest /= 1000;
            scale++;
        }

        groups.Reverse();
        var parts = groups.Where(g => g.Value > 0)
            .Select((g, i) => ReadGroup(g.Value, isMostSignificant: i == 0)
                + (g.Scale == 0 ? "" : " " + Scales[g.Scale]));
        var text = string.Join(" ", parts);
        return char.ToUpperInvariant(text[0]) + text[1..] + " đồng chẵn";
    }

    /// <summary>Đọc 1 nhóm 3 chữ số (1–999): "một trăm lẻ năm", "hai mươi mốt", "mười lăm".
    /// Nhóm không phải nhóm cao nhất mà dưới 100 thì thêm "lẻ" (1.005 → "một nghìn lẻ năm").</summary>
    private static string ReadGroup(int value, bool isMostSignificant)
    {
        var hundreds = value / 100;
        var tens = value / 10 % 10;
        var ones = value % 10;
        var parts = new List<string>();
        if (hundreds > 0)
        {
            parts.Add(Digits[hundreds] + " trăm");
        }

        if (tens == 0)
        {
            if (ones > 0) parts.Add(hundreds > 0 || !isMostSignificant ? "lẻ " + Digits[ones] : Digits[ones]);
        }
        else if (tens == 1)
        {
            parts.Add("mười" + ones switch
            {
                0 => "",
                1 => " một",
                5 => " lăm",
                _ => " " + Digits[ones],
            });
        }
        else
        {
            // Việc 128 (SPEC-N9): 4 sau "mươi" đọc "tư" ("hai mươi tư") — chuẩn
            // tiền bằng chữ; 4 ở hàng đơn vị độc lập ("bốn") và sau "mười"
            // ("mười bốn") giữ nguyên.
            parts.Add(Digits[tens] + " mươi" + ones switch
            {
                0 => "",
                1 => " mốt",
                4 => " tư",
                5 => " lăm",
                _ => " " + Digits[ones],
            });
        }

        return string.Join(" ", parts);
    }
}
