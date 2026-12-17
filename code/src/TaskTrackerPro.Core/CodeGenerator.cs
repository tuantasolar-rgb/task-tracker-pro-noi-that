using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

/// <summary>
/// Việc 130, vòng W1 (STD-G1/G2): 1 helper sinh mã chung thay 3 bản MAX+1
/// (<c>QuoteService.NextQuoteCode</c>, <c>ContractService.NextCode</c>,
/// <c>ChangeOrderService.NextCode</c>). Mã = tiền tố + số thứ tự 6 chữ số,
/// lấy từ max hậu tố số đã commit (kể cả mã tạo tay lệch chuẩn cũng tính nếu
/// parse được — giữ nguyên ngữ nghĩa 3 bản cũ).
///
/// STD-G2: mã phải sinh TRONG transaction (truyền <c>tx</c> vào) + thử lại khi
/// UNIQUE — 2 lần tạo song song có thể tính cùng 1 mã MAX+1, lần sau sẽ
/// UNIQUE fail rồi tính lại. App 1 người dùng/1 kết nối nên đua thật gần như
/// không xảy ra; retry chỉ là phòng thủ sâu (tối đa 3 lần, rồi ném lỗi gốc).
/// </summary>
public static class CodeGenerator
{
    /// <summary>Mã tiếp theo của 1 bảng: tiền tố + (max hậu tố số + 1), 6 chữ số.
    /// <paramref name="table"/> và <paramref name="prefix"/> là hằng số nội bộ
    /// của code gọi (không phải nhập người dùng) nên ghép thẳng vào SQL.</summary>
    public static string NextCode(AppDb db, SqliteTransaction? tx, string table, string prefix)
    {
        var max = 0;
        using var cmd = db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = $"SELECT Code FROM {table} WHERE Code LIKE '{prefix}-%';";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var code = r.GetString(0);
            if (code.Length > prefix.Length + 1
                && int.TryParse(code.AsSpan(prefix.Length + 1), out var n) && n > max) max = n;
        }

        return $"{prefix}-{max + 1:D6}";
    }

    /// <summary>Chạy <paramref name="action"/> (tạo mới 1 bản ghi có mã sinh từ
    /// <see cref="NextCode"/>); nếu mã vừa tính bị 1 transaction khác chiếm
    /// trước (UNIQUE trên cột Code của <paramref name="table"/>) thì thử lại
    /// tối đa 3 lần, mỗi lần tính lại mã. Lỗi khác (hoặc hết 3 lần) ném lại
    /// như cũ — không nuốt lỗi.</summary>
    public static T RetryOnCodeConflict<T>(Func<T> action, string table)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return action();
            }
            catch (SqliteException ex) when (attempt < 3 && IsUniqueCodeViolation(ex, table))
            {
                // Mã MAX+1 vừa tính đã bị transaction khác chiếm — tính lại ở lần thử sau.
            }
        }
    }

    private static bool IsUniqueCodeViolation(SqliteException ex, string table) =>
        // SQLITE_CONSTRAINT = 19 (Microsoft.Data.Sqlite expose mã số nguyên qua
        // SqliteException.SqliteErrorCode, không có enum tên SqliteErrorCode).
        ex.SqliteErrorCode == 19
        && ex.Message.Contains("UNIQUE constraint failed", StringComparison.Ordinal)
        && ex.Message.Contains($"{table}.Code", StringComparison.Ordinal);
}
