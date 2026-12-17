// Kiểm lại đợt 1 (F-A2 + chức năng thật E2E trên máy ảo, kế hoạch 11/12/2026 đã duyệt):
// check W2–W6 lái UI thật trên runner Windows qua WpfDriver (quy tắc việc 92).
// QUAN TRỌNG VỀ LUỒNG: các check này chạy trên LUỒNG DRIVER RIÊNG (Program.Main tạo
// Task.Run), không chạy trên luồng UI — driver bấm nút mở hộp con / hộp MessageBox
// modal rồi chờ hộp đóng; nếu check chạy ngay trên luồng UI và tự chờ thì dispatcher
// bị chặn, cú bấm BeginInvoke không bao giờ được xử lý (deadlock). Mọi đọc/ghi
// control + DB đều qua Dispatcher.Invoke về luồng UI (AppDb dùng 1 connection duy
// nhất, không an toàn đa luồng). Hộp MessageBox tiêu đề "Cài đặt" không bị
// MessageBoxWatchdog đóng (chó canh chỉ đóng tiêu đề "Task Tracker Pro") nên driver
// tự tìm hộp Win32 #32770, đọc chữ, đóng và đối chiếu nội dung — không tin màn hình
// báo "đã lưu", luôn kiểm lại DB sau mỗi thao tác.
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Microsoft.Data.Sqlite;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class UiChecks
{
    internal static readonly string[] SensitiveGroups =
        { "Thông tin công ty", "Tài chính", "Người dùng & quyền", "Nhà cung cấp" };

    internal static readonly string[] AllGroups =
    {
        "Chung", "Giao diện", "Thông tin công ty", "Tài chính",
        "Người dùng & quyền", "Nhà cung cấp", "Dữ liệu mẫu", "Sao lưu / Khôi phục",
    };

    // ---------- W2–W5: S6 gating + CRUD qua nút bấm thật ----------

    public static void RunSettingsChecks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("W2 Tho mo S6: nhom nhay cam an, Giao dien + Du lieu mau van thay", () =>
        {
            SwitchUser(window, "Anh Thợ", "Việc hôm nay");
            var view = OpenSettings(window);
            var titles = GroupTitles(window, view);
            foreach (var g in SensitiveGroups)
                Assert(!titles.Contains(g), $"W2: Thợ vẫn thấy nhóm nhạy cảm '{g}'");
            foreach (var g in new[] { "Chung", "Giao diện", "Dữ liệu mẫu", "Sao lưu / Khôi phục" })
                Assert(titles.Contains(g), $"W2: Thợ không thấy nhóm '{g}'");
            Assert(titles.Contains("Cài đặt quản trị"), "W2: thiếu dòng ghi chú 'Cài đặt quản trị'");
            var buttons = ButtonTexts(window, view);
            foreach (var b in new[] { "[+ Thêm vai trò]", "Lưu ngưỡng biên", "Lưu lịch thanh toán", "[+ Thêm]", "Thêm người" })
                Assert(!buttons.Contains(b), $"W2: Thợ vẫn thấy nút sửa '{b}'");
            Assert(buttons.Contains("Sao lưu ngay"), "W2: thiếu nút 'Sao lưu ngay'");
            // Sửa W2 (13/12/2026): chữ "Sáng"/"Tối" nằm ở RadioButton.Content
            // (SettingsView.xaml.cs:134-135), KHÔNG phải TextBlock — AllTexts chỉ gom
            // TextBlock.Text nên assert cũ không bao giờ pass được (CI e138bafb:
            // W2 FAIL "Tho khong thay chon theme Sang/Toi" dù nhóm Giao diện vẫn hiện
            // đủ cho Thợ). Kiểm trực tiếp 2 radio nhóm "Theme".
            var themeRadios = Ui(window, () => Descendants<RadioButton>(view)
                .Where(r => r.GroupName == "Theme")
                .Select(r => r.Content?.ToString() ?? "").ToList());
            Assert(themeRadios.Count == 2 && themeRadios.Contains("Sáng") && themeRadios.Contains("Tối"),
                "W2: Thợ không thấy chọn theme Sáng/Tối");
            return true;
        });

        runner.Check("W3 Quan ly mo S6: du 8 nhom", () =>
        {
            SwitchUser(window, "Quản lý", "Dashboard");
            var view = OpenSettings(window);
            var titles = GroupTitles(window, view);
            foreach (var g in AllGroups)
                Assert(titles.Contains(g), $"W3: Quản lý thiếu nhóm '{g}'");
            Assert(!titles.Contains("Cài đặt quản trị"), "W3: Quản lý vẫn thấy dòng ghi chú hạn chế");
            return true;
        });

        runner.Check("W4 Doi UserPicker Quan ly -> Tho -> Quan ly: gating S6 doi live", () =>
        {
            // SettingsView được MainWindow cache — nếu gating snapshot lúc dựng thì
            // đổi người xong nhóm nhạy cảm sẽ không đổi theo. Kiểm cả 2 chiều.
            SwitchUser(window, "Anh Thợ", "Việc hôm nay");
            var restricted = GroupTitles(window, OpenSettings(window));
            Assert(!restricted.Contains("Tài chính") && restricted.Contains("Cài đặt quản trị"),
                "W4: đổi sang Thợ mà S6 vẫn hiện nhóm nhạy cảm (gating không đọc live)");
            SwitchUser(window, "Quản lý", "Dashboard");
            var full = GroupTitles(window, OpenSettings(window));
            foreach (var g in AllGroups)
                Assert(full.Contains(g), $"W4: đổi lại Quản lý mà S6 thiếu nhóm '{g}' (gating kẹt trạng thái cũ)");
            return true;
        });

        runner.Check("W5 CRUD qua nut bam S6 + sao luu/khoi phuc mo hop chon file that (R5)", () =>
        {
            // Đang là Quản lý, S6 đang mở (cuối W4). Mở lại cho chắc trạng thái sạch.
            var view = OpenSettings(window);
            AddRoleViaUi(window, view, db);
            view = CurrentSettings(window);
            AddUserViaUi(window, view, db);
            view = CurrentSettings(window);
            AddSupplierViaUi(window, view, db);
            view = CurrentSettings(window);
            SaveThresholdsViaUi(window, view, db);
            view = CurrentSettings(window);
            SaveScheduleViaUi(window, view, db);
            view = CurrentSettings(window);
            PreviewTemplateViaUi(window, view);
            view = CurrentSettings(window);
            BackupDialogsViaUi(window, view, db);
            return true;
        });
    }

    internal static void AddRoleViaUi(MainWindow window, SettingsView view, AppDb db)
    {
        var addBtn = FindButton(window, view, "[+ Thêm vai trò]");
        WpfDriver.ClickBeginInvoke(addBtn);
        var dialog = WaitForWindow<AddRoleDialog>(window, "hộp Thêm vai trò");
        Ui(dialog, () =>
        {
            var nameBox = Descendants<TextBox>(dialog).First();
            nameBox.Text = "KTS 3D";
            foreach (var check in Descendants<CheckBox>(dialog))
            {
                var key = check.Tag as string;
                if (key == PermissionKeys.QuoteView || key == PermissionKeys.BomView)
                    check.IsChecked = true;
            }
        });
        WpfDriver.ClickClose(dialog, WpfDriver.FindButton(dialog, "Lưu")
            ?? throw new InvalidOperationException("W5a: hộp Thêm vai trò thiếu nút Lưu"));
        FailIfErrorMessageBox("W5a thêm vai trò");
        WaitFor(window, () => Scalar(db, "SELECT COUNT(*) FROM Roles WHERE Name = 'KTS 3D';") == 1,
            "W5a vai trò KTS 3D vào DB");
        var roleId = Ui(window, () => Scalar(db, "SELECT Id FROM Roles WHERE Name = 'KTS 3D';"));
        var keys = Ui(window, () => Scalar(db,
            $"SELECT COUNT(*) FROM RolePermissions WHERE RoleId = {roleId} AND Granted = 1 " +
            $"AND PermissionKey IN ('{PermissionKeys.QuoteView}', '{PermissionKeys.BomView}');"));
        Assert(keys == 2, $"W5a: vai trò KTS 3D phải có đúng 2 key đã tick, DB có {keys}");
        WaitFor(window, () => AllTexts(window, CurrentSettings(window)).Any(t => t.Contains("KTS 3D")),
            "W5a S6 hiện vai trò KTS 3D sau Refresh");
    }

    internal static void AddUserViaUi(MainWindow window, SettingsView view, AppDb db)
    {
        Ui(window, () =>
        {
            var roleBox = Descendants<ComboBox>(view).First();
            var row = (StackPanel)LogicalTreeHelper.GetParent(roleBox)!;
            row.Children.OfType<TextBox>().First().Text = "Chị KTS";
            roleBox.SelectedItem = roleBox.Items.Cast<ComboBoxItem>()
                .First(i => (string)i.Content == "KTS 3D");
        });
        WpfDriver.ClickBeginInvoke(FindButton(window, view, "Thêm người"));
        FailIfErrorMessageBox("W5b thêm người");
        WaitFor(window, () => Scalar(db, "SELECT COUNT(*) FROM Users WHERE Name = 'Chị KTS';") == 1,
            "W5b người dùng Chị KTS vào DB");
        var roleId = Ui(window, () => Scalar(db, "SELECT RoleId FROM Users WHERE Name = 'Chị KTS';"));
        var ktsId = Ui(window, () => Scalar(db, "SELECT Id FROM Roles WHERE Name = 'KTS 3D';"));
        Assert(roleId == ktsId, $"W5b: Chị KTS phải gán vai trò KTS 3D (RoleId={roleId}, KTS={ktsId})");
        WaitFor(window, () => AllTexts(window, CurrentSettings(window)).Any(t => t.Contains("Chị KTS")),
            "W5b S6 hiện người dùng Chị KTS sau Refresh");
    }

    internal static void AddSupplierViaUi(MainWindow window, SettingsView view, AppDb db)
    {
        WpfDriver.ClickBeginInvoke(FindButton(window, view, "[+ Thêm]"));
        var dialog = WaitForWindow<SupplierDialog>(window, "hộp Thêm nhà cung cấp");
        Ui(dialog, () =>
        {
            var boxes = Descendants<TextBox>(dialog).ToList();
            Assert(boxes.Count == 3, $"W5c: hộp nhà cung cấp phải có 3 ô nhập, thấy {boxes.Count}");
            boxes[0].Text = "Gỗ An Phát";
            boxes[1].Text = "0901234567";
            boxes[2].Text = "Gỗ sồi, giao thứ 2";
        });
        WpfDriver.ClickClose(dialog, WpfDriver.FindButton(dialog, "Lưu")
            ?? throw new InvalidOperationException("W5c: hộp nhà cung cấp thiếu nút Lưu"));
        FailIfErrorMessageBox("W5c thêm nhà cung cấp");
        WaitFor(window, () => Scalar(db, "SELECT COUNT(*) FROM Suppliers WHERE Name = 'Gỗ An Phát';") == 1,
            "W5c nhà cung cấp Gỗ An Phát vào DB");
        var phone = Ui(window, () => Text(db, "SELECT Phone FROM Suppliers WHERE Name = 'Gỗ An Phát';"));
        Assert(phone == "0901234567", $"W5c: SĐT nhà cung cấp trong DB là '{phone}', kỳ vọng 0901234567");
        WaitFor(window, () => AllTexts(window, CurrentSettings(window)).Any(t => t.Contains("Gỗ An Phát")),
            "W5c S6 hiện nhà cung cấp sau Refresh");
    }

    internal static void SaveThresholdsViaUi(MainWindow window, SettingsView view, AppDb db)
    {
        Ui(window, () =>
        {
            BoxNextToLabel(view, "Ngưỡng vàng:").Text = "25";
            BoxNextToLabel(view, "Ngưỡng đỏ:").Text = "12";
        });
        ClickAndExpectMessageBox(FindButton(window, view, "Lưu ngưỡng biên"),
            "Đã lưu ngưỡng biên: vàng 25%, đỏ 12%.");
        var settings = Ui(window, () => db.LoadSettings());
        Assert(settings.MarginWarnPercent == 25 && settings.MarginRedPercent == 12,
            $"W5d: ngưỡng trong DB là vàng {settings.MarginWarnPercent}/đỏ {settings.MarginRedPercent}, kỳ vọng 25/12");
    }

    internal static void SaveScheduleViaUi(MainWindow window, SettingsView view, AppDb db)
    {
        Ui(window, () =>
        {
            BoxNextToLabel(view, "Đợt 1:").Text = "50";
            BoxNextToLabel(view, "Đợt 2:").Text = "30";
            BoxNextToLabel(view, "Đợt 3:").Text = "20";
        });
        var saveBtn = FindButton(window, view, "Lưu lịch thanh toán");
        WaitFor(window, () => saveBtn.IsEnabled, "W5e nút Lưu lịch thanh toán sáng khi tổng 100%");
        ClickAndExpectMessageBox(saveBtn, "Đã lưu lịch thanh toán mặc định.");
        var percents = Ui(window, () =>
            PaymentScheduleSettings.Parse(db.GetSetting(PaymentScheduleSettings.SettingsKey, ""))
                .Select(d => d.Percent).ToList());
        Assert(percents.SequenceEqual(new double[] { 50, 30, 20 }),
            $"W5e: lịch trong DB là {string.Join("/", percents)}, kỳ vọng 50/30/20");

        // Việc 143 gốc #4 (phân loại việc 142 §2.4): W5 kiểm xong việc lưu thì
        // TRẢ lịch về mặc định 40/40/20 ngay trong bước này — lịch mặc định là
        // tiền đề chung của các check R13 chạy sau (R13b/R13g/R13a:
        // QuoteService.DefaultSchedule đọc đúng key Settings này; thứ tự chạy
        // thật W5 trước R13). Không để tác dụng phụ toàn cục cho check sau.
        // Trả bằng đúng đường UI đã kiểm ở trên (không ghi thẳng Settings).
        Ui(window, () =>
        {
            BoxNextToLabel(view, "Đợt 1:").Text = "40";
            BoxNextToLabel(view, "Đợt 2:").Text = "40";
            BoxNextToLabel(view, "Đợt 3:").Text = "20";
        });
        var restoreBtn = FindButton(window, view, "Lưu lịch thanh toán");
        WaitFor(window, () => restoreBtn.IsEnabled, "W5e nút Lưu lịch thanh toán sáng khi tổng 100% (khôi phục 40/40/20)");
        ClickAndExpectMessageBox(restoreBtn, "Đã lưu lịch thanh toán mặc định.");
        var restored = Ui(window, () =>
            PaymentScheduleSettings.Parse(db.GetSetting(PaymentScheduleSettings.SettingsKey, ""))
                .Select(d => d.Percent).ToList());
        Assert(restored.SequenceEqual(new double[] { 40, 40, 20 }),
            $"W5e: lịch sau khôi phục là {string.Join("/", restored)}, kỳ vọng 40/40/20");
    }

    internal static void PreviewTemplateViaUi(MainWindow window, SettingsView view)
    {
        WpfDriver.ClickBeginInvoke(FindButton(window, view, "[Xem trước]"));
        var dialog = WaitForWindow<ContractPreviewWindow>(window, "hộp Xem trước mẫu hợp đồng");
        var rendered = Ui(dialog, () => Descendants<TextBox>(dialog).First().Text);
        Assert(rendered.Contains("Nguyễn Văn Mẫu"),
            "W5f: bản xem trước phải render dữ liệu mẫu Q6 (Nguyễn Văn Mẫu)");
        Assert(rendered.Length > 100, $"W5f: bản xem trước quá ngắn ({rendered.Length} ký tự)");
        WpfDriver.ClickClose(dialog, WpfDriver.FindButton(dialog, "Đóng")
            ?? throw new InvalidOperationException("W5f: hộp xem trước thiếu nút Đóng"));
    }

    internal static void BackupDialogsViaUi(MainWindow window, SettingsView view, AppDb db)
    {
        // R5: sao lưu/khôi phục thật — bấm nút mở hộp chọn file Win32 thật
        // ("Sao lưu cơ sở dữ liệu" / "Khôi phục từ file sao lưu"); đóng/hủy hộp
        // thì DB không đổi (LastBackupAtUtc vẫn null, số việc không đổi).
        var taskCount = Ui(window, () => Scalar(db, "SELECT COUNT(*) FROM Tasks;"));
        ClickAndCancelNativeDialog(FindButton(window, view, "Sao lưu ngay"), "Sao lưu cơ sở dữ liệu");
        var lastBackup = Ui(window, () => db.LoadSettings().LastBackupAtUtc);
        Assert(lastBackup is null,
            "W5g: hủy hộp sao lưu mà LastBackupAtUtc đã ghi — app giả vờ sao lưu");
        ClickAndCancelNativeDialog(FindButton(window, view, "Khôi phục từ file sao lưu"), "Khôi phục từ file sao lưu");
        var after = Ui(window, () => Scalar(db, "SELECT COUNT(*) FROM Tasks;"));
        Assert(after == taskCount,
            $"W5g: hủy hộp khôi phục mà số việc đổi {taskCount} -> {after}");
    }

    /// <summary>Bấm nút mở hộp chọn file Win32 thật (SaveFileDialog/OpenFileDialog),
    /// chờ hộp mở, đóng bằng WM_CLOSE (= Hủy), chờ hộp biến mất.</summary>
    internal static void ClickAndCancelNativeDialog(Button button, string title)
    {
        WpfDriver.ClickBeginInvoke(button);
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            var dlg = FindNativeMessageBox(title);
            if (dlg is not null)
            {
                PostMessage(dlg.Value.Hwnd, WmClose, IntPtr.Zero, IntPtr.Zero);
                WaitNativeMessageBoxGone(title);
                return;
            }

            Thread.Sleep(50);
        }

        throw new TimeoutException($"Chờ quá 10 giây: hộp chọn file '{title}'");
    }

    // ---------- W6: app mở trên DB đã migrate có dữ liệu cũ ----------

    public static void RunMigratedDbCheck(MainWindow firstWindow, CheckRunner runner, string tempDir)
    {
        runner.Check("W6 App mo tren DB da migrate: du lieu cu nguyen, dot mau con bat, AvgCost giu", () =>
        {
            var path = Path.Combine(tempDir, "legacy-w6-" + Guid.NewGuid().ToString("N") + ".db");
            var expected = BuildLegacyFixture(path);
            AppDb? migrated = null;
            MainWindow? window = null;
            try
            {
                // Mở AppDb trên DB legacy = migration chạy (user_version 0 -> 3).
                migrated = new AppDb(path);
                Assert(Scalar(migrated, "PRAGMA user_version;") == 3,
                    "W6: user_version sau migration phải là 3");
                foreach (var (table, count) in expected)
                {
                    var now = Scalar(migrated, $"SELECT COUNT(*) FROM {table};");
                    Assert(now == count, $"W6: bảng {table} trước migration {count} dòng, sau {now} dòng");
                }

                Assert(Scalar(migrated, "SELECT AvgCost FROM Materials WHERE Id = 1;") == 50000,
                    "W6: AvgCost vật tư 1 phải backfill 50000");
                Assert(Scalar(migrated, "SELECT COUNT(*) FROM SampleBatches WHERE Status = 0;") == 1,
                    "W6: đợt mẫu cũ phải còn bật sau migration");
                Assert(Scalar(migrated, "SELECT COUNT(*) FROM RolePermissions;") == 21,
                    "W6: RolePermissions sau migration + seed F-A2 phải là 21");
                Assert(Scalar(migrated, "SELECT COUNT(*) FROM Reservations WHERE MaterialId = 1 AND Qty = 11;") == 1,
                    "W6: giữ chỗ BOM báo giá duyệt phải backfill 1 dòng M1 Qty 11");

                // Mở app thật trên DB đã migrate: cửa sổ mới, AppState trỏ DB mới.
                var tasks = AppState.InitializeForTests(migrated);
                window = Ui(firstWindow, () =>
                {
                    firstWindow.Hide();
                    var w = new MainWindow(migrated, tasks, null);
                    w.Show();
                    return w;
                });
                WaitFor(window, () => window.IsVisible, "W6 cửa sổ app trên DB đã migrate hiện");
                var title = Ui(window, () =>
                    WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle")?.Text);
                Assert(title == "Dashboard",
                    $"W6: màn mặc định của Quản lý phải là Dashboard, thấy '{title}'");
                Assert(tasks.CurrentUser.Role == Role.QuanLy,
                    "W6: người dùng mặc định trên DB cũ phải là Quản lý");
                var view = OpenSettings(window);
                var titles = GroupTitles(window, view);
                foreach (var g in AllGroups)
                    Assert(titles.Contains(g), $"W6: S6 trên DB đã migrate thiếu nhóm '{g}'");
                // Dữ liệu cũ còn nguyên sau khi app mở + vào S6.
                foreach (var (table, count) in expected)
                {
                    var now = Ui(window, () => Scalar(migrated, $"SELECT COUNT(*) FROM {table};"));
                    Assert(now == count, $"W6: sau khi app mở, bảng {table} còn {now} dòng, kỳ vọng {count}");
                }

                return true;
            }
            finally
            {
                if (window is not null)
                {
                    try { Ui(window, () => window.Close()); } catch { /* đóng dọn dẹp */ }
                }

                migrated?.Dispose();
                foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" })
                {
                    try
                    {
                        var f = path + suffix;
                        if (File.Exists(f)) File.Delete(f);
                    }
                    catch { /* file tạm, OS dọn sau */ }
                }
            }
        });
    }

    /// <summary>Dựng DB legacy 2.1.0 tương đương fixture nhóm B (schema nguyên văn +
    /// dữ liệu người dùng + đợt mẫu cũ V1.1 đang bật) ngay trong check, vì file
    /// fixture của nhóm B không có trên runner. Trả số dòng kỳ vọng từng bảng.</summary>
    internal static Dictionary<string, long> BuildLegacyFixture(string path)
    {
        using var c = new SqliteConnection($"Data Source={path}");
        c.Open();
        void Exec(string sql)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }

        Exec(LegacySchema.Sql);
        // 2.1.0 thật tự ALTER SampleBatchId lúc mở app — mô phỏng đúng DB thật.
        foreach (var t in new[] { "Projects", "Tasks", "ChecklistItems", "Photos", "MaterialRequests", "Approvals" })
            Exec($"ALTER TABLE {t} ADD COLUMN SampleBatchId INTEGER REFERENCES SampleBatches(Id);");
        const string now = "2026-12-09T00:00:00Z";
        Exec("INSERT INTO Users (Id, Name, Role, IsActive) VALUES (1, 'Quản lý', 0, 1);");
        Exec("INSERT INTO Users (Id, Name, Role, IsActive) VALUES (2, 'Anh Thợ', 2, 1);");
        Exec($"INSERT INTO SampleBatches (Id, Code, CreatedAtUtc, CreatedById, Status, RootCount, DeletedCount) VALUES (1, 'MAU-20261209-01', '{now}', 1, 0, 6, 0);");
        Exec("INSERT INTO Projects (Id, Code, Name, Customer, SampleBatchId) VALUES (1, 'DA-000001', 'CT A', 'A', NULL);");
        Exec("INSERT INTO Projects (Id, Code, Name, Customer, SampleBatchId) VALUES (2, 'DA-000002', '[MẪU] Căn hộ cũ', 'KH mẫu cũ', 1);");
        Exec($"INSERT INTO Tasks (Id, Code, Title, ProjectId, Location, AssignerId, AssigneeId, DueDate, CreatedAtUtc, UpdatedAtUtc, SampleBatchId) VALUES (1, 'TT-000001', 'Đo đạc', 1, 'Bếp', 1, 2, '2026-12-20', '{now}', '{now}', NULL);");
        Exec($"INSERT INTO Tasks (Id, Code, Title, ProjectId, Location, AssignerId, AssigneeId, DueDate, CreatedAtUtc, UpdatedAtUtc, SampleBatchId) VALUES (2, 'TT-000002', '[MẪU] Việc mẫu cũ', 2, 'Bếp', 1, 2, '2026-12-20', '{now}', '{now}', 1);");
        Exec("INSERT INTO ChecklistItems (Id, TaskId, Title, [Order], SampleBatchId) VALUES (1, 1, 'Đo chiều dài', 0, NULL);");
        Exec("INSERT INTO ChecklistItems (Id, TaskId, Title, [Order], SampleBatchId) VALUES (2, 2, 'Bước mẫu', 0, 1);");
        Exec($"INSERT INTO Materials (Id, Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc) VALUES (1, 'GO-001', 'Gỗ sồi', 'tấm', 0, 10, 0, 0, '{now}');");
        Exec($"INSERT INTO Materials (Id, Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc) VALUES (2, 'PK-001', 'Bản lề', 'cái', 1, 0, 0, 0, '{now}');");
        Exec($"INSERT INTO StockSlips (Id, Code, Type, MaterialId, Quantity, SlipDate, Supplier, UnitPrice, Note, CreatedById, CreatedAtUtc) VALUES (1, 'NK-000001', 0, 1, 10, '2026-01-01', 'NCC A', 100000, '', 1, '{now}');");
        Exec($"INSERT INTO StockSlips (Id, Code, Type, MaterialId, Quantity, SlipDate, TaskId, ReceiverId, Supplier, UnitPrice, Note, CreatedById, CreatedAtUtc) VALUES (2, 'XK-000001', 1, 1, 5, '2026-01-03', 1, 2, '', NULL, '', 1, '{now}');");
        Exec($"INSERT INTO Deals (Id, CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) VALUES (1, 'KH 1', 'CT A', 0, '{now}', '{now}');");
        Exec($"INSERT INTO Quotes (Id, Code, DealId, CustomerName, ProjectName, QuoteDate, VatPercent, DepositPercent, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc) VALUES (1, 'BG-000001', 1, 'KH 1', 'CT A', '2026-11-01', 10, 50, 2, 1, '{now}', '{now}');");
        Exec("INSERT INTO QuoteGroups (Id, QuoteId, Name, Step, [Order]) VALUES (1, 1, 'Tủ bếp', 3, 0);");
        Exec("INSERT INTO QuoteItems (Id, QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order]) VALUES (1, 1, 1, 'Tủ bếp trên', 2, 'cái', 1000000, 0, 0);");
        Exec("INSERT INTO BomLines (Id, QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice) VALUES (1, 1, 1, 1, 10, 10, 'tấm', 100000);");
        Exec($"INSERT INTO ReminderTemplates (Id, Name, Text, IsDefault, CreatedAtUtc) VALUES (1, 'Mẫu riêng của xưởng', 'Tin riêng của xưởng, không đụng vào.', 0, '{now}');");
        return new Dictionary<string, long>
        {
            ["Users"] = 2,
            ["Projects"] = 2,
            ["Tasks"] = 2,
            ["ChecklistItems"] = 2,
            ["Materials"] = 2,
            ["StockSlips"] = 2,
            ["Deals"] = 1,
            ["Quotes"] = 1,
            ["QuoteItems"] = 1,
            ["BomLines"] = 1,
            ["SampleBatches"] = 1,
        };
    }

    // ---------- Helper lái UI từ luồng driver ----------

    internal static T Ui<T>(Window window, Func<T> func) => window.Dispatcher.Invoke(func);

    internal static void Ui(Window window, Action action) => window.Dispatcher.Invoke(action);

    internal static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    /// <summary>Chờ điều kiện (đánh giá trên luồng UI) tối đa 10s — hết hạn FAIL gọn
    /// kèm tên điều kiện, không treo (watchdog 5 phút là lưới cuối).</summary>
    internal static void WaitFor(Window window, Func<bool> uiCondition, string what)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            bool ok;
            try { ok = Ui(window, uiCondition); }
            catch { ok = false; }
            if (ok) return;
            Thread.Sleep(50);
        }

        throw new TimeoutException("Chờ quá 10 giây: " + what);
    }

    internal static SettingsView OpenSettings(MainWindow window)
    {
        var button = WpfDriver.FindNamed<Button>(window, "SettingsButton")
            ?? throw new InvalidOperationException("Thiếu nút Cài đặt trên top bar");
        WpfDriver.ClickBeginInvoke(button);
        WaitFor(window, () =>
            WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle")?.Text == "Cài đặt"
            && WpfDriver.FindNamed<ContentControl>(window, "ContentHost")?.Content is SettingsView,
            "màn Cài đặt mở");
        return CurrentSettings(window);
    }

    internal static SettingsView CurrentSettings(MainWindow window) =>
        Ui(window, () => (SettingsView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);

    internal static void SwitchUser(MainWindow window, string name, string expectedScreenTitle)
    {
        // Việc 138 (1)+(5) — gốc #1 + R12d (phân loại việc 136 §2.1, §2.7).
        // Tra user từ service (ListUsers() tươi, TRÊN luồng UI — AppDb 1 connection,
        // không an toàn đa luồng, xem đầu file) thay vì snapshot picker.Items: user
        // mới tạo giữa chừng (R12d: UserService.Add) không có trong ItemsSource
        // (chỉ gán lúc dựng MainWindow, MainWindow.xaml.cs:91).
        // Việc 143: tra tươi chỉ giải quyết bước TÌM — bước GÁN vẫn phải dùng đúng
        // instance trong Items: làm mới ItemsSource rồi gán instance trong list
        // vừa gán (xem nhánh else bên dưới). Gán thẳng instance tươi thì
        // SelectionChanged không phát (User so sánh theo tham chiếu).
        Ui(window, () =>
        {
            var user = AppState.Tasks!.ListUsers().FirstOrDefault(u => u.Name == name)
                ?? throw new InvalidOperationException($"SwitchUser: không có người dùng '{name}'");
            if (user.Id == AppState.Tasks!.CurrentUser.Id)
            {
                // Đã đúng người: WPF không phát SelectionChanged khi chọn lại mục
                // đang chọn; dù có phát, handler MainWindow.xaml.cs:151 cũng trả về
                // sớm khi selected.Id == CurrentUser.Id — nên không điều hướng.
                // Hành vi sản phẩm ĐÚNG, không sửa sản phẩm: tự mở màn mong muốn
                // (tra ScreenId từ tiêu đề qua Navigation.Groups).
                var screenId = Navigation.Groups.SelectMany(g => g.Items)
                    .FirstOrDefault(i => i.Title == expectedScreenTitle)?.ScreenId
                    ?? throw new InvalidOperationException(
                        $"SwitchUser: không có màn nào tiêu đề '{expectedScreenTitle}'");
                window.Show(screenId);
            }
            else
            {
                var picker = WpfDriver.FindNamed<ComboBox>(window, "UserPicker")!;
                // Việc 143 gốc #1 (phân loại việc 142 §2.1): User KHÔNG override
                // Equals nên Selector.SelectedItem chỉ nhận ĐÚNG instance đang
                // nằm trong picker.Items (so sánh theo tham chiếu). Gán instance
                // tươi từ ListUsers() thì selection không chuyển, handler
                // UserPicker_SelectionChanged không chạy, CurrentUser giữ nguyên
                // → WaitFor timeout 10s (CI run 30: 11/11 nhánh đổi-người timeout;
                // chú thích cũ ở đây khẳng định gán instance tươi "vẫn được" là SAI).
                // Chỉ tìm trong picker.Items hiện tại cũng CHƯA ĐỦ: user mới tạo
                // giữa chừng (R12d: "Anh Sale R12", R17b/c) không có trong snapshot
                // gán lúc dựng MainWindow — PHẢI làm mới ItemsSource trước, rồi
                // gán đúng instance nằm trong list vừa gán.
                // Lưu ý: gán ItemsSource khiến ComboBox tự chọn mục đầu và phát
                // SelectionChanged ngay trong Ui() này (MainWindow chỉ chặn tái
                // nhập khi tự refresh từ RefreshUserPicker); handler trả về sớm
                // nếu trùng CurrentUser, còn không thì đổi tạm sang người đó —
                // gán SelectedItem = target ngay sau đó đưa về đúng người cần,
                // trạng thái cuối mới là thứ WaitFor kiểm.
                picker.ItemsSource = AppState.Tasks!.ListUsers();
                var target = picker.Items.OfType<User>().First(u => u.Id == user.Id);
                picker.SelectedItem = target;
            }
        });
        WaitFor(window, () =>
            AppState.Tasks!.CurrentUser.Name == name
            && WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle")?.Text == expectedScreenTitle,
            $"đổi người dùng sang {name} + màn mặc định {expectedScreenTitle}");
    }

    /// <summary>Tiêu đề nhóm S6 = TextBlock chữ đúng nguyên văn tên nhóm (dòng ghi chú
    /// hạn chế nhắc tên nhóm trong câu dài nên không khớp nguyên văn).</summary>
    internal static HashSet<string> GroupTitles(MainWindow window, SettingsView view) =>
        Ui(window, () => Descendants<TextBlock>(view).Select(t => t.Text).ToHashSet());

    internal static List<string> AllTexts(MainWindow window, SettingsView view) =>
        Ui(window, () => Descendants<TextBlock>(view).Select(t => t.Text).ToList());

    internal static List<string> ButtonTexts(MainWindow window, SettingsView view) =>
        Ui(window, () => Descendants<Button>(view).Select(b => b.Content?.ToString() ?? "").ToList());

    internal static Button FindButton(MainWindow window, SettingsView view, string content) =>
        Ui(window, () => Descendants<Button>(view).FirstOrDefault(b => b.Content?.ToString() == content))
        ?? throw new InvalidOperationException($"S6 thiếu nút '{content}'");

    /// <summary>Ô nhập nằm cùng hàng với nhãn (ngưỡng biên / đợt thanh toán).</summary>
    internal static TextBox BoxNextToLabel(SettingsView view, string label)
    {
        var labelBlock = Descendants<TextBlock>(view).FirstOrDefault(t => t.Text == label)
            ?? throw new InvalidOperationException($"S6 thiếu nhãn '{label}'");
        var row = (StackPanel)LogicalTreeHelper.GetParent(labelBlock)!;
        return row.Children.OfType<TextBox>().First();
    }

    /// <summary>Đi cây logic (không đi cây visual — control headless/chưa measure
    /// vẫn nằm trong cây logic; bài học gom chữ việc 92).</summary>
    internal static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is not DependencyObject dep) continue;
            if (dep is T hit) yield return hit;
            foreach (var nested in Descendants<T>(dep)) yield return nested;
        }
    }

    /// <summary>Nội dung chữ đầy đủ của một TextBlock — kể cả TextBlock dựng
    /// bằng Inlines (ProjectOverviewView là view DUY NHẤT dùng Inlines):
    /// .Text rỗng với các TextBlock đó vì chữ nằm trong các Run, không nằm
    /// trong property Text. Với TextBlock đặt Text trực tiếp, WPF cũng tạo
    /// 1 Run chứa đúng chuỗi đó nên kết quả giống .Text.</summary>
    internal static string FullText(TextBlock t) =>
        string.Concat(t.Inlines.OfType<Run>().Select(r => r.Text));

    internal static T WaitForWindow<T>(MainWindow window, string what) where T : Window
    {
        T? found = null;
        WaitFor(window, () =>
        {
            found = Application.Current.Windows.OfType<T>().FirstOrDefault();
            return found is not null;
        }, what + " mở");
        return found!;
    }

    internal static long Scalar(AppDb db, string sql)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt64(cmd.ExecuteScalar()!);
    }

    internal static string? Text(AppDb db, string sql)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar() as string;
    }

    // ---------- Hộp MessageBox Win32 (tiêu đề "Cài đặt") ----------

    /// <summary>Bấm nút rồi chờ hộp MessageBox "Cài đặt", đọc chữ trong hộp, đóng hộp,
    /// đối chiếu nội dung kỳ vọng. Hộp lỗi hiện thay hộp thành công thì FAIL kèm
    /// nguyên văn hộp lỗi — không treo, không đoán.</summary>
    internal static void ClickAndExpectMessageBox(Button button, string expectedText)
    {
        WpfDriver.ClickBeginInvoke(button);
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            var box = FindNativeMessageBox("Cài đặt");
            if (box is not null)
            {
                var (hwnd, text) = box.Value;
                PostMessage(hwnd, WmClose, IntPtr.Zero, IntPtr.Zero);
                WaitNativeMessageBoxGone("Cài đặt");
                Assert(text.Contains(expectedText),
                    $"MessageBox hiện '{text}', kỳ vọng chứa '{expectedText}'");
                return;
            }

            Thread.Sleep(50);
        }

        throw new TimeoutException($"Chờ quá 10 giây: MessageBox 'Cài đặt' chứa '{expectedText}'");
    }

    /// <summary>Sau thao tác không kỳ vọng MessageBox thành công: nếu hộp lỗi "Cài đặt"
    /// hiện (RuleException bị Run bắt) thì đọc nguyên văn, đóng hộp, FAIL ngay kèm
    /// nội dung lỗi — tránh hộp modal kẹt lại làm bẩn check sau (chó canh không đóng
    /// tiêu đề "Cài đặt"). Chờ ngắn 1s vì handler chạy ngay sau khi hộp con đóng.</summary>
    internal static void FailIfErrorMessageBox(string step)
    {
        var deadline = DateTime.UtcNow.AddSeconds(1);
        while (DateTime.UtcNow < deadline)
        {
            var box = FindNativeMessageBox("Cài đặt");
            if (box is not null)
            {
                var (hwnd, text) = box.Value;
                PostMessage(hwnd, WmClose, IntPtr.Zero, IntPtr.Zero);
                WaitNativeMessageBoxGone("Cài đặt");
                throw new InvalidOperationException($"{step}: app hiện hộp lỗi '{text}'");
            }

            Thread.Sleep(50);
        }
    }

    internal static void WaitNativeMessageBoxGone(string title)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            if (FindNativeMessageBox(title) is null) return;
            Thread.Sleep(50);
        }

        throw new TimeoutException($"MessageBox '{title}' không đóng sau 10 giây");
    }

    internal static (IntPtr Hwnd, string Text)? FindNativeMessageBox(string title)
    {
        (IntPtr, string)? found = null;
        EnumWindows((hwnd, _) =>
        {
            var cls = new StringBuilder(64);
            GetClassName(hwnd, cls, cls.Capacity);
            if (cls.ToString() != "#32770") return true;
            var caption = new StringBuilder(256);
            GetWindowText(hwnd, caption, caption.Capacity);
            if (caption.ToString() != title) return true;
            var texts = new List<string>();
            EnumChildWindows(hwnd, (child, _) =>
            {
                var sb = new StringBuilder(1024);
                GetWindowText(child, sb, sb.Capacity);
                if (sb.Length > 0) texts.Add(sb.ToString());
                return true;
            }, IntPtr.Zero);
            found = (hwnd, string.Join(" ", texts));
            return false;
        }, IntPtr.Zero);
        return found;
    }

    private const int WmClose = 0x0010;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr hWndParent, EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    internal static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
