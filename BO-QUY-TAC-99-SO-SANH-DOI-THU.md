# SO SÁNH ĐỐI THỦ — VIỆC 99 (09/12/2026)

- Mục đích: đối chiếu 7 đối thủ (1Office, FastWork, Base.vn, MISA AMIS, KiotViet, Buildertrend, ClickUp) theo 8 trục nghiệp vụ của tài liệu "Bản Quy tắc Nghiệp vụ & Kiến trúc Liên kết Hệ thống — Nội Thất Kiến Tạo ERP" V1.0 (09/12/2026), để tổng hợp thành Bộ Quy Tắc Mới.
- Phương pháp: dùng lại số liệu đã kiểm chứng trong `NGHIEN-CUU-LAI-95.md` (việc 95) và `NGHIEN-CUU-LIEN-TUC.md` (Đợt 1–7) khi đủ; chỉ tìm thêm trên web công khai (trang hãng/help center) cho chỗ còn thiếu. Nguồn mới kiểm ngày 09/12/2026, ghi URL ở cuối file. Không clone/cài/chạy code, không đăng nhập, không paywall/captcha. Chỗ nào không tìm được nguồn thì ghi rõ "chưa xác minh được", không đoán.
- Đối thủ trực tiếp vs gián tiếp (theo Đợt 6): 5 hãng VN (1Office, FastWork, Base.vn, MISA AMIS, KiotViet) là SaaS quản trị chung — **không hãng nào làm chuỗi Xưởng→Kho→Công trình→Khách hàng, không có BOM/hao hụt hay nghiệm thu công trình** — nên chúng là đối thủ gián tiếp cho các trục quản trị chung (nhắc việc, vai trò, kho, báo cáo); đối thủ trực tiếp cho trục thi công/báo giá/bảo hành vẫn là Buildertrend (+ Procore, dùng làm tham chiếu phụ cho trục 4).

## Trục 1 — Đợt thanh toán / đặt cọc

| Đối thủ | Cách làm | Nguồn |
|---|---|---|
| Buildertrend | **Payment Schedule tùy chỉnh hoàn toàn** (chỉ job Fixed Price): chia tổng hợp đồng thành N đợt (draw) tùy ý, % từng đợt tự đặt, gắn từng đợt với mốc lịch trình, tự sinh draft invoice; đặt được lịch mặc định cấp tài khoản (Company Settings → Invoices → Payment schedule). Không có tỉ lệ cố định nào. | helpcenter.buildertrend.net/s/article/Invoice-Overview (kiểm 09/12/2026) |
| Chuẩn ngành remodel (Mỹ, tham chiếu) | Đợt gắn milestone: đặt cọc 10–15% khi ký, 25% khi phá dỡ xong, 25% khi thô xong, 25% khi lắp tủ/bếp, 10% khi punch list, 5% khi nghiệm thu cuối. Ví dụ thực tế (Basements Plus): 20/20/20/30/10 — thu 90% trước khi xong. | launchadvisor.co (bài so sánh 04/2026, kiểm 09/12/2026) |
| 1Office / FastWork / Base.vn / MISA AMIS / KiotViet / ClickUp | Không có module hợp đồng thi công / lịch thanh toán theo đợt — ngoài phạm vi (quản trị văn phòng chung / bán lẻ). | Đợt 6, bảng đối thủ |
| Tài liệu ERP mới | 40/40/20 cố định: Đợt 1 tạm ứng 40% – Đợt 2 giao hàng tại xưởng 40% – Đợt 3 nghiệm thu 20%. | Tài liệu gốc §2.2 + bảng tham số 01 |
| TTP đã duyệt (V2, 08/12) | Đặt cọc mặc định 50% khi ký + 50% khi nghiệm thu, sửa được từng đợt. | THIET-KE-UI-V2-15.md (V2-3) |

**Kết luận trục 1:**
- Đa số (đối thủ trực tiếp duy nhất có tính năng này): **không quy định tỉ lệ cố định — cho cấu hình N đợt gắn milestone**, giữ lại % cuối khi nghiệm thu. Chuẩn ngành đặt cọc chỉ 10–25%, không 40–50%.
- Tài liệu ERP mới đi khác chuẩn chung ở 2 điểm: (a) tỉ lệ cố định 40/40/20 thay vì cấu hình được; (b) tạm ứng 40% cao hơn chuẩn ngành (10–25%) — thu tiền sớm tốt cho dòng tiền xưởng, nhưng khách khó chấp nhận hơn và không có đợt giữ lại sau nghiệm thu (đợt 3 là 20% *khi* nghiệm thu, không còn phần giữ sau bàn giao để xử lý lỗi).
- TTP đã duyệt (50/50) cũng khác chuẩn chung — còn đơn giản hơn ERP mới (chỉ 2 đợt, không có đợt giữa "giao hàng tại xưởng"). Cả hai đều cần bổ sung: **cho cấu hình số đợt + % từng đợt + gắn mốc thi công** (mẫu Buildertrend), giữ mặc định để Chủ tịch chốt (40/40/20 hay 50/50 chỉ là giá trị mặc định, không phải cấu trúc cứng).

## Trục 2 — VAT mặc định

