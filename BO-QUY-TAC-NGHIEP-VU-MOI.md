# BỘ QUY TẮC NGHIỆP VỤ MỚI — TASK TRACKER PRO (VIỆC 99)

- **§3 ĐÃ CHỐT — Chủ tịch phê duyệt 13:25 ngày 09/12/2026** (khung chính: "chốt việc nhé. hãy làm tốt"). Toàn bộ §3 duyệt theo đề xuất của Phòng. Các số đã chốt ghi trong bảng §3.A/§3.B và các mục §2 đã cập nhật [ĐÃ CHỐT].

- **Nguồn:** tài liệu Chủ tịch gửi 09/12/2026, "Bản Quy tắc Nghiệp vụ & Kiến trúc Liên kết Hệ thống — Nội Thất Kiến Tạo ERP" V1.0 (docx, 40.270 byte, sửa lần cuối 09/12/2026 05:10, người sửa cuối "Anh Tuan", trạng thái "Chờ phê duyệt & chỉnh sửa").
- **Đối chiếu:** quyết định đã duyệt của TTP — `THIET-KE-UI.md` (hồ sơ V1–V2-14, 2.430 dòng) và `THIET-KE-UI-V2-15.md` (spec V2-15 đã duyệt 10:35 09/12/2026, 531 dòng; việc 98 đang code).
- **So sánh:** 7 đối thủ (1Office, FastWork, Base.vn, MISA AMIS, KiotViet, Buildertrend, ClickUp) + Procore tham chiếu trục biên lợi nhuận.
- **Hồ sơ làm việc:** phân tích đầy đủ tài liệu gốc `BO-QUY-TAC-99-DOCX-PHAN-TICH.md` (228 dòng: 60 đoạn, 5 bảng, 29 điểm khác D1–D29); so sánh đối thủ `BO-QUY-TAC-99-SO-SANH-DOI-THU.md` (209 dòng, 8 trục, nguồn kiểm 09/12/2026).
- **Nguyên tắc viết bộ này:** (1) **Không ghi đè quyết định V2 đã duyệt** — mọi điểm khác ghi ở §3 để Chủ tịch chốt từng điểm. (2) Quy tắc viết cho phần mềm chung: tên vật tư/thương hiệu/tổ đội trong tài liệu gốc (MDF An Cường, bản lề Blum, ray Hafele, Tổ Mộc/Đá/Điện LED) chỉ là ví dụ của một công ty cụ thể, không đưa vào quy tắc chung. (3) Số liệu luật (VAT) kiểm chứng theo văn bản hiện hành, ghi rõ hạn dùng. (4) Chỗ nào chưa xác minh được thì ghi rõ, không đoán.

## 0. Cách đọc bộ quy tắc này

- Mỗi quy tắc đánh số (Q-D, Q-B, Q-K, Q-T, Q-Z, Q-F, Q-W) để Chủ tịch duyệt/chỉnh từng dòng. Q-W là quy tắc làm việc và cổng chất lượng (§7) — lệnh Chủ tịch 13:44 + 13:45 ngày 09/12/2026.
- Cột "Pha" ghi vòng làm: **V2** = đã duyệt, đang code (việc 98, không đổi trong bộ này); **V2.1** = vòng sau; **V2.1+** = vòng sau nữa / tầng trả phí.
- §3 là bảng quyết duy nhất Chủ tịch cần chốt — **đã chốt 13:25 09/12/2026**. §2 là bộ quy tắc hoàn chỉnh sau khi áp các quyết đó (các mục đã cập nhật [ĐÃ CHỐT] kèm số đã chốt).

## 1. Mô hình vận hành tổng thể

- **6 phân hệ:** (1) Dashboard điều hành; (2) Báo giá & Hợp đồng; (3) Kho vật tư; (4) Thi công & Tiến độ; (5) Zalo Group Hub; (6) Tài chính P&L & Bảo hành.
- **Luồng end-to-end 4 giai đoạn:** (1) Lập báo giá → (2) Chốt hợp đồng (chuỗi 5 bước) → (3) Thi công & phát sinh → (4) Thu tiền & bàn giao → chuyển sang bảo hành.
- **Chuỗi 5 bước khi chốt hợp đồng** (lấy từ tài liệu, đã sửa bước 2 theo kết luận trục 3 — xem §4):
  1. Soạn hợp đồng A4 theo mẫu, đọc tiền thành chữ, chia lịch thanh toán.
  2. **Giữ chỗ** vật tư liên kết cho hợp đồng (không trừ tồn — xem Q-K4).
  3. Khởi tạo hạng mục thi công trên bảng tiến độ.
  4. Sinh các đầu việc chuẩn bị sản xuất & lắp đặt trên Kanban.
  5. Tạo nhóm Zalo dự án theo quy chuẩn đặt tên (tạo tay ở V2 — xem Q-Z2; tự động chỉ ở tầng trả phí V2.1+).
- **Điều kiện chuyển bước:** báo giá → hợp đồng: báo giá ở trạng thái Khách duyệt (xem Q-B3); hợp đồng → thi công: chuỗi 5 bước chạy khi chốt (bước 1, 3, 4 chạy ngay; bước 2 là giữ chỗ; bước 5 tạo tay); thi công → thu tiền/bàn giao: xác nhận [Đã thu tiền] từng đợt + thi công đạt 100% + nghiệm thu trong app.

## 2. Quy tắc nghiệp vụ theo phân hệ

### 2.1. Dashboard điều hành

- **Q-D1 — 4 thẻ KPI:** (1) Doanh thu hợp đồng đã ký; (2) Vật tư dưới định mức (đếm số mã — KPI chính); (3) Tiến độ thi công trung bình; (4) Tổng số nhóm Zalo dự án đang vận hành. *Pha: V2 (đã duyệt).*
- **Q-D2 — KPI "giá trị tồn kho" (tiền):** chỉ đưa vào ở **V2.1 (module Tài chính)**, tính theo **giá vốn bình quân gia quyền** (mẫu KiotViet: mỗi lần nhập tính lại từ đơn giá nhập trên phiếu nhập). Điều kiện bắt buộc: phiếu nhập phải ghi đơn giá nhập (đã chốt: bắt buộc). Trước V2.1, KPI 2 chỉ hiện số mã dưới định mức — không hiện số tiền ước lượng (lý do V2-14 đã bỏ: ước lượng sai lệch khi app chưa lưu đơn giá từng vật tư). *[ĐÃ CHỐT §3.A-D6 13:25 09/12/2026 — Khôi phục ở V2.1, bình quân gia quyền, bắt buộc đơn giá nhập.]*
- **Q-D3 — Bộ lọc Dashboard:** lọc theo Dự án, Người làm, Khoảng ngày (đã duyệt V2) **+ thêm** Giai đoạn thi công và Kỳ báo cáo (Ngày/Tuần/Tháng/Tất cả) — lấy từ tài liệu (D22). *Pha: V2.1.*
- **Q-D4 — Biểu đồ & cảnh báo:** so sánh tiến độ Thực tế vs Kế hoạch từng dự án; phân bổ trạng thái công trình; danh sách đầu việc trễ hạn; dòng nhật ký thông báo Zalo mới nhất; bấm vào biểu đồ thì mở danh sách đã lọc (drill-down). *Pha: V2 (đã duyệt).*

