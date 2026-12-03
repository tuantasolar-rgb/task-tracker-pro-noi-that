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

Console.WriteLine(failures == 0 ? "\nSMOKE TEST: TẤT CẢ PASS" : $"\nSMOKE TEST: {failures} FAIL");
return failures == 0 ? 0 : 1;
