// Smoke test end-to-end cho Task Tracker Pro V1 — chạy trên .NET 8 (Linux/Windows).
// Kiểm tra đúng code C# thật (TaskTrackerPro.Core), không phải bản mô phỏng.
// Mỗi check in PASS/FAIL; exit code 1 nếu có FAIL. Không cần giao diện Windows.

using ClosedXML.Excel;
using TaskTrackerPro.Core;

var failures = 0;
void Check(string name, bool ok)
{
    Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name);
    if (!ok) failures++;
}
void ExpectRule(string name, Action a)
{
    try { a(); Check(name + " (phải chặn)", false); }
    catch (RuleException ex) { Console.WriteLine($"PASS  {name} (đã chặn: {ex.Message})"); }
    catch (Exception ex) { Check(name + $" (sai loại lỗi: {ex.GetType().Name})", false); }
}

var tmp = Path.Combine(Path.GetTempPath(), "ttpro-smoke-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp;
AppPaths.Ensure();
using var db = new AppDb(AppPaths.DbPath);
var admin = new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc = new TaskService(db, admin);

// 1. Người dùng + dự án
var giamSat = svc.AddUser("Giám sát Hà", Role.GiamSat);
var thoAn = svc.AddUser("Thợ An", Role.Tho);
var thoBinh = svc.AddUser("Thợ Bình", Role.Tho);
Check("thêm 3 người dùng", svc.ListUsers().Count == 4);
// V1.1 (04/12, Chủ tịch báo 1.1.0 nhìn không khác 1.0.0): ListUsers xếp theo Tên nên
// First() có thể là thợ ("Giám sát Hà" xếp trước "Quản lý") — app mở với thợ thì
// nhóm Dữ liệu mẫu (chỉ Admin) biến mất. Người mặc định khi mở app phải là Quản lý.
Check("người mặc định khi mở app là Quản lý (không phải người xếp tên đầu)",
    TaskService.PickDefaultUser(svc.ListUsers()).Role == Role.QuanLy &&
    TaskService.PickDefaultUser(svc.ListUsers()).Name == "Quản lý");
Check("không có Quản lý thì lấy người đầu tiên như trước",
    TaskService.PickDefaultUser(new List<User>
    {
        new() { Id = 1, Name = "Thợ An", Role = Role.Tho },
        new() { Id = 2, Name = "Thợ Bình", Role = Role.Tho }
    }).Name == "Thợ An");
var project = svc.AddProject("Chung cư X — Phòng khách", "Anh Tuấn", "123 Nguyễn Trãi", DateOnly.FromDateTime(DateTime.UtcNow), null, "Quản lý");
Check("mã dự án DA-000001", project.Code == "DA-000001");

// 2. Tạo việc — mã TT-000001 tăng tuần tự
var today = DateOnly.FromDateTime(DateTime.UtcNow);
var hidden = svc.AddTask("Đi ống nước ngầm phòng khách", project.Id, "Phòng khách", thoAn.Id,
    today, null, Priority.Cao, Stage.ThiCongTho, "Điện nước đi ngầm — việc ẩn", null,
    new[] { "Đục tường", "Đi ống", "Thử áp", "Lấp lại" });
var wood = svc.AddTask("Lắp tủ bếp dưới", project.Id, "Bếp", thoBinh.Id,
    today.AddDays(1), null, Priority.Thuong, Stage.LapDatGo, "", null, new[] { "Đo", "Lắp khung", "Lắp cánh" });
var late = svc.AddTask("Sơn lót tường phòng ngủ", project.Id, "Phòng ngủ", thoAn.Id,
    today.AddDays(-2), null, Priority.Thuong, Stage.HoanThien, "", null, null);
Check("mã việc TT-000001/2/3", hidden.Code == "TT-000001" && wood.Code == "TT-000002" && late.Code == "TT-000003");

// 3. Checklist % tự tính, không nhập tay
svc.SetChecklistDone(svc.ListChecklist(hidden.Id)[0].Id, true);
svc.SetChecklistDone(svc.ListChecklist(hidden.Id)[1].Id, true);
Check("checklist 2/4 = 50%", svc.GetTask(hidden.Id)!.ChecklistPercent == 50);

// 4. Chuyển trạng thái Mới → Đang làm (chỉ người làm / người giao / quản lý)
svc.CurrentUser = thoAn;
svc.StartTask(hidden.Id);
Check("thợ bắt đầu việc của mình", svc.GetTask(hidden.Id)!.Status == WorkTaskStatus.DangLam);
svc.CurrentUser = thoAn; // An không phải người làm wood
ExpectRule("thợ khác không bắt đầu được việc không phải của mình", () => svc.StartTask(wood.Id));
svc.CurrentUser = thoBinh;
svc.StartTask(wood.Id);

// 5. Cổng ảnh bắt buộc khi gửi nghiệm thu (THIET-KE-UI mục 6)
ExpectRule("gửi nghiệm thu khi chưa có ảnh Sau thì bị chặn", () => svc.SubmitForApproval(wood.Id));
var photos = new PhotoService(svc);
var fakeJpg = Path.Combine(tmp, "fake.jpg");
File.WriteAllBytes(fakeJpg, new byte[50_000]);
photos.Store(wood.Id, fakeJpg, PhotoKind.Sau, "");
svc.SubmitForApproval(wood.Id);
Check("có ảnh Sau thì gửi nghiệm thu được", svc.GetTask(wood.Id)!.Status == WorkTaskStatus.ChoNghiemThu);

// Việc ẩn: có ảnh Sau vẫn chưa đủ, thiếu ảnh Trước
ExpectRule("việc ẩn có ảnh Sau nhưng thiếu ảnh Trước thì bị chặn", () =>
{
    svc.CurrentUser = thoAn;
    photos.Store(hidden.Id, fakeJpg, PhotoKind.Sau, "");
    svc.SubmitForApproval(hidden.Id);
});
photos.Store(hidden.Id, fakeJpg, PhotoKind.Truoc, "Trước khi lấp");
svc.SubmitForApproval(hidden.Id);
Check("việc ẩn đủ ảnh Trước + Sau thì gửi được", svc.GetTask(hidden.Id)!.Status == WorkTaskStatus.ChoNghiemThu);

// Ảnh vượt giới hạn 1 MB thì bị chặn
var bigJpg = Path.Combine(tmp, "big.jpg");
File.WriteAllBytes(bigJpg, new byte[2_000_000]);
ExpectRule("ảnh 2 MB vượt giới hạn thì bị chặn", () => photos.Store(wood.Id, bigJpg, PhotoKind.Trong, ""));
Check("ảnh đã lưu nằm ngoài DB (file tồn tại)", photos.Exists(svc.ListPhotos(wood.Id)[0]));

// 6. Nghiệm thu: thợ không được duyệt; giám sát duyệt → Hoàn thành; mở lại được
svc.CurrentUser = thoAn;
ExpectRule("thợ không được nghiệm thu", () => svc.DecideApproval(wood.Id, true, ""));
svc.CurrentUser = giamSat;
svc.DecideApproval(wood.Id, true, "");
Check("giám sát duyệt → Hoàn thành", svc.GetTask(wood.Id)!.Status == WorkTaskStatus.HoanThanh);
Check("lịch sử nghiệm thu giữ lại", svc.ListApprovals(wood.Id).Count == 1);
svc.CurrentUser = admin;
svc.ReopenTask(wood.Id);
Check("mở lại Hoàn thành → Đang làm", svc.GetTask(wood.Id)!.Status == WorkTaskStatus.DangLam);

// Trả lại sửa phải có lý do, việc về Đang làm
svc.SubmitForApproval(wood.Id);
ExpectRule("trả lại sửa không lý do thì bị chặn", () => svc.DecideApproval(wood.Id, false, ""));
svc.CurrentUser = giamSat;
svc.DecideApproval(wood.Id, false, "Cánh tủ lệch 5mm, chỉnh lại");
Check("trả lại sửa → về Đang làm", svc.GetTask(wood.Id)!.Status == WorkTaskStatus.DangLam);

// 7. Vật tư: báo thiếu gắn cờ
svc.CurrentUser = thoBinh;
svc.ReportMaterial(wood.Id, "Bản lề giảm chấn", 4, "cái", shortage: true);
Check("báo thiếu vật tư gắn cờ", svc.GetTask(wood.Id)!.HasMaterialShortage);

// 8. Nhắc việc + Việc hôm nay + lọc/tìm/phân trang
svc.CurrentUser = thoAn;
var rem = svc.GetReminders(thoAn.Id);
Check("nhắc quá hạn có việc Sơn lót", rem.Overdue.Any(t => t.Code == "TT-000003"));
var (over, tod, soon) = svc.TodayFor(thoAn.Id);
// F6: việc ẩn đã Chờ nghiệm thu (hạn hôm nay) KHÔNG nằm trong nhóm Hôm nay nữa mà nằm trong
// nhóm Sắp tới (để giao diện tách ra nhóm Chờ nghiệm thu); việc quá hạn vẫn ở nhóm Quá hạn.
Check("việc hôm nay của An: quá hạn 1, hôm nay 0, sắp tới có việc chờ nghiệm thu",
    over.Count == 1 && tod.Count == 0 && soon.Any(t => t.Code == "TT-000001"));
var (found, total) = svc.ListTasks(new TaskFilter { Search = "tủ bếp" });
Check("tìm theo tiêu đề", total == 1 && found[0].Code == "TT-000002");
var (pg, tot2) = svc.ListTasks(new TaskFilter { Page = 1, PageSize = 2 });
Check("phân trang 2/trang, tổng 3", pg.Count == 2 && tot2 == 3);

// 9. Hủy giữ lịch sử, không xóa
svc.CurrentUser = admin;
svc.CancelTask(late.Id, "Khách đổi thiết kế");
Check("hủy việc giữ lại trong DB", svc.GetTask(late.Id)!.Status == WorkTaskStatus.Huy);
Check("lịch sử ghi đủ thao tác", svc.ListHistory(null, 100).Count >= 10);

// 10. Sao lưu + xuất CSV + cầu nối P3
var backup = svc.BackupNow();
Check("sao lưu tạo file DB", File.Exists(backup));
// F1: mở file sao lưu đọc lại — phải đủ dữ liệu, không chỉ file tồn tại.
using (var bconn = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={backup};Mode=ReadOnly"))
{
    bconn.Open();
    using var bcmd = bconn.CreateCommand();
    bcmd.CommandText = "SELECT COUNT(*) FROM Tasks;";
    Check("mở file sao lưu đọc đủ 3 việc (F1)", (long)bcmd.ExecuteScalar()! == 3);
}
Check("nhắc sao lưu hết quá hạn sau khi sao lưu", !svc.BackupOverdue());
var csv = Path.Combine(tmp, "export.csv");
svc.ExportProjectCsv(project.Id, csv);
Check("xuất CSV có 3 việc", File.ReadAllLines(csv).Length == 4);
var bridgePath = Path.Combine(tmp, "bridge.json");
var (allTasks, _) = svc.ListTasks(new TaskFilter { PageSize = 100 });
BridgeExport.ExportTasks(svc, allTasks, bridgePath);
var bridge = File.ReadAllText(bridgePath);
Check("cầu nối: Chờ nghiệm thu map InProgress + cờ", bridge.Contains("\"ErpStatus\": \"InProgress\"") && bridge.Contains("\"ChoNghiemThu\": true"));
Check("map trạng thái ERP đúng", BridgeExport.ToErpStatus(WorkTaskStatus.Moi) == "Todo" && BridgeExport.ToErpStatus(WorkTaskStatus.HoanThanh) == "Done");

// 11. Tổng quan dự án
var stats = svc.GetProjectStats(project.Id);
Check("tổng quan: 3 việc, 0 hoàn thành", stats.Total == 3 && stats.Done == 0 && stats.Percent == 0);

// 12. Vòng sửa theo báo cáo kiểm thử độc lập 02/12 (F1–F12)
svc.CurrentUser = admin;
// F2: 2 ảnh cùng loại trong cùng 1 giây không được trùng tên file.
var p1 = photos.Store(wood.Id, fakeJpg, PhotoKind.Sau, "");
var p2 = photos.Store(wood.Id, fakeJpg, PhotoKind.Sau, "");
Check("F2: 2 ảnh Sau liên tiếp có tên file khác nhau", p1.RelativePath != p2.RelativePath);
// F5: thợ khác không tick checklist / thêm ảnh / báo vật tư cho việc không phải của mình.
svc.CurrentUser = thoAn; // An không phải người làm wood
var woodStep = svc.ListChecklist(wood.Id)[0];
ExpectRule("F5: thợ khác tick checklist việc không phải của mình", () => svc.SetChecklistDone(woodStep.Id, true));
ExpectRule("F5: thợ khác thêm ảnh cho việc không phải của mình", () => photos.Store(wood.Id, fakeJpg, PhotoKind.Trong, ""));
ExpectRule("F5: thợ khác báo vật tư cho việc không phải của mình", () => svc.ReportMaterial(wood.Id, "Keo", 1, "lọ", shortage: true));
svc.CurrentUser = admin;
// F7: sửa việc không lưu được tiêu đề / vị trí rỗng.
ExpectRule("F7: sửa việc tiêu đề rỗng", () => svc.UpdateTask(wood.Id, "", "Bếp", thoBinh.Id, today.AddDays(1), null, Priority.Thuong, Stage.LapDatGo, "", null));
ExpectRule("F7: sửa việc vị trí rỗng", () => svc.UpdateTask(wood.Id, "Lắp tủ bếp dưới", "   ", thoBinh.Id, today.AddDays(1), null, Priority.Thuong, Stage.LapDatGo, "", null));
// F10: số lượng vật tư âm / 0.
ExpectRule("F10: báo vật tư số lượng âm", () => svc.ReportMaterial(wood.Id, "Bản lề", -2, "cái", shortage: true));
ExpectRule("F10: báo vật tư số lượng 0", () => svc.ReportMaterial(wood.Id, "Bản lề", 0, "cái", shortage: true));
// F11: giao việc cho người không tồn tại → RuleException tiếng Việt, không phải lỗi FK thô.
ExpectRule("F11: tạo việc cho người không tồn tại", () => svc.AddTask("Việc cho người ma", project.Id, "Bếp", 99999, today, null, Priority.Thuong, Stage.LapDatGo, "", null, null));
ExpectRule("F11: sửa việc giao cho người không tồn tại", () => svc.UpdateTask(wood.Id, "Lắp tủ bếp dưới", "Bếp", 99999, today.AddDays(1), null, Priority.Thuong, Stage.LapDatGo, "", null));
// F12: đầu tuần đúng cả 7 ngày trong tuần 30/11–06/12/2026.
var monday = new DateOnly(2026, 11, 30);
var weekOk = Enumerable.Range(0, 7).All(i => TaskService.WeekStart(monday.AddDays(i)) == monday);
Check("F12: đầu tuần (thứ 2) đúng cả 7 ngày kể cả Chủ nhật", weekOk);
Check("F12: Chủ nhật 06/12 về đúng thứ 2 30/11", TaskService.WeekStart(new DateOnly(2026, 12, 6)) == monday);
// F9: ưu tiên hiển thị tiếng Việt.
Check("F9: ưu tiên tiếng Việt Thấp/Thường/Cao",
    PriorityNames.NameOf(Priority.Thap) == "Thấp" && PriorityNames.NameOf(Priority.Thuong) == "Thường" && PriorityNames.NameOf(Priority.Cao) == "Cao");
// F6: việc Chờ nghiệm thu hạn +10 ngày vẫn hiện trong TodayFor.
var farTask = svc.AddTask("Việc hạn xa chờ nghiệm thu", project.Id, "Bếp", thoAn.Id, today.AddDays(10), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
svc.CurrentUser = thoAn;
svc.StartTask(farTask.Id);
photos.Store(farTask.Id, fakeJpg, PhotoKind.Sau, "");
svc.SubmitForApproval(farTask.Id);
var (o2, t2d, s2) = svc.TodayFor(thoAn.Id);
Check("F6: việc chờ nghiệm thu hạn +10 ngày có trong TodayFor", o2.Concat(t2d).Concat(s2).Any(t => t.Id == farTask.Id));
// F8: người làm tự mở lại việc Hoàn thành của mình được (nút "Mở lại việc" trên Web).
svc.CurrentUser = giamSat;
svc.DecideApproval(farTask.Id, true, "");
Check("F8: giám sát duyệt việc hạn xa → Hoàn thành", svc.GetTask(farTask.Id)!.Status == WorkTaskStatus.HoanThanh);
svc.CurrentUser = thoAn;
svc.ReopenTask(farTask.Id);
Check("F8: người làm mở lại việc của mình → Đang làm", svc.GetTask(farTask.Id)!.Status == WorkTaskStatus.DangLam);
// F4: xuất cầu nối rồi nhập lại vào DB mới — đủ việc, không trùng mã khi nhập lần 2.
var bridgePath2 = Path.Combine(tmp, "bridge2.json");
var (allForBridge, _) = svc.ListTasks(new TaskFilter { PageSize = 100 });
BridgeExport.ExportTasks(svc, allForBridge, bridgePath2);
var tmp2 = Path.Combine(Path.GetTempPath(), "ttpro-smoke2-" + Guid.NewGuid().ToString("N")[..8]);
var oldBase = AppPaths.BaseDir;
AppPaths.BaseDir = tmp2; AppPaths.Ensure();
using var db2 = new AppDb(AppPaths.DbPath);
var admin2 = new TaskService(db2, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc2 = new TaskService(db2, admin2);
var (imp1, skip1) = BridgeExport.ImportTasks(svc2, bridgePath2);
var (imp2, skip2) = BridgeExport.ImportTasks(svc2, bridgePath2);
var (importedTasks, importedTotal) = svc2.ListTasks(new TaskFilter { PageSize = 100 });
Check("F4: nhập cầu nối đủ việc", imp1 == allForBridge.Count && importedTotal == allForBridge.Count);
Check("F4: nhập lần 2 bỏ qua toàn bộ mã đã có", imp2 == 0 && skip2 == allForBridge.Count);
AppPaths.BaseDir = oldBase;
// Sửa dự án (7.1.1).
svc.UpdateProject(project.Id, "Chung cư X — Phòng khách (sửa)", "Anh Tuấn", "123 Nguyễn Trãi", null, null, "Quản lý");
Check("sửa dự án đổi được tên", svc.GetProject(project.Id)!.Name.Contains("(sửa)"));
ExpectRule("sửa dự án tên rỗng", () => svc.UpdateProject(project.Id, "  ", "Anh Tuấn", "", null, null, ""));

// 13. V1.1: Dữ liệu mẫu (chỉ Admin, opt-in — KHÔNG tự seed; R1–R5)
Console.WriteLine("--- V1.1 dữ liệu mẫu ---");
svc.CurrentUser = admin;
var sToday = DateOnly.FromDateTime(DateTime.Now);
// Ảnh giữ chỗ stub cho test: PNG 1x1 tối thiểu hợp lệ (tự viết tay, không thư viện mới).
static string StubPlaceholderPng(string directory, string fileName, string label)
{
    Directory.CreateDirectory(directory);
    File.WriteAllBytes(Path.Combine(directory, fileName),
        Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));
    return "mau/" + fileName;
}
var samples = new SampleDataService(db, svc, photos, StubPlaceholderPng);
var (_, realBefore) = svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlyReal, PageSize = 1000 });
var batch = samples.CreateBatch(admin, _ => { });
Check("V1.1: mã đợt MAU-YYYYMMDD-01", batch.Code == $"MAU-{sToday:yyyyMMdd}-01");
Check("V1.1: đợt đang bật", samples.GetActiveBatch()?.Id == batch.Id);
var (sampleTasks, sampleTotal) = svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 });
Check("V1.1: 12 việc mẫu", sampleTotal == 12);
// LƯU Ý ĐỘ LỆCH SỐ HỌC (thiết kế V1.1-3 ghi Mới 2 · Đang làm 3 · Chờ nghiệm thu 2 · Hoàn thành 3 · Hủy 1 = 11,
// trong khi tổng việc là 12 và nhóm nhắc việc cộng đúng 12): đã làm Đang làm 4 để cả 2 bảng khớp 12.
// Cần Giám đốc/đội thiết kế xác nhận — xem báo cáo bàn giao.
Check("V1.1: trạng thái mẫu Mới 2 · Đang làm 4 · Chờ nghiệm thu 2 · Hoàn thành 3 · Hủy 1",
    sampleTasks.Count(t => t.Status == WorkTaskStatus.Moi) == 2 &&
    sampleTasks.Count(t => t.Status == WorkTaskStatus.DangLam) == 4 &&
    sampleTasks.Count(t => t.Status == WorkTaskStatus.ChoNghiemThu) == 2 &&
    sampleTasks.Count(t => t.Status == WorkTaskStatus.HoanThanh) == 3 &&
    sampleTasks.Count(t => t.Status == WorkTaskStatus.Huy) == 1);
