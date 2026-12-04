// Probe ĐỘC LẬP V1.1 của Đội Kiểm thử — KHÔNG dùng lại code test của Đội Code.
// Chỉ dùng API public của TaskTrackerPro.Core + SQL trực tiếp, DB tạm riêng.
// Kiểm: số lượng đợt mẫu, ngày tương đối, nhiễm, lũy đẳng, tiền tố, migrate DB cũ, sao lưu có mẫu.
using TaskTrackerPro.Core;
using Microsoft.Data.Sqlite;

int failures = 0, passes = 0;
void Check(string name, bool ok, string extra = "")
{
    Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (extra != "" ? " — " + extra : ""));
    if (ok) passes++; else failures++;
}
void ExpectRule(string name, Action a)
{
    try { a(); Check(name + " (phải chặn bằng RuleException)", false, "KHÔNG chặn, chạy qua được"); }
    catch (RuleException ex) { Console.WriteLine($"PASS  {name} (đã chặn: {ex.Message.Split('\n')[0]})"); passes++; }
    catch (Exception ex) { Check(name + " (phải chặn bằng RuleException)", false, $"ném loại khác: {ex.GetType().Name}: {ex.Message}"); }
}
static string StubPng(string directory, string fileName, string label)
{
    Directory.CreateDirectory(directory);
    File.WriteAllBytes(Path.Combine(directory, fileName),
        Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));
    return "mau/" + fileName;
}
long SqlCount(SqliteConnection c, string sql, long batchId)
{
    using var cmd = c.CreateCommand();
    cmd.CommandText = sql;
    cmd.Parameters.AddWithValue("$b", batchId);
    return (long)cmd.ExecuteScalar()!;
}

// ================= DB1: đợt mẫu chính =================
var tmp = Path.Combine(Path.GetTempPath(), "ttpro-qa-v3-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp; AppPaths.Ensure();
using var db = new AppDb(AppPaths.DbPath);
var admin = new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc = new TaskService(db, admin);
var thoAn = svc.AddUser("Thợ An", Role.Tho);
var today = DateOnly.FromDateTime(DateTime.Now);
// Dữ liệu thật có sẵn TRƯỚC khi tạo mẫu (để kiểm tra "thật còn nguyên" sau xóa).
var realPj = svc.AddProject("Chung cư Thật", "Anh Tuấn", "123 Nguyễn Trãi", today, null, "Quản lý");
var realT1 = svc.AddTask("Lắp tủ bếp dưới (thật)", realPj.Id, "Bếp", thoAn.Id, today.AddDays(-1), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
var realT2 = svc.AddTask("Sơn lót (thật)", realPj.Id, "Phòng ngủ", thoAn.Id, today, null, Priority.Thuong, Stage.HoanThien, "", null, null);
var photos = new PhotoService(svc);
var samples = new SampleDataService(db, svc, photos, StubPng);

// --- R1: không tự seed ---
Check("V1 R1: DB mới không có đợt mẫu nào", samples.GetActiveBatch() is null && samples.ListBatches().Count == 0);
Check("V1 R1: DB mới không có việc mẫu nào",
    svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 }).Item2 == 0);

// --- Tạo đợt ---
var batch = samples.CreateBatch(admin);
Check("V2 mã đợt MAU-YYYYMMDD-01", batch.Code == $"MAU-{today:yyyyMMdd}-01", "mã thật: " + batch.Code);
Check("V2 đợt đang bật + RootCount 18",
    samples.GetActiveBatch()?.Id == batch.Id && batch.Status == SampleBatchStatus.Active && batch.RootCount == 18);

// --- Số lượng ---
var (st, stTotal) = svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 });
var nMoi = st.Count(t => t.Status == WorkTaskStatus.Moi);
var nLam = st.Count(t => t.Status == WorkTaskStatus.DangLam);
var nCho = st.Count(t => t.Status == WorkTaskStatus.ChoNghiemThu);
var nXong = st.Count(t => t.Status == WorkTaskStatus.HoanThanh);
var nHuy = st.Count(t => t.Status == WorkTaskStatus.Huy);
Check("V3 12 việc mẫu, trạng thái Mới 2 · Đang làm 4 · Chờ nghiệm thu 2 · Hoàn thành 3 · Hủy 1",
    stTotal == 12 && nMoi == 2 && nLam == 4 && nCho == 2 && nXong == 3 && nHuy == 1,
    $"thật: tổng {stTotal}, Mới {nMoi}, Đang làm {nLam}, Chờ NT {nCho}, Hoàn thành {nXong}, Hủy {nHuy}");
