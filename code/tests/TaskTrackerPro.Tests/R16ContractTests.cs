using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R16 — S14 Hợp đồng (spec V2.1 §C-S14/§D3, kế hoạch §2.15, ticket việc 125):
// tạo HĐ từ báo giá Đã duyệt (lịch N đợt chuyển từ S12, mặc định 40/40/20),
// 1 báo giá → tối đa 1 HĐ, ký (ngày ký + đính kèm), hủy giải phóng giữ chỗ,
// [Đã thu tiền] từng đợt, lịch sửa được từng đợt, soạn HĐ A4 từ dữ liệu thật,
// phụ lục duyệt/từ chối + doanh thu S17 + tin Zalo mẫu 4 (không tự gửi).
// Test viết TRƯỚC code (đỏ): service-level qua AppDb thật trên DB tạm.
public sealed class R16ContractTests : IDisposable
{
    private readonly string _path;
    private readonly string _photoDir;
    private readonly string _tempBaseDir;
    private readonly string _prevBaseDir;
    private readonly AppDb _db;
    private readonly User _manager;
    private readonly User _sale;

    public R16ContractTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        _sale = new UserService(_db).Add(_manager, "Anh Sale R16", (long)Role.Sale);
        _photoDir = Path.Combine(Path.GetTempPath(), "ttpro-r16-photos-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_photoDir);
        _prevBaseDir = AppPaths.BaseDir;
        _tempBaseDir = Path.Combine(Path.GetTempPath(), "ttpro-r16-base-" + Guid.NewGuid().ToString("N"));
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

    private ContractService Svc() => new(_db);

    // Seed báo giá dùng chung — xem TestQuoteSeed (STD-G1, việc 130 vòng W1).
    // Các helper SeedProject/SeedDeal/SeedQuote/SeedMaterial/SeedBomLine cũ đã
    // chuyển sang đó (giá trị giữ nguyên y hệt).

    /// <summary>Báo giá Đã duyệt (tổng 132.000.000đ gồm VAT 10%) + lịch 40/40/20 đã lưu
    /// + giữ chỗ 10 tấm ván. Trả về (quoteId, grandTotal).</summary>
    private (long QuoteId, long GrandTotal) ApprovedQuoteWithSchedule(long? projectId = null)
    {
        var dealId = TestQuoteSeed.SeedDeal(_db);
        var quoteId = TestQuoteSeed.SeedQuote(_db, _manager.Id, dealId, projectId);
        var materialId = TestQuoteSeed.SeedMaterial(_db, "VAN-001", "Ván MDF", 100);
        var itemId = TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT Id FROM QuoteItems WHERE QuoteId = {quoteId} ORDER BY Id LIMIT 1;");
        TestQuoteSeed.SeedBomLine(_db, quoteId, itemId, materialId, 10);
        var quoteSvc = new QuoteService(_db);
        var grandTotal = QuoteService.ComputeTotals(
            quoteSvc.GetQuote(quoteId)!, quoteSvc.ListItems(quoteId)).GrandTotal;
        quoteSvc.SaveSchedule(_manager, quoteId, PaymentScheduleSettings.Default(), grandTotal);
        quoteSvc.Approve(_manager, quoteId);
        return (quoteId, grandTotal);
    }

    private Contract CreateContract(long quoteId, User? actor = null) =>
        Svc().CreateFromQuote(actor ?? _manager, quoteId);

    private string SeedScanFile(string name = "scan-hop-dong.jpg")
    {
        var path = Path.Combine(_photoDir, name);
        File.WriteAllBytes(path, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3 });
        return path;
    }

    private string SeedFile(string name, byte[] bytes)
    {
        var path = Path.Combine(_photoDir, name);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    private Contract SignedContract(long quoteId)
    {
        var contract = CreateContract(quoteId);
        Svc().RegisterAttachment(_manager, contract.Id, SeedScanFile());
        return Svc().Sign(_manager, contract.Id, Today);
    }

    /// <summary>HĐ cũ kiểu backfill (2 đợt theo DepositPercent thực — xem ghi chú
    /// "HĐ cũ giữ 50/50" trong bàn giao R16): ghi thẳng SQL, không qua CreateFromQuote.</summary>
    private long SeedLegacyContract(long quoteId, string code,
        params (double Percent, string Milestone, long Amount)[] installments)
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
            "VALUES ($code, $q, 'Nguyễn Văn Mẫu', 'Căn hộ mẫu', 120000000, 0, 1, $now); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$code", code);
        cmd.Parameters.AddWithValue("$q", quoteId);
        cmd.Parameters.AddWithValue("$now", now);
        var contractId = (long)cmd.ExecuteScalar()!;
        for (var i = 0; i < installments.Length; i++)
        {
            using var ins = _db.Conn.CreateCommand();
            ins.CommandText = "INSERT INTO PaymentInstallments (ContractId, [Order], Percent, Milestone, Amount, DueDate, Status) " +
                "VALUES ($c, $o, $p, $m, $a, $d, 0);";
            ins.Parameters.AddWithValue("$c", contractId);
            ins.Parameters.AddWithValue("$o", i);
            ins.Parameters.AddWithValue("$p", installments[i].Percent);
            ins.Parameters.AddWithValue("$m", installments[i].Milestone);
            ins.Parameters.AddWithValue("$a", installments[i].Amount);
            ins.Parameters.AddWithValue("$d", Today.AddDays(30 * i).ToString("yyyy-MM-dd"));
            ins.ExecuteNonQuery();
        }

