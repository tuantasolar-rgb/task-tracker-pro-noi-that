using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R6 — S3 Chi tiết việc + S5 Tạo/sửa việc: công thức % checklist trọng số dùng
// chung (1 hàm trong TaskService), checklist (thêm/tick/đổi trọng số), cửa ảnh
// nghiệm thu qua SubmitApprovalBlockReason (thực thi ở S3), LaborCost (mặc định
// 0 + quyền sửa theo vai trò + tổng theo dự án), CreateTask/UpdateTask (S5),
// vật tư + lịch sử của việc, F6-S3 (việc không tồn tại).
// Test viết TRƯỚC code (đỏ).
public sealed class R6TaskServiceTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly TaskState _tasks;
    private readonly User _manager;
    private readonly User _giamsat;
    private readonly User _tho;
    private readonly User _tho2;

    public R6TaskServiceTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        _tasks = AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        var users = new UserService(_db);
        _giamsat = users.Add(_manager, "Chị Giám sát", (long)Role.GiamSat);
        _tho = users.Add(_manager, "Anh Thợ", (long)Role.Tho);
        _tho2 = users.Add(_manager, "Bình Thợ", (long)Role.Tho);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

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
        Stage stage = Stage.KhaoSat, long? assignerId = null, double laborCost = 0)
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc,
                LaborCost, SampleBatchId)
            VALUES ($c, $t, '', $p, 'Bếp', $st, $ag, $ae, NULL, $pr, $s, NULL, $dd, $now, $now, NULL, $lc, NULL);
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
        cmd.Parameters.AddWithValue("$lc", laborCost);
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

    private TaskInput ValidInput(long projectId, long assigneeId) => new()
    {
        Title = "Lắp tủ bếp",
        Description = "Tủ gỗ sồi",
        ProjectId = projectId,
        Location = "Bếp",
        Stage = Stage.LapDatGo,
        AssigneeId = assigneeId,
        Priority = Priority.Thuong,
        DueDate = Today.AddDays(5),
        LaborCost = 0,
    };

    // ---------- Công thức % checklist trọng số dùng chung ----------

    [Fact]
    public void WeightedPercent_ZeroTotal_ReturnsZero()
    {
        Assert.Equal(0, TaskService.WeightedChecklistPercent(0, 0));
    }

    [Fact]
    public void WeightedPercent_WeightedSum_RoundsToInt()
    {
        Assert.Equal(75, TaskService.WeightedChecklistPercent(3, 4));
        Assert.Equal(33, TaskService.WeightedChecklistPercent(1, 3));
        Assert.Equal(100, TaskService.WeightedChecklistPercent(5, 5));
        Assert.Equal(0, TaskService.WeightedChecklistPercent(0, 4));
    }

    [Fact]
    public void WeightedPercent_FromItems_UsesWeights()
    {
        var items = new List<ChecklistItem>
        {
            new() { Title = "Nặng xong", Weight = 3, IsDone = true },
            new() { Title = "Nhẹ chưa", Weight = 1, IsDone = false },
        };
        Assert.Equal(75, TaskService.WeightedChecklistPercent(items));
        Assert.Equal(0, TaskService.WeightedChecklistPercent(new List<ChecklistItem>()));
    }

    [Fact]
    public void GetTask_ChecklistPercent_MatchesSharedFormula()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);
        InsertChecklist(id, "Bước nặng xong", 0, true, 3);
        InsertChecklist(id, "Bước nhẹ chưa", 1, false, 1);

        var task = Svc().GetTask(id)!;
        Assert.Equal(75, task.ChecklistPercent);
        Assert.Equal(TaskService.WeightedChecklistPercent(task.ChecklistDone, task.ChecklistTotal),
            task.ChecklistPercent);
    }

    // ---------- Checklist: đọc / thêm / tick / trọng số ----------

    [Fact]
    public void ListChecklist_ReturnsInOrder()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);
        InsertChecklist(id, "Bước 2", 1, false, 2);
        InsertChecklist(id, "Bước 1", 0, true, 1);

        var items = Svc().ListChecklist(id);
        Assert.Equal(new[] { "Bước 1", "Bước 2" }, items.Select(i => i.Title).ToArray());
        Assert.Equal(2, items[1].Weight);
    }

    [Fact]
    public void AddChecklistItem_Valid_CreatesWithWeight()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);

        var item = Svc().AddChecklistItem(_tho, id, "Đo đạc lại", 4);
        Assert.True(item.Id > 0);
        Assert.Equal(4, item.Weight);
        Assert.False(item.IsDone);
        Assert.Single(Svc().ListChecklist(id));
    }

    [Fact]
    public void AddChecklistItem_BadWeightOrEmptyTitle_Throws()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);

        Assert.Throws<RuleException>(() => Svc().AddChecklistItem(_tho, id, "Bước", 0));
        Assert.Throws<RuleException>(() => Svc().AddChecklistItem(_tho, id, "Bước", 6));
        Assert.Throws<RuleException>(() => Svc().AddChecklistItem(_tho, id, "   ", 1));
        Assert.Throws<RuleException>(() => Svc().AddChecklistItem(_tho, 999999, "Bước", 1));
    }

    [Fact]
    public void SetChecklistDone_TogglesAndUpdatesPercent()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);
        var item = Svc().AddChecklistItem(_tho, id, "Bước nặng", 3);
        Svc().AddChecklistItem(_tho, id, "Bước nhẹ", 1);
        Assert.Equal(0, Svc().GetTask(id)!.ChecklistPercent);

        Svc().SetChecklistDone(_tho, item.Id, true);
        Assert.Equal(75, Svc().GetTask(id)!.ChecklistPercent);
        Assert.True(Svc().ListChecklist(id)[0].IsDone);
        Svc().SetChecklistDone(_tho, item.Id, false);
        Assert.Equal(0, Svc().GetTask(id)!.ChecklistPercent);
    }

    [Fact]
    public void SetChecklistWeight_Valid_UpdatesAndRecalculates()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);
        var done = Svc().AddChecklistItem(_tho, id, "Đã xong", 1);
        Svc().AddChecklistItem(_tho, id, "Chưa xong", 1);
        Svc().SetChecklistDone(_tho, done.Id, true);
        Assert.Equal(50, Svc().GetTask(id)!.ChecklistPercent);

        Svc().SetChecklistWeight(_manager, done.Id, 3);
        Assert.Equal(75, Svc().GetTask(id)!.ChecklistPercent);
    }

    [Fact]
    public void SetChecklistWeight_OutOfRange_Throws()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);
        var item = Svc().AddChecklistItem(_tho, id, "Bước", 1);

        Assert.Throws<RuleException>(() => Svc().SetChecklistWeight(_manager, item.Id, 0));
        Assert.Throws<RuleException>(() => Svc().SetChecklistWeight(_manager, item.Id, 6));
        Assert.Throws<RuleException>(() => Svc().SetChecklistWeight(_manager, 999999, 3));
    }

    [Fact]
    public void SetChecklistDone_Outsider_Blocked()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);
        var item = Svc().AddChecklistItem(_tho, id, "Bước", 1);

        Assert.Throws<RuleException>(() => Svc().SetChecklistDone(_tho2, item.Id, true));
        Assert.False(Svc().ListChecklist(id)[0].IsDone);
    }

    // ---------- Cửa ảnh nghiệm thu (thực thi ở S3) ----------

    [Fact]
    public void SubmitApprovalBlockReason_S3_HiddenWorkNeedsBeforePhoto()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc ẩn", p, _tho.Id, Today,
            WorkTaskStatus.DangLam, stage: Stage.ThiCongTho);
        InsertPhoto(id, PhotoKind.Sau);

        var reason = Svc().SubmitApprovalBlockReason(id);
        Assert.NotNull(reason);
        Assert.Contains("ảnh Trước", reason!);
    }

    [Fact]
    public void SubmitApprovalBlockReason_S3_FullPhotos_AllowsSubmit()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc ẩn", p, _tho.Id, Today,
            WorkTaskStatus.DangLam, stage: Stage.ThiCongTho);
        InsertPhoto(id, PhotoKind.Truoc);
        InsertPhoto(id, PhotoKind.Sau);

        Assert.Null(Svc().SubmitApprovalBlockReason(id));
        Svc().SubmitForApproval(_tho, id);
        Assert.Equal(WorkTaskStatus.ChoNghiemThu, Svc().GetTask(id)!.Status);
    }

    // ---------- LaborCost: mặc định 0 + quyền + tổng dự án ----------

    [Fact]
    public void CreateTask_DefaultLaborCost_IsZero()
    {
        var p = InsertProject("DA-000001", "CT A");

        var task = Svc().CreateTask(_manager, ValidInput(p, _tho.Id));
        Assert.Equal(0, task.LaborCost);
        Assert.Equal(0, Svc().GetTask(task.Id)!.LaborCost);
    }

    [Fact]
    public void CreateTask_WithLaborCost_StoresValue()
    {
        var p = InsertProject("DA-000001", "CT A");
        var input = ValidInput(p, _tho.Id);
        input.LaborCost = 1500000;

        var task = Svc().CreateTask(_manager, input);
        Assert.Equal(1500000, task.LaborCost);
        Assert.Equal(1500000, Svc().GetTask(task.Id)!.LaborCost);
    }

    [Fact]
    public void CreateTask_ThoSettingLaborCost_Blocked()
    {
        var p = InsertProject("DA-000001", "CT A");
        var input = ValidInput(p, _tho.Id);
        input.LaborCost = 100000;

        Assert.Throws<RuleException>(() => Svc().CreateTask(_tho, input));
    }

    [Fact]
    public void CreateTask_GiamSatSettingLaborCost_Allowed()
    {
        var p = InsertProject("DA-000001", "CT A");
        var input = ValidInput(p, _tho.Id);
        input.LaborCost = 200000;

        var task = Svc().CreateTask(_giamsat, input);
        Assert.Equal(200000, task.LaborCost);
    }

    [Fact]
    public void UpdateLaborCost_Tho_Blocked_GiamSatAndManager_Allowed()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);

        Assert.Throws<RuleException>(() => Svc().UpdateLaborCost(_tho, id, 500000));
        Assert.Equal(0, Svc().GetTask(id)!.LaborCost);
        Svc().UpdateLaborCost(_giamsat, id, 500000);
        Assert.Equal(500000, Svc().GetTask(id)!.LaborCost);
        Svc().UpdateLaborCost(_manager, id, 750000);
        Assert.Equal(750000, Svc().GetTask(id)!.LaborCost);
        Assert.Equal(2, AuditCount(id));
    }

    [Fact]
    public void UpdateLaborCost_Negative_Throws()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);

        Assert.Throws<RuleException>(() => Svc().UpdateLaborCost(_manager, id, -1));
        Assert.Throws<RuleException>(() => Svc().CreateTask(_manager,
            new TaskInput
            {
                Title = "Việc",
                ProjectId = p,
                AssigneeId = _tho.Id,
                DueDate = Today.AddDays(1),
                LaborCost = -100,
            }));
    }

    [Fact]
    public void TotalLaborCostByProject_SumsTasks()
    {
        var pA = InsertProject("DA-000001", "CT A");
        var pB = InsertProject("DA-000002", "CT B");
        InsertTask("TT-000001", "Việc 1", pA, _tho.Id, Today, laborCost: 1000000);
        InsertTask("TT-000002", "Việc 2", pA, _tho.Id, Today, laborCost: 2500000);
        InsertTask("TT-000003", "Việc khác", pB, _tho.Id, Today, laborCost: 9000000);

        Assert.Equal(3500000, Svc().TotalLaborCostByProject(pA));
        Assert.Equal(9000000, Svc().TotalLaborCostByProject(pB));
        Assert.Equal(0, Svc().TotalLaborCostByProject(999999));
    }

    [Fact]
    public void CanEditLaborCost_OnlyManagerAndSupervisor()
    {
        Assert.True(TaskService.CanEditLaborCost(_manager));
        Assert.True(TaskService.CanEditLaborCost(_giamsat));
        Assert.False(TaskService.CanEditLaborCost(_tho));
    }

    // ---------- CreateTask / UpdateTask (S5) ----------

    [Fact]
    public void CreateTask_AutoCode_SequentialAndStatusMoi()
    {
        var p = InsertProject("DA-000001", "CT A");

        var first = Svc().CreateTask(_manager, ValidInput(p, _tho.Id));
        var second = Svc().CreateTask(_manager, ValidInput(p, _tho.Id));
        Assert.Equal("TT-000001", first.Code);
        Assert.Equal("TT-000002", second.Code);
        Assert.Equal(WorkTaskStatus.Moi, first.Status);
        Assert.Equal(_manager.Id, first.AssignerId);
        Assert.Equal(Stage.LapDatGo, first.Stage);
    }

    [Fact]
    public void CreateTask_InvalidInput_Throws()
    {
        var p = InsertProject("DA-000001", "CT A");

        Assert.Throws<RuleException>(() => Svc().CreateTask(_manager,
            ValidInput(p, _tho.Id) with { Title = "   " }));
        Assert.Throws<RuleException>(() => Svc().CreateTask(_manager,
            ValidInput(999999, _tho.Id)));
        Assert.Throws<RuleException>(() => Svc().CreateTask(_manager,
            ValidInput(p, 999999)));
        Assert.Throws<RuleException>(() => Svc().CreateTask(_manager,
            ValidInput(p, _tho.Id) with { DueDate = default }));
    }

    [Fact]
    public void UpdateTask_ChangesFieldsAndWritesAudit()
    {
        var p = InsertProject("DA-000001", "CT A");
        var task = Svc().CreateTask(_manager, ValidInput(p, _tho.Id));

        var input = ValidInput(p, _tho.Id) with
        {
            Title = "Lắp tủ áo",
            DueDate = Today.AddDays(9),
            LaborCost = 300000,
        };
        Svc().UpdateTask(_manager, task.Id, input);
        var after = Svc().GetTask(task.Id)!;
        Assert.Equal("Lắp tủ áo", after.Title);
        Assert.Equal(Today.AddDays(9), after.DueDate);
        Assert.Equal(300000, after.LaborCost);
        // CreateTask đã ghi 1 dòng "tạo việc" — UpdateTask thêm 1 dòng "sửa việc".
        Assert.Equal(2, AuditCount(task.Id));
        Assert.Equal(1, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT COUNT(*) FROM AuditLog WHERE TaskId = {task.Id} AND Action = 'sửa việc';"));
        Assert.Equal("sửa việc",
            TestDbHelper.ScalarString(_db.Conn, $"SELECT Action FROM AuditLog WHERE TaskId = {task.Id} ORDER BY Id DESC LIMIT 1;"));
    }

    [Fact]
    public void UpdateTask_NonAssignerTho_Blocked()
    {
        var p = InsertProject("DA-000001", "CT A");
        var task = Svc().CreateTask(_manager, ValidInput(p, _tho.Id));

        Assert.Throws<RuleException>(() => Svc().UpdateTask(_tho2, task.Id, ValidInput(p, _tho.Id)));
        Assert.Equal("Lắp tủ bếp", Svc().GetTask(task.Id)!.Title);
    }

    [Fact]
    public void UpdateTask_ThoChangingLaborCost_Blocked()
    {
        var p = InsertProject("DA-000001", "CT A");
        // Người giao là _tho (assigner) nên sửa việc được, nhưng không sửa được LaborCost.
        var task = Svc().CreateTask(_tho, ValidInput(p, _tho.Id));

        Assert.Throws<RuleException>(() => Svc().UpdateTask(_tho, task.Id,
            ValidInput(p, _tho.Id) with { LaborCost = 100000 }));
        Assert.Equal(0, Svc().GetTask(task.Id)!.LaborCost);
    }

    // ---------- Vật tư + lịch sử (S3) ----------

    [Fact]
    public void ListMaterials_EmptyThenAdd()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);

        Assert.Empty(Svc().ListMaterials(id));
        var m = Svc().AddMaterialRequest(_tho, id, "Gỗ sồi", 2, "tấm");
        Assert.True(m.Id > 0);
        Assert.Equal(MaterialStatus.DeXuat, m.Status);
        var list = Svc().ListMaterials(id);
        Assert.Single(list);
        Assert.Equal("Gỗ sồi", list[0].Name);
        Assert.Equal(2, list[0].Quantity);
    }

    [Fact]
    public void AddMaterialRequest_Invalid_Throws()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);

        Assert.Throws<RuleException>(() => Svc().AddMaterialRequest(_tho, id, "  ", 1, "cái"));
        Assert.Throws<RuleException>(() => Svc().AddMaterialRequest(_tho, id, "Gỗ", 0, "cái"));
        Assert.Throws<RuleException>(() => Svc().AddMaterialRequest(_tho2, id, "Gỗ", 1, "cái"));
    }

    [Fact]
    public void ListHistory_ReturnsAuditWithUserName()
    {
        var p = InsertProject("DA-000001", "CT A");
        var id = InsertTask("TT-000001", "Việc", p, _tho.Id, Today);

        Svc().MoveStage(_manager, id, Stage.ThietKe);
        var history = Svc().ListHistory(id);
        Assert.Single(history);
        Assert.Equal("đổi giai đoạn", history[0].Action);
        Assert.Equal(_manager.Name, history[0].UserName);
    }

    // ---------- F6-S3: việc không tồn tại ----------

    [Fact]
    public void GetTask_Unknown_ReturnsNull()
    {
        Assert.Null(Svc().GetTask(999999));
    }

    [Fact]
    public void SubmitApprovalBlockReason_Unknown_Throws()
    {
        var ex = Assert.Throws<RuleException>(() => Svc().SubmitApprovalBlockReason(999999));
        Assert.Contains("không tồn tại", ex.Message);
    }
}
