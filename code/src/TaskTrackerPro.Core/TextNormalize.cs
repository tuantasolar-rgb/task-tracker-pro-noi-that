using System.Globalization;
using System.Text;

namespace TaskTrackerPro.Core;

/// <summary>O-3 (V2-13): chuẩn hóa chữ để tìm không dấu (chỉ dùng cho tìm vật tư
/// trong vòng này): tách dấu (FormD) → bỏ ký tự không cách (NonSpacingMark) →
/// Đ/đ thành D/d → ToLowerInvariant. Vd: "GIẢM" → "giam", "Ống" → "ong".</summary>
public static class TextNormalize
{
    public static string Normalize(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (var c in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(c switch { 'Đ' => 'D', 'đ' => 'd', _ => c });
        }
        return sb.ToString().ToLowerInvariant();
    }
}
