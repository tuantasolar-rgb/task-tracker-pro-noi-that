# Thử nghiệm Unslop — màn "Việc hôm nay" (Web Task Tracker Pro)

- Skill: **Unslop — heydamir/unslop**, giấy phép **CC BY 4.0**.
- **Credit bắt buộc (CC BY 4.0): thiết kế sửa theo phương pháp Unslop của Damir Sokolovsky — https://github.com/heydamir/unslop**
- Lệnh Chủ tịch 14:24 ngày 08/12/2026, việc bản đồ id 64. Màn hình: **"Việc hôm nay" (S0) trên giao diện Web Task Tracker Pro (cổng 8080)** — cùng màn với việc 63 (Hallmark).
- Phạm vi: sửa màn **GỐC** (không phải bản redesign của Taste/Hallmark), từng pass theo ĐÚNG thứ tự: spacing → colour → icons → copy → type → layout → details → visuals → motion.
- Không dùng dịch vụ ảnh trả phí, không làm story video công khai.
- Bản sửa chỉ nằm trên bản sao thử nghiệm: `~/workspace/task-tracker-pro-noi-that/thu-nghiem-unslop/wwwroot/` (3 file `index.html`, `app.js`, `styles.css` — sao chép từ `code/src/TaskTrackerPro.Web/wwwroot/`). **Không đụng code đang ship, không đẩy lên main, không mua gì.**
- Cách làm: phương pháp Unslop được áp theo đúng tài liệu đánh giá đã kiểm chứng (`~/workspace/nghien-cuu-repo/unslop-danh-gia.md` — Audit → Direction → 9 pass; màn đã tốt thì nói thẳng + tinh chỉnh nhỏ thay vì redesign). Không tải repo skill về máy, không chạy script ngoài.

## 1. Audit — mọi dấu hiệu slop + vị trí (đọc code gốc, chưa sửa gì)

Màn gốc: topbar (tên app + dòng lưu + chọn người dùng) → 7 tab → 3 ô thống kê → 4 nhóm việc (Quá hạn / Hôm nay / Sắp tới (1–3 ngày) / Chờ nghiệm thu) → thẻ việc (tiêu đề, chip MẪU, mã · dự án — vị trí, chip trạng thái, người làm · Checklist %, hạn, thiếu vật tư, thanh tiến độ, hàng nút).

### Spacing — khoảng cách
- **A1.** Tiêu đề nhóm (`group()` trong `app.js:101-102`) render `<h3>` trần, không class — dùng margin mặc định của trình duyệt (~19px trên/dưới), lệch nhịp 16px của toàn màn; tiêu đề nhóm không có khoảng cách riêng với thẻ đầu tiên.
- **A2.** Nhịp không đều: stats gap 8px, tab gap 8px, actions gap 12px, thẻ margin-bottom 16px, topbar padding 12px 16px — 3 nhịp (8/12/16) trộn lẫn; `.stat` padding 12px 4px (ngang chỉ 4px) lệch với thẻ 16px, số 2 chữ số dễ chạm viền.
- **A3.** `main { padding-bottom:96px }` áp cho mọi màn — S0 không có nút dính đáy nên đáy màn thừa ~80px khoảng trống sau việc cuối cùng.

### Colour — màu
- **B1.** 3 ô thống kê dùng 3 màu viền trên khác nhau (tím mặc định / đỏ / vàng) — màu tím "Hôm nay" trùng màu nút chính, không phân biệt được "trạng thái" với "hành động".
- **B2.** Chip trạng thái chỉ là chữ màu, không nền: 5 màu chữ (xám / cyan / vàng / xanh lá / xám) trong 1 thẻ nhỏ — nhìn như chữ thường tô màu, không giống chip; "Mới" và "Hủy" cùng màu xám, không phân biệt được bằng mắt.
- **B3.** Màu cứng trong JS: "Thiếu vật tư" dùng `style="color:#F59E0B"` ngay trong `app.js` (taskCard) — trùng token `--yellow` nhưng viết cứng, đổi theme là lệch.
- **B4.** Không có khoảnh khắc màu signature: tím xuất hiện ở 3 vai trò khác nhau (viền stat, nút chính, viền tab active) nên không có điểm nhấn duy nhất.

