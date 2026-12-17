using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R3 — seam: Authorization (chặn quyền ở tầng service, kế hoạch 110 §1.3-A2) +
// FinanceVisibility (ẩn tài chính theo vai trò K7) + Navigation (sidebar + màn mở
// mặc định theo vai trò, Q7) + MarginFlag/AppSettings (tham số hóa A6).
// Test viết TRƯỚC code (đỏ).
public sealed class R3AuthorizationTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R3AuthorizationTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
    }

    public void Dispose()
    {
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private User AddUser(string name, Role role) =>
        new UserService(_db).Add(TestDbHelper.SeededManager(_db), name, (long)role);

    [Fact]
    public void HasPermission_QuanLy_HasAllKeys()
    {
        var manager = AddUser("QL", Role.QuanLy);
        foreach (var key in PermissionKeys.All)
            Assert.True(Authorization.HasPermission(_db, manager, key), key);
    }

    [Fact]
    public void HasPermission_Tho_HasNoKeys()
    {
        var tho = AddUser("Thợ", Role.Tho);
        foreach (var key in PermissionKeys.All)
            Assert.False(Authorization.HasPermission(_db, tho, key), key);
    }

    [Fact]
    public void HasPermission_Sale_QuoteAndZalo_NotFinance()
    {
        var sale = AddUser("Sale", Role.Sale);
        Assert.True(Authorization.HasPermission(_db, sale, PermissionKeys.QuoteCreate));
        Assert.True(Authorization.HasPermission(_db, sale, PermissionKeys.ZaloManage));
        Assert.False(Authorization.HasPermission(_db, sale, PermissionKeys.FinanceView));
        Assert.False(Authorization.HasPermission(_db, sale, PermissionKeys.MarginView));
        Assert.False(Authorization.HasPermission(_db, sale, PermissionKeys.InventoryCostView));
    }

    [Fact]
    public void HasPermission_ThuKho_Cost_NotMargin()
    {
        var kho = AddUser("Kho", Role.ThuKho);
        Assert.True(Authorization.HasPermission(_db, kho, PermissionKeys.InventoryCostView));
        Assert.True(Authorization.HasPermission(_db, kho, PermissionKeys.FinanceView));
        Assert.False(Authorization.HasPermission(_db, kho, PermissionKeys.MarginView));
        Assert.False(Authorization.HasPermission(_db, kho, PermissionKeys.QuoteCreate));
    }

    [Fact]
    public void HasPermission_GiamSat_InventoryOnly()
    {
        var gs = AddUser("GS", Role.GiamSat);
        Assert.True(Authorization.HasPermission(_db, gs, PermissionKeys.InventoryManage));
        Assert.False(Authorization.HasPermission(_db, gs, PermissionKeys.FinanceView));
        Assert.False(Authorization.HasPermission(_db, gs, PermissionKeys.QuoteView));
    }

    [Fact]
    public void RequirePermission_Tho_Zalo_ThrowsRuleException()
    {
        var tho = AddUser("Thợ", Role.Tho);
        var ex = Assert.Throws<RuleException>(() =>
            Authorization.RequirePermission(_db, tho, PermissionKeys.ZaloManage));
        Assert.Contains("Không có quyền", ex.Message);
    }

    [Fact]
    public void RequirePermission_QuanLy_Passes()
    {
        var manager = AddUser("QL", Role.QuanLy);
        Authorization.RequirePermission(_db, manager, PermissionKeys.ZaloManage);
    }

    [Fact]
    public void HasPermission_CustomRole_Follows_S6_Permissions()
    {
        var role = new RoleService(_db).AddRole(TestDbHelper.SeededManager(_db), "Kế toán", new[] { PermissionKeys.FinanceView });
        var user = new UserService(_db).Add(TestDbHelper.SeededManager(_db), "KT", role.Id);
        var u = new User { Id = user.Id, Name = user.Name, Role = Role.Tho, RoleId = role.Id };
        Assert.True(Authorization.HasPermission(_db, u, PermissionKeys.FinanceView));
        Assert.False(Authorization.HasPermission(_db, u, PermissionKeys.MarginView));
    }
}

public sealed class R3FinanceVisibilityTests
{
    [Fact]
    public void ForRole_QuanLy_Sees_All()
    {
        var v = FinanceVisibility.ForRole(Role.QuanLy);
        Assert.True(v.Revenue);
        Assert.True(v.Cost);
        Assert.True(v.Margin);
    }

