// Host Web API thật (HttpListener) cổng 18083 để Đội Kiểm thử curl độc lập — v3 (V1.1 dữ liệu mẫu).
// Seed: 1 việc thật + 1 đợt mẫu đầy đủ (12 việc). In ra id việc mẫu Mới + admin id để curl kiểm tra.
using TaskTrackerPro.Core;
static string StubPng(string directory, string fileName, string label)
{
    Directory.CreateDirectory(directory);
    File.WriteAllBytes(Path.Combine(directory, fileName),
        Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));
    return "mau/" + fileName;
}
var tmp = Path.Combine(Path.GetTempPath(), "ttpro-webqa-v3-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp; AppPaths.Ensure();
using var db = new AppDb(AppPaths.DbPath);
var admin = new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc = new TaskService(db, admin);
var an = svc.AddUser("Thợ An", Role.Tho);
var pj = svc.AddProject("Chung cư Thật", "Anh Tuấn", "123 Nguyễn Trãi", DateOnly.FromDateTime(DateTime.UtcNow), null, "Quản lý");
var today = DateOnly.FromDateTime(DateTime.UtcNow);
var realT = svc.AddTask("Việc thật", pj.Id, "Bếp", an.Id, today, null, Priority.Thuong, Stage.LapDatGo, "", null, null);
var photos = new PhotoService(svc);
var samples = new SampleDataService(db, svc, photos, StubPng);
var batch = samples.CreateBatch(admin);
var (st, _) = svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 });
var moiSample = st.First(t => t.Status == WorkTaskStatus.Moi);
var web = new WebApi(svc, photos, "/home/hatch/workspace/task-tracker-pro-noi-that/code/src/TaskTrackerPro.Web/wwwroot");
web.Start("http://localhost:18083/");
Console.WriteLine($"WEBHOST READY batch={batch.Code} moiSample={moiSample.Id} realT={realT.Id} adminId={admin.Id} tmp={tmp}");
Console.WriteLine("WEBHOST RUNNING");
Thread.Sleep(Timeout.Infinite);
