// V2-15 T10 (việc 98): chế độ xem D5 — Eisenhower (S1) + Workload (S2) + ngưỡng tải.
// Test viết ĐỎ trước, code cho xanh sau. Chỉ test logic thuần/service, không test UI
// bằng xUnit (WpfSmokeTest ở T13).
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class V215T10ViewModesTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly User _admin;
    private readonly User _worker;
    private readonly Project _project;

    public V215T10ViewModesTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v215-t10-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        _admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        _svc = new TaskService(_db, _admin);
        _worker = _svc.AddUser("Thợ An", Role.Tho);
        _project = _svc.AddProject("Nhà mẫu", "Khách A", "Hà Nội", null, null, "Quản lý");
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static WorkTask TaskWith(Priority p, DateOnly due, WorkTaskStatus status = WorkTaskStatus.DangLam, long assigneeId = 1) =>
        new() { Priority = p, DueDate = due, Status = status, AssigneeId = assigneeId };

    private WorkTask AddTask(string title, DateOnly due, long assigneeId, Priority priority = Priority.Thuong,
        WorkTaskStatus? forceStatus = null, IEnumerable<string>? checklistSteps = null)
    {
        var t = _svc.AddTask(title, _project.Id, "Phòng khách", assigneeId,
            due, null, priority, Stage.LapDatGo, "", null, checklistSteps);
        if (forceStatus is not null) _svc.ForceStatus(t.Id, forceStatus.Value);
        return _svc.GetTask(t.Id)!;
    }

    // ---------- Eisenhower: phân loại 4 ô (ưu tiên × gấp) ----------

    [Fact]
    public void IsUrgent_OverdueOrDueWithin2Days_True()
    {
        Assert.True(Eisenhower.IsUrgent(TaskWith(Priority.Thuong, Today.AddDays(-1)), Today));
        Assert.True(Eisenhower.IsUrgent(TaskWith(Priority.Thuong, Today), Today));
        Assert.True(Eisenhower.IsUrgent(TaskWith(Priority.Thuong, Today.AddDays(2)), Today));
    }

    [Fact]
    public void IsUrgent_DueIn3DaysOrLater_False()
    {
        Assert.False(Eisenhower.IsUrgent(TaskWith(Priority.Thuong, Today.AddDays(3)), Today));
        Assert.False(Eisenhower.IsUrgent(TaskWith(Priority.Thuong, Today.AddDays(30)), Today));
    }

    [Fact]
    public void QuadrantOf_HighPriorityAndUrgent_Q1()
    {
        Assert.Equal(EisenhowerQuadrant.Q1, Eisenhower.QuadrantOf(TaskWith(Priority.Cao, Today.AddDays(-5)), Today));
        Assert.Equal(EisenhowerQuadrant.Q1, Eisenhower.QuadrantOf(TaskWith(Priority.Cao, Today.AddDays(2)), Today));
    }

    [Fact]
    public void QuadrantOf_HighPriorityAndNotUrgent_Q2()
    {
        Assert.Equal(EisenhowerQuadrant.Q2, Eisenhower.QuadrantOf(TaskWith(Priority.Cao, Today.AddDays(3)), Today));
        Assert.Equal(EisenhowerQuadrant.Q2, Eisenhower.QuadrantOf(TaskWith(Priority.Cao, Today.AddDays(30)), Today));
    }

    [Fact]
    public void QuadrantOf_NotHighPriorityAndUrgent_Q3()
    {
        Assert.Equal(EisenhowerQuadrant.Q3, Eisenhower.QuadrantOf(TaskWith(Priority.Thuong, Today.AddDays(-1)), Today));
        Assert.Equal(EisenhowerQuadrant.Q3, Eisenhower.QuadrantOf(TaskWith(Priority.Thap, Today.AddDays(2)), Today));
    }

    [Fact]
    public void QuadrantOf_NotHighPriorityAndNotUrgent_Q4()
    {
        Assert.Equal(EisenhowerQuadrant.Q4, Eisenhower.QuadrantOf(TaskWith(Priority.Thuong, Today.AddDays(3)), Today));
        Assert.Equal(EisenhowerQuadrant.Q4, Eisenhower.QuadrantOf(TaskWith(Priority.Thap, Today.AddDays(30)), Today));
    }

    [Fact]
    public void PriorityForQuadrant_MapsToPriority()
    {
        Assert.Equal(Priority.Cao, Eisenhower.PriorityForQuadrant(EisenhowerQuadrant.Q1));
        Assert.Equal(Priority.Cao, Eisenhower.PriorityForQuadrant(EisenhowerQuadrant.Q2));
        Assert.Equal(Priority.Thuong, Eisenhower.PriorityForQuadrant(EisenhowerQuadrant.Q3));
        Assert.Equal(Priority.Thap, Eisenhower.PriorityForQuadrant(EisenhowerQuadrant.Q4));
    }

    [Fact]
    public void PriorityForQuadrant_RoundTrip_StaysInTargetQuadrant()
    {
        // Việc sau khi đổi ưu tiên theo ô đích vẫn nằm đúng ô đó
        // (khi mức gấp của nó khớp ô đích — hạn không đổi khi kéo-thả).
        var cases = new[]
        {
            (EisenhowerQuadrant.Q1, Today),
            (EisenhowerQuadrant.Q2, Today.AddDays(30)),
            (EisenhowerQuadrant.Q3, Today),
            (EisenhowerQuadrant.Q4, Today.AddDays(30)),
        };
        foreach (var (q, due) in cases)
            Assert.Equal(q, Eisenhower.QuadrantOf(
                TaskWith(Eisenhower.PriorityForQuadrant(q), due), Today));
    }

    [Fact]
    public void TitleOf_FourQuadrants_DistinctVietnameseTitles()
    {
        Assert.Equal("Q1 · Khẩn cấp & Quan trọng", Eisenhower.TitleOf(EisenhowerQuadrant.Q1));
        Assert.Equal("Q2 · Quan trọng, không khẩn", Eisenhower.TitleOf(EisenhowerQuadrant.Q2));
        Assert.Equal("Q3 · Khẩn cấp, không quan trọng", Eisenhower.TitleOf(EisenhowerQuadrant.Q3));
        Assert.Equal("Q4 · Còn lại", Eisenhower.TitleOf(EisenhowerQuadrant.Q4));
    }

    // ---------- Workload: đếm + mức tải ----------

    [Fact]
    public void CountForDay_OnlyInProgressSameUserSameDay()
    {
        var tasks = new[]
        {
            TaskWith(Priority.Thuong, Today, WorkTaskStatus.DangLam, assigneeId: 7),
            TaskWith(Priority.Cao, Today, WorkTaskStatus.DangLam, assigneeId: 7),
            TaskWith(Priority.Thuong, Today, WorkTaskStatus.Moi, assigneeId: 7),
            TaskWith(Priority.Thuong, Today, WorkTaskStatus.ChoNghiemThu, assigneeId: 7),
            TaskWith(Priority.Thuong, Today, WorkTaskStatus.HoanThanh, assigneeId: 7),
            TaskWith(Priority.Thuong, Today, WorkTaskStatus.Huy, assigneeId: 7),
            TaskWith(Priority.Thuong, Today, WorkTaskStatus.DangLam, assigneeId: 8),
            TaskWith(Priority.Thuong, Today.AddDays(1), WorkTaskStatus.DangLam, assigneeId: 7),
        };
        Assert.Equal(2, Workload.CountForDay(tasks, 7, Today));
        // Việc của người khác không tính vào người này, nhưng tính đúng cho chính người đó.
        Assert.Equal(1, Workload.CountForDay(tasks, 8, Today));
        Assert.Equal(1, Workload.CountForDay(tasks, 7, Today.AddDays(1)));
    }

    [Fact]
    public void LevelOf_DefaultThreshold3_Boundaries()
    {
        Assert.Equal(WorkloadLevel.Normal, Workload.LevelOf(0, 3));
        Assert.Equal(WorkloadLevel.Normal, Workload.LevelOf(3, 3));
        Assert.Equal(WorkloadLevel.Over, Workload.LevelOf(4, 3));
        Assert.Equal(WorkloadLevel.Severe, Workload.LevelOf(5, 3));
    }

    [Fact]
    public void LevelOf_ExactlyOneAndHalfTimes_IsOverNotSevere()
    {
        // 6 = đúng 1,5×4 → chỉ Vượt (vàng), chưa phải Quá tải nặng (đỏ); 7 mới đỏ.
        Assert.Equal(WorkloadLevel.Over, Workload.LevelOf(6, 4));
        Assert.Equal(WorkloadLevel.Severe, Workload.LevelOf(7, 4));
    }

    [Fact]
    public void LevelOf_ThresholdBelowOne_ClampedToOne()
    {
        Assert.Equal(WorkloadLevel.Normal, Workload.LevelOf(1, 0));
        Assert.Equal(WorkloadLevel.Severe, Workload.LevelOf(2, 0));
    }

    [Fact]
    public void Workload_Constants_DefaultThreshold3_SevenDays()
    {
        Assert.Equal(3, Workload.DefaultDailyThreshold);
        Assert.Equal(7, Workload.DaysShown);
    }

    // ---------- Setting ngưỡng tải (S6, nhóm "Chung") ----------

    [Fact]
    public void WorkloadThreshold_Default_Is3()
    {
        Assert.Equal(3, _svc.Settings.WorkloadDailyThreshold);
        Assert.Equal(3, new AppDb(Path.Combine(_tmp, "fresh.db")).LoadSettings().WorkloadDailyThreshold);
    }

    [Fact]
    public void WorkloadThreshold_SaveAndReload_RoundTrips()
    {
        var s = _svc.Settings;
        s.WorkloadDailyThreshold = 5;
        _svc.SaveSettings(s);
        Assert.Equal(5, _db.LoadSettings().WorkloadDailyThreshold);
    }

    [Fact]
    public void WorkloadThreshold_InvalidStoredValue_FallsBackTo3()
    {
        _db.SetSetting("WorkloadDailyThreshold", "abc");
        Assert.Equal(3, _db.LoadSettings().WorkloadDailyThreshold);
    }

    [Fact]
    public void WorkloadThreshold_StoredZero_ClampedToOne()
    {
        _db.SetSetting("WorkloadDailyThreshold", "0");
        Assert.Equal(1, _db.LoadSettings().WorkloadDailyThreshold);
    }

    // ---------- TaskFilter.DueDate (bấm ô Workload → S1 lọc người + ngày) ----------

    [Fact]
    public void ListTasks_DueDateFilter_OnlyTasksDueThatDay()
    {
        var a = AddTask("Việc hôm nay", Today, _worker.Id);
        AddTask("Việc ngày mai", Today.AddDays(1), _worker.Id);
        AddTask("Việc ngày kia", Today.AddDays(2), _worker.Id);
        var (items, total) = _svc.ListTasks(new TaskFilter { DueDate = Today });
        Assert.Equal(1, total);
        Assert.Equal(a.Id, items[0].Id);
    }

    // ---------- Sắp xếp Table (Mã / Hạn / Trạng thái / %) ----------

    [Fact]
    public void ListTasks_SortByCode_AscendingAndDescending()
    {
        var first = AddTask("Việc A", Today, _worker.Id);
        var second = AddTask("Việc B", Today, _worker.Id);
        var third = AddTask("Việc C", Today, _worker.Id);
        var (asc, _) = _svc.ListTasks(new TaskFilter { SortBy = TaskSortColumn.Code });
        Assert.Equal(new[] { first.Code, second.Code, third.Code }, asc.Select(t => t.Code).ToArray());
        var (desc, _) = _svc.ListTasks(new TaskFilter { SortBy = TaskSortColumn.Code, SortDescending = true });
        Assert.Equal(new[] { third.Code, second.Code, first.Code }, desc.Select(t => t.Code).ToArray());
    }

    [Fact]
    public void ListTasks_SortByDueDate_DefaultOrderUnchanged()
    {
        var late = AddTask("Việc muộn", Today.AddDays(5), _worker.Id);
        var early = AddTask("Việc sớm", Today.AddDays(1), _worker.Id);
        var (items, _) = _svc.ListTasks(new TaskFilter { SortBy = TaskSortColumn.DueDate });
        Assert.Equal(early.Id, items[0].Id);
        Assert.Equal(late.Id, items[1].Id);
        // Không truyền SortBy → thứ tự mặc định vẫn Hạn tăng dần như cũ.
        var (def, _) = _svc.ListTasks(new TaskFilter());
        Assert.Equal(early.Id, def[0].Id);
    }

    [Fact]
    public void ListTasks_SortByStatus_MoiBeforeHoanThanh()
    {
        var done = AddTask("Việc xong", Today, _worker.Id, forceStatus: WorkTaskStatus.HoanThanh);
        var inProgress = AddTask("Việc đang làm", Today, _worker.Id, forceStatus: WorkTaskStatus.DangLam);
        var fresh = AddTask("Việc mới", Today, _worker.Id);
        var (items, _) = _svc.ListTasks(new TaskFilter { SortBy = TaskSortColumn.Status });
        Assert.Equal(new[] { fresh.Id, inProgress.Id, done.Id }, items.Select(t => t.Id).ToArray());
    }

    [Fact]
    public void ListTasks_SortByPercent_UsesWeightedChecklistPercent()
    {
        var none = AddTask("Chưa có bước", Today, _worker.Id);
        var half = AddTask("Nửa xong", Today, _worker.Id, checklistSteps: new[] { "Bước 1", "Bước 2" });
        var full = AddTask("Xong hết", Today, _worker.Id, checklistSteps: new[] { "Bước 1" });
        var halfSteps = _svc.ListChecklist(half.Id);
        _svc.SetChecklistDone(halfSteps[0].Id, true);
        var fullSteps = _svc.ListChecklist(full.Id);
        _svc.SetChecklistDone(fullSteps[0].Id, true);
        var (desc, _) = _svc.ListTasks(new TaskFilter { SortBy = TaskSortColumn.Percent, SortDescending = true });
        Assert.Equal(new[] { full.Id, half.Id, none.Id }, desc.Select(t => t.Id).ToArray());
        var (asc, _) = _svc.ListTasks(new TaskFilter { SortBy = TaskSortColumn.Percent });
        Assert.Equal(new[] { none.Id, half.Id, full.Id }, asc.Select(t => t.Id).ToArray());
    }

    // ---------- F4 (việc 104): sắp xếp thêm Tiêu đề / Dự án / Người ----------

    [Fact]
    public void ListTasks_SortByTitle_Alphabetical()
    {
        var b = AddTask("Việc B", Today, _worker.Id);
        var a = AddTask("Việc A", Today, _worker.Id);
        var (asc, _) = _svc.ListTasks(new TaskFilter { SortBy = TaskSortColumn.Title });
        Assert.Equal(new[] { a.Id, b.Id }, asc.Select(t => t.Id).ToArray());
        var (desc, _) = _svc.ListTasks(new TaskFilter { SortBy = TaskSortColumn.Title, SortDescending = true });
        Assert.Equal(new[] { b.Id, a.Id }, desc.Select(t => t.Id).ToArray());
    }

    [Fact]
    public void ListTasks_SortByProject_ByProjectName()
    {
        // Dự án mới "An Phú" (Id lớn hơn) phải đứng trước "Nhà mẫu" theo tên A–Z,
        // chứng tỏ sắp xếp theo tên dự án, không theo ProjectId số.
        var pB = _svc.AddProject("An Phú", "Khách B", "Hà Nội", null, null, "Quản lý");
        var inB = _svc.AddTask("Việc ở B", pB.Id, "Phòng khách", _worker.Id, Today, null, Priority.Thuong, Stage.LapDatGo, "", null, null);
        var inA = AddTask("Việc ở A", Today, _worker.Id);
        var (asc, _) = _svc.ListTasks(new TaskFilter { SortBy = TaskSortColumn.Project });
        Assert.Equal(new[] { inB.Id, inA.Id }, asc.Select(t => t.Id).ToArray());
    }

    [Fact]
    public void ListTasks_SortByAssignee_ByDisplayName_NotById()
    {
        // Người sắp xếp theo TÊN HIỂN THỊ (join Users), không theo AssigneeId số:
        // "An" (Id = 3) đứng trước "Quản lý" (Id = 1) theo tên A–Z.
        var an = _svc.AddUser("An", Role.Tho);
        var forAn = AddTask("Việc của An", Today, an.Id);
        var forAdmin = AddTask("Việc của Quản lý", Today, _admin.Id);
        var forWorker = AddTask("Việc của Thợ An", Today, _worker.Id);
        var (asc, _) = _svc.ListTasks(new TaskFilter { SortBy = TaskSortColumn.Assignee });
        Assert.Equal(new[] { forAn.Id, forAdmin.Id, forWorker.Id }, asc.Select(t => t.Id).ToArray());
    }

    // ---------- UpdatePriority (kéo-thả Eisenhower) ----------

    [Fact]
    public void UpdatePriority_ChangesPriorityAndAudits()
    {
        var t = AddTask("Việc cần gấp", Today.AddDays(10), _worker.Id, Priority.Thuong);
        _svc.UpdatePriority(t.Id, Priority.Cao);
        Assert.Equal(Priority.Cao, _svc.GetTask(t.Id)!.Priority);
        Assert.Equal("đổi ưu tiên", _svc.ListHistory(t.Id, 1)[0].Action);
    }

    [Fact]
    public void UpdatePriority_SamePriority_NoOp()
    {
        var t = AddTask("Việc thường", Today, _worker.Id, Priority.Thuong);
        _svc.UpdatePriority(t.Id, Priority.Thuong);
        Assert.Equal(Priority.Thuong, _svc.GetTask(t.Id)!.Priority);
        Assert.DoesNotContain(_svc.ListHistory(t.Id), h => h.Action == "đổi ưu tiên");
    }

    [Fact]
    public void UpdatePriority_MissingTask_ThrowsRuleException()
    {
        Assert.Throws<RuleException>(() => _svc.UpdatePriority(999999, Priority.Cao));
    }
}
