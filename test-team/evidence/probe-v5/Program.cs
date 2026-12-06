// Probe độc lập v5 — Dashboard V1.2 (S7), Core + drill-down + PDF + nhánh 503 live.
// Kiểm chứng độc lập với probe của Đội Code (SmokeTest mục 15 + DashboardWebProbe):
//  - Số 6 biểu đồ đối chiếu TRỰC TIẾP từ dữ liệu mẫu V1.1 (không tin con số báo cáo).
//  - Quy tắc Giám đốc đã duyệt: khoảng ngày CHỈ áp cho BĐ3; BĐ3 số tuần = (To-From)/7+1 tối đa 8;
//    BĐ4 chờ tính theo UpdatedAtUtc.
//  - Nhánh chưa có dữ liệu mẫu: BĐ4 TooLong (> 3 ngày) — kích hoạt bằng cách lùi UpdatedAtUtc.
//  - Quyền xem + drill-down ở tầng Core (ListTasks CompletedFrom/To, VisibleToUserId).
//  - PDF: 6 mục + dòng BAN MAU.
//  - Live: /api/dashboard 503 khi chưa truyền DashboardService, 200 khi đã truyền.
using System.Net;
using System.Text.Json;
using TaskTrackerPro.Core;

var runDir = "/home/hatch/workspace/task-tracker-pro-noi-that/test-team/evidence/probe-v5-run";
var dbPath = runDir + "/probe-v5.db";
var photoRoot = runDir + "/photos";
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
var dash = new DashboardService(db, svc);
var today = DateOnly.FromDateTime(DateTime.UtcNow);

var batch = samples.CreateBatch(admin);
Check("V5-A0 tạo được đợt mẫu V1.1", batch.Id > 0 && samples.GetActiveBatch()?.Id == batch.Id);
var d = dash.GetDashboard(DashboardFilter.Default);

// ---------- A: 6 biểu đồ theo đợt mẫu ----------
var byStatus = d.ByStatus.ToDictionary(s => s.Status, s => s);
Check("V5-A1 BĐ1: Mới 2 · Đang làm 4 · Chờ NT 2 · Hoàn thành 3, mở 8",
    byStatus[WorkTaskStatus.Moi].Count == 2 && byStatus[WorkTaskStatus.DangLam].Count == 4 &&
    byStatus[WorkTaskStatus.ChoNghiemThu].Count == 2 && byStatus[WorkTaskStatus.HoanThanh].Count == 3 && d.OpenTotal == 8,
    $"Mới {byStatus[WorkTaskStatus.Moi].Count}, Đang làm {byStatus[WorkTaskStatus.DangLam].Count}, Chờ NT {byStatus[WorkTaskStatus.ChoNghiemThu].Count}, Hoàn thành {byStatus[WorkTaskStatus.HoanThanh].Count}, mở {d.OpenTotal}");
Check("V5-A1b BĐ1: đủ 4 dòng đúng thứ tự, % 18/36/18/27 (làm tròn, tổng 11, Hủy không tính)",
    d.ByStatus.Count == 4 && d.ByStatus[0].Status == WorkTaskStatus.Moi && d.ByStatus[3].Status == WorkTaskStatus.HoanThanh &&
    byStatus[WorkTaskStatus.Moi].Percent == 18 && byStatus[WorkTaskStatus.DangLam].Percent == 36 &&
    byStatus[WorkTaskStatus.ChoNghiemThu].Percent == 18 && byStatus[WorkTaskStatus.HoanThanh].Percent == 27,
    $"% {byStatus[WorkTaskStatus.Moi].Percent}/{byStatus[WorkTaskStatus.DangLam].Percent}/{byStatus[WorkTaskStatus.ChoNghiemThu].Percent}/{byStatus[WorkTaskStatus.HoanThanh].Percent}");

var dWeek = dash.GetDashboard(new DashboardFilter { Range = DashboardDateRange.ThisWeek });
var d8 = dash.GetDashboard(new DashboardFilter { Range = DashboardDateRange.Last8Weeks });
var dCustomOld = dash.GetDashboard(new DashboardFilter { Range = DashboardDateRange.Custom, From = new DateOnly(2020, 1, 1), To = new DateOnly(2020, 1, 7) });
bool sameStatus(DashboardData x) => x.ByStatus.Select(s => s.Count).SequenceEqual(d.ByStatus.Select(s => s.Count)) && x.OpenTotal == d.OpenTotal;
Check("V5-A2 quy tắc Giám đốc duyệt: BĐ1 KHÔNG đổi khi đổi khoảng ngày (ThisWeek/8 tuần/tùy chọn 2020)",
    sameStatus(dWeek) && sameStatus(d8) && sameStatus(dCustomOld));

