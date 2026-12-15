// R8 — WpfSmokeTest: N1 chuông + badge + panel 360px + "Mở" đi đúng màn +
// "Xem tất cả" mở S0 lọc attention + "Đánh dấu đã đọc" xóa badge.
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// Dùng chung helper lái UI của UiChecks (internal static) + WpfDriver.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R8UiChecks
{
    public static void RunR8Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R8a Chuong top bar + badge: seed 2 thong bao chua doc -> badge '2'; panel 360px mo duoc, dung chu spec", () =>
        {
            UiChecks.Ui(window, () =>
            {
                var svc = new NotificationService(db);
                var manager = AppState.Tasks!.CurrentUser;
                svc.Create(NotificationKind.Overdue, "Việc quá hạn: TT-R8A — Lắp tủ bếp R8a",
                    "Quá hạn 2 ngày", null, manager.Id);
                svc.Create(NotificationKind.DueToday, "Việc hết hạn hôm nay: TT-R8A2 — Sơn cửa R8a",
                    "Hạn hôm nay", null, manager.Id);
                window.RefreshNotificationBell();
            });
            var (expected, badgeText) = UiChecks.Ui(window, () =>
            {
                window.RefreshNotificationBell();
                var count = new NotificationService(db).UnreadCount(AppState.Tasks!.CurrentUser.Id);
                var badge = UiChecks.Descendants<Border>(window).FirstOrDefault(b =>
                    b.Child is TextBlock tb && int.TryParse(tb.Text, out _)
                    && ReferenceEquals(b.Background, TaskCard.Brush("RedText", "#DC2626")));
                return (count, badge is null ? null : ((TextBlock)badge.Child).Text);
            });
            UiChecks.Assert(expected >= 2, $"R8a: phải có ít nhất 2 chưa đọc sau khi seed, thực tế {expected}");
            UiChecks.Assert(badgeText == expected.ToString(),
                $"R8a: badge chuông phải là '{expected}', thực tế '{badgeText}'");
            var bell = WpfDriver.FindButton(window, "Thông báo")
                ?? throw new InvalidOperationException("R8a: top bar thiếu nút 'Thông báo'");
            WpfDriver.ClickBeginInvoke(bell);
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<NotificationPanel>(window).Any(p => p.IsVisible),
                "panel chuông hiện sau khi bấm chuông");
            var panel = UiChecks.Ui(window, () =>
                UiChecks.Descendants<NotificationPanel>(window).First(p => p.IsVisible));
            // Đọc Width phải ở trên luồng UI (CI 43d12fab: R8a FAIL luồng).
            var panelWidth = UiChecks.Ui(window, () => panel.Width);
            UiChecks.Assert(Math.Abs(panelWidth - 360) < 0.01, "R8a: panel chuông phải rộng 360px");
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(panel).Select(t => t.Text).ToList());
            // "Đánh dấu đã đọc" / "Xem tất cả" là Button Content (NotificationPanel.cs),
            // không phải TextBlock — tìm trong danh sách TextBlock sẽ fail tiếp sau khi
            // sửa lỗi luồng (lỗi ẩn thứ 2 của R8a). Chỉ giữ các nhãn TextBlock thật ở đây.
            foreach (var label in new[] { "Thông báo", "Việc quá hạn: TT-R8A — Lắp tủ bếp R8a",
                "Việc hết hạn hôm nay: TT-R8A2 — Sơn cửa R8a" })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R8a: panel thiếu '{label}'");
            var panelButtons = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(panel).Select(b => b.Content?.ToString() ?? "").ToList());
            UiChecks.Assert(panelButtons.Contains("Đánh dấu đã đọc"), "R8a: panel thiếu nút 'Đánh dấu đã đọc'");
            UiChecks.Assert(panelButtons.Contains("Xem tất cả"), "R8a: panel thiếu nút 'Xem tất cả'");
            UiChecks.Assert(WpfDriver.FindButton(panel, "Mở") is not null, "R8a: mục panel thiếu nút 'Mở'");
            return true;
        });

        runner.Check("R8b Bam 'Mo' tren thong bao viec qua han -> S3 chi tiet viec dung viec", () =>
        {
            var taskId = UiChecks.Ui(window, () =>
            {
                var svc = new TaskService(db);
                var manager = AppState.Tasks!.CurrentUser;
                var pid = InsertProject(db, "DA-R8B", "Công trình R8b");
                // Giao cho chính Quản lý: S0 (TodayView) chỉ hiện việc của người
                // đăng nhập, R8c cần việc này hiện ở S0 lọc attention.
                return svc.CreateTask(manager, new TaskInput
                {
                    Title = "Lắp tủ bếp R8b",
                    ProjectId = pid,
                    Location = "Bếp",
                    Stage = Stage.LapDatGo,
                    AssigneeId = manager.Id,
                    DueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-2),
                }).Id;
            });
            UiChecks.Ui(window, () =>
            {
                var svc = new NotificationService(db);
                var manager = AppState.Tasks!.CurrentUser;
                svc.Create(NotificationKind.Overdue, "Việc quá hạn: Lắp tủ bếp R8b",
                    "Quá hạn 2 ngày", taskId, manager.Id);
                window.RefreshNotificationBell();
            });
            OpenPanel(window);
            var panel = UiChecks.Ui(window, () =>
                UiChecks.Descendants<NotificationPanel>(window).First(p => p.IsVisible));
            var open = WpfDriver.FindButton(panel, "Mở")
                ?? throw new InvalidOperationException("R8b: panel thiếu nút 'Mở'");
            WpfDriver.ClickBeginInvoke(open);
            UiChecks.WaitFor(window, () =>
            {
                var title = WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle");
                return title is not null && title.Text == "Chi tiết việc";
            }, "bấm 'Mở' thì mở S3 chi tiết việc");
            var detail = UiChecks.Ui(window, () =>
                (TaskDetailView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var detailTexts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(detail).Select(t => t.Text).ToList());
            UiChecks.Assert(detailTexts.Any(t => t.Contains("Lắp tủ bếp R8b", StringComparison.Ordinal)),
                "R8b: S3 mở từ thông báo phải là đúng việc 'Lắp tủ bếp R8b'");
            return true;
        });

        runner.Check("R8c 'Xem tat ca' mo S0 da loc attention (qua han + cho nghiem thu)", () =>
        {
            OpenPanel(window);
            var panel = UiChecks.Ui(window, () =>
                UiChecks.Descendants<NotificationPanel>(window).First(p => p.IsVisible));
            var viewAll = WpfDriver.FindButton(panel, "Xem tất cả")
                ?? throw new InvalidOperationException("R8c: panel thiếu nút 'Xem tất cả'");
            WpfDriver.ClickBeginInvoke(viewAll);
            UiChecks.WaitFor(window, () =>
            {
                var title = WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle");
                return title is not null && title.Text == "Việc hôm nay";
            }, "bấm 'Xem tất cả' thì mở S0");
            var today = UiChecks.Ui(window, () =>
                (TodayView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(today).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Lắp tủ bếp R8b", StringComparison.Ordinal)),
                "R8c: S0 lọc attention phải hiện việc quá hạn 'Lắp tủ bếp R8b'");
            return true;
        });

        runner.Check("R8d 'Danh dau da doc' -> badge bien mat (0 chua doc)", () =>
        {
            OpenPanel(window);
            var panel = UiChecks.Ui(window, () =>
                UiChecks.Descendants<NotificationPanel>(window).First(p => p.IsVisible));
            var markAll = WpfDriver.FindButton(panel, "Đánh dấu đã đọc")
                ?? throw new InvalidOperationException("R8d: panel thiếu nút 'Đánh dấu đã đọc'");
            WpfDriver.ClickBeginInvoke(markAll);
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () =>
                    new NotificationService(db).UnreadCount(AppState.Tasks!.CurrentUser.Id)) == 0,
                "đánh dấu đã đọc thì hết chưa đọc");
            UiChecks.Ui(window, () => window.RefreshNotificationBell());
            var badgeVisible = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Border>(window).Any(b =>
                    b.Visibility == Visibility.Visible && b.Child is TextBlock
                    && ReferenceEquals(b.Background, TaskCard.Brush("RedText", "#DC2626"))));
            UiChecks.Assert(!badgeVisible, "R8d: badge phải ẩn khi 0 chưa đọc");
            return true;
        });
    }

    private static void OpenPanel(MainWindow window)
    {
        // Panel đã mở từ check trước (R8a) vẫn hiện nhưng KHÔNG Refresh:
        // ToggleNotificationPanel chỉ Refresh khi mở từ trạng thái ẩn, nên nút
        // "Mở" đầu tiên thuộc về thông báo cũ (R8a) thay vì thông báo mới
        // (R8b). Refresh tường minh trước khi dùng (CI 43d12fab: R8b mở nhầm S1).
        var visible = UiChecks.Ui(window, () =>
        {
            var panel = UiChecks.Descendants<NotificationPanel>(window).FirstOrDefault(p => p.IsVisible);
            if (panel is not null) panel.Refresh();
            return panel is not null;
        });
        if (visible) return;
        var bell = WpfDriver.FindButton(window, "Thông báo")
            ?? throw new InvalidOperationException("R8: top bar thiếu nút 'Thông báo'");
        WpfDriver.ClickBeginInvoke(bell);
        UiChecks.WaitFor(window, () =>
            UiChecks.Descendants<NotificationPanel>(window).Any(p => p.IsVisible),
            "panel chuông hiện sau khi bấm chuông");
    }

    private static long InsertProject(AppDb db, string code, string name)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer) VALUES ($c, $n, 'KH'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        return (long)cmd.ExecuteScalar()!;
    }
}
