// R7 — S15 Gantt: chốt kế hoạch (baseline) + so sánh thực tế/kế hoạch từng việc.
// Viết lại sạch từ code V2-15 (giữ nguyên ý, không đổi hành vi).
// Baseline chụp StartDate/DueDate từng việc của dự án tại thời điểm chốt; chốt lại
// thì thay toàn bộ baseline cũ của dự án.
// - % thực tế: từ checklist việc (công thức trọng số, TaskService).
// - % kế hoạch đến hôm nay: số ngày đã qua trong khoảng kế hoạch / tổng số ngày × 100%
//   (0% trước ngày bắt đầu, 100% sau ngày kết thúc). Việc chưa có ngày bắt đầu thì:
//   hôm nay ≥ ngày kết thúc kế hoạch → 100%, còn lại 0%.
// - Cờ: thực tế < kế hoạch − 10pp → Trễ (đỏ); thực tế > kế hoạch + 10 → Vượt (cyan);
//   còn lại Đúng tiến độ. Ngưỡng 10pp là quyết Giám đốc ở V2-12 — thấp hơn ĐÚNG 10pp
//   thì KHÔNG cờ Trễ (chỉ hơn 10pp mới cờ).
// - Hàm đọc baseline cấp dự án (ProjectPlannedRange / ProjectPlannedPercent /
//   PlannedPercentForRange) là hàm dùng chung duy nhất cho BĐ5 (S7, R11) và S4 —
//   R11 gọi lại, không tính lại ở nơi khác.
// - Phụ thuộc đơn giản theo thứ tự 8 giai đoạn (không có trình sửa phụ thuộc tùy ý,
//   không có bản ghi phụ thuộc riêng ở pha 1): việc của giai đoạn trước xếp trước
//   việc của giai đoạn sau.

namespace TaskTrackerPro.Core;

public enum GanttFlag { OnTrack, Late, Ahead, NotSet }

public static class GanttFlagNames
{
    public static string NameOf(GanttFlag f) => f switch
    {
        GanttFlag.Late => "Trễ",
        GanttFlag.Ahead => "Vượt",
        GanttFlag.NotSet => "Chưa chốt",
        _ => "Đúng tiến độ"
    };
}

public sealed record GanttRow(WorkTask Task, DateOnly? BaselineStart, DateOnly? BaselineEnd,
    int ActualPercent, int PlannedPercent, GanttFlag Flag);

public sealed class GanttService
{
    private readonly AppDb _db;
    private readonly TaskService _svc;

    public GanttService(AppDb db, TaskService svc)
    {
        _db = db;
        _svc = svc;
    }

    private static void RequireManager(User actor)
    {
        if (actor.Role != Role.QuanLy)
            throw new RuleException("Chỉ Quản lý mới chốt/cập nhật kế hoạch Gantt.");
    }

    public bool HasBaseline(long projectId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM ProjectBaselines WHERE ProjectId=$p;";
        cmd.Parameters.AddWithValue("$p", projectId);
        return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
    }

    /// <summary>Chốt kế hoạch: chụp StartDate/DueDate từng việc làm baseline, thay toàn bộ
    /// baseline cũ của dự án (chốt lại = cập nhật baseline). Chỉ Quản lý.</summary>
    public void SetBaseline(User actor, long projectId)
    {
        RequireManager(actor);
        var project = _svc.GetProject(projectId) ?? throw new RuleException("Dự án không tồn tại.");
        var tasks = _svc.ListTasks(new TaskFilter { ProjectId = projectId, PageSize = 1000 }).Items;
        var now = DateTime.UtcNow.ToString("o");
        using var tx = _db.Conn.BeginTransaction();
        using (var del = _db.Conn.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM ProjectBaselines WHERE ProjectId=$p;";
            del.Parameters.AddWithValue("$p", projectId);
            del.ExecuteNonQuery();
        }
        foreach (var t in tasks)
        {
            using var ins = _db.Conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = "INSERT INTO ProjectBaselines (ProjectId, TaskId, PlannedStart, PlannedEnd, SetAtUtc, SetById) VALUES ($p, $t, $s, $e, $now, $by);";
            ins.Parameters.AddWithValue("$p", projectId);
            ins.Parameters.AddWithValue("$t", t.Id);
            ins.Parameters.AddWithValue("$s", t.StartDate is null ? DBNull.Value : t.StartDate.Value.ToString("yyyy-MM-dd"));
            ins.Parameters.AddWithValue("$e", t.DueDate.ToString("yyyy-MM-dd"));
            ins.Parameters.AddWithValue("$now", now);
            ins.Parameters.AddWithValue("$by", actor.Id);
            ins.ExecuteNonQuery();
        }
        tx.Commit();
        using var audit = _db.Conn.CreateCommand();
        audit.CommandText = "INSERT INTO AuditLog (TaskId, UserId, Action, Detail, AtUtc) VALUES (NULL, $u, $a, $d, $now);";
        audit.Parameters.AddWithValue("$u", actor.Id);
        audit.Parameters.AddWithValue("$a", "chốt kế hoạch Gantt");
        audit.Parameters.AddWithValue("$d", $"{project.Code} — {tasks.Count} việc");
        audit.Parameters.AddWithValue("$now", now);
        audit.ExecuteNonQuery();
    }

