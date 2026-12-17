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

    /// <summary>Mục sidebar. <see cref="PermissionKey"/>: 1 key duy nhất cần có
    /// (null = ai cũng thấy); <see cref="AnyOfKeys"/>: hiện khi có BẤT KỲ key
    /// nào trong danh sách — dùng cho mục mở bằng 2 đường quyền khác nhau.</summary>
    public sealed record NavItem(string ScreenId, string Title, string? PermissionKey, string[]? AnyOfKeys = null);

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
            // E-S17 (SPEC-N12, phương án a — quyết Giám đốc): S17 hiện với
            // finance.view (Quản lý/Admin + Thủ kho) HOẶC quote.view (Sale) —
            // đúng công thức FinanceVisibility.CanSeeRevenue; Sale chỉ xem doanh
            // thu (ẩn giá vốn/Lãi-Lỗ/biên ở FinanceView + service), Thủ kho ẩn
            // biên; Giám sát/Thợ không có cả 2 key vẫn ẩn ở sidebar + bị chặn
            // ở FinanceService.GetReport.
            new NavItem(Finance, "Tài chính", null,
                new[] { PermissionKeys.FinanceView, PermissionKeys.QuoteView }),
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
            .Where(i => (i.PermissionKey is null && i.AnyOfKeys is null)
                || (i.PermissionKey is not null && keys.Contains(i.PermissionKey))
                || (i.AnyOfKeys is not null && i.AnyOfKeys.Any(keys.Contains)))
            .ToList();
}
