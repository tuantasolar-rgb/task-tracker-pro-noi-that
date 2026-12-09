// Lát T1 (việc 90, V2-14): CRUD cơ bản của ZaloService — nhóm / thành viên /
// tin nhắn / mẫu / nhật ký. Hành vi sâu (dùng mẫu, quét, báo cáo, KPI)
// thuộc T3/T4/T6, không kiểm ở đây.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class ZaloServiceTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly ZaloService _zalo;
    private readonly Project _project;

    public ZaloServiceTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v214-t1svc-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        var admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        var svc = new TaskService(_db, admin);
        _zalo = new ZaloService(_db, svc);
        _project = svc.AddProject("Biệt thự Thảo Điền", "A.Minh", "Thảo Điền", null, null, "Quản lý");
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    [Fact]
    public void CreateGroup_HasOneCustomerMemberAndFirstSystemMessage()
    {
        var g = _zalo.CreateGroup(_project.Id, "[CT-2026] Biệt thự Thảo Điền - A.Minh", "A.Minh", "0900000001");
        Assert.True(g.Id > 0);
        Assert.True(g.IncludeInScan); // mặc định Bật
        Assert.Equal(_project.Id, g.ProjectId);

        var members = _zalo.ListMembers(g.Id);
        Assert.Single(members);
        Assert.Equal("A.Minh", members[0].Name);
        Assert.Equal(ZaloMemberRole.Customer, members[0].Role);
        Assert.Equal("0900000001", members[0].Phone);

        var messages = _zalo.ListMessages(g.Id);
        Assert.Single(messages);
        Assert.Equal(ZaloMessageKind.System, messages[0].Kind);
        Assert.Equal("🎉 Nhóm [CT-2026] Biệt thự Thảo Điền - A.Minh đã được tạo. Soạn tin nhắn ở đây rồi tự gửi bằng Zalo của mình.", messages[0].Text);
    }

    [Fact]
    public void Members_AddAndRemove()
    {
        var g = _zalo.CreateGroup(_project.Id, "Nhóm A", "A.Minh", "0900000001");
        var m = _zalo.AddMember(g.Id, "KTS Lan", ZaloMemberRole.Designer3D, "0900000002");
        Assert.Equal(2, _zalo.ListMembers(g.Id).Count);
        _zalo.RemoveMember(m.Id);
        Assert.Single(_zalo.ListMembers(g.Id));
    }

    [Fact]
    public void Messages_ComposeDraftThenMarkSent()
    {
        var g = _zalo.CreateGroup(_project.Id, "Nhóm A", "A.Minh", "0900000001");
        var msg = _zalo.ComposeMessage(g.Id, "Quản lý Dự án", "Chào cả nhóm.", ZaloMessageKind.Manual);
        Assert.Equal(ZaloMessageState.Draft, msg.State);
        Assert.Equal(ZaloMessageKind.Manual, msg.Kind);
        _zalo.MarkMessageSent(msg.Id);
        Assert.Equal(ZaloMessageState.Sent, _zalo.ListMessages(g.Id).First(m => m.Id == msg.Id).State);
    }

    [Fact]
    public void Templates_AddUpdateDeleteAndRestoreOnlyMissing()
    {
        Assert.Equal(3, _zalo.ListTemplates().Count);
        var t = _zalo.AddTemplate("Mẫu riêng", "Nội dung riêng");
        Assert.False(t.IsDefault);
        Assert.Equal(4, _zalo.ListTemplates().Count);
        _zalo.UpdateTemplate(t.Id, "Mẫu riêng (sửa)", "Nội dung mới");
        Assert.Equal("Mẫu riêng (sửa)", _zalo.ListTemplates().First(x => x.Id == t.Id).Name);
        _zalo.DeleteTemplate(t.Id);
        Assert.Equal(3, _zalo.ListTemplates().Count);

        // Xóa 1 mẫu mặc định rồi khôi phục: chỉ mẫu thiếu được đưa lại, mẫu còn lại giữ nguyên.
        var first = _zalo.ListTemplates()[0];
        _zalo.DeleteTemplate(first.Id);
        Assert.Equal(2, _zalo.ListTemplates().Count);
        _zalo.RestoreDefaultTemplates();
        var restored = _zalo.ListTemplates();
        Assert.Equal(3, restored.Count);
        Assert.Contains(restored, x => x.Name == first.Name);
    }

    [Fact]
    public void Logs_WriteTruncatesSummaryToFirstLineMax80Chars()
    {
        var g = _zalo.CreateGroup(_project.Id, "Nhóm A", "A.Minh", "0900000001");
        var msg = _zalo.ComposeMessage(g.Id, "Quản lý Dự án", "Dòng một rất dài " + new string('x', 100) + "\nDòng hai.", ZaloMessageKind.Manual);
        var log = _zalo.WriteLog(g.Id, ReminderLogKind.Template, null, msg.Id, msg.Text);
        Assert.True(log.Summary.Length <= 80);
        Assert.DoesNotContain("\n", log.Summary);
        Assert.StartsWith("Dòng một rất dài ", log.Summary);
        var recent = _zalo.ListRecentLogs(5);
        Assert.Single(recent);
        Assert.Equal(log.Id, recent[0].Id);
    }
}
