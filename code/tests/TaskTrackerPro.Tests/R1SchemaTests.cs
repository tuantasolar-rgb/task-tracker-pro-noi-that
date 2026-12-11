using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R1 — seam: public API của TaskTrackerPro.Core (AppDb + Models).
// Test viết TRƯỚC code (đỏ): schema mới phải đủ bảng/cột + seed đúng ngay từ CreateSchema().
public sealed class R1SchemaTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R1SchemaTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
    }

    public void Dispose()
    {
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    [Fact]
    public void FreshDb_HasAllNewTables()
    {
        var conn = _db.Conn;
        Assert.True(TestDbHelper.TableExists(conn, "Reservations"));
        Assert.True(TestDbHelper.TableExists(conn, "ChangeOrders"));
        Assert.True(TestDbHelper.TableExists(conn, "Suppliers"));
        Assert.True(TestDbHelper.TableExists(conn, "ContractTemplates"));
        Assert.True(TestDbHelper.TableExists(conn, "Roles"));
        Assert.True(TestDbHelper.TableExists(conn, "RolePermissions"));
    }

    [Fact]
    public void FreshDb_PaymentInstallments_HasNewColumns_AndKeepsOldNames()
    {
        var cols = TestDbHelper.Columns(_db.Conn, "PaymentInstallments");
        Assert.Contains("Percent", cols);
        Assert.Contains("Milestone", cols);
        Assert.Contains("QuoteId", cols);
        Assert.Contains("Order", cols);
        Assert.Contains("PaidAtUtc", cols);
        Assert.Contains("Amount", cols);
        Assert.Contains("ContractId", cols);
        var defs = TestDbHelper.ColumnDefs(_db.Conn, "PaymentInstallments");
        // ContractId NULL được (đợt của báo giá chưa có hợp đồng) — khác DB cũ NOT NULL.
        Assert.False(defs["ContractId"].NotNull);
        Assert.False(defs["QuoteId"].NotNull);
    }

    [Fact]
    public void FreshDb_Materials_HasAvgCost_DefaultZero()
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc) " +
            "VALUES ('GO-001', 'Gỗ sồi', 'tấm', 0, 0, 0, 0, '2026-12-09T00:00:00Z');");
        var avg = TestDbHelper.ScalarDouble(_db.Conn, "SELECT AvgCost FROM Materials WHERE Code = 'GO-001';");
        Assert.Equal(0, avg);
    }

    [Fact]
    public void FreshDb_StockSlips_StatusDefaultsToHoanThanh_AndUnitCostNullable()
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Users (Name, Role, IsActive) VALUES ('Quản lý', 0, 1);");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc) " +
            "VALUES ('GO-001', 'Gỗ sồi', 'tấm', 0, 0, 0, 0, '2026-12-09T00:00:00Z');");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO StockSlips (Code, Type, MaterialId, Quantity, SlipDate, Supplier, Note, CreatedById, CreatedAtUtc) " +
            "VALUES ('NK-000001', 0, 1, 10, '2026-12-09', '', '', 1, '2026-12-09T00:00:00Z');");
        var status = TestDbHelper.ScalarLong(_db.Conn, "SELECT Status FROM StockSlips WHERE Code = 'NK-000001';");
        Assert.Equal((long)SlipStatus.HoanThanh, status);
        var unitCost = TestDbHelper.ScalarDouble(_db.Conn, "SELECT UnitCost FROM StockSlips WHERE Code = 'NK-000001';");
        Assert.Null(unitCost);
        var cols = TestDbHelper.Columns(_db.Conn, "StockSlips");
        Assert.Contains("QuoteId", cols);
    }

    [Fact]
    public void FreshDb_QuoteItems_VatRateDefaultsTo10_AndMaterialIdNullable()
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Users (Name, Role, IsActive) VALUES ('Quản lý', 0, 1);");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
            "VALUES ('A', 'CT', 0, '2026-12-09T00:00:00Z', '2026-12-09T00:00:00Z');");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, CreatedById, CreatedAtUtc, UpdatedAtUtc) " +
            "VALUES ('BG-000001', 1, 'A', 'CT', '2026-12-09', 1, '2026-12-09T00:00:00Z', '2026-12-09T00:00:00Z');");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order]) VALUES (1, 'Tủ bếp', 3, 0);");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order]) " +
            "VALUES (1, 1, 'Tủ bếp trên', 1, 'cái', 1000000, 0, 0);");
        var vat = TestDbHelper.ScalarDouble(_db.Conn, "SELECT VatRate FROM QuoteItems WHERE Id = 1;");
        Assert.Equal(10, vat);
        var mat = TestDbHelper.ScalarDouble(_db.Conn, "SELECT MaterialId FROM QuoteItems WHERE Id = 1;");
        Assert.Null(mat);
    }

    [Fact]
    public void FreshDb_Tasks_HasLaborCost_DefaultZero()
    {
        var cols = TestDbHelper.Columns(_db.Conn, "Tasks");
        Assert.Contains("LaborCost", cols);
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Users (Name, Role, IsActive) VALUES ('Quản lý', 0, 1);");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Projects (Code, Name, Customer) VALUES ('DA-000001', 'CT', 'A');");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Tasks (Code, Title, ProjectId, Location, AssignerId, AssigneeId, DueDate, CreatedAtUtc, UpdatedAtUtc) " +
            "VALUES ('TT-000001', 'Đo đạc', 1, 'Bếp', 1, 1, '2026-12-20', '2026-12-09T00:00:00Z', '2026-12-09T00:00:00Z');");
        var labor = TestDbHelper.ScalarDouble(_db.Conn, "SELECT LaborCost FROM Tasks WHERE Code = 'TT-000001';");
        Assert.Equal(0, labor);
    }

    [Fact]
    public void FreshDb_ChecklistItems_HasWeight_DefaultOne()
    {
        var cols = TestDbHelper.Columns(_db.Conn, "ChecklistItems");
        Assert.Contains("Weight", cols);
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Users (Name, Role, IsActive) VALUES ('Quản lý', 0, 1);");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Projects (Code, Name, Customer) VALUES ('DA-000001', 'CT', 'A');");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Tasks (Code, Title, ProjectId, Location, AssignerId, AssigneeId, DueDate, CreatedAtUtc, UpdatedAtUtc) " +
            "VALUES ('TT-000001', 'Đo đạc', 1, 'Bếp', 1, 1, '2026-12-20', '2026-12-09T00:00:00Z', '2026-12-09T00:00:00Z');");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO ChecklistItems (TaskId, Title, [Order]) VALUES (1, 'Đo chiều dài', 0);");
        var weight = TestDbHelper.ScalarLong(_db.Conn, "SELECT Weight FROM ChecklistItems WHERE Id = 1;");
        Assert.Equal(1, weight);
    }

    [Fact]
    public void FreshDb_Users_HasRoleId_Nullable()
    {
        var defs = TestDbHelper.ColumnDefs(_db.Conn, "Users");
        Assert.Contains("RoleId", defs.Keys);
        Assert.False(defs["RoleId"].NotNull);
    }

    [Fact]
    public void FreshDb_Roles_SeededFive_BuiltIn()
    {
        var count = TestDbHelper.ScalarLong(_db.Conn, "SELECT COUNT(*) FROM Roles;");
        Assert.Equal(5, count);
        Assert.Equal("Quản lý", TestDbHelper.ScalarString(_db.Conn, "SELECT Name FROM Roles WHERE Id = 0;"));
        Assert.Equal("Giám sát", TestDbHelper.ScalarString(_db.Conn, "SELECT Name FROM Roles WHERE Id = 1;"));
        Assert.Equal("Thợ", TestDbHelper.ScalarString(_db.Conn, "SELECT Name FROM Roles WHERE Id = 2;"));
        Assert.Equal("Sale", TestDbHelper.ScalarString(_db.Conn, "SELECT Name FROM Roles WHERE Id = 3;"));
        Assert.Equal("Thủ kho", TestDbHelper.ScalarString(_db.Conn, "SELECT Name FROM Roles WHERE Id = 4;"));
        // Enum Role khớp Id bảng Roles.
        Assert.Equal(3, (int)Role.Sale);
        Assert.Equal(4, (int)Role.ThuKho);
        Assert.Equal("Sale", RoleNames.NameOf(Role.Sale));
        Assert.Equal("Thủ kho", RoleNames.NameOf(Role.ThuKho));
    }

    [Fact]
    public void FreshDb_RolePermissions_SeededPerSpecB2()
    {
        var conn = _db.Conn;
        // Quản lý: tất cả 12 key (vòng sửa F-A2 thêm settings.manage).
        var ql = TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 0 AND Granted = 1;");
        Assert.Equal(12, ql);
        // Sale: lập báo giá / chốt hợp đồng / tạo phụ lục / quản lý nhóm Zalo; không BOM/tài chính.
        Assert.Equal(1, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 3 AND PermissionKey = 'quote.create' AND Granted = 1;"));
        Assert.Equal(1, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 3 AND PermissionKey = 'contract.create' AND Granted = 1;"));
        Assert.Equal(1, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 3 AND PermissionKey = 'changeorder.create' AND Granted = 1;"));
        Assert.Equal(1, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 3 AND PermissionKey = 'zalo.manage' AND Granted = 1;"));
        Assert.Equal(0, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 3 AND PermissionKey = 'bom.view' AND Granted = 1;"));
        Assert.Equal(0, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 3 AND PermissionKey = 'finance.view' AND Granted = 1;"));
        // Thủ kho: quản lý kho / xem giá nhập / xem gợi ý PO (finance.view) — không xem biên.
        Assert.Equal(1, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 4 AND PermissionKey = 'inventory.manage' AND Granted = 1;"));
        Assert.Equal(1, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 4 AND PermissionKey = 'inventory.cost.view' AND Granted = 1;"));
        Assert.Equal(1, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 4 AND PermissionKey = 'finance.view' AND Granted = 1;"));
        Assert.Equal(0, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 4 AND PermissionKey = 'margin.view' AND Granted = 1;"));
        // Giám sát: quản lý kho, không xem tài chính/giá vốn/biên.
        Assert.Equal(1, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 1 AND PermissionKey = 'inventory.manage' AND Granted = 1;"));
        Assert.Equal(0, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 1 AND PermissionKey = 'finance.view' AND Granted = 1;"));
        Assert.Equal(0, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 1 AND PermissionKey = 'inventory.cost.view' AND Granted = 1;"));
        // Thợ: không key nào.
        Assert.Equal(0, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM RolePermissions WHERE RoleId = 2;"));
    }

    [Fact]
    public void FreshDb_ContractTemplate_SeededStandard_FullText()
    {
        var svc = new ContractTemplateService(_db);
        var def = svc.GetDefault();
        Assert.NotNull(def);
        Assert.Equal(ContractTemplateDefaults.StandardName, def!.Name);
        Assert.Equal(ContractTemplateDefaults.Standard, def.BodyText);
        Assert.Contains("Điều 7. Điều khoản chung", def.BodyText);
        Assert.Contains("{Lịch thanh toán}", def.BodyText);
        Assert.Contains("{Tổng bằng chữ}", def.BodyText);
        Assert.DoesNotContain("đặt cọc 50%", def.BodyText);
    }

    [Fact]
    public void FreshDb_ReminderTemplates_SeededFiveNew()
    {
        var count = TestDbHelper.ScalarLong(_db.Conn, "SELECT COUNT(*) FROM ReminderTemplates WHERE IsDefault = 1;");
        Assert.Equal(5, count);
        Assert.Equal(1, TestDbHelper.ScalarLong(_db.Conn,
            "SELECT COUNT(*) FROM ReminderTemplates WHERE Name = '📄 Gửi tóm tắt hợp đồng';"));
        Assert.Equal(1, TestDbHelper.ScalarLong(_db.Conn,
            "SELECT COUNT(*) FROM ReminderTemplates WHERE Name = '📋 Báo cáo tiến độ cuối ngày';"));
        var text3 = TestDbHelper.ScalarString(_db.Conn,
            "SELECT Text FROM ReminderTemplates WHERE Name = '💰 Nhắc thanh toán theo tiến độ';");
        Assert.Contains("{Số đợt}", text3);
        Assert.DoesNotContain("đợt 2", text3!);
        Assert.DoesNotContain("100%", text3);
    }

    [Fact]
    public void FreshDb_UserVersion_IsSchemaVersion()
    {
        Assert.Equal(AppDb.SchemaVersion, TestDbHelper.UserVersion(_db.Conn));
        Assert.Equal(3, AppDb.SchemaVersion);
    }

    [Fact]
    public void FreshDb_SecondOpen_DoesNotDuplicateSeeds()
    {
        _db.Dispose();
        using var db2 = new AppDb(_path);
        Assert.Equal(5, TestDbHelper.ScalarLong(db2.Conn, "SELECT COUNT(*) FROM Roles;"));
        Assert.Equal(5, TestDbHelper.ScalarLong(db2.Conn, "SELECT COUNT(*) FROM ReminderTemplates WHERE IsDefault = 1;"));
        Assert.Equal(1, TestDbHelper.ScalarLong(db2.Conn, "SELECT COUNT(*) FROM ContractTemplates WHERE IsDefault = 1;"));
        Assert.Equal(3, TestDbHelper.UserVersion(db2.Conn));
    }

    [Fact]
    public void FreshDb_DefaultUser_SeededOnce()
    {
        Assert.Equal(1, TestDbHelper.ScalarLong(_db.Conn, "SELECT COUNT(*) FROM Users;"));
        Assert.Equal("Quản lý", TestDbHelper.ScalarString(_db.Conn, "SELECT Name FROM Users WHERE Id = 1;"));
    }
}
