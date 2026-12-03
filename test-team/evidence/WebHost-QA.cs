// Host Web API thật (HttpListener) trên cổng 18082 để Đội Kiểm thử curl độc lập.
using TaskTrackerPro.Core;
var tmp = Path.Combine(Path.GetTempPath(), "ttpro-webqa-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp; AppPaths.Ensure();
using var db = new AppDb(AppPaths.DbPath);
var admin = new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc = new TaskService(db, admin);
var gs = svc.AddUser("Giám sát Hà", Role.GiamSat);
var an = svc.AddUser("Thợ An", Role.Tho);
var pj = svc.AddProject("Chung cư X — Phòng khách", "Anh Tuấn", "123 Nguyễn Trãi", DateOnly.FromDateTime(DateTime.UtcNow), null, "Quản lý");
var today = DateOnly.FromDateTime(DateTime.UtcNow);
var t = svc.AddTask("Lắp tủ bếp dưới", pj.Id, "Bếp", an.Id, today, null, Priority.Thuong, Stage.LapDatGo, "", null, new[] { "Đo", "Lắp khung", "Lắp cánh" });
var photos = new PhotoService(svc, Path.Combine(tmp, "Photos"));
var web = new WebApi(svc, photos, "/home/hatch/workspace/task-tracker-pro-noi-that/code/src/TaskTrackerPro.Web/wwwroot");
web.Start("http://localhost:18082/");
Console.WriteLine($"WEBHOST READY taskId={t.Id} anId={an.Id} tmp={tmp}");
Console.WriteLine("WEBHOST RUNNING");
Thread.Sleep(Timeout.Infinite);
