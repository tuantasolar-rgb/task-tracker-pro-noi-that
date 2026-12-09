# NGHIÊN CỨU LẠI TASK TRACKER PRO TỪ ĐẦU — việc 95 (09/12/2026)

- Lệnh: Chủ tịch 10:05 ngày 09/12/2026 — nghiên cứu lại từ đầu (UI + chức năng), thay lệnh kiểm tra giao diện 2.0.2 lúc 10:04 (việc 93/94 đã dừng). Bối cảnh: Chủ tịch test 2.0.2 máy thật, nói phần mềm nhìn thiếu chuyên nghiệp.
- Chỉ nghiên cứu, không sửa code. Không chặn đóng gói 2.1.0 (việc 92). Sau bàn giao: Thiết kế viết spec lại từ đây, Code làm 1 mạch lớn, Kiểm thử kiểm 1 lần.
- Nguồn: (1) `THIET-KE-UI.md` (2.430 dòng, đọc toàn bộ); (2) file demo `noi-that-pro-os-v2-gemini.html` (1.267 dòng, đọc toàn bộ code) + 2 file ghi chú (`NGHIEN-CUU-Gemini-NoiThatProOS.md`, `DEMO-noi-that-pro-os-v2-ghi-chu.md`, 124 dòng); (3) `NGHIEN-CUU-LIEN-TUC.md` Đợt 1/3/5/6 + nguồn công khai mới 09/12 cho FastWork, Base.vn, MISA AMIS, KiotViet, 1Office, Buildertrend, ClickUp (trang hãng/help center/listing — kèm URL trong từng phát hiện).
- Quy tắc recon + verification giữ nguyên: mỗi phát hiện phải CỤ THỂ, có nguồn, kiểm chứng được — không ghi chung chung. Chỗ nào là suy luận thì ghi rõ "suy luận".

## Phạm vi và giới hạn kiểm chứng

- **Đánh số màn:** file thiết kế dùng **S0–S16 (17 màn)**, không phải S1–S16 như lệnh giao. S0 (Việc hôm nay) là màn mở mặc định nên vẫn đối chiếu — đây là màn đầu tiên Chủ tịch nhìn thấy.
- **Bản Chủ tịch đã test (2.0.2) = S0–S15.** Đã kiểm chứng trên code: đủ 17 view S0–S16 trong `code/src/TaskTrackerPro.Wpf/Views/` (TodayView…ZaloView), nhưng S16 Zalo Hub + hàng KPI 4 thẻ ở S7 + khối "Tính nhanh" ở S13 là V2-14 (2.1.0, đang đóng gói việc 92) — **không có trong 2.0.2**. S7 Dashboard đã có trong 2.0.2 (DashboardView + DashboardService, việc 76 kiểm ĐẠT) nhưng **chưa có hàng KPI**.
- **Demo không phải sự thật:** file demo bị cắt ngắn (script chính không đóng, không có lệnh `render()` khởi động — dù vá thẻ đóng thì app vẫn không hiển thị gì); Zalo "tự động" chỉ là thêm tin vào state local; công thức BOM chỉ tính MDF (`m² × 1,35 × (1 + hao hụt%)`, không tính chỉ PVC/bản lề dù hộp công thức ghi có); ngày quá hạn hardcode `2026-12-07`; không có Eisenhower/Gantt/CSV/trùng lịch trong file (chỉ có trong mô tả hội thoại Gemini). Chỉ lấy **mẫu giao diện + danh sách tính năng** từ demo, không lấy số liệu làm thật.
- **Đối thủ:** các mô tả giao diện lấy từ trang hãng/bài review **bằng chữ**, chưa quan sát trực tiếp màn hình thật (không có tài khoản dùng thử) — cỡ chữ, khoảng cách, mật độ cụ thể của đối thủ **chưa kiểm chứng bằng ảnh chụp**. Giá đối thủ có mâu thuẫn giữa nguồn (Base 450k/900k vs 1.000k/2.000k; Buildertrend 199 vs 499 USD/tháng) — giữ kết luận Đợt 5 (Buildertrend báo giá theo doanh thu, không công bố giá) và không dùng số giá mâu thuẫn làm căn cứ.

## 1. Thế nào là giao diện desktop chuyên nghiệp — chuẩn đối chiếu rút từ demo + đối thủ

1. **Nhìn 1 màn là biết tình hình (dashboard at-a-glance):** số lớn có ngữ cảnh + tiến độ kế hoạch/thực tế + tiền (thu–chi–ngân sách) trên cùng 1 màn. Demo: 4 KPI + tiến độ công trình + nhật ký Zalo. FastWork: dashboard 1 màn (doughnut tiến độ, KPI tô màu, burn-up theo ngày, tổng thu/chi/ngân sách) — https://fastwork.vn/giai-phap-quan-ly-du-an-truc-tuyen/. AMIS: so sánh tiến độ kế hoạch vs thực tế trên cùng biểu đồ. KiotViet: Tổng quan thời gian thực ngay khi đăng nhập. ClickUp: mỗi dashboard chỉ giữ thẻ phục vụ 1 quyết định của người xem.
2. **Một nguồn dữ liệu, nhiều cách nhìn:** cùng 1 dữ liệu xem lại theo layout khác mà không nhân đôi dữ liệu. ClickUp: 15–16 chế độ xem (List, Board, Calendar, Gantt, Timeline, Workload, Table…). FastWork: 7 chế độ xem (dashboard, danh sách, phân bổ nguồn lực, Kanban, Gantt, lịch, mobile). AMIS: 5+ chế độ xem (danh sách, Kanban kéo-thả, lịch, Gantt, Eisenhower).
3. **Nhắc việc tự động, không chờ người mở app xem:** FastWork nhắc thời gian thực để không trễ deadline; AMIS cảnh báo tự động khi có nguy cơ trễ hạn + giai đoạn tự chuyển; Base thông báo tức thời mọi thay đổi (giao việc, nhắc việc, cảnh báo chậm trễ, bình luận).
4. **Soạn–xem trước–gửi:** Buildertrend Client Updates — soạn xong xem trước đúng thứ khách sẽ thấy rồi mới đăng (gather photos → categorize → preview exactly what the client will see → publish).
5. **Chữ đủ lớn, mật độ có chủ ý:** demo dùng `text-xs` (12px) 68 lần — quá nhỏ và dày (điểm yếu, xem §5). Chuẩn TTP hiện có (tối thiểu 13px, nút 48px, tương phản 4.5:1) đã tốt hơn demo — phải giữ, và phải đặc tả riêng từng màn (hiện chỉ có chuẩn chung).
6. **Trạng thái trống/lỗi/tải là một phần của màn, không phải câu mặc định:** demo không có empty state riêng, không màn lỗi, không skeleton/loading (chỉ chuỗi "Chưa có tin nhắn"). TTP đã có mẫu chung §5 — phải điền riêng từng màn.
7. **Sidebar không dài vô tận:** KiotViet 2026 gom mua hàng (Nhập/Đặt/Trả/NCC/Hóa đơn) thành 1 nhóm menu thay vì rải. TTP đã đi từ 5 mục (V1) lên 11 mục (V2, chưa kể S16) mà không nhóm.
8. **Icon vector, không emoji:** demo dùng emoji làm icon nav (📊💬💼📐📦🏗️📋🛡️) — trông như bản nháp. TTP dùng icon + nhãn — giữ.

## 2. Đối chiếu từng màn S0–S16 với demo + đối thủ

### S0 — Việc hôm nay (V1; màn mở mặc định)