var open = st.Where(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)).ToList();
Check("V4 nhóm nhắc việc: quá hạn 2 · hôm nay 2 · sắp tới (+1..3) 3 · xa (+7) 1 · xong 3 · hủy 1",
    open.Count(t => t.DueDate < today) == 2 && open.Count(t => t.DueDate == today) == 2 &&
    open.Count(t => t.DueDate >= today.AddDays(1) && t.DueDate <= today.AddDays(3)) == 3 &&
    open.Count(t => t.DueDate == today.AddDays(7)) == 1 && nXong == 3 && nHuy == 1);
var sProjects = svc.ListProjects().Where(p => p.IsSample).ToList();
Check("V3 2 dự án mẫu, tên [MẪU], mã DA-",
    sProjects.Count == 2 && sProjects.All(p => p.Name.StartsWith("[MẪU] ")) && sProjects.All(p => p.Code.StartsWith("DA-")));
var allCl = st.SelectMany(t => svc.ListChecklist(t.Id)).ToList();
Check("V5 checklist 36 dòng, mọi dòng mang SampleBatchId",
    allCl.Count == 36 && allCl.All(c => c.SampleBatchId == batch.Id), $"thật: {allCl.Count} dòng");
var allPh = st.SelectMany(t => svc.ListPhotos(t.Id)).ToList();
Check("V5 9 ảnh mẫu (Trước 3 · Trong 3 · Sau 3), file tồn tại trên đĩa",
    allPh.Count == 9 && allPh.Count(p => p.Kind == PhotoKind.Truoc) == 3 &&
    allPh.Count(p => p.Kind == PhotoKind.Trong) == 3 && allPh.Count(p => p.Kind == PhotoKind.Sau) == 3 &&
    allPh.All(p => p.SampleBatchId == batch.Id && photos.Exists(p)),
    $"thật: {allPh.Count} ảnh, file tồn tại: {allPh.Count(p => photos.Exists(p))}/9");
var allMt = st.SelectMany(t => svc.ListMaterials(t.Id)).ToList();
Check("V5 4 vật tư mẫu (Đề xuất 2 · Đã duyệt 1 · Thiếu 1, gạch men thiếu 20 m²)",
    allMt.Count == 4 && allMt.Count(m => m.Status == MaterialStatus.DeXuat) == 2 &&
    allMt.Count(m => m.Status == MaterialStatus.DaDuyet) == 1 && allMt.Count(m => m.Status == MaterialStatus.Thieu) == 1 &&
    allMt.Any(m => m.Name == "[MẪU] Gạch men 60×60 — thiếu 20 m²" && m.Quantity == 20 && m.Unit == "m²"));
var allAp = st.SelectMany(t => svc.ListApprovals(t.Id)).ToList();
Check("V5a nghiệm thu 4 dòng theo THIẾT KẾ V1.1-3 (Duyệt 3 · Trả lại 1, lý do 'mặt đá bếp chưa phẳng')",
    allAp.Count == 4 && allAp.Count(a => a.Approved) == 3 && allAp.Count(a => !a.Approved) == 1 &&
    allAp.Any(a => !a.Approved && a.Reason == "mặt đá bếp chưa phẳng"),
    $"thật: {allAp.Count} dòng (Duyệt {allAp.Count(a => a.Approved)}, Trả lại {allAp.Count(a => !a.Approved)})");
