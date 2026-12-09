// V2-14 — Zalo Hub: CRUD nhóm / thành viên / tin nhắn / mẫu nhắc / nhật ký nhắc.
// App KHÔNG gửi Zalo thật: tin chỉ được soạn sẵn (State = Đã soạn), người dùng
// tự gửi bằng Zalo của mình rồi bấm "Đánh dấu đã gửi".
using Microsoft.Data.Sqlite;
using System.Text;

namespace TaskTrackerPro.Core;

/// <summary>V2-14: 3 mẫu nhắc mặc định đúng nguyên văn demo (kể cả emoji).
/// Nguồn thật duy nhất — AppDb seed và ZaloService khôi phục đều dùng mảng này.</summary>
public static class ZaloDefaults
{
    public static readonly (string Name, string Text)[] Templates =
    {
        ("⏰ Nhắc lịch đo đạc & chốt 3D",
         "⏰ [NHẮC LỊCH ĐO ĐẠC] KTS & Giám sát vui lòng có mặt đúng giờ tại công trình để kiểm tra kích thước thực tế trước khi sản xuất."),
        ("🚚 Báo xuất xưởng & giao hàng",
         "🚚 [THÔNG BÁO GIAO HÀNG] Xe tải xưởng đã xuất phát chở hàng nội thất tới công trình. Nhờ đội lắp đặt chuẩn bị mặt bằng!"),
        ("💰 Nhắc thanh toán theo tiến độ",
         "💰 [NHẮC THANH TOÁN ĐỢT 2] Hàng nội thất đã hoàn thiện 100% tại xưởng, kính nhờ Quý khách thanh toán đợt 2 để tiến hành lắp đặt."),
    };
}

/// <summary>V2-14: 1 dòng trong danh sách nhóm — nhóm + số thành viên + tin cuối
/// (để cột trái S16 hiện huy hiệu "N TV" + tin cuối + giờ cập nhật).</summary>
public sealed record ZaloGroupSummary(ZaloGroup Group, int MemberCount, string? LastMessageText, DateTime? LastMessageAt);

/// <summary>V2-14-2: gợi ý mặc định khi tạo nhóm — tên "[CT-yyyy] {tên công trình}",
/// tên/SĐT khách từ báo giá của công trình nếu có, không thì từ công trình.</summary>
public sealed record ZaloGroupDefaults(string Name, string CustomerName, string CustomerPhone);

public sealed class ZaloService
{
    private readonly AppDb _db;
    private readonly TaskService _svc;

    public ZaloService(AppDb db, TaskService svc)
    {
        _db = db;
        _svc = svc;
    }

    // --- Nhóm ---