        return contractId;
    }

    // ---------- Tạo HĐ từ báo giá Đã duyệt ----------

    [Fact]
    public void CreateFromQuote_ApprovedQuote_CreatesContract_HD000001_WithTotalFromQuote()
    {
        var (quoteId, grandTotal) = ApprovedQuoteWithSchedule();
        Assert.Equal(132_000_000, grandTotal);
        var contract = CreateContract(quoteId);
        Assert.Equal("HD-000001", contract.Code);
        Assert.Equal(quoteId, contract.QuoteId);
        Assert.Equal("Nguyễn Văn Mẫu", contract.CustomerName);
        Assert.Equal("Căn hộ mẫu", contract.ProjectName);
        Assert.Equal(132_000_000, contract.TotalValue);
        Assert.Equal(ContractStatus.ChuaKy, contract.Status);
        Assert.Null(contract.SignDate);
    }

    [Fact]
    public void CreateFromQuote_MovesQuoteSchedule_ToContract_KeepingPercentMilestoneDueDate()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var installments = Svc().ListInstallments(contract.Id);
        Assert.Equal(3, installments.Count);
        Assert.Collection(installments,
            i => { Assert.Equal(40, i.Percent); Assert.Equal("Tạm ứng", i.Milestone); },
            i => { Assert.Equal(40, i.Percent); Assert.Equal("Giao hàng tại xưởng", i.Milestone); },
            i => { Assert.Equal(20, i.Percent); Assert.Equal("Nghiệm thu", i.Milestone); });
        Assert.All(installments, i => Assert.Equal(contract.Id, i.ContractId));
        Assert.All(installments, i => Assert.Null(i.QuoteId));
        Assert.Equal(52_800_000, installments[0].Amount);
        Assert.Equal(52_800_000, installments[1].Amount);
        Assert.Equal(26_400_000, installments[2].Amount);
        // Lịch báo giá đã chuyển đi — không còn đợt nào gắn QuoteId.
        Assert.Equal(0, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT COUNT(*) FROM PaymentInstallments WHERE QuoteId = {quoteId};"));
    }

    [Fact]
    public void CreateFromQuote_NoStoredSchedule_UsesDefault40_40_20_FromSettings()
    {
        var dealId = TestQuoteSeed.SeedDeal(_db);
        var quoteId = TestQuoteSeed.SeedQuote(_db, _manager.Id, dealId);
        new QuoteService(_db).Approve(_manager, quoteId);
        var contract = CreateContract(quoteId);
        var installments = Svc().ListInstallments(contract.Id);
        Assert.Equal(3, installments.Count);
        Assert.Equal(new[] { 40.0, 40.0, 20.0 }, installments.Select(i => i.Percent).ToArray());
        Assert.Equal("Nghiệm thu", installments[^1].Milestone);
    }

    [Fact]
    public void CreateFromQuote_SecondContractForSameQuote_Blocked()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        CreateContract(quoteId);
        var ex = Assert.Throws<RuleException>(() => CreateContract(quoteId));
        Assert.Contains("đã có hợp đồng", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateFromQuote_NonApprovedQuote_Blocked()
    {
        var dealId = TestQuoteSeed.SeedDeal(_db);
        var quoteId = TestQuoteSeed.SeedQuote(_db, _manager.Id, dealId);
        var ex = Assert.Throws<RuleException>(() => CreateContract(quoteId));
        Assert.Contains("Đã duyệt", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateFromQuote_TransfersReservations_QuoteToContract()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        Assert.Equal(1, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT COUNT(*) FROM Reservations WHERE SourceType = 0 AND SourceId = {quoteId};"));
        var contract = CreateContract(quoteId);
        Assert.Equal(0, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT COUNT(*) FROM Reservations WHERE SourceType = 0 AND SourceId = {quoteId};"));
        var held = new ReservationService(_db).ListBySource(ReservationSource.HopDong, contract.Id);
        Assert.Single(held);
        Assert.Equal(10, held[0].Qty);
        Assert.Equal(1, Svc().ReservationMaterialCount(contract.Id));
    }

    [Fact]
    public void CreateFromQuote_SaleActor_Allowed()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId, _sale);
        Assert.Equal("HD-000001", contract.Code);
    }

    // ---------- Ký / hủy ----------

    [Fact]
    public void Sign_RequiresAttachment()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var ex = Assert.Throws<RuleException>(() => Svc().Sign(_manager, contract.Id, Today));
        Assert.Contains("đính kèm", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Sign_WithAttachment_SetsSigned_AndSignDate()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        Svc().RegisterAttachment(_manager, contract.Id, SeedScanFile());
        var signed = Svc().Sign(_manager, contract.Id, Today);
        Assert.Equal(ContractStatus.DaKy, signed.Status);
        Assert.Equal(Today, signed.SignDate);
    }

    [Fact]
    public void Sign_AllInstallmentsPaidBeforeSign_CompletesContract()
    {
        // STD-C4 (quyết Sóng 0 số 2, phương án b): thu đủ 3 đợt khi Chưa ký → ký →
        // Hoàn tất thanh toán ngay, không kẹt ở Đã ký.
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        foreach (var inst in Svc().ListInstallments(contract.Id))
            Svc().MarkInstallmentPaid(_manager, inst.Id, Today, "Chuyển khoản");
        Assert.Equal(ContractStatus.ChuaKy, Svc().Get(contract.Id)!.Status);
        Svc().RegisterAttachment(_manager, contract.Id, SeedScanFile());
        var signed = Svc().Sign(_manager, contract.Id, Today);
        Assert.Equal(ContractStatus.HoanTatThanhToan, signed.Status);
        Assert.Equal(Today, signed.SignDate);
    }

    [Fact]
    public void Sign_PartiallyPaidBeforeSign_StaysSigned()
    {
        // Đối chứng STD-C4: thu chưa đủ (2/3 đợt) → ký → vẫn Đã ký.
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var installments = Svc().ListInstallments(contract.Id);
        Svc().MarkInstallmentPaid(_manager, installments[0].Id, Today, "Chuyển khoản");
        Svc().MarkInstallmentPaid(_manager, installments[1].Id, Today, "Tiền mặt");
        Svc().RegisterAttachment(_manager, contract.Id, SeedScanFile());
        var signed = Svc().Sign(_manager, contract.Id, Today);
        Assert.Equal(ContractStatus.DaKy, signed.Status);
    }

    [Fact]
    public void Sign_BlockedWhenScheduleTotalNot100()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        Svc().RegisterAttachment(_manager, contract.Id, SeedScanFile());
        // Ghi thẳng SQL để qua mặt Validate khi sửa lịch (lịch sai tổng 90%).
        TestDbHelper.Exec(_db.Conn,
            $"UPDATE PaymentInstallments SET Percent = 30 WHERE ContractId = {contract.Id} AND [Order] = 0;");
        var ex = Assert.Throws<RuleException>(() => Svc().Sign(_manager, contract.Id, Today));
        Assert.Contains("100%", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Sign_Twice_Blocked()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var signed = SignedContract(quoteId);
        var ex = Assert.Throws<RuleException>(() => Svc().Sign(_manager, signed.Id, Today));
        Assert.Contains("Chưa ký", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Cancel_UnsignedContract_ReleasesAllReservations()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        Assert.Equal(1, Svc().ReservationMaterialCount(contract.Id));
        var cancelled = Svc().Cancel(_manager, contract.Id, "Khách hủy");
        Assert.Equal(ContractStatus.Huy, cancelled.Status);
        Assert.Equal("Khách hủy", cancelled.CancelReason);
        Assert.Equal(0, Svc().ReservationMaterialCount(contract.Id));
        Assert.Equal(0, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT COUNT(*) FROM Reservations WHERE SourceType = 1 AND SourceId = {contract.Id};"));
    }

    [Fact]
    public void Cancel_SignedContract_Blocked()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var signed = SignedContract(quoteId);
        var ex = Assert.Throws<RuleException>(() => Svc().Cancel(_manager, signed.Id, "Khách hủy"));
        Assert.Contains("Chưa ký", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Cancel_RequiresReason()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        Assert.Throws<RuleException>(() => Svc().Cancel(_manager, contract.Id, "  "));
    }

    // ---------- Lịch N đợt: sửa từng đợt, [Đã thu tiền] ----------

    [Fact]
    public void UpdateInstallment_EditsPercentAndMilestone_RecomputesAmounts()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var installments = Svc().ListInstallments(contract.Id);
        Svc().UpdateInstallment(_manager, installments[0].Id, 30, "Tạm ứng", Today);
        Svc().UpdateInstallment(_manager, installments[1].Id, 50, "Giao hàng tại xưởng", Today.AddDays(30));
        var after = Svc().ListInstallments(contract.Id);
        Assert.Equal(new[] { 30.0, 50.0, 20.0 }, after.Select(i => i.Percent).ToArray());
        Assert.Equal(39_600_000, after[0].Amount);
        Assert.Equal(66_000_000, after[1].Amount);
        Assert.Equal(26_400_000, after[2].Amount);
        Assert.Equal(132_000_000, after.Sum(i => i.Amount));
    }

    [Fact]
    public void UpdateInstallment_LastMilestoneMustStayNghiemThu()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var last = Svc().ListInstallments(contract.Id)[^1];
        var ex = Assert.Throws<RuleException>(() =>
            Svc().UpdateInstallment(_manager, last.Id, 20, "Bàn giao", Today));
        Assert.Contains("Nghiệm thu", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void UpdateInstallment_SignedContract_Blocked()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var signed = SignedContract(quoteId);
        var first = Svc().ListInstallments(signed.Id)[0];
        var ex = Assert.Throws<RuleException>(() =>
            Svc().UpdateInstallment(_manager, first.Id, 30, "Tạm ứng", Today));
        Assert.Contains("Chưa ký", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RemoveInstallment_LastCannotBeRemoved_NonLastCan()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var installments = Svc().ListInstallments(contract.Id);
        var ex = Assert.Throws<RuleException>(() => Svc().RemoveInstallment(_manager, installments[^1].Id));
        Assert.Contains("đợt cuối", ex.Message, StringComparison.Ordinal);
        Svc().RemoveInstallment(_manager, installments[0].Id);
        var after = Svc().ListInstallments(contract.Id);
        Assert.Equal(2, after.Count);
        Assert.Equal(new[] { 40.0, 20.0 }, after.Select(i => i.Percent).ToArray());
        Assert.Equal("Nghiệm thu", after[^1].Milestone);
        Assert.Equal(132_000_000, after.Sum(i => i.Amount));
    }

    [Fact]
    public void AddInstallment_InsertsBeforeLast_AndScheduleErrorUntilTotal100()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var added = Svc().AddInstallment(_manager, contract.Id, 10, "Sản xuất", Today.AddDays(15));
        Assert.Equal("Sản xuất", added.Milestone);
        var after = Svc().ListInstallments(contract.Id);
        Assert.Equal(4, after.Count);
        Assert.Equal("Nghiệm thu", after[^1].Milestone);
        Assert.Equal(10, after[2].Percent);
        var error = Svc().ScheduleError(contract.Id);
        Assert.NotNull(error);
        Assert.Contains("100%", error, StringComparison.Ordinal);
        Assert.False(Svc().CanSign(contract.Id));
    }

    [Fact]
    public void ScheduleError_Null_WhenTotal100_AndCanSign_True()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        Assert.Null(Svc().ScheduleError(contract.Id));
        Assert.True(Svc().CanSign(contract.Id));
    }

    // ---------- STD-N1: chia lại tiền + đánh lại số thứ tự cùng transaction ----------

    [Fact]
    public void RemoveInstallment_RenumbersOrdersSequentially_AndRecomputesAmounts()
    {
        // Khóa hậu điều kiện của STD-N1 (xóa đợt): số thứ tự về 0,1 liên tục
        // và tổng tiền các đợt vẫn khớp tổng HĐ.
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var installments = Svc().ListInstallments(contract.Id);
        Svc().RemoveInstallment(_manager, installments[0].Id);
        var after = Svc().ListInstallments(contract.Id);
        Assert.Equal(2, after.Count);
        Assert.Equal(new[] { 0, 1 }, after.Select(i => i.Order).ToArray());
        Assert.Equal(132_000_000, after.Sum(i => i.Amount));
    }

    [Fact]
    public void AddInstallment_RecomputesAmounts_AndKeepsOrderSequence()
    {
        // Khóa hậu điều kiện của STD-N1 (thêm đợt): số thứ tự 0..3 liên tục
        // và tổng tiền các đợt vẫn khớp tổng HĐ (đợt cuối nhận phần dư).
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        Svc().AddInstallment(_manager, contract.Id, 10, "Sản xuất", Today.AddDays(15));
        var after = Svc().ListInstallments(contract.Id);
        Assert.Equal(4, after.Count);
        Assert.Equal(new[] { 0, 1, 2, 3 }, after.Select(i => i.Order).ToArray());
        Assert.Equal(132_000_000, after.Sum(i => i.Amount));
    }

    [Fact]
    public void MarkInstallmentPaid_RecordsDateAndMethod_AllPaid_CompletesContract()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var signed = SignedContract(quoteId);
        var installments = Svc().ListInstallments(signed.Id);
        var paid = Svc().MarkInstallmentPaid(_manager, installments[0].Id, Today, "Chuyển khoản");
        Assert.Equal(InstallmentStatus.DaThu, paid.Status);
        Assert.Equal("Chuyển khoản", paid.PaymentMethod);
        Assert.NotNull(paid.PaidAtUtc);
        Assert.Equal(ContractStatus.DaKy, Svc().Get(signed.Id)!.Status);
        Svc().MarkInstallmentPaid(_manager, installments[1].Id, Today, "Tiền mặt");
        Svc().MarkInstallmentPaid(_manager, installments[2].Id, Today, "Chuyển khoản");
        Assert.Equal(ContractStatus.HoanTatThanhToan, Svc().Get(signed.Id)!.Status);
    }

    [Fact]
    public void MarkInstallmentPaid_Twice_Blocked_AndMethodRequired()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var signed = SignedContract(quoteId);
        var first = Svc().ListInstallments(signed.Id)[0];
        Svc().MarkInstallmentPaid(_manager, first.Id, Today, "Tiền mặt");
        Assert.Throws<RuleException>(() => Svc().MarkInstallmentPaid(_manager, first.Id, Today, "Tiền mặt"));
        var second = Svc().ListInstallments(signed.Id)[1];
        var ex = Assert.Throws<RuleException>(() => Svc().MarkInstallmentPaid(_manager, second.Id, Today, "  "));
        Assert.Contains("phương thức", ex.Message, StringComparison.Ordinal);
    }

    // ---------- STD-N9: đính kèm chỉ nhận ảnh JPG/PNG, không để file mồ côi ----------

    [Fact]
    public void RegisterAttachment_RejectsExeFile()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var exe = SeedFile("tool.exe", new byte[] { 0x4D, 0x5A, 0x90, 0x00, 1, 2, 3 });
        var ex = Assert.Throws<RuleException>(() => Svc().RegisterAttachment(_manager, contract.Id, exe));
        Assert.Contains(".jpg", ex.Message, StringComparison.Ordinal);
        Assert.Empty(Svc().ListAttachments(contract.Id));
    }

    [Fact]
    public void RegisterAttachment_RejectsPdfFile()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var pdf = SeedFile("hop-dong.pdf", new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34 });
        var ex = Assert.Throws<RuleException>(() => Svc().RegisterAttachment(_manager, contract.Id, pdf));
        Assert.Contains(".jpg", ex.Message, StringComparison.Ordinal);
        Assert.Empty(Svc().ListAttachments(contract.Id));
    }

    [Fact]
    public void RegisterAttachment_RejectsJpgExtensionWithNonImageContent()
    {
        // Đuôi .jpg nhưng nội dung không phải ảnh (magic bytes sai) → chặn ở service,
        // không chỉ trông chờ dialog lọc đuôi ở view.
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var fake = SeedFile("fake.jpg",
            new byte[] { 0x6B, 0x68, 0x6F, 0x6E, 0x67, 0x20, 0x70, 0x68, 0x61, 0x69, 0x20, 0x61, 0x6E, 0x68 });
        var ex = Assert.Throws<RuleException>(() => Svc().RegisterAttachment(_manager, contract.Id, fake));
        Assert.Contains("không phải ảnh", ex.Message, StringComparison.Ordinal);
        Assert.Empty(Svc().ListAttachments(contract.Id));
    }

    [Fact]
    public void RegisterAttachment_AcceptsPngMagicBytes()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var png = SeedFile("scan.png",
            new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3 });
        var att = Svc().RegisterAttachment(_manager, contract.Id, png);
        Assert.True(att.Id > 0);
        Assert.Single(Svc().ListAttachments(contract.Id));
    }

    [Fact]
    public void RegisterAttachment_CopyFails_NoOrphanRowOrFile()
    {
        // Ghi DB trước rồi copy: copy lỗi (đích là 1 thư mục cùng tên) → dòng DB
        // phải bị xóa, không còn file/dòng mồ côi; thư mục đã có không bị xóa theo.
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var photoFolder = _db.GetSetting("PhotoFolder", AppPaths.PhotoDir);
        var targetDir = Path.Combine(photoFolder, contract.Code);
        Directory.CreateDirectory(targetDir);
        var plantedDir = Path.Combine(targetDir, "scan-hop-dong.jpg");
        Directory.CreateDirectory(plantedDir);
        var ex = Assert.Throws<RuleException>(() => Svc().RegisterAttachment(_manager, contract.Id, SeedScanFile()));
        Assert.Contains("lưu", ex.Message, StringComparison.Ordinal);
        Assert.Empty(Svc().ListAttachments(contract.Id));
        Assert.False(File.Exists(plantedDir));
        Assert.True(Directory.Exists(plantedDir));
    }

    // ---------- HĐ cũ giữ lịch đã backfill (không sửa ngược) ----------

    [Fact]
    public void LegacyContract_KeepsBackfilled50_50Schedule_Unchanged()
    {
        var dealId = TestQuoteSeed.SeedDeal(_db);
        var quoteId = TestQuoteSeed.SeedQuote(_db, _manager.Id, dealId);
        var contractId = SeedLegacyContract(quoteId, "HD-000099",
            (50, "Tạm ứng", 60_000_000), (50, "Nghiệm thu", 60_000_000));
        var installments = Svc().ListInstallments(contractId);
        Assert.Equal(new[] { 50.0, 50.0 }, installments.Select(i => i.Percent).ToArray());
        Assert.Null(Svc().ScheduleError(contractId));
        // Ký được với lịch cũ 50/50 — service không ép về 40/40/20.
        Svc().RegisterAttachment(_manager, contractId, SeedScanFile());
        Assert.Equal(ContractStatus.DaKy, Svc().Sign(_manager, contractId, Today).Status);
    }

    [Fact]
    public void LegacyContract_KeepsRealDepositPercentSchedule_30_70()
    {
        // Backfill dùng DepositPercent THỰC của báo giá (không phải 50/50 literal):
        // báo giá cũ DepositPercent=30 → 2 đợt 30/70. Service giữ nguyên, không sửa ngược.
        var dealId = TestQuoteSeed.SeedDeal(_db);
        var quoteId = TestQuoteSeed.SeedQuote(_db, _manager.Id, dealId);
        var contractId = SeedLegacyContract(quoteId, "HD-000099",
            (30, "Tạm ứng", 36_000_000), (70, "Nghiệm thu", 84_000_000));
        var installments = Svc().ListInstallments(contractId);
        Assert.Equal(new[] { 30.0, 70.0 }, installments.Select(i => i.Percent).ToArray());
        Assert.Null(Svc().ScheduleError(contractId));
    }

    // ---------- Tiền bằng chữ (dùng lại NumberToVietnameseWords) ----------

    // Harness trên VM chỉ chạy method Fact (không chạy Theory) nên viết 5 Fact riêng.
    [Fact]
    public void NumberToWords_Zero() =>
        Assert.Equal("Không đồng chẵn", NumberToVietnameseWords.Convert(0));

    [Fact]
    public void NumberToWords_1000() =>
        Assert.Equal("Một nghìn đồng chẵn", NumberToVietnameseWords.Convert(1_000));

    [Fact]
    public void NumberToWords_1000000() =>
        Assert.Equal("Một triệu đồng chẵn", NumberToVietnameseWords.Convert(1_000_000));

    [Fact]
    public void NumberToWords_1234567890() =>
        Assert.Equal("Một tỷ hai trăm ba mươi tư triệu năm trăm sáu mươi bảy nghìn tám trăm chín mươi đồng chẵn",
            NumberToVietnameseWords.Convert(1_234_567_890));

    [Fact]
    public void NumberToWords_132000000() =>
        Assert.Equal("Một trăm ba mươi hai triệu đồng chẵn", NumberToVietnameseWords.Convert(132_000_000));

    // SPEC-N9: 4 sau "mươi" đọc "tư", không phải "bốn" (chuẩn tiền bằng chữ).
    [Fact]
    public void NumberToWords_24_UsesTu() =>
        Assert.Equal("Hai mươi tư đồng chẵn", NumberToVietnameseWords.Convert(24));

    [Fact]
    public void NumberToWords_124_UsesTu() =>
        Assert.Equal("Một trăm hai mươi tư đồng chẵn", NumberToVietnameseWords.Convert(124));

    [Fact]
    public void NumberToWords_1234567894_UsesTu() =>
        Assert.Equal("Một tỷ hai trăm ba mươi tư triệu năm trăm sáu mươi bảy nghìn tám trăm chín mươi tư đồng chẵn",
            NumberToVietnameseWords.Convert(1_234_567_894));

    // ---------- Soạn HĐ A4 từ dữ liệu thật ----------

    [Fact]
    public void RenderContract_FillsRealData_NoKnownPlaceholderLeft()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var signed = SignedContract(quoteId);
        var text = Svc().RenderContract(signed.Id);
        Assert.Contains("Nguyễn Văn Mẫu", text, StringComparison.Ordinal);
        Assert.Contains("HD-000001", text, StringComparison.Ordinal);
        Assert.Contains("BG-000001", text, StringComparison.Ordinal);
        Assert.Contains("Căn hộ mẫu", text, StringComparison.Ordinal);
        Assert.Contains("132.000.000 đ", text, StringComparison.Ordinal);
        Assert.Contains("Một trăm ba mươi hai triệu đồng chẵn", text, StringComparison.Ordinal);
        Assert.Contains("Tạm ứng", text, StringComparison.Ordinal);
        Assert.Contains("Nghiệm thu", text, StringComparison.Ordinal);
        Assert.Contains("Tủ bếp gỗ công nghiệp", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{Tên khách hàng}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{Tổng giá trị}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{Tổng bằng chữ}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{Lịch thanh toán}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{Mã hợp đồng}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{Mã báo giá}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{Bảng hạng mục}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{Ngày ký}", text, StringComparison.Ordinal);
    }

    [Fact]
    public void RenderContract_UnsignedContract_KeepsSignDatePlaceholder()
    {
        // Chưa ký → chưa có ngày ký: giữ placeholder để người xem thấy còn thiếu dữ liệu (như R2).
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var text = Svc().RenderContract(contract.Id);
        Assert.Contains("{Ngày ký}", text, StringComparison.Ordinal);
    }

    // ---------- Phụ lục: duyệt / từ chối / doanh thu / tin Zalo ----------

    private (long ContractId, long ChangeOrderId) ApprovedContractWithChangeOrder(long amount, string title = "Phát sinh thêm tủ áo")
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var signed = SignedContract(quoteId);
        var co = new ChangeOrderService(_db).Create(_manager, signed.Id, title, amount, 10);
        return (signed.Id, co.Id);
    }

    [Fact]
    public void ChangeOrder_Approve_SetsApproved_AndApprovedAt()
    {
        var (_, coId) = ApprovedContractWithChangeOrder(15_000_000);
        new ChangeOrderService(_db).SubmitForApproval(_manager, coId);
        var approved = new ChangeOrderService(_db).Approve(_manager, coId);
        Assert.Equal(ChangeOrderStatus.DaDuyet, approved.Status);
        Assert.NotNull(approved.ApprovedAtUtc);
    }

    [Fact]
    public void ChangeOrder_Approve_SaleActor_Blocked_OnlyManagerOrAdmin()
    {
        var (_, coId) = ApprovedContractWithChangeOrder(15_000_000);
        new ChangeOrderService(_db).SubmitForApproval(_manager, coId);
        var ex = Assert.Throws<RuleException>(() => new ChangeOrderService(_db).Approve(_sale, coId));
        Assert.Contains("changeorder.approve", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ChangeOrder_Approve_Twice_Blocked()
    {
        var (_, coId) = ApprovedContractWithChangeOrder(15_000_000);
        new ChangeOrderService(_db).SubmitForApproval(_manager, coId);
        new ChangeOrderService(_db).Approve(_manager, coId);
        var ex = Assert.Throws<RuleException>(() => new ChangeOrderService(_db).Approve(_manager, coId));
        Assert.Contains("Chờ duyệt", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ChangeOrder_Reject_RequiresReason_AndStoresIt()
    {
        var (_, coId) = ApprovedContractWithChangeOrder(15_000_000);
        new ChangeOrderService(_db).SubmitForApproval(_manager, coId);
        var ex = Assert.Throws<RuleException>(() => new ChangeOrderService(_db).Reject(_manager, coId, "  "));
        Assert.Contains("lý do", ex.Message, StringComparison.Ordinal);
        var rejected = new ChangeOrderService(_db).Reject(_manager, coId, "Vượt ngân sách khách");
        Assert.Equal(ChangeOrderStatus.TuChoi, rejected.Status);
        Assert.Equal("Vượt ngân sách khách", rejected.RejectReason);
    }

    [Fact]
    public void ChangeOrder_Reject_ApprovedChangeOrder_Blocked()
    {
        var (_, coId) = ApprovedContractWithChangeOrder(15_000_000);
        new ChangeOrderService(_db).SubmitForApproval(_manager, coId);
        new ChangeOrderService(_db).Approve(_manager, coId);
        Assert.Throws<RuleException>(() => new ChangeOrderService(_db).Reject(_manager, coId, "Muộn rồi"));
    }

    // ---------- STD-N7: phụ lục trên HĐ đã Hủy bị chặn ----------

    [Fact]
    public void ChangeOrder_Create_OnCancelledContract_Blocked()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        Svc().Cancel(_manager, contract.Id, "Khách hủy hợp đồng");
        var ex = Assert.Throws<RuleException>(() =>
            new ChangeOrderService(_db).Create(_manager, contract.Id, "Phát sinh", 15_000_000, 10));
        Assert.Contains("đã hủy", ex.Message, StringComparison.Ordinal);
        Assert.Empty(new ChangeOrderService(_db).ListByContract(contract.Id));
    }

    [Fact]
    public void ChangeOrder_Approve_OnCancelledContract_Blocked()
    {
        // Phụ lục đã Chờ duyệt rồi HĐ bị hủy → duyệt sau đó phải bị chặn.
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var coSvc = new ChangeOrderService(_db);
        var co = coSvc.Create(_manager, contract.Id, "Phát sinh", 15_000_000, 10);
        coSvc.SubmitForApproval(_manager, co.Id);
        Svc().Cancel(_manager, contract.Id, "Khách hủy hợp đồng");
        var ex = Assert.Throws<RuleException>(() => coSvc.Approve(_manager, co.Id));
        Assert.Contains("đã hủy", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ChangeOrder_Reject_OnCancelledContract_Blocked()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var coSvc = new ChangeOrderService(_db);
        var co = coSvc.Create(_manager, contract.Id, "Phát sinh", 15_000_000, 10);
        coSvc.SubmitForApproval(_manager, co.Id);
        Svc().Cancel(_manager, contract.Id, "Khách hủy hợp đồng");
        var ex = Assert.Throws<RuleException>(() => coSvc.Reject(_manager, co.Id, "Không làm nữa"));
        Assert.Contains("đã hủy", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ChangeOrder_CreateApprove_OnFullyPaidContract_Allowed()
    {
        // HĐ Hoàn tất thanh toán vẫn nhận phụ lục (phát sinh thêm → khách trả thêm);
        // doanh thu S17 cộng phụ lục duyệt cho HĐ này (RevenueForFinance).
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var signed = SignedContract(quoteId);
        foreach (var inst in Svc().ListInstallments(signed.Id))
            Svc().MarkInstallmentPaid(_manager, inst.Id, Today, "Chuyển khoản");
        Assert.Equal(ContractStatus.HoanTatThanhToan, Svc().Get(signed.Id)!.Status);
        var coSvc = new ChangeOrderService(_db);
        var co = coSvc.Create(_manager, signed.Id, "Phát sinh thêm", 5_000_000, 10);
        coSvc.SubmitForApproval(_manager, co.Id);
        var approved = coSvc.Approve(_manager, co.Id);
        Assert.Equal(ChangeOrderStatus.DaDuyet, approved.Status);
    }

    [Fact]
    public void ChangeOrder_Create_OnUnsignedContract_Allowed()
    {
        // Quy ước đã chốt trong code (R18 ContractWithDraftChangeOrder: "Phụ lục
        // không cần HĐ đã ký") — phụ lục Nháp được soạn khi HĐ còn Chưa ký; chỉ
        // HĐ đã Hủy mới bị chặn (STD-N7). Doanh thu vẫn = 0 tới khi HĐ được ký.
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var co = new ChangeOrderService(_db).Create(_manager, contract.Id, "Phát sinh", 15_000_000, 10);
        Assert.Equal(ChangeOrderStatus.Nhap, co.Status);
        Assert.Equal(0, Svc().RevenueForFinance(contract.Id));
    }

    [Fact]
    public void ApprovedChangeOrder_AddsToRevenue_OnlyApprovedCount()
    {
        // STD-C5: Amount là tiền chưa VAT — doanh thu S17 = HĐ Đã ký + phụ lục Đã duyệt
        // đã gồm VAT: 132.000.000 + 15.000.000 × 1,1 = 148.500.000.
        // Phụ lục Nháp (−5.000.000) và Từ chối (+2.000.000) không cộng.
        var (contractId, coId) = ApprovedContractWithChangeOrder(15_000_000);
        var coSvc = new ChangeOrderService(_db);
        coSvc.Create(_manager, contractId, "Giảm hạng mục", -5_000_000, 10);
        var rejectedId = coSvc.Create(_manager, contractId, "Thêm kệ", 2_000_000, 10).Id;
        coSvc.SubmitForApproval(_manager, rejectedId);
        coSvc.Reject(_manager, rejectedId, "Khách không đồng ý");
        Assert.Equal(0, Svc().ApprovedChangeOrderTotal(contractId));
        Assert.Equal(132_000_000, Svc().RevenueForFinance(contractId)); // HĐ Đã ký, chưa có phụ lục duyệt
        coSvc.SubmitForApproval(_manager, coId);
        coSvc.Approve(_manager, coId);
        Assert.Equal(16_500_000, Svc().ApprovedChangeOrderTotal(contractId));
        Assert.Equal(148_500_000, Svc().RevenueForFinance(contractId));
    }

    [Fact]
    public void ApprovedChangeOrderTotal_NegativeChangeOrder_ReducesVatToo()
    {
        // STD-C5: phụ lục âm −5M @ 10% → −5.500.000đ (giảm cả VAT phải nộp).
        var (contractId, coId) = ApprovedContractWithChangeOrder(-5_000_000, "Giảm hạng mục");
        var coSvc = new ChangeOrderService(_db);
        coSvc.SubmitForApproval(_manager, coId);
        coSvc.Approve(_manager, coId);
        Assert.Equal(-5_500_000, Svc().ApprovedChangeOrderTotal(contractId));
        Assert.Equal(126_500_000, Svc().RevenueForFinance(contractId));
    }

    [Fact]
    public void BackfillStuckSignedContracts_FixesOnlyStuckContracts_AndRunsOnce()
    {
        // STD-C4 backfill 1 lần: HĐ Đã ký + thu đủ 100% → Hoàn tất thanh toán.
        // HĐ Đã ký còn nợ + HĐ Chưa ký đã thu đủ KHÔNG đổi.
        var stuckId = SeedLegacyContract(TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db), null, "BG-BF1"), "HD-000091",
            (50, "Tạm ứng", 60_000_000), (50, "Nghiệm thu", 60_000_000));
        TestDbHelper.Exec(_db.Conn, $"UPDATE Contracts SET Status = 1 WHERE Id = {stuckId};");
        TestDbHelper.Exec(_db.Conn, $"UPDATE PaymentInstallments SET Status = 1 WHERE ContractId = {stuckId};");
        var stillOwedId = SeedLegacyContract(TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db), null, "BG-BF2"), "HD-000092",
            (50, "Tạm ứng", 60_000_000), (50, "Nghiệm thu", 60_000_000));
        TestDbHelper.Exec(_db.Conn, $"UPDATE Contracts SET Status = 1 WHERE Id = {stillOwedId};");
        var unsignedPaidId = SeedLegacyContract(TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db), null, "BG-BF3"), "HD-000093",
            (50, "Tạm ứng", 60_000_000), (50, "Nghiệm thu", 60_000_000));
        TestDbHelper.Exec(_db.Conn, $"UPDATE PaymentInstallments SET Status = 1 WHERE ContractId = {unsignedPaidId};");
        Assert.Equal(1, ContractService.BackfillStuckSignedContracts(_db));
        Assert.Equal(ContractStatus.HoanTatThanhToan, Svc().Get(stuckId)!.Status);
        Assert.Equal(ContractStatus.DaKy, Svc().Get(stillOwedId)!.Status);
        Assert.Equal(ContractStatus.ChuaKy, Svc().Get(unsignedPaidId)!.Status);
        Assert.Equal(0, ContractService.BackfillStuckSignedContracts(_db));
    }

    [Fact]
    public void BackfillStuckSignedContracts_RunsOnDatabaseOpen_WhenFlagNotSet()
    {
        // STD-C4: backfill đặt trong AppDb.EnsureSchema (sau MigrateLegacy), chạy 1 lần
        // có cờ setting — mở DB chưa có cờ thì chạy, mở lại thì bỏ qua.
        var stuckId = SeedLegacyContract(TestQuoteSeed.SeedQuote(_db, _manager.Id, TestQuoteSeed.SeedDeal(_db), null, "BG-BF4"), "HD-000094",
            (50, "Tạm ứng", 60_000_000), (50, "Nghiệm thu", 60_000_000));
        TestDbHelper.Exec(_db.Conn, $"UPDATE Contracts SET Status = 1 WHERE Id = {stuckId};");
        TestDbHelper.Exec(_db.Conn, $"UPDATE PaymentInstallments SET Status = 1 WHERE ContractId = {stuckId};");
        // Xóa cờ để mô phỏng DB cũ mở lần đầu bằng bản mới (cờ chỉ set ở lần mở đầu).
        TestDbHelper.Exec(_db.Conn, "DELETE FROM Settings WHERE Key = 'Viec127.BackfillDone';");
        _db.WalCheckpoint();
        _db.Dispose();
        using var reopened = new AppDb(_path);
        Assert.Equal(2, TestDbHelper.ScalarLong(reopened.Conn,
            $"SELECT Status FROM Contracts WHERE Id = {stuckId};"));
        Assert.Equal("1", reopened.GetSetting("Viec127.BackfillDone", ""));
    }

    // ---------- SPEC-N1: phụ lục hạng mục dòng + lý do phát sinh ----------

    [Fact]
    public void ChangeOrder_CreateWithLines_StoresReason_Lines_AndAmountCache()
    {
        // SPEC-N1: phụ lục hạng mục dòng như S12 + lý do; Amount = tổng các dòng chưa VAT.
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var signed = SignedContract(quoteId);
        var coSvc = new ChangeOrderService(_db);
        var co = coSvc.CreateWithLines(_manager, signed.Id, "Phát sinh thêm tủ áo",
            "Khách đổi ý muốn thêm tủ áo phòng ngủ",
            new[]
            {
                new ChangeOrderLineDraft("Tủ áo 2 cánh", 1, "bộ", 10_000_000, 10),
                new ChangeOrderLineDraft("Kệ giày", 2, "cái", 2_500_000, 8),
            });
        Assert.Equal(15_000_000, co.Amount); // 10M + 2×2,5M (chưa VAT)
        Assert.Equal("Khách đổi ý muốn thêm tủ áo phòng ngủ", co.Reason);
        var lines = coSvc.ListLines(co.Id);
        Assert.Equal(2, lines.Count);
        Assert.Equal("Tủ áo 2 cánh", lines[0].Description);
        Assert.Equal(10_000_000, lines[0].Amount);
        Assert.Equal(10, lines[0].VatRate);
        Assert.Equal("Kệ giày", lines[1].Description);
        Assert.Equal(5_000_000, lines[1].Amount);
        Assert.Equal(8, lines[1].VatRate);
        // Doanh thu cộng tổng các dòng đã gồm VAT: 11M + 5,4M = 16,4M.
        coSvc.SubmitForApproval(_manager, co.Id);
        coSvc.Approve(_manager, co.Id);
        Assert.Equal(16_400_000, Svc().ApprovedChangeOrderTotal(signed.Id));
        Assert.Equal(16_400_000, coSvc.TotalIncludingVat(co.Id));
    }

    [Fact]
    public void ChangeOrder_CreateWithLines_RequiresAtLeastOneLine()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var signed = SignedContract(quoteId);
        var ex = Assert.Throws<RuleException>(() => new ChangeOrderService(_db).CreateWithLines(
            _manager, signed.Id, "Phát sinh", "Không có dòng nào",
            Array.Empty<ChangeOrderLineDraft>()));
        Assert.Contains("ít nhất 1 hạng mục", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ChangeOrder_Create_LegacySingleAmount_CreatesOneLine()
    {
        // SPEC-N1 di chuyển dữ liệu: phụ lục cũ (1 số + 1 VAT) → 1 dòng duy nhất.
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var signed = SignedContract(quoteId);
        var coSvc = new ChangeOrderService(_db);
        var co = coSvc.Create(_manager, signed.Id, "Phát sinh thêm tủ áo", 15_000_000, 10);
        Assert.Equal(15_000_000, co.Amount);
        var lines = coSvc.ListLines(co.Id);
        var line = Assert.Single(lines);
        Assert.Equal("Phát sinh thêm tủ áo", line.Description);
        Assert.Equal(1, line.Quantity);
        Assert.Equal(15_000_000, line.UnitPrice);
        Assert.Equal(10, line.VatRate);
    }

    [Fact]
    public void BackfillLegacyLines_MigratesOldChangeOrders_Once()
    {
        // SPEC-N1 backfill: phụ lục ghi thẳng SQL (chưa có dòng) → 1 dòng; chạy lại = 0.
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var signed = SignedContract(quoteId);
        var now = DateTime.UtcNow.ToString("o");
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "INSERT INTO ChangeOrders (ContractId, Code, Title, Amount, VatRate, Status, RejectReason, CreatedAtUtc) " +
                "VALUES ($c, 'PL-999001', 'Phụ lục cũ', 15000000, 10, 0, '', $now); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$c", signed.Id);
            cmd.Parameters.AddWithValue("$now", now);
            cmd.ExecuteScalar();
        }

        var coId = TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM ChangeOrders WHERE Code = 'PL-999001';");
        Assert.Empty(new ChangeOrderService(_db).ListLines(coId));
        Assert.Equal(1, ChangeOrderService.BackfillLegacyLines(_db));
        var line = Assert.Single(new ChangeOrderService(_db).ListLines(coId));
        Assert.Equal("Phụ lục cũ", line.Description);
        Assert.Equal(15_000_000, line.UnitPrice);
        Assert.Equal(10, line.VatRate);
        Assert.Equal(0, ChangeOrderService.BackfillLegacyLines(_db));
    }

    [Fact]
    public void RevenueForFinance_UnsignedContract_IsZero()
    {
        var (quoteId, _) = ApprovedQuoteWithSchedule();
        var contract = CreateContract(quoteId);
        var co = new ChangeOrderService(_db).Create(_manager, contract.Id, "Phát sinh", 15_000_000, 10);
        new ChangeOrderService(_db).SubmitForApproval(_manager, co.Id);
        new ChangeOrderService(_db).Approve(_manager, co.Id);
        // HĐ chưa ký → S17 không tính (chỉ HĐ Đã ký mới vào doanh thu).
        Assert.Equal(0, Svc().RevenueForFinance(contract.Id));
    }

    [Fact]
    public void ComposeChangeOrderApprovedMessage_UsesTemplate4_AndDoesNotSend()
    {
        var projectId = TestQuoteSeed.SeedProject(_db);
        var (quoteId, _) = ApprovedQuoteWithSchedule(projectId);
        var signed = SignedContract(quoteId);
        new ZaloService(_db).CreateGroup(_manager, projectId, "", "Nguyễn Văn Mẫu", "0900000001");
        var co = new ChangeOrderService(_db).Create(_manager, signed.Id, "Phát sinh thêm tủ áo", 15_000_000, 10);
        new ChangeOrderService(_db).SubmitForApproval(_manager, co.Id);
        new ChangeOrderService(_db).Approve(_manager, co.Id);
        var filled = Svc().ComposeChangeOrderApprovedMessage(_manager, co.Id, Today);
        Assert.Contains("HD-000001", filled.Text, StringComparison.Ordinal);
        Assert.Contains("132.000.000 đ", filled.Text, StringComparison.Ordinal);
        Assert.Contains("3 đợt", filled.Text, StringComparison.Ordinal);
        Assert.Contains("40% Tạm ứng", filled.Text, StringComparison.Ordinal);
        // L-09 (việc 130, vòng W1): mẫu 4 có số tiền phụ lục đã duyệt (gồm VAT).
        Assert.Contains("16.500.000 đ", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("{", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("}", filled.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeChangeOrderApprovedMessage_DraftChangeOrder_Blocked()
    {
        var projectId = TestQuoteSeed.SeedProject(_db);
        var (quoteId, _) = ApprovedQuoteWithSchedule(projectId);
        var signed = SignedContract(quoteId);
        var co = new ChangeOrderService(_db).Create(_manager, signed.Id, "Phát sinh", 15_000_000, 10);
        var ex = Assert.Throws<RuleException>(() => Svc().ComposeChangeOrderApprovedMessage(_manager, co.Id, Today));
        Assert.Contains("Đã duyệt", ex.Message, StringComparison.Ordinal);
    }
}
