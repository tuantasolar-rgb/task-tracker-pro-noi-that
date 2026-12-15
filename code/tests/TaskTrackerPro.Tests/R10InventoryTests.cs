using System.Globalization;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R10 — S8 Kho: tồn khả dụng + giá trị tồn + khối đề xuất mua hàng (PO gợi ý)
// (spec V2.1 §C-S8, §D3; quyết việc 103 (11)/(12)).
// Test viết TRƯỚC code (đỏ): service-level qua AppDb thật trên DB tạm (mẫu TestDbHelper).
public sealed class R10InventoryTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly TaskState _tasks;
    private readonly User _manager;
    private readonly User _tho;
    private readonly User _sale;
    private readonly User _giamSat;
    private readonly User _thuKho;

    public R10InventoryTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        _tasks = AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        var users = new UserService(_db);
        _tho = users.Add(_manager, "Anh Thợ R10", (long)Role.Tho);
        _sale = users.Add(_manager, "Anh Sale R10", (long)Role.Sale);
        _giamSat = users.Add(_manager, "Anh Giám sát R10", (long)Role.GiamSat);
        _thuKho = users.Add(_manager, "Anh Thủ kho R10", (long)Role.ThuKho);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static string N(double v) => v.ToString(CultureInfo.InvariantCulture);

    private long SeedMaterial(string code, double openingStock, double avgCost = 0,
        double warn = 0, double critical = 0)
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) " +
            $"VALUES ('{code}', 'Vật tư {code}', 'tấm', 0, {N(openingStock)}, {N(warn)}, {N(critical)}, {N(avgCost)}, '2026-12-15T00:00:00Z');");
        return TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM Materials WHERE Code = '{code}';");
    }

    private long SeedTask()
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Projects (Code, Name, Customer) VALUES ('DA-R10', 'Dự án R10', 'KH');");
        var projectId = TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Projects WHERE Code = 'DA-R10';");
        var now = DateTime.UtcNow.ToString("o");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, " +
            "SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc, LaborCost, SampleBatchId) " +
            $"VALUES ('TT-R10', 'Lắp tủ R10', '', {projectId}, 'Bếp', 1, {_manager.Id}, {_tho.Id}, " +
            $"NULL, 1, 0, NULL, '{Today:yyyy-MM-dd}', '{now}', '{now}', NULL, 0, NULL);");
        return TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Tasks WHERE Code = 'TT-R10';");
    }

    /// <summary>Seed 1 báo giá + 1 dòng BOM + (tùy chọn) 1 hợp đồng ở trạng thái cho trước.
    /// Trả về QuoteId. Mỗi lần gọi tạo Deal/Quote/Contract mới (Code duy nhất).</summary>
    private long SeedQuoteWithBom(long materialId, double netQty, double wastePercent,
        ContractStatus? contractStatus, string tag)
    {
        var now = DateTime.UtcNow.ToString("o");
        TestDbHelper.Exec(_db.Conn,
            $"INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) VALUES ('KH {tag}', 'DA {tag}', 0, '{now}', '{now}');");
        var dealId = TestDbHelper.ScalarLong(_db.Conn, "SELECT MAX(Id) FROM Deals;");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc) " +
            $"VALUES ('BG-{tag}', {dealId}, 'KH {tag}', 'DA {tag}', '{Today:yyyy-MM-dd}', 2, {_manager.Id}, '{now}', '{now}');");
        var quoteId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM Quotes WHERE Code = 'BG-{tag}';");
        TestDbHelper.Exec(_db.Conn,
            $"INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order]) VALUES ({quoteId}, 'Nhóm 1', 3, 0);");
        var groupId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT MAX(Id) FROM QuoteGroups WHERE QuoteId = {quoteId};");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], MaterialId) " +
            $"VALUES ({quoteId}, {groupId}, 'Hạng mục {tag}', 1, 'tấm', 100000, 0, 0, {materialId});");
        var itemId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT MAX(Id) FROM QuoteItems WHERE QuoteId = {quoteId};");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice) " +
            $"VALUES ({quoteId}, {itemId}, {materialId}, {N(netQty)}, {N(wastePercent)}, 'tấm', 100000);");
        if (contractStatus is not null)
        {
            TestDbHelper.Exec(_db.Conn,
                "INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
                $"VALUES ('HD-{tag}', {quoteId}, 'KH {tag}', 'DA {tag}', 1000000, {(int)contractStatus.Value}, {_manager.Id}, '{now}');");
        }

        return quoteId;
    }

    private StockService Svc() => new(_db);

    // ---------- Tồn khả dụng (K4) ----------

    [Fact]
    public void AvailableStock_NoReservation_EqualsCurrentStock()
    {
        var m = SeedMaterial("GO-R10A", 10);
        Assert.Equal(10, Svc().CurrentStock(m));
        Assert.Equal(10, Svc().AvailableStock(m));
    }

    [Fact]
    public void AvailableStock_PartialReservation_Subtracts()
    {
        var m = SeedMaterial("GO-R10B", 10);
        new ReservationService(_db).Create(_manager, m, 4, ReservationSource.BaoGia, 1);
        Assert.Equal(10, Svc().CurrentStock(m));
        Assert.Equal(6, Svc().AvailableStock(m));
    }

    [Fact]
    public void AvailableStock_OverReserved_GoesNegative()
    {
        var m = SeedMaterial("GO-R10C", 5);
        new ReservationService(_db).Create(_manager, m, 8, ReservationSource.HopDong, 1);
        Assert.Equal(-3, Svc().AvailableStock(m));
    }

    [Fact]
    public void ReservedQty_SumsAcrossSources()
    {
        var m = SeedMaterial("GO-R10D", 20);
        var reservations = new ReservationService(_db);
        reservations.Create(_manager, m, 3, ReservationSource.BaoGia, 1);
        reservations.Create(_manager, m, 7, ReservationSource.HopDong, 2);
        Assert.Equal(10, Svc().ReservedQty(m));
        Assert.Equal(10, Svc().AvailableStock(m));
    }

    [Fact]
    public void AvailableStock_UnknownMaterial_Throws()
    {
        Assert.Throws<RuleException>(() => Svc().AvailableStock(9999));
    }

    // ---------- Giá trị tồn + ẩn tài chính theo vai trò ----------

    [Fact]
    public void StockValue_EqualsStockTimesAvgCost()
    {
        var m = SeedMaterial("GO-R10E", 10, avgCost: 150_000);
        Assert.Equal(1_500_000, Svc().StockValue(m));
    }

    [Fact]
    public void CanSeeStockValue_ManagerAndStorekeeper_True_OthersFalse()
    {
        Assert.True(Svc().CanSeeStockValue(_manager));
        Assert.True(Svc().CanSeeStockValue(_thuKho));
        Assert.False(Svc().CanSeeStockValue(_sale));
        Assert.False(Svc().CanSeeStockValue(_giamSat));
        Assert.False(Svc().CanSeeStockValue(_tho));
    }

    [Fact]
    public void ListMaterialStock_HidesValueForUnauthorizedRole()
    {
        var m = SeedMaterial("GO-R10F", 4, avgCost: 100_000);
        var forManager = Svc().ListMaterialStock(_manager).Single(r => r.Material.Id == m);
        Assert.Equal(4, forManager.Stock);
        Assert.Equal(0, forManager.Reserved);
        Assert.Equal(4, forManager.Available);
        Assert.Equal(400_000, forManager.Value);
        var forTho = Svc().ListMaterialStock(_tho).Single(r => r.Material.Id == m);
        Assert.Null(forTho.Value);
        Assert.Equal(4, forTho.Available);
    }

    // ---------- Đề xuất mua hàng PO (K5 — chỉ gợi ý) ----------

    [Fact]
    public void PurchaseSuggestion_SignedContract_ShortageListed()
    {
        var m = SeedMaterial("GO-R10G", 5);
        SeedQuoteWithBom(m, netQty: 10, wastePercent: 0, ContractStatus.DaKy, "R10G");
        var suggestions = Svc().ListPurchaseSuggestions();
        var s = Assert.Single(suggestions);
        Assert.Equal(m, s.MaterialId);
        Assert.Equal("GO-R10G", s.Code);
        Assert.Equal(5, s.Available);
        Assert.Equal(10, s.Demand);
        Assert.Equal(5, s.Shortage);
    }

    [Fact]
    public void PurchaseSuggestion_EnoughStock_NotListed()
    {
        var m = SeedMaterial("GO-R10H", 20);
        SeedQuoteWithBom(m, netQty: 10, wastePercent: 0, ContractStatus.DaKy, "R10H");
        Assert.Empty(Svc().ListPurchaseSuggestions());
    }

    [Fact]
    public void PurchaseSuggestion_PartialShortage_Listed()
    {
        var m = SeedMaterial("GO-R10I", 8);
        SeedQuoteWithBom(m, netQty: 10, wastePercent: 0, ContractStatus.DaKy, "R10I");
        var s = Assert.Single(Svc().ListPurchaseSuggestions());
        Assert.Equal(2, s.Shortage);
        Assert.Equal(PurchaseNeed.ThieuMotPhan, Svc().NeedStatus(m));
    }

    [Fact]
    public void PurchaseSuggestion_DedupeByQuoteId()
    {
        // 1 báo giá có 2 dòng BOM cùng vật tư + 1 hợp đồng Đã ký: nhu cầu = tổng 2
        // dòng (5 + 7 = 12), KHÔNG nhân đôi theo số hợp đồng/dòng.
        var m = SeedMaterial("GO-R10J", 2);
        var quoteId = SeedQuoteWithBom(m, netQty: 5, wastePercent: 0, ContractStatus.DaKy, "R10J");
        var itemId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT MAX(Id) FROM QuoteItems WHERE QuoteId = {quoteId};");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice) " +
            $"VALUES ({quoteId}, {itemId}, {m}, 7, 0, 'tấm', 100000);");
        var s = Assert.Single(Svc().ListPurchaseSuggestions());
        Assert.Equal(12, s.Demand);
        Assert.Equal(10, s.Shortage);
    }

    [Fact]
    public void PurchaseSuggestion_UnsignedOrCancelledContract_Ignored()
    {
        var m = SeedMaterial("GO-R10K", 1);
        // Chưa ký / Hoàn tất thanh toán / Hủy đều KHÔNG tính nhu cầu (chỉ Đã ký).
        SeedQuoteWithBom(m, netQty: 10, wastePercent: 0, ContractStatus.ChuaKy, "R10K1");
        SeedQuoteWithBom(m, netQty: 10, wastePercent: 0, ContractStatus.HoanTatThanhToan, "R10K2");
        SeedQuoteWithBom(m, netQty: 10, wastePercent: 0, ContractStatus.Huy, "R10K3");
        Assert.Empty(Svc().ListPurchaseSuggestions());
        Assert.Equal(PurchaseNeed.Du, Svc().NeedStatus(m));
    }

    [Fact]
    public void PurchaseSuggestion_DemandUsesAvailableStock_NotOnHand()
    {
        // Tồn cuối 10 đủ nhu cầu 10, nhưng giữ chỗ 4 → khả dụng 6 < 10 → vẫn gợi ý, thiếu 4.
        var m = SeedMaterial("GO-R10L", 10);
        new ReservationService(_db).Create(_manager, m, 4, ReservationSource.BaoGia, 1);
        SeedQuoteWithBom(m, netQty: 10, wastePercent: 0, ContractStatus.DaKy, "R10L");
        var s = Assert.Single(Svc().ListPurchaseSuggestions());
        Assert.Equal(6, s.Available);
        Assert.Equal(4, s.Shortage);
    }

    [Fact]
    public void PurchaseSuggestion_LastSupplier_FromLatestCompletedNhap()
    {
        var m = SeedMaterial("GO-R10M", 0);
        var slip = Svc().Create(_manager, SlipType.Nhap, m, 2, Today, unitPrice: 50_000, supplier: "NCC R10M");
        Svc().Complete(_manager, slip.Id);
        SeedQuoteWithBom(m, netQty: 10, wastePercent: 0, ContractStatus.DaKy, "R10M");
        var s = Assert.Single(Svc().ListPurchaseSuggestions());
        Assert.Equal("NCC R10M", s.LastSupplier);
    }

    [Fact]
    public void NeedStatus_ThreeLevels()
    {
        var du = SeedMaterial("GO-R10N1", 20);
        var motPhan = SeedMaterial("GO-R10N2", 8);
        var hetHan = SeedMaterial("GO-R10N3", 0);
        SeedQuoteWithBom(du, netQty: 10, wastePercent: 0, ContractStatus.DaKy, "R10N1");
        SeedQuoteWithBom(motPhan, netQty: 10, wastePercent: 0, ContractStatus.DaKy, "R10N2");
        SeedQuoteWithBom(hetHan, netQty: 10, wastePercent: 0, ContractStatus.DaKy, "R10N3");
        Assert.Equal(PurchaseNeed.Du, Svc().NeedStatus(du));
        Assert.Equal(PurchaseNeed.ThieuMotPhan, Svc().NeedStatus(motPhan));
        Assert.Equal(PurchaseNeed.ThieuHan, Svc().NeedStatus(hetHan));
    }

    // ---------- Tồn âm tạm thời (quyết việc 103 (11)) ----------

    [Fact]
    public void NegativeStock_AfterCancelCompletedNhap_ShowsNegativeNotBlocked()
    {
        var m = SeedMaterial("GO-R10O", 10);
        var taskId = SeedTask();
        var inSlip = Svc().Create(_manager, SlipType.Nhap, m, 5, Today, unitPrice: 100_000, supplier: "NCC O");
        Svc().Complete(_manager, inSlip.Id);
        var outSlip = Svc().Create(_manager, SlipType.Xuat, m, 12, Today, taskId: taskId, receiverId: _tho.Id);
        Svc().Complete(_manager, outSlip.Id);
        Assert.Equal(3, Svc().CurrentStock(m));
        // Hủy phiếu nhập Hoàn thành khi tồn đã xuất bớt → tồn âm tạm thời, không chặn.
        Svc().Cancel(_manager, inSlip.Id);
        Assert.Equal(-2, Svc().CurrentStock(m));
        Assert.Equal(-2, Svc().AvailableStock(m));
    }

    // ---------- Xóa vật tư (xác nhận khi còn tồn — UI; service chặn khi đã dùng) ----------

    [Fact]
    public void DeleteMaterial_WithStockNoSlips_Deletes()
    {
        var m = SeedMaterial("GO-R10P", 5);
        Svc().DeleteMaterial(_manager, m);
        Assert.Null(Svc().GetMaterial(m));
    }

    [Fact]
    public void DeleteMaterial_WithReservation_Throws()
    {
        var m = SeedMaterial("GO-R10Q", 5);
        new ReservationService(_db).Create(_manager, m, 2, ReservationSource.BaoGia, 1);
        Assert.Throws<RuleException>(() => Svc().DeleteMaterial(_manager, m));
        Assert.NotNull(Svc().GetMaterial(m));
    }

    [Fact]
    public void DeleteMaterial_WithSlip_Throws()
    {
        var m = SeedMaterial("GO-R10R", 5);
        var slip = Svc().Create(_manager, SlipType.Nhap, m, 1, Today, unitPrice: 10_000);
        _ = slip;
        Assert.Throws<RuleException>(() => Svc().DeleteMaterial(_manager, m));
        Assert.NotNull(Svc().GetMaterial(m));
    }

    [Fact]
    public void DeleteMaterial_WithoutPermission_Throws()
    {
        var m = SeedMaterial("GO-R10S", 5);
        Assert.Throws<RuleException>(() => Svc().DeleteMaterial(_tho, m));
        Assert.NotNull(Svc().GetMaterial(m));
    }
}
