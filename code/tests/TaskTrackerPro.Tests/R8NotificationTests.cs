using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R8 — N1 Trung tâm thông báo + nhắc R1–R5 (07:00) + engine R6 (17:30).
// Test viết TRƯỚC code (đỏ): dedupe 1 mục/ngày, tối đa 100/tài khoản,
// R1–R5 đúng điều kiện kích hoạt trên DỮ LIỆU THẬT, R6 đúng 17:30 (mock đồng hồ).
public sealed class R8NotificationTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly TaskState _tasks;
    private readonly User _manager;
    private readonly User _tho;
    private DateTime _clock;

    public R8NotificationTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        _tasks = AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        _tho = new UserService(_db).Add(_manager, "Anh Thợ", (long)Role.Tho);
        // Đồng hồ mặc định: 07:00 ngày hôm nay (nhịp R1–R5) — R6 không kích hoạt.
        _clock = DateTime.Today.AddHours(7);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    // Việc 150 (F9/R11): "hôm nay" của test = ngày VN (LocalDate.Today()) —
    // sản phẩm nay tính "hôm nay" theo ngày VN (STD-N4); seed bằng ngày UTC
    // sẽ lệch 1 ngày trong khung 00:00–07:00 VN (R2/R4 vỡ vì engine nay
    // lấy TodayLocal theo ngày VN).
    private static DateOnly Today => LocalDate.Today();

    private NotificationService Svc() => new(_db);

    private NotificationEngine Engine() => new(_db, new TaskService(_db), Svc(), () => _clock);

    private long InsertProject(string code, string name)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer) VALUES ($c, $n, 'KH'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        return (long)cmd.ExecuteScalar()!;
    }

    private long InsertTask(string code, string title, long projectId, long assigneeId,
        DateOnly due, WorkTaskStatus status = WorkTaskStatus.Moi, DateTime? updatedAtUtc = null)
    {
        var now = (updatedAtUtc ?? DateTime.UtcNow).ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc,
                LaborCost, SampleBatchId)
            VALUES ($c, $t, '', $p, 'Bếp', 0, $ag, $ae, NULL, 0, $s, NULL, $dd, $now, $now, NULL, 0, NULL);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$t", title);
        cmd.Parameters.AddWithValue("$p", projectId);
        cmd.Parameters.AddWithValue("$ag", _manager.Id);
        cmd.Parameters.AddWithValue("$ae", assigneeId);
        cmd.Parameters.AddWithValue("$s", (int)status);
        cmd.Parameters.AddWithValue("$dd", due.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$now", now);
        return (long)cmd.ExecuteScalar()!;
    }

    private long InsertQuote(string code, DateOnly quoteDate, int validDays, QuoteStatus status)
    {
        using var deal = _db.Conn.CreateCommand();
        deal.CommandText = """
            INSERT INTO Deals (CustomerName, CustomerPhone, CustomerAddress, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc)
            VALUES ('Khách', '', '', 'CT', 0, $now, $now); SELECT last_insert_rowid();
            """;
        deal.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        var dealId = (long)deal.ExecuteScalar()!;
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Quotes (Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount,
                TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId)
            VALUES ($c, $d, 'Khách', '', '', 'CT', $qd, $vd, 10, 50, NULL, NULL, '', '', '', $s, $u, $now, $now, NULL);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$d", dealId);
        cmd.Parameters.AddWithValue("$qd", quoteDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$vd", validDays);
        cmd.Parameters.AddWithValue("$s", (int)status);
        cmd.Parameters.AddWithValue("$u", _manager.Id);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        return (long)cmd.ExecuteScalar()!;
    }

    private long InsertMaterial(string code, string name, double openingStock, double warnLevel, double criticalLevel = 0)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc)
            VALUES ($c, $n, 'cái', 5, $o, $w, $cr, 0, $now); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$o", openingStock);
        cmd.Parameters.AddWithValue("$w", warnLevel);
        cmd.Parameters.AddWithValue("$cr", criticalLevel);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        return (long)cmd.ExecuteScalar()!;
    }

    private void InsertSlip(string code, long materialId, double qty, SlipType type)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO StockSlips (Code, Type, MaterialId, Quantity, SlipDate, TaskId, ReceiverId, Supplier,
                UnitPrice, Status, UnitCost, Note, QuoteId, CreatedById, CreatedAtUtc, PoCode, QuoteCode)
            VALUES ($c, $t, $m, $q, $d, NULL, NULL, '', NULL, 1, NULL, '', NULL, $u, $now, NULL, NULL);
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$t", (int)type);
        cmd.Parameters.AddWithValue("$m", materialId);
        cmd.Parameters.AddWithValue("$q", qty);
        cmd.Parameters.AddWithValue("$d", Today.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$u", _manager.Id);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    private long NotificationCount(long userId) =>
        TestDbHelper.ScalarLong(_db.Conn, $"SELECT COUNT(*) FROM Notifications WHERE UserId = {userId};");

    // ---------- NotificationService ----------

    [Fact]
    public void Create_ListUnread_ReturnsNewestFirst()
    {
        var svc = Svc();
        svc.Create(NotificationKind.Overdue, "Việc quá hạn: TT-1", "Quá hạn 2 ngày", 11, _manager.Id);
        svc.Create(NotificationKind.DueToday, "Việc hết hạn hôm nay: TT-2", "", 12, _manager.Id);
        var unread = svc.ListUnread(_manager.Id);
        Assert.Equal(2, unread.Count);
        Assert.Equal("Việc hết hạn hôm nay: TT-2", unread[0].Title);
        Assert.Equal(2, svc.UnreadCount(_manager.Id));
        Assert.Empty(svc.ListUnread(_tho.Id));
    }

    [Fact]
    public void MarkRead_RemovesFromUnread_AndMarkAllRead_ReturnsCount()
    {
        var svc = Svc();
        var a = svc.Create(NotificationKind.Overdue, "A", "", 1, _manager.Id);
        svc.Create(NotificationKind.DueToday, "B", "", 2, _manager.Id);
        svc.MarkRead(a.Id);
        Assert.Single(svc.ListUnread(_manager.Id));
        Assert.Equal(1, svc.MarkAllRead(_manager.Id));
        Assert.Empty(svc.ListUnread(_manager.Id));
        Assert.Equal(2, svc.ListRecent(_manager.Id, 10).Count);
    }

    [Fact]
    public void Create_UnknownUser_Throws()
    {
        Assert.Throws<RuleException>(() =>
            Svc().Create(NotificationKind.Overdue, "X", "", null, 999999));
    }

    [Fact]
    public void Create_EmptyTitle_Throws()
    {
        Assert.Throws<RuleException>(() =>
            Svc().Create(NotificationKind.Overdue, "  ", "", null, _manager.Id));
    }

    [Fact]
    public void Prune_KeepsAtMost100PerUser()
    {
        var svc = Svc();
        for (var i = 0; i < 105; i++)
            svc.Create(NotificationKind.Overdue, $"TB {i}", "", i, _manager.Id);
        Assert.Equal(100, NotificationCount(_manager.Id));
        // Giữ 100 mới nhất: mục đầu tiên (TB 0) đã bị xóa, mục cuối còn.
        Assert.Equal(0, TestDbHelper.ScalarLong(_db.Conn,
            "SELECT COUNT(*) FROM Notifications WHERE UserId = " + _manager.Id + " AND Title = 'TB 0';"));
        Assert.Equal(1, TestDbHelper.ScalarLong(_db.Conn,
            "SELECT COUNT(*) FROM Notifications WHERE UserId = " + _manager.Id + " AND Title = 'TB 104';"));
    }

    [Fact]
    public void HasToday_Dedupe_ByKindAndEntity()
    {
        var svc = Svc();
        Assert.False(svc.HasToday(NotificationKind.Overdue, 7));
        svc.Create(NotificationKind.Overdue, "X", "", 7, _manager.Id);
        Assert.True(svc.HasToday(NotificationKind.Overdue, 7));
        Assert.False(svc.HasToday(NotificationKind.DueToday, 7));
        Assert.False(svc.HasToday(NotificationKind.Overdue, 8));
        Assert.False(svc.HasToday(NotificationKind.Overdue, null));
    }

    // W6 (việc 130, bổ sung (b)): HasToday chống trùng theo ngày VIỆT NAM.
    // 17:00 UTC hôm qua = 00:00 VN hôm nay → đã có trong ngày VN hôm nay;
    // 16:59 UTC hôm qua = 23:59 VN hôm qua → không còn trong ngày VN hôm nay.
    // Code cũ date(CreatedAtUtc) = date('now') (UTC) xếp cả 2 vào hôm qua.
    private void SetNotificationCreatedAtUtc(long notificationId, DateTime createdAtUtc)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Notifications SET CreatedAtUtc = $d WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$d", createdAtUtc.ToString("o"));
        cmd.Parameters.AddWithValue("$id", notificationId);
        cmd.ExecuteNonQuery();
    }

    [Fact]
    public void HasToday_VnBoundary_1700UtcYesterday_IsToday()
    {
        var svc = Svc();
        // Việc 148 (R8): mốc biên tính theo thời gian chạy (17:00 UTC gần nhất).
        // Mốc cứng "17:00 UTC hôm qua" chỉ đúng khi chạy 00:00–17:00 UTC; sau
        // 17:00 UTC ngày VN đã sang ngày mới (mốc là 17:00 UTC hôm nay) nên
        // thông báo ở mốc cũ rơi vào "hôm qua" theo ngày VN → test fail.
        // HasToday so sánh đúng theo ngày VN (NotificationService.cs:140-150)
        // nên chỉ sửa test, không sửa sản phẩm. (Tên test giữ nguyên.)
        var nowUtc = DateTime.UtcNow;
        var vnTodayStartUtc = nowUtc.Date.AddHours(17);
        if (vnTodayStartUtc > nowUtc)
            vnTodayStartUtc = vnTodayStartUtc.AddDays(-1);
        var first = svc.Create(NotificationKind.Overdue, "Nhắc VN hôm nay", "", 71, _manager.Id);
        SetNotificationCreatedAtUtc(first.Id, vnTodayStartUtc);
        Assert.True(svc.HasToday(NotificationKind.Overdue, 71));
        var second = svc.Create(NotificationKind.Overdue, "Nhắc VN hôm qua", "", 72, _manager.Id);
        SetNotificationCreatedAtUtc(second.Id, vnTodayStartUtc.AddMinutes(-1));
        Assert.False(svc.HasToday(NotificationKind.Overdue, 72));
    }

    [Fact]
    public void ListReminderLog_ReturnsRecent_ForS7()
    {
        // Nhật ký nhắc gần đây dùng chung cho S7 (R11): đọc từ Notifications.
        var svc = Svc();
        svc.Create(NotificationKind.Overdue, "Nhắc 1", "", 1, _manager.Id);
        svc.Create(NotificationKind.EndOfDayReport, "Báo cáo cuối ngày", "", null, _manager.Id);
        var log = svc.ListReminderLog(_manager.Id, 10);
        Assert.Equal(2, log.Count);
        Assert.Equal(NotificationKind.EndOfDayReport, log[0].Kind);
        Assert.Single(svc.ListReminderLog(_manager.Id, 1));
    }

    // ---------- NotificationEngine: R1–R5 (07:00, dữ liệu thật) ----------

    [Fact]
    public void R1_Overdue_NotifiesAssigneeAndManager_OncePerDay()
    {
        var pid = InsertProject("DA-R8-1", "CT R8-1");
        InsertTask("TT-R8-1", "Việc quá hạn", pid, _tho.Id, Today.AddDays(-2));
        var engine = Engine();
        Assert.Equal(2, engine.Run());
        Assert.Single(Svc().ListUnread(_tho.Id));
        Assert.Single(Svc().ListUnread(_manager.Id));
        Assert.Equal("Việc quá hạn: TT-R8-1 — Việc quá hạn",
            Svc().ListUnread(_tho.Id)[0].Title);
        // Chạy lại cùng ngày: không tạo trùng (dedupe 1 mục/ngày).
        Assert.Equal(0, engine.Run());
    }

    [Fact]
    public void R2_DueToday_Notifies_OpenOnly()
    {
        var pid = InsertProject("DA-R8-2", "CT R8-2");
        InsertTask("TT-R8-2A", "Việc hết hạn hôm nay", pid, _tho.Id, Today);
        var doneId = InsertTask("TT-R8-2B", "Việc đã xong hạn hôm nay", pid, _tho.Id, Today);
        TestDbHelper.Exec(_db.Conn,
            $"UPDATE Tasks SET Status = 3, CompletedAtUtc = '{DateTime.UtcNow:o}' WHERE Id = {doneId};");
        var engine = Engine();
        Assert.Equal(2, engine.Run());
        var titles = Svc().ListUnread(_manager.Id).Select(n => n.Title).ToList();
        Assert.Contains(titles, t => t.Contains("hết hạn hôm nay", StringComparison.Ordinal));
        Assert.DoesNotContain(titles, t => t.Contains("TT-R8-2B", StringComparison.Ordinal));
    }

    [Fact]
    public void R3_PendingAcceptance_Over3Days_NotifiesManagerOnly()
    {
        var pid = InsertProject("DA-R8-3", "CT R8-3");
        InsertTask("TT-R8-3A", "Chờ nghiệm thu 4 ngày", pid, _tho.Id, Today.AddDays(10),
            WorkTaskStatus.ChoNghiemThu, DateTime.UtcNow.AddDays(-4));
        InsertTask("TT-R8-3B", "Chờ nghiệm thu 2 ngày", pid, _tho.Id, Today.AddDays(10),
            WorkTaskStatus.ChoNghiemThu, DateTime.UtcNow.AddDays(-2));
        var engine = Engine();
        // Chỉ việc chờ > 3 ngày → 1 thông báo cho Quản lý (không cho Thợ).
        Assert.Equal(1, engine.Run());
        Assert.Single(Svc().ListUnread(_manager.Id));
        Assert.Empty(Svc().ListUnread(_tho.Id));
        Assert.Equal(NotificationKind.PendingAcceptance, Svc().ListUnread(_manager.Id)[0].Kind);
    }

    [Fact]
    public void R4_QuoteExpiring_Under7Days_NotifiesManagerOnly()
    {
        // Hạn = QuoteDate + ValidDays. Còn 3 ngày → nhắc; còn 7 ngày → không (chưa "dưới 7 ngày");
        // đã hết hạn → không; trạng thái Nháp → không.
        InsertQuote("BG-R8-1", Today.AddDays(-27), 30, QuoteStatus.DaGui);
        InsertQuote("BG-R8-2", Today.AddDays(-23), 30, QuoteStatus.DaGui);
        InsertQuote("BG-R8-3", Today.AddDays(-35), 30, QuoteStatus.DaGui);
        InsertQuote("BG-R8-4", Today.AddDays(-27), 30, QuoteStatus.Nhap);
        var engine = Engine();
        Assert.Equal(1, engine.Run());
        var n = Svc().ListUnread(_manager.Id)[0];
        Assert.Equal(NotificationKind.QuoteExpiring, n.Kind);
        Assert.Contains("BG-R8-1", n.Title, StringComparison.Ordinal);
        Assert.Empty(Svc().ListUnread(_tho.Id));
    }

    [Fact]
    public void R5_StockLow_WarnLevel_UsesRealStock()
    {
        // A: tồn 5 ≤ mức cảnh báo 10 → nhắc. B: tồn 20 > 10 → không.
        // C: tồn 0 nhưng không đặt mức cảnh báo (WarnLevel 0) → không.
        // D: tồn 0 ≤ mức 5 → nhắc "Hết hàng". E: tồn đầu 10 − xuất 8 = 2 ≤ mức 5 → nhắc.
        InsertMaterial("VL-A", "Vật tư A", 5, 10);
        InsertMaterial("VL-B", "Vật tư B", 20, 10);
        InsertMaterial("VL-C", "Vật tư C", 0, 0);
        InsertMaterial("VL-D", "Vật tư D", 0, 5);
        var eId = InsertMaterial("VL-E", "Vật tư E", 10, 5);
        InsertSlip("XK-R8-1", eId, 8, SlipType.Xuat);
        var engine = Engine();
        Assert.Equal(3, engine.Run());
        var titles = Svc().ListUnread(_manager.Id).Select(n => n.Title).ToList();
        Assert.Contains(titles, t => t.Contains("VL-A", StringComparison.Ordinal));
        Assert.Contains(titles, t => t.Contains("VL-D", StringComparison.Ordinal));
        Assert.Contains(titles, t => t.Contains("VL-E", StringComparison.Ordinal));
        Assert.DoesNotContain(titles, t => t.Contains("VL-B", StringComparison.Ordinal));
        Assert.DoesNotContain(titles, t => t.Contains("VL-C", StringComparison.Ordinal));
    }

    // ---------- NotificationEngine: R6 (17:30, mock đồng hồ) ----------

    [Fact]
    public void R6_At1729_DoesNotFire()
    {
        _clock = DateTime.Today.AddHours(17).AddMinutes(29);
        var engine = Engine();
        Assert.Equal(0, engine.Run());
        Assert.False(engine.EveningReminderFired);
    }

    [Fact]
    public void R6_At1730_Fires_ForManagers()
    {
        _clock = DateTime.Today.AddHours(17).AddMinutes(30);
        var engine = Engine();
        Assert.Equal(1, engine.Run());
        Assert.True(engine.EveningReminderFired);
        var n = Svc().ListUnread(_manager.Id)[0];
        Assert.Equal(NotificationKind.EndOfDayReport, n.Kind);
        Assert.Contains("Báo cáo cuối ngày", n.Title, StringComparison.Ordinal);
        Assert.Contains("S16", n.Body, StringComparison.Ordinal);
        Assert.Empty(Svc().ListUnread(_tho.Id));
    }

    [Fact]
    public void R6_At1731_DoesNotFireAgain_SameDay()
    {
        _clock = DateTime.Today.AddHours(17).AddMinutes(29);
        var engine = Engine();
        Assert.Equal(0, engine.Run());
        _clock = DateTime.Today.AddHours(17).AddMinutes(30);
        Assert.Equal(1, engine.Run());
        _clock = DateTime.Today.AddHours(17).AddMinutes(31);
        Assert.Equal(0, engine.Run());
        Assert.Equal(1, NotificationCount(_manager.Id));
        // Máy mở sau 17:30 (chưa từng kích hoạt hôm nay) cũng không bắn muộn.
        _clock = DateTime.Today.AddHours(17).AddMinutes(45);
        Assert.Equal(0, new NotificationEngine(_db, new TaskService(_db), Svc(), () => _clock).Run());
    }

    [Fact]
    public void R6_FiresOnlyOncePerDay_At1730()
    {
        _clock = DateTime.Today.AddHours(17).AddMinutes(30);
        var engine = Engine();
        Assert.Equal(1, engine.Run());
        Assert.Equal(0, engine.Run());
        Assert.Equal(1, NotificationCount(_manager.Id));
    }

    // ---------- Định tuyến panel → màn ----------

    [Fact]
    public void Target_Routes_EachKind_ToCorrectScreen()
    {
        Notification N(NotificationKind k, long? related) => new()
        {
            Kind = k,
            Title = "T",
            RelatedId = related,
            UserId = _manager.Id,
        };
        Assert.Equal((Navigation.TaskList, (long?)11), TargetOf(N(NotificationKind.Overdue, 11)));
        Assert.Equal((Navigation.TaskList, (long?)12), TargetOf(N(NotificationKind.DueToday, 12)));
        Assert.Equal((Navigation.TaskList, (long?)13), TargetOf(N(NotificationKind.PendingAcceptance, 13)));
        Assert.Equal((Navigation.Quotes, (long?)null), TargetOf(N(NotificationKind.QuoteExpiring, 21)));
        Assert.Equal((Navigation.Inventory, (long?)null), TargetOf(N(NotificationKind.StockLow, 31)));
        Assert.Equal((Navigation.Slips, (long?)null), TargetOf(N(NotificationKind.MaterialShortage, 41)));
        Assert.Equal((Navigation.Contracts, (long?)null), TargetOf(N(NotificationKind.ContractSigning, 51)));
        Assert.Equal((Navigation.Zalo, (long?)null), TargetOf(N(NotificationKind.EndOfDayReport, null)));
    }

    private static (string ScreenId, long? TaskId) TargetOf(Notification n)
    {
        var t = NotificationTarget.For(n);
        return (t.ScreenId, t.TaskId);
    }
}
