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
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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

    /// <summary>Gom toàn bộ chữ hiển thị trong cây LOGIC của 1 control (TextBlock.Text +
    /// Button.Content + TextBox.Text) để assert nội dung đã vẽ — dùng cho check F1/F2 (S12/S14).
    /// PHẢI đi cây logic, không đi cây visual: control headless chưa từng measure thì template
    /// (Expander/ContentPresenter/ScrollViewer) chưa áp dụng nên VisualTreeHelper trả 0 con —
    /// CI 2.0.0 run 47959528557 đỏ 2/14 đúng vì AllText cũ đi cây visual nên trả chuỗi rỗng,
    /// dù view đã tạo đủ TextBlock (đã đọc code QuoteEditView/ContractsView kiểm chứng).
    /// Cây logic có đủ nội dung ngay khi Refresh() build xong, không cần measure.</summary>
    private static string AllText(DependencyObject root)
    {
        var sb = new System.Text.StringBuilder();
        void Walk(DependencyObject d)
        {
            switch (d)
            {
                case TextBlock tb: sb.AppendLine(tb.Text); break;
                case Button b when b.Content is string s: sb.AppendLine(s); break;
                case TextBox tbx: sb.AppendLine(tbx.Text); break;
            }
            foreach (var child in LogicalTreeHelper.GetChildren(d))
                if (child is DependencyObject dep) Walk(dep);
        }
        Walk(root);
        return sb.ToString();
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
            // V2: dịch vụ báo giá/hợp đồng/BOM/Gantt — PHẢI gán trước new MainWindow()
            // vì MainWindow tạo sẵn các view V2 và RefreshAll() gọi Refresh() của chúng.
            AppState.Bom = new BomService(db, svc, AppState.Inventory);
            AppState.Quotes = new QuoteService(db, svc, AppState.Inventory, AppState.Bom);
            AppState.Contracts = new ContractService(db, svc, AppState.Quotes);
            AppState.Gantt = new GanttService(db, svc);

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
            // V2: 5 màn mới — khởi tạo + Refresh với dữ liệu thật (bắt lỗi XAML
            // StaticResource ở màn mới ngay trên CI, như vụ TodayView 07/12).
            Check("QuotesView khoi tao + Refresh voi bao gia that (S11)", () =>
            {
                var q = AppState.Quotes.CreateQuote("Khách WPF", "0900000000", "Hà Nội", "Nhà mẫu WPF");
                var g = AppState.Quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
                AppState.Quotes.AddItem(q.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
                var v = new QuotesView();
                v.Refresh();
                if (v.Content is null) throw new InvalidOperationException("QuotesView rong sau Refresh.");
            });
            Check("QuoteEditView khoi tao + Refresh voi bao gia Nhap (S12)", () =>
            {
                var q = AppState.Quotes.ListQuotes(QuoteFilter.Default).First(x => x.Status == QuoteStatus.Nhap);
                var v = new QuoteEditView();
                v.Refresh(q.Id);
                if (v.Content is null) throw new InvalidOperationException("QuoteEditView rong sau Refresh.");
            });
            Check("BomView khoi tao + Refresh voi bao gia that (S13)", () =>
            {
                var q = AppState.Quotes.ListQuotes(QuoteFilter.Default).First(x => x.Status == QuoteStatus.Nhap);
                var v = new BomView();
                v.Refresh(q.Id);
                if (v.Content is null) throw new InvalidOperationException("BomView rong sau Refresh.");
            });
            Check("ContractsView khoi tao + Refresh voi hop dong that (S14)", () =>
            {
                var q = AppState.Quotes.ListQuotes(QuoteFilter.Default).First(x => x.Status == QuoteStatus.Nhap);
                AppState.Quotes.SendQuote(q.Id);
                AppState.Quotes.MarkApproved(q.Id);
                var c = AppState.Contracts.CreateContract(q.Id);
                var v = new ContractsView();
                v.Refresh();
                if (v.Content is null) throw new InvalidOperationException("ContractsView rong sau Refresh.");
                v.Refresh(c.Id);
                if (v.Content is null) throw new InvalidOperationException("ContractsView rong sau Refresh chi tiet.");
            });
            // F1: S12 nhóm (1) hiện lịch sử đổi trạng thái + thông tin công ty.
            Check("QuoteEditView hien lich su doi trang thai + thong tin cong ty trong nhom (1) (S12, F1)", () =>
            {
                var svc = AppState.Tasks;
                var origName = svc.Settings.CompanyName;
                var origAddr = svc.Settings.CompanyAddress;
                var origContact = svc.Settings.CompanyContact;
                try
                {
                    // Nhánh trống: chưa nhập thông tin công ty, báo giá mới tạo chưa có lịch sử.
                    svc.Settings.CompanyName = "";
                    svc.Settings.CompanyAddress = "";
                    svc.Settings.CompanyContact = "";
                    svc.SaveSettings(svc.Settings);
                    var q = AppState.Quotes.CreateQuote("Khách F1", "0900000002", "Hà Nội", "Nhà F1");
                    var g = AppState.Quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
                    AppState.Quotes.AddItem(q.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
                    var v = new QuoteEditView();
                    v.Refresh(q.Id);
                    var text = AllText(v);
                    if (!text.Contains("Chưa nhập thông tin công ty — vào Cài đặt")) throw new InvalidOperationException("Thieu cau bao trong thong tin cong ty khi chua nhap.");
                    if (!text.Contains("Chưa có lần đổi trạng thái nào.")) throw new InvalidOperationException("Thieu cau lich su trong khi bao gia moi tao.");
                    // Nhánh có dữ liệu: nhập thông tin công ty + tạo lịch sử gửi/thu hồi/gửi lại.
                    svc.Settings.CompanyName = "Công ty WPF Test";
                    svc.Settings.CompanyAddress = "123 Đường Test";
                    svc.Settings.CompanyContact = "0900000001";
                    svc.SaveSettings(svc.Settings);
                    AppState.Quotes.SendQuote(q.Id);
                    AppState.Quotes.RecallQuote(q.Id, "Sửa lại hạng mục");
                    AppState.Quotes.SendQuote(q.Id);
                    v.Refresh(q.Id);
                    text = AllText(v);
                    if (!text.Contains("Công ty WPF Test")) throw new InvalidOperationException("Thieu ten cong ty.");
                    if (!text.Contains("123 Đường Test")) throw new InvalidOperationException("Thieu dia chi cong ty.");
                    if (!text.Contains("Lịch sử đổi trạng thái")) throw new InvalidOperationException("Thieu tieu de lich su.");
                    if (!text.Contains("Nháp → Đã gửi")) throw new InvalidOperationException("Thieu dong lich su gui.");
                    if (!text.Contains("Đã gửi → Nháp")) throw new InvalidOperationException("Thieu dong lich su thu hoi.");
                    if (!text.Contains("Sửa lại hạng mục")) throw new InvalidOperationException("Thieu ly do thu hoi trong lich su.");
                }
                finally
                {
                    svc.Settings.CompanyName = origName;
                    svc.Settings.CompanyAddress = origAddr;
                    svc.Settings.CompanyContact = origContact;
                    svc.SaveSettings(svc.Settings);
                }
            });
            // F2: S14 hiện đúng số đợt 1/2, không lệch +1.
            Check("ContractsView hien dung so dot 1/2, khong lech +1 (S14, F2)", () =>
            {
                var q = AppState.Quotes.CreateQuote("Khách F2", "0900000003", "Hà Nội", "Nhà F2");
                var g = AppState.Quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
                AppState.Quotes.AddItem(q.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
                AppState.Quotes.SendQuote(q.Id);
                AppState.Quotes.MarkApproved(q.Id);
                var c = AppState.Contracts.CreateContract(q.Id);
                var v = new ContractsView();
                v.Refresh();
                v.Refresh(c.Id);
                var text = AllText(v);
                if (!text.Contains("Đợt 1:") || !text.Contains("Đợt 2:")) throw new InvalidOperationException("Thieu dong dot 1/2.");
                if (text.Contains("Đợt 3:")) throw new InvalidOperationException("Van con 'Đợt 3:' — lech +1 chua sua het.");
                // Ký hợp đồng → nút chính phải là "Ghi nhận đã thu (đợt 1)".
                _ = AppState.Contracts.MarkSigned(c.Id, DateOnly.FromDateTime(DateTime.Today));
                v.Refresh(c.Id);
                text = AllText(v);
                if (!text.Contains("Ghi nhận đã thu (đợt 1)")) throw new InvalidOperationException("Nut chinh sau khi ky phai la dot 1.");
                if (text.Contains("Ghi nhận đã thu (đợt 2)")) throw new InvalidOperationException("Nut chinh lech +1.");
                // Tiêu đề hộp thu tiền.
                var inst = AppState.Contracts.ListInstallments(c.Id)[0];
                var dlg = new PaymentDialog(inst);
                if (!dlg.Title.Contains("đợt 1")) throw new InvalidOperationException("Tieu de hop thu tien phai la dot 1.");
            });
            Check("GanttView khoi tao + Refresh voi du an that (S15)", () =>
            {
                var v = new GanttView();
                v.Refresh();
                if (v.Content is null) throw new InvalidOperationException("GanttView rong sau Refresh.");
            });
            _ = upcoming; // đã dùng để kiểm TodayFor ở trên (upc.Count == 2).
        }
        finally
        {
            try { Directory.Delete(tmp, true); } catch { /* bỏ qua khi dọn DB tạm */ }
        }
    }
}
