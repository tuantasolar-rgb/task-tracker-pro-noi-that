// Sửa sau code-review, vòng việc 98 — C-1 (CHẶN) + N-2.
// Test viết ĐỎ trước, code cho xanh sau (theo luồng mattpocock).
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class V215T13ReviewFixesTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly User _admin;
    private readonly User _worker;
    private readonly User _otherWorker;
    private readonly Project _project;

    public V215T13ReviewFixesTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v215-t13-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        _admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        _svc = new TaskService(_db, _admin);
        _worker = _svc.AddUser("Thợ An", Role.Tho);
        _otherWorker = _svc.AddUser("Thợ Bình", Role.Tho);
        _project = _svc.AddProject("Nhà mẫu", "Khách A", "Hà Nội", null, null, "Quản lý");
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    private WorkTask AddTaskForWorker(params string[] steps) =>
        _svc.AddTask("Lắp tủ bếp", _project.Id, "Phòng khách", _worker.Id,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(5), null,
            Priority.Thuong, Stage.LapDatGo, "", null, steps);

    // ---------- C-1: SetChecklistWeight thiếu guard quyền ----------

    [Fact]
    public void SetChecklistWeight_BlockedForUnrelatedWorker()
    {
        var task = AddTaskForWorker("Đo kích thước", "Cắt gỗ");
        var item = _svc.ListChecklist(task.Id)[0];
        _svc.CurrentUser = _otherWorker; // không phải người làm / người giao / quản lý
        Assert.Throws<RuleException>(() => _svc.SetChecklistWeight(item.Id, 3));
        Assert.Equal(1, _svc.ListChecklist(task.Id)[0].Weight); // trọng số không đổi
    }

    [Fact]
    public void SetChecklistWeight_AllowedForAssignee()
    {
        var task = AddTaskForWorker("Đo kích thước");
        var item = _svc.ListChecklist(task.Id)[0];
        _svc.CurrentUser = _worker; // người làm việc này
        _svc.SetChecklistWeight(item.Id, 4);
        Assert.Equal(4, _svc.ListChecklist(task.Id)[0].Weight);
    }

    [Fact]
    public void SetChecklistWeight_AllowedForManager()
    {
        var task = AddTaskForWorker("Đo kích thước");
        var item = _svc.ListChecklist(task.Id)[0];
        _svc.CurrentUser = _admin; // quản lý
        _svc.SetChecklistWeight(item.Id, 5);
        Assert.Equal(5, _svc.ListChecklist(task.Id)[0].Weight);
    }

    [Fact]
    public void SetChecklistWeight_MissingItemStillThrows()
    {
        Assert.Throws<RuleException>(() => _svc.SetChecklistWeight(999999, 3));
    }

    // ---------- N-2: NotificationEngine.Run() nuốt lỗi từng quy tắc ----------

    [Fact]
    public void NotificationEngine_OneRuleFails_OthersStillRunAndErrorRecorded()
    {
        // R1 có việc quá hạn thật → phải tạo thông báo dù R4 lỗi.
        _svc.AddTask("Việc quá hạn", _project.Id, "Phòng khách", _worker.Id,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-2), null,
            Priority.Thuong, Stage.LapDatGo, "", null, null);
        // R5 tắt: vừa sao lưu xong.
        var s = _svc.Settings;
        s.LastBackupAtUtc = DateTime.UtcNow;
        _svc.SaveSettings(s);
        var inv = new InventoryService(_db, _svc);
        var bom = new BomService(_db, _svc, inv);
        var quotes = new QuoteService(_db, _svc, inv, bom);
        var notes = new NotificationService(_db);
        var engine = new NotificationEngine(_svc, quotes, inv, notes);
        // Làm R4 lỗi riêng: xóa bảng Materials (R1/R2/R3/R5 không chạm bảng này).
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "DROP TABLE Materials;";
            cmd.ExecuteNonQuery();
        }
        var created = engine.Run();
        Assert.True(created >= 1); // R1 đã tạo cho người được giao + quản lý
        Assert.Single(engine.LastErrors);
        Assert.Contains("R4", engine.LastErrors[0]);
        Assert.NotEmpty(notes.ListUnread(_worker.Id)); // thông báo R1 tới tay thợ
    }
}
