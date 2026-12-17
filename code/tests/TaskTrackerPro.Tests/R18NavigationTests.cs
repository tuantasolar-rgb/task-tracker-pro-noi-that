using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R18 (tích hợp điều hướng đợt 3–4, việc 125): phụ lục đi đúng luồng
// Nháp → [Gửi duyệt] → Chờ duyệt → Duyệt/Từ chối (kế hoạch §2.15: nút
// [Lưu nháp]/[Gửi duyệt] + 4 trạng thái). Approve/Reject CHỈ chấp nhận từ
// Chờ duyệt — duyệt/từ chối thẳng từ Nháp bị chặn (siết so với R16).
// Test viết TRƯỚC code (đỏ): service-level qua AppDb thật trên DB tạm.
public sealed class R18NavigationTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly User _manager;
    private readonly User _sale;
    private readonly User _tho;

    public R18NavigationTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        _sale = new UserService(_db).Add(_manager, "Anh Sale R18", (long)Role.Sale);
        _tho = new UserService(_db).Add(_manager, "Anh Thợ R18", (long)Role.Tho);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private long SeedDeal()
    {
        var now = DateTime.UtcNow.ToString("o");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
            $"VALUES ('Nguyễn Văn Mẫu', 'Căn hộ mẫu', 0, '{now}', '{now}');");
        return TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Deals ORDER BY Id DESC LIMIT 1;");
    }

    private long SeedQuote(long dealId)
    {
        var now = DateTime.UtcNow.ToString("o");
        long quoteId;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = """
                INSERT INTO Quotes (Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                    QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount,
                    TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId)
                VALUES ('BG-R18', $d, 'Nguyễn Văn Mẫu', '0900000001', 'Số 1 đường Mẫu', 'Căn hộ mẫu',
                    $q, 30, 10, 50, NULL, NULL, '', '', '', 0, $u, $now, $now, NULL);
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("$d", dealId);
            cmd.Parameters.AddWithValue("$q", Today.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$u", _manager.Id);
            cmd.Parameters.AddWithValue("$now", now);
            quoteId = (long)cmd.ExecuteScalar()!;
        }

        long groupId;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order], ShowInPdf) " +
                "VALUES ($q, 'Tủ bếp', 3, 0, 1); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$q", quoteId);
            groupId = (long)cmd.ExecuteScalar()!;
        }

        foreach (var (desc, price) in new[] { ("Tủ bếp gỗ công nghiệp", 80_000_000L), ("Kệ tivi + tủ áo", 40_000_000L) })
        {
            using var cmd = _db.Conn.CreateCommand();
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

    /// <summary>Hợp đồng (chưa ký) + phụ lục Nháp. Phụ lục không cần HĐ đã ký.</summary>
    private (long ContractId, long ChangeOrderId) ContractWithDraftChangeOrder(long amount = 15_000_000)
    {
        var quoteId = SeedQuote(SeedDeal());
        var quoteSvc = new QuoteService(_db);
        quoteSvc.SaveSchedule(_manager, quoteId, PaymentScheduleSettings.Default(), 132_000_000);
        quoteSvc.Approve(_manager, quoteId);
        var contract = new ContractService(_db).CreateFromQuote(_manager, quoteId);
        var co = new ChangeOrderService(_db).Create(_manager, contract.Id, "Phát sinh thêm tủ áo", amount, 10);
        return (contract.Id, co.Id);
    }

    private ChangeOrderService CoSvc() => new(_db);

    [Fact]
    public void SubmitForApproval_Draft_BecomesPending()
    {
        var (_, coId) = ContractWithDraftChangeOrder();
        var submitted = CoSvc().SubmitForApproval(_manager, coId);
        Assert.Equal(ChangeOrderStatus.ChoDuyet, submitted.Status);
    }

    [Fact]
    public void SubmitForApproval_SaleActor_Allowed_HasCreateKey()
    {
        var (_, coId) = ContractWithDraftChangeOrder();
        var submitted = CoSvc().SubmitForApproval(_sale, coId);
        Assert.Equal(ChangeOrderStatus.ChoDuyet, submitted.Status);
    }

    [Fact]
    public void SubmitForApproval_ThoActor_Blocked_NoCreateKey()
    {
        var (_, coId) = ContractWithDraftChangeOrder();
        var ex = Assert.Throws<RuleException>(() => CoSvc().SubmitForApproval(_tho, coId));
        Assert.Contains("changeorder.create", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SubmitForApproval_Twice_Blocked()
    {
        var (_, coId) = ContractWithDraftChangeOrder();
        CoSvc().SubmitForApproval(_manager, coId);
        var ex = Assert.Throws<RuleException>(() => CoSvc().SubmitForApproval(_manager, coId));
        Assert.Contains("Nháp", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SubmitForApproval_ApprovedChangeOrder_Blocked()
    {
        var (_, coId) = ContractWithDraftChangeOrder();
        CoSvc().SubmitForApproval(_manager, coId);
        CoSvc().Approve(_manager, coId);
        var ex = Assert.Throws<RuleException>(() => CoSvc().SubmitForApproval(_manager, coId));
        Assert.Contains("Nháp", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Approve_FromDraft_Blocked_OnlyPending()
    {
        var (_, coId) = ContractWithDraftChangeOrder();
        var ex = Assert.Throws<RuleException>(() => CoSvc().Approve(_manager, coId));
        Assert.Contains("Chờ duyệt", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Reject_FromDraft_Blocked_OnlyPending()
    {
        var (_, coId) = ContractWithDraftChangeOrder();
        var ex = Assert.Throws<RuleException>(() => CoSvc().Reject(_manager, coId, "Khách không đồng ý"));
        Assert.Contains("Chờ duyệt", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Approve_AfterSubmit_SetsApproved_AndApprovedAt()
    {
        var (_, coId) = ContractWithDraftChangeOrder();
        CoSvc().SubmitForApproval(_manager, coId);
        var approved = CoSvc().Approve(_manager, coId);
        Assert.Equal(ChangeOrderStatus.DaDuyet, approved.Status);
        Assert.NotNull(approved.ApprovedAtUtc);
    }

    [Fact]
    public void Reject_AfterSubmit_StoresReason()
    {
        var (_, coId) = ContractWithDraftChangeOrder();
        CoSvc().SubmitForApproval(_manager, coId);
        var rejected = CoSvc().Reject(_manager, coId, "Vượt ngân sách khách");
        Assert.Equal(ChangeOrderStatus.TuChoi, rejected.Status);
        Assert.Equal("Vượt ngân sách khách", rejected.RejectReason);
    }

    [Fact]
    public void Reject_AfterSubmit_RequiresReason()
    {
        var (_, coId) = ContractWithDraftChangeOrder();
        CoSvc().SubmitForApproval(_manager, coId);
        var ex = Assert.Throws<RuleException>(() => CoSvc().Reject(_manager, coId, "  "));
        Assert.Contains("lý do", ex.Message, StringComparison.Ordinal);
    }
}