| Đối thủ | Cách làm | Nguồn |
|---|---|---|
| Luật VN (áp cho mọi hãng VN) | Thuế suất chuẩn **10%** (Luật Thuế GTGT 48/2024/QH15). Mức **8% chỉ là giảm tạm thời 01/07/2025–31/12/2026** (Nghị quyết 204/2025/QH15 + Nghị định 174/2025/NĐ-CP), áp cho hàng hóa/dịch vụ đang chịu 10% trừ viễn thông, tài chính, BĐS, kim loại, khai khoáng, hàng chịu thuế TTĐB. **Từ 01/01/2027 quay lại 10% nếu không có văn bản gia hạn.** | thuvienphapluat.vn (Công văn 23020/CHQ-NVTHQ; bài "Thuế GTGT 8% năm 2026"); wna.global; jpa.vn — kiểm 09/12/2026 |
| 1Office / FastWork / Base.vn / MISA AMIS / KiotViet / ClickUp / Buildertrend | Chưa xác minh được hãng nào đặt VAT mặc định công khai — thuế suất là cấu hình theo từng hóa đơn/báo giá, không phải tính năng so sánh được. | — |
| Tài liệu ERP mới | "8% (hoặc 10% tùy chọn)" — bảng tham số 02. | Tài liệu gốc §IV-02 |
| TTP đã duyệt (V2, 08/12) | VAT mặc định **10%**, sửa được từng báo giá. | THIET-KE-UI-V2-15.md (V2-3) |

**Kết luận trục 2:**
- **TTP đã duyệt là đúng chuẩn dài hạn.** Tài liệu ERP mới đúng cho năm 2026 nhưng có hạn dùng: mặc định 8% cứng sẽ sai từ 01/01/2027 (khi mức giảm hết hạn) — và không phải mọi hạng mục nội thất đều thuộc diện giảm (phụ lục loại trừ của Nghị định 174).
- Đề xuất cho Bộ Quy Tắc Mới: mặc định **10%**, cho chọn 8% theo từng dòng/hạng mục thuộc diện giảm, kèm ghi chú "mức giảm 8% hết hạn 31/12/2026 — kiểm tra văn bản mới trước khi dùng sau ngày này". Không chốt 8% làm mặc định công ty.

## Trục 3 — Thời điểm trừ tồn kho

| Đối thủ | Cách làm | Nguồn |
|---|---|---|
| KiotViet (help chính thức) | **Trừ tồn khi phiếu ở trạng thái Hoàn thành, không trừ khi Lưu tạm.** Phiếu xuất dùng: Lưu tạm → tồn chưa bị trừ; Hoàn thành → giảm tồn theo số lượng × giá vốn, ghi chi phí. Bán hàng: hoàn tất hóa đơn → tự động trừ tồn tại kho đã chọn. Hủy phiếu đã hoàn thành → cộng lại tồn. | kiotviet.vn/huong-dan-su-dung-kiotviet/salon-hang-hoa/xuat-dung/ (kiểm 09/12/2026) |
| Procore Materials | Xuất vật tư ra công trường theo phiếu xuất (gắn vị trí/công việc); PO phát hành cập nhật ngân sách ngay. | NGHIEN-CUU-LIEN-TUC.md Đợt 4 |
| Buildertrend | **Không phải hệ kho — không theo dõi tồn kho hiện có** (chỉ PO gắn ngân sách từng job). | NGHIEN-CUU-LIEN-TUC.md Đợt 4 |
| Tài liệu ERP mới | "Khi lập phiếu xuất kho" (bảng tham số 03) + chuỗi 5 bước: ký hợp đồng → **tự động lập PXK trừ tồn** các mã vật tư liên kết. | Tài liệu gốc §IV-03 + §III bước 2 |
| TTP đã duyệt (V1.3/V2) | Tồn = Tồn đầu + Nhập − Xuất; phiếu đã lưu không sửa/không xóa (sai thì phiếu điều chỉnh ngược); chặn xuất vượt tồn; phiếu xuất gắn việc thi công cụ thể + người nhận. V2: báo giá duyệt → tự sinh phiếu XK (bấm tay ở pha 1). | THIET-KE-UI-V2-15.md; Đợt 4 |

**Kết luận trục 3:**
- Chuẩn chung (KiotViet): **phân biệt "lập phiếu" và "hoàn thành phiếu" — chỉ trừ tồn khi hoàn thành**, phiếu nháp không trừ; hủy phiếu hoàn thành thì cộng lại. Tài liệu ERP mới ghi "khi lập phiếu xuất kho" là mơ hồ — phải ghi rõ là khi hoàn thành phiếu.
- Điểm khác lớn hơn: ERP mới trừ tồn **ngay khi ký hợp đồng** (tự động lập PXK ở bước 2), tức trừ trước cả khi sản xuất/xuất thật. Không đối thủ nào làm vậy — KiotViet trừ khi xuất thật; Procore trừ khi xuất ra công trường. Trừ sớm làm tồn ảo thấp, chặn vật tư cho công trình khác trước cả khi xưởng bắt đầu làm, và đẩy chi phí vật tư vào P&L sai thời điểm.
- Tài liệu ERP mới đã có cơ chế đúng cho việc này mà không dùng tới: **giữ chỗ (reservation)** — "Tồn khả dụng = Tồn cuối − Đang giữ chỗ cho Báo giá" (§3.1). Đề xuất: ký hợp đồng → chỉ **giữ chỗ** (không trừ tồn); trừ tồn khi phiếu xuất **Hoàn thành** (lúc xuất thật). Giữ nguyên quy tắc TTP: phiếu đã lưu không sửa, chặn xuất vượt tồn.

## Trục 4 — Cảnh báo biên lợi nhuận

