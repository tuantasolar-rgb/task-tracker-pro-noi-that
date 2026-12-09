namespace TaskTrackerPro.Core;

/// <summary>
/// R1 — Mẫu nhắc Zalo mặc định (S16, Q-Z5 spec V2.1): 5 mẫu, mọi mẫu dùng placeholder {…}.
/// Nguồn thật duy nhất cho seed ReminderTemplates + nút [Khôi phục mẫu mặc định].
/// Mẫu 5 theo cấu trúc 5 mục Q-T3 (mỗi mục 1 dòng, placeholder tự điền từ dữ liệu hôm nay).
/// </summary>
public static class ZaloDefaults
{
    public static readonly (string Name, string Text)[] Templates =
    {
        ("⏰ Nhắc lịch đo đạc & chốt 3D",
         "⏰ [NHẮC LỊCH ĐO ĐẠC] KTS & Giám sát vui lòng có mặt đúng giờ tại công trình {Tên dự án} để kiểm tra kích thước thực tế trước khi sản xuất."),
        ("🚚 Báo xuất xưởng & giao hàng",
         "🚚 [THÔNG BÁO GIAO HÀNG] Xe tải xưởng đã xuất phát chở hàng nội thất tới công trình {Tên dự án}. Nhờ đội lắp đặt chuẩn bị mặt bằng!"),
        ("💰 Nhắc thanh toán theo tiến độ",
         "💰 [NHẮC THANH TOÁN ĐỢT {Số đợt}] Hàng nội thất đã hoàn thiện {% hoàn thiện} tại xưởng, kính nhờ Quý khách thanh toán đợt {Số đợt} ({Số tiền đợt}) để tiến hành lắp đặt."),
        ("📄 Gửi tóm tắt hợp đồng",
         "📄 [TÓM TẮT HỢP ĐỒNG] Công trình {Tên dự án} — Hợp đồng {Mã hợp đồng}, tổng giá trị {Tổng giá trị}, thanh toán {Số đợt} đợt ({Lịch đợt}). Cảm ơn Quý khách đã tin tưởng!"),
        ("📋 Báo cáo tiến độ cuối ngày",
         "📋 [BÁO CÁO TIẾN ĐỘ CUỐI NGÀY]\n1. Công trình: {Tên dự án}\n2. Khối lượng hoàn thành hôm nay: {Khối lượng hoàn thành hôm nay}\n3. Kế hoạch ngày mai: {Kế hoạch ngày mai}\n4. Vướng mắc / Tồn đọng & Giải pháp xử lý: \n5. Đánh giá tiến độ: {Đánh giá tiến độ}"),
    };

    /// <summary>
    /// 3 mẫu mặc định cũ (V2-14) — CHỈ dùng để migration nhận biết mẫu nào người dùng
    /// chưa sửa: mẫu trong DB có Text đúng 1 trong 3 chữ này thì được cập nhật sang
    /// chữ mới; mẫu đã sửa tay (Text khác cả 3 chữ cũ) thì giữ nguyên (Q-Z5).
    /// </summary>
    public static readonly string[] OldDefaultTexts =
    {
        "⏰ [NHẮC LỊCH ĐO ĐẠC] KTS & Giám sát vui lòng có mặt đúng giờ tại công trình để kiểm tra kích thước thực tế trước khi sản xuất.",
        "🚚 [THÔNG BÁO GIAO HÀNG] Xe tải xưởng đã xuất phát chở hàng nội thất tới công trình. Nhờ đội lắp đặt chuẩn bị mặt bằng!",
        "💰 [NHẮC THANH TOÁN ĐỢT 2] Hàng nội thất đã hoàn thiện 100% tại xưởng, kính nhờ Quý khách thanh toán đợt 2 để tiến hành lắp đặt.",
    };
}
