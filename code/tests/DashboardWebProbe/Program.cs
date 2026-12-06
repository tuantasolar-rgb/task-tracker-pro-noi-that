// Probe kiểm chứng Web Dashboard V1.2 — KHÔNG đụng SmokeTest/Program.cs.
// Khởi động WebApi trên cổng 18081 với DB tạm (chỉ đợt mẫu V1.1), gọi HttpClient tới
// /api/dashboard (+ lọc) và /api/dashboard/export, đối chiếu với DashboardService tính
// trực tiếp trên cùng DB. Số kiểm chứng theo thiết kế V1.2-5 (đợt mẫu: Mới 2 · Đang làm 4
// · Chờ nghiệm thu 2 · Hoàn thành 3 · Hủy 1; mở 8; quá hạn 2; hoàn thành 3; chờ 2;
// vật tư Đề xuất 2 · Đã duyệt 1 · Thiếu 1). In PASS/FAIL từng check, exit code 1 nếu có FAIL.

using System.Text.Json;
using TaskTrackerPro.Core;

var failures = 0;
void Check(string name, bool ok)
{
    Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name);
    if (!ok) failures++;
}

var tmp = Path.Combine(Path.GetTempPath(), "ttpro-dashprobe-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp;
AppPaths.Ensure();
using var db = new AppDb(AppPaths.DbPath);
var admin = new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc = new TaskService(db, admin);
var photos = new PhotoService(svc);

// Ảnh giữ chỗ stub cho test: PNG 1x1 tối thiểu hợp lệ (tự viết tay, không thư viện mới) —
// giống SmokeTest mục 13.
static string StubPlaceholderPng(string directory, string fileName, string label)
{
    Directory.CreateDirectory(directory);
    File.WriteAllBytes(Path.Combine(directory, fileName),
        Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));
    return "mau/" + fileName;
}
var samples = new SampleDataService(db, svc, photos, StubPlaceholderPng);
var batch = samples.CreateBatch(admin);
Check("probe: tạo được đợt mẫu", batch.Id > 0 && samples.GetActiveBatch()?.Id == batch.Id);

var dash = new DashboardService(db, svc);
var webRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "TaskTrackerPro.Web", "wwwroot"));
Check("probe: tìm thấy wwwroot", Directory.Exists(webRoot));
using var web = new WebApi(svc, photos, webRoot, dash);
web.Start("http://localhost:18081/");
using var http = new HttpClient();

// WebApi thứ 2 KHÔNG truyền DashboardService — endpoint dashboard phải trả 503 tiếng Việt.
using var webNoDash = new WebApi(svc, photos, webRoot);
webNoDash.Start("http://localhost:18082/");

static JsonElement Get(HttpClient http, string url, out int status)
{
    using var resp = http.GetAsync(url).GetAwaiter().GetResult();
    status = (int)resp.StatusCode;
    var text = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
    return JsonDocument.Parse(text).RootElement.Clone();
}
static int StatusOf(JsonElement el, int id) => el.GetProperty("byStatus").EnumerateArray()
    .FirstOrDefault(s => s.GetProperty("statusId").GetInt32() == id).ValueKind == JsonValueKind.Undefined
    ? -1 : el.GetProperty("byStatus").EnumerateArray().First(s => s.GetProperty("statusId").GetInt32() == id).GetProperty("count").GetInt32();
static bool SameByStatus(JsonElement a, DashboardData b)
{
    var rows = a.GetProperty("byStatus").EnumerateArray().ToList();
    return rows.Count == b.ByStatus.Count && rows.All(r =>
        b.ByStatus.Any(s => (int)s.Status == r.GetProperty("statusId").GetInt32()
            && s.Count == r.GetProperty("count").GetInt32()
            && s.Percent == r.GetProperty("percent").GetInt32()));
}

// --- /api/dashboard mặc định ---
var direct = dash.GetDashboard(DashboardFilter.Default, admin);
var d = Get(http, "http://localhost:18081/api/dashboard", out var st);
Check("dashboard mặc định: 200", st == 200);
Check("dashboard: JSON đủ 6 mục + trạng thái",
    d.TryGetProperty("computedAt", out _) && d.TryGetProperty("isEmpty", out _)
    && d.TryGetProperty("hasActiveSampleBatch", out _) && d.TryGetProperty("openTotal", out _)
    && d.TryGetProperty("byStatus", out _) && d.TryGetProperty("overdueByPerson", out _)
    && d.TryGetProperty("completedByWeek", out _) && d.TryGetProperty("waitingTotal", out _)
    && d.TryGetProperty("waitingTop", out _) && d.TryGetProperty("byProject", out _)
    && d.TryGetProperty("shortages", out _) && d.TryGetProperty("materialSummary", out _));
