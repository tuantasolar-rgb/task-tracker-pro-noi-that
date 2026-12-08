using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

/// <summary>V1.1: dịch vụ dữ liệu mẫu để kiểm tra (opt-in, chỉ Admin bấm nút mới chạy — KHÔNG tự seed).
/// Ràng buộc V1.1-1: R1 không tự seed · R2 không bịa số · R3 mọi dòng mẫu mang SampleBatchId
/// · R4 tạo/xóa 1 đợt trong 1 transaction · R5 chỉ Admin.
/// Nội dung 1 đợt (V1.1-3): 2 dự án, 12 việc, 4 vật tư, 9 ảnh mẫu, checklist ~36 dòng, 4 nghiệm thu
/// = 18 dòng gốc + ~49 dòng con. Ngày tháng tính tương đối theo ngày tạo (hạn −2/−1, hôm nay, +1..3, +7).
/// Ảnh mẫu là ảnh giữ chỗ do code tạo tại chỗ — hàm tạo ảnh được truyền vào từ ngoài (WPF dùng WPF
/// imaging, test dùng stub PNG tự viết tay) để Core không phụ thuộc System.Drawing/WPF.</summary>
public sealed class SampleDataService
{
    public const string Prefix = "[MẪU] ";
    public const int RootCount = 18; // 2 dự án + 12 việc + 4 vật tư

    private readonly AppDb _db;
    private readonly TaskService _tasks;
    private readonly PhotoService _photos;

    /// <summary>Hàm tạo file ảnh giữ chỗ. Nhận (thư mục đích, tên file, nhãn loại ảnh) → đường dẫn tương đối đã lưu.
    /// Phải tạo file thật trên đĩa rồi trả về relative path (vd "photos/mau_truoc_01.png").</summary>
    private readonly Func<string, string, string, string>? _placeholderImage;

    public SampleDataService(AppDb db, TaskService tasks, PhotoService photos,
        Func<string, string, string, string>? placeholderImage = null)
    {
        _db = db; _tasks = tasks; _photos = photos; _placeholderImage = placeholderImage;
    }

    // ---------- Truy vấn đợt ----------

