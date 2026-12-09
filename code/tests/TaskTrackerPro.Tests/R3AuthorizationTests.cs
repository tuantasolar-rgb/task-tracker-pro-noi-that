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
        new UserService(_db).Add(name, (long)role);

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
        var role = new RoleService(_db).AddRole("Kế toán", new[] { PermissionKeys.FinanceView });
        var user = new UserService(_db).Add("KT", role.Id);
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

    [Fact]
    public void Sidebar_Sale_Sees12_Hides_Finance_Only()
    {
        var items = Navigation.VisibleItems(Role.Sale);
        Assert.Equal(12, items.Count);
        Assert.DoesNotContain(items, i => i.ScreenId == Navigation.Finance);
        Assert.Contains(items, i => i.ScreenId == Navigation.Quotes);
        Assert.Contains(items, i => i.ScreenId == Navigation.Contracts);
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
