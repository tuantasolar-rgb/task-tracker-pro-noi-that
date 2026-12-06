// Smoke test end-to-end cho Task Tracker Pro V1 — chạy trên .NET 8 (Linux/Windows).
// Kiểm tra đúng code C# thật (TaskTrackerPro.Core), không phải bản mô phỏng.
// Mỗi check in PASS/FAIL; exit code 1 nếu có FAIL. Không cần giao diện Windows.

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

Console.WriteLine(failures == 0 ? "\nSMOKE TEST: TẤT CẢ PASS" : $"\nSMOKE TEST: {failures} FAIL");
return failures == 0 ? 0 : 1;