### 2.2. Báo giá & Hợp đồng

- **Q-B1 — Công thức tính tiền (giữ nguyên, trùng khớp):** Thành tiền từng dòng = Khối lượng × Đơn giá → trừ Chiết khấu (%) → cộng VAT (%) → Tổng thanh toán. *Pha: V2 (đã duyệt).*
- **Q-B2 — VAT:** mặc định **10%**, sửa được từng báo giá (giữ quyết V2 đã duyệt — đúng chuẩn dài hạn). Mức **8% chỉ chọn theo từng dòng/hạng mục thuộc diện giảm** và kèm ghi chú trong app: "Mức giảm 8% theo NQ 204/2025/QH15 + NĐ 174/2025/NĐ-CP, hết hạn 31/12/2026 — từ 01/01/2027 quay lại 10% nếu không có văn bản gia hạn; đồ gỗ/nội thất thuộc diện phải quay lại 10%". Không chốt 8% làm mặc định công ty. *[ĐÃ CHỐT §3.A-D2 13:25 09/12/2026 — Mặc định 10%.]*
- **Q-B3 — Trạng thái báo giá (giữ nguyên mô hình TTP):** 5 trạng thái — Nháp → Đã gửi → Khách duyệt / Từ chối / Hết hạn (tự chuyển Hết hạn khi quá ngày hiệu lực lúc mở màn); hiệu lực báo giá 30 ngày; pipeline 5 cột (Tư vấn → Khảo sát → Báo giá → Ký hợp đồng → Bàn giao). 2 trạng thái của tài liệu ([Báo giá]/[Chốt hợp đồng]) chỉ dùng làm **bộ lọc gộp** ("Chưa chốt" = Nháp/Đã gửi; "Đã chốt" = Khách duyệt), không phải mô hình dữ liệu. *Pha: V2 (đã duyệt).*
- **Q-B4 — Gợi ý vật tư từ kho khi soạn báo giá:** gõ tên sản phẩm → gợi ý vật tư đang có trong kho (Mã VT, ĐVT, Tồn khả dụng, Đơn giá đề xuất); chọn gợi ý thì gắn liên kết mã kho; vẫn cho nhập tự do hạng mục sản xuất riêng ngoài kho. Khi xuất PDF: **ẩn phần tình trạng kho**; có lựa chọn ẩn/hiện từng hạng mục khi xuất. *Pha: V2.1. [ĐÃ CHỐT §3.B-D11 13:25 09/12/2026 — Làm ở V2.1.]*
- **Q-B5 — Lịch thanh toán:** cấu hình được **số đợt + % từng đợt + mốc thi công gắn từng đợt** (mẫu Buildertrend), giữ lại % cuối khi nghiệm thu. Giá trị mặc định đã chốt: **40/40/20** (theo tài liệu của Chủ tịch; 50/50 của V2 chỉ là mặc định cũ, không phải cấu trúc cứng). *[ĐÃ CHỐT §3.A-D1 13:25 09/12/2026 — Cấu hình N đợt, mặc định 40/40/20.]*
- **Q-B6 — Ghi nhận thu tiền:** nút [Đã thu tiền] / "Ghi nhận đã thu" từng đợt, ghi ngày thu + phương thức, cập nhật dòng tiền thực thu. *Pha: V2 (đã duyệt).*
- **Q-B7 — Hợp đồng từ báo giá duyệt:** 1 báo giá Đã duyệt → tối đa 1 hợp đồng; giá trị tự điền từ báo giá; mã hợp đồng giữ **`HD-000001`** (không đổi sang `HDNT-...` của tài liệu để không phá mã đã có trong các bản đã ship). Trạng thái hợp đồng: Chưa ký → Đã ký → Hoàn tất thanh toán (+ Hủy chỉ khi Chưa ký); "Đã ký" yêu cầu nhập ngày ký + đính kèm ảnh/scan. *Pha: V2 (đã duyệt).*
- **Q-B8 — Soạn hợp đồng tự động:** tự soạn văn bản hợp đồng A4 theo mẫu + tự quy đổi tổng tiền sang **bằng chữ tiếng Việt** khi chốt (lấy từ tài liệu, D12). *Pha: V2.1. [ĐÃ CHỐT §3.B-D12 13:25 09/12/2026 — Làm ở V2.1.]*
- **Q-B9 — Phụ lục phát sinh (Change Order):** quản lý hạng mục làm thêm/điều chỉnh sau khi ký; khi duyệt, giá trị phát sinh (tăng hoặc giảm) tự cộng vào Doanh thu thực tế trên bảng P&L + thông báo lên nhóm Zalo dự án. *Pha: V2.1 (đã xếp V2.1 pha 2 từ trước).*

### 2.3. Kho vật tư

