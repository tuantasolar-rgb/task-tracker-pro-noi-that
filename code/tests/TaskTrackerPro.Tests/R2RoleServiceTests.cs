using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R2 — seam: public API RoleService (danh sách vai trò S6, đọc từ bảng Roles — không hard-code).
// Test viết TRƯỚC code (đỏ): thêm vai trò thứ 6 rồi đọc lại được 6; chặn xóa có người gán.
public sealed class R2RoleServiceTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R2RoleServiceTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
    }

    public void Dispose()
    {
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private void InsertUser(string name, int role, long? roleId)
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Users (Name, Role, RoleId, IsActive) VALUES ('" + name + "', " + role + ", " +
            (roleId is null ? "NULL" : roleId.Value.ToString()) + ", 1);");
    }

    private User Manager() => TestDbHelper.SeededManager(_db);

    [Fact]
    public void ListRoles_Seeded_HasFiveBuiltIn_WithNamesAndCounts()
    {
        var svc = new RoleService(_db);
        var roles = svc.ListRoles();
        Assert.Equal(5, roles.Count);
        Assert.Equal("Quản lý", roles[0].Name);
        Assert.Equal("Giám sát", roles[1].Name);
        Assert.Equal("Thợ", roles[2].Name);
        Assert.Equal("Sale", roles[3].Name);
        Assert.Equal("Thủ kho", roles[4].Name);
        Assert.All(roles, r => Assert.True(r.IsBuiltIn));
        // Người dùng mặc định "Quản lý" seed sẵn (RoleId = 0).
        Assert.Equal(1, roles[0].UserCount);
        Assert.Equal(0, roles[2].UserCount);
    }

    [Fact]
    public void AddRole_SixthRole_ReadBackWithPermissions()
    {
        var svc = new RoleService(_db);
        var added = svc.AddRole(Manager(), "Kế toán", new[] { PermissionKeys.FinanceView, PermissionKeys.MarginView });
        Assert.True(added.Id > 4);
        Assert.False(added.IsBuiltIn);
        var roles = svc.ListRoles();
        Assert.Equal(6, roles.Count);
        Assert.Equal("Kế toán", roles[5].Name);
        Assert.Equal(0, roles[5].UserCount);
        Assert.Equal(new[] { PermissionKeys.FinanceView, PermissionKeys.MarginView }, svc.ListPermissions(added.Id));
    }

    [Fact]
    public void AddRole_DuplicateOrEmpty_Throws()
    {
        var svc = new RoleService(_db);
        Assert.Throws<RuleException>(() => svc.AddRole(Manager(), "  ", Array.Empty<string>()));
        Assert.Throws<RuleException>(() => svc.AddRole(Manager(), "Thợ", Array.Empty<string>()));
        Assert.Throws<RuleException>(() => svc.AddRole(Manager(), "thợ", Array.Empty<string>()));
    }

    [Fact]
    public void AddRole_UnknownPermissionKey_Throws()
    {
        var svc = new RoleService(_db);
        Assert.Throws<RuleException>(() => svc.AddRole(Manager(), "Mới", new[] { "khong.co.quyen.nay" }));
    }

    [Fact]
    public void RenameRole_BuiltIn_RenamesOnlyName()
    {
        var svc = new RoleService(_db);
        svc.RenameRole(Manager(), 2, "Thợ chính");
        var roles = svc.ListRoles();
        Assert.Equal("Thợ chính", roles[2].Name);
        Assert.True(roles[2].IsBuiltIn);
        // Quyền mặc định của Thợ vẫn trống sau khi đổi tên.
        Assert.Empty(svc.ListPermissions(2));
    }

    [Fact]
    public void RenameRole_Duplicate_Throws()
    {
        var svc = new RoleService(_db);
        Assert.Throws<RuleException>(() => svc.RenameRole(Manager(), 2, "Sale"));
        Assert.Throws<RuleException>(() => svc.RenameRole(Manager(), 99, "Mới"));
    }

    [Fact]
    public void DeleteRole_BuiltIn_Blocked()
    {
        var svc = new RoleService(_db);
        Assert.Throws<RuleException>(() => svc.DeleteRole(Manager(), 0));
        Assert.Throws<RuleException>(() => svc.DeleteRole(Manager(), 4));
        Assert.Equal(5, svc.ListRoles().Count);
    }

    [Fact]
    public void DeleteRole_WithUsers_Blocked()
    {
        var svc = new RoleService(_db);
        var added = svc.AddRole(Manager(), "Kế toán", Array.Empty<string>());
        InsertUser("Chị Kế toán", 2, added.Id);
        var ex = Assert.Throws<RuleException>(() => svc.DeleteRole(Manager(), added.Id));
        Assert.Contains("1 người", ex.Message);
        Assert.Equal(6, svc.ListRoles().Count);
    }

    [Fact]
    public void DeleteRole_FreeCustomRole_Works()
    {
        var svc = new RoleService(_db);
        var added = svc.AddRole(Manager(), "Kế toán", new[] { PermissionKeys.FinanceView });
        svc.DeleteRole(Manager(), added.Id);
        Assert.Equal(5, svc.ListRoles().Count);
        Assert.Throws<RuleException>(() => svc.ListPermissions(added.Id));
    }

    [Fact]
    public void SetPermissions_ReplacesGrantedSet()
    {
        var svc = new RoleService(_db);
        svc.SetPermissions(Manager(), 1, new[] { PermissionKeys.QuoteView, PermissionKeys.FinanceView });
        Assert.Equal(
            new[] { PermissionKeys.QuoteView, PermissionKeys.FinanceView },
            svc.ListPermissions(1));
        svc.SetPermissions(Manager(), 1, Array.Empty<string>());
        Assert.Empty(svc.ListPermissions(1));
    }
}