| Đối thủ | Cách làm | Nguồn |
|---|---|---|
| Procore | Ngân sách vs chi phí thực tế theo cost code, cột over/under; **lợi nhuận phải tự đưa vào ngân sách thành 1 dòng** (không tự tính biên %); biên thật chỉ biết khi nối QuickBooks + payroll (chi phí đã trả + nhân công). Không có cảnh báo ngưỡng biên %. | procore.com/fc/purchase-order; community.procore.com (bài phân tích profit) — kiểm 09/12/2026 |
| Buildertrend | Budget vs actual + job costing theo thời gian thực; PO phát hành cập nhật ngân sách ngay; không có cảnh báo ngưỡng biên %. | helpcenter.buildertrend.net (Invoices); NGHIEN-CUU-LIEN-TUC.md Đợt 5 |
| KiotViet | Báo cáo lợi nhuận gộp + tỷ suất lợi nhuận theo nhóm hàng (hiển thị, không cảnh báo ngưỡng). | kiotviet.vn (Phân tích kinh doanh) — kiểm 09/12/2026 |
| 1Office / FastWork / Base.vn / MISA AMIS / ClickUp | Không có cảnh báo biên lợi nhuận % — ngoài phạm vi (quản trị chung; AMIS có báo cáo doanh thu/chi phí hỗ trợ CEO, không cảnh báo ngưỡng). | Trang hãng các hãng, kiểm 09/12/2026 |
| Tài liệu ERP mới | **Tự động cảnh báo khi biên lợi nhuận gộp < 22%** (bảng tham số 04; P&L: Doanh thu = HĐ chính + phụ lục duyệt; Giá vốn = vật tư từ PXK + nhân công). | Tài liệu gốc §6 + §IV-04 |
| TTP đã duyệt | Chưa có module Tài chính/P&L — tài chính là V2.1+ (Đợt 4); chưa có ngưỡng biên nào. | THIET-KE-UI-V2-15.md; Đợt 4 |

**Kết luận trục 4:**
- **Không đối thủ nào trong 7 hãng có cảnh báo ngưỡng biên lợi nhuận % tự động.** Chuẩn chung là hiển thị ngân sách vs thực tế (Procore/Buildertrend) và để người đọc tự kết luận; Procore còn không tự tính biên — phải đưa lợi nhuận vào làm 1 dòng ngân sách.
- Ngưỡng 22% của tài liệu ERP mới là **chính sách nội bộ của công ty, không phải chuẩn ngành** — không có nguồn đối thủ nào xác nhận 22% là ngưỡng đúng. (Tham chiếu: biên ròng thi công Mỹ chỉ 5–6% theo trang Procore; biên gộp nội thất VN chưa có số công khai để đối chiếu — không đoán.)
- Đề xuất cho Bộ Quy Tắc Mới: giữ tính năng cảnh báo biên (đi trước đối thủ, có giá trị thật), nhưng ghi rõ 22% là **tham số công ty tự chốt sau khi đối chiếu số liệu thật của xưởng** (doanh thu/giá vốn các hợp đồng đã làm), không phải chuẩn ngành; và đặt cảnh báo ở 2 mức như cảnh báo tồn (dưới 22% vàng, dưới mức nguy cấp đỏ — mức đỏ do Chủ tịch chốt), thay vì chỉ 1 ngưỡng đỏ.

## Trục 5 — Nhắc việc / quét nhắc

| Đối thủ | Cách làm | Nguồn |
|---|---|---|
| FastWork | **Nhắc việc tự động hằng ngày theo hạn** (thông báo + email); nhắc ngay khi có thay đổi (giao việc, đổi hạn, đổi nguồn lực); nhắc theo ngày/tuần/tháng. | fastwork.vn (bài giới thiệu AI Assistant); accgroup.vn (review FastWork Work+) — kiểm 09/12/2026 |
| MISA AMIS Công việc | Tự động nhắc deadline + **cảnh báo trễ hạn/sắp đến hạn real-time**; AI cảnh báo rủi ro 24/24, phát hiện điểm nghẽn. | amis.misa.vn/amis-cong-viec/ — kiểm 09/12/2026 |
| Base.vn | Thông báo tức thời mọi thay đổi (giao việc, nhắc việc, cảnh báo chậm trễ, bình luận). | NGHIEN-CUU-LAI-95.md §1.3 |
| ClickUp | Nhắc theo **ngày/giờ đến hạn do người dùng đặt** (nhắc đúng hạn, trước 10 phút, trước 1 giờ, tùy chỉnh, hoặc không nhắc); automation nhắc khi trạng thái đổi. Không có giờ quét cố định. | help.clickup.com (Create a reminder; Reminders card) — kiểm 09/12/2026 |
| 1Office (1WORK) | Nhắc theo sự kiện: người duyệt được nhắc khi hồ sơ tới bước của mình; cảnh báo workload quá tải. Không có giờ quét cố định. | 1office.vn/overview-1work — kiểm 09/12/2026 |
| Buildertrend | Thông báo email khi có thay đổi (hóa đơn, proposal, change order); chi tiết giờ quét chưa xác minh được. | helpcenter.buildertrend.net; buildertrend.com — kiểm 09/12/2026 |
| KiotViet | Cảnh báo hàng sắp hết / tồn nhiều (cảnh báo kho, không phải nhắc việc). | kiotviet.vn — kiểm 09/12/2026 |
| Tài liệu ERP mới | **Quét 17:30 hằng ngày** (và trước hạn 24h); bot quét toàn hệ thống tìm việc sắp đến hạn/quá hạn, gửi @tên người phụ trách vào đúng nhóm dự án. | Tài liệu gốc §5 + §IV-06 |
| TTP đã duyệt (V2-15, hạng 2) | Nhắc trong app, quy tắc R1–R5: **R1 việc quá hạn → nhắc người được giao + Quản lý lúc 07:00 hằng ngày** (1 lần/việc/ngày); R2 chờ nghiệm thu >3 ngày → Quản lý; R3 báo giá sắp hết hiệu lực ≤3 ngày → Quản lý; R4 vật tư nguy cấp → Quản lý. Chỉ thông báo trong app, không email/SMS/push. | THIET-KE-UI-V2-15.md §D1 |