    [Fact]
    public void ForRole_Sale_RevenueOnly()
    {
        var v = FinanceVisibility.ForRole(Role.Sale);
        Assert.True(v.Revenue);
        Assert.False(v.Cost);
        Assert.False(v.Margin);
    }

    [Fact]
    public void ForRole_ThuKho_Cost_NotMargin()
    {
        var v = FinanceVisibility.ForRole(Role.ThuKho);
        Assert.True(v.Revenue);
        Assert.True(v.Cost);
        Assert.False(v.Margin);
    }

    [Fact]
    public void ForRole_GiamSat_And_Tho_SeeNothing()
    {
        foreach (var role in new[] { Role.GiamSat, Role.Tho })
        {
            var v = FinanceVisibility.ForRole(role);
            Assert.False(v.Revenue);
            Assert.False(v.Cost);
            Assert.False(v.Margin);
        }
    }

    [Fact]
    public void Pure_QuoteView_GivesRevenue_NotCostOrMargin()
    {
        var keys = new HashSet<string> { PermissionKeys.QuoteView };
        Assert.True(FinanceVisibility.CanSeeRevenue(keys));
        Assert.False(FinanceVisibility.CanSeeCost(keys));
        Assert.False(FinanceVisibility.CanSeeMargin(keys));
    }
}

public sealed class R3NavigationTests
{
    [Fact]
    public void DefaultScreen_PerRole_Q7()
    {
        Assert.Equal(Navigation.Dashboard, Navigation.DefaultScreenFor(Role.QuanLy));
        Assert.Equal(Navigation.Dashboard, Navigation.DefaultScreenFor(Role.GiamSat));
        Assert.Equal(Navigation.Today, Navigation.DefaultScreenFor(Role.Tho));
        Assert.Equal(Navigation.Quotes, Navigation.DefaultScreenFor(Role.Sale));
        Assert.Equal(Navigation.Inventory, Navigation.DefaultScreenFor(Role.ThuKho));
    }

    [Fact]
    public void Sidebar_Groups_InOrder_Finance_Between_Sales_And_Zalo()
    {
        var groups = Navigation.Groups.Select(g => g.Title).ToList();
        Assert.Equal(new[] { "Công việc", "Kho", "Bán hàng", "Tài chính", "Zalo", "Hệ thống" }, groups);
    }

    [Fact]
    public void Sidebar_QuanLy_Sees_All13_Incl_Finance()
    {
        var items = Navigation.VisibleItems(Role.QuanLy);
        Assert.Equal(13, items.Count);
        Assert.Contains(items, i => i.ScreenId == Navigation.Finance);
    }

    [Fact]
    public void Sidebar_Tho_Sees9_Hides_Quote_Contract_Finance_Zalo()
    {
        var items = Navigation.VisibleItems(Role.Tho);
        Assert.Equal(9, items.Count);
        Assert.DoesNotContain(items, i => i.ScreenId == Navigation.Quotes);
        Assert.DoesNotContain(items, i => i.ScreenId == Navigation.Contracts);
        Assert.DoesNotContain(items, i => i.ScreenId == Navigation.Finance);
        Assert.DoesNotContain(items, i => i.ScreenId == Navigation.Zalo);
    }

    // E-S17 (SPEC-N12, phương án a — quyết Giám đốc): Sale mở S17 chỉ xem doanh thu
    // (ẩn giá vốn/Lãi-Lỗ/biên ở FinanceView + service) nên sidebar phải hiện mục
    // "Tài chính" với Sale — điều kiện finance.view HOẶC quote.view, đúng công
    // thức FinanceVisibility.CanSeeRevenue. Giám sát/Thợ (không có cả 2 key)
    // vẫn bị chặn ở GetReport + sidebar vẫn ẩn (test dưới).
    [Fact]
    public void Sidebar_Sale_Sees13_Incl_Finance_RevenueOnly()
    {
        var items = Navigation.VisibleItems(Role.Sale);
        Assert.Equal(13, items.Count);
        Assert.Contains(items, i => i.ScreenId == Navigation.Finance);
        Assert.Contains(items, i => i.ScreenId == Navigation.Quotes);
        Assert.Contains(items, i => i.ScreenId == Navigation.Contracts);
    }

