using Microsoft.Data.Sqlite;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R5 — S0/S1/S2: TaskService (lọc attention, sắp xếp 7 cột, TodayFor),
// MoveStage/UpdatePriority (Kanban/Eisenhower + ghi lịch sử), StartTask +
// SubmitForApproval (cửa nghiệm thu + ảnh bắt buộc), AddPhoto,
// KanbanColumns / Workload / Eisenhower (logic thuần).
// Test viết TRƯỚC code (đỏ).
public sealed class R5TaskServiceTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly TaskState _tasks;
    private readonly User _manager;
    private readonly User _tho;
    private readonly User _tho2;

    public R5TaskServiceTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        _tasks = AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        var users = new UserService(_db);
        _tho = users.Add(_manager, "Anh Thợ", (long)Role.Tho);
        _tho2 = users.Add(_manager, "Bình Thợ", (long)Role.Tho);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    // Việc 150 (F9/R11): "hôm nay" của test = ngày VN (LocalDate.Today()) —
    // sản phẩm nay tính "hôm nay" theo ngày VN (STD-N4); seed bằng ngày UTC
    // sẽ lệch 1 ngày trong khung 00:00–07:00 VN và làm vỡ các test nhóm/lọc.
    private static DateOnly Today => LocalDate.Today();

    private long InsertProject(string code, string name)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer) VALUES ($c, $n, 'KH'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        return (long)cmd.ExecuteScalar()!;
    }

    private long InsertTask(string code, string title, long projectId, long assigneeId,
        DateOnly due, WorkTaskStatus status = WorkTaskStatus.Moi, Priority priority = Priority.Thuong,
        Stage stage = Stage.KhaoSat, long? assignerId = null, long? sampleBatchId = null,
        DateTime? completedAtUtc = null)
    {
        var now = DateTime.UtcNow.ToString("o");
        var done = completedAtUtc?.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc,
                LaborCost, SampleBatchId)
            VALUES ($c, $t, '', $p, 'Bếp', $st, $ag, $ae, NULL, $pr, $s, NULL, $dd, $now, $now, $done, 0, $b);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$t", title);
        cmd.Parameters.AddWithValue("$p", projectId);
        cmd.Parameters.AddWithValue("$st", (int)stage);
        cmd.Parameters.AddWithValue("$ag", assignerId ?? _manager.Id);
        cmd.Parameters.AddWithValue("$ae", assigneeId);
        cmd.Parameters.AddWithValue("$pr", (int)priority);
        cmd.Parameters.AddWithValue("$s", (int)status);
        cmd.Parameters.AddWithValue("$dd", due.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$now", now);
        cmd.Parameters.AddWithValue("$done", done is null ? DBNull.Value : done);
        cmd.Parameters.AddWithValue("$b", sampleBatchId is null ? DBNull.Value : sampleBatchId.Value);
        return (long)cmd.ExecuteScalar()!;
    }

    private void InsertChecklist(long taskId, string title, int order, bool done, int weight = 1)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO ChecklistItems (TaskId, Title, [Order], IsDone, Weight) VALUES ($t, $ti, $o, $d, $w);";
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$ti", title);
        cmd.Parameters.AddWithValue("$o", order);
        cmd.Parameters.AddWithValue("$d", done ? 1 : 0);
        cmd.Parameters.AddWithValue("$w", weight);
        cmd.ExecuteNonQuery();
    }

    private void InsertPhoto(long taskId, PhotoKind kind)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Photos (TaskId, RelativePath, ThumbnailPath, Kind, TakenAtUtc, TakenById, Note, FileSizeBytes)
            VALUES ($t, 'a.jpg', '', $k, $now, $u, '', 1000);
            """;
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$k", (int)kind);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$u", _manager.Id);
        cmd.ExecuteNonQuery();
    }

    private long AuditCount(long taskId) =>
        TestDbHelper.ScalarLong(_db.Conn, $"SELECT COUNT(*) FROM AuditLog WHERE TaskId = {taskId};");

    private TaskService Svc() => new(_db);

    // ---------- ListTasks: attention + tìm kiếm + sắp xếp + phân trang ----------

    [Fact]
    public void ListTasks_AttentionFilter_ReturnsOverdueOrWaitingOnly()
    {
        var p = InsertProject("DA-000001", "CT A");
        InsertTask("TT-000001", "Quá hạn mở", p, _tho.Id, Today.AddDays(-2), WorkTaskStatus.DangLam);
        InsertTask("TT-000002", "Chờ nghiệm thu hạn xa", p, _tho.Id, Today.AddDays(10), WorkTaskStatus.ChoNghiemThu);
        InsertTask("TT-000003", "Hôm nay bình thường", p, _tho.Id, Today, WorkTaskStatus.Moi);
        InsertTask("TT-000004", "Quá hạn đã xong", p, _tho.Id, Today.AddDays(-5), WorkTaskStatus.HoanThanh);
        InsertTask("TT-000005", "Quá hạn đã hủy", p, _tho.Id, Today.AddDays(-5), WorkTaskStatus.Huy);

        var (items, total) = Svc().ListTasks(new TaskFilter { Attention = true, PageSize = 50 });
        Assert.Equal(2, total);
        Assert.Equal(new[] { "TT-000001", "TT-000002" }, items.Select(t => t.Code).OrderBy(c => c).ToArray());
    }

    [Fact]
    public void ListTasks_Search_MatchesCodeOrTitle()
    {
        var p = InsertProject("DA-000001", "CT A");
        InsertTask("TT-000001", "Đo đạc bếp", p, _tho.Id, Today);
        InsertTask("TT-000002", "Lắp tủ áo", p, _tho.Id, Today);

        var (byCode, _) = Svc().ListTasks(new TaskFilter { Search = "TT-000002", PageSize = 50 });
        Assert.Single(byCode);
        Assert.Equal("TT-000002", byCode[0].Code);
        var (byTitle, _) = Svc().ListTasks(new TaskFilter { Search = "tủ áo", PageSize = 50 });
        Assert.Single(byTitle);
        Assert.Equal("TT-000002", byTitle[0].Code);
    }

    [Fact]
    public void ListTasks_SortByAssignee_UsesDisplayNameNotId()
    {
        // "An" có Id LỚN NHẤT (tạo sau cùng) nhưng tên xếp trước "Bình Thợ" —
        // sắp xếp theo tên hiển thị phải đưa việc của An lên đầu, ngược với thứ tự Id.
        var an = new UserService(_db).Add(_manager, "An", (long)Role.Tho);
        var p = InsertProject("DA-000001", "CT A");
        InsertTask("TT-000001", "Việc của Bình", p, _tho2.Id, Today);
        InsertTask("TT-000002", "Việc của An", p, an.Id, Today);

        var (asc, _) = Svc().ListTasks(new TaskFilter { SortBy = TaskSortColumn.Assignee, PageSize = 50 });
        // Sắp xếp theo TÊN hiển thị: "An" < "Bình Thợ" dù Id của An lớn hơn.
        Assert.Equal(new[] { "TT-000002", "TT-000001" }, asc.Select(t => t.Code).ToArray());
        var (desc, _) = Svc().ListTasks(new TaskFilter { SortBy = TaskSortColumn.Assignee, SortDescending = true, PageSize = 50 });
        Assert.Equal(new[] { "TT-000001", "TT-000002" }, desc.Select(t => t.Code).ToArray());
    }

    [Fact]
    public void ListTasks_SortByCodeTitleProjectDueDate()
    {
        var pA = InsertProject("DA-000001", "Dự án A");
        var pB = InsertProject("DA-000002", "Dự án B");
        InsertTask("TT-000002", "Beta", pB, _tho.Id, Today.AddDays(2));
        InsertTask("TT-000001", "Alpha", pA, _tho.Id, Today.AddDays(1));

        var (byCode, _) = Svc().ListTasks(new TaskFilter { SortBy = TaskSortColumn.Code, PageSize = 50 });
        Assert.Equal(new[] { "TT-000001", "TT-000002" }, byCode.Select(t => t.Code).ToArray());
        var (byTitle, _) = Svc().ListTasks(new TaskFilter { SortBy = TaskSortColumn.Title, PageSize = 50 });
        Assert.Equal(new[] { "TT-000001", "TT-000002" }, byTitle.Select(t => t.Code).ToArray());
        var (byProject, _) = Svc().ListTasks(new TaskFilter { SortBy = TaskSortColumn.Project, PageSize = 50 });
        Assert.Equal(new[] { "TT-000001", "TT-000002" }, byProject.Select(t => t.Code).ToArray());
        var (byDue, _) = Svc().ListTasks(new TaskFilter { SortBy = TaskSortColumn.DueDate, PageSize = 50 });
        Assert.Equal(new[] { "TT-000001", "TT-000002" }, byDue.Select(t => t.Code).ToArray());
    }

    [Fact]
    public void ListTasks_SortByStatusAndPercent_UsesPipelineOrderAndWeightedPercent()
    {
        var p = InsertProject("DA-000001", "CT A");
        var doneId = InsertTask("TT-000001", "Đã xong hết", p, _tho.Id, Today, WorkTaskStatus.HoanThanh);
        InsertChecklist(doneId, "Bước 1", 0, true, 1);
        var halfId = InsertTask("TT-000002", "Làm dở một nửa", p, _tho.Id, Today, WorkTaskStatus.DangLam);
        InsertChecklist(halfId, "Bước nặng", 0, true, 3);
        InsertChecklist(halfId, "Bước nhẹ chưa xong", 1, false, 1);
        var noneId = InsertTask("TT-000003", "Chưa làm gì", p, _tho.Id, Today, WorkTaskStatus.Moi);
        InsertChecklist(noneId, "Bước 1", 0, false, 1);

        var (byStatus, _) = Svc().ListTasks(new TaskFilter { SortBy = TaskSortColumn.Status, PageSize = 50 });
        Assert.Equal(new[] { "TT-000003", "TT-000002", "TT-000001" }, byStatus.Select(t => t.Code).ToArray());
        var (byPercentDesc, _) = Svc().ListTasks(new TaskFilter { SortBy = TaskSortColumn.Percent, SortDescending = true, PageSize = 50 });
        // % có trọng số: TT-000001 = 100%, TT-000002 = 75% (3/4), TT-000003 = 0%.
        Assert.Equal(new[] { "TT-000001", "TT-000002", "TT-000003" }, byPercentDesc.Select(t => t.Code).ToArray());
        Assert.Equal(75, byPercentDesc[1].ChecklistPercent);
    }

    [Fact]
    public void ListTasks_Pagination_ReturnsPageTwoAndTotal()
    {
        var p = InsertProject("DA-000001", "CT A");
        for (var i = 1; i <= 5; i++)
            InsertTask($"TT-00000{i}", $"Việc {i}", p, _tho.Id, Today.AddDays(i));

        var (page1, total) = Svc().ListTasks(new TaskFilter { Page = 1, PageSize = 2 });
        var (page2, _) = Svc().ListTasks(new TaskFilter { Page = 2, PageSize = 2 });
        Assert.Equal(5, total);
        Assert.Equal(2, page1.Count);
        Assert.Equal(2, page2.Count);
        Assert.Empty(page1.Select(t => t.Id).Intersect(page2.Select(t => t.Id)));
    }

    // ---------- TodayFor (S0) ----------

    [Fact]
    public void TodayFor_GroupsOverdueTodayUpcoming_AndWaitingRegardlessOfDueDate()
    {
        var p = InsertProject("DA-000001", "CT A");
        InsertTask("TT-000001", "Quá hạn", p, _tho.Id, Today.AddDays(-1), WorkTaskStatus.DangLam);
        InsertTask("TT-000002", "Hôm nay", p, _tho.Id, Today, WorkTaskStatus.Moi);
        InsertTask("TT-000003", "Sắp tới 2 ngày", p, _tho.Id, Today.AddDays(2), WorkTaskStatus.Moi);
        InsertTask("TT-000004", "Chờ nghiệm thu hạn xa", p, _tho.Id, Today.AddDays(30), WorkTaskStatus.ChoNghiemThu);
        InsertTask("TT-000005", "Xa quá 3 ngày", p, _tho.Id, Today.AddDays(10), WorkTaskStatus.Moi);

        var (over, today, upcoming) = Svc().TodayFor(_tho.Id);
        Assert.Single(over);
        Assert.Equal("TT-000001", over[0].Code);
        Assert.Single(today);
        Assert.Equal("TT-000002", today[0].Code);
        // Sắp tới (≤ 3 ngày) + mọi việc chờ nghiệm thu (F6) — việc hạn +10 ngày không có.
        Assert.Equal(new[] { "TT-000003", "TT-000004" }, upcoming.Select(t => t.Code).OrderBy(c => c).ToArray());
    }

    [Fact]
    public void TodayFor_ExcludesCompletedCancelledAndOtherUsersTasks()
    {
        var p = InsertProject("DA-000001", "CT A");
        InsertTask("TT-000001", "Đã xong hôm nay", p, _tho.Id, Today, WorkTaskStatus.HoanThanh);
        InsertTask("TT-000002", "Đã hủy hôm nay", p, _tho.Id, Today, WorkTaskStatus.Huy);
        InsertTask("TT-000003", "Việc của người khác", p, _tho2.Id, Today, WorkTaskStatus.Moi);

        var (over, today, upcoming) = Svc().TodayFor(_tho.Id);
        Assert.Empty(over);
        Assert.Empty(today);
        Assert.Empty(upcoming);
    }

    // Việc 150 (F9/R11) — test khóa: lọc quá hạn + nhóm S0 theo ngày VN.
    // Seed bằng LocalDate.Today() (ngày VN thật) nên test đúng ở mọi giờ chạy:
    // với code cũ (ngày UTC), trong khung 00:00–07:00 VN, việc hạn VN-hôm-qua
    // (= UTC-hôm-nay) KHÔNG vào nhóm quá hạn → test fail; sau sửa thì pass.
    [Fact]
    public void ListTasks_OverdueFilter_UsesVnDate()
    {
        var p = InsertProject("DA-150-1", "CT 150-1");
        var vnToday = LocalDate.Today();
        var overdueId = InsertTask("TT-150-1A", "Quá hạn VN-hôm-qua", p, _tho.Id, vnToday.AddDays(-1), WorkTaskStatus.DangLam);
        InsertTask("TT-150-1B", "Hạn VN-hôm-nay", p, _tho.Id, vnToday, WorkTaskStatus.Moi);
        InsertTask("TT-150-1C", "Quá hạn đã xong", p, _tho.Id, vnToday.AddDays(-2), WorkTaskStatus.HoanThanh);

        var (items, _) = Svc().ListTasks(new TaskFilter { Overdue = true, PageSize = 100 });
        Assert.Equal(new[] { "TT-150-1A" }, items.Select(t => t.Code).ToArray());
        Assert.Equal(overdueId, items[0].Id);
        Assert.True(items[0].IsOverdue);
    }

    [Fact]
    public void TodayFor_GroupsByVnDate()
    {
        var p = InsertProject("DA-150-2", "CT 150-2");
        var vnToday = LocalDate.Today();
        InsertTask("TT-150-2A", "Quá hạn VN-hôm-qua", p, _tho.Id, vnToday.AddDays(-1), WorkTaskStatus.DangLam);
        InsertTask("TT-150-2B", "Hạn VN-hôm-nay", p, _tho.Id, vnToday, WorkTaskStatus.Moi);
        InsertTask("TT-150-2C", "Sắp tới VN-ngày-mai", p, _tho.Id, vnToday.AddDays(1), WorkTaskStatus.Moi);

        var (over, today, upcoming) = Svc().TodayFor(_tho.Id);
        Assert.Equal(new[] { "TT-150-2A" }, over.Select(t => t.Code).ToArray());
        Assert.Equal(new[] { "TT-150-2B" }, today.Select(t => t.Code).ToArray());
        Assert.Equal(new[] { "TT-150-2C" }, upcoming.Select(t => t.Code).ToArray());
    }

    // ---------- MoveStage (Kanban kéo-thả) ----------

    [Fact]
    public void MoveStage_ChangesStageAndWritesAuditLog()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today, stage: Stage.KhaoSat);

        Svc().MoveStage(_manager, id, Stage.ThietKe);
        Assert.Equal(Stage.ThietKe, Svc().GetTask(id)!.Stage);
        Assert.Equal(1, AuditCount(id));
        var action = TestDbHelper.ScalarString(_db.Conn, $"SELECT Action FROM AuditLog WHERE TaskId = {id};");
        Assert.Equal("đổi giai đoạn", action);
    }

    [Fact]
    public void MoveStage_SameStage_NoAuditRow()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today, stage: Stage.KhaoSat);

        Svc().MoveStage(_manager, id, Stage.KhaoSat);
        Assert.Equal(0, AuditCount(id));
    }

    [Fact]
    public void MoveStage_NonAssignerNonManager_Blocked()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today, stage: Stage.KhaoSat);

        // _tho2 không phải người giao, không phải Quản lý, không phải người làm chính
        // của việc này theo quy tắc sửa việc cũ (chỉ người giao / Quản lý).
        Assert.Throws<RuleException>(() => Svc().MoveStage(_tho2, id, Stage.ThietKe));
        Assert.Equal(Stage.KhaoSat, Svc().GetTask(id)!.Stage);
    }

    [Fact]
    public void MoveStage_Assigner_CanMove()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today, stage: Stage.KhaoSat, assignerId: _tho.Id);

        Svc().MoveStage(_tho, id, Stage.BaoGia);
        Assert.Equal(Stage.BaoGia, Svc().GetTask(id)!.Stage);
    }

    [Fact]
    public void MoveStage_UnknownTask_Throws()
    {
        Assert.Throws<RuleException>(() => Svc().MoveStage(_manager, 999999, Stage.ThietKe));
    }

    // ---------- UpdatePriority (Eisenhower kéo-thả) ----------

    [Fact]
    public void UpdatePriority_ChangesPriorityAndWritesAuditLog()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today, priority: Priority.Thap);

        Svc().UpdatePriority(_manager, id, Priority.Cao);
        Assert.Equal(Priority.Cao, Svc().GetTask(id)!.Priority);
        Assert.Equal(1, AuditCount(id));
    }

    [Fact]
    public void UpdatePriority_SamePriority_NoAuditRow()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today, priority: Priority.Cao);

        Svc().UpdatePriority(_manager, id, Priority.Cao);
        Assert.Equal(0, AuditCount(id));
    }

    // ---------- StartTask / SubmitForApproval (3 nút hành động S0) ----------

    [Fact]
    public void StartTask_MoiToDangLam_ByAssignee()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today, WorkTaskStatus.Moi);

        Svc().StartTask(_tho, id);
        Assert.Equal(WorkTaskStatus.DangLam, Svc().GetTask(id)!.Status);
        Assert.Equal(1, AuditCount(id));
    }

    [Fact]
    public void StartTask_AlreadyStarted_Throws()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today, WorkTaskStatus.DangLam);

        Assert.Throws<RuleException>(() => Svc().StartTask(_tho, id));
    }

    [Fact]
    public void SubmitForApproval_BlockedWithoutAfterPhoto()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today, WorkTaskStatus.DangLam, stage: Stage.LapDatGo);

        var reason = Svc().SubmitApprovalBlockReason(id);
        Assert.NotNull(reason);
        Assert.Contains("ảnh sau", reason!);
        Assert.Throws<RuleException>(() => Svc().SubmitForApproval(_tho, id));
    }

    [Fact]
    public void SubmitForApproval_HiddenWork_BlockedWithoutBeforePhoto()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc ẩn", p, _tho.Id, Today, WorkTaskStatus.DangLam, stage: Stage.ThiCongTho);
        InsertPhoto(id, PhotoKind.Sau);

        var reason = Svc().SubmitApprovalBlockReason(id);
        Assert.NotNull(reason);
        Assert.Contains("ảnh Trước", reason!);
    }

    [Fact]
    public void SubmitForApproval_WithPhotos_MovesToWaiting()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc ẩn", p, _tho.Id, Today, WorkTaskStatus.DangLam, stage: Stage.ThiCongTho);
        InsertPhoto(id, PhotoKind.Truoc);
        InsertPhoto(id, PhotoKind.Sau);

        Assert.Null(Svc().SubmitApprovalBlockReason(id));
        Svc().SubmitForApproval(_tho, id);
        Assert.Equal(WorkTaskStatus.ChoNghiemThu, Svc().GetTask(id)!.Status);
    }

    // ---------- AddPhoto ----------

    [Fact]
    public void AddPhoto_TooLarge_Throws()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today, WorkTaskStatus.DangLam);
        var max = _db.LoadSettings().MaxPhotoBytes;

        Assert.Throws<RuleException>(() =>
            Svc().AddPhoto(_tho, id, "TT-000001/a.jpg", PhotoKind.Trong, max + 1, "", DateTime.UtcNow));
    }

    [Fact]
    public void AddPhoto_Valid_InsertsRow()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today, WorkTaskStatus.DangLam);

        var photo = Svc().AddPhoto(_tho, id, "TT-000001/a.jpg", PhotoKind.Sau, 1000, "", DateTime.UtcNow);
        Assert.True(photo.Id > 0);
        Assert.Equal(PhotoKind.Sau, photo.Kind);
        Assert.Equal(1, TestDbHelper.ScalarLong(_db.Conn, $"SELECT COUNT(*) FROM Photos WHERE TaskId = {id};"));
    }

    // ---------- Logic thuần: Kanban / Workload / Eisenhower ----------

    [Fact]
    public void KanbanColumns_FourColumns_TwoStagesEach()
    {
        Assert.Equal(4, KanbanColumns.All.Length);
        Assert.True(KanbanColumns.All.All(c => c.Stages.Length == 2));
        Assert.Equal(8, KanbanColumns.All.SelectMany(c => c.Stages).Distinct().Count());
        Assert.Equal(KanbanColumn.ChuanBi, KanbanColumns.ColumnOf(Stage.KhaoSat));
        Assert.Equal(KanbanColumn.ChuanBi, KanbanColumns.ColumnOf(Stage.ThietKe));
        Assert.Equal(KanbanColumn.HoanThienVaBanGiao, KanbanColumns.ColumnOf(Stage.NghiemThu));
        Assert.Equal(Stage.ThiCongTho, KanbanColumns.DefaultStage(KanbanColumn.ThiCong));
        Assert.Equal("Chuẩn bị", KanbanColumns.NameOf(KanbanColumn.ChuanBi));
    }

    [Fact]
    public void Workload_CountForDay_OnlyDangLamDueThatDay()
    {
        var tasks = new List<WorkTask>
        {
            new() { AssigneeId = 2, Status = WorkTaskStatus.DangLam, DueDate = Today },
            new() { AssigneeId = 2, Status = WorkTaskStatus.Moi, DueDate = Today },
            new() { AssigneeId = 2, Status = WorkTaskStatus.DangLam, DueDate = Today.AddDays(1) },
            new() { AssigneeId = 3, Status = WorkTaskStatus.DangLam, DueDate = Today },
            new() { AssigneeId = 2, Status = WorkTaskStatus.ChoNghiemThu, DueDate = Today },
        };
        Assert.Equal(1, Workload.CountForDay(tasks, 2, Today));
        Assert.Equal(1, Workload.CountForDay(tasks, 2, Today.AddDays(1)));
        Assert.Equal(1, Workload.CountForDay(tasks, 3, Today));
    }

    [Fact]
    public void Workload_LevelOf_Thresholds()
    {
        Assert.Equal(WorkloadLevel.Normal, Workload.LevelOf(3, 3));
        Assert.Equal(WorkloadLevel.Over, Workload.LevelOf(4, 3));
        Assert.Equal(WorkloadLevel.Severe, Workload.LevelOf(5, 3));
        Assert.Equal(WorkloadLevel.Normal, Workload.LevelOf(1, 0));
        Assert.Equal(7, Workload.DaysShown);
        Assert.Equal(3, Workload.DefaultDailyThreshold);
    }

    [Fact]
    public void Eisenhower_QuadrantOf_FourQuadrants()
    {
        var urgentHigh = new WorkTask { Priority = Priority.Cao, DueDate = Today };
        var laterHigh = new WorkTask { Priority = Priority.Cao, DueDate = Today.AddDays(10) };
        var urgentLow = new WorkTask { Priority = Priority.Thuong, DueDate = Today.AddDays(-1) };
        var laterLow = new WorkTask { Priority = Priority.Thap, DueDate = Today.AddDays(10) };
        Assert.Equal(EisenhowerQuadrant.Q1, Eisenhower.QuadrantOf(urgentHigh, Today));
        Assert.Equal(EisenhowerQuadrant.Q2, Eisenhower.QuadrantOf(laterHigh, Today));
        Assert.Equal(EisenhowerQuadrant.Q3, Eisenhower.QuadrantOf(urgentLow, Today));
        Assert.Equal(EisenhowerQuadrant.Q4, Eisenhower.QuadrantOf(laterLow, Today));
        Assert.Equal(Priority.Cao, Eisenhower.PriorityForQuadrant(EisenhowerQuadrant.Q1));
        Assert.Equal(Priority.Cao, Eisenhower.PriorityForQuadrant(EisenhowerQuadrant.Q2));
        Assert.Equal(Priority.Thuong, Eisenhower.PriorityForQuadrant(EisenhowerQuadrant.Q3));
        Assert.Equal(Priority.Thap, Eisenhower.PriorityForQuadrant(EisenhowerQuadrant.Q4));
    }

    // ---------- W6 (việc 130, bổ sung (b)): lọc ngày hoàn thành cắt theo giờ VN ----------

    // Mốc biên VN (mẫu STD-N4 việc 128, như vòng F việc 129): 17:00 UTC 31/12/2026
    // = 00:00 VN 01/01/2027; 23:59 UTC 31/12 = 06:59 VN 01/01; 16:59 UTC 31/12
    // = 23:59 VN 31/12. Code cũ date(CompletedAtUtc) UTC xếp cả 3 mốc vào 31/12.
    [Fact]
    public void ListTasks_CompletedFilter_VnBoundary()
    {
        var p = InsertProject("DA-W6A", "CT W6A");
        var jan1MidnightVn = new DateTime(2026, 12, 31, 17, 0, 0, DateTimeKind.Utc);
        var jan1MorningVn = new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc);
        var dec31LateVn = new DateTime(2026, 12, 31, 16, 59, 0, DateTimeKind.Utc);
        InsertTask("TT-W6A1", "Xong 00:00 VN 01/01", p, _tho.Id, Today,
            WorkTaskStatus.HoanThanh, completedAtUtc: jan1MidnightVn);
        InsertTask("TT-W6A2", "Xong 06:59 VN 01/01", p, _tho.Id, Today,
            WorkTaskStatus.HoanThanh, completedAtUtc: jan1MorningVn);
        InsertTask("TT-W6A3", "Xong 23:59 VN 31/12", p, _tho.Id, Today,
            WorkTaskStatus.HoanThanh, completedAtUtc: dec31LateVn);

        var (jan1, jan1Total) = Svc().ListTasks(new TaskFilter
        {
            CompletedFrom = new DateOnly(2027, 1, 1),
            CompletedTo = new DateOnly(2027, 1, 1),
            PageSize = 50,
        });
        Assert.Equal(2, jan1Total);
        Assert.DoesNotContain(jan1, t => t.Code == "TT-W6A3");
        var (dec31, dec31Total) = Svc().ListTasks(new TaskFilter
        {
            CompletedFrom = new DateOnly(2026, 12, 31),
            CompletedTo = new DateOnly(2026, 12, 31),
            PageSize = 50,
        });
        Assert.Equal(1, dec31Total);
        Assert.Equal("TT-W6A3", dec31[0].Code);
    }
}