var open = sampleTasks.Where(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)).ToList();
Check("V1.1: nhóm nhắc việc quá hạn 2 · hôm nay 2 · sắp tới 3 · xa hơn (+7 ngày) 1",
    open.Count(t => t.DueDate < sToday) == 2 &&
    open.Count(t => t.DueDate == sToday) == 2 &&
    open.Count(t => t.DueDate >= sToday.AddDays(1) && t.DueDate <= sToday.AddDays(3)) == 3 &&
    open.Count(t => t.DueDate == sToday.AddDays(7)) == 1);
var sampleProjects = svc.ListProjects().Where(p => p.IsSample).ToList();
Check("V1.1: 2 dự án mẫu, tên có tiền tố [MẪU], mã DA- tăng tuần tự",
    sampleProjects.Count == 2 && sampleProjects.All(p => p.Name.StartsWith("[MẪU] ")) && sampleProjects.All(p => p.Code.StartsWith("DA-")));
var allChecklist = sampleTasks.SelectMany(t => svc.ListChecklist(t.Id)).ToList();
Check("V1.1: checklist 36 dòng (3/việc), mọi dòng có SampleBatchId",
    allChecklist.Count == 36 && allChecklist.All(c => c.SampleBatchId == batch.Id));
Check("V1.1: checklist tick đúng — Hoàn thành 3/3, Đang làm 1–2/3, Mới/Hủy 0/3",
    sampleTasks.Where(t => t.Status == WorkTaskStatus.HoanThanh).All(t => svc.ListChecklist(t.Id).All(c => c.IsDone)) &&
    sampleTasks.Where(t => t.Status == WorkTaskStatus.DangLam).All(t => svc.ListChecklist(t.Id).Count(c => c.IsDone) is 1 or 2) &&
    sampleTasks.Where(t => t.Status is WorkTaskStatus.Moi or WorkTaskStatus.Huy).All(t => svc.ListChecklist(t.Id).All(c => !c.IsDone)));