// ĐÍNH CHÍNH CỦA GIÁM ĐỐC (18:41, xác nhận lại 18:52 — đã đối chiếu code trực tiếp):
// số đúng là 4 dòng nghiệm thu (3 Duyệt + 1 Trả lại). Lệnh giao đầu ghi 5 dòng là sai
// (dòng thứ 5 là 1 Duyệt gắn trên việc vẫn Chờ nghiệm thu — mâu thuẫn trạng thái);
// thiết kế V1.1-3 ghi "4 dòng con" từ đầu đã đúng, không cần sửa.
Check("V5b nghiệm thu 4 dòng theo ĐÍNH CHÍNH CỦA GIÁM ĐỐC (3 Duyệt + 1 Trả lại)",
    allAp.Count == 4 && allAp.Count(a => a.Approved) == 3,
    $"thật: {allAp.Count} dòng (Duyệt {allAp.Count(a => a.Approved)})");
Check("V6 mọi dòng mẫu mang đúng SampleBatchId (SQL trực tiếp, 6 bảng)",
    SqlCount(db.Conn, "SELECT COUNT(*) FROM Projects WHERE SampleBatchId = $b;", batch.Id) == 2 &&
    SqlCount(db.Conn, "SELECT COUNT(*) FROM Tasks WHERE SampleBatchId = $b;", batch.Id) == 12 &&
    SqlCount(db.Conn, "SELECT COUNT(*) FROM ChecklistItems WHERE SampleBatchId = $b;", batch.Id) == 36 &&
    SqlCount(db.Conn, "SELECT COUNT(*) FROM Photos WHERE SampleBatchId = $b;", batch.Id) == 9 &&
    SqlCount(db.Conn, "SELECT COUNT(*) FROM MaterialRequests WHERE SampleBatchId = $b;", batch.Id) == 4 &&
    SqlCount(db.Conn, "SELECT COUNT(*) FROM Approvals WHERE SampleBatchId = $b;", batch.Id) == allAp.Count,
    $"tổng dòng mẫu: {2 + 12 + 36 + 9 + 4 + allAp.Count} (kỳ vọng 67 nếu nghiệm thu 4 dòng)");
Check("V6 mọi tiêu đề việc mẫu + tên dự án mẫu đều có tiền tố [MẪU]",
    st.All(t => t.Title.StartsWith("[MẪU] ")) && sProjects.All(p => p.Name.StartsWith("[MẪU] ")));
var (over, tod, soon) = svc.TodayFor(admin.Id);
// LƯU Ý (sửa probe, không phải lỗi app): việc Chờ nghiệm thu KHÔNG nằm trong nhóm Hôm nay —
// theo F6 (vòng 1) chúng luôn vào nhóm "Chờ nghiệm thu" riêng (Upcoming của TodayFor),
// dù hạn là hôm nay. Việc mẫu Chờ nghiệm thu hạn hôm nay (defs[6]) phải ở Upcoming, không ở Today.
// Đúng: Quá hạn 2 mẫu · Hôm nay 1 mẫu (defs[2]) · Sắp tới 5 mẫu (defs[3,4,5] + 2 Chờ NT).
Check("V6 TodayFor xếp việc mẫu đúng nhóm (quá hạn 2 · hôm nay 1 · sắp tới 5 gồm 2 chờ NT)",
    over.Count(t => t.IsSample) == 2 && tod.Count(t => t.IsSample) == 1 &&
    soon.Count(t => t.IsSample) == 5 && soon.Count(t => t.IsSample && t.Status == WorkTaskStatus.ChoNghiemThu) == 2,
    $"quá hạn mẫu {over.Count(t => t.IsSample)}, hôm nay mẫu {tod.Count(t => t.IsSample)}, sắp tới mẫu {soon.Count(t => t.IsSample)}");

// --- Chặn tạo/xóa sai quyền + tạo trùng ---
ExpectRule("V7 tạo lại khi đang bật thì bị chặn", () => samples.CreateBatch(admin));
ExpectRule("V7 Thợ không được tạo dữ liệu mẫu", () => samples.CreateBatch(thoAn));
ExpectRule("V7 Thợ không được xóa dữ liệu mẫu", () => samples.DeleteBatch(thoAn, batch.Id));

