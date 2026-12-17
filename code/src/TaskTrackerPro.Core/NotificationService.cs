// R8 (§D1 spec V2.1 / §2.21 kế hoạch 110): trung tâm thông báo trong app —
// CRUD tối thiểu cho engine nhắc R1–R6. Không logic UI, không timer (timer ở
// MainWindow). Giữ tối đa 100 thông báo/tài khoản, cũ hơn tự xóa (Prune chạy
// lúc Create). Viết lại sạch từ V2-15, giữ nguyên ý.

using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

public sealed class NotificationService
{
    private readonly AppDb _db;

    /// <summary>Số thông báo tối đa giữ lại cho 1 tài khoản (§D1).</summary>
    public const int MaxPerUser = 100;

    public NotificationService(AppDb db)
    {
        _db = db;
    }

    /// <summary>Tạo 1 thông báo rồi prune về tối đa 100/tài khoản.
    /// RelatedId suy ra từ Kind: Overdue/DueToday/PendingAcceptance → Task,
    /// QuoteExpiring → Quote, StockLow/MaterialShortage → Material,
    /// ContractSigning → Contract, EndOfDayReport → null.</summary>
    public Notification Create(NotificationKind kind, string title, string body, long? relatedId, long userId)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new RuleException("Tiêu đề thông báo không được để trống.");
        using (var chk = _db.Conn.CreateCommand())
        {
            chk.CommandText = "SELECT COUNT(*) FROM Users WHERE Id = $id;";
            chk.Parameters.AddWithValue("$id", userId);
            if ((long)chk.ExecuteScalar()! == 0) throw new RuleException("Tài khoản nhận thông báo không tồn tại.");
        }

        var now = DateTime.UtcNow;
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Notifications (Kind, Title, Body, RelatedId, CreatedAtUtc, IsRead, UserId)
            VALUES ($k, $t, $b, $r, $now, 0, $u); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$k", (int)kind);
        cmd.Parameters.AddWithValue("$t", title.Trim());
        cmd.Parameters.AddWithValue("$b", body ?? "");
        cmd.Parameters.AddWithValue("$r", (object?)relatedId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$now", now.ToString("o"));
        cmd.Parameters.AddWithValue("$u", userId);
        var id = (long)cmd.ExecuteScalar()!;
        Prune(userId);
        return new Notification
        {
            Id = id,
            Kind = kind,
            Title = title.Trim(),
            Body = body ?? "",
            RelatedId = relatedId,
            CreatedAtUtc = now,
            IsRead = false,
            UserId = userId
        };
    }

    /// <summary>Thông báo chưa đọc của 1 tài khoản, mới nhất trước.</summary>
    public List<Notification> ListUnread(long userId) => ListWhere(userId, unreadOnly: true, limit: null);

    /// <summary>Số thông báo chưa đọc của 1 tài khoản — badge trên chuông.</summary>
    public int UnreadCount(long userId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Notifications WHERE UserId = $u AND IsRead = 0;";
        cmd.Parameters.AddWithValue("$u", userId);
        return Convert.ToInt32(cmd.ExecuteScalar()!);
    }

    /// <summary>N thông báo mới nhất của 1 tài khoản (mặc định 5 — panel chuông §D1).</summary>
    public List<Notification> ListRecent(long userId, int count = 5) =>
        ListWhere(userId, unreadOnly: false, limit: Math.Max(0, count));

    /// <summary>Nhật ký nhắc gần đây dùng chung cho S7 (R11 gọi lại hàm này —
    /// không đọc bảng ReminderLog vì nhắc R1–R6 không gắn nhóm Zalo nào).
    /// Trả về N thông báo mới nhất của 1 tài khoản (đã đọc + chưa đọc).</summary>
    public List<Notification> ListReminderLog(long userId, int count = 20) =>
        ListWhere(userId, unreadOnly: false, limit: Math.Max(0, count));

    private List<Notification> ListWhere(long userId, bool unreadOnly, int? limit)
    {
        using var cmd = _db.Conn.CreateCommand();
        var sql = "SELECT Id, Kind, Title, Body, RelatedId, CreatedAtUtc, IsRead, UserId " +
            "FROM Notifications WHERE UserId = $u" +
            (unreadOnly ? " AND IsRead = 0" : "") +
            " ORDER BY CreatedAtUtc DESC, Id DESC" +
            (limit is null ? ";" : " LIMIT $lim;");
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$u", userId);
        if (limit is not null) cmd.Parameters.AddWithValue("$lim", limit.Value);
        using var r = cmd.ExecuteReader();
        var list = new List<Notification>();
        while (r.Read()) list.Add(ReadNotification(r));
        return list;
    }

    public void MarkRead(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Notifications SET IsRead = 1 WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        if (cmd.ExecuteNonQuery() == 0) throw new RuleException("Thông báo không tồn tại.");
    }

    /// <summary>Đánh dấu đã đọc tất cả thông báo của 1 tài khoản. Trả về số dòng đã đổi.</summary>
    public int MarkAllRead(long userId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Notifications SET IsRead = 1 WHERE UserId = $u AND IsRead = 0;";
        cmd.Parameters.AddWithValue("$u", userId);
        return cmd.ExecuteNonQuery();
    }

    /// <summary>Xóa thông báo cũ hơn N mới nhất của 1 tài khoản (mặc định giữ 100).
    /// Trả về số dòng đã xóa.</summary>
    public int Prune(long userId, int keep = MaxPerUser)
    {
        keep = Math.Max(0, keep);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            DELETE FROM Notifications WHERE UserId = $u AND Id NOT IN (
                SELECT Id FROM Notifications WHERE UserId = $u
                ORDER BY CreatedAtUtc DESC, Id DESC LIMIT $keep);
            """;
        cmd.Parameters.AddWithValue("$u", userId);
        cmd.Parameters.AddWithValue("$keep", keep);
        return cmd.ExecuteNonQuery();
    }

    /// <summary>Đã có thông báo cùng loại + cùng mã liên quan trong ngày hôm nay (giờ VN)
    /// chưa — chống trùng 1 lần/ngày của engine nhắc.
    /// Lưu ý: kiểm tra theo Kind + RelatedId, KHÔNG theo tài khoản — engine R1
    /// (nhắc cả người được giao + Quản lý) phải gọi 1 lần trước khi tạo cho cả
    /// 2 người, không gọi lại giữa chừng (lần tạo thứ 2 sẽ bị chặn nhầm).</summary>
    public bool HasToday(NotificationKind kind, long? relatedId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT COUNT(*) FROM Notifications
            WHERE Kind = $k AND date(CreatedAtUtc, '+7 hours') = date('now', '+7 hours')
              AND (RelatedId = $r OR (RelatedId IS NULL AND $r IS NULL));
            """;
        cmd.Parameters.AddWithValue("$k", (int)kind);
        cmd.Parameters.AddWithValue("$r", (object?)relatedId ?? DBNull.Value);
        return (long)cmd.ExecuteScalar()! > 0;
    }

    private static Notification ReadNotification(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Kind = (NotificationKind)r.GetInt32(1),
        Title = r.GetString(2),
        Body = r.GetString(3),
        RelatedId = r.IsDBNull(4) ? null : r.GetInt64(4),
        CreatedAtUtc = DateTime.Parse(r.GetString(5)),
        IsRead = r.GetInt32(6) == 1,
        UserId = r.GetInt64(7)
    };
}