    [Fact]
    public void Sidebar_Finance_Visible_WithEitherKey_Hidden_WithoutBoth()
    {
        Assert.Contains(Navigation.VisibleItems(new HashSet<string> { PermissionKeys.FinanceView }),
            i => i.ScreenId == Navigation.Finance);
        Assert.Contains(Navigation.VisibleItems(new HashSet<string> { PermissionKeys.QuoteView }),
            i => i.ScreenId == Navigation.Finance);
        Assert.DoesNotContain(Navigation.VisibleItems(new HashSet<string> { PermissionKeys.InventoryManage }),
            i => i.ScreenId == Navigation.Finance);
        Assert.DoesNotContain(Navigation.VisibleItems(new HashSet<string>()),
            i => i.ScreenId == Navigation.Finance);
    }

    [Fact]
    public void Sidebar_ThuKho_Sees10_Incl_Finance()
    {
        var items = Navigation.VisibleItems(Role.ThuKho);
        Assert.Equal(10, items.Count);
        Assert.Contains(items, i => i.ScreenId == Navigation.Finance);
        Assert.Contains(items, i => i.ScreenId == Navigation.Inventory);
        Assert.DoesNotContain(items, i => i.ScreenId == Navigation.Quotes);
    }

    [Fact]
    public void Sidebar_GiamSat_Sees9_Hides_Finance()
    {
        var items = Navigation.VisibleItems(Role.GiamSat);
        Assert.Equal(9, items.Count);
        Assert.DoesNotContain(items, i => i.ScreenId == Navigation.Finance);
    }
}

public sealed class R3ParametersTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R3ParametersTests()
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
    public void MarginFlag_Uses_Settings_NotHardcoded()
    {
        var s = _db.LoadSettings();
        Assert.Equal("Bình thường", MarginFlag.ForMargin(25, s));
        Assert.Equal("Bình thường", MarginFlag.ForMargin(22, s));
        Assert.Equal("Vàng", MarginFlag.ForMargin(21.99, s));
        Assert.Equal("Vàng", MarginFlag.ForMargin(10, s));
        Assert.Equal("Đỏ", MarginFlag.ForMargin(9.99, s));
    }

    [Fact]
    public void MarginFlag_CustomThresholds_MoveBoundary()
    {
        var s = _db.LoadSettings();
        s.MarginWarnPercent = 30;
        s.MarginRedPercent = 20;
        Assert.Equal("Vàng", MarginFlag.ForMargin(25, s));
        Assert.Equal("Đỏ", MarginFlag.ForMargin(15, s));
    }

    [Fact]
    public void AppSettings_VatAndWarranty_Defaults()
    {
        var s = _db.LoadSettings();
        Assert.Equal(10, s.DefaultVatPercent);
        Assert.Equal(24, s.WarrantyMonthsStructure);
        Assert.Equal(12, s.WarrantyMonthsAccessory);
    }

    [Fact]
    public void AppSettings_VatAndWarranty_RoundTrip()
    {
        var s = _db.LoadSettings();
        s.DefaultVatPercent = 8;
        s.WarrantyMonthsStructure = 36;
        _db.SaveSettings(s);
        var back = _db.LoadSettings();
        Assert.Equal(8, back.DefaultVatPercent);
        Assert.Equal(36, back.WarrantyMonthsStructure);
        Assert.Equal(12, back.WarrantyMonthsAccessory);
    }

    [Fact]
    public void WarrantyEndDate_FromAcceptance()
    {
        var s = _db.LoadSettings();
        var acceptance = new DateOnly(2026, 1, 15);
        Assert.Equal(new DateOnly(2028, 1, 15), s.WarrantyEndDate(acceptance, structure: true));
        Assert.Equal(new DateOnly(2027, 1, 15), s.WarrantyEndDate(acceptance, structure: false));
    }
}

