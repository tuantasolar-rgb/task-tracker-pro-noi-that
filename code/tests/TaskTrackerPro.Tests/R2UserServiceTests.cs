using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R2 — seam: public API UserService (hàng "Thêm người" S6: dropdown vai trò đọc từ Roles,
// gán vào vai trò tự thêm ghi Users.RoleId). Test viết TRƯỚC code (đỏ).
public sealed class R2UserServiceTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R2UserServiceTests()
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

    [Fact]
    public void List_Seeded_HasDefaultManager()
    {
        var svc = new UserService(_db);
        var users = svc.List();
        Assert.Single(users);
        Assert.Equal("Quản lý", users[0].Name);
        Assert.Equal("Quản lý", users[0].RoleName);
        Assert.True(users[0].IsActive);
    }

    [Fact]
    public void Add_ToBuiltInRole_WritesRoleAndRoleId()
    {
        var svc = new UserService(_db);
        var added = svc.Add(Manager(), "Anh Thợ", 2);
        Assert.True(added.Id > 0);
        Assert.Equal(Role.Tho, added.Role);
        Assert.Equal(2, added.RoleId);
        var listed = svc.List().First(u => u.Id == added.Id);
        Assert.Equal("Thợ", listed.RoleName);
    }

    [Fact]
    public void Add_ToCustomRole_WritesRoleId()
    {
        var roles = new RoleService(_db);
        var custom = roles.AddRole(Manager(), "Kế toán", Array.Empty<string>());
        var svc = new UserService(_db);
        var added = svc.Add(Manager(), "Chị Kế toán", custom.Id);
        Assert.Equal(custom.Id, added.RoleId);
        var listed = svc.List().First(u => u.Id == added.Id);
        Assert.Equal("Kế toán", listed.RoleName);
    }

    [Fact]
    public void Add_EmptyName_OrUnknownRole_Throws()
    {
        var svc = new UserService(_db);
        Assert.Throws<RuleException>(() => svc.Add(Manager(), "  ", 2));
        Assert.Throws<RuleException>(() => svc.Add(Manager(), "Người mới", 99));
    }
}
