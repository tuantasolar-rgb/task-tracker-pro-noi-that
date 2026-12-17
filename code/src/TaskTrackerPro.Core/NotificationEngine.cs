// R8 (§D1 spec V2.1 / §2.21 kế hoạch 110): engine quét nhắc tự động —
// R1–R5 nhịp 07:00 + R6 nhịp 17:30 (MỚI — N2). Chỉ tạo thông báo trong app
// (bảng Notifications), không gửi ra ngoài, không tự gửi Zalo.
// Chống trùng: mỗi quy tắc + mỗi đối tượng chỉ 1 thông báo/ngày
// (NotificationService.HasToday kiểm tra theo Kind + RelatedId, KHÔNG theo tài
// khoản — nên mỗi quy tắc gọi HasToday 1 LẦN trước khi tạo cho mọi người nhận,
// không gọi lại giữa chừng kẻo lần tạo thứ 2 bị chặn nhầm).
// Nhịp 07:00 của R1–R5 hiểu là nhịp hằng ngày nhờ chống trùng 1/ngày (quyết
// Giám đốc ở V2-15): lần quét đầu tiên trong ngày tạo thông báo, KHÔNG hẹn
// giờ tường 07:00. R6 thì hẹn giờ tường đúng 17:30 (xem RunEveningReminder).
// Mỗi quy tắc chạy trong try/catch riêng — 1 quy tắc lỗi không chặn các quy
// tắc còn lại trong cùng lần quét (quét nền không được làm sập app).
// Viết lại sạch từ V2-15, giữ nguyên ý + sửa theo ticket R8 đợt 2: R2 mới
// (việc hết hạn hôm nay), R3 báo giá "dưới 7 ngày" (V2-15 là ≤ 3 ngày),
// R4 tồn kho thấp theo WarnLevel (V2-15 chỉ nhắc mức nguy cấp), bỏ nhắc
// sao lưu (không có trong R1–R5 của ticket R8), thêm R6 17:30.

namespace TaskTrackerPro.Core;

public sealed class NotificationEngine
{
    /// <summary>R3: việc "Chờ nghiệm thu" quá số ngày này thì nhắc (spec §D1).</summary>
    public const int WaitingDays = 3;

    /// <summary>R4: báo giá Đã gửi còn dưới số ngày này hết hiệu lực thì nhắc
    /// (ticket R8: "dưới 7 ngày" — hết hạn đúng 7 ngày nữa thì chưa nhắc).</summary>
    public const int QuoteExpiringWithinDays = 7;

    /// <summary>R6: giờ tường nhắc báo cáo cuối ngày (spec V2.1 §D5: 17:30, 1 lần/ngày).</summary>
    public const int EveningHour = 17;

    public const int EveningMinute = 30;

    private readonly AppDb _db;
    private readonly TaskService _tasks;
    private readonly NotificationService _notifications;
    private readonly Func<DateTime> _clock;

    /// <param name="clock">Giờ tường hiện tại (mặc định giờ máy local).
    /// Test truyền mock đồng hồ để kiểm R6 đúng 17:30.</param>
    public NotificationEngine(AppDb db, TaskService tasks, NotificationService notifications,
        Func<DateTime>? clock = null)
    {
        _db = db;
        _tasks = tasks;
        _notifications = notifications;
        _clock = clock ?? (() => DateTime.Now);
    }

    /// <summary>R6 có kích hoạt trong lần <see cref="Run"/> vừa rồi không —
    /// MainWindow đọc để mở S16 (Zalo Hub) đúng lúc 17:30.</summary>
    public bool EveningReminderFired { get; private set; }

    /// <summary>Lỗi từng quy tắc trong lần quét gần nhất — tên quy tắc + loại +
    /// thông báo. Core không gọi được App.LogStartupError (thuộc WPF) nên trả
    /// lỗi ra đây để caller ghi log; Run() vẫn không ném lỗi ra ngoài.</summary>
    public IReadOnlyList<string> LastErrors { get; private set; } = Array.Empty<string>();

