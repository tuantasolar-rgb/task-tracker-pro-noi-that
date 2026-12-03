// Host Web API thật (HttpListener) cổng 18082 để Đội Kiểm thử curl độc lập — v2 (test lại F3/F6/F8/F9/O6).
// Seed: t1 Moi (test start), t2 Chờ nghiệm thu hạn +10 ngày (F6 Web), t3+t4 Hoàn thành (test reopen có/không Content-Length), t5 Moi (test start có Content-Length: 0).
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
var photos = new PhotoService(svc, Path.Combine(tmp, "Photos"));
var fake = Path.Combine(tmp, "fake.jpg"); File.WriteAllBytes(fake, new byte[10_000]);
var t1 = svc.AddTask("Lắp tủ bếp dưới", pj.Id, "Bếp", an.Id, today, null, Priority.Thuong, Stage.LapDatGo, "", null, new[] { "Đo", "Lắp khung", "Lắp cánh" });
var t2 = svc.AddTask("Việc hạn xa chờ nghiệm thu", pj.Id, "Bếp", an.Id, today.AddDays(10), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
svc.CurrentUser = an; svc.StartTask(t2.Id); photos.Store(t2.Id, fake, PhotoKind.Sau, ""); svc.SubmitForApproval(t2.Id);
WorkTask Complete(string title)
{
    var t = svc.AddTask(title, pj.Id, "Bếp", an.Id, today, null, Priority.Thuong, Stage.LapDatGo, "", null, null);
    svc.CurrentUser = an; svc.StartTask(t.Id); photos.Store(t.Id, fake, PhotoKind.Sau, "");
    svc.SubmitForApproval(t.Id); svc.CurrentUser = gs; svc.DecideApproval(t.Id, true, "");
    svc.CurrentUser = admin; return t;
}
var t3 = Complete("Việc hoàn thành A");
var t4 = Complete("Việc hoàn thành B");
var t5 = svc.AddTask("Việc mới test start CL0", pj.Id, "Bếp", an.Id, today, null, Priority.Thuong, Stage.LapDatGo, "", null, null);
var web = new WebApi(svc, photos, "/home/hatch/workspace/task-tracker-pro-noi-that/code/src/TaskTrackerPro.Web/wwwroot");
web.Start("http://localhost:18082/");
Console.WriteLine($"WEBHOST READY t1={t1.Id} t2={t2.Id} t3={t3.Id} t4={t4.Id} t5={t5.Id} anId={an.Id} tmp={tmp}");
Console.WriteLine("WEBHOST RUNNING");
Thread.Sleep(Timeout.Infinite);
