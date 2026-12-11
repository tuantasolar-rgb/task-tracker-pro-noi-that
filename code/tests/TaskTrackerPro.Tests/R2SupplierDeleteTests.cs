using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R2 — seam: SupplierService.Delete (S6: [Xóa] chỉ khi chưa có phiếu tham chiếu;
// có thì báo "Không xóa được vì còn N phiếu tham chiếu"). Test viết TRƯỚC code (đỏ).
public sealed class R2SupplierDeleteTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R2SupplierDeleteTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
    }

    public void Dispose()
    {
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private void SeedMaterial()
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc) " +
            "VALUES ('GO-001', 'Gỗ sồi', 'tấm', 0, 0, 0, 0, '2026-12-09T00:00:00Z');");
    }

    private void SeedSlip(string code, string supplier)
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO StockSlips (Code, Type, MaterialId, Quantity, SlipDate, Supplier, Note, CreatedById, CreatedAtUtc) " +
            $"VALUES ('{code}', 0, 1, 10, '2026-12-09', '{supplier}', '', 1, '2026-12-09T00:00:00Z');");
    }

    private User Manager() => TestDbHelper.SeededManager(_db);

    [Fact]
    public void Delete_Blocked_Message_Contains_ReferenceCount()
    {
        SeedMaterial();
        var svc = new SupplierService(_db);
        var s = svc.Add(Manager(), "NCC A", "", "");
        SeedSlip("NK-000001", "NCC A");
        SeedSlip("NK-000002", "NCC A");
        var ex = Assert.Throws<RuleException>(() => svc.Delete(Manager(), s.Id));
        Assert.Equal("Không xóa được vì còn 2 phiếu tham chiếu.", ex.Message);
        Assert.Single(svc.List());
    }

    [Fact]
    public void Delete_Allowed_WhenNoReference()
    {
        SeedMaterial();
        var svc = new SupplierService(_db);
        var s = svc.Add(Manager(), "NCC A", "", "");
        SeedSlip("NK-000001", "NCC Khác");
        svc.Delete(Manager(), s.Id);
        Assert.Empty(svc.List());
    }
}