- **Q-K1 — Công thức tồn kho (giữ nguyên, trùng khớp):** Tồn cuối = Tồn đầu + Tổng Nhập − Tổng Xuất. *Pha: V1.3 (đã có).*
- **Q-K2 — Tồn khả dụng (mới, lấy từ tài liệu D10):** Tồn khả dụng = Tồn cuối − Đang giữ chỗ cho Báo giá/Hợp đồng. Dùng cho: gợi ý kho trong báo giá (Q-B4), cảnh báo thiếu, gợi ý PO. *Pha: V2.1. [ĐÃ CHỐT §3.B-D10 13:25 09/12/2026 — Làm ở V2.1.]*
- **Q-K3 — Cảnh báo tồn (giữ nguyên 2 mức của TTP):** chip "Nguy cấp"/"Hết" (đỏ) và "Tồn thấp" (vàng); khối "Cần mua" hiện cả thiếu một phần (số còn thiếu = tổng cần − tồn). Không đổi về 1 ngưỡng đỏ như tài liệu (D23) — 2 mức đã duyệt và tốt hơn. *Pha: V1.3 (đã có).*
- **Q-K4 — Thời điểm trừ tồn (sửa rõ chữ trong tài liệu):** chỉ trừ tồn khi phiếu xuất kho ở trạng thái **Hoàn thành** (lúc xuất thật) — phiếu Lưu tạm không trừ; hủy phiếu đã hoàn thành thì cộng lại tồn (mẫu KiotViet, đã kiểm help chính thức 09/12/2026). Chữ "khi lập phiếu xuất kho" trong tài liệu là mơ hồ — phải ghi rõ là khi hoàn thành phiếu. Ký hợp đồng chỉ **giữ chỗ** (Q-K5), không trừ tồn. Giữ nguyên quy tắc TTP: phiếu đã lưu không sửa/không xóa (sai thì lập phiếu điều chỉnh ngược); chặn xuất vượt tồn. *Pha: V2.1 (ghi rõ trong spec; V1.3 đã có chặn vượt tồn).*
- **Q-K5 — Giữ chỗ vật tư (mới, lấy từ tài liệu D9):** giữ tạm thời lượng vật tư trong kho cho báo giá đang đàm phán / hợp đồng đã ký để tránh xuất nhầm sang công trình khác; giữ chỗ hết hạn khi báo giá Từ chối/Hết hạn hoặc khi phiếu xuất Hoàn thành (chuyển giữ chỗ thành trừ tồn). *Pha: V2.1. [ĐÃ CHỐT §3.B-D9 13:25 09/12/2026 — Làm ở V2.1.]*
- **Q-K6 — Hạch toán giá vốn:** mỗi phiếu xuất kho bắt buộc gắn **việc thi công cụ thể** (giữ quy tắc TTP — hạt nhỏ hơn công trình); giá vốn theo việc, cộng dồn lên công trình để tính P&L (Q-F1). Tài liệu gắn theo công trình — giữ gắn theo việc vì chi tiết hơn và đã duyệt. *Pha: V1.3 (đã có).*
- **Q-K7 — Đề xuất mua hàng (PO):** hệ thống chỉ **gợi ý** PO khi Tồn khả dụng < Nhu cầu (liệt kê mã thiếu + số lượng đề xuất) — **không tự tạo đơn đặt hàng** (giữ quyết Đợt 4: PO tự tạo sai thì mua thừa vật tư thật). *[ĐÃ CHỐT §3.B-D17 13:25 09/12/2026 — Chỉ gợi ý PO, không tự tạo.]* Nhà cung cấp + đơn đặt mua làm ở V2.1 kho. *Pha: V2.1.*

### 2.4. Thi công & Tiến độ

- **Q-T1 — Giai đoạn thi công (giữ nguyên 8 giai đoạn TTP):** Khảo sát + đo đạc · Thiết kế · Báo giá + chốt vật tư · Đặt hàng + sản xuất/xuất kho · Thi công thô · Lắp đặt nội thất gỗ · Hoàn thiện · Nghiệm thu + bàn giao — gộp hiển thị thành 4 cột Kanban (Chuẩn bị · Sản xuất · Thi công · Hoàn thiện & bàn giao), kéo-thả đổi giai đoạn. 5 giai đoạn của tài liệu là tập con của 8 giai đoạn này (Đo đạc/Khảo sát → giai đoạn 1; Sản xuất/Gia công → giai đoạn 4; Vận chuyển → điểm bàn giao giữa giai đoạn 4 và 5, ghi làm đầu việc mẫu "Vận chuyển" chứ không thêm giai đoạn mới; Lắp đặt → giai đoạn 6; Nghiệm thu bàn giao → giai đoạn 8). *Pha: V2 (đã duyệt).*
- **Q-T2 — Cập nhật tiến độ:** tự thêm hạng mục công việc, cập nhật % hoàn thành trực tiếp, gán tổ đội thi công (tổ đội là danh mục do công ty tự đặt tên — không hard-code tên riêng trong tài liệu gốc), cảnh báo hạn bàn giao; cờ Trễ Gantt 10 điểm phần trăm (đã duyệt). *Pha: V2 (đã duyệt).*
- **Q-T3 — Mẫu báo cáo hiện trường cuối ngày (mới, lấy từ tài liệu D20):** cấu trúc chuẩn — Công trình → Khối lượng hoàn thành hôm nay → Kế hoạch ngày mai → Vướng mắc / Tồn đọng & Giải pháp xử lý → Đánh giá tiến độ (Đúng hạn / Nguy cơ trễ / Trễ hạn). *Pha: V2.1. [ĐÃ CHỐT §3.B-D20 13:25 09/12/2026 — Làm ở V2.1.]*
- **Q-T4 — Bảng công việc:** 4 cột Kanban của TTP (giữ nguyên, không đổi về 3 cột Chờ duyệt → Đang làm → Hoàn thành của tài liệu — D19). Gắn mức độ ưu tiên và nút Nhắc việc Zalo 1 chạm (nhắc trong app ở V2; qua Zalo ở tầng trả phí V2.1+). *Pha: V2 (đã duyệt).*

### 2.5. Zalo Group Hub

- **Q-Z1 — Hai tầng (giữ nguyên quyết TTP):** tầng miễn phí — soạn tin trong app → sao chép/chia sẻ 1 chạm vào **nhóm Zalo tự tạo tay**; tầng trả phí V2.1+ (tùy chọn) — Zalo OA GMF tự tạo nhóm + ZNS nhắc khách, chỉ khi xưởng trả gói OA + duyệt mẫu tin + có máy chủ webhook. Không có đường webhook nào đẩy dữ liệu ra "Zalo thật" mà không qua OA/ZNS — tài liệu ghi webhook n8n/Make/GAS đẩy JSON ra Zalo thật là **không đúng về mặt kỹ thuật + điều khoản Zalo** (xem §3.A-D8). *Pha: V2 (đã duyệt, tầng miễn phí); V2.1+ (tầng trả phí).*
- **Q-Z2 — Tạo nhóm Zalo (giữ nguyên quyết V2-14):** **không tự tạo nhóm khi ký hợp đồng** — nhóm tạo tay bằng nút "+ Tạo Nhóm Zalo Dự Án Mới" trong S16; sau khi tạo, nhóm mới chỉ có 1 thành viên là khách hàng, thêm thành viên sau. Tự tạo nhóm chỉ ở tầng trả phí V2.1+ (GMF). *[ĐÃ CHỐT §3.A-D4 13:25 09/12/2026 — Giữ tạo tay nhóm Zalo.]*
- **Q-Z3 — Quy chuẩn đặt tên nhóm (lấy từ tài liệu D25, áp cho cả nhóm tạo tay):** `[CT-yyyy] Tên dự án - Tên khách hàng` (VD: "[CT-2026] Biệt thự Thảo Điền - A.Minh"). Tên chủ đầu tư là trường riêng trong dữ liệu, nhưng khi đặt tên nhóm thì ghi cả tên KH vào tên nhóm theo quy chuẩn này. *Pha: V2 (bổ sung vào S16, không đổi cấu trúc).*
- **Q-Z4 — Phân quyền thành viên nhóm theo vai trò** (Sale/KTS/Xưởng/KH theo đúng vai trò trong hệ thống). *Pha: V2.1 (cần vai trò Sale/KTS ở Q-R2).*
- **Q-Z5 — Mẫu gửi nhanh 1 chạm:** mở rộng từ 3 mẫu cố định hiện tại lên **5 mẫu** (thêm "gửi tóm tắt hợp đồng" và "báo cáo tiến độ cuối ngày" của tài liệu — D21). Bắt buộc: mọi mẫu phải dùng **placeholder** (tên dự án, số đợt, % tiến độ...) — sửa lỗi mẫu 3 hiện tại ghi cứng "đợt 2" và "100%". *Pha: V2.1. [ĐÃ CHỐT §3.B-D21 13:25 09/12/2026 — Làm ở V2.1.]*
- **Q-Z6 — Nhắc việc (giữ cả hai nhịp, phân vai rõ):** **07:00 hằng ngày** — nhắc việc quá hạn/sắp đến hạn trong ngày (R1–R4 của TTP, thông báo trong app); **17:30 hằng ngày** — gửi tóm tắt cuối ngày (tiến độ hôm nay + kế hoạch ngày mai + vướng mắc — đúng mẫu báo cáo Q-T3) vào nhóm Zalo dự án (tầng trả phí) hoặc bản tóm tắt trong app (tầng miễn phí). Hai nhịp không mâu thuẫn nhau — phục vụ 2 việc khác nhau. *[ĐÃ CHỐT §3.A-D3 13:25 09/12/2026 — Giữ cả hai nhịp 07:00 + 17:30.]*
- **Q-Z7 — Bot nhắc:** quét toàn hệ thống tìm việc sắp đến hạn/quá hạn, nhắc đúng @Tên_người_phụ_trách vào đúng nhóm dự án; quét trước hạn 24h cho việc sắp đến hạn. *Pha: V2.1+ (cần OA/ZNS).*

