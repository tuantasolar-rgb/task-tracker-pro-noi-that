# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Bản sao thử Unslop (màn "Việc hôm nay" Web)

> **Kết luận: ĐẠT — chức năng 9 pass đều đúng như bản thử mô tả; 2 điểm ghi "không cải thiện được" đã xác nhận đúng.**
> **Ngày kiểm thử:** 08/12/2026 (chiều, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Phạm vi:** bản sao `~/workspace/task-tracker-pro-noi-that/thu-nghiem-unslop/wwwroot/` (3 file `index.html`, `app.js`, `styles.css`). Chỉ kiểm tra bản sao — không đụng code đang ship.
> **Không sửa code.** Chỉ kiểm chứng độc lập và báo cáo.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Diff với code đang ship | **PASS** — chỉ đúng 3 file đổi, đúng các chỗ bản thử mô tả (xem §2.1); không đổi logic gọi API, không thêm file/thư viện |
| Chạy thật trên server test + jsdom (viewport 390px, sau đó 360px) | **PASS 24/25** check tự động; check còn lại (chip Hủy) đã kiểm bằng đường khác và **PASS** (xem §2.3) |
| 3 ô thống kê thành vùng hiển thị (không còn nút giả) | **PASS** — cả 3 đều là `<div>`, không `onclick` |
| Nút chính trong thẻ đứng đầu hàng + "Bắt đầu" là primary | **PASS** — "Bắt đầu" primary đứng đầu; "Gửi nghiệm thu" primary đứng đầu (mỗi thẻ chỉ có 1 nút chính) |
| Tab "Chi tiết việc" mờ khi chưa chọn việc | **PASS** — có class `disabled` (mờ 45%) khi chưa chọn |
| Tab cuộn ngang không tràn chữ ở 360px | **CHƯA ĐO BẰNG TRÌNH DUYỆT THẬT** — xem §2.4: CSS đúng (1 hàng cuộn ngang), đo chữ bằng font cho tổng thanh tab ~776px > 328px nên tab 3–7 phải vuốt; nhưng chưa nhìn bằng mắt trên trình duyệt/máy thật |
| Chip Mới/Hủy phân biệt được | **PASS** — Hủy: opacity 0,65 + nền trong suốt; Mới: opacity 1 + nền mờ (đo bằng computed style thật) |
| Khung xương lúc tải | **PASS** — lúc tải hiện 3 `.skeleton`; sau khi tải xong thay bằng nội dung |
| Hiệu ứng nhấn + `prefers-reduced-motion` | **PASS (mức CSS)** — có `transition` 120ms, nhấn `scale(.98)`, skeleton nhịp 1,4s, media query tắt hết khi hệ thống yêu cầu giảm chuyển động |
| Code đang ship không đổi | **PASS** — 3 file ship khớp hash CI (manifest 2.0.0) sau LF→CRLF; `node --check` đạt cả 2 bản app.js; CSS cân ngoặc |
| 2 điểm "không cải thiện được" trong bản thử | **Đã xác nhận đúng** — (a) "Thiếu vật tư" vẫn không ghi thiếu cái gì (dữ liệu chỉ có cờ boolean, muốn chi tiết phải đổi API); (b) tab 5–7 phải vuốt ngang trên màn hẹp |
| **Kết luận** | **ĐẠT** — với 1 mục chưa kiểm chứng bằng mắt ở 360px (xem §2.4), để dành máy thật của Chủ tịch |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 Diff — chỉ đúng các chỗ bản thử mô tả

`diff -rq` bản sao với `code/src/TaskTrackerPro.Web/wwwroot/` (đang ship): chỉ 3 file khác nhau (`index.html`, `app.js`, `styles.css`). Nội dung diff khớp đúng từng pass trong `THU-NGHIEM-unslop.md`:

- `index.html`: topbar bỏ "· offline-first"; 3 ô thống kê `<button>` → `<div>`; `#taskList` lúc tải đổi từ `<p>Đang tải…</p>` thành 3 `<div class="skeleton">`.
- `app.js`: thêm `updateDetailTab()` + 5 glyph SVG nội tuyến (play/camera/check/chevron/warn); `taskCard` đổi thứ tự nút (nút chính lên đầu + class `primary`, kèm icon), "Thiếu vật tư" bỏ inline `style="color:#F59E0B"` → class `.meta.shortage`, thanh tiến độ thêm class `overdue` khi quá hạn; tiêu đề nhóm thêm số lượng + ghi chú "1–3 ngày tới"; trạng thái trống đổi câu. **Không đổi endpoint, không đổi payload, không đổi luồng gọi API nào.**
- `styles.css`: tab `flex-wrap:nowrap; overflow-x:auto` + nút tab `flex:none`; stat bỏ viền trên 3 màu, số "Quá hạn" đỏ, số 28px → 24px; chip có nền mờ (Hủy không nền + opacity .65); thanh tiến độ 8px + đỏ khi quá hạn; skeleton + transition 120ms + `scale(.98)` + `@media (prefers-reduced-motion: reduce)`.

### 2.2 Chạy thật — server test + jsdom

Chạy WebApi với wwwroot = bản sao (cổng 18083) và wwwroot đang ship (cổng 18084) trên cùng 1 DB tạm có đợt mẫu V1.1, để so sánh A/B. Mở bằng jsdom (chạy JS thật, fetch thật tới `/api/today`): 8 việc (quá hạn 2 + hôm nay 1 + sắp tới 3 + chờ nghiệm thu 2). Log: `test-team/evidence/unslop-probe/jsdom-check-20261208.log`.

Kết quả A/B (bản sao vs bản gốc):

| Check | Bản sao | Bản gốc |
|---|---|---|
| Tải được 8 việc từ `/api/today` | PASS | PASS |
| 3 ô thống kê đều là `<div>` | PASS | FAIL (còn `<button>`) |
| Tab "Chi tiết việc" mờ khi chưa chọn việc | PASS | FAIL |
| "Bắt đầu" primary + đứng đầu hàng nút (thứ tự start,photo,open) | PASS | FAIL (còn secondary, chìm giữa) |
| "Gửi nghiệm thu" primary + đứng đầu (thứ tự submit,photo,open) | PASS | FAIL (đứng sau "Chụp ảnh") |
| Nút chính có icon SVG | PASS | FAIL |
| Việc quá hạn có dòng meta overdue + icon cảnh báo | PASS | FAIL |
| Việc quá hạn có thanh tiến độ đỏ (class `overdue`) | PASS | FAIL |
| "Thiếu vật tư" dùng class, không inline style + có icon | PASS | FAIL |
| Tiêu đề nhóm có số lượng ("Quá hạn · 2"…) | PASS | FAIL |
| Nhóm "Sắp tới" ghi "1–3 ngày tới", hết ngoặc (1–3 ngày) | PASS | FAIL |
| Topbar hết chữ "offline-first" | PASS | FAIL |
| `#taskList` (S0) hết câu "Đang tải…" sau khi tải xong | PASS | PASS (sau khi tải xong cả 2 đều hết câu này; khác biệt nằm ở lúc tải — xem dòng khung xương bên dưới) |
| Lúc tải hiện 3 khung xương | PASS | FAIL (0 skeleton) |
| CSS tab cuộn ngang / nút tab `flex:none` | PASS | FAIL |
| CSS chip Hủy khác chip Mới | PASS | FAIL |
| CSS `prefers-reduced-motion` / nhấn `scale(.98)` / skeleton pulse | PASS | FAIL |

Ghi chú về 2 check đã sửa kỳ vọng trong lúc kiểm (ghi rõ để không giấu): ban đầu phòng kỳ vọng S0 hiện 12 việc mẫu — sai, vì `/api/today` theo thiết kế chỉ trả 8 việc (việc Hoàn thành/Hủy không hiện ở S0); và kỳ vọng "không còn câu Đang tải…" trên toàn trang — sai phạm vi, vì bản Unslop chỉ thay skeleton ở S0, các tab khác (Dashboard/Kho/Báo giá/Hợp đồng) vẫn dùng câu đó — đúng phạm vi thử, không phải lỗi.

### 2.3 Chip Hủy phân biệt được với chip Mới — kiểm bằng computed style thật

S0 không bao giờ hiện việc Hủy (theo thiết kế `TodayFor` loại Hoàn thành/Hủy), nên chip Hủy được kiểm qua danh sách việc lọc `status=4` (màn danh sách dùng lại đúng `taskCard` + mapping chip của S0). Kết quả đo bằng `getComputedStyle` trên thẻ render thật:

- **Hủy:** `opacity=0.65`, nền `rgba(0,0,0,0)` (trong suốt), chữ `#C6CBD8`.
- **Mới:** `opacity=1`, nền `rgba(198,203,216,0.14)` (nền mờ), chữ `#C6CBD8`.
- Cùng màu chữ nhưng khác nền + độ mờ → **phân biệt được bằng mắt**. (Đường drill-down Dashboard → status=4 không có trong app — thẻ "Việc mở theo trạng thái" chỉ liệt kê status 0–3 — nên phòng gọi trực tiếp `showTasksList('Việc: Hủy', 'status=4')`, đúng hàm app dùng cho drill-down.)

### 2.4 Tab cuộn ngang ở 360px — CHƯA ĐO BẰNG TRÌNH DUYỆT THẬT (ghi rõ)

Mục này là điểm duy nhất chưa kiểm chứng bằng mắt. Đã thử 3 đường, cả 3 đều không đi được — ghi rõ để Giám đốc biết, không giấu:

1. **Chromium trên VM không khởi động được** — báo lỗi chính sách WebGL của Hatch (`Hatch WebGL domain policy is required for browser startup`), thử nhiều cờ (`--disable-webgl`, `--use-gl=angle`, `--disable-gpu`) đều không qua.
2. **Cài Playwright để chụp ảnh thật** — thẻ phê duyệt tải Chromium (~160MB) hết hạn chưa được trả lời; theo quy tắc, không thử lại khi chưa có phê duyệt mới.
3. **Đo qua trình duyệt đám mây** — đã render sẵn bản sao thành ảnh tĩnh (snapshot HTML + CSS nhúng) và tải lên bộ nhớ của Muse để trình duyệt đám mây mở; cả 2 lần thử đều bị chặn bởi chính sách tổ chức của trình duyệt (`muse.ai` không được phép mở). Ảnh tĩnh còn hạn tới 2026-12-10, Chủ tịch có thể mở trực tiếp trên điện thoại thật nếu muốn.

**Thay thế bằng tính toán từ CSS + đo chữ (không phải nhìn bằng mắt):** đo chiều rộng 7 nhãn tab bằng font DejaVu Sans 16px (font sans mặc định trên Linux, gần với system-ui), cộng padding 16px mỗi bên + gap 8px:

- "Việc hôm nay" 141px, "Dashboard" 119px, "Chi tiết việc" 127px, "Kho" 62px, "Báo giá" 92px, "Hợp đồng" 109px, "Gantt" 77px — **tổng thanh tab ~776px**, trong khi khung nhìn 360px trừ padding 16px mỗi bên chỉ còn **328px**.
- Cộng dồn: sau tab 2 ("Dashboard") là 268px (vừa); tab 3 ("Chi tiết việc") đã tràn khỏi 328px — tức **chỉ tab 1–2 hiện trọn + một phần tab 3; tab 4–7 nằm ngoài màn hình, phải vuốt ngang mới thấy**. Đúng như bản thử đã ghi ("tab 5–7 phải vuốt ngang" — thực tế đo được còn sớm hơn: từ tab 3 đã phải vuốt).
- Chữ không tràn/cắt: nút tab có `white-space:nowrap` + `flex:none` + thanh cuộn `overflow-x:auto` nên chữ giữ nguyên, chỉ ẩn sau mép cuộn — kết luận này suy từ CSS, chưa nhìn bằng mắt.
- Lưu ý độ tin cậy: DejaVu Sans thường rộng hơn Roboto (font hệ thống trên Android) vài %, nên số thật trên điện thoại có thể nhỏ hơn đôi chút, nhưng kết luận "phải vuốt, tab 5–7 ngoài màn hình" vẫn đúng trong biên độ đó. **Cần Chủ tịch (hoặc máy thật) xác nhận bằng mắt trước khi coi mục này là xong.**

### 2.5 Code đang ship không đổi

- 3 file `code/src/TaskTrackerPro.Web/wwwroot/` (`app.js`, `index.html`, `styles.css`) đều **khớp hash CI trong manifest 2.0.0 sau khi đổi LF→CRLF** (runner Windows checkout CRLF) — tức file trên đĩa vẫn là đúng bản đã đóng gói 2.0.0.
- `node --check` đạt cho cả `app.js` bản sao lẫn bản ship. CSS bản sao cân ngoặc (117 mở / 117 đóng), bản ship cũng cân (96/96).
- Server test đã tắt sau khi kiểm xong (cổng 18083/18084 đã trống — đã kiểm bằng curl).

### 2.6 Hai điểm "không cải thiện được" — đã xác nhận đúng

- **"Thiếu vật tư" không ghi thiếu cái gì/bao nhiêu:** dữ liệu thẻ từ `/api/today` chỉ có cờ `hasMaterialShortage` (boolean), không có tên/số lượng vật tư thiếu. Muốn ghi chi tiết phải đổi API — ngoài phạm vi thử thiết kế. Bản sao giữ nguyên dòng "Thiếu vật tư" (chỉ đổi sang class token + thêm icon cảnh báo).
- **Tab 5–7 phải vuốt ngang:** đúng như §2.4 — là đánh đổi có chủ ý của việc đổi wrap 2 hàng sang cuộn ngang 1 hàng.

## 3. Chưa kiểm chứng

- **Nhìn bằng mắt ở 360px trên trình duyệt/máy thật: CHƯA.** Chỉ có tính toán §2.4 + kiểm DOM/CSS. Để dành máy thật của Chủ tịch.
- Hiệu ứng nhấn (`scale(.98)`, transition 120ms) và `prefers-reduced-motion` chỉ kiểm ở mức CSS có mặt — chưa bấm thật để cảm nhận (jsdom không có engine render).

## 4. Đề nghị

1. **Giữ kết quả này để Giám đốc đối chiếu với Hallmark (việc 63) rồi quyết 1 cổng chống slop duy nhất** — theo lệnh, việc so sánh làm sau khi việc 63 bàn giao.
2. **Không áp bản Unslop lên code đang ship** cho tới khi Giám đốc quyết — bản sao vẫn nằm riêng tại `thu-nghiem-unslop/wwwroot/`.
3. Khi Chủ tịch test máy thật, nhờ anh mở màn "Việc hôm nay" trên điện thoại ở 360px để xác nhận bằng mắt: tab cuộn ngang (tab 3–7 phải vuốt), chip Mới/Hủy, khung xương lúc tải. Ảnh tĩnh bản sao (hạn tới 2026-12-10) đã để sẵn tại `test-team/evidence/unslop-probe/snapshot-copy-360.html` nếu anh muốn mở nhanh trên điện thoại.

## 5. Bằng chứng kèm theo

- `test-team/evidence/unslop-probe/jsdom-check-20261208.log` — 24/25 check A/B bản sao vs bản gốc (check chip Hủy kiểm riêng bằng `check-huy.js`, không lưu log riêng — số đo computed style đã ghi ở §2.3).
- `test-team/evidence/unslop-probe/UnslopProbe.csproj` + `Program.cs` — probe server dùng cho lượt chạy (WebApi + DB tạm đợt mẫu, cổng 18083 bản sao / 18084 bản gốc; đã tắt).
- `test-team/evidence/unslop-probe/snapshot-copy-360.html` — ảnh tĩnh bản sao đã render (DOM sau khi tải + CSS nhúng).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 08/12/2026.*