// --- Tiền tố không nhân đôi khi sửa ---
var moiSample = st.First(t => t.Status == WorkTaskStatus.Moi);
svc.UpdateTask(moiSample.Id, "[MẪU] Đi dây điện âm tường phòng khách", "Phòng khách", admin.Id, moiSample.DueDate, moiSample.StartDate, Priority.Thuong, moiSample.Stage, "", null);
Check("V9 sửa việc mẫu đã có tiền tố thì không nhân đôi [MẪU]",
    svc.GetTask(moiSample.Id)!.Title == "[MẪU] Đi dây điện âm tường phòng khách", "thật: " + svc.GetTask(moiSample.Id)!.Title);
svc.UpdateTask(moiSample.Id, "Đi dây điện âm tường phòng khách", "Phòng khách", admin.Id, moiSample.DueDate, moiSample.StartDate, Priority.Thuong, moiSample.Stage, "", null);
Check("V9 sửa việc mẫu gỡ tiền tố thì hệ thống thêm lại",
    svc.GetTask(moiSample.Id)!.Title.StartsWith("[MẪU] "));

// --- Sao lưu khi có mẫu (V1.1-8 S6) ---
var backupPath = svc.BackupNow();
using (var bakDb = new AppDb(backupPath))
{
    var bakSvc = new TaskService(bakDb, admin);
    var bakSamples = new SampleDataService(bakDb, bakSvc, new PhotoService(bakSvc), StubPng);
    var bakBatch = bakSamples.GetActiveBatch();
    var (_, bakSampleTotal) = bakSvc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 });
    var (_, bakRealTotal) = bakSvc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlyReal, PageSize = 1000 });
    Check("V10 bản sao lưu chứa đủ mẫu (đợt đang bật + 12 việc mẫu + dữ liệu thật)",
        bakBatch is not null && bakBatch.Code == batch.Code && bakBatch.Status == SampleBatchStatus.Active &&
        bakSampleTotal == 12 && bakRealTotal == 2,
        $"bản sao lưu: đợt {(bakBatch?.Code ?? "null")}, mẫu {bakSampleTotal}, thật {bakRealTotal}");
}
// Mô phỏng khôi phục: copy bản sao lưu thành DB mới, mở lại, đợt mẫu về đúng trạng thái lúc sao lưu.
var restoreDir = Path.Combine(Path.GetTempPath(), "ttpro-qa-v3-restore-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = restoreDir; AppPaths.Ensure();
File.Copy(backupPath, AppPaths.DbPath, overwrite: true);
using (var resDb = new AppDb(AppPaths.DbPath))
{
    var resSvc = new TaskService(resDb, admin);
    var resSamples = new SampleDataService(resDb, resSvc, new PhotoService(resSvc), StubPng);
    var resBatch = resSamples.GetActiveBatch();
    var (_, resSampleTotal) = resSvc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 });
    Check("V10 khôi phục từ bản sao lưu: đợt mẫu về đúng trạng thái (đang bật, 12 việc)",
        resBatch is not null && resBatch.Code == batch.Code && resSampleTotal == 12);
}
AppPaths.BaseDir = tmp; // quay lại DB1

// --- Xóa đợt: file ảnh mẫu đã mất tay trước vẫn xóa được (lũy đẳng file) ---
var mauDir = Path.Combine(AppPaths.PhotoDir, "mau");
var firstPhotoFile = Path.Combine(mauDir, "mau_truoc_01.png");
if (File.Exists(firstPhotoFile)) File.Delete(firstPhotoFile);
var deleted = samples.DeleteBatch(admin, batch.Id);
Check("V11 xóa đợt khi 1 file ảnh mẫu đã mất tay trước vẫn xong, đúng 67 dòng",
    deleted == 67, $"thật: {deleted} dòng");
Check("V11 sau xóa không còn dòng mẫu nào, dữ liệu thật còn nguyên (2 việc)",
    svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 }).Item2 == 0 &&
    svc.ListProjects().All(p => !p.IsSample) &&
    svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlyReal, PageSize = 1000 }).Item2 == 2);