var allPhotos = sampleTasks.SelectMany(t => svc.ListPhotos(t.Id)).ToList();
Check("V1.1: 9 ảnh mẫu (Trước 3 · Trong 3 · Sau 3), file tồn tại trên đĩa",
    allPhotos.Count == 9 &&
    allPhotos.Count(p => p.Kind == PhotoKind.Truoc) == 3 &&
    allPhotos.Count(p => p.Kind == PhotoKind.Trong) == 3 &&
    allPhotos.Count(p => p.Kind == PhotoKind.Sau) == 3 &&
    allPhotos.All(p => p.SampleBatchId == batch.Id && photos.Exists(p)));
var allMaterials = sampleTasks.SelectMany(t => svc.ListMaterials(t.Id)).ToList();
Check("V1.1: 4 vật tư mẫu (Đề xuất 2 · Đã duyệt 1 · Thiếu 1, gạch men thiếu 20 m²)",
    allMaterials.Count == 4 &&
    allMaterials.Count(m => m.Status == MaterialStatus.DeXuat) == 2 &&
    allMaterials.Count(m => m.Status == MaterialStatus.DaDuyet) == 1 &&
    allMaterials.Count(m => m.Status == MaterialStatus.Thieu) == 1 &&
    allMaterials.Any(m => m.Name == "[MẪU] Gạch men 60×60 — thiếu 20 m²" && m.Quantity == 20 && m.Unit == "m²"));
// Thiết kế V1.1-3: đúng 4 dòng nghiệm thu (3 Duyệt + 1 Trả lại); việc bị trả lại đang ở
// Chờ nghiệm thu chính là thể hiện "đã gửi lại, đang chờ duyệt" — không thêm dòng Duyệt.
var allApprovals = sampleTasks.SelectMany(t => svc.ListApprovals(t.Id)).ToList();
Check("V1.1: nghiệm thu 4 dòng (Duyệt 3 · Trả lại 1, lý do 'mặt đá bếp chưa phẳng')",
    allApprovals.Count == 4 &&
    allApprovals.Count(a => a.Approved) == 3 &&
    allApprovals.Count(a => !a.Approved) == 1 &&
    allApprovals.Any(a => !a.Approved && a.Reason == "mặt đá bếp chưa phẳng"));
var hiddenSample = sampleTasks.First(t => t.Stage == Stage.ThiCongTho && t.Title.Contains("Đi dây điện"));
Check("V1.1: việc ẩn (thi công thô, điện nước đi ngầm) có ảnh Trước",
    svc.ListPhotos(hiddenSample.Id).Any(p => p.Kind == PhotoKind.Truoc));
var (_, allTotal) = svc.ListTasks(new TaskFilter { PageSize = 1000 });
var (_, realTotal) = svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlyReal, PageSize = 1000 });
Check("V1.1: bộ lọc mẫu — chỉ mẫu 12, chỉ thật = tổng − 12, mặc định cả hai",
    sampleTotal == 12 && realTotal == allTotal - 12 && realTotal == realBefore);
ExpectRule("V1.1: tạo lại khi đang bật thì bị chặn", () => samples.CreateBatch(admin));
ExpectRule("V1.1: Thợ không được tạo dữ liệu mẫu", () => samples.CreateBatch(thoAn));
// Kiểm tra nhiễm: ảnh thật gắn vào việc mẫu → chặn xóa; gỡ ảnh thật xong thì xóa được.
var realPhoto = photos.Store(hiddenSample.Id, fakeJpg, PhotoKind.Trong, "ảnh thật test");
Check("V1.1: kiểm tra nhiễm thấy ảnh thật trên việc mẫu",
    samples.CheckContamination(batch.Id).Count == 1);
ExpectRule("V1.1: xóa đợt khi còn ảnh thật gắn vào thì bị chặn", () => samples.DeleteBatch(admin, batch.Id));
svc.DeletePhoto(realPhoto.Id);
Check("V1.1: gỡ ảnh thật xong thì kiểm tra nhiễm sạch", samples.CheckContamination(batch.Id).Count == 0);
// Tiền tố [MẪU] được giữ lại khi sửa (dù người dùng gỡ tay).
var moiSample = sampleTasks.First(t => t.Status == WorkTaskStatus.Moi);
svc.UpdateTask(moiSample.Id, "Đi dây điện âm tường (đổi tên thử)", "Phòng khách", admin.Id, moiSample.DueDate, moiSample.StartDate, Priority.Thuong, moiSample.Stage, "", null);
Check("V1.1: sửa việc mẫu gỡ tiền tố thì hệ thống thêm lại", svc.GetTask(moiSample.Id)!.Title.StartsWith("[MẪU] "));
svc.UpdateProject(sampleProjects[0].Id, "Căn hộ 2PN — Chung cư X (đổi tên thử)", sampleProjects[0].Customer, sampleProjects[0].Address, sampleProjects[0].StartDate, sampleProjects[0].EndDate, sampleProjects[0].Manager);
Check("V1.1: sửa dự án mẫu gỡ tiền tố thì hệ thống thêm lại", svc.GetProject(sampleProjects[0].Id)!.Name.StartsWith("[MẪU] "));
// Xóa đợt: 67 dòng (4 nghiệm thu + 9 ảnh + 36 checklist + 4 vật tư + 12 việc + 2 dự án).
var deleted = samples.DeleteBatch(admin, batch.Id);
Check("V1.1: xóa đợt — 67 dòng mẫu", deleted == 67);
Check("V1.1: sau xóa không còn dòng mẫu nào",
    svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 }).Item2 == 0 &&
    svc.ListProjects().All(p => !p.IsSample));