- Thiết kế: 3 thẻ số lọc (quá hạn đỏ · hôm nay · chờ nghiệm thu vàng) + danh sách nhóm quá hạn/hôm nay/sắp tới + 3 nút hành động/dòng. Empty: "Chưa có việc nào hôm nay." + nút tạo việc.
- Demo/đối thủ: demo mở bằng dashboard 4 KPI + tiến độ công trình + nhật ký; FastWork/KiotViet mở bằng tổng quan 1 màn (số + tiền + tiến độ).
- **Phát hiện U-S0-1 (cao): S0 là màn của THỢ, nhưng là màn mở mặc định cho mọi tài khoản kể cả Chủ tịch (quản lý).** Thứ đầu tiên Chủ tịch nhìn thấy khi mở app là danh sách việc, không phải sức khỏe doanh nghiệp. Sửa: màn mở mặc định theo vai trò (quản lý → S7, thợ → S0), hoặc thêm dải tóm tắt quản lý lên đầu S0. (Suy luận về cảm nhận "thiếu chuyên nghiệp" — kiểm chứng được: file ghi "Màn mở mặc định luôn là S0 qua mọi phiên bản", dòng 102–118 THIET-KE-UI.md.)
- **Phát hiện U-S0-2 (trung bình): 3 thẻ số chỉ là số đếm, không có ngữ cảnh.** Thẻ KPI demo có dòng phụ ("▲ số HĐ", "⚠️ N mã dưới định mức", "N đầu việc cần nhắc hạn hôm nay"). Sửa: thêm dòng phụ ngữ cảnh cho 3 thẻ S0 (VD quá hạn: "2 việc của Quản lý").
- **Bổ sung 96 (đã kiểm chứng bằng code, chi tiết §7):** B1 — 3 thẻ số dùng `BorderThickness="0,4,0,0"` (viền trên 4px trên thẻ bo tròn, mẫu đã bị bắt ở Hallmark/Unslop); B2 — màn trống vẫn hiện 4 tiêu đề mục tĩnh với danh sách trống bên dưới; B3 — dòng meta quá hạn dùng đỏ #EF4444 ở 14px = 4,22:1, dưới ngưỡng 4,5:1 (TaskRow chưa sửa dù Dashboard đã sửa sang #F87171 ở việc 72); B4 — 3 thẻ = 3 khoảnh khắc màu, vi phạm nguyên tắc "1 khoảnh khắc màu duy nhất là số Quá hạn đỏ". Dùng chung (ViewHelper, ảnh hưởng S0/S1/S2/S4): I2 — thanh tiến độ trong thẻ việc cao 6px (demo 10px), khó thấy; I3 — cờ "Thiếu vật tư" nằm chung TextBlock nên không bao giờ hiện vàng #F59E0B như quy tắc.

### S1 — Danh sách việc (V1)

- Thiết kế: hàng lọc (tìm mã/tiêu đề + Dự án/Người/Trạng thái/Ưu tiên/Quá hạn/Chờ nghiệm thu) + bảng việc + phân trang; không sửa trực tiếp trong bảng.
- Demo: không có tìm kiếm/lọc/phân trang ở bất kỳ bảng nào. Đối thủ: ClickUp Table view; AMIS lọc "Việc của tôi / Việc cần làm / Liên quan đến tôi / Việc chờ duyệt".
- **Phát hiện U-S1-1: S1 đã tốt hơn demo; giữ, không lùi.** Khoảng trống duy nhất: chưa có chế độ xem Table dạng bảng tính dày (ClickUp) — xếp vào F5.
- **Bổ sung 96:** I4 — hàng lọc 1 hàng ~1.400px (6 ô + 2 checkbox) > vùng làm việc ~1.118px ở cửa sổ 1366px, StackPanel không wrap → các ô bên phải bị cắt (cùng họ C1/D1); I5 — SearchBox không nhãn/placeholder.

### S2 — Bảng tiến độ, Kanban (V1)

- Thiết kế: cột = 8 giai đoạn thi công, hiện tối đa 5 cột + cuộn ngang; trạng thái là chip màu trong thẻ, không phải cột; kéo-thả đổi giai đoạn (desktop).
- Demo: Kanban 3 cột (Chờ duyệt/Đang làm/Hoàn thành), đổi trạng thái bằng select — không kéo-thả thật. Đối thủ: ClickUp Board + Workload (gom việc theo người, tô màu người quá tải); AMIS Kanban kéo-thả đổi trạng thái/người.
- **Phát hiện U-S2-1 (trung bình–cao): 8 cột + cuộn ngang giấu việc.** 3 cột quan trọng có thể nằm ngoài màn hình. Sửa: gộp 8 giai đoạn thành 4–5 cột (VD Chuẩn bị / Thi công / Hoàn thiện / Nghiệm thu) hoặc thêm chế độ gọn; giữ kéo-thả (đã tốt hơn demo).
- **Phát hiện U-S2-2 (trung bình): chưa có Workload (xem tải theo người).** ClickUp Workload: lưới tải theo người/ngày/tuần, tô màu người quá tải. Xếp vào F5.
- **Bổ sung 96:** I6 — thẻ việc cùng nền #1E222D với nền cột → chìm, chỉ phân biệt bằng viền 1px (demo: cột xám nhạt + thẻ trắng); I7 — cột trống không có câu gợi ý thả thẻ (S11 pipeline đã có "Kéo thương vụ vào đây.").

### S3 — Chi tiết việc (V1; màn thợ dùng nhiều nhất)

- Thiết kế: 1 cột cuộn dọc, 6 khối (đầu việc · checklist · ảnh Trước/Trong/Sau · vật tư · nghiệm thu · lịch sử); % checklist = tick/tổng, không nhập tay; nút chính đổi theo trạng thái.
- Demo: thẻ thi công + thẻ Kanban (tiêu đề + người + hạn + select trạng thái). Đối thủ: 1Office — mọi thời hạn, tài liệu, trao đổi nằm ngay trên đầu việc.
- **Phát hiện U-S3-1 (trung bình–cao): 1 cột phí chiều rộng desktop.** Sửa: bố cục 2 cột trên desktop (trái: đầu việc + checklist + ảnh; phải: vật tư + nghiệm thu + lịch sử); Web giữ 1 cột.
- **Phát hiện U-S3-2: trạng thái trống/lỗi riêng cho S3 chưa được đặc tả** (file chỉ áp mẫu chung §5). Điền trong spec viết lại — xem §4.
- **Bổ sung 96:** I8 — 2 câu cảnh báo dùng đỏ #EF4444 ở 14px = 4,22:1; I9 (nhận định) — Body MaxWidth 900 căn trái, màn ≥1600px trống ~700px bên phải; I10 — nút "Kiểm tra kho" 48px nằm trong dòng chữ 15px, đội chiều cao dòng.

### S4 — Tổng quan dự án (V1)

- Thiết kế: đầu dự án + thanh tiến độ tổng (cyan) + 4 thẻ số (quá hạn · chờ nghiệm thu · vật tư thiếu · hoàn thành tuần này) + danh sách việc 5–10 dòng, việc tắc trước.
- Demo: thẻ tiến độ công trình (tên + hạng mục + thanh % + đội + giai đoạn + hạn chót). Đối thủ: FastWork dashboard dự án (doughnut + KPI + burn-up + tổng thu/chi/ngân sách).
- **Phát hiện U-S4-1 (trung bình): 4 thẻ số chỉ là số đếm, không có tiền và không có kế hoạch/thực tế.** Sửa: thêm dải thu–chi–ngân sách dự án (khi V2 tài chính có) + so sánh % kế hoạch vs thực tế (AMIS) vào thanh tiến độ tổng.
- **Bổ sung 96:** không có phát hiện mức code mới (tiêu đề 22px + mô tả 1 dòng đủ chuẩn; nút chính dùng PrimaryButton tím 48px).

### S5 — Tạo / sửa việc (V1)

- Thiết kế: form 1 cột, nhãn trên–ô nhập dưới, khoảng 8px; mã tự sinh `TT-000001`.
- Demo: form BOM 4 cột (dày, khó quét). **Phát hiện U-S5-1: giữ form 1 cột — đã tốt hơn demo.** Không sửa.
- **Bổ sung 96:** J13 — nút "Lưu việc" ở tiêu đề trên, nút "Hủy" ở cuối form (tách xa nhau); J7 — form MaxWidth 640 (S6: 760, S3: 900 — 3 chiều rộng khác nhau); J12 — nhãn trường màu xám TextSub (S10 dùng trắng — không thống nhất).

### S6 — Cài đặt & Sao lưu (V1)

- Thiết kế: 3 nhóm thu gọn (Chung · Người dùng & quyền · Cầu nối ERP cũ) + nhóm 4 Dữ liệu mẫu (V1.1).
- **Phát hiện U-S6-1 (cao, cho spec viết lại): nhóm "Cầu nối ERP cũ (P3)" đã lỗi thời — P3 hết hiệu lực theo lệnh Chủ tịch 06/12.** Toàn bộ §8 trong file thiết kế mô tả cầu nối cũng lỗi thời. Sửa: xóa nhóm này khỏi S6 và xóa §8 khỏi file thiết kế khi viết lại. (Kiểm chứng: THIET-KE-UI.md dòng 375–393 §8 + dòng 303–309 nhóm S6, đối chiếu lệnh 06/12 ghi ở dòng 700–703.)
- **Bổ sung 96:** J14 — nhóm "Cầu nối ERP cũ (P3)" vẫn còn đầy đủ trong code (xác nhận bằng code cho T1); J3g — nút "Xóa toàn bộ dữ liệu mẫu" dùng đỏ #EF4444 ở 15px bold = 4,22:1; J6 — cỡ chữ 15px dùng rải rác (Info, CountsTable, dòng trạng thái đợt mẫu).