// Vòng sửa F-A2 (11/12/2026, đợt 1) — test SERVICE-LEVEL cho A2 (đánh giá §2.4):
// Thợ gọi TRỰC TIẾP service (không qua UI) phải bị chặn bằng RuleException;
// Quản lý gọi thì qua. Đây là test mà đợt 1 đang thiếu (test cũ chỉ gọi guard trực tiếp).
public sealed class R3ServiceGuardTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R3ServiceGuardTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
    }

    public void Dispose()
    {
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private User Manager() => TestDbHelper.SeededManager(_db);

    private User AddUser(string name, Role role) =>
        new UserService(_db).Add(Manager(), name, (long)role);

    private void SeedMaterial()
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

    [Fact]
    public void RoleService_AddRole_Tho_Throws()
    {
        var tho = AddUser("Thợ", Role.Tho);
        var ex = Assert.Throws<RuleException>(() =>
            new RoleService(_db).AddRole(tho, "Kế toán", Array.Empty<string>()));
        Assert.Contains("Không có quyền", ex.Message);
    }

    [Fact]
    public void RoleService_AddRole_QuanLy_Passes()
    {
        var added = new RoleService(_db).AddRole(Manager(), "Kế toán", new[] { PermissionKeys.FinanceView });
        Assert.True(added.Id > 4);
        Assert.Equal(new[] { PermissionKeys.FinanceView }, new RoleService(_db).ListPermissions(added.Id));
    }

    [Fact]
    public void RoleService_RenameDelete_Tho_Throws()
    {
        var tho = AddUser("Thợ", Role.Tho);
        var ex1 = Assert.Throws<RuleException>(() => new RoleService(_db).RenameRole(tho, 2, "Thợ chính"));
        Assert.Contains("Không có quyền", ex1.Message);
        var added = new RoleService(_db).AddRole(Manager(), "Kế toán", Array.Empty<string>());
        var ex2 = Assert.Throws<RuleException>(() => new RoleService(_db).DeleteRole(tho, added.Id));
        Assert.Contains("Không có quyền", ex2.Message);
        Assert.Equal(6, new RoleService(_db).ListRoles().Count);
    }

    [Fact]
    public void RoleService_RenameDelete_QuanLy_Passes()
    {
        var svc = new RoleService(_db);
        svc.RenameRole(Manager(), 2, "Thợ chính");
        Assert.Equal("Thợ chính", svc.ListRoles()[2].Name);
        var added = svc.AddRole(Manager(), "Kế toán", Array.Empty<string>());
        svc.DeleteRole(Manager(), added.Id);
        Assert.Equal(5, svc.ListRoles().Count);
    }

    [Fact]
    public void UserService_Add_Tho_Throws()
    {
        var tho = AddUser("Thợ", Role.Tho);
        var ex = Assert.Throws<RuleException>(() => new UserService(_db).Add(tho, "Người mới", 2));
        Assert.Contains("Không có quyền", ex.Message);
        // Không thêm được ai mới: vẫn chỉ có Quản lý seed + Thợ actor.
        Assert.Equal(2, new UserService(_db).List().Count);
    }

    [Fact]
    public void UserService_Add_QuanLy_Passes()
    {
        var added = new UserService(_db).Add(Manager(), "Anh Thợ", 2);
        Assert.Equal(Role.Tho, added.Role);
        Assert.Equal(2, new UserService(_db).List().Count);
    }

    [Fact]
    public void SupplierService_AddUpdateDelete_Tho_Throws()
    {
        var tho = AddUser("Thợ", Role.Tho);
        var svc = new SupplierService(_db);
        var ex1 = Assert.Throws<RuleException>(() => svc.Add(tho, "NCC A", "", ""));
        Assert.Contains("Không có quyền", ex1.Message);
        var s = svc.Add(Manager(), "NCC A", "", "");
        var ex2 = Assert.Throws<RuleException>(() => svc.Update(tho, s.Id, "NCC B", "", ""));
        Assert.Contains("Không có quyền", ex2.Message);
        var ex3 = Assert.Throws<RuleException>(() => svc.Delete(tho, s.Id));
        Assert.Contains("Không có quyền", ex3.Message);
        Assert.Single(svc.List());
    }

    [Fact]
    public void SupplierService_AddUpdateDelete_QuanLy_Passes()
    {
        var svc = new SupplierService(_db);
        var s = svc.Add(Manager(), "NCC A", "", "");
        svc.Update(Manager(), s.Id, "NCC A", "0909", "");
        Assert.Equal("0909", svc.List()[0].Phone);
        svc.Delete(Manager(), s.Id);
        Assert.Empty(svc.List());
    }

    [Fact]
    public void ContractTemplate_Update_Tho_Throws()
    {
        var tho = AddUser("Thợ", Role.Tho);
        var def = new ContractTemplateService(_db).GetDefault()!;
        var ex = Assert.Throws<RuleException>(() =>
            new ContractTemplateService(_db).Update(tho, def.Id, def.Name, "Nội dung sửa lén."));
        Assert.Contains("Không có quyền", ex.Message);
        Assert.NotEqual("Nội dung sửa lén.", new ContractTemplateService(_db).GetDefault()!.BodyText);
    }

    [Fact]
    public void ContractTemplate_Update_QuanLy_Passes()
    {
        var svc = new ContractTemplateService(_db);
        var def = svc.GetDefault()!;
        svc.Update(Manager(), def.Id, def.Name, "Nội dung đã sửa.");
        Assert.Equal("Nội dung đã sửa.", svc.GetDefault()!.BodyText);
    }

    [Fact]
    public void Reservation_CreateRelease_Tho_Throws()
    {
        SeedMaterial();
        var tho = AddUser("Thợ", Role.Tho);
        var svc = new ReservationService(_db);
        var ex = Assert.Throws<RuleException>(() => svc.Create(tho, 1, 5, ReservationSource.BaoGia, 7));
        Assert.Contains("Không có quyền", ex.Message);
        Assert.Empty(svc.ListBySource(ReservationSource.BaoGia, 7));
    }

    [Fact]
    public void Reservation_CreateRelease_QuanLy_Passes()
    {
        SeedMaterial();
        var svc = new ReservationService(_db);
        var r = svc.Create(Manager(), 1, 5, ReservationSource.BaoGia, 7);
        Assert.True(r.Id > 0);
        Assert.Single(svc.ListBySource(ReservationSource.BaoGia, 7));
        svc.ReleaseBySource(Manager(), ReservationSource.BaoGia, 7);
        Assert.Empty(svc.ListBySource(ReservationSource.BaoGia, 7));
    }

    [Fact]
    public void ChangeOrder_Create_Tho_Throws()
    {
        var c1 = SeedContract();
        var tho = AddUser("Thợ", Role.Tho);
        var ex = Assert.Throws<RuleException>(() =>
            new ChangeOrderService(_db).Create(tho, c1, "Thêm tủ", 1000000, 10));
        Assert.Contains("Không có quyền", ex.Message);
        Assert.Empty(new ChangeOrderService(_db).ListByContract(c1));
    }

    [Fact]
    public void ChangeOrder_Create_QuanLy_Passes()
    {
        var c1 = SeedContract();
        var o = new ChangeOrderService(_db).Create(Manager(), c1, "Thêm tủ", 1000000, 10);
        Assert.Equal("PL-000001", o.Code);
    }

    [Fact]
    public void SettingsService_Save_Tho_Throws()
    {
        var tho = AddUser("Thợ", Role.Tho);
        var svc = new SettingsService(_db);
        var s = _db.LoadSettings();
        var ex1 = Assert.Throws<RuleException>(() => svc.SaveSettings(tho, s));
        Assert.Contains("Không có quyền", ex1.Message);
        var ex2 = Assert.Throws<RuleException>(() =>
            svc.SetSetting(tho, PaymentScheduleSettings.SettingsKey, "[]"));
        Assert.Contains("Không có quyền", ex2.Message);
    }

    [Fact]
    public void SettingsService_Save_QuanLy_Passes()
    {
        var svc = new SettingsService(_db);
        var s = _db.LoadSettings();
        s.MarginWarnPercent = 25;
        s.MarginRedPercent = 15;
        svc.SaveSettings(Manager(), s);
        var back = _db.LoadSettings();
        Assert.Equal(25, back.MarginWarnPercent);
        Assert.Equal(15, back.MarginRedPercent);
        svc.SetSetting(Manager(), PaymentScheduleSettings.SettingsKey, "[]");
        Assert.Equal("[]", _db.GetSetting(PaymentScheduleSettings.SettingsKey, ""));
    }

    [Fact]
    public void Sale_CanCreateChangeOrder_NotAddRole()
    {
        // Phân biệt theo KEY, không theo vai trò cứng: Sale có changeorder.create
        // nhưng không có settings.manage.
        var sale = AddUser("Sale", Role.Sale);
        var c1 = SeedContract();
        var o = new ChangeOrderService(_db).Create(sale, c1, "Thêm tủ", 1000000, 10);
        Assert.Equal("PL-000001", o.Code);
        var ex = Assert.Throws<RuleException>(() =>
            new RoleService(_db).AddRole(sale, "Kế toán", Array.Empty<string>()));
        Assert.Contains("Không có quyền", ex.Message);
    }

    [Fact]
    public void ThuKho_CanCreateReservation()
    {
        // Thủ kho có inventory.manage mặc định → tạo giữ chỗ được.
        SeedMaterial();
        var kho = AddUser("Kho", Role.ThuKho);
        var r = new ReservationService(_db).Create(kho, 1, 5, ReservationSource.BaoGia, 7);
        Assert.True(r.Id > 0);
    }
}
