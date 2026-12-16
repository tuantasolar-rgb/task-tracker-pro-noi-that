// R6 — WpfSmokeTest: S3 mở được (2 cột, checklist trọng số, ảnh bắt buộc,
// LaborCost theo quyền) + F6-S3 (việc không tồn tại → lỗi + "Thử lại" về S1)
// + S5 form (760px, nhãn 14px TextSub, lỗi lưu giữ dữ liệu).
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// Dùng chung helper lái UI của UiChecks (internal static) + WpfDriver.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R6UiChecks
{
    public static void RunR6Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R6a S3 mo duoc: 2 cot + checklist + anh + vat tu + nghiem thu + lich su, gui nghiem thu bi chan khi thieu anh Sau", () =>
        {
            var taskId = UiChecks.Ui(window, () =>
            {
                var svc = new TaskService(db);
                var manager = AppState.Tasks!.CurrentUser;
                var tho = svc.ListUsers().First(u => u.Name == "Anh Thợ");
                var projectId = InsertProject(db, "DA-R6", "Công trình R6");
                var task = svc.CreateTask(manager, new TaskInput
                {
                    Title = "Lắp tủ bếp R6",
                    ProjectId = projectId,
                    Location = "Bếp",
                    Stage = Stage.LapDatGo,
                    AssigneeId = tho.Id,
                    DueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2),
                });
                svc.AddChecklistItem(manager, task.Id, "Bước nặng", 3);
                var light = svc.AddChecklistItem(manager, task.Id, "Bước nhẹ", 1);
                svc.SetChecklistDone(tho, light.Id, false);
                svc.SetChecklistDone(manager, svc.ListChecklist(task.Id)[0].Id, true);
                svc.StartTask(tho, task.Id);
                return task.Id;
            });
            UiChecks.Ui(window, () => window.OpenTask(taskId));
            var view = UiChecks.Ui(window, () =>
                (TaskDetailView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            UiChecks.Assert(!view.IsNotFound, "R6a: S3 báo không tìm thấy việc vừa tạo");
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var label in new[] { "Lắp tủ bếp R6", "Tiến độ: 75%", "Chi phí nhân công:", "Ảnh Trước (0)", "Ảnh Trong (0)", "Ảnh Sau (0)", "Chưa có ảnh Trước.", "Chưa gắn vật tư cho việc này.", "Trạng thái: Đang làm", "Lịch sử", "tạo việc" })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R6a: S3 thiếu dòng '{label}'");
            UiChecks.Assert(texts.Any(t => t.StartsWith("Checklist —", StringComparison.Ordinal)), "R6a: S3 thiếu khối Checklist");
            UiChecks.Assert(texts.Any(t => t.Contains("ảnh sau", StringComparison.OrdinalIgnoreCase)), "R6a: S3 thiếu lý do chặn gửi nghiệm thu (thiếu ảnh Sau)");
            var buttons = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).ToList());
            // Đọc Content/Style/IsEnabled phải ở trên luồng UI — đọc trên luồng
            // driver ném "The calling thread cannot access this object..." (CI 43d12fab:
            // R6a FAIL luồng). Gom các giá trị cần kiểm vào 1 lần Ui(...).
            var (hasStockBtn, stockUsesCompact, hasSubmitBtn, submitEnabled) = UiChecks.Ui(window, () =>
            {
                var stockBtn = buttons.FirstOrDefault(b => b.Content?.ToString() == "Kiểm tra kho");
                var submitBtn = buttons.FirstOrDefault(b => b.Content?.ToString() == "Gửi nghiệm thu");
                return (stockBtn is not null,
                    stockBtn is not null && ReferenceEquals(stockBtn.Style, TaskCard.TryStyle("CompactButton")),
                    submitBtn is not null,
                    submitBtn?.IsEnabled ?? false);
            });
            UiChecks.Assert(hasStockBtn, "R6a: S3 thiếu nút 'Kiểm tra kho'");
            UiChecks.Assert(stockUsesCompact, "R6a: nút 'Kiểm tra kho' phải dùng CompactButton");
            UiChecks.Assert(hasSubmitBtn, "R6a: S3 thiếu nút 'Gửi nghiệm thu'");
            UiChecks.Assert(!submitEnabled, "R6a: nút 'Gửi nghiệm thu' phải khóa khi thiếu ảnh Sau");
            var root = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Grid>(view).FirstOrDefault(g => Math.Abs(g.MaxWidth - 1100) < 0.01));
            UiChecks.Assert(root is not null, "R6a: S3 phải có lưới MaxWidth 1100px căn giữa");
            return true;
        });

        runner.Check("R6b F6-S3: viec khong ton tai -> loi + nut Thu lai ve S1", () =>
        {
            UiChecks.Ui(window, () => window.OpenTask(999999));
            var view = UiChecks.Ui(window, () =>
                (TaskDetailView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            UiChecks.Assert(view.IsNotFound, "R6b: S3 phải báo IsNotFound khi việc không tồn tại");
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Không mở được việc này", StringComparison.Ordinal)),
                "R6b: S3 thiếu lỗi 'Không mở được việc này'");
            var retry = WpfDriver.FindButton(view, "Thử lại")
                ?? throw new InvalidOperationException("R6b: S3 thiếu nút 'Thử lại'");
            WpfDriver.ClickBeginInvoke(retry);
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle")?.Text == "Danh sách việc",
                "'Thử lại' về S1");
            return true;
        });

        runner.Check("R6c S5 form 760px + nhan 14px TextSub + loi luu giu du lieu + luu xong mo S3", () =>
        {
            UiChecks.Ui(window, () => window.Show(Navigation.TaskList));
            var listView = UiChecks.Ui(window, () =>
                (TaskListView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            WpfDriver.ClickBeginInvoke(WpfDriver.FindButton(listView, "+ Tạo việc")
                ?? throw new InvalidOperationException("R6c: S1 thiếu nút '+ Tạo việc'"));
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")?.Content is TaskFormView,
                "form S5 mở");
            var form = UiChecks.Ui(window, () =>
                (TaskFormView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var root = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Grid>(form).FirstOrDefault(g => Math.Abs(g.MaxWidth - 760) < 0.01));
            UiChecks.Assert(root is not null, "R6c: S5 phải có lưới MaxWidth 760px căn giữa");
            var laborLabel = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(form).FirstOrDefault(t => t.Text == "Chi phí nhân công (VNĐ):"));
            UiChecks.Assert(laborLabel is not null, "R6c: S5 thiếu ô 'Chi phí nhân công (VNĐ):'");
            // Đọc FontSize/Foreground phải ở trên luồng UI (CI 43d12fab: R6c FAIL luồng).
            var (laborSize, laborUsesTextSub) = UiChecks.Ui(window, () =>
                (laborLabel!.FontSize,
                 ReferenceEquals(laborLabel.Foreground, TaskCard.Brush("TextSub", "#5E6E83"))));
            UiChecks.Assert(Math.Abs(laborSize - 14) < 0.01, "R6c: nhãn S5 phải 14px");
            UiChecks.Assert(laborUsesTextSub, "R6c: nhãn S5 phải dùng TextSub");
            var buttons = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(form).Select(b => b.Content?.ToString() ?? "").ToList());
            UiChecks.Assert(buttons.Contains("Lưu việc") && buttons.Contains("Hủy"), "R6c: S5 thiếu nút [Lưu việc] + [Hủy]");
            // Lưu khi tiêu đề trống → lỗi hiện dưới nút, dữ liệu giữ nguyên.
            var save = WpfDriver.FindButton(form, "Lưu việc")!;
            WpfDriver.ClickBeginInvoke(save);
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBlock>(form).Any(t => t.Text == "Tiêu đề việc không được để trống." && t.Visibility == Visibility.Visible),
                "lỗi lưu hiện khi tiêu đề trống");
            var titleBox = UiChecks.Ui(window, () => ControlAfterLabel<TextBox>(form, "Tiêu đề:"));
            UiChecks.Ui(window, () => titleBox.Text = "Việc kiểm tra R6");
            WpfDriver.ClickBeginInvoke(save);
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")?.Content is TaskDetailView,
                "lưu xong mở S3");
            var detail = UiChecks.Ui(window, () =>
                (TaskDetailView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(detail).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Contains("Việc kiểm tra R6"), "R6c: S3 sau khi lưu thiếu tiêu đề việc vừa tạo");
            return true;
        });

        runner.Check("R6d LaborCost theo vai tro: Tho chi xem (khong o nhap), Quan ly sua duoc va luu vao DB", () =>
        {
            var taskId = UiChecks.Ui(window, () =>
            {
                var svc = new TaskService(db);
                return svc.ListTasks(new TaskFilter { Search = "Việc kiểm tra R6", PageSize = 5 }).Items[0].Id;
            });
            UiChecks.SwitchUser(window, "Anh Thợ", "Việc hôm nay");
            UiChecks.Ui(window, () => window.OpenTask(taskId));
            var thoView = UiChecks.Ui(window, () =>
                (TaskDetailView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var thoBoxes = UiChecks.Ui(window, () => UiChecks.Descendants<TextBox>(thoView).ToList());
            UiChecks.Assert(thoBoxes.Count == 0, $"R6d: Thợ vẫn thấy {thoBoxes.Count} ô nhập chi phí nhân công ở S3");
            var thoTexts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(thoView).Select(t => t.Text).ToList());
            UiChecks.Assert(thoTexts.Any(t => t.Contains("đ", StringComparison.Ordinal) && t.Contains("0", StringComparison.Ordinal)),
                "R6d: S3 của Thợ phải hiện chi phí nhân công dạng xem ('0 đ')");
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => window.OpenTask(taskId));
            var mgrView = UiChecks.Ui(window, () =>
                (TaskDetailView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var laborBox = UiChecks.Ui(window, () => ControlAfterLabel<TextBox>(mgrView, "Chi phí nhân công:"));
            // Đọc IsEnabled phải ở trên luồng UI (CI d99690c2: R6d FAIL luồng).
            var laborEnabled = UiChecks.Ui(window, () => laborBox.IsEnabled);
            UiChecks.Assert(laborEnabled, "R6d: Quản lý phải sửa được ô chi phí nhân công");
            UiChecks.Ui(window, () => laborBox.Text = "2500000");
            // Tìm nút "Lưu" bằng cây logic (Descendants) như cách tìm laborBox:
            // FindButton đi cây visual nên trả null khi view S3 vừa mở chưa measure
            // (CI cda01c23: R6d FAIL thiếu nút 'Lưu'). Nút "Lưu" còn lại ở :594
            // thuộc AddMaterialDialog (Window riêng, không mở lúc này) nên trong
            // cây logic của view chỉ có đúng nút Lưu chi phí nhân công.
            var save = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(mgrView).FirstOrDefault(b => b.Content?.ToString() == "Lưu"))
                ?? throw new InvalidOperationException("R6d: S3 thiếu nút 'Lưu' chi phí nhân công");
            WpfDriver.ClickBeginInvoke(save);
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => new TaskService(db).GetTask(taskId)!.LaborCost) == 2500000,
                "chi phí nhân công 2.500.000 lưu vào DB");
            return true;
        });
    }

    private static long InsertProject(AppDb db, string code, string name)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer) VALUES ($c, $n, 'KH'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        return (long)cmd.ExecuteScalar()!;
    }

    /// <summary>Control đầu tiên loại T sau nhãn TextBlock cho trước (đi cây logic theo thứ tự).</summary>
    private static T ControlAfterLabel<T>(DependencyObject root, string label) where T : DependencyObject
    {
        var all = AllDescendants(root).ToList();
        var idx = all.FindIndex(d => d is TextBlock t && t.Text == label);
        if (idx < 0) throw new InvalidOperationException($"Thiếu nhãn '{label}'");
        return all.Skip(idx + 1).OfType<T>().FirstOrDefault()
            ?? throw new InvalidOperationException($"Thiếu control sau nhãn '{label}'");
    }

    private static IEnumerable<DependencyObject> AllDescendants(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is not DependencyObject dep) continue;
            yield return dep;
            foreach (var nested in AllDescendants(dep)) yield return nested;
        }
    }
}
