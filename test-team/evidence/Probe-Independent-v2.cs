// Probe ĐỘC LẬP của Đội Kiểm thử — KHÔNG dùng lại code test của Đội Code.
// Chỉ dùng API public của TaskTrackerPro.Core, DB tạm riêng.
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
    catch (RuleException ex) { Console.WriteLine($"PASS  {name} (đã chặn: {ex.Message})"); passes++; }
    catch (Exception ex) { Check(name + " (phải chặn bằng RuleException)", false, $"ném loại khác: {ex.GetType().Name}: {ex.Message}"); }
}

var tmp = Path.Combine(Path.GetTempPath(), "ttpro-qa-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = tmp; AppPaths.Ensure();
using var db = new AppDb(AppPaths.DbPath);
var admin = new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc = new TaskService(db, admin);
var gs = svc.AddUser("Giám sát Hà", Role.GiamSat);
var an = svc.AddUser("Thợ An", Role.Tho);
var binh = svc.AddUser("Thợ Bình", Role.Tho);
var pj = svc.AddProject("Chung cư X", "Anh Tuấn", "123 Nguyễn Trãi", DateOnly.FromDateTime(DateTime.UtcNow), null, "Quản lý");
var today = DateOnly.FromDateTime(DateTime.UtcNow);

// --- Q1: Sửa việc với tiêu đề / vị trí rỗng (S5 ghi "bắt buộc") ---
var t1 = svc.AddTask("Lắp tủ bếp dưới", pj.Id, "Bếp", binh.Id, today.AddDays(1), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
try { svc.UpdateTask(t1.Id, "", "Bếp", binh.Id, today.AddDays(1), null, Priority.Thuong, Stage.LapDatGo, "", null);
      Check("Q1 sửa việc: tiêu đề rỗng phải bị chặn", svc.GetTask(t1.Id)!.Title != "", $"tiêu đề sau khi sửa = '{svc.GetTask(t1.Id)!.Title}' (rỗng vẫn lưu được)");
} catch (RuleException) { Console.WriteLine("PASS  Q1 sửa việc: tiêu đề rỗng đã chặn"); passes++; }
try { svc.UpdateTask(t1.Id, "Lắp tủ bếp dưới", "   ", binh.Id, today.AddDays(1), null, Priority.Thuong, Stage.LapDatGo, "", null);
      Check("Q1b sửa việc: vị trí rỗng phải bị chặn", svc.GetTask(t1.Id)!.Location.Trim() != "", $"vị trí sau khi sửa = '{svc.GetTask(t1.Id)!.Location}'");
} catch (RuleException) { Console.WriteLine("PASS  Q1b sửa việc: vị trí rỗng đã chặn"); passes++; }

// --- Q2: Người nhận tự sửa việc của mình (không phải người giao/quản lý) ---
svc.CurrentUser = binh;
ExpectRule("Q2 thợ (người nhận, không phải người giao) sửa việc của mình", () =>
    svc.UpdateTask(t1.Id, "Đổi tiêu đề", "Bếp", binh.Id, today.AddDays(1), null, Priority.Thuong, Stage.LapDatGo, "", null));
svc.CurrentUser = admin;

// --- Q3: Tick checklist của việc không phải của mình ---
var t2 = svc.AddTask("Đi ống nước ngầm", pj.Id, "Phòng khách", an.Id, today, null, Priority.Cao, Stage.ThiCongTho, "", null, new[] { "Đục tường", "Đi ống" });
var step = svc.ListChecklist(t2.Id)[0];
svc.CurrentUser = binh; // Bình không phải người làm t2
try { svc.SetChecklistDone(step.Id, true);
      Check("Q3 thợ khác tick checklist việc không phải của mình phải bị chặn", false, "tick qua được, % = " + svc.GetTask(t2.Id)!.ChecklistPercent + "%");
} catch (RuleException) { Console.WriteLine("PASS  Q3 tick checklist việc người khác đã chặn"); passes++; }
svc.CurrentUser = admin;

// --- Q4: Báo thiếu vật tư số lượng âm / 0 ---
try { var m = svc.ReportMaterial(t1.Id, "Bản lề", -2, "cái", shortage: true);
      Check("Q4 báo thiếu vật tư số lượng âm phải bị chặn", false, $"đã lưu số lượng = {m.Quantity}");
} catch (RuleException) { Console.WriteLine("PASS  Q4 số lượng âm đã chặn"); passes++; }

// --- Q5: Tạo việc giao cho người không tồn tại ---
try { svc.AddTask("Việc cho người ma", pj.Id, "Bếp", 99999, today, null, Priority.Thuong, Stage.LapDatGo, "", null, null);
      Check("Q5 tạo việc cho người không tồn tại phải chặn bằng RuleException", false, "chạy qua được hoặc lỗi khác");
} catch (RuleException ex) { Console.WriteLine($"PASS  Q5 người không tồn tại đã chặn bằng RuleException: {ex.Message}"); passes++; }
  catch (Exception ex) { Check("Q5 tạo việc cho người không tồn tại phải chặn bằng RuleException", false, $"ném {ex.GetType().Name}: {ex.Message}"); }

// --- Q6: Sao lưu WAL — backup có đủ dữ liệu mới ghi? ---
var backup = svc.BackupNow();
var walExists = File.Exists(AppPaths.DbPath + "-wal");
Console.WriteLine($"INFO  Q6 file -wal tồn tại sau khi ghi: {walExists}, backup = {backup}");
using (var bdb = new AppDb(backup))
{
    using var cmd = bdb.Conn.CreateCommand();
    cmd.CommandText = "SELECT COUNT(*) FROM Tasks;";
    var n = (long)cmd.ExecuteScalar()!;
    Check("Q6 mở file sao lưu đọc được đủ số việc", n == 2, $"đọc được {n}/2 việc");
}

// --- Q7: 2 ảnh cùng loại, cùng giây — tên file trùng? ---
var photos = new PhotoService(svc);
var fake = Path.Combine(tmp, "fake.jpg"); File.WriteAllBytes(fake, new byte[10_000]);
try
{
    var p1 = photos.Store(t1.Id, fake, PhotoKind.Sau, "");
    var p2 = photos.Store(t1.Id, fake, PhotoKind.Sau, "");
    Check("Q7 lưu 2 ảnh Sau liên tiếp không lỗi trùng tên file", true, $"2 ảnh: {p1.RelativePath} / {p2.RelativePath}");
}
catch (Exception ex) { Check("Q7 lưu 2 ảnh Sau liên tiếp không lỗi trùng tên file", false, $"{ex.GetType().Name}: {ex.Message}"); }

// --- Q8 (ĐÃ SỬA v2): gọi TaskService.WeekStart() của app, không tính tay công thức cũ ---
Console.WriteLine("INFO  Q8 TaskService.WeekStart() cho tuần 30/11–06/12/2026:");
var baseMon = new DateOnly(2026, 11, 30);
bool weekOk = true;
for (var i = 0; i < 7; i++)
{
    var date = baseMon.AddDays(i);
    var ws = TaskService.WeekStart(date);
    var ok = ws == baseMon;
    if (!ok) weekOk = false;
    Console.WriteLine($"      {date.DayOfWeek} {date:dd/MM/yyyy} -> WeekStart = {ws:dd/MM/yyyy} {(ok ? "đúng (thứ 2 30/11)" : "SAI")}");
}
Check("Q8 TaskService.WeekStart đúng cả 7 ngày (kể cả Chủ nhật)", weekOk);

// --- Q9: Việc Chờ nghiệm thu hạn xa (+10 ngày) có hiện ở S0 "Việc hôm nay"? ---
svc.CurrentUser = an;
svc.StartTask(t2.Id);
photos.Store(t2.Id, fake, PhotoKind.Sau, "");
photos.Store(t2.Id, fake, PhotoKind.Truoc, "");
svc.SubmitForApproval(t2.Id); // t2 hạn hôm nay -> vẫn trong cửa sổ; tạo thêm việc hạn xa
var t3 = svc.AddTask("Việc hạn xa chờ nghiệm thu", pj.Id, "Bếp", an.Id, today.AddDays(10), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
svc.CurrentUser = an; svc.StartTask(t3.Id);
photos.Store(t3.Id, fake, PhotoKind.Sau, "");
svc.SubmitForApproval(t3.Id);
var (over, tod, soon) = svc.TodayFor(an.Id);
var waitingAll = svc.ListTasks(new TaskFilter { WaitingApproval = true, PageSize = 100 }).Items;
var t3InToday = over.Concat(tod).Concat(soon).Any(t => t.Id == t3.Id);
Check("Q9 việc Chờ nghiệm thu hạn +10 ngày vẫn hiện trong danh sách S0", t3InToday,
    $"TodayFor trả {over.Count + tod.Count + soon.Count} việc, ListTasks WaitingApproval trả {waitingAll.Count} việc, t3 {(t3InToday ? "có" : "KHÔNG có")} trong TodayFor");

// --- Q10 (ĐÃ SỬA v2): kiểm tra tên hiển thị PriorityNames.NameOf — ToString() của enum
// luôn trả "Thuong" (tên thành viên), không bao giờ trả tiếng Việt; yêu cầu đúng là nơi
// hiển thị phải dùng PriorityNames.
Check("Q10 PriorityNames hiển thị tiếng Việt (Thường, không phải Thuong)",
    PriorityNames.NameOf(Priority.Thuong) == "Thường" && PriorityNames.NameOf(Priority.Thap) == "Thấp" && PriorityNames.NameOf(Priority.Cao) == "Cao",
    $"NameOf: Thap='{PriorityNames.NameOf(Priority.Thap)}', Thuong='{PriorityNames.NameOf(Priority.Thuong)}', Cao='{PriorityNames.NameOf(Priority.Cao)}'");

// --- Q11: Hủy việc bởi người nhận (không phải người giao/quản lý) ---
svc.CurrentUser = binh; // Bình là người làm t1, không phải người giao (admin giao)
ExpectRule("Q11 thợ (người nhận) hủy việc của mình", () => svc.CancelTask(t1.Id, "thử hủy"));
svc.CurrentUser = admin;

// --- Q12: Giám sát là người làm có tự duyệt việc của mình? ---
var t4 = svc.AddTask("Việc của giám sát", pj.Id, "Bếp", gs.Id, today, null, Priority.Thuong, Stage.LapDatGo, "", null, null);
svc.CurrentUser = gs; svc.StartTask(t4.Id);
photos.Store(t4.Id, fake, PhotoKind.Sau, "");
svc.SubmitForApproval(t4.Id);
try { svc.DecideApproval(t4.Id, true, "");
      Check("Q12 giám sát tự duyệt việc do chính mình làm (ghi nhận, chưa có quy định cấm)", true, "cho phép — cần Trần/đội thiết kế chốt có cấm hay không");
} catch (RuleException ex) { Check("Q12 giám sát tự duyệt việc do chính mình làm", true, "đã chặn: " + ex.Message); }

// --- Q13 (mới v2): cầu nối P3 xuất → nhập giữ mã TT gốc + trạng thái ---
svc.CurrentUser = admin;
var (allExp, _) = svc.ListTasks(new TaskFilter { PageSize = 100 });
var bridgePath = Path.Combine(tmp, "bridge-qa.json");
BridgeExport.ExportTasks(svc, allExp, bridgePath);
var bridgeJson = File.ReadAllText(bridgePath);
// Lưu ý: System.Text.Json mặc định escape ký tự không ASCII thành \uXXXX trong file —
// nội dung tiếng Việt vẫn đúng khi đọc bằng JSON parser; kiểm tra bằng parse, không so chuỗi thô.
using var bdoc = System.Text.Json.JsonDocument.Parse(bridgeJson);
var priOk = bdoc.RootElement.GetProperty("tasks").EnumerateArray().All(e => e.GetProperty("Priority").GetString() is "Thấp" or "Thường" or "Cao");
Check("Q13 file xuất cầu nối ghi ưu tiên tiếng Việt (đọc bằng JSON parser)", priOk,
    "ưu tiên trong file: " + string.Join(",", bdoc.RootElement.GetProperty("tasks").EnumerateArray().Select(e => e.GetProperty("Priority").GetString())));
var tmp2 = Path.Combine(Path.GetTempPath(), "ttpro-qa2-" + Guid.NewGuid().ToString("N")[..8]);
var oldBase = AppPaths.BaseDir;
AppPaths.BaseDir = tmp2; AppPaths.Ensure();
using var db2 = new AppDb(AppPaths.DbPath);
var admin2 = new TaskService(db2, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc2 = new TaskService(db2, admin2);
var (imp1, skip1) = BridgeExport.ImportTasks(svc2, bridgePath);
var (impTasks, impTotal) = svc2.ListTasks(new TaskFilter { PageSize = 100 });
var codesOk = impTasks.Select(t => t.Code).OrderBy(c => c).SequenceEqual(allExp.Select(t => t.Code).OrderBy(c => c));
var statusOk = allExp.All(src => impTasks.Any(dst => dst.Code == src.Code && dst.Status == src.Status));
Check("Q13 nhập cầu nối đủ việc, giữ mã TT gốc", imp1 == allExp.Count && impTotal == allExp.Count && codesOk,
    $"nhập {imp1}/{allExp.Count}, bỏ qua {skip1}, mã: {string.Join(",", impTasks.Select(t => t.Code).OrderBy(c => c))}");
Check("Q13 nhập cầu nối giữ đúng trạng thái gốc (Mới/Chờ nghiệm thu/Hoàn thành)", statusOk,
    string.Join(", ", impTasks.OrderBy(t => t.Code).Select(t => $"{t.Code}={t.Status}")));
var (imp2, skip2) = BridgeExport.ImportTasks(svc2, bridgePath);
Check("Q13 nhập lần 2 bỏ qua toàn bộ mã đã có", imp2 == 0 && skip2 == allExp.Count, $"nhập {imp2}, bỏ qua {skip2}");
AppPaths.BaseDir = oldBase;

Console.WriteLine($"\nPROBE ĐỘC LẬP: {passes} PASS, {failures} FAIL");
return failures == 0 ? 0 : 1;
