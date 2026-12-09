// Lát T3 (việc 90, V2-14-3): dùng mẫu nhắc 1 chạm — bấm mẫu soạn ngay 1 tin
// vào khung chat (Kind = Mẫu nhắc, State = Đã soạn, Sender = tên mẫu) + 1 dòng
// ReminderLog. Không hộp xác nhận, không ô sửa; nội dung mẫu là chữ cố định.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class ZaloTemplateUseTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly ZaloService _zalo;
    private readonly Project _project;

    public ZaloTemplateUseTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v214-t3-" + Guid.NewGuid().ToString("N")[..8]);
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
    public void UseTemplate_ComposesMessageAndLog()
    {
        var g = _zalo.CreateGroup(_project.Id, "Nhóm A", "A.Minh", "0900000001");
        var template = _zalo.ListTemplates()[0];
        var (message, log) = _zalo.UseTemplate(g.Id, template.Id);
        Assert.Equal(template.Text, message.Text);
        Assert.Equal(ZaloMessageKind.Template, message.Kind);
        Assert.Equal(ZaloMessageState.Draft, message.State);
        Assert.Equal(template.Name, message.Sender);
        Assert.Equal(ReminderLogKind.Template, log.Kind);
        Assert.Equal(template.Id, log.TemplateId);
        Assert.Equal(message.Id, log.MessageId);
        Assert.Equal(g.Id, log.GroupId);
        // Tin mẫu hiện trong khung chat, sau tin Hệ thống đầu tiên.
        var messages = _zalo.ListMessages(g.Id);
        Assert.Equal(2, messages.Count);
        Assert.Equal(template.Text, messages[1].Text);
        Assert.Single(_zalo.ListRecentLogs(5));
    }

    [Fact]
    public void UseTemplate_UnknownTemplateThrows()
    {
        var g = _zalo.CreateGroup(_project.Id, "Nhóm A", "A.Minh", "0900000001");
        Assert.Throws<RuleException>(() => _zalo.UseTemplate(g.Id, 999999));
        Assert.Single(_zalo.ListMessages(g.Id)); // không soạn tin nào thêm
    }

    [Fact]
    public void UseTemplate_UserTemplateWorksLikeDefault()
    {
        var g = _zalo.CreateGroup(_project.Id, "Nhóm A", "A.Minh", "0900000001");
        var custom = _zalo.AddTemplate("Mẫu riêng", "Nội dung riêng, không placeholder.");
        var (message, log) = _zalo.UseTemplate(g.Id, custom.Id);
        Assert.Equal("Nội dung riêng, không placeholder.", message.Text);
        Assert.Equal("Mẫu riêng", message.Sender);
        Assert.Equal(custom.Id, log.TemplateId);
    }
}