### Icons — biểu tượng
- **C1.** Toàn màn không có 1 icon nào: 4 nút hành động đều chữ ("Bắt đầu", "Chụp ảnh", "Gửi nghiệm thu", "Chi tiết") — thợ ngoài nắng, đeo găng, quét mắt thì chữ nhỏ chậm hơn icon + chữ.
- **C2.** Không có nhãn emoji (điểm tốt — không cần sửa), nhưng 2 trạng thái quan trọng nhất (quá hạn, thiếu vật tư) cũng không có glyph nào — chỉ khác nhau bằng màu chữ.

### Copy — chữ
- **D1.** "Đã lưu trên máy · offline-first" (topbar): "offline-first" là từ kỹ thuật, thợ không cần biết.
- **D2.** Tiêu đề nhóm "Sắp tới (1–3 ngày)" — ngoặc đơn lủng củng.
- **D3.** Trạng thái trống chỉ là 1 câu xám "Chưa có việc nào hôm nay." — không nói thợ nên làm gì tiếp.
- **D4.** "Đang tải…" không có khung xương — màn nhấp 1 nhịp khi dữ liệu về.
- **D5.** "Thiếu vật tư" đứng trơ 1 dòng, không ghi thiếu cái gì / bao nhiêu (dữ liệu thẻ chỉ có cờ boolean, không có chi tiết — ghi nhận, không bịa thêm).

### Type — chữ
- **E1.** Thang chữ dồn: 13/14/16/18 rồi nhảy lên 28px (số stat) — không có cỡ trung gian; số 28px hét to nhưng nhãn 13px bên dưới lại nhỏ, phải dừng lại đọc nhãn mới hiểu số là gì.
- **E2.** Tiêu đề nhóm dùng h3 mặc định của trình duyệt (~18.7px) — to gần bằng tên app 18px, phá thứ bậc: tiêu đề nhóm ≈ tên app > tiêu đề việc 16px.
- **E3.** Chỉ 2 trọng lượng (400/700) trên toàn màn; không có cỡ 600 để phân tầng meta.

### Layout — bố cục
- **F1.** 3 ô thống kê là `<button>` nhưng **KHÔNG có hành động nào** (đã kiểm chứng: `app.js` chỉ cập nhật số qua `.querySelector('.num').textContent`, không gán onclick cho `statOverdue`/`statToday`/`statWaiting`) — nút bấm không bấm được, thợ bấm vào tưởng lọc danh sách nhưng không có gì xảy ra.
- **F2.** 7 tab chia `flex:1` và wrap 2 hàng — trên điện thoại 360px, hàng 4 tab mỗi tab ~82px, chữ "Chi tiết việc" (~96px, `white-space:nowrap`) có nguy cơ tràn/cắt. Chưa chạy thật được trên máy — ghi là nghi ngờ, sửa phòng thủ bằng cuộn ngang thay vì wrap.
- **F3.** Hàng nút hành động trong thẻ có tới 4 nút, wrap tự do — nút chính "Gửi nghiệm thu" kẹp giữa 2 nút phụ, không neo ở vị trí cố định; thợ phải quét lại mỗi thẻ để tìm nút chính.
- **F4.** Thẻ việc: 8 dòng thông tin xếp dọc, không nhóm; "Hạn" và "Checklist %" là 2 thứ thợ cần nhất nhưng chìm giữa các dòng; thanh tiến độ 6px quá mỏng.

### Details — chi tiết
- **G1.** Inline style trong JS (`style="color:#F59E0B"`) — vi phạm token.
- **G2.** Tab "Chi tiết việc" bấm khi chưa chọn việc thì không có phản hồi gì (`app.js:263` — chỉ mở khi có `currentTask`, không thì im lặng).
- **G3.** Chip "Mới" và "Hủy" cùng màu xám — không phân biệt.
- **G4.** Thanh tiến độ 6px, màu cyan cho mọi trạng thái — việc quá hạn vẫn thanh cyan, không đổi màu theo hạn.
- **G5.** `.stat` min-height 72px + padding 12px 4px làm số 28px và nhãn 13px dính nhau khi số có 2 chữ số.

