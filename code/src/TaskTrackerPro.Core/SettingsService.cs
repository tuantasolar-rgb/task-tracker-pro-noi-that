namespace TaskTrackerPro.Core;

/// <summary>
/// Vòng sửa F-A2 (11/12/2026, đợt 1) — 1 ĐIỂM GHI Settings có guard (kế hoạch 110 §1.3-A2):
/// ngưỡng biên, lịch thanh toán, thông tin công ty chỉ người có <c>settings.manage</c>
/// (Quản lý mặc định) mới ghi được. Mọi đường ghi Settings nhạy cảm trong S6 phải qua đây —
/// không ghi trực tiếp <c>AppDb.SaveSettings/SetSetting</c> từ UI nữa.
/// Theme (ThemeSettings) KHÔNG qua đây — ai cũng đổi được theme.
/// </summary>
public sealed class SettingsService
{
    private readonly AppDb _db;

    public SettingsService(AppDb db) => _db = db;

    /// <summary>Ghi toàn bộ AppSettings (ngưỡng biên, thông tin công ty, ...) sau khi kiểm quyền.</summary>
    public void SaveSettings(User actor, AppSettings settings)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        _db.SaveSettings(settings);
    }

    /// <summary>Ghi 1 key Settings (vd. lịch thanh toán) sau khi kiểm quyền.</summary>
    public void SetSetting(User actor, string key, string value)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        _db.SetSetting(key, value);
    }
}