### 2.6. Tài chính P&L & Bảo hành

- **Q-F1 — Công thức P&L (lấy từ tài liệu):** Tổng Doanh thu = Giá trị Hợp đồng chính + Phụ lục phát sinh đã duyệt. Tổng Giá vốn = Chi phí Vật tư từ Phiếu xuất kho + Chi phí Nhân công thi công. Lợi nhuận gộp = Tổng Doanh thu − Tổng Giá vốn. Biên lợi nhuận gộp = Lợi nhuận gộp / Tổng Doanh thu. *Pha: V2.1 (module Tài chính — chưa có trong V2).*
- **Q-F2 — Cảnh báo biên lợi nhuận:** giữ tính năng cảnh báo (đi trước đối thủ — không hãng nào trong 7 hãng có cảnh báo ngưỡng biên %). Nhưng **22% là tham số công ty, không phải chuẩn ngành** — phải đối chiếu số liệu thật của xưởng (doanh thu/giá vốn các hợp đồng đã làm) trước khi chốt số. Cảnh báo 2 mức như cảnh báo tồn: vàng khi biên < 22%, đỏ khi biên < 10% (mức đỏ tạm theo quyết 13:25 09/12/2026 — đối chiếu số liệu thật của xưởng khi viết spec). *[ĐÃ CHỐT §3.A 13:25 09/12/2026 — Ngưỡng vàng 22%, đỏ tạm <10%; đối chiếu số liệu thật của xưởng khi viết spec.]*
- **Q-F3 — Bảo hành:** lưu ngày nghiệm thu bàn giao; thời hạn bảo hành **đặt theo từng hạng mục** (đã chốt: kết cấu 24 tháng, phụ kiện/bản lề 12 tháng); nhắc bảo trì **trước hạn 30 ngày + đúng ngày hết hạn**. Khoảng 12–24 tháng của tài liệu mạnh hơn đối thủ trực tiếp duy nhất có bảo hành (Buildertrend chỉ xử lý khiếu nại sau khi khách báo hỏng, không theo dõi hạn). *[ĐÃ CHỐT §3.A 13:25 09/12/2026 — Kết cấu 24 tháng, phụ kiện 12 tháng, nhắc trước 30 ngày.]* *Pha: V2.1+ (F10).*
- **Q-F4 — Nghiệm thu trong app:** nghiệm thu bàn giao trong app + biên bản điện tử (theo Luật GDĐT 2023 Điều 8, 11 — đã duyệt V2); sau nghiệm thu, công trình chuyển sang danh sách Bảo hành & Bảo trì. *Pha: V2 (đã duyệt).*

### 2.7. Vai trò & phân quyền (RBAC)

- **Q-R1 — Vai trò mặc định (giữ nguyên 3 vai trò TTP):** Quản lý/Admin (thấy toàn bộ) · Giám sát (nhập/xuất kho, quản lý việc) · Thợ (chỉ xem + cập nhật việc được giao; không thấy báo giá/hợp đồng/BOM). *Pha: V2 (đã duyệt).*
- **Q-R2 — Thêm vai trò khi xưởng lớn lên (lấy từ tài liệu):** thêm **Sale** (lập báo giá, chốt hợp đồng, tạo phụ lục phát sinh, quản lý nhóm Zalo KH) và **Thủ kho** (quản lý kho + PO) khi cần; vai trò cho Admin sửa tên/thêm vai trò, không hard-code 5 cái. Vai trò KTS 3D (theo dõi thiết kế 3D, chốt mẫu vật liệu) chỉ thêm khi TTP có module thiết kế 3D — hiện chưa có. *Pha: V2.1 (nâng cấp, không phá cấu trúc). [ĐÃ CHỐT §3.A-D7 13:25 09/12/2026 — Giữ 3 vai trò + thêm Sale/Thủ kho khi lớn lên.]*
- **Q-R3 — Ẩn tài chính theo vai trò (lấy từ tài liệu, mẫu KiotViet "Xem Giá vốn"):** Sale chỉ xem doanh thu báo giá, **ẩn giá vốn & Lãi-Lỗ**; Thủ kho chỉ xem giá nhập, **ẩn biên lợi nhuận**; KTS 3D + Giám sát thi công ẩn toàn bộ số liệu tài chính. Quy tắc này áp dụng ngay khi có vai trò tương ứng (Q-R2). *Pha: V2.1.*

## 3. Bảng quyết cần Chủ tịch chốt

Nguyên tắc: **không điểm nào trong bảng này được tự ý áp dụng trước khi Chủ tịch chốt** — quyết V2 đã duyệt vẫn giữ nguyên cho đến khi có quyết mới. **§3 ĐÃ CHỐT 13:25 09/12/2026 — toàn bộ theo đề xuất của Phòng** (khung chính: "chốt việc nhé. hãy làm tốt").

### 3.A. Tám điểm khác đã biết (tài liệu vs TTP đã duyệt vs đối thủ)

