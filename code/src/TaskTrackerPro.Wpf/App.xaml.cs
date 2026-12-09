// Khởi động app: mở DB SQLite trên máy, chọn người dùng hiện tại,
// chạy Web cho thợ trên điện thoại (chỉ xem + cập nhật) trên cổng 8080.
// Không đồng bộ cloud, không tự nhận đã đồng bộ.

using System.IO;
using System.Text;
using System.Windows;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf;

/// <summary>Trạng thái dùng chung cho mọi màn. Người dùng hiện tại đổi được ở thanh trên (máy dùng chung 1 DB).</summary>
public static class AppState
{
    public static AppDb Db = null!;
    public static TaskService Tasks = null!;
    public static PhotoService Photos = null!;
    public static WebApi Web = null!;
    public static MainWindow Main = null!;
    /// <summary>V1.1: dịch vụ dữ liệu mẫu (chỉ Admin dùng, chỉ chạy khi bấm nút — không tự seed).</summary>
    public static SampleDataService Samples = null!;
    /// <summary>V1.3: dịch vụ kho (danh mục vật tư + phiếu nhập/xuất + tồn tự động).</summary>
    public static InventoryService Inventory = null!;
    /// <summary>V2: dịch vụ báo giá/hợp đồng/BOM/Gantt (chỉ Quản lý dùng trên desktop).</summary>
    public static BomService Bom = null!;
    public static QuoteService Quotes = null!;
    public static ContractService Contracts = null!;
    public static GanttService Gantt = null!;
    /// <summary>V2-14: dịch vụ Zalo Hub (nhóm Zalo / tin soạn sẵn / mẫu nhắc / nhật ký nhắc).</summary>
    public static ZaloService Zalo = null!;
    public static DateTime LastSavedAt { get; set; } = DateTime.Now;

    public static void MarkSaved() => LastSavedAt = DateTime.Now;

    public static void SwitchUser(User user)
    {
        Tasks.CurrentUser = user;
        Main.RefreshAll();
    }
}

public partial class App : Application
{
    private bool _selfCheck;

