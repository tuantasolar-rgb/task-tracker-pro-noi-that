// V2-15 T1 (việc 98): migration bảng Notifications + cột ChecklistItems.Weight
// + % checklist có trọng số (§D4) + NotificationService.
// Test viết ĐỎ trước, code cho xanh sau.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class V215T1MigrationTests : IDisposable
{
    private readonly string _tmp;
    private readonly string _dbPath;
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly User _admin;
    private readonly Project _project;

    public V215T1MigrationTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v215-t1-" + Guid.NewGuid().ToString("N")[..8]);
        _dbPath = Path.Combine(_tmp, "test.db");
        _db = new AppDb(_dbPath);
        _admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        _svc = new TaskService(_db, _admin);
        _project = _svc.AddProject("Nhà mẫu", "Khách A", "Hà Nội", null, null, "Quản lý");
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    private bool TableExists(AppDb db, string name)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $n;";
        cmd.Parameters.AddWithValue("$n", name);
        return (long)cmd.ExecuteScalar()! == 1;
    }

    private (string Type, bool NotNull, string? Default)? ColumnInfo(AppDb db, string table, string column)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info({table});";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            if (r.GetString(1) == column)
                return (r.GetString(2), r.GetInt32(3) == 1, r.IsDBNull(4) ? null : r.GetString(4));
        return null;
    }

    private bool ColumnExists(AppDb db, string table, string column) => ColumnInfo(db, table, column) is not null;

    private WorkTask AddTaskWithSteps(params string[] steps) =>
        _svc.AddTask("Lắp tủ bếp", _project.Id, "Phòng khách", _admin.Id,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(5), null,
            Priority.Thuong, Stage.LapDatGo, "", null, steps);

    private long RawWeight(long itemId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Weight FROM ChecklistItems WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", itemId);
        return (long)cmd.ExecuteScalar()!;
    }

    private int NotificationCount(AppDb db, long userId)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Notifications WHERE UserId = $u;";
        cmd.Parameters.AddWithValue("$u", userId);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    // ---------- Schema ----------

    [Fact]
    public void Schema_NotificationsTableHasExactD1Columns()
    {
        Assert.True(TableExists(_db, "Notifications"));
        foreach (var c in new[] { "Id", "Kind", "Title", "Body", "RelatedId", "CreatedAtUtc", "IsRead", "UserId" })
            Assert.True(ColumnExists(_db, "Notifications", c), $"Thiếu cột Notifications.{c}");
        Assert.Equal("INTEGER", ColumnInfo(_db, "Notifications", "IsRead")!.Value.Type);
        Assert.Equal("0", ColumnInfo(_db, "Notifications", "IsRead")!.Value.Default);
        Assert.True(ColumnInfo(_db, "Notifications", "RelatedId")!.Value.NotNull == false);
    }

    [Fact]
    public void Schema_WeightColumnIsIntNotNullDefault1()
    {
        var info = ColumnInfo(_db, "ChecklistItems", "Weight");
        Assert.NotNull(info);
        Assert.Equal("INTEGER", info!.Value.Type);
        Assert.True(info.Value.NotNull);
        Assert.Equal("1", info.Value.Default);
    }

    [Fact]
    public void Weight_DefaultIsOneForOldAndNewRows()
    {
        // Hàng mới qua AddChecklistStep (không truyền trọng số) tự có Weight = 1.
        var t = AddTaskWithSteps("Bước A");
        var item = _svc.ListChecklist(t.Id)[0];
        Assert.Equal(1, item.Weight);
        // Hàng cũ (chèn thô không ghi Weight, như DB trước migration) cũng nhận 1.
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "INSERT INTO ChecklistItems (TaskId, Title, [Order]) VALUES ($t, 'Bước cũ', 9);";
            cmd.Parameters.AddWithValue("$t", t.Id);
            cmd.ExecuteNonQuery();
        }
        var old = _svc.ListChecklist(t.Id).First(i => i.Title == "Bước cũ");
        Assert.Equal(1, old.Weight);
        Assert.Equal(1, RawWeight(old.Id));
    }

    [Fact]
    public void Migration_RunTwice_NoErrorNoDuplicateSeed_PercentUnchanged()
    {
        var t = AddTaskWithSteps("Bước A", "Bước B");
        var items = _svc.ListChecklist(t.Id);
        _svc.SetChecklistDone(items[0].Id, true);
        var before = _svc.GetTask(t.Id)!.ChecklistPercent;
        Assert.Equal(50, before);

        _db.Dispose();
        using var db2 = new AppDb(_dbPath);
        var svc2 = new TaskService(db2, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy });
        // Mở lần 2 (migration chạy lại): không lỗi, không seed trùng user mặc định.
        Assert.Single(svc2.ListUsers());
        Assert.Equal(50, svc2.GetTask(t.Id)!.ChecklistPercent);
        _db.Dispose();
        using var db3 = new AppDb(_dbPath);
        var svc3 = new TaskService(db3, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy });
        Assert.Single(svc3.ListUsers());
        Assert.Equal(50, svc3.GetTask(t.Id)!.ChecklistPercent);
    }

    // ---------- % checklist có trọng số (§H-7) ----------

    [Fact]
    public void Percent_AllWeightOne_OneOfTwoDone_Is50()
    {
        var t = AddTaskWithSteps("Bước A", "Bước B");
        var items = _svc.ListChecklist(t.Id);
        _svc.SetChecklistDone(items[0].Id, true);
        var got = _svc.GetTask(t.Id)!;
        Assert.Equal(2, got.ChecklistTotal);
        Assert.Equal(1, got.ChecklistDone);
        Assert.Equal(50, got.ChecklistPercent);
    }

    [Fact]
    public void Percent_WeightedThree_DoneHeavy_Is75()
    {
        var t = AddTaskWithSteps("Bước nặng", "Bước nhẹ");
        var items = _svc.ListChecklist(t.Id);
        _svc.SetChecklistWeight(items[0].Id, 3);
        _svc.SetChecklistDone(items[0].Id, true);
        var got = _svc.GetTask(t.Id)!;
        Assert.Equal(4, got.ChecklistTotal);   // Σ trọng số = 3 + 1
        Assert.Equal(3, got.ChecklistDone);    // Σ đã tick × trọng số = 3
        Assert.Equal(75, got.ChecklistPercent);
    }

    [Fact]
    public void Percent_HeavyNotTicked_Is25()
    {
        var t = AddTaskWithSteps("Bước nặng", "Bước nhẹ");
        var items = _svc.ListChecklist(t.Id);
        _svc.SetChecklistWeight(items[0].Id, 3);
        _svc.SetChecklistDone(items[1].Id, true); // chỉ tick mục nhẹ (trọng số 1)
        var got = _svc.GetTask(t.Id)!;
        Assert.Equal(4, got.ChecklistTotal);
        Assert.Equal(1, got.ChecklistDone);
        Assert.Equal(25, got.ChecklistPercent);
    }

    [Fact]
    public void Percent_NoSteps_IsZero()
    {
        var t = _svc.AddTask("Việc trống", _project.Id, "Phòng khách", _admin.Id,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(5), null,
            Priority.Thuong, Stage.LapDatGo, "", null, null);
        Assert.Equal(0, _svc.GetTask(t.Id)!.ChecklistPercent);
    }

    [Fact]
    public void SetChecklistWeight_ClampsToOneToFive()
    {
        var t = AddTaskWithSteps("Bước A");
        var item = _svc.ListChecklist(t.Id)[0];
        _svc.SetChecklistWeight(item.Id, 9);
        Assert.Equal(5, _svc.ListChecklist(t.Id)[0].Weight);
        _svc.SetChecklistWeight(item.Id, 0);
        Assert.Equal(1, _svc.ListChecklist(t.Id)[0].Weight);
    }

    // ---------- NotificationService ----------

    [Fact]
    public void Notifications_CreateAndListUnread()
    {
        var svc = new NotificationService(_db);
        var n = svc.Create(NotificationKind.Overdue, "Việc quá hạn", "TT-000001 quá hạn 3 ngày", 123, _admin.Id);
        Assert.True(n.Id > 0);
        Assert.Equal(NotificationKind.Overdue, n.Kind);
        Assert.Equal("Việc quá hạn", n.Title);
        Assert.Equal(123, n.RelatedId);
        Assert.False(n.IsRead);
        Assert.Equal(_admin.Id, n.UserId);
        var unread = svc.ListUnread(_admin.Id);
        Assert.Single(unread);
        Assert.Equal(n.Id, unread[0].Id);
    }

    [Fact]
    public void Notifications_RelatedIdNullable_ForBackupReminder()
    {
        var svc = new NotificationService(_db);
        var n = svc.Create(NotificationKind.BackupReminder, "Nhắc sao lưu", "Đã 7 ngày chưa sao lưu", null, _admin.Id);
        Assert.Null(n.RelatedId);
        Assert.True(svc.HasToday(NotificationKind.BackupReminder, null));
    }

    [Fact]
    public void Notifications_ListRecent_LimitsToFiveNewestFirst()
    {
        var svc = new NotificationService(_db);
        for (var i = 0; i < 7; i++)
            svc.Create(NotificationKind.Overdue, $"Nhắc {i}", "Body", i, _admin.Id);
        var recent = svc.ListRecent(_admin.Id, 5);
        Assert.Equal(5, recent.Count);
        Assert.Equal("Nhắc 6", recent[0].Title); // mới nhất trước
        Assert.Equal("Nhắc 2", recent[4].Title);
    }

    [Fact]
    public void Notifications_MarkRead_And_MarkAllRead()
    {
        var svc = new NotificationService(_db);
        var a = svc.Create(NotificationKind.Overdue, "A", "Body", 1, _admin.Id);
        svc.Create(NotificationKind.Overdue, "B", "Body", 2, _admin.Id);
        Assert.Equal(2, svc.ListUnread(_admin.Id).Count);
        svc.MarkRead(a.Id);
        Assert.Single(svc.ListUnread(_admin.Id));
        Assert.Equal(1, svc.MarkAllRead(_admin.Id));
        Assert.Empty(svc.ListUnread(_admin.Id));
        Assert.Equal(0, svc.MarkAllRead(_admin.Id));
    }

    [Fact]
    public void Notifications_Prune_KeepsNewest100()
    {
        var svc = new NotificationService(_db);
        var first = svc.Create(NotificationKind.Overdue, "Đầu tiên", "Body", 1, _admin.Id);
        for (var i = 0; i < 104; i++)
            svc.Create(NotificationKind.Overdue, $"Nhắc {i}", "Body", 100 + i, _admin.Id);
        // Create tự prune: tối đa 100/tài khoản, thông báo cũ nhất đã bị xóa.
        Assert.Equal(100, NotificationCount(_db, _admin.Id));
        Assert.Empty(svc.ListUnread(_admin.Id).Where(n => n.Id == first.Id));
        Assert.Equal("Nhắc 103", svc.ListRecent(_admin.Id, 1)[0].Title);
    }

    [Fact]
    public void Notifications_PruneExplicit_KeepsNewest100()
    {
        var svc = new NotificationService(_db);
        var now = DateTime.UtcNow.ToString("o");
        for (var i = 0; i < 105; i++)
        {
            using var cmd = _db.Conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO Notifications (Kind, Title, Body, RelatedId, CreatedAtUtc, IsRead, UserId)
                VALUES (0, $t, 'Body', $r, $now, 0, $u);
                """;
            cmd.Parameters.AddWithValue("$t", $"Thô {i}");
            cmd.Parameters.AddWithValue("$r", i);
            cmd.Parameters.AddWithValue("$now", now);
            cmd.Parameters.AddWithValue("$u", _admin.Id);
            cmd.ExecuteNonQuery();
        }
        Assert.Equal(105, NotificationCount(_db, _admin.Id));
        Assert.Equal(5, svc.Prune(_admin.Id));
        Assert.Equal(100, NotificationCount(_db, _admin.Id));
        Assert.Equal("Thô 104", svc.ListRecent(_admin.Id, 1)[0].Title);
    }

    [Fact]
    public void Notifications_HasToday_DedupeByKindAndRelatedId()
    {
        var svc = new NotificationService(_db);
        Assert.False(svc.HasToday(NotificationKind.Overdue, 42));
        svc.Create(NotificationKind.Overdue, "Quá hạn", "Body", 42, _admin.Id);
        Assert.True(svc.HasToday(NotificationKind.Overdue, 42));
        Assert.False(svc.HasToday(NotificationKind.Overdue, 43)); // việc khác
        Assert.False(svc.HasToday(NotificationKind.PendingAcceptance, 42)); // loại khác
    }

    [Fact]
    public void Notifications_HasToday_YesterdayDoesNotCount()
    {
        var svc = new NotificationService(_db);
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = """
                INSERT INTO Notifications (Kind, Title, Body, RelatedId, CreatedAtUtc, IsRead, UserId)
                VALUES (0, 'Hôm qua', 'Body', 77, $y, 0, $u);
                """;
            cmd.Parameters.AddWithValue("$y", DateTime.UtcNow.AddDays(-1).ToString("o"));
            cmd.Parameters.AddWithValue("$u", _admin.Id);
            cmd.ExecuteNonQuery();
        }
        Assert.False(svc.HasToday(NotificationKind.Overdue, 77));
    }
}
