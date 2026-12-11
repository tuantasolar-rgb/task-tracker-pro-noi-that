using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R3 — seam: AppState.Tasks.CurrentUser là MỘT nguồn thật duy nhất (kế hoạch 110 §1.3-A1).
// Test viết TRƯỚC code (đỏ): chưa có AppState/TaskState thì build fail.
// Mọi view/service chỉ đọc AppState.Tasks.CurrentUser; không tạo TaskService cục bộ
// mang trạng thái người dùng riêng (bài học CI lần 10 — fix10).
public sealed class R3AppStateTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;

    public R3AppStateTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        AppState.InitializeForTests(_db);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    [Fact]
    public void SingleSource_Initialize_CreatesTasks_Once()
    {
        var first = AppState.Tasks;
        Assert.NotNull(first);
        AppState.Initialize(_db);
        Assert.Same(first, AppState.Tasks);
    }

    [Fact]
    public void SingleSource_DefaultUser_IsQuanLy_Seeded()
    {
        Assert.Equal("Quản lý", AppState.Tasks!.CurrentUser.Name);
        Assert.Equal(Role.QuanLy, AppState.Tasks.CurrentUser.Role);
    }

    [Fact]
    public void SingleSource_SwitchUser_IsVisible_FromAppState()
    {
        var tho = new UserService(_db).Add(TestDbHelper.SeededManager(_db), "Anh Thợ", (long)Role.Tho);
        AppState.Tasks!.SwitchUser(tho.Id);
        Assert.Equal(Role.Tho, AppState.Tasks.CurrentUser.Role);
        Assert.Equal(tho.Id, AppState.Tasks.CurrentUser.Id);
        Assert.Equal("Anh Thợ", AppState.Tasks.CurrentUser.Name);
    }

    [Fact]
    public void SingleSource_SwitchUser_UnknownId_Throws()
    {
        Assert.Throws<RuleException>(() => AppState.Tasks!.SwitchUser(999999));
    }

    [Fact]
    public void SingleSource_ListUsers_SeesSeeded_AndAdded()
    {
        new UserService(_db).Add(TestDbHelper.SeededManager(_db), "Chị Sale", (long)Role.Sale);
        var names = AppState.Tasks!.ListUsers().Select(u => u.Name).ToList();
        Assert.Contains("Quản lý", names);
        Assert.Contains("Chị Sale", names);
    }
}