var (allTasks, totalTasks) = svc.ListTasks(new TaskFilter { PageSize = 500 });
var overdueDirect = allTasks.Count(t => t.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy) && t.DueDate < today);
Check("V5-A3 BĐ2: quá hạn 2, cả 2 của Quản lý, đúng 1 hàng",
    d.OverdueByPerson.Count == 1 && d.OverdueByPerson[0].UserName == "Quản lý" && d.OverdueByPerson[0].Count == 2 && overdueDirect == 2,
    $"hàng: {d.OverdueByPerson.Count}, {d.OverdueByPerson.FirstOrDefault()?.UserName}={d.OverdueByPerson.FirstOrDefault()?.Count}, đếm trực tiếp={overdueDirect}");

var doneTasks = allTasks.Where(t => t.Status == WorkTaskStatus.HoanThanh).ToList();
var (from4, to4) = DashboardFilter.Default.ResolveRange(today);
Check("V5-A4 BĐ3: tổng hoàn thành 3; mặc định 4 bucket, tuần cuối = tuần hiện tại, tổng bucket = 3",
    d.CompletedByWeek.Sum(w => w.Count) == 3 && d.CompletedByWeek.Count == 4 &&
    d.CompletedByWeek[^1].WeekStart == TaskService.WeekStart(today) &&
    doneTasks.Count == 3 && doneTasks.All(t => t.CompletedAtUtc.HasValue &&
        DateOnly.FromDateTime(t.CompletedAtUtc.Value) >= from4 && DateOnly.FromDateTime(t.CompletedAtUtc.Value) <= to4),
    $"bucket: {string.Join(",", d.CompletedByWeek.Select(w => w.Count))}, CompletedAtUtc: {string.Join(",", doneTasks.Select(t => t.CompletedAtUtc?.ToString("dd/MM")))}");
Check("V5-A4b BĐ3: ThisWeek → 1 bucket; Custom 8 tuần → 8 bucket; công thức (To-From)/7+1",
    dWeek.CompletedByWeek.Count == 1 && d8.CompletedByWeek.Count == 8 &&
    dWeek.CompletedByWeek.Sum(w => w.Count) == 3 && d8.CompletedByWeek.Sum(w => w.Count) == 3,
    $"ThisWeek={dWeek.CompletedByWeek.Count}, 8w={d8.CompletedByWeek.Count}");

var waitingTasks = allTasks.Where(t => t.Status == WorkTaskStatus.ChoNghiemThu).ToList();
Check("V5-A5 BĐ4: chờ nghiệm thu 2; DaysWaiting = hôm nay UTC − ngày UpdatedAtUtc; TooLong=false cả 2",
    d.WaitingTotal == 2 && d.WaitingTop.Count == 2 &&
    d.WaitingTop.All(w => waitingTasks.Any(t => t.Id == w.TaskId &&
        w.DaysWaiting == today.DayNumber - DateOnly.FromDateTime(t.UpdatedAtUtc).DayNumber)) &&
    d.WaitingTop.All(w => !w.TooLong),
    $"chờ: {string.Join(",", d.WaitingTop.Select(w => $"{w.Title}={w.DaysWaiting}d"))}");

var (projTasks, _) = svc.ListTasks(new TaskFilter { PageSize = 500 });
var p1 = d.ByProject.FirstOrDefault(p => p.Percent == 33);
var p2 = d.ByProject.FirstOrDefault(p => p.Percent == 20);
Check("V5-A6 BĐ5: 2 dự án, 33% (2/6) và 20% (1/5), xếp % tăng dần",
    d.ByProject.Count == 2 && p1 is not null && p2 is not null && d.ByProject[0].Percent == 20 && d.ByProject[1].Percent == 33,
    string.Join(" | ", d.ByProject.Select(p => $"{p.ProjectName}={p.Percent}%")));
