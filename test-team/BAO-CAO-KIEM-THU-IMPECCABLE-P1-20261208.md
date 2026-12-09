# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Kiểm tra lại 3 điểm P1 của review Impeccable

> **Kết luận: cả 3 điểm P1 đều ĐÚNG như bản review thủ công đã ghi.**
> **Ngày kiểm thử:** 08/12/2026 (chiều, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Nguồn:** `THU-NGHIEM-impeccable.md` §5 (review thủ công của Trưởng phòng Thiết kế — không phải output của skill, skill chưa chạy được 2 lệnh critique/audit trong phạm vi đã duyệt).
> **Bản kiểm:** bản sao `thu-nghiem-impeccable/wwwroot/` — đã đối chiếu `diff -rq` với `code/src/TaskTrackerPro.Web/wwwroot/`: **giống hệt code đang ship** (0 file khác). Màn: Việc hôm nay (todayView, S0).
> **Chỉ kiểm tra, không sửa code.**

## 1. Tóm tắt

| Điểm P1 | Kết luận | Bằng chứng |
|---|---|---|
| (1) Ô thống kê là `<button>` nhưng bấm không làm gì | **ĐÚNG** | 3 ô đều là `<button>`, không có `onclick`; bấm cả 3 trên app đang chạy: DOM S0 không đổi, không mở view nào, 0 lỗi JS |
| (2) Tab "Chi tiết việc" bấm khi chưa chọn việc thì im lặng | **ĐÚNG** | `app.js:263` chỉ mở khi có `currentTask`; bấm trên app đang chạy: không đổi gì, tab không active, 0 lỗi JS. Đối chứng: bấm "Chi tiết" trên 1 thẻ thì mở chi tiết bình thường — trang không chết, chỉ thiếu phản hồi khi chưa chọn |
| (3) Chữ đỏ 14px `.meta.overdue` trên nền thẻ `#1E222D` chỉ 4,22:1 < 4,5:1 | **ĐÚNG** | Tính lại bằng công thức WCAG từ mã màu thật trong `styles.css`: **4,22:1** — khớp đúng số báo cáo; các số còn lại cũng khớp (cyan 6,54 / vàng 7,40 / xanh lá 6,97 / chữ phụ 9,79); số đỏ 28px đậm đạt chuẩn chữ lớn 3:1 |
| SARIF `detect-source.sarif` (1.681 byte) | **Mở/parse được** | JSON hợp lệ, SARIF 2.1.0, 1 run, tool impeccable 0.1.36, 1 rule, 1 kết quả `border-accent-on-rounded` (warning) |
| **Kết luận chung** | **Cả 3 điểm P1 đều đúng — bản review thủ công không sai số nào.** | |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 P1-1 — Ô thống kê bấm không làm gì: ĐÚNG

- **Đọc code:** `index.html:30–32` — 3 ô là `<button class="stat ..." id="statOverdue|statToday|statWaiting">`. `app.js:94–96` chỉ cập nhật số (`$('#statOverdue').querySelector('.num').textContent = ...`) — grep toàn `app.js` + `index.html` không có handler nào (`onclick`/listener) cho 3 id này.
- **Chạy thật:** server test kèm app (WebApi + DB tạm có đợt mẫu V1.1, wwwroot = bản sao), mở bằng jsdom ở viewport **390×844**, chờ `/api/today` về (8 việc: quá hạn 2 + hôm nay 1 + sắp tới 3 + chờ 2). Bấm lần lượt cả 3 ô: **DOM của màn S0 không đổi 1 ký tự** (so sánh toàn bộ `#todayView` trước/sau), không mở view chi tiết hay view nào khác, **0 lỗi JS**. Log: `test-team/evidence/impeccable-p1/jsdom-click-390-20261208.log`.
- Hệ quả cho người dùng: thợ bấm vào ô "Quá hạn" tưởng lọc danh sách nhưng không có gì xảy ra — đúng như review ghi ("nút chết").

### 2.2 P1-2 — Tab "Chi tiết việc" im lặng khi chưa chọn việc: ĐÚNG

- **Đọc code:** `app.js:263`: `$('#tabDetail').onclick = () => { if (currentTask) showDetail(currentTask); };` — khi `currentTask` là null thì hàm không làm gì, không báo, không mờ tab. Lúc khởi tạo tab cũng không có class `disabled` (khác với bản Unslop đã sửa điểm này).
- **Chạy thật:** cùng lượt chạy trên (viewport 390px): bấm `#tabDetail` khi chưa chọn việc nào — **không đổi gì** (DOM S0 giữ nguyên, `#detailView` vẫn ẩn, tab không chuyển `active`), **0 lỗi JS**.
- **Đối chứng (chứng minh trang không chết):** bấm nút "Chi tiết" trên 1 thẻ việc → `#detailView` mở ra, `#tabDetail` chuyển `active`. Handler còn sống; lỗi chỉ là thiếu phản hồi khi chưa chọn việc — đúng như review ghi ("người dùng tưởng tab hỏng").

### 2.3 P1-3 — Chữ đỏ 14px thiếu tương phản: ĐÚNG

Tính lại bằng công thức WCAG (relative luminance) từ mã màu thật trong `styles.css` (`:root`: `--red:#EF4444; --cyan:#06B6D4; --yellow:#F59E0B; --green:#22C55E; --sub:#C6CBD8; --card:#1E222D`; `.task-card .meta` 14px; `.meta.overdue` màu `--red`; `.stat .num` 28px đậm):

| Cặp màu | Báo cáo review ghi | Tính lại | Ngưỡng | Kết quả |
|---|---|---|---|---|
| Đỏ `#EF4444` 14px (`.meta.overdue`) trên thẻ `#1E222D` | 4,22:1 | **4,22:1** | 4,5:1 (chữ thường) | **KHÔNG ĐẠT — đúng như báo cáo** |
| Cyan `#06B6D4` trên thẻ | 6,54:1 | **6,54:1** | 4,5:1 | Đạt — khớp |
| Vàng `#F59E0B` trên thẻ | 7,4:1 | **7,40:1** | 4,5:1 | Đạt — khớp |
| Xanh lá `#22C55E` trên thẻ | 6,97:1 | **6,97:1** | 4,5:1 | Đạt — khớp |
| Chữ phụ `#C6CBD8` trên thẻ | 9,79:1 | **9,79:1** | 4,5:1 | Đạt — khớp |
| Đỏ `#EF4444` số 28px đậm (`.stat .num`) trên thẻ | đạt chuẩn chữ lớn | **4,22:1** | 3:1 (chữ lớn) | Đạt — khớp |

Nhận xét: chỉ đúng 1 cặp chữ trên màn S0 không đạt — chữ đỏ 14px của dòng "Quá hạn". Các màu còn lại đều vượt 4,5:1 với biên độ lớn. Đề xuất sửa trong review (đậm màu đỏ cho chữ nhỏ, hoặc nền mờ đỏ + chữ sáng) là hướng đúng; bản Unslop đã sửa 2/3 điểm P1 này (đổi stat thành `div`, mờ tab chi tiết) nhưng **chưa sửa màu đỏ 14px** — điểm này vẫn còn nguyên trên cả bản gốc lẫn bản Unslop.

### 2.4 SARIF `detect-source.sarif` — mở/parse được

- File `thu-nghiem-impeccable/detect-source.sarif`: **1.681 byte**, parse JSON thành công. Cấu trúc: `$schema` SARIF, `version: 2.1.0`, `runs: 1`, tool `impeccable 0.1.36`, `rules: 1`, `results: 1` — kết quả duy nhất: rule `border-accent-on-rounded`, mức `warning`, nội dung về `border-top:4px solid` (viền trên 4px trên thẻ bo tròn — đúng phát hiện P2 trong review).
- Tham chiếu: `detect-url.sarif` (806 byte) cũng parse được, 1 run, 0 kết quả.
- Ghi chú (không thuộc việc này): `detect-url-mobile.json` có 0 byte — đúng như §4 báo cáo thử ghi (scan URL không chạy được). Việc xác nhận SARIF trong tab Security của GitHub thuộc việc 70 (Đội Code chạy workflow trên nhánh riêng), không làm ở đây.

## 3. Chưa kiểm chứng

- **Xem/bấm trên điện thoại THẬT: CHƯA KIỂM CHỨNG.** Không có điện thoại thật trên VM này; các lần bấm trên là bấm thật bằng jsdom (chạy JS thật + API thật) ở viewport 390×844, không phải bấm bằng tay trên máy thật. Để dành cho máy thật của Chủ tịch — không ghi đã kiểm trên điện thoại thật khi chưa làm.
- Layout ở 390px (tab có xuống 2 hàng đúng không, chữ có tràn không) không đo trong việc này — thuộc phạm vi responsive đã ghi "chưa kết luận" trong review.

## 4. Đề nghị

1. **Cả 3 điểm P1 đều đúng, không cần sửa lại số liệu review.** Giám đốc có thể dùng nguyên kết quả này khi quyết cổng chống slop.
2. Thứ tự sửa nếu giữ bản gốc: (a) đổi 3 ô thống kê thành `div` (bản Unslop đã làm) hoặc gắn lọc; (b) mờ tab "Chi tiết việc" khi chưa chọn việc (bản Unslop đã làm); (c) sửa màu đỏ 14px cho đạt 4,5:1 — điểm này **chưa bản thử nào sửa**, cần quyết màu mới trước khi áp.

## 5. Bằng chứng kèm theo

- `test-team/evidence/impeccable-p1/jsdom-click-390-20261208.log` — log bấm thật 3 ô thống kê + tab Chi tiết ở viewport 390px.
- `test-team/evidence/impeccable-p1/` — probe server dùng cho lượt chạy (khởi động WebApi với wwwroot bản sao trên cổng 18085; đã tắt sau khi kiểm xong).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 08/12/2026.*