**Kết luận trục 5:**
- Đa số đối thủ: **nhắc theo sự kiện / theo hạn, thời gian thực** — không hãng nào quét cố định 1 giờ/ngày. Giờ quét cố định là lựa chọn vận hành, không phải chuẩn tính năng.
- 17:30 của tài liệu ERP mới và 07:00 của TTP **không mâu thuẫn nhau — chúng phục vụ 2 việc khác nhau**: 07:00 nhắc đầu ngày để người ta kịp làm trong ngày (chuẩn FastWork "nhắc hằng ngày theo hạn" + AMIS "cảnh báo sắp đến hạn"); 17:30 là giờ tổng hợp cuối ngày — khớp đúng mẫu "báo cáo tiến độ cuối ngày" của tài liệu (§4.2: giám sát gửi báo cáo cuối ngày) và giờ làm việc hành chính VN.
- Đề xuất cho Bộ Quy Tắc Mới: **giữ cả hai nhịp, phân vai rõ** — 07:00 nhắc việc quá hạn/sắp đến hạn trong ngày (R1–R4 của TTP); 17:30 gửi tóm tắt cuối ngày vào nhóm Zalo dự án (tiến độ hôm nay + kế hoạch ngày mai + vướng mắc — đúng mẫu báo cáo §4.2). Không chọn 1 trong 2. Nhắc Zalo qua OA/ZNS là tầng trả phí (V2.1+) — nhắc trong app là tầng miễn phí, làm trước.

## Trục 6 — Bảo hành

| Đối thủ | Cách làm | Nguồn |
|---|---|---|
| Buildertrend | **Warranties = quản lý khiếu nại sau bàn giao** (không phải theo dõi thời hạn): tạo Claim (số claim, hạng mục, mức ưu tiên, Service Coordinator, Classification: standard/extended/out-of-scope, Follow-Up Date, lịch hẹn sửa chữa). Khách gửi claim qua cổng khách. Có trong gói Complete. **Không có trường "ngày hết hạn bảo hành", không nhắc bảo trì định kỳ tự động.** | buildertrend.com/help-article/warranty-overview/; buildertrend.com/project-management/construction-warranty/ — kiểm 09/12/2026 |
| 1Office / FastWork / Base.vn / MISA AMIS / KiotViet / ClickUp | Không có theo dõi bảo hành — ngoài phạm vi. (KiotViet có "Yêu cầu sửa chữa" cho bán lẻ, không phải bảo hành công trình.) | Trang hãng các hãng; kiotviet.vn — kiểm 09/12/2026 |
| Tài liệu ERP mới | Lưu ngày nghiệm thu bàn giao, **thời hạn bảo hành 12–24 tháng** (bảng tham số 07: "tùy chỉnh cài đặt"), nút gửi Zalo nhắc lịch bảo trì định kỳ cho khách cũ. | Tài liệu gốc §6 + §IV-07 |
| TTP đã duyệt | Bảo hành + nhắc bảo trì xếp **V2.1+** (F10); S14 chỉ có đính kèm ảnh/scan hợp đồng. Chưa có theo dõi hạn bảo hành. | NGHIEN-CUU-LAI-95.md §3 F10; Đợt 6 #9 |