Check("V11 các file ảnh mẫu còn lại đã bị xóa khỏi đĩa",
    !Directory.Exists(mauDir) || Directory.GetFiles(mauDir).Length == 0,
    Directory.Exists(mauDir) ? $"còn {Directory.GetFiles(mauDir).Length} file" : "thư mục mau đã sạch");
var header = samples.GetBatch(batch.Id)!;
Check("V11 header đợt giữ lại làm audit (Đã xóa + ngày xóa + 67 dòng)",
    header.Status == SampleBatchStatus.Deleted && header.DeletedAtUtc is not null && header.DeletedCount == 67);
Check("V12 xóa lại lũy đẳng không lỗi, trả 0", samples.DeleteBatch(admin, batch.Id) == 0);
var batch2 = samples.CreateBatch(admin);
Check("V13 tạo lại sau xóa được, mã đợt mới MAU-YYYYMMDD-02",
    batch2.Code == $"MAU-{today:yyyyMMdd}-02" && batch2.Id != batch.Id);

// ================= DB2: kiểm tra nhiễm (4 biến thể) =================
var tmp2 = Path.Combine(Path.GetTempPath(), "ttpro-qa-v3b-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp2; AppPaths.Ensure();
using var db2 = new AppDb(AppPaths.DbPath);
var admin2 = new TaskService(db2, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc2 = new TaskService(db2, admin2);
var photos2 = new PhotoService(svc2);
var samples2 = new SampleDataService(db2, svc2, photos2, StubPng);
var b2 = samples2.CreateBatch(admin2);
var (st2, _) = svc2.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 });
var sampleTask2 = st2.First(t => t.Status == WorkTaskStatus.ChoNghiemThu);
var sampleProj2 = svc2.ListProjects().First(p => p.IsSample);
// (a) vật tư thật trên việc mẫu
svc2.CurrentUser = admin2;
var realMat = svc2.ReportMaterial(sampleTask2.Id, "Vật tư thật test", 3, "cái", false);
Check("V8a nhiễm: vật tư thật trên việc mẫu bị phát hiện",
    samples2.CheckContamination(b2.Id).Any(x => x.Contains("vật tư thật")));
ExpectRule("V8a xóa đợt khi còn vật tư thật thì bị chặn", () => samples2.DeleteBatch(admin2, b2.Id));
using (var c = db2.Conn.CreateCommand()) { c.CommandText = $"DELETE FROM MaterialRequests WHERE Id = {realMat.Id};"; c.ExecuteNonQuery(); }
Check("V8a gỡ vật tư thật xong thì sạch", samples2.CheckContamination(b2.Id).Count == 0);
// (b) checklist thật trên việc mẫu
var realCl = svc2.AddChecklistStep(sampleTask2.Id, "Bước thật test");
Check("V8b nhiễm: checklist thật trên việc mẫu bị phát hiện",
    samples2.CheckContamination(b2.Id).Any(x => x.Contains("checklist thật")));
ExpectRule("V8b xóa đợt khi còn checklist thật thì bị chặn", () => samples2.DeleteBatch(admin2, b2.Id));
using (var c = db2.Conn.CreateCommand()) { c.CommandText = $"DELETE FROM ChecklistItems WHERE Id = {realCl.Id};"; c.ExecuteNonQuery(); }
Check("V8b gỡ checklist thật xong thì sạch", samples2.CheckContamination(b2.Id).Count == 0);
// (c) nghiệm thu thật trên việc mẫu (duyệt thật việc mẫu đang chờ NT)
svc2.DecideApproval(sampleTask2.Id, true, "duyệt thật test");
Check("V8c nhiễm: nghiệm thu thật trên việc mẫu bị phát hiện",
    samples2.CheckContamination(b2.Id).Any(x => x.Contains("nghiệm thu thật")));
