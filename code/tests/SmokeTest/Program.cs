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
Check("V1.3: Cần mua — quy tắc mới V2 (quyết Giám đốc 08/12): hiện khi tổng cần > tồn, số hiện là số còn thiếu (Bản lề cần 4 / tồn 0 → thiếu 4; gạch cần 5 / tồn 115 → không vào)",
    needs7.Count == 1 && needs7[0].Name == "Bản lề giảm chấn" && needs7[0].TotalQuantity == 4 &&
    needs7[0].Tasks.Count == 1 && needs7[0].Tasks[0].TaskId == task7.Id && needs7[0].MoreTaskCount == 0);
// Thiếu một phần — quy tắc mới V2 (quyết Giám đốc 08/12): mức cảnh báo/nguy cấp = 0
// nên 3 vật tư mới không làm đổi đếm low/criticalOrOut của check Web phía dưới.
inv7.AddMaterial("SON-PU", "Sơn PU", "lít", MaterialGroup.Son, 4, 0, 0);
svc7.ReportMaterial(task7.Id, "Sơn PU", 10.4, "lít", shortage: true);
inv7.AddMaterial("KEO-DAN", "Keo dán", "lọ", MaterialGroup.Keo, 5, 0, 0);
svc7.ReportMaterial(task7.Id, "Keo dán", 5, "lọ", shortage: true);
inv7.AddMaterial("DAY-DIEN", "Dây điện", "m", MaterialGroup.DienNuoc, 6, 0, 0);
svc7.ReportMaterial(task7.Id, "Dây điện", 5, "m", shortage: true);
var needs7b = inv7.GetNeedsToBuy();
Check("V1.3: Cần mua — quy tắc mới V2 (quyết Giám đốc 08/12): thiếu một phần hiện với số còn thiếu (sơn cần 10,4 / tồn 4 → thiếu 6,4); đủ tồn thì không vào (keo cần 5 / tồn 5, dây cần 5 / tồn 6)",
    needs7b.Count == 2 &&
    needs7b.Any(n => n.Name == "Bản lề giảm chấn" && n.TotalQuantity == 4) &&
    needs7b.Any(n => n.Name == "Sơn PU" && Near8(n.TotalQuantity, 6.4)) &&
    needs7b.All(n => n.Name != "Keo dán" && n.Name != "Dây điện" && n.Name != "Gạch men 60×60 (sửa)"));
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
// 17. V2: Báo giá / Hợp đồng / BOM / Gantt / mẫu 5 bước / nghiệm thu
Console.WriteLine("--- 17. V2: Bao gia / Hop dong / BOM / Gantt ---");
var dToday8 = DateOnly.FromDateTime(DateTime.UtcNow);
var tmp8 = Path.Combine(Path.GetTempPath(), "ttpro-smoke8-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp8; AppPaths.Ensure();
using var db8 = new AppDb(AppPaths.DbPath);
var admin8 = new TaskService(db8, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc8 = new TaskService(db8, admin8);
var photos8 = new PhotoService(svc8);
var inv8 = new InventoryService(db8, svc8);
var bom8 = new BomService(db8, svc8, inv8);
var q8 = new QuoteService(db8, svc8, inv8, bom8);
var c8 = new ContractService(db8, svc8, q8);
var g8 = new GanttService(db8, svc8);
var tho8 = svc8.AddUser("Thợ Tám", Role.Tho);
bool Near8(double a, double b) => Math.Abs(a - b) < 0.001;
Quote Upd8(long id, double? dp, long? da)
{
    var cur = q8.GetQuote(id)!;
    return q8.UpdateQuote(id, cur.CustomerName, cur.CustomerPhone, cur.CustomerAddress, cur.ProjectName,
        cur.QuoteDate, cur.ValidDays, cur.VatPercent, cur.DepositPercent, dp, da,
        cur.TermsText, cur.Exclusions, cur.ExtraUnitPriceNote);
}

// Kho cho BOM + tạo dự án: gỗ sồi tồn đầu 10 tấm, sơn 4 lít, bản lề 0, keo 0.
var go8 = inv8.AddMaterial("GO-SOI", "Gỗ sồi 18mm", "tấm", MaterialGroup.Go, 10, 0, 0);
var son8 = inv8.AddMaterial("SON-PU", "Sơn PU", "lít", MaterialGroup.Son, 4, 0, 0);
var banLe8 = inv8.AddMaterial("BAN-LE", "Bản lề giảm chấn", "cái", MaterialGroup.PhuKien, 0, 0, 0);
var keo8 = inv8.AddMaterial("KEO-502", "Keo 502", "lọ", MaterialGroup.Keo, 0, 0, 0);
var nkGo = inv8.CreateSlip(SlipType.Nhap, go8.Id, 5, dToday8, supplier: "NCC Gỗ", unitPrice: 800000, note: "Nhập gỗ đợt 1");
Check("V2 kho: phiếu nhập NK-000001, gỗ sồi tồn 10 → 15, đơn giá nhập gần nhất 800.000",
    nkGo.Code == "NK-000001" && Near8(inv8.CurrentStock(go8.Id), 15) && inv8.LatestPurchasePrice(go8.Id) == 800000);

// Quyền: thợ không được tạo báo giá (chỉ Quản lý).
svc8.CurrentUser = tho8;
ExpectRule("V2 quyền: thợ không được tạo báo giá",
    () => q8.CreateQuote("Anh Tuấn", "0901234567", "123 Nguyễn Trãi", "Chung cư X — Phòng khách"));
svc8.CurrentUser = admin8;

var q = q8.CreateQuote("Anh Tuấn", "0901234567", "123 Nguyễn Trãi", "Chung cư X — Phòng khách");
Check("V2: tạo báo giá BG-000001, Nháp, VAT 10%, hiệu lực 30 ngày, đặt cọc 50%",
    q.Code == "BG-000001" && q.Status == QuoteStatus.Nhap && q.VatPercent == 10 &&
    q.ValidDays == 30 && q.DepositPercent == 50 && q.ValidUntil == q.QuoteDate.AddDays(30));
Check("V2: tạo báo giá tạo luôn thương vụ ở Tư vấn, báo giá mới nhất của thương vụ là BG-000001",
    q8.GetDeal(q.DealId)!.Stage == DealStage.TuVan && q8.GetDealQuote(q.DealId)!.Code == "BG-000001");
var qEmpty = q8.CreateQuote("Chị Lan", "0912345678", "456 Lê Lợi", "Nhà chị Lan");
Check("V2: mã báo giá tăng tuần tự BG-000002", qEmpty.Code == "BG-000002");
ExpectRule("V2: gửi báo giá chưa có hạng mục nào thì bị chặn",
    () => q8.SendQuote(qEmpty.Id));

var g1 = q8.AddGroup(q.Id, "Sản xuất tủ bếp", TemplateStep.SanXuat);
var g2 = q8.AddGroup(q.Id, "Lắp đặt tủ bếp", TemplateStep.LapDat);
var i1 = q8.AddItem(q.Id, g1.Id, "Tủ bếp dưới 3m", 3, "m", 5_000_000, QuoteItemType.VatLieu);
var i2 = q8.AddItem(q.Id, g1.Id, "Nhân công lắp đặt", 1, "công", 2_000_000, QuoteItemType.NhanCong);
var i3 = q8.AddItem(q.Id, g2.Id, "Sơn PU tủ", 10, "m²", 150_000, QuoteItemType.VatLieu);
var tot0 = q8.ComputeTotals(q.Id);
Check("V2 tổng tiền: tạm tính 18.500.000, VAT 10% = 1.850.000, tổng cộng 20.350.000; tổng nhóm 17.000.000 + 1.500.000",
    tot0.Subtotal == 18_500_000 && tot0.Discount == 0 && tot0.Vat == 1_850_000 && tot0.GrandTotal == 20_350_000 &&
    tot0.GroupTotals.First(g => g.GroupId == g1.Id).Total == 17_000_000 &&
    tot0.GroupTotals.First(g => g.GroupId == g1.Id).MaterialTotal == 15_000_000 &&
    tot0.GroupTotals.First(g => g.GroupId == g1.Id).LaborTotal == 2_000_000 &&
    tot0.GroupTotals.First(g => g.GroupId == g2.Id).Total == 1_500_000);
q8.MoveItem(i2.Id, up: true);
Check("V2: đổi thứ tự hạng mục trong nhóm (Nhân công lên trước Tủ bếp)",
    q8.ListItems(q.Id).Where(i => i.GroupId == g1.Id).First().Id == i2.Id);
q8.MoveItem(i2.Id, up: false);
Check("V2: đổi thứ tự hạng mục trở lại (Tủ bếp lên trước)",
    q8.ListItems(q.Id).Where(i => i.GroupId == g1.Id).First().Id == i1.Id);
Upd8(q.Id, 10, null);
var totPct = q8.ComputeTotals(q.Id);
Check("V2 chiết khấu %: nhập 10% → tiền chiết khấu 1.850.000, VAT 1.665.000, tổng cộng 18.315.000",
    totPct.Discount == 1_850_000 && totPct.Vat == 1_665_000 && totPct.GrandTotal == 18_315_000);
Upd8(q.Id, null, 500_000);
var totAmt = q8.ComputeTotals(q.Id);
Check("V2 chiết khấu tiền: nhập 500.000 → % tự tính 2,7%, VAT 1.800.000, tổng cộng 19.800.000",
    totAmt.Discount == 500_000 && totAmt.Vat == 1_800_000 && totAmt.GrandTotal == 19_800_000 &&
    q8.GetQuote(q.Id)!.DiscountPercent == 2.7);
ExpectRule("V2: % chiết khấu > 100 thì bị chặn", () => Upd8(q.Id, 101, null));

// BOM (chỉ sửa khi Nháp).
Check("V2 BOM: % hao hụt mặc định theo nhóm vật tư (quyết Giám đốc 08/12) — Gỗ 10, Phụ kiện 0, Sơn 4, Keo 5 TẠM, Điện nước 5 TẠM, Khác 0",
    BomService.DefaultWastePercent(MaterialGroup.Go) == 10 &&
    BomService.DefaultWastePercent(MaterialGroup.PhuKien) == 0 &&
    BomService.DefaultWastePercent(MaterialGroup.Son) == 4 &&
    BomService.DefaultWastePercent(MaterialGroup.Keo) == 5 &&
    BomService.DefaultWastePercent(MaterialGroup.DienNuoc) == 5 &&
    BomService.DefaultWastePercent(MaterialGroup.Khac) == 0);
Check("V2 BOM: gợi ý đổi tấm — 5,98 m² ≈ 3 tấm 1220×2440 hoặc 2 tấm 1220×2745; ≤ 1 tấm thì chỉ gợi ý 1 loại; đơn vị cái thì không gợi ý",
    SheetSizes.Hint(5.98, "m²") == "≈ 3 tấm 1220×2440 (2,98 m²/tấm) hoặc 2 tấm 1220×2745 (3,35 m²/tấm)" &&
    SheetSizes.Hint(2, "m²") == "≈ 1 tấm 1220×2440 (2,98 m²/tấm)" &&
    SheetSizes.Hint(5, "cái") == "");
var bomGo = bom8.AddBomLine(q.Id, i1.Id, go8.Id, 5);
Check("V2 BOM: dòng gỗ — hao hụt mặc định 10%, định mức 5,5 tấm, đơn giá = phiếu nhập gần nhất 800.000, thành tiền 4.400.000",
    bomGo.WastePercent == 10 && Near8(bomGo.NormQty, 5.5) && bomGo.Unit == "tấm" && bomGo.UnitPrice == 800000 && bomGo.Amount == 4_400_000);
var bomSon = bom8.AddBomLine(q.Id, i3.Id, son8.Id, 10);
Check("V2 BOM: dòng sơn — hao hụt mặc định 4%, định mức 10,4 lít, chưa từng nhập nên đơn giá 0",
    bomSon.WastePercent == 4 && Near8(bomSon.NormQty, 10.4) && bomSon.UnitPrice == 0 && bomSon.Amount == 0);
var bomLe = bom8.AddBomLine(q.Id, i1.Id, banLe8.Id, 8);
Check("V2 BOM: dòng phụ kiện — hao hụt mặc định 0%, định mức 8 cái",
    bomLe.WastePercent == 0 && Near8(bomLe.NormQty, 8));
var needsBom = bom8.NeedsSummary(q.Id);
Check("V2 BOM nhu cầu mua: gỗ cần 5,5 / kho 15 → đủ; sơn cần 10,4 / kho 4 → thiếu 6,4; bản lề cần 8 / kho 0 → thiếu 8",
    needsBom.Count == 3 &&
    Near8(needsBom.First(n => n.Material.Id == go8.Id).TotalRequired, 5.5) &&
    Near8(needsBom.First(n => n.Material.Id == go8.Id).Shortfall, 0) &&
    Near8(needsBom.First(n => n.Material.Id == son8.Id).Shortfall, 6.4) &&
    Near8(needsBom.First(n => n.Material.Id == banLe8.Id).Shortfall, 8));
Check("V2 BOM: gom theo mã vật tư — 3 vật tư",
    bom8.AggregateRequired(q.Id).Count == 3);
bom8.UpdateBomLine(bomGo.Id, 5, 15, "tấm", 800000);
Check("V2 BOM: sửa % hao hụt từng dòng — gỗ 15% → định mức 5,75 tấm",
    Near8(bom8.ListBomLines(q.Id).First(l => l.Id == bomGo.Id).NormQty, 5.75));
bom8.UpdateBomLine(bomGo.Id, 5, 10, "tấm", 800000);
var bTmp = bom8.AddBomLine(q.Id, i1.Id, keo8.Id, 2);
bom8.DeleteBomLine(bTmp.Id);
Check("V2 BOM: thêm rồi xóa dòng keo — còn đúng 3 dòng",
    bom8.ListBomLines(q.Id).Count == 3);
ExpectRule("V2 BOM: lượng tinh ≤ 0 thì bị chặn", () => bom8.AddBomLine(q.Id, i1.Id, keo8.Id, 0));
ExpectRule("V2 BOM: % hao hụt > 100 thì bị chặn", () => bom8.AddBomLine(q.Id, i1.Id, keo8.Id, 1, wastePercent: 101));

// Vòng đời báo giá.
var sent1 = q8.SendQuote(q.Id);
Check("V2 vòng đời: gửi báo giá → Đã gửi, thương vụ tự sang Báo giá",
    sent1.Status == QuoteStatus.DaGui && q8.GetDeal(q.DealId)!.Stage == DealStage.BaoGia);
ExpectRule("V2: báo giá Đã gửi thì khóa sửa thông tin", () => Upd8(q.Id, null, null));
ExpectRule("V2: báo giá Đã gửi thì khóa thêm hạng mục",
    () => q8.AddItem(q.Id, g1.Id, "Thêm sau khi gửi", 1, "cái", 1000, QuoteItemType.VatLieu));
ExpectRule("V2: báo giá Đã gửi thì khóa sửa BOM", () => bom8.AddBomLine(q.Id, i1.Id, keo8.Id, 1));
ExpectRule("V2: thu hồi về nháp không lý do thì bị chặn", () => q8.RecallQuote(q.Id, ""));
var recalled = q8.RecallQuote(q.Id, "Khách xin sửa lại hạng mục");
Check("V2 vòng đời: thu hồi về nháp + lý do → Nháp, thương vụ về Tư vấn",
    recalled.Status == QuoteStatus.Nhap && q8.GetDeal(q.DealId)!.Stage == DealStage.TuVan);
q8.SendQuote(q.Id);
var approved = q8.MarkApproved(q.Id);
Check("V2 vòng đời: khách duyệt → Duyệt, thương vụ tự sang Ký hợp đồng",
    approved.Status == QuoteStatus.Duyet && q8.GetDeal(q.DealId)!.Stage == DealStage.KyHopDong);
ExpectRule("V2: báo giá đã Duyệt thì không duyệt lại được", () => q8.MarkApproved(q.Id));
var hist = q8.ListHistory(q.Id);
Check("V2 lịch sử đổi trạng thái (F1): gửi → thu hồi → gửi lại → duyệt, đủ 4 lần kèm người đổi + giờ + lý do thu hồi",
    hist.Count == 4 &&
    hist[0].FromStatus == QuoteStatus.Nhap && hist[0].ToStatus == QuoteStatus.DaGui &&
    hist[1].FromStatus == QuoteStatus.DaGui && hist[1].ToStatus == QuoteStatus.Nhap &&
    hist[1].Reason.Contains("Khách xin sửa lại hạng mục") &&
    hist[2].FromStatus == QuoteStatus.Nhap && hist[2].ToStatus == QuoteStatus.DaGui &&
    hist[3].FromStatus == QuoteStatus.DaGui && hist[3].ToStatus == QuoteStatus.Duyet &&
    hist.All(h => h.ChangedById == admin8.Id && h.ChangedAtUtc <= DateTime.UtcNow));

// Tạo dự án từ báo giá duyệt.
var preview = q8.PreviewProjectCreation(q.Id);
Check("V2 tạo dự án: xem trước — 2 việc + 1 phiếu xuất + 2 vật tư cần mua",
    preview.TaskCount == 2 && preview.SlipCount == 1 && preview.NeedCount == 2);
var created = q8.CreateProjectFromQuote(q.Id);
Check("V2 tạo dự án: dự án DA-000001, 2 việc + 1 phiếu + 2 vật tư cần mua",
    created.Project.Code == "DA-000001" && created.TaskCount == 2 && created.SlipCount == 1 && created.NeedCount == 2);
var createdTasks = svc8.ListTasks(new TaskFilter { ProjectId = created.Project.Id, PageSize = 1000 }).Items;
Check("V2 tạo dự án: 1 nhóm = 1 việc, tiêu đề = tên nhóm, giai đoạn map Sản xuất→Đặt hàng / Lắp đặt→Lắp đặt gỗ, hạn xong = hôm nay + 30 ngày, người làm = quản lý",
    createdTasks.Count == 2 &&
    createdTasks.Any(t => t.Title == "Sản xuất tủ bếp" && t.Stage == Stage.DatHang) &&
    createdTasks.Any(t => t.Title == "Lắp đặt tủ bếp" && t.Stage == Stage.LapDatGo) &&
    createdTasks.All(t => t.DueDate == dToday8.AddDays(30) && t.AssigneeId == admin8.Id && t.Location == "Chung cư X — Phòng khách"));
var goSlips = inv8.ListSlips(new SlipFilter { MaterialId = go8.Id });
var xkGo = goSlips.First(s => s.Slip.Type == SlipType.Xuat);
Check("V2 tạo dự án: tự sinh phiếu XK-000001 xuất 5,5 tấm gỗ (đủ tồn), tồn gỗ 15 → 9,5",
    xkGo.Slip.Code == "XK-000001" && Near8(xkGo.Slip.Quantity, 5.5) && Near8(inv8.CurrentStock(go8.Id), 9.5));
var needsBuy = inv8.GetNeedsToBuy();
Check("V2 tạo dự án: vật tư thiếu → Cần mua — quy tắc mới V2 (quyết Giám đốc 08/12): bản lề thiếu 8 (tồn 0) + sơn thiếu 6,4 (cần 10,4 / tồn 4)",
    needsBuy.Count == 2 &&
    needsBuy.Any(n => n.Name == "Bản lề giảm chấn" && Near8(n.TotalQuantity, 8)) &&
    needsBuy.Any(n => n.Name == "Sơn PU" && Near8(n.TotalQuantity, 6.4)));
var lapDatTask = createdTasks.First(t => t.Title == "Lắp đặt tủ bếp");
Check("V2 tạo dự án: đề xuất Thiếu cho sơn (tổng cần 10,4 lít theo BOM) vẫn được ghi trên việc Lắp đặt — Cần mua tự tính số còn thiếu 6,4",
    svc8.ListMaterials(lapDatTask.Id).Any(m => m.Name == "Sơn PU" && Near8(m.Quantity, 10.4) && m.Status == MaterialStatus.Thieu));
Check("V2 tạo dự án: báo giá ghi ProjectId",
    q8.GetQuote(q.Id)!.ProjectId == created.Project.Id);
ExpectRule("V2 tạo dự án: tạo lần 2 thì bị chặn", () => q8.CreateProjectFromQuote(q.Id));

// Hợp đồng 1: ký thiếu ảnh/scan vẫn lưu kèm cảnh báo; thu đủ → hoàn tất.
var grandQ = q8.ComputeTotals(q.Id).GrandTotal;
Check("V2 hợp đồng: tổng cộng báo giá sau chiết khấu là 19.800.000", grandQ == 19_800_000);
var contract = c8.CreateContract(q.Id);
Check("V2 hợp đồng: tạo HD-000001 từ báo giá Duyệt, giá trị = tổng cộng báo giá",
    contract.Code == "HD-000001" && contract.TotalValue == 19_800_000 && contract.Status == ContractStatus.ChuaKy);
var insts = c8.ListInstallments(contract.Id);
Check("V2 hợp đồng: lịch thanh toán từ đặt cọc 50% — đợt 1: 9.900.000 hạn hôm nay, đợt 2: 9.900.000 hạn hôm nay + 30 ngày",
    insts.Count == 2 && insts[0].Amount == 9_900_000 && insts[0].DueDate == dToday8 &&
    insts[1].Amount == 9_900_000 && insts[1].DueDate == dToday8.AddDays(30));
c8.UpdateInstallment(insts[1].Id, 9_900_000, dToday8.AddDays(45));
Check("V2 hợp đồng: sửa được tiền + hạn đợt thanh toán trước khi ký",
    c8.ListInstallments(contract.Id)[1].DueDate == dToday8.AddDays(45));
ExpectRule("V2 hợp đồng: 1 báo giá tối đa 1 hợp đồng", () => c8.CreateContract(q.Id));
ExpectRule("V2 hợp đồng: chỉ tạo từ báo giá Đã duyệt", () => c8.CreateContract(qEmpty.Id));
var (signed, warnSigned) = c8.MarkSigned(contract.Id, dToday8);
Check("V2 hợp đồng: ký khi chưa đính kèm ảnh/scan thì vẫn lưu kèm cảnh báo đúng câu chữ",
    signed.Status == ContractStatus.DaKy && signed.SignDate == dToday8 &&
    warnSigned == "Chưa đính kèm hợp đồng đã ký.");
var afterPay1 = c8.RecordPayment(insts[0].Id, dToday8, "Chuyển khoản");
Check("V2 hợp đồng: ghi nhận thu đợt 1 — đợt Đã thu, hợp đồng vẫn Đã ký",
    afterPay1.Status == ContractStatus.DaKy &&
    c8.ListInstallments(contract.Id)[0].Status == InstallmentStatus.DaThu &&
    c8.ListInstallments(contract.Id)[0].PaymentMethod == "Chuyển khoản");
var afterPay2 = c8.RecordPayment(insts[1].Id, dToday8, "Tiền mặt");
Check("V2 hợp đồng: thu đủ mọi đợt → tự chuyển Hoàn tất thanh toán",
    afterPay2.Status == ContractStatus.HoanTatThanhToan);
ExpectRule("V2 hợp đồng: hợp đồng đã hoàn tất thì không hủy được",
    () => c8.CancelContract(contract.Id, "Muộn rồi"));

// Nhân bản + hợp đồng 2: đính kèm ảnh/scan.
var qDup = q8.DuplicateQuote(q.Id);
var dupItems = q8.ListItems(qDup.Id);
var dupBom = bom8.ListBomLines(qDup.Id);
Check("V2 nhân bản: mã mới BG-000003, Nháp, cùng thương vụ, sao y nhóm + hạng mục + BOM (Q1: ánh xạ lại hạng mục mới)",
    qDup.Code == "BG-000003" && qDup.Status == QuoteStatus.Nhap && qDup.DealId == q.DealId &&
    q8.ListGroups(qDup.Id).Count == 2 && dupItems.Count == 3 && dupBom.Count == 3 &&
    dupBom.All(l => dupItems.Any(i => i.Id == l.QuoteItemId)) &&
    dupBom.Any(l => l.MaterialId == go8.Id && Near8(l.NetQty, 5) && l.WastePercent == 10) &&
    dupBom.Any(l => l.MaterialId == son8.Id && Near8(l.NetQty, 10) && l.WastePercent == 4) &&
    dupBom.Any(l => l.MaterialId == banLe8.Id && Near8(l.NetQty, 8) && l.WastePercent == 0));
var dupLine0 = dupBom[0];
bom8.UpdateBomLine(dupLine0.Id, dupLine0.NetQty, 12, dupLine0.Unit, dupLine0.UnitPrice);
Check("V2 nhân bản: BOM sao y sửa được từng dòng vì bản nhân bản là Nháp",
    bom8.ListBomLines(qDup.Id).First(l => l.Id == dupLine0.Id).WastePercent == 12);
bom8.UpdateBomLine(dupLine0.Id, dupLine0.NetQty, dupLine0.WastePercent, dupLine0.Unit, dupLine0.UnitPrice);
q8.SendQuote(qDup.Id);
q8.MarkApproved(qDup.Id);
var contract2 = c8.CreateContract(qDup.Id);
Check("V2 hợp đồng 2: HD-000002 từ báo giá nhân bản đã duyệt", contract2.Code == "HD-000002");
var attachPath = Path.Combine(tmp8, "hop-dong-ky.pdf");
File.WriteAllBytes(attachPath, new byte[200]);
var att = c8.AddAttachment(contract2.Id, attachPath, "hop-dong-ky.pdf", photos8.PhotoRoot);
Check("V2 đính kèm: file 200 byte lưu ngoài DB dưới thư mục HD-000002, đúng tên + dung lượng",
    att.FileName == "hop-dong-ky.pdf" && att.FileSizeBytes == 200 &&
    File.Exists(Path.Combine(photos8.PhotoRoot, att.RelativePath)));
var (signed2, warn2) = c8.MarkSigned(contract2.Id, dToday8);
Check("V2 hợp đồng: đã đính kèm thì ký không còn cảnh báo",
    signed2.Status == ContractStatus.DaKy && warn2 is null);
var bigAttachPath = Path.Combine(tmp8, "lon.pdf");
File.WriteAllBytes(bigAttachPath, new byte[1_048_577]);
try
{
    c8.AddAttachment(contract2.Id, bigAttachPath, "lon.pdf", photos8.PhotoRoot);
    Check("V2 đính kèm: file > 1MB thì bị chặn với đúng câu chữ", false);
}
catch (RuleException ex)
{
    Check("V2 đính kèm: file > 1MB thì bị chặn với đúng câu chữ",
        ex.Message == "Ảnh đính kèm tối đa 1MB/ảnh.");
}
c8.DeleteAttachment(att.Id, photos8.PhotoRoot);
Check("V2 đính kèm: xóa đính kèm thì mất cả dòng DB lẫn file trên đĩa",
    c8.ListAttachments(contract2.Id).Count == 0 &&
    !File.Exists(Path.Combine(photos8.PhotoRoot, att.RelativePath)));

// Hợp đồng 3: hủy khi Chưa ký.
var qCx = q8.CreateQuote("Anh Hùng", "0923456789", "789 Trần Phú", "Nhà anh Hùng");
var gCx = q8.AddGroup(qCx.Id, "Lắp đặt", TemplateStep.LapDat);
q8.AddItem(qCx.Id, gCx.Id, "Tủ quần áo", 2, "cái", 8_000_000, QuoteItemType.VatLieu);
q8.SendQuote(qCx.Id);
q8.MarkApproved(qCx.Id);
var contract3 = c8.CreateContract(qCx.Id);
Check("V2 hợp đồng 3: HD-000003", contract3.Code == "HD-000003");
ExpectRule("V2 hợp đồng: hủy không lý do thì bị chặn", () => c8.CancelContract(contract3.Id, ""));
var cancelled = c8.CancelContract(contract3.Id, "Khách đổi ý");
Check("V2 hợp đồng: hủy khi Chưa ký + lý do → Hủy, ghi lý do",
    cancelled.Status == ContractStatus.Huy && cancelled.CancelReason == "Khách đổi ý");
Check("V2 hợp đồng: tra hợp đồng theo báo giá + danh sách 3 hợp đồng",
    c8.GetContractByQuoteId(qCx.Id)!.Code == "HD-000003" && c8.ListContracts().Count == 3);

// Từ chối + hết hạn tự động + thu hồi rồi gửi lại.
var q3 = q8.CreateQuote("Chị Mai", "0934567890", "12 Hai Bà Trưng", "Nhà chị Mai");
var g3 = q8.AddGroup(q3.Id, "Sơn", TemplateStep.NghiemThu);
q8.AddItem(q3.Id, g3.Id, "Sơn tường", 50, "m²", 120_000, QuoteItemType.VatLieu);
q8.SendQuote(q3.Id);
ExpectRule("V2: khách từ chối không lý do thì bị chặn", () => q8.MarkRejected(q3.Id, ""));
var rejected = q8.MarkRejected(q3.Id, "Giá cao quá");
Check("V2 vòng đời: khách từ chối → Từ chối, thương vụ giữ nguyên giai đoạn Báo giá",
    rejected.Status == QuoteStatus.TuChoi && q8.GetDeal(q3.DealId)!.Stage == DealStage.BaoGia);

var q4 = q8.CreateQuote("Anh Khoa", "0945678901", "34 Lý Thường Kiệt", "Nhà anh Khoa");
var g4 = q8.AddGroup(q4.Id, "Lắp đặt", TemplateStep.LapDat);
q8.AddItem(q4.Id, g4.Id, "Kệ tivi", 1, "cái", 6_000_000, QuoteItemType.VatLieu);
q8.SendQuote(q4.Id);
using (var cmd = db8.Conn.CreateCommand())
{
    cmd.CommandText = "UPDATE Quotes SET QuoteDate=$d WHERE Id=$id;";
    cmd.Parameters.AddWithValue("$d", dToday8.AddDays(-40).ToString("yyyy-MM-dd"));
    cmd.Parameters.AddWithValue("$id", q4.Id);
    cmd.ExecuteNonQuery();
}
var expired = q8.GetQuote(q4.Id)!;
Check("V2 hết hạn: báo giá Đã gửi quá ngày hiệu lực thì tự chuyển Hết hạn khi đọc, có lịch sử 'Tự động hết hạn'",
    expired.Status == QuoteStatus.HetHan &&
    q8.ListHistory(q4.Id).Any(h => h.ToStatus == QuoteStatus.HetHan && h.Reason == "Tự động hết hạn"));
Check("V2 hết hạn: lọc theo trạng thái Hết hạn tìm được báo giá",
    q8.ListQuotes(new QuoteFilter { Status = QuoteStatus.HetHan }).Any(x => x.Id == q4.Id));

var qRc = q8.CreateQuote("Chị Thu", "0956789012", "56 Nguyễn Du", "Nhà chị Thu");
var gRc = q8.AddGroup(qRc.Id, "Lắp đặt", TemplateStep.LapDat);
q8.AddItem(qRc.Id, gRc.Id, "Bàn ăn", 1, "cái", 4_000_000, QuoteItemType.VatLieu);
q8.SendQuote(qRc.Id);
ExpectRule("V2: thu hồi không lý do thì bị chặn (lần 2)", () => q8.RecallQuote(qRc.Id, "  "));
var rcBack = q8.RecallQuote(qRc.Id, "Khách xin sửa");
Check("V2 vòng đời: thu hồi về Nháp thì sửa lại được hạng mục, gửi lại được",
    rcBack.Status == QuoteStatus.Nhap && q8.GetDeal(qRc.DealId)!.Stage == DealStage.TuVan);
q8.AddItem(qRc.Id, gRc.Id, "Ghế ăn", 4, "cái", 800_000, QuoteItemType.VatLieu);
Check("V2: sau thu hồi, báo giá có 2 hạng mục", q8.ListItems(qRc.Id).Count == 2);
q8.SendQuote(qRc.Id);
Check("V2: gửi lại sau thu hồi → Đã gửi", q8.GetQuote(qRc.Id)!.Status == QuoteStatus.DaGui);

// Pipeline + tóm tắt.
q8.MoveDealStage(q.DealId, DealStage.BanGiao);
Check("V2 pipeline: kéo-thả thương vụ sang Bàn giao được, lọc theo giai đoạn tìm được",
    q8.GetDeal(q.DealId)!.Stage == DealStage.BanGiao &&
    q8.ListDeals(new DealFilter { Stage = DealStage.BanGiao }).Any(x => x.Deal.Id == q.DealId) &&
    q8.ListDeals(DealFilter.Default).First(x => x.Deal.Id == q.DealId).DaysInStage >= 0);
Check("V2 pipeline: báo giá mới nhất của thương vụ là bản nhân bản BG-000003",
    q8.GetDealQuote(q.DealId)!.Code == "BG-000003");
var (sent, appr, win) = q8.Summary();
Check("V2 tóm tắt: đã gửi 6 · khách duyệt 3 · tỉ lệ thắng 50%",
    sent == 6 && appr == 3 && win == 50);
Check("V2 lọc: trạng thái Duyệt = 3 báo giá; tìm 'Tuấn' = 2 báo giá (gốc + nhân bản)",
    q8.ListQuotes(new QuoteFilter { Status = QuoteStatus.Duyet }).Count == 3 &&
    q8.ListQuotes(new QuoteFilter { Search = "Tuấn" }).Count == 2);

// Gantt.
Check("V2 Gantt: chưa chốt baseline thì cờ Chưa chốt, % kế hoạch 0",
    !g8.HasBaseline(created.Project.Id) &&
    g8.GetGantt(created.Project.Id).Count == 2 &&
    g8.GetGantt(created.Project.Id).All(r => r.Flag == GanttFlag.NotSet && r.PlannedPercent == 0));
Check("V2 Gantt % kế hoạch: trước ngày bắt đầu 0%, giữa kỳ 50%, sau ngày kết thúc 100%, không ngày bắt đầu thì 0% khi chưa hết hạn",
    GanttService.PlannedPercent(dToday8.AddDays(10), dToday8.AddDays(20), dToday8) == 0 &&
    GanttService.PlannedPercent(dToday8.AddDays(-10), dToday8.AddDays(10), dToday8) == 50 &&
    GanttService.PlannedPercent(dToday8.AddDays(-20), dToday8.AddDays(-10), dToday8) == 100 &&
    GanttService.PlannedPercent(null, dToday8.AddDays(10), dToday8) == 0);
Check("V2 Gantt cờ Trễ 10pp: thực tế 50 < kế hoạch 70−10 → Trễ; 80 > 60+10 → Vượt; trong ±10pp → Đúng tiến độ",
    GanttService.FlagOf(50, 70) == GanttFlag.Late &&
    GanttService.FlagOf(80, 60) == GanttFlag.Ahead &&
    GanttService.FlagOf(65, 60) == GanttFlag.OnTrack &&
    GanttService.FlagOf(50, 60) == GanttFlag.OnTrack);
svc8.CurrentUser = tho8;
ExpectRule("V2 Gantt: thợ không được chốt kế hoạch", () => g8.SetBaseline(created.Project.Id));
svc8.CurrentUser = admin8;
g8.SetBaseline(created.Project.Id);
var ganttRows = g8.GetGantt(created.Project.Id);
Check("V2 Gantt: chốt baseline xong — % kế hoạch 0 (chưa tới ngày bắt đầu), cờ Đúng tiến độ",
    g8.HasBaseline(created.Project.Id) && ganttRows.Count == 2 &&
    ganttRows.All(r => r.PlannedPercent == 0 && r.Flag == GanttFlag.OnTrack));
var pG = svc8.AddProject("Nhà Gantt", "Khách G", "Hà Nội", dToday8, null, "Quản lý");
svc8.AddTask("Việc trễ", pG.Id, "Phòng khách", admin8.Id,
    dToday8.AddDays(-10), dToday8.AddDays(-20), Priority.Thuong, Stage.LapDatGo, "", null, null);
var tAhead = svc8.AddTask("Việc vượt", pG.Id, "Bếp", admin8.Id,
    dToday8.AddDays(10), dToday8, Priority.Thuong, Stage.LapDatGo, "", null, new[] { "Xong" });
svc8.SetChecklistDone(svc8.ListChecklist(tAhead.Id)[0].Id, true);
g8.SetBaseline(pG.Id);
var gRows = g8.GetGantt(pG.Id);
Check("V2 Gantt: việc quá hạn chưa làm → kế hoạch 100%, thực tế 0% → Trễ; việc mới bắt đầu đã xong → thực tế 100% → Vượt; xếp theo hạn",
    gRows.Count == 2 && gRows[0].Flag == GanttFlag.Late && gRows[0].PlannedPercent == 100 && gRows[0].ActualPercent == 0 &&
    gRows[1].Flag == GanttFlag.Ahead && gRows[1].ActualPercent == 100);
g8.SetBaseline(pG.Id);
Check("V2 Gantt: chốt lại baseline thì thay baseline cũ, vẫn 2 dòng",
    g8.HasBaseline(pG.Id) && g8.GetGantt(pG.Id).Count == 2);

// Mẫu dự án 5 bước.
Check("V2 mẫu 5 bước: đúng 5 bước với checklist mặc định (3/3/2/3/2)",
    TemplateSteps.All.Length == 5 &&
    TemplateSteps.All[0].Checklist.Length == 3 && TemplateSteps.All[1].Checklist.Length == 3 &&
    TemplateSteps.All[2].Checklist.Length == 2 && TemplateSteps.All[3].Checklist.Length == 3 &&
    TemplateSteps.All[4].Checklist.Length == 2);
var pT = svc8.CreateProjectFromTemplate("Chung cư Y — Nội thất", "Chị Lan", "Hà Nội", null, null, "Quản lý");
var templateTasks = svc8.ListTasks(new TaskFilter { ProjectId = pT.Id, PageSize = 1000 }).Items.OrderBy(t => t.Id).ToList();
Check("V2 mẫu 5 bước: tạo dự án = 5 việc theo đúng thứ tự bước, giai đoạn map Đo đạc→Khảo sát, Sản xuất/Vận chuyển→Đặt hàng, Lắp đặt→Lắp đặt gỗ, Nghiệm thu→Nghiệm thu; hạn giữ chỗ hôm nay + 30 ngày",
    templateTasks.Count == 5 &&
    templateTasks[0].Title == "Đo đạc" && templateTasks[0].Stage == Stage.KhaoSat &&
    templateTasks[1].Title == "Sản xuất" && templateTasks[1].Stage == Stage.DatHang &&
    templateTasks[2].Title == "Vận chuyển" && templateTasks[2].Stage == Stage.DatHang &&
    templateTasks[3].Title == "Lắp đặt" && templateTasks[3].Stage == Stage.LapDatGo &&
    templateTasks[4].Title == "Nghiệm thu" && templateTasks[4].Stage == Stage.NghiemThu &&
    templateTasks.All(t => t.DueDate == dToday8.AddDays(30)) &&
    svc8.ListChecklist(templateTasks[0].Id).Count == 3 &&
    svc8.ListChecklist(templateTasks[2].Id).Count == 2);

// Nghiệm thu.
var pA = svc8.AddProject("Nhà nghiệm thu", "Anh Tuấn", "Hà Nội", dToday8, null, "Quản lý");
var tA = svc8.AddTask("Lắp tủ bếp", pA.Id, "Bếp", admin8.Id,
    dToday8, null, Priority.Thuong, Stage.LapDatGo, "", null, new[] { "Đo", "Lắp" });
ExpectRule("V2 nghiệm thu: việc chưa Chờ nghiệm thu thì không ghi nhận được",
    () => svc8.RecordAcceptance(tA.Id, "Anh Tuấn", "0901234567"));
svc8.ForceStatus(tA.Id, WorkTaskStatus.ChoNghiemThu);
svc8.CurrentUser = tho8;
ExpectRule("V2 nghiệm thu: thợ không được ghi nhận khách xác nhận",
    () => svc8.RecordAcceptance(tA.Id, "Anh Tuấn", "0901234567"));
svc8.CurrentUser = admin8;
var acc = svc8.RecordAcceptance(tA.Id, "Anh Tuấn", "0901234567");
Check("V2 nghiệm thu: ghi nhận khách xác nhận — đúng tên/SĐT, 1 việc 1 biên bản",
    acc.CustomerName == "Anh Tuấn" && acc.CustomerPhone == "0901234567" &&
    svc8.GetAcceptance(tA.Id)!.Id == acc.Id);
var acc2 = svc8.RecordAcceptance(tA.Id, "Anh Tuấn", "0907654321");
Check("V2 nghiệm thu: ghi lại thì cập nhật bản cũ (cùng Id, SĐT mới)",
    acc2.Id == acc.Id && acc2.CustomerPhone == "0907654321");

// PDF báo giá / biên bản / hợp đồng + Excel báo giá.
var qPdf = QuotePdfWriter.Build(q, q8.ListGroups(q.Id), q8.ListItems(q.Id), q8.ComputeTotals(q.Id), svc8.Settings, DateTime.Now);
var qPdfText = System.Text.Encoding.ASCII.GetString(qPdf);
Check("V2 PDF báo giá: bắt đầu %PDF-, có tiêu đề BAO GIA + dòng TONG CONG 19.800.000",
    qPdfText.StartsWith("%PDF-") && qPdfText.Contains("BAO GIA") &&
    qPdfText.Contains("TONG CONG:") && qPdfText.Contains("19.800.000"));
var taskA = svc8.GetTask(tA.Id)!;
var accPdf = AcceptancePdfWriter.Build(pA, taskA, svc8.ListChecklist(tA.Id), new List<Photo>(), acc2, "Quản lý", DateTime.Now);
var accPdfText = System.Text.Encoding.ASCII.GetString(accPdf);
Check("V2 PDF biên bản nghiệm thu: bắt đầu %PDF-, có tiêu đề + tên khách đã bỏ dấu",
    accPdfText.StartsWith("%PDF-") && accPdfText.Contains("BIEN BAN NGHIEM THU") && accPdfText.Contains("Anh Tuan"));
var cPdf = ContractPdfWriter.Build(contract, q, c8.ListInstallments(contract.Id), svc8.Settings, DateTime.Now);
var cPdfText = System.Text.Encoding.ASCII.GetString(cPdf);
Check("V2 PDF hợp đồng: bắt đầu %PDF-, có tiêu đề HOP DONG",
    cPdfText.StartsWith("%PDF-") && cPdfText.Contains("HOP DONG"));
Check("V2 PDF hợp đồng (F2): số đợt đúng 1-based — có 'Dot 1:' và 'Dot 2:', KHÔNG có 'Dot 3:'",
    cPdfText.Contains("Dot 1:") && cPdfText.Contains("Dot 2:") && !cPdfText.Contains("Dot 3:"));
var qExcel = QuoteExcelWriter.Build(q, q8.ListGroups(q.Id), q8.ListItems(q.Id), q8.ComputeTotals(q.Id), svc8.Settings);
bool excelHasTotal = false, excelHasLabel = false;
using (var wb = new XLWorkbook(new MemoryStream(qExcel)))
{
    foreach (var cell in wb.Worksheets.SelectMany(ws => ws.CellsUsed()))
    {
        if (cell.Value.IsNumber && cell.GetDouble() == 19_800_000) excelHasTotal = true;
        if (cell.Value.IsText && cell.GetString().Contains("TỔNG CỘNG")) excelHasLabel = true;
    }
}
Check("V2 Excel báo giá: đọc lại bằng ClosedXML — có ô tổng cộng 19.800.000 + nhãn TỔNG CỘNG",
    excelHasTotal && excelHasLabel);

// V2 Web live (cổng 18085): endpoint mới + 403 với thợ + 503 khi chưa khởi tạo service.
Console.WriteLine("--- V2 Web live ---");
var webRoot8 = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "TaskTrackerPro.Web", "wwwroot"));
if (!Directory.Exists(webRoot8))
{
    Console.WriteLine("SKIP  V2 Web live — không tìm thấy wwwroot tại " + webRoot8);
}
else
{
    using var web8 = new WebApi(svc8, photos8, webRoot8, null, inv8, q8, bom8, c8, g8);
    web8.Start("http://localhost:18085/");
    using var http8 = new HttpClient();
    var quotesJson = await http8.GetStringAsync($"http://localhost:18085/api/quotes?userId={admin8.Id}");
    using var quotesDoc = System.Text.Json.JsonDocument.Parse(quotesJson);
    Check("V2 Web: /api/quotes — 7 báo giá, có BG-000001",
        quotesDoc.RootElement.GetProperty("total").GetInt32() == 7 &&
        quotesDoc.RootElement.GetProperty("items").EnumerateArray().Any(i => i.GetProperty("code").GetString() == "BG-000001"));
    var qDetailJson = await http8.GetStringAsync($"http://localhost:18085/api/quotes/{q.Id}?userId={admin8.Id}");
    using var qDetailDoc = System.Text.Json.JsonDocument.Parse(qDetailJson);
    Check("V2 Web: /api/quotes/{id} — chi tiết BG-000001, tổng cộng 19.800.000",
        qDetailDoc.RootElement.GetProperty("quote").GetProperty("code").GetString() == "BG-000001" &&
        qDetailDoc.RootElement.GetProperty("totals").GetProperty("grandTotal").GetInt64() == 19_800_000);
    var qPdfBytes = await http8.GetByteArrayAsync($"http://localhost:18085/api/quotes/{q.Id}/pdf?userId={admin8.Id}");
    Check("V2 Web: /api/quotes/{id}/pdf — trả file PDF",
        qPdfBytes.Length > 100 && qPdfBytes[0] == (byte)'%' && qPdfBytes[1] == (byte)'P');
    var bomJson = await http8.GetStringAsync($"http://localhost:18085/api/quotes/{q.Id}/bom?userId={admin8.Id}");
    using var bomDoc = System.Text.Json.JsonDocument.Parse(bomJson);
    Check("V2 Web: /api/quotes/{id}/bom — 3 dòng BOM, nhu cầu mua có sơn thiếu 6,4 lít",
        bomDoc.RootElement.GetProperty("lines").EnumerateArray().Count() == 3 &&
        bomDoc.RootElement.GetProperty("needs").EnumerateArray().Any(n =>
            n.GetProperty("name").GetString() == "Sơn PU" && Math.Abs(n.GetProperty("shortfall").GetDouble() - 6.4) < 0.001));
    var contractsJson = await http8.GetStringAsync($"http://localhost:18085/api/contracts?userId={admin8.Id}");
    using var contractsDoc = System.Text.Json.JsonDocument.Parse(contractsJson);
    Check("V2 Web: /api/contracts — 3 hợp đồng", contractsDoc.RootElement.EnumerateArray().Count() == 3);
    var cDetailJson = await http8.GetStringAsync($"http://localhost:18085/api/contracts/{contract.Id}?userId={admin8.Id}");
    using var cDetailDoc = System.Text.Json.JsonDocument.Parse(cDetailJson);
    Check("V2 Web: /api/contracts/{id} — HD-000001, 2 đợt thanh toán",
        cDetailDoc.RootElement.GetProperty("code").GetString() == "HD-000001" &&
        cDetailDoc.RootElement.GetProperty("installments").EnumerateArray().Count() == 2);
    var cPdfBytes = await http8.GetByteArrayAsync($"http://localhost:18085/api/contracts/{contract.Id}/pdf?userId={admin8.Id}");
    Check("V2 Web: /api/contracts/{id}/pdf — trả file PDF",
        cPdfBytes.Length > 100 && cPdfBytes[0] == (byte)'%' && cPdfBytes[1] == (byte)'P');
    var dealsJson = await http8.GetStringAsync($"http://localhost:18085/api/deals?userId={admin8.Id}");
    using var dealsDoc = System.Text.Json.JsonDocument.Parse(dealsJson);
    Check("V2 Web: /api/deals — thương vụ của BG-000001 đang ở Bàn giao (stageId 4)",
        dealsDoc.RootElement.EnumerateArray().Any(d =>
            d.GetProperty("id").GetInt64() == q.DealId && d.GetProperty("stageId").GetInt32() == 4));
    var ganttJson = await http8.GetStringAsync($"http://localhost:18085/api/gantt?projectId={created.Project.Id}&userId={admin8.Id}");
    using var ganttDoc = System.Text.Json.JsonDocument.Parse(ganttJson);
    Check("V2 Web: /api/gantt — đã chốt baseline, 2 việc",
        ganttDoc.RootElement.GetProperty("hasBaseline").GetBoolean() &&
        ganttDoc.RootElement.GetProperty("rows").EnumerateArray().Count() == 2);
    var accPdfBytes = await http8.GetByteArrayAsync($"http://localhost:18085/api/tasks/{tA.Id}/acceptance.pdf?userId={admin8.Id}");
    Check("V2 Web: /api/tasks/{id}/acceptance.pdf — trả file PDF biên bản",
        accPdfBytes.Length > 100 && accPdfBytes[0] == (byte)'%' && accPdfBytes[1] == (byte)'P');
    using var forbiddenResp = await http8.GetAsync($"http://localhost:18085/api/quotes?userId={tho8.Id}");
    Check("V2 Web: thợ gọi /api/quotes thì 403", (int)forbiddenResp.StatusCode == 403);
    using var webNoV2 = new WebApi(svc8, photos8, webRoot8, null, inv8);
    webNoV2.Start("http://localhost:18086/");
    using var resp503b = await http8.GetAsync("http://localhost:18086/api/quotes");
    var text503b = await resp503b.Content.ReadAsStringAsync();
    Check("V2 Web: service V2 chưa khởi tạo → 503 tiếng Việt",
        (int)resp503b.StatusCode == 503 && text503b.Contains("error"));
}