Check("V1.1: dữ liệu thật còn nguyên sau khi xóa mẫu",
    svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlyReal, PageSize = 1000 }).Item2 == realTotal);
var header = samples.GetBatch(batch.Id)!;
Check("V1.1: header đợt giữ lại làm audit (Đã xóa + số dòng)",
    header.Status == SampleBatchStatus.Deleted && header.DeletedAtUtc is not null && header.DeletedCount == 67);
Check("V1.1: xóa lại lũy đẳng không lỗi", samples.DeleteBatch(admin, batch.Id) == 0);
var batch2 = samples.CreateBatch(admin);
Check("V1.1: tạo lại sau xóa được, mã đợt mới MAU-YYYYMMDD-02",
    batch2.Code == $"MAU-{sToday:yyyyMMdd}-02" && batch2.Id != batch.Id);
// Kiểm tra nhiễm: việc thật trong dự án mẫu (DB tạm riêng — việc V1 không xóa được nên không thử trên DB chính).
var tmp3 = Path.Combine(Path.GetTempPath(), "ttpro-smoke3-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp3; AppPaths.Ensure();
using var db3 = new AppDb(AppPaths.DbPath);
var admin3 = new TaskService(db3, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc3 = new TaskService(db3, admin3);
var samples3 = new SampleDataService(db3, svc3, new PhotoService(svc3), StubPlaceholderPng);
var b3 = samples3.CreateBatch(admin3);
var sp3 = svc3.ListProjects().First(p => p.IsSample);
using (var cmd = db3.Conn.CreateCommand())
{
    cmd.CommandText = "INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, Priority, Status, DueDate, CreatedAtUtc, UpdatedAtUtc, SampleBatchId) VALUES ('TT-999901', 'Việc thật trong dự án mẫu', '', $p, 'Phòng khách', 1, 1, 1, 1, 0, '2026-12-10', '2026-12-04T00:00:00Z', '2026-12-04T00:00:00Z', NULL);";
    cmd.Parameters.AddWithValue("$p", sp3.Id);
    cmd.ExecuteNonQuery();
}
Check("V1.1: kiểm tra nhiễm thấy việc thật trong dự án mẫu", samples3.CheckContamination(b3.Id).Count == 1);
ExpectRule("V1.1: xóa đợt khi còn việc thật trong dự án mẫu thì bị chặn", () => samples3.DeleteBatch(admin3, b3.Id));
using (var cmd = db3.Conn.CreateCommand())
{
    cmd.CommandText = "DELETE FROM Tasks WHERE Code = 'TT-999901';";
    cmd.ExecuteNonQuery();
}
Check("V1.1: gỡ việc thật xong thì xóa đợt được", samples3.DeleteBatch(admin3, b3.Id) > 0);
AppPaths.BaseDir = oldBase;
// R1: mở DB mới không tự sinh dữ liệu mẫu.
var tmp4 = Path.Combine(Path.GetTempPath(), "ttpro-smoke4-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp4; AppPaths.Ensure();
using var db4 = new AppDb(AppPaths.DbPath);
var admin4 = new TaskService(db4, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc4 = new TaskService(db4, admin4);
var samples4 = new SampleDataService(db4, svc4, new PhotoService(svc4), StubPlaceholderPng);
Check("V1.1: mở DB mới không tự sinh dữ liệu mẫu (R1)",
    samples4.GetActiveBatch() is null && svc4.ListTasks(new TaskFilter { PageSize = 100 }).Item2 == 0);
AppPaths.BaseDir = oldBase;

// 14. V1.1: Web live — việc mẫu hiện [MẪU] + isSample, không có nút tạo/xóa mẫu trên Web.
Console.WriteLine("--- V1.1 Web live ---");
var webRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "TaskTrackerPro.Web", "wwwroot"));
if (!Directory.Exists(webRoot))
{
    Console.WriteLine("SKIP  V1.1 Web live — không tìm thấy wwwroot tại " + webRoot);
}
else
{
    using var web = new WebApi(svc, photos, webRoot);
    web.Start("http://localhost:18080/");
    using var http = new HttpClient();
    var todayJson = await http.GetStringAsync($"http://localhost:18080/api/today?userId={admin.Id}");
    // JSON thô escape ký tự không-ASCII (MẪU → M\u1EA0U) — trình duyệt decode lại đúng, nên kiểm bằng
    // cách parse JSON thay vì tìm chuỗi thô.
    var todayHasSample = false;
    using (var doc = System.Text.Json.JsonDocument.Parse(todayJson))
    {
        foreach (var group in doc.RootElement.EnumerateObject())
        {
            if (group.Value.ValueKind != System.Text.Json.JsonValueKind.Array) continue;
            foreach (var item in group.Value.EnumerateArray())
            {
                if (item.TryGetProperty("isSample", out var s) && s.GetBoolean()
                    && item.TryGetProperty("title", out var t) && t.GetString()!.StartsWith("[MẪU] "))
                    todayHasSample = true;
            }
        }
    }
    Check("V1.1 Web: /api/today có việc mẫu với tiền tố [MẪU] + isSample:true", todayHasSample);
    var indexHtml = await http.GetStringAsync("http://localhost:18080/");
    Check("V1.1 Web: trang chính không có nút tạo/xóa dữ liệu mẫu",
        !indexHtml.Contains("Tạo dữ liệu mẫu") && !indexHtml.Contains("Xóa dữ liệu mẫu"));
    var appJs = await http.GetStringAsync("http://localhost:18080/app.js");
    Check("V1.1 Web: app.js không có nút tạo/xóa dữ liệu mẫu",
        !appJs.Contains("Tạo dữ liệu mẫu") && !appJs.Contains("Xóa dữ liệu mẫu"));
    var photoResp = await http.GetAsync("http://localhost:18080/photos/mau/mau_truoc_01.png");
    Check("V1.1 Web: ảnh mẫu giữ chỗ phục vụ được qua /photos/", photoResp.IsSuccessStatusCode);
    // Thợ cập nhật việc mẫu qua Web như việc thật: bắt đầu 1 việc mẫu Mới.
    var moiSample2 = svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 }).Item1.First(t => t.Status == WorkTaskStatus.Moi);
    var startResp = await http.PostAsync($"http://localhost:18080/api/tasks/{moiSample2.Id}/start", new StringContent(""));
    Check("V1.1 Web: bắt đầu việc mẫu qua Web được (như việc thật)",
        startResp.IsSuccessStatusCode && svc.GetTask(moiSample2.Id)!.Status == WorkTaskStatus.DangLam);
}

// 15. V1.2: Dashboard (S7) — Core (DB tạm riêng chỉ có đợt mẫu)
Console.WriteLine("--- V1.2 Dashboard ---");
var dToday = DateOnly.FromDateTime(DateTime.UtcNow);
var tmp5 = Path.Combine(Path.GetTempPath(), "ttpro-smoke5-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp5; AppPaths.Ensure();
using var db5 = new AppDb(AppPaths.DbPath);
var admin5 = new TaskService(db5, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc5 = new TaskService(db5, admin5);
var photos5 = new PhotoService(svc5);
var samples5 = new SampleDataService(db5, svc5, photos5, StubPlaceholderPng);
var batch5 = samples5.CreateBatch(admin5);
var dashSvc5 = new DashboardService(db5, svc5);
var sampleProjects5 = svc5.ListProjects().Where(p => p.IsSample).ToList();
var allSample5 = svc5.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 100 }).Item1;
Check("V1.2: DB tạm riêng chỉ có đợt mẫu (12 việc, 2 dự án)",
    allSample5.Count == 12 && sampleProjects5.Count == 2 && batch5.Id > 0);
var d = dashSvc5.GetDashboard(DashboardFilter.Default);
Check("V1.2 BĐ1 mẫu: Mới 2 · Đang làm 4 · Chờ nghiệm thu 2 · Hoàn thành 3, đúng thứ tự",
    d.ByStatus.Count == 4 &&
    d.ByStatus[0].Status == WorkTaskStatus.Moi && d.ByStatus[0].Count == 2 &&
    d.ByStatus[1].Status == WorkTaskStatus.DangLam && d.ByStatus[1].Count == 4 &&
    d.ByStatus[2].Status == WorkTaskStatus.ChoNghiemThu && d.ByStatus[2].Count == 2 &&
    d.ByStatus[3].Status == WorkTaskStatus.HoanThanh && d.ByStatus[3].Count == 3);