ExpectRule("V8c xóa đợt khi còn nghiệm thu thật thì bị chặn", () => samples2.DeleteBatch(admin2, b2.Id));
using (var c = db2.Conn.CreateCommand()) { c.CommandText = "DELETE FROM Approvals WHERE TaskId = $t AND SampleBatchId IS NULL;"; c.Parameters.AddWithValue("$t", sampleTask2.Id); c.ExecuteNonQuery(); }
Check("V8c gỡ nghiệm thu thật xong thì sạch", samples2.CheckContamination(b2.Id).Count == 0);
// (d) việc thật trong dự án mẫu
using (var c = db2.Conn.CreateCommand())
{
    c.CommandText = "INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, Priority, Status, DueDate, CreatedAtUtc, UpdatedAtUtc, SampleBatchId) VALUES ('TT-999901', 'Việc thật trong dự án mẫu', '', $p, 'Phòng khách', 1, 1, 1, 1, 0, '2026-12-10', '2026-12-04T00:00:00Z', '2026-12-04T00:00:00Z', NULL);";
    c.Parameters.AddWithValue("$p", sampleProj2.Id);
    c.ExecuteNonQuery();
}
Check("V8d nhiễm: việc thật trong dự án mẫu bị phát hiện",
    samples2.CheckContamination(b2.Id).Count == 1);
ExpectRule("V8d xóa đợt khi còn việc thật trong dự án mẫu thì bị chặn", () => samples2.DeleteBatch(admin2, b2.Id));
using (var c = db2.Conn.CreateCommand()) { c.CommandText = "DELETE FROM Tasks WHERE Code = 'TT-999901';"; c.ExecuteNonQuery(); }
Check("V8d gỡ việc thật xong thì xóa đợt được", samples2.DeleteBatch(admin2, b2.Id) == 67);

