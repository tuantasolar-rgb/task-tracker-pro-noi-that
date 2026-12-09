using Microsoft.Data.Sqlite;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

/// <summary>R1 — helper dùng chung cho test schema/migration/service: DB tạm + đọc thô qua SQL.</summary>
public static class TestDbHelper
{
    public static string NewTempPath()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ttpro-r1-tests");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, Guid.NewGuid().ToString("N") + ".db");
    }

    /// <summary>R3 — dựng query dict cho Route (dùng chung cho test WebApi).</summary>
    public static Dictionary<string, string?> Q(params (string, string)[] pairs) =>
        pairs.ToDictionary(p => p.Item1, p => (string?)p.Item2);

    /// <summary>R4 — seed dữ liệu mẫu V2.1 (Q6) lên DB test đã mở. Cần
    /// <see cref="AppState.Initialize"/> trước (người hiện tại phải là Quản lý —
    /// user seed mặc định của DB mới). Dọn bằng <see cref="DeleteDbFiles"/> sau test.</summary>
    public static SampleBatch SeedSampleV21(AppDb db)
    {
        return new SampleDataV21(db).Seed(AppState.Tasks!.CurrentUser);
    }

    public static void DeleteDbFiles(string path)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" })
        {
            try
            {
                var f = path + suffix;
                if (File.Exists(f)) File.Delete(f);
            }
            catch
            {
                // Bỏ qua — file tạm, OS dọn sau.
            }
        }
    }

    public static void Exec(SqliteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    public static long ScalarLong(SqliteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        // SUM() trên cột REAL trả về Double — Convert xử lý cả long lẫn double.
        return Convert.ToInt64(cmd.ExecuteScalar()!);
    }

    public static string? ScalarString(SqliteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar() as string;
    }

    public static double? ScalarDouble(SqliteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        var v = cmd.ExecuteScalar();
        return v is null or DBNull ? null : Convert.ToDouble(v);
    }

    public static bool TableExists(SqliteConnection conn, string table)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $t;";
        cmd.Parameters.AddWithValue("$t", table);
        return (long)cmd.ExecuteScalar()! > 0;
    }

    public static HashSet<string> Columns(SqliteConnection conn, string table)
    {
        var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info({table});";
        using var r = cmd.ExecuteReader();
        while (r.Read()) cols.Add(r.GetString(1));
        return cols;
    }

    /// <summary>Định nghĩa cột: tên → (kiểu, notnull, giá trị mặc định). Đọc từ PRAGMA table_info.</summary>
    public static Dictionary<string, (string Type, bool NotNull, string? Default)> ColumnDefs(
        SqliteConnection conn, string table)
    {
        var defs = new Dictionary<string, (string, bool, string?)>(StringComparer.OrdinalIgnoreCase);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info({table});";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var name = r.GetString(1);
            var type = r.GetString(2);
            var notNull = r.GetInt32(3) == 1;
            var dflt = r.IsDBNull(4) ? null : r.GetString(4);
            defs[name] = (type, notNull, dflt);
        }

        return defs;
    }

    public static long UserVersion(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA user_version;";
        return (long)cmd.ExecuteScalar()!;
    }
}