### S7 — Dashboard (V1.2)

- Thiết kế: hàng lọc (Dự án/Người/Khoảng ngày) + lưới 6 biểu đồ cố định 2 cột × 3 hàng, thẻ cao ~260px + drill-down sang màn đã lọc + nút "Xuất báo cáo (in/PDF)". V2-14 thêm hàng KPI 4 thẻ + khối "Nhật ký nhắc gần đây" (chưa có trong 2.0.2).
- Demo: 4 KPI số lớn + dòng phụ ngữ cảnh + tiến độ công trình + nhật ký Bot. Đối thủ: FastWork (doughnut + KPI tô màu + burn-up + tiền), AMIS (kế hoạch vs thực tế, dashboard báo cáo thông minh), KiotViet (Tổng quan thời gian thực), ClickUp (30+ loại thẻ, 1 dashboard = 1 quyết định).
- **Phát hiện U-S7-1 (cao): bản 2.0.2 Chủ tịch test KHÔNG có hàng KPI.** S7 trong 2.0.2 chỉ có 6 biểu đồ, không có số lớn mở đầu — đúng điểm demo làm tốt nhất (KPI số lớn + dòng phụ). Hàng KPI đã thiết kế xong cho 2.1.0 (V2-14) — không thiết kế lại, chỉ xác nhận nó có trong 2.1.0 và là màn quản lý mặc định (xem U-S0-1).
- **Phát hiện U-S7-2 (cao): chưa có so sánh kế hoạch vs thực tế.** AMIS so sánh 2 đường trên cùng biểu đồ; TTP BĐ5 chỉ có % thực tế. Sửa: thêm đường/cột kế hoạch vào BĐ5 (dùng baseline S15) — gắn với F2.
- **Phát hiện U-S7-3 (trung bình): chưa có tiền theo dự án.** FastWork hiện tổng thu/chi/ngân sách ngay màn dự án. Sửa: thêm khi V2 tài chính có (gắn F2).
- **Phát hiện U-S7-4 (trung bình): thư viện biểu đồ chưa chốt — rủi ro nhìn.** Thiết kế ghi LiveCharts/OxyPlot "phải kiểm tra LICENSE thật trước khi giao code; nếu không đạt thì vẽ bằng hình khối WPF cơ bản" (dòng 772–779). Nếu vẽ bằng hình khối thì dashboard sẽ khác hẳn thiết kế. Sửa: chốt thư viện (kiểm LICENSE) trước khi viết spec lại — đây là quyết chặn, không phải chi tiết.
- **Bổ sung 96:** C1 — hàng lọc StackPanel không wrap ≈ 1.350px khi hiện Từ/Đến > 1.032px → nút "Xóa bộ lọc" bị cắt khi chọn khoảng ngày tùy chọn; C2 — nút "Mở Zalo Hub →" SecondaryButton 48px trong đầu thẻ 16px; C3 — ChartCard Margin 8 → lề ngoài 32px, khoảng giữa thẻ 16px (không đều); C4 — 4 thẻ KPI cùng TabIndex 9. Đã kiểm tra, không phải lỗi: ApplyResponsiveLayout dựng lại lưới KPI lúc chạy nên không có dải trống 110px; nhãn trục đã là 13px.

### S8 — Kho (V1.3)

- Thiết kế: dòng tóm tắt + hàng lọc + bảng vật tư (chip Hết hàng/Nguy cấp đỏ, Tồn thấp vàng; đủ tồn không chip) + khối "Cần mua" + hộp chi tiết (Tồn = Tồn đầu + Nhập − Xuất).
- Demo: bảng 8 cột `text-xs`, dòng sắp hết tô `bg-rose-50/60`. Đối thủ: KiotViet quản lý kho theo lô–hạn sử dụng + FEFO + giá vốn từng lô; 1Office định biên vật tư theo dự án.
- **Phát hiện U-S8-1: S8 đã tốt hơn demo (chip, lọc, "Cần mua", hộp chi tiết). Giữ.** Khoảng trống: lô/FEFO/giá vốn (F12) và định biên theo dự án (F6).
- **Phát hiện U-S8-2 (cho spec viết lại): định nghĩa "Cần mua" chưa đồng nhất trong file** — V1.3-2 ghi chỉ vật tư tồn = 0, V1.3-6 ghi cả thiếu một phần (quyết Giám đốc 08/12). Spec viết lại lấy theo quyết 08/12: hiện cả thiếu một phần (số còn thiếu = tổng cần − tồn).
- **Bổ sung 96:** J2 — tiêu đề cột lệch khỏi ô dữ liệu ~16px (tiêu đề Grid đủ 1.032px, hàng dữ liệu trong Border Padding 16 → lưới trong chỉ 1.000px); J3d — chip "Nguy cấp"/"Hết" dùng đỏ #EF4444 ở 13px bold = 4,22:1; J4 — nút "Thu gọn"/"Mở rộng" khối Cần mua dùng DangerTextButton (đỏ) cho hành động trung tính; J9 — dòng "Cần mua" có TextWrapping=Wrap trong StackPanel ngang nên Wrap không kích hoạt, có thể cắt phải. Kiểm tra dương tính: hàng lọc S8 vừa (~887px), không tràn.

### S9 — Phiếu kho (V1.3)

- Thiết kế: bảng phiếu + lọc + hộp chi tiết; phiếu đã lưu không sửa/không xóa (nhập sai thì tạo phiếu điều chỉnh ngược).
- Demo: khối "Lịch sử Phiếu" dòng `text-xs` + modal tạo phiếu. **Phát hiện U-S9-1: giữ quy tắc không sửa phiếu đã lưu (dấu vết kiểm toán) — chuyên nghiệp hơn demo.** Không sửa.
- **Bổ sung 96:** J1 — hàng lọc 1 hàng không wrap ≈ 1.247px > 1.032px → nút "Xóa bộ lọc" (và 1 phần ô tìm mã) bị cắt ở cửa sổ mặc định (cùng họ C1/D1/I4); J2 — tiêu đề cột lệch khỏi ô dữ liệu như S8.

### S10 — Tạo phiếu kho (V1.3)

- Thiết kế: form 1 cột tối đa 8 trường; chặn xuất vượt tồn ("Tồn chỉ còn X, không xuất được Y." + nút lưu mờ).
- Demo: modal tạo phiếu nhập/xuất. **Phát hiện U-S10-1: giữ — chặn xuất vượt tồn là điểm chuyên nghiệp demo không có.** Không sửa.
- **Bổ sung 96:** J3a — chữ lỗi dùng đỏ #EF4444 ở 14px = 4,22:1; J10 — ô "Ghi chú" là TextBox 1 dòng (nên AcceptsReturn + cao ~96 như ô checklist S5); J6 — cỡ chữ 15px; J12 — nhãn trường màu trắng (S5/S6 dùng xám TextSub). Kiểm tra dương tính: nút chọn loại phiếu đổi style đúng theo loại đang chọn (cùng mẫu đúng như D2).

### S11 — Báo giá (V2)

- Thiết kế: chuyển chế độ [Danh sách | Pipeline] + 5 cột pipeline (Tư vấn → Khảo sát → Báo giá → Ký hợp đồng → Bàn giao), kéo-thả đổi giai đoạn; lọc ngày (N5, 2.0.2); dòng nhật ký tỉ lệ thắng.
- Demo: thẻ báo giá + select đổi stage (không pipeline). Đối thủ: Buildertrend estimates/proposals (tiền bán hàng → sản xuất); KiotViet đa bảng giá.
- **Phát hiện U-S11-1: pipeline đã tốt hơn demo (nhìn được dòng chảy bán hàng). Giữ.** Khoảng trống: đa bảng giá theo loại khách (F, xem §3) và báo giá 3 mức tốt/hơn/tốt nhất (đã xếp V2.1 ở Đợt 4).
- **Bổ sung 96:** D1 — hàng lọc StackPanel không wrap ≈ 1.180px > 1.032px → nút "Xóa bộ lọc" bị cắt ở cửa sổ mặc định; D3 — hàng danh sách Margin dưới 8px + Padding dọc 10px, khác chuẩn nhà 16px/16px (hai màn cùng app, hai nhịp khác nhau). **D2 ĐÃ LOẠI:** kiểm chứng lại cho thấy nút chế độ [Danh sách | Pipeline] CÓ đổi style — Refresh() (QuotesView.xaml.cs:33-34) đặt nút đang chọn thành PrimaryButton tím; kết luận "không biết đang ở chế độ nào" là sai (xem §7).