    public SampleBatch? GetActiveBatch()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Code, CreatedAtUtc, CreatedById, Status, DeletedAtUtc, RootCount, DeletedCount FROM SampleBatches WHERE Status = 0 ORDER BY Id DESC LIMIT 1;";
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadBatch(r) : null;
    }

    public SampleBatch? GetBatch(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Code, CreatedAtUtc, CreatedById, Status, DeletedAtUtc, RootCount, DeletedCount FROM SampleBatches WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadBatch(r) : null;
    }

    public IReadOnlyList<SampleBatch> ListBatches()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Code, CreatedAtUtc, CreatedById, Status, DeletedAtUtc, RootCount, DeletedCount FROM SampleBatches ORDER BY Id DESC;";
        using var r = cmd.ExecuteReader();
        var list = new List<SampleBatch>();
        while (r.Read()) list.Add(ReadBatch(r));
        return list;
    }

    private static SampleBatch ReadBatch(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Code = r.GetString(1),
        CreatedAtUtc = DateTime.Parse(r.GetString(2)),
        CreatedById = r.GetInt64(3),
        Status = (SampleBatchStatus)r.GetInt32(4),
        DeletedAtUtc = r.IsDBNull(5) ? null : DateTime.Parse(r.GetString(5)),
        RootCount = r.GetInt32(6),
        DeletedCount = r.GetInt32(7)
    };

    // ---------- Tạo đợt ----------

    /// <summary>Tạo 1 đợt mẫu đầy đủ trong 1 transaction. Từ chối nếu đã có đợt đang bật.
    /// progress: 0..100 — gọi trong lúc tạo để UI hiện tiến độ (không khóa app).</summary>
    public SampleBatch CreateBatch(User admin, Action<int>? progress = null)
    {
        if (admin.Role != Role.QuanLy)
            throw new RuleException("Chỉ Quản lý mới được tạo dữ liệu mẫu.");
        if (GetActiveBatch() is not null)
            throw new RuleException("Đã có dữ liệu mẫu, xóa trước khi tạo lại.");

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(DateTime.Now);
        // Mã đợt MAU-YYYYMMDD-NN: NN = số đợt đã tạo trong ngày + 1 (tránh trùng khi tạo lại cùng ngày sau khi xóa).
        var datePart = today.ToString("yyyyMMdd");
        int todayCount;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM SampleBatches WHERE Code LIKE $p;";
            cmd.Parameters.AddWithValue("$p", $"MAU-{datePart}-%");
            todayCount = Convert.ToInt32(cmd.ExecuteScalar());
        }
        var code = $"MAU-{datePart}-{todayCount + 1:D2}";

        using var tx = _db.Conn.BeginTransaction();
        try
        {
            long batchId;
            using (var cmd = _db.Conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO SampleBatches (Code, CreatedAtUtc, CreatedById, Status, RootCount, DeletedCount) VALUES ($c, $t, $u, 0, $n, 0); SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("$c", code);
                cmd.Parameters.AddWithValue("$t", now.ToString("O"));
                cmd.Parameters.AddWithValue("$u", admin.Id);
                cmd.Parameters.AddWithValue("$n", RootCount);
                batchId = (long)cmd.ExecuteScalar()!;
            }

            var mgr = admin.Id;
            // 2 dự án mẫu (người phụ trách: Quản lý hiện có).
            var p1 = InsertProject(tx, batchId, "[MẪU] Căn hộ 2PN — Chung cư X", "Khách hàng mẫu A", "Chung cư X, Phòng 1201", today.AddDays(-12), today.AddDays(18), mgr);
            var p2 = InsertProject(tx, batchId, "[MẪU] Nhà phố 3 tầng — Đường Y", "Khách hàng mẫu B", "Đường Y, số 45", today.AddDays(-8), today.AddDays(25), mgr);
            progress?.Invoke(12);

            // 12 việc mẫu — mỗi việc: mã TT-, giai đoạn, trạng thái, hạn, vị trí, checklist 3 bước.
            // Nhắc việc: quá hạn 2 · hôm nay 2 · sắp tới (+1..3) 3 · xa hơn (+7) 1 · đã xong 3 · đã hủy 1.
            var defs = new[]
            {
                // (dự án, tiêu đề, vị trí, giai đoạn, trạng thái, hạn, checklist-tick)
                // Việc [0] là việc ẩn (giai đoạn ThiCongTho = điện nước đi ngầm — xem StageNames.IsHiddenWork).
                (p1, "[MẪU] Đi dây điện âm tường phòng khách", "Phòng khách", Stage.ThiCongTho, WorkTaskStatus.Moi, today.AddDays(-2), 0),
                (p2, "[MẪU] Lắp ống nước tầng 1", "Tầng 1", Stage.ThiCongTho, WorkTaskStatus.Moi, today.AddDays(-1), 0),
                (p1, "[MẪU] Đóng trần thạch cao phòng khách", "Phòng khách", Stage.ThiCongTho, WorkTaskStatus.DangLam, today, 1),
                (p1, "[MẪU] Lát gạch men bếp 60×60", "Bếp", Stage.HoanThien, WorkTaskStatus.DangLam, today.AddDays(1), 2),
                (p2, "[MẪU] Lắp tủ bếp gỗ công nghiệp", "Tầng 1", Stage.LapDatGo, WorkTaskStatus.DangLam, today.AddDays(2), 1),
                (p2, "[MẪU] Lắp sàn gỗ phòng ngủ tầng 2", "Tầng 2", Stage.LapDatGo, WorkTaskStatus.DangLam, today.AddDays(3), 2),
                (p1, "[MẪU] Sơn lót tường phòng ngủ", "Phòng ngủ", Stage.HoanThien, WorkTaskStatus.ChoNghiemThu, today, 3),
                (p2, "[MẪU] Lắp đèn sân thượng", "Sân thượng", Stage.HoanThien, WorkTaskStatus.ChoNghiemThu, today.AddDays(7), 3),
                (p1, "[MẪU] Lắp cửa phòng ngủ", "Phòng ngủ", Stage.LapDatGo, WorkTaskStatus.HoanThanh, today.AddDays(-3), 3),
                (p2, "[MẪU] Chống thấm sân thượng", "Sân thượng", Stage.ThiCongTho, WorkTaskStatus.HoanThanh, today.AddDays(-4), 3),
                (p1, "[MẪU] Vệ sinh bàn giao căn hộ", "Phòng khách", Stage.HoanThien, WorkTaskStatus.HoanThanh, today.AddDays(-1), 3),
                (p2, "[MẪU] Sơn lại mặt tiền (hủy do đổi phương án)", "Tầng 1", Stage.HoanThien, WorkTaskStatus.Huy, today.AddDays(-5), 0),
            };

            var taskIds = new List<long>(12);
            for (var i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                var due = d.Item6;
                var t = InsertTask(tx, batchId, d.Item1, d.Item2, d.Item3, d.Item4, d.Item5,
                    mgr, mgr, due, due.AddDays(-3));
                taskIds.Add(t);

                // Checklist 3 bước/việc: việc Hoàn thành/Chờ nghiệm thu tick 3/3, Đang làm tick 1–2/3, Mới/Hủy 0/3.
                var steps = ChecklistSteps(d.Item2);
                for (var s = 0; s < 3; s++)
                {
                    var done = s < d.Item7;
                    InsertChecklist(tx, batchId, t, steps[s], s + 1, done, mgr, now, due);
                }
                progress?.Invoke(12 + (i + 1) * 4);
            }

            // 4 vật tư mẫu: 2 Đề xuất · 1 Đã duyệt · 1 Thiếu (gạch men thiếu 20 m²).
            InsertMaterial(tx, batchId, taskIds[3], "[MẪU] Gạch men 60×60 — thiếu 20 m²", 20, "m²", MaterialStatus.Thieu, mgr, now);
            InsertMaterial(tx, batchId, taskIds[6], "[MẪU] Xi măng PC40", 5, "bao", MaterialStatus.DeXuat, mgr, now);
            InsertMaterial(tx, batchId, taskIds[11], "[MẪU] Túi rác công trình", 10, "cái", MaterialStatus.DeXuat, mgr, now);
            InsertMaterial(tx, batchId, taskIds[9], "[MẪU] Keo dán sàn gỗ", 4, "hộp", MaterialStatus.DaDuyet, mgr, now);
            progress?.Invoke(66);

            // 9 ảnh mẫu giữ chỗ (3 Trước · 3 Trong · 3 Sau) — file do hàm tạo ảnh ngoài tạo tại chỗ.
            // Việc Chờ nghiệm thu có ảnh Sau (luật gửi nghiệm thu bắt buộc ảnh Sau).
            // Việc ẩn (điện nước đi ngầm, defs[0]) bắt buộc có ảnh Trước.
            var photoDefs = new[]
            {
                (taskIds[0], PhotoKind.Truoc, "truoc", today.AddDays(-12)),
                (taskIds[1], PhotoKind.Truoc, "truoc", today.AddDays(-8)),
                (taskIds[8], PhotoKind.Truoc, "truoc", today.AddDays(-5)),
                (taskIds[2], PhotoKind.Trong, "trong", today.AddDays(-1)),
                (taskIds[3], PhotoKind.Trong, "trong", today),
                (taskIds[4], PhotoKind.Trong, "trong", today),
                (taskIds[6], PhotoKind.Sau, "sau", today.AddDays(-1)),
                (taskIds[8], PhotoKind.Sau, "sau", today.AddDays(-3)),
                (taskIds[10], PhotoKind.Sau, "sau", today.AddDays(-1)),
            };
            for (var i = 0; i < photoDefs.Length; i++)
            {
                var (taskId, kind, label, day) = photoDefs[i];
                _ = CreatePlaceholder(tx, batchId, taskId, kind, label, i + 1, mgr, day, now); // null = không tạo được ảnh, bỏ qua dòng Photo đó (O2)
                progress?.Invoke(66 + (i + 1) * 3);
            }

            // 4 nghiệm thu mẫu: 3 Duyệt trên 3 việc Hoàn thành; 1 việc Chờ nghiệm thu có lịch sử
            // "Trả lại sửa 1 lần (mặt đá bếp chưa phẳng) rồi gửi lại": đúng 1 dòng Trả lại.
            // Việc đó đang ở Chờ nghiệm thu chính là thể hiện "đã gửi lại, đang chờ duyệt" —
            // KHÔNG thêm dòng Duyệt (việc đã Duyệt thì phải Hoàn thành, không còn Chờ nghiệm thu).
            InsertApproval(tx, batchId, taskIds[8], mgr, true, "", now.AddDays(-3));
            InsertApproval(tx, batchId, taskIds[9], mgr, true, "", now.AddDays(-4));
            InsertApproval(tx, batchId, taskIds[10], mgr, true, "", now.AddDays(-1));
            InsertApproval(tx, batchId, taskIds[6], mgr, false, "mặt đá bếp chưa phẳng", now.AddDays(-2));
            progress?.Invoke(100);

            tx.Commit();
            return GetBatch(batchId)!;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    // ---------- Xóa đợt ----------

    /// <summary>Kiểm tra nhiễm trước khi xóa: dòng THẬT nào tham chiếu tới thực thể mẫu thì chặn xóa.
    /// Trả về danh sách chặn cụ thể (không bao giờ tự xóa dòng thật). Rỗng = xóa được.</summary>
    public IReadOnlyList<string> CheckContamination(long batchId)
    {
        var blocks = new List<string>();
        using var cmd = _db.Conn.CreateCommand();
        // Việc thật thuộc dự án mẫu.
        cmd.CommandText = "SELECT p.Name, COUNT(*) FROM Tasks t JOIN Projects p ON p.Id = t.ProjectId WHERE p.SampleBatchId = $b AND t.SampleBatchId IS NULL GROUP BY p.Name;";
        cmd.Parameters.AddWithValue("$b", batchId);
        using (var r = cmd.ExecuteReader())
            while (r.Read()) blocks.Add($"Dự án mẫu “{r.GetString(0)}” đang chứa {r.GetInt64(1)} việc thật — xóa việc thật khỏi dự án mẫu trước.");
        // Ảnh thật gắn vào việc mẫu.
        cmd.CommandText = "SELECT t.Title, COUNT(*) FROM Photos ph JOIN Tasks t ON t.Id = ph.TaskId WHERE t.SampleBatchId = $b AND ph.SampleBatchId IS NULL GROUP BY t.Title;";
        using (var r2 = cmd.ExecuteReader())
            while (r2.Read()) blocks.Add($"Việc mẫu “{r2.GetString(0)}” đang có {r2.GetInt64(1)} ảnh thật — xóa ảnh thật trước.");
        // Vật tư thật gắn vào việc mẫu.
        cmd.CommandText = "SELECT t.Title, COUNT(*) FROM MaterialRequests m JOIN Tasks t ON t.Id = m.TaskId WHERE t.SampleBatchId = $b AND m.SampleBatchId IS NULL GROUP BY t.Title;";
        using (var r3 = cmd.ExecuteReader())
            while (r3.Read()) blocks.Add($"Việc mẫu “{r3.GetString(0)}” đang có {r3.GetInt64(1)} vật tư thật — xóa vật tư thật trước.");
        // Nghiệm thu thật trên việc mẫu.
        cmd.CommandText = "SELECT t.Title, COUNT(*) FROM Approvals a JOIN Tasks t ON t.Id = a.TaskId WHERE t.SampleBatchId = $b AND a.SampleBatchId IS NULL GROUP BY t.Title;";
        using (var r4 = cmd.ExecuteReader())
            while (r4.Read()) blocks.Add($"Việc mẫu “{r4.GetString(0)}” đang có {r4.GetInt64(1)} nghiệm thu thật — xóa nghiệm thu thật trước.");
        // Checklist thật trên việc mẫu (FK không có CASCADE nên phải kiểm riêng).
        cmd.CommandText = "SELECT t.Title, COUNT(*) FROM ChecklistItems c JOIN Tasks t ON t.Id = c.TaskId WHERE t.SampleBatchId = $b AND c.SampleBatchId IS NULL GROUP BY t.Title;";
        using (var r5 = cmd.ExecuteReader())
            while (r5.Read()) blocks.Add($"Việc mẫu “{r5.GetString(0)}” đang có {r5.GetInt64(1)} checklist thật — xóa checklist thật trước.");
        return blocks;
    }

    /// <summary>Xóa toàn bộ dữ liệu mẫu của 1 đợt trong 1 transaction, theo thứ tự ngược
    /// (nghiệm thu → ảnh mẫu + file ảnh → checklist → vật tư → việc → dự án), chỉ xóa dòng
    /// có SampleBatchId = Id đợt. Lũy đẳng: dòng mẫu xóa tay trước thì bỏ qua, xóa lại không lỗi.
    /// Header đợt giữ lại làm vết audit (Status=Deleted + DeletedAtUtc + số dòng đã xóa).</summary>
    /// <summary>O1 (V2-13): quét dọn file ảnh mẫu mồ côi khi mở app. Xóa file trong
    /// Photos/mau/ có tên bắt đầu bằng "mau_" mà không dòng Photo nào tham chiếu
    /// (kiểm cả RelativePath và ThumbnailPath). Trả về số file đã xóa. Quét này cũng
    /// dọn file mồ côi do app chết giữa CreateBatch (file đã tạo, dòng DB rollback).
    /// Lỗi từng file không làm hỏng cả lần quét; thư mục mau/ chưa có thì trả 0.</summary>
    public int SweepOrphanSamplePhotos()
    {
        var mauDir = Path.Combine(_photos.PhotoRoot, "mau");
        if (!Directory.Exists(mauDir)) return 0;
        var referenced = new HashSet<string>(StringComparer.Ordinal);
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT RelativePath, ThumbnailPath FROM Photos;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                referenced.Add(r.GetString(0));
                if (!r.IsDBNull(1)) referenced.Add(r.GetString(1));
            }
        }
        var deleted = 0;
        foreach (var file in Directory.GetFiles(mauDir))
        {
            var name = Path.GetFileName(file);
            if (!name.StartsWith("mau_", StringComparison.Ordinal)) continue;
            if (referenced.Contains("mau/" + name)) continue;
            try { File.Delete(file); deleted++; }
            catch { /* file đang khóa — để lại cho lần quét sau */ }
        }
        return deleted;
    }

    public int DeleteBatch(User admin, long batchId)
    {
        if (admin.Role != Role.QuanLy)
            throw new RuleException("Chỉ Quản lý mới được xóa dữ liệu mẫu.");
        var batch = GetBatch(batchId) ?? throw new RuleException("Đợt mẫu không tồn tại.");
        if (batch.Status == SampleBatchStatus.Deleted) return 0; // đã xóa — lũy đẳng, không lỗi
        var blocks = CheckContamination(batchId);
        if (blocks.Count > 0)
            throw new RuleException("Không thể xóa dữ liệu mẫu vì còn dữ liệu thật gắn vào:\n" + string.Join("\n", blocks));

        // Thu thập file ảnh mẫu TRƯỚC khi xóa dòng (cần RelativePath để xóa file trên đĩa).
        var photoPaths = new List<string>();
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT RelativePath, ThumbnailPath FROM Photos WHERE SampleBatchId = $b;";
            cmd.Parameters.AddWithValue("$b", batchId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                photoPaths.Add(r.GetString(0));
                if (!r.IsDBNull(1)) photoPaths.Add(r.GetString(1));
            }
        }

        using var tx = _db.Conn.BeginTransaction();
        try
        {
            var deleted = 0;
            deleted += Exec(tx, "DELETE FROM Approvals WHERE SampleBatchId = $b;", batchId);
            deleted += Exec(tx, "DELETE FROM Photos WHERE SampleBatchId = $b;", batchId);
            deleted += Exec(tx, "DELETE FROM ChecklistItems WHERE SampleBatchId = $b;", batchId);
            deleted += Exec(tx, "DELETE FROM MaterialRequests WHERE SampleBatchId = $b;", batchId);
            deleted += Exec(tx, "DELETE FROM Tasks WHERE SampleBatchId = $b;", batchId);
            deleted += Exec(tx, "DELETE FROM Projects WHERE SampleBatchId = $b;", batchId);
            using (var cmd = _db.Conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "UPDATE SampleBatches SET Status = 1, DeletedAtUtc = $t, DeletedCount = $n WHERE Id = $b;";
                cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("O"));
                cmd.Parameters.AddWithValue("$n", deleted);
                cmd.Parameters.AddWithValue("$b", batchId);
                cmd.ExecuteNonQuery();
            }
            tx.Commit();
            // Xóa file ảnh mẫu sau khi DB đã xóa xong (file không còn tham chiếu).
            // O1: chịu lỗi từng file — file đang bị khóa/không xóa được không được làm
            // hỏng cả lần xóa đợt (đợt đã đánh dấu Đã xóa trong DB rồi).
            foreach (var rel in photoPaths)
            {
                try { _photos.DeleteFileByRelativePath(rel); }
                catch { /* bỏ qua file lỗi, tiếp tục xóa file khác */ }
            }
            return deleted;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private static int Exec(SqliteTransaction tx, string sql, long batchId)
    {
        using var cmd = tx.Connection!.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$b", batchId);
        return cmd.ExecuteNonQuery();
    }

    // ---------- Chèn dòng (dùng trong transaction tạo đợt) ----------

    private long InsertProject(SqliteTransaction tx, long batchId, string name, string customer, string address, DateOnly start, DateOnly end, long mgr)
    {
        using var cmd = tx.Connection!.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer, Address, StartDate, EndDate, Manager, Status, SampleBatchId) VALUES ($c, $n, $cu, $a, $s, $e, $m, 'Đang làm', $b); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", NextProjectCode(tx));
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$cu", customer);
        cmd.Parameters.AddWithValue("$a", address);
        cmd.Parameters.AddWithValue("$s", start.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$e", end.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$m", "Quản lý");
        cmd.Parameters.AddWithValue("$b", batchId);
        return (long)cmd.ExecuteScalar()!;
    }

    private string NextProjectCode(SqliteTransaction tx)
    {
        using var cmd = tx.Connection!.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT MAX(CAST(SUBSTR(Code, 4) AS INTEGER)) FROM Projects WHERE Code LIKE 'DA-%';";
        var max = cmd.ExecuteScalar();
        var next = max is null or DBNull ? 1 : Convert.ToInt64(max) + 1;
        return $"DA-{next:D6}";
    }

    private string NextTaskCode(SqliteTransaction tx)
    {
        using var cmd = tx.Connection!.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT MAX(CAST(SUBSTR(Code, 4) AS INTEGER)) FROM Tasks WHERE Code LIKE 'TT-%';";
        var max = cmd.ExecuteScalar();
        var next = max is null or DBNull ? 1 : Convert.ToInt64(max) + 1;
        return $"TT-{next:D6}";
    }

    private long InsertTask(SqliteTransaction tx, long batchId, long projectId, string title, string location,
        Stage stage, WorkTaskStatus status, long assignerId, long assigneeId,
        DateOnly due, DateOnly start)
    {
        var now = DateTime.UtcNow.ToString("O");
        using var cmd = tx.Connection!.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc, SampleBatchId)
            VALUES ($c, $t, $d, $p, $l, $st, $as, $ae, NULL, 1, $s, $sd, $dd, $n, $n, $cp, $b);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", NextTaskCode(tx));
        cmd.Parameters.AddWithValue("$t", title);
        cmd.Parameters.AddWithValue("$d", "Việc mẫu — dùng để kiểm tra giao diện và luồng, không có giá trị thật.");
        cmd.Parameters.AddWithValue("$p", projectId);
        cmd.Parameters.AddWithValue("$l", location);
        cmd.Parameters.AddWithValue("$st", (int)stage);
        cmd.Parameters.AddWithValue("$as", assignerId);
        cmd.Parameters.AddWithValue("$ae", assigneeId);
        cmd.Parameters.AddWithValue("$s", (int)status);
        cmd.Parameters.AddWithValue("$sd", start.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$dd", due.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$n", now);
        // Việc Hoàn thành có CompletedAtUtc (để S0 xếp đúng nhóm "đã xong"); việc Hủy không có.
        cmd.Parameters.AddWithValue("$cp", status == WorkTaskStatus.HoanThanh ? (object)now : DBNull.Value);
        cmd.Parameters.AddWithValue("$b", batchId);
        return (long)cmd.ExecuteScalar()!;
    }

    private static void InsertChecklist(SqliteTransaction tx, long batchId, long taskId, string title, int order, bool done, long mgr, DateTime now, DateOnly due)
    {
        using var cmd = tx.Connection!.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO ChecklistItems (TaskId, Title, [Order], IsDone, DoneAtUtc, DoneById, SampleBatchId) VALUES ($t, $ti, $o, $d, $da, $db, $b);";
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$ti", title);
        cmd.Parameters.AddWithValue("$o", order);
        cmd.Parameters.AddWithValue("$d", done ? 1 : 0);
        cmd.Parameters.AddWithValue("$da", done ? (object)now.AddDays(-1).ToString("O") : DBNull.Value);
        cmd.Parameters.AddWithValue("$db", done ? (object)mgr : DBNull.Value);
        cmd.Parameters.AddWithValue("$b", batchId);
        cmd.ExecuteNonQuery();
    }

    private static void InsertMaterial(SqliteTransaction tx, long batchId, long taskId, string name, double qty, string unit, MaterialStatus status, long mgr, DateTime now)
    {
        using var cmd = tx.Connection!.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO MaterialRequests (TaskId, Name, Quantity, Unit, Status, RequestedById, RequestedAtUtc, SampleBatchId) VALUES ($t, $n, $q, $u, $s, $r, $at, $b);";
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$q", qty);
        cmd.Parameters.AddWithValue("$u", unit);
        cmd.Parameters.AddWithValue("$s", (int)status);
        cmd.Parameters.AddWithValue("$r", mgr);
        cmd.Parameters.AddWithValue("$at", now.ToString("O"));
        cmd.Parameters.AddWithValue("$b", batchId);
        cmd.ExecuteNonQuery();
    }

    private static void InsertApproval(SqliteTransaction tx, long batchId, long taskId, long approverId, bool approved, string reason, DateTime decided)
    {
        using var cmd = tx.Connection!.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO Approvals (TaskId, ApproverId, Approved, Reason, DecidedAtUtc, SampleBatchId) VALUES ($t, $a, $ap, $r, $d, $b);";
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$a", approverId);
        cmd.Parameters.AddWithValue("$ap", approved ? 1 : 0);
        cmd.Parameters.AddWithValue("$r", reason);
        cmd.Parameters.AddWithValue("$d", decided.ToString("O"));
        cmd.Parameters.AddWithValue("$b", batchId);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Tạo file ảnh giữ chỗ qua hàm ngoài rồi ghi dòng Photo mẫu (không nén — ảnh giữ chỗ đã nhỏ).
    /// Hàm ngoài nhận (thư mục đích, tên file, nhãn loại ảnh) và trả về đường dẫn tương đối trong kho ảnh.
    /// O2 (V2-13): hàm tạo ảnh là bắt buộc để có ảnh giữ chỗ (WPF luôn truyền
    /// SamplePlaceholderImage.Create). Không tạo được file ảnh — không có hàm tạo ảnh, hoặc
    /// hàm trả đường dẫn nhưng file không tồn tại — thì KHÔNG ghi dòng Photo, trả null
    /// để bên gọi bỏ qua. Không dòng Photo nào được trỏ file chưa tồn tại.</summary>
    private string? CreatePlaceholder(SqliteTransaction tx, long batchId, long taskId, PhotoKind kind, string label, int seq, long mgr, DateOnly day, DateTime now)
    {
        var fileName = $"mau_{label}_{seq:D2}.png";
        if (_placeholderImage is null) return null;
        var rel = _placeholderImage(Path.Combine(_photos.PhotoRoot, "mau"), fileName, KindLabel(kind));
        long size = 0;
        try
        {
            var f = new FileInfo(Path.Combine(_photos.PhotoRoot, rel));
            if (!f.Exists) return null;
            size = f.Length;
        }
        catch { return null; }
        using var cmd = tx.Connection!.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO Photos (TaskId, RelativePath, ThumbnailPath, Kind, TakenAtUtc, TakenById, Note, FileSizeBytes, SampleBatchId) VALUES ($t, $r, $th, $k, $at, $by, $n, $sz, $b);";
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.Parameters.AddWithValue("$r", rel);
        cmd.Parameters.AddWithValue("$th", rel);
        cmd.Parameters.AddWithValue("$k", (int)kind);
        cmd.Parameters.AddWithValue("$at", new DateTime(day.Year, day.Month, day.Day, 12, 0, 0, DateTimeKind.Utc).ToString("O"));
        cmd.Parameters.AddWithValue("$by", mgr);
        cmd.Parameters.AddWithValue("$n", "Ảnh mẫu — giữ chỗ (do code tạo, không phải ảnh thật).");
        cmd.Parameters.AddWithValue("$sz", size);
        cmd.Parameters.AddWithValue("$b", batchId);
        cmd.ExecuteNonQuery();
        return rel;
    }

    private static string KindLabel(PhotoKind kind) => kind switch
    {
        PhotoKind.Truoc => "TRƯỚC",
        PhotoKind.Trong => "TRONG",
        _ => "SAU"
    };

    private static string[] ChecklistSteps(string title)
    {
        // 3 bước chung cho mọi việc mẫu (đủ nghĩa, không bịa chi tiết kỹ thuật).
        _ = title;
        return new[] { "Chuẩn bị dụng cụ, vật tư", "Thi công theo yêu cầu", "Kiểm tra, dọn dẹp sau khi làm" };
    }
}
