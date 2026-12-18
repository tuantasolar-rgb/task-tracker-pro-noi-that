// R5 — WpfSmokeTest: S0/S1/S2 mở được trên Windows thật + AddRoleDialog đủ 12 key
// + gating nút xóa đợt mẫu theo settings.manage + lưu ngưỡng Workload qua UI.
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// Dùng chung helper lái UI của UiChecks (internal static) + WpfDriver (quy tắc việc 92).
// CHẠY SAU W2–W5 (Program.RunChecks): lúc này người dùng là Quản lý, S6 đã mở qua.
using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R5UiChecks
{
    /// <summary>Tên thứ ngắn như KanbanView.WeekdayShort (private) — dùng cho
    /// test khóa R5h đối chiếu đầu cột lưới Workload.</summary>
    private static string WeekdayShortVn(DateOnly day) => day.DayOfWeek switch
    {
        DayOfWeek.Sunday => "CN",
        DayOfWeek.Monday => "T2",
        DayOfWeek.Tuesday => "T3",
        DayOfWeek.Wednesday => "T4",
        DayOfWeek.Thursday => "T5",
        DayOfWeek.Friday => "T6",
        _ => "T7",
    };

    public static void RunR5Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R5a Seed du lieu mau V2.1 de S0/S1/S2 co viec", () =>
        {
            var batch = UiChecks.Ui(window, () => new SampleDataV21(db).Seed(AppState.Tasks!.CurrentUser));
            UiChecks.Assert(batch is not null && batch.Status == SampleBatchStatus.Active,
                "R5a: seed mẫu phải tạo đợt đang bật");
            return true;
        });

        runner.Check("R5b S0 mo duoc cho Tho: 3 the so + nut Xem tat ca", () =>
        {
            UiChecks.SwitchUser(window, "Anh Thợ", "Việc hôm nay");
            var view = UiChecks.Ui(window, () =>
                (TodayView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var label in new[] { "Việc quá hạn", "Việc hôm nay", "Việc chờ nghiệm thu" })
                UiChecks.Assert(texts.Contains(label), $"R5b: S0 thiếu thẻ số '{label}'");
            var numbers = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Where(t => Math.Abs(t.FontSize - 36) < 0.01).ToList());
            UiChecks.Assert(numbers.Count == 3, $"R5b: S0 phải có đúng 3 số lớn, thấy {numbers.Count}");
            var buttons = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).Select(b => b.Content?.ToString() ?? "").ToList());
            UiChecks.Assert(buttons.Any(b => b.StartsWith("Xem tất cả", StringComparison.Ordinal)),
                "R5b: S0 thiếu nút 'Xem tất cả'");
            UiChecks.Assert(buttons.Contains("+ Tạo việc nhanh"), "R5b: S0 thiếu nút '+ Tạo việc nhanh'");
            return true;
        });

        runner.Check("R5c S1 mo duoc: hang loc + 3 che do + Bang/Eisenhower", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var listBtn = WpfDriver.FindButton(window, "Danh sách việc")
                ?? throw new InvalidOperationException("R5c: thiếu mục sidebar 'Danh sách việc'");
            WpfDriver.ClickBeginInvoke(listBtn);
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle")?.Text == "Danh sách việc",
                "màn Danh sách việc mở");
            var view = UiChecks.Ui(window, () =>
                (TaskListView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Contains("Tìm mã / tiêu đề việc…"),
                "R5c: S1 thiếu placeholder ô tìm đúng chữ spec");
            var buttons = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).Select(b => b.Content?.ToString() ?? "").ToList());
            foreach (var mode in new[] { "Danh sách", "Bảng", "Eisenhower" })
                UiChecks.Assert(buttons.Contains(mode), $"R5c: S1 thiếu nút chế độ '{mode}'");
            UiChecks.Assert(buttons.Contains("Xóa bộ lọc"), "R5c: S1 thiếu nút 'Xóa bộ lọc'");
            UiChecks.Assert(texts.Any(t => t.EndsWith(" việc", StringComparison.Ordinal)),
                "R5c: S1 thiếu số kết quả (… việc)");
            WpfDriver.ClickBeginInvoke(WpfDriver.FindButton(view, "Bảng")
                ?? throw new InvalidOperationException("R5c: S1 thiếu nút 'Bảng'"));
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBlock>(view).Any(t => t.Text == "Mã")
                && UiChecks.Descendants<TextBlock>(view).Any(t => t.Text == "Người")
                && UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.StartsWith("%", StringComparison.Ordinal)),
                "chế độ Bảng hiện tiêu đề cột");
            WpfDriver.ClickBeginInvoke(WpfDriver.FindButton(view, "Eisenhower")
                ?? throw new InvalidOperationException("R5c: S1 thiếu nút 'Eisenhower'"));
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.Contains("Q1 · Khẩn cấp"))
                && UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.Contains("Q4 · Còn lại")),
                "chế độ Eisenhower hiện 4 ô");
            return true;
        });

        runner.Check("R5d S2 mo duoc: 4 cot Kanban + Workload 7 ngay", () =>
        {
            var kanbanBtn = WpfDriver.FindButton(window, "Bảng tiến độ")
                ?? throw new InvalidOperationException("R5d: thiếu mục sidebar 'Bảng tiến độ'");
            WpfDriver.ClickBeginInvoke(kanbanBtn);
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle")?.Text == "Bảng tiến độ",
                "màn Bảng tiến độ mở");
            var view = UiChecks.Ui(window, () =>
                (KanbanView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var col in new[] { "Chuẩn bị", "Sản xuất", "Thi công", "Hoàn thiện & bàn giao" })
                UiChecks.Assert(texts.Contains(col), $"R5d: Kanban thiếu cột '{col}'");
            var buttons = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).Select(b => b.Content?.ToString() ?? "").ToList());
            UiChecks.Assert(buttons.Contains("Tải theo người"), "R5d: S2 thiếu nút 'Tải theo người'");
            WpfDriver.ClickBeginInvoke(WpfDriver.FindButton(view, "Tải theo người")
                ?? throw new InvalidOperationException("R5d: S2 thiếu nút 'Tải theo người'"));
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBlock>(view).Any(t => t.Text == "Người")
                && UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.Contains("Ngưỡng tải:")),
                "chế độ Tải theo người hiện lưới Workload");
            return true;
        });

        runner.Check("R5h Workload moc ngay VN: cot dau ghi dung ngay VN hom nay + viec han hom nay o cot dau", () =>
        {
            // Việc 154 (a) — test khóa: mốc "hôm nay" của lưới Workload phải là
            // ngày VN. Với code cũ (ngày UTC), trong khung 00:00–07:00 VN cột
            // đầu ghi "T5 17/12" trong khi hôm nay là T6 18/12, và việc hạn
            // VN-hôm-nay nằm ở cột 2 thay vì cột đầu → cả 2 assert đều FAIL.
            // Chỉ kiểm bằng BUILD trên VM Linux — chạy thật trên CI Windows
            // step 9, trong khung 00:00–07:00 VN mới bắt được lỗi.
            var vnToday = LocalDate.Today();
            var (projectId, userId, userName) = UiChecks.Ui(window, () =>
            {
                var svc = new TaskService(db);
                var me = AppState.Tasks!.CurrentUser;
                var pid = svc.ListProjects().First().Id;
                var task = svc.CreateTask(me, new TaskInput
                {
                    Title = "Việc 154a hạn hôm nay",
                    ProjectId = pid,
                    AssigneeId = me.Id,
                    DueDate = vnToday,
                });
                svc.StartTask(me, task.Id);
                return (pid, me.Id, me.Name);
            });
            var kanbanBtn = WpfDriver.FindButton(window, "Bảng tiến độ")
                ?? throw new InvalidOperationException("R5h: thiếu mục sidebar 'Bảng tiến độ'");
            WpfDriver.ClickBeginInvoke(kanbanBtn);
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle")?.Text == "Bảng tiến độ",
                "màn Bảng tiến độ mở");
            var view = UiChecks.Ui(window, () =>
                (KanbanView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            WpfDriver.ClickBeginInvoke(WpfDriver.FindButton(view, "Tải theo người")
                ?? throw new InvalidOperationException("R5h: S2 thiếu nút 'Tải theo người'"));
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBlock>(view).Any(t => t.Text == "Người")
                && UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.Contains("Ngưỡng tải:")),
                "chế độ Tải theo người hiện lưới Workload");
            var expectedHeader = $"{WeekdayShortVn(vnToday)} {vnToday:dd/MM}";
            var (headerText, headerBold, countText) = UiChecks.Ui(window, () =>
            {
                var grid = UiChecks.Descendants<Grid>(view)
                    .First(g => g.ColumnDefinitions.Count == Workload.DaysShown + 1);
                string? hText = null; var hBold = false; string? cText = null;
                var myRow = -1;
                foreach (var border in grid.Children.OfType<Border>())
                {
                    if (border.Child is not TextBlock cell) continue;
                    var col = Grid.GetColumn(border);
                    var row = Grid.GetRow(border);
                    if (col == 0 && cell.Text == userName) myRow = row;
                    if (col == 1 && row == 0) { hText = cell.Text; hBold = cell.FontWeight == FontWeights.Bold; }
                }
                if (myRow >= 0)
                    foreach (var border in grid.Children.OfType<Border>())
                        if (Grid.GetColumn(border) == 1 && Grid.GetRow(border) == myRow
                            && border.Child is TextBlock cell) cText = cell.Text;
                return (hText, hBold, cText);
            });
            UiChecks.Assert(headerText == expectedHeader,
                $"R5h: cột đầu lưới Workload phải ghi '{expectedHeader}', thực tế '{headerText ?? "<không có>"}'");
            UiChecks.Assert(headerBold, "R5h: cột đầu lưới Workload phải in đậm (đánh dấu hôm nay)");
            var expectedCount = UiChecks.Ui(window, () =>
            {
                var (tasks, _) = new TaskService(db).ListTasks(new TaskFilter { ProjectId = projectId, PageSize = 1000 });
                return tasks.Count(t => t.AssigneeId == userId && t.Status == WorkTaskStatus.DangLam && t.DueDate == vnToday);
            });
            var expectedCell = expectedCount == 0 ? "–" : expectedCount.ToString();
            UiChecks.Assert(countText == expectedCell,
                $"R5h: ô cột đầu của '{userName}' phải ghi '{expectedCell}', thực tế '{countText ?? "<không có>"}'");
            return true;
        });

        runner.Check("R5e AddRoleDialog du 12 key, co settings.manage, khop PermissionKeys.All", () =>
        {
            UiChecks.Assert(AddRoleDialog.PermissionLabels.Length == 12,
                $"R5e: PermissionLabels có {AddRoleDialog.PermissionLabels.Length} key, kỳ vọng 12");
            UiChecks.Assert(AddRoleDialog.PermissionLabels.Any(p => p.Key == PermissionKeys.SettingsManage),
                "R5e: PermissionLabels thiếu settings.manage");
            UiChecks.Assert(AddRoleDialog.PermissionLabels.Select(p => p.Key).OrderBy(k => k)
                    .SequenceEqual(PermissionKeys.All.OrderBy(k => k)),
                "R5e: PermissionLabels không khớp PermissionKeys.All");
            return true;
        });

        runner.Check("R5f Nut Xoa dot mau: Quan ly thay, Tho khong thay", () =>
        {
            // Đang là Quản lý (cuối R5d) — đợt mẫu đã seed ở R5a vẫn đang bật.
            var view = UiChecks.OpenSettings(window);
            var buttons = UiChecks.ButtonTexts(window, view);
            UiChecks.Assert(buttons.Contains("Xóa đợt mẫu"),
                "R5f: Quản lý không thấy nút 'Xóa đợt mẫu' khi có đợt đang bật");
            UiChecks.SwitchUser(window, "Anh Thợ", "Việc hôm nay");
            view = UiChecks.OpenSettings(window);
            buttons = UiChecks.ButtonTexts(window, view);
            UiChecks.Assert(!buttons.Contains("Xóa đợt mẫu"), "R5f: Thợ vẫn thấy nút 'Xóa đợt mẫu'");
            UiChecks.Assert(!buttons.Contains("Tạo dữ liệu mẫu"), "R5f: Thợ vẫn thấy nút 'Tạo dữ liệu mẫu'");
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            return true;
        });

        runner.Check("R5g Luu nguong tai Workload qua UI: 5 vao DB", () =>
        {
            var view = UiChecks.OpenSettings(window);
            UiChecks.Ui(window, () =>
                UiChecks.BoxNextToLabel(view, "Ngưỡng tải Workload (việc/ngày):").Text = "5");
            UiChecks.ClickAndExpectMessageBox(
                UiChecks.FindButton(window, view, "Lưu ngưỡng tải"),
                "Đã lưu ngưỡng tải Workload.");
            var threshold = UiChecks.Ui(window, () => db.LoadSettings().WorkloadDailyThreshold);
            UiChecks.Assert(threshold == 5, $"R5g: ngưỡng trong DB là {threshold}, kỳ vọng 5");
            return true;
        });
    }
}
