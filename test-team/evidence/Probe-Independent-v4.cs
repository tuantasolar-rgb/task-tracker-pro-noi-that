// Probe độc lập v4 — đường hiển thị dữ liệu mẫu V1.1 (phục vụ lệnh kiểm chứng lại 06/12/2026).
// Mục tiêu: Chủ tịch nói bản 1.1.0 "nhìn không khác gì 1.0.0" — kiểm chứng bằng dữ liệu:
//  (a) tạo đợt mẫu có ra đủ 2 dự án/12 việc kèm [MẪU] + chip + banner không;
//  (b) điều kiện nào khiến mẫu không hiện (vai trò, bộ lọc mặc định, chưa tạo đợt);
//  (c) R1: không tự seed — mẫu chỉ hiện sau khi Quản lý tạo đợt trong S6.
// Lưu ý: WPF không chạy được trên VM Linux nên phần render thật trên màn hình
// KHÔNG test được ở đây — probe kiểm chứng mọi điều kiện dữ liệu mà UI đọc để hiển thị
// (GetActiveBatch, IsSample, ListTasks/ListProjects mặc định, CurrentUser.Role),
// và đối chiếu trực tiếp code-behind/XAML của MainWindow + SettingsView + ViewHelper.
using TaskTrackerPro.Core;

var dbPath = "/tmp/ttpro-qa/probe-v4.db";
var photoRoot = "/tmp/ttpro-qa/probe-v4-photos";
if (File.Exists(dbPath)) File.Delete(dbPath);
if (Directory.Exists(photoRoot)) Directory.Delete(photoRoot, true);
Directory.CreateDirectory(photoRoot);

int pass = 0, fail = 0;
void Check(string name, bool ok, string detail = "")
{
    Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (detail == "" ? "" : " — " + detail));
    if (ok) pass++; else fail++;
}

using var db = new AppDb(dbPath);
var admin = new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy };
var svc = new TaskService(db, admin);
var photos = new PhotoService(svc);
var samples = new SampleDataService(db, svc, photos, (dir, name, label) => { Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, name), "placeholder"); return "mau/" + name; });

// ===== A. Trạng thái khởi động lần đầu (R1) =====
var users0 = svc.ListUsers();
Check("A1 DB mới: chỉ có đúng 1 người dùng mặc định", users0.Count == 1 && users0[0].Name == "Quản lý" && users0[0].Role == Role.QuanLy,
    $"người dùng: {string.Join(", ", users0.Select(u => u.Name + "/" + u.Role))}");
var startupUser = users0.First(); // App.xaml.cs StartApp: current = users.First() (ListUsers ORDER BY Name)
Check("A2 Người dùng khởi động mặc định là Quản lý (Role QuanLy)", startupUser.Role == Role.QuanLy, $"First() = {startupUser.Name}");
Check("A3 R1: DB mới KHÔNG có dự án/việc/vật tư/ảnh/nghiệm thu nào", svc.ListProjects().Count == 0 && svc.ListTasks(new TaskFilter { PageSize = 1000 }).Item1.Count == 0, "DB trống");
Check("A4 R1: chưa có đợt mẫu nào — điều kiện banner = false (banner ẩn, đúng thiết kế)", samples.GetActiveBatch() is null);
Check("A5 Điều kiện nhóm S6 cho người khởi động mặc định: Role == QuanLy → nhóm hiện", startupUser.Role == Role.QuanLy);

// ===== B. Tạo đợt mẫu — dữ liệu hiển thị =====
var batch = samples.CreateBatch(admin, _ => { });
Check("B1 Tạo đợt mẫu thành công, mã MAU-YYYYMMDD-01, RootCount 18", batch.Code.StartsWith("MAU-20261206-") && batch.RootCount == 18, $"mã {batch.Code}");
Check("B2 Điều kiện banner sau khi tạo: GetActiveBatch != null → banner HIỆN", samples.GetActiveBatch() is not null,
    $"banner sẽ ghi: Đang hiển thị dữ liệu mẫu — đợt {batch.Code} (18 bản ghi) — [Xóa dữ liệu mẫu]");
var projects = svc.ListProjects(); // S4: ListProjects không lọc mẫu — phải thấy cả 2 dự án mẫu
Check("B3 S4 Dự án: ListProjects (mặc định, không lọc) thấy đủ 2 dự án mẫu", projects.Count == 2 && projects.All(p => p.IsSample),
    string.Join(" | ", projects.Select(p => p.Name)));
Check("B4 Chip dự án: cả 2 dự án mẫu đều IsSample=true → ViewHelper.SampleChip hiện cạnh tên", projects.All(p => p.IsSample));
var (allTasks, _) = svc.ListTasks(new TaskFilter { PageSize = 1000 }); // Kanban/S4 dùng TaskFilter mặc định (Sample=All)
Check("B5 Kanban/S4: TaskFilter MẶC ĐỊNH (không set Sample) trả đủ 12 việc mẫu", allTasks.Count == 12 && allTasks.All(t => t.IsSample),
    $"TaskFilter.Sample mặc định = {new TaskFilter().Sample}");