var proj1Tasks = projTasks.Where(t => t.ProjectId == p1!.ProjectId).ToList();
var proj2Tasks = projTasks.Where(t => t.ProjectId == p2!.ProjectId).ToList();
Check("V5-A6b BĐ5: mẫu số KHÔNG tính Hủy (dự án 20%: 6 việc nhưng mẫu số 5); quá hạn mỗi dự án 1",
    proj1Tasks.Count(t => t.Status != WorkTaskStatus.Huy) == 6 && proj1Tasks.Count(t => t.Status == WorkTaskStatus.HoanThanh) == 2 &&
    proj2Tasks.Count(t => t.Status != WorkTaskStatus.Huy) == 5 && proj2Tasks.Count(t => t.Status == WorkTaskStatus.HoanThanh) == 1 &&
    proj2Tasks.Count(t => t.Status == WorkTaskStatus.Huy) == 1 &&
    p1.OverdueCount == 1 && p2.OverdueCount == 1,
    $"P1: {proj1Tasks.Count} việc, P2: {proj2Tasks.Count} việc (Hủy {proj2Tasks.Count(t => t.Status == WorkTaskStatus.Huy)})");

var shortageName = d.Shortages.FirstOrDefault()?.Name ?? "";
var shortageTask = shortageName == "" ? null : svc.GetTask(d.Shortages[0].TaskId);
Check("V5-A7 BĐ6: báo thiếu 1 (gạch men), TaskId trỏ đúng việc có đề xuất Thiếu; tóm tắt Đề xuất 2 · Đã duyệt 1 · Thiếu 1",
    d.Shortages.Count == 1 && d.Shortages[0].Count == 1 && shortageName.Contains("gạch men", StringComparison.OrdinalIgnoreCase) &&
    shortageTask is not null && svc.ListMaterials(shortageTask.Id).Any(m => m.Status == MaterialStatus.Thieu && m.Name == shortageName) &&
    d.MaterialProposed == 2 && d.MaterialApproved == 1 && d.MaterialShortage == 1,
    $"thiếu: {shortageName} x{d.Shortages.FirstOrDefault()?.Count}, task {d.Shortages.FirstOrDefault()?.TaskId}");
Check("V5-A8 trạng thái: HasActiveSampleBatch=true, IsEmpty=false, ComputedAtUtc mới",
    d.HasActiveSampleBatch && !d.IsEmpty && (DateTime.UtcNow - d.ComputedAtUtc).TotalMinutes < 5);

// ---------- B: quyền xem ----------
var tho = svc.AddUser("Thợ An", Role.Tho);
var realProj = svc.AddProject("Dự án thật", "Khách thật", "ĐC thật", null, null, "Quản lý");
var realTask = svc.AddTask("Việc thật của Thợ An", realProj.Id, "Vị trí", tho.Id, today.AddDays(3), null, Priority.Thuong, Stage.KhaoSat, "", null, null);
var dTho = dash.GetDashboard(DashboardFilter.Default, tho);
var dMgr = dash.GetDashboard(DashboardFilter.Default, admin);
Check("V5-B1 quyền xem: Thợ chỉ thấy việc mình (BĐ1 Mới 1, mở 1)",
    dTho.ByStatus.Sum(s => s.Count) == 1 && dTho.OpenTotal == 1 && dTho.ByStatus.First(s => s.Status == WorkTaskStatus.Moi).Count == 1,
    $"Thợ: tổng {dTho.ByStatus.Sum(s => s.Count)}, mở {dTho.OpenTotal}");
Check("V5-B2 quyền xem: Quản lý thấy tất cả (Mới 3, mở 9 = mẫu 8 + thật 1)",
    dMgr.ByStatus.First(s => s.Status == WorkTaskStatus.Moi).Count == 3 && dMgr.OpenTotal == 9);
var (thoTasks, thoTotal) = svc.ListTasks(new TaskFilter { VisibleToUserId = tho.Id, PageSize = 500 });
Check("V5-B3 drill-down quyền: ListTasks VisibleToUserId=Thợ chỉ trả đúng việc của Thợ",
    thoTotal == 1 && thoTasks[0].Id == realTask.Id);
var dThoProj = dash.GetDashboard(new DashboardFilter { ProjectId = allTasks[0].ProjectId }, tho);
Check("V5-B4 quyền xem + lọc dự án mẫu: Thợ không có việc nào trong dự án mẫu → toàn 0",
    dThoProj.ByStatus.Sum(s => s.Count) == 0 && dThoProj.OpenTotal == 0);