| # | Điểm | Tài liệu ERP nói | TTP đã duyệt nói | Đối thủ làm thế nào (nguồn §4) | Đề xuất của Phòng | Quyết của Chủ tịch |
|---|---|---|---|---|---|---|
| D1 | Đợt thanh toán | 3 đợt cố định 40/40/20 (tạm ứng – giao hàng tại xưởng – nghiệm thu) | 2 đợt: đặt cọc 50% + 50% nghiệm thu | Buildertrend: cấu hình N đợt gắn milestone, không tỉ lệ cố định; chuẩn ngành đặt cọc chỉ 10–25% | **Cấu hình N đợt + % + mốc thi công**; mặc định do Chủ tịch chọn 40/40/20 hay 50/50 (chỉ là mặc định, không phải cấu trúc cứng); giữ % cuối khi nghiệm thu | ☑ **Cấu hình N đợt; mặc định 40/40/20** |
| D2 | VAT mặc định | 8% (hoặc 10% tùy chọn) | 10%, sửa được từng báo giá | Thuế là cấu hình từng hóa đơn, không hãng nào công bố mặc định | **Mặc định 10%**; 8% chỉ theo từng dòng thuộc diện giảm + ghi chú hết hạn 31/12/2026 (NQ 204/2025 + NĐ 174/2025; từ 01/01/2027 quay lại 10%, đồ gỗ/nội thất thuộc diện này) | ☑ **Mặc định 10%** |
| D3 | Giờ quét nhắc | 17:30 hằng ngày (+ trước hạn 24h), gửi Zalo thật | R1 07:00 hằng ngày (trong app) | Đa số nhắc theo sự kiện/thời gian thực, không quét cố định 1 giờ/ngày | **Giữ cả hai nhịp**: 07:00 nhắc việc trong ngày + 17:30 tóm tắt cuối ngày (Q-Z6) | ☑ **Giữ cả hai nhịp 07:00 + 17:30** |
| D4 | Tạo nhóm Zalo khi ký HĐ | Tự tạo nhóm + thêm thành viên + tin chào mừng (bước 5) | Không tự tạo khi ký HĐ (tạo tay ở S16) | Không đối thủ nào tự tạo nhóm Zalo (cần OA GMF trả phí) | **Giữ quyết V2-14** (tạo tay; tự động chỉ ở tầng trả phí V2.1+) | ☑ **Giữ tạo tay nhóm Zalo** (tự động chỉ ở tầng trả phí V2.1+) |
| D5 | Trạng thái báo giá | Chỉ 2: [Báo giá] / [Chốt hợp đồng] | 5 trạng thái + pipeline 5 cột | Buildertrend: Draft/Sent/Approved/Declined (≥4 trạng thái) | **Giữ mô hình TTP**; 2 trạng thái ERP chỉ làm bộ lọc gộp | ☑ **Giữ mô hình 5 trạng thái** |
| D6 | KPI "giá trị tồn kho" | KPI Dashboard: giá trị tồn kho thực tế (tiền) | V2-14 đã bỏ hẳn (ước lượng sai lệch) | KiotViet/Procore đều có — tính chính xác bằng bình quân gia quyền, không phải ước lượng | **Khôi phục ở V2.1** (module Tài chính), tính bình quân gia quyền; bắt buộc đơn giá nhập trên phiếu nhập (Q-D2) | ☑ **Khôi phục ở V2.1**, bình quân gia quyền; bắt buộc đơn giá nhập |
| D7 | Số vai trò | 5 vai trò theo chức danh | 3 vai trò (QuanLy/GiamSat/Tho) | Chuẩn chung: vai trò chung + bật/tắt quyền xem từng loại dữ liệu | **Giữ 3 vai trò mặc định; thêm Sale + Thủ kho khi lớn lên** (Q-R2/R3) | ☑ **Giữ 3 vai trò; thêm Sale + Thủ kho khi lớn lên** |
| D8 | Webhook / Zalo thật | Webhook đẩy JSON ra Zalo thật (n8n/Make/GAS/Zalo OA/ZCA) | S16 chỉ giao diện, không gửi thật; Zalo thật = OA/ZNS trả phí V2.1+ | Không đối thủ nào làm (Zalo là đặc thù VN; 5 hãng VN dùng chat nội bộ) | **Giữ 2 tầng TTP**; webhook chỉ cấu hình cho đầu OA/ZNS, không đẩy "Zalo thật" ngoài OA | ☑ **Giữ 2 tầng**; webhook chỉ cấu hình cho đầu OA/ZNS |
| — | Ngưỡng biên <22% (tham số 04) | Cảnh báo đỏ khi biên <22% | Chưa có P&L, chưa có ngưỡng nào | Không hãng nào có cảnh báo ngưỡng biên % (Procore/Buildertrend chỉ hiện ngân sách vs thực tế) | **Giữ tính năng** (đi trước đối thủ); 22% là tham số công ty — chốt sau khi đối chiếu số liệu thật của xưởng; thêm mức vàng/đỏ (Q-F2) | ☑ **22% (vàng); đỏ tạm <10%** — đối chiếu số liệu thật của xưởng khi viết spec |
| — | Bảo hành (tham số 07) | 12–24 tháng (nhưng bảng tham số ghi "tùy chỉnh cài đặt") | V2.1+ (F10), chưa làm | Buildertrend chỉ xử lý khiếu nại, không theo dõi hạn — ERP mới mạnh hơn | **Giữ 12–24 tháng, đặt theo từng hạng mục** (kết cấu 24, phụ kiện 12 — Q-F3); nhắc trước hạn 30 ngày | ☑ **Kết cấu 24 tháng; phụ kiện 12 tháng; nhắc trước 30 ngày** |

### 3.B. Tính năng mới từ tài liệu — Chủ tịch chốt có làm không, làm ở pha nào