    /// <summary>Ghi lỗi khởi động ra file log để chẩn đoán khi app chết im. Không bao giờ ném lỗi từ đây.</summary>
    public static void LogStartupError(string message)
    {
        try
        {
            var dir = AppPaths.BaseDir;
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "startup_error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
        }
        catch { /* bỏ qua khi không ghi được log */ }
        try
        {
            File.AppendAllText(Path.Combine(Path.GetTempPath(), "ttpro_startup_error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
        }
        catch { /* bỏ qua khi không ghi được log */ }
    }

    /// <summary>Ghi toàn bộ chuỗi lỗi: lỗi ngoài + mọi InnerException (mỗi cấp gồm tên type đầy đủ,
    /// message và stack trace). BẮT BUỘC dùng khi ghi log lỗi khởi động — lỗi hay gặp nhất là
    /// TargetInvocationException khi tạo MainWindow qua StartupUri: message lớp ngoài chỉ là
    /// "Exception has been thrown by the target of an invocation", nguyên nhân thật (tên type
    /// đang tạo + chỗ ném lỗi) nằm ở InnerException và stack của nó. Trước 06/12/2026 code
    /// chỉ ghi ex.Message + ex.StackTrace của lớp ngoài nên 3 lần crash trên máy thật
    /// (04/12, 06/12 10:44, 06/12 14:48) đều không chẩn đoán được. Không bao giờ ném lỗi từ đây.</summary>
    public static string FormatExceptionChain(Exception ex)
    {
        var sb = new StringBuilder();
        var level = 0;
        for (var e = ex; e is not null; e = e.InnerException)
        {
            sb.AppendLine($"[Lỗi cấp {level}] {e.GetType().FullName}: {e.Message}");
            if (!string.IsNullOrWhiteSpace(e.StackTrace))
                sb.AppendLine(e.StackTrace);
            level++;
            if (level > 10) { sb.AppendLine("[...] chuỗi lỗi quá dài, cắt ở cấp 10."); break; }
        }
        return sb.ToString();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        _selfCheck = e.Args.Any(a => a.Equals("--selfcheck", StringComparison.OrdinalIgnoreCase));
        // Bẫy lỗi toàn cục: app không bao giờ chết im khi khởi động (quy tắc đóng gói).
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            var ex = args.ExceptionObject as Exception;
            var msg = "Lỗi không xử lý được: " + (ex?.Message ?? args.ExceptionObject.ToString());
            LogStartupError(msg + Environment.NewLine + (ex is null ? "" : FormatExceptionChain(ex)));
            if (!_selfCheck)
                MessageBox.Show(msg + "\nChi tiết đã ghi vào startup_error.log trong thư mục dữ liệu.",
                    "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Error);
        };
        DispatcherUnhandledException += (_, args) =>
        {
            var msg = "Lỗi không xử lý được: " + args.Exception.Message;
            LogStartupError(msg + Environment.NewLine + FormatExceptionChain(args.Exception));
            if (!_selfCheck)
                MessageBox.Show(msg + "\nChi tiết đã ghi vào startup_error.log trong thư mục dữ liệu.",
                    "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        if (_selfCheck)
        {
            RunSelfCheck();
            return;
        }

        try
        {
            StartApp();
        }
        catch (Exception ex)
        {
            LogStartupError("Lỗi khởi động: " + FormatExceptionChain(ex));
            MessageBox.Show("Không khởi động được Task Tracker Pro:\n" + ex.Message +
                "\nChi tiết đã ghi vào startup_error.log trong thư mục dữ liệu.",
                "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }
        base.OnStartup(e);
    }

    /// <summary>Khởi động thật của app (DB + Web thợ). Tách riêng để --selfcheck dùng chung đường code.</summary>
    private void StartApp()
    {
        AppPaths.Ensure();
        var db = new AppDb(AppPaths.DbPath);
        AppState.Db = db;
        var users = new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers();
        // V1.1: mở app luôn với tài khoản Quản lý khi có (xem TaskService.PickDefaultUser:
        // ListUsers xếp theo Tên nên users.First() có thể là thợ — vd. "An" xếp trước
        // "Quản lý" — khi đó nhóm Dữ liệu mẫu (chỉ Admin thấy) biến mất).
        var current = TaskService.PickDefaultUser(users);
        AppState.Tasks = new TaskService(db, current);
        AppState.Photos = new PhotoService(AppState.Tasks);
        // V1.1: dữ liệu mẫu dùng ảnh giữ chỗ do WPF render tại chỗ (không ảnh thật).
        AppState.Samples = new SampleDataService(db, AppState.Tasks, AppState.Photos, SamplePlaceholderImage.Create);
        // O1 (V2-13): quét dọn file ảnh mẫu mồ côi (app chết giữa commit → xóa file ở lần xóa đợt mẫu trước).
        // Chạy phòng thủ: lỗi quét chỉ ghi log, không chặn mở app (Q4).
        try { AppState.Samples.SweepOrphanSamplePhotos(); }
        catch (Exception ex) { LogStartupError("Quét dọn ảnh mẫu mồ côi lỗi: " + FormatExceptionChain(ex)); }
        // V1.3: dịch vụ kho — truyền vào WebApi như DashboardService ở V1.2 (không truyền
        // thì endpoint kho trả 503).
        AppState.Inventory = new InventoryService(db, AppState.Tasks);
        // V2: dịch vụ báo giá/hợp đồng/BOM/Gantt — truyền vào WebApi như kho (không truyền
        // thì endpoint V2 trả 503). Thứ tự: Bom → Quotes (cần Bom) → Contracts (cần Quotes).
        AppState.Bom = new BomService(db, AppState.Tasks, AppState.Inventory);
        AppState.Quotes = new QuoteService(db, AppState.Tasks, AppState.Inventory, AppState.Bom);
        AppState.Contracts = new ContractService(db, AppState.Tasks, AppState.Quotes);
        AppState.Gantt = new GanttService(db, AppState.Tasks);
        AppState.Zalo = new ZaloService(db, AppState.Tasks);

        // Web cho thợ: phục vụ wwwroot kèm app; lỗi cổng thì app vẫn chạy desktop, chỉ báo ở thanh trạng thái.
        // V1.2: truyền DashboardService vào WebApi — nếu không, endpoint /api/dashboard trả 503
        // (WebApi không giữ AppDb nên không tự tạo được DashboardService).
        try
        {
            AppState.Web = new WebApi(AppState.Tasks, AppState.Photos, AppPaths.WebRoot,
                new DashboardService(AppState.Db, AppState.Tasks), AppState.Inventory,
                AppState.Quotes, AppState.Bom, AppState.Contracts, AppState.Gantt);
            AppState.Web.Start("http://localhost:8080/");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Không mở được Web cho thợ trên cổng 8080 (" + ex.Message + ").\nDesktop vẫn chạy bình thường.",
                "Task Tracker Pro", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    /// <summary>Self-check headless cho bộ cài: mở DB, tạo bảng, khởi động WebApi trên cổng 8080 rồi tắt.
    /// Không mở cửa sổ chính. Ghi kết quả ra %TEMP%\ttpro_selfcheck.log và thoát mã 0/1.
    /// Web cho thợ là phần mở rộng: app desktop vẫn chạy khi không mở được cổng (giống StartApp:
    /// chỉ báo, không chặn). Bộ cài chạy không quyền admin nên HttpListener trên cổng 8080 có thể
    /// bị từ chối (cần URL ACL hoặc quyền admin) — đó KHÔNG phải lỗi cài đặt, không được làm
    /// selfcheck thất bại (thất bại sẽ khiến Inno rollback xóa toàn bộ thư mục app vừa cài).</summary>
    private void RunSelfCheck()
    {
        var log = Path.Combine(Path.GetTempPath(), "ttpro_selfcheck.log");
        try
        {
            AppPaths.Ensure();
            using var db = new AppDb(AppPaths.DbPath);
            var svc = new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy });
            var users = svc.ListUsers();
            if (users.Count == 0) throw new InvalidOperationException("Không tạo được người dùng mặc định.");
            string webNote;
            try
            {
                using var web = new WebApi(svc, new PhotoService(svc), AppPaths.WebRoot);
                web.Start("http://localhost:8080/");
                webNote = "Web 8080 mo duoc.";
            }
            catch (Exception webEx)
            {
                webNote = "Web 8080 khong mo duoc (" + webEx.Message + ") — desktop van chay, khong tinh la loi cai.";
            }
            if (!File.Exists(Path.Combine(AppPaths.WebRoot, "index.html")))
                throw new InvalidOperationException("Không thấy file wwwroot/index.html.");
            File.WriteAllText(log, "SELFCHECK OK: DB mo duoc, " + users.Count + " nguoi dung, " + webNote + Environment.NewLine);
            Shutdown(0);
        }
        catch (Exception ex)
        {
            try { File.WriteAllText(log, "SELFCHECK FAIL: " + FormatExceptionChain(ex)); } catch { /* bỏ qua */ }
            LogStartupError("Self-check thất bại: " + FormatExceptionChain(ex));
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { AppState.Web?.Dispose(); } catch { /* bỏ qua khi thoát */ }
        try { AppState.Db?.Dispose(); } catch { /* bỏ qua khi thoát */ }
        base.OnExit(e);
    }
}