// ---------- C: nhánh BĐ4 TooLong (chưa có dữ liệu mẫu) ----------
var waitingId = waitingTasks[0].Id;
using (var cmd = db.Conn.CreateCommand())
{
    cmd.CommandText = "UPDATE Tasks SET UpdatedAtUtc = $u WHERE Id = $id;";
    cmd.Parameters.AddWithValue("$u", DateTime.UtcNow.AddDays(-5).ToString("yyyy-MM-dd HH:mm:ss"));
    cmd.Parameters.AddWithValue("$id", waitingId);
    cmd.ExecuteNonQuery();
}
var dAfter = dash.GetDashboard(DashboardFilter.Default);
var oldWaiting = dAfter.WaitingTop.FirstOrDefault(w => w.TaskId == waitingId);
Check("V5-C1 BĐ4 nhánh vàng: việc chờ 5 ngày → DaysWaiting=5, TooLong=true, đứng đầu danh sách",
    oldWaiting is not null && oldWaiting.DaysWaiting == 5 && oldWaiting.TooLong && dAfter.WaitingTop[0].TaskId == waitingId,
    oldWaiting is null ? "không tìm thấy việc chờ" : $"DaysWaiting={oldWaiting.DaysWaiting}, TooLong={oldWaiting.TooLong}");

// ---------- D: dữ liệu drill-down ----------
var (waitingList, waitingTotal) = svc.ListTasks(new TaskFilter { Status = WorkTaskStatus.ChoNghiemThu, PageSize = 500 });
Check("V5-D1 drill-down BĐ1: bấm Chờ nghiệm thu → S1 lọc Status đó ra đúng 2 việc",
    waitingTotal == 2 && waitingList.Count == 2);
var (overList, overTotal) = svc.ListTasks(new TaskFilter { AssigneeId = admin.Id, Overdue = true, PageSize = 500 });
Check("V5-D2 drill-down BĐ2: bấm hàng Quản lý → S1 lọc quá hạn + người đó ra đúng 2 việc",
    overTotal == 2 && overList.All(t => t.AssigneeId == admin.Id && t.DueDate < today));
var ws = TaskService.WeekStart(today);
var (doneList, doneTotal) = svc.ListTasks(new TaskFilter { Status = WorkTaskStatus.HoanThanh, CompletedFrom = ws, CompletedTo = today, PageSize = 500 });
var (doneOld, doneOldTotal) = svc.ListTasks(new TaskFilter { Status = WorkTaskStatus.HoanThanh, CompletedFrom = today.AddDays(-90), CompletedTo = today.AddDays(-60), PageSize = 500 });
Check("V5-D3 drill-down BĐ3: bấm cột tuần này → S1 lọc Hoàn thành + khoảng tuần ra đúng 3; khoảng cũ 2 tháng trước → 0",
    doneTotal == 3 && doneOldTotal == 0);
Check("V5-D4 drill-down BĐ6: TaskId của hàng thiếu → đúng việc có đề xuất Thiếu tên đó",
    shortageTask is not null);

// ---------- E: trạng thái trống ----------
using var dbEmpty = new AppDb(runDir + "/probe-v5-empty.db");
var svcEmpty = new TaskService(dbEmpty, admin);
var dEmpty = new DashboardService(dbEmpty, svcEmpty).GetDashboard(DashboardFilter.Default);
Check("V5-E1 DB trống: IsEmpty=true, HasActiveSampleBatch=false, cả 6 biểu đồ 0",
    dEmpty.IsEmpty && !dEmpty.HasActiveSampleBatch && dEmpty.OpenTotal == 0 && dEmpty.WaitingTotal == 0 &&
    dEmpty.ByStatus.All(s => s.Count == 0) && dEmpty.CompletedByWeek.Sum(w => w.Count) == 0 && dEmpty.ByProject.Count == 0 && dEmpty.Shortages.Count == 0);
var emptyProj = svc.AddProject("Dự án rỗng", "K", "Đ", null, null, "Quản lý");
var dZero = dash.GetDashboard(new DashboardFilter { ProjectId = emptyProj.Id });
Check("V5-E2 lọc ra 0 (dự án rỗng): IsEmpty=false (DB có việc), các biểu đồ 0",
    !dZero.IsEmpty && dZero.ByStatus.All(s => s.Count == 0) && dZero.OpenTotal == 0 && dZero.ByProject.Count == 0);

