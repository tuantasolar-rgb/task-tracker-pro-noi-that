// V2-15 T8 (§D1): engine quét nhắc tự động R1–R5 — chạy khi mở app + mỗi 60 phút.
// Chỉ tạo thông báo trong app (bảng Notifications của T1), không gửi ra ngoài.
// Chống trùng: mỗi quy tắc + mỗi đối tượng chỉ 1 thông báo/ngày
// (NotificationService.HasToday kiểm tra theo Kind + RelatedId, KHÔNG theo tài
// khoản — nên R1 gọi HasToday 1 LẦN trước khi tạo cho cả người được giao +
// Quản lý, không gọi lại giữa chừng kẻo lần tạo thứ 2 bị chặn nhầm).
// "07:00" của R1 hiểu là nhịp hằng ngày nhờ chống trùng 1/ngày (quyết Giám đốc):
// lần quét đầu tiên trong ngày tạo thông báo, KHÔNG hẹn giờ tường 07:00.
// Mỗi quy tắc chạy trong try/catch riêng — 1 quy tắc lỗi không chặn các quy
// tắc còn lại trong cùng lần quét (quét nền không được làm sập app).

namespace TaskTrackerPro.Core;

public sealed class NotificationEngine
{
    /// <summary>R2: việc "Chờ nghiệm thu" quá số ngày này thì nhắc.
    /// Spec §D1 + GetReminders cũ đều là 3 ngày (sửa sau code-review vòng việc 98:
    /// trước đây 2 ngày, lệch spec).</summary>
    public const int WaitingDays = 3;

    /// <summary>R3: báo giá Đã gửi còn ≤ số ngày này hết hiệu lực thì nhắc.</summary>
    public const int ExpiringWithinDays = 3;

    private readonly TaskService _tasks;
    private readonly QuoteService _quotes;
    private readonly InventoryService _inventory;
    private readonly NotificationService _notifications;

    public NotificationEngine(TaskService tasks, QuoteService quotes,
        InventoryService inventory, NotificationService notifications)
    {
        _tasks = tasks;
        _quotes = quotes;
        _inventory = inventory;
        _notifications = notifications;
    }

    /// <summary>Sửa sau code-review (vòng việc 98, N-2): lỗi từng quy tắc trong lần
    /// quét gần nhất — tên quy tắc + loại + thông báo. Core không gọi được
    /// App.LogStartupError (thuộc WPF) nên trả lỗi ra đây để caller (App) ghi log;
    /// Run() vẫn không ném lỗi ra ngoài, 1 quy tắc lỗi không chặn các quy tắc khác.</summary>
    public IReadOnlyList<string> LastErrors { get; private set; } = Array.Empty<string>();

    /// <summary>Chạy cả 5 quy tắc 1 lần. Trả về số thông báo đã tạo.
    /// Lỗi từng quy tắc xem <see cref="LastErrors"/>.</summary>
    public int Run()
    {
        var created = 0;
        var errors = new List<string>();
        foreach (var (name, rule) in new (string, Func<int>)[] { ("R1", RunR1), ("R2", RunR2), ("R3", RunR3), ("R4", RunR4), ("R5", RunR5) })
        {
            try { created += rule(); }
            catch (Exception ex) { errors.Add($"{name}: {ex.GetType().Name}: {ex.Message}"); }
        }
        LastErrors = errors;
        return created;
    }

    private List<User> ActiveUsers() => _tasks.ListUsers();

    private List<User> Managers() =>
        ActiveUsers().Where(u => u.Role == Role.QuanLy).ToList();

    private static bool IsOpen(WorkTask t) =>
        t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy);

    /// <summary>R1: việc quá hạn chưa xong → người được giao + Quản lý.</summary>
    private int RunR1()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (tasks, _) = _tasks.ListTasks(new TaskFilter { Overdue = true, PageSize = 1000 });
        var users = ActiveUsers().ToDictionary(u => u.Id);
        var managers = Managers();
        var created = 0;
        foreach (var t in tasks.Where(IsOpen))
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

    /// <summary>R2: việc "Chờ nghiệm thu" quá 3 ngày (tính từ lần cập nhật cuối —
    /// gửi nghiệm thu đổi trạng thái nên UpdatedAtUtc là lúc bắt đầu chờ) → Quản lý.</summary>
    private int RunR2()
    {
        var now = DateTime.UtcNow;
        var (tasks, _) = _tasks.ListTasks(new TaskFilter { Status = WorkTaskStatus.ChoNghiemThu, PageSize = 1000 });
        var created = 0;
        foreach (var t in tasks)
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

    /// <summary>R3: báo giá Đã gửi còn ≤ 3 ngày hết hiệu lực (dùng Quote.ValidUntil =
    /// QuoteDate + ValidDays, không thêm cột hạn) → Quản lý.</summary>
    private int RunR3()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var quotes = _quotes.ListQuotes(new QuoteFilter { Status = QuoteStatus.DaGui });
        var created = 0;
        foreach (var q in quotes)
        {
            var daysLeft = q.ValidUntil.DayNumber - today.DayNumber;
            if (daysLeft < 0 || daysLeft > ExpiringWithinDays) continue;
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

    /// <summary>R4: vật tư ở/dưới mức nguy cấp (StockStatusOf: NguyCap khi tồn ≤
    /// CriticalLevel, Hết khi tồn ≤ 0) → Quản lý.</summary>
    private int RunR4()
    {
        var created = 0;
        foreach (var (material, stock, status) in _inventory.ListMaterials(MaterialFilter.Default))
        {
            if (status is not (StockStatus.NguyCap or StockStatus.HetHang)) continue;
            if (_notifications.HasToday(NotificationKind.StockCritical, material.Id)) continue;
            var (title, body) = status == StockStatus.HetHang
                ? ($"Hết hàng: {material.Code} — {material.Name}",
                   $"Tồn 0 {material.Unit} — cần nhập thêm.")
                : ($"Vật tư nguy cấp: {material.Code} — {material.Name}",
                   $"Tồn {InventoryService.FormatQty(stock)} {material.Unit} · mức nguy cấp {InventoryService.FormatQty(material.CriticalLevel)} {material.Unit}.");
            foreach (var m in Managers())
            {
                _notifications.Create(NotificationKind.StockCritical, title, body, material.Id, m.Id);
                created++;
            }
        }
        return created;
    }

    /// <summary>R5: nhắc sao lưu dữ liệu — giữ quy tắc 7 ngày hiện có
    /// (TaskService.BackupOverdue dùng Settings.BackupWarnDays) → mọi tài khoản.</summary>
    private int RunR5()
    {
        if (!_tasks.BackupOverdue()) return 0;
        if (_notifications.HasToday(NotificationKind.BackupReminder, null)) return 0;
        var days = _tasks.BackupOverdueDays();
        var body = days < 0
            ? "Chưa sao lưu lần nào — vào Cài đặt để sao lưu."
            : $"Đã {days} ngày chưa sao lưu (ngưỡng {_tasks.Settings.BackupWarnDays} ngày) — vào Cài đặt để sao lưu.";
        var created = 0;
        foreach (var u in ActiveUsers())
        {
            _notifications.Create(NotificationKind.BackupReminder, "Nhắc sao lưu dữ liệu", body, null, u.Id);
            created++;
        }
        return created;
    }
}