    /// <summary>SPEC-N7 (việc 129): dự án bị loại khỏi quét lần này — có ≥1 nhóm Zalo
    /// và mọi nhóm đều tắt quét (xem <see cref="ZaloService.ScanExcludedProjectIds"/>).
    /// Tính 1 lần đầu Run() để R1–R4 dùng chung; R5 (vật tư) không gắn dự án nên
    /// không lọc, R6 kiểm riêng (không còn nhóm nào bật thì không bắn nhắc).</summary>
    private HashSet<long> _scanExcludedProjects = new();

    /// <summary>Chạy 5 quy tắc R1–R5 + kiểm R6 17:30, 1 lần. Trả về số thông báo
    /// đã tạo. Lỗi từng quy tắc xem <see cref="LastErrors"/>.</summary>
    public int Run()
    {
        EveningReminderFired = false;
        _scanExcludedProjects = new ZaloService(_db).ScanExcludedProjectIds();
        var created = 0;
        var errors = new List<string>();
        foreach (var (name, rule) in new (string, Func<int>)[]
        {
            ("R1", RunR1), ("R2", RunR2), ("R3", RunR3), ("R4", RunR4), ("R5", RunR5),
        })
        {
            try
            {
                created += rule();
            }
            catch (Exception ex)
            {
                errors.Add($"{name}: {ex.GetType().Name}: {ex.Message}");
            }
        }

        try
        {
            created += RunEveningReminder(_clock());
        }
        catch (Exception ex)
        {
            errors.Add($"R6: {ex.GetType().Name}: {ex.Message}");
        }

        LastErrors = errors;
        return created;
    }

    private List<User> ActiveUsers() => _tasks.ListUsers();

    private List<User> Managers() =>
        ActiveUsers().Where(u => u.Role == Role.QuanLy).ToList();