// ---------- F: PDF ----------
var pdf = DashboardPdfWriter.Build(d, "Tất cả dự án - 4 tuần qua", DateTime.UtcNow);
var pdfText = System.Text.Encoding.ASCII.GetString(pdf);
Check("V5-F1 PDF: bắt đầu %PDF-, có 'Bao cao Dashboard' + 'BAN MAU', đủ 6 mục",
    pdf.Length > 0 && pdfText.StartsWith("%PDF-") && pdfText.Contains("Bao cao Dashboard") && pdfText.Contains("BAN MAU") &&
    pdfText.Contains("1. Viec mo theo trang thai") && pdfText.Contains("2. Qua han theo nguoi") &&
    pdfText.Contains("3. Hoan thanh moi tuan") && pdfText.Contains("4. Viec cho nghiem thu") &&
    pdfText.Contains("5. Tien do theo du an") && pdfText.Contains("6. Vat tu bao thieu"),
    $"PDF {pdf.Length} byte");

// ---------- G: live 503 / 200 ----------
var webRoot = "/home/hatch/workspace/task-tracker-pro-noi-that/code/src/TaskTrackerPro.Web/wwwroot";
using var apiNoDash = new WebApi(svc, photos, webRoot);
apiNoDash.Start("http://localhost:18084/");
using var apiDash = new WebApi(svc, photos, webRoot, dash);
apiDash.Start("http://localhost:18083/");
using var http = new HttpClient();
async Task<(int, string)> Get(string url)
{
    try { using var r = await http.GetAsync(url); return ((int)r.StatusCode, await r.Content.ReadAsStringAsync()); }
    catch (Exception ex) { return (-1, ex.Message); }
}
var (st503, body503) = await Get("http://localhost:18084/api/dashboard");
var (st503e, _) = await Get("http://localhost:18084/api/dashboard/export");
Check("V5-G1 nhánh 503: WebApi KHÔNG truyền DashboardService → /api/dashboard 503 tiếng Việt",
    st503 == 503 && body503.Contains("error") && body503.Contains("Dashboard"));
Check("V5-G1b nhánh 503: /api/dashboard/export cũng 503 (không 500 thô)",
    st503e == 503);
var (st200, body200) = await Get("http://localhost:18083/api/dashboard");
var dFresh = dash.GetDashboard(DashboardFilter.Default); // DB đã đổi sau khi tính `d` (thêm việc thật + lùi UpdatedAtUtc) — so với dữ liệu mới nhất
var ok200 = st200 == 200;
if (ok200)
{
    using var doc = JsonDocument.Parse(body200);
    var root = doc.RootElement;
    ok200 = root.TryGetProperty("byStatus", out var bs) && bs.GetArrayLength() == 4 &&
            root.TryGetProperty("openTotal", out var ot) && ot.GetInt32() == dFresh.OpenTotal &&
            root.TryGetProperty("waitingTotal", out var wt) && wt.GetInt32() == dFresh.WaitingTotal;
}
Check("V5-G2 WebApi CÓ truyền DashboardService → /api/dashboard 200, BĐ1 + chờ khớp service trực tiếp (dữ liệu mới nhất)", ok200, $"HTTP {st200}, openTotal live vs service");
// Dispose không lũy thừa: gọi Dispose lần 2 trên cùng 1 WebApi — chỉ GHI NHẬN, không tính vào PASS/FAIL
// (app thật chỉ Dispose 1 lần; nếu lần 2 ném lỗi thì ghi vào mục Ghi nhận của báo cáo).
var apiProbe = new WebApi(svc, photos, webRoot, dash);
apiProbe.Start("http://localhost:18085/");
bool disposeTwiceOk = true;
try { apiProbe.Dispose(); apiProbe.Dispose(); } catch (Exception ex) { disposeTwiceOk = false; Console.WriteLine($"GHI NHẬN  V5-G3 WebApi.Dispose lần 2 ném {ex.GetType().Name} (không lũy thừa)"); }
if (disposeTwiceOk) Console.WriteLine("GHI NHẬN  V5-G3 WebApi.Dispose gọi 2 lần OK (lũy thừa)");

Console.WriteLine($"\nPROBE V5: {pass} PASS, {fail} FAIL");
return fail == 0 ? 0 : 1;