// V2 rollback: cố tình gây lỗi giữa chừng (trùng mã việc) khi tạo dự án từ báo giá.
var qRb = q8.CreateQuote("Anh Rollback", "0967890123", "78 Hoàng Hoa Thám", "Nhà anh Rollback");
var gRb = q8.AddGroup(qRb.Id, "Lắp đặt", TemplateStep.LapDat);
q8.AddItem(qRb.Id, gRb.Id, "Tủ giày", 1, "cái", 3_000_000, QuoteItemType.VatLieu);
q8.SendQuote(qRb.Id);
q8.MarkApproved(qRb.Id);
// Gây trùng mã: chèn 2 việc bằng SQL sao cho mã tiếp theo (theo dòng cuối theo Id)
// trùng với mã đã có — lần tạo việc đầu tiên trong transaction sẽ vi phạm UNIQUE.
var lastCode = svc8.ListTasks(new TaskFilter { PageSize = 1000 }).Items.Max(t => t.Code)!;
var lastNum = int.Parse(lastCode[3..]);
using (var cmd = db8.Conn.CreateCommand())
{
    cmd.CommandText = """
        INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc)
        SELECT $c, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc FROM Tasks WHERE Code=$src;
        """;
    cmd.Parameters.AddWithValue("$c", $"TT-{lastNum + 2:D6}");
    cmd.Parameters.AddWithValue("$src", lastCode);
    cmd.ExecuteNonQuery();
}
using (var cmd = db8.Conn.CreateCommand())
{
    cmd.CommandText = """
        INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc)
        SELECT $c, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc FROM Tasks WHERE Code=$src;
        """;
    cmd.Parameters.AddWithValue("$c", $"TT-{lastNum + 1:D6}");
    cmd.Parameters.AddWithValue("$src", lastCode);
    cmd.ExecuteNonQuery();
}
var projCountBefore = svc8.ListProjects().Count;
var taskCountBefore = svc8.ListTasks(new TaskFilter { PageSize = 1000 }).Total;
var slipCountBefore = inv8.ListSlips(SlipFilter.Default).Count;
try
{
    q8.CreateProjectFromQuote(qRb.Id);
    Check("V2 rollback: tạo dự án lỗi giữa chừng thì phải ném lỗi", false);
}
catch (Exception ex)
{
    Check("V2 rollback: lỗi giữa chừng (trùng mã việc UNIQUE) được ném ra",
        ex.GetType().Name == "SqliteException");
}
Check("V2 rollback: không có dự án/việc/phiếu nào được tạo thêm, báo giá vẫn chưa gắn dự án",
    svc8.ListProjects().Count == projCountBefore &&
    svc8.ListTasks(new TaskFilter { PageSize = 1000 }).Total == taskCountBefore &&
    inv8.ListSlips(SlipFilter.Default).Count == slipCountBefore &&
    q8.GetQuote(qRb.Id)!.ProjectId is null);

AppPaths.BaseDir = oldBase;

Console.WriteLine(failures == 0 ? "\nSMOKE TEST: TẤT CẢ PASS" : $"\nSMOKE TEST: {failures} FAIL");
return failures == 0 ? 0 : 1;
