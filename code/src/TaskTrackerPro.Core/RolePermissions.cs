namespace TaskTrackerPro.Core;

/// <summary>
/// R1 — Key quyền (chuỗi cố định, dùng chung cho R2/R3) + quyền mặc định từng vai trò
/// theo spec V2.1 §B2 (kế hoạch 110 §3.2). Quyền cấu hình được ở S6 (R2), không hard-code
/// vào code kiểm tra quyền — đây chỉ là giá trị seed mặc định.
/// </summary>
public static class PermissionKeys
{
    public const string QuoteView = "quote.view";
    public const string QuoteCreate = "quote.create";
    public const string ContractCreate = "contract.create";
    public const string ChangeOrderCreate = "changeorder.create";
    public const string ChangeOrderApprove = "changeorder.approve";
    public const string BomView = "bom.view";
    public const string FinanceView = "finance.view";
    public const string InventoryCostView = "inventory.cost.view";
    public const string InventoryManage = "inventory.manage";
    public const string MarginView = "margin.view";
    public const string ZaloManage = "zalo.manage";
    /// <summary>Vòng sửa F-A2 (11/12/2026, đợt 1): quản trị Cài đặt (S6) — sửa vai trò /
    /// người dùng / ngưỡng biên / lịch thanh toán / mẫu HĐ / NCC. Chỉ Quản lý mặc định.</summary>
    public const string SettingsManage = "settings.manage";

    public static readonly string[] All =
    {
        QuoteView, QuoteCreate, ContractCreate, ChangeOrderCreate, ChangeOrderApprove,
        BomView, FinanceView, InventoryCostView, InventoryManage, MarginView, ZaloManage,
        SettingsManage,
    };

    /// <summary>Quyền mặc định theo vai trò (§B2): Quản lý tất cả; Sale lập báo giá /
    /// chốt hợp đồng / tạo phụ lục / quản lý nhóm Zalo; Thủ kho quản lý kho / xem giá
    /// nhập / xem gợi ý PO (finance.view, không margin.view); Giám sát quản lý kho,
    /// không xem tài chính/giá vốn/biên; Thợ không key nào.</summary>
    public static IReadOnlyDictionary<Role, string[]> DefaultsByRole { get; } =
        new Dictionary<Role, string[]>
        {
            [Role.QuanLy] = All,
            [Role.GiamSat] = new[] { InventoryManage },
            [Role.Tho] = Array.Empty<string>(),
            [Role.Sale] = new[] { QuoteView, QuoteCreate, ContractCreate, ChangeOrderCreate, ZaloManage },
            [Role.ThuKho] = new[] { InventoryManage, InventoryCostView, FinanceView },
        };
}