| # | Tính năng | Tài liệu nói | TTP hiện tại | Đề xuất của Phòng | Quyết của Chủ tịch |
|---|---|---|---|---|---|
| D9 | Giữ chỗ vật tư cho báo giá | Giữ tạm thời, tránh xuất nhầm sang công trình khác | Không có | **Làm ở V2.1** (Q-K5) — cần cho Q-K2 và Q-B4 | ☑ **Làm ở V2.1** |
| D10 | Tồn khả dụng | Tồn khả dụng = Tồn cuối − Đang giữ chỗ | Không có khái niệm này | **Làm ở V2.1** (Q-K2) — cùng D9 | ☑ **Làm ở V2.1** |
| D11 | Gợi ý kho trong báo giá + ẩn/hiện khi xuất PDF | Gõ tên → gợi ý (Mã VT, ĐVT, Tồn khả dụng, Đơn giá); ẩn tình trạng kho khi xuất PDF | Không có | **Làm ở V2.1** (Q-B4) | ☑ **Làm ở V2.1** |
| D12 | Soạn hợp đồng A4 tự động + tiền bằng chữ | Tự soạn theo mẫu khi chốt; mã HDNT-... | Không soạn tự động; mã HD-000001; không có "bằng chữ" | **Làm ở V2.1** (Q-B8); **giữ mã HD-000001** (không đổi prefix để không phá mã đã ship) | ☑ **Làm ở V2.1**; giữ mã HD-000001 |
| D14 | Phụ lục phát sinh | Có ngay; duyệt thì cộng vào doanh thu P&L + báo Zalo | V2.1 pha 2 (chưa làm) | **Làm ở V2.1** (Q-B9) — lấy thiết kế nghiệp vụ của tài liệu làm đầu vào | ☑ **Làm ở V2.1** |
| D15 | Module Tài chính P&L | Có đầy đủ ngay (doanh thu, giá vốn, lợi nhuận gộp, cảnh báo biên) | Chưa có (hạng 16/18, V2) | **Làm ở V2.1** (Q-F1/F2) — lấy công thức của tài liệu | ☑ **Làm ở V2.1** |
| D16 | Bảo hành & nhắc bảo trì | Có ngay (12–24 tháng, nhắc Zalo) | V2.1+ (F10) | **Làm ở V2.1+** (Q-F3) | ☑ **Làm ở V2.1+** |
| D17 | Đề xuất mua hàng (PO) | Tự động tổng hợp → tạo đơn đặt hàng gửi NCC | V2.1 kho: chỉ gợi ý, không tự tạo (quyết Đợt 4) | **Giữ "gợi ý, không tự tạo"** (Q-K7) — PO tự tạo sai thì mua thừa vật tư thật | ☑ **Chỉ gợi ý PO, không tự tạo** |
| D20 | Mẫu báo cáo hiện trường cuối ngày | Có cấu trúc 5 mục (xem Q-T3) | Không có (F3 chỉ soạn–xem trước–sao chép báo cáo Zalo) | **Làm ở V2.1** (Q-T3) — khớp Daily Logs Buildertrend | ☑ **Làm ở V2.1** |
| D21 | Mẫu gửi nhanh Zalo 1 chạm | 5 mẫu | 3 mẫu cố định (mẫu 3 ghi cứng "đợt 2", "100%") | **Mở rộng lên 5 mẫu ở V2.1** (Q-Z5) + bắt buộc dùng placeholder | ☑ **Làm ở V2.1** |
| D27 | Chuỗi 5 bước tự động khi chốt HĐ | Tự động cả 5 bước | Chưa tự động (PXK tự sinh là hạng 17 V2; không sinh đầu việc Kanban; không tự tạo nhóm) | **Tự động dần ở V2.1+**: bước 1 (soạn HĐ) + bước 3/4 (khởi tạo hạng mục + đầu việc) làm trước; bước 2 là giữ chỗ (Q-K4/K5), không phải trừ tồn; bước 5 chỉ ở tầng trả phí | ☑ **Tự động dần ở V2.1+** |

### 3.C. Mâu thuẫn nội bộ trong tài liệu — sửa trong tài liệu trước khi chốt bộ quy tắc — **ĐÃ CHỐT 13:25 09/12/2026 (sửa cả 5 theo đề xuất)**

**Đã chốt:** D29a — chốt hạn theo từng hạng mục ở §3.A (kết cấu 24 tháng, phụ kiện 12 tháng), sửa cả 2 chỗ cho khớp; D29b — chốt mặc định 10% (§3.A-D2), sửa bảng tham số; D29c — sửa thành "Dashboard"; D29d — chuyển thành ghi chú cuối bảng, không để trong bảng tham số; D28 — đổi tên menu thành "Thi công & Tiến độ".

| # | Vấn đề | Chi tiết | Cách sửa đề xuất |
|---|---|---|---|
| D29a | Bảo hành | §II.6 nói 12–24 tháng nhưng bảng tham số dòng 07 ghi "Tùy chỉnh cài đặt" — chưa chốt số | Chốt hạn theo từng hạng mục ở §3.A (dòng bảo hành) rồi sửa cả 2 chỗ cho khớp |
| D29b | VAT | Bảng tham số ghi "8% (hoặc 10% tùy chọn)" — mặc định 8% nhưng cho chọn 10%, cần chốt 1 số | Chốt mặc định 10% (§3.A-D2) rồi sửa bảng tham số |
| D29c | Chính tả | "Dashborad" ở bảng mục đích | Sửa thành "Dashboard" |
| D29d | Bảng tham số dòng 08 | "Yêu cầu bổ sung quy tắc / biểu mẫu riêng khác" không phải tham số | Chuyển thành ghi chú cuối bảng, không để trong bảng tham số |
| D28 | Tên menu "Thi công & Tiến độ 1Office" | Tài liệu lấy tên đối thủ đặt cho menu | Đổi tên menu thành "Thi công & Tiến độ" (1Office chỉ là điểm tham chiếu khi so sánh, không phải thương hiệu của phân hệ) |

### 3.D. Điểm đã lấy vào bộ quy tắc mà không cần chốt lại (giữ nguyên hoặc cải tiến rõ ràng)

| # | Điểm | Quyết trong bộ này |
|---|---|---|
| D13 | Trạng thái hợp đồng | Tài liệu không ghi — giữ 3 trạng thái TTP (Chưa ký → Đã ký → Hoàn tất thanh toán) + đính kèm ảnh/scan khi ký |
| D18 | 5 giai đoạn thi công | Giữ 8 giai đoạn TTP (Q-T1); 5 giai đoạn của tài liệu là tập con; "Vận chuyển" làm đầu việc mẫu, không thêm giai đoạn mới |
| D19 | Bảng công việc 3 cột | Giữ 4 cột Kanban TTP (Q-T4) |
| D22 | Bộ lọc Dashboard | Lấy thêm lọc theo Giai đoạn thi công + Kỳ báo cáo (Q-D3) |
| D23 | Cảnh báo tồn 1 ngưỡng | Giữ 2 mức của TTP (đỏ/vàng) — tốt hơn tài liệu |
| D24 | PXK gắn công trình hay việc | Giữ gắn theo việc (chi tiết hơn); cộng dồn lên công trình để tính P&L (Q-K6) |
| D25 | Tên nhóm Zalo | Lấy quy chuẩn `[CT-yyyy] Tên dự án - Tên khách hàng` cho cả nhóm tạo tay (Q-Z3) |
| D26 | Phân quyền chi tiết | Lấy quy tắc ẩn tài chính theo vai trò (Q-R3); vai trò Sale/KTS/Thủ kho thêm dần theo Q-R2 |

## 4. So sánh đối thủ — tóm tắt 8 trục (chi tiết: `BO-QUY-TAC-99-SO-SANH-DOI-THU.md`)

