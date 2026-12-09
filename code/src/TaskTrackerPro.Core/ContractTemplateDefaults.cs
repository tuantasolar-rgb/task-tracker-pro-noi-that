namespace TaskTrackerPro.Core;

/// <summary>
/// R1 — Mẫu hợp đồng chuẩn seed mặc định (S6 / S14).
/// TOÀN VĂN Phần 1 của MAU-HOP-DONG-CHUAN-V2-1.md (việc 105, Giám đốc duyệt 13:50 09/12/2026),
/// sao chép nguyên văn, không sửa chữ. Điều 7 giữ dạng khung chờ xưởng điền; lịch thanh toán
/// mặc định 3 đợt qua placeholder {Lịch thanh toán} (40/40/20 là lịch mặc định ở S12/S14,
/// không phải chữ cứng trong mẫu); KHÔNG có câu "đặt cọc 50%" (mặc định cũ V2 đã bỏ).
/// Nguồn thật duy nhất để nút [Khôi phục mẫu chuẩn] (S6) dùng lại.
/// </summary>
public static class ContractTemplateDefaults
{
    public const string StandardName = "Mẫu hợp đồng chuẩn";

    public const string Standard = """
        # PHẦN 1 — VĂN BẢN MẪU (seed vào S6, Admin sửa được)

        ## HỢP ĐỒNG THI CÔNG NỘI THẤT

        Số: {Mã hợp đồng} — Căn cứ Báo giá số {Mã báo giá}

        **Căn cứ:**
        - Báo giá số {Mã báo giá} ngày {Ngày báo giá} đã được Bên B xác nhận;
        - Thỏa thuận giữa hai bên về việc thi công nội thất cho công trình {Tên công trình};
        - Luật Giao dịch điện tử 2023 (Điều 8, 11) về giá trị pháp lý của biên bản nghiệm thu điện tử trong app.

        **BÊN A — BÊN THI CÔNG:**
        - Tên công ty: {Tên công ty}
        - Địa chỉ: {Địa chỉ công ty}
        - Liên hệ: {Liên hệ công ty}
        - Mã số thuế: {Mã số thuế bên A — điền tay}
        - Đại diện: {Đại diện bên A — điền tay} — Chức vụ: {Chức vụ đại diện bên A — điền tay}

        **BÊN B — KHÁCH HÀNG (CHỦ ĐẦU TƯ):**
        - Họ tên: {Tên khách hàng}
        - Địa chỉ: {Địa chỉ khách hàng}
        - Điện thoại: {Số điện thoại khách hàng}
        - Mã số thuế / CCCD: {Mã số thuế bên B — điền tay}

        Hai bên thỏa thuận ký hợp đồng thi công nội thất với các điều khoản sau:

        ### Điều 1. Đối tượng hợp đồng

        1.1. Bên A nhận thi công nội thất cho công trình {Tên công trình} theo đúng hạng mục trong bảng phụ lục khối lượng kèm theo (lấy từ Báo giá số {Mã báo giá}):

        {Bảng hạng mục}

        1.2. Vật tư sử dụng theo đúng chủng loại, quy cách trong báo giá đã duyệt. Vật tư thay đổi (nếu có) chỉ thực hiện qua phụ lục phát sinh (Điều 5).

        ### Điều 2. Giá trị hợp đồng

        2.1. Tổng giá trị hợp đồng: **{Tổng giá trị}** (Bằng chữ: *{Tổng bằng chữ}*).

        2.2. Giá trên đã bao gồm thuế VAT theo từng hạng mục: mặc định **10%**; hạng mục thuộc diện giảm áp dụng **8%** theo NQ 204/2025/QH15 + NĐ 174/2025/NĐ-CP (mức giảm 8% hết hạn 31/12/2026 — từ 01/01/2027 quay lại 10% nếu không có văn bản gia hạn).

        2.3. Giá trị hợp đồng chỉ thay đổi khi có phụ lục phát sinh đã duyệt (Điều 5). Mọi thay đổi khác phải được hai bên xác nhận bằng văn bản.

        ### Điều 3. Lịch thanh toán

        3.1. Bên B thanh toán cho Bên A theo lịch sau (mặc định 3 đợt — cấu hình được số đợt + % + mốc thi công):

        {Lịch thanh toán}

        3.2. Đợt 1 (tạm ứng) thanh toán khi ký hợp đồng. Đợt cuối thanh toán khi nghiệm thu bàn giao. Mỗi đợt Bên B xác nhận [Đã thu tiền] kèm ngày thu + phương thức thanh toán.

        3.3. Số tiền mỗi đợt = % đợt × Tổng giá trị hợp đồng (Điều 2.1). Trường hợp có phụ lục phát sinh, tổng giá trị tính theo Điều 5.2.

        ### Điều 4. Tiến độ thi công và nghiệm thu

        4.1. Tiến độ thi công theo kế hoạch đã thống nhất trong app (bảng tiến độ Gantt của công trình). Ngày bắt đầu: {Ngày bắt đầu — điền tay}. Ngày bàn giao dự kiến: {Ngày bàn giao — theo Gantt}.

        4.2. Nghiệm thu thực hiện trong app theo từng giai đoạn thi công (8 giai đoạn: Khảo sát + đo đạc · Thiết kế · Báo giá + chốt vật tư · Đặt hàng + sản xuất/xuất kho · Thi công thô · Lắp đặt nội thất gỗ · Hoàn thiện · Nghiệm thu + bàn giao). Nghiệm thu bàn giao cuối cùng kèm biên bản điện tử trong app; biên bản có giá trị làm bằng chứng theo Luật Giao dịch điện tử 2023 (Điều 8, 11).

        4.3. Điều khoản thanh toán riêng (từ báo giá): {Điều khoản thanh toán}

        4.4. Không bao gồm: {Không bao gồm}

        ### Điều 5. Phụ lục phát sinh

        5.1. Hạng mục làm thêm hoặc điều chỉnh sau khi ký hợp đồng được quản lý bằng phụ lục phát sinh (mã PL-000001...). Phụ lục chỉ có hiệu lực khi được hai bên duyệt.

        5.2. Khi phụ lục được duyệt, giá trị phát sinh (tăng hoặc giảm) tự động cộng vào tổng doanh thu thực tế của công trình, và Bên A thông báo xác nhận lên nhóm Zalo dự án.

        ### Điều 6. Quyền và nghĩa vụ hai bên

        6.1. **Bên A:** thi công đúng hạng mục, chủng loại vật tư và tiến độ đã thống nhất; cập nhật % hoàn thành và ảnh Trước/Trong/Sau theo từng việc trong app; thông báo kịp thời khi có vướng mắc ảnh hưởng tiến độ.

        6.2. **Bên B:** thanh toán đúng lịch (Điều 3); tạo điều kiện mặt bằng thi công; xác nhận nghiệm thu trong app theo từng giai đoạn (Điều 4.2).

        6.3. Mỗi phiếu xuất kho vật tư cho công trình này gắn với việc thi công cụ thể trong app (để hạch toán giá vốn theo việc).

        ### Điều 7. Điều khoản chung — [XƯỞNG BỔ SUNG]

        *[Chưa có văn bản trên đĩa — xưởng bổ sung trước khi dùng mẫu này làm văn bản ký chính thức. Các mục cần có: bảo hành (kết cấu 24 tháng, phụ kiện 12 tháng — số đã chốt §3.A, áp dụng khi tính năng bảo hành làm ở V2.1+); phạt chậm thanh toán / chậm bàn giao (mức % + cách tính); bất khả kháng; giải quyết tranh chấp (thương lượng → tòa án có thẩm quyền); chấm dứt hợp đồng; số bản hợp đồng + hiệu lực.]*

        ---

        **ĐẠI DIỆN BÊN A** (Ký, ghi rõ họ tên, đóng dấu nếu có)

        Ngày ký: {Ngày ký}

        **BÊN B — KHÁCH HÀNG** (Ký, ghi rõ họ tên)

        Ngày ký: {Ngày ký}

        *(Ký tay trên giấy — không ký điện tử ở V2.1. Đính kèm ảnh/scan hợp đồng đã ký khi chuyển trạng thái "Đã ký" trong app.)*
        """;
}
