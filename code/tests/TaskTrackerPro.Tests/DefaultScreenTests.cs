// V2-15 T3 (việc 98, §B3 hạng 1): màn mở mặc định theo vai trò.
// Quản lý/Admin → S7 Dashboard; Thợ → S0 Việc hôm nay.
// Giám sát chưa được ticket nêu tên: xếp cùng nhóm quản lý → Dashboard
// (xem DefaultScreen — cần Giám đốc chốt nếu muốn Giám sát mở S0).
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class DefaultScreenTests
{
    [Fact]
    public void ForRole_QuanLy_ReturnsDashboard()
    {
        Assert.Equal("Dashboard", DefaultScreen.ForRole(Role.QuanLy));
    }

    [Fact]
    public void ForRole_GiamSat_ReturnsDashboard()
    {
        Assert.Equal("Dashboard", DefaultScreen.ForRole(Role.GiamSat));
    }

    [Fact]
    public void ForRole_Tho_ReturnsToday()
    {
        Assert.Equal("Today", DefaultScreen.ForRole(Role.Tho));
    }

    [Fact]
    public void ForRole_UnknownRole_FallsBackToToday()
    {
        Assert.Equal("Today", DefaultScreen.ForRole((Role)99));
    }
}