### Visuals — hình ảnh
- **H1.** Màn không có ảnh trang trí nào — đúng cho app thợ (không cần hero), không thêm ảnh.
- **H2.** Khoảnh khắc thị giác duy nhất là 3 số 28px + thanh tiến độ 6px — quá mỏng; việc quá hạn không có điểm nhấn thị giác ngoài chữ đỏ.

### Motion — chuyển động
- **I1.** Không có transition nào: bấm nút/tab không có phản hồi nhấn (chỉ `:disabled` opacity); chuyển màn tức thì.
- **I2.** Không có `prefers-reduced-motion` (hiện cũng không có animation nào nên không vi phạm, nhưng khi thêm motion phải tôn trọng).

**Kết luận audit:** Màn không tệ đến mức phải redesign — bố cục 1 cột, dark theme, nút 48px, chữ ≥14px đều đúng chuẩn đã chốt. Slop nằm ở: nhịp khoảng cách không đều, 3 nút thống kê giả, h3 nhóm không style, chip chỉ-màu-chữ, màu cứng trong JS, chữ "offline-first", và thiếu phản hồi bấm. Đủ để sửa từng pass, không redesign.

## 2. Direction — hướng đã chọn TRƯỚC khi sửa

Hướng: **"Xưởng mộc, không phải SaaS"** — giữ dark theme và bố cục 1 cột hiện tại; không thêm màu mới, không thêm ảnh trang trí, không đổi font. Tính cách: thực dụng, đọc được dưới nắng, bấm được bằng 1 tay đeo găng.

- **1 khoảnh khắc gánh màu duy nhất: số "Quá hạn" màu đỏ** — còn lại tím chỉ dành cho hành động chính. Viền trên 3 màu của ô thống kê bỏ hẳn, thay bằng số + nhãn rõ ràng.
- **Thang nhịp 8px thống nhất** (8/16/24): tiêu đề nhóm có style riêng nhỏ hơn tiêu đề việc; khoảng giữa các nhóm 24px.
- **Chip trạng thái có nền mờ + chữ màu** (1 công thức cho cả 5 trạng thái); "Mới" và "Hủy" phân biệt bằng nền (Mới có nền mờ, Hủy không nền + mờ 65%).
- **Ô thống kê thành vùng hiển thị, không phải nút giả** — đổi `<button>` thành `<div>`, bỏ affordance bấm. Không thêm tính năng lọc (ngoài phạm vi thử thiết kế).
- **Icon:** glyph SVG nội tuyến tối giản cho 4 nút hành động + 2 trạng thái (quá hạn, thiếu vật tư) — không emoji, không thư viện icon, không ảnh trả phí.
- **Copy:** bỏ "offline-first"; tiêu đề nhóm gọn ("Sắp tới" + ghi "1–3 ngày tới" nhỏ bên cạnh); trạng thái trống nói rõ việc cần làm; "Đang tải…" đổi thành khung xương 3 vạch.
- **Type:** thang 13/14/16/18/24 — số stat 28px → 24px; tiêu đề nhóm 14px đậm, màu phụ; thêm trọng lượng 600 cho meta.
- **Layout:** tab 1 hàng cuộn ngang thay vì wrap 2 hàng; nút chính trong thẻ (Bắt đầu / Gửi nghiệm thu) lên class primary và đứng đầu hàng nút; đáy S0 hết thừa (padding-bottom 24px); thanh tiến độ 8px, quá hạn đỏ.
- **Details:** "Thiếu vật tư" qua class token, không inline style; tab "Chi tiết việc" mờ đi khi chưa chọn việc; chip Mới/Hủy phân biệt.
- **Visuals:** không thêm ảnh; điểm nhấn thị giác là số quá hạn đỏ + thanh tiến độ đỏ khi quá hạn.
- **Motion:** transition nhẹ 120ms + hiệu ứng nhấn (scale 0.98), tôn trọng `prefers-reduced-motion`.

