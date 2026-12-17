using System.Globalization;
using ClosedXML.Excel;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R17 — S17 Tài chính (P&L) (spec V2.1 §C-S17/§D4/§F1, kế hoạch §2.16, ticket việc 125):
// công thức Q-F1 (Doanh thu = HĐ Đã ký + phụ lục Đã duyệt; Giá vốn = phiếu xuất
// Hoàn thành × UnitCost snapshot + Σ LaborCost; Lợi nhuận; Biên), cờ vàng/đỏ theo
// tham số S6 (không hard-code 22/10 trong code tính toán), chỉ tính dự án có HĐ
// Đã ký, sắp xếp biên tăng dần, ẩn theo vai trò ở tầng service, lọc dự án + kỳ.
// Test viết TRƯỚC code (đỏ): service-level qua AppDb thật trên DB tạm.
// Số tính tay (xem từng test): A: DT 148.500.000 (132M + phụ lục 15M × 1,1 = 16,5M), GV 25.500.000
// (vật tư 10×50.000 = 500.000 + nhân công 20M + 5M), LN 123.000.000, biên 82,83%.
// B: DT 66.000.000, GV 55.000.000 (100×50.000 + 50M), LN 11.000.000, biên 16,67%.
// C: DT 33.000.000, GV 31.000.000, LN 2.000.000, biên 6,06%.
// Tổng: DT 247.500.000, GV 111.500.000, LN 136.000.000, biên TB 54,95%.
public sealed class R17FinanceTests : IDisposable
{
    private readonly string _path;
    private readonly string _photoDir;
    private readonly string _tempBaseDir;
    private readonly string _prevBaseDir;
    private readonly AppDb _db;
    private readonly User _manager;
    private readonly User _sale;
    private readonly User _storekeeper;
    private readonly User _supervisor;
    private readonly User _worker;

    public R17FinanceTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        var users = new UserService(_db);
        _sale = users.Add(_manager, "Anh Sale R17", (long)Role.Sale);
        _storekeeper = users.Add(_manager, "Anh ThuKho R17", (long)Role.ThuKho);
        _supervisor = users.Add(_manager, "Anh GiamSat R17", (long)Role.GiamSat);
        _worker = users.Add(_manager, "Anh Tho R17", (long)Role.Tho);
        _photoDir = Path.Combine(Path.GetTempPath(), "ttpro-r17-photos-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_photoDir);
        _prevBaseDir = AppPaths.BaseDir;
        _tempBaseDir = Path.Combine(Path.GetTempPath(), "ttpro-r17-base-" + Guid.NewGuid().ToString("N"));
        AppPaths.BaseDir = _tempBaseDir;
        Directory.CreateDirectory(Path.Combine(AppPaths.BaseDir, "Photos"));
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        AppPaths.BaseDir = _prevBaseDir;
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
        try { Directory.Delete(_photoDir, recursive: true); } catch { /* file tạm, OS dọn sau */ }
        try { Directory.Delete(_tempBaseDir, recursive: true); } catch { /* file tạm, OS dọn sau */ }
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private FinanceService Svc() => new(_db);

    // ---------- Seed ----------

    // Seed báo giá dùng chung — xem TestQuoteSeed (STD-G1, việc 130 vòng W1).
    // Các helper SeedProject/SeedDeal/SeedQuote/SeedMaterial cũ đã chuyển sang đó
    // (giá trị giữ nguyên y hệt: nhóm "Tủ bếp", VAT dòng 10%, đơn vị "bộ").

    /// <summary>Việc của dự án: LaborCost + CompletedAtUtc (null = chưa hoàn thành).
    /// Ghi thẳng SQL để đặt được CompletedAtUtc tùy ý (phục vụ lọc kỳ).</summary>
    private long SeedTask(long projectId, string code, double laborCost, DateTime? completedAtUtc)
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc, LaborCost, SampleBatchId)
            VALUES ($c, $t, '', $p, 'Bếp', 1, $u, $u, NULL, 1, 0, NULL, $due, $now, $now, $done, $lab, NULL);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$t", code);
        cmd.Parameters.AddWithValue("$p", projectId);
        cmd.Parameters.AddWithValue("$u", _manager.Id);
        cmd.Parameters.AddWithValue("$due", Today.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$now", now);
        cmd.Parameters.AddWithValue("$done", completedAtUtc is null ? DBNull.Value : completedAtUtc.Value.ToString("o"));
        cmd.Parameters.AddWithValue("$lab", laborCost.ToString(CultureInfo.InvariantCulture));
        return (long)cmd.ExecuteScalar()!;
    }