**Kết luận trục 6:**
- Tài liệu ERP mới **mạnh hơn đối thủ trực tiếp duy nhất có bảo hành (Buildertrend)**: Buildertrend chỉ xử lý khiếu nại *sau khi* khách báo hỏng (reactive, không có ngày hết hạn); ERP mới theo dõi hạn chủ động (proactive: lưu ngày bàn giao + thời hạn + nhắc bảo trì định kỳ).
- 12–24 tháng là khoảng chuẩn cho nội thất VN (Đợt 6 #9 đã ghi; chưa tìm được nguồn hãng nào công bố số khác — không đối thủ nào đặt thời hạn mặc định để đối chiếu). Đề xuất: giữ 12–24 tháng nhưng **cho đặt theo từng hạng mục** (VD: kết cấu 24 tháng, phụ kiện/bản lề 12 tháng — theo chính sách bảo hành thật của xưởng, Chủ tịch chốt), và nhắc bảo trì **trước hạn 30 ngày + đúng ngày hết hạn**, không chỉ "định kỳ" chung chung.

## Trục 7 — Trạng thái báo giá / pipeline

| Đối thủ | Cách làm | Nguồn |
|---|---|---|
| Buildertrend | **Proposals: Draft → Sent → Approved / Declined** (trạng thái hiện ngay trên proposal, cập nhật tức thời từ 07/2025; thông báo đổi tên theo hành động: "Job Proposal Approved/Declined"). **Estimates là module riêng** (tách khỏi Proposals — bị review chê nhập trùng). Change Orders: Draft → Pending → Approved / Declined. | buildertrend.com/help-article/july-2025-current-product-improvements/; clickr.cloud (dataset Change Orders: approvalStatus 0 Draft, 1 Pending, 3/4 Approved, 5 Declined) — kiểm 09/12/2026 |
| 1Office / FastWork / Base.vn / MISA AMIS / KiotViet / ClickUp | Không có module báo giá thi công — ngoài phạm vi. (1CRM/Base CRM quản lý cơ hội bán hàng chung, không phải báo giá nội thất.) | Trang hãng các hãng — kiểm 09/12/2026 |
| Tài liệu ERP mới | **Chỉ 2 trạng thái: [Báo giá] và [Chốt hợp đồng].** Chuyển sang [Chốt hợp đồng] thì tự động sinh hợp đồng + PXK + hạng mục thi công + đầu việc Kanban + nhóm Zalo (chuỗi 5 bước). | Tài liệu gốc §2.1 + §III bước 2 |
| TTP đã duyệt (V2) | **Pipeline 5 cột** (Tư vấn → Khảo sát → Báo giá → Ký hợp đồng → Bàn giao) + trạng thái báo giá **Nháp → Đã gửi → Khách duyệt / Từ chối / Hết hạn**; hiệu lực báo giá 30 ngày; nhật ký tỉ lệ thắng. | THIET-KE-UI-V2-15.md (S11); Đợt 4 §3 |

**Kết luận trục 7:**
- Chuẩn chung (Buildertrend): **ít nhất 4 trạng thái** (Draft/Sent/Approved/Declined) + trạng thái chờ (Pending) cho phát sinh; tách riêng trạng thái "đã gửi nhưng chưa duyệt" khỏi "đã duyệt". Tài liệu ERP mới chỉ có 2 trạng thái là **quá thô** — mất 3 thông tin quản lý bán hàng cần: báo giá đã gửi bao lâu chưa trả lời (cần R3 nhắc), khách từ chối vì sao, báo giá hết hạn khi nào.
- **TTP đã duyệt là đúng chuẩn chung** (5 trạng thái + pipeline 5 cột, tương đương Buildertrend + thêm cột Tư vấn/Khảo sát/Bàn giao cho quy trình VN). Đề xuất: giữ nguyên mô hình TTP; 2 trạng thái của tài liệu ERP mới chỉ dùng làm **bộ lọc gộp** ("Chưa chốt" = Nháp/Đã gửi; "Đã chốt" = Khách duyệt) chứ không phải mô hình dữ liệu. Chuỗi 5 bước tự động khi chốt hợp đồng của ERP mới là tốt — khớp hướng F7 của TTP (báo giá duyệt → tự tạo dự án + phiếu XK), nhưng bước "tự động lập PXK trừ tồn" phải đổi thành "giữ chỗ" theo kết luận trục 3.

## Trục 8 — Vai trò/RBAC + KPI giá trị tồn kho + tích hợp nhắn tin nhóm

### 8a. Vai trò / RBAC

| Đối thủ | Cách làm | Nguồn |
|---|---|---|
| MISA AMIS Công việc | Vai trò **chung, không theo chức danh nghề**: cấp ứng dụng (Quản trị / Thành viên / Hạn chế), cấp phòng ban (Toàn quyền / Thành viên), cấp dự án (Toàn quyền / Thành viên / Hạn chế). | amis.misa.vn/amis-cong-viec/ — kiểm 09/12/2026 |
| Base.vn (Wework) | 3 vai trò trong dự án: **Quản lý dự án / Thành viên / Khách** + phân quyền theo người dùng (từng cá nhân) hoặc theo vai trò; Workflow phân owner/worker/follower. | resources.base.vn (bài phân quyền) — kiểm 09/12/2026 |
| FastWork | Vai trò theo nhiệm vụ: **người theo dõi / người thực hiện / người đánh giá / người xem**; phân quyền theo vai trò (nhân viên chỉ thấy dữ liệu mình, quản lý thấy đội, lãnh đạo thấy toàn công ty). | fastdo.vn; fastwork.vn — kiểm 09/12/2026 |
| 1Office (1WORK) | **Không có danh sách vai trò cố định** — phân quyền theo cá nhân/bộ phận, luồng duyệt tự thiết lập kéo-thả theo cấp. | 1office.vn/overview-1work — kiểm 09/12/2026 |
| ClickUp | Custom Roles (chỉ gói Enterprise); vai trò mặc định theo không gian/lista. | help.clickup.com — kiểm 09/12/2026 |
| KiotViet | Phân quyền theo nhân viên + **quyền xem riêng từng loại dữ liệu nhạy cảm** (VD: cột Giá vốn/Giá trị xuất ẩn nếu tài khoản không có quyền "Xem Giá vốn"). | kiotviet.vn (hướng dẫn Xuất dùng) — kiểm 09/12/2026 |
| Buildertrend | Vai trò theo người dùng trong job (chủ thầu/thợ/khách); chi tiết phân quyền chưa xác minh được. | — |
| Tài liệu ERP mới | **5 vai trò theo phòng ban/chức danh**: Giám đốc/Admin (toàn quyền + xem đủ tài chính) · Sale (xem doanh thu báo giá, **ẩn giá vốn & Lãi/Lỗ**) · KTS 3D (**ẩn toàn bộ tài chính**) · Thủ kho (xem giá nhập, **ẩn biên lợi nhuận**) · Giám sát Xưởng & Thi công (**ẩn toàn bộ tài chính**). | Tài liệu gốc §I |
| TTP đã duyệt (V1–V2) | **3 vai trò**: Quản lý/Admin (thấy toàn bộ) · Giám sát (nhập/xuất kho, quản lý việc) · Thợ (chỉ xem + cập nhật việc được giao; không thấy báo giá/hợp đồng/BOM). | THIET-KE-UI.md; THIET-KE-UI-V2-15.md |

**Kết luận trục 8a:**
- Chuẩn chung: **vai trò chung (quản trị/thành viên/khách) + bật/tắt quyền xem từng loại dữ liệu** — không hãng nào dùng danh sách vai trò cố định theo chức danh nghề như ERP mới. Nhưng 5 vai trò của ERP mới **đúng với thực tế xưởng 5–20 người** (mỗi người 1 chức danh rõ), và điểm mạnh nhất của nó — **ẩn giá vốn/biên lợi nhuận theo vai trò** — có mẫu đối thủ: KiotViet ẩn cột Giá vốn nếu không có quyền "Xem Giá vốn".
- **TTP 3 vai trò là đúng cho đội nhỏ nhưng thiếu tầng giữa**: TTP chỉ có "thấy toàn bộ" (Quản lý) hoặc "không thấy module" (Thợ) — không có vai trò "Sale xem doanh thu nhưng ẩn giá vốn" hay "Thủ kho xem giá nhập nhưng ẩn biên". Đề xuất: giữ 3 vai trò làm mặc định, **thêm 2 vai trò Sale + Thủ kho khi xưởng lớn lên** (nâng cấp, không phá cấu trúc), và bổ sung quy tắc ẩn tài chính theo vai trò (Sale ẩn giá vốn/Lãi-Lỗ; Thủ kho ẩn biên) — lấy mẫu KiotViet. Vai trò phải cho Admin sửa tên/thêm vai trò, không hard-code 5 cái.

### 8b. KPI "giá trị tồn kho"

| Đối thủ | Cách làm | Nguồn |
|---|---|---|
| KiotViet | **Có — báo cáo "Giá trị kho" chuẩn**: Giá trị tồn kho = Số lượng tồn × Giá vốn; giá vốn tính theo **bình quân gia quyền** (mỗi lần nhập tính lại). Báo cáo Phân tích → Hàng hóa → Tồn kho hiện số mặt hàng, số lượng tồn, giá trị tồn kho, top hàng theo giá trị. | kiotviet.vn/wiki-ki-ot-viet/bao-cao-wiki/bao-cao-gia-tri-kho/; kiotviet.vn (cách tính giá vốn) — kiểm 09/12/2026 |
| Procore | Materials: tồn kho + giá trị trong 360 Reporting (thêm cột Materials, 11/2026). | NGHIEN-CUU-LIEN-TUC.md Đợt 4 |
| Buildertrend / 1Office / FastWork / Base.vn / AMIS / ClickUp | Không có KPI giá trị tồn kho (không có kho). | — |
| Tài liệu ERP mới | KPI Dashboard: **"Giá trị tồn kho thực tế"** (kèm cảnh báo mã dưới định mức). | Tài liệu gốc §II-1 |
| TTP đã duyệt | **V2-14 đã bỏ KPI này vì ước lượng sai lệch** (theo giao việc 99). V1.3 đã ghi đơn giá nhập trên phiếu nhập — dữ liệu tính giá trị đã có sẵn từ pha 1. | Giao việc 99; Đợt 4 §2 (pha 2: "giá trị tồn kho theo đơn giá nhập") |

**Kết luận trục 8b:**
- **Tài liệu ERP mới đúng chuẩn chung** — KiotViet và Procore đều có KPI giá trị tồn kho; đây là chỉ số kho cơ bản, không phải ý riêng.
- Việc V2-14 bỏ KPI này cần xem lại: KiotViet chứng minh giá trị tồn kho **không phải ước lượng** — nó tính chính xác từ số lượng tồn × giá vốn bình quân gia quyền, và TTP đã có đơn giá nhập trên phiếu nhập từ V1.3 (đủ dữ liệu để tính đúng công thức KiotViet). Đề xuất: **khôi phục KPI giá trị tồn kho ở V2.1 (module Tài chính)**, tính theo bình quân gia quyền như KiotViet, kèm lưu ý: giá trị chỉ đúng khi phiếu nhập ghi đủ đơn giá nhập (phải bắt buộc nhập đơn giá ở phiếu nhập — hiện V1.3 ghi đơn giá nhập nhưng chưa rõ có bắt buộc không; spec V2.1 phải ghi rõ).

### 8c. Tích hợp nhắn tin nhóm (Zalo / Teams / Slack)

| Đối thủ | Cách làm | Nguồn |
|---|---|---|
| Buildertrend | Messages nội bộ + Client Portal (khách xem tiến độ/ảnh/duyệt/ký/trả tiền trong portal). Không Zalo. | NGHIEN-CUU-LIEN-TUC.md Đợt 5 |
| Base.vn | Base Message (chat nội bộ) + thông báo tức thời. Không Zalo. | NGHIEN-CUU-LAI-95.md §1.3 |
| 1Office / FastWork / AMIS / ClickUp | Chat/thảo luận nội bộ trong app; ClickUp nối Slack/Teams. Không Zalo. | Trang hãng các hãng |
| KiotViet | Không có nhắn tin nhóm. | — |
| Tài liệu ERP mới | **Tự động tạo Nhóm Zalo Dự án khi ký hợp đồng** (đặt tên [CT-2026] Tên dự án - Tên KH, phân quyền thành viên theo vai trò) + bot nhắc @người phụ trách + mẫu gửi nhanh 1 chạm + **webhook đẩy JSON ra Zalo thật** (n8n/Make/GAS/Zalo OA/ZCA). | Tài liệu gốc §5 + §III bước 5 |
| TTP đã duyệt | **V2-14: không tự tạo nhóm khi ký hợp đồng.** S16 Zalo Hub chỉ là giao diện soạn tin (không gửi thật, không webhook/bot); tầng miễn phí: soạn trong app → copy/chia sẻ 1 chạm vào **nhóm Zalo tự tạo tay**. Tầng trả phí V2.1+ (tùy chọn): GMF tự tạo nhóm + ZNS nhắc khách — chỉ khi xưởng trả gói OA Tăng trưởng (~2,5tr/năm) + tin 300đ + máy chủ webhook. | THIET-KE-UI-V2-15.md (S16); Đợt 6 #7 |

**Kết luận trục 8c:**
- **Không đối thủ nào tự tạo nhóm Zalo** — Zalo là đặc thù VN; 5 hãng VN đều dùng chat nội bộ, không nối Zalo. Tự tạo nhóm Zalo chỉ làm được qua **Zalo OA GMF (trả phí)** + máy chủ webhook — Đợt 6 đã kiểm chứng, không phải tính năng miễn phí.
- **TTP đã duyệt là đúng thực tế kỹ thuật + pháp lý**: webhook đẩy dữ liệu ra Zalo thật mà không qua OA/ZNS là vi phạm điều khoản Zalo; GMF/ZNS cần OA trả phí + duyệt mẫu tin. Đề xuất: giữ nguyên 2 tầng của TTP (miễn phí: soạn + copy/chia sẻ vào nhóm tự tạo tay; trả phí V2.1+: GMF/ZNS). Quy chuẩn đặt tên nhóm [CT-2026] Tên dự án - Tên KH của tài liệu ERP mới là tốt — lấy làm quy tắc đặt tên cho cả nhóm tạo tay (không cần tự động mới áp dụng được).

## Tổng kết — 8 trục, ERP mới vs chuẩn chung vs TTP đã duyệt

| Trục | ERP mới so với chuẩn chung | TTP đã duyệt | Đề xuất cho Bộ Quy Tắc Mới |
|---|---|---|---|
| 1. Đợt thanh toán | Khác: tỉ lệ cố định 40/40/20; tạm ứng 40% cao hơn chuẩn (10–25%) | Khác: chỉ 2 đợt 50/50, còn đơn giản hơn | Cấu hình N đợt gắn milestone (mẫu Buildertrend); mặc định do Chủ tịch chốt |
| 2. VAT | Đúng cho 2026 nhưng có hạn dùng (8% hết 31/12/2026) | **Đúng chuẩn dài hạn (10%)** | Mặc định 10%; 8% chỉ theo dòng thuộc diện giảm + nhắc hết hạn |
| 3. Trừ tồn | Mơ hồ ("khi lập phiếu"); trừ ngay khi ký HĐ là khác chuẩn | Đúng hướng (phiếu + chặn vượt tồn) | Giữ chỗ khi ký HĐ; trừ tồn khi phiếu Hoàn thành (mẫu KiotViet) |
| 4. Biên lợi nhuận <22% | Không đối thủ nào có ngưỡng % — là chính sách nội bộ, không phải chuẩn | Chưa có (tài chính V2.1+) | Giữ tính năng (đi trước đối thủ); 22% là tham số công ty, thêm mức vàng/đỏ |
| 5. Quét nhắc 17:30 | Khác: quét cố định 1 giờ/ngày; đối thủ nhắc theo sự kiện/thời gian thực | **Đúng chuẩn nhắc đầu ngày (07:00)** | Giữ cả hai: 07:00 nhắc việc + 17:30 tóm tắt cuối ngày |
| 6. Bảo hành 12–24 tháng | **Mạnh hơn đối thủ** (Buildertrend chỉ xử lý khiếu nại, không theo dõi hạn) | Chưa có (V2.1+, F10) | Giữ; đặt hạn theo từng hạng mục; nhắc trước hạn 30 ngày |
| 7. Báo giá 2 trạng thái | **Quá thô** so với chuẩn (Draft/Sent/Approved/Declined) | **Đúng chuẩn** (5 trạng thái + pipeline 5 cột) | Giữ mô hình TTP; 2 trạng thái ERP chỉ làm bộ lọc gộp |
| 8a. RBAC 5 vai trò | Đúng thực tế xưởng; chuẩn chung là vai trò chung + bật/tắt quyền xem | Đúng cho đội nhỏ nhưng thiếu tầng giữa (Sale/Thủ kho) | Giữ 3 vai trò mặc định + thêm Sale/Thủ kho khi lớn lên; thêm ẩn tài chính theo vai trò |
| 8b. KPI giá trị tồn kho | **Đúng chuẩn** (KiotViet/Procore đều có) | Đã bỏ ở V2-14 — cần xem lại | Khôi phục ở V2.1, tính bình quân gia quyền (mẫu KiotViet) |
| 8c. Zalo tự tạo nhóm + webhook | Không đối thủ nào làm (cần OA trả phí) | **Đúng thực tế** (2 tầng miễn phí/trả phí) | Giữ 2 tầng TTP; lấy quy chuẩn đặt tên nhóm của ERP mới |

## Điểm tài liệu ERP mới có mà TTP chưa có (đáng lấy, ngoài 8 trục)

1. **Gợi ý vật tư từ kho khi gõ tên báo giá** (hiện mã VT, tồn khả dụng, đơn giá đề xuất) + ẩn tình trạng kho khi xuất PDF + ẩn/hiện hạng mục khi xuất — khớp hướng F7/BOM của TTP; đưa vào V2.1 (báo giá pha 2).
2. **Giữ chỗ vật tư cho báo giá đang đàm phán** (Tồn khả dụng = Tồn cuối − Đang giữ chỗ) — TTP Đợt 4 đã có khái niệm "Đã giữ" nhưng chưa có tính năng giữ chỗ; đưa vào V2.1.
3. **PO tự động từ tồn khả dụng < nhu cầu báo giá** — TTP V2.1 quyết "chỉ gợi ý, không tự tạo PO" (Đợt 4); ERP mới tự tạo. Ghi rõ điểm khác để Chủ tịch chốt (đề xuất giữ "gợi ý, không tự tạo" — PO tự tạo sai thì mua thừa vật tư thật).
4. **Mẫu báo cáo hiện trường cuối ngày** (khối lượng hôm nay → kế hoạch ngày mai → vướng mắc/giải pháp → đánh giá Đúng hạn/Nguy cơ trễ/Trễ hạn) — khớp Daily Logs của Buildertrend; TTP chưa có mẫu báo cáo chuẩn này (F3 chỉ có xem trước báo cáo tiến độ) — đưa vào V2.1.
5. **5 giai đoạn thi công chuẩn** (Đo đạc → Sản xuất → Vận chuyển → Lắp đặt → Nghiệm thu) — TTP Kanban có 8 giai đoạn; đối chiếu khi viết spec V2.1 (mẫu dự án 5 bước đã có ở Đợt 6 #5).

## Chưa xác minh được (không đoán — ghi để vòng sau kiểm)

- Hãng nào đặt VAT mặc định công khai (không hãng nào công bố — thuế là cấu hình từng hóa đơn).
- Giờ quét nhắc cụ thể của Buildertrend (chỉ biết thông báo email theo sự kiện).
- Chi tiết phân quyền vai trò của Buildertrend (chưa đọc trang help về roles).
- Ngưỡng biên lợi nhuận gộp "chuẩn" của ngành nội thất VN (không có số công khai; 22% phải đối chiếu số liệu thật của xưởng).
- Giá gói OA Zalo GMF chi tiết theo số nhóm (Đợt 6 ghi chưa tra bảng giá oa.zalo.me) — cần trước khi chốt tầng trả phí V2.1+.

## Nguồn

**Nguồn dùng lại (đã kiểm chứng các đợt trước):** `NGHIEN-CUU-LAI-95.md` (§1–§3, F1–F14); `NGHIEN-CUU-LIEN-TUC.md` (Đợt 4: dashboard/kho/báo giá; Đợt 5: Buildertrend deep-dive + review; Đợt 6: demo Nội Thất Pro OS + 5 hãng VN + BOM + Zalo 2 tầng; Đợt 7); `THIET-KE-UI-V2-15.md` (quyết V2/V2-14/V2-15: VAT 10%, đặt cọc 50%, R1–R5, 3 vai trò, pipeline 5 cột, S16 chỉ giao diện).

**Nguồn mới kiểm ngày 09/12/2026:**
- VAT 8% đến 31/12/2026: https://thuvienphapluat.vn/phap-luat/ho-tro-phap-luat/cong-van-23020chqnvthq-huong-dan-ve-viec-giam-thue-gtgt-theo-nghi-dinh-1742025ndcp-chi-tiet-ra-sao-296619.html ; https://www.wna.global/post/vietnam-vat-reduction-2026-8-percent ; https://jpa.vn/vietnam-vat-updates-2026-compliance-guide/
- KiotViet trừ tồn (Lưu tạm chưa trừ / Hoàn thành trừ tồn): https://www.kiotviet.vn/huong-dan-su-dung-kiotviet/salon-hang-hoa/xuat-dung/
- KiotViet giá trị tồn kho + giá vốn bình quân gia quyền: https://www.kiotviet.vn/wiki-ki-ot-viet/bao-cao-wiki/bao-cao-gia-tri-kho/ ; https://www.kiotviet.vn/ki-ot-viet-hien-tai-dang-ho-tro-cach-tinh-gia-von-cho-san-pham-nhu-the-nao/
- Buildertrend Payment Schedule: https://helpcenter.buildertrend.net/s/article/Invoice-Overview
- Chuẩn draw schedule ngành remodel: https://www.launchadvisor.co/guides/remodeling-business-accounting-job-costing-residential-remodeling-contractor
- Buildertrend Warranties: https://buildertrend.com/help-article/warranty-overview/ ; https://buildertrend.com/project-management/construction-warranty/
- Buildertrend proposal status: https://buildertrend.com/help-article/july-2025-current-product-improvements/
- Buildertrend change order status: https://www.clickr.cloud/developers/datasets/buildertrend-change-orders/
- 1Office 1WORK: https://1office.vn/overview-1work
- MISA AMIS Công việc (vai trò + nhắc hạn): https://amis.misa.vn/amis-cong-viec/
- ClickUp reminders: https://help.clickup.com/hc/en-us/articles/34058632971543-Create-a-reminder
- Procore PO/budget: https://www.procore.com/fc/purchase-order ; https://community.procore.com/s/question/0D52T00004yEWIFSA4/is-there-a-report-within-procore-or-has-anyone-created-a-custom-report-for-profit-analysis-that-includes-the-contract-value-plus-any-change-orders-less-the-projected-costs-of-the-project
- FastWork vai trò + nhắc hằng ngày: https://fastdo.vn/phan-mem-quan-ly-cong-viec/ ; https://accgroup.vn/phan-mem-quan-ly-cong-viec-ca-nhan-hang-ngay
- Base.vn phân quyền: https://resources.base.vn/productivity/phan-quyen-tinh-nang-quan-trong-trong-phan-mem-quan-tri/
