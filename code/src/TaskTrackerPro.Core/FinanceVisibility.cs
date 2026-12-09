namespace TaskTrackerPro.Core;

/// <summary>
/// R3 — Ẩn tài chính theo vai trò (kế hoạch 110 §0-K7): Sale chỉ xem doanh thu báo giá
/// (ẩn giá vốn &amp; Lãi-Lỗ); Thủ kho chỉ xem giá nhập (ẩn biên lợi nhuận); Giám sát/Thợ
/// ẩn toàn bộ số liệu tài chính. Kiểm ở tầng service + UI — đây là quy tắc chung;
/// kiểm chi tiết từng màn ở ticket màn đó.
/// </summary>
public sealed record FinanceVisibility(bool Revenue, bool Cost, bool Margin)
{
    /// <summary>Doanh thu: xem được khi có finance.view (Quản lý/Thủ kho) hoặc quote.view (Sale).</summary>
    public static bool CanSeeRevenue(IReadOnlySet<string> keys) =>
        keys.Contains(PermissionKeys.FinanceView) || keys.Contains(PermissionKeys.QuoteView);

    /// <summary>Giá vốn/giá nhập: inventory.cost.view (Thủ kho) hoặc finance.view (Quản lý).</summary>
    public static bool CanSeeCost(IReadOnlySet<string> keys) =>
        keys.Contains(PermissionKeys.InventoryCostView) || keys.Contains(PermissionKeys.FinanceView);

    /// <summary>Biên lợi nhuận: chỉ margin.view (Quản lý) — Thủ kho có finance.view vẫn ẩn biên.</summary>
    public static bool CanSeeMargin(IReadOnlySet<string> keys) =>
        keys.Contains(PermissionKeys.MarginView);

    public static FinanceVisibility ForKeys(IReadOnlySet<string> keys) =>
        new(CanSeeRevenue(keys), CanSeeCost(keys), CanSeeMargin(keys));

    /// <summary>Quyền mặc định theo vai trò (seed R1) — dùng cho sidebar/UI; service
    /// kiểm quyền thật qua <see cref="Authorization"/> (đọc DB, không dùng seed này).</summary>
    public static FinanceVisibility ForRole(Role role) =>
        ForKeys(new HashSet<string>(PermissionKeys.DefaultsByRole[role]));
}