Check("dashboard: isEmpty=false, có đợt mẫu đang bật",
    d.GetProperty("isEmpty").GetBoolean() == false && d.GetProperty("hasActiveSampleBatch").GetBoolean());
Check("dashboard: HTTP khớp DashboardService trực tiếp (BĐ1 + openTotal)",
    SameByStatus(d, direct) && d.GetProperty("openTotal").GetInt32() == direct.OpenTotal);
Check("dashboard BĐ1 theo đợt mẫu: Mới 2 · Đang làm 4 · Chờ nghiệm thu 2 · Hoàn thành 3, mở 8",
    StatusOf(d, 0) == 2 && StatusOf(d, 1) == 4 && StatusOf(d, 2) == 2 && StatusOf(d, 3) == 3
    && d.GetProperty("openTotal").GetInt32() == 8);
var overdueTotal = d.GetProperty("overdueByPerson").EnumerateArray().Sum(p => p.GetProperty("count").GetInt32());
Check("dashboard BĐ2: quá hạn 2, cả 2 đều của Quản lý",
    overdueTotal == 2 && d.GetProperty("overdueByPerson").EnumerateArray()
        .All(p => p.GetProperty("userId").GetInt64() == admin.Id));
Check("dashboard BĐ2: HTTP khớp service trực tiếp",
    d.GetProperty("overdueByPerson").EnumerateArray().Sum(p => p.GetProperty("count").GetInt32())
    == direct.OverdueByPerson.Sum(p => p.Count));
var completedTotal = d.GetProperty("completedByWeek").EnumerateArray().Sum(w => w.GetProperty("count").GetInt32());
Check("dashboard BĐ3: tổng hoàn thành 3", completedTotal == 3 && direct.CompletedByWeek.Sum(w => w.Count) == 3);
Check("dashboard BĐ4: chờ nghiệm thu 2, tối đa 5 dòng",
    d.GetProperty("waitingTotal").GetInt32() == 2 && d.GetProperty("waitingTop").GetArrayLength() == 2
    && direct.WaitingTotal == 2);
Check("dashboard BĐ5: 2 dự án, HTTP khớp service trực tiếp",
    d.GetProperty("byProject").GetArrayLength() == 2
    && d.GetProperty("byProject").EnumerateArray().All(p =>
        direct.ByProject.Any(q => q.ProjectId == p.GetProperty("projectId").GetInt64()
            && q.Percent == p.GetProperty("percent").GetInt32()
            && q.OverdueCount == p.GetProperty("overdueCount").GetInt32())));
var ms = d.GetProperty("materialSummary");
Check("dashboard BĐ6: thiếu 1, tóm tắt Đề xuất 2 · Đã duyệt 1 · Thiếu 1",
    d.GetProperty("shortages").GetArrayLength() == 1
    && ms.GetProperty("proposed").GetInt32() == 2 && ms.GetProperty("approved").GetInt32() == 1
    && ms.GetProperty("shortage").GetInt32() == 1);

// --- /api/dashboard có lọc ---
var sampleProjects = svc.ListProjects().Where(p => p.IsSample).ToList();
var dp = Get(http, $"http://localhost:18081/api/dashboard?projectId={sampleProjects[0].Id}", out st);
var directP = dash.GetDashboard(new DashboardFilter { ProjectId = sampleProjects[0].Id }, admin);
Check("dashboard lọc project mẫu: 200, BĐ5 chỉ còn 1 dự án, BĐ1 khớp service",
    st == 200 && dp.GetProperty("byProject").GetArrayLength() == 1
    && dp.GetProperty("byProject")[0].GetProperty("projectId").GetInt64() == sampleProjects[0].Id
    && SameByStatus(dp, directP));
var da = Get(http, $"http://localhost:18081/api/dashboard?assigneeId={admin.Id}", out st);
Check("dashboard lọc assignee Quản lý: 200, BĐ2 chỉ còn hàng Quản lý",
    st == 200 && da.GetProperty("overdueByPerson").EnumerateArray()
        .All(p => p.GetProperty("userId").GetInt64() == admin.Id));
var dw = Get(http, "http://localhost:18081/api/dashboard?range=thisweek", out st);
var directW = dash.GetDashboard(new DashboardFilter { Range = DashboardDateRange.ThisWeek }, admin);
Check("dashboard range=thisweek: 200, BĐ3 khớp service trực tiếp",
    st == 200 && dw.GetProperty("completedByWeek").EnumerateArray().Sum(w => w.GetProperty("count").GetInt32())
        == directW.CompletedByWeek.Sum(w => w.Count));