Check("V1.2 BĐ1: OpenTotal 8, Percent làm tròn đúng (2/11→18, 4/11→36, 3/11→27)",
    d.OpenTotal == 8 &&
    d.ByStatus[0].Percent == (int)Math.Round(100.0 * 2 / 11) &&
    d.ByStatus[1].Percent == (int)Math.Round(100.0 * 4 / 11) &&
    d.ByStatus[2].Percent == (int)Math.Round(100.0 * 2 / 11) &&
    d.ByStatus[3].Percent == (int)Math.Round(100.0 * 3 / 11));
Check("V1.2 BĐ2: quá hạn 2, cả 2 của Quản lý (1 hàng)",
    d.OverdueByPerson.Count == 1 && d.OverdueByPerson[0].UserName == "Quản lý" && d.OverdueByPerson[0].Count == 2);
Check("V1.2 BĐ3: tổng hoàn thành 3, 4 bucket mặc định, tuần cuối là tuần hiện tại",
    d.CompletedByWeek.Count == 4 && d.CompletedByWeek.Sum(w => w.Count) == 3 &&
    d.CompletedByWeek[^1].WeekStart == TaskService.WeekStart(dToday));
// BĐ4: TooLong hay không thì đối chiếu từ UpdatedAtUtc thật, không hardcode.
var expectedWaiting = svc5.ListTasks(new TaskFilter { Status = WorkTaskStatus.ChoNghiemThu, PageSize = 100 }).Item1
    .Select(t => (Id: t.Id, Days: dToday.DayNumber - DateOnly.FromDateTime(t.UpdatedAtUtc).DayNumber)).ToList();
Check("V1.2 BĐ4: chờ 2, DaysWaiting/TooLong đối chiếu từ UpdatedAtUtc thật",
    d.WaitingTotal == 2 && d.WaitingTop.Count == 2 &&
    d.WaitingTop.All(w => expectedWaiting.Any(e => e.Id == w.TaskId && e.Days == w.DaysWaiting && (e.Days > 3) == w.TooLong)) &&
    d.WaitingTop.SequenceEqual(d.WaitingTop.OrderByDescending(w => w.DaysWaiting)));
var shortageTaskId5 = allSample5
    .SelectMany(t => svc5.ListMaterials(t.Id).Where(m => m.Status == MaterialStatus.Thieu).Select(_ => t.Id))
    .First();
Check("V1.2 BĐ6: báo thiếu 1 (gạch men), TaskId là việc gắn đề xuất đó; tóm tắt Đề xuất 2 · Đã duyệt 1 · Thiếu 1",
    d.Shortages.Count == 1 && d.Shortages[0].Count == 1 && d.Shortages[0].Name.Contains("Gạch men") &&
    d.Shortages[0].TaskId == shortageTaskId5 &&
    d.MaterialProposed == 2 && d.MaterialApproved == 1 && d.MaterialShortage == 1);
// BĐ5: % từng dự án đối chiếu lại từ ListTasks (Hoàn thành/tổng không tính Hủy) — KHÔNG hardcode %.
var bđ5ok = d.ByProject.Count == 2 && d.ByProject.All(p =>
{
    var ts = allSample5.Where(t => t.ProjectId == p.ProjectId).ToList();
    var denom = ts.Count(t => t.Status != WorkTaskStatus.Huy);
    var done = ts.Count(t => t.Status == WorkTaskStatus.HoanThanh);
    var pct = denom == 0 ? 0 : (int)Math.Round(100.0 * done / denom);
    var od = ts.Count(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy) && t.DueDate < dToday);
    return p.Percent == pct && p.OverdueCount == od;
}) && d.ByProject.SequenceEqual(d.ByProject.OrderBy(p => p.Percent).ThenBy(p => p.ProjectName));
Check("V1.2 BĐ5: % + quá hạn từng dự án đối chiếu từ ListTasks, xếp % tăng dần", bđ5ok);
Check("V1.2 dashboard mẫu: IsEmpty false, HasActiveSampleBatch true, ComputedAtUtc gần hiện tại",
    !d.IsEmpty && d.HasActiveSampleBatch && (DateTime.UtcNow - d.ComputedAtUtc).TotalMinutes < 5);
// Bộ lọc: ResolveRange.
Check("V1.2 ResolveRange: ThisWeek từ thứ Hai tuần này; Last4Weeks today-27; Last8Weeks today-55",
    new DashboardFilter { Range = DashboardDateRange.ThisWeek }.ResolveRange(dToday) == (TaskService.WeekStart(dToday), dToday) &&
    new DashboardFilter { Range = DashboardDateRange.Last4Weeks }.ResolveRange(dToday) == (dToday.AddDays(-27), dToday) &&
    new DashboardFilter { Range = DashboardDateRange.Last8Weeks }.ResolveRange(dToday) == (dToday.AddDays(-55), dToday));
Check("V1.2 ResolveRange: Custom giữ From..To; thiếu From/To fallback Last4Weeks; Default là Last4Weeks",
    new DashboardFilter { Range = DashboardDateRange.Custom, From = dToday.AddDays(-9), To = dToday }.ResolveRange(dToday) == (dToday.AddDays(-9), dToday) &&
    new DashboardFilter { Range = DashboardDateRange.Custom, From = dToday.AddDays(-9) }.ResolveRange(dToday) == (dToday.AddDays(-27), dToday) &&
    new DashboardFilter { Range = DashboardDateRange.Custom }.ResolveRange(dToday) == (dToday.AddDays(-27), dToday) &&
    DashboardFilter.Default.Range == DashboardDateRange.Last4Weeks);
var dProj = dashSvc5.GetDashboard(new DashboardFilter { ProjectId = sampleProjects5[0].Id });
Check("V1.2 lọc ProjectId (1 dự án mẫu) → BĐ5 chỉ còn 1 hàng, BĐ1 chỉ đếm việc dự án đó",
    dProj.ByProject.Count == 1 && dProj.ByProject[0].ProjectId == sampleProjects5[0].Id &&
    dProj.ByStatus.Sum(s => s.Count) == allSample5.Count(t => t.ProjectId == sampleProjects5[0].Id && t.Status != WorkTaskStatus.Huy));
var dAsg = dashSvc5.GetDashboard(new DashboardFilter { AssigneeId = admin5.Id });
Check("V1.2 lọc AssigneeId (Quản lý) → BĐ2 chỉ còn 1 hàng",
    dAsg.OverdueByPerson.Count == 1 && dAsg.OverdueByPerson[0].UserId == admin5.Id && dAsg.OverdueByPerson[0].Count == 2);
var dWeek = dashSvc5.GetDashboard(new DashboardFilter { Range = DashboardDateRange.ThisWeek });
Check("V1.2 lọc khoảng ThisWeek → BĐ3 chỉ còn 1 bucket, tổng vẫn 3",
    dWeek.CompletedByWeek.Count == 1 && dWeek.CompletedByWeek.Sum(w => w.Count) == 3);