// ================= DB3: migrate DB thời V1 (không có cột SampleBatchId) =================
var tmp3 = Path.Combine(Path.GetTempPath(), "ttpro-qa-v3c-" + Guid.NewGuid().ToString("N")[..8]);
Directory.CreateDirectory(tmp3);
var oldDbPath = Path.Combine(tmp3, "tasktracker.db");
using (var raw = new SqliteConnection($"Data Source={oldDbPath}"))
{
    raw.Open();
    using var cmd = raw.CreateCommand();
    // Schema đúng thời V1: không có bảng SampleBatches, không có cột SampleBatchId.
    cmd.CommandText = """
        CREATE TABLE Users (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Role INTEGER NOT NULL DEFAULT 2, IsActive INTEGER NOT NULL DEFAULT 1);
        CREATE TABLE Projects (Id INTEGER PRIMARY KEY AUTOINCREMENT, Code TEXT NOT NULL UNIQUE, Name TEXT NOT NULL, Customer TEXT NOT NULL DEFAULT '', Address TEXT NOT NULL DEFAULT '', StartDate TEXT, EndDate TEXT, Manager TEXT NOT NULL DEFAULT '', Status TEXT NOT NULL DEFAULT 'Đang làm');
        CREATE TABLE Tasks (Id INTEGER PRIMARY KEY AUTOINCREMENT, Code TEXT NOT NULL UNIQUE, Title TEXT NOT NULL, Description TEXT NOT NULL DEFAULT '', ProjectId INTEGER NOT NULL REFERENCES Projects(Id), Location TEXT NOT NULL, Stage INTEGER NOT NULL DEFAULT 1, AssignerId INTEGER NOT NULL REFERENCES Users(Id), AssigneeId INTEGER NOT NULL REFERENCES Users(Id), SupporterId INTEGER REFERENCES Users(Id), Priority INTEGER NOT NULL DEFAULT 1, Status INTEGER NOT NULL DEFAULT 0, StartDate TEXT, DueDate TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL, UpdatedAtUtc TEXT NOT NULL, CompletedAtUtc TEXT);
        CREATE TABLE ChecklistItems (Id INTEGER PRIMARY KEY AUTOINCREMENT, TaskId INTEGER NOT NULL REFERENCES Tasks(Id), Title TEXT NOT NULL, [Order] INTEGER NOT NULL DEFAULT 0, IsDone INTEGER NOT NULL DEFAULT 0, DoneAtUtc TEXT, DoneById INTEGER REFERENCES Users(Id));
        CREATE TABLE Photos (Id INTEGER PRIMARY KEY AUTOINCREMENT, TaskId INTEGER NOT NULL REFERENCES Tasks(Id), RelativePath TEXT NOT NULL, ThumbnailPath TEXT NOT NULL DEFAULT '', Kind INTEGER NOT NULL, TakenAtUtc TEXT NOT NULL, TakenById INTEGER NOT NULL REFERENCES Users(Id), Note TEXT NOT NULL DEFAULT '', FileSizeBytes INTEGER NOT NULL DEFAULT 0);
        CREATE TABLE MaterialRequests (Id INTEGER PRIMARY KEY AUTOINCREMENT, TaskId INTEGER NOT NULL REFERENCES Tasks(Id), Name TEXT NOT NULL, Quantity REAL NOT NULL DEFAULT 1, Unit TEXT NOT NULL DEFAULT '', Status INTEGER NOT NULL DEFAULT 0, RequestedById INTEGER NOT NULL REFERENCES Users(Id), RequestedAtUtc TEXT NOT NULL);
        CREATE TABLE Approvals (Id INTEGER PRIMARY KEY AUTOINCREMENT, TaskId INTEGER NOT NULL REFERENCES Tasks(Id), ApproverId INTEGER NOT NULL REFERENCES Users(Id), Approved INTEGER NOT NULL, Reason TEXT NOT NULL DEFAULT '', DecidedAtUtc TEXT NOT NULL);
        CREATE TABLE AuditLog (Id INTEGER PRIMARY KEY AUTOINCREMENT, TaskId INTEGER, UserId INTEGER NOT NULL REFERENCES Users(Id), Action TEXT NOT NULL, Detail TEXT NOT NULL DEFAULT '', AtUtc TEXT NOT NULL);
        CREATE TABLE Settings (Key TEXT PRIMARY KEY, Value TEXT NOT NULL DEFAULT '');
        INSERT INTO Users (Name, Role, IsActive) VALUES ('Quản lý', 0, 1);
        INSERT INTO Projects (Code, Name, Customer, Address, Manager, Status) VALUES ('DA-000001', 'Chung cư Cũ', 'Anh Cũ', 'Số 1', 'Quản lý', 'Đang làm');
        INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, Priority, Status, DueDate, CreatedAtUtc, UpdatedAtUtc) VALUES ('TT-000001', 'Việc thật cũ', '', 1, 'Bếp', 1, 1, 1, 1, 0, '2026-12-04', '2026-12-04T00:00:00Z', '2026-12-04T00:00:00Z');
        """;
    cmd.ExecuteNonQuery();
}
AppPaths.BaseDir = tmp3; AppPaths.Ensure();
using var db3 = new AppDb(oldDbPath);
bool hasCol(string table)
{
    using var info = db3.Conn.CreateCommand();
    info.CommandText = $"PRAGMA table_info({table});";
    using var r = info.ExecuteReader();
    while (r.Read()) if (r.GetString(1) == "SampleBatchId") return true;
    return false;
}
Check("V14 migrate DB V1: thêm cột SampleBatchId cho đủ 6 bảng + bảng SampleBatches",
    hasCol("Projects") && hasCol("Tasks") && hasCol("ChecklistItems") && hasCol("Photos") && hasCol("MaterialRequests") && hasCol("Approvals"));
var admin3 = new TaskService(db3, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc3 = new TaskService(db3, admin3);
Check("V14 migrate DB V1: dữ liệu thật cũ còn nguyên (1 dự án, 1 việc TT-000001)",
    svc3.ListProjects().Count == 1 && svc3.GetTask(1)?.Code == "TT-000001");
var samples3 = new SampleDataService(db3, svc3, new PhotoService(svc3), StubPng);
var b3 = samples3.CreateBatch(admin3);
var (_, s3Total) = svc3.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 });
Check("V14 migrate DB V1: tạo đợt mẫu được trên DB đã migrate (12 việc mẫu, mã -01)",
    s3Total == 12 && b3.Code == $"MAU-{today:yyyyMMdd}-01");

Console.WriteLine($"\nPROBE V1.1 ĐỘC LẬP: {passes} PASS, {failures} FAIL");
return failures == 0 ? 0 : 1;