var from7 = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-7).ToString("yyyy-MM-dd");
var to0 = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
var dc = Get(http, $"http://localhost:18081/api/dashboard?range=custom&from={from7}&to={to0}", out st);
var directC = dash.GetDashboard(new DashboardFilter { Range = DashboardDateRange.Custom, From = DateOnly.Parse(from7), To = DateOnly.Parse(to0) }, admin);
Check("dashboard range=custom: 200, BĐ1 khớp service trực tiếp",
    st == 200 && SameByStatus(dc, directC));
var bad = Get(http, "http://localhost:18081/api/dashboard?userId=abc", out st);
Check("dashboard userId sai định dạng: 400 tiếng Việt", st == 400 && bad.TryGetProperty("error", out _));
var noDash = Get(http, "http://localhost:18082/api/dashboard", out st);
Check("dashboard chưa khởi tạo service: 503 tiếng Việt", st == 503 && noDash.TryGetProperty("error", out _));

// --- /api/dashboard/export ---
using (var resp = await http.GetAsync("http://localhost:18081/api/dashboard/export"))
{
    var bytes = await resp.Content.ReadAsByteArrayAsync();
    Check("export: 200 + application/pdf",
        resp.IsSuccessStatusCode && (resp.Content.Headers.ContentType?.MediaType == "application/pdf"));
    Check("export: header attachment, filename dashboard-YYYYMMDD.pdf",
        resp.Content.Headers.ContentDisposition?.DispositionType == "attachment"
        && (resp.Content.Headers.ContentDisposition?.FileName ?? "").StartsWith("dashboard-"));
    Check("export: byte đầu %PDF-, dung lượng > 0",
        bytes.Length > 0 && bytes.Take(5).SequenceEqual(System.Text.Encoding.ASCII.GetBytes("%PDF-")));
}
using (var resp = await http.GetAsync($"http://localhost:18081/api/dashboard/export?projectId={sampleProjects[0].Id}"))
{
    var bytes = await resp.Content.ReadAsByteArrayAsync();
    Check("export có lọc project: 200 + PDF > 0",
        resp.IsSuccessStatusCode && bytes.Length > 0
        && bytes.Take(5).SequenceEqual(System.Text.Encoding.ASCII.GetBytes("%PDF-")));
}

// --- /api/tasks mở rộng (drill-down) ---
var tOver = Get(http, $"http://localhost:18081/api/tasks?assigneeId={admin.Id}&overdue=true", out st);
var (expOver, expOverTotal) = svc.ListTasks(new TaskFilter { AssigneeId = admin.Id, Overdue = true, PageSize = 100 });
Check("tasks assigneeId+overdue: 200, khớp ListTasks trực tiếp, toàn việc quá hạn của Quản lý",
    st == 200 && tOver.GetProperty("total").GetInt32() == expOverTotal && expOverTotal == 2
    && tOver.GetProperty("items").EnumerateArray().All(i => i.GetProperty("overdue").GetBoolean()));
var doneTask = svc.ListTasks(new TaskFilter { Status = WorkTaskStatus.HoanThanh, PageSize = 1 }).Item1[0];
var doneDay = DateOnly.FromDateTime(doneTask.CompletedAtUtc!.Value).ToString("yyyy-MM-dd");
var tDone = Get(http, $"http://localhost:18081/api/tasks?status=3&completedFrom={doneDay}&completedTo={doneDay}", out st);
Check("tasks completedFrom/To: 200, đúng 3 việc Hoàn thành trong ngày đó",
    st == 200 && tDone.GetProperty("total").GetInt32() == 3
    && tDone.GetProperty("items").EnumerateArray().All(i => i.GetProperty("statusId").GetInt32() == 3));
var tShort = Get(http, "http://localhost:18081/api/tasks?materialShortage=true", out st);
Check("tasks materialShortage=true: 200, đúng 1 việc thiếu vật tư",
    st == 200 && tShort.GetProperty("total").GetInt32() == 1);
var tAll = Get(http, "http://localhost:18081/api/tasks", out st);
Check("tasks không tham số mới: 200, tổng 12 việc mẫu (hành vi cũ giữ nguyên)",
    st == 200 && tAll.GetProperty("total").GetInt32() == 12);

Console.WriteLine(failures == 0 ? "\nDASHBOARD WEB PROBE: TẤT CẢ PASS" : $"\nDASHBOARD WEB PROBE: {failures} FAIL");
return failures == 0 ? 0 : 1;