    private Contract SignedContract(long quoteId, DateOnly? signDate = null)
    {
        var quoteSvc = new QuoteService(_db);
        var quote = quoteSvc.GetQuote(quoteId)!;
        var grandTotal = QuoteService.ComputeTotals(quote, quoteSvc.ListItems(quoteId)).GrandTotal;
        quoteSvc.SaveSchedule(_manager, quoteId, PaymentScheduleSettings.Default(), grandTotal);
        quoteSvc.Approve(_manager, quoteId);
        var contractSvc = new ContractService(_db);
        var contract = contractSvc.CreateFromQuote(_manager, quoteId);
        var scan = Path.Combine(_photoDir, $"scan-{contract.Code}.jpg");
        File.WriteAllBytes(scan, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3 });
        contractSvc.RegisterAttachment(_manager, contract.Id, scan);
        return contractSvc.Sign(_manager, contract.Id, signDate ?? Today);
    }

    /// <summary>Phiếu xuất Hoàn thành qua service (snapshot UnitCost = AvgCost lúc đó).</summary>
    private void SeedCompletedSlip(long materialId, long taskId, double qty)
    {
        var stock = new StockService(_db);
        var slip = stock.Create(_manager, SlipType.Xuat, materialId, qty, Today,
            taskId: taskId, receiverId: _manager.Id);
        stock.Complete(_manager, slip.Id);
    }

    /// <summary>Phiếu xuất Lưu tạm (chưa Hoàn thành — không tính vào giá vốn).</summary>
    private void SeedDraftSlip(long materialId, long taskId, double qty)
    {
        new StockService(_db).Create(_manager, SlipType.Xuat, materialId, qty, Today,
            taskId: taskId, receiverId: _manager.Id);
    }

    /// <summary>Fixture chính A + B + C (đã ký, có số) + D/E (chưa ký, bảng riêng).
    /// Tính tay xem đầu file. Trả về (projectA, projectB, projectC).</summary>
    private (long A, long B, long C) SeedPlFixture()
    {
        var materialId = TestQuoteSeed.SeedMaterial(_db, "VAN-R17", "Ván MDF R17", 1000, 50_000);

        var pA = TestQuoteSeed.SeedProject(_db, "DA-R17A", "Căn hộ R17A");
        var qA = TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17A"), pA, "BG-R17A",
            ("Tủ bếp gỗ công nghiệp", 80_000_000), ("Kệ tivi + tủ áo", 40_000_000));
        var cA = SignedContract(qA);
        var coAId = new ChangeOrderService(_db).Create(_manager, cA.Id, "Phát sinh thêm tủ áo", 15_000_000, 10).Id;
        new ChangeOrderService(_db).SubmitForApproval(_manager, coAId);
        new ChangeOrderService(_db).Approve(_manager, coAId);
        var tA = SeedTask(pA, "TT-R17A1", 20_000_000, DateTime.UtcNow);
        SeedTask(pA, "TT-R17A2", 5_000_000, null);
        SeedCompletedSlip(materialId, tA, 10);
        SeedDraftSlip(materialId, tA, 5);

        var pB = TestQuoteSeed.SeedProject(_db, "DA-R17B", "Căn hộ R17B");
        var qB = TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17B"), pB, "BG-R17B", ("Tủ bếp gỗ", 60_000_000));
        SignedContract(qB);
        var tB = SeedTask(pB, "TT-R17B1", 50_000_000, DateTime.UtcNow);
        SeedCompletedSlip(materialId, tB, 100);

        var pC = TestQuoteSeed.SeedProject(_db, "DA-R17C", "Căn hộ R17C");
        var qC = TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17C"), pC, "BG-R17C", ("Tủ bếp nhỏ", 30_000_000));
        SignedContract(qC);
        SeedTask(pC, "TT-R17C1", 31_000_000, DateTime.UtcNow);

        // D: báo giá Đã duyệt, chưa có HĐ — bảng riêng, không cộng vào tổng.
        var pD = TestQuoteSeed.SeedProject(_db, "DA-R17D", "Căn hộ R17D");
        var qD = TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17D"), pD, "BG-R17D",
            ("Tủ bếp gỗ công nghiệp", 80_000_000), ("Kệ tivi + tủ áo", 40_000_000));
        new QuoteService(_db).Approve(_manager, qD);

        // E: đã có HĐ nhưng Chưa ký — bảng riêng, không cộng vào tổng.
        var pE = TestQuoteSeed.SeedProject(_db, "DA-R17E", "Căn hộ R17E");
        var qE = TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17E"), pE, "BG-R17E",
            ("Tủ bếp gỗ công nghiệp", 80_000_000), ("Kệ tivi + tủ áo", 40_000_000));
        var quoteSvc = new QuoteService(_db);
        var grandE = QuoteService.ComputeTotals(quoteSvc.GetQuote(qE)!, quoteSvc.ListItems(qE)).GrandTotal;
        quoteSvc.SaveSchedule(_manager, qE, PaymentScheduleSettings.Default(), grandE);
        quoteSvc.Approve(_manager, qE);
        new ContractService(_db).CreateFromQuote(_manager, qE);

        return (pA, pB, pC);
    }

    // ---------- Công thức Q-F1 (tính tay) ----------

    [Fact]
    public void PlFormula_ProjectA_HandComputed()
    {
        var (pA, _, _) = SeedPlFixture();
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        var row = report.Rows.Single(r => r.ProjectId == pA);
        // DT 132M + phụ lục duyệt 15M × 1,1 = 16,5M → 148,5M; GV vật tư 10×50.000=500.000 + NC 25M = 25,5M.
        Assert.Equal(148_500_000, row.Revenue);
        Assert.Equal(500_000, row.MaterialCost!.Value, precision: 0);
        Assert.Equal(25_000_000, row.LaborCost!.Value, precision: 0);
        Assert.Equal(25_500_000, row.Cost!.Value, precision: 0);
        Assert.Equal(123_000_000, row.Profit!.Value, precision: 0);
        Assert.Equal(123_000_000.0 / 148_500_000 * 100, row.MarginPercent!.Value, precision: 2);
        Assert.Equal(MarginFlag.Normal, row.Flag);
    }

    [Fact]
    public void PlFormula_ProjectB_WarnFlag()
    {
        var (_, pB, _) = SeedPlFixture();
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        var row = report.Rows.Single(r => r.ProjectId == pB);
        // DT 66M; GV 100×50.000=5M + NC 50M = 55M; LN 11M; biên 16,67% → vàng.
        Assert.Equal(66_000_000, row.Revenue);
        Assert.Equal(55_000_000, row.Cost!.Value, precision: 0);
        Assert.Equal(11_000_000, row.Profit!.Value, precision: 0);
        Assert.Equal(11_000_000.0 / 66_000_000 * 100, row.MarginPercent!.Value, precision: 2);
        Assert.Equal(MarginFlag.Warn, row.Flag);
    }

    [Fact]
    public void PlFormula_ProjectC_RedFlag()
    {
        var (_, _, pC) = SeedPlFixture();
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        var row = report.Rows.Single(r => r.ProjectId == pC);
        // DT 33M; GV 31M; LN 2M; biên 6,06% → đỏ.
        Assert.Equal(33_000_000, row.Revenue);
        Assert.Equal(31_000_000, row.Cost!.Value, precision: 0);
        Assert.Equal(2_000_000, row.Profit!.Value, precision: 0);
        Assert.Equal(2_000_000.0 / 33_000_000 * 100, row.MarginPercent!.Value, precision: 2);
        Assert.Equal(MarginFlag.Red, row.Flag);
    }

    [Fact]
    public void PlFormula_DraftSlip_NotCountedInMaterialCost()
    {
        // Phiếu Lưu tạm 5 tấm (250.000đ) ở fixture A KHÔNG được tính: vật tư A vẫn 500.000đ.
        var (pA, _, _) = SeedPlFixture();
        var row = Svc().GetReport(_manager, FinanceFilter.All).Rows.Single(r => r.ProjectId == pA);
        Assert.Equal(500_000, row.MaterialCost!.Value, precision: 0);
    }

    [Fact]
    public void Rows_SortedByMarginAscending()
    {
        var (pA, pB, pC) = SeedPlFixture();
        var rows = Svc().GetReport(_manager, FinanceFilter.All).Rows;
        // Biên thấp nhất lên đầu: C 6,06% → B 16,67% → A 82,83%.
        Assert.Equal(new long?[] { pC, pB, pA }, rows.Select(r => r.ProjectId).ToArray());
    }

    [Fact]
    public void Kpis_Totals_HandComputed()
    {
        SeedPlFixture();
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        Assert.Equal(247_500_000, report.TotalRevenue);
        Assert.Equal(111_500_000, report.TotalCost!.Value, precision: 0);
        Assert.Equal(136_000_000, report.TotalProfit!.Value, precision: 0);
        Assert.Equal(136_000_000.0 / 247_500_000 * 100, report.AvgMarginPercent!.Value, precision: 2);
        Assert.Equal(2, report.BelowThresholdCount);
    }

    // ---------- Chỉ tính dự án có HĐ Đã ký ----------

    [Fact]
    public void UnsignedProjects_InSeparateTable_NotInTotals()
    {
        var (pA, pB, pC) = SeedPlFixture();
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        Assert.Equal(3, report.Rows.Count);
        // D + E: doanh thu dự kiến 132M mỗi dự án, chữ xám, không cộng vào tổng.
        Assert.Equal(2, report.UnsignedProjects.Count);
        Assert.All(report.UnsignedProjects, u => Assert.Equal(132_000_000, u.ExpectedRevenue));
        Assert.Contains(report.UnsignedProjects, u => u.ProjectName.Contains("R17D"));
        Assert.Contains(report.UnsignedProjects, u => u.ProjectName.Contains("R17E"));
        Assert.Equal(247_500_000, report.TotalRevenue);
    }

    // ---------- Cờ theo tham số S6 (đổi tham số → cờ đổi) ----------

    [Fact]
    public void Flags_FollowSettingsThresholds()
    {
        var (pA, pB, pC) = SeedPlFixture();
        // Siết ngưỡng: vàng < 90%, đỏ < 85% → cả 3 đều đỏ (A 82,83% < 85%).
        var settings = _db.LoadSettings();
        settings.MarginWarnPercent = 90;
        settings.MarginRedPercent = 85;
        _db.SaveSettings(settings);
        var rows = Svc().GetReport(_manager, FinanceFilter.All).Rows;
        Assert.All(rows, r => Assert.Equal(MarginFlag.Red, r.Flag));
        Assert.Equal(3, Svc().GetReport(_manager, FinanceFilter.All).BelowThresholdCount);
        // Nới ngưỡng: vàng < 5%, đỏ < 3% → cả 3 đều bình thường.
        settings.MarginWarnPercent = 5;
        settings.MarginRedPercent = 3;
        _db.SaveSettings(settings);
        rows = Svc().GetReport(_manager, FinanceFilter.All).Rows;
        Assert.All(rows, r => Assert.Equal(MarginFlag.Normal, r.Flag));
        Assert.Equal(0, Svc().GetReport(_manager, FinanceFilter.All).BelowThresholdCount);
    }

    // ---------- Doanh thu 0 → biên không xác định ----------

    [Fact]
    public void RevenueZero_MarginUndefined_SortedLast()
    {
        var (pA, pB, pC) = SeedPlFixture();
        var pZ = TestQuoteSeed.SeedProject(_db, "DA-R17Z", "Căn hộ R17Z");
        var qZ = TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17Z"), pZ, "BG-R17Z", ("Tủ bếp gỗ", 0));
        SignedContract(qZ);
        SeedTask(pZ, "TT-R17Z1", 1_000_000, DateTime.UtcNow);
        var rows = Svc().GetReport(_manager, FinanceFilter.All).Rows;
        var rowZ = rows.Single(r => r.ProjectId == pZ);
        Assert.Equal(0, rowZ.Revenue);
        Assert.Equal(-1_000_000, rowZ.Profit!.Value, precision: 0);
        Assert.Null(rowZ.MarginPercent);
        Assert.Equal(FinanceService.NoMarginFlag, rowZ.Flag);
        // Không xác định → xếp cuối, sau cả A (biên cao nhất).
        Assert.Equal(pZ, rows[^1].ProjectId);
    }

    // ---------- Lọc dự án + kỳ ----------

    [Fact]
    public void Filter_ByProject_OnlySelectedProject()
    {
        var (pA, pB, pC) = SeedPlFixture();
        var report = Svc().GetReport(_manager, new FinanceFilter(pB, FinancePeriod.TatCa));
        Assert.Single(report.Rows);
        Assert.Equal(pB, report.Rows[0].ProjectId);
        Assert.Equal(66_000_000, report.TotalRevenue);
        // Bảng riêng vẫn liệt kê đủ D/E (lọc dự án chỉ lọc bảng P&L).
        Assert.Equal(2, report.UnsignedProjects.Count);
    }

    [Fact]
    public void Period_ThangNay_ExcludesContractSignedLastMonth()
    {
        SeedPlFixture();
        var pP = TestQuoteSeed.SeedProject(_db, "DA-R17P", "Căn hộ R17P");
        var qP = TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17P"), pP, "BG-R17P", ("Tủ bếp gỗ", 60_000_000));
        SignedContract(qP, signDate: Today.AddMonths(-1));
        var month = Svc().GetReport(_manager, new FinanceFilter(null, FinancePeriod.ThangNay));
        Assert.DoesNotContain(month.Rows, r => r.ProjectId == pP);
        Assert.Equal(247_500_000, month.TotalRevenue);
        // Cùng quý + cùng năm → vẫn tính; Tất cả → vẫn tính.
        Assert.Contains(Svc().GetReport(_manager, new FinanceFilter(null, FinancePeriod.QuyNay)).Rows,
            r => r.ProjectId == pP);
        Assert.Contains(Svc().GetReport(_manager, new FinanceFilter(null, FinancePeriod.NamNay)).Rows,
            r => r.ProjectId == pP);
        Assert.Contains(Svc().GetReport(_manager, FinanceFilter.All).Rows, r => r.ProjectId == pP);
    }

    [Fact]
    public void Period_LaborSlicedByTaskCompletionDate()
    {
        var (pA, _, _) = SeedPlFixture();
        // Việc hoàn thành tháng trước (3M) + việc chưa hoàn thành (5M): "Tháng này"
        // chỉ tính việc A1 hoàn thành tháng này (20M); "Tất cả" tính đủ 28M.
        SeedTask(pA, "TT-R17A3", 3_000_000, DateTime.UtcNow.AddMonths(-1));
        var month = Svc().GetReport(_manager, new FinanceFilter(null, FinancePeriod.ThangNay));
        var rowMonth = month.Rows.Single(r => r.ProjectId == pA);
        Assert.Equal(20_000_000, rowMonth.LaborCost!.Value, precision: 0);
        var all = Svc().GetReport(_manager, FinanceFilter.All);
        Assert.Equal(28_000_000, all.Rows.Single(r => r.ProjectId == pA).LaborCost!.Value, precision: 0);
    }

    // ---------- STD-N4 — kỳ "Tháng này" ở biên ngày VN (việc 128, vòng N4-S17) ----------

    // Mốc biên VN: 17:00 UTC 31/12/2026 = 00:00 VN 01/01/2027; 23:59 UTC 31/12 =
    // 06:59 VN 01/01; 00:00 UTC 01/01 = 07:00 VN 01/01. "Ngày hôm nay" mặc định
    // của báo cáo phải là ngày VN, không phải ngày UTC — nếu không, trong
    // 00:00–07:00 VN ngày mùng 1, kỳ "Tháng này" tính nhầm sang tháng trước
    // và HĐ ký ngày mùng 1 rơi khỏi báo cáo tháng.

    [Fact]
    public void DefaultToday_1700Utc_Dec31_IsJan1_Vietnam()
    {
        var utc = new DateTime(2026, 12, 31, 17, 0, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2027, 1, 1), FinanceService.DefaultToday(utc));
    }

    [Fact]
    public void DefaultToday_2359Utc_Dec31_IsJan1_Vietnam()
    {
        var utc = new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2027, 1, 1), FinanceService.DefaultToday(utc));
    }

    [Fact]
    public void DefaultToday_0000Utc_Jan1_IsJan1_Vietnam()
    {
        var utc = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2027, 1, 1), FinanceService.DefaultToday(utc));
    }

    [Fact]
    public void DefaultToday_0659Utc_Jan1_IsJan1_Vietnam()
    {
        var utc = new DateTime(2027, 1, 1, 6, 59, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2027, 1, 1), FinanceService.DefaultToday(utc));
    }

    [Fact]
    public void Period_ThangNay_VnBoundary_IncludesContractSignedJan1()
    {
        SeedPlFixture();
        var pP = TestQuoteSeed.SeedProject(_db, "DA-R17Q", "Căn hộ R17Q");
        var qP = TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17Q"), pP, "BG-R17Q", ("Tủ bếp gỗ", 60_000_000));
        SignedContract(qP, signDate: new DateOnly(2027, 1, 1));
        // Mốc UTC 31/12 17:00 = 00:00 VN 01/01: "hôm nay" mặc định phải là 01/01,
        // kỳ "Tháng này" = tháng 1 → HĐ ký 01/01 vẫn trong kỳ.
        var utc = new DateTime(2026, 12, 31, 17, 0, 0, DateTimeKind.Utc);
        var today = FinanceService.DefaultToday(utc);
        var month = Svc().GetReport(_manager, new FinanceFilter(null, FinancePeriod.ThangNay), today);
        Assert.Contains(month.Rows, r => r.ProjectId == pP);
        // Đối chứng: cách tính cũ (ngày UTC) cho 31/12 → kỳ "Tháng này" = tháng 12,
        // HĐ ký 01/01 rơi khỏi kỳ — đúng là lỗi STD-N4 đã sửa.
        var oldToday = DateOnly.FromDateTime(utc);
        var oldMonth = Svc().GetReport(_manager, new FinanceFilter(null, FinancePeriod.ThangNay), oldToday);
        Assert.DoesNotContain(oldMonth.Rows, r => r.ProjectId == pP);
    }

    // ---------- Vòng F (việc 129, (c)): giá vốn cắt ngày theo giờ VN ----------

    // Mốc biên VN (mẫu STD-N4 việc 128): 17:00 UTC 31/12/2026 = 00:00 VN 01/01/2027;
    // 23:59 UTC 31/12 = 06:59 VN 01/01; 16:59 UTC 31/12 = 23:59 VN 31/12.
    // date(CompletedAtUtc) UTC cũ xếp cả 3 mốc vào 31/12; cắt theo giờ VN thì
    // 2 mốc đầu thuộc 01/01, chỉ mốc 16:59 ở lại 31/12.

    /// <summary>Đặt lại CompletedAtUtc của phiếu gắn 1 việc (service Complete()
    /// luôn ghi giờ thật nên test biên phải ghi đè thẳng SQL).</summary>
    private void SetSlipCompletedAtUtc(long taskId, DateTime utc)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE StockSlips SET CompletedAtUtc = $d WHERE TaskId = $t;";
        cmd.Parameters.AddWithValue("$d", utc.ToString("o"));
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.ExecuteNonQuery();
    }

    [Fact]
    public void Period_VnBoundary_LaborAndMaterialSlicedByVietnamDate()
    {
        var materialId = TestQuoteSeed.SeedMaterial(_db, "VAN-R17", "Ván MDF R17", 1000, 50_000);
        var pP = TestQuoteSeed.SeedProject(_db, "DA-R17V", "Căn hộ R17V");
        var qP = TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17V"), pP, "BG-R17V", ("Tủ bếp gỗ", 60_000_000));
        SignedContract(qP, signDate: new DateOnly(2027, 1, 1));
        // HĐ thứ hai ký 15/12/2026 để dự án có dòng trong báo cáo tháng 12
        // (GetReport chỉ lập dòng từ HĐ Đã ký trong kỳ — dự án chỉ có giá vốn
        // mà không có doanh thu trong kỳ thì không có dòng).
        var qP2 = TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17V"), pP, "BG-R17V2", ("Tủ bếp gỗ", 60_000_000));
        SignedContract(qP2, signDate: new DateOnly(2026, 12, 15));
        var jan1MidnightVn = new DateTime(2026, 12, 31, 17, 0, 0, DateTimeKind.Utc);
        var jan1MorningVn = new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc);
        var dec31LateVn = new DateTime(2026, 12, 31, 16, 59, 0, DateTimeKind.Utc);
        // Nhân công: 20M + 5M rơi vào 01/01 VN; 3M vẫn ở 31/12 VN.
        SeedTask(pP, "TT-R17V1", 20_000_000, jan1MidnightVn);
        SeedTask(pP, "TT-R17V2", 5_000_000, jan1MorningVn);
        SeedTask(pP, "TT-R17V3", 3_000_000, dec31LateVn);
        // Vật tư: phiếu 10 tấm (500.000) hoàn thành 00:00 VN 01/01; phiếu 6 tấm
        // (300.000) hoàn thành 23:59 VN 31/12.
        var m1 = SeedTask(pP, "TT-R17V4", 0, jan1MidnightVn);
        SeedCompletedSlip(materialId, m1, 10);
        SetSlipCompletedAtUtc(m1, jan1MidnightVn);
        var m2 = SeedTask(pP, "TT-R17V5", 0, dec31LateVn);
        SeedCompletedSlip(materialId, m2, 6);
        SetSlipCompletedAtUtc(m2, dec31LateVn);

        var jan = Svc().GetReport(_manager, new FinanceFilter(null, FinancePeriod.ThangNay), new DateOnly(2027, 1, 1));
        var rowJan = jan.Rows.Single(r => r.ProjectId == pP);
        Assert.Equal(25_000_000, rowJan.LaborCost!.Value, precision: 0);
        Assert.Equal(500_000, rowJan.MaterialCost!.Value, precision: 0);
        Assert.Equal(25_500_000, rowJan.Cost!.Value, precision: 0);

        // Chiều ngược: kỳ tháng 12 chỉ còn việc/phiếu 23:59 VN 31/12
        // (doanh thu tháng 12 là HĐ ký 15/12: 66M).
        var dec = Svc().GetReport(_manager, new FinanceFilter(null, FinancePeriod.ThangNay), new DateOnly(2026, 12, 31));
        var rowDec = dec.Rows.Single(r => r.ProjectId == pP);
        Assert.Equal(66_000_000, rowDec.Revenue);
        Assert.Equal(3_000_000, rowDec.LaborCost!.Value, precision: 0);
        Assert.Equal(300_000, rowDec.MaterialCost!.Value, precision: 0);
        Assert.Equal(3_300_000, rowDec.Cost!.Value, precision: 0);

        // "Tất cả" không cắt ngày: đủ 28M + 800.000.
        var all = Svc().GetReport(_manager, FinanceFilter.All);
        var rowAll = all.Rows.Single(r => r.ProjectId == pP);
        Assert.Equal(28_000_000, rowAll.LaborCost!.Value, precision: 0);
        Assert.Equal(800_000, rowAll.MaterialCost!.Value, precision: 0);
    }

    // ---------- Ẩn theo vai trò (tầng service) ----------

    [Fact]
    public void Roles_Sale_SeesRevenueOnly()
    {
        var (pA, _, _) = SeedPlFixture();
        var report = Svc().GetReport(_sale, FinanceFilter.All);
        Assert.True(report.Visibility.Revenue);
        Assert.False(report.Visibility.Cost);
        Assert.False(report.Visibility.Margin);
        var row = report.Rows.Single(r => r.ProjectId == pA);
        Assert.Equal(148_500_000, row.Revenue);
        Assert.Null(row.Cost);
        Assert.Null(row.Profit);
        Assert.Null(row.MarginPercent);
        Assert.Null(report.TotalCost);
        Assert.Null(report.AvgMarginPercent);
    }

    [Fact]
    public void Roles_Storekeeper_SeesCost_HidesMargin()
    {
        var (pA, _, _) = SeedPlFixture();
        var report = Svc().GetReport(_storekeeper, FinanceFilter.All);
        Assert.True(report.Visibility.Revenue);
        Assert.True(report.Visibility.Cost);
        Assert.False(report.Visibility.Margin);
        var row = report.Rows.Single(r => r.ProjectId == pA);
        Assert.Equal(25_500_000, row.Cost!.Value, precision: 0);
        Assert.Equal(123_000_000, row.Profit!.Value, precision: 0);
        Assert.Null(row.MarginPercent);
        Assert.Null(report.AvgMarginPercent);
        Assert.NotNull(report.TotalCost);
    }

    [Fact]
    public void Roles_SupervisorAndWorker_Blocked()
    {
        SeedPlFixture();
        Assert.Throws<RuleException>(() => Svc().GetReport(_supervisor, FinanceFilter.All));
        Assert.Throws<RuleException>(() => Svc().GetReport(_worker, FinanceFilter.All));
    }

    // ---------- Khối giá trị tồn kho ----------

    [Fact]
    public void StockBlock_TotalAndTop5()
    {
        var (pA, _, _) = SeedPlFixture();
        // Tồn cuối VAN-R17: 1000 − 10 − 100 = 890 tấm × 50.000 = 44.500.000đ.
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        Assert.Equal(44_500_000, report.TotalStockValue!.Value, precision: 0);
        var top = Assert.Single(report.TopStock);
        Assert.Equal("VAN-R17", top.Code);
        Assert.Equal(44_500_000, top.Value, precision: 0);
        Assert.Equal(890, top.Stock, precision: 0);
    }

    // ---------- Xuất Excel / in ----------

    [Fact]
    public void ExcelWorkbook_ContainsKpisAndSortedRows()
    {
        SeedPlFixture();
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        using var wb = FinanceExport.BuildWorkbook(report, FinanceFilter.All);
        var kpi = wb.Worksheet("P&L");
        Assert.Equal("Tổng doanh thu (đ)", kpi.Cell("A2").GetString());
        Assert.Equal(247_500_000, kpi.Cell("B2").GetDouble(), precision: 0);
        Assert.Equal("Lợi nhuận gộp (đ)", kpi.Cell("A4").GetString());
        Assert.Equal(136_000_000, kpi.Cell("B4").GetDouble(), precision: 0);
        var rows = wb.Worksheet("P&L theo dự án");
        Assert.Equal("Dự án", rows.Cell("A1").GetString());
        Assert.Equal("Biên (%)", rows.Cell("E1").GetString());
        // Hàng 2..4: C → B → A (biên tăng dần).
        Assert.Contains("R17C", rows.Cell("A2").GetString());
        Assert.Contains("R17B", rows.Cell("A3").GetString());
        Assert.Contains("R17A", rows.Cell("A4").GetString());
        Assert.Equal(6.06, rows.Cell("E2").GetDouble(), precision: 2);
    }

    [Fact]
    public void RenderText_ContainsRowsWarningAndStock()
    {
        SeedPlFixture();
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        var text = FinanceService.RenderText(report);
        Assert.Contains("Căn hộ R17A", text);
        Assert.Contains("247.500.000", text);
        Assert.Contains("2 dự án dưới ngưỡng biên", text);
        Assert.Contains("Giá trị tồn kho", text);
        Assert.Contains("Chưa có hợp đồng", text);
    }

    // ---------- E-S17 (việc 128): SPEC-N2 / SPEC-N11 / L-04 ----------

    /// <summary>E-S17 SPEC-N11 — dự án có 2 HĐ Đã ký (mỗi HĐ 66M = 60M + VAT 10%).
    /// Trả về (projectId, id HĐ thứ nhất, id HĐ thứ hai).</summary>
    private (long ProjectId, long FirstId, long SecondId) SeedTwoContractProject()
    {
        var p = TestQuoteSeed.SeedProject(_db, "DA-R17M", "Căn hộ R17M");
        var c1 = SignedContract(TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17M"), p, "BG-R17M1", ("Tủ bếp gỗ", 60_000_000)));
        var c2 = SignedContract(TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17M"), p, "BG-R17M2", ("Tủ bếp gỗ", 60_000_000)));
        return (p, c1.Id, c2.Id);
    }

    [Fact]
    public void PlRow_MultiContractProject_RevenueIsSumOfBothContracts()
    {
        var (p, _, _) = SeedTwoContractProject();
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        var row = Assert.Single(report.Rows, r => r.ProjectId == p);
        // Mỗi HĐ 66M → dòng P&L của dự án là 132M (tổng 2 HĐ).
        Assert.Equal(132_000_000, row.Revenue);
    }

    [Fact]
    public void PlRow_MultiContractProject_CountAndDisplayName()
    {
        var (p, c1, c2) = SeedTwoContractProject();
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        var row = Assert.Single(report.Rows, r => r.ProjectId == p);
        Assert.Equal(2, row.ContractCount);
        Assert.Equal("Căn hộ R17M (2 HĐ)", row.DisplayName);
        // Bấm dòng mở 1 HĐ của chính dự án này (HĐ đầu tiên gom vào dòng).
        Assert.Contains(row.ContractId, new[] { c1, c2 });
        Assert.Equal(132_000_000, row.Revenue);
    }

    [Fact]
    public void PlRow_SingleContractProject_DisplayName_KeepsContractCode()
    {
        var (pA, _, _) = SeedPlFixture();
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        var row = report.Rows.Single(r => r.ProjectId == pA);
        Assert.Equal(1, row.ContractCount);
        Assert.Equal($"Căn hộ R17A ({row.ContractCode})", row.DisplayName);
    }

    [Fact]
    public void RenderText_MultiContractProject_ShowsTwoContracts_NotSingleCode()
    {
        var (p, _, _) = SeedTwoContractProject();
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        var row = Assert.Single(report.Rows, r => r.ProjectId == p);
        var text = FinanceService.RenderText(report);
        // Đỏ trên code cũ: hiện "Căn hộ R17M (HD-000001)" — mã 1 HĐ cho doanh thu 2 HĐ.
        Assert.Contains("Căn hộ R17M (2 HĐ)", text);
        Assert.DoesNotContain($"({row.ContractCode})", text);
    }

    [Fact]
    public void PlRow_ContractId_MatchesOwnProjectContract()
    {
        // E-S17 SPEC-N2 — dữ liệu mà cú bấm dòng dùng: ContractId của dòng phải là
        // HĐ của chính dự án đó (không phải HĐ đầu tiên toàn cục). Đây là chốt chặn
        // hồi quy ở tầng service; cú bấm → callback ShowContract chỉ kiểm được trên
        // CI Windows (WpfSmokeTest R17e, vòng SPEC-N10 cập nhật sau).
        var pA = TestQuoteSeed.SeedProject(_db, "DA-R17N2A", "Căn hộ R17N2A");
        var cA = SignedContract(TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17N2A"), pA, "BG-R17N2A", ("Tủ bếp gỗ", 60_000_000)));
        var pB = TestQuoteSeed.SeedProject(_db, "DA-R17N2B", "Căn hộ R17N2B");
        var cB = SignedContract(TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db, "Căn hộ R17N2B"), pB, "BG-R17N2B", ("Tủ bếp gỗ", 60_000_000)));
        var report = Svc().GetReport(_manager, FinanceFilter.All);
        Assert.Equal(cA.Id, report.Rows.Single(r => r.ProjectId == pA).ContractId);
        Assert.Equal(cB.Id, report.Rows.Single(r => r.ProjectId == pB).ContractId);
    }

    [Fact]
    public void SampleSeed_Installments_SumToGrandTotal_132M()
    {
        // E-S17 L-04 — seed dữ liệu mẫu: lịch 3 đợt phải cộng đúng tổng cộng báo giá
        // (132M = 120M + VAT 10%), không phải 120M chưa VAT như code cũ.
        new SampleDataV21(_db).Seed(_manager);
        var quoteId = TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Quotes ORDER BY Id LIMIT 1;");
        var quoteSvc = new QuoteService(_db);
        var grandTotal = QuoteService.ComputeTotals(quoteSvc.GetQuote(quoteId)!, quoteSvc.ListItems(quoteId)).GrandTotal;
        Assert.Equal(132_000_000, grandTotal);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Amount FROM PaymentInstallments WHERE QuoteId = $q ORDER BY [Order];";
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        var amounts = new List<long>();
        while (r.Read()) amounts.Add(r.GetInt64(0));
        Assert.Equal(new[] { 52_800_000L, 52_800_000L, 26_400_000L }, amounts.ToArray());
        Assert.Equal(grandTotal, amounts.Sum());
    }
}