## 3. Kết quả từng pass (sửa trên bản sao, theo đúng thứ tự)

Đã kiểm chứng sau khi sửa: `node --check app.js` đạt; CSS cân ngoặc; diff gốc–bản sao chỉ đúng các chỗ dưới đây; file gốc `code/src/TaskTrackerPro.Web/wwwroot/` không đổi (mtime giữ 07–08/12 của Đội Code).

### Pass 1 — Spacing
- Stats gap 8px → 12px; `.stat` padding 12px 4px → 12px 8px (số 2 chữ số không chạm viền).
- Tiêu đề nhóm có nhịp riêng: margin 24px trên / 12px dưới, nhóm đầu 4px.
- Đáy S0: `padding-bottom` 96px → 24px (S0 không có nút dính đáy).
- **Cải thiện:** nhịp 8px thống nhất, hết khoảng trống thừa cuối màn.

### Pass 2 — Colour
- Bỏ viền trên 3 màu của 3 ô thống kê; chỉ số "Quá hạn" mang màu đỏ (`.stat.overdue .num`).
- Chip trạng thái có nền mờ cùng màu chữ (1 công thức cho 5 trạng thái); "Hủy" không nền + mờ 65% nên phân biệt được với "Mới".
- "Thiếu vật tư" chuyển qua class token `.meta.shortage` (chuẩn bị cho pass details bỏ inline style); thanh tiến độ việc quá hạn đỏ (`.progress.overdue`).
- **Cải thiện:** 1 khoảnh khắc màu duy nhất (quá hạn đỏ), tím chỉ còn dành cho hành động chính; chip nhìn ra chip. **Đánh đổi có chủ ý:** ô "Chờ nghiệm thu" không còn màu vàng — theo hướng đã chọn, chỉ quá hạn mới mang màu.

### Pass 3 — Icons
- 5 glyph SVG nội tuyến trong `app.js` (play / camera / check / chevron / cảnh báo), không emoji, không thư viện icon, không ảnh trả phí.
- 4 nút hành động thành icon + chữ, căn giữa; glyph cảnh báo trước dòng "Quá hạn" và "Thiếu vật tư".
- **Cải thiện:** quét mắt nhanh hơn ngoài nắng; 2 trạng thái quan trọng có dấu hiệu ngoài màu chữ. **Không làm:** ô thống kê không gắn icon — chúng là vùng hiển thị, không phải hành động.

### Pass 4 — Copy
- Topbar: "Đã lưu trên máy · offline-first" → "Đã lưu trên máy".
- "Sắp tới (1–3 ngày)" → "Sắp tới" + ghi chú nhỏ "1–3 ngày tới" bên cạnh.
- Trạng thái trống: "Chưa có việc nào hôm nay." → "Chưa có việc nào hôm nay — hỏi quản lý để được giao việc."
- "Đang tải…" → 3 khung xương (CSS ở pass visuals).
- Tiêu đề nhóm thêm số lượng (VD "Quá hạn · 2").
- **Cải thiện:** chữ thường, trạng thái trống nói rõ việc cần làm. **Không cải thiện được:** "Thiếu vật tư" vẫn không ghi thiếu cái gì / bao nhiêu — dữ liệu thẻ chỉ có cờ boolean, muốn chi tiết phải đổi API (ngoài phạm vi thử thiết kế).

### Pass 5 — Type
- Số stat 28px → 24px; tiêu đề nhóm 14px đậm màu phụ (không còn to ngang tên app 18px); ghi chú nhóm 13px mờ, số lượng nhóm 13px đậm; meta trong thẻ đậm vừa (500).
- **Cải thiện:** thứ bậc rõ — tiêu đề nhóm < tiêu đề việc < tên app; số stat vẫn là điểm nhấn nhưng không hét.