Lưu ý phạm vi: 5 hãng VN (1Office, FastWork, Base.vn, MISA AMIS, KiotViet) là SaaS quản trị chung — **không hãng nào làm chuỗi Xưởng→Kho→Công trình→Khách hàng, không có BOM/hao hụt hay nghiệm thu công trình** — nên chúng là đối thủ gián tiếp cho các trục quản trị chung; đối thủ trực tiếp cho trục thi công/báo giá/bảo hành là Buildertrend (+ Procore tham chiếu trục 4).

| Trục | Tài liệu ERP mới so với chuẩn chung | TTP đã duyệt | Đề xuất cho bộ này |
|---|---|---|---|
| 1. Đợt thanh toán | Khác: tỉ lệ cố định 40/40/20; tạm ứng 40% cao hơn chuẩn ngành (10–25%) | Khác: chỉ 2 đợt 50/50, còn đơn giản hơn | Cấu hình N đợt gắn milestone (mẫu Buildertrend); mặc định do Chủ tịch chốt (§3.A-D1) |
| 2. VAT | Đúng cho 2026 nhưng có hạn dùng (8% hết 31/12/2026) | **Đúng chuẩn dài hạn (10%)** | Mặc định 10%; 8% chỉ theo dòng thuộc diện giảm + nhắc hết hạn (§3.A-D2) |
| 3. Trừ tồn | Mơ hồ ("khi lập phiếu"); trừ ngay khi ký HĐ là khác chuẩn | Đúng hướng (phiếu + chặn vượt tồn) | Giữ chỗ khi ký HĐ; trừ tồn khi phiếu Hoàn thành (mẫu KiotViet) (Q-K4/K5) |
| 4. Biên lợi nhuận <22% | Không đối thủ nào có ngưỡng % — là chính sách nội bộ, không phải chuẩn | Chưa có (tài chính V2.1+) | Giữ tính năng (đi trước đối thủ); 22% là tham số công ty, thêm mức vàng/đỏ (Q-F2) |
| 5. Quét nhắc 17:30 | Khác: quét cố định 1 giờ/ngày; đối thủ nhắc theo sự kiện/thời gian thực | **Đúng chuẩn nhắc đầu ngày (07:00)** | Giữ cả hai: 07:00 nhắc việc + 17:30 tóm tắt cuối ngày (Q-Z6) |
| 6. Bảo hành 12–24 tháng | **Mạnh hơn đối thủ** (Buildertrend chỉ xử lý khiếu nại, không theo dõi hạn) | Chưa có (V2.1+, F10) | Giữ; đặt hạn theo từng hạng mục; nhắc trước hạn 30 ngày (Q-F3) |
| 7. Báo giá 2 trạng thái | **Quá thô** so với chuẩn (Draft/Sent/Approved/Declined) | **Đúng chuẩn** (5 trạng thái + pipeline 5 cột) | Giữ mô hình TTP; 2 trạng thái ERP chỉ làm bộ lọc gộp (Q-B3) |
| 8a. RBAC 5 vai trò | Đúng thực tế xưởng; chuẩn chung là vai trò chung + bật/tắt quyền xem | Đúng cho đội nhỏ nhưng thiếu tầng giữa (Sale/Thủ kho) | Giữ 3 vai trò mặc định + thêm Sale/Thủ kho khi lớn lên; thêm ẩn tài chính theo vai trò (Q-R2/R3) |
| 8b. KPI giá trị tồn kho | **Đúng chuẩn** (KiotViet/Procore đều có) | Đã bỏ ở V2-14 — cần xem lại | Khôi phục ở V2.1, tính bình quân gia quyền (Q-D2) |
| 8c. Zalo tự tạo nhóm + webhook | Không đối thủ nào làm (cần OA trả phí) | **Đúng thực tế** (2 tầng miễn phí/trả phí) | Giữ 2 tầng TTP; lấy quy chuẩn đặt tên nhóm của ERP mới (Q-Z1/Z3) |

## 5. Điểm giữ nguyên (tài liệu và TTP trùng khớp — không cần chốt lại)

| Điểm | Nội dung |
|---|---|
| Công thức tồn kho | Tồn cuối = Tồn đầu + Tổng Nhập − Tổng Xuất (V1.3) |
| Công thức tính tiền báo giá | Dòng (SL × Đơn giá) → Chiết khấu (%) → VAT (%) → Tổng (V2) |
| 3/4 KPI Dashboard | Doanh thu HĐ đã ký; Tiến độ thi công trung bình; Số nhóm Zalo đang vận hành (chỉ KPI giá trị tồn kho là khác — §3.A-D6) |
| Hợp đồng từ báo giá duyệt | Báo giá [Chốt hợp đồng] → sinh hợp đồng; 1 báo giá Đã duyệt → tối đa 1 hợp đồng (S14) |
| Ghi nhận thu tiền từng đợt | Nút [Đã thu tiền] từng đợt → cập nhật dòng tiền thực tế (S14) |
| Nghiệm thu trong app | Nghiệm thu bàn giao → chuyển sang bảo hành (V2-7, Luật GDĐT 2023 Điều 8, 11) |
| Nhắc việc | Quét tìm việc sắp đến hạn/quá hạn, nhắc đúng người phụ trách (R1–R5 — khác giờ và kênh, xem §3.A-D3) |
| Tên nhóm Zalo họ `[CT-...]` | `[CT-2026] Tên dự án - Tên KH` ≈ `[CT-yyyy] {tên công trình}` (khác ở phần tên KH — Q-Z3) |
| 5 giai đoạn ≈ 8 giai đoạn | 8 giai đoạn TTP bao phủ đủ 5 giai đoạn của tài liệu + tách thêm Thiết kế, Báo giá + chốt vật tư, Đặt hàng + sản xuất/xuất kho, Hoàn thiện (Q-T1) |

## 6. Lộ trình đề xuất

- **V2 — đã duyệt, đang code (việc 98), không đổi trong bộ này:** Dashboard S7 + KPI (không giá trị tồn kho), báo giá 5 trạng thái + pipeline, VAT 10%, đặt cọc 50%, R1–R5 nhắc 07:00 trong app, 3 vai trò, Zalo Hub chỉ giao diện (soạn + copy/chia sẻ), kho 2 mức cảnh báo, Kanban 4 cột/8 giai đoạn, Gantt cờ Trễ 10pp, nghiệm thu trong app.
- **V2.1 — vòng sau (cần quyết §3.A + §3.B trước khi viết spec):** module Tài chính P&L (Q-F1/F2) + KPI giá trị tồn kho bình quân gia quyền (Q-D2); phụ lục phát sinh (Q-B9); giữ chỗ + tồn khả dụng (Q-K2/K5); gợi ý kho trong báo giá (Q-B4); soạn hợp đồng A4 + tiền bằng chữ (Q-B8); mẫu báo cáo hiện trường (Q-T3); mở rộng 5 mẫu Zalo + placeholder (Q-Z5); lọc Dashboard theo giai đoạn/kỳ báo cáo (Q-D3); thêm vai trò Sale/Thủ kho + ẩn tài chính theo vai trò (Q-R2/R3); lịch thanh toán cấu hình N đợt (Q-B5).
- **V2.1+ — vòng sau nữa / tầng trả phí:** bảo hành & nhắc bảo trì (Q-F3); Zalo OA GMF tự tạo nhóm + ZNS nhắc khách (Q-Z1/Z7); ký điện tử; chuỗi 5 bước tự động hoàn chỉnh (Q-B8/D27).
- **Đã chốt trước khi code V2.1 (13:25 09/12/2026):** toàn bộ §3.A (8 điểm + ngưỡng biên + hạn bảo hành) và §3.B (D9–D12/D14/D15/D20/D21 ở V2.1; D16 ở V2.1+; D17 chỉ gợi ý PO; D27 tự động dần ở V2.1+); §3.C sửa cả 5 mâu thuẫn trong tài liệu gốc.

