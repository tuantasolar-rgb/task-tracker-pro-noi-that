// V2-15 T8 (việc 98): engine nhắc tự động R1–R5 (§D1) + chống trùng 1/ngày.
// Test viết ĐỎ trước, code cho xanh sau.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class V215T8NotificationEngineTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly InventoryService _inv;
    private readonly BomService _bom;
    private readonly QuoteService _quotes;
    private readonly NotificationService _notes;
    private readonly NotificationEngine _engine;
    private readonly User _admin;
    private readonly User _worker;
    private readonly Project _project;

    public V215T8NotificationEngineTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v215-t8-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        _admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        _svc = new TaskService(_db, _admin);
        _worker = _svc.AddUser("Thợ An", Role.Tho);
        _inv = new InventoryService(_db, _svc);
        _bom = new BomService(_db, _svc, _inv);
        _quotes = new QuoteService(_db, _svc, _inv, _bom);
        _notes = new NotificationService(_db);
        _engine = new NotificationEngine(_svc, _quotes, _inv, _notes);
        _project = _svc.AddProject("Nhà mẫu", "Khách A", "Hà Nội", null, null, "Quản lý");
        // R5 mặc định TẮT trong các test R1–R4 (LastBackupAtUtc = vừa sao lưu xong)
        // để số đếm chỉ phản ánh đúng quy tắc đang kiểm.
        SetLastBackup(DateTime.UtcNow);
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    private void SetLastBackup(DateTime? at)
    {
        var s = _svc.Settings;
        s.LastBackupAtUtc = at;
        _svc.SaveSettings(s);
    }

    private void SetUpdatedAtUtc(long taskId, DateTime at)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Tasks SET UpdatedAtUtc = $u WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$u", at.ToString("o"));
        cmd.Parameters.AddWithValue("$id", taskId);
        cmd.ExecuteNonQuery();
    }

    private void SetQuoteDate(long quoteId, DateOnly date)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Quotes SET QuoteDate = $d WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$d", date.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$id", quoteId);
        cmd.ExecuteNonQuery();
    }

    private WorkTask AddTask(string title, DateOnly due, long assigneeId, WorkTaskStatus? forceStatus = null)
    {
        var t = _svc.AddTask(title, _project.Id, "Phòng khách", assigneeId,
            due, null, Priority.Thuong, Stage.LapDatGo, "", null, null);
        if (forceStatus is not null) _svc.ForceStatus(t.Id, forceStatus.Value);
        return _svc.GetTask(t.Id)!;
    }

    private Quote AddSentQuote(DateOnly quoteDate)
    {
        var q = _quotes.CreateQuote("Khách B", "0900000001", "Hà Nội", "Tủ bếp nhà B");
        var g = _quotes.AddGroup(q.Id, "Tủ bếp");
        _quotes.AddItem(q.Id, g.Id, "Tủ bếp gỗ", 1, "bộ", 10_000_000, QuoteItemType.VatLieu);
        _quotes.SendQuote(q.Id);
        SetQuoteDate(q.Id, quoteDate);
        return _quotes.GetQuote(q.Id)!;
    }

    private int CountKind(NotificationKind kind, long userId) =>
        _notes.ListRecent(userId, 100).Count(n => n.Kind == kind);

    // ---------- R1: việc quá hạn ----------

    [Fact]
    public void R1_OverdueTask_NotifiesAssigneeAndManager()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var t = AddTask("Lắp tủ bếp", today.AddDays(-3), _worker.Id);

        var created = _engine.Run();

        Assert.True(created >= 2);
        Assert.Single(_notes.ListRecent(_worker.Id, 100).Where(n => n.Kind == NotificationKind.Overdue && n.RelatedId == t.Id));
        Assert.Single(_notes.ListRecent(_admin.Id, 100).Where(n => n.Kind == NotificationKind.Overdue && n.RelatedId == t.Id));
    }

    [Fact]
    public void R1_NotOverdueOrDoneOrCancelled_NoNotification()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        AddTask("Hạn hôm nay", today, _worker.Id);
        AddTask("Hạn ngày mai", today.AddDays(1), _worker.Id);
        AddTask("Đã xong dù quá hạn", today.AddDays(-2), _worker.Id, WorkTaskStatus.HoanThanh);
        AddTask("Đã hủy dù quá hạn", today.AddDays(-2), _worker.Id, WorkTaskStatus.Huy);

        Assert.Equal(0, _engine.Run());
        Assert.Empty(_notes.ListUnread(_worker.Id));
        Assert.Empty(_notes.ListUnread(_admin.Id));
    }

    [Fact]
    public void R1_RunTwiceSameDay_OnlyOnePerTask()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var t = AddTask("Lắp tủ bếp", today.AddDays(-1), _worker.Id);

        Assert.Equal(2, _engine.Run()); // thợ + quản lý
        Assert.Equal(0, _engine.Run()); // quét lại cùng ngày: không tạo thêm
        Assert.Single(_notes.ListRecent(_worker.Id, 100).Where(n => n.Kind == NotificationKind.Overdue && n.RelatedId == t.Id));
        Assert.Single(_notes.ListRecent(_admin.Id, 100).Where(n => n.Kind == NotificationKind.Overdue && n.RelatedId == t.Id));
    }

    [Fact]
    public void R1_AssigneeIsManager_OnlyOneNotification()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var t = AddTask("Việc của quản lý", today.AddDays(-1), _admin.Id);

        Assert.Equal(1, _engine.Run());
        Assert.Single(_notes.ListRecent(_admin.Id, 100).Where(n => n.Kind == NotificationKind.Overdue && n.RelatedId == t.Id));
    }

    // ---------- R2: chờ nghiệm thu quá 3 ngày ----------

    [Fact]
    public void R2_WaitingOverThreeDays_NotifiesManagerOnly()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var t = AddTask("Chờ nghiệm thu lâu", today.AddDays(5), _worker.Id, WorkTaskStatus.ChoNghiemThu);
        SetUpdatedAtUtc(t.Id, DateTime.UtcNow.AddDays(-4));

        Assert.Equal(1, _engine.Run());
        Assert.Single(_notes.ListRecent(_admin.Id, 100).Where(n => n.Kind == NotificationKind.PendingAcceptance && n.RelatedId == t.Id));
        Assert.Empty(_notes.ListRecent(_worker.Id, 100).Where(n => n.Kind == NotificationKind.PendingAcceptance));
    }

    [Fact]
    public void R2_WaitingTwoDays_NoNotification()
    {
        // Biên 3 ngày (sửa sau code-review vòng việc 98): chờ 2 ngày thì chưa nhắc —
        // với ngưỡng cũ 2 ngày thì test này đã nhắc (sai spec §D1).
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var t = AddTask("Mới chờ nghiệm thu", today.AddDays(5), _worker.Id, WorkTaskStatus.ChoNghiemThu);
        SetUpdatedAtUtc(t.Id, DateTime.UtcNow.AddDays(-2));

        Assert.Equal(0, _engine.Run());
    }

    [Fact]
    public void R2_RunTwiceSameDay_OnlyOnePerTask()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var t = AddTask("Chờ nghiệm thu lâu", today.AddDays(5), _worker.Id, WorkTaskStatus.ChoNghiemThu);
        SetUpdatedAtUtc(t.Id, DateTime.UtcNow.AddDays(-4));

        Assert.Equal(1, _engine.Run());
        Assert.Equal(0, _engine.Run());
        Assert.Single(_notes.ListRecent(_admin.Id, 100).Where(n => n.Kind == NotificationKind.PendingAcceptance && n.RelatedId == t.Id));
    }

    // ---------- R3: báo giá Đã gửi còn ≤ 3 ngày hết hiệu lực ----------

    [Fact]
    public void R3_SentQuoteThreeDaysLeft_NotifiesManager()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        // ValidDays mặc định 30 → QuoteDate = hôm nay − 27 ⇒ ValidUntil = hôm nay + 3.
        var q = AddSentQuote(today.AddDays(-27));

        Assert.Equal(3, (q.ValidUntil.DayNumber - today.DayNumber));
        Assert.Equal(1, _engine.Run());
        Assert.Single(_notes.ListRecent(_admin.Id, 100).Where(n => n.Kind == NotificationKind.QuoteExpiring && n.RelatedId == q.Id));
        Assert.Empty(_notes.ListRecent(_worker.Id, 100).Where(n => n.Kind == NotificationKind.QuoteExpiring));
    }

    [Fact]
    public void R3_SentQuoteExpiresToday_NotifiesManager()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var q = AddSentQuote(today.AddDays(-30)); // ValidUntil = hôm nay

        Assert.Equal(0, (q.ValidUntil.DayNumber - today.DayNumber));
        Assert.Equal(1, _engine.Run());
        Assert.Single(_notes.ListRecent(_admin.Id, 100).Where(n => n.Kind == NotificationKind.QuoteExpiring && n.RelatedId == q.Id));
    }

    [Fact]
    public void R3_SentQuoteFourDaysLeftOrDraft_NoNotification()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        AddSentQuote(today.AddDays(-26)); // ValidUntil = hôm nay + 4
        var draft = _quotes.CreateQuote("Khách C", "0900000002", "Hà Nội", "Tủ áo nhà C");
        SetQuoteDate(draft.Id, today.AddDays(-29)); // nháp, còn 1 ngày — vẫn không nhắc

        Assert.Equal(0, _engine.Run());
        Assert.Empty(_notes.ListUnread(_admin.Id));
    }

    [Fact]
    public void R3_RunTwiceSameDay_OnlyOnePerQuote()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var q = AddSentQuote(today.AddDays(-28)); // còn 2 ngày

        Assert.Equal(1, _engine.Run());
        Assert.Equal(0, _engine.Run());
        Assert.Single(_notes.ListRecent(_admin.Id, 100).Where(n => n.Kind == NotificationKind.QuoteExpiring && n.RelatedId == q.Id));
    }

    // ---------- R4: vật tư ở/dưới mức nguy cấp ----------

    [Fact]
    public void R4_AtCriticalLevel_NotifiesManager()
    {
        // Tồn 5 = đúng mức nguy cấp 5 → NguyCap (biên ≤ CriticalLevel).
        var m = _inv.AddMaterial("GO-001", "Gỗ sồi", "tấm", MaterialGroup.Go, 5, 10, 5);

        Assert.Equal(StockStatus.NguyCap, _inv.StockStatusOf(m));
        Assert.Equal(1, _engine.Run());
        Assert.Single(_notes.ListRecent(_admin.Id, 100).Where(n => n.Kind == NotificationKind.StockCritical && n.RelatedId == m.Id));
        Assert.Empty(_notes.ListRecent(_worker.Id, 100).Where(n => n.Kind == NotificationKind.StockCritical));
    }

    [Fact]
    public void R4_OutOfStock_NotifiesManager()
    {
        var m = _inv.AddMaterial("GO-002", "Gỗ óc chó", "tấm", MaterialGroup.Go, 0, 10, 5);

        Assert.Equal(StockStatus.HetHang, _inv.StockStatusOf(m));
        Assert.Equal(1, _engine.Run());
        Assert.Single(_notes.ListRecent(_admin.Id, 100).Where(n => n.Kind == NotificationKind.StockCritical && n.RelatedId == m.Id));
    }

    [Fact]
    public void R4_AboveCriticalLevel_NoNotification()
    {
        // Tồn 6 > mức nguy cấp 5 → chỉ Tồn thấp (mức cảnh báo 10), không nhắc.
        var m = _inv.AddMaterial("GO-003", "Gỗ thông", "tấm", MaterialGroup.Go, 6, 10, 5);
        Assert.Equal(StockStatus.TonThap, _inv.StockStatusOf(m));
        // Đủ hàng, không đặt mức nào.
        _inv.AddMaterial("GO-004", "Gỗ teak", "tấm", MaterialGroup.Go, 20, 0, 0);

        Assert.Equal(0, _engine.Run());
        Assert.Empty(_notes.ListUnread(_admin.Id));
    }

    [Fact]
    public void R4_RunTwiceSameDay_OnlyOnePerMaterial()
    {
        var m = _inv.AddMaterial("GO-005", "Gỗ lim", "tấm", MaterialGroup.Go, 2, 10, 5);

        Assert.Equal(1, _engine.Run());
        Assert.Equal(0, _engine.Run());
        Assert.Single(_notes.ListRecent(_admin.Id, 100).Where(n => n.Kind == NotificationKind.StockCritical && n.RelatedId == m.Id));
    }

    // ---------- R5: nhắc sao lưu 7 ngày ----------

    [Fact]
    public void R5_BackupNeverDone_NotifiesAllUsers()
    {
        SetLastBackup(null);

        Assert.Equal(2, _engine.Run()); // quản lý + thợ
        Assert.Single(_notes.ListRecent(_admin.Id, 100).Where(n => n.Kind == NotificationKind.BackupReminder));
        Assert.Single(_notes.ListRecent(_worker.Id, 100).Where(n => n.Kind == NotificationKind.BackupReminder));
    }

    [Fact]
    public void R5_BackupOverdueDays_NotifiesAllUsers()
    {
        SetLastBackup(DateTime.UtcNow.AddDays(-8)); // quá ngưỡng 7 ngày

        Assert.Equal(2, _engine.Run());
        Assert.Equal(1, CountKind(NotificationKind.BackupReminder, _admin.Id));
        Assert.Equal(1, CountKind(NotificationKind.BackupReminder, _worker.Id));
    }

    [Fact]
    public void R5_BackupRecent_NoNotification()
    {
        SetLastBackup(DateTime.UtcNow.AddDays(-3)); // mới sao lưu 3 ngày trước

        Assert.Equal(0, _engine.Run());
        Assert.Empty(_notes.ListUnread(_admin.Id));
    }

    [Fact]
    public void R5_RunTwiceSameDay_OnlyOnePerUser()
    {
        SetLastBackup(null);

        Assert.Equal(2, _engine.Run());
        Assert.Equal(0, _engine.Run());
        Assert.Equal(1, CountKind(NotificationKind.BackupReminder, _admin.Id));
        Assert.Equal(1, CountKind(NotificationKind.BackupReminder, _worker.Id));
    }
}
