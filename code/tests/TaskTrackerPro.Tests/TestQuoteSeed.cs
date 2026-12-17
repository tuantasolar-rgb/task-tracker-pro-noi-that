using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

/// <summary>STD-G1 (việc 130, vòng W1): seed báo giá dùng chung cho R16/R17 —
/// thay ~60 dòng seed trùng nhau (dự án + deal + báo giá 1 nhóm "Tủ bếp" +
/// hạng mục + vật tư/BOM). Mọi giá trị giữ nguyên y hệt 2 bản cũ
/// (VatPercent 10, DepositPercent 50, ValidDays 30, VAT dòng 10%, đơn vị "bộ").
/// Không truyền hạng mục → 2 hạng mục chuẩn 80M + 40M (tổng 132M gồm VAT).</summary>
internal static class TestQuoteSeed
{
    public static long SeedProject(AppDb db, string code = "DA-000001",
        string name = "Căn hộ Sunrise", string customer = "Nguyễn Văn Mẫu")
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer, Address, Status) " +
            "VALUES ($c, $n, $cu, 'Số 1 đường Mẫu', 'Đang làm'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$cu", customer);
        return (long)cmd.ExecuteScalar()!;
    }

    public static long SeedDeal(AppDb db, string projectName = "Căn hộ mẫu")
    {
        var now = DateTime.UtcNow.ToString("o");
        TestDbHelper.Exec(db.Conn,
            "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
            $"VALUES ('Nguyễn Văn Mẫu', '{projectName}', 0, '{now}', '{now}');");
        return TestDbHelper.ScalarLong(db.Conn, "SELECT Id FROM Deals ORDER BY Id DESC LIMIT 1;");
    }

    public static long SeedQuote(AppDb db, long managerId, long dealId, long? projectId = null,
        string code = "BG-000001", params (string Desc, long Price)[] items)
    {
        if (items.Length == 0)
            items = new[] { ("Tủ bếp gỗ công nghiệp", 80_000_000L), ("Kệ tivi + tủ áo", 40_000_000L) };
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Quotes (Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount,
                TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId)
            VALUES ($c, $d, 'Nguyễn Văn Mẫu', '0900000001', 'Số 1 đường Mẫu', 'Căn hộ mẫu',
                $q, 30, 10, 50, NULL, NULL, '', '', '', 0, $u, $now, $now, $p);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$d", dealId);
        cmd.Parameters.AddWithValue("$q", today.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$u", managerId);
        cmd.Parameters.AddWithValue("$now", now);
        cmd.Parameters.AddWithValue("$p", projectId is null ? DBNull.Value : projectId.Value);
        var quoteId = (long)cmd.ExecuteScalar()!;
        // Command mới cho nhóm: tái dùng cmd cũ sẽ giữ $q = chuỗi ngày QuoteDate,
        // không phải quoteId → QuoteGroups.QuoteId sai → vi phạm FK (bẫy R17).
        using var groupCmd = db.Conn.CreateCommand();
        groupCmd.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order], ShowInPdf) " +
            "VALUES ($q, 'Tủ bếp', 3, 0, 1); SELECT last_insert_rowid();";
        groupCmd.Parameters.AddWithValue("$q", quoteId);
        var groupId = (long)groupCmd.ExecuteScalar()!;
        foreach (var (desc, price) in items)
        {
            // Command mới cho mỗi item: tái dùng 1 command + AddWithValue trùng tên
            // tham số ở vòng lặp thứ 2 ném InvalidOperationException (bẫy R17).
            using var itemCmd = db.Conn.CreateCommand();
            itemCmd.CommandText = """
                INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], VatRate, MaterialId)
                VALUES ($q, $g, $d, 1, 'bộ', $p, 0, 0, 10, NULL); SELECT last_insert_rowid();
                """;
            itemCmd.Parameters.AddWithValue("$q", quoteId);
            itemCmd.Parameters.AddWithValue("$g", groupId);
            itemCmd.Parameters.AddWithValue("$d", desc);
            itemCmd.Parameters.AddWithValue("$p", price);
            itemCmd.ExecuteScalar();
        }

        return quoteId;
    }

    public static long SeedMaterial(AppDb db, string code, string name = "Ván MDF",
        double openingStock = 100, double avgCost = 0)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) " +
            "VALUES ($c, $n, 'tấm', 0, $o, 0, 0, $a, '2026-12-15T00:00:00Z'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$o", openingStock);
        cmd.Parameters.AddWithValue("$a", avgCost.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return (long)cmd.ExecuteScalar()!;
    }

    public static void SeedBomLine(AppDb db, long quoteId, long itemId, long materialId, double netQty)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice) " +
            "VALUES ($q, $i, $m, $n, 0, 'tấm', 0);";
        cmd.Parameters.AddWithValue("$q", quoteId);
        cmd.Parameters.AddWithValue("$i", itemId);
        cmd.Parameters.AddWithValue("$m", materialId);
        cmd.Parameters.AddWithValue("$n", netQty);
        cmd.ExecuteNonQuery();
    }
}