    /// <summary>Hàm đọc baseline dùng chung (R11: BĐ5 S7 + S4) — % kế hoạch cấp DỰ ÁN.
    /// Khoảng kế hoạch dự án = min PlannedStart / max PlannedEnd của các việc có
    /// baseline; null khi dự án chưa chốt baseline nào. Start null (việc không có
    /// ngày bắt đầu) thì bỏ qua khi lấy min — chỉ khi mọi baseline đều không có
    /// start thì start = null (theo đúng quy ước PlannedPercent: chưa tới hạn
    /// thì 0%, qua hạn thì 100%).</summary>
    public static int? PlannedPercentForRange(IEnumerable<(DateOnly? Start, DateOnly End)> baselines, DateOnly today)
    {
        var list = baselines.ToList();
        if (list.Count == 0) return null;
        DateOnly? start = null;
        foreach (var b in list)
            if (b.Start is not null && (start is null || b.Start.Value < start.Value))
                start = b.Start;
        var end = list.Max(b => b.End);
        return PlannedPercent(start, end, today);
    }

    /// <summary>Hàm đọc baseline dùng chung (R11) — khoảng kế hoạch của dự án
    /// (min PlannedStart / max PlannedEnd từ bảng ProjectBaselines); null khi
    /// chưa có baseline.</summary>
    public (DateOnly? Start, DateOnly End)? ProjectPlannedRange(long projectId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT MIN(PlannedStart), MAX(PlannedEnd) FROM ProjectBaselines WHERE ProjectId=$p;";
        cmd.Parameters.AddWithValue("$p", projectId);
        using var r = cmd.ExecuteReader();
        if (!r.Read() || r.IsDBNull(1)) return null;
        return (r.IsDBNull(0) ? null : DateOnly.Parse(r.GetString(0)), DateOnly.Parse(r.GetString(1)));
    }

    /// <summary>Hàm đọc baseline dùng chung (R11) — % kế hoạch của dự án đến hôm nay;
    /// null khi chưa chốt baseline. today = null thì lấy ngày UTC hôm nay.</summary>
    public int? ProjectPlannedPercent(long projectId, DateOnly? today = null)
    {
        var range = ProjectPlannedRange(projectId);
        if (range is null) return null;
        return PlannedPercent(range.Value.Start, range.Value.End, today ?? DateOnly.FromDateTime(DateTime.UtcNow));
    }

    /// <summary>% kế hoạch đến hôm nay cho 1 khoảng kế hoạch. 0% trước ngày bắt đầu,
    /// 100% sau ngày kết thúc, nội suy tuyến tính ở giữa (làm tròn xuống nguyên).</summary>
    public static int PlannedPercent(DateOnly? start, DateOnly end, DateOnly today)
    {
        if (start is null) return today >= end ? 100 : 0;
        if (today < start.Value) return 0;
        if (today >= end) return 100;
        var total = end.DayNumber - start.Value.DayNumber;
        if (total <= 0) return 100;
        var elapsed = today.DayNumber - start.Value.DayNumber;
        return (int)(100.0 * elapsed / total);
    }

    /// <summary>Cờ so sánh (ngưỡng 10 điểm phần trăm — quyết Giám đốc V2-12):
    /// thực tế < kế hoạch − 10 → Trễ; thực tế > kế hoạch + 10 → Vượt; còn lại Đúng tiến độ.
    /// Thấp hơn đúng 10pp thì KHÔNG cờ (chỉ hơn 10pp mới Trễ).</summary>
    public static GanttFlag FlagOf(int actual, int planned) =>
        actual < planned - 10 ? GanttFlag.Late :
        actual > planned + 10 ? GanttFlag.Ahead : GanttFlag.OnTrack;

    /// <summary>Bảng Gantt của 1 dự án: việc theo thứ tự giai đoạn + baseline + 2 %.
    /// Chưa chốt baseline thì cờ "Chưa chốt" và hiện dòng hướng dẫn ở giao diện.
    /// today = null thì lấy ngày UTC hôm nay (truyền tường minh trong test).</summary>
    public List<GanttRow> GetGantt(long projectId, DateOnly? today = null)
    {
        var project = _svc.GetProject(projectId) ?? throw new RuleException("Dự án không tồn tại.");
        var tasks = _svc.ListTasks(new TaskFilter { ProjectId = projectId, PageSize = 1000 }).Items;
        var baselines = new Dictionary<long, (DateOnly? Start, DateOnly End)>();
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT TaskId, PlannedStart, PlannedEnd FROM ProjectBaselines WHERE ProjectId=$p;";
            cmd.Parameters.AddWithValue("$p", projectId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                baselines[r.GetInt64(0)] = (r.IsDBNull(1) ? null : DateOnly.Parse(r.GetString(1)), DateOnly.Parse(r.GetString(2)));
        }
        var day = today ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var rows = new List<GanttRow>();
        foreach (var t in tasks)
        {
            var actual = t.ChecklistPercent;
            if (!baselines.TryGetValue(t.Id, out var b))
            {
                rows.Add(new GanttRow(t, null, null, actual, 0, GanttFlag.NotSet));
                continue;
            }
            var planned = PlannedPercent(b.Start, b.End, day);
            rows.Add(new GanttRow(t, b.Start, b.End, actual, planned, FlagOf(actual, planned)));
        }
        // Việc của giai đoạn trước xếp trước việc của giai đoạn sau, cùng giai đoạn
        // thì hạn sớm trước.
        return rows.OrderBy(r => (int)r.Task.Stage).ThenBy(r => r.Task.DueDate).ThenBy(r => r.Task.Id).ToList();
    }
}
