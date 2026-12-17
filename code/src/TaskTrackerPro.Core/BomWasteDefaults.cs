namespace TaskTrackerPro.Core;

/// <summary>
/// R12 — % hao hụt mặc định theo nhóm vật tư (Q5, spec V2.1 §C-S13 / kế hoạch §2.14):
/// Gỗ 10%, Phụ kiện 0%, Sơn 4%, Keo 5% (tạm), Điện nước 5% (tạm), Khác 0%.
/// Đây là ĐIỂM DUY NHẤT giữ các số mặc định này — không hard-code rải rác.
/// Chỉ là mặc định khi tạo dòng BOM mới; từng dòng sửa được (<see cref="BomLine.WastePercent"/>).
/// </summary>
public static class BomWasteDefaults
{
    public static double DefaultFor(MaterialGroup group) => group switch
    {
        MaterialGroup.Go => 10,
        MaterialGroup.PhuKien => 0,
        MaterialGroup.Son => 4,
        MaterialGroup.Keo => 5,
        MaterialGroup.DienNuoc => 5,
        _ => 0,
    };
}