    /// <summary>V2-14-2: tạo nhóm = 1 transaction (nhóm + 1 thành viên duy nhất là
    /// khách hàng + tin Hệ thống đầu tiên). Tên nhóm bắt buộc; tên/SĐT khách hàng
    /// có thể trống khi công trình chưa có dữ liệu khách (tự điền nếu có).</summary>
    public ZaloGroup CreateGroup(long projectId, string name, string customerName, string customerPhone)
    {
        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên nhóm không được để trống.");
        var now = DateTime.UtcNow.ToString("o");
        using var tx = _db.Conn.BeginTransaction();
        long id;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO ZaloGroups (ProjectId, Name, CustomerName, CustomerPhone, IncludeInScan, CreatedAtUtc, CreatedById)
                VALUES ($p, $n, $cn, $cp, 1, $now, $by); SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("$p", projectId);
            cmd.Parameters.AddWithValue("$n", name);
            cmd.Parameters.AddWithValue("$cn", customerName.Trim());
            cmd.Parameters.AddWithValue("$cp", customerPhone.Trim());
            cmd.Parameters.AddWithValue("$now", now);
            cmd.Parameters.AddWithValue("$by", _svc.CurrentUser.Id);
            id = (long)cmd.ExecuteScalar()!;
        }
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO ZaloGroupMembers (GroupId, Name, Role, Phone) VALUES ($g, $n, 0, $p);";
            cmd.Parameters.AddWithValue("$g", id);
            cmd.Parameters.AddWithValue("$n", customerName.Trim());
            cmd.Parameters.AddWithValue("$p", customerPhone.Trim());
            cmd.ExecuteNonQuery();
        }
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO ZaloMessages (GroupId, Sender, Text, Kind, State, CreatedAtUtc, CreatedById)
                VALUES ($g, 'Hệ thống', $t, 4, 0, $now, $by);
                """;
            cmd.Parameters.AddWithValue("$g", id);
            cmd.Parameters.AddWithValue("$t", $"🎉 Nhóm {name} đã được tạo. Soạn tin nhắn ở đây rồi tự gửi bằng Zalo của mình.");
            cmd.Parameters.AddWithValue("$now", now);
            cmd.Parameters.AddWithValue("$by", _svc.CurrentUser.Id);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
        return GetGroup(id)!;
    }

    public ZaloGroup? GetGroup(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, ProjectId, Name, CustomerName, CustomerPhone, IncludeInScan, CreatedAtUtc, CreatedById FROM ZaloGroups WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadGroup(r) : null;
    }

    /// <summary>V2-14-0 quyết 8 (T4): bật/tắt "Đưa nhóm vào Quét & Nhắc" của 1 nhóm.
    /// Nhóm tắt thì lần quét sau bỏ qua nhóm đó.</summary>
    public void SetIncludeInScan(long groupId, bool include)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE ZaloGroups SET IncludeInScan = $v WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$v", include ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", groupId);
        if (cmd.ExecuteNonQuery() != 1) throw new RuleException("Nhóm Zalo không tồn tại.");
    }

    public List<ZaloGroupSummary> ListGroups()
    {
        var groups = new List<ZaloGroup>();
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT Id, ProjectId, Name, CustomerName, CustomerPhone, IncludeInScan, CreatedAtUtc, CreatedById FROM ZaloGroups ORDER BY Id DESC;";
            using var r = cmd.ExecuteReader();
            while (r.Read()) groups.Add(ReadGroup(r));
        }
        var summaries = new List<ZaloGroupSummary>();
        foreach (var g in groups)
        {
            int count;
            string? lastText = null;
            DateTime? lastAt = null;
            using (var cmd = _db.Conn.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM ZaloGroupMembers WHERE GroupId = $g;";
                cmd.Parameters.AddWithValue("$g", g.Id);
                count = (int)(long)cmd.ExecuteScalar()!;
            }
            using (var cmd = _db.Conn.CreateCommand())
            {
                cmd.CommandText = "SELECT Text, CreatedAtUtc FROM ZaloMessages WHERE GroupId = $g ORDER BY Id DESC LIMIT 1;";
                cmd.Parameters.AddWithValue("$g", g.Id);
                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    lastText = r.GetString(0);
                    lastAt = DateTime.Parse(r.GetString(1));
                }
            }
            summaries.Add(new ZaloGroupSummary(g, count, lastText, lastAt));
        }
        return summaries;
    }

    /// <summary>V2-14-2: gợi ý mặc định khi tạo nhóm — tên "[CT-yyyy] {tên công trình}"
    /// (yyyy = năm hiện tại), tên/SĐT khách từ báo giá mới nhất của công trình nếu có,
    /// không thì tên khách từ công trình (SĐT công trình không có sẵn thì để trống).</summary>
    public ZaloGroupDefaults SuggestGroupDefaults(long projectId)
    {
        var project = _svc.GetProject(projectId);
        var name = project is null ? "" : $"[CT-{DateTime.Now.Year}] {project.Name}";
        string customerName = project?.Customer ?? "";
        string customerPhone = "";
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT CustomerName, CustomerPhone FROM Quotes WHERE ProjectId = $p ORDER BY Id DESC LIMIT 1;";
            cmd.Parameters.AddWithValue("$p", projectId);
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                customerName = r.GetString(0);
                customerPhone = r.GetString(1);
            }
        }
        return new ZaloGroupDefaults(name, customerName, customerPhone);
    }

    // --- Thành viên ---

    /// <summary>V2-14-2: thêm thành viên + ghi tin Hệ thống "➕ Đã thêm {tên} ({vai trò})
    /// vào nhóm dự án." (cùng transaction).</summary>
    public ZaloGroupMember AddMember(long groupId, string name, ZaloMemberRole role, string phone)
    {
        name = name.Trim();
        phone = phone.Trim();
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Họ tên thành viên không được để trống.");
        if (string.IsNullOrWhiteSpace(phone)) throw new RuleException("SĐT thành viên không được để trống.");
        var now = DateTime.UtcNow.ToString("o");
        using var tx = _db.Conn.BeginTransaction();
        long id;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO ZaloGroupMembers (GroupId, Name, Role, Phone) VALUES ($g, $n, $r, $p);
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("$g", groupId);
            cmd.Parameters.AddWithValue("$n", name);
            cmd.Parameters.AddWithValue("$r", (int)role);
            cmd.Parameters.AddWithValue("$p", phone);
            id = (long)cmd.ExecuteScalar()!;
        }
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO ZaloMessages (GroupId, Sender, Text, Kind, State, CreatedAtUtc, CreatedById)
                VALUES ($g, 'Hệ thống', $t, 4, 0, $now, $by);
                """;
            cmd.Parameters.AddWithValue("$g", groupId);
            cmd.Parameters.AddWithValue("$t", $"➕ Đã thêm {name} ({ZaloMemberRoleNames.NameOf(role)}) vào nhóm dự án.");
            cmd.Parameters.AddWithValue("$now", now);
            cmd.Parameters.AddWithValue("$by", _svc.CurrentUser.Id);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
        return new ZaloGroupMember { Id = id, GroupId = groupId, Name = name, Role = role, Phone = phone };
    }

    /// <summary>V2-14-2: xóa thành viên ngay, không hộp xác nhận (theo demo);
    /// chỉ xóa bản ghi trong app, không ảnh hưởng nhóm Zalo thật.</summary>
    public void RemoveMember(long memberId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "DELETE FROM ZaloGroupMembers WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", memberId);
        cmd.ExecuteNonQuery();
    }

    public List<ZaloGroupMember> ListMembers(long groupId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, GroupId, Name, Role, Phone FROM ZaloGroupMembers WHERE GroupId = $g ORDER BY Id;";
        cmd.Parameters.AddWithValue("$g", groupId);
        using var r = cmd.ExecuteReader();
        var list = new List<ZaloGroupMember>();
        while (r.Read())
            list.Add(new ZaloGroupMember
            {
                Id = r.GetInt64(0),
                GroupId = r.GetInt64(1),
                Name = r.GetString(2),
                Role = (ZaloMemberRole)r.GetInt64(3),
                Phone = r.GetString(4),
            });
        return list;
    }

    // --- Tin nhắn ---

    /// <summary>V2-14-3: dùng mẫu nhắc 1 chạm — soạn ngay 1 tin vào khung chat của nhóm
    /// (Kind = Mẫu nhắc, State = Đã soạn, Sender = tên mẫu) + 1 dòng ReminderLog.
    /// Không hộp xác nhận, không ô sửa; nội dung mẫu là chữ cố định (không placeholder).</summary>
    public (ZaloMessage Message, ReminderLog Log) UseTemplate(long groupId, long templateId)
    {
        ReminderTemplate template;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT Id, Name, Text, IsDefault, CreatedAtUtc FROM ReminderTemplates WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", templateId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) throw new RuleException("Mẫu nhắc không tồn tại.");
            template = ReadTemplate(r);
        }
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            var message = ComposeMessageTx(tx, groupId, template.Name, template.Text, ZaloMessageKind.Template);
            var log = WriteLogTx(tx, groupId, ReminderLogKind.Template, template.Id, message.Id, template.Text);
            tx.Commit();
            return (message, log);
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private ZaloMessage ComposeMessageTx(SqliteTransaction tx, long groupId, string sender, string text, ZaloMessageKind kind)
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO ZaloMessages (GroupId, Sender, Text, Kind, State, CreatedAtUtc, CreatedById)
            VALUES ($g, $s, $t, $k, 0, $now, $by); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$g", groupId);
        cmd.Parameters.AddWithValue("$s", sender.Trim());
        cmd.Parameters.AddWithValue("$t", text);
        cmd.Parameters.AddWithValue("$k", (int)kind);
        cmd.Parameters.AddWithValue("$now", now);
        cmd.Parameters.AddWithValue("$by", _svc.CurrentUser.Id);
        var id = (long)cmd.ExecuteScalar()!;
        return new ZaloMessage
        {
            Id = id,
            GroupId = groupId,
            Sender = sender.Trim(),
            Text = text,
            Kind = kind,
            State = ZaloMessageState.Draft,
            CreatedAtUtc = DateTime.Parse(now),
            CreatedById = _svc.CurrentUser.Id,
        };
    }

    private ReminderLog WriteLogTx(SqliteTransaction tx, long groupId, ReminderLogKind kind, long? templateId, long messageId, string summarySource)
    {
        var firstLine = (summarySource ?? "").Split('\n')[0].TrimEnd('\r');
        var summary = firstLine.Length > 80 ? firstLine[..80] : firstLine;
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO ReminderLog (GroupId, Kind, TemplateId, MessageId, Summary, CreatedById, CreatedAtUtc)
            VALUES ($g, $k, $t, $m, $s, $by, $now); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$g", groupId);
        cmd.Parameters.AddWithValue("$k", (int)kind);
        cmd.Parameters.AddWithValue("$t", templateId.HasValue ? templateId.Value : (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$m", messageId);
        cmd.Parameters.AddWithValue("$s", summary);
        cmd.Parameters.AddWithValue("$by", _svc.CurrentUser.Id);
        cmd.Parameters.AddWithValue("$now", now);
        var id = (long)cmd.ExecuteScalar()!;
        return new ReminderLog
        {
            Id = id,
            GroupId = groupId,
            Kind = kind,
            TemplateId = templateId,
            MessageId = messageId,
            Summary = summary,
            CreatedById = _svc.CurrentUser.Id,
            CreatedAtUtc = DateTime.Parse(now),
        };
    }

    /// <summary>V2-14-2: soạn tin = chỉ lưu vào khung chat (State = Đã soạn),
    /// KHÔNG gửi đi đâu.</summary>
    public ZaloMessage ComposeMessage(long groupId, string sender, string text, ZaloMessageKind kind)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new RuleException("Nội dung tin nhắn không được để trống.");
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            var message = ComposeMessageTx(tx, groupId, sender, text, kind);
            tx.Commit();
            return message;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public List<ZaloMessage> ListMessages(long groupId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, GroupId, Sender, Text, Kind, State, CreatedAtUtc, CreatedById FROM ZaloMessages WHERE GroupId = $g ORDER BY Id;";
        cmd.Parameters.AddWithValue("$g", groupId);
        using var r = cmd.ExecuteReader();
        var list = new List<ZaloMessage>();
        while (r.Read()) list.Add(ReadMessage(r));
        return list;
    }

    /// <summary>V2-14-2: đánh dấu người dùng đã tự gửi tin bằng Zalo của mình.</summary>
    public void MarkMessageSent(long messageId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE ZaloMessages SET State = 1 WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", messageId);
        cmd.ExecuteNonQuery();
    }

    // --- Mẫu nhắc ---

    public List<ReminderTemplate> ListTemplates()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Text, IsDefault, CreatedAtUtc FROM ReminderTemplates ORDER BY Id;";
        using var r = cmd.ExecuteReader();
        var list = new List<ReminderTemplate>();
        while (r.Read()) list.Add(ReadTemplate(r));
        return list;
    }

    public ReminderTemplate AddTemplate(string name, string text)
    {
        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên mẫu không được để trống.");
        if (string.IsNullOrWhiteSpace(text)) throw new RuleException("Nội dung mẫu không được để trống.");
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO ReminderTemplates (Name, Text, IsDefault, CreatedAtUtc)
            VALUES ($n, $t, 0, $now); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$t", text);
        cmd.Parameters.AddWithValue("$now", now);
        var id = (long)cmd.ExecuteScalar()!;
        return new ReminderTemplate { Id = id, Name = name, Text = text, IsDefault = false, CreatedAtUtc = DateTime.Parse(now) };
    }

    public void UpdateTemplate(long id, string name, string text)
    {
        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên mẫu không được để trống.");
        if (string.IsNullOrWhiteSpace(text)) throw new RuleException("Nội dung mẫu không được để trống.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE ReminderTemplates SET Name = $n, Text = $t WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$t", text);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void DeleteTemplate(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "DELETE FROM ReminderTemplates WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    /// <summary>V2-14-3: đưa lại 3 mẫu mặc định — chỉ khôi phục mẫu nào đang thiếu,
    /// không ghi đè mẫu người dùng đã sửa.</summary>
    public void RestoreDefaultTemplates()
    {
        var now = DateTime.UtcNow.ToString("o");
        foreach (var (name, text) in ZaloDefaults.Templates)
        {
            using var cmd = _db.Conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO ReminderTemplates (Name, Text, IsDefault, CreatedAtUtc)
                SELECT $n, $t, 1, $now WHERE NOT EXISTS (SELECT 1 FROM ReminderTemplates WHERE Name = $n);
                """;
            cmd.Parameters.AddWithValue("$n", name);
            cmd.Parameters.AddWithValue("$t", text);
            cmd.Parameters.AddWithValue("$now", now);
            cmd.ExecuteNonQuery();
        }
    }

    // --- Nhật ký nhắc ---

    /// <summary>V2-14-1: Summary = dòng đầu của nội dung, tối đa 80 ký tự.</summary>
    public ReminderLog WriteLog(long groupId, ReminderLogKind kind, long? templateId, long messageId, string summarySource)
    {
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            var log = WriteLogTx(tx, groupId, kind, templateId, messageId, summarySource);
            tx.Commit();
            return log;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public List<ReminderLog> ListRecentLogs(int count)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, GroupId, Kind, TemplateId, MessageId, Summary, CreatedById, CreatedAtUtc FROM ReminderLog ORDER BY Id DESC LIMIT $n;";
        cmd.Parameters.AddWithValue("$n", count);
        using var r = cmd.ExecuteReader();
        var list = new List<ReminderLog>();
        while (r.Read()) list.Add(ReadLog(r));
        return list;
    }

    // --- Quét & Nhắc + Báo cáo tiến độ (V2-14-2, T4) ---

    public sealed record ScanResult(int DraftsCreated, int GroupsTouched);

    /// <summary>V2-14-2 (T4): quét việc CHƯA XONG có hạn &lt; hôm nay (ngày thật của
    /// máy) thuộc công trình có nhóm IncludeInScan = Bật. Mỗi việc quá hạn → 1 tin
    /// nháp (Kind = Quét nhắc, State = Đã soạn, Sender = "Quét &amp; Nhắc") + 1 dòng
    /// ReminderLog, tất cả trong 1 transaction. Không tạo việc mới, không đổi trạng
    /// thái việc. "Hôm nay" lấy ngày địa phương của máy (DateTime.Today) theo
    /// ticket T4 — khác định nghĩa quá hạn của S0/TodayFor (dùng UtcNow) nên 2 nơi
    /// có thể lệch nhau 1 ngày trong khung 00:00–07:00 giờ VN.</summary>
    public ScanResult ScanOverdue()
    {
        var day = DateOnly.FromDateTime(DateTime.Today);
        var groups = ListGroups().Where(g => g.Group.IncludeInScan).ToList();
        var drafts = 0;
        var touched = new HashSet<long>();
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            foreach (var summary in groups)
            {
                var overdue = ListAllProjectTasks(summary.Group.ProjectId)
                    .Where(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy) && t.DueDate < day)
                    .OrderBy(t => t.DueDate)
                    .ThenBy(t => t.Id);
                foreach (var t in overdue)
                {
                    var text = $"🔔 [NHẮC VIỆC] Công việc \"{t.Title}\" (Hạn: {t.DueDate:dd/MM/yyyy}) đang ở trạng thái \"{TaskStatusNames.NameOf(t.Status)}\". Nhờ @{_svc.UserName(t.AssigneeId)} cập nhật tiến độ ngay!";
                    var message = ComposeMessageTx(tx, summary.Group.Id, "Quét & Nhắc", text, ZaloMessageKind.ScanReminder);
                    WriteLogTx(tx, summary.Group.Id, ReminderLogKind.ScanReminder, null, message.Id, text);
                    drafts++;
                    touched.Add(summary.Group.Id);
                }
            }
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
        return new ScanResult(drafts, touched.Count);
    }

    /// <summary>V2-14-2 (T4): sinh báo cáo tiến độ từ việc thật của công trình.
    /// Tối đa 10 việc, xếp theo thứ tự pipeline (Stage tăng dần: Đo đạc → … →
    /// Nghiệm thu) rồi ngày tạo; mỗi việc "• {tên}: {X}%" (X = % checklist).
    /// Không có việc: 1 dòng dự phòng của demo. Tiến độ trung bình = trung bình %
    /// của các việc ĐƯỢC LIỆT KÊ (không phải toàn dự án) — khớp đúng những gì
    /// báo cáo đang hiện.</summary>
    public string BuildProgressReport(long groupId)
    {
        var group = GetGroup(groupId) ?? throw new RuleException("Nhóm Zalo không tồn tại.");
        var project = _svc.GetProject(group.ProjectId) ?? throw new RuleException("Dự án không tồn tại.");
        var tasks = ListAllProjectTasks(group.ProjectId)
            .OrderBy(t => (int)t.Stage)
            .ThenBy(t => t.CreatedAtUtc)
            .Take(10)
            .ToList();
        var sb = new StringBuilder();
        sb.AppendLine("📊 [BÁO CÁO TIẾN ĐỘ]");
        sb.AppendLine($"Công trình: {project.Name}");
        if (tasks.Count == 0)
            sb.AppendLine("• Đang triển khai hồ sơ kỹ thuật & chuẩn bị vật tư xưởng.");
        else
            foreach (var t in tasks)
                sb.AppendLine($"• {t.Title}: {t.ChecklistPercent}%");
        var avg = tasks.Count == 0 ? 0 : (int)Math.Round(tasks.Average(t => t.ChecklistPercent));
        sb.Append($"Tiến độ trung bình: {avg}%");
        return sb.ToString();
    }

    /// <summary>V2-14-2 (T4): lưu báo cáo tiến độ (đã sửa trong hộp thoại) vào khung
    /// chat (Kind = Báo cáo tiến độ, State = Đã soạn, Sender = người đang dùng)
    /// + 1 dòng ReminderLog, trong 1 transaction.</summary>
    public (ZaloMessage Message, ReminderLog Log) SaveProgressReport(long groupId, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new RuleException("Nội dung báo cáo không được để trống.");
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            var message = ComposeMessageTx(tx, groupId, _svc.CurrentUser.Name, text, ZaloMessageKind.ProgressReport);
            var log = WriteLogTx(tx, groupId, ReminderLogKind.ProgressReport, null, message.Id, text);
            tx.Commit();
            return (message, log);
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>Lấy hết việc của 1 công trình (ListTasks giới hạn PageSize tối đa
    /// 200 nên phải lật trang). Dùng cho quét + báo cáo — 2 nơi này cần toàn bộ
    /// việc để lọc/sắp xếp trong bộ nhớ.</summary>
    private List<WorkTask> ListAllProjectTasks(long projectId)
    {
        var all = new List<WorkTask>();
        var page = 1;
        while (true)
        {
            var (items, _) = _svc.ListTasks(new TaskFilter { ProjectId = projectId, Page = page, PageSize = 200 });
            all.AddRange(items);
            if (items.Count < 200) break;
            page++;
        }
        return all;
    }

    private static ZaloGroup ReadGroup(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        ProjectId = r.GetInt64(1),
        Name = r.GetString(2),
        CustomerName = r.GetString(3),
        CustomerPhone = r.GetString(4),
        IncludeInScan = r.GetInt64(5) != 0,
        CreatedAtUtc = DateTime.Parse(r.GetString(6)),
        CreatedById = r.GetInt64(7),
    };

    private static ZaloMessage ReadMessage(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        GroupId = r.GetInt64(1),
        Sender = r.GetString(2),
        Text = r.GetString(3),
        Kind = (ZaloMessageKind)r.GetInt64(4),
        State = (ZaloMessageState)r.GetInt64(5),
        CreatedAtUtc = DateTime.Parse(r.GetString(6)),
        CreatedById = r.GetInt64(7),
    };

    private static ReminderTemplate ReadTemplate(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Name = r.GetString(1),
        Text = r.GetString(2),
        IsDefault = r.GetInt64(3) != 0,
        CreatedAtUtc = DateTime.Parse(r.GetString(4)),
    };

    private static ReminderLog ReadLog(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        GroupId = r.GetInt64(1),
        Kind = (ReminderLogKind)r.GetInt64(2),
        TemplateId = r.IsDBNull(3) ? null : r.GetInt64(3),
        MessageId = r.GetInt64(4),
        Summary = r.GetString(5),
        CreatedById = r.GetInt64(6),
        CreatedAtUtc = DateTime.Parse(r.GetString(7)),
    };
}
