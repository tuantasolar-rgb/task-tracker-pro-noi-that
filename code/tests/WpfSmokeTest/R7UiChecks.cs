// R7 — WpfSmokeTest: S15 Gantt mở được (chọn dự án + 2 thanh/việc + cờ Trễ 10pp
// + nút "Chốt kế hoạch" + nhãn tuần 13px + trạng thái trống đúng chữ spec).
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// Dùng chung helper lái UI của UiChecks (internal static) + WpfDriver.
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R7UiChecks
{
    public static void RunR7Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R7a S15 mo duoc: chua baseline -> dung chu spec + nut Chot ke hoach + nhan tuan 13px; bam Chot thi het dong chua chot", () =>
        {
            var projectId = UiChecks.Ui(window, () =>
            {
                var svc = new TaskService(db);
                var manager = AppState.Tasks!.CurrentUser;
                var tho = svc.ListUsers().First(u => u.Name == "Anh Thợ");
                var pid = InsertProject(db, "DA-R7A", "Công trình R7a");
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                var t1 = svc.CreateTask(manager, new TaskInput
                {
                    Title = "Lắp tủ bếp R7a",
                    ProjectId = pid,
                    Location = "Bếp",
                    Stage = Stage.LapDatGo,
                    AssigneeId = tho.Id,
                    StartDate = today.AddDays(-10),
                    DueDate = today.AddDays(10),
                });
                svc.AddChecklistItem(manager, t1.Id, "Bước 1", 1);
                svc.AddChecklistItem(manager, t1.Id, "Bước 2", 1);
                svc.SetChecklistDone(manager, svc.ListChecklist(t1.Id)[0].Id, true);
                svc.CreateTask(manager, new TaskInput
                {
                    Title = "Lắp tủ áo R7a",
                    ProjectId = pid,
                    Location = "Phòng ngủ",
                    Stage = Stage.LapDatGo,
                    AssigneeId = tho.Id,
                    StartDate = today.AddDays(-10),
                    DueDate = today.AddDays(10),
                });
                return pid;
            });
            var view = OpenGantt(window, projectId);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var label in new[] { "Lắp tủ bếp R7a", "Lắp tủ áo R7a", "Thực tế 50% · Kế hoạch 0%", "Chưa chốt",
                "Chưa chốt kế hoạch — bấm 'Chốt kế hoạch' để chụp baseline." })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R7a: S15 thiếu dòng '{label}'");
            var weekLabel = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).FirstOrDefault(t =>
                    Regex.IsMatch(t.Text, @"^\d{2}/\d{2}$")));
            UiChecks.Assert(weekLabel is not null, "R7a: S15 thiếu nhãn tuần 'dd/MM'");
            // Đọc FontSize/IsEnabled/Style phải ở trên luồng UI (CI 43d12fab: R7a FAIL luồng).
            var (weekSize, baselineEnabled, baselineUsesPrimary, baselineBtn) = UiChecks.Ui(window, () =>
            {
                var btn = WpfDriver.FindButton(view, "Chốt kế hoạch");
                return (weekLabel!.FontSize,
                    btn?.IsEnabled ?? false,
                    btn is not null && ReferenceEquals(btn.Style, TaskCard.TryStyle("PrimaryButton")),
                    btn);
            });
            UiChecks.Assert(Math.Abs(weekSize - 13) < 0.01, "R7a: nhãn tuần S15 phải 13px");
            UiChecks.Assert(baselineEnabled, "R7a: nút 'Chốt kế hoạch' phải sáng với Quản lý");
            UiChecks.Assert(baselineUsesPrimary, "R7a: nút 'Chốt kế hoạch' phải dùng PrimaryButton");
            WpfDriver.ClickBeginInvoke(baselineBtn
                ?? throw new InvalidOperationException("R7a: S15 thiếu nút 'Chốt kế hoạch'"));
            // GanttView.Refresh() chỉ đặt _noBaselineText.Visibility = Collapsed
            // (GanttView.cs:136), KHÔNG xóa .Text — chờ TextBlock biến mất khỏi cây
            // logic thì không bao giờ đúng → timeout (CI d99690c2: R7a). Chờ dòng đó
            // ẩn (Visibility Collapsed) thay vì chờ hết chữ. WaitFor đã đánh giá
            // predicate trên luồng UI nên đọc .Text/.Visibility ở đây là an toàn.
            UiChecks.WaitFor(window, () =>
            {
                var matches = UiChecks.Descendants<TextBlock>(view)
                    .Where(t => t.Text.Contains("Chưa chốt kế hoạch — bấm", StringComparison.Ordinal))
                    .ToList();
                return matches.Count > 0 && matches.All(t => t.Visibility == Visibility.Collapsed);
            },
                "bấm 'Chốt kế hoạch' thì dòng chưa chốt ẩn");
            UiChecks.Assert(UiChecks.Ui(window, () => new GanttService(db, new TaskService(db)).HasBaseline(projectId)),
                "R7a: bấm 'Chốt kế hoạch' phải lưu baseline vào ProjectBaseline");
            return true;
        });

        runner.Check("R7b S15 co Tre: thuc te 20% vs ke hoach 50% -> co do RedText + 2 thanh 10px (baseline vien tim + thuc te cyan)", () =>
        {
            var projectId = UiChecks.Ui(window, () =>
            {
                var svc = new TaskService(db);
                var manager = AppState.Tasks!.CurrentUser;
                var tho = svc.ListUsers().First(u => u.Name == "Anh Thợ");
                var pid = InsertProject(db, "DA-R7B", "Công trình R7b");
                // Việc 156 (gốc A): seed theo ngày VN — sản phẩm từ việc 150 đã tính
                // PlannedPercent theo LocalDate.Today() (mẫu R5:42/R8:40/R11:45).
                var today = LocalDate.Today();
                var task = svc.CreateTask(manager, new TaskInput
                {
                    Title = "Lắp tủ bếp R7b",
                    ProjectId = pid,
                    Location = "Bếp",
                    Stage = Stage.LapDatGo,
                    AssigneeId = tho.Id,
                    StartDate = today.AddDays(-10),
                    DueDate = today.AddDays(10),
                });
                for (var i = 1; i <= 5; i++) svc.AddChecklistItem(manager, task.Id, $"Bước {i}", 1);
                svc.SetChecklistDone(manager, svc.ListChecklist(task.Id)[0].Id, true);
                new GanttService(db, svc).SetBaseline(manager, pid);
                return pid;
            });
            var view = OpenGantt(window, projectId);
            var late = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).FirstOrDefault(t => t.Text == "Trễ"));
            UiChecks.Assert(late is not null, "R7b: S15 thiếu cờ 'Trễ' khi thực tế thấp hơn kế hoạch hơn 10pp");
            // Đọc Foreground phải ở trên luồng UI (CI 43d12fab: R7b FAIL luồng).
            var lateUsesRedText = UiChecks.Ui(window, () =>
                ReferenceEquals(late!.Foreground, TaskCard.Brush("RedText", "#DC2626")));
            UiChecks.Assert(lateUsesRedText, "R7b: cờ 'Trễ' phải dùng RedText theo theme");
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Thực tế 20% · Kế hoạch 50%", StringComparison.Ordinal)),
                "R7b: S15 thiếu dòng 'Thực tế 20% · Kế hoạch 50%'");
            // Đọc Height/BorderBrush/Background phải ở trên luồng UI (CI 43d12fab: R7b FAIL luồng).
            var (hasBaselineBar, hasActualBar) = UiChecks.Ui(window, () =>
            {
                var bars = UiChecks.Descendants<Border>(view).ToList();
                return (bars.Any(b => Math.Abs(b.Height - 10) < 0.01
                        && ReferenceEquals(b.BorderBrush, TaskCard.Brush("PrimaryText", "#7C3AED"))),
                    bars.Any(b => Math.Abs(b.Height - 10) < 0.01
                        && ReferenceEquals(b.Background, TaskCard.Brush("CyanText", "#0E7490"))));
            });
            UiChecks.Assert(hasBaselineBar, "R7b: S15 thiếu thanh baseline viền tím cao 10px");
            UiChecks.Assert(hasActualBar, "R7b: S15 thiếu thanh thực tế cyan cao 10px");
            return true;
        });

        runner.Check("R7c S15 du an chua co viec -> dung chu spec + nut Tao viec", () =>
        {
            var projectId = UiChecks.Ui(window, () => InsertProject(db, "DA-R7C", "Công trình R7c trống"));
            var view = OpenGantt(window, projectId);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Dự án chưa có việc nào.", StringComparison.Ordinal)),
                "R7c: S15 thiếu dòng 'Dự án chưa có việc nào.'");
            UiChecks.Assert(WpfDriver.FindButton(view, "Tạo việc") is not null,
                "R7c: S15 thiếu nút 'Tạo việc' khi dự án chưa có việc");
            return true;
        });
    }

    private static GanttView OpenGantt(MainWindow window, long projectId)
    {
        UiChecks.Ui(window, () => window.Show(Navigation.Gantt));
        var view = UiChecks.Ui(window, () =>
            (GanttView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
        UiChecks.Ui(window, () =>
        {
            var picker = UiChecks.Descendants<ComboBox>(view).First();
            picker.SelectedItem = picker.Items.OfType<Project>().First(p => p.Id == projectId);
        });
        UiChecks.WaitFor(window, () =>
            UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.Contains("Chốt kế hoạch", StringComparison.Ordinal)),
            "màn Gantt hiện");
        return view;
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