Check("B6 S1: bộ lọc mặc định của UI là 'Hiện cả thật và mẫu' (All) → 12/12 việc mẫu hiện", allTasks.Count == 12);
Check("B7 Chip việc: cả 12 việc đều IsSample=true → ViewHelper.TaskRow gắn chip MẪU sau tiêu đề (S0/S1/S2/S4)", allTasks.All(t => t.IsSample));
Check("B8 Tiền tố [MẪU]: cả 12 tiêu đề việc + 2 tên dự án đều bắt đầu bằng [MẪU]", allTasks.All(t => t.Title.StartsWith("[MẪU]")) && projects.All(p => p.Name.StartsWith("[MẪU]")));
var (over, today, upcoming) = svc.TodayFor(admin.Id);
Check("B9 S0 Việc hôm nay: TodayFor có việc mẫu (quá hạn 2 · hôm nay 1 · sắp tới 5, gồm 2 chờ NT)", over.Count == 2 && today.Count == 1 && upcoming.Count == 5,
    $"quá hạn {over.Count} · hôm nay {today.Count} · sắp tới {upcoming.Count}");
var t0 = svc.GetTask(allTasks[0].Id)!;
Check("B10 S3 Chi tiết: việc mẫu có IsSample → chip MẪU ở đầu màn chi tiết hiện", t0.IsSample);

// ===== C. Mô phỏng khởi động lại app khi đợt mẫu đang bật (banner sau restart) =====
db.Dispose();
using var db2 = new AppDb(dbPath);
var svc2 = new TaskService(db2, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy });
var samples2 = new SampleDataService(db2, svc2, new PhotoService(svc2), (dir, name, label) => { Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, name), "placeholder"); return "mau/" + name; });
var batchAfterRestart = samples2.GetActiveBatch();
Check("C1 Sau 'khởi động lại' (mở lại DB): đợt mẫu VẪN ĐANG BẬT trong DB", batchAfterRestart is not null && batchAfterRestart.Code == batch.Code,
    $"đợt {batchAfterRestart?.Code}");
// C2 là kiểm chứng bằng đọc code (không chạy được WPF trên VM): MainWindow constructor
// chỉ gọi Show("Today") + RefreshSaveStatus(), KHÔNG gọi RefreshSampleBanner();
// RefreshSampleBanner chỉ chạy trong RefreshAll() — xem báo cáo §3.
Check("C2 Điều kiện dữ liệu cho banner sau restart vẫn đúng (GetActiveBatch != null)", batchAfterRestart is not null,
    "nhưng code MainWindow KHÔNG gọi RefreshSampleBanner lúc khởi động → banner không tự hiện (xem báo cáo)");

// ===== D. Điều kiện khiến mẫu KHÔNG hiện =====
// D1: người dùng không phải Admin
var tho = svc2.AddUser("An", Role.Tho); // tên "An" xếp TRƯỚC "Quản lý" theo ORDER BY Name
var users1 = svc2.ListUsers();
Check("D1 Thêm người dùng 'An' (Thợ): ListUsers ORDER BY Name → First() = An (Thợ), KHÔNG phải Quản lý",
    users1.First().Name == "An" && users1.First().Role == Role.Tho,
    $"thứ tự: {string.Join(" > ", users1.Select(u => u.Name))}");
Check("D2 Người khởi động sau khi thêm 'An' sẽ là Thợ → điều kiện nhóm S6 (Role==QuanLy) SAI → nhóm 'Dữ liệu mẫu' BIẾN MẤT khỏi S6",
    users1.First().Role != Role.QuanLy, "người khởi động = An/Thợ → S6 không có nhóm mẫu, không có nút tạo");
var svcTho = new TaskService(db2, tho);
try { new SampleDataService(db2, svcTho, new PhotoService(svcTho), (d, n, l) => "mau/" + n).CreateBatch(tho, _ => { }); Check("D3 Thợ tạo đợt mẫu bị chặn", false, "tạo được — SAI"); }
catch (Exception ex) { Check("D3 Thợ tạo đợt mẫu bị chặn (chỉ Admin được tạo)", true, "đã chặn: " + ex.Message); }
// D4: bộ lọc S1 chọn "Ẩn dữ liệu mẫu" thì mẫu biến khỏi danh sách (đúng thiết kế — người dùng tự chọn)
var (realOnly, _) = svc2.ListTasks(new TaskFilter { PageSize = 1000, Sample = SampleFilter.OnlyReal });
Check("D4 Bộ lọc S1 'Ẩn dữ liệu mẫu' → 0 việc mẫu trong danh sách (người dùng tự chọn ẩn, không phải lỗi)", realOnly.Count == 0);
// D5: chưa tạo đợt → không có gì để hiện (R1)
Check("D5 (đã kiểm ở A3/A4) DB mới không có mẫu — 'nhìn không khác 1.0.0' là đúng thiết kế khi chưa tạo đợt", true, "xem A3/A4");

// ===== E. Xóa đợt → trạng thái như lúc đầu =====
var deleted = samples2.DeleteBatch(new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }, batchAfterRestart!.Id);
Check("E1 Xóa đợt mẫu: 67 dòng, sau đó không còn đợt đang bật (banner ẩn lại)", deleted == 67 && samples2.GetActiveBatch() is null, $"đã xóa {deleted} dòng");
Check("E2 Sau xóa: ListProjects + ListTasks đều rỗng — app về trạng thái DB trống như lúc mới cài", svc2.ListProjects().Count == 0 && svc2.ListTasks(new TaskFilter { PageSize = 1000 }).Item1.Count == 0);

Console.WriteLine();
Console.WriteLine($"PROBE V4 HIỂN THỊ MẪU: {pass} PASS, {fail} FAIL");