## 7. Quy tắc làm việc và cổng chất lượng — lệnh Chủ tịch 13:44 + 13:45 ngày 09/12/2026

*Hai lệnh rà soát ngày 09/12/2026. Bộ Quy Tắc Chung §I.11 (quy tắc 41–42) đã ghi 2 lệnh này ở cấp tổng công ty; bộ này ghi lại theo cách áp dụng cho Nội thất. Giám đốc rà soát và cập nhật ngày 09/12/2026.*

- **Q-W1 — Phần mềm để SỬ DỤNG, không phải để nhìn (lệnh Chủ tịch 13:44 09/12/2026):** mọi tính năng (S0–S17) phải chạy thật đầu-cuối với dữ liệu thật; tính năng chỉ để nhìn = **KHÔNG ĐẠT**. Kiểm thử độc lập kiểm tay từng chức năng trên máy thật, lập bảng thật / chỉ để nhìn / chết cho từng chức năng. Tính năng chỉ để nhìn ghi rõ (file:dòng + hành vi thật) và giao sửa ngay. Cổng nghiệm thu: tiêu chí §H chỉ đạt khi tính năng chạy thật đầu-cuối — "hiện đúng" trên màn hình mà không chạy được thì không tính là đạt. *(Đang áp dụng: việc 106 rà soát toàn bộ S0–S16 theo lệnh này.)*
- **Q-W2 — Kế hoạch chi tiết trước mọi việc (lệnh Chủ tịch 13:45 09/12/2026):** trước khi làm BẤT CỨ việc gì, đội trình kế hoạch chi tiết để Giám đốc duyệt rồi mới làm: làm những gì, từng chức năng/bước thế nào, các liên kết/luồng nối ra sao, ai làm gì. **Không có kế hoạch chi tiết thì không làm.** Trong thực hành của công ty, kế hoạch chi tiết = ticket Taskr (Request + Acceptance criteria + Plan + Checklist + Verification + Notes + blocking edges), trạng thái `pending_confirmation` cho tới khi Giám đốc duyệt. *(Mẫu: 12 ticket V2.1 T1–T12, việc 103, Giám đốc duyệt 13:42 09/12/2026 kèm 14 quyết.)*
- **Q-W3 — Phạm vi làm việc của Phòng Nghiên cứu (lệnh Chủ tịch 13:45 09/12/2026):** Nghiên cứu CHỈ làm việc thật trong 3 phạm vi: (a) kế hoạch A–Z chi tiết; (b) so sánh tay với đối thủ thật — dùng thật app đối thủ, nguồn kiểm chứng; (c) đánh giá sau kiểm thử lỗi theo quy tắc 32 (nội dung/phần mềm bị Kiểm thử độc lập kết luận lỗi/không đạt → Nghiên cứu đánh giá tính chân thực, chức năng, nhiệm vụ + so sánh đối thủ, rồi mới giao sửa). **Không làm việc linh tinh ngoài 3 phạm vi này.** Nghiên cứu liên tục vẫn TẠM DỪNG từ 09/12/2026 (lệnh Chủ tịch sáng 09/12); khi có việc cụ thể, Giám đốc giao bằng việc bản đồ riêng. *(Mẫu: đánh giá F1–F8, việc 102, Giám đốc chấp nhận 13:39 09/12/2026; so sánh tay đối thủ thật, việc 107.)*

## 8. Nguồn

- **Tài liệu gốc:** `~/workspace/user/files/Quy_Tac_Nghiep_Vu_Noi_That_Kien_Tao_ERP.docx` (V1.0, 09/12/2026, "Chờ phê duyệt & chỉnh sửa"); phân tích đầy đủ `BO-QUY-TAC-99-DOCX-PHAN-TICH.md`.
- **Quyết định TTP đã duyệt:** `THIET-KE-UI.md` (V1–V2-14); `THIET-KE-UI-V2-15.md` (spec V2-15 đã duyệt 10:35 09/12/2026); `NGHIEN-CUU-LAI-95.md` (nghiên cứu lại từ đầu, việc 95–96).
- **So sánh đối thủ:** `BO-QUY-TAC-99-SO-SANH-DOI-THU.md` (nguồn kiểm 09/12/2026) — VAT 8% đến 31/12/2026: thuvienphapluat.vn (NQ 204/2025/QH15 + NĐ 174/2025/NĐ-CP); KiotViet trừ tồn khi phiếu Hoàn thành + giá trị kho bình quân gia quyền: kiotviet.vn (hướng dẫn sử dụng, wiki báo cáo giá trị kho); Buildertrend Payment Schedule / Warranties / Proposal status: helpcenter.buildertrend.net, buildertrend.com; chuẩn draw schedule ngành remodel: launchadvisor.co; Procore profit/budget: procore.com, community.procore.com; 1Office 1WORK: 1office.vn; MISA AMIS Công việc: amis.misa.vn; ClickUp reminders: help.clickup.com; FastWork vai trò + nhắc hằng ngày: fastdo.vn, accgroup.vn; Base.vn phân quyền: resources.base.vn.
- **Chưa xác minh được (ghi để vòng sau kiểm, không đoán):** hãng nào đặt VAT mặc định công khai; giờ quét nhắc cụ thể của Buildertrend; chi tiết phân quyền vai trò Buildertrend; ngưỡng biên lợi nhuận gộp "chuẩn" của ngành nội thất VN; giá gói OA Zalo GMF chi tiết theo số nhóm (cần trước khi chốt tầng trả phí V2.1+).

---
*Bàn giao việc 99 — Phòng Nghiên cứu Nội thất, 09/12/2026, trước hạn 18:00. §3 ĐÃ ĐƯỢC Chủ tịch phê duyệt 13:25 09/12/2026 (toàn bộ theo đề xuất của Phòng); không tự ý ghi đè quyết định V2 đã duyệt.*
