using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R1 — seam: public API của các service Core (Supplier/ContractTemplate/Reservation/ChangeOrder).
// Test viết TRƯỚC code (đỏ): chỉ CRUD tối thiểu, không logic trừ tồn / vòng đời giữ chỗ.
public sealed class R1ServicesTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R1ServicesTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
    }

    public void Dispose()
    {
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private void SeedMaterialAndUser()
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc) " +
            "VALUES ('GO-001', 'Gỗ sồi', 'tấm', 0, 0, 0, 0, '2026-12-09T00:00:00Z');");
    }

    private long SeedContract()
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
            "VALUES ('A', 'CT', 0, '2026-12-09T00:00:00Z', '2026-12-09T00:00:00Z');");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, CreatedById, CreatedAtUtc, UpdatedAtUtc) " +
            "VALUES ('BG-000001', 1, 'A', 'CT', '2026-12-09', 1, '2026-12-09T00:00:00Z', '2026-12-09T00:00:00Z');");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
            "VALUES ('HD-000001', 1, 'A', 'CT', 1000000, 0, 1, '2026-12-09T00:00:00Z');");
        return TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Contracts WHERE Code = 'HD-000001';");
    }

    private User Manager() => TestDbHelper.SeededManager(_db);

    [Fact]
    public void Supplier_AddListUpdate_Works()
    {
        var svc = new SupplierService(_db);
        var s1 = svc.Add(Manager(), "NCC Gỗ An Phát", "0901 234 567", "Gỗ sồi, MDF");
        var s2 = svc.Add(Manager(), "NCC Sơn", "", "");
        Assert.True(s1.Id > 0);
        Assert.True(s2.Id > s1.Id);
        var list = svc.List();
        Assert.Equal(2, list.Count);
        Assert.Equal("NCC Gỗ An Phát", list[0].Name);
        svc.Update(Manager(), s1.Id, "NCC Gỗ An Phát", "0909 999 999", "Gỗ sồi");
        Assert.Equal("0909 999 999", svc.List()[0].Phone);
    }

    [Fact]
    public void Supplier_AddDuplicateName_Throws()
    {
        var svc = new SupplierService(_db);
        svc.Add(Manager(), "NCC Gỗ", "", "");
        Assert.Throws<RuleException>(() => svc.Add(Manager(), "NCC Gỗ", "", ""));
        Assert.Throws<RuleException>(() => svc.Add(Manager(), "  ", "", ""));
    }

    [Fact]
    public void Supplier_DeleteBlocked_WhenSlipReferencesName()
    {
        SeedMaterialAndUser();
        var svc = new SupplierService(_db);
        var s = svc.Add(Manager(), "NCC A", "", "");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO StockSlips (Code, Type, MaterialId, Quantity, SlipDate, Supplier, Note, CreatedById, CreatedAtUtc) " +
            "VALUES ('NK-000001', 0, 1, 10, '2026-12-09', 'NCC A', '', 1, '2026-12-09T00:00:00Z');");
        Assert.Throws<RuleException>(() => svc.Delete(Manager(), s.Id));
        TestDbHelper.Exec(_db.Conn, "DELETE FROM StockSlips WHERE Code = 'NK-000001';");
        svc.Delete(Manager(), s.Id);
        Assert.Empty(svc.List());
    }

    [Fact]
    public void ContractTemplate_ListGetDefaultUpdate_Works()
    {
        var svc = new ContractTemplateService(_db);
        var list = svc.List();
        Assert.Single(list);
        var def = svc.GetDefault();
        Assert.NotNull(def);
        Assert.Equal(list[0].Id, def!.Id);
        svc.Update(Manager(), def.Id, "Mẫu hợp đồng chuẩn", "Nội dung đã sửa tay.");
        Assert.Equal("Nội dung đã sửa tay.", svc.GetDefault()!.BodyText);
        Assert.Single(svc.List());
    }

    [Fact]
    public void Reservation_CreateListRelease_Works()
    {
        SeedMaterialAndUser();
        var svc = new ReservationService(_db);
        var r1 = svc.Create(Manager(), 1, 11, ReservationSource.BaoGia, 7);
        var r2 = svc.Create(Manager(), 1, 2, ReservationSource.BaoGia, 7);
        Assert.True(r1.Id > 0);
        Assert.True(r2.Id > r1.Id);
        var list = svc.ListBySource(ReservationSource.BaoGia, 7);
        Assert.Equal(2, list.Count);
        Assert.Equal(11, list[0].Qty);
        Assert.Empty(svc.ListBySource(ReservationSource.HopDong, 7));
        svc.ReleaseBySource(Manager(), ReservationSource.BaoGia, 7);
        Assert.Empty(svc.ListBySource(ReservationSource.BaoGia, 7));
    }

    [Fact]
    public void Reservation_Create_InvalidInput_Throws()
    {
        SeedMaterialAndUser();
        var svc = new ReservationService(_db);
        Assert.Throws<RuleException>(() => svc.Create(Manager(), 999, 1, ReservationSource.BaoGia, 1));
        Assert.Throws<RuleException>(() => svc.Create(Manager(), 1, 0, ReservationSource.BaoGia, 1));
        Assert.Throws<RuleException>(() => svc.Create(Manager(), 1, -5, ReservationSource.BaoGia, 1));
    }

    [Fact]
    public void ChangeOrder_Create_GeneratesGlobalSequence_NotPerContract()
    {
        var c1 = SeedContract();
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, CreatedById, CreatedAtUtc, UpdatedAtUtc) " +
            "VALUES ('BG-000002', 1, 'A', 'CT2', '2026-12-09', 1, '2026-12-09T00:00:00Z', '2026-12-09T00:00:00Z');");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
            "VALUES ('HD-000002', 2, 'A', 'CT2', 2000000, 0, 1, '2026-12-09T00:00:00Z');");
        var c2 = TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM Contracts WHERE Code = 'HD-000002';");
        var svc = new ChangeOrderService(_db);
        var o1 = svc.Create(Manager(), c1, "Thêm tủ giày", 5000000, 10);
        var o2 = svc.Create(Manager(), c1, "Đổi tay nắm", -200000, 10);
        var o3 = svc.Create(Manager(), c2, "Thêm kệ TV", 3000000, 8);
        Assert.Equal("PL-000001", o1.Code);
        Assert.Equal("PL-000002", o2.Code);
        // Dãy toàn cục — không khởi động lại theo từng hợp đồng.
        Assert.Equal("PL-000003", o3.Code);
        Assert.Equal(ChangeOrderStatus.Nhap, o1.Status);
        Assert.Equal(2, svc.ListByContract(c1).Count);
        Assert.Single(svc.ListByContract(c2));
    }

    [Fact]
    public void ChangeOrder_Create_InvalidContract_Throws()
    {
        var svc = new ChangeOrderService(_db);
        Assert.Throws<RuleException>(() => svc.Create(Manager(), 999, "X", 1000, 10));
    }
}
