// R11 — WpfSmokeTest: S7 Dashboard (4 KPI + lọc Giai đoạn/Kỳ + 6 biểu đồ OxyPlot +
// drill-down S1 + nhật ký nhắc + dòng phụ giá trị tồn kho) và S4 Tổng quan dự án
// (tiến độ + baseline + dải tiền nhân công + ẩn tiền theo vai trò).
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// Số KPI đối chiếu với DashboardService tính tại chỗ (bài học việc 92 — KPI
// không hard-code); DB smoke đã có dữ liệu từ các check trước nên không assert
// số tuyệt đối, chỉ assert UI hiện đúng số service tính.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using OxyPlot.Wpf;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R11UiChecks
{
    public static void RunR11Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R11a S7 mo duoc: 4 KPI + loc Giai doan/Ky + 6 bieu do + nhat ky nhac + nut Xuat bao cao", () =>
        {
            UiChecks.Ui(window, () => R11Seed.InsertDashboardData(db));
            UiChecks.Ui(window, () => window.Show(Navigation.Dashboard));
            var view = UiChecks.Ui(window, () =>
                (DashboardView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var label in new[]
            {
                "Việc đang mở", "Việc trễ hạn", "Việc chờ nghiệm thu", "Việc hoàn thành",
                "Giai đoạn thi công", "Kỳ báo cáo", "Nhật ký nhắc gần đây",
                "BĐ1 — Việc mở theo trạng thái", "BĐ2 — Việc quá hạn theo người",
                "BĐ3 — Việc hoàn thành mỗi tuần", "BĐ4 — Việc chờ nghiệm thu",
                "BĐ5 — Tiến độ theo dự án", "BĐ6 — Vật tư báo thiếu",
                "■ Kế hoạch ■ Thực tế", "Nhắc R11",
            })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R11a: S7 thiếu '{label}'");
            var buttons = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).Select(b => b.Content?.ToString() ?? "").ToList());
            foreach (var b in new[] { "Xóa bộ lọc", "Xuất báo cáo", "In báo cáo" })
                UiChecks.Assert(buttons.Contains(b), $"R11a: S7 thiếu nút '{b}'");
            // 6 PlotView OxyPlot thật (không phải placeholder).
            var plots = UiChecks.Ui(window, () => UiChecks.Descendants<PlotView>(view).Count());
            UiChecks.Assert(plots == 6, $"R11a: S7 phải có 6 PlotView, thực tế {plots}");
            // KPI trên UI phải bằng đúng số DashboardService tính tại chỗ.
            var expected = UiChecks.Ui(window, () =>
                new DashboardService(db).GetKpis(DashboardFilter.Default, AppState.Tasks!.CurrentUser));
            AssertKpi(window, view, "Việc đang mở", expected.OpenCount);
            AssertKpi(window, view, "Việc trễ hạn", expected.OverdueCount);
            AssertKpi(window, view, "Việc chờ nghiệm thu", expected.WaitingCount);
            AssertKpi(window, view, "Việc hoàn thành", expected.CompletedCount);
            return true;
        });

        runner.Check("R11b Dong phu gia tri ton kho: Quan ly thay dung so service, doi loc khong doi, Tho an", () =>
        {
            // Tự đảm bảo Quản lý ở đầu check — R10d FAIL có thể để user kẹt ở Thợ
            // (CI d99690c2: R11c cascade). Check này assert theo vai trò Quản lý.
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => window.Show(Navigation.Dashboard));
            var view = UiChecks.Ui(window, () =>
                (DashboardView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            // Trạng thái dòng phụ phải là 1 trong 2 dạng hợp lệ (có số hoặc chưa đủ dữ liệu).
            var subBefore = StockSubText(window, view);
            UiChecks.Assert(subBefore is not null, "R11b: Quản lý không thấy dòng phụ giá trị tồn kho trên thẻ KPI 3");
            // Thêm vật tư có đơn giá rồi đối chiếu đúng số service tính.
            UiChecks.Ui(window, () => R11Seed.InsertMaterial(db, "GO-R11A", 4, 250_000));
            UiChecks.Ui(window, () => window.Show(Navigation.Dashboard));
            var total = UiChecks.Ui(window, () => new StockService(db).TotalStockValue());
            UiChecks.Assert(total is not null, "R11b: TotalStockValue phải có số sau khi thêm vật tư có đơn giá");
            var expected = $"Giá trị tồn kho: {MoneyFormat.Vnd(total!.Value)}";
            var actual = StockSubText(window, view);
            Console.WriteLine($"R11b: dong phu UI='{actual ?? "<null>"}' ky vong='{expected}'");
            UiChecks.Assert(actual == expected,
                $"R11b: dòng phụ phải là '{expected}', UI thật là '{actual ?? "<null>"}'");
            // Đổi lọc Giai đoạn → dòng phụ KHÔNG đổi (KPI kho không chịu lọc).
            UiChecks.Ui(window, () =>
            {
                var stageBox = UiChecks.Descendants<ComboBox>(view)
                    .First(c => c.Items.Count == 9);
                stageBox.SelectedIndex = 6; // Lắp đặt nội thất gỗ
            });
            var actualAfterFilter = StockSubText(window, view);
            Console.WriteLine($"R11b: dong phu sau doi loc UI='{actualAfterFilter ?? "<null>"}' ky vong='{expected}'");
            UiChecks.Assert(actualAfterFilter == expected,
                $"R11b: đổi lọc Giai đoạn làm dòng phụ giá trị tồn kho đổi theo — UI thật là '{actualAfterFilter ?? "<null>"}', kỳ vọng '{expected}'");
            UiChecks.Ui(window, () =>
            {
                var stageBox = UiChecks.Descendants<ComboBox>(view)
                    .First(c => c.Items.Count == 9);
                stageBox.SelectedIndex = 0;
            });
            // Thợ không thấy dòng phụ tiền: DashboardView.Refresh() chỉ Collapsed
            // dòng phụ, không xóa .Text (đúng thiết kế) — assert theo Visibility
            // thay vì assert chữ là null (CI cda01c23: R11b phần Thợ FAIL).
            UiChecks.SwitchUser(window, "Anh Thợ", "Việc hôm nay");
            UiChecks.Ui(window, () => window.Show(Navigation.Dashboard));
            var subVisibility = StockSubVisibility(window, view);
            UiChecks.Assert(subVisibility == Visibility.Collapsed,
                $"R11b: Thợ vẫn thấy dòng phụ giá trị tồn kho (Visibility={subVisibility?.ToString() ?? "<không có dòng phụ>"})");
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            return true;
        });

        runner.Check("R11c S4 mo duoc: tien do + baseline + dai tien nhan cong, Tho an dai tien", () =>
        {
            // Tự đảm bảo Quản lý ở đầu check — SetBaseline cần quyền Quản lý;
            // R10d FAIL có thể để user kẹt ở Thợ → RequireManager chặn (CI d99690c2).
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => window.Show(Navigation.Projects));
            var view = UiChecks.Ui(window, () =>
                (ProjectOverviewView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            // ProjectOverviewView dựng nhiều TextBlock bằng Inlines (dòng 158, 161,
            // 165, 167, 238-246) — .Text rỗng với các TextBlock đó; đọc bằng
            // UiChecks.FullText (nối chữ các Run). CI 43d12fab: R11c FAIL thiếu
            // "Tiến độ tổng:" / "Chưa chốt kế hoạch." / "TT-R11A1/A2".
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(UiChecks.FullText).ToList());
            foreach (var label in new[]
            {
                "Dự án R11", "Tiến độ tổng:", "Chưa chốt kế hoạch.",
                "Việc quá hạn", "Chờ nghiệm thu", "Vật tư thiếu", "Hoàn thành tuần này",
                "Chi phí nhân công:", "Danh sách việc (việc tắc trước):",
                "TT-R11A1", "TT-R11A2",
            })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R11c: S4 thiếu '{label}'");
            var buttons = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).Select(b => b.Content?.ToString() ?? "").ToList());
            foreach (var b in new[] { "Xuất báo cáo", "In báo cáo" })
                UiChecks.Assert(buttons.Contains(b), $"R11c: S4 thiếu nút '{b}'");
            // Chốt baseline rồi mở lại → hiện "Kế hoạch ...%".
            UiChecks.Ui(window, () =>
            {
                var projectId = new TaskService(db).ListProjects().First(p => p.Code == "DA-R11").Id;
                new GanttService(db, new TaskService(db)).SetBaseline(AppState.Tasks!.CurrentUser, projectId);
            });
            UiChecks.Ui(window, () => window.Show(Navigation.Projects));
            texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(UiChecks.FullText).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Kế hoạch", StringComparison.Ordinal)),
                "R11c: S4 sau khi chốt baseline phải hiện 'Kế hoạch'");
            // Thợ: vẫn thấy dự án + danh sách việc, nhưng ẩn dải tiền nhân công.
            // Dải tiền chỉ Collapsed với Thợ, .Text vẫn còn trong cây logic
            // (ProjectOverviewView.cs:177-184) — assert theo Visibility, không
            // assert chữ biến mất (CI cda01c23: R11c phần Thợ FAIL).
            UiChecks.SwitchUser(window, "Anh Thợ", "Việc hôm nay");
            UiChecks.Ui(window, () => window.Show(Navigation.Projects));
            texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(UiChecks.FullText).ToList());
            var moneyVisibilities = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view)
                    .Where(t => UiChecks.FullText(t).Contains("Chi phí nhân công:", StringComparison.Ordinal))
                    .Select(t => t.Visibility)
                    .ToList());
            UiChecks.Assert(moneyVisibilities.Count > 0
                    && moneyVisibilities.All(v => v == Visibility.Collapsed),
                "R11c: Thợ vẫn thấy dải tiền nhân công ở S4");
            UiChecks.Assert(texts.Any(t => t.Contains("Dự án R11", StringComparison.Ordinal)),
                "R11c: Thợ phải vẫn thấy S4");
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            return true;
        });

        runner.Check("R11e S4 dong qua han to do: viec han VN-hom-qua do + dam trong khung 00:00-07:00", () =>
        {
            // Việc 154 (b) — test khóa: dòng việc quá hạn ở S4 phải tô đỏ + đậm
            // khi hạn < hôm nay theo giờ VN. Với code cũ (điều kiện inline ngày
            // UTC), trong khung 00:00–07:00 VN việc hạn VN-hôm-qua (= UTC-hôm-nay)
            // KHÔNG đỏ — trong khi thẻ số + thứ tự danh sách trên cùng màn đã
            // đếm/xếp nó là quá hạn. Chỉ kiểm bằng BUILD trên VM Linux — chạy
            // thật trên CI Windows step 9, trong khung 00:00–07:00 VN mới bắt
            // được lỗi.
            var vnToday = LocalDate.Today();
            var taskCode = UiChecks.Ui(window, () =>
            {
                var svc = new TaskService(db);
                var me = AppState.Tasks!.CurrentUser;
                var projectId = svc.ListProjects().First(p => p.Code == "DA-R11").Id;
                var task = svc.CreateTask(me, new TaskInput
                {
                    Title = "Việc 154b hạn hôm qua",
                    ProjectId = projectId,
                    AssigneeId = me.Id,
                    DueDate = vnToday.AddDays(-1),
                });
                svc.StartTask(me, task.Id);
                return task.Code;
            });
            UiChecks.Ui(window, () => window.Show(Navigation.Projects));
            var view = UiChecks.Ui(window, () =>
                (ProjectOverviewView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var (fgColor, isBold) = UiChecks.Ui(window, () =>
            {
                var line = UiChecks.Descendants<TextBlock>(view)
                    .First(t => UiChecks.FullText(t).Contains(taskCode, StringComparison.Ordinal));
                var statusRun = line.Inlines.OfType<Run>().ElementAt(1);
                var color = (statusRun.Foreground as SolidColorBrush)?.Color;
                return (color, statusRun.FontWeight == FontWeights.Bold);
            });
            var expectedRed = ((SolidColorBrush)TaskCard.Brush("RedText", "#DC2626")).Color;
            UiChecks.Assert(fgColor == expectedRed,
                $"R11e: dòng việc quá hạn ở S4 phải đỏ (#{expectedRed.R:X2}{expectedRed.G:X2}{expectedRed.B:X2}), thực tế '{(fgColor is null ? "<không phải SolidColorBrush>" : $"#{fgColor.Value.R:X2}{fgColor.Value.G:X2}{fgColor.Value.B:X2}")}'");
            UiChecks.Assert(isBold, "R11e: dòng việc quá hạn ở S4 phải in đậm");
            return true;
        });

        runner.Check("R11d Drill-down: ShowTaskList loc qua han mo S1 dung so viec", () =>
        {
            var expected = UiChecks.Ui(window, () =>
            {
                var (_, total) = new TaskService(db).ListTasks(new TaskFilter { Overdue = true });
                return total;
            });
            UiChecks.Ui(window, () =>
                window.ShowTaskList(DashboardService.FilterForOverdue(DashboardFilter.Default)));
            var title = UiChecks.Ui(window, () =>
                WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle")?.Text);
            UiChecks.Assert(title == "Danh sách việc", $"R11d: drill-down phải mở S1, thực tế '{title}'");
            var view = UiChecks.Ui(window, () =>
                (TaskListView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains($"{expected} việc", StringComparison.Ordinal)),
                $"R11d: S1 sau drill-down phải hiện '{expected} việc'");
            return true;
        });
    }

    /// <summary>Số KPI trên thẻ có nhãn cho trước (thẻ = Border chứa StackPanel
    /// [nhãn, số, (dòng phụ)]).</summary>
    private static void AssertKpi(MainWindow window, DashboardView view, string label, int expected)
    {
        var value = UiChecks.Ui(window, () =>
        {
            foreach (var border in UiChecks.Descendants<Border>(view))
            {
                var parts = UiChecks.Descendants<TextBlock>(border).Select(t => t.Text).ToList();
                if (parts.Count >= 2 && parts[0] == label) return parts[1];
            }
            return null;
        });
        UiChecks.Assert(value == expected.ToString(),
            $"R11a: KPI '{label}' trên UI là '{value}', service tính {expected}");
    }

    private static string? StockSubText(MainWindow window, DashboardView view) =>
        UiChecks.Ui(window, () =>
        {
            var texts = UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList();
            return texts.FirstOrDefault(t =>
                t.StartsWith("Giá trị tồn kho:", StringComparison.Ordinal)
                || t == "Chưa đủ dữ liệu đơn giá nhập");
        });

    /// <summary>Visibility của TextBlock dòng phụ giá trị tồn kho (null nếu
    /// không có dòng nào khớp — để assert FAIL rõ thay vì pass ảo).</summary>
    private static Visibility? StockSubVisibility(MainWindow window, DashboardView view) =>
        UiChecks.Ui(window, () =>
        {
            var tb = UiChecks.Descendants<TextBlock>(view).FirstOrDefault(t =>
                t.Text.StartsWith("Giá trị tồn kho:", StringComparison.Ordinal)
                || t.Text == "Chưa đủ dữ liệu đơn giá nhập");
            return tb?.Visibility;
        });

    /// <summary>Seed dữ liệu R11 trên DB smoke (chạy trên luồng UI — AppDb 1 connection).</summary>
    private static class R11Seed
    {
        public static void InsertDashboardData(AppDb db)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var now = DateTime.UtcNow.ToString("o");
            using (var cmd = db.Conn.CreateCommand())
            {
                cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer) VALUES ('DA-R11', 'Dự án R11', 'KH'); SELECT last_insert_rowid();";
                var projectId = (long)cmd.ExecuteScalar()!;
                var managerId = AppState.Tasks!.CurrentUser.Id;
                var thoId = ScalarLong(db, "SELECT Id FROM Users WHERE Role = 2 ORDER BY Id LIMIT 1;");
                InsertTask(db, "TT-R11A1", projectId, 1, 0, today.AddDays(2), now, null, managerId, thoId);
                InsertTask(db, "TT-R11A2", projectId, 2, 1, today.AddDays(-1), now, null, managerId, thoId);
                InsertTask(db, "TT-R11A3", projectId, 3, 2, today.AddDays(-2), now, null, managerId, thoId);
                InsertTask(db, "TT-R11A4", projectId, 4, 3, today.AddDays(-1), now, now, managerId, thoId);
                InsertTask(db, "TT-R11A5", projectId, 6, 0, today.AddDays(5), now, null, managerId, thoId);
                // LaborCost cho việc A1 để S4 có dải tiền khác 0.
                Exec(db, "UPDATE Tasks SET LaborCost = 1500000 WHERE Code = 'TT-R11A1';");
            }
            InsertNotification(db, AppState.Tasks!.CurrentUser.Id, "Nhắc R11");
        }

        public static void InsertMaterial(AppDb db, string code, double openingStock, double avgCost)
        {
            Exec(db,
                "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) " +
                $"VALUES ('{code}', 'Vật tư {code}', 'tấm', 0, {openingStock.ToString(System.Globalization.CultureInfo.InvariantCulture)}, 0, 0, " +
                $"{avgCost.ToString(System.Globalization.CultureInfo.InvariantCulture)}, '2026-12-15T00:00:00Z');");
        }

        private static void InsertTask(AppDb db, string code, long projectId, int stage, int status,
            DateOnly due, string now, string? completedAtUtc, long managerId, long thoId)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                    SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc,
                    LaborCost, SampleBatchId)
                VALUES ($c, $t, '', $p, 'Bếp', $st, $ag, $ae, NULL, 1, $s, NULL, $dd, $now, $now, $done, 0, NULL);
                """;
            cmd.Parameters.AddWithValue("$c", code);
            cmd.Parameters.AddWithValue("$t", "Việc " + code);
            cmd.Parameters.AddWithValue("$p", projectId);
            cmd.Parameters.AddWithValue("$st", stage);
            cmd.Parameters.AddWithValue("$ag", managerId);
            cmd.Parameters.AddWithValue("$ae", thoId);
            cmd.Parameters.AddWithValue("$s", status);
            cmd.Parameters.AddWithValue("$dd", due.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$now", now);
            cmd.Parameters.AddWithValue("$done", completedAtUtc is null ? DBNull.Value : completedAtUtc);
            cmd.ExecuteNonQuery();
        }

        private static void InsertNotification(AppDb db, long userId, string title)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Notifications (Kind, Title, Body, RelatedId, CreatedAtUtc, IsRead, UserId) " +
                "VALUES (1, $t, '', NULL, $at, 0, $u);";
            cmd.Parameters.AddWithValue("$t", title);
            cmd.Parameters.AddWithValue("$at", DateTime.UtcNow.ToString("o"));
            cmd.Parameters.AddWithValue("$u", userId);
            cmd.ExecuteNonQuery();
        }

        private static void Exec(AppDb db, string sql)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }

        private static long ScalarLong(AppDb db, string sql)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = sql;
            return Convert.ToInt64(cmd.ExecuteScalar()!);
        }
    }
}
