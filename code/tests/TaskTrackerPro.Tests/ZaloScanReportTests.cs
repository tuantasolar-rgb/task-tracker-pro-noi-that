// Lát T4 (việc 90, V2-14-2): Quét & Nhắc việc quá hạn + Soạn Báo Cáo Tiến Độ.
// Quét: chỉ việc CHƯA XONG có hạn < hôm nay (ngày thật của máy, không hardcode)
// thuộc công trình có nhóm IncludeInScan = Bật; mỗi việc quá hạn → 1 tin
// (Kind = Quét nhắc, State = Đã soạn) + 1 dòng ReminderLog. Báo cáo: sinh từ
// việc thật, tối đa 10 việc theo 5 bước rồi ngày tạo, % checklist từng việc.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class ZaloScanReportTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly ZaloService _zalo;
    private readonly User _admin;
    private readonly Project _projectA;
    private readonly Project _projectB;

    public ZaloScanReportTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v214-t4-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        _admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        _svc = new TaskService(_db, _admin);
        _zalo = new ZaloService(_db, _svc);
        _projectA = _svc.AddProject("Biệt thự Thảo Điền", "A.Minh", "Thảo Điền", null, null, "Quản lý");
        _projectB = _svc.AddProject("Căn hộ Quận 7", "B.Lan", "Quận 7", null, null, "Quản lý");
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    private WorkTask AddTask(Project p, string title, DateOnly due, Stage stage = Stage.LapDatGo,
        WorkTaskStatus? forceStatus = null, string[]? checklist = null)
    {
        var t = _svc.AddTask(title, p.Id, "Phòng khách", _admin.Id, due, null,
            Priority.Thuong, stage, "", null, checklist);
        if (forceStatus is not null) _svc.ForceStatus(t.Id, forceStatus.Value);
        return _svc.GetTask(t.Id)!;
    }

    [Fact]
    public void ScanOverdue_ComposesDraftsOnlyForIncludedGroups()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var gA = _zalo.CreateGroup(_projectA.Id, "Nhóm A", "A.Minh", "0900000001");
        var gB = _zalo.CreateGroup(_projectB.Id, "Nhóm B", "B.Lan", "0900000002");
        _zalo.SetIncludeInScan(gB.Id, false);
        var overdue = AddTask(_projectA, "Lắp tủ bếp", today.AddDays(-1));
        AddTask(_projectA, "Chưa quá hạn", today.AddDays(2));
        AddTask(_projectA, "Đã xong dù quá hạn", today.AddDays(-3), forceStatus: WorkTaskStatus.HoanThanh);
        AddTask(_projectB, "Quá hạn nhưng nhóm tắt quét", today.AddDays(-1));

        var result = _zalo.ScanOverdue();

        Assert.Equal(1, result.DraftsCreated);
        Assert.Equal(1, result.GroupsTouched);
        var messages = _zalo.ListMessages(gA.Id);
        Assert.Equal(2, messages.Count); // tin Hệ thống đầu tiên + 1 nháp nhắc
        var draft = messages[1];
        Assert.Equal(ZaloMessageKind.ScanReminder, draft.Kind);
        Assert.Equal(ZaloMessageState.Draft, draft.State);
        Assert.Equal(
            $"🔔 [NHẮC VIỆC] Công việc \"Lắp tủ bếp\" (Hạn: {today.AddDays(-1):dd/MM/yyyy}) đang ở trạng thái \"Mới\". Nhờ @{_admin.Name} cập nhật tiến độ ngay!",
            draft.Text);
        var logs = _zalo.ListRecentLogs(5);
        Assert.Single(logs);
        Assert.Equal(ReminderLogKind.ScanReminder, logs[0].Kind);
        Assert.Equal(gA.Id, logs[0].GroupId);
        Assert.Equal(draft.Id, logs[0].MessageId);
        Assert.Single(_zalo.ListMessages(gB.Id)); // nhóm tắt quét: chỉ tin Hệ thống
    }

    [Fact]
    public void ScanOverdue_NoOverdue_ReturnsZero()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var gA = _zalo.CreateGroup(_projectA.Id, "Nhóm A", "A.Minh", "0900000001");
        AddTask(_projectA, "Hạn hôm nay", today);
        AddTask(_projectA, "Hạn ngày mai", today.AddDays(1));

        var result = _zalo.ScanOverdue();

        Assert.Equal(0, result.DraftsCreated);
        Assert.Equal(0, result.GroupsTouched);
        Assert.Single(_zalo.ListMessages(gA.Id));
        Assert.Empty(_zalo.ListRecentLogs(5));
    }

    [Fact]
    public void ScanOverdue_DoesNotChangeTasks()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        _zalo.CreateGroup(_projectA.Id, "Nhóm A", "A.Minh", "0900000001");
        var t = AddTask(_projectA, "Lắp tủ bếp", today.AddDays(-1));
        var before = _svc.GetTask(t.Id)!;

        _zalo.ScanOverdue();

        var after = _svc.GetTask(t.Id)!;
        Assert.Equal(before.Status, after.Status);
        Assert.Equal(before.DueDate, after.DueDate);
    }

    [Fact]
    public void BuildProgressReport_OrdersByStageThenCreated()
    {
        _zalo.CreateGroup(_projectA.Id, "Nhóm A", "A.Minh", "0900000001");
        var today = DateOnly.FromDateTime(DateTime.Today);
        // Tạo ngược thứ tự bước để kiểm tra sắp xếp: Nghiệm thu trước, Đo đạc sau.
        AddTask(_projectA, "Nghiệm thu bàn giao", today.AddDays(5), Stage.NghiemThu, checklist: new[] { "Chụp ảnh Sau", "Khách xác nhận" });
        var lapDat = AddTask(_projectA, "Lắp tủ bếp", today.AddDays(3), Stage.LapDatGo, checklist: new[] { "Lắp theo bản vẽ", "Căn chỉnh" });
        _svc.SetChecklistDone(_svc.ListChecklist(lapDat.Id)[0].Id, true);
        AddTask(_projectA, "Đo kích thước", today.AddDays(1), Stage.KhaoSat);

        var report = _zalo.BuildProgressReport(_zalo.ListGroups()[0].Group.Id);

        var lines = report.Replace("\r", "").Split('\n');
        Assert.Equal("📊 [BÁO CÁO TIẾN ĐỘ]", lines[0]);
        Assert.Equal($"Công trình: {_projectA.Name}", lines[1]);
        Assert.Equal("• Đo kích thước: 0%", lines[2]);
        Assert.Equal("• Lắp tủ bếp: 50%", lines[3]);
        Assert.Equal("• Nghiệm thu bàn giao: 0%", lines[4]);
        Assert.Equal("Tiến độ trung bình: 17%", lines[5]);
    }

    [Fact]
    public void BuildProgressReport_MaxTenTasks()
    {
        var g = _zalo.CreateGroup(_projectA.Id, "Nhóm A", "A.Minh", "0900000001");
        var today = DateOnly.FromDateTime(DateTime.Today);
        for (var i = 1; i <= 12; i++)
            AddTask(_projectA, $"Việc {i:00}", today.AddDays(i), Stage.LapDatGo);

        var report = _zalo.BuildProgressReport(g.Id);

        Assert.Equal(10, report.Replace("\r", "").Split('\n').Count(l => l.StartsWith("• ")));
        Assert.DoesNotContain("Việc 11", report);
        Assert.DoesNotContain("Việc 12", report);
    }

    [Fact]
    public void BuildProgressReport_NoTasks_FallbackLine()
    {
        var g = _zalo.CreateGroup(_projectA.Id, "Nhóm A", "A.Minh", "0900000001");

        var report = _zalo.BuildProgressReport(g.Id);

        Assert.Contains("• Đang triển khai hồ sơ kỹ thuật & chuẩn bị vật tư xưởng.", report);
        Assert.Contains("Tiến độ trung bình: 0%", report);
    }

    [Fact]
    public void SaveProgressReport_SavesMessageAndLog()
    {
        var g = _zalo.CreateGroup(_projectA.Id, "Nhóm A", "A.Minh", "0900000001");
        var text = _zalo.BuildProgressReport(g.Id);
        var edited = text + "\nGhi chú thêm của quản lý.";

        var (message, log) = _zalo.SaveProgressReport(g.Id, edited);

        Assert.Equal(edited, message.Text);
        Assert.Equal(ZaloMessageKind.ProgressReport, message.Kind);
        Assert.Equal(ZaloMessageState.Draft, message.State);
        Assert.Equal(_admin.Name, message.Sender);
        Assert.Equal(ReminderLogKind.ProgressReport, log.Kind);
        Assert.Equal(g.Id, log.GroupId);
        Assert.Equal(message.Id, log.MessageId);
        Assert.Equal(2, _zalo.ListMessages(g.Id).Count);
    }

    [Fact]
    public void SaveProgressReport_EmptyTextThrows()
    {
        var g = _zalo.CreateGroup(_projectA.Id, "Nhóm A", "A.Minh", "0900000001");
        Assert.Throws<RuleException>(() => _zalo.SaveProgressReport(g.Id, "   "));
        Assert.Single(_zalo.ListMessages(g.Id));
    }
}