### S12 — Soạn báo giá (V2)

- Thiết kế: form 1 cột, 4 nhóm thu gọn; hạng mục theo nhóm có tổng nhóm; chip Vật liệu/Nhân công; tự lưu nháp; VAT mặc định 10%, đặt cọc 50%; nút chính đổi theo trạng thái; nút ↑/↓ đổi thứ tự (quyết Giám đốc 08/12, giữ — không kéo-thả).
- Demo: bảng hạng mục phẳng + chiết khấu + VAT + tổng. **Phát hiện U-S12-1: nhóm hạng mục có tổng nhóm + tự lưu nháp đã tốt hơn demo. Giữ.** Khoảng trống nhỏ: file không ghi màu cụ thể cho 2 chip Vật liệu/Nhân công — spec viết lại phải ghi rõ (không để Code tự chọn).
- **Bổ sung 96:** E1 — hàng hạng mục tràn ≈ 1.188px (nút ↑/↓ 1 ký tự rộng tối thiểu 120px vì style SecondaryButton, QuoteEditView.xaml.cs:417-419) trong khi chỗ chứa chỉ ≈ 1.000px; ScrollViewer chỉ cuộn dọc → nút "Xóa" (và 1 phần nút ↓) bị cắt, không bấm được ở cửa sổ mặc định 1280 — **lỗi chức năng, hạng cao nhất nhóm code**; E2 — hàng hạng mục không có tiêu đề cột, 7 ô nhập không nhãn; E3 — tổng tiền dùng FontSize 15, cỡ lẻ ngoài thang nhà (13/14/16/22).

### S13 — Định mức vật tư, BOM (V2)

- Thiết kế: bảng BOM (lượng tinh × (1 + % hao hụt) riêng từng dòng, % mặc định theo nhóm đã kiểm chứng) + khối "Tính nhanh" (2.1.0) + khối Nhu cầu mua.
- Demo: form 4 cột + hộp công thức ghi "1m² ≈ 1,35 tấm MDF + 12m chỉ PVC + 4 cặp bản lề" — công thức SAI (chỉ tính MDF, không tính chỉ/bản lề; thiếu định nghĩa đơn vị). **Phát hiện U-S13-1: BOM của TTP đúng hơn demo; hộp công thức hiển thị là mẫu UI nên giữ (đã có trong "Tính nhanh" 2.1.0). Không copy công thức demo.** Việc còn mở: % hao hụt mặc định cần đối chiếu định mức thật của 1 xưởng trước khi đưa vào V2 (theo dõi từ Đợt 6).
- **Bổ sung 96:** F1 — chữ trùng: placeholder "% hao hụt chung" và dòng dưới ô nhập nói cùng 1 ý 2 lần; F2/F3 đã kiểm tra, không phải lỗi (nút "Tạo phiếu XK" đúng PrimaryButton 48px; hộp công thức 13px đúng chuẩn, không có số demo sai).

### S14 — Hợp đồng (V2)

- Thiết kế: bảng hợp đồng + chi tiết (lịch thanh toán theo đợt + đính kèm ảnh/scan hợp đồng đã ký); trạng thái Chưa ký → Đã ký → Hoàn tất thanh toán.
- Demo: không có màn hợp đồng (chỉ bảng bảo hành). Đối thủ: Buildertrend contracts + ký số; 1Office 1Sign ký online hàng loạt.
- **Phát hiện U-S14-1: không có gì để đối chiếu trong demo — màn này TTP làm trước demo.** Khoảng trống: chữ ký số (F11) và nhắc hạn thanh toán tự động (F1).
- **Bổ sung 96:** J2 — tiêu đề cột lệch khỏi ô dữ liệu (2 cột `*`, lệch rõ nhất); J3c — chip "Hủy" dùng đỏ #EF4444 ở 13px bold; J4 — nút "Đóng chi tiết" dùng DangerTextButton (đỏ) cho hành động trung tính; J6 — cỡ chữ 15px rải rác; J8 — EmptyText lộ mã nội bộ "S12" ("tạo từ báo giá đã duyệt ở S12").

### S15 — Gantt (V2)

- Thiết kế: 2 thanh/việc (baseline viền tím + thực tế cyan) + cờ Trễ ±10 điểm phần trăm; phụ thuộc đơn giản theo thứ tự giai đoạn; nút "Chốt kế hoạch" chụp baseline.
- Demo: không có Gantt. Đối thủ: FastWork Gantt theo WBS + 4 loại phụ thuộc SS/FS/SF/FF; ClickUp Gantt/Timeline; AMIS Gantt.
- **Phát hiện U-S15-1: Gantt TTP đã hơn demo (demo không có) và có baseline — giữ.** Khoảng trống: chưa có trình sửa phụ thuộc tùy ý (quyết pha 1 — giữ), chưa có lớp Workload trên Gantt (F5).
- **Bổ sung 96:** J3b — cờ "Trễ" dùng đỏ #EF4444 ở 13px bold = 4,22:1; J5 — nhãn tuần "dd/MM" 12px, dưới cỡ tối thiểu 13px. Kiểm tra dương tính: hàng chọn dự án vừa (~780px), không tràn.

### S16 — Zalo Hub (V2-14; chưa có trong 2.0.2)

- Thiết kế: 3 cột 4/5/3, khung chat cao cố định 560px, bong bóng tím (mình soạn) / thẻ (hệ thống), 3 mẫu nhắc giữ nguyên chữ demo, nút "Soạn Báo Cáo Tiến Độ", quét nhắc quá hạn theo ngày thật của máy.
- Demo: đúng 3 cột 4/5/3, chat 560px, bong bóng xanh Zalo, icon emoji, không tìm kiếm. **Phát hiện U-S16-1: S16 copy đúng bố cục demo — đạt parity theo thiết kế.** Điểm yếu copy theo demo: không có tìm kiếm/lọc trong khung chat và danh sách thành viên. Sửa (thấp–trung bình): thêm ô tìm trong chat + lọc thành viên khi viết spec.
- **Phát hiện U-S16-2: S16 là màn duy nhất trong file giữ emoji (tên 3 mẫu nhắc) theo quyết giữ nguyên chữ demo — ghi rõ là ngoại lệ, không phải quy tắc.** Các màn khác không dùng emoji.
- **Bổ sung 96:** G1 — khung chat cao cố định 560px, ở màn 768px ô nhập + nút "Soạn tin" bị cắt (MainGrid không cuộn ngoài); G2 — 4 nút PrimaryButton tím 48px cùng hiện (toolbar + đầu khung chat + ô nhập + màn trống), vi phạm "tối đa 1 nút chính mỗi màn"; G3 — nút bật/tắt "Đưa nhóm vào Quét & Nhắc" là SecondaryButton 48px chữ 13; G4 — nút "Sao chép"/"Đánh dấu đã gửi" SecondaryButton 48px chữ 12px trong bong bóng chat; G5 — nút "+ Thêm" thành viên SecondaryButton 48px trong đầu thẻ; G6 — nút "🔔 Quét & Nhắc Việc Quá Hạn" có emoji trong nhãn (nhà không dùng emoji trong nhãn nút, trừ tên mẫu nhắc đã chốt).

## 3. Chức năng: thiếu / yếu / thừa — xếp hạng theo giá trị cho người dùng

