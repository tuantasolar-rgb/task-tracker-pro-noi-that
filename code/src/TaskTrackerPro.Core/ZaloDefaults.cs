namespace TaskTrackerPro.Core;

/// <summary>
/// R1 — Mẫu nhắc Zalo mặc định (S16, Q-Z5 spec V2.1): 5 mẫu, mọi mẫu dùng placeholder {…}.
/// Nguồn thật duy nhất cho seed ReminderTemplates + nút [Khôi phục mẫu mặc định].
/// Mẫu 5 theo cấu trúc 5 mục Q-T3 (mỗi mục 1 dòng, placeholder tự điền từ dữ liệu hôm nay).
/// </summary>
public static class ZaloDefaults
{
    /// <summary>Khóa ổn định nhận diện 5 mẫu mặc định (STD-N8, việc 128): Slug là
    /// hằng số, KHÔNG đổi khi Admin đổi tên mẫu — seed ghi Slug vào DB, mọi chỗ
    /// nhận diện mẫu 3/4/5 so bằng Slug, không so Name.</summary>
    public const string MeasureSlug = "nhac-lich-do-dac";
    public const string DeliverySlug = "bao-xuat-xuong";
    public const string PaymentReminderSlug = "nhac-thanh-toan";
    public const string ContractSummarySlug = "tom-tat-hop-dong";
    public const string EndOfDaySlug = "bao-cao-cuoi-ngay";

    public static readonly (string Name, string Text, string Slug)[] Templates =
    {
        ("⏰ Nhắc lịch đo đạc & chốt 3D",
         "⏰ [NHẮC LỊCH ĐO ĐẠC] KTS & Giám sát vui lòng có mặt đúng giờ tại công trình {Tên dự án} để kiểm tra kích thước thực tế trước khi sản xuất.",
         MeasureSlug),
        ("🚚 Báo xuất xưởng & giao hàng",
         "🚚 [THÔNG BÁO GIAO HÀNG] Xe tải xưởng đã xuất phát chở hàng nội thất tới công trình {Tên dự án}. Nhờ đội lắp đặt chuẩn bị mặt bằng!",
         DeliverySlug),
        ("💰 Nhắc thanh toán theo tiến độ",
         "💰 [NHẮC THANH TOÁN ĐỢT {Số đợt}] Hàng nội thất đã hoàn thiện {% hoàn thiện} tại xưởng, kính nhờ Quý khách thanh toán đợt {Số đợt} ({Số tiền đợt}) để tiến hành lắp đặt.",
         PaymentReminderSlug),
        ("📄 Gửi tóm tắt hợp đồng",
         "📄 [TÓM TẮT HỢP ĐỒNG] Công trình {Tên dự án} — Hợp đồng {Mã hợp đồng}, tổng giá trị {Tổng giá trị}, phụ lục đã duyệt {Số tiền phụ lục}, thanh toán {Số đợt} đợt ({Lịch đợt}). Cảm ơn Quý khách đã tin tưởng!",
         ContractSummarySlug),
        ("📋 Báo cáo tiến độ cuối ngày",
         "📋 [BÁO CÁO TIẾN ĐỘ CUỐI NGÀY]\n1. Công trình: {Tên dự án}\n2. Khối lượng hoàn thành hôm nay: {Khối lượng hoàn thành hôm nay}\n3. Kế hoạch ngày mai: {Kế hoạch ngày mai}\n4. Vướng mắc / Tồn đọng & Giải pháp xử lý: {Vướng mắc / Tồn đọng & Giải pháp xử lý}\n5. Đánh giá tiến độ: {Đánh giá tiến độ}",
         EndOfDaySlug),
    };

    /// <summary>
    /// Chữ mặc định cũ — CHỈ dùng để migration nhận biết mẫu nào người dùng
    /// chưa sửa: mẫu trong DB có Text đúng 1 trong các chữ này thì được cập nhật sang
    /// chữ mới; mẫu đã sửa tay (Text khác mọi chữ cũ) thì giữ nguyên (Q-Z5).
    /// 3 chữ đầu là mẫu 1–3 mặc định cũ (V2-14); chữ thứ 4 là mẫu 5 cũ (việc 125,
    /// seed trước khi thêm placeholder mục 4 — L-09 mục R14, việc 130 W4);
    /// chữ thứ 5 là mẫu 4 cũ (trước vòng W1 việc 130 — chưa có placeholder
    /// {Số tiền phụ lục}).
    /// </summary>
    public static readonly string[] OldDefaultTexts =
    {
        "⏰ [NHẮC LỊCH ĐO ĐẠC] KTS & Giám sát vui lòng có mặt đúng giờ tại công trình để kiểm tra kích thước thực tế trước khi sản xuất.",
        "🚚 [THÔNG BÁO GIAO HÀNG] Xe tải xưởng đã xuất phát chở hàng nội thất tới công trình. Nhờ đội lắp đặt chuẩn bị mặt bằng!",
        "💰 [NHẮC THANH TOÁN ĐỢT 2] Hàng nội thất đã hoàn thiện 100% tại xưởng, kính nhờ Quý khách thanh toán đợt 2 để tiến hành lắp đặt.",
        OldTemplate5Text,
        OldTemplate4Text,
    };

    /// <summary>Text mẫu 4 cũ (trước vòng W1 việc 130): giống hệt text mới trong
    /// <see cref="Templates"/>, chỉ khác chưa có placeholder " {Số tiền phụ lục}".
    /// DB đã seed chữ này được migration cập nhật lên text mới (đủ placeholder);
    /// mẫu 4 người dùng đã sửa tay (Text khác chữ này) thì giữ nguyên.</summary>
    public const string OldTemplate4Text =
        "📄 [TÓM TẮT HỢP ĐỒNG] Công trình {Tên dự án} — Hợp đồng {Mã hợp đồng}, tổng giá trị {Tổng giá trị}, thanh toán {Số đợt} đợt ({Lịch đợt}). Cảm ơn Quý khách đã tin tưởng!";

    /// <summary>Text mẫu 5 cũ (việc 125): giống hệt text mới trong <see cref="Templates"/>,
    /// chỉ khác mục 4 không có placeholder " {Vướng mắc / Tồn đọng &amp; Giải pháp xử lý}".
    /// DB đã seed chữ này được migration cập nhật lên text mới (đủ placeholder);
    /// mẫu 5 người dùng đã sửa tay (Text khác chữ này) thì giữ nguyên.</summary>
    public const string OldTemplate5Text =
        "📋 [BÁO CÁO TIẾN ĐỘ CUỐI NGÀY]\n1. Công trình: {Tên dự án}\n2. Khối lượng hoàn thành hôm nay: {Khối lượng hoàn thành hôm nay}\n3. Kế hoạch ngày mai: {Kế hoạch ngày mai}\n4. Vướng mắc / Tồn đọng & Giải pháp xử lý:\n5. Đánh giá tiến độ: {Đánh giá tiến độ}";
}
