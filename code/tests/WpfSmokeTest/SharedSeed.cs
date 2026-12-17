using TaskTrackerPro.Core;

namespace WpfSmokeTest;

/// <summary>STD-G1 (việc 130, vòng W1): seed dùng chung cho R12/R16/R17/R18UiChecks —
/// thay các bản InsertQuote/InsertMaterial/InsertProject lặp nhau (deal + báo giá
/// 1 nhóm "Tủ bếp" + hạng mục chuẩn 80M + 40M, vật tư, dòng BOM). Mọi giá trị
/// giữ nguyên y hệt từng bản cũ (VatPercent 10, DepositPercent 50, ValidDays 30,
/// VAT dòng 10%, đơn vị "bộ"). Chỉ build trên VM Linux; check chạy thật trên CI.</summary>
internal static class SharedSeed
{
    public static long InsertMaterial(AppDb db, string code, string name, double openingStock, double avgCost = 0)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) " +
            "VALUES ($c, $n, 'tấm', 0, $s, 0, 0, $a, '2026-12-15T00:00:00Z'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$s", openingStock);
        cmd.Parameters.AddWithValue("$a", avgCost);
        return (long)cmd.ExecuteScalar()!;
    }

    public static long MaterialId(AppDb db, string code)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id FROM Materials WHERE Code = $c;";
        cmd.Parameters.AddWithValue("$c", code);
        return (long)cmd.ExecuteScalar()!;
    }

    public static long QuoteId(AppDb db, string code)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id FROM Quotes WHERE Code = $c;";
        cmd.Parameters.AddWithValue("$c", code);
        return (long)cmd.ExecuteScalar()!;
    }

    public static long InsertProject(AppDb db, string code, string name, string customer = "Nguyễn Văn Mẫu")
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer, Address, Status) " +
            "VALUES ($c, $n, $cu, 'Số 1 đường Mẫu', 'Đang làm'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$cu", customer);
        return (long)cmd.ExecuteScalar()!;
    }

    /// <summary>Deal + báo giá; không truyền hạng mục → báo giá trơn (như R12),
    /// truyền hạng mục → thêm 1 nhóm "Tủ bếp" + các hạng mục đó (như R16/R17/R18).</summary>
    public static long InsertQuote(AppDb db, string code, QuoteStatus status, long createdById,
        string dealCustomer, string dealProject, string quoteCustomer, string quoteProject,
        string customerPhone = "", string customerAddress = "",
        long? projectId = null, DealStage stage = DealStage.TuVan,
        DateOnly? quoteDate = null, int validDays = 30,
        params (string Desc, long Price)[] items)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var now = DateTime.UtcNow.ToString("o");
        long dealId;
        using (var cmd = db.Conn.CreateCommand())
        {
            cmd.CommandText = "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
                "VALUES ($cu, $pn, $st, $now, $now); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$cu", dealCustomer);
            cmd.Parameters.AddWithValue("$pn", dealProject);
            cmd.Parameters.AddWithValue("$st", (int)stage);
            cmd.Parameters.AddWithValue("$now", now);
            dealId = (long)cmd.ExecuteScalar()!;
        }

        long quoteId;
        using (var cmd = db.Conn.CreateCommand())
        {
            cmd.CommandText = """
                INSERT INTO Quotes (Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                    QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount,
                    TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId)
                VALUES ($c, $d, $cu, $ph, $ad, $pn, $q, $v, 10, 50, NULL, NULL, '', '', '', $s, $u, $now, $now, $p);
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("$c", code);
            cmd.Parameters.AddWithValue("$d", dealId);
            cmd.Parameters.AddWithValue("$cu", quoteCustomer);
            cmd.Parameters.AddWithValue("$ph", customerPhone);
            cmd.Parameters.AddWithValue("$ad", customerAddress);
            cmd.Parameters.AddWithValue("$pn", quoteProject);
            cmd.Parameters.AddWithValue("$q", (quoteDate ?? today).ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$v", validDays);
            cmd.Parameters.AddWithValue("$s", (int)status);
            cmd.Parameters.AddWithValue("$u", createdById);
            cmd.Parameters.AddWithValue("$now", now);
            cmd.Parameters.AddWithValue("$p", projectId is null ? DBNull.Value : projectId.Value);
            quoteId = (long)cmd.ExecuteScalar()!;
        }

        if (items.Length == 0) return quoteId;
        long groupId;
        using (var cmd = db.Conn.CreateCommand())
        {
            cmd.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order], ShowInPdf) " +
                "VALUES ($q, 'Tủ bếp', 3, 0, 1); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$q", quoteId);
            groupId = (long)cmd.ExecuteScalar()!;
        }

        foreach (var (desc, price) in items)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], VatRate, MaterialId)
                VALUES ($q, $g, $d, 1, 'bộ', $p, 0, 0, 10, NULL); SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("$q", quoteId);
            cmd.Parameters.AddWithValue("$g", groupId);
            cmd.Parameters.AddWithValue("$d", desc);
            cmd.Parameters.AddWithValue("$p", price);
            cmd.ExecuteScalar();
        }

        return quoteId;
    }

    /// <summary>Dòng BOM cho báo giá trơn (R12): tạo nhóm "Nhóm 1" + hạng mục "Hạng mục"
    /// rồi gắn dòng BOM cho mã vật tư đó.</summary>
    public static void InsertBomLine(AppDb db, long quoteId, string materialCode, double netQty, double wastePercent)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order]) VALUES ($q, 'Nhóm 1', 3, 0); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$q", quoteId);
        var groupId = (long)cmd.ExecuteScalar()!;
        cmd.CommandText = "INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], MaterialId) " +
            "VALUES ($q, $g, 'Hạng mục', 1, 'tấm', 100000, 0, 0, $m); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$g", groupId);
        cmd.Parameters.AddWithValue("$m", MaterialId(db, materialCode));
        var itemId = (long)cmd.ExecuteScalar()!;
        cmd.CommandText = "INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice) " +
            "VALUES ($q, $i, $m, $n, $w, 'tấm', 100000);";
        cmd.Parameters.AddWithValue("$i", itemId);
        cmd.Parameters.AddWithValue("$n", netQty);
        cmd.Parameters.AddWithValue("$w", wastePercent);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Dòng BOM gắn vào hạng mục đầu tiên đã có của báo giá (R16/R18):
    /// báo giá đã có hạng mục chuẩn từ <see cref="InsertQuote"/>.</summary>
    public static void InsertBomLineForFirstItem(AppDb db, long quoteId, string materialCode,
        double netQty, double wastePercent, long unitPrice)
    {
        long itemId;
        using (var cmd = db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT Id FROM QuoteItems WHERE QuoteId = $q ORDER BY Id LIMIT 1;";
            cmd.Parameters.AddWithValue("$q", quoteId);
            itemId = (long)cmd.ExecuteScalar()!;
        }

        using var bom = db.Conn.CreateCommand();
        bom.CommandText = "INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice) " +
            "VALUES ($q, $i, $m, $n, $w, 'tấm', $p);";
        bom.Parameters.AddWithValue("$q", quoteId);
        bom.Parameters.AddWithValue("$i", itemId);
        bom.Parameters.AddWithValue("$m", MaterialId(db, materialCode));
        bom.Parameters.AddWithValue("$n", netQty);
        bom.Parameters.AddWithValue("$w", wastePercent);
        bom.Parameters.AddWithValue("$p", unitPrice);
        bom.ExecuteNonQuery();
    }
}
