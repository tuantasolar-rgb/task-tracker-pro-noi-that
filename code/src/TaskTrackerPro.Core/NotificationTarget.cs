// R8 (§2.21 kế hoạch 110): bấm 1 mục thông báo thì mở đúng màn.
// Việc (quá hạn / hết hạn hôm nay / chờ nghiệm thu) → S3 chi tiết việc
// (TaskId = RelatedId); báo giá hết hạn → S12; tồn dưới mức an toàn → S8;
// vật tư thiếu → S13; hợp đồng sắp ký → S14; báo cáo cuối ngày R6 → S16.
// S12/S13/S14/S16 còn PlaceholderView (ticket màn sau xây thật) — định tuyến
// ở đây vẫn đúng đích, chỉ mở placeholder tạm.

namespace TaskTrackerPro.Core;

/// <summary>Đích mở khi bấm 1 thông báo: màn + việc cần mở chi tiết (nếu có).</summary>
public sealed record NotificationDestination(string ScreenId, long? TaskId);

public static class NotificationTarget
{
    /// <summary>Màn đích của 1 thông báo. Việc có TaskId thì UI mở S3 chi tiết
    /// việc đó; không có TaskId (hoặc việc đã mất) thì UI mở ScreenId.</summary>
    public static NotificationDestination For(Notification n) => n.Kind switch
    {
        NotificationKind.Overdue => new NotificationDestination(Navigation.TaskList, n.RelatedId),
        NotificationKind.DueToday => new NotificationDestination(Navigation.TaskList, n.RelatedId),
        NotificationKind.PendingAcceptance => new NotificationDestination(Navigation.TaskList, n.RelatedId),
        NotificationKind.QuoteExpiring => new NotificationDestination(Navigation.Quotes, null),
        NotificationKind.StockLow => new NotificationDestination(Navigation.Inventory, null),
        NotificationKind.MaterialShortage => new NotificationDestination(Navigation.Slips, null),
        NotificationKind.ContractSigning => new NotificationDestination(Navigation.Contracts, null),
        NotificationKind.EndOfDayReport => new NotificationDestination(Navigation.Zalo, null),
        _ => new NotificationDestination(Navigation.Today, null),
    };
}