### Pass 6 — Layout
- Tab: 1 hàng cuộn ngang thay vì wrap 2 hàng (chữ "Chi tiết việc" hết nguy cơ tràn trên điện thoại 360px).
- Ô thống kê: `<button>` → `<div>` — hết nút giả bấm không được.
- Nút chính trong thẻ đứng đầu hàng nút; "Bắt đầu" lên class primary (trước đây là secondary, chìm giữa các nút phụ).
- Thanh tiến độ 6px → 8px.
- **Cải thiện:** không còn affordance giả; nút chính neo cố định đầu hàng. **Đánh đổi:** tab 5–7 nằm ngoài màn hình hẹp, phải vuốt ngang mới thấy — chấp nhận được trên điện thoại, Kiểm thử độc lập kiểm tra trên máy thật.

### Pass 7 — Details
- "Thiếu vật tư": bỏ `style="color:#F59E0B"` trong JS, dùng class `.meta.shortage` (đúng token).
- Thanh tiến độ gắn class `overdue` khi việc quá hạn (đỏ, theo rule pass colour).
- Tab "Chi tiết việc" mờ 45% khi chưa chọn việc (hàm `updateDetailTab()`, gọi lúc mở màn chi tiết + lúc khởi tạo) — hết trường hợp bấm im lặng.
- **Cải thiện:** kỷ luật token, hết nút chết im lặng.

### Pass 8 — Visuals
- Chỉ thêm khung xương lúc tải (3 vạch hình thẻ việc); không thêm ảnh trang trí nào.
- Điểm nhấn thị giác của màn vẫn là số quá hạn đỏ + thanh tiến độ đỏ khi quá hạn.
- **Không cải thiện / không làm:** màn không cần hero; không dùng dịch vụ ảnh trả phí.

### Pass 9 — Motion
- Transition 120ms cho nút (màu nền/viền); hiệu ứng nhấn `scale(.98)`; skeleton nhịp 1.4s.
- Tôn trọng `prefers-reduced-motion` (tắt hết transition/animation).
- **Cải thiện:** có phản hồi nhấn, vẫn nhẹ và tắt được theo hệ thống.

## 4. Đánh giá chung + so với Hallmark (để Giám đốc quyết cổng chuẩn)

- **Kết luận thử:** màn gốc đã tốt về bố cục nên Unslop không redesign — 9 pass sửa phẫu thuật, giữ nguyên bố cục 1 cột, dark theme và token màu nhà mình. Mọi lỗi audit đều có sửa tương ứng, trừ 2 điểm ghi rõ ở pass 4 (thiếu chi tiết vật tư — cần đổi API) và pass 6 (tab phải vuốt ngang).
- **So với Hallmark:** file thử Hallmark (việc 63) chưa thấy trong thư mục Task Tracker Pro lúc làm việc này nên chưa đối chiếu trực tiếp được. Theo đánh giá đã có: Hallmark = xây hệ thống + theme + lint trình duyệt + audit/redesign; Unslop = sửa trực tiếp màn hình có sẵn từng pass redline. Bằng chứng từ thử này cho Unslop: sửa nhỏ, giữ màn gốc và brand, không cần dựng lại.
- **Đề nghị:** giao Kiểm thử độc lập kiểm tra bản sao (test chức năng + xem bằng mắt trên điện thoại thật, nhất là tab cuộn ngang ở 360px và nút chính trong thẻ), rồi đối chiếu với kết quả Hallmark để giữ **1 cổng chống slop duy nhất**.
- **Cách xem bản sao để kiểm tra:** chạy 1 instance Web test với `wwwroot` trỏ sang `thu-nghiem-unslop/wwwroot/` (hoặc chép tạm 3 file sang wwwroot của bản test) — **không chép đè wwwroot đang ship**. Mở `index.html` trực tiếp chỉ xem được bố cục, dữ liệu cần API `/api/today` nên phải chạy kèm server.

---
Credit: phương pháp Unslop của Damir Sokolovsky — https://github.com/heydamir/unslop — giấy phép CC BY 4.0.
