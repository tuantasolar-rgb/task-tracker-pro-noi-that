// Test hồi quy WPF (07/12/2026) — lấp lỗ hổng test khiến lỗi 1 ship được:
// không test nào render TodayView với việc thật, nên InvalidOperationException
// "Specified element is already the logical child of another element" trong
// ViewHelper.TaskRow (dòng 87/91 cũ) nổ mỗi khi mở app trên máy có việc
// (crash 04/12, 06/12, 07/12 08:34:06) mà CI không bắt được.
//
// CHỈ CHẠY THẬT TRÊN WINDOWS: WPF không chạy trên Linux — trên Linux apphost từ
// chối chạy luôn vì không có Microsoft.WindowsDesktop.App (đó là hành vi đúng, không
// phải lỗi test). Trên CI (windows-latest) test này chạy thật, trên luồng STA riêng,
// KHÔNG mở cửa sổ nào (chỉ tạo control + gọi Refresh đồng bộ).
// Dữ liệu dùng DB tạm trong %TEMP% — không đụng DB thật của người dùng.

using System.IO;
using System.Threading;
using System.Windows.Controls;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

internal static class Program
{
    private static int _failures;
    private static int _checks;

    private static int Main()
    {
        if (!OperatingSystem.IsWindows())
        {
            Console.WriteLine("WPF SMOKE TEST: SKIP (chi chay duoc tren Windows; Linux khong co WPF).");
            return 0;
        }
        var t = new Thread(() =>
        {
            try { Run(); }
            catch (Exception ex) { Fail("ngoai le khong bat duoc trong Run", ex); }
        })
        { Name = "WPF smoke test" };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        Console.WriteLine(_failures == 0
            ? $"WPF SMOKE TEST: TAT CA PASS ({_checks} check)"
            : $"WPF SMOKE TEST: {_failures}/{_checks} FAIL");
        return _failures == 0 ? 0 : 1;
    }

    private static void Check(string name, Action body)
    {
        _checks++;
        try
        {
            body();
            Console.WriteLine($"PASS: {name}");
        }
        catch (Exception ex)
        {
            Fail(name, ex);
        }
    }

    private static void Fail(string name, Exception ex)
    {
        _failures++;
        Console.WriteLine($"FAIL: {name}: {ex.GetType().Name}: {ex.Message}");
    }

    private static void Run()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ttpro-wpf-smoke-" + Guid.NewGuid().ToString("N")[..8]);
        AppPaths.BaseDir = tmp;
        AppPaths.Ensure();
        try
        {
            using var db = new AppDb(AppPaths.DbPath);
            var admin = new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
            var svc = new TaskService(db, admin);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var project = svc.AddProject("Nhà mẫu WPF", "Khách A", "Hà Nội", today, today.AddDays(30), "Quản lý");

            // Đủ 4 nhóm TodayView hiện: quá hạn / hôm nay / sắp tới / chờ nghiệm thu.
            var overdue = svc.AddTask("Việc quá hạn", project.Id, "Phòng khách", admin.Id,
                today.AddDays(-2), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
            var todayTask = svc.AddTask("Việc hôm nay có checklist", project.Id, "Bếp", admin.Id,
                today, null, Priority.Thuong, Stage.LapDatGo, "", null, new[] { "Bước 1", "Bước 2" });
            var upcoming = svc.AddTask("Việc sắp tới", project.Id, "Phòng ngủ", admin.Id,
                today.AddDays(2), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
            var waiting = svc.AddTask("Việc chờ nghiệm thu hạn xa", project.Id, "Bếp", admin.Id,
                today.AddDays(10), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
            svc.ForceStatus(waiting.Id, WorkTaskStatus.ChoNghiemThu);

            var (over, tod, upc) = svc.TodayFor(admin.Id);
            if (over.Count != 1 || tod.Count != 1 || upc.Count != 2)
                throw new InvalidOperationException($"Du lieu mau sai: qua han={over.Count}, hom nay={tod.Count}, sap toi={upc.Count} (can 1/1/2).");

            AppState.Db = db;
            AppState.Tasks = svc;
            AppState.Photos = new PhotoService(svc);
            AppState.Samples = new SampleDataService(db, svc, AppState.Photos, null);
            AppState.Inventory = new InventoryService(db, svc);

            // Nạp App.xaml (tài nguyên AppBg/CardBg/TextSub...) để TaskRow/MainWindow
            // chạy đúng như app thật: new App() KHÔNG nạp App.xaml — chỉ
            // InitializeComponent() (mà Main tự sinh gọi trước Run()) mới nạp.
            // Không gọi Run() nên StartupUri không tạo cửa sổ.
            var app = new App();
            app.InitializeComponent();

            Check("TaskRow voi viec that (qua han) — loi 1 cu no o day", () =>
            {
                var row = ViewHelper.TaskRow(overdue, svc);
                if (row.Child is not StackPanel body || body.Children.Count < 1)
                    throw new InvalidOperationException("TaskRow tra ve Border rong.");
            });
            Check("TaskRow voi viec co checklist + nut hanh dong (showActions)", () =>
            {
                var row = ViewHelper.TaskRow(todayTask, svc, showActions: true);
                if (row.Child is not StackPanel body || body.Children.Count < 2)
                    throw new InvalidOperationException("TaskRow thieu thanh tien do / hang nut.");
            });
            Check("TaskRow voi viec cho nghiem thu han xa", () =>
            {
                _ = ViewHelper.TaskRow(svc.GetTask(waiting.Id)!, svc);
            });
            Check("TodayView.Refresh voi viec that o ca 4 nhom — duong crash 08:34:06", () =>
            {
                var v = new TodayView();
                v.Refresh();
                if (v.Content is null) throw new InvalidOperationException("TodayView rong sau Refresh.");
            });
            Check("MainWindow ctor voi viec that (Show Today ngay trong ctor)", () =>
            {
                var w = new MainWindow();
                if (w.Content is null) throw new InvalidOperationException("MainWindow rong sau ctor.");
                w.RefreshAll();
            });
            // V1.3: màn kho mới — khởi tạo + Refresh với vật tư thật (bắt lỗi XAML
            // StaticResource ở màn mới ngay trên CI, như vụ TodayView 07/12).
            Check("InventoryView.Refresh voi vat tu that + loc theo ten (S3 -> S8)", () =>
            {
                var inv = new InventoryService(db, svc);
                var mat = inv.AddMaterial("GACH-6060", "Gạch men 60×60", "m²", MaterialGroup.Khac, 100, 20, 5);
                var v = new InventoryView();
                v.Refresh();
                if (v.Content is null) throw new InvalidOperationException("InventoryView rong sau Refresh.");
                v.ShowForMaterial("Gạch men 60×60", overdue.Id);
                _ = mat;
            });
            Check("SlipEditView khoi tao + Refresh Nhap/Xuat da chon san vat tu + viec", () =>
            {
                var inv = new InventoryService(db, svc);
                var mat = inv.ListMaterials(MaterialFilter.Default).First().Material;
                var v = new SlipEditView();
                v.Refresh(SlipType.Nhap, mat.Id, null);
                if (v.Content is null) throw new InvalidOperationException("SlipEditView rong sau Refresh Nhap.");
                v.Refresh(SlipType.Xuat, mat.Id, overdue.Id);
                if (v.Content is null) throw new InvalidOperationException("SlipEditView rong sau Refresh Xuat.");
            });
            _ = upcoming; // đã dùng để kiểm TodayFor ở trên (upc.Count == 2).
        }
        finally
        {
            try { Directory.Delete(tmp, true); } catch { /* bỏ qua khi dọn DB tạm */ }
        }
    }
}