    private static bool IsOpen(WorkTask t) =>
        t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy);

    /// <summary>Giờ tường hiện tại theo UTC — so với UpdatedAtUtc/CreatedAtUtc
    /// (đều lưu UTC). Ngày lịch (DueDate/QuoteDate) thì lấy theo giờ local.</summary>
    private DateTime NowUtc => _clock().ToUniversalTime();

    // Việc 150 (F9/R11): "hôm nay" của engine theo ngày VN (LocalDate.Today()),
    // không phụ thuộc múi giờ máy — trên CI chạy UTC, _clock() là ngày UTC.
    // KHÔNG động _clock(): nhắc 17:30 (R6) vẫn theo giờ tường của máy.
    private DateOnly TodayLocal => LocalDate.Today();

    /// <summary>R1: việc quá hạn chưa xong → người được giao + Quản lý.</summary>
    private int RunR1()
    {
        var today = TodayLocal;
        var (tasks, _) = _tasks.ListTasks(new TaskFilter { Overdue = true, PageSize = 1000 });
        var users = ActiveUsers().ToDictionary(u => u.Id);
        var managers = Managers();
        var created = 0;
        foreach (var t in tasks.Where(IsOpen).Where(t => !_scanExcludedProjects.Contains(t.ProjectId)))
        {
            if (_notifications.HasToday(NotificationKind.Overdue, t.Id)) continue;
            var days = today.DayNumber - t.DueDate.DayNumber;
            var recipients = new List<User>();
            if (users.TryGetValue(t.AssigneeId, out var assignee)) recipients.Add(assignee);
            recipients.AddRange(managers.Where(m => m.Id != t.AssigneeId));
            foreach (var u in recipients)
            {
                _notifications.Create(NotificationKind.Overdue,
                    $"Việc quá hạn: {t.Code} — {t.Title}",
                    $"Quá hạn {days} ngày · Hạn {t.DueDate:dd/MM/yyyy}",
                    t.Id, u.Id);
                created++;
            }
        }

        return created;
    }

    /// <summary>R2 (MỚI R8): việc chưa xong hết hạn đúng hôm nay → người được
    /// giao + Quản lý. Việc đã hoàn thành/hủy hạn hôm nay thì không nhắc.</summary>
    private int RunR2()
    {
        var today = TodayLocal;
        var (tasks, _) = _tasks.ListTasks(new TaskFilter { DueDate = today, PageSize = 1000 });
        var users = ActiveUsers().ToDictionary(u => u.Id);
        var managers = Managers();
        var created = 0;
        foreach (var t in tasks.Where(IsOpen).Where(t => !_scanExcludedProjects.Contains(t.ProjectId)))
        {
            if (_notifications.HasToday(NotificationKind.DueToday, t.Id)) continue;
            var recipients = new List<User>();
            if (users.TryGetValue(t.AssigneeId, out var assignee)) recipients.Add(assignee);
            recipients.AddRange(managers.Where(m => m.Id != t.AssigneeId));
            foreach (var u in recipients)
            {
                _notifications.Create(NotificationKind.DueToday,
                    $"Việc hết hạn hôm nay: {t.Code} — {t.Title}",
                    $"Hạn hôm nay {t.DueDate:dd/MM/yyyy} — xử lý ngay kẻo trễ hạn.",
                    t.Id, u.Id);
                created++;
            }
        }

        return created;
    }

    /// <summary>R3: việc "Chờ nghiệm thu" quá 3 ngày (tính từ lần cập nhật cuối —
    /// gửi nghiệm thu đổi trạng thái nên UpdatedAtUtc là lúc bắt đầu chờ) → Quản lý.</summary>
    private int RunR3()
    {
        var now = NowUtc;
        var (tasks, _) = _tasks.ListTasks(new TaskFilter { Status = WorkTaskStatus.ChoNghiemThu, PageSize = 1000 });
        var created = 0;
        foreach (var t in tasks.Where(t => !_scanExcludedProjects.Contains(t.ProjectId)))
        {
            if (t.UpdatedAtUtc >= now.AddDays(-WaitingDays)) continue;
            if (_notifications.HasToday(NotificationKind.PendingAcceptance, t.Id)) continue;
            var days = (int)(now - t.UpdatedAtUtc).TotalDays;
            foreach (var m in Managers())
            {
                _notifications.Create(NotificationKind.PendingAcceptance,
                    $"Chờ nghiệm thu quá {WaitingDays} ngày: {t.Code} — {t.Title}",
                    $"Chờ nghiệm thu {days} ngày · từ {t.UpdatedAtUtc.ToLocalTime():dd/MM/yyyy}",
                    t.Id, m.Id);
                created++;
            }
        }

        return created;
    }

    /// <summary>R4: báo giá Đã gửi còn dưới 7 ngày hết hiệu lực (dùng
    /// Quote.ValidUntil = QuoteDate + ValidDays, không thêm cột hạn) → Quản lý.
    /// Báo giá đã hết hạn hoặc còn đúng 7 ngày trở lên thì không nhắc.</summary>
    private int RunR4()
    {
        var today = TodayLocal;
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, Code, ProjectName, QuoteDate, ValidDays, ProjectId FROM Quotes WHERE Status = 1;
            """;
        var quotes = new List<(long Id, string Code, string ProjectName, DateOnly ValidUntil, long? ProjectId)>();
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                var quoteDate = DateOnly.Parse(r.GetString(3));
                quotes.Add((r.GetInt64(0), r.GetString(1), r.GetString(2),
                    quoteDate.AddDays(r.GetInt32(4)),
                    r.IsDBNull(5) ? null : r.GetInt64(5)));
            }
        }

        var created = 0;
        foreach (var q in quotes)
        {
            // SPEC-N7: báo giá thuộc dự án đã tắt quét thì không nhắc
            // (ProjectId null = không gán được dự án → vẫn nhắc như cũ).
            if (q.ProjectId.HasValue && _scanExcludedProjects.Contains(q.ProjectId.Value)) continue;
            var daysLeft = q.ValidUntil.DayNumber - today.DayNumber;
            if (daysLeft < 0 || daysLeft >= QuoteExpiringWithinDays) continue;
            if (_notifications.HasToday(NotificationKind.QuoteExpiring, q.Id)) continue;
            var body = daysLeft == 0
                ? "Hết hiệu lực hôm nay — liên hệ khách trước khi báo giá hết hạn."
                : $"Còn {daysLeft} ngày hết hiệu lực (hạn {q.ValidUntil:dd/MM/yyyy}).";
            foreach (var m in Managers())
            {
                _notifications.Create(NotificationKind.QuoteExpiring,
                    $"Báo giá sắp hết hạn: {q.Code} — {q.ProjectName}",
                    body, q.Id, m.Id);
                created++;
            }
        }

        return created;
    }

    /// <summary>R5: vật tư tồn kho thấp — tồn (tồn đầu + nhập − xuất các phiếu
    /// Hoàn thành) ở/dưới mức cảnh báo WarnLevel đã đặt (WarnLevel 0 = không
    /// đặt mức) → Quản lý. Tồn 0 thì tiêu đề "Hết hàng".</summary>
    private int RunR5()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT m.Id, m.Code, m.Name, m.Unit, m.WarnLevel,
                m.OpeningStock + COALESCE((SELECT SUM(CASE WHEN s.Type = 0 THEN s.Quantity ELSE -s.Quantity END)
                    FROM StockSlips s WHERE s.MaterialId = m.Id AND s.Status = 1), 0)
            FROM Materials m ORDER BY m.Name;
            """;
        var lows = new List<(long Id, string Code, string Name, string Unit, double WarnLevel, double Stock)>();
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                var warn = r.GetDouble(4);
                var stock = r.GetDouble(5);
                if (warn > 0 && stock <= warn)
                    lows.Add((r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), warn, stock));
            }
        }

        var created = 0;
        foreach (var m in lows)
        {
            if (_notifications.HasToday(NotificationKind.StockLow, m.Id)) continue;
            var (title, body) = m.Stock <= 0
                ? ($"Hết hàng: {m.Code} — {m.Name}",
                   $"Tồn 0 {m.Unit} — cần nhập thêm.")
                : ($"Tồn kho thấp: {m.Code} — {m.Name}",
                   $"Tồn {m.Stock} {m.Unit} · mức cảnh báo {m.WarnLevel} {m.Unit}.");
            foreach (var mgr in Managers())
            {
                _notifications.Create(NotificationKind.StockLow, title, body, m.Id, mgr.Id);
                created++;
            }
        }

        return created;
    }

    /// <summary>R6 (MỚI — N2, spec V2.1 §D5): đúng 17:30 mỗi ngày, nhắc Quản lý
    /// soạn báo cáo cuối ngày. Chỉ kích hoạt trong đúng phút 17:30 (17:29 chưa,
    /// 17:31 đã muộn — máy mở sau 17:30 không bắn muộn) và chỉ 1 lần/ngày
    /// (dedupe HasToday). Timer trong app tick mỗi phút nên luôn có 1 tick rơi
    /// vào đúng phút 17:30. Trả về số thông báo đã tạo (0 nếu không kích hoạt).
    /// Nội dung mẫu 5 đầy đủ thuộc R14/S16 — ticket này CHỈ tạo nhắc + mở S16
    /// + ghi nhật ký (bản thân thông báo là 1 dòng nhật ký, đọc lại bằng
    /// <see cref="NotificationService.ListReminderLog"/>); không tự gửi Zalo.</summary>
    public int RunEveningReminder(DateTime now)
    {
        var at = now.TimeOfDay;
        if (at < new TimeSpan(EveningHour, EveningMinute, 0)
            || at >= new TimeSpan(EveningHour, EveningMinute + 1, 0)) return 0;
        if (_notifications.HasToday(NotificationKind.EndOfDayReport, null)) return 0;
        // SPEC-N7: có nhóm mà mọi nhóm đều tắt quét thì không bắn nhắc R6
        // (không còn nhóm nào để soạn báo cáo cuối ngày); chưa có nhóm nào
        // thì nhắc như cũ (mặc định BẬT — khớp hành vi hiện tại).
        var groups = new ZaloService(_db).ListGroups();
        if (groups.Count > 0 && groups.All(g => !g.IncludeInScan)) return 0;
        var managers = Managers();
        if (managers.Count == 0) return 0;
        foreach (var m in managers)
        {
            _notifications.Create(NotificationKind.EndOfDayReport,
                "Báo cáo cuối ngày — soạn mẫu 5 (17:30)",
                "Đã 17:30 — mở Zalo Hub (S16) để soạn báo cáo cuối ngày theo mẫu 5 "
                + "(Công trình · Khối lượng hôm nay · Kế hoạch ngày mai · Vướng mắc · Đánh giá tiến độ). "
                + "Nội dung mẫu 5 đầy đủ thuộc R14; nhắc này chỉ mở màn + ghi nhật ký, không tự gửi Zalo.",
                null, m.Id);
        }

        EveningReminderFired = true;
        return managers.Count;
    }
}