| # | Tính năng | Trạng thái TTP | Đối thủ làm mẫu | Mức | Ghi chú |
|---|---|---|---|---|---|
| F1 | Nhắc việc / nhắc hạn / cảnh báo trễ tự động + thông báo trong app | THIẾU — chỉ có nhắc sao lưu 7 ngày; quét Zalo V2-14 là bấm tay, không tự động | FastWork (nhắc thời gian thực), AMIS (cảnh báo trễ + giai đoạn tự chuyển), Base (thông báo tức thời mọi thay đổi) | Must V1.2 | Giá trị cao nhất: app "sống" thay vì tĩnh; Zalo tầng trả phí (OA/ZNS) là bước sau, không thay nhắc trong app |
| F2 | So sánh kế hoạch vs thực tế + tiền theo dự án (thu–chi–ngân sách) | YẾU — S7 có % thực tế, chưa có baseline so sánh; chưa có tiền dự án | AMIS (kế hoạch vs thực tế), FastWork (tổng thu/chi/ngân sách + burn-up) | Must V1.2 (so sánh) / Must V2 (tiền) | Gắn U-S7-2, U-S7-3, U-S4-1 |
| F3 | Soạn–xem trước–gửi báo cáo tiến độ cho khách | THIẾU — S7/S16 soạn nháp nhưng chưa có bước xem trước đúng như khách nhận | Buildertrend Client Updates (preview đúng thứ khách thấy rồi mới đăng) | Must V1.2 | Gắn Zalo tầng miễn phí (Đợt 6): soạn trong app → xem trước → chia sẻ 1 chạm |
| F4 | Checklist có tỷ trọng, tự tính % tiến độ | THIẾU — % = tick/tổng, mọi bước nặng như nhau | AMIS (checklist có tỷ trọng, tự tính %; tiến độ dự án tự tổng hợp từ việc con) | Must V1.2 | Cần đối chiếu: checklist TTP hiện không có trọng số (THIET-KE-UI.md S3) |
| F5 | Chế độ xem Table (bảng tính) + Workload (tải theo người) | THIẾU — có danh sách + Kanban + dashboard; chưa có Table/Workload | ClickUp (16 views, 1 dataset), FastWork (phân bổ nguồn lực) | Should V1.2 | Table rẻ (dữ liệu đã có); Workload cần phân công theo ngày |
| F6 | Dự toán + định biên vật tư theo dự án, cảnh báo vượt | THIẾU — có báo giá (V2) và kho (V1.3) nhưng chưa nối: chưa có "định mức vật tư theo dự án + cảnh báo vượt" | 1Office (định biên vật tư + cảnh báo vượt dự toán ngay khi giao việc) | Must V2 | Cầu nối báo giá–kho–BOM, chưa có trong Đợt 4 — điểm mới của đợt này |
| F7 | Báo giá duyệt → tự tạo dự án + tự tạo phiếu xuất kho | YẾU — V2-4 đã có "Tạo dự án" (1 transaction) + S13 "Tạo phiếu XK" bấm tay | Buildertrend (selections duyệt xong → PO sinh tự động, không gợi ý tay) | Must V2 | Nâng Đợt 6 #10 từ "tự sinh phiếu" lên "tự động, không bấm tay" |
| F8 | Chế độ xem Eisenhower | THIẾU — đã xếp chế độ xem phụ V1.2 ở Đợt 6 | AMIS (Eisenhower là view chuẩn) | Should V1.2 | AMIS xác nhận đây là view chuẩn, không phải ý riêng của demo |
| F9 | Mẫu dự án + import Excel + sao chép dự án mẫu | YẾU — mẫu việc đã chốt V2; chưa có mẫu dự án/import | FastWork (sao chép dự án mẫu/import Excel), 1Office (thư viện mẫu) | Should V2 | Mẫu dự án 5 bước đã có ở S4 (V2-7); thêm import Excel |
| F10 | Theo dõi bảo hành + nhắc bảo trì | THIẾU — S14 có đính kèm, chưa có theo dõi/nhắc | Buildertrend (Warranties) | Could V2.1 | Đã xếp V2.1 ở Đợt 4/6 |
| F11 | Chữ ký số | THIẾU — ký tay lưu ảnh/scan ở pha 1 | 1Office (1Sign) | Could V2.1+ | Sau nghiên cứu pháp lý riêng (Đợt 6 #9) |
| F12 | Kho theo lô + FEFO + giá vốn từng lô | THIẾU — V1.3 chỉ có tồn = đầu + nhập − xuất | KiotViet (lô–hạn sử dụng + FEFO + giá vốn từng lô) | Could V2.1 | Vật tư nội thất ít hết hạn; ưu tiên thấp hơn giá trị tồn kho |
| F13 | Việc con (subtask) + việc lặp lại tự tạo theo chu kỳ | THIẾU — checklist không phải việc con; chưa có lặp lại | Base (subtask + công việc lặp lại) | Should V2 | Lịch lặp tự tạo đã xếp V2 ở Đợt 6 |
| F14 | Đa bảng giá theo loại khách (bán lẻ/đại lý/sỉ) | THIẾU | KiotViet (đa bảng giá) | Should V2 | Gắn báo giá V2 |
| — | AI (gợi ý việc, tóm tắt, Brain/Super Agents) | — | ClickUp 4.0, AMIS, Buildertrend AI | Chỉ theo dõi | Trái offline-first + miễn phí mặc định |
| — | Cổng khách cloud / thanh toán online / Lead-CRM | — | Buildertrend, Base, KiotViet | Skip | Đã xếp Skip ở Đợt 5; TTP offline-first, Web thợ là kênh nội bộ |

**THỪA (cần bỏ, không phải làm thêm):**
- **T1 — Cầu nối ERP cũ (P3) trong S6 + §8 file thiết kế:** thừa hoàn toàn sau lệnh 06/12. Bỏ khỏi spec viết lại (xem U-S6-1).
- **T2 — 3 dải tóm tắt trùng vai (S0/S4/S7):** S0 (việc hôm nay), S4 (1 dự án), S7 (toàn công ty) đều mở bằng thẻ số nhưng chưa phân vai rõ — người dùng không biết mở màn nào để biết điều gì. Không thêm màn thứ 4; spec viết lại phải ghi rõ "việc của màn này là gì" cho từng màn (S0 = việc của tôi hôm nay; S7 = sức khỏe toàn công ty; S4 = sức khỏe 1 dự án).
- **T3 — Không có tính năng thừa nào khác đáng cắt.** S11 pipeline và S2 Kanban đều là bảng nhưng khác miền (bán hàng vs thi công) — giữ cả hai. Các màn còn lại mỗi màn 1 nhiệm vụ theo đúng nguyên tắc file thiết kế.

## 4. Danh sách sửa / thiết kế lại xếp hạng — bàn giao cho Thiết kế viết spec lại

Xếp theo giá trị cho người dùng (kết hợp "Chủ tịch nhìn thấy gì đầu tiên" + "đối thủ nào cũng có"). Mục "Quyết" là việc cần Giám đốc/Chủ tịch quyết, không phải việc Thiết kế tự chọn.

| Hạng | Việc | Màn/liên quan | Đích | Ghi chú |
|---|---|---|---|---|
| 1 | Màn mở mặc định theo vai trò + hàng KPI S7 là màn quản lý mặc định | S0, S7 | 2.1.0 (KPI đã thiết kế) + spec lại (vai trò) | U-S0-1, U-S7-1. KPI đã có trong V2-14 — xác nhận có trong 2.1.0, không thiết kế lại. Vai trò mặc định là quyết mới. |
| 2 | Nhắc việc / nhắc hạn / cảnh báo trễ tự động + thông báo trong app | Toàn app | V1.2 | F1. Tính năng thiếu có giá trị cao nhất. |
| 3 | So sánh kế hoạch vs thực tế trên dashboard (dùng baseline S15) | S7 (BĐ5) | V1.2 | U-S7-2, F2. |
| 4 | Soạn–xem trước–gửi báo cáo tiến độ (xem trước đúng như khách nhận) | S7/S16 | V1.2 | F3, mẫu Buildertrend. |
| 5 | Checklist có tỷ trọng, tự tính % | S3 | V1.2 | F4. |
| 6 | Đặc tả riêng từng màn: mật độ, khoảng cách, cỡ chữ từng màn | Toàn bộ S0–S16 | Spec viết lại | U-X3 (§5 dưới). Hiện chỉ có chuẩn chung — đây là lỗ cấu trúc của file thiết kế. |
| 7 | Nhóm sidebar 12 mục thành nhóm có tiêu đề (VD Công việc / Kho / Bán hàng / Zalo) | Sidebar | Spec viết lại | U-X6. Không thêm mục mới, chỉ nhóm lại. |
| 8 | Điền trạng thái trống/lỗi/tải riêng cho S1, S2, S3, S4, S14, S15 | S1–S4, S14, S15 | Spec viết lại | U-S3-2, §1 tiêu chí 6. Mẫu chung §5 đã có — chỉ thiếu điền riêng. |
| 9 | Bố cục 2 cột trên desktop cho S3 | S3 | Spec viết lại | U-S3-1. Web giữ 1 cột. |
| 10 | Gộp 8 cột Kanban thành 4–5 cột hoặc thêm chế độ gọn | S2 | Spec viết lại | U-S2-1. Giữ kéo-thả. |
| 11 | Chế độ xem Table + Workload | S1, S2/S7 | V1.2 | F5. Table rẻ; Workload cần phân công theo ngày. |
| 12 | Chế độ xem Eisenhower | S1/S2 | V1.2 | F8. Đã xếp V1.2 từ Đợt 6. |
| 13 | Chốt thư viện biểu đồ S7 (kiểm LICENSE LiveCharts/OxyPlot) trước khi viết spec | S7 | Quyết chặn trước spec | U-S7-4. Nếu không đạt thì vẽ hình khối — phải biết trước khi đặc tả. |
| 14 | Xóa cầu nối ERP cũ khỏi S6 + xóa §8 khỏi file thiết kế | S6 | Spec viết lại | U-S6-1, T1. |
| 15 | Ghi rõ vai trò từng màn tóm tắt (S0/S4/S7) + ghi màu 2 chip Vật liệu/Nhân công (S12) + thống nhất định nghĩa "Cần mua" (S8) | S0/S4/S7/S12/S8 | Spec viết lại | T2, U-S12-1, U-S8-2. Toàn việc dọn file, không phải tính năng mới. |
| 16 | Dự toán + định biên vật tư theo dự án, cảnh báo vượt | S4/S8/S12/S13 | V2 | F6. Điểm mới của đợt này. |
| 17 | Báo giá duyệt → tự tạo dự án + tự tạo phiếu xuất kho (không bấm tay) | S12/S13/S14 | V2 | F7. Nâng Đợt 6 #10 lên tự động. |
| 18 | Tiền theo dự án trên S7 + S4 (thu–chi–ngân sách) | S7, S4 | V2 | F2 (phần tiền), U-S7-3, U-S4-1. |
| 19 | Mẫu dự án + import Excel + đa bảng giá + việc con/việc lặp lại | S4/S5/S12 | V2 | F9, F13, F14. |
| 20 | Bảo hành + nhắc bảo trì; chữ ký số (sau nghiên cứu pháp lý); kho theo lô/FEFO/giá vốn | S14, S8 | V2.1+ | F10, F11, F12. |
| Q1 | **ĐÃ QUYẾT: theme sáng, mặc định sáng, giữ tối làm tùy chọn** (Trợ lý quyết, ghi theo MEMORY.md 09/12) | Toàn app | Áp dụng trong spec viết lại | U-X1. |
| Q2 | **ĐÃ QUYẾT: bo góc thẻ 12px** (Trợ lý quyết, ghi theo MEMORY.md 09/12) | Toàn app | Áp dụng trong spec viết lại | U-X7. |
| Q3 | **ĐÃ QUYẾT: giữ OxyPlot** (xem §7 — bảng 3 cột) | S7 | Áp dụng trong spec viết lại | U-S7-4. |

**Bổ sung việc 96 — lỗi mức code đã kiểm chứng (xếp hạng, chèn vào bảng trên):**

| Hạng 96 | Việc | Màn/liên quan | Đích | Ghi chú |
|---|---|---|---|---|
| 96-1 (ngang hạng 1–2) | S12: nút "Xóa" hạng mục bị cắt, không bấm được ở cửa sổ mặc định 1280 (hàng tràn ≈ 1.188px do nút ↑/↓ rộng tối thiểu 120px) | S12 | Spec viết lại | E1. Lỗi chức năng ở cửa sổ mặc định — hạng cao nhất nhóm code. Sửa gốc: thêm style nút nhỏ (xem 96-3), không bỏ nút ↑/↓ (quyết N8 giữ nút ↑/↓). |
| 96-2 (ngang hạng 2–3) | Hàng lọc tràn, cắt nút "Xóa bộ lọc" ở 4 màn S7/S11/S1/S9 (cùng mẫu StackPanel không wrap) | S7, S11, S1, S9 | Spec viết lại | C1/D1/I4/J1. Lỗi hệ thống, sửa 1 lần thành mẫu chung (wrap 2 hàng hoặc thu hẹp ô + đưa "Xóa bộ lọc" ra hàng riêng). |
| 96-3 (ngang hạng 3–4) | Thiếu style nút nhỏ trong toàn app (mọi nút inline đều 48px) | Toàn app | Spec viết lại | A5. Nguyên nhân hệ thống của E1/C2/G3/G4/G5/I10. Thêm style nút nhỏ (VD cao 32px) cho nút inline. |
| 96-4 (ngang hạng 4–5) | S16: 4 nút chính tím cùng lúc + khung chat 560px cắt ô nhập ở màn 768px | S16 | Spec viết lại | G1/G2. Vi phạm "tối đa 1 nút chính mỗi màn" + mất ô nhập. |
| 96-5 (ngang hạng 5–6) | Chữ đỏ #EF4444 dưới 4,5:1 ở 10+ chỗ (TaskRow, 2 cảnh báo S3, S10, S15, S14, S8, 2 hộp thoại, nút xóa dữ liệu mẫu S6) | Toàn app | Spec viết lại | B3/I1/I8 + J3a–J3g. Sửa 1 lần toàn app sang RedText #F87171 như Dashboard đã sửa ở việc 72. |
| 96-6 | Tiêu đề cột lệch khỏi ô dữ liệu ~16px ở S8/S9/S14 | S8, S9, S14 | Spec viết lại | J2. Cho tiêu đề cùng lề ngang 16px như hàng dữ liệu. S11 có thể dính cùng mẫu — kiểm lại khi viết spec. |
| 96-7 | S12 không tiêu đề cột + tổng tiền 15px + cỡ chữ 15px rải rác (S6/S14/hộp thoại) | S12, S6, S14 | Spec viết lại | E2/E3/J6. Quy thang chữ về 13/14/16/22; thêm hàng tiêu đề cột cho S12. |
| 96-8 | Khung chung: cửa sổ mặc định 1280×800 cao hơn màn 1366×768 (A1); sidebar 200px chật với 12 mục (A2); UserPicker 48px trong thanh 56px (A4); dòng "Web thợ: localhost:8080" trong sidebar (A3) | MainWindow | Spec viết lại | A1–A4. A2 nuance: tài khoản không phải Quản lý chỉ thấy 9 mục (3 mục báo giá/hợp đồng/Zalo ẩn). |
| 96-9 | S0 màn trống hiện 4 tiêu đề tĩnh (B2); 3 khoảnh khắc màu (B4); viền trên 4px trên thẻ bo tròn (B1) | S0 | Spec viết lại | B1/B2/B4. |
| 96-10 | S2 thẻ chìm vào nền cột (I6) + cột trống không gợi ý (I7); S3 MaxWidth 900 (I9, nhận định); S13 chữ trùng (F1); S7 lề thẻ không đều (C3) + trùng TabIndex KPI (C4) | S2, S3, S13, S7 | Spec viết lại | I6/I7/I9/F1/C3/C4. |
| 96-11 | Nhóm nhỏ, sửa cùng 1 vòng: DangerTextButton cho hành động trung tính (J4); thứ tự nút hộp thoại không thống nhất (J11); nút Lưu/Hủy S5 tách 2 đầu (J13); nhãn trường 2 màu (J12); chiều rộng form 3 cỡ 640/760/900 (J7); ô Ghi chú S10 1 dòng (J10); S14 lộ mã "S12" (J8); nhãn tuần Gantt 12px (J5); thanh tiến độ 6px (I2); cờ thiếu vật tư không vàng (I3) | S5, S6, S8, S10, S14, S15, hộp thoại | Spec viết lại | J4/J11/J13/J12/J7/J10/J8/J5/I2/I3. |

**Web H1–H6 (sloplint clean 0/0/0, chỉ chi tiết tinh — không xếp hạng chung với desktop):** H1 — 7 tab flex:1 wrap 2 hàng, hàng dưới 3 tab rộng hơn hàng trên 4 tab; H2 — thẻ số .stat padding 12px 4px, nhãn "Việc chờ nghiệm thu" ngắt 2–3 dòng; H3 — 4 bán kính bo khác nhau (chip 4px, tab/nút/stat 6px, thẻ 10px, drawer 16px) trong khi WPF thống nhất 8px; H4 — tab đang chọn dùng nền xanh dương nhạt, không phải tím #7C3AED; H5 — nhãn trục biểu đồ cột .col-label 12px (WPF đã sửa lên 13px); H6 — token chết **~20 dòng, không phải ~90 dòng như file DU-LIEU-93 ghi** (đã kiểm chứng lại bằng grep, xem §7).

**Đã loại khỏi danh sách sửa:** D2 (nút chế độ [Danh sách | Pipeline] "không biết đang ở chế độ nào") — **sai**: Refresh() (QuotesView.xaml.cs:33-34) đặt nút đang chọn thành PrimaryButton tím. Không sửa.

**Kiểm tra dương tính (đã kiểm chứng, không sửa):** nút chọn loại phiếu S10 đổi style đúng theo loại đang chọn; hàng lọc S8 vừa (~887px); hàng chọn dự án S15 vừa (~780px); nút "Tạo phiếu XK" S13 đúng PrimaryButton 48px; hộp công thức S13 13px đúng chuẩn, không có số demo sai; ApplyResponsiveLayout dựng lại lưới KPI S7 lúc chạy nên không có dải trống 110px; nhãn trục biểu đồ S7 đã là 13px.


## 5. Nợ trong file thiết kế + điều KHÔNG copy từ demo

**Nợ trong `THIET-KE-UI.md` (spec viết lại phải dọn, không mang sang):**
- §8 cầu nối ERP cũ (dòng 375–393) + nhóm S6 "Cầu nối ERP cũ" — lỗi thời sau lệnh 06/12.
- V1.1-10 (dòng 663–677) ghi "không làm kho/báo giá trong TTP, chỉ cầu nối đọc ở V2 theo P3" — đảo ngược bởi lệnh 06/12; V1.2-10 đã cập nhật đúng hơn nhưng V1.1-10 không sửa lại.
- V2-3 VAT (dòng 1384–1387) ghi "không ghi số mặc định" — quyết Giám đốc 08/12 đã chốt VAT 10%, đặt cọc 50%, cờ Trễ 10pp, mã BG-/HD-000001, hạn việc = ngày tạo + 30 ngày, hao hụt theo nhóm — nằm cuối V2-12, không sửa ngược vào V2-3/V2-5/V2-6.
- "Cần mua" 2 định nghĩa (V1.3-2 chỉ tồn = 0; V1.3-6 cả thiếu một phần) — lấy theo quyết 08/12.
- Chưa chốt: giới hạn dung lượng ảnh (~500KB–1MB/ảnh đề xuất), ngưỡng nhắc sao lưu (7 ngày đề xuất), "việc ẩn" gồm giai đoạn nào (chỉ thi công thô đề xuất), thư viện biểu đồ S7 (LICENSE chưa kiểm).
- Mật độ/khoảng cách/cỡ chữ riêng từng màn gần như không có (chỉ chuẩn chung + vài số riêng: thẻ S7 ~260px, KPI ~110px, chat S16 560px, DatePicker S11 150px, thumbnail 160×90px) — spec viết lại phải điền (hạng 6).

**Điều KHÔNG copy từ demo (demo làm kém hơn chuẩn chuyên nghiệp):**
- Chữ 12px dày đặc (`text-xs` 68 lần) — giữ sàn 13px của TTP.
- Icon emoji thay icon vector — giữ icon + nhãn; ngoại lệ duy nhất là tên 3 mẫu nhắc S16 (giữ nguyên chữ demo theo quyết).
- Không có empty state / màn lỗi / loading / tìm kiếm / lọc / phân trang — TTP đã có mẫu §5 và lọc ở S1/S8/S9/S11; không lùi.
- Zalo "tự động" giả, công thức BOM sai, localStorage + Tailwind CDN (cần mạng — trái offline-first), Kanban không kéo-thả thật — không copy hành vi, chỉ tham khảo bố cục (KPI 4 thẻ, Zalo Hub 3 cột, hộp công thức hiển thị).
- Kiến trúc 1 file HTML + CDN — không phải kiến trúc sản phẩm.

## 6. Bàn giao tiếp theo

- File này là đầu vào cho Thiết kế viết spec lại (mục V2-15 trong `THIET-KE-UI.md` hoặc file spec riêng — Thiết kế chọn, Giám đốc duyệt): hạng 1–15 + Q1–Q3 trước, hạng 16–20 theo phiên bản đã ghi. Code làm 1 mạch lớn sau khi spec duyệt; Kiểm thử kiểm 1 lần.
- Không chặn đóng gói 2.1.0 (việc 92): hàng KPI S7 + S16 + "Tính nhanh" S13 đã thiết kế xong cho 2.1.0 — đợt này không thiết kế lại chúng, chỉ xác nhận chúng có trong 2.1.0.
- Việc 96 bổ sung xong (09/12): kiểm chứng DU-LIEU-93 (42/44 đúng; loại D2; sửa H6 thành ~20 dòng) + đọc nốt S5/S6/S8/S9/S10/S14/S15 và 6 hộp thoại (J1–J14) + chốt Q3 giữ OxyPlot — xem §7. Vòng spec viết lại làm FILE SPEC RIÊNG (Giám đốc duyệt 10:17).
- Việc đứng nghiên cứu liên tục (id 25) vẫn TẠM DỪNG theo lệnh Chủ tịch 09/12 — việc 95 này là việc nghiên cứu cụ thể do Giám đốc giao riêng, không phải đợt quét liên tục; không ghi thêm vào `NGHIEN-CUU-LIEN-TUC.md`.

## 7. Bổ sung việc 96: kiểm chứng DU-LIEU-93 + màn chưa đọc + Q1/Q2/Q3 (09/12/2026)

- Lý do: tin Giám đốc chuyển file DU-LIEU-93 tới lúc 10:13:21, sau khi phòng báo xong việc 95 5 giây nên file bàn giao chưa có các phát hiện này. Giám đốc đã đọc cả 2 file và đối chiếu: các điểm DU-LIEU-93 thật sự chưa có trong nghiên cứu 95.
- Phương pháp: đọc file DU-LIEU-93-CHO-NGHIEN-CUU-LAI.md (86 dòng) + kiểm chứng lại từng điểm bằng code trên đĩa (không copy mù) + đọc nốt S5/S6/S8/S9/S10/S14/S15 và 6 hộp thoại. Kết quả kiểm chứng: **44 điểm trong file DU-LIEU-93: 42 ĐÚNG, 1 SAI (D2 — đã loại), 1 đúng bản chất nhưng sai số lượng (H6 — ~20 dòng, không phải ~90 dòng).**
- **D2 SAI — đã loại khỏi danh sách sửa:** file ghi 2 nút chế độ [Danh sách | Pipeline] giống hệt nhau, handler chỉ đổi cờ, không đổi trạng thái hiển thị nút. Kiểm chứng lại: handler đúng là chỉ đổi cờ `_pipelineMode` + gọi `Refresh()`, nhưng `Refresh()` (QuotesView.xaml.cs:33-34) CÓ đổi style — `ListModeButton.Style = _pipelineMode ? SecondaryButton : PrimaryButton`, `PipelineModeButton` ngược lại — nút chế độ đang chọn hiển thị tím PrimaryButton. Kết luận "không biết đang ở chế độ nào" là sai.
- **H6 sửa số liệu:** token chết trên Web xác nhận bằng grep `var(--x)`: `--section-gap*` 0 lần, `--container`/`--gutter` chỉ trong quy tắc `.container` mà `.container` không xuất hiện trong `index.html`, `[data-slot]` 0 lần trong `index.html` — **tổng ~20 dòng chết, không phải ~90 dòng**. Kết luận (không ảnh hưởng hiển thị, ưu tiên thấp) vẫn giữ.
- Các điểm DU-LIEU-93 đã kiểm chứng đúng được chèn vào §2 từng màn (mục "Bổ sung 96") và xếp hạng ở §4 (bảng 96-1–96-11). Phát hiện mới từ màn/hộp thoại chưa đọc (J1–J14) nằm trong bảng dưới.

### 7.1 Phát hiện mới từ màn/hộp thoại chưa đọc (J1–J14, đã kiểm chứng bằng code)

| # | Phát hiện | File:line + giá trị hiện tại | Sửa thành gì |
|---|---|---|---|
| J1 | Hàng lọc S9 tràn, cắt nút "Xóa bộ lọc" (nặng, cùng họ C1/D1/I4) | SlipsView.xaml:33-48 — 1 hàng không wrap ≈ 1.247px > 1.032px | Cùng 1 cách sửa cho cả 4 màn: wrap 2 hàng (hoặc thu hẹp ô + đưa "Xóa bộ lọc" ra hàng riêng), viết 1 lần thành mẫu chung |
| J2 | Tiêu đề cột lệch khỏi ô dữ liệu ở S8, S9, S14 | Header Grid rộng đủ 1.032px; hàng dữ liệu trong Border Padding 16 → lưới trong chỉ 1.000px; cột `*` hấp thụ hết 32px chênh lệch (S8 InventoryView.xaml.cs:120-128 vs 140-157; S9 SlipsView.xaml.cs:88-104 vs 113-132; S14 ContractsView.xaml.cs:61-74 vs 91-106) | Cho hàng tiêu đề cùng lề ngang 16px như hàng dữ liệu. S11 có thể dính cùng mẫu — kiểm lại khi viết spec |
| J3 | Chữ đỏ #EF4444 dưới 4,5:1 ở 7 chỗ mới (mở rộng B3/I1/I8) | J3a S10 ErrorText 14px (SlipEditView.xaml:74); J3b S15 cờ "Trễ" 13px bold (GanttView.xaml.cs); J3c S14 chip "Hủy" 13px bold (ContractsView.xaml.cs); J3d S8 chip "Nguy cấp"/"Hết" 13px bold (InventoryView.xaml.cs); J3e MaterialDetailDialog.cs:60-70 (14px bold); J3f ImportDialog.cs:124,149,158 (14px, 3 chỗ); J3g S6 nút xóa dữ liệu mẫu 15px bold (SettingsView.xaml.cs) | Đổi tất cả sang RedText #F87171 như Dashboard đã sửa ở việc 72 (1 lần, toàn app) |
| J4 | DangerTextButton (chữ đỏ, 48px) cho hành động không nguy hiểm | S8 InventoryView.xaml:84 (nút "Thu gọn"/"Mở rộng" khối Cần mua); S14 ContractsView.xaml.cs (nút "Đóng chi tiết") | Dùng nút chữ trung tính (hoặc SecondaryButton khi có style nút nhỏ); giữ đỏ chỉ cho xóa/hủy dữ liệu |
| J5 | Nhãn tuần Gantt 12px | GanttView.xaml.cs — nhãn "dd/MM" FontSize 12 | Tăng lên 13px như nhãn trục S7 đã sửa |
| J6 | Cỡ chữ 15px dùng rải rác | S6 (Info, CountsTable, dòng trạng thái đợt mẫu); S14 (dòng thông tin, "Đã thu/Còn lại", dòng tiền đợt, "Đợt N:"); MaterialDetailDialog.cs; SlipDetailDialog.cs; ImportDialog.cs | Quy về 14px cho chữ thường, 16px bold cho dòng nhấn — 1 quyết trong spec, áp toàn app |
| J7 | Chiều rộng cột form khác nhau theo màn | S5/S10 MaxWidth 640; S6 MaxWidth 760; S3 MaxWidth 900 (I9) — đều căn trái | Thống nhất 1 chiều rộng cột nội dung (đề xuất 760px) cho mọi màn form/chi tiết |
| J8 | Chữ trong màn hiện mã nội bộ "S12" | ContractsView.xaml:29 + ContractsView.xaml.cs — EmptyText "Chưa có hợp đồng nào — tạo từ báo giá đã duyệt ở S12." | "Chưa có hợp đồng nào — tạo từ một báo giá đã duyệt." |
| J9 | Dòng "Cần mua" dài không ngắt được, có thể bị cắt phải | InventoryView.xaml.cs (RenderNeeds) — TextBlock TextWrapping=Wrap trong StackPanel NGANG (cấp chiều rộng vô hạn cho con nên Wrap không kích hoạt); ScrollViewer ngoài chỉ cuộn dọc | Bỏ StackPanel ngang trong, đặt TextBlock trực tiếp vào NeedsList (hoặc đặt MaxWidth) để Wrap hoạt động thật |
| J10 | Ô "Ghi chú" S10 là TextBox 1 dòng | SlipEditView.xaml — NoteBox không AcceptsReturn, cao 48px, 1 dòng | AcceptsReturn=true, Height ~96 như ô checklist ở S5 |
| J11 | Thứ tự nút trong hộp thoại không thống nhất | MaterialDialog.cs [Lưu vật tư][Hủy] (chính trước); BaselineConfirmDialog.cs [Hủy][Chốt lại]; QuickCalcConfirmDialog.cs [Hủy][Tạo phiếu] (hủy trước) | Chọn 1 thứ tự duy nhất cho mọi hộp thoại (đề xuất nút chính trước như MaterialDialog), ghi vào spec |
| J12 | Nhãn trường lúc xám lúc trắng giữa các màn | S5/S6 nhãn 14px Foreground TextSub (xám); S10 nhãn 14px màu mặc định (trắng) | Chốt 1 màu nhãn trong spec (đề xuất TextSub như S5/S6) |
| J13 | Nút Lưu/Hủy ở S5 nằm 2 đầu form | TaskEditView.xaml — "Lưu việc" (PrimaryButton) ở DockPanel tiêu đề; "Hủy" (SecondaryButton) ở cuối form sau ghi chú | Đặt cả 2 nút cùng nhau (cùng ở tiêu đề hoặc cùng ở cuối form) |
| J14 | Nhóm "Cầu nối ERP cũ (P3)" vẫn còn trong S6 — xác nhận chéo T1 | SettingsView.xaml.cs — GroupTitle("Cầu nối ERP cũ (P3)") + 2 nút "Xuất việc (JSON cầu nối)"/"Nhập việc (JSON cầu nối)" | Không phải phát hiện mới — xác nhận bằng code cho T1 (bỏ P3 khỏi S6 + §8) |

### 7.2 Q3 — thư viện biểu đồ S7: bảng 3 cột (để Giám đốc chuyển Trợ lý chốt)

| Thư viện | Giấy phép (nguồn kiểm chứng) | Dùng được cho bản bán không |
|---|---|---|
| OxyPlot (oxyplot/oxyplot, nhánh develop) | **MIT thuần** — file LICENSE blob `bba637ad`, Copyright (c) 2014 OxyPlot contributors, toàn văn MIT chuẩn; .nuspec kiểm 06/12 cũng MIT; GitHub ghi MIT; kiểm lại 09/12 khớp | **Được — đã chọn.** Đã duyệt cho S7 ở V1.2, đã dùng trong Dashboard (bản ổn định 2.2.0, thuần .NET, không cần SkiaSharp native), kèm điều kiện kiểm license trong .nuspec lúc restore. S7 hiện dùng OxyPlot.Wpf 2.2.0 (6 PlotView, DashboardView.xaml.cs:20-24, csproj:17-18); nuspec trong cache NuGet ghi `<license type="expression">MIT</license>` + licenseUrl https://licenses.nuget.org/MIT; OxyPlot.Core 2.2.0 cũng MIT |
| LiveCharts2 (Live-Charts/LiveCharts2, nhánh master) | **MIT theo file LICENSE** — blob `57afcafa`, Copyright (c) 2021 Alberto Rodriguez Orozco, toàn văn MIT chuẩn; GitHub ghi MIT; kiểm lại 09/12 khớp | **Được về giấy phép, nhưng không chọn.** Lý do: OxyPlot đã có trong build và đủ cho 6 biểu đồ cố định, không có lợi ích đổi; thêm nữa, 1 bài hướng dẫn 2026 nói LiveCharts2 kèm "fair-code addendum" (cấm bán lại như sản phẩm biểu đồ cạnh tranh) — điều khoản này **không có trong file LICENSE**, nhưng tạo vướng không chắc nên Đội Code 06/12 đã đề xuất giữ OxyPlot |

LiveCharts v0 (bản gốc) đã bị LiveCharts2 thay thế, không tính là ứng viên. Lưu ý nhỏ cho vòng sau (Đội Code): MIT yêu cầu kèm thông báo bản quyền + giấy phép trong bản sao/phần đáng kể — kiểm tra bộ cài có kèm file LICENSE của OxyPlot không.

**Q1/Q2 đã có đáp án (ghi theo MEMORY.md 09/12):** Q1 — theme sáng, mặc định sáng, giữ tối làm tùy chọn (Trợ lý quyết); Q2 — bo góc thẻ 12px (Trợ lý quyết). Q3 — giữ OxyPlot (bảng trên). Cả 3 quyết đã cập nhật vào bảng §4.

**Vòng spec viết lại:** làm FILE SPEC RIÊNG, không append V2-15 vào THIET-KE-UI.md (Giám đốc duyệt 10:17); file cũ giữ nguyên làm hồ sơ bản đã ship (V1–V2-14). Vòng spec bắt đầu sau khi việc 96 xong + Q3 có đáp án — Giám đốc giao sau.

