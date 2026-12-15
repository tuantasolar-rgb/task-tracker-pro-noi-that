using Microsoft.Data.Sqlite;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R5 — SampleService.DeleteBatch (F-A2 §4.4) + BackupService (sao lưu/khôi phục thật)
// + AppSettings.WorkloadDailyThreshold.
// Test viết TRƯỚC code (đỏ).
public sealed class R5SampleBackupTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly TaskState _tasks;
    private readonly User _manager;
    private readonly User _tho;

    public R5SampleBackupTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        _tasks = AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        _tho = new UserService(_db).Add(_manager, "Anh Thợ", (long)Role.Tho);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private long Count(string sql) => TestDbHelper.ScalarLong(_db.Conn, sql);

    private long InsertRealProject(string code, string name)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer) VALUES ($c, $n, 'KH thật'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        return (long)cmd.ExecuteScalar()!;
    }

    private void InsertRealTask(long projectId, string code, string title)
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc,
                LaborCost, SampleBatchId)
            VALUES ($c, $t, '', $p, 'Bếp', 1, $a, $a, NULL, 1, 0, NULL, $dd, $now, $now, NULL, 0, NULL);
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$t", title);
        cmd.Parameters.AddWithValue("$p", projectId);
        cmd.Parameters.AddWithValue("$a", _manager.Id);
        cmd.Parameters.AddWithValue("$dd", DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$now", now);
        cmd.ExecuteNonQuery();
    }

    // ---------- SampleService.DeleteBatch ----------

    [Fact]
    public void DeleteBatch_Tho_BlockedByRuleException()
    {
        TestDbHelper.SeedSampleV21(_db);
        var svc = new SampleService(_db);

        var ex = Assert.Throws<RuleException>(() => svc.DeleteBatch(_tho));
        Assert.Contains("settings.manage", ex.Message);
        Assert.NotNull(new SampleDataV21(_db).GetActiveBatch());
    }

    [Fact]
    public void DeleteBatch_Manager_RemovesSampleRows_KeepsUserData()
    {
        var batch = TestDbHelper.SeedSampleV21(_db);
        var realProject = InsertRealProject("DA-000099", "CT thật");
        InsertRealTask(realProject, "TT-000099", "Việc thật");
        var svc = new SampleService(_db);

        var deleted = svc.DeleteBatch(_manager);

        // Seed V2.1 tạo: 1 dự án + 3 việc + 9 checklist + 1 thương vụ + 1 báo giá
        // + 1 nhóm + 2 hạng mục + 3 đợt thanh toán = 21 dòng mẫu.
        Assert.Equal(21, deleted);
        Assert.Null(new SampleDataV21(_db).GetActiveBatch());
        Assert.Equal(1, Count("SELECT Status FROM SampleBatches WHERE Id = " + batch!.Id + ";"));
        Assert.Equal(21, Count("SELECT DeletedCount FROM SampleBatches WHERE Id = " + batch.Id + ";"));
        Assert.Equal(0, Count("SELECT COUNT(*) FROM Projects WHERE SampleBatchId = " + batch.Id + ";"));
        Assert.Equal(0, Count("SELECT COUNT(*) FROM Tasks WHERE SampleBatchId = " + batch.Id + ";"));
        Assert.Equal(0, Count("SELECT COUNT(*) FROM ChecklistItems WHERE SampleBatchId = " + batch.Id + ";"));
        Assert.Equal(0, Count("SELECT COUNT(*) FROM Quotes;"));
        Assert.Equal(0, Count("SELECT COUNT(*) FROM Deals;"));
        Assert.Equal(0, Count("SELECT COUNT(*) FROM PaymentInstallments;"));
        Assert.Equal(1, Count("SELECT COUNT(*) FROM Projects WHERE Code = 'DA-000099';"));
        Assert.Equal(1, Count("SELECT COUNT(*) FROM Tasks WHERE Code = 'TT-000099';"));
    }

    [Fact]
    public void DeleteBatch_NoActiveBatch_Throws()
    {
        var svc = new SampleService(_db);
        Assert.Throws<RuleException>(() => svc.DeleteBatch(_manager));
    }

    [Fact]
    public void DeleteBatch_ContaminatedByRealChecklist_Blocked()
    {
        TestDbHelper.SeedSampleV21(_db);
        var sampleTask = TestDbHelper.ScalarLong(_db.Conn,
            "SELECT Id FROM Tasks WHERE SampleBatchId IS NOT NULL ORDER BY Id LIMIT 1;");
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "INSERT INTO ChecklistItems (TaskId, Title, [Order], IsDone, Weight) VALUES ($t, 'Bước thật', 99, 0, 1);";
            cmd.Parameters.AddWithValue("$t", sampleTask);
            cmd.ExecuteNonQuery();
        }

        var ex = Assert.Throws<RuleException>(() => new SampleService(_db).DeleteBatch(_manager));
        Assert.Contains("checklist thật", ex.Message);
        Assert.NotNull(new SampleDataV21(_db).GetActiveBatch());

        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "DELETE FROM ChecklistItems WHERE TaskId = $t AND Title = 'Bước thật';";
            cmd.Parameters.AddWithValue("$t", sampleTask);
            cmd.ExecuteNonQuery();
        }

        Assert.True(new SampleService(_db).DeleteBatch(_manager) > 0);
    }

    [Fact]
    public void DeleteBatch_AfterDelete_SeedAgainSucceeds()
    {
        TestDbHelper.SeedSampleV21(_db);
        new SampleService(_db).DeleteBatch(_manager);

        var batch = new SampleDataV21(_db).Seed(_manager);
        Assert.NotNull(batch);
        Assert.Equal(3, Count("SELECT COUNT(*) FROM Tasks WHERE SampleBatchId = " + batch!.Id + ";"));
    }

    // ---------- BackupService ----------

    [Fact]
    public void Backup_CreatesFile_AndSetsLastBackupAtUtc()
    {
        TestDbHelper.SeedSampleV21(_db);
        var dest = Path.Combine(Path.GetTempPath(), "ttpro-r5-backup-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            var (path, bytes, at) = new BackupService(_db).Backup(dest);
            Assert.Equal(dest, path);
            Assert.True(bytes > 0);
            Assert.True(File.Exists(dest));
            Assert.NotNull(_db.LoadSettings().LastBackupAtUtc);
            Assert.True((DateTime.UtcNow - at).TotalMinutes < 5);
            using var probe = new SqliteConnection($"Data Source={dest};Mode=ReadOnly");
            probe.Open();
            Assert.Equal(1, TestDbHelper.ScalarLong(probe, "SELECT COUNT(*) FROM Projects WHERE SampleBatchId IS NOT NULL;"));
        }
        finally
        {
            TestDbHelper.DeleteDbFiles(dest);
        }
    }

    [Fact]
    public void Restore_Overwrites_AndReopensDb()
    {
        TestDbHelper.SeedSampleV21(_db);
        var backupPath = Path.Combine(Path.GetTempPath(), "ttpro-r5-restore-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            new BackupService(_db).Backup(backupPath);
            var realProject = InsertRealProject("DA-000099", "CT thật");
            InsertRealTask(realProject, "TT-000099", "Việc thật");
            Assert.Equal(4, Count("SELECT COUNT(*) FROM Tasks;"));

            var reopened = new BackupService(_db).Restore(_manager, backupPath);
            try
            {
                Assert.Equal(3, TestDbHelper.ScalarLong(reopened.Conn, "SELECT COUNT(*) FROM Tasks;"));
                Assert.Equal(0, TestDbHelper.ScalarLong(reopened.Conn, "SELECT COUNT(*) FROM Tasks WHERE Code = 'TT-000099';"));
                Assert.Equal(1, TestDbHelper.ScalarLong(reopened.Conn, "SELECT COUNT(*) FROM SampleBatches WHERE Status = 0;"));
            }
            finally
            {
                reopened.Dispose();
            }
        }
        finally
        {
            TestDbHelper.DeleteDbFiles(backupPath);
        }
    }

    [Fact]
    public void Restore_InvalidFile_Throws()
    {
        var badPath = Path.Combine(Path.GetTempPath(), "ttpro-r5-bad-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            File.WriteAllText(badPath, "không phải cơ sở dữ liệu");
            Assert.Throws<RuleException>(() => new BackupService(_db).Restore(_manager, badPath));
            // DB hiện tại không đổi (2 người: Quản lý seed + Anh Thợ ở ctor).
            Assert.Equal(2, Count("SELECT COUNT(*) FROM Users;"));
        }
        finally
        {
            TestDbHelper.DeleteDbFiles(badPath);
        }
    }

    [Fact]
    public void Restore_Tho_BlockedByRuleException()
    {
        TestDbHelper.SeedSampleV21(_db);
        var backupPath = Path.Combine(Path.GetTempPath(), "ttpro-r5-restore-tho-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            new BackupService(_db).Backup(backupPath);
            var ex = Assert.Throws<RuleException>(() => new BackupService(_db).Restore(_tho, backupPath));
            Assert.Contains("settings.manage", ex.Message);
            Assert.NotNull(new SampleDataV21(_db).GetActiveBatch());
        }
        finally
        {
            TestDbHelper.DeleteDbFiles(backupPath);
        }
    }

    // ---------- Ngưỡng Workload (S6 → S2) ----------

    [Fact]
    public void WorkloadDailyThreshold_DefaultThree_AndRoundtrip()
    {
        Assert.Equal(3, _db.LoadSettings().WorkloadDailyThreshold);
        var settings = _db.LoadSettings();
        settings.WorkloadDailyThreshold = 5;
        _db.SaveSettings(settings);
        Assert.Equal(5, _db.LoadSettings().WorkloadDailyThreshold);
        settings.WorkloadDailyThreshold = 0;
        _db.SaveSettings(settings);
        Assert.Equal(3, _db.LoadSettings().WorkloadDailyThreshold);
    }
}
