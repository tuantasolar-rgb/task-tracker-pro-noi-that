namespace TaskTrackerPro.Core;

/// <summary>
/// R3 — Sidebar + màn mở mặc định (spec V2-15 §B3, kế hoạch 110 §1.3/Q7):
/// 11 mục cũ + nhóm "Tài chính" mới (S17) đặt giữa "Bán hàng" và "Zalo".
/// Hiện/ẩn theo quyền (không hard-code theo vai trò — vai trò tự thêm ở S6 vẫn đúng).
/// </summary>
public static class Navigation
{
    public const string Today = "Today";
    public const string Dashboard = "Dashboard";
    public const string Kanban = "Kanban";
    public const string Gantt = "Gantt";
    public const string TaskList = "TaskList";
    public const string Projects = "Projects";
    public const string Inventory = "Inventory";
    public const string Slips = "Slips";
    public const string Quotes = "Quotes";
    public const string Contracts = "Contracts";
    public const string Finance = "Finance";
    public const string Zalo = "Zalo";
    public const string Settings = "Settings";

    public sealed record NavItem(string ScreenId, string Title, string? PermissionKey);

    public sealed record NavGroup(string Title, IReadOnlyList<NavItem> Items);

    public static readonly IReadOnlyList<NavGroup> Groups = new[]
    {
        new NavGroup("Công việc", new[]
        {
            new NavItem(Today, "Việc hôm nay", null),
            new NavItem(Dashboard, "Dashboard", null),
            new NavItem(Kanban, "Bảng tiến độ", null),
            new NavItem(Gantt, "Gantt", null),
            new NavItem(TaskList, "Danh sách việc", null),
            new NavItem(Projects, "Dự án", null),
        }),
        new NavGroup("Kho", new[]
        {
            new NavItem(Inventory, "Kho", null),
            new NavItem(Slips, "Phiếu kho", null),
        }),
        new NavGroup("Bán hàng", new[]
        {
            new NavItem(Quotes, "Báo giá", PermissionKeys.QuoteView),
            new NavItem(Contracts, "Hợp đồng", PermissionKeys.ContractCreate),
        }),
        new NavGroup("Tài chính", new[]
        {
            // S17 chỉ hiện với Quản lý/Admin + Thủ kho (finance.view) — Thủ kho ẩn biên
            // lợi nhuận bên trong màn (FinanceVisibility), không phải ở sidebar.
            new NavItem(Finance, "Tài chính", PermissionKeys.FinanceView),
        }),
        new NavGroup("Zalo", new[]
        {
            new NavItem(Zalo, "Zalo Hub", PermissionKeys.ZaloManage),
        }),
        new NavGroup("Hệ thống", new[]
        {
            new NavItem(Settings, "Cài đặt", null),
        }),
    };

    /// <summary>Màn mở mặc định theo vai trò (Q7): Quản lý → S7, Thợ → S0,
    /// Giám sát → Dashboard, Sale → S11, Thủ kho → S8.</summary>
    public static string DefaultScreenFor(Role role) => role switch
    {
        Role.QuanLy => Dashboard,
        Role.GiamSat => Dashboard,
        Role.Tho => Today,
        Role.Sale => Quotes,
        Role.ThuKho => Inventory,
        _ => Today,
    };

    /// <summary>Mục sidebar thấy được với quyền mặc định của vai trò (UI).
    /// Service kiểm quyền thật qua <see cref="Authorization"/>.</summary>
    public static IReadOnlyList<NavItem> VisibleItems(Role role) =>
        VisibleItems(new HashSet<string>(PermissionKeys.DefaultsByRole[role]));

    public static IReadOnlyList<NavItem> VisibleItems(IReadOnlySet<string> keys) =>
        Groups.SelectMany(g => g.Items)
            .Where(i => i.PermissionKey is null || keys.Contains(i.PermissionKey))
            .ToList();
}
