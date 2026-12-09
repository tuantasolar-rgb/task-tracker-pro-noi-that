// V2-15 T3 (việc 98, §B3 hạng 1): màn mở mặc định theo vai trò.
// Quản lý/Admin → S7 Dashboard ("Dashboard"); Thợ → S0 Việc hôm nay ("Today").
// Hàm thuần — MainWindow.Show() nhận đúng chuỗi màn này, test được bằng xUnit
// mà không cần WPF. Vai trò Giám sát không được ticket nêu tên: xếp cùng nhóm
// quản lý → Dashboard (Giám sát xem sức khỏe chung, không phải việc thợ);
// nếu Giám đốc muốn Giám sát mở S0 thì đổi 1 dòng ở đây + test đi kèm.
namespace TaskTrackerPro.Core;

public static class DefaultScreen
{
    public const string Dashboard = "Dashboard";
    public const string Today = "Today";

    public static string ForRole(Role role) => role switch
    {
        Role.QuanLy => Dashboard,
        Role.GiamSat => Dashboard,
        Role.Tho => Today,
        _ => Today,
    };
}