// DB trống: DB tạm mới không có việc nào.
var tmp6 = Path.Combine(Path.GetTempPath(), "ttpro-smoke6-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp6; AppPaths.Ensure();
using var db6 = new AppDb(AppPaths.DbPath);
var admin6 = new TaskService(db6, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc6 = new TaskService(db6, admin6);
var dEmpty = new DashboardService(db6, svc6).GetDashboard(DashboardFilter.Default);
Check("V1.2 DB trống → IsEmpty true, không có mẫu, ByStatus toàn 0, WaitingTotal 0, Shortages rỗng",
    dEmpty.IsEmpty && !dEmpty.HasActiveSampleBatch &&
    dEmpty.ByStatus.Count == 4 && dEmpty.ByStatus.All(s => s.Count == 0 && s.Percent == 0) &&
    dEmpty.OpenTotal == 0 && dEmpty.WaitingTotal == 0 && dEmpty.Shortages.Count == 0 &&
    dEmpty.OverdueByPerson.Count == 0 && dEmpty.CompletedByWeek.Sum(w => w.Count) == 0 && dEmpty.ByProject.Count == 0);
AppPaths.BaseDir = tmp5;
// Lọc ra 0: dự án rỗng (không có việc).
var emptyProj = svc5.AddProject("Dự án rỗng (test lọc)", "", "", null, null, "Quản lý");
var dZero = dashSvc5.GetDashboard(new DashboardFilter { ProjectId = emptyProj.Id });
Check("V1.2 lọc ra 0 (dự án rỗng) → ByStatus toàn 0, ByProject rỗng, Shortages rỗng, IsEmpty false",
    dZero.ByStatus.All(s => s.Count == 0) && dZero.ByProject.Count == 0 && dZero.Shortages.Count == 0 &&
    !dZero.IsEmpty && dZero.WaitingTotal == 0);
// Quyền xem: thêm user Thợ + 1 việc thật giao cho Thợ đó vào DB mẫu.
var tho5 = svc5.AddUser("Thợ Năm", Role.Tho);
var realTask5 = svc5.AddTask("Việc thật của Thợ Năm", sampleProjects5[0].Id, "Phòng khách", tho5.Id,
    dToday.AddDays(5), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
var dTho = dashSvc5.GetDashboard(DashboardFilter.Default, tho5);
Check("V1.2 quyền xem: Thợ chỉ thấy việc của mình (BĐ1 Mới 1, OpenTotal 1, không thấy việc mẫu)",
    dTho.ByStatus.Single(s => s.Status == WorkTaskStatus.Moi).Count == 1 &&
    dTho.ByStatus.Where(s => s.Status != WorkTaskStatus.Moi).All(s => s.Count == 0) &&
    dTho.OpenTotal == 1 && dTho.WaitingTotal == 0 && dTho.Shortages.Count == 0 && dTho.OverdueByPerson.Count == 0);
var dMgr = dashSvc5.GetDashboard(DashboardFilter.Default, admin5);
Check("V1.2 quyền xem: Quản lý thấy tất cả (Mới 3 = 2 mẫu + 1 thật, OpenTotal 9)",
    dMgr.ByStatus.Single(s => s.Status == WorkTaskStatus.Moi).Count == 3 && dMgr.OpenTotal == 9);
// Drill-down TaskFilter.
var (doneInWeek, doneInWeekTotal) = svc5.ListTasks(new TaskFilter { Status = WorkTaskStatus.HoanThanh, CompletedFrom = TaskService.WeekStart(dToday), CompletedTo = dToday, PageSize = 100 });
var doneOldTotal = svc5.ListTasks(new TaskFilter { Status = WorkTaskStatus.HoanThanh, CompletedFrom = dToday.AddDays(-30), CompletedTo = dToday.AddDays(-8), PageSize = 100 }).Item2;
var doneFutureTotal = svc5.ListTasks(new TaskFilter { CompletedFrom = dToday.AddDays(1), PageSize = 100 }).Item2;
Check("V1.2 drill-down CompletedFrom/To: tuần này 3 việc Hoàn thành, khoảng cũ 0, từ mai trở đi 0",
    doneInWeekTotal == 3 && doneInWeek.Count == 3 && doneOldTotal == 0 && doneFutureTotal == 0);
var (thoTasks, thoTotal) = svc5.ListTasks(new TaskFilter { VisibleToUserId = tho5.Id, PageSize = 100 });
var mgrTotal = svc5.ListTasks(new TaskFilter { VisibleToUserId = admin5.Id, PageSize = 100 }).Item2;
Check("V1.2 drill-down VisibleToUserId: Thợ chỉ thấy 1 việc của mình, Quản lý thấy cả 13 việc",
    thoTotal == 1 && thoTasks[0].Id == realTask5.Id && mgrTotal == 13);
// PDF.
var pdfBytes = DashboardPdfWriter.Build(d, "Tất cả dự án - 4 tuần qua", DateTime.UtcNow);
var pdfText = System.Text.Encoding.ASCII.GetString(pdfBytes);
Check("V1.2 PDF: bắt đầu bằng %PDF-, chứa tiêu đề + BẢN MẪU + /Type /Catalog + /Type /Pages",
    pdfBytes.Length > 100 && System.Text.Encoding.ASCII.GetString(pdfBytes, 0, 5) == "%PDF-" &&
    pdfText.Contains("Bao cao Dashboard") && pdfText.Contains("BAN MAU") &&
    pdfText.Contains("/Type /Catalog") && pdfText.Contains("/Type /Pages"));
Check("V1.2 StripDiacritics: 'Nghiệm thu' → 'Nghiem thu'",
    DashboardPdfWriter.StripDiacritics("Nghiệm thu") == "Nghiem thu");
AppPaths.BaseDir = oldBase;

// 16. V1.3: Kho pha 1 — danh mục + phiếu nhập/xuất + tồn tự động + import Excel + Web live
Console.WriteLine("--- V1.3 Kho pha 1 ---");
var tmp7 = Path.Combine(Path.GetTempPath(), "ttpro-smoke7-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp7; AppPaths.Ensure();
using var db7 = new AppDb(AppPaths.DbPath);
var admin7 = new TaskService(db7, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc7 = new TaskService(db7, admin7);
var photos7 = new PhotoService(svc7);
var inv7 = new InventoryService(db7, svc7);
var proj7 = svc7.AddProject("Nhà kho test", "Khách K", "Hà Nội", dToday, null, "Quản lý");
var tho7 = svc7.AddUser("Thợ Bảy", Role.Tho);
var task7 = svc7.AddTask("Lắp tủ bếp kho", proj7.Id, "Bếp", admin7.Id,
    dToday.AddDays(1), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
var taskDone7 = svc7.AddTask("Việc đã xong", proj7.Id, "Bếp", admin7.Id,
    dToday, null, Priority.Thuong, Stage.LapDatGo, "", null, null);
svc7.ForceStatus(taskDone7.Id, WorkTaskStatus.HoanThanh);

// Danh mục: 4 mức tồn — Đủ / Tồn thấp / Nguy cấp / Hết hàng.
var gach = inv7.AddMaterial("GACH-6060", "Gạch men 60×60", "m²", MaterialGroup.Khac, 100, 20, 5);
var go = inv7.AddMaterial("GO-SOI", "Gỗ sồi 18mm", "tấm", MaterialGroup.Go, 10, 20, 5);
var son = inv7.AddMaterial("SON-TRANG", "Sơn trắng", "lít", MaterialGroup.Son, 4, 20, 5);
var keo = inv7.AddMaterial("KEO-502", "Keo 502", "lọ", MaterialGroup.Keo, 0, 10, 2);
Check("V1.3: thêm 4 vật tư, tồn đầu đúng",
    inv7.CurrentStock(gach.Id) == 100 && inv7.CurrentStock(go.Id) == 10 &&
    inv7.CurrentStock(son.Id) == 4 && inv7.CurrentStock(keo.Id) == 0);
Check("V1.3: 2 mức cảnh báo — Đủ / Tồn thấp / Nguy cấp / Hết hàng đúng quy tắc V1.3-5",
    inv7.StockStatusOf(gach) == StockStatus.Du && inv7.StockStatusOf(go) == StockStatus.TonThap &&
    inv7.StockStatusOf(son) == StockStatus.NguyCap && inv7.StockStatusOf(keo) == StockStatus.HetHang);
Check("V1.3: mức = 0 nghĩa là không đặt — vật tư không đặt mức nào thì luôn Đủ khi tồn > 0",
    InventoryService.StatusOf(3, 0, 0) == StockStatus.Du &&
    InventoryService.StatusOf(0, 0, 0) == StockStatus.HetHang);
ExpectRule("V1.3: mã trùng thì bị chặn, báo tên vật tư đã có",
    () => inv7.AddMaterial("gach-6060", "Gạch khác", "m²", MaterialGroup.Khac, 0, 0, 0));
ExpectRule("V1.3: mức cảnh báo ≤ mức nguy cấp (cả 2 > 0) thì bị chặn",
    () => inv7.AddMaterial("SON-LVL", "Sơn mức sai", "lít", MaterialGroup.Son, 0, 5, 10));
ExpectRule("V1.3: mức cảnh báo = mức nguy cấp thì bị chặn",
    () => inv7.AddMaterial("SON-LVL2", "Sơn mức bằng", "lít", MaterialGroup.Son, 0, 5, 5));
Check("V1.3: sắp xếp mặc định — Hết hàng trước, rồi Nguy cấp, Tồn thấp, đủ",
    inv7.ListMaterials(MaterialFilter.Default).Select(x => x.Material.Code).ToArray() is
        ["KEO-502", "SON-TRANG", "GO-SOI", "GACH-6060"]);
Check("V1.3: lọc theo mã/tên + nhóm + trạng thái",
    inv7.ListMaterials(new MaterialFilter { Search = "gạch" }).Count == 1 &&
    inv7.ListMaterials(new MaterialFilter { Group = MaterialGroup.Go }).Count == 1 &&
    inv7.ListMaterials(new MaterialFilter { Status = StockStatus.HetHang }).Count == 1 &&
    inv7.ListMaterials(new MaterialFilter { Search = "không có" }).Count == 0);
var (tot7, low7, crit7) = inv7.Summary();
Check("V1.3: tóm tắt S8 — 4 vật tư · 1 tồn thấp · 2 nguy cấp/hết hàng",
    tot7 == 4 && low7 == 1 && crit7 == 2);

// Phiếu nhập/xuất + tồn tự động.
var nk1 = inv7.CreateSlip(SlipType.Nhap, gach.Id, 30, dToday, supplier: "NCC Gạch", unitPrice: 120000, note: "Mua đợt 1");
Check("V1.3: phiếu nhập mã NK-000001, tồn 100 → 130",
    nk1.Code == "NK-000001" && inv7.CurrentStock(gach.Id) == 130);
var nk2 = inv7.CreateSlip(SlipType.Nhap, gach.Id, 10, dToday);
Check("V1.3: phiếu nhập thứ 2 mã NK-000002, tồn 130 → 140",
    nk2.Code == "NK-000002" && inv7.CurrentStock(gach.Id) == 140);
var xk1 = inv7.CreateSlip(SlipType.Xuat, gach.Id, 20, dToday, task7.Id, admin7.Id, note: "Xuất cho việc lắp tủ");
Check("V1.3: phiếu xuất mã XK-000001, tồn 140 → 120",
    xk1.Code == "XK-000001" && xk1.TaskId == task7.Id && inv7.CurrentStock(gach.Id) == 120);
var xk2 = inv7.CreateSlip(SlipType.Xuat, gach.Id, 5, dToday, task7.Id, admin7.Id);
Check("V1.3: phiếu xuất thứ 2 mã XK-000002, tồn 120 → 115",
    xk2.Code == "XK-000002" && inv7.CurrentStock(gach.Id) == 115);
ExpectRule("V1.3: CHẶN CỨNG xuất quá tồn — đúng câu chữ thiết kế",
    () => inv7.CreateSlip(SlipType.Xuat, gach.Id, 200, dToday, task7.Id, admin7.Id));
try
{
    inv7.CreateSlip(SlipType.Xuat, gach.Id, 200, dToday, task7.Id, admin7.Id);
    Check("V1.3: câu chữ chặn xuất quá tồn đúng từng chữ", false);
}
catch (RuleException ex)
{
    Check("V1.3: câu chữ chặn xuất quá tồn đúng từng chữ",
        ex.Message == "Tồn chỉ còn 115 m², không xuất được 200.");
}
Check("V1.3: chặn xuất quá tồn không làm đổi tồn", inv7.CurrentStock(gach.Id) == 115);
ExpectRule("V1.3: phiếu xuất chưa chọn việc thì bị chặn",
    () => inv7.CreateSlip(SlipType.Xuat, gach.Id, 1, dToday, null, admin7.Id));
ExpectRule("V1.3: phiếu xuất chưa chọn người nhận thì bị chặn",
    () => inv7.CreateSlip(SlipType.Xuat, gach.Id, 1, dToday, task7.Id, null));
ExpectRule("V1.3: phiếu xuất cho việc đã hoàn thành thì bị chặn",
    () => inv7.CreateSlip(SlipType.Xuat, gach.Id, 1, dToday, taskDone7.Id, admin7.Id));
ExpectRule("V1.3: số lượng phiếu ≤ 0 thì bị chặn",
    () => inv7.CreateSlip(SlipType.Nhap, gach.Id, 0, dToday));
ExpectRule("V1.3: thợ không được tạo phiếu (chỉ Quản lý)",
    () => { svc7.CurrentUser = tho7; inv7.CreateSlip(SlipType.Nhap, gach.Id, 1, dToday); });
svc7.CurrentUser = admin7;
Check("V1.3: tồn sau phiếu — NK-000001 → 130, XK-000001 → 120 (để đối chiếu)",
    inv7.StockAfterSlip(nk1) == 130 && inv7.StockAfterSlip(xk1) == 120);
Check("V1.3: phiếu đã lưu không có hàm sửa/xóa (service không expose)",
    !typeof(InventoryService).GetMethods().Any(m =>
        m.Name.Contains("Slip", StringComparison.OrdinalIgnoreCase) &&
        (m.Name.Contains("Update", StringComparison.OrdinalIgnoreCase) ||
         m.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase) ||
         m.Name.Contains("Remove", StringComparison.OrdinalIgnoreCase))));
var slips7 = inv7.ListSlips(SlipFilter.Default);
Check("V1.3: danh sách phiếu mới nhất trước — XK-000002 đầu, đủ 4 phiếu",
    slips7.Count == 4 && slips7[0].Slip.Code == "XK-000002" && slips7[3].Slip.Code == "NK-000001");
Check("V1.3: lọc phiếu theo loại Nhập → 2, theo vật tư → 4, theo việc → 2",
    inv7.ListSlips(new SlipFilter { Type = SlipType.Nhap }).Count == 2 &&
    inv7.ListSlips(new SlipFilter { MaterialId = gach.Id }).Count == 4 &&
    inv7.ListSlips(new SlipFilter { TaskId = task7.Id }).Count == 2);

// Sửa/xóa danh mục.
var gach2 = inv7.UpdateMaterial(gach.Id, "Gạch men 60×60 (sửa)", "m²", MaterialGroup.Khac, 25, 5);
Check("V1.3: sửa vật tư đổi tên + mức, mã và tồn đầu không đổi",
    gach2.Name.Contains("(sửa)") && gach2.Code == "GACH-6060" && gach2.OpeningStock == 100);
var xoa = inv7.AddMaterial("XOA-01", "Vật tư xóa thử", "cái", MaterialGroup.Khac, 0, 0, 0);
inv7.DeleteMaterial(xoa.Id);
Check("V1.3: xóa vật tư chưa dùng được", inv7.GetMaterial(xoa.Id) is null);
ExpectRule("V1.3: xóa vật tư đã có phiếu thì bị chặn",
    () => inv7.DeleteMaterial(gach.Id));
// Báo thiếu + Cần mua.
svc7.ReportMaterial(task7.Id, "Bản lề giảm chấn", 4, "cái", shortage: true);
var banLe = inv7.AddMaterial("BAN-LE", "Bản lề giảm chấn", "cái", MaterialGroup.PhuKien, 0, 5, 2);
svc7.ReportMaterial(task7.Id, "Gạch men 60×60 (sửa)", 5, "m²", shortage: true);
var needs7 = inv7.GetNeedsToBuy();
Check("V1.3: Cần mua — chỉ vật tư thiếu mà tồn = 0 (Bản lề 4 cái, 1 việc); gạch còn tồn thì không vào",
    needs7.Count == 1 && needs7[0].Name == "Bản lề giảm chấn" && needs7[0].TotalQuantity == 4 &&
    needs7[0].Tasks.Count == 1 && needs7[0].Tasks[0].TaskId == task7.Id && needs7[0].MoreTaskCount == 0);
ExpectRule("V1.3: xóa vật tư đã có báo thiếu gắn vào thì bị chặn",
    () => inv7.DeleteMaterial(banLe.Id));
Check("V1.3: tìm vật tư theo tên (S3 → S8) — không phân biệt hoa thường",
    inv7.FindMaterialByName("gạch men 60×60 (sửa)")?.Id == gach.Id &&
    inv7.FindMaterialByName("vật tư không có") is null);
var (found7, stock7, unit7) = inv7.CheckStockByName("Gạch men 60×60 (sửa)");
Check("V1.3: kiểm tra tồn theo tên — gạch còn 115 m²",
    found7 && stock7 == 115 && unit7 == "m²");

// Import Excel: file mẫu do app tạo → import lại; file tự tạo có đủ loại dòng lỗi; quá 2.000 dòng.
var templatePath = Path.Combine(tmp7, "mau.xlsx");
inv7.BuildTemplate(templatePath);
ImportPreview previewTpl;
using (var fs = File.OpenRead(templatePath)) previewTpl = inv7.PreviewImport(fs);
Check("V1.3 import: file mẫu 2 dòng ví dụ — GACH-6060 đã có trong kho nên lỗi, GO-SOI-18 hợp lệ",
    previewTpl.ValidRows.Count == 1 && previewTpl.ValidRows[0].Code == "GO-SOI-18" &&
    previewTpl.Errors.Count == 1 && previewTpl.Errors[0].Code == "GACH-6060" &&
    previewTpl.Errors[0].Reason == "Mã đã có trong kho");
var (insTpl, skipTpl) = inv7.ImportValidRows(previewTpl.ValidRows);
Check("V1.3 import: nhập 1 dòng hợp lệ từ file mẫu, không tự tạo phiếu nhập từ Tồn đầu",
    insTpl == 1 && skipTpl == 0 && inv7.GetMaterial(inv7.FindMaterialByName("Gỗ sồi 18mm")!.Id) is not null &&
    inv7.ListSlips(new SlipFilter { MaterialId = inv7.FindMaterialByName("Gỗ sồi 18mm")!.Id }).Count == 0);
var mixedPath = Path.Combine(tmp7, "tron.xlsx");
using (var wb = new XLWorkbook())
{
    var ws = wb.Worksheets.Add("VatTu");
    var headers = new[] { "Mã", "Tên", "Đơn vị", "Nhóm", "Tồn đầu", "Mức cảnh báo", "Mức nguy cấp" };
    for (var c = 0; c < headers.Length; c++) ws.Cell(1, c + 1).Value = headers[c];
    ws.Cell(2, 1).Value = "SON-LOT-01"; ws.Cell(2, 2).Value = "Sơn lót"; ws.Cell(2, 3).Value = "lít"; ws.Cell(2, 4).Value = "Sơn"; ws.Cell(2, 5).Value = 20; ws.Cell(2, 6).Value = 5; ws.Cell(2, 7).Value = 2;
    ws.Cell(3, 1).Value = "SON-LOT-01"; ws.Cell(3, 2).Value = "Sơn lót trùng"; ws.Cell(3, 3).Value = "lít"; ws.Cell(3, 4).Value = "Sơn"; ws.Cell(3, 5).Value = 1; ws.Cell(3, 6).Value = 0; ws.Cell(3, 7).Value = 0;
    ws.Cell(4, 2).Value = "Không mã"; ws.Cell(4, 3).Value = "cái"; ws.Cell(4, 4).Value = "Khác";
    ws.Cell(5, 1).Value = "KEO-NEG"; ws.Cell(5, 2).Value = "Keo âm"; ws.Cell(5, 3).Value = "lọ"; ws.Cell(5, 4).Value = "Keo"; ws.Cell(5, 5).Value = -5;
    ws.Cell(6, 1).Value = "GO-NOU"; ws.Cell(6, 2).Value = "Gỗ không đơn vị"; ws.Cell(6, 4).Value = "Gỗ";
    ws.Cell(7, 1).Value = "GACH-6060"; ws.Cell(7, 2).Value = "Gạch đã có"; ws.Cell(7, 3).Value = "m²"; ws.Cell(7, 4).Value = "Khác";
    ws.Cell(8, 1).Value = "SON-LVL"; ws.Cell(8, 2).Value = "Sơn mức sai"; ws.Cell(8, 3).Value = "lít"; ws.Cell(8, 4).Value = "Sơn"; ws.Cell(8, 5).Value = 10; ws.Cell(8, 6).Value = 5; ws.Cell(8, 7).Value = 10;
    wb.SaveAs(mixedPath);
}
ImportPreview previewMixed;
using (var fs = File.OpenRead(mixedPath)) previewMixed = inv7.PreviewImport(fs);
Check("V1.3 import: file trộn — 1 dòng hợp lệ, 6 dòng lỗi đúng lý do từng dòng",
    previewMixed.ValidRows.Count == 1 && previewMixed.ValidRows[0].Code == "SON-LOT-01" &&
    previewMixed.Errors.Count == 6 &&
    previewMixed.Errors.Any(e => e.RowNumber == 3 && e.Reason == "Mã trùng trong file") &&
    previewMixed.Errors.Any(e => e.RowNumber == 4 && e.Reason == "Mã trống") &&
    previewMixed.Errors.Any(e => e.RowNumber == 5 && e.Reason == "Số âm") &&
    previewMixed.Errors.Any(e => e.RowNumber == 6 && e.Reason == "Đơn vị trống") &&
    previewMixed.Errors.Any(e => e.RowNumber == 7 && e.Reason == "Mã đã có trong kho") &&
    previewMixed.Errors.Any(e => e.RowNumber == 8 && e.Reason == "Mức cảnh báo phải lớn hơn mức nguy cấp."));
var (insMixed, _) = inv7.ImportValidRows(previewMixed.ValidRows);
Check("V1.3 import: chỉ dòng hợp lệ được nhập, dòng lỗi bị bỏ qua",
    insMixed == 1 && inv7.FindMaterialByName("Sơn lót") is not null &&
    inv7.FindMaterialByName("Sơn lót trùng") is null);
var bigPath = Path.Combine(tmp7, "lon.xlsx");
using (var wb = new XLWorkbook())
{
    var ws = wb.Worksheets.Add("VatTu");
    for (var c = 0; c < 7; c++) ws.Cell(1, c + 1).Value = new[] { "Mã", "Tên", "Đơn vị", "Nhóm", "Tồn đầu", "Mức cảnh báo", "Mức nguy cấp" }[c];
    for (var r = 2; r <= 2002; r++) { ws.Cell(r, 1).Value = $"VT-{r:D4}"; ws.Cell(r, 2).Value = $"Vật tư {r}"; ws.Cell(r, 3).Value = "cái"; }
    wb.SaveAs(bigPath);
}
ExpectRule("V1.3 import: file quá 2.000 dòng thì dừng + báo chia nhỏ",
    () => { using var fs = File.OpenRead(bigPath); inv7.PreviewImport(fs); });

// V1.3 Web live (cổng 18083): 3 endpoint mới + dòng kết quả tồn khi báo thiếu + 503 khi chưa khởi tạo.
Console.WriteLine("--- V1.3 Web live ---");
var webRoot7 = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "TaskTrackerPro.Web", "wwwroot"));
if (!Directory.Exists(webRoot7))
{
    Console.WriteLine("SKIP  V1.3 Web live — không tìm thấy wwwroot tại " + webRoot7);
}
else
{
    using var web7 = new WebApi(svc7, photos7, webRoot7, null, inv7);
    web7.Start("http://localhost:18083/");
    using var http7 = new HttpClient();
    var invJson = await http7.GetStringAsync("http://localhost:18083/api/inventory");
    using var invDoc = System.Text.Json.JsonDocument.Parse(invJson);
    var invRoot = invDoc.RootElement;
    var svcCount7 = inv7.ListMaterials(MaterialFilter.Default).Count;
    Check("V1.3 Web: /api/inventory 200, tổng khớp service, có tóm tắt tồn thấp/nguy cấp",
        invRoot.GetProperty("total").GetInt32() == svcCount7 &&
        invRoot.GetProperty("low").GetInt32() == 1 && invRoot.GetProperty("criticalOrOut").GetInt32() == 3);
    var gachJson = invRoot.GetProperty("items").EnumerateArray().First(i => i.GetProperty("code").GetString() == "GACH-6060");
    Check("V1.3 Web: /api/inventory — gạch tồn 115 m², trạng thái Đủ (statusId 0, không chip)",
        gachJson.GetProperty("stock").GetDouble() == 115 && gachJson.GetProperty("statusId").GetInt32() == 0);
    var hetJson = await http7.GetStringAsync("http://localhost:18083/api/inventory?status=HetHang");
    using var hetDoc = System.Text.Json.JsonDocument.Parse(hetJson);
    Check("V1.3 Web: /api/inventory?status=HetHang — chỉ còn vật tư hết hàng (Keo 502 + Bản lề)",
        hetDoc.RootElement.GetProperty("items").EnumerateArray().All(i => i.GetProperty("statusId").GetInt32() == 3) &&
        hetDoc.RootElement.GetProperty("total").GetInt32() == svcCount7);
    var needsJson = await http7.GetStringAsync("http://localhost:18083/api/inventory/needs");
    using var needsDoc = System.Text.Json.JsonDocument.Parse(needsJson);
    Check("V1.3 Web: /api/inventory/needs — có Bản lề thiếu 4 cái, 1 việc",
        needsDoc.RootElement.EnumerateArray().Any(n => n.GetProperty("name").GetString() == "Bản lề giảm chấn" &&
            n.GetProperty("totalQuantity").GetDouble() == 4));
    var slipsJson = await http7.GetStringAsync("http://localhost:18083/api/slips");
    using var slipsDoc = System.Text.Json.JsonDocument.Parse(slipsJson);
    var slipsRoot = slipsDoc.RootElement;
    Check("V1.3 Web: /api/slips — 4 phiếu, mới nhất trước (XK-000002 đầu)",
        slipsRoot.GetProperty("total").GetInt32() == 4 &&
        slipsRoot.GetProperty("items")[0].GetProperty("code").GetString() == "XK-000002");
    var slipsOutJson = await http7.GetStringAsync("http://localhost:18083/api/slips?type=Xuat");
    using var slipsOutDoc = System.Text.Json.JsonDocument.Parse(slipsOutJson);
    Check("V1.3 Web: /api/slips?type=Xuat — đúng 2 phiếu xuất",
        slipsOutDoc.RootElement.GetProperty("total").GetInt32() == 2);
    // Báo thiếu qua Web: còn hàng → stock.found=true + số tồn; tên lạ → found=false.
    using var postResp = await http7.PostAsync($"http://localhost:18083/api/tasks/{task7.Id}/material",
        new StringContent("{\"name\":\"Gạch men 60×60 (sửa)\",\"quantity\":2,\"unit\":\"m²\",\"shortage\":true}",
            System.Text.Encoding.UTF8, "application/json"));
    var postText = await postResp.Content.ReadAsStringAsync();
    using var postDoc = System.Text.Json.JsonDocument.Parse(postText);
    Check("V1.3 Web: báo thiếu gạch còn hàng — trả stock.found=true, stock=115 m²",
        postResp.IsSuccessStatusCode && postDoc.RootElement.GetProperty("stock").GetProperty("found").GetBoolean() &&
        postDoc.RootElement.GetProperty("stock").GetProperty("stock").GetDouble() == 115);
    using var postResp2 = await http7.PostAsync($"http://localhost:18083/api/tasks/{task7.Id}/material",
        new StringContent("{\"name\":\"Vật tư lạ chưa có\",\"quantity\":1,\"unit\":\"cái\",\"shortage\":true}",
            System.Text.Encoding.UTF8, "application/json"));
    var postText2 = await postResp2.Content.ReadAsStringAsync();
    using var postDoc2 = System.Text.Json.JsonDocument.Parse(postText2);
    Check("V1.3 Web: báo thiếu tên chưa có trong kho — stock.found=false, stock=0",
        postResp2.IsSuccessStatusCode && !postDoc2.RootElement.GetProperty("stock").GetProperty("found").GetBoolean() &&
        postDoc2.RootElement.GetProperty("stock").GetProperty("stock").GetDouble() == 0);
    // WebApi không truyền InventoryService → endpoint kho trả 503 tiếng Việt.
    using var webNoInv = new WebApi(svc7, photos7, webRoot7);
    webNoInv.Start("http://localhost:18084/");
    using var resp503 = await http7.GetAsync("http://localhost:18084/api/inventory");
    var text503 = await resp503.Content.ReadAsStringAsync();
    Check("V1.3 Web: kho chưa khởi tạo service → 503 tiếng Việt",
        (int)resp503.StatusCode == 503 && text503.Contains("error"));
}
AppPaths.BaseDir = oldBase;

Console.WriteLine(failures == 0 ? "\nSMOKE TEST: TẤT CẢ PASS" : $"\nSMOKE TEST: {failures} FAIL");
return failures == 0 ? 0 : 1;
