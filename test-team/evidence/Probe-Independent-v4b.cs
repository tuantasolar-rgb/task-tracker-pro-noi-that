// Probe v4b — kiểm chứng nhanh 2 bản sửa cho 1.1.1 (F-D1 banner, F-D2 người khởi động).
// F-D1 chỉ kiểm được bằng đọc code (WPF không chạy trên VM) — xem báo cáo §8.
using TaskTrackerPro.Core;
int pass = 0, fail = 0;
void Check(string name, bool ok, string detail = "")
{
    Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (detail == "" ? "" : " — " + detail));
    if (ok) pass++; else fail++;
}
var ql = new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy };
var an = new User { Id = 2, Name = "An", Role = Role.Tho };
var gs = new User { Id = 3, Name = "Giám sát Hà", Role = Role.GiamSat };
var binh = new User { Id = 4, Name = "Thợ Bình", Role = Role.Tho };
// Kịch bản đúng máy Chủ tịch: đã có người dùng "An" (Thợ) xếp trước "Quản lý"
Check("F-D2a [Quản lý, An] → Quản lý", TaskService.PickDefaultUser(new List<User> { ql, an }).Name == "Quản lý");
Check("F-D2b [An, Quản lý, Giám sát Hà] → Quản lý (dù An xếp đầu)", TaskService.PickDefaultUser(new List<User> { an, ql, gs }).Name == "Quản lý");
Check("F-D2c [An, Thợ Bình] không có Quản lý → An (fallback như trước)", TaskService.PickDefaultUser(new List<User> { an, binh }).Name == "An");
Check("F-D2d [Giám sát Hà] → Giám sát Hà", TaskService.PickDefaultUser(new List<User> { gs }).Name == "Giám sát Hà");
Check("F-D2e [Quản lý] → Quản lý (DB mới)", TaskService.PickDefaultUser(new List<User> { ql }).Name == "Quản lý");
// Đường cũ (bản 1.1.0) để đối chiếu: First() trên cùng danh sách sẽ sai
Check("F-D2f Đối chiếu: First() trên [An, Quản lý] = An (đúng lỗi bản 1.1.0)", new List<User> { an, ql }.First().Name == "An");
// Điều kiện nhóm S6 với người đã sửa: Role == QuanLy → nhóm hiện
Check("F-D2g Người khởi động sau sửa là Quản lý → điều kiện nhóm S6 đúng → nhóm hiện", TaskService.PickDefaultUser(new List<User> { an, ql, gs }).Role == Role.QuanLy);
Console.WriteLine();
Console.WriteLine($"PROBE V4b SỬA 1.1.1: {pass} PASS, {fail} FAIL");
