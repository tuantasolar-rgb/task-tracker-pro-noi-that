using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R9 — S9/S10 Phiếu kho: trạng thái + trừ/cộng tồn theo trạng thái + đơn giá nhập
// bắt buộc + UnitCost snapshot + phiếu điều chỉnh ngược (spec V2.1 §C-S9/S10, §D3, §D4).
// Test viết TRƯỚC code (đỏ): service-level qua AppDb thật trên DB tạm (mẫu TestDbHelper).
public sealed class R9StockServiceTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly TaskState _tasks;
    private readonly User _manager;
    private readonly User _tho;

    public R9StockServiceTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        _tasks = AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        _tho = new UserService(_db).Add(_manager, "Anh Thợ R9", (long)Role.Tho);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private long SeedMaterial(string code, double openingStock, double avgCost = 0)
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) " +
            $"VALUES ('{code}', 'Vật tư {code}', 'tấm', 0, {openingStock.ToString(System.Globalization.CultureInfo.InvariantCulture)}, 0, 0, " +
            $"{avgCost.ToString(System.Globalization.CultureInfo.InvariantCulture)}, '2026-12-15T00:00:00Z');");
        return TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM Materials WHERE Code = '{code}';");
    }

    private long SeedTask()
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Projects (Code, Name, Customer) VALUES ('DA-R9', 'Dự án R9', 'KH');");
        var projectId = TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Projects WHERE Code = 'DA-R9';");
        var now = DateTime.UtcNow.ToString("o");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, " +
            "SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc, LaborCost, SampleBatchId) " +
            $"VALUES ('TT-R9', 'Lắp tủ R9', '', {projectId}, 'Bếp', 1, {_manager.Id}, {_tho.Id}, " +
            $"NULL, 1, 0, NULL, '{Today:yyyy-MM-dd}', '{now}', '{now}', NULL, 0, NULL);");
        return TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Tasks WHERE Code = 'TT-R9';");
    }

    private StockService Svc() => new(_db);

    [Fact]
    public void Create_Nhap_IsLuuTam_NoStockChange()
    {
        var m = SeedMaterial("GO-R9A", 10);
        var slip = Svc().Create(_manager, SlipType.Nhap, m, 5, Today, unitPrice: 100_000, supplier: "NCC A");
        Assert.Equal(SlipStatus.LuuTam, slip.Status);
        Assert.Equal("NK-000001", slip.Code);
        Assert.Equal(10, Svc().CurrentStock(m));
    }

    [Fact]
    public void Create_Xuat_IsLuuTam_NoStockChange()
    {
        var m = SeedMaterial("GO-R9B", 10);
        var taskId = SeedTask();
        var slip = Svc().Create(_manager, SlipType.Xuat, m, 4, Today, taskId: taskId, receiverId: _tho.Id);
        Assert.Equal(SlipStatus.LuuTam, slip.Status);
        Assert.Equal("XK-000001", slip.Code);
        Assert.Equal(10, Svc().CurrentStock(m));
    }

    [Fact]
    public void Create_Nhap_WithoutUnitPrice_Throws()
    {
        var m = SeedMaterial("GO-R9C", 0);
        Assert.Throws<RuleException>(() => Svc().Create(_manager, SlipType.Nhap, m, 5, Today));
        Assert.Throws<RuleException>(() => Svc().Create(_manager, SlipType.Nhap, m, 5, Today, unitPrice: 0));
        Assert.Throws<RuleException>(() => Svc().Create(_manager, SlipType.Nhap, m, 5, Today, unitPrice: -1000));
        Assert.Empty(Svc().ListSlips(SlipFilter.Default));
    }

    [Fact]
    public void Create_Nhap_MissingUnitPrice_Message()
    {
        var m = SeedMaterial("GO-R9D", 0);
        var ex = Assert.Throws<RuleException>(() => Svc().Create(_manager, SlipType.Nhap, m, 5, Today));
        Assert.Equal("Phiếu nhập phải ghi đơn giá nhập để tính giá vốn bình quân.", ex.Message);
    }

    [Fact]
    public void Create_Xuat_WithoutTaskOrReceiver_Throws()
    {
        var m = SeedMaterial("GO-R9E", 10);
        var taskId = SeedTask();
        Assert.Throws<RuleException>(() => Svc().Create(_manager, SlipType.Xuat, m, 1, Today, receiverId: _tho.Id));
        Assert.Throws<RuleException>(() => Svc().Create(_manager, SlipType.Xuat, m, 1, Today, taskId: taskId));
        Assert.Throws<RuleException>(() => Svc().Create(_manager, SlipType.Xuat, m, 1, Today, taskId: 9999, receiverId: _tho.Id));
        Assert.Throws<RuleException>(() => Svc().Create(_manager, SlipType.Xuat, m, 1, Today, taskId: taskId, receiverId: 9999));
    }

    [Fact]
    public void Create_Xuat_CompletedTask_Throws()
    {
        var m = SeedMaterial("GO-R9F", 10);
        var taskId = SeedTask();
        TestDbHelper.Exec(_db.Conn, $"UPDATE Tasks SET Status = 3 WHERE Id = {taskId};");
        Assert.Throws<RuleException>(() => Svc().Create(_manager, SlipType.Xuat, m, 1, Today, taskId: taskId, receiverId: _tho.Id));
    }

    [Fact]
    public void Create_InvalidQty_Throws()
    {
        var m = SeedMaterial("GO-R9G", 10);
        var taskId = SeedTask();
        Assert.Throws<RuleException>(() => Svc().Create(_manager, SlipType.Nhap, m, 0, Today, unitPrice: 1000));
        Assert.Throws<RuleException>(() => Svc().Create(_manager, SlipType.Nhap, m, -2, Today, unitPrice: 1000));
        Assert.Throws<RuleException>(() => Svc().Create(_manager, SlipType.Xuat, m, 0, Today, taskId: taskId, receiverId: _tho.Id));
    }

    [Fact]
    public void Create_Tho_NoPermission_Throws()
    {
        var m = SeedMaterial("GO-R9H", 10);
        Assert.Throws<RuleException>(() => Svc().Create(_tho, SlipType.Nhap, m, 1, Today, unitPrice: 1000));
    }

    [Fact]
    public void Complete_Nhap_AddsStock_AndRecalculatesAvgCost()
    {
        var m = SeedMaterial("GO-R9I", 10, avgCost: 50_000);
        var slip = Svc().Create(_manager, SlipType.Nhap, m, 10, Today, unitPrice: 150_000);
        var done = Svc().Complete(_manager, slip.Id);
        Assert.Equal(SlipStatus.HoanThanh, done.Status);
        Assert.Equal(20, Svc().CurrentStock(m));
        // (10×50.000 + 10×150.000) / 20 = 100.000
        Assert.Equal(100_000, Svc().GetMaterial(m)!.AvgCost);
        Assert.Equal(_manager.Id, done.CompletedById);
        Assert.NotNull(done.CompletedAtUtc);
        Assert.Null(done.UnitCost);
    }

    [Fact]
    public void Complete_Nhap_ZeroOldStock_AvgEqualsUnitPrice()
    {
        var m = SeedMaterial("GO-R9J", 0, avgCost: 0);
        var slip = Svc().Create(_manager, SlipType.Nhap, m, 5, Today, unitPrice: 200_000);
        Svc().Complete(_manager, slip.Id);
        Assert.Equal(5, Svc().CurrentStock(m));
        Assert.Equal(200_000, Svc().GetMaterial(m)!.AvgCost);
    }

    [Fact]
    public void Complete_Xuat_SubtractsStock_AndSnapshotsUnitCost()
    {
        var m = SeedMaterial("GO-R9K", 10, avgCost: 80_000);
        var taskId = SeedTask();
        var slip = Svc().Create(_manager, SlipType.Xuat, m, 4, Today, taskId: taskId, receiverId: _tho.Id);
        var done = Svc().Complete(_manager, slip.Id);
        Assert.Equal(6, Svc().CurrentStock(m));
        Assert.Equal(80_000, done.UnitCost);
        // Nhập thêm làm AvgCost đổi — snapshot phiếu xuất cũ KHÔNG đổi.
        var inSlip = Svc().Create(_manager, SlipType.Nhap, m, 10, Today, unitPrice: 200_000);
        Svc().Complete(_manager, inSlip.Id);
        Assert.Equal(155_000, Svc().GetMaterial(m)!.AvgCost);
        Assert.Equal(80_000, Svc().Get(slip.Id)!.UnitCost);
    }

    [Fact]
    public void Complete_Xuat_OverStock_Throws()
    {
        var m = SeedMaterial("GO-R9L", 5);
        var taskId = SeedTask();
        var slip = Svc().Create(_manager, SlipType.Xuat, m, 10, Today, taskId: taskId, receiverId: _tho.Id);
        // Tạo Lưu tạm thì KHÔNG chặn (chưa trừ tồn); chặn ở lúc Hoàn thành.
        var ex = Assert.Throws<RuleException>(() => Svc().Complete(_manager, slip.Id));
        Assert.Contains("Tồn chỉ còn", ex.Message);
        Assert.Equal(SlipStatus.LuuTam, Svc().Get(slip.Id)!.Status);
        Assert.Equal(5, Svc().CurrentStock(m));
    }

    [Fact]
    public void Complete_Twice_Throws()
    {
        var m = SeedMaterial("GO-R9M", 0);
        var slip = Svc().Create(_manager, SlipType.Nhap, m, 2, Today, unitPrice: 1000);
        Svc().Complete(_manager, slip.Id);
        Assert.Throws<RuleException>(() => Svc().Complete(_manager, slip.Id));
    }

    [Fact]
    public void Complete_Tho_NoPermission_Throws()
    {
        var m = SeedMaterial("GO-R9N", 0);
        var slip = Svc().Create(_manager, SlipType.Nhap, m, 2, Today, unitPrice: 1000);
        Assert.Throws<RuleException>(() => Svc().Complete(_tho, slip.Id));
    }

    [Fact]
    public void Cancel_LuuTam_MarksDaHuy_NoStockChange()
    {
        var m = SeedMaterial("GO-R9O", 10);
        var slip = Svc().Create(_manager, SlipType.Nhap, m, 5, Today, unitPrice: 100_000);
        var cancelled = Svc().Cancel(_manager, slip.Id);
        Assert.Equal(SlipStatus.DaHuy, cancelled.Status);
        Assert.Equal(10, Svc().CurrentStock(m));
        Assert.Throws<RuleException>(() => Svc().Cancel(_manager, slip.Id));
    }

    [Fact]
    public void Cancel_HoanThanhNhap_ReversalSlipDate_UsesVnDate()
    {
        // Việc 154 (c) — test khóa: phiếu đảo khi hủy phiếu Hoàn thành phải ghi
        // ngày VN (LocalDate.Today()), không phải ngày UTC. Với code cũ
        // (SlipDate = ngày UTC), trong khung 00:00–07:00 VN phiếu đảo ghi 17/12
        // trong khi thao tác hủy diễn ra ngày 18/12 → test này FAIL. Seed bằng
        // LocalDate.Today() trực tiếp (không dùng helper Today của file — helper
        // đó là ngày UTC) để đúng ở mọi giờ chạy.
        var m = SeedMaterial("GO-R9T", 0);
        var slip = Svc().Create(_manager, SlipType.Nhap, m, 10, LocalDate.Today(), unitPrice: 100_000);
        Svc().Complete(_manager, slip.Id);
        var reversal = Svc().Cancel(_manager, slip.Id);
        Assert.Equal(SlipStatus.HoanThanh, reversal.Status);
        Assert.Equal(LocalDate.Today(), reversal.SlipDate);
    }

    [Fact]
    public void Cancel_HoanThanhNhap_CreatesReversal_RestoresStock()
    {
        var m = SeedMaterial("GO-R9P", 0);
        var slip = Svc().Create(_manager, SlipType.Nhap, m, 10, Today, unitPrice: 100_000);
        Svc().Complete(_manager, slip.Id);
        Assert.Equal(10, Svc().CurrentStock(m));
        var reversal = Svc().Cancel(_manager, slip.Id);
        Assert.Equal(SlipType.Xuat, reversal.Type);
        Assert.Equal(SlipStatus.HoanThanh, reversal.Status);
        Assert.Equal(10, reversal.Quantity);
        Assert.Contains("Hoàn tác phiếu NK-000001", reversal.Note);
        Assert.Equal(0, Svc().CurrentStock(m));
        // Phiếu gốc KHÔNG bị sửa (giữ lịch sử kiểm toán).
        Assert.Equal(SlipStatus.HoanThanh, Svc().Get(slip.Id)!.Status);
    }

    [Fact]
    public void Cancel_HoanThanhXuat_CreatesReversal_RestoresStock()
    {
        var m = SeedMaterial("GO-R9Q", 10, avgCost: 80_000);
        var taskId = SeedTask();
        var slip = Svc().Create(_manager, SlipType.Xuat, m, 4, Today, taskId: taskId, receiverId: _tho.Id);
        var done = Svc().Complete(_manager, slip.Id);
        Assert.Equal(6, Svc().CurrentStock(m));
        var reversal = Svc().Cancel(_manager, slip.Id);
        Assert.Equal(SlipType.Nhap, reversal.Type);
        Assert.Equal(SlipStatus.HoanThanh, reversal.Status);
        Assert.Equal(4, reversal.Quantity);
        Assert.Equal(80_000, reversal.UnitPrice);
        Assert.Contains("Hoàn tác phiếu XK-000001", reversal.Note);
        Assert.Equal(10, Svc().CurrentStock(m));
        Assert.Equal(SlipStatus.HoanThanh, Svc().Get(slip.Id)!.Status);
        Assert.Equal(80_000, done.UnitCost);
    }

    [Fact]
    public void Cancel_HoanThanhNhap_OverIssued_AllowedNegativeStock()
    {
        // Quyết việc 103 (11): hủy phiếu nhập Hoàn thành mà tồn đã xuất bớt →
        // MIỄN chặn xuất quá tồn; tồn âm tạm thời (hiện đỏ ở S8 — R10).
        var m = SeedMaterial("GO-R9R", 0);
        var taskId = SeedTask();
        var inSlip = Svc().Create(_manager, SlipType.Nhap, m, 10, Today, unitPrice: 100_000);
        Svc().Complete(_manager, inSlip.Id);
        var outSlip = Svc().Create(_manager, SlipType.Xuat, m, 8, Today, taskId: taskId, receiverId: _tho.Id);
        Svc().Complete(_manager, outSlip.Id);
        Assert.Equal(2, Svc().CurrentStock(m));
        var reversal = Svc().Cancel(_manager, inSlip.Id);
        Assert.Equal(SlipType.Xuat, reversal.Type);
        Assert.Equal(-8, Svc().CurrentStock(m));
    }

    [Fact]
    public void Update_Throws_ForLuuTamAndHoanThanh()
    {
        var m = SeedMaterial("GO-R9S", 0);
        var draft = Svc().Create(_manager, SlipType.Nhap, m, 2, Today, unitPrice: 1000);
        Assert.Throws<RuleException>(() => Svc().Update(_manager, draft.Id, 3, "sửa"));
        var done = Svc().Complete(_manager, draft.Id);
        Assert.Throws<RuleException>(() => Svc().Update(_manager, done.Id, 3, "sửa"));
    }

    [Fact]
    public void Delete_Throws_ForLuuTamAndHoanThanh()
    {
        var m = SeedMaterial("GO-R9T", 0);
        var draft = Svc().Create(_manager, SlipType.Nhap, m, 2, Today, unitPrice: 1000);
        Assert.Throws<RuleException>(() => Svc().Delete(_manager, draft.Id));
        Svc().Complete(_manager, draft.Id);
        Assert.Throws<RuleException>(() => Svc().Delete(_manager, draft.Id));
        Assert.Equal(2, Svc().CurrentStock(m));
    }

    [Fact]
    public void Create_WithQuoteId_IsLuuTam_NoStockChange()
    {
        // Quyết việc 103 (1): phiếu xuất tự sinh từ báo giá "Khách duyệt" ở Lưu tạm,
        // không trừ tồn ngay — Thủ kho hoàn thành tay ở S9 (luồng tự sinh thuộc R13/S12;
        // R9 chỉ làm quy tắc: phiếu có QuoteId vẫn tạo ở Lưu tạm).
        var m = SeedMaterial("GO-R9U", 10);
        var taskId = SeedTask();
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
            "VALUES ('KH R9', 'CT R9', 0, '2026-12-15T00:00:00Z', '2026-12-15T00:00:00Z');");
        var dealId = TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Deals;");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, CreatedById, CreatedAtUtc, UpdatedAtUtc) " +
            $"VALUES ('BG-R9', {dealId}, 'KH R9', 'CT R9', '2026-12-15', 1, '2026-12-15T00:00:00Z', '2026-12-15T00:00:00Z');");
        var quoteId = TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Quotes WHERE Code = 'BG-R9';");
        var slip = Svc().Create(_manager, SlipType.Xuat, m, 3, Today,
            taskId: taskId, receiverId: _tho.Id, quoteId: quoteId);
        Assert.Equal(SlipStatus.LuuTam, slip.Status);
        Assert.Equal(quoteId, slip.QuoteId);
        Assert.Equal(10, Svc().CurrentStock(m));
    }

    [Fact]
    public void Complete_LegacyNhapWithoutPrice_KeepsAvgCost()
    {
        // Phiếu nhập cũ không đơn giá: Hoàn thành vẫn cộng tồn, AvgCost giữ nguyên (§D4).
        var m = SeedMaterial("GO-R9V", 4, avgCost: 50_000);
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO StockSlips (Code, Type, MaterialId, Quantity, SlipDate, Supplier, UnitPrice, Status, Note, CreatedById, CreatedAtUtc) " +
            $"VALUES ('NK-000001', 0, {m}, 6, '2026-12-15', '', NULL, 0, '', 1, '2026-12-15T00:00:00Z');");
        var slipId = TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM StockSlips WHERE Code = 'NK-000001';");
        Svc().Complete(_manager, slipId);
        Assert.Equal(10, Svc().CurrentStock(m));
        Assert.Equal(50_000, Svc().GetMaterial(m)!.AvgCost);
    }

    [Fact]
    public void ListSlips_FiltersByStatus()
    {
        var m = SeedMaterial("GO-R9W", 10);
        var taskId = SeedTask();
        Svc().Create(_manager, SlipType.Nhap, m, 2, Today, unitPrice: 1000);
        var outSlip = Svc().Create(_manager, SlipType.Xuat, m, 1, Today, taskId: taskId, receiverId: _tho.Id);
        Svc().Complete(_manager, outSlip.Id);
        Assert.Equal(2, Svc().ListSlips(SlipFilter.Default).Count);
        Assert.Single(Svc().ListSlips(new SlipFilter { Status = SlipStatus.LuuTam }));
        Assert.Single(Svc().ListSlips(new SlipFilter { Status = SlipStatus.HoanThanh }));
        Assert.Empty(Svc().ListSlips(new SlipFilter { Status = SlipStatus.DaHuy }));
    }

    [Fact]
    public void NextSlipCode_Sequence()
    {
        var m = SeedMaterial("GO-R9X", 0);
        Assert.Equal("NK-000001", Svc().NextSlipCode(SlipType.Nhap));
        Svc().Create(_manager, SlipType.Nhap, m, 1, Today, unitPrice: 1000);
        Assert.Equal("NK-000002", Svc().NextSlipCode(SlipType.Nhap));
        Assert.Equal("XK-000001", Svc().NextSlipCode(SlipType.Xuat));
    }

    // ---------- SPEC-G8 (việc 130, W5): lệch giá vốn P&L khi hủy phiếu xuất ----------

    private long ProjectIdOfTask(long taskId) =>
        TestDbHelper.ScalarLong(_db.Conn, $"SELECT ProjectId FROM Tasks WHERE Id = {taskId};");

    /// <summary>HĐ Đã ký cho dự án (TotalValue 0 — chỉ để GetReport lập dòng dự án;
    /// FinanceFilter.All nên dòng hiện dù doanh thu = 0). Ghi thẳng SQL để khỏi
    /// kéo QuoteService/ContractService + file scan như R17.</summary>
    private void SeedSignedContract(long projectId)
    {
        var now = DateTime.UtcNow.ToString("o");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
            $"VALUES ('KH R9', 'Dự án R9', 0, '{now}', '{now}');");
        var dealId = TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Deals ORDER BY Id DESC LIMIT 1;");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId) " +
            $"VALUES ('BG-R9-G8', {dealId}, 'KH R9', 'Dự án R9', '{Today:yyyy-MM-dd}', {_manager.Id}, '{now}', '{now}', {projectId});");
        var quoteId = TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Quotes WHERE Code = 'BG-R9-G8';");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue, SignDate, Status, CreatedById, CreatedAtUtc) " +
            $"VALUES ('HD-R9-G8', {quoteId}, 'KH R9', 'Dự án R9', 0, '{Today:yyyy-MM-dd}', 1, {_manager.Id}, '{now}');");
    }

    private double MaterialCostOf(long projectId)
    {
        var report = new FinanceService(_db).GetReport(_manager, FinanceFilter.All);
        return report.Rows.Single(r => r.ProjectId == projectId).MaterialCost!.Value;
    }

    [Fact]
    public void Cancel_HoanThanhXuat_MaterialCostReturnsToZero_SpecG8()
    {
        // Xuất Hoàn thành 4 tấm × 80.000 = 320.000 → hủy phiếu → giá vốn dự án về 0.
        var m = SeedMaterial("GO-R9G8A", 10, avgCost: 80_000);
        var taskId = SeedTask();
        var projectId = ProjectIdOfTask(taskId);
        SeedSignedContract(projectId);
        var slip = Svc().Create(_manager, SlipType.Xuat, m, 4, Today, taskId: taskId, receiverId: _tho.Id);
        var done = Svc().Complete(_manager, slip.Id);
        Assert.Equal(80_000, done.UnitCost);
        Assert.Equal(320_000, MaterialCostOf(projectId), precision: 0);
        var reversal = Svc().Cancel(_manager, slip.Id);
        Assert.Equal(0, MaterialCostOf(projectId), precision: 0);
        Assert.Equal(SlipType.Nhap, reversal.Type);
        Assert.Equal(SlipStatus.HoanThanh, reversal.Status);
        Assert.Null(reversal.TaskId);
        // Phiếu ngược Nhập KHÔNG snapshot UnitCost (ApplyCompletion chỉ snapshot
        // phiếu xuất); giá vốn lúc xuất nằm ở UnitPrice của phiếu ngược (= 80.000).
        Assert.Null(reversal.UnitCost);
        Assert.Equal(80_000, reversal.UnitPrice);
        Assert.Equal(slip.Id, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT ReversesSlipId FROM StockSlips WHERE Id = {reversal.Id};"));
        // AvgCost đổi sau đó (nhập 10 @ 200k → (10×80k + 10×200k)/20 = 140k) vẫn
        // trừ đúng 80k, không trừ theo AvgCost mới — nếu trừ AvgCost mới thì giá
        // vốn thành 320k − 4×140k = −240k, không phải 0.
        var inSlip = Svc().Create(_manager, SlipType.Nhap, m, 10, Today, unitPrice: 200_000);
        Svc().Complete(_manager, inSlip.Id);
        Assert.Equal(140_000, Svc().GetMaterial(m)!.AvgCost);
        Assert.Equal(0, MaterialCostOf(projectId), precision: 0);
    }

    [Fact]
    public void Cancel_HoanThanhNhap_MaterialCostUnchanged_SpecG8()
    {
        // Hủy phiếu NHẬP tạo phiếu ngược XUẤT TaskId NULL — đã không tính vào giá
        // vốn từ trước (JOIN loại), không đổi hành vi đó.
        var m = SeedMaterial("GO-R9G8B", 0, avgCost: 0);
        var taskId = SeedTask();
        var projectId = ProjectIdOfTask(taskId);
        SeedSignedContract(projectId);
        var inSlip = Svc().Create(_manager, SlipType.Nhap, m, 10, Today, unitPrice: 100_000);
        Svc().Complete(_manager, inSlip.Id);
        var outSlip = Svc().Create(_manager, SlipType.Xuat, m, 4, Today, taskId: taskId, receiverId: _tho.Id);
        Svc().Complete(_manager, outSlip.Id);
        Assert.Equal(400_000, MaterialCostOf(projectId), precision: 0);
        var reversal = Svc().Cancel(_manager, inSlip.Id);
        Assert.Equal(SlipType.Xuat, reversal.Type);
        Assert.Null(reversal.TaskId);
        Assert.Equal(400_000, MaterialCostOf(projectId), precision: 0);
    }

    [Fact]
    public void LegacyReversal_NullReversesSlipId_NotSubtracted_SpecG8()
    {
        // GIỚI HẠN ĐÃ BIẾT (W5): phiếu ngược tạo TRƯỚC vòng này có ReversesSlipId
        // NULL nên KHÔNG được trừ — không backfill (như giới hạn việc 128: phiếu
        // hoàn thành trước vòng đó bị hủy không khôi phục được giữ chỗ).
        var m = SeedMaterial("GO-R9G8C", 10, avgCost: 80_000);
        var taskId = SeedTask();
        var projectId = ProjectIdOfTask(taskId);
        SeedSignedContract(projectId);
        var slip = Svc().Create(_manager, SlipType.Xuat, m, 4, Today, taskId: taskId, receiverId: _tho.Id);
        Svc().Complete(_manager, slip.Id);
        Assert.Equal(320_000, MaterialCostOf(projectId), precision: 0);
        // Mô phỏng phiếu ngược cũ: nhập trả kho 4 tấm @ 80k, Hoàn thành, KHÔNG nối
        // ngược (không ghi ReversesSlipId — cột mới mặc định NULL).
        var now = DateTime.UtcNow.ToString("o");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO StockSlips (Code, Type, MaterialId, Quantity, SlipDate, Supplier, UnitPrice, Status, Note, CreatedById, CreatedAtUtc, CompletedAtUtc) " +
            $"VALUES ('NK-000002', 0, {m}, 4, '{Today:yyyy-MM-dd}', '', 80000, 1, 'Hoàn tác phiếu XK-000001 (cũ)', 1, '{now}', '{now}');");
        Assert.Equal(320_000, MaterialCostOf(projectId), precision: 0);
    }
}
