using Microsoft.Data.Sqlite;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R13 — S12 Soạn báo giá (spec V2.1 §C-S12, kế hoạch §2.12/§0-K1/§0-K2):
// VAT theo dòng (10%/8%, bỏ VAT cấp báo giá + logic cọc 50%), gợi ý kho, ẩn/hiện nhóm
// khi xuất PDF, lịch thanh toán N đợt (mặc định 40/40/20 từ S6).
// Test viết TRƯỚC code (đỏ): service-level qua AppDb thật trên DB tạm.
public sealed class R13QuoteTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly TaskState _tasks;
    private readonly User _manager;
    private readonly User _tho;

    public R13QuoteTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        _tasks = AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        _tho = new UserService(_db).Add(_manager, "Anh Thợ R13", (long)Role.Tho);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private QuoteService Svc() => new(_db);

    private static QuoteItem Item(double qty, long unitPrice, double vatRate = 10, long? materialId = null) => new()
    {
        Description = "Hạng mục",
        Quantity = qty,
        Unit = "m²",
        UnitPrice = unitPrice,
        Type = QuoteItemType.VatLieu,
        VatRate = vatRate,
        MaterialId = materialId,
    };

    private long SeedDeal()
    {
        var now = DateTime.UtcNow.ToString("o");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
            $"VALUES ('Nguyễn Văn Mẫu', 'Căn hộ mẫu', 0, '{now}', '{now}');");
        return TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Deals ORDER BY Id DESC LIMIT 1;");
    }

    private long SeedQuote(long dealId, double? discountPercent = null, long? discountAmount = null)
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Quotes (Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount,
                TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId)
            VALUES ('BG-000001', $d, 'Nguyễn Văn Mẫu', '', '', 'Căn hộ mẫu',
                $q, 30, 10, 50, $dp, $da, '', '', '', 0, $u, $now, $now, NULL);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$d", dealId);
        cmd.Parameters.AddWithValue("$q", Today.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$dp", discountPercent is null ? DBNull.Value : discountPercent.Value);
        cmd.Parameters.AddWithValue("$da", discountAmount is null ? DBNull.Value : discountAmount.Value);
        cmd.Parameters.AddWithValue("$u", _manager.Id);
        cmd.Parameters.AddWithValue("$now", now);
        return (long)cmd.ExecuteScalar()!;
    }

    private long SeedGroup(long quoteId, string name, bool showInPdf = true, int step = 3)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order], ShowInPdf) " +
            "VALUES ($q, $n, $s, 0, $v); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$q", quoteId);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$s", step);
        cmd.Parameters.AddWithValue("$v", showInPdf ? 1 : 0);
        return (long)cmd.ExecuteScalar()!;
    }

    private long SeedItem(long quoteId, long groupId, string desc, double qty, long unitPrice,
        double vatRate = 10, long? materialId = null)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], VatRate, MaterialId)
            VALUES ($q, $g, $d, $qty, 'm²', $p, 0, 0, $v, $m); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$q", quoteId);
        cmd.Parameters.AddWithValue("$g", groupId);
        cmd.Parameters.AddWithValue("$d", desc);
        cmd.Parameters.AddWithValue("$qty", qty);
        cmd.Parameters.AddWithValue("$p", unitPrice);
        cmd.Parameters.AddWithValue("$v", vatRate);
        cmd.Parameters.AddWithValue("$m", materialId is null ? DBNull.Value : materialId.Value);
        return (long)cmd.ExecuteScalar()!;
    }

    private long SeedMaterial(string code, string name, double openingStock, double avgCost = 0)
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) " +
            $"VALUES ('{code}', '{name}', 'tấm', 0, {openingStock.ToString(System.Globalization.CultureInfo.InvariantCulture)}, 0, 0, " +
            $"{avgCost.ToString(System.Globalization.CultureInfo.InvariantCulture)}, '2026-12-15T00:00:00Z');");
        return TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM Materials WHERE Code = '{code}';");
    }

    // ---------- VAT theo dòng ----------

    [Fact]
    public void ComputeTotals_AllVat10()
    {
        var quote = new Quote();
        var items = new[] { Item(1, 80_000_000), Item(1, 40_000_000) };
        var t = QuoteService.ComputeTotals(quote, items);
        Assert.Equal(120_000_000, t.Subtotal);
        Assert.Equal(0, t.Discount);
        Assert.Equal(12_000_000, t.VatTotal);
        Assert.Equal(132_000_000, t.GrandTotal);
        Assert.Equal(new[] { 88_000_000L, 44_000_000L }, t.LineTotals);
    }

    [Fact]
    public void ComputeTotals_WithVat8Line()
    {
        var quote = new Quote();
        var items = new[] { Item(1, 80_000_000, 10), Item(1, 40_000_000, 8) };
        var t = QuoteService.ComputeTotals(quote, items);
        Assert.Equal(120_000_000, t.Subtotal);
        Assert.Equal(11_200_000, t.VatTotal);
        Assert.Equal(131_200_000, t.GrandTotal);
        Assert.Equal(new[] { 88_000_000L, 43_200_000L }, t.LineTotals);
    }

    [Fact]
    public void ComputeTotals_WithDiscountPercent()
    {
        var quote = new Quote { DiscountPercent = 10 };
        var items = new[] { Item(1, 80_000_000), Item(1, 40_000_000) };
        var t = QuoteService.ComputeTotals(quote, items);
        Assert.Equal(120_000_000, t.Subtotal);
        Assert.Equal(12_000_000, t.Discount);
        // VAT 10% tính trên 108tr sau chiết khấu (chiết khấu chia theo tỉ trọng dòng).
        Assert.Equal(10_800_000, t.VatTotal);
        Assert.Equal(118_800_000, t.GrandTotal);
    }

    [Fact]
    public void ComputeTotals_WithDiscountAmount()
    {
        var quote = new Quote { DiscountAmount = 20_000_000 };
        var items = new[] { Item(1, 80_000_000), Item(1, 40_000_000) };
        var t = QuoteService.ComputeTotals(quote, items);
        Assert.Equal(20_000_000, t.Discount);
        Assert.Equal(10_000_000, t.VatTotal);
        Assert.Equal(110_000_000, t.GrandTotal);
    }

    [Fact]
    public void ComputeTotals_DiscountAmountBeatsPercent()
    {
        // Cùng quy ước với AppDb.ComputeQuoteGrandTotal (V2): số tiền thắng % khi cả 2 có.
        var quote = new Quote { DiscountPercent = 10, DiscountAmount = 5_000_000 };
        var items = new[] { Item(1, 100_000_000) };
        var t = QuoteService.ComputeTotals(quote, items);
        Assert.Equal(5_000_000, t.Discount);
        Assert.Equal(104_500_000, t.GrandTotal);
    }

    [Fact]
    public void ComputeTotals_DiscountClampedToSubtotal()
    {
        var quote = new Quote { DiscountAmount = 200_000_000 };
        var items = new[] { Item(1, 120_000_000) };
        var t = QuoteService.ComputeTotals(quote, items);
        Assert.Equal(120_000_000, t.Discount);
        Assert.Equal(0, t.VatTotal);
        Assert.Equal(0, t.GrandTotal);
    }

    [Fact]
    public void ComputeTotals_Discount_LargestRemainder_NoNegativeLine()
    {
        // STD-C2 (việc 127, DANH-GIA-DOT-34 §2): 11 dòng (10×10đ + 1×1đ), CK 95đ, VAT 10%.
        // Code cũ: dòng cuối nhận phần dư 95 − 90 = 5 trên dòng 1đ → −4đ.
        // Phân bổ largest-remainder đúng: 4 dòng CK 10, 6 dòng CK 9, dòng cuối CK 1.
        var quote = new Quote { DiscountAmount = 95 };
        var items = new List<QuoteItem>();
        for (var i = 0; i < 10; i++) items.Add(Item(1, 10));
        items.Add(Item(1, 1));
        var t = QuoteService.ComputeTotals(quote, items);
        Assert.Equal(101, t.Subtotal);
        Assert.Equal(95, t.Discount);
        Assert.Equal(6, t.GrandTotal);
        Assert.Equal(0, t.VatTotal);
        Assert.All(t.LineTotals, lt => Assert.True(lt >= 0));
        // Sau CK: 4 dòng 0đ → 0; 6 dòng 1đ → Round(1,1) = 1; dòng cuối 0đ → 0.
        Assert.Equal(new[] { 0L, 0, 0, 0, 1, 1, 1, 1, 1, 1, 0 }, t.LineTotals);
    }

    [Fact]
    public void ComputeTotals_DiscountFull_AllLinesZero()
    {
        // STD-C2 biên: chiết khấu 100% subtotal → mọi dòng về 0, không dòng nào âm.
        var quote = new Quote { DiscountAmount = 101 };
        var items = new List<QuoteItem>();
        for (var i = 0; i < 10; i++) items.Add(Item(1, 10));
        items.Add(Item(1, 1));
        var t = QuoteService.ComputeTotals(quote, items);
        Assert.Equal(101, t.Discount);
        Assert.Equal(0, t.GrandTotal);
        Assert.All(t.LineTotals, lt => Assert.Equal(0, lt));
    }

    [Fact]
    public void ComputeTotals_DiscountZero_Unchanged()
    {
        // STD-C2 biên: chiết khấu 0đ → tổng không đổi (10 dòng × 11đ + 1 dòng × 1đ).
        var quote = new Quote { DiscountAmount = 0 };
        var items = new List<QuoteItem>();
        for (var i = 0; i < 10; i++) items.Add(Item(1, 10));
        items.Add(Item(1, 1));
        var t = QuoteService.ComputeTotals(quote, items);
        Assert.Equal(0, t.Discount);
        Assert.Equal(111, t.GrandTotal);
        Assert.Equal(new[] { 11L, 11, 11, 11, 11, 11, 11, 11, 11, 11, 1 }, t.LineTotals);
    }

    [Fact]
    public void ComputeTotals_RejectsVatRateOtherThan8Or10()
    {
        var quote = new Quote();
        Assert.Throws<RuleException>(() =>
            QuoteService.ComputeTotals(quote, new[] { Item(1, 1_000_000, 5) }));
        Assert.Throws<RuleException>(() =>
            QuoteService.ComputeTotals(quote, new[] { Item(1, 1_000_000, 0) }));
        Assert.Throws<RuleException>(() =>
            QuoteService.ComputeTotals(quote, new[] { Item(0, 1_000_000) }));
        Assert.Throws<RuleException>(() =>
            QuoteService.ComputeTotals(quote, new[] { Item(1, -1) }));
    }

    [Fact]
    public void ComputeTotals_IgnoresQuoteLevelVatAndDeposit_F7()
    {
        // F7: logic S12 KHÔNG dùng VatPercent/DepositPercent cấp báo giá nữa.
        // Đổi 2 field đó phải không làm thay đổi tổng tiền.
        var items = new[] { Item(1, 80_000_000, 10), Item(1, 40_000_000, 8) };
        var a = QuoteService.ComputeTotals(new Quote { VatPercent = 10, DepositPercent = 50 }, items);
        var b = QuoteService.ComputeTotals(new Quote { VatPercent = 0, DepositPercent = 0 }, items);
        Assert.Equal(a.Subtotal, b.Subtotal);
        Assert.Equal(a.Discount, b.Discount);
        Assert.Equal(a.VatTotal, b.VatTotal);
        Assert.Equal(a.GrandTotal, b.GrandTotal);
        Assert.Equal(a.LineTotals, b.LineTotals);
        Assert.Equal(131_200_000, a.GrandTotal);
    }

    [Fact]
    public void Vat8_Note_MentionsDecree174_And_Expiry()
    {
        Assert.Contains("174/2025", QuoteService.Vat8Note);
        Assert.Contains("31/12/2026", QuoteService.Vat8Note);
        Assert.Equal(new DateOnly(2026, 12, 31), QuoteService.Vat8Expiry);
    }

    [Fact]
    public void Vat8ExpiryWarning_BeforeExpiry_Null_And_After_Warns()
    {
        Assert.Null(QuoteService.Vat8ExpiryWarning(new DateOnly(2026, 12, 31)));
        var warning = QuoteService.Vat8ExpiryWarning(new DateOnly(2027, 1, 1));
        Assert.NotNull(warning);
        Assert.Contains("hết hạn", warning);
    }

    // ---------- Gợi ý kho ----------

    [Fact]
    public void SuggestMaterials_TooShort_ReturnsEmpty()
    {
        SeedMaterial("GO-001", "Gỗ sồi", 10, 250_000);
        Assert.Empty(Svc().SuggestMaterials(""));
        Assert.Empty(Svc().SuggestMaterials(" "));
        Assert.Empty(Svc().SuggestMaterials("G"));
    }

    [Fact]
    public void SuggestMaterials_MaxFive_InNameOrder()
    {
        for (var i = 1; i <= 7; i++)
            SeedMaterial($"GO-00{i}", $"Gỗ mẫu {i}", 10, 100_000);
        var found = Svc().SuggestMaterials("Gỗ");
        Assert.Equal(5, found.Count);
        Assert.Equal("Gỗ mẫu 1", found[0].Name);
        Assert.Equal("Gỗ mẫu 5", found[4].Name);
    }

    [Fact]
    public void SuggestMaterials_MatchesCodeToo()
    {
        SeedMaterial("GACH-6060", "Gạch lát", 20, 150_000);
        var found = Svc().SuggestMaterials("GACH");
        Assert.Single(found);
        Assert.Equal("GACH-6060", found[0].Code);
    }

    [Fact]
    public void SuggestMaterials_IncludesAvailableStockAndSuggestedPrice()
    {
        var id = SeedMaterial("GO-002", "Gỗ tần bì", 10, 250_000);
        var found = Svc().SuggestMaterials("tần bì");
        Assert.Single(found);
        Assert.Equal(id, found[0].MaterialId);
        Assert.Equal(10, found[0].AvailableStock);
        Assert.Equal(250_000, found[0].SuggestedUnitPrice);
    }

    [Fact]
    public void ApplySuggestion_SetsMaterialIdAndUnitPrice()
    {
        var item = Item(2, 0);
        var suggestion = new MaterialSuggestion(42, "GO-042", "Gỗ sồi", "tấm", 10, 250_000);
        QuoteService.ApplySuggestion(item, suggestion);
        Assert.Equal(42, item.MaterialId);
        Assert.Equal(250_000, item.UnitPrice);
    }

    [Fact]
    public void FreeTextItem_WithoutSuggestion_HasNoMaterialId()
    {
        // Nhập tự do: dòng không gắn mã kho vẫn tính tổng bình thường.
        var item = Item(1, 5_000_000);
        Assert.Null(item.MaterialId);
        var t = QuoteService.ComputeTotals(new Quote(), new[] { item });
        Assert.Equal(5_500_000, t.GrandTotal);
    }

    // ---------- Ẩn/hiện nhóm khi xuất PDF ----------

    [Fact]
    public void PdfGroupSummary_Default_AllVisible()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        SeedGroup(quoteId, "Tủ bếp");
        SeedGroup(quoteId, "Giường ngủ");
        var (visible, total) = Svc().PdfGroupSummary(quoteId);
        Assert.Equal((2, 2), (visible, total));
        Assert.Equal("Xuất 2/2 nhóm hạng mục.", Svc().PdfGroupSummaryText(quoteId));
    }

    [Fact]
    public void PdfGroupSummary_HiddenGroup_ExcludedButStillInTotal()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var g1 = SeedGroup(quoteId, "Tủ bếp");
        var g2 = SeedGroup(quoteId, "Giường ngủ");
        SeedItem(quoteId, g1, "Tủ", 1, 80_000_000);
        SeedItem(quoteId, g2, "Giường", 1, 40_000_000);
        Svc().SetGroupVisibleInPdf(_manager, g2, false);
        var (visible, total) = Svc().PdfGroupSummary(quoteId);
        Assert.Equal((1, 2), (visible, total));
        Assert.Equal("Xuất 1/2 nhóm hạng mục.", Svc().PdfGroupSummaryText(quoteId));
        // Nhóm ẩn khỏi PDF vẫn tính vào tổng tiền.
        var items = Svc().ListItems(quoteId);
        var t = QuoteService.ComputeTotals(Svc().GetQuote(quoteId)!, items);
        Assert.Equal(132_000_000, t.GrandTotal);
    }

    [Fact]
    public void SetGroupVisibleInPdf_Persists()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var g = SeedGroup(quoteId, "Tủ bếp");
        Svc().SetGroupVisibleInPdf(_manager, g, false);
        Assert.False(Svc().ListGroups(quoteId).Single().ShowInPdf);
        Svc().SetGroupVisibleInPdf(_manager, g, true);
        Assert.True(Svc().ListGroups(quoteId).Single().ShowInPdf);
    }

    [Fact]
    public void SetGroupVisibleInPdf_RequiresQuoteCreatePermission()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var g = SeedGroup(quoteId, "Tủ bếp");
        Assert.Throws<RuleException>(() => Svc().SetGroupVisibleInPdf(_tho, g, false));
    }

    [Fact]
    public void QuoteGroup_ShowInPdf_ColumnExists_WithDefaultTrue()
    {
        var cols = TestDbHelper.Columns(_db.Conn, "QuoteGroups");
        Assert.Contains("ShowInPdf", cols);
        var defs = TestDbHelper.ColumnDefs(_db.Conn, "QuoteGroups");
        Assert.Equal("1", defs["ShowInPdf"].Default);
    }

    [Fact]
    public void QuoteGroups_ShowInPdf_AddedToExistingDbWithoutColumn()
    {
        // DB v3 đã tạo trước R13 (thiếu cột) → mở lại phải tự thêm cột, mặc định true.
        var path = TestDbHelper.NewTempPath();
        try
        {
            using (var db = new AppDb(path))
            {
                Assert.Contains("ShowInPdf", TestDbHelper.Columns(db.Conn, "QuoteGroups"));
            }
            using (var raw = new SqliteConnection($"Data Source={path};Pooling=False"))
            {
                raw.Open();
                using var drop = raw.CreateCommand();
                drop.CommandText = "ALTER TABLE QuoteGroups DROP COLUMN ShowInPdf;";
                drop.ExecuteNonQuery();
                Assert.DoesNotContain("ShowInPdf", TestDbHelper.Columns(raw, "QuoteGroups"));
            }
            using var reopened = new AppDb(path);
            Assert.Contains("ShowInPdf", TestDbHelper.Columns(reopened.Conn, "QuoteGroups"));
            Assert.Equal("1", TestDbHelper.ColumnDefs(reopened.Conn, "QuoteGroups")["ShowInPdf"].Default);
        }
        finally
        {
            TestDbHelper.DeleteDbFiles(path);
        }
    }

    // ---------- Lịch thanh toán N đợt ----------

    [Fact]
    public void DefaultSchedule_ReadsFromSettings_NotHardCoded()
    {
        // Chưa đặt S6 → mặc định 40/40/20.
        Assert.Equal(100, PaymentScheduleSettings.Sum(Svc().DefaultSchedule()));
        Assert.Equal("Nghiệm thu", Svc().DefaultSchedule()[^1].Milestone);
        // Đổi lịch mặc định ở S6 → S12 đọc theo, không hard-code 40/40/20.
        new SettingsService(_db).SetSetting(_manager, PaymentScheduleSettings.SettingsKey,
            PaymentScheduleSettings.ToJson(new List<PaymentInstallmentDraft>
            {
                new(50, "Tạm ứng"),
                new(30, "Giao hàng tại xưởng"),
                new(20, "Nghiệm thu"),
            }));
        var custom = Svc().DefaultSchedule();
        Assert.Equal(3, custom.Count);
        Assert.Equal(50, custom[0].Percent);
        Assert.Equal(30, custom[1].Percent);
    }

    [Fact]
    public void LoadSchedule_Empty_ReturnsDefault()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var schedule = Svc().LoadSchedule(quoteId);
        Assert.Equal(3, schedule.Count);
        Assert.Equal(40, schedule[0].Percent);
        Assert.Equal(20, schedule[^1].Percent);
    }

    [Fact]
    public void SaveSchedule_RoundTrip()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var schedule = new List<PaymentInstallmentDraft>
        {
            new(25, "Tạm ứng"),
            new(25, "Giao hàng tại xưởng"),
            new(25, "Lắp đặt"),
            new(25, "Nghiệm thu"),
        };
        Svc().SaveSchedule(_manager, quoteId, schedule, 100_000_000);
        var loaded = Svc().LoadSchedule(quoteId);
        Assert.Equal(4, loaded.Count);
        Assert.Equal(25, loaded[2].Percent);
        Assert.Equal("Lắp đặt", loaded[2].Milestone);
        Assert.Equal("Nghiệm thu", loaded[^1].Milestone);
    }

    [Fact]
    public void SaveSchedule_RejectsSumNot100()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var bad = new List<PaymentInstallmentDraft>
        {
            new(40, "Tạm ứng"),
            new(30, "Giao hàng tại xưởng"),
            new(20, "Nghiệm thu"),
        };
        Assert.Throws<RuleException>(() => Svc().SaveSchedule(_manager, quoteId, bad, 100_000_000));
        Assert.False(Svc().CanSend(quoteId));
    }

    [Fact]
    public void SaveSchedule_RejectsLastMilestoneNotNghiemThu()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var bad = new List<PaymentInstallmentDraft>
        {
            new(50, "Tạm ứng"),
            new(50, "Bàn giao"),
        };
        Assert.Throws<RuleException>(() => Svc().SaveSchedule(_manager, quoteId, bad, 100_000_000));
    }

    [Fact]
    public void SaveSchedule_AmountsSplitFromGrandTotal()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        Svc().SaveSchedule(_manager, quoteId, PaymentScheduleSettings.Default(), 131_200_000);
        var amounts = new List<long>();
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Amount FROM PaymentInstallments WHERE QuoteId = $q ORDER BY [Order];";
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        while (r.Read()) amounts.Add(r.GetInt64(0));
        Assert.Equal(new[] { 52_480_000L, 52_480_000L, 26_240_000L }, amounts);
    }

    // ---------- Việc 130, vòng W1: chặn SaveSchedule trên báo giá Duyet ----------

    [Fact]
    public void SaveSchedule_ApprovedQuote_Throws()
    {
        // Lịch đã chốt khi duyệt — sửa lịch sau duyệt sẽ lệch HĐ (lịch đã chuyển sang HĐ).
        var quoteId = SeedQuote(SeedDeal());
        var g = SeedGroup(quoteId, "Tủ bếp");
        SeedItem(quoteId, g, "Tủ bếp gỗ công nghiệp", 1, 80_000_000);
        SeedItem(quoteId, g, "Kệ tivi + tủ áo", 1, 40_000_000);
        Svc().SaveSchedule(_manager, quoteId, PaymentScheduleSettings.Default(), 132_000_000);
        Svc().Approve(_manager, quoteId);
        Assert.Equal(QuoteStatus.Duyet, Svc().GetQuote(quoteId)!.Status);
        var ex = Assert.Throws<RuleException>(() =>
            Svc().SaveSchedule(_manager, quoteId, PaymentScheduleSettings.Default(), 132_000_000));
        Assert.Contains("đã duyệt", ex.Message);
        // Lịch cũ còn nguyên — chặn không ghi đè gì.
        Assert.Equal(3, Svc().LoadSchedule(quoteId).Count);
    }

    [Fact]
    public void SaveSchedule_DraftAndSentQuote_Saves()
    {
        var quoteId = SeedQuote(SeedDeal());
        var g = SeedGroup(quoteId, "Tủ bếp");
        SeedItem(quoteId, g, "Tủ", 1, 80_000_000);
        // Nháp: lưu được.
        Svc().SaveSchedule(_manager, quoteId, PaymentScheduleSettings.Default(), 88_000_000);
        Svc().SendQuote(_manager, quoteId);
        Assert.Equal(QuoteStatus.DaGui, Svc().GetQuote(quoteId)!.Status);
        // Đã gửi: vẫn lưu được (chỉ Duyet mới bị chặn).
        Svc().SaveSchedule(_manager, quoteId, PaymentScheduleSettings.Default(), 88_000_000);
        Assert.Equal(3, Svc().LoadSchedule(quoteId).Count);
    }

    [Fact]
    public void SaveDraft_ApprovedQuote_BlockedByRequireEditable()
    {
        // Kiểm chứng: đường SaveDraft nội bộ KHÔNG đi qua SaveSchedule public —
        // báo giá Duyet đã bị RequireEditable chặn từ trước (STD-N5, việc 128),
        // nên chặn ở SaveSchedule public không chặn nhầm đường SaveDraft.
        var quoteId = SeedQuote(SeedDeal());
        var g = SeedGroup(quoteId, "Tủ bếp");
        SeedItem(quoteId, g, "Tủ", 1, 80_000_000);
        Svc().SaveSchedule(_manager, quoteId, PaymentScheduleSettings.Default(), 88_000_000);
        Svc().Approve(_manager, quoteId);
        var quote = Svc().GetQuote(quoteId)!;
        var groups = new List<QuoteGroupDraft>
        {
            new(new QuoteGroup { Name = "Tủ bếp", ShowInPdf = true }, new List<QuoteItem>
            {
                new() { Description = "Tủ", Quantity = 1, Unit = "cái", UnitPrice = 80_000_000, VatRate = 10 },
            }),
        };
        var ex = Assert.Throws<RuleException>(() =>
            Svc().SaveDraft(_manager, new QuoteDraft(quote, groups, PaymentScheduleSettings.Default())));
        Assert.Contains("đã duyệt", ex.Message);
    }

    [Fact]
    public void CodeGenerator_NextCode_AfterDelete_ReusesMaxPlusOne()
    {
        // STD-G1/G2: mã sinh từ max đã commit — xóa BG-000002 thì mã tiếp theo lại là BG-000002.
        Quote NewQuote() => new()
        {
            DealId = SeedDeal(),
            CustomerName = "Nguyễn Văn Mẫu",
            ProjectName = "Căn hộ mẫu",
            QuoteDate = Today,
        };
        var empty = new List<QuoteGroupDraft>();
        var id1 = Svc().SaveDraft(_manager, new QuoteDraft(NewQuote(), empty, PaymentScheduleSettings.Default()));
        Assert.Equal("BG-000001", Svc().GetQuote(id1)!.Code);
        var id2 = Svc().SaveDraft(_manager, new QuoteDraft(NewQuote(), empty, PaymentScheduleSettings.Default()));
        Assert.Equal("BG-000002", Svc().GetQuote(id2)!.Code);
        TestDbHelper.Exec(_db.Conn, $"DELETE FROM PaymentInstallments WHERE QuoteId = {id2};");
        TestDbHelper.Exec(_db.Conn, $"DELETE FROM Quotes WHERE Id = {id2};");
        Assert.Equal("BG-000002", CodeGenerator.NextCode(_db, null, "Quotes", "BG"));
    }

    // ---------- Lưu nháp + gửi báo giá ----------

    [Fact]
    public void SaveDraft_RoundTrip()
    {
        var dealId = SeedDeal();
        var quote = new Quote
        {
            DealId = dealId,
            CustomerName = "Nguyễn Văn Mẫu",
            ProjectName = "Căn hộ mẫu",
            QuoteDate = Today,
            DiscountPercent = 10,
        };
        var groups = new List<QuoteGroupDraft>
        {
            new(new QuoteGroup { Name = "Tủ bếp", ShowInPdf = true }, new List<QuoteItem>
            {
                new() { Description = "Tủ", Quantity = 1, Unit = "cái", UnitPrice = 80_000_000, VatRate = 10 },
            }),
            new(new QuoteGroup { Name = "Giường ngủ", ShowInPdf = false }, new List<QuoteItem>
            {
                new() { Description = "Giường", Quantity = 1, Unit = "cái", UnitPrice = 40_000_000, VatRate = 8 },
            }),
        };
        var id = Svc().SaveDraft(_manager, new QuoteDraft(quote, groups,
            PaymentScheduleSettings.Default()));
        Assert.True(id > 0);
        var saved = Svc().GetQuote(id)!;
        Assert.StartsWith("BG-", saved.Code);
        Assert.Equal(2, Svc().ListGroups(id).Count);
        Assert.False(Svc().ListGroups(id)[1].ShowInPdf);
        Assert.Equal(2, Svc().ListItems(id).Count);
        var t = QuoteService.ComputeTotals(saved, Svc().ListItems(id));
        // Chiết khấu 10% = 12tr (8tr dòng tủ + 4tr dòng giường) → VAT 7,2tr + 2,88tr.
        Assert.Equal(118_080_000, t.GrandTotal);
        var schedule = Svc().LoadSchedule(id);
        Assert.Equal(3, schedule.Count);
        Assert.Equal(40, schedule[0].Percent);
    }

    [Fact]
    public void SaveDraft_SecondSave_WithBomLines_Succeeds()
    {
        // STD-C1 (việc 127, DANH-GIA-DOT-34 §1): lưu lại báo giá đã có dòng + dòng BOM.
        // Code cũ xóa QuoteGroups trước QuoteItems (và không xóa BomLines) → vỡ FK.
        var dealId = SeedDeal();
        var quote = new Quote
        {
            DealId = dealId,
            CustomerName = "Nguyễn Văn Mẫu",
            ProjectName = "Căn hộ mẫu",
            QuoteDate = Today,
        };
        var groups = new List<QuoteGroupDraft>
        {
            new(new QuoteGroup { Name = "Tủ bếp", ShowInPdf = true }, new List<QuoteItem>
            {
                new() { Description = "Tủ", Quantity = 1, Unit = "cái", UnitPrice = 80_000_000, VatRate = 10 },
            }),
        };
        var id = Svc().SaveDraft(_manager, new QuoteDraft(quote, groups,
            PaymentScheduleSettings.Default()));
        var materialId = SeedMaterial("GO-001", "Gỗ sồi", 100, 250_000);
        var itemId = Svc().ListItems(id).Single().Id;
        new BomService(_db).AddLine(_manager, id, itemId, materialId, 10, "tấm", 100_000);
        // Lưu lại lần 2 (Id != 0 → nhánh UpdateQuoteTx): phải lưu được, không vỡ FK.
        var saved = Svc().GetQuote(id)!;
        var savedGroups = Svc().ListGroups(id);
        var savedItems = Svc().ListItems(id);
        var draft2 = new QuoteDraft(saved,
            savedGroups.Select(g => new QuoteGroupDraft(g,
                savedItems.Where(i => i.GroupId == g.Id).ToList())).ToList(),
            PaymentScheduleSettings.Default());
        var id2 = Svc().SaveDraft(_manager, draft2);
        Assert.Equal(id, id2);
        Assert.Single(Svc().ListGroups(id));
        Assert.Single(Svc().ListItems(id));
        Assert.Equal("Tủ", Svc().ListItems(id).Single().Description);
        Assert.Equal(3, Svc().LoadSchedule(id).Count);
    }

    [Fact]
    public void SaveDraft_SecondSave_KeepsBomLines_RemappedByItemId()
    {
        // Việc 131: lưu lại báo giá đã lập BOM thì BOM phải còn, gắn đúng dòng mới.
        // Đổi thứ tự 2 dòng hạng mục để khóa remap theo Id dòng cũ, không theo vị trí.
        var dealId = SeedDeal();
        var quote = new Quote
        {
            DealId = dealId,
            CustomerName = "Nguyễn Văn Mẫu",
            ProjectName = "Căn hộ mẫu",
            QuoteDate = Today,
        };
        var groups = new List<QuoteGroupDraft>
        {
            new(new QuoteGroup { Name = "Tủ bếp", ShowInPdf = true }, new List<QuoteItem>
            {
                new() { Description = "Tủ", Quantity = 1, Unit = "cái", UnitPrice = 80_000_000, VatRate = 10 },
                new() { Description = "Giường", Quantity = 1, Unit = "cái", UnitPrice = 40_000_000, VatRate = 10 },
            }),
        };
        var id = Svc().SaveDraft(_manager, new QuoteDraft(quote, groups,
            PaymentScheduleSettings.Default()));
        var mat1 = SeedMaterial("GO-131A", "Gỗ sồi", 100, 250_000);
        var mat2 = SeedMaterial("GO-131B", "Gỗ tần bì", 100, 200_000);
        var mat3 = SeedMaterial("GO-131C", "Gỗ óc chó", 100, 300_000);
        var items = Svc().ListItems(id);
        var tuId = items.Single(i => i.Description == "Tủ").Id;
        var giuongId = items.Single(i => i.Description == "Giường").Id;
        var bom = new BomService(_db);
        bom.AddLine(_manager, id, tuId, mat1, 10, "tấm", 100_000, 5);
        bom.AddLine(_manager, id, tuId, mat2, 3.5, "cây", 50_000, 10);
        bom.AddLine(_manager, id, giuongId, mat3, 2, "tấm", 200_000, 0);

        // Lưu lại lần 2, đảo thứ tự 2 dòng hạng mục trong draft.
        var saved = Svc().GetQuote(id)!;
        var savedGroups = Svc().ListGroups(id);
        var savedItems = Svc().ListItems(id);
        var draft2 = new QuoteDraft(saved,
            savedGroups.Select(g => new QuoteGroupDraft(g,
                savedItems.Where(i => i.GroupId == g.Id).Reverse().ToList())).ToList(),
            PaymentScheduleSettings.Default());
        var id2 = Svc().SaveDraft(_manager, draft2);
        Assert.Equal(id, id2);

        var newItems = Svc().ListItems(id);
        Assert.Equal(2, newItems.Count);
        var newTuId = newItems.Single(i => i.Description == "Tủ").Id;
        var newGiuongId = newItems.Single(i => i.Description == "Giường").Id;
        var lines = bom.ListLines(id);
        Assert.Equal(3, lines.Count);
        var tuLines = lines.Where(l => l.QuoteItemId == newTuId).OrderBy(l => l.MaterialId).ToList();
        Assert.Equal(2, tuLines.Count);
        Assert.Equal(mat1, tuLines[0].MaterialId);
        Assert.Equal(10, tuLines[0].NetQty);
        Assert.Equal(5, tuLines[0].WastePercent);
        Assert.Equal("tấm", tuLines[0].Unit);
        Assert.Equal(100_000, tuLines[0].UnitPrice);
        Assert.Equal(mat2, tuLines[1].MaterialId);
        Assert.Equal(3.5, tuLines[1].NetQty);
        Assert.Equal(10, tuLines[1].WastePercent);
        Assert.Equal("cây", tuLines[1].Unit);
        Assert.Equal(50_000, tuLines[1].UnitPrice);
        var giuongLines = lines.Where(l => l.QuoteItemId == newGiuongId).ToList();
        Assert.Single(giuongLines);
        Assert.Equal(mat3, giuongLines[0].MaterialId);
        Assert.Equal(2, giuongLines[0].NetQty);
        Assert.Equal(0, giuongLines[0].WastePercent);
        Assert.Equal("tấm", giuongLines[0].Unit);
        Assert.Equal(200_000, giuongLines[0].UnitPrice);
    }

    [Fact]
    public void SaveDraft_SecondSave_RemovedItem_DropsItsBomLines()
    {
        // Việc 131 (biên): dòng hạng mục bị xóa khỏi draft → BOM của nó biến mất,
        // BOM của dòng còn lại giữ nguyên.
        var dealId = SeedDeal();
        var quote = new Quote
        {
            DealId = dealId,
            CustomerName = "Nguyễn Văn Mẫu",
            ProjectName = "Căn hộ mẫu",
            QuoteDate = Today,
        };
        var groups = new List<QuoteGroupDraft>
        {
            new(new QuoteGroup { Name = "Tủ bếp", ShowInPdf = true }, new List<QuoteItem>
            {
                new() { Description = "Tủ", Quantity = 1, Unit = "cái", UnitPrice = 80_000_000, VatRate = 10 },
                new() { Description = "Giường", Quantity = 1, Unit = "cái", UnitPrice = 40_000_000, VatRate = 10 },
            }),
        };
        var id = Svc().SaveDraft(_manager, new QuoteDraft(quote, groups,
            PaymentScheduleSettings.Default()));
        var mat1 = SeedMaterial("GO-131D", "Gỗ sồi", 100, 250_000);
        var mat2 = SeedMaterial("GO-131E", "Gỗ tần bì", 100, 200_000);
        var items = Svc().ListItems(id);
        var tuId = items.Single(i => i.Description == "Tủ").Id;
        var giuongId = items.Single(i => i.Description == "Giường").Id;
        var bom = new BomService(_db);
        bom.AddLine(_manager, id, tuId, mat1, 10, "tấm", 100_000, 5);
        bom.AddLine(_manager, id, giuongId, mat2, 2, "tấm", 200_000, 0);

        // Lưu lại lần 2 chỉ còn dòng "Tủ".
        var saved = Svc().GetQuote(id)!;
        var savedGroups = Svc().ListGroups(id);
        var savedItems = Svc().ListItems(id);
        var draft2 = new QuoteDraft(saved,
            savedGroups.Select(g => new QuoteGroupDraft(g,
                savedItems.Where(i => i.GroupId == g.Id && i.Description == "Tủ").ToList())).ToList(),
            PaymentScheduleSettings.Default());
        var id2 = Svc().SaveDraft(_manager, draft2);
        Assert.Equal(id, id2);

        var newItems = Svc().ListItems(id);
        Assert.Single(newItems);
        var lines = bom.ListLines(id);
        Assert.Single(lines);
        Assert.Equal(newItems.Single().Id, lines[0].QuoteItemId);
        Assert.Equal(mat1, lines[0].MaterialId);
        Assert.Equal(10, lines[0].NetQty);
        Assert.Equal(5, lines[0].WastePercent);
    }

    [Fact]
    public void SaveDraft_RequiresQuoteCreatePermission()
    {
        var dealId = SeedDeal();
        var quote = new Quote { DealId = dealId, CustomerName = "K", ProjectName = "P", QuoteDate = Today };
        Assert.Throws<RuleException>(() => Svc().SaveDraft(_tho,
            new QuoteDraft(quote, new List<QuoteGroupDraft>(),
                PaymentScheduleSettings.Default())));
    }

    [Fact]
    public void SendQuote_ValidSchedule_SetsDaGui()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var g = SeedGroup(quoteId, "Tủ bếp");
        SeedItem(quoteId, g, "Tủ", 1, 80_000_000);
        Svc().SaveSchedule(_manager, quoteId, PaymentScheduleSettings.Default(), 88_000_000);
        Svc().SendQuote(_manager, quoteId);
        Assert.Equal(QuoteStatus.DaGui, Svc().GetQuote(quoteId)!.Status);
        var history = TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT COUNT(*) FROM QuoteStatusHistory WHERE QuoteId = {quoteId} AND ToStatus = 1;");
        Assert.Equal(1, history);
    }

    [Fact]
    public void SendQuote_InvalidSchedule_Blocked()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var g = SeedGroup(quoteId, "Tủ bếp");
        SeedItem(quoteId, g, "Tủ", 1, 80_000_000);
        // Lịch sai tổng 90% — ghi thẳng SQL để qua mặt Validate của SaveSchedule.
        TestDbHelper.Exec(_db.Conn,
            $"INSERT INTO PaymentInstallments (ContractId, QuoteId, [Order], Percent, Milestone, Amount, DueDate, Status) " +
            $"VALUES (NULL, {quoteId}, 0, 40, 'Tạm ứng', 0, '{Today:yyyy-MM-dd}', 0), " +
            $"(NULL, {quoteId}, 1, 30, 'Giao hàng tại xưởng', 0, '{Today:yyyy-MM-dd}', 0), " +
            $"(NULL, {quoteId}, 2, 20, 'Nghiệm thu', 0, '{Today:yyyy-MM-dd}', 0);");
        Assert.Throws<RuleException>(() => Svc().SendQuote(_manager, quoteId));
        Assert.Equal(QuoteStatus.Nhap, Svc().GetQuote(quoteId)!.Status);
        Assert.False(Svc().CanSend(quoteId));
    }

    [Fact]
    public void SendQuote_EmptyQuote_Blocked()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        Assert.Throws<RuleException>(() => Svc().SendQuote(_manager, quoteId));
    }

    // ---------- STD-N6 (việc 128, vòng F-Guards): Approve báo giá trống ----------

    [Fact]
    public void Approve_EmptyQuote_Blocked()
    {
        // SendQuote đã chặn báo giá trống, Approve chưa — lệch 1 chỗ (REVIEW-2-TRUC STD-N6).
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        Assert.Throws<RuleException>(() => Svc().Approve(_manager, quoteId));
        Assert.Equal(QuoteStatus.Nhap, Svc().GetQuote(quoteId)!.Status);
    }

    [Fact]
    public void Approve_WithItems_Succeeds()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var g = SeedGroup(quoteId, "Tủ bếp");
        SeedItem(quoteId, g, "Tủ", 1, 80_000_000);
        Svc().Approve(_manager, quoteId);
        Assert.Equal(QuoteStatus.Duyet, Svc().GetQuote(quoteId)!.Status);
    }

    // ---------- STD-N5 (việc 128, vòng F-Guards): lưu nháp sau duyệt ----------

    [Fact]
    public void SaveDraft_ApprovedQuote_Blocked()
    {
        // Lưu nháp báo giá đã Duyet làm tổng báo giá lệch khỏi Contract.TotalValue
        // đã chốt + ghi đè lịch quote đã chuyển sang HĐ — chặn, không ghi đè gì.
        var dealId = SeedDeal();
        var quote = new Quote
        {
            DealId = dealId,
            CustomerName = "Nguyễn Văn Mẫu",
            ProjectName = "Căn hộ mẫu",
            QuoteDate = Today,
        };
        var groups = new List<QuoteGroupDraft>
        {
            new(new QuoteGroup { Name = "Tủ bếp", ShowInPdf = true }, new List<QuoteItem>
            {
                new() { Description = "Tủ", Quantity = 1, Unit = "cái", UnitPrice = 80_000_000, VatRate = 10 },
            }),
        };
        var id = Svc().SaveDraft(_manager, new QuoteDraft(quote, groups,
            PaymentScheduleSettings.Default()));
        Svc().Approve(_manager, id);
        Assert.Equal(QuoteStatus.Duyet, Svc().GetQuote(id)!.Status);

        var saved = Svc().GetQuote(id)!;
        var savedGroups = Svc().ListGroups(id);
        var savedItems = Svc().ListItems(id);
        var draft2 = new QuoteDraft(saved,
            savedGroups.Select(g => new QuoteGroupDraft(g,
                savedItems.Where(i => i.GroupId == g.Id).ToList())).ToList(),
            PaymentScheduleSettings.Default());
        Assert.Throws<RuleException>(() => Svc().SaveDraft(_manager, draft2));
        // Không ghi đè gì: trạng thái + hạng mục còn nguyên.
        Assert.Equal(QuoteStatus.Duyet, Svc().GetQuote(id)!.Status);
        Assert.Single(Svc().ListItems(id));
        Assert.Equal("Tủ", Svc().ListItems(id).Single().Description);
    }

    [Fact]
    public void SaveDraft_QuoteWithContract_Blocked()
    {
        // Nhánh "đã có HĐ" của guard: báo giá đã có HĐ thì không lưu nháp nữa,
        // kể cả khi trạng thái chưa phải Duyet (phòng trạng thái lệch).
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var g = SeedGroup(quoteId, "Tủ bếp");
        SeedItem(quoteId, g, "Tủ", 1, 80_000_000);
        var now = DateTime.UtcNow.ToString("o");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
            $"VALUES ('HD-R13F', {quoteId}, 'Nguyễn Văn Mẫu', 'Căn hộ mẫu', 88000000, 0, {_manager.Id}, '{now}');");
        var saved = Svc().GetQuote(quoteId)!;
        var savedGroups = Svc().ListGroups(quoteId);
        var savedItems = Svc().ListItems(quoteId);
        var draft = new QuoteDraft(saved,
            savedGroups.Select(gr => new QuoteGroupDraft(gr,
                savedItems.Where(i => i.GroupId == gr.Id).ToList())).ToList(),
            PaymentScheduleSettings.Default());
        Assert.Throws<RuleException>(() => Svc().SaveDraft(_manager, draft));
        Assert.Single(Svc().ListItems(quoteId));
    }

    // ---------- SPEC-N4 (việc 129, Sóng 3): Tạo dự án từ báo giá Đã duyệt ----------

    private void SeedBomLine(long quoteId, long itemId, long materialId, double netQty,
        double wastePercent = 0)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice)
            VALUES ($q, $i, $m, $n, $w, 'tấm', 0);
            """;
        cmd.Parameters.AddWithValue("$q", quoteId);
        cmd.Parameters.AddWithValue("$i", itemId);
        cmd.Parameters.AddWithValue("$m", materialId);
        cmd.Parameters.AddWithValue("$n", netQty);
        cmd.Parameters.AddWithValue("$w", wastePercent);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Fixture SPEC-N4: báo giá Đã duyệt, 2 nhóm (Sản xuất step 1, Lắp đặt step 3),
    /// BOM: gỗ sồi cần 5 × 1,1 = 5,5 (tồn 10 → đủ) + bản lề cần 8 (tồn 0 → thiếu).</summary>
    private (long QuoteId, long GoId, long BanLeId) SeedApprovedQuoteWithBom()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var g1 = SeedGroup(quoteId, "Sản xuất tủ bếp", step: 1);
        var g2 = SeedGroup(quoteId, "Lắp đặt tủ bếp", step: 3);
        var i1 = SeedItem(quoteId, g1, "Tủ bếp", 1, 80_000_000);
        var i2 = SeedItem(quoteId, g2, "Lắp tủ bếp", 1, 40_000_000);
        var goId = SeedMaterial("GO-DU", "Gỗ sồi", 10);
        var banLeId = SeedMaterial("PK-THIEU", "Bản lề", 0);
        SeedBomLine(quoteId, i1, goId, 5, 10);
        SeedBomLine(quoteId, i2, banLeId, 8);
        Svc().Approve(_manager, quoteId);
        Assert.Equal(QuoteStatus.Duyet, Svc().GetQuote(quoteId)!.Status);
        return (quoteId, goId, banLeId);
    }

    private long Count(string table) =>
        TestDbHelper.ScalarLong(_db.Conn, $"SELECT COUNT(*) FROM {table};");

    [Fact]
    public void PreviewProjectCreation_Counts()
    {
        var (quoteId, goId, banLeId) = SeedApprovedQuoteWithBom();
        var preview = Svc().PreviewProjectCreation(quoteId);
        Assert.Equal(2, preview.TaskCount);
        Assert.Equal(1, preview.SlipCount);
        Assert.Equal(1, preview.NeedCount);
        var go = preview.Materials.Single(m => m.MaterialName == "Gỗ sồi");
        Assert.Equal(5.5, go.Required, 3);
        Assert.Equal(10, go.Stock, 3);
        Assert.True(go.Enough);
        var banLe = preview.Materials.Single(m => m.MaterialName == "Bản lề");
        Assert.Equal(8, banLe.Required, 3);
        Assert.Equal(0, banLe.Stock, 3);
        Assert.False(banLe.Enough);
    }

    [Fact]
    public void CreateProjectFromQuote_HappyPath()
    {
        var (quoteId, goId, banLeId) = SeedApprovedQuoteWithBom();
        var result = Svc().CreateProjectFromQuote(_manager, quoteId);
        Assert.Equal("DA-000001", result.Project.Code);
        Assert.Equal("Căn hộ mẫu", result.Project.Name);
        Assert.Equal(2, result.TaskCount);
        Assert.Equal(1, result.SlipCount);
        Assert.Equal(1, result.NeedCount);

        // 1 nhóm = 1 việc; giai đoạn map SanXuat→DatHang, LapDat→LapDatGo (TemplateSteps.ToStage).
        var tasks = new TaskService(_db)
            .ListTasks(new TaskFilter { ProjectId = result.Project.Id, PageSize = 100 }).Items;
        Assert.Equal(2, tasks.Count);
        var due = LocalDate.Today().AddDays(30);
        var sanXuat = tasks.Single(t => t.Title == "Sản xuất tủ bếp");
        Assert.Equal(Stage.DatHang, sanXuat.Stage);
        Assert.Equal(due, sanXuat.DueDate);
        Assert.Equal(_manager.Id, sanXuat.AssigneeId);
        Assert.Equal("Căn hộ mẫu", sanXuat.Location);
        var lapDat = tasks.Single(t => t.Title == "Lắp đặt tủ bếp");
        Assert.Equal(Stage.LapDatGo, lapDat.Stage);
        Assert.Equal(due, lapDat.DueDate);

        // Phiếu XK tự sinh: đủ tồn → 1 phiếu Lưu tạm (KHÔNG trừ tồn — quyết việc 103 (1)),
        // ghi QuoteId của báo giá; tồn cuối vẫn 10.
        var slips = new StockService(_db).ListSlips(new SlipFilter { MaterialId = goId });
        Assert.Single(slips);
        var slip = slips.Single().Slip;
        Assert.Equal("XK-000001", slip.Code);
        Assert.Equal(SlipType.Xuat, slip.Type);
        Assert.Equal(5.5, slip.Quantity, 3);
        Assert.Equal(SlipStatus.LuuTam, slip.Status);
        Assert.Equal(quoteId, slip.QuoteId);
        Assert.Equal(10, new StockService(_db).CurrentStock(goId), 3);

        // Vật tư thiếu → đề xuất Thiếu trên đúng việc chứa dòng BOM, ghi TỔNG nhu cầu (8),
        // không phải số còn thiếu (Cần mua ở S8 tự tính số thiếu = tổng cần − tồn).
        var requests = new TaskService(_db).ListMaterials(lapDat.Id);
        Assert.Single(requests);
        Assert.Equal("Bản lề", requests.Single().Name);
        Assert.Equal(8, requests.Single().Quantity, 3);
        Assert.Equal(MaterialStatus.Thieu, requests.Single().Status);

        // Báo giá ghi ProjectId.
        Assert.Equal(result.Project.Id, Svc().GetQuote(quoteId)!.ProjectId);
    }

    [Fact]
    public void CreateProjectFromQuote_SecondTime_Blocked()
    {
        var (quoteId, _, _) = SeedApprovedQuoteWithBom();
        Svc().CreateProjectFromQuote(_manager, quoteId);
        Assert.Throws<RuleException>(() => Svc().CreateProjectFromQuote(_manager, quoteId));
        Assert.Equal(1, Count("Projects"));
        Assert.Equal(2, Count("Tasks"));
        Assert.Equal(1, Count("StockSlips"));
    }

    [Fact]
    public void CreateProjectFromQuote_NotApproved_Blocked()
    {
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var g = SeedGroup(quoteId, "Tủ bếp");
        SeedItem(quoteId, g, "Tủ", 1, 80_000_000);
        Assert.Throws<RuleException>(() => Svc().CreateProjectFromQuote(_manager, quoteId));
        Assert.Equal(0, Count("Projects"));
    }

    [Fact]
    public void CreateProjectFromQuote_NoGroups_Blocked()
    {
        var (quoteId, _, _) = SeedApprovedQuoteWithBom();
        // Xóa theo chiều FK: BomLines → QuoteItems → QuoteGroups.
        TestDbHelper.Exec(_db.Conn, $"DELETE FROM BomLines WHERE QuoteId = {quoteId};");
        TestDbHelper.Exec(_db.Conn, $"DELETE FROM QuoteItems WHERE QuoteId = {quoteId};");
        TestDbHelper.Exec(_db.Conn, $"DELETE FROM QuoteGroups WHERE QuoteId = {quoteId};");
        Assert.Throws<RuleException>(() => Svc().CreateProjectFromQuote(_manager, quoteId));
        Assert.Equal(0, Count("Projects"));
    }

    [Fact]
    public void CreateProjectFromQuote_Rollback_OnInvalidRequirement()
    {
        // Dòng BOM NetQty = 0 (dữ liệu hỏng — AddLine đã chặn ở biên, đây là lớp
        // phòng thủ thứ 2): chèn SAU khi duyệt (Approve đã xong với dòng tốt),
        // lỗi nổ GIỮA transaction tạo dự án (sau khi đã chèn dự án + việc + 1 phiếu)
        // thì rollback toàn bộ — không còn dự án/việc/phiếu/đề xuất nào, ProjectId null.
        var dealId = SeedDeal();
        var quoteId = SeedQuote(dealId);
        var g = SeedGroup(quoteId, "Tủ bếp");
        var item = SeedItem(quoteId, g, "Tủ", 1, 80_000_000);
        var goodId = SeedMaterial("GO-OK", "Gỗ tốt", 10);
        SeedBomLine(quoteId, item, goodId, 5, 10);
        Svc().Approve(_manager, quoteId);
        var badId = SeedMaterial("GO-ZERO", "Gỗ lỗi", 10);
        SeedBomLine(quoteId, item, badId, 0);
        Assert.Throws<RuleException>(() => Svc().CreateProjectFromQuote(_manager, quoteId));
        Assert.Equal(0, Count("Projects"));
        Assert.Equal(0, Count("Tasks"));
        Assert.Equal(0, Count("StockSlips"));
        Assert.Equal(0, Count("MaterialRequests"));
        Assert.Null(Svc().GetQuote(quoteId)!.ProjectId);
    }

    [Fact]
    public void CreateProjectFromQuote_Tho_Blocked()
    {
        // V2-15 RequireManager: rebuild tương đương = cần cả quote.create (soạn báo giá)
        // lẫn inventory.manage (tạo phiếu kho) — Thợ không có key nào nên bị chặn.
        var (quoteId, _, _) = SeedApprovedQuoteWithBom();
        Assert.Throws<RuleException>(() => Svc().CreateProjectFromQuote(_tho, quoteId));
        Assert.Equal(0, Count("Projects"));
    }

    // ---------- Việc 129, vòng nối dây (S11): MoveDealStage + GetDeal/ListDeals ----------
    // Port V2-15 QuoteService.MoveDealStage (RequireManager) + MoveDealTo.

    [Fact]
    public void MoveDealStage_HappyPath_ChangesStage_AndAudits()
    {
        var dealId = SeedDeal();
        var before = Svc().GetDeal(dealId)!;
        Assert.Equal(DealStage.TuVan, before.Stage);
        Svc().MoveDealStage(_manager, dealId, DealStage.KhaoSat);
        var after = Svc().GetDeal(dealId)!;
        Assert.Equal(DealStage.KhaoSat, after.Stage);
        Assert.True(after.StageChangedAtUtc >= before.StageChangedAtUtc);
        Assert.Equal(1, TestDbHelper.ScalarLong(_db.Conn,
            "SELECT COUNT(*) FROM AuditLog WHERE Action = 'đổi giai đoạn thương vụ';"));
    }

    [Fact]
    public void MoveDealStage_SameStage_Returns_WithoutChange()
    {
        var dealId = SeedDeal();
        var before = Svc().GetDeal(dealId)!;
        Svc().MoveDealStage(_manager, dealId, DealStage.TuVan);
        var after = Svc().GetDeal(dealId)!;
        Assert.Equal(DealStage.TuVan, after.Stage);
        Assert.Equal(before.StageChangedAtUtc, after.StageChangedAtUtc);
        Assert.Equal(0, TestDbHelper.ScalarLong(_db.Conn,
            "SELECT COUNT(*) FROM AuditLog WHERE Action = 'đổi giai đoạn thương vụ';"));
    }

    [Fact]
    public void MoveDealStage_MissingDeal_Throws()
    {
        Assert.Throws<RuleException>(() => Svc().MoveDealStage(_manager, 999999, DealStage.KhaoSat));
    }

    [Fact]
    public void MoveDealStage_Tho_Blocked()
    {
        // Quyền đổi giai đoạn = quote.create (§B2: Quản lý + Sale lập báo giá;
        // Thợ không có key nào nên bị chặn).
        var dealId = SeedDeal();
        Assert.Throws<RuleException>(() => Svc().MoveDealStage(_tho, dealId, DealStage.KhaoSat));
        Assert.Equal(DealStage.TuVan, Svc().GetDeal(dealId)!.Stage);
    }

    [Fact]
    public void GetDeal_ListDeals_ReturnSeededDeal()
    {
        var dealId = SeedDeal();
        var deal = Svc().GetDeal(dealId);
        Assert.NotNull(deal);
        Assert.Equal("Nguyễn Văn Mẫu", deal!.CustomerName);
        Assert.Equal("Căn hộ mẫu", deal.ProjectName);
        Assert.Equal(DealStage.TuVan, deal.Stage);
        Assert.Null(Svc().GetDeal(999999));
        var deals = Svc().ListDeals();
        Assert.Contains(deals, d => d.Id == dealId);
    }
}
