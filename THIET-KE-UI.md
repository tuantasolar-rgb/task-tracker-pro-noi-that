# THIẾT KẾ UI — Task Tracker Pro Nội thất V1

> **Đội:** Thiết kế UI (đội Gemini AI) — chỉ thiết kế + tài liệu, không viết code.
> **Ngày:** 02/12/2026. **Trình:** Giám đốc kiêm leader Muse → Chủ tịch Trần duyệt.
> **Căn cứ:** `KE-HOACH.md` (Phòng Nghiên cứu, 02/12/2026), nhất là mục 2
> (nhu cầu đội nội thất), mục 5 (hướng giao diện), mục 7.1 (10 tính năng V1),
> mục 8 P3 (độc lập trước, cầu nối sau).
> **Quyết định đã chốt, không tự đổi:** P3; nền tảng A1 WPF + SQLite,
> desktop offline-first; thợ dùng Web trên điện thoại ở V1 (chưa có app
> mobile riêng); ảnh lưu file ngoài DB; mã việc `TT-000001`; ảnh bắt buộc
> khi hoàn thành, nhất là việc ẩn.
>
> **Tổng hợp bằng Gemini:** 1 lệnh `gemini.py generate --team design
> --model gemini-3-flash-preview` ngày 02/12/2026. Gemini chỉ tổng hợp
> dàn ý — bản này đã kiểm tra lại từng điểm với `KE-HOACH.md` và sửa
> các điểm Gemini nói sai (ghi rõ ở mục 9). Chỗ nào chưa chốt (giới hạn
> dung lượng ảnh, số dự án hiển thị) ghi rõ CHƯA CHỐT, không bịa số.

---

## 0. Tóm tắt 1 trang — người dùng thấy gì khác

Mở app là thấy ngay **Việc hôm nay của tôi**: việc quá hạn tô đỏ lên
đầu, việc hôm nay, việc sắp tới — mỗi dòng chỉ có 3 nút to: Bắt đầu /
Chụp ảnh / Hoàn thành. Thợ ở công trường cập nhật 1 việc trong 30 giây
bằng nút bấm + ảnh, không phải gõ dài. Quản lý / giám sát nhìn **Bảng
tiến độ** là biết công trình đang ở giai đoạn nào, việc nào đang chờ
nghiệm thu, việc nào thiếu vật tư. Mọi việc đều có bằng chứng: ảnh
Trước / Trong / Sau gắn ngày giờ + người chụp, không sửa ngày giờ tay;
việc ẩn không có ảnh trước khi lấp thì không cho đánh dấu xong.

---

## 1. Nguyên tắc không thỏa hiệp

1. **1 màn hình = 1 nhiệm vụ.** Mỗi màn chỉ có 1 nút chính. Không bao
   giờ hiện đồng thời: Kanban + danh sách + chi tiết + biểu đồ trên một màn.
2. **Tối đa 3 vùng nhìn thấy cùng lúc:** thanh trên + sidebar điều hướng
   + vùng làm việc chính. Mọi khối phụ (vật tư, lịch sử)
   nằm gọn trong vùng làm việc chính, dạng khối thu gọn, không thành vùng
   thứ 4.
3. **Thợ làm trong 30 giây.** Mọi thao tác của thợ (xem việc hôm nay,
   bắt đầu, tick checklist, chụp ảnh, báo thiếu vật tư, báo vấn đề) làm
   được bằng nút bấm + ảnh. Nhập text chỉ là tùy chọn, không phải đường
   duy nhất. Không bắt thợ: gõ mô tả dài, nhập số liệu, tạo dự án, sửa
   báo giá.
4. **Chữ lớn, nút lớn, tương phản cao.** Đọc được ngoài trời nắng, bấm
   được khi tay bẩn / đeo găng mỏng. Không chữ nhỏ, không nút nhỏ, không
   xám mờ.
5. **Trạng thái offline luôn hiện rõ.** V1 là **1 máy 1 DB, không đồng bộ
   thời gian thực** — app không bao giờ hiện "Đã đồng bộ" như thể đã lên
   server. Chỉ hiện: "Đã lưu trên máy" + nhắc sao lưu (xem mục 7).
6. **Không hứa tính năng chưa có.** Giao diện chỉ hiện thứ V1 có. Không
   hiện Gantt, chat, email/push, AI để "dụ" rồi báo lỗi khi bấm.
7. **Không xóa việc.** Sai thì Hủy, giữ lịch sử. Mở lại được từ Hoàn thành
   → Đang làm khi làm nhầm. Mọi đổi trạng thái đều ghi lịch sử (ai, làm gì,
   lúc nào).

---

## 2. Design system

### 2.1. Màu (giữ đúng bảng màu công ty)

| Token | Mã | Dùng cho |
|---|---|---|
| Nền app | `#0F1117` | Nền toàn app |
| Mặt thẻ | `#1E222D` | Thẻ việc, thẻ dự án, thẻ ảnh, form |
| Viền thẻ | `#2A2F3F` | Viền 1px, nhìn thấy rõ, không viền mờ |
| Chữ chính | `#F2F4F8` | Mọi chữ chính trên nền tối |
| Chữ phụ | `#C6CBD8` | Chữ phụ, ngày giờ, ghi chú — không dùng xám nhạt hơn |
| Tím (chính) | `#7C3AED` | **Chỉ** nút chính và mục đang chọn |
| Cyan | `#06B6D4` | **Chỉ** tiến độ / trạng thái đang chạy — không dùng làm nút chính, không dùng làm chữ nội dung |
| Đỏ (ngữ nghĩa) | `#EF4444` | Quá hạn, lỗi chặn, việc trả lại sửa — chỉ dùng cho cảnh báo |
| Vàng (ngữ nghĩa) | `#F59E0B` | Sắp tới hạn, chờ nghiệm thu quá lâu, thiếu vật tư |
| Xanh lá (ngữ nghĩa) | `#22C55E` | Hoàn thành / đã duyệt — chỉ dùng cho trạng thái, không dùng làm nút chính |

Quy tắc: tím chỉ 1 nút chính/màn. Đỏ/vàng/xanh lá chỉ là chip trạng
thái, vạch tiến độ, dấu cờ — không sơn cả thẻ bằng màu ngữ nghĩa.

### 2.2. Chữ, khoảng cách, nút

- Font: Segoe UI trên WPF (font hệ thống Windows, không cần cài thêm);
  Web dùng font hệ thống của điện thoại. Toàn bộ tiếng Việt.
- Cỡ chữ: tiêu đề màn 22–24px đậm; tiêu đề thẻ 16px đậm; nội dung
  15–16px; nhãn phụ / ngày giờ 13–14px. **Không có chữ 11–12px cho
  thông tin quan trọng.** Tương phản tối thiểu 4.5:1.
- Nút chính: cao **48px**, chữ 16px đậm, bo góc 8px, nền tím `#7C3AED`,
  chữ trắng. Nút phụ: cao 48px, nền thẻ `#1E222D`, viền `#2A2F3F`,
  chữ `#F2F4F8`. Nút nguy hiểm (Hủy việc): chữ đỏ, không nền đỏ đặc.
- Vùng bấm tối thiểu: **48×48px** (cả desktop lẫn Web điện thoại).
  Khoảng cách giữa 2 nút kề nhau tối thiểu 12px để không bấm nhầm.
- Lề màn hình 24px (desktop), 16px (Web điện thoại); khoảng giữa các
  thẻ 16px; khoảng trong thẻ 16px; khoảng nhãn–ô nhập 8px.
- Hiệu ứng: không glassmorphism, không glow, không animation nền.
  Chỉ có: đổi màu khi hover, viền tím 3px cho mục đang chọn, thanh
  tiến độ chạy. Máy yếu + ngoài nắng không cần hiệu ứng.
- Ngôn ngữ nút: động từ rõ, tiếng Việt: "Bắt đầu", "Chụp ảnh",
  "Gửi nghiệm thu", "Duyệt", "Trả lại sửa", "Báo thiếu vật tư".
  Không ghi tắt kiểu "Gen", "Sync", "OK" cho thao tác chính.

### 2.3. Khung chung mọi màn (desktop WPF)

| Vùng | Kích thước | Vai trò | Mặc định |
|---|---|---|---|
| Thanh trên | Cao 56px | Tên app + tên màn, trạng thái lưu (mục 7), 1 nút chính của màn ở góc phải | Luôn hiện, chỉ 1 nút chính |
| Sidebar trái | 200px, icon + nhãn ngắn | Điều hướng giữa các màn, không chứa nội dung làm việc | Luôn hiện, không cuộn dài |
| Vùng làm việc chính | Co giãn, tối thiểu 520px | Đúng 1 nhiệm vụ của màn đó | Luôn hiện |
| Thanh trạng thái dưới | Cao 44px | Chỉ hiện khi đang có tác vụ chạy (sao lưu, xuất PDF): % + Hủy | Ẩn khi không có tác vụ |

- Màn hẹp (< 1280px): sidebar thu thành icon; vùng chính chiếm toàn bộ
  chiều rộng. Không bóp cả 3 vùng vào một màn hẹp.
- Nút chính luôn ở cùng 1 vị trí: góc phải thanh trên. Người dùng không
  phải tìm nút chính ở mỗi màn khác nhau.
- Sidebar (5 mục, theo thứ tự luồng việc): **Việc hôm nay → Bảng tiến
  độ → Danh sách việc → Dự án → Cài đặt**. Không thêm mục "Lịch",
  "Chat", "Báo cáo tài chính" ở V1.

### 2.4. Web trên điện thoại (thợ ở công trường)

- 1 cột duy nhất: thanh trên (56px) + vùng làm việc + **1 nút chính
  dính đáy màn hình** (cao 56px, dễ bấm bằng 1 tay). Không có sidebar
  thường trực — điều hướng bằng menu hamburger mở drawer, chọn xong
  drawer tự đóng.
- Ưu tiên màn **Việc hôm nay** và **Chi tiết việc**. Bảng tiến độ và
  Tổng quan dự án trên điện thoại chỉ xem dạng danh sách gọn, không
  kéo-thả Kanban bằng tay (kéo-thả chỉ làm tốt trên desktop).
- Chụp ảnh: nút "Chụp ảnh" mở camera máy; ảnh nén ngay trên máy trước
  khi lưu (giới hạn dung lượng — CHƯA CHỐT số, chờ duyệt ở mục 9).
  Mất mạng vẫn chụp + lưu được, vì V1 không cần mạng.

---

## 3. Danh sách màn hình V1 — 7 màn

| # | Màn | Nhiệm vụ duy nhất | Nút chính duy nhất |
|---|---|---|---|
| S0 | Việc hôm nay | Biết ngay hôm nay làm gì, làm việc nào trước | + Tạo việc nhanh |
| S1 | Danh sách việc | Tìm + lọc 1 việc trong toàn bộ việc | + Tạo việc |
| S2 | Bảng tiến độ (Kanban) | Nhìn dòng chảy công trình theo giai đoạn thi công | + Tạo việc |
| S3 | Chi tiết việc | Xem + cập nhật 1 việc: checklist, ảnh, vật tư, nghiệm thu | Theo trạng thái (mục 3.4) |
| S4 | Tổng quan dự án | Biết sức khỏe 1 dự án: còn bao nhiêu việc, việc nào tắc | Xuất danh sách (in/PDF) |
| S5 | Tạo / sửa việc | Tạo 1 việc mới (hoặc sửa 1 việc) cho đúng người, đúng hạn | Lưu việc |
| S6 | Cài đặt & Sao lưu | Cấu hình máy + sao lưu / khôi phục dữ liệu | Sao lưu ngay |

Không thêm màn nào khác ở V1 nếu chưa chứng minh nó là 1 nhiệm vụ riêng.
Nghiệm thu không phải màn riêng — là 1 bước trong S3 (mục 3.4).
Vật tư không phải màn riêng — là 1 khối trong S3 + 1 bộ lọc trong S1.

---

## 4. Bố cục từng màn

### S0 — Việc hôm nay (màn mở mặc định)

- **Ai dùng:** thợ (việc của tôi) + giám sát / quản lý (việc của đội).
- **Vùng chính, từ trên xuống:**
  1. Dải 3 thẻ số gọn (1 dòng, không thành 3 vùng riêng): Việc quá hạn
     (đỏ, số to) · Việc hôm nay · Việc chờ nghiệm thu (vàng). Bấm vào
     1 thẻ là lọc danh sách dưới theo đúng nhóm đó.
  2. Nhóm **Quá hạn** lên đầu, tô đỏ: mỗi dòng có mã việc, tiêu đề,
     dự án + vị trí, hạn (VD "Quá 2 ngày"), người làm.
  3. Nhóm **Hôm nay**, rồi nhóm **Sắp tới (1–3 ngày)**.
  4. Mỗi dòng việc có đúng 3 nút to, không thêm: **Bắt đầu** (việc Mới) /
     **Chụp ảnh** / **Hoàn thành** — nút nào không làm được ở trạng thái
     đó thì ẩn, không hiện mờ để bấm nhầm. Bấm dòng việc (không bấm nút)
     thì sang S3 Chi tiết việc.
- **Nút chính:** "+ Tạo việc nhanh" (góc phải thanh trên) → sang S5 với
  form rút gọn (chỉ tiêu đề + dự án + người làm + hạn).
- **Empty state:** chưa có việc nào thì hiện 1 câu + 1 nút:
  "Chưa có việc nào hôm nay." + nút "+ Tạo việc đầu tiên". Không để
  màn trống trơn. Lọc không ra kết quả: "Không có việc nào khớp bộ lọc
  này." + nút "Xóa bộ lọc".
- **Quy tắc 30 giây:** thợ mở app → thấy việc của mình ngay, không cần
  tìm, không cần lọc. Việc hôm nay đã lọc sẵn theo người đăng nhập.

### S1 — Danh sách việc

- **Nhiệm vụ:** tìm + lọc 1 việc trong toàn bộ việc.
- **Vùng chính:**
  1. Hàng lọc trên cùng (1 hàng, cuộn ngang trên điện thoại): ô tìm
     theo mã / tiêu đề (VD "TT-000123", "Lắp tủ bếp") + bộ lọc: Dự án ·
     Người làm · Trạng thái · Ưu tiên · Quá hạn · Chờ nghiệm thu.
     Bộ lọc hay dùng lưu lại được thành 1 nút (VD "Việc quá hạn của tôi").
  2. Bảng / danh sách dòng việc: Mã · Tiêu đề · Dự án + vị trí ·
     Người làm · Hạn · Trạng thái (chip màu) · % checklist · cờ thiếu
     vật tư (vàng) / quá hạn (đỏ). Bấm dòng → S3.
  3. Phân trang ở cuối (không tải vô hạn — máy yếu + danh sách dài).
- **Nút chính:** "+ Tạo việc" → S5.
- **Không làm:** không sửa trực tiếp trong bảng ở V1 (sửa thì sang S3/S5);
  không xem dạng Gantt; không xuất Excel hàng loạt (chỉ xuất danh sách
  in/PDF ở S4).

### S2 — Bảng tiến độ (Kanban)

- **Nhiệm vụ:** nhìn dòng chảy công trình theo giai đoạn thi công.
- **Cột = giai đoạn thi công** (KE-HOACH mục 2.2, 8 giai đoạn — hiện
  tối đa 5 cột cùng lúc, cuộn ngang để xem cột còn lại, không bóp 8 cột
  vào một màn):
  1. Khảo sát + đo đạc · 2. Thiết kế · 3. Báo giá + chốt vật tư ·
  4. Đặt hàng + sản xuất / xuất kho · 5. Thi công thô · 6. Lắp đặt
  nội thất gỗ · 7. Hoàn thiện · 8. Nghiệm thu + bàn giao.
- **Thẻ việc trong cột:** tiêu đề + mã + người làm + hạn + chip trạng
  thái (Mới / Đang làm / Chờ nghiệm thu / Hoàn thành — chip màu, không
  phải cột) + ảnh đại diện (thumbnail đầu tiên của việc, 160×90px) +
  % checklist + cờ quá hạn / thiếu vật tư.
- **Tương tác:** kéo-thả thẻ sang cột khác để đổi giai đoạn (desktop;
  có xác nhận + ghi lịch sử). Trên Web điện thoại: không kéo-thả, đổi
  giai đoạn bằng nút chọn trong S3.
- **Lọc trên cùng:** chọn 1 dự án (bắt buộc — Kanban không hiện việc
  của mọi dự án trộn lại) + lọc theo người / trạng thái.
- **Nút chính:** "+ Tạo việc" → S5 (đã điền sẵn dự án + giai đoạn đang xem).
- **Không làm:** cột Kanban không phải cột trạng thái — trạng thái là
  chip trên thẻ. Không nhầm 2 khái niệm này.

### S3 — Chi tiết việc (màn quan trọng nhất, thợ dùng nhiều nhất)

- **Nhiệm vụ duy nhất:** xem + cập nhật 1 việc.
- **Vùng chính, từ trên xuống (1 cột cuộn dọc, không chia 3 cột):**
  1. **Đầu việc:** mã `TT-000001` + tiêu đề + dự án + vị trí (phòng/khu
     vực) + người làm + người giao + hạn + ưu tiên + chip trạng thái.
     Nút phụ duy nhất ở đây: "Sửa" (→ S5) và "Hủy việc" (chữ đỏ, hỏi
     xác nhận, giữ lịch sử).
  2. **Checklist:** danh sách bước (VD sơn: Bả → Xả nhám → Sơn lót →
     Sơn phủ). Tick từng bước bằng ô vuông to 24×24px. **% xong tự tính**
     = số bước đã tick / tổng bước, hiện bằng thanh tiến độ cyan + số %
     — không cho nhập tay %. Thêm bước mới bằng 1 ô nhập + nút "Thêm".
  3. **Ảnh tiến độ — 3 nhóm rõ ràng:** Trước / Trong / Sau. Mỗi ảnh là
     thumbnail 160×90px kèm ngày giờ + người chụp + 1 dòng ghi chú.
     Nút "Chụp ảnh" to ở đầu mỗi nhóm (mở camera / chọn file). Ảnh lưu
     file ngoài DB, DB chỉ lưu đường dẫn + metadata; không cho sửa ngày
     giờ tay.
  4. **Vật tư (khối thu gọn, mặc định mở nếu có vật tư thiếu):** vật tư
     liên quan + số lượng + trạng thái (Đề xuất / Đã duyệt / Đã xuất kho
     / Thiếu). Nút phụ: "Báo thiếu vật tư" — mở 1 form nhỏ (tên vật tư +
     số lượng), bấm xong việc tự gắn cờ vàng cho người giao. V1 chỉ xem
     + đề xuất / báo thiếu, **không sửa kho** từ đây.
  5. **Nghiệm thu (khối riêng, chỉ hiện khi việc ở trạng thái Chờ nghiệm
     thu hoặc đã nghiệm thu):** người nghiệm thu + kết quả + lý do +
     ngày giờ. Trả lại thì việc quay về Đang làm, giữ toàn bộ lịch sử.
  6. **Lịch sử (khối thu gọn, ở cuối):** ai, làm gì (tạo / bắt đầu /
     hoàn thành / nghiệm thu / hủy / mở lại), lúc nào.

  > "Ghi chú thay đổi" (trường riêng ChangeNote) **không có ở V1** — để
  > V2 theo quyết định của Trần 02/12 (KE-HOACH mục 11). V1 không có khối
  > này trong màn Chi tiết việc.
- **Nút chính — chỉ 1, đổi theo trạng thái:**
  - Việc Mới → **"Bắt đầu làm"** (tím).
  - Việc Đang làm → **"Gửi nghiệm thu"** (tím) — nhưng bị chặn nếu chưa
    đủ ảnh bắt buộc (xem mục 6).
  - Việc Chờ nghiệm thu → hiện 2 nút cho người nghiệm thu (không phải
    thợ): **"Duyệt"** (tím, nút chính) và "Trả lại sửa" (nút phụ, bắt
    buộc nhập lý do).
  - Việc Hoàn thành → không có nút chính hành động, chỉ nút phụ
    "Mở lại việc" (quay về Đang làm).
- **Quy tắc 30 giây:** thợ vào S3 → tick checklist → chụp ảnh → bấm nút
  chính. Không cuộn qua 3 màn, không mở dialog chồng dialog.

### S4 — Tổng quan dự án

- **Nhiệm vụ:** biết sức khỏe 1 dự án.
- **Vùng chính:**
  1. Đầu dự án: tên + khách hàng + địa chỉ công trình + ngày bắt đầu /
     kết thúc + người phụ trách + thanh tiến độ tổng (cyan, % việc hoàn
     thành / tổng việc).
  2. Dải 4 thẻ số: Việc quá hạn (đỏ) · Việc chờ nghiệm thu (vàng) ·
     Vật tư thiếu / chưa xử lý (vàng) · Việc hoàn thành tuần này.
     Bấm thẻ → sang S1 đã lọc sẵn theo dự án + nhóm đó.
  3. Danh sách việc theo giai đoạn (gọn, 5–10 dòng đầu): việc nào tắc
     hiện trước. Bấm dòng → S3.
- **Nút chính:** "Xuất danh sách (in/PDF)" — in danh sách việc của dự án
  để đối chiếu tại công trình khi không có máy. Bản in: chữ đen trên
  nền trắng, cỡ chữ ≥ 14px, có mã việc + trạng thái + hạn + người làm.
- **Không làm:** không biểu đồ Gantt, không báo cáo tài chính, không
  S-Curve ở V1.

### S5 — Tạo / sửa việc

- **Nhiệm vụ:** tạo 1 việc mới (hoặc sửa 1 việc) cho đúng người, đúng hạn.
- **Form 1 cột, từ trên xuống:** Dự án (chọn, bắt buộc) → Vị trí
  (phòng/khu vực, bắt buộc) → Tiêu đề (ngắn, động từ + đối tượng, VD
  "Lắp tủ bếp dưới", bắt buộc) → Người làm chính (chọn tài khoản, bắt
  buộc — không gõ text tự do) + Người hỗ trợ (tùy chọn) → Hạn xong
  (bắt buộc) + Hạn bắt đầu (tùy chọn) → Ưu tiên (Thấp / Thường / Cao,
  mặc định Thường) → Giai đoạn thi công (chọn 1 trong 8, mặc định theo
  dự án) → Mô tả ngắn (tùy chọn, 1 ô, không bắt gõ dài) → Checklist
  mẫu (thêm từng bước, tùy chọn).
- **Người giao tự lấy từ tài khoản đăng nhập**, không cho chọn người giao
  khác. Mã việc tự sinh `TT-000001` tăng tuần tự, không cho sửa tay.
- **Nút chính:** "Lưu việc" (tím). Nút phụ: "Hủy" (đóng form, không lưu).
- **Tạo nhanh (từ S0):** cùng màn S5 nhưng chỉ hiện 4 trường bắt buộc
  (tiêu đề + dự án + người làm + hạn), các trường còn lại để mặc định,
  sửa sau ở S3/S5 đầy đủ.

### S6 — Cài đặt & Sao lưu

- **Nhiệm vụ:** cấu hình máy + sao lưu / khôi phục dữ liệu.
- **3 nhóm thu gọn, mở từng nhóm một:**
  1. **Chung:** thư mục dự án, thư mục lưu ảnh (file ngoài DB), ngôn ngữ
     giao diện (tiếng Việt mặc định).
  2. **Người dùng & quyền:** danh sách người dùng tối giản (tên, vai trò,
     đang hoạt động hay không); quyền tối thiểu theo KE-HOACH 7.1 mục 10:
     ai cũng xem được việc của mình; chỉ người giao / quản lý mới giao /
     sửa việc của người khác; người nhận tự bắt đầu / hoàn thành việc
     của mình.
  3. **Cầu nối ERP cũ (P3):** trạng thái cầu nối (chưa nối ở V1 —
     ghi rõ "Chưa nối — dùng độc lập", không hiện như đã nối) + nút
     xuất / nhập việc theo định dạng chung (xem mục 8). Không tự nhận
     đã đồng bộ.
- **Nút chính:** "Sao lưu ngay" (tím) — sao lưu file DB + danh sách
  đường dẫn ảnh ra 1 file sao lưu, ghi rõ ngày giờ sao lưu lần cuối.
  Nút phụ: "Khôi phục từ file sao lưu" (hỏi xác nhận, vì ghi đè dữ liệu
  hiện tại).
- **Không làm:** không có cửa hàng, gói Pro, đăng nhập tài khoản cloud,
  không đồng bộ cloud ở V1.

---

## 5. Thành phần dùng chung

| Thành phần | Quy cách |
|---|---|
| Thẻ việc | Nền `#1E222D`, viền `#2A2F3F`, bo 8px, lề trong 16px. Dòng 1: tiêu đề 16px đậm + chip trạng thái. Dòng 2: mã + dự án + vị trí, 14px chữ phụ. Dòng 3: người làm + hạn + % checklist. Cờ quá hạn / thiếu vật tư là icon + chữ đỏ/vàng, không sơn cả thẻ. |
| Chip trạng thái | Bo tròn, chữ 13px đậm: Mới (xám `#C6CBD8` trên nền thẻ) · Đang làm (cyan `#06B6D4`) · Chờ nghiệm thu (vàng `#F59E0B`) · Hoàn thành (xanh lá `#22C55E`) · Hủy (chữ phụ, gạch ngang tiêu đề). |
| Chip ưu tiên | Cao (đỏ) · Thường (chữ phụ) · Thấp (chữ phụ). Chỉ "Cao" mới tô màu. |
| Thanh tiến độ | Cao 6px, nền `#2A2F3F`, phần đã xong cyan `#06B6D4`, kèm số % 14px. |
| Thumbnail ảnh | Tối thiểu 160×90px (16:9) hoặc 90×160px (9:16), kèm nhãn dưới: loại ảnh (Trước/Trong/Sau) + ngày giờ chụp. Ảnh đang chọn: viền tím 3px. Thumbnail là file cache JPEG nhỏ (~320px chiều dài), không render lại mỗi lần cuộn. |
| Ô nhập / chọn | Cao 48px, nền `#1E222D`, viền `#2A2F3F`, chữ 16px. Mục đang focus: viền tím 2px, nhìn thấy rõ khi tab bàn phím. |
| Hộp thoại xác nhận | Chỉ dùng cho thao tác nguy hiểm / không hoàn tác được: Hủy việc, Khôi phục sao lưu, Xóa ảnh. Nội dung 1 câu + 2 nút: nút chính (tím) + "Đóng". Không dùng dialog để hỏi "Bạn có muốn lưu?" khi chuyển màn — dữ liệu tự lưu nháp. |
| Empty state | Mọi danh sách trống đều có 1 câu + 1 nút chính (xem S0). Không để bảng trống trơn, không hiện số 0 lạnh lẽo như thể đó là dữ liệu. |
| Trạng thái tải / lỗi | Đang tải: 1 dòng "Đang tải…" + thanh tiến độ. Tải lỗi: giữ tiêu đề, hiện câu "Không tải được dữ liệu — Thử lại" + nút "Thử lại". Không bao giờ hiện lỗi lặng lẽ thành "không có dữ liệu". Ngoại lệ: Dashboard (S7) tính đồng bộ trên SQLite local nên không có trạng thái "Đang tải…" riêng — chỉ có trạng thái lỗi (xem ghi chú đầu DashboardView.xaml.cs). |

---

## 6. Quy tắc bắt buộc về ảnh (chặn tranh chấp)

1. **Bắt buộc ảnh khi hoàn thành:** bấm "Gửi nghiệm thu" khi chưa có
   ít nhất 1 ảnh "Sau" thì bị chặn, hiện 1 câu đỏ ngay dưới nhóm ảnh:
   "Chưa có ảnh sau khi xong — chụp ít nhất 1 ảnh rồi gửi nghiệm thu."
   Không cho bỏ qua.
2. **Việc ẩn bắt buộc ảnh "Trước khi lấp":** việc thuộc giai đoạn thi
   công thô (điện nước đi ngầm) phải có ít nhất 1 ảnh "Trước" trước khi
   được đánh dấu xong / gửi nghiệm thu. Không có ảnh thì nút chính bị
   khóa + ghi rõ lý do khóa, không chỉ hiện mờ.
3. **Ảnh luôn kèm ngày giờ + người chụp**, lấy từ máy, không cho sửa
   tay. Ảnh nào thiếu metadata thì hiện cảnh báo "Ảnh này thiếu ngày giờ
   — chụp lại bằng app".
4. **Lưu file ngoài DB.** DB chỉ lưu đường dẫn + thumbnail + metadata
   (loại ảnh, ngày giờ, người chụp, ghi chú). Không nhét file ảnh gốc
   vào DB — DB phình là máy yếu chậm + sao lưu nặng.
5. **Giới hạn dung lượng: CHƯA CHỐT.** Đề xuất chờ Trần chốt: mỗi ảnh
   nén tối đa ~500 KB–1 MB sau khi chụp, tổng/dự án có cảnh báo khi vượt
   ngưỡng. Không tự chốt số trong bản thiết kế này — đội code không được
   tự bịa số khi làm.

---

## 7. Trạng thái lưu / offline — ghi đúng, không ghi quá

- Thanh trên mọi màn luôn có 1 dòng trạng thái nhỏ (13px, chữ phụ):
  **"Đã lưu trên máy · HH:MM"** (màu chữ phụ) khi dữ liệu đã ghi vào
  SQLite trên máy này.
- Khi chưa sao lưu quá lâu (ngưỡng CHƯA CHỐT — đề xuất 7 ngày, chờ duyệt):
  hiện thêm cờ vàng "Chưa sao lưu X ngày — vào Cài đặt để sao lưu".
- **Không bao giờ hiện:** "Đã đồng bộ", "Đang đồng bộ", "Đã lên cloud",
  "Tự động đồng bộ khi có mạng". V1 không có đồng bộ — ghi như đã đồng
  bộ là nói sai với người dùng, và là nguồn tranh chấp khi 2 máy có 2
  bản khác nhau.
- Mất mạng không ảnh hưởng gì: mọi nút vẫn bấm được, ảnh vẫn chụp +
  lưu được, vì V1 không cần mạng. Không hiện cảnh báo mất mạng chặn
  thao tác.

---

## 8. Cầu nối sang ERP cũ (P3 — giữ chung từ V1, gộp sau)

Thiết kế giữ chung khái niệm để sau này gộp không làm lại:

| Khái niệm | Task Tracker Pro (V1) | Module Giao việc của ERP cũ | Ghi chú cho đội code |
|---|---|---|---|
| Mã việc | `TT-000001` | Mã riêng của ERP cũ | V1 dùng mã riêng; cầu nối map 1–1 qua trường mã ngoài, không đổi mã đã có |
| Trạng thái | Mới / Đang làm / Chờ nghiệm thu / Hoàn thành / Hủy | 4 trạng thái tương đương (không có "Chờ nghiệm thu") | Map 1–1 theo trạng thái tương đương. "Chờ nghiệm thu" là trạng thái mới, không có bên Giao việc — khi xuất sang ERP thì map tạm thành trạng thái đang làm + cờ "chờ nghiệm thu", ghi rõ trong file xuất |
| Người giao / nhận | Link tài khoản, không gõ text | Link `User`, không gõ text | Cùng quy ước — không gõ text tự do ở bên nào |
| Hạn + nhắc | Hạn xong bắt buộc; nhắc trong app | Hạn + nhắc trong app (quá hạn / hôm nay / 1–3 ngày tới) | Kế thừa đúng cơ chế nhắc này; thêm nhóm "chờ nghiệm thu" + "thiếu vật tư" |
| Checklist / ảnh / nghiệm thu | Có (điểm khác cốt lõi) | Không có | Khi gộp sau, đây là phần mở rộng thêm vào Giao việc, không phải thay thế |
| Xuất / nhập | Xuất danh sách việc + file sao lưu (S4, S6) | — | Định dạng xuất chung: mã, tiêu đề, dự án, vị trí, người giao/nhận, hạn, trạng thái, % checklist, đường dẫn ảnh — đội đặc tả chốt định dạng file ở vòng M1 |

Trên giao diện V1, cầu nối chỉ hiện ở S6 dưới dạng "Chưa nối — dùng
độc lập" + nút xuất/nhập. Không hiện nút "Đồng bộ với ERP" như thể đã
có đồng bộ 2 chiều.

---

## 9. Những gì Gemini tổng hợp sai — đã sửa trong bản này

Ghi rõ để Giám đốc / đội code không lấy lại bản nháp của Gemini:

1. **Gemini nói "Đã đồng bộ" / "tự sync khi có mạng". SAI.** V1 là
   1 máy 1 DB, không đồng bộ thời gian thực (KE-HOACH 4.4). Bản này
   sửa thành "Đã lưu trên máy" + sao lưu tay (mục 7). Không có hàng
   đợi đồng bộ.
2. **Gemini xếp cột Kanban theo trạng thái (Mới / Đang làm / Chờ NT /
   Xong). SAI với KE-HOACH mục 5.** Cột Kanban là **giai đoạn thi công**
   (8 giai đoạn, mục 2.2); trạng thái là chip trên thẻ (mục 4, S2).
3. **Gemini dùng cyan làm nút chính** ("Chế độ danh sách", "Xuất báo cáo
   PDF" màu cyan). **SAI quy tắc màu:** cyan chỉ cho tiến độ/trạng thái,
   nút chính duy nhất là tím `#7C3AED` (mục 2.1).
4. **Gemini đưa mục "Lịch" vào menu.** **Không có ở V1** — sidebar chỉ
   5 mục ở mục 2.3.
5. **Gemini thiếu màn Danh sách việc (S1)** và thiếu quy tắc empty state
   / lỗi tải. Bản này bổ sung đầy đủ.
6. **Gemini nói nút tối thiểu 44×44px. Sửa thành 48×48px** theo chuẩn
   nút chính 48px của công ty (mục 2.2).
7. **Gemini không nêu quy tắc chặn ảnh việc ẩn.** Bản này bổ sung đầy
   đủ ở mục 6.
8. **Bản nháp đầu của thiết kế này đưa "Ghi chú thay đổi" vào V1
   (khối thu gọn trong S3). SAI với quyết định của Trần 02/12.**
   KE-HOACH mục 11 chốt: "ghi chú thay đổi" chưa có mục riêng trong
   7.1 nên **để V2**, mục 11 làm chuẩn khi mâu thuẫn với các mục khác.
   Đã bỏ khối này khỏi V1 trước khi trình duyệt (mục 4 S3, mục 10).

---

## 10. KHÔNG làm ở V1 — chốt cứng

- Gantt / timeline; kế toán / chấm công / lương; chat nội bộ; email /
  SMS / push; AI / VR; báo cáo tài chính; import Excel hàng loạt; sửa
  kho / tài chính từ Task Tracker; đổi múi giờ tính nhắc việc sang giờ
  địa phương (giữ UTC theo quy ước chung, trừ khi Trần chốt đổi).
- "Ghi chú thay đổi" (trường riêng ChangeNote) — để V2 theo quyết định
  của Trần 02/12 (KE-HOACH mục 11); V1 không có khối này trong màn Chi
  tiết việc.
- Không dark mode riêng (app đã là nền tối theo bảng màu), không đổi
  font, không đổi bảng màu khi chưa có quyết định của Trần.
- Không thư viện AGPL / GPL / không rõ giấy phép. Mọi thư viện mới phải
  kiểm tra file LICENSE thật trước khi dùng.
- Không hiệu ứng nặng, không tự refresh liên tục, không tải thêm dữ liệu
  nền lớn — WPF vẫn chạy tốt trên máy Trần (Intel UHD, 12 GB RAM).

---

## 11. Câu hỏi cho Giám đốc / Chủ tịch (đội thiết kế không tự quyết)

1. **Giới hạn ảnh:** mỗi ảnh nén tối đa bao nhiêu, tổng/dự án cảnh báo
   ở mức nào? (mục 6, điểm 5 — CHƯA CHỐT).
2. **Ngưỡng nhắc sao lưu:** chưa sao lưu bao nhiêu ngày thì hiện cờ vàng?
   Đề xuất 7 ngày — chờ chốt.
3. **"Việc ẩn" gồm những giai đoạn nào thì bắt buộc ảnh Trước?** Đề xuất:
   chỉ giai đoạn thi công thô (điện nước đi ngầm) — chờ chốt, hay mở
   rộng sang cả lắp đặt?
4. **Web trên điện thoại ở V1:** thợ chỉ xem + cập nhật việc (S0, S3)
   hay được tạo việc mới (S5) trên điện thoại luôn?
5. **Mẫu việc theo loại công trình** (VD mẫu "căn hộ 2 phòng ngủ" sinh
   sẵn checklist) có làm ở V1 hay để V2? KE-HOACH xếp vào V2 — bản
   thiết kế này giữ theo V2, chờ Trần đổi ý mới đưa vào V1.

---

# PHẦN BỔ SUNG — THIẾT KẾ V1.1: DỮ LIỆU MẪU ĐỂ KIỂM TRA

> **Ngày:** 04/12/2026. **Đội:** Thiết kế UI (đội Gemini AI).
> **Căn cứ:** `NGHIEN-CUU-LIEN-TUC.md` — "Nghiên cứu lại" 04/12
> (Giám đốc đã duyệt: dữ liệu mẫu làm trước ở V1.1, mức cần thiết CAO;
> dashboard làm sau ở V1.2; kho + báo giá/hợp đồng không làm trong
> Task Tracker Pro, chỉ cầu nối đọc ở V2, theo P3).
> **Mẫu theo:** mẫu 1.1.8 sẵn có, Trần duyệt 10/11 — tái dùng
> nguyên thiết kế đó, chỉ thu nhỏ cho đúng 10 mục 7.1 của Task Tracker Pro.
> **Phạm vi V1.1:** chỉ thêm tính năng tạo / xóa dữ liệu mẫu. Giữ nguyên
> đúng 10 mục V1, không thêm kho / báo giá / dashboard vào V1.1.
>
> **Tổng hợp bằng Gemini:** 1 lệnh `gemini.py generate --team design
> --model gemini-3-flash-preview` ngày 04/12/2026. Gemini chỉ tổng hợp
> dàn ý — bản này đã kiểm tra lại từng điểm với mẫu 1.1.8 và sửa các
> điểm Gemini nói sai (ghi rõ ở mục V1.1-9).

## V1.1-0. Tóm tắt — người dùng thấy gì khác

Mở app lần đầu không còn thấy DB trống trơn: Admin bấm 1 nút trong
Cài đặt là có ngay 2 dự án mẫu + 12 việc mẫu đủ mọi trạng thái, Kanban
có thẻ để kéo, nhắc việc có quá hạn / hôm nay / sắp tới để xem, nghiệm
thu có việc chờ duyệt để bấm thử. Mọi thứ mẫu đều ghi rõ `[MẪU]` +
huy hiệu **MẪU** — không bao giờ nhầm với dữ liệu thật. Test xong,
Admin bấm 1 nút là xóa sạch toàn bộ mẫu, app về đúng trạng thái trước
khi tạo, dữ liệu thật còn nguyên.

## V1.1-1. Ràng buộc cứng (tái dùng từ 1.1.8, không được vi phạm)

| # | Ràng buộc | Hệ quả thiết kế |
|---|---|---|
| R1 | TUYỆT ĐỐI KHÔNG tự seed | Dữ liệu mẫu là tính năng OPT-IN, mặc định tắt, không bao giờ tự chạy khi cài đặt / mở app / migrate / lần chạy đầu. Chỉ chạy khi Admin bấm nút và xác nhận |
| R2 | Không bịa số | Mọi số trong mẫu đều là số lượng / ngày tháng / trạng thái có thể kiểm tra được; không bịa tiền, thuế, chiết khấu (Task Tracker Pro V1 không có trường tiền) |
| R3 | Không trộn mẫu với thật | Mọi dòng mẫu đánh dấu bằng `SampleBatchId` (Id đợt), không đánh dấu bằng tên. Tên có tiền tố `[MẪU]` chỉ là hiển thị thêm, không phải khóa phạm vi |
| R4 | Xóa 1 đợt trong 1 transaction | Tạo dở / xóa dở đều rollback toàn bộ, không có đợt nửa vời |
| R5 | Chỉ Admin | Chỉ tài khoản Quản lý / Admin mới thấy nhóm Dữ liệu mẫu và nút tạo/xóa. Thợ không thấy nhóm này, không tạo/xóa được |

## V1.1-2. Vị trí — nhóm mới trong S6, không thêm mục sidebar

- **Không thêm mục sidebar, không thêm màn mới.** Sidebar V1 vẫn đúng
  5 mục (mục 2.3). Dữ liệu mẫu là **nhóm thứ 4 trong màn S6 Cài đặt &
  Sao lưu**, dưới 3 nhóm đã có (Chung · Người dùng & quyền · Cầu nối).
  4 nhóm đều thu gọn, mở từng nhóm một.
- **Nơi tạo/xóa duy nhất là WPF desktop (V1.1).** Web trên điện thoại
  chỉ hiển thị dữ liệu mẫu (huy hiệu + tiền tố), không có nút tạo/xóa
  — vì Web là màn của thợ, còn tạo mẫu là việc của Admin trên máy tính.
- **Không đặt nút tạo mẫu lên S0 Việc hôm nay** (màn của thợ, mở mặc
  định). S0 giữ đúng empty state V1: "Chưa có việc nào hôm nay." +
  "+ Tạo việc đầu tiên". Admin muốn tạo mẫu thì vào S6.

## V1.1-3. Nội dung 1 đợt mẫu "Đầy đủ" (đề xuất — đội đặc tả chốt số cuối)

Một đợt duy nhất tại 1 thời điểm. Mã đợt: `MAU-YYYYMMDD-01`
(VD `MAU-20261204-01`). Ngày tháng tính **tương đối theo ngày tạo**
(VD hạn −2 ngày, hôm nay, +3 ngày) — không hardcode ngày dương lịch,
để nhóm quá hạn / hôm nay / sắp tới luôn đúng dù tạo ngày nào.

| Loại | Số | Nội dung mẫu |
|---|---|---|
| Dự án | 2 | `[MẪU] Căn hộ 2PN — Chung cư X` (Phòng khách, Bếp, Phòng ngủ) · `[MẪU] Nhà phố 3 tầng — Đường Y` (Tầng 1, Tầng 2, Sân thượng). Người phụ trách: tài khoản Quản lý hiện có |
| Việc | 12 | Đủ mọi trạng thái: Mới 2 · Đang làm 4 · Chờ nghiệm thu 2 · Hoàn thành 3 · Hủy 1. Đủ mọi nhóm nhắc việc: quá hạn 2 (hạn −2 và −1 ngày) · hôm nay 2 · sắp tới 1–3 ngày 3 · xa hơn 1 (+7 ngày) · đã xong 3 · đã hủy 1. Giai đoạn: rải qua thi công thô, lắp đặt gỗ, hoàn thiện — có 1 việc ẩn (điện nước đi ngầm) kèm ảnh Trước |
| Checklist (dòng con) | ~36 | Mỗi việc 3 bước (VD sơn: Bả → Xả nhám → Sơn lót → Sơn phủ, lấy 3 bước/việc cho gọn). Việc hoàn thành: tick đủ 3/3. Việc đang làm: tick 1–2/3. Kế thừa phạm vi từ việc cha, không đánh dấu riêng |
| Ảnh mẫu (file ngoài DB) | 9 | 3 Trước · 3 Trong · 3 Sau. Ảnh là **ảnh giữ chỗ (placeholder)** do đội code tạo tại chỗ (khung màu + chữ "[MẪU] Ảnh Trước — Lắp tủ bếp"), không phải ảnh công trình thật, không giả vờ là bằng chứng thật. Mỗi ảnh có ngày giờ tương đối + người chụp "Quản lý (mẫu)". Lưu file ngoài DB như ảnh thật |
| Vật tư (MaterialRequest) | 4 | Gắn vào việc mẫu: 2 Đề xuất · 1 Đã duyệt · 1 Thiếu. Trong đó 1 báo thiếu mẫu: `[MẪU] Gạch men 60×60 — thiếu 20 m²` gắn cờ vàng cho người giao |
| Nghiệm thu (dòng con) | 4 | 3 việc Hoàn thành có kết quả Duyệt (người nghiệm thu: Quản lý, có ngày giờ). 1 việc có lịch sử "Trả lại sửa 1 lần (lý do mẫu: mặt đá bếp chưa phẳng) rồi gửi lại" để test luồng trả lại |
| Người dùng | 0 | **Không tạo người dùng mẫu.** Người giao / người làm / người nghiệm thu đều dùng tài khoản Quản lý hiện có (theo mẫu 1.1.8: nhiệm vụ giao cho admin hiện có) |

**Tổng dòng gốc: 18** (2 dự án + 12 việc + 4 vật tư) + ~49 dòng con
(checklist ~36 + ảnh 9 + nghiệm thu 4). Hộp xác nhận tạo mẫu phải ghi
đúng các số này — đội code cập nhật chữ trong hộp theo số chốt cuối,
không để số trong hộp lệch số thật tạo ra.

## V1.1-4. Bố cục nhóm "Dữ liệu mẫu" trong S6

Nhóm thu gọn, mở ra thì vùng chính của S6 hiện đúng 1 nhiệm vụ: quản lý
vòng đời dữ liệu mẫu. Không chia thêm cột trái/phải trong nhóm này.

**Trạng thái A — Chưa có đợt mẫu nào đang bật:**
- 1 đoạn giải thích ngắn (2–3 dòng, chữ 15px): dữ liệu mẫu để làm gì
  (test Kanban, nhắc việc, nghiệm thu), gồm những gì (2 dự án, 12 việc,
  9 ảnh mẫu, 4 vật tư), và cảnh báo "Chỉ dùng để test — có thể xóa toàn
  bộ trong 1 lần. Dữ liệu thật không bị ảnh hưởng."
- Bảng kê "Sẽ tạo" (số lượng theo từng loại, theo bảng V1.1-3).
- Nút duy nhất trong nhóm: **"Tạo dữ liệu mẫu"** (tím `#7C3AED`,
  cao 48px — nút chính của nhóm). Không có nút xóa ở trạng thái này.

**Trạng thái B — Đang có 1 đợt mẫu đang bật:**
- Dòng trạng thái: mã đợt `MAU-YYYYMMDD-01` · ngày giờ tạo · người tạo
  (Quản lý) · tổng dòng gốc (18) · trạng thái "Đang bật".
- Bảng kê "Đã tạo" (số lượng thực tế theo từng loại, đối chiếu được
  với bảng V1.1-3).
- Nút duy nhất trong nhóm: **"Xóa toàn bộ dữ liệu mẫu"** (kiểu nguy
  hiểm: chữ đỏ `#EF4444`, nền thẻ, viền đỏ mờ — **không** nền đỏ đặc,
  **không** tím, vì đây không phải nút chính tạo mới mà là hành động
  phá hủy). Không có nút tạo ở trạng thái này — muốn tạo lại thì xóa
  đợt cũ trước.

## V1.1-5. Luồng tạo (1 transaction, all-or-nothing)

1. Admin mở S6 → nhóm Dữ liệu mẫu → bấm **"Tạo dữ liệu mẫu"**.
2. Hộp xác nhận (1 hộp, viết đúng chữ): *"Tạo dữ liệu mẫu? Sẽ tạo
   18 bản ghi mẫu (2 dự án, 12 việc, 4 vật tư, 9 ảnh mẫu, checklist
   kèm theo) với tên có tiền tố [MẪU]. Dữ liệu mẫu chỉ dùng để test,
   có thể xóa toàn bộ trong 1 lần. Dữ liệu thật (nếu có) không bị ảnh
   hưởng."* [Hủy] [Tạo dữ liệu mẫu]
3. App tạo trong 1 transaction: đã có đợt đang bật → từ chối (báo rõ
   "Đã có dữ liệu mẫu, xóa trước khi tạo lại", không tạo đợt thứ 2).
   Lỗi giữa chừng → rollback toàn bộ, không có đợt nửa vời, báo lỗi đỏ
   đúng lỗi.
4. Trong lúc tạo: thanh trạng thái dưới (cao 44px, theo khung chung)
   hiện "Đang tạo dữ liệu mẫu… %" + nút Hủy. Không khóa toàn app.
5. Xong: hiện tóm tắt kết quả ngay trong nhóm ("Đã tạo đợt
   MAU-YYYYMMDD-01 — 18 bản ghi mẫu lúc HH:MM") + link "Xem việc hôm
   nay" (sang S0, lúc này đã có việc mẫu để xem).

## V1.1-6. Luồng xóa (xác nhận + kiểm tra nhiễm + xóa 1 transaction)

1. Admin mở S6 → nhóm Dữ liệu mẫu → bấm **"Xóa toàn bộ dữ liệu mẫu"**.
2. Hộp xác nhận (1 hộp, viết đúng chữ): *"Xóa toàn bộ dữ liệu mẫu
   của đợt MAU-YYYYMMDD-01 (18 bản ghi)? Hành động này không thể hoàn
   tác. Dữ liệu thật không bị ảnh hưởng."* [Hủy] [Xóa toàn bộ]
3. **Kiểm tra nhiễm trước khi xóa** (chặn xóa nhầm dữ liệu thật): app
   kiểm tra có dòng **thật** nào tham chiếu tới thực thể mẫu không —
   VD: việc thật thuộc dự án mẫu; ảnh thật gắn vào việc mẫu; vật tư
   thật gắn vào việc mẫu; nghiệm thu thật trên việc mẫu.
   - Nếu có → **từ chối xóa** + hiện danh sách chặn cụ thể (loại + mã
     + số lượng, VD "2 ảnh thật trên việc mẫu [MẪU] Lắp tủ bếp dưới
     (TT-000005)"). Người dùng phải xóa / dời các dòng thật đó trước
     rồi mới xóa mẫu. App không bao giờ tự xóa dòng thật.
   - Nếu không → cho xóa.
4. Xóa trong 1 transaction theo thứ tự ngược với lúc tạo (nghiệm thu →
   ảnh mẫu + file ảnh → checklist → vật tư → việc → dự án), chỉ xóa
   dòng có `SampleBatchId` = Id đợt. Dòng mẫu nào người dùng đã xóa
   tay trước thì bỏ qua (xóa lũy đẳng — chạy lại không lỗi). Dòng mẫu
   bị sửa tên vẫn xóa được, vì xóa theo Id, không theo tên.
5. Xong: header đợt chuyển sang `Đã xóa`, ghi ngày giờ xóa + số dòng
   đã xóa (giữ lại header làm vết audit, không xóa header). Hiện tóm
   tắt ("Đã xóa 18 bản ghi mẫu của đợt MAU-… — dữ liệu thật còn
   nguyên"). App về đúng trạng thái trước khi tạo: S0 hiện lại empty
   state V1 nếu không còn việc thật nào.

## V1.1-7. Nhận diện mẫu toàn app (không bao giờ nhầm với thật)

| Nơi | Cách hiện |
|---|---|
| Banner toàn app | Khi có đợt đang bật, dải mỏng cao **40px** ngay dưới thanh trên, nền thẻ `#1E222D`, viền trái vàng `#F59E0B` 3px, chữ 14px: "Đang hiển thị dữ liệu mẫu — đợt MAU-YYYYMMDD-01 (18 bản ghi) — [Xóa dữ liệu mẫu]" (chữ "Xóa dữ liệu mẫu" là link chữ đỏ, bấm vào sang nhóm Dữ liệu mẫu trong S6). Banner hiện trên mọi màn cho tới khi xóa xong |
| Huy hiệu MẪU | Chip **"MẪU"** cạnh mã/tiêu đề trong mọi danh sách (S0, S1, S2, S4) và đầu S3: nền vàng `#F59E0B`, chữ đen `#0F1117`, 13px đậm, bo 4px. Không dùng nền cyan (cyan chỉ cho tiến độ) |
| Tiền tố [MẪU] | Tên dự án + tiêu đề việc mẫu luôn có tiền tố `"[MẪU] "` (VD `[MẪU] Lắp tủ bếp dưới`). Tiền tố sống sót khi xuất in/PDF — nơi huy hiệu không render được. Tiền tố do hệ thống giữ: người dùng sửa tiêu đề việc mẫu thì app giữ lại tiền tố khi lưu, không cho gỡ tay |
| Màu chữ | **Không** làm chữ mẫu nhạt hơn. Chữ mẫu giữ đúng màu chữ chính `#F2F4F8` / chữ phụ `#C6CBD8` như dữ liệu thật (tương phản tối thiểu 4.5:1). Phân biệt mẫu với thật chỉ bằng tiền tố + huy hiệu, không bằng chữ mờ |
| Bản in (S4) | Danh sách in có dòng mẫu thì in thêm dòng "BẢN MẪU — KHÔNG CÓ GIÁ TRỊ THẬT" ở đầu trang |
| Thẻ việc mẫu | Thẻ việc mẫu trông như thẻ việc thật, chỉ thêm chip MẪU + tiền tố. Không sơn cả thẻ bằng màu khác |

## V1.1-8. Tương tác với các màn V1 khi có mẫu

- **S0 Việc hôm nay:** việc mẫu lọt vào đúng nhóm nhắc việc của nó
  (quá hạn / hôm nay / sắp tới) như việc thật, kèm chip MẪU. Người test
  bấm Bắt đầu / Chụp ảnh / Hoàn thành trên việc mẫu được như việc thật
  — đó chính là mục đích test.
- **S1 Danh sách việc:** thêm 1 bộ lọc "Chỉ hiện dữ liệu mẫu" /
  "Ẩn dữ liệu mẫu" (mặc định: hiện cả hai, vì đang test). Tìm theo mã
  mẫu vẫn ra (VD "TT-000005").
- **S2 Kanban:** thẻ mẫu nằm đúng cột giai đoạn của nó, kèm chip MẪU.
  Kéo-thả thẻ mẫu được như thẻ thật.
- **S3 Chi tiết việc:** việc mẫu hiện đủ checklist, ảnh mẫu (ghi rõ
  "Ảnh mẫu — giữ chỗ"), vật tư mẫu, nghiệm thu mẫu. Ảnh mẫu không được
  dùng làm bằng chứng nghiệm thu thật — khi việc mẫu được duyệt thì đó
  là duyệt mẫu, không có giá trị thật.
- **S4 Tổng quan dự án:** dự án mẫu có đủ 4 thẻ số + danh sách việc;
  số liệu tổng quan tính cả mẫu (vì đang test) — banner + chip MẪU
  nhắc người xem đó là số mẫu.
- **S6 Sao lưu:** sao lưu file DB khi đang có mẫu thì bản sao lưu chứa
  cả mẫu (trạng thái đợt mẫu giữ nguyên như lúc sao lưu). Khôi phục từ
  bản đó thì đợt mẫu về đúng trạng thái lúc sao lưu. Không có sao lưu
  riêng cho mẫu.
- **Web điện thoại (thợ):** thợ thấy tiền tố `[MẪU]` + chip MẪU trên
  mọi việc mẫu, cập nhật việc mẫu được như việc thật (để test luồng
  thợ). Thợ **không** thấy nhóm Dữ liệu mẫu trong Cài đặt, không thấy
  nút tạo/xóa.

## V1.1-9. Những gì Gemini tổng hợp sai — đã sửa trong bản này

1. **Gemini xếp nhóm mẫu thành 3 vùng (menu phụ trái + thẻ giữa +
   hướng dẫn phải). SAI.** S6 đã có đủ 3 vùng (thanh trên + sidebar +
   vùng chính); nhóm mẫu chỉ là 1 nhóm thu gọn trong vùng chính, không
   thêm menu phụ, không thêm cột hướng dẫn.
2. **Gemini nói nút xóa là "Màu Đỏ/Cam" (nút chính đỏ). SAI quy tắc
   màu.** Nút xóa là kiểu nguy hiểm (chữ đỏ, nền thẻ), không phải nút
   chính tím, không nền đỏ đặc, không màu cam (mục V1.1-4).
3. **Gemini bắt nhập chữ "XOA" để xác nhận xóa. KHÔNG có trong mẫu
   1.1.8.** Bản này dùng 1 hộp xác nhận đúng chữ + kiểm tra nhiễm
   (mục V1.1-6), không bắt gõ chữ xác nhận.
4. **Gemini nói banner "dải mỏng 24px màu Cyan". SAI.** Banner cao
   40px, nền thẻ, viền trái vàng (mục V1.1-7). Cyan chỉ cho tiến độ.
5. **Gemini nói huy hiệu MẪU "nền Cyan, chữ trắng" và "chữ dự án mẫu
   nhạt hơn 20%". SAI cả hai.** Huy hiệu nền vàng, chữ đen; chữ mẫu
   giữ đúng màu chữ chuẩn, không làm nhạt (mục V1.1-7) — chữ nhạt vi
   phạm tương phản tối thiểu 4.5:1.
6. **Gemini nói số dòng "25 dòng" / "05 việc/dự án" không khớp nhau,
   và đặt nút tạo mẫu lên màn trống S0. SAI.** Số chốt trong bản này:
   18 dòng gốc (2 dự án + 12 việc + 4 vật tư) + ~49 dòng con
   (mục V1.1-3). Nút tạo mẫu chỉ ở S6, không ở S0 (mục V1.1-2).
7. **Gemini không nêu kiểm tra nhiễm cụ thể và xóa lũy đẳng.** Bản này
   bổ sung đầy đủ ở mục V1.1-6.

## V1.1-10. KHÔNG làm ở V1.1 — chốt cứng

- Không tự seed dưới mọi hình thức (cài đặt, migrate, lần chạy đầu,
  `DataSeeder`). Không dùng AI tạo dữ liệu mẫu.
- Không thêm dashboard (làm sau ở V1.2 — màn mới, không sửa S0/S4).
- Không thêm kho (phiếu nhập/xuất/chuyển/kiểm kê/tồn kho) hay báo giá /
  hợp đồng trong Task Tracker Pro. Nhu cầu "vật tư này còn hay hết" đã
  có ở V1 (xem + báo thiếu); tồn kho và báo giá/hợp đồng chỉ cầu nối
  đọc ở V2, theo P3.
- Không tạo người dùng / vai trò mẫu. Không tạo dữ liệu cho module ẩn.
- Không đổi định nghĩa số liệu, trạng thái, mã việc (`TT-000001`),
  hay quy tắc ảnh bắt buộc khi tạo mẫu. Không đổi hành vi DB trống
  (dashboard 0 vẫn đúng khi chưa có mẫu).
- Không thêm thư viện mới chỉ vì dữ liệu mẫu.

## V1.1-11. Câu hỏi cho Giám đốc / Chủ tịch (đội thiết kế không tự quyết)

1. **Số lượng đợt mẫu (V1.1-3):** 2 dự án + 12 việc + 4 vật tư + 9 ảnh
   mẫu có duyệt không, hay muốn gọn hơn (1 dự án + 6 việc) / đầy hơn
   (3 dự án)? Đề xuất: duyệt như bảng.
2. **Ảnh mẫu giữ chỗ:** dùng khung màu + chữ "[MẪU]" do đội code tạo
   tại chỗ có duyệt không, hay muốn dùng ảnh thật chụp tại 1 công
   trình mẫu? Đề xuất: khung giữ chỗ (không giả vờ là ảnh thật).
3. **Quyền tạo/xóa mẫu:** chỉ Admin (Quản lý) như bản này, hay mở thêm
   cho vai trò quản lý dự án? Đề xuất: chỉ Admin.
4. **Tạo mẫu chỉ trên WPF desktop** (V1.1) có duyệt không, hay cần cả
   trên Web? Đề xuất: chỉ WPF (Web là màn của thợ).
5. **Tên đợt mẫu `MAU-YYYYMMDD-01`** có duyệt không?

---

# PHẦN BỔ SUNG — THIẾT KẾ V1.2: DASHBOARD ĐỘNG + POLISH GIAO DIỆN

> **Ngày:** 06/12/2026. **Đội:** Thiết kế UI (đội Gemini AI).
> **Căn cứ:** `NGHIEN-CUU-LIEN-TUC.md` — "Nghiên cứu lại" 04/12 §2
> (Giám đốc đã duyệt: dashboard động làm ở V1.2, mức cần thiết CAO —
> 6 biểu đồ cố định + lọc, kéo-thả widget để V2).
> **Đính chính phạm vi 06/12:** lệnh Chủ tịch 06/12 đảo ngược kết luận
> 04/12 — kho + báo giá/hợp đồng LÀM trong Task Tracker Pro (kho V1.3,
> báo giá V2), P3 hết hiệu lực. V1.2 vẫn chỉ dashboard + polish, không
> thêm kho/báo giá (các vòng đó làm sau, theo thứ tự V1.2 → V1.3 → V2).
> **Trạng thái: ĐÃ DUYỆT 06/12/2026** — Giám đốc tự duyệt, 5 điểm
> V1.2-11 chốt theo đề xuất. Giao Đội Code code V1.2 sau khi đóng gói
> 1.1.1 xong.
> **Lệnh Chủ tịch:** giao việc tiếp theo ngay khi một vòng xong, không
> chờ kết quả test máy thật — V1.1 đã bàn giao nên V1.2 làm ngay.
> **Phạm vi V1.2:** chỉ thêm màn Dashboard mới (S7) + polish giao diện
> tổng thể. Giữ nguyên đúng 10 mục V1 + dữ liệu mẫu V1.1, không thêm
> kho / báo giá / hợp đồng.
> **Phạm vi công ty:** chỉ làm Task Tracker Pro. Công ty Nội thất từ
> bản này không thêm, không sửa gì ngoài phạm vi Task Tracker Pro.
>
> **Tổng hợp bằng Gemini:** 1 lệnh `gemini.py generate --team design
> --model gemini-3-flash-preview` ngày 06/12/2026. Gemini chỉ tổng hợp
> dàn ý — bản này đã kiểm tra lại từng điểm với "Nghiên cứu lại" §2 và
> thiết kế V1/V1.1, sửa các điểm Gemini nói sai (ghi rõ ở mục V1.2-9).

## V1.2-0. Tóm tắt — người dùng thấy gì khác

Chủ xưởng mở app, bấm **Dashboard** là thấy ngay trong 30 giây: dự án
nào trễ, ai đang quá tải, việc nào chờ nghiệm thu lâu nhất, vật tư nào
đang thiếu — bằng 6 biểu đồ cố định, không phải mở từng màn đếm tay.
Màn Việc hôm nay và Tổng quan dự án giữ nguyên, không sửa. Toàn app
nhìn gọn hơn: mọi màn đều có tiêu đề + mô tả 1 dòng, thẻ nào cũng cùng
một nhịp, nút chính nào cũng tím và nằm cùng một chỗ.

## V1.2-1. Màn Dashboard (S7) — màn mới, không sửa S0/S4

- **Vị trí sidebar:** thêm mục **Dashboard** làm mục thứ 2:
  Việc hôm nay → **Dashboard** → Bảng tiến độ → Danh sách việc →
  Dự án → Cài đặt. Sidebar V1.2 có 6 mục (V1 có 5 mục).
- **Màn mở mặc định vẫn là S0 Việc hôm nay** (không đổi). Dashboard
  là màn quản lý xem khi cần tổng quan, không phải màn thợ mở đầu ca.
- **Bố cục màn (đúng 3 vùng: thanh trên + sidebar + vùng chính):**
  1. Thanh trên: tên màn "Dashboard" + 1 nút chính (mục V1.2-7).
  2. Vùng chính, từ trên xuống:
     - Hàng lọc (1 hàng): Dự án · Người làm · Khoảng ngày · nút phụ
       "Xóa bộ lọc" (xem V1.2-3).
     - Dòng trạng thái nhỏ (13px, chữ phụ): "Dữ liệu tính tới HH:MM
       hôm nay · Đã lưu trên máy" (không có thanh trạng thái dưới
       thường trực — thanh dưới chỉ hiện khi đang có tác vụ chạy,
       theo khung chung V1).
     - Lưới 6 thẻ biểu đồ: desktop **2 cột × 3 hàng**, mỗi thẻ cao
       ~260px; thẻ nào cũng có tiêu đề 16px đậm + mô tả 1 dòng
       (trả lời câu hỏi gì) + vùng vẽ biểu đồ.
- **Không sửa S0 và S4.** S0 vẫn là màn việc hôm nay cố định, S4 vẫn
  là tổng quan 1 dự án cố định. Dashboard là màn mới tổng hợp toàn bộ
  dự án, không phải bản nâng cấp của S0/S4.

## V1.2-2. 6 biểu đồ cố định — mỗi biểu đồ trả lời 1 câu hỏi

Thứ tự cố định cho mọi người dùng, không đổi theo vai trò, không
kéo-thả sắp xếp lại (kéo-thả là V2).

| # | Biểu đồ | Câu hỏi trả lời | Loại biểu đồ | Cách tính (dữ liệu đã có trong SQLite, COUNT/SUM, không migration mới) | Bấm vào thì đi đâu |
|---|---|---|---|---|---|
| BĐ1 | Việc mở theo trạng thái | Còn bao nhiêu việc đang mở, ở trạng thái nào? | Cột ngang, xếp giảm dần, kèm số + % | Đếm việc theo trạng thái: Mới · Đang làm · Chờ nghiệm thu · Hoàn thành. **Không tính việc đã Hủy.** Tổng việc mở = Mới + Đang làm + Chờ nghiệm thu | S1 Danh sách việc, đã lọc theo trạng thái vừa bấm |
| BĐ2 | Quá hạn theo người | Ai đang quá tải vì quá hạn? | Cột ngang, xếp giảm dần, cột quá hạn tô đỏ `#EF4444` | Đếm việc còn mở mà hạn xong đã qua (theo ngày UTC như quy ước nhắc việc). Trục đứng là tên người làm, trục ngang là số việc | S1, đã lọc quá hạn + người vừa bấm |
| BĐ3 | Hoàn thành mỗi tuần | Tuần này đội làm xong bao nhiêu, so với các tuần trước? | Cột đứng, 8 tuần gần nhất, tuần hiện tại ở cột cuối bên phải | Đếm việc có CompletedAt rơi vào từng tuần (tuần tính từ thứ Hai). Tuần không có việc hoàn thành thì cột 0 — vẫn hiện cột, không bỏ tuần | S1, đã lọc Hoàn thành + khoảng tuần vừa bấm |
| BĐ4 | Việc chờ nghiệm thu | Việc nào đang chờ duyệt, chờ bao lâu rồi? | Số lớn + danh sách (không phải biểu đồ vẽ) | Số lớn = tổng việc ở trạng thái Chờ nghiệm thu. Dưới là tối đa 5 dòng, xếp theo chờ lâu nhất trước: tiêu đề + dự án + số ngày đang chờ (vàng nếu chờ quá 3 ngày — đã chốt 06/12) | Bấm 1 dòng → S3 Chi tiết việc đó |
| BĐ5 | Tiến độ theo dự án | Dự án nào trễ, dự án nào sắp xong? | Thanh tiến độ ngang từng dự án (cyan `#06B6D4`) + % | Mỗi dự án 1 hàng: % = việc Hoàn thành / tổng việc (không tính việc đã Hủy). Xếp theo % thấp trước (dự án trễ lên đầu). Kèm số việc quá hạn của dự án đó (đỏ, nếu có) | S4 Tổng quan dự án đó |
| BĐ6 | Vật tư báo thiếu | Vật tư nào đang thiếu, thiếu bao nhiêu? | Cột ngang, tối đa 5 hàng, xếp giảm dần | Đếm đề xuất vật tư ở trạng thái Thiếu theo tên vật tư. Dưới biểu đồ 1 dòng tóm tắt: Đề xuất X · Đã duyệt Y · Thiếu Z | S3 Chi tiết việc gắn đề xuất đó (bấm 1 hàng) hoặc S1 đã lọc "thiếu vật tư" |

**Quy tắc vẽ biểu đồ (áp cho cả 6, theo chuẩn đã chốt của công ty):**
- Cột đứng cho xu hướng theo thời gian (BĐ3); cột ngang cho so sánh
  hạng mục / tên dài (BĐ1, BĐ2, BĐ6); thanh tiến độ cho % hoàn thành (BĐ5).
- **Không dùng biểu đồ tròn (pie/donut)** cho BĐ1 — số lượng từng
  trạng thái mới là thứ quản lý cần, tỉ lệ % chỉ là số kèm theo.
- Không 3D, không 2 trục tung, không quá 6 lát nếu có pie ở vòng sau.
- Không hiệu ứng chuyển động nặng, không tự refresh liên tục — dữ liệu
  tính lúc mở màn + lúc đổi bộ lọc, không chạy nền.
- **Thư viện biểu đồ: thiết kế không chốt.** Đội code kiểm tra file
  LICENSE thật của thư viện (LiveCharts / OxyPlot — theo hiểu biết hiện
  tại là MIT, nhưng chưa kiểm chứng) trước khi giao code. Chỉ dùng thư
  viện đã kiểm chứng là MIT/Apache. Nếu không có thư viện nào đạt thì
  vẽ bằng hình khối WPF cơ bản, không thêm thư viện chưa kiểm chứng.

## V1.2-3. Bộ lọc — 1 bộ lọc áp cho cả 6 biểu đồ

- **3 ô lọc, 1 hàng:** (1) Dự án: Tất cả + từng dự án; (2) Người làm:
  Tất cả + từng người; (3) Khoảng ngày: Tuần này / 4 tuần qua /
  8 tuần qua / Tùy chọn (từ ngày–đến ngày). Mặc định khi mở màn:
  Tất cả dự án · Tất cả người · **4 tuần qua**.
- Đổi 1 ô lọc là tải lại cả 6 biểu đồ cùng lúc (tính đồng bộ trên SQLite
  local, không có trạng thái "Đang tải…" riêng — xem ghi chú đầu
  DashboardView.xaml.cs). Không có nút "Áp dụng" riêng — đổi lọc là áp
  dụng ngay.
- Nút phụ **"Xóa bộ lọc"**: về lại mặc định (Tất cả · Tất cả ·
  4 tuần qua).
- Lọc theo dự án thì BĐ5 chỉ còn hàng của dự án đó; lọc theo người thì
  BĐ2 chỉ còn hàng của người đó; BĐ3 theo khoảng ngày đã chọn.
- **Quyền xem:** dashboard tuân theo quyền tối thiểu V1 — người dùng
  chỉ thấy số liệu trong phạm vi quyền của mình (việc/dự án mình tham
  gia); Admin (Quản lý) thấy toàn bộ. Không thêm mã quyền mới.

## V1.2-4. Tương tác — bấm biểu đồ để xem chi tiết, không bấm để sửa

- Bấm 1 cột / 1 hàng / 1 dòng trong biểu đồ → sang màn chi tiết đã
  lọc sẵn (bảng V1.2-2, cột cuối). Đó là đường duy nhất từ dashboard
  xuống dữ liệu gốc.
- **Không sửa trực tiếp trên dashboard:** không đổi trạng thái, không
  tick checklist, không sửa hạn ngay trên biểu đồ. Muốn sửa thì sang
  S3/S5 như bình thường.
- Không có nút "Làm mới" riêng — dữ liệu tính lại lúc mở màn và lúc
  đổi bộ lọc là đủ (app offline-first, không có dữ liệu mới từ server
  để làm mới).

## V1.2-5. Trạng thái — trống, lọc ra 0, lỗi, và số kiểm chứng theo đợt mẫu V1.1

- **DB trống (chưa có việc nào):** cả 6 thẻ đều hiện 1 câu "Chưa có
  việc nào để thống kê." Toàn màn hiện thêm 1 nút duy nhất
  "+ Tạo việc đầu tiên" (→ S5). Không hiện số 0 lạnh lẽo như thể đó
  là dữ liệu, không vẽ biểu đồ rỗng.
- **Lọc ra 0 kết quả:** thẻ bị ảnh hưởng hiện "Không có dữ liệu theo
  bộ lọc hiện tại." + dùng nút "Xóa bộ lọc" ở hàng lọc (không lặp nút
  trong từng thẻ).
- **Lỗi tải:** giữ tiêu đề thẻ, hiện "Không tải được dữ liệu — Thử lại"
  + nút "Thử lại" trong thẻ đó. Không bao giờ hiện lỗi lặng lẽ thành
  "không có dữ liệu".
- **Dữ liệu mẫu V1.1 được tính vào dashboard** (vì đang test) — banner
  toàn app (V1.1-7) đã nhắc "Đang hiển thị dữ liệu mẫu". Lọc theo dự
  án mẫu / Tất cả đều tính mẫu; muốn loại mẫu thì lọc đúng dự án thật.
- **Số kiểm chứng theo đợt mẫu V1.1** (18 dòng gốc: 2 dự án + 12 việc
  + 4 vật tư; trạng thái Mới 2 · Đang làm 4 · Chờ nghiệm thu 2 ·
  Hoàn thành 3 · Hủy 1 — theo bản đính chính 04/12):
  - BĐ1: Mới 2 · Đang làm 4 · Chờ nghiệm thu 2 · Hoàn thành 3
    (Hủy 1 không tính). Việc mở = 8.
  - BĐ2: quá hạn 2, cả 2 đều của Quản lý (đợt mẫu chỉ dùng tài khoản
    Quản lý) → biểu đồ chỉ có 1 hàng. Đây là đúng, không phải lỗi.
  - BĐ3: tổng hoàn thành = 3. Phân bổ theo tuần lấy từ CompletedAt
    thật trong DB mẫu — đội đặc tả đối chiếu khi làm, **không ghi số
    tuần trong bản này** (thiết kế V1.1 không chốt ngày CompletedAt).
  - BĐ4: chờ nghiệm thu 2 (1 việc chờ mới + 1 việc từng bị trả lại
    rồi gửi lại).
  - BĐ5: % từng dự án = việc Hoàn thành / tổng việc (không tính Hủy)
    của dự án đó. Phân bổ 12 việc mẫu qua 2 dự án không ghi trong
    thiết kế V1.1 — đội đặc tả đối chiếu từ DB mẫu thật, không bịa số
    trong bản này.
  - BĐ6: báo thiếu 1 (gạch men 60×60). Tóm tắt: Đề xuất 2 · Đã duyệt 1
    · Thiếu 1.
- **Bản in (V1.2-7) có dòng mẫu** thì in thêm dòng
  "BẢN MẪU — KHÔNG CÓ GIÁ TRỊ THẬT" ở đầu trang.

## V1.2-6. Dashboard trên Web điện thoại (thợ / quản lý xem trên điện thoại)

- **Cùng 6 biểu đồ, cùng thứ tự, cùng bộ lọc — không cắt tính năng.**
  Chỉ đổi bố cục: 1 cột duy nhất, 6 thẻ xếp dọc, thẻ nào cũng rộng
  toàn màn hình.
- Hàng lọc thu thành **1 nút "Lọc"** mở drawer (chọn xong drawer tự
  đóng, áp dụng ngay). Không nhét 3 ô lọc + nút xóa vào 1 hàng hẹp.
- BĐ2/BĐ6 (cột ngang) giữ nguyên dạng cột ngang — tên người/vật tư
  vẫn đọc được vì mỗi hàng đủ cao (tối thiểu 48px/hàng).
- Thợ xem dashboard trong phạm vi quyền của mình (mục V1.2-3); nút
  "Xuất báo cáo" trên Web chỉ tải file PDF về máy, không mở cửa sổ in
  của trình duyệt (ghi rõ giới hạn này, không giả vờ có).

## V1.2-7. Nút chính của màn Dashboard — Xuất báo cáo (in/PDF)

- **Nút chính duy nhất: "Xuất báo cáo (in/PDF)"** (tím `#7C3AED`,
  cao 48px, góc phải thanh trên — theo đúng quy tắc nút chính V1).
- Bấm vào xuất 1 bản tóm tắt dashboard theo đúng bộ lọc đang chọn:
  tiêu đề + ngày xuất + bộ lọc đang áp + 6 biểu đồ (hình + bảng số
  liệu dưới mỗi biểu đồ) + dòng trạng thái dữ liệu mẫu (nếu có).
- Bản in: chữ đen trên nền trắng, cỡ chữ ≥ 14px, mỗi biểu đồ in kèm
  bảng số để đọc được cả khi in đen trắng (không chỉ dựa vào màu).
- Trong lúc xuất: thanh trạng thái dưới hiện "Đang xuất báo cáo… %"
  + nút Hủy. Không khóa toàn app.

## V1.2-8. Gói polish giao diện tổng thể — 8 điểm, mỗi điểm nhìn thấy được

Polish áp cho cả 8 màn S0–S7. Chỉ sửa nhất quán trực quan — **không
đổi chức năng, không đổi bố cục, không đổi thứ tự luồng** của màn nào.

| # | Điểm polish | Người dùng thấy gì khác |
|---|---|---|
| P-1 | Tiêu đề + mô tả 1 dòng mọi màn | Mở màn nào cũng thấy ngay màn này để làm gì (VD Dashboard: "Tổng quan tiến độ toàn bộ dự án — xem rồi bấm biểu đồ để xuống chi tiết."). Trước đây chỉ có tên màn, không có mô tả |
| P-2 | Nhịp thẻ thống nhất | Mọi thẻ cùng bo góc 8px, lề trong 16px, khoảng cách giữa các thẻ 16px, viền `#2A2F3F`. Rà soát S0–S6, sửa mọi thẻ lệch nhịp |
| P-3 | Thẻ Kanban đồng nhất | Thumbnail luôn 160×90px; chip trạng thái luôn ở góc phải hàng tiêu đề; cờ quá hạn luôn đứng ngay sau ngày hạn. Không còn thẻ có, thẻ không |
| P-4 | Rà soát nút chính | Mọi màn đúng 1 nút chính tím, luôn ở góc phải thanh trên. Sửa mọi chỗ dùng cyan làm nút chính (nếu còn sót) |
| P-5 | Focus nhìn thấy được | Tab bàn phím tới đâu thì viền tím 2px hiện tới đó, trên mọi nút/ô nhập/thẻ bấm được. Thứ tự tab = thứ tự nhìn thấy |
| P-6 | Số + ngày giờ thống nhất | Số lượng không có thập phân; % không có thập phân; ngày giờ cùng 1 dạng dd/MM/yyyy, giờ HH:MM. Không còn màn ghi "12.0 việc", màn ghi "12 việc" |
| P-7 | Trạng thái trống/lỗi thống nhất | Mọi màn theo đúng mẫu V1 §5: trống = 1 câu + 1 nút; lỗi = giữ tiêu đề + câu lỗi + nút "Thử lại". Rà soát các màn V1 còn thiếu |
| P-8 | Web điện thoại gọn lại | Dashboard xếp 1 cột (V1.2-6); các màn V1 giữ nguyên bố cục 1 cột, nút chính dính đáy 56px. Không còn màn nào bóp 3 vùng vào màn hẹp |

## V1.2-9. Những gì Gemini tổng hợp sai — đã sửa trong bản này

1. **Gemini gọi Dashboard là "S5". SAI.** S5 đã là Tạo/sửa việc.
   Dashboard là màn mới **S7** (mục V1.2-1).
2. **Gemini nói nút chính "Xuất báo cáo PDF (Màu Cyan)". SAI quy tắc
   màu.** Nút chính duy nhất là tím `#7C3AED`; cyan chỉ cho tiến độ /
   trạng thái (mục V1.2-7).
3. **Gemini dùng biểu đồ tròn (pie/donut) cho BĐ1. ĐỔI thành cột
   ngang.** Số lượng từng trạng thái mới là thứ quản lý cần; % chỉ là
   số kèm theo (mục V1.2-2).
4. **Gemini nói BĐ3 là đường "mỗi ngày trong tuần gần nhất". SAI với
   "Nghiên cứu lại" §2.** BĐ3 là **hoàn thành mỗi tuần, 8 tuần gần
   nhất, cột đứng** (mục V1.2-2).
5. **Gemini nói drill-down sang "Danh sách việc (S2)". SAI số màn.**
   Danh sách việc là **S1**; S2 là Kanban (mục V1.2-2).
6. **Gemini nói mô tả màn "màu xám Cyan", padding thẻ 20px, bo góc
   12px, viền `#1E222D`, focus viền Cyan. SAI 5 chỗ.** Đúng là: mô tả
   màu chữ phụ `#C6CBD8`; lề trong thẻ 16px; bo góc 8px; viền
   `#2A2F3F` (`#1E222D` là màu mặt thẻ, không phải viền); focus viền
   tím 2px (mục V1.2-8).
7. **Gemini thêm "thanh trạng thái + phím tắt" làm vùng thứ 3 của màn.
   SAI khung chung.** Dashboard đúng 3 vùng như mọi màn; dòng "Dữ liệu
   tính tới HH:MM" là 1 dòng chữ phụ trong vùng chính, không phải vùng
   riêng (mục V1.2-1).
8. **Gemini nói Web "không cho lọc sâu như Desktop" và đổi thứ tự biểu
   đồ cho thợ. SAI.** Web có đủ 6 biểu đồ, đủ bộ lọc, cùng thứ tự —
   chỉ đổi bố cục thành 1 cột (mục V1.2-6).
9. **Gemini nói BĐ4 "VD: 12 việc". SỐ BỊA.** Số thật theo đợt mẫu V1.1
   là chờ nghiệm thu **2** (mục V1.2-5). Không dùng số ví dụ trong bản
   này.

## V1.2-10. KHÔNG làm ở V1.2 — chốt cứng

- Không kéo-thả widget / tự sắp xếp biểu đồ (V2).
- Không thêm biểu đồ tài chính, dòng tiền, tồn kho, báo giá/hợp đồng.
  Dashboard chỉ thống kê đúng 10 mục V1 + dữ liệu mẫu V1.1.
- Không migration mới (dữ liệu đã có trong SQLite, chỉ COUNT/SUM).
- Không thêm mã quyền mới, không đổi quyền tối thiểu V1.
- Không sửa chức năng hay bố cục của S0/S4 (dashboard là màn mới).
- Không hiệu ứng chuyển động nặng, không tự refresh liên tục, không
  tải thêm dữ liệu nền lớn — WPF vẫn chạy tốt trên máy Trần (Intel UHD,
  12 GB RAM).
- Không thư viện biểu đồ chưa kiểm chứng LICENSE (mục V1.2-2). Không
  thư viện AGPL/GPL.
- Không đổi bảng màu, font, hay quy tắc 1 màn 1 nhiệm vụ / tối đa
  3 vùng / tối đa 1 nút chính.

## V1.2-11. Đã chốt với Giám đốc — 06/12/2026 (tự duyệt, không chờ Chủ tịch)

Cả 5 điểm chốt theo đúng đề xuất của đội:

1. **Khoảng ngày mặc định khi mở Dashboard: 4 tuần qua**
   (mục V1.2-3).
2. **Cửa sổ BĐ3: 8 tuần gần nhất** (mục V1.2-2).
3. **Ngưỡng "chờ nghiệm thu quá lâu" (BĐ4 tô vàng): 3 ngày**
   (mục V1.2-2).
4. **Xuất báo cáo: biểu đồ in kèm bảng số liệu** (mục V1.2-7).
5. **Thư viện biểu đồ: giữ chốt chặn kiểm tra LICENSE thật** của
   LiveCharts / OxyPlot trước khi giao code — không dùng thư viện chưa
   kiểm chứng (mục V1.2-2).

---

# PHẦN BỔ SUNG — THIẾT KẾ V1.3: KHO PHA 1 (DANH MỤC + NHẬP/XUẤT + TỒN TỰ ĐỘNG)

> **Ngày:** 07/12/2026. **Đội:** Thiết kế UI (đội Gemini AI).
> **Căn cứ:** `NGHIEN-CUU-LIEN-TUC.md` — Đợt 4 (06/12) §2 + "Nghiên cứu
> lại" 04/12 §3 (đã cập nhật 06/12): kho làm trong Task Tracker Pro —
> V1.3 pha 1 (danh mục vật tư, phiếu nhập/xuất gắn việc, tồn tự động,
> cảnh báo 2 mức, import Excel danh mục), V2.1 pha 2 (chuyển kho, kiểm
> kê, nhà cung cấp + PO, mã vạch). P3 hết hiệu lực (lệnh Chủ tịch 06/12).
> **Lệnh giao:** giao ngay tối 07/12, không chờ 1.2.2 test máy thật
> (quy tắc Chủ tịch chốt 06/12: giao việc tiếp theo ngay khi một vòng
> xong, đội không đứng yên chờ).
> **Phạm vi V1.3:** chỉ kho pha 1 — 1 kho xưởng duy nhất, 1 phiếu =
> 1 vật tư. Không làm pha 2 (chuyển kho, kiểm kê, nhà cung cấp + PO,
> mã vạch, giá trị tồn kho).
>
> **Tổng hợp bằng Gemini:** 1 lệnh `gemini.py generate --team design
> --model gemini-3-flash-preview` ngày 07/12/2026. Gemini chỉ tổng hợp
> dàn ý — bản này đã kiểm tra lại từng điểm với đặc tả Đợt 4 §2 và
> thiết kế V1/V1.1/V1.2, sửa các điểm Gemini nói sai (ghi rõ ở mục
> V1.3-9).

## V1.3-0. Tóm tắt — người dùng thấy gì khác

Quản lý mở app, bấm **Kho** là thấy ngay vật tư nào còn, vật tư nào
sắp hết, vật tư nào đã hết — không còn phải hỏi thợ hay lật sổ tay.
Mua hàng về thì tạo phiếu nhập 30 giây; thợ cần vật tư thì tạo phiếu
xuất gắn đúng việc đang làm, app tự trừ tồn và chặn xuất quá tồn.
Thợ báo thiếu vật tư thì app kiểm tra kho ngay: còn hàng thì gợi ý
xuất kho, hết hàng thì đưa vào danh sách cần mua. Màn Việc hôm nay,
Dashboard và các màn V1/V1.2 giữ nguyên, không sửa — chỉ thêm 3 màn
kho mới (S8/S9/S10) và 1 nút "Kiểm tra kho" trong khối Vật tư ở S3.

## V1.3-1. Màn hình mới + vị trí trong sidebar

- **3 màn mới:**
  - **S8 Kho** — xem tồn kho + danh mục vật tư (màn chính của module).
  - **S9 Phiếu kho** — danh sách phiếu nhập/xuất đã tạo.
  - **S10 Tạo phiếu kho** — form tạo 1 phiếu nhập hoặc 1 phiếu xuất.
- **Vị trí sidebar:** thêm **Kho** (S8) và **Phiếu kho** (S9) sau mục
  Dự án, trước mục Cài đặt. Sidebar V1.3 có 8 mục:
  Việc hôm nay → Dashboard → Bảng tiến độ → Danh sách việc →
  Dự án → **Kho → Phiếu kho** → Cài đặt. Cài đặt vẫn là mục cuối cùng.
- **S10 không có trong sidebar** (như S5 Tạo/sửa việc): chỉ vào được
  từ nút "+ Nhập kho" / "Xuất kho" ở S8, nút "+ Tạo phiếu" ở S9, hoặc
  nút "Xuất kho" trong luồng xử lý báo thiếu (mục V1.3-6).
- **Màn mở mặc định vẫn là S0 Việc hôm nay** (không đổi). Kho là màn
  quản lý xem khi cần, không phải màn thợ mở đầu ca.

## V1.3-2. S8 Kho — bảng tồn kho + danh mục vật tư

- **Bố cục màn (đúng 3 vùng: thanh trên + sidebar + vùng chính):**
  1. Thanh trên: tên màn "Kho" + 1 nút chính (xem dưới).
  2. Vùng chính, từ trên xuống:
     - Dòng tóm tắt (1 dòng, chữ phụ 14px): "N vật tư · M tồn thấp ·
       K nguy cấp/hết hàng" (M, K = số thật, tính từ bảng).
     - Hàng lọc (1 hàng): ô tìm theo mã/tên · nhóm (Tất cả + Gỗ /
       Phụ kiện / Sơn / Keo / Điện nước / Khác) · trạng thái
       (Tất cả / Tồn thấp / Nguy cấp / Hết hàng) · nút phụ "Xóa bộ lọc".
     - Bảng vật tư, 1 dòng = 1 vật tư: **Mã · Tên · Nhóm · Đơn vị ·
       Tồn hiện tại · Trạng thái**. Sắp xếp mặc định: Nguy cấp/Hết hàng
       trước, rồi Tồn thấp, rồi đủ; trong cùng 1 nhóm xếp tên A–Z.
     - Nhóm **"Cần mua"** (xem mục V1.3-6): 1 khối thu gọn dưới bảng,
       liệt kê vật tư đang có báo thiếu mà tồn = 0 (tên + số lượng thiếu
       + việc đang chờ). Không có vật tư nào cần mua thì khối này ẩn.
- **Nút chính duy nhất: "+ Nhập kho"** (tím `#7C3AED`, cao 48px, góc
  phải thanh trên — theo đúng quy tắc nút chính V1) → S10 với loại
  phiếu mặc định là Nhập. Nút phụ trong vùng chính: "Xuất kho"
  (→ S10 loại Xuất), "Thêm vật tư" (mở hộp thêm vật tư, mục V1.3-5),
  "Import Excel" (mở luồng import, mục V1.3-7).
- **Bấm 1 dòng vật tư → hộp chi tiết** (không phải màn mới): tên/mã/
  nhóm/đơn vị + **Tồn hiện tại = Tồn đầu + Đã nhập − Đã xuất** (hiện đủ
  3 con số) + mức cảnh báo / mức nguy cấp + 5 phiếu gần nhất của vật tư
  này + nút "Nhập kho" / "Xuất kho" (mở S10 đã chọn sẵn vật tư đó).
  Số lượng hiện tối đa 2 chữ số thập phân, bỏ số 0 thừa (VD "20,5 m²",
  không ghi "20,50 m²"). Đơn vị luôn đi kèm số lượng.
- **Trạng thái trống:** chưa có vật tư nào → 1 câu "Chưa có vật tư nào
  trong kho." + 2 nút: "Thêm vật tư" và "Import Excel". Lọc ra 0 kết
  quả → "Không có vật tư theo bộ lọc hiện tại." + nút "Xóa bộ lọc".

## V1.3-3. S9 Phiếu kho — danh sách phiếu nhập/xuất

- **Bố cục màn:** thanh trên ("Phiếu kho" + nút chính) + vùng chính:
  hàng lọc + bảng phiếu.
- **Nút chính duy nhất: "+ Tạo phiếu"** (tím, cao 48px) → S10.
- **Bảng phiếu, 1 dòng = 1 phiếu:** **Mã phiếu · Loại (Nhập/Xuất) ·
  Ngày · Vật tư · Số lượng · Việc (phiếu xuất) / Nhà cung cấp (phiếu
  nhập) · Người tạo · Ghi chú**. Sắp xếp mặc định: mới nhất trước.
- **Hàng lọc:** loại (Tất cả / Nhập / Xuất) · vật tư · việc · khoảng
  ngày (Tuần này / 4 tuần qua / Tất cả). Ô tìm theo mã phiếu.
- **Bấm 1 dòng phiếu → hộp chi tiết phiếu** (không sửa được): toàn bộ
  trường đã nhập + tồn của vật tư đó ngay sau khi phiếu này được lưu
  (để đối chiếu). **Phiếu đã lưu không sửa, không xóa trong pha 1.**
  Nhập sai thì tạo phiếu điều chỉnh ngược (xuất bù nếu nhập thừa,
  nhập bù nếu xuất thừa) kèm ghi chú rõ lý do.
- **Trạng thái trống:** "Chưa có phiếu nào." + nút "+ Tạo phiếu".

## V1.3-4. S10 Tạo phiếu kho — form tạo 1 phiếu nhập hoặc 1 phiếu xuất

- **Bố cục màn:** form 1 cột, tối đa 8 trường, nhãn trên — ô nhập
  dưới. Đầu form là chọn loại phiếu: **Nhập kho / Xuất kho** (2 nút
  chọn, mặc định theo nút đã bấm để vào; đổi loại thì form đổi trường
  theo, dữ liệu đã nhập ở trường chung được giữ lại).
- **Trường chung (cả 2 loại):** Vật tư (chọn từ danh mục, ô tìm theo
  mã/tên; bên cạnh hiện tồn hiện tại của vật tư đó) · Số lượng
  (số, tối đa 2 thập phân, bắt buộc > 0) · Ngày (mặc định hôm nay,
  sửa được) · Ghi chú (không bắt buộc).
- **Riêng phiếu nhập (NK):** Nhà cung cấp (gõ text, không bắt buộc) ·
  Đơn giá nhập (VND, số nguyên, không bắt buộc — chỉ để sau này tính
  giá trị tồn ở pha 2; pha 1 không hiện giá trị tồn ở đâu).
- **Riêng phiếu xuất (XK):** Việc thi công (chọn từ danh sách việc
  **chưa hoàn thành, chưa hủy** của các dự án — bắt buộc) · Người nhận
  (chọn tài khoản, mặc định người đang đăng nhập — bắt buộc).
- **Mã phiếu tự sinh, không cho sửa:** nhập `NK-000001`, xuất
  `XK-000001`, tăng dần theo từng loại (theo mẫu mã việc `TT-000001`).
- **Kiểm tra trước khi lưu (báo lỗi đỏ đúng lỗi, không lưu mù):**
  - Chưa chọn vật tư / số lượng ≤ 0 / phiếu xuất chưa chọn việc →
    báo đúng trường, không lưu.
  - **Phiếu xuất vượt tồn thì CHẶN:** số lượng xuất > tồn hiện tại →
    báo "Tồn chỉ còn X [đơn vị], không xuất được Y." + nút lưu mờ đi.
    Không cho lưu phiếu âm tồn dưới mọi hình thức.
- **Nút chính duy nhất: "Lưu phiếu"** (tím, cao 48px, cuối form).
  Lưu xong: tồn cập nhật ngay, hiện tóm tắt 1 dòng ("Đã nhập 20 m²
  gạch men — tồn mới 35 m²") + nút "Xem kho" (→ S8) / "Tạo phiếu khác"
  (ở lại S10, form trống). Không khóa toàn app trong lúc lưu.
- **Chỗ dành cho pha 2 (không hiện trên giao diện pha 1):** dữ liệu
  phiếu có sẵn trường mã PO / mã báo giá để trống — không sửa cấu trúc
  khi lên V2. Không hiện trường này trên form pha 1, không cho nhập.

## V1.3-5. Danh mục vật tư — thêm/sửa/xóa + 2 mức cảnh báo

- **1 vật tư gồm:** Mã (bắt buộc, duy nhất, VD `GACH-6060`) · Tên
  (bắt buộc) · Đơn vị (bắt buộc: m², tấm, lít, kg, cái…) · Nhóm
  (Gỗ / Phụ kiện / Sơn / Keo / Điện nước / Khác) · Tồn đầu (mặc định 0,
  chỉ nhập lúc tạo mới — sau đó tồn chỉ thay đổi bằng phiếu) ·
  Mức cảnh báo (Tồn thấp) · Mức nguy cấp (VD tồn đầu 100, cảnh báo 20,
  nguy cấp 5). Mức = 0 nghĩa là không đặt mức đó (không cảnh báo theo
  mức đó).
- **Thêm vật tư:** hộp thoại trên S8 (không phải màn mới): 7 trường
  trên, nút chính "Lưu vật tư" (tím). Mã trùng với vật tư đã có → báo
  "Mã này đã có (tên vật tư đó)." + không lưu.
- **Sửa vật tư:** hộp thoại giống hộp thêm (mở từ hộp chi tiết vật tư,
  nút "Sửa"). Được sửa tên/nhóm/đơn vị/2 mức. **Không sửa được mã và
  tồn đầu** sau khi đã có phiếu (mã là khóa liên kết, tồn đầu đã chốt
  lúc tạo).
- **Xóa vật tư:** chỉ xóa được khi vật tư **chưa có phiếu nào và chưa
  có đề xuất/báo thiếu nào** gắn vào. Đã dùng rồi thì nút xóa ẩn, thay
  bằng câu "Đã có phiếu/báo thiếu gắn vào — không xóa được." Không tự
  xóa dữ liệu liên quan.
- **Quy tắc 2 mức cảnh báo (tính theo tồn hiện tại, chỉ mức > 0 mới
  tính):**
  - Tồn = 0 → **"Hết hàng"** (chip đỏ `#EF4444`).
  - 0 < Tồn ≤ mức nguy cấp → **"Nguy cấp"** (chip đỏ `#EF4444`).
  - Mức nguy cấp < Tồn ≤ mức cảnh báo → **"Tồn thấp"** (chip vàng
    `#F59E0B`).
  - Tồn > mức cảnh báo (hoặc không đặt mức nào) → đủ, **không gắn chip**
    (chỉ hiện số tồn — cảnh báo mới cần nổi bật, đủ thì không cần chip).
  - Form thêm/sửa chặn lưu khi mức cảnh báo ≤ mức nguy cấp (cả 2 đều
    > 0): báo "Mức cảnh báo phải lớn hơn mức nguy cấp."
- **Nhóm vật tư hiện bằng chữ** (VD chip chữ "Gỗ"), không dùng icon
  riêng cho từng nhóm (không cần bộ icon).

## V1.3-6. Nối "báo thiếu vật tư" (V1) sang kho — kiểm tra tồn ngay

- **Luồng hiện tại (V1, giữ nguyên):** thợ bấm "Báo thiếu vật tư"
  trong khối Vật tư ở S3 → form nhỏ (tên vật tư + số lượng) → tạo đề
  xuất vật tư trạng thái Thiếu. **Không sửa kho từ S3** (quy tắc V1
  giữ nguyên — S3 chỉ tạo đề xuất, không tạo phiếu).
- **Thêm 1 nút trong khối Vật tư ở S3:** mỗi dòng đề xuất ở trạng thái
  Thiếu có thêm nút phụ **"Kiểm tra kho"** → sang S8 đã lọc đúng vật tư
  đó (tìm theo tên; nếu tên chưa có trong danh mục thì S8 hiện "Chưa có
  vật tư này trong kho." + nút "Thêm vật tư").
- **Kết quả kiểm tra tồn (hiện trong hộp chi tiết vật tư ở S8, 1 dòng
  rõ ràng):**
  - Còn hàng (tồn > 0) → "Kho còn X [đơn vị] — bấm Xuất kho để xuất
    cho việc này." + nút "Xuất kho" (→ S10 loại Xuất, đã chọn sẵn vật
    tư + việc từ đề xuất báo thiếu).
  - Hết hàng (tồn = 0 hoặc chưa có trong danh mục) → "Kho đã hết —
    giữ nguyên báo thiếu, đã đưa vào danh sách Cần mua." Đề xuất báo
    thiếu giữ nguyên trạng thái Thiếu, không tự đổi.
- **Danh sách "Cần mua" (khối thu gọn dưới bảng S8, mục V1.3-2):**
  vật tư đang có đề xuất Thiếu mà tổng cần > tồn — mỗi dòng: tên vật tư +
  số còn thiếu (= tổng cần − tồn) + việc đang chờ (tối đa 3 việc, còn lại ghi
  "+N việc nữa"). Đây là danh sách để quản lý đi mua hàng, không phải
  phiếu mua (PO là pha 2). Đổi ở V2 (quyết Giám đốc 08/12): theo V2-4, Cần mua hiện cả thiếu một phần với số còn thiếu = tổng cần − tồn; chỉ loại khi tồn ≥ tổng cần.
- **Thay đổi ở Dashboard (V1.2):** BĐ6 "Vật tư báo thiếu" đổi đích
  drill-down: bấm 1 hàng vật tư → **S8 Kho đã lọc vật tư đó** (trước
  đây → S3). Đường sang S3 vẫn còn: bấm tên việc trong dòng tóm tắt
  của BĐ6 → S3 như cũ.
- **Quyền:** chỉ Quản lý/Admin (quản lý/giám sát) mới nhập/xuất, sửa
  danh mục, import Excel. Thợ chỉ xem tồn + báo thiếu (theo quyền tối
  thiểu V1). Nút nhập/xuất/thêm/import không hiện với tài khoản thợ
  (không hiện rồi báo "không có quyền" — ẩn luôn).

## V1.3-7. Import Excel danh mục vật tư — nhập 1 lần lúc bắt đầu dùng kho

- **Vị trí:** nút phụ "Import Excel" trên S8 (chỉ Quản lý/Admin thấy).
- **Luồng 4 bước trong 1 hộp thoại (không phải màn mới):**
  1. **Chọn file:** bấm "Chọn file .xlsx" (tối đa **2.000 dòng/lần** —
     đủ cho xưởng nhỏ, tránh treo máy yếu; file quá 2.000 dòng thì báo
     "File quá 2.000 dòng — chia nhỏ file rồi import từng phần." và
     dừng). Bên cạnh là link "Tải file mẫu" (file .xlsx mẫu do app tạo:
     đúng 7 cột Mã | Tên | Đơn vị | Nhóm | Tồn đầu | Mức cảnh báo |
     Mức nguy cấp).
  2. **Xem trước:** bảng 10 dòng đầu hợp lệ + **toàn bộ dòng lỗi**
     (mỗi dòng lỗi ghi rõ lý do: mã trống, mã trùng trong file, mã đã
     có trong kho, số âm, đơn vị trống). Dòng lỗi tô đỏ, không import
     được.
  3. **Xác nhận:** nút chính "Nhập N dòng hợp lệ" (N = số dòng hợp lệ,
     ghi đúng số — VD "Nhập 48 dòng hợp lệ, bỏ qua 2 dòng lỗi"). Dòng
     lỗi bị bỏ qua, không chặn cả đợt import.
  4. **Kết quả:** tóm tắt "Đã nhập N vật tư · Bỏ qua M dòng lỗi" +
     danh sách M dòng lỗi (mã + lý do) để sửa file rồi import lại phần
     lỗi. Nút "Xem kho" (→ S8, bảng đã có vật tư mới).
- **Quy tắc cột:** bắt buộc Mã + Tên + Đơn vị; Nhóm trống → "Khác";
  Tồn đầu trống → 0; mức cảnh báo/nguy cấp trống → 0 (không cảnh báo).
  Mã trùng với vật tư đã có trong kho → bỏ qua dòng đó (không ghi đè
  danh mục hiện có), ghi lý do "Mã đã có trong kho".
- **Import không tự tạo phiếu nhập:** Tồn đầu từ file chỉ là số mở đầu
  của vật tư, không sinh phiếu NK. Phiếu NK chỉ sinh khi quản lý tạo
  phiếu nhập thật (mục V1.3-4).

## V1.3-8. Kho trên Web điện thoại (thợ / quản lý xem trên điện thoại)

- **Cùng dữ liệu, chỉ xem:** S8/S9 trên Web hiện cùng bảng tồn + danh
  sách phiếu, 1 cột dọc, thẻ nào cũng rộng toàn màn hình. Thợ xem được
  tồn của vật tư ("vật tư này còn hay hết") trước khi báo thiếu.
- **Không có trên Web:** tạo phiếu nhập/xuất (S10), thêm/sửa/xóa vật
  tư, import Excel — các nút này không hiện trên Web. Tạo phiếu chỉ
  làm trên **desktop WPF** (quản lý làm trên máy tính, như tạo mẫu V1.1).
- **Báo thiếu trên Web giữ nguyên luồng V1** (form nhỏ trong S3) + thêm
  1 dòng kết quả kiểm tra tồn ngay sau khi gửi: "Kho còn X — quản lý
  sẽ xuất kho cho việc này." hoặc "Kho đã hết — đã đưa vào danh sách
  Cần mua." (không bắt thợ đi gặp quản lý ngoài app).

## V1.3-9. Những gì Gemini tổng hợp sai — đã sửa trong bản này

1. **Gemini đặt mục "Kho xưởng" dưới Dashboard trong sidebar. SAI thứ
   tự.** Kho nằm sau Dự án, trước Cài đặt (mục V1.3-1) — Cài đặt vẫn là
   mục cuối cùng.
2. **Gemini chia S8 thành 3 vùng Trên/Giữa/Phải (thẻ chi tiết thường
   trực bên phải). SAI khung chung.** S8 đúng 3 vùng như mọi màn; chi
   tiết vật tư là hộp thoại mở khi bấm 1 dòng, không phải cột thường
   trực (mục V1.3-2).
3. **Gemini gộp lịch sử phiếu + form tạo phiếu vào 1 màn S9 có tab
   Nhập/Xuất. SAI "1 màn 1 nhiệm vụ".** S9 chỉ là danh sách phiếu;
   form tạo phiếu là màn riêng S10 (mục V1.3-3, V1.3-4).
4. **Gemini thêm màn S10 "Xử lý báo thiếu" riêng. THỪA.** Xử lý báo
   thiếu làm trong luồng S3 → S8 → S10 đã có (mục V1.3-6); không thêm
   màn xử lý riêng. S10 là form tạo phiếu kho.
5. **Gemini nói nút chính S10 "Hoàn tất xử lý (Màu Cyan)". SAI quy tắc
   màu.** Nút chính duy nhất là tím `#7C3AED`; cyan chỉ cho tiến độ /
   trạng thái (mục V1.3-4).
6. **Gemini gắn chip cyan "Bình thường" cho vật tư đủ tồn. SAI.**
   Vật tư đủ tồn không gắn chip — chỉ cảnh báo mới gắn chip vàng/đỏ
   (mục V1.3-5).
7. **Gemini nói import Excel "chỉ lưu khi 0 còn lỗi". SAI.** Import
   dòng hợp lệ, bỏ qua dòng lỗi, báo rõ số dòng bỏ qua (mục V1.3-7) —
   1 dòng lỗi không được chặn cả đợt import.
8. **Gemini nói thợ báo thiếu trên Web thì hiện "vui lòng gặp Quản lý
   để nhận". SAI luồng.** Kết quả kiểm tra tồn hiện ngay trong app
   (mục V1.3-8); không bắt thợ đi gặp quản lý ngoài app.
9. **Gemini nói "chờ ý kiến để hoàn thiện bộ Icon cho các nhóm vật tư".
   KHÔNG CẦN.** Nhóm vật tư hiện bằng chữ (mục V1.3-5); không làm bộ
   icon.

## V1.3-10. KHÔNG làm ở V1.3 — chốt cứng

- Không chuyển kho (xưởng ↔ công trường) — pha 2 (V2.1).
- Không kiểm kê / điều chỉnh chênh lệch — pha 2 (V2.1).
- Không nhà cung cấp + PO (đặt mua) — pha 2 (V2.1). Phiếu nhập chỉ ghi
  tên nhà cung cấp dạng text, không có danh mục nhà cung cấp.
- Không mã vạch / QR — pha 2 (V2.1).
- Không giá trị tồn kho (tiền) — pha 2 (V2.1). Đơn giá nhập ở pha 1
  chỉ lưu để dùng sau, không hiện tổng giá trị ở đâu.
- Không nhiều kho — pha 1 chỉ 1 kho xưởng duy nhất.
- Không phiếu nhiều vật tư — pha 1: 1 phiếu = 1 vật tư.
- Không sửa/xóa phiếu đã lưu — pha 1 chỉ điều chỉnh bằng phiếu ngược
  (mục V1.3-3).
- Không đổi hành vi V1 của khối Vật tư ở S3 (chỉ thêm nút "Kiểm tra
  kho"), không đổi BĐ1–BĐ5 của Dashboard (chỉ đổi đích drill-down của
  BĐ6), không đổi quyền tối thiểu V1.
- Không thêm thư viện mới chỉ vì kho (import Excel dùng thư viện đã có
  trong app hoặc thư viện đã kiểm chứng LICENSE — đội code kiểm tra
  trước khi giao code).

## V1.3-11. Câu hỏi cho Giám đốc (đội thiết kế không tự quyết)

1. **Giới hạn import Excel 2.000 dòng/lần** (mục V1.3-7) có duyệt
   không, hay muốn 1.000 / 5.000? Đề xuất: giữ 2.000.
2. **Chặn xuất quá tồn** (mục V1.3-4) có duyệt làm quy tắc cứng không?
   Đề xuất: chặn (không cho lưu phiếu âm tồn).
3. **Quyền tạo phiếu nhập/xuất:** chỉ Quản lý/Admin như bản này, hay mở
   thêm cho giám sát công trường? Đề xuất: chỉ Quản lý/Admin ở pha 1.
4. **Dữ liệu mẫu V1.1 không có danh mục kho** — kho bắt đầu trống.
   Có muốn thêm vật tư mẫu (VD 5 vật tư mẫu + 2 phiếu mẫu) vào đợt mẫu
   ở vòng sau không? Đề xuất: để vòng sau, không sửa đợt mẫu V1.1 đã
   duyệt.
5. **Mã phiếu `NK-000001` / `XK-000001`** có duyệt không? Đề xuất:
   duyệt như bảng (theo mẫu mã việc `TT-000001`).

> **Quyết của Giám đốc (07/12/2026, tối): DUYỆT cả 5 điểm theo đề xuất:**
> 1. Giới hạn import 2.000 dòng/lần — duyệt.
> 2. Chặn xuất quá tồn là quy tắc cứng (không cho lưu phiếu âm tồn) — duyệt.
> 3. Chỉ Quản lý/Admin tạo phiếu nhập/xuất ở pha 1 — duyệt.
> 4. Không thêm vật tư mẫu vào đợt mẫu V1.1 đã duyệt — để vòng sau (ghi N3 trong `V1.1-VIEC-NHO-VONG-SAU.md`).
> 5. Mã phiếu `NK-000001` / `XK-000001` — duyệt.
> Đã giao Đội Code code V1.3 theo thiết kế này (việc bản đồ id 45).

---

# PHẦN BỔ SUNG — THIẾT KẾ V2: BÁO GIÁ / HỢP ĐỒNG PHA 1

> **Ngày:** 08/12/2026. **Đội:** Thiết kế UI (đội Gemini AI).
> **Căn cứ:** `NGHIEN-CUU-LIEN-TUC.md` — Đợt 4 (06/12) §3 + Đợt 6
> (07/12) §6.4: báo giá/hợp đồng làm trong Task Tracker Pro — V2 pha 1
> (soạn báo giá, xuất PDF, trạng thái, tạo dự án từ báo giá duyệt, hợp
> đồng; pipeline; BOM; nghiệm thu trong app; mẫu 5 bước; Gantt),
> V2.1 pha 2 (ký điện tử, change order, hạng mục tùy chọn, bảo hành).
> Phân kỳ đã chốt: V1.2 → V1.3 → V2.
> **Lệnh giao:** giao sáng 08/12 để đội có việc làm, không chờ Trần test
> 1.3.0 (quy tắc Chủ tịch 06/12: giao việc tiếp theo ngay khi một vòng
> xong, đội không đứng yên chờ).
> **Phạm vi V2 pha 1:** chỉ 8 nhóm trong lệnh giao — (1) soạn báo giá,
> (2) trạng thái báo giá, (3) pipeline bán hàng, (4) tạo dự án từ báo
> giá duyệt + tự sinh phiếu xuất kho, (5) BOM, (6) nghiệm thu trong
> app, (7) mẫu dự án/mẫu việc 5 bước, (8) Gantt thực tế/kế hoạch.
> KHÔNG làm ở V2 pha 1: ký điện tử/chữ ký số (cần nghiên cứu pháp lý
> VN riêng — V2.1+), change order, hạng mục tùy chọn, báo giá tốt/hơn/
> tốt nhất; chuyển kho/kiểm kê/nhà cung cấp+PO/mã vạch là V2.1 kho,
> không phải V2.
>
> **Tổng hợp bằng Gemini:** 1 lệnh `gemini.py generate --team design
> --model gemini-3-flash-preview` ngày 08/12/2026. Gemini chỉ tổng hợp
> dàn ý — bản này đã kiểm tra lại từng điểm với đặc tả Đợt 4 §3 + Đợt 6
> và thiết kế V1/V1.1/V1.2/V1.3, sửa các điểm Gemini nói sai (ghi rõ ở
> mục V2-10).

## V2-0. Tóm tắt — người dùng thấy gì khác

Quản lý soạn báo giá ngay trong app thay vì Excel rời: hạng mục theo
nhóm có tổng nhóm, chiết khấu + VAT + tổng cộng tự tính, xuất PDF
đưa khách, theo dõi trạng thái Nháp → Đã gửi → Duyệt/Từ chối/Hết hạn
trên pipeline bán hàng 5 bước. Khách duyệt thì bấm 1 nút: app tự sinh
dự án + việc theo 5 giai đoạn thi công, tự sinh phiếu xuất kho cho
phần vật tư còn tồn, phần thiếu đưa vào Cần mua. Hợp đồng tạo từ báo
giá duyệt, theo dõi từng đợt thanh toán, đính kèm ảnh/scan hợp đồng
ký tay. Nghiệm thu có biên bản điện tử khách xác nhận ngay trong app.
Gantt cho thấy việc nào đang trễ so với kế hoạch đã chốt. Màn V1/V1.2/
V1.3 giữ nguyên, không sửa — chỉ thêm 5 màn mới (S11–S15) và mở rộng
S3 (nghiệm thu) + S5 (mẫu 5 bước).

## V2-1. Màn hình mới + vị trí trong sidebar

- **5 màn mới:**
  - **S11 Báo giá** — danh sách báo giá + chế độ xem pipeline bán hàng.
  - **S12 Soạn báo giá** — form soạn 1 báo giá (không có trong sidebar).
  - **S13 Định mức vật tư (BOM)** — bảng định mức theo hạng mục báo
    giá (không có trong sidebar).
  - **S14 Hợp đồng** — danh sách + chi tiết hợp đồng, lịch thanh toán.
  - **S15 Gantt** — tiến độ thực tế so với kế hoạch theo dự án.
- **Vị trí sidebar:** thêm **Gantt** (S15) sau mục Bảng tiến độ; thêm
  **Báo giá** (S11) và **Hợp đồng** (S14) sau mục Phiếu kho, trước mục
  Cài đặt. Sidebar V2 có 11 mục:
  Việc hôm nay → Dashboard → Bảng tiến độ → **Gantt** → Danh sách việc
  → Dự án → Kho → Phiếu kho → **Báo giá → Hợp đồng** → Cài đặt.
  Cài đặt vẫn là mục cuối cùng.
- **S12 và S13 không có trong sidebar** (như S5/S10): vào từ nút
  "+ Tạo báo giá" ở S11, nút "Soạn" trên 1 báo giá, hoặc nút
  "Định mức vật tư (BOM)" trong S12.
- **Màn mở mặc định vẫn là S0 Việc hôm nay** (không đổi). Báo giá/
  hợp đồng/Gantt là màn quản lý, không phải màn thợ mở đầu ca.

## V2-2. S11 Báo giá — danh sách + chế độ xem pipeline

- **Bố cục màn (đúng 3 vùng: thanh trên + sidebar + vùng chính):**
  1. Thanh trên: tên màn "Báo giá" + 1 nút chính.
  2. Vùng chính, từ trên xuống:
     - Dòng nhật ký (1 dòng, chữ phụ 14px): "Đã gửi X · Khách duyệt Y ·
       Tỉ lệ thắng Z%" (Z = Y/X, 0% khi chưa gửi báo giá nào).
     - Hàng chuyển chế độ xem: 2 nút chọn **[Danh sách | Pipeline]** +
       hàng lọc (trạng thái / khách hàng / khoảng ngày) + nút phụ
       "Xóa bộ lọc".
     - Vùng danh sách (chế độ Danh sách) hoặc 5 cột pipeline
       (chế độ Pipeline) — xem dưới.
- **Nút chính duy nhất: "+ Tạo báo giá"** (tím `#7C3AED`, cao 48px,
  góc phải thanh trên) → S12 (báo giá mới ở trạng thái Nháp).
- **Chế độ Danh sách:** bảng báo giá, 1 dòng = 1 báo giá: **Mã báo giá
  · Khách hàng · Tên công trình · Giá trị (VNĐ) · Trạng thái (chip) ·
  Ngày gửi · Hiệu lực đến ngày**. Sắp xếp mặc định: mới nhất trước.
  Bấm 1 dòng → S12 (soạn/xem báo giá đó).
- **Chế độ Pipeline:** 5 cột **Tư vấn → Khảo sát → Báo giá → Ký hợp
  đồng → Bàn giao** (theo Đợt 6 #3). Mỗi thẻ = 1 thương vụ (khách hàng
  + tên công trình + giá trị báo giá (nếu có) + chip trạng thái báo
  giá + số ngày ở giai đoạn này). Kéo-thả thẻ sang cột khác để đổi
  giai đoạn (như kéo-thả thẻ Kanban V1). 1 thương vụ = 1 khách hàng +
  1 công trình; tạo báo giá mới là tạo 1 thương vụ ở giai đoạn Tư vấn.
- **Đổi giai đoạn tự động (2 trường hợp, không cần kéo tay):** báo giá
  chuyển sang Đã gửi → thương vụ tự sang cột "Báo giá"; báo giá được
  Duyệt → thương vụ tự sang cột "Ký hợp đồng". Các giai đoạn khác đổi
  bằng kéo-thả (kể cả "Bàn giao" — kéo sang khi đã bàn giao công trình
  xong, app không tự đoán).
- **Trạng thái trống:** chưa có báo giá nào → 1 câu "Chưa có báo giá
  nào." + nút "+ Tạo báo giá". Pipeline chưa có thương vụ ở cột nào →
  cột đó hiện "Kéo thương vụ vào đây."
- **Quyền:** S11 chỉ Quản lý/Admin thấy (báo giá là việc bán hàng của
  quản lý). Thợ không thấy mục Báo giá trong sidebar.

## V2-3. S12 Soạn báo giá — form soạn 1 báo giá

- **Bố cục màn:** form 1 cột, nhãn trên — ô nhập dưới, chia 4 nhóm
  thu gọn (như S6): (1) Thông tin chung · (2) Hạng mục báo giá ·
  (3) Tổng tiền · (4) Điều khoản. Mở từng nhóm một.
- **Nhóm (1) Thông tin chung:** Khách hàng (tên + số điện thoại +
  địa chỉ — bắt buộc tên) · Tên công trình · Mã báo giá (tự sinh
  `BG-000001`, tăng dần, không cho sửa — theo mẫu mã việc `TT-000001`)
  · Ngày báo giá (mặc định hôm nay) · Hiệu lực (mặc định 30 ngày, sửa
  được — theo mẫu đã kiểm chứng) · Thông tin công ty (tên + địa chỉ +
  liên hệ — lấy từ Cài đặt S6; nếu trống thì hiện "Chưa nhập thông tin
  công ty — vào Cài đặt" kèm link sang S6, không tự bịa).
- **Nhóm (2) Hạng mục báo giá — 1 LUỒNG DUY NHẤT, không tách
  Proposals/Estimates thành 2 module** (bài học Đợt 5: Buildertrend
  tách 2 module gây nhập trùng): bảng hạng mục theo **nhóm có tổng
  nhóm** (VD "Tủ bếp", "Tủ áo", "Đá bếp" — tên nhóm do người soạn đặt).
  Mỗi dòng: mô tả · số lượng · đơn vị · đơn giá (VNĐ) · thành tiền
  (= số lượng × đơn giá, tự tính) · loại (chip **Vật liệu / Nhân công**
  — tách riêng 2 loại trong cùng 1 bảng). Cuối mỗi nhóm: dòng tổng
  nhóm "Vật liệu X + Nhân công Y = Z". Mỗi nhóm có ô chọn **Giai đoạn**
  (Đo đạc / Sản xuất / Vận chuyển / Lắp đặt / Nghiệm thu — dùng khi
  tạo dự án, mục V2-4; mặc định: Lắp đặt). Nút "+ Thêm dòng" (trong
  nhóm) và "+ Thêm nhóm". Nút ↑/↓ để đổi thứ tự dòng trong nhóm
  (dòng đầu không có ↑, dòng cuối không có ↓).
- **Nhóm (3) Tổng tiền (tự tính, không gõ tay):** Tạm tính (tổng các
  dòng) → Chiết khấu (nhập % hoặc số tiền — nhập 1 bên, bên kia tự
  tính) → VAT (ô nhập %, **không ghi số mặc định trong bản này** —
  đội đặc tả chốt % VAT mặc định khi làm V2 theo quy định VN) →
  **Tổng cộng** (số lớn, 16px đậm). Tiền hiện VNĐ, dấu phân cách hàng
  nghìn, không thập phân (VD "125.000.000 đ").
- **Nhóm (4) Điều khoản:** Điều khoản thanh toán + đặt cọc (text, mặc
  định đề xuất: "Đợt 1: đặt cọc 50% khi ký hợp đồng. Đợt 2: 50% còn lại
  khi nghiệm thu bàn giao." — sửa được; số % đặt cọc lấy từ đây để
  sinh lịch thanh toán ở S14) · Mục "Không bao gồm" (text, VD "chưa
  gồm chi phí phát sinh ngoài phạm vi") · Đơn giá phát sinh thêm
  (text, không bắt buộc).
- **Tự động lưu nháp:** mọi thay đổi trong S12 tự lưu ngay, không có
  nút "Lưu" (bài học Đợt 5: auto-save là tính năng rẻ được người dùng
  nhắc nhiều nhất). Dòng trạng thái nhỏ: "Đã lưu tự động lúc HH:MM".
  Nháp chưa gửi thì sửa thoải mái; đã gửi thì khóa sửa (muốn sửa phải
  "Thu hồi về nháp" — mục V2-4).
- **Nút chính duy nhất — theo trạng thái báo giá (chỉ 1 nút tại 1 thời
  điểm):** Nháp → **"Gửi báo giá"** (tím, cao 48px, cuối form);
  Đã gửi → **"Xuất PDF"**; Đã duyệt → **"Tạo dự án"** (mục V2-4).
  Nút phụ: "Xuất PDF" (mọi trạng thái), "Xuất Excel" (1 chạm, đủ dữ
  liệu cho kế toán — bài học Đợt 5: xuất Excel thay ERP), "Thu hồi về
  nháp" (chỉ khi Đã gửi), "Nhân bản báo giá" (tạo bản nháp mới sao y
  nội dung, mã mới — **sao y cả BOM** theo quyết Giám đốc 08/12
  (Q1 kiểm thử V2): các dòng BOM ánh xạ lại theo hạng mục mới của
  bản nhân bản; bản nhân bản là Nháp nên BOM sao y sửa được).
- **Xuất PDF theo mẫu (tái dùng quy tắc in V1 §7.1-9):** tiêu đề (thông
  tin công ty + khách hàng + mã/ngày báo giá) · bảng hạng mục theo
  nhóm có tổng nhóm · chiết khấu · VAT · tổng cộng · hiệu lực · điều
  khoản thanh toán + đặt cọc · mục không bao gồm · dòng ký chấp nhận
  ("Khách hàng ký chấp nhận" — khách ký tay trên giấy, không ký điện
  tử ở pha 1). In chữ đen trên nền trắng, cỡ chữ ≥ 14px, bảng số đầy
  đủ để đọc được cả khi in đen trắng.

## V2-4. Trạng thái báo giá + Tạo dự án từ báo giá đã duyệt

- **Luồng trạng thái (mục V2-3, nhóm Thông tin chung hiện chip trạng
  thái + lịch sử đổi trạng thái: ngày giờ + người đổi):**
  - **Nháp** → (bấm "Gửi báo giá") → **Đã gửi**. Gửi xong khóa sửa
    hạng mục/tổng tiền (chỉ sửa được ghi chú).
  - **Đã gửi** → (bấm "Thu hồi về nháp") → **Nháp** (ghi lý do thu hồi,
    1 dòng). Đã gửi → **Khách duyệt** (quản lý bấm "Khách đã duyệt" khi
    khách đồng ý) / **Từ chối** (bấm "Khách từ chối", ghi lý do 1 dòng).
  - **Đã gửi mà quá ngày hiệu lực** → app tự chuyển thành **Hết hạn**
    khi mở màn (không cần bấm; chip hiện "Hết hạn" + ngày hết hạn).
    Hết hạn thì nhân bản sang nháp mới để báo giá lại, không sửa trực
    tiếp báo giá đã hết hạn.
  - **Duyệt / Từ chối / Hết hạn là trạng thái cuối** (không đổi tiếp,
    trừ nhân bản sang nháp mới).
- **Báo giá là giá cố định cho việc đã rõ phạm vi** (không phải dự
  toán ước tính — theo Đợt 4: dự toán chỉ là ước tính, giá cuối có thể
  đổi; V2 pha 1 chỉ làm báo giá cố định, không làm dự toán riêng).
- **Nút "Tạo dự án" (chỉ khi báo giá Đã duyệt, nút chính trên S12):**
  1. Hộp xác nhận liệt kê đúng những gì sẽ tạo (đếm từ dữ liệu thật,
     không bịa số): dự án (tên công trình + khách hàng) + N việc (sinh
     từ các nhóm hạng mục — 1 nhóm = 1 việc, tiêu đề việc = tên nhóm,
     giai đoạn = giai đoạn đã chọn của nhóm, mục V2-3) + M phiếu xuất
     kho tự sinh (mục dưới) + K vật tư thiếu → Cần mua.
  2. Tạo trong 1 transaction: dự án + việc + phiếu xuất kho. Lỗi giữa
     chừng → rollback toàn bộ, không có dự án nửa vời.
  3. **Tự sinh phiếu xuất kho từ hạng mục báo giá:** với mỗi vật tư
     trong BOM (mục V2-5), nếu tồn kho đủ số lượng định mức thì tự tạo
     phiếu XK gắn việc vừa sinh (người nhận mặc định: quản lý); nếu
     tồn không đủ thì **không tạo phiếu cho vật tư đó** (không chặn cả
     đợt tạo dự án) và đưa vật tư vào danh sách "Cần mua" ở S8 với số
     lượng còn thiếu. Mã phiếu `XK-000001` tăng dần như V1.3.
  4. Xong: hiện tóm tắt ("Đã tạo dự án [tên] + N việc + M phiếu xuất ·
     K vật tư cần mua") + nút "Xem dự án" (→ S4) / "Xem kho" (→ S8).
     Báo giá chuyển sang trạng thái "Đã tạo dự án" (ghi chú trên báo
     giá, không đổi trạng thái Duyệt). Tạo dự án 1 lần duy nhất — đã
     tạo rồi thì nút "Tạo dự án" ẩn, thay bằng link "Xem dự án đã tạo".

## V2-5. S13 Định mức vật tư (BOM) — bảng định mức theo hạng mục báo giá

- **Vị trí:** nút phụ "Định mức vật tư (BOM)" trong nhóm Hạng mục ở
  S12 → màn S13 (không có trong sidebar). S13 thuộc về 1 báo giá cụ
  thể (tiêu đề màn ghi rõ mã báo giá + khách hàng).
- **Bảng BOM, 1 dòng = 1 vật tư của 1 hạng mục:** Hạng mục báo giá ·
  **Mã vật tư** (chọn từ danh mục kho S8; chưa có thì "Thêm vật tư
  mới" ngay trong ô chọn) · **Lượng tinh** (số lượng vật tư dùng thật,
  VD 3,6 m² MDF cho 1m tủ bếp dưới) · **% hao hụt** (riêng từng dòng,
  sửa được) · **Định mức** (= lượng tinh × (1 + % hao hụt), tự tính,
  VD 3,6 × 1,10 = 3,96 m²) · Đơn vị · Đơn giá (VNĐ, lấy từ phiếu nhập
  gần nhất hoặc nhập tay) · Thành tiền (= định mức × đơn giá).
- **% hao hụt mặc định — lấy từ bảng đã kiểm chứng (Đợt 6 §6.2), cho
  sửa từng dòng. Mặc định = điểm giữa khoảng đã kiểm chứng:**
  | Loại vật tư | Khoảng đã kiểm chứng | Mặc định |
  |---|---|---|
  | Tủ chuẩn (tủ áo/tủ sách/tủ giày) | 8–12% | 10% |
  | Tủ bếp (nhiều ngăn, cắt lỗ bồn rửa) | 12–18% | 15% |
  | Cửa ép màng PVC/PET | 15–22% | 18% |
  | CNC 3D | 25–40% | 30% |
  | Sơn PU/UV tấm lớn | 3–5% | 4% |
  | Cắt tay (không CNC) | 18–22% | 20% |
  App tự điền mặc định theo loại vật tư khi thêm dòng BOM (loại lấy
  từ nhóm vật tư trong danh mục kho); người soạn sửa được từng dòng.
  **KHÔNG lấy công thức Gemini làm mặc định** ("1m² ≈ 1,35 tấm MDF
  17mm + 12m chỉ PVC + 4 cặp bản lề" — đơn vị ghi "1m²" không rõ là
  mét dài hay mét vuông, số bản lề 4 cặp chưa kiểm chứng; Đợt 6 đã
  kết luận hướng đúng, số chưa kiểm chứng nguyên văn).
- **Gợi ý đổi tấm (chỉ hiện, không phải trường nhập):** định mức tính
  bằng m² thì hiện kèm "≈ X tấm (1220×2440 = 2,98 m²)" để thợ biết cần
  mua mấy tấm. Tấm 1220×2745 = 3,35 m² cũng hiện khi phù hợp.
- **Nhu cầu mua (cuối màn S13, 1 khối tóm tắt):** gom theo mã vật tư:
  tổng định mức cần − tồn kho hiện tại = **"Đủ"** (tồn ≥ cần) hoặc
  **"Thiếu X [đơn vị] — cần mua"** (tồn < cần). Bấm dòng thiếu → S8
  đã lọc vật tư đó. Nhu cầu mua này là nguồn cho tự sinh phiếu xuất
  ở mục V2-4 (xuất phần đủ tồn, thiếu đưa vào Cần mua).
- **Quyền:** S13 chỉ Quản lý/Admin (như S11/S12/S14). Thợ không thấy
  BOM và không thấy giá tiền/chiết khấu (nhu cầu lấy vật tư của thợ
  thể hiện qua phiếu xuất XK, không phải qua BOM).

## V2-6. S14 Hợp đồng — danh sách + chi tiết, lịch thanh toán

- **Bố cục màn:** thanh trên ("Hợp đồng" + nút chính) + vùng chính:
  hàng lọc + bảng hợp đồng; bấm 1 dòng → chi tiết hợp đồng (nhóm thu
  gọn trong cùng màn, như S3).
- **Tạo hợp đồng:** chỉ từ báo giá **Đã duyệt** — nút phụ "Tạo hợp
  đồng" trên S12 (khi báo giá Đã duyệt). 1 báo giá → tối đa 1 hợp đồng.
  Số hợp đồng tự sinh `HD-000001`, tăng dần, không cho sửa. Giá trị
  hợp đồng = tổng cộng của báo giá (tự điền, không gõ tay).
- **Bảng hợp đồng, 1 dòng = 1 hợp đồng:** **Mã HĐ · Khách hàng ·
  Tên công trình · Giá trị (VNĐ) · Ngày ký · Trạng thái (Chưa ký /
  Đã ký / Hoàn tất thanh toán) · Đã thu / Còn lại · Đợt tới hạn**.
  Sắp xếp mặc định: đợt tới hạn gần nhất trước.
- **Chi tiết hợp đồng:** thông tin (mã HĐ, khách hàng, công trình,
  giá trị, ngày ký) · link sang báo giá gốc + dự án (nếu đã tạo) ·
  **lịch thanh toán theo đợt** (bảng: đợt · số tiền · hạn trả · trạng
  thái Đã thu/Chưa thu · nút "Ghi nhận đã thu" từng đợt chưa thu —
  bấm vào ghi ngày thu + phương thức, 1 hộp nhỏ) · **đính kèm ảnh/scan
  hợp đồng đã ký** (khách ký tay trên giấy, chụp/scan đính kèm như ảnh
  tiến độ V1: lưu file ngoài DB, tối đa 1MB/ảnh, xem được, xóa được).
- **Lịch thanh toán sinh từ điều khoản báo giá (mục V2-3):** đợt 1 =
  đặt cọc (hạn trả = ngày ký), đợt còn lại = khi nghiệm thu bàn giao
  (hạn trả = ngày nghiệm thu dự kiến, sửa được). Từng đợt sửa được số
  tiền + hạn trả trước khi ký. **Không ghi sẵn tỉ lệ cố định** (không
  có 40/40/20 hay tỉ lệ nào khác làm cứng trong bản này — tỉ lệ lấy từ
  % đặt cọc đã nhập trong báo giá; đội đặc tả chốt số mặc định khi
  làm V2).
- **Trạng thái hợp đồng:** **Chưa ký** (mới tạo, chưa có ngày ký) →
  **Đã ký** (quản lý bấm "Đánh dấu đã ký" + nhập ngày ký + đính kèm
  ảnh/scan — thiếu ảnh/scan thì báo "Chưa đính kèm hợp đồng đã ký."
  nhưng vẫn cho lưu, không chặn) → **Hoàn tất thanh toán** (tự chuyển
  khi mọi đợt đã thu đủ). Hủy hợp đồng: chỉ khi Chưa ký (nút "Hủy hợp
  đồng", ghi lý do 1 dòng).
- **Nút chính duy nhất — theo trạng thái hợp đồng đang xem:** Chưa ký
  → **"Đánh dấu đã ký"**; Đã ký (còn đợt chưa thu) → **"Ghi nhận đã
  thu"** (mở hộp ghi nhận cho đợt tới hạn gần nhất); Hoàn tất thanh
  toán → không có nút chính (chỉ nút phụ "Xuất hợp đồng (PDF)").
- **Quyền:** S14 chỉ Quản lý/Admin. Thợ không thấy mục Hợp đồng.

## V2-7. Mở rộng V1 — nghiệm thu trong app (S3) + mẫu 5 bước (S5)

- **Nghiệm thu trong app (mở rộng S3 Chi tiết việc, không thêm màn
  mới):** khi 1 việc ở trạng thái Chờ nghiệm thu, khối Nghiệm thu ở S3
  có thêm nhóm **"Khách hàng xác nhận"**: tên khách hàng + số điện
  thoại (lấy từ dự án — nếu dự án tạo từ báo giá thì lấy từ báo giá)
  · ảnh tiến độ + kết quả checklist của việc (đã có ở V1) · nút chính
  của nhóm: **"Khách đã xác nhận"** — quản lý bấm **cùng khách tại
  hiện trường** (không phải khách tự bấm trên Web — khách không có
  tài khoản app). **Lưu ý khi code V2 (quyết Giám đốc 08/12, N7 kiểm
  thử V2):** Giám sát cũng được bấm nút này cùng khách tại hiện
  trường (giám sát là người ở hiện trường với khách; chỉ Thợ bị
  chặn) — điểm nhấn của thiết kế là "không phải khách tự bấm trên
  Web", không phải phân biệt quản lý/giám sát. Bấm xong ghi: tên khách + giờ xác nhận (tự lấy giờ
  máy) + tên quản lý xác nhận. Sau đó nút **"Xuất biên bản nghiệm thu
  (PDF)"** hiện ra.
- **Biên bản nghiệm thu điện tử (file PDF, lưu như tài liệu của việc):**
  tên công trình + tên việc + ngày giờ nghiệm thu · kết quả checklist
  (từng mục tick/không tick) · ảnh tiến độ (ảnh Trước/Trong/Sau, dạng
  nhỏ) · tên khách hàng + số điện thoại + giờ khách xác nhận · tên
  quản lý. Biên bản có giá trị làm bằng chứng theo Luật Giao dịch điện
  tử 2023 (Điều 8, 11 — theo Đợt 6 §6.4 #9). **Không làm chữ ký gõ
  tên/ảnh dán** (không đủ giá trị pháp lý — Đợt 6 đã kết luận; chữ ký
  số để V2.1+ sau nghiên cứu pháp lý riêng). **Lưu ý khi code V2
  (quyết Giám đốc 08/12):** biên bản PDF liệt kê ảnh theo tên/loại/giờ
  (PDF viết tay không nhúng được ảnh) — ảnh xem trong S3/app, không
  mất ảnh.
- **Mẫu dự án/mẫu việc 5 bước (mở rộng S4/S5, không thêm màn mới):**
  khi tạo dự án mới, ô chọn **"Chọn mẫu dự án"** nằm trong **hộp tạo
  dự án của S4 (ProjectCreateDialog)** — không phải S5 như bản thiết
  kế đầu viết (trong app, tạo dự án nằm ở hộp thoại của S4; đã sửa
  theo thực tế khi code V2, quyết Giám đốc 08/12): Trống /
  **"Nội thất 5 bước"**. Chọn mẫu 5 bước thì app tạo sẵn 5 việc (1 việc
  mỗi giai đoạn: **Đo đạc → Sản xuất → Vận chuyển → Lắp đặt →
  Nghiệm thu**), mỗi việc có checklist mặc định (sửa được, VD Đo đạc:
  "Đo kích thước hiện trạng", "Chụp ảnh hiện trạng", "Xác nhận mặt
  bằng với khách"; Sản xuất: "Cắt ván theo BOM", "Dán cạnh", "Lắp phụ
  kiện"; Vận chuyển: "Đóng gói", "Giao đến công trình"; Lắp đặt:
  "Lắp theo bản vẽ", "Căn chỉnh", "Vệ sinh"; Nghiệm thu: "Chụp ảnh
  Sau", "Khách xác nhận"). Mẫu chỉ tạo cấu trúc (việc + checklist),
  **không gán ngày** — quản lý đặt ngày trong S4/Gantt (mục V2-8).
  **Lưu ý khi code V2 (N8 kiểm thử V2):** `Tasks.DueDate` là NOT NULL
  nên code gán hạn giữ chỗ hôm nay + 30 ngày (cùng hạn với tạo dự án
  từ báo giá) cho tới khi quản lý đặt ngày thật; nếu quên đặt thì 30
  ngày sau việc thành quá hạn — đây là thỏa hiệp bắt buộc do schema,
  không phải lỗi sai thiết kế.
  Khi tạo việc lẻ ở S5, ô chọn "Dùng mẫu việc" có 5 mẫu theo từng
  giai đoạn (cùng checklist mặc định trên).
- **Bảo hành:** theo dõi bảo hành + nhắc bảo trì để **V2.1** (theo Đợt
  6 #9) — V2 pha 1 chỉ làm nghiệm thu + biên bản, không làm bảo hành.

## V2-8. S15 Gantt — tiến độ thực tế so với kế hoạch

- **Bố cục màn:** thanh trên ("Gantt" + nút chính) + vùng chính: ô
  chọn dự án (bắt buộc — Gantt hiện 1 dự án tại 1 thời điểm) + lưới
  thời gian (cột = tuần) + bảng việc.
- **2 thanh cho mỗi việc:** thanh **kế hoạch (baseline)** — viền tím,
  nền nhạt, thể hiện ngày bắt đầu/kết thúc dự kiến đã chốt; thanh
  **thực tế** — nền cyan `#06B6D4`, dài theo % hoàn thành (tính từ
  checklist như V1). Dưới mỗi việc 1 dòng số: "Thực tế X% · Kế hoạch
  Y% (tính đến hôm nay) · Trễ/Vượt/Đúng tiến độ".
- **% kế hoạch (Y) tính đến hôm nay:** Y = số ngày đã qua trong khoảng
  kế hoạch / tổng số ngày kế hoạch × 100% (0% trước ngày bắt đầu,
  100% sau ngày kết thúc). **Cờ "Trễ" (đỏ)** khi X < Y − 10 điểm
  phần trăm; "Vượt" (cyan) khi X > Y + 10; còn lại "Đúng tiến độ".
- **Baseline — nút chính "Chốt kế hoạch"** (tím, cao 48px, góc phải
  thanh trên): bấm 1 lần thì app chụp nhanh ngày bắt đầu/kết thúc dự
  kiến của từng việc làm baseline. Trước khi chốt: Gantt chỉ hiện thanh
  thực tế + dòng "Chưa chốt baseline — bấm Chốt kế hoạch để so sánh."
  Sau khi chốt: đổi ngày việc không dời baseline. Muốn chốt lại thì nút
  phụ "Cập nhật baseline" (hộp xác nhận: "Chốt lại sẽ thay baseline cũ
  — các so sánh trước đây mất hiệu lực." [Hủy] [Chốt lại]).
- **Phụ thuộc giữa các việc (đơn giản, theo thứ tự 5 bước):** mặc định
  1 giai đoạn bắt đầu sau khi giai đoạn trước kết thúc (Đo đạc →
  Sản xuất → Vận chuyển → Lắp đặt → Nghiệm thu). Không có trình sửa
  phụ thuộc tùy ý ở pha 1 (để vòng sau).
- **Quyền:** Gantt xem được với mọi tài khoản trong phạm vi dự án mình
  tham gia (thợ chỉ xem, không sửa ngày/baseline). Chỉ Quản lý/Admin
  bấm "Chốt kế hoạch"/"Cập nhật baseline".

## V2-9. Báo giá / hợp đồng / Gantt trên Web điện thoại

- **S11 trên Web:** chỉ xem danh sách báo giá (bảng thu gọn: mã, khách,
  giá trị, trạng thái). Chế độ Pipeline hiện bằng ô chọn giai đoạn
  (không vẽ 5 cột trên màn hẹp). Không tạo/sửa báo giá trên Web.
- **S12/S13/S14 chỉ xem trên Web:** xem được báo giá (dạng PDF) +
  trạng thái + lịch thanh toán; không soạn, không sửa BOM, không ghi
  nhận thu tiền trên Web. Mọi thao tác tạo/sửa chỉ làm trên **desktop
  WPF** (như tạo phiếu kho V1.3, tạo mẫu V1.1).
- **S15 Gantt trên Web:** danh sách việc theo dự án, mỗi việc 2 thanh
  tiến độ (kế hoạch/thực tế) + cờ Trễ — không vẽ lưới tuần ngang
  (tránh cuộn ngang trên màn hẹp).
- **Nghiệm thu trên Web giữ nguyên luồng V1** (thợ cập nhật việc, chụp
  ảnh) + quản lý xem biên bản nghiệm thu (PDF) trên Web. Khách hàng
  không có tài khoản Web — không có vai trò khách trên app.
- **Thợ không thấy BOM, giá tiền, chiết khấu, hợp đồng trên Web**
  (như trên desktop — mục V2-5, V2-6).

## V2-10. Những gì Gemini tổng hợp sai — đã sửa trong bản này

1. **Gemini thêm "nhóm Kinh doanh" (icon Briefcase) trong sidebar.
   SAI.** Sidebar V1 là danh sách phẳng, không có nhóm (mục V2-1).
2. **Gemini chia S11 thành 3 vùng Trên/Giữa/Phải (nhật ký hoạt động
   thường trực bên phải). SAI khung chung.** S11 đúng 3 vùng như mọi
   màn; nhật ký (đã gửi/duyệt/tỉ lệ thắng) là 1 dòng tóm tắt trên đầu
   vùng chính, không phải cột thường trực (mục V2-2).
3. **Gemini gộp BOM thành tab phải trong màn soạn báo giá S12. SAI
   "1 màn 1 nhiệm vụ".** BOM là màn riêng S13 (mục V2-5).
4. **Gemini nói nút chính S12 là "Duyệt & Xuất PDF". SAI.** "Duyệt" là
   việc của khách, không phải nút của quản lý; nút chính theo trạng
   thái (Gửi báo giá / Xuất PDF / Tạo dự án — mục V2-3).
5. **Gemini đặt nút "Tạo dự án & Xuất kho" lên màn Hợp đồng S13.
   SAI vị trí.** "Tạo dự án" thuộc về báo giá đã duyệt trên S12
   (mục V2-4); màn Hợp đồng không tạo dự án.
6. **Gemini ghi lịch thanh toán "Cọc 40% / Giao hàng 40% / Nghiệm thu
   20%". SỐ BỊA.** Không có tỉ lệ cố định trong bản này — lịch thanh
   toán sinh từ % đặt cọc đã nhập trong báo giá (mục V2-6).
7. **Gemini nói nút chính Gantt "Chốt kế hoạch (Màu Cyan)". SAI quy
   tắc màu.** Nút chính duy nhất là tím `#7C3AED` (mục V2-8).
8. **Gemini thêm cột "Mốc quan trọng (Milestones)" cho Gantt. THỪA.**
   Mốc không có trong phạm vi V2 pha 1 (mục V2-8).
9. **Gemini nói thợ mở Web → khách xem ảnh/checklist → khách bấm
   "Xác nhận", biên bản gồm tọa độ GPS + ID thiết bị. SAI luồng và
   BỊA dữ liệu.** Khách không có tài khoản app; quản lý bấm "Khách đã
   xác nhận" cùng khách tại hiện trường; biên bản không có GPS/ID thiết
   bị (mục V2-7).
10. **Gemini nói thợ xem được Pipeline và BOM trên Web (chỉ ẩn giá).
    SAI quyền.** Thợ không thấy BOM/hợp đồng (mục V2-5, V2-9); nhu cầu
    lấy vật tư của thợ thể hiện qua phiếu xuất XK, không phải qua BOM.
11. **Gemini nói mẫu 5 bước "tự điền khi tạo dự án từ báo giá". SAI.**
    Tạo dự án từ báo giá dùng hạng mục + giai đoạn đã chọn của nhóm
    (mục V2-4); mẫu 5 bước là lựa chọn trong S5 khi tạo dự án tay
    (mục V2-7).
12. **Gemini nói "chờ duyệt danh sách cột trong bảng BOM". KHÔNG CẦN.**
    Bản này đã chốt cột BOM (mục V2-5); Giám đốc duyệt toàn bộ thiết kế.

## V2-11. KHÔNG làm ở V2 pha 1 — chốt cứng

- Không ký điện tử / chữ ký số (cần nghiên cứu pháp lý VN riêng —
  V2.1+). Không chữ ký gõ tên/ảnh dán (không đủ giá trị pháp lý).
- Không change order / phát sinh (khách đổi mẫu giữa chừng, duyệt
  online + đồng bộ ngân sách — V2.1; đây chính là "ghi chú thay đổi"
  đã chốt để V2 ngày 02/12, nay có chỗ trong báo giá pha 2).
- Không hạng mục tùy chọn (upsell ngoài tổng tiền — V2.1).
- Không báo giá tốt/hơn/tốt nhất (mẫu JobTread — V2.1).
- Không dự toán (estimate) riêng — V2 pha 1 chỉ làm báo giá cố định
  (mục V2-4).
- Không chuyển kho / kiểm kê / nhà cung cấp + PO / mã vạch — đó là
  V2.1 kho, không phải V2 (mục V1.3-10 giữ nguyên).
- Không giá trị tồn kho theo đơn giá nhập (V2.1 kho).
- Không đồng bộ kế toán (QuickBooks của đối thủ là tầng cloud trả phí
  — không làm). Xuất Excel cho kế toán đã có ở mục V2-3.
- Không AI soạn báo giá, không kết nối Zalo (Zalo tầng miễn phí ở
  V1.2, tầng trả phí ở V2.1+ — không phải V2).
- Không theo dõi bảo hành / nhắc bảo trì (V2.1).
- Không lịch lặp tự tạo (cần engine lặp — vòng sau).
- Không đổi hành vi V1 của S3 nghiệm thu (chỉ thêm nhóm "Khách hàng
  xác nhận" + xuất biên bản), không đổi BĐ1–BĐ6 của Dashboard, không
  đổi quyền tối thiểu V1 (chỉ thêm: báo giá/hợp đồng/BOM chỉ Quản
  lý/Admin).
- Không thêm thư viện mới chỉ vì V2 (xuất PDF/Excel dùng thư viện đã
  có trong app hoặc thư viện đã kiểm chứng LICENSE — đội code kiểm tra
  trước khi giao code).

## V2-12. Câu hỏi cho Giám đốc (đội thiết kế không tự quyết)

1. **% VAT mặc định trong S12** (mục V2-3): bản này không ghi số mặc
   định (đội đặc tả chốt theo quy định VN khi làm V2). Giám đốc xác
   nhận giữ như vậy, hay chốt luôn 1 số (VD 10%)?
2. **Đặt cọc mặc định 50%** (mục V2-3, V2-6: 50% khi ký, 50% khi
   nghiệm thu, sửa được từng đợt) có duyệt không? Đề xuất: duyệt.
3. **Ngưỡng cờ "Trễ" trên Gantt: thực tế < kế hoạch − 10 điểm phần
   trăm** (mục V2-8) có duyệt không? Đề xuất: giữ 10.
4. **Dữ liệu mẫu V2** (báo giá mẫu + hợp đồng mẫu + BOM mẫu): có muốn
   thêm vào đợt mẫu ở vòng sau không? Đề xuất: để vòng sau, không sửa
   đợt mẫu V1.1 đã duyệt.
5. **Mã báo giá `BG-000001` / mã hợp đồng `HD-000001`** có duyệt không?
   Đề xuất: duyệt như bảng (theo mẫu mã việc `TT-000001`).

> **Quyết của Giám đốc (08/12/2026, sáng — tự duyệt theo quy tắc
> đứng, không chờ Chủ tịch):** Giám đốc đã đọc toàn bộ V2-0..V2-12 và
> DUYỆT thiết kế. Quyết cả 5 điểm mở theo đề xuất của đội:
> 1. % VAT mặc định trong S12: **10%** (mức chuẩn VN), sửa được từng
>    báo giá.
> 2. Đặt cọc mặc định **50%** (50% khi ký, 50% khi nghiệm thu, sửa
>    được từng đợt) — duyệt.
> 3. Ngưỡng cờ "Trễ" trên Gantt: thực tế < kế hoạch **− 10 điểm phần
>    trăm** — giữ 10.
> 4. Dữ liệu mẫu V2 (báo giá mẫu + hợp đồng mẫu + BOM mẫu): **để vòng
>    sau, không sửa đợt mẫu V1.1 đã duyệt** (cùng quyết N3 ở V1.3).
> 5. Mã báo giá `BG-000001` / mã hợp đồng `HD-000001` — duyệt.
> Đội Code code V2 pha 1 theo thiết kế này (việc bản đồ id 53).
>
> **Bổ sung 08/12 (2 điểm Đội Code hỏi khi nhận việc):**
> 1. Hạn xong mặc định khi tạo việc từ báo giá: **ngày tạo + 30 ngày**
>    (khớp hiệu lực báo giá mặc định 30 ngày, mục V2-3); quản lý sửa
>    được trong S4/Gantt. Mẫu 5 bước vẫn không gán ngày khi tạo dự án
>    tay (mục V2-7) — chỉ khi tạo tự động từ báo giá mới cần hạn mặc
>    định vì DueDate của việc là bắt buộc.
> 2. Mapping nhóm vật tư kho (V1.3: Gỗ / Phụ kiện / Sơn / Keo / Điện
>    nước / Khác) sang % hao hụt mặc định trong BOM (mục V2-5):
>    Gỗ 10% (tủ chuẩn 8–12%, trường hợp phổ biến nhất; tủ bếp/cửa/CNC
>    sửa tay từng dòng), Phụ kiện 0% (vật tư đếm cái — không cắt, không
>    hao hụt), Sơn 4% (sơn PU/UV 3–5% đã kiểm chứng), Keo 5% (tạm —
>    chưa có số kiểm chứng riêng, chỉ dán cạnh cắt thừa nhỏ), Điện
>    nước 5% (tạm — chưa có số kiểm chứng riêng, dây/ống cắt thừa),
>    Khác 0% (không có căn cứ). Tất cả sửa được từng dòng BOM; các giá
>    trị theo ứng dụng (tủ bếp 15%, cửa 18%, CNC 30%) người soạn sửa
>    tay, app không tự đoán từ tên nhóm hạng mục.

## V2-13. Vòng polish 2.0.2 — N5–N10 + việc nhỏ còn treo (việc 82)

- **Nguồn:** `V1.1-VIEC-NHO-VONG-SAU.md` (N5–N10, O1, O2, O-3, N2)
  + báo cáo `test-team/BAO-CAO-KIEM-THU-V2-20261208.md` (N1–N6).
  **Phạm vi:** chỉ sửa đúng các mục dưới đây, không thêm tính năng
  mới, không đổi luồng đã duyệt. **Không làm N3/N4** (dữ liệu mẫu V2
  và V1.3 — vòng riêng, phải chạy lại toàn bộ test đợt mẫu).
- **Cách đọc:** mỗi mục ghi đúng chữ hiển thị + hành vi + chỗ code
  chạm vào (đã kiểm chứng trên code 2.0.0). Đội Code hỏi lại bằng
  grill-me trước khi code — câu hỏi mở duy nhất là N8 (mục N8).

### N5 — S11 thêm lọc khoảng ngày (mục V2-2: hàng lọc đã ghi "khoảng ngày")

- **Hiện trạng đã kiểm chứng:** hàng lọc S11 chỉ có Trạng thái (170px)
  + Tìm mã/khách/công trình (260px) + "Xóa bộ lọc". Service
  `QuoteFilter` đã có `From`/`To` (`DateOnly?`, lọc theo `QuoteDate`
  = ngày báo giá — `ListQuotes` đã áp `QuoteDate >= $from` /
  `<= $to`), chỉ UI chưa hiện.
- **Thêm vào hàng lọc, sau ô Tìm, trước nút "Xóa bộ lọc":** nhãn
  "Từ ngày:" + `DatePicker` (rộng 150px, như `FromPicker`/`ToPicker`
  của S7) + nhãn "Đến ngày:" + `DatePicker` (rộng 150px). Cao 48px
  theo chuẩn control nhà. Nhãn 14px, căn giữa dọc, cùng kiểu với
  nhãn "Trạng thái:"/"Tìm:" đã có.
- **Hành vi:** đổi ngày là lọc lại ngay (`SelectedDateChanged` →
  `Filter_Changed` → `Refresh()`, như Trạng thái/Tìm — không có nút
  "Áp dụng"). `From`/`To` để trống được (mở 1 đầu). Lọc theo **ngày
  báo giá** (`QuoteDate`), không phải ngày gửi.
- **Chỉ áp dụng ở chế độ Danh sách.** Ở chế độ Pipeline, 2 ô chọn
  ngày bị mờ (`IsEnabled = false`) + tooltip "Lọc khoảng ngày chỉ áp
  dụng ở chế độ Danh sách." (pipeline hiện thương vụ, thương vụ
  không có ngày riêng; lọc pipeline theo ngày là việc khác, không
  làm trong vòng này).
- **Từ > Đến:** không hiện MessageBox. Vùng danh sách hiện trạng thái
  trống: "Khoảng ngày chưa đúng — ngày bắt đầu phải trước ngày kết
  thúc." + nút "Xóa bộ lọc".
- **"Xóa bộ lọc"** (cả nút trên hàng lọc và nút trong trạng thái
  trống) xóa cả 4 thứ: Trạng thái + Tìm + Từ ngày + Đến ngày. Nút
  "Xóa bộ lọc" trong trạng thái trống hiện khi bất kỳ 1 trong 4 bộ
  lọc đang bật (hiện tại chỉ xét Trạng thái/Tìm — bổ sung Từ/Đến).

### N6 — S11 cột "Ngày gửi" lấy ngày gửi thật (mục V2-2: cột "Ngày gửi")

- **Hiện trạng đã kiểm chứng:** `QuotesView.BuildListRow` hiện
  `UpdatedAtUtc` cho báo giá không phải Nháp — với báo giá
  Duyệt/Từ chối/Hết hạn thì đó là ngày đổi trạng thái gần nhất
  (VD ngày duyệt), không phải ngày gửi.
- **Quy rõ:** cột "Ngày gửi" = ngày của **lần đầu tiên** đổi trạng
  thái Nháp→Đã gửi trong `QuoteStatusHistory` (`ChangedAtUtc` →
  giờ địa phương → `dd/MM/yyyy`). Báo giá chưa gửi (Nháp) hiện "—"
  (như hiện tại). Không có dòng Nháp→Đã gửi nào (chỉ phòng thủ —
  `SendQuote` luôn ghi history) thì hiện "—".
- **Thu hồi rồi gửi lại:** vẫn lấy lần gửi **đầu tiên** (ngày báo giá
  lần đầu đến tay khách; các lần gửi lại xem trong lịch sử báo giá).
- **Chỗ code:** thêm hàm service lấy ngày gửi (VD
  `QuoteService.GetSentDate(quoteId)`) để logic nằm 1 chỗ, test
  được; `BuildListRow` gọi hàm đó thay cho `UpdatedAtUtc`. Mỗi dòng
  thêm 1 truy vấn history (bảng nhỏ, cùng mẫu với `ComputeTotals`
  đã gọi mỗi dòng — chấp nhận được).

### N7 — Pipeline cột trống hiện "Kéo thương vụ vào đây." (mục V2-2)

- **Hiện trạng đã kiểm chứng:** cột không có thương vụ chỉ hiện tên
  giai đoạn + "0 thương vụ". Thả thẻ vào cột trống vẫn chạy.
- **Chốt chữ + vị trí:** ngay dưới dòng "0 thương vụ", thêm 1 dòng
  chữ đúng nguyên văn **"Kéo thương vụ vào đây."** (có dấu chấm cuối
  câu, như thiết kế V2-2) — cỡ 13px, màu chữ phụ, cùng lề trái 16px
  với tên giai đoạn. Chỉ hiện khi cột có 0 thương vụ; có thẻ rồi thì
  dòng này biến mất (RenderPipeline vẽ lại mỗi lần Refresh).
- **Không phải thẻ:** dòng chữ không có viền/nền, không bấm được.
  Cột vẫn nhận thả như hiện tại (`AllowDrop` đã có trên Border;
  chữ nằm trong StackPanel của cột nên thả lên chữ vẫn rơi vào cột).

### N8 — S12 đổi thứ tự hạng mục: GIỮ nút ↑/↓ (Giám đốc đã quyết (a) — xem cuối mục V2-13)

- **Hiện trạng đã kiểm chứng:** `QuoteEditView` đổi thứ tự bằng 2 nút
  `↑`/`↓` (SecondaryButton, tooltip "Chuyển lên"/"Chuyển xuống"),
  gọi `QuoteService.MoveItem(id, up)` rồi `Refresh()`. Chức năng
  đúng (SmokeTest đã kiểm lên/xuống). Thiết kế V2-3 (trước khi sửa)
  ghi "Kéo-thả để đổi thứ tự dòng trong nhóm" — chỉ khác cách tương
  tác; V2-3 đã sửa theo quyết (a) của Giám đốc.
- **Khuyến nghị của đội thiết kế: GIỮ nút ↑/↓, sửa 1 dòng thiết kế
  V2-3 cho khớp.** Lý do:
  1. **Bàn phím:** nút bấm được bằng Tab + Space/Enter; kéo-thả chỉ
     dùng được bằng chuột. Hướng accessibility của app (focus tím
     2px nhìn thấy được; review Apple H-2: tương tác chính phải
     dùng được bằng bàn phím) ưu tiên nút.
  2. **Xung đột:** mỗi dòng là các ô nhập sửa trực tiếp (mô tả/số
     lượng/đơn vị/đơn giá, lưu khi rời ô). Kéo-thả bắt đầu trên dòng
     sẽ đụng với bấm vào ô để sửa/chọn chữ; muốn kéo-thả phải thêm
     tay cầm kéo + vùng chạm riêng.
  3. **Khớp API sẵn có:** `MoveItem(id, up)` chỉ đổi 1 bước lên/xuống
     (đã ở đầu/cuối thì không làm gì). Kéo-thả tới vị trí bất kỳ cần
     API mới đổi tới vị trí đích + chỉ báo vị trí chèn + tính toán
     vị trí thả — code mới cho lợi ích bằng 0 trên form desktop.
  4. **Đã kiểm thử:** đường nút đã qua SmokeTest; hành vi khác
     (Xóa hạng mục) trong cùng dòng cũng là nút — nhất quán.
- **Dù chọn phương án nào, làm thêm điểm nhỏ này:** nút `↑` ở dòng
  đầu và nút `↓` ở dòng cuối trong mỗi nhóm phải mờ đi (disabled).
  Hiện tại bấm vào đó `MoveItem` không làm gì (đã kiểm: ở đầu/cuối
  thì return) — người dùng bấm mà không thấy gì đổi, tưởng nút hỏng.
- **Quyết của Giám đốc (08/12/2026, việc 82): chọn (a) giữ nút ↑/↓.**
  V2-3 đã sửa thành "Nút ↑/↓ để đổi thứ tự dòng trong nhóm (dòng đầu
  không có ↑, dòng cuối không có ↓)." Không làm kéo-thả trong vòng này
  (xem ghi cuối mục V2-13).

### N9 — S13 "Thêm vật tư mới" ngay trong ô chọn (mục V2-5)

- **Hiện trạng đã kiểm chứng:** ô chọn mã vật tư (`matBox`, rộng
  260px) chỉ liệt kê vật tư đã có trong kho; chưa chọn gì mà bấm
  thêm dòng thì báo `RuleException` "Chọn vật tư trong kho trước
  (thêm vật tư ở S8 nếu chưa có)." — phải sang S8 thêm tay rồi quay
  lại. Thiết kế V2-5 ghi "chưa có thì 'Thêm vật tư mới' ngay trong
  ô chọn".
- **Thêm mục cuối ô chọn:** **"＋ Thêm vật tư mới…"** (đúng chữ này,
  có dấu … cuối). Chọn mục này thì mở ngay `MaterialDialog` — đúng
  hộp thoại S8 đang dùng (7 trường: Mã · Tên · Đơn vị · Nhóm ·
  Tồn đầu · Mức cảnh báo · Mức nguy cấp; cùng kiểm tra: mã không
  trống + không trùng, tên/đơn vị không trống). Không làm hộp thoại
  mới.
- **Sau khi lưu:** nạp lại danh sách vật tư vào ô chọn, **chọn sẵn
  vật tư vừa thêm**, ở yên trong S13 (không chuyển màn). Dòng BOM
  vẫn thêm bằng nút thêm dòng như hiện tại (người soạn bấm thêm sau
  khi đã chọn xong hạng mục + vật tư).
- **Hủy hộp thoại:** trả ô chọn về lựa chọn trước đó (không để mục
  "＋ Thêm vật tư mới…" nằm lại làm lựa chọn hiện tại).
- **Phòng thủ:** mục "＋ Thêm vật tư mới…" không bao giờ được coi là
  1 vật tư — nếu nút thêm dòng bấm khi mục này đang chọn thì báo
  đúng lỗi cũ ("Chọn vật tư trong kho trước…").
- **Quyền:** S13 chỉ Quản lý/Admin; `AddMaterial` đã yêu cầu Quản lý
  — không thêm quyền mới.

### N10 — Gantt hộp xác nhận "Cập nhật baseline" đúng chữ thiết kế (mục V2-8)

- **Hiện trạng đã kiểm chứng:** `GanttView` hiện dùng `MessageBox`:
  "Cập nhật baseline sẽ thay toàn bộ baseline cũ bằng ngày hiện tại
  của các việc. Tiếp tục?" — tiêu đề "Cập nhật baseline", nút Có/Không.
- **Chốt đúng chữ thiết kế (V2-8):** tiêu đề **"Cập nhật baseline"**,
  nội dung đúng nguyên văn **"Chốt lại sẽ thay baseline cũ — các so
  sánh trước đây mất hiệu lực."**, 2 nút **[Hủy] [Chốt lại]**.
- **Không dùng `MessageBox` được:** `MessageBox` của WPF không đổi
  được nhãn nút (chỉ có Có/Không/OK/Hủy cố định). Làm hộp xác nhận
  nhỏ dạng `Window` riêng, theo đúng mẫu `MaterialDialog` đã có
  (Window con, `Owner` là cửa sổ chính, `ShowDialog()`).
- **Nút:** "Chốt lại" = nút chính tím (`PrimaryButton`); "Hủy" = nút
  phụ (`SecondaryButton`). Focus mặc định ở **"Hủy"** (lựa chọn an
  toàn — đây là hành động phá hủy baseline cũ); Esc = Hủy. Bấm
  "Chốt lại" chạy đúng logic cập nhật hiện có; bấm "Hủy" đóng hộp,
  không làm gì.
- **Hành vi không đổi:** chỉ đổi câu chữ + nhãn nút. Service vẫn chụp
  ngày kế hoạch hiện tại của các việc làm baseline mới (câu thiết kế
  không nhắc "ngày hiện tại" nhưng hành vi giữ nguyên).

### O1 — `DeleteBatch`: không để sót file ảnh mẫu mồ côi

- **Hiện trạng đã kiểm chứng** (`SampleDataService.DeleteBatch`):
  thu thập đường dẫn ảnh mẫu trước transaction; transaction xóa dòng
  DB rồi commit; **sau commit** mới xóa file trên đĩa
  (`_photos.DeleteFileByRelativePath`). App chết đúng khoảng giữa →
  còn sót file `mau_*` trong `Photos/mau/` (không hại dữ liệu, file
  nào cũng mang tên `mau_*`).
- **Giữ nguyên thứ tự xóa sau commit — KHÔNG dời xóa file lên trước
  commit.** Nếu xóa file trước rồi transaction rollback thì dòng
  Photo còn đó mà file đã mất — hỏng tham chiếu, tệ hơn file mồ côi.
- **Làm 2 việc:**
  1. Vòng xóa file sau commit phải chịu lỗi từng file (try/catch mỗi
     file — file đang bị khóa không được làm hỏng cả lần xóa đợt
     mẫu; đợt đã đánh dấu Đã xóa trong DB rồi).
  2. **Quét dọn khi mở app:** lúc app WPF khởi động (sau khi mở DB),
     xóa file trong `Photos/mau/` mà **không dòng Photo nào tham
     chiếu** (kiểm cả `RelativePath` và `ThumbnailPath), chỉ file
     tên bắt đầu bằng `mau_`. Quét này cũng dọn file mồ côi do app
     chết giữa `CreateBatch` (file đã tạo, dòng DB rollback).
- **Nghiệm thu:** giết app đúng khoảng commit → xóa file (mô phỏng
  bằng cách làm 1 file không xóa được) → mở app lại, file mồ côi
  biến mất; không dòng Photo nào trỏ file đã mất.

### O2 — `CreateBatch` với hàm tạo ảnh `null` không được ghi dòng Photo

- **Hiện trạng đã kiểm chứng** (`SampleDataService.CreatePlaceholder`):
  khi `_placeholderImage` là `null`, code vẫn INSERT dòng Photo trỏ
  tới `mau/<tên file>` chưa tồn tại (cỡ file = 0). Trong app thật
  không chạm được (WPF luôn truyền `SamplePlaceholderImage.Create`
  ở `App.xaml.cs`) — chỉ là đường chết.
- **Chặn ở đây, không chỉ ghi chú:** trong `CreatePlaceholder`, nếu
  không tạo được file ảnh thì **không INSERT dòng Photo** (trả về
  null; bên gọi bỏ qua). Không dòng Photo nào được trỏ file chưa tồn
  tại. Thêm ghi chú trên `CreateBatch`/`CreatePlaceholder`: hàm tạo
  ảnh là bắt buộc để có ảnh giữ chỗ; WPF luôn truyền
  `SamplePlaceholderImage.Create`.
- **Ảnh hưởng test:** đợt mẫu tạo không có hàm tạo ảnh sẽ có 0 ảnh
  giữ chỗ (trước đây là 9 dòng Photo trỏ file không có thật). Test
  đợt mẫu phải truyền hàm tạo ảnh (WPF đã truyền) — sửa kỳ vọng đếm
  ảnh nếu test nào đang đếm dòng Photo của đợt không có generator.
- **Phương án đã loại:** ném lỗi ngay đầu `CreateBatch` khi generator
  là null — làm hỏng luôn việc tạo đợt mẫu cho bên gọi không có
  generator; bỏ qua dòng Photo thì đợt mẫu vẫn tạo được đầy đủ việc/
  checklist/vật tư, chỉ thiếu ảnh giữ chỗ.

### O-3 — Tìm vật tư chuẩn hóa không dấu (chỉ tìm vật tư, vòng này)

- **Hiện trạng đã kiểm chứng:** `InventoryService.ListMaterials`
  tìm bằng `Code LIKE $q COLLATE NOCASE OR Name LIKE $q COLLATE
  NOCASE`. `NOCASE` của SQLite chỉ gấp chữ hoa ASCII — gõ "GIẢM"
  không khớp "giảm", "ONG" không khớp "Ống". S3 → S8 và Web truyền
  đúng tên đã lưu nên vẫn khớp; chỉ gõ tay khác hoa/thường có dấu
  mới trượt.
- **Cách chuẩn hóa (chỉ áp cho tìm vật tư trong vòng này):** thêm
  hàm chuẩn hóa dùng chung (VD `TextNormalize`): tách dấu bằng
  `string.Normalize(FormD)` → bỏ ký tự không cách (NonSpacingMark)
  → đổi Đ/đ thành D/d → `ToLowerInvariant`. Trong `ListMaterials`,
  khi có từ tìm thì lọc trong bộ nhớ bằng `Contains` sau khi chuẩn
  hóa cả 2 phía (mã + tên), thay cho `LIKE ... COLLATE NOCASE` của
  từ tìm đó. Giữ nguyên lọc Nhóm trong SQL và `ORDER BY Name
  COLLATE NOCASE` (chỉ là thứ tự hiển thị).
- **Vì sao lọc trong bộ nhớ:** bảng vật tư nhỏ (danh mục của 1 xưởng;
  hàm này vốn đã trả toàn bộ danh sách cho S8) — không cần migration
  thêm cột chuẩn hóa, không cần hàm SQLite tự đăng ký.
- **Nghiệm thu:** gõ "GIẢM" tìm thấy "giảm chấn"; gõ "ONG" tìm thấy
  "Ống nước"; gõ "dinh" tìm thấy "ĐINH"; gõ "MDF" vẫn tìm thấy như
  cũ; tìm từng phần vẫn được.
- **Ngoài phạm vi vòng này:** tìm báo giá/thương vụ/việc
  (`QuoteService`, `TaskService`) dùng cùng mẫu `LIKE NOCASE` và
  cùng hạn chế — ghi nhận để vòng sau, không sửa trong 2.0.2.

### N2 — `ViewHelper.TaskRow`: gán Dock cho đúng chip

- **Hiện trạng đã kiểm chứng** (`ViewHelper.cs`, `TaskRow`): dòng
  `DockPanel.SetDock(StatusChip(t.Status), Dock.Right)` tạo 1 chip
  rồi gán Dock cho nó, nhưng chip đó không bao giờ được thêm vào cây;
  chip được thêm là 1 `StatusChip` khác tạo ở dòng sau, không có Dock
  (mặc định Left). Kết quả: chip trạng thái nằm **bên trái** thay vì
  bên phải như ý định + lãng phí 1 object. Có từ 1.0.0, không crash,
  không ảnh hưởng chức năng.
- **Sửa:** tạo chip 1 lần duy nhất rồi gán Dock cho đúng chip đó:
  `var chip = StatusChip(t.Status); DockPanel.SetDock(chip,
  Dock.Right); top.Children.Add(chip); top.Children.Add(left);`
  Xóa dòng `SetDock` thừa và lần tạo `StatusChip` thứ hai.
- **Thay đổi nhìn thấy được:** chip trạng thái trong thẻ việc chuyển
  từ mép trái sang **mép phải** (đúng ý định). Kiểm thử xem bằng mắt
  trên S0/S1: chip nằm phải, tiêu đề/mô tả chiếm phần còn lại
  (`LastChildFill = true` trên `DockPanel` giữ nguyên).

### Không làm trong vòng này

- **N3** (thêm vật tư mẫu + phiếu mẫu vào đợt mẫu V1.1) và **N4**
  (dữ liệu mẫu V2: báo giá mẫu + hợp đồng mẫu + BOM mẫu): vòng riêng.
  Đổi nội dung đợt mẫu đã duyệt thì phải chạy lại toàn bộ test đợt
  mẫu (tạo/xóa 1 đợt, đếm dòng DB) — không gộp vào vòng polish
  2.0.2.

### Nghiệm thu vòng polish 2.0.2 (cho Kiểm thử độc lập)

- N5: lọc Từ/Đến lọc đúng theo ngày báo giá; Từ > Đến hiện câu lỗi
  trong vùng danh sách (không MessageBox); "Xóa bộ lọc" xóa cả 4;
  Pipeline mờ 2 ô ngày + tooltip đúng.
- N6: báo giá Đã gửi/Duyệt/Từ chối/Hết hạn hiện đúng ngày gửi lần
  đầu; Nháp hiện "—"; thu hồi rồi gửi lại vẫn hiện ngày gửi đầu.
- N7: cột pipeline trống hiện đúng chữ "Kéo thương vụ vào đây.";
  thả thẻ vào cột trống vẫn đổi giai đoạn.
- N8: theo quyết của Giám đốc (mục N8) — nếu giữ nút: nút ↑ dòng
  đầu và nút ↓ dòng cuối mờ đi; đổi thứ tự vẫn đúng.
- N9: chọn "＋ Thêm vật tư mới…" mở đúng `MaterialDialog` của S8;
  lưu xong vật tư mới được chọn sẵn trong S13, ở yên S13; hủy thì
  ô chọn về lựa chọn cũ.
- N10: hộp xác nhận đúng chữ + đúng 2 nhãn nút [Hủy] [Chốt lại];
  focus mặc định Hủy; Esc = Hủy; hành vi chốt baseline không đổi.
- O1: giết app giữa commit và xóa file → mở lại, file mồ côi biến
  mất; không dòng Photo nào trỏ file đã mất.
- O2: tạo đợt mẫu không có hàm tạo ảnh → 0 dòng Photo giữ chỗ (không
  còn dòng trỏ file chưa tồn tại); đợt mẫu có generator vẫn đủ 9 ảnh.
- O-3: "GIẢM"/"ONG"/"dinh" tìm đúng vật tư có dấu (mục O-3).
- N2: chip trạng thái thẻ việc nằm mép phải trên S0/S1 (xem bằng mắt).

**Quyết của Giám đốc (08/12/2026, việc 82) — N8: chọn (a) giữ nút ↑/↓.** Lý do: nút dùng được bằng bàn phím (nhất quán với polish bàn phím 2.0.1), không đụng các ô nhập sửa trực tiếp trong dòng, khớp API `MoveItem` 1 bước sẵn có, đường nút đã qua SmokeTest. Sửa 1 dòng V2-3 thành "Nút ↑/↓ để đổi thứ tự dòng trong nhóm (dòng đầu không có ↑, dòng cuối không có ↓)." Kèm: nút ↑ dòng đầu và nút ↓ dòng cuối trong mỗi nhóm phải mờ đi. Không làm kéo-thả trong vòng này.

## V2-14. Tính năng từ demo "Nội Thất Pro OS v2.0" (việc 88)

- **Nguồn:** file demo `noi-that-pro-os-v2-gemini.html` (68 KB, 1.267 dòng,
  Gemini dựng, Trần gửi 09/12/2026). Phòng đã đọc toàn bộ file, CHỈ đọc
  code/bố cục, KHÔNG chạy (file bị cắt ngắn ở cuối, thiếu thẻ đóng).
  Ghi chú đọc demo: `DEMO-noi-that-pro-os-v2-ghi-chu.md`.
- **Nguyên tắc lấy ý (lệnh Chủ tịch 09/12):** chỉ lấy BỐ CỤC + Ý HAY,
  KHÔNG copy số demo làm sự thật, KHÔNG copy hành vi giả. Demo toàn vỏ:
  "gửi Zalo" chỉ thêm tin vào state local (webhook là chuỗi giả), ngày quá
  hạn hardcode '2026-12-07', máy tính BOM tự mâu thuẫn (hộp công thức ghi
  1,35 tấm MDF + 12m chỉ PVC + 4 cặp bản lề nhưng code chỉ xuất MDF).
  Số 1,35/12m/4 cặp KHÔNG dùng. Công thức tính theo quy tắc BOM V2 đã
  chốt (mục V2-5).
- **Phạm vi vòng này — đúng 4 ý:** (1) Zalo Hub 3 cột (chỉ giao diện);
  (2) máy tính BOM trong S13; (3) mẫu nhắc 1 chạm; (4) Dashboard 4 KPI +
  nhật ký nhắc. KHÔNG làm tính năng ngoài 4 ý này. Không làm: gửi Zalo
  thật, webhook, bot, tự động Zalo thật (OA/ZNS trả phí để V2.1+ theo
  quyết đứng); bảo hành QR, ký điện tử (đã có quyết để V2.1+).

### V2-14-0. 8 quyết của Giám đốc (trả lời grill-me vòng 1, 09/12/2026)

1. **Zalo Hub** vào sidebar sau Hợp đồng, trước Cài đặt (cùng nhóm màn
   quản lý/bán hàng). Sidebar thành 12 mục.
2. **KPI tồn kho:** số chính đổi thành "Số mã dưới định mức" (app đã
   tính sẵn ở S8/Cần mua). BỎ HẲN "giá trị tồn kho" khỏi thẻ — vì đơn
   giá chỉ có ở phiếu nhập gần nhất (có thể null/cũ), tính Σ(tồn × giá
   phiếu gần nhất) sẽ ra số ước lượng sai lệch, không phải số thật.
   Dòng dưới thẻ ghi rõ phân loại theo đúng 3 mức cảnh báo S8 đã có.
3. **Máy tính BOM:** khối "Tính nhanh" trong S13, ngữ cảnh là báo giá
   đang mở. Ô nhập duy nhất là % hao hụt chung (ghi đè mặc định theo
   nhóm để ước tính); lượng tinh lấy từ từng dòng BOM đã có trong S13.
   KHÔNG cần ô "tổng m²" của demo (app không có số đó), KHÔNG cần chọn
   công trình (đã có ngữ cảnh báo giá đang mở). Đầu ra: bảng nhu cầu
   mua + nút "Tạo phiếu XK" (theo đúng quy tắc V2: đủ tồn thì sinh
   phiếu XK, thiếu vào Cần mua).
4. **Nhật ký nhắc:** Dashboard S7 hiện 5 dòng gần nhất + xem đầy đủ
   trong Zalo Hub.
5. **KPI doanh thu:** tổng = DaKy + Hoàn tất thanh toán; dòng dưới đếm
   riêng DaKy là "đang triển khai".
6. **KPI tiến độ:** trung bình % tiến độ theo dự án (như BĐ5 S7); quá
   hạn = số việc quá hạn chưa xong (như S0).
7. **Zalo Hub:** chỉ Quản lý/Admin (như S11/S14) — liên quan nhắn tin
   khách hàng/thanh toán, không mở cho Giám sát.
8. **Mẫu nhắc:** giữ nguyên chữ 3 mẫu demo làm mặc định, sửa được từng
   mẫu + thêm mẫu mới. Nút "Bật/tắt nhắc tự động" giữ lại với nghĩa:
   nhóm có được đưa vào lần "Quét & Nhắc" không (quét soạn sẵn bản
   nháp nhắc + ghi nhật ký, vẫn KHÔNG tự gửi) — NHƯNG nhãn trong giao
   diện phải ghi rõ nghĩa này (VD: "Đưa nhóm vào Quét & Nhắc"), không
   để chữ "tự động" gây hiểu là tự gửi.

### V2-14-1. Bảng dữ liệu mới (migration nhỏ)

- **ZaloGroups:** Id, ProjectId (bắt buộc — nhóm gắn 1 công trình),
  Name (tên nhóm, VD "[CT-2026] Biệt thự Thảo Điền - A.Minh"),
  CustomerName, CustomerPhone, IncludeInScan (bool, mặc định Bật —
  nghĩa: đưa nhóm vào Quét & Nhắc), CreatedAtUtc, CreatedById.
  Không có cột trạng thái "đang hoạt động/không" — nhóm đã tạo thì
  tính là đang hoạt động; vòng này KHÔNG làm xóa nhóm, KHÔNG làm lưu
  trữ nhóm.
- **ZaloGroupMembers:** Id, GroupId, Name, Role (Khách hàng / Kinh
  doanh / Thiết kế 3D / Giám sát SX / Thi công — đúng 5 lựa chọn của
  demo), Phone. Xóa thành viên: xóa ngay, không hộp xác nhận (theo
  demo); việc xóa chỉ xóa bản ghi trong app, không ảnh hưởng nhóm
  Zalo thật (app không nối Zalo thật).
- **ZaloMessages:** Id, GroupId, Sender (tên người soạn — VD "Quản lý
  Dự án", hoặc tên mẫu), Text, Kind (Soạn tay / Mẫu nhắc / Báo cáo
  tiến độ / Quét nhắc / Hệ thống), State (Đã soạn / Đã gửi bằng Zalo),
  CreatedAtUtc, CreatedById. Tin "Hệ thống" là ghi chú app tự thêm
  (VD "➕ Đã thêm ... vào nhóm dự án.") — không phải tin nhắn soạn.
- **ReminderTemplates:** Id, Name (tên ngắn hiện trên nút — VD "Nhắc
  lịch đo đạc & chốt 3D"), Text (nội dung đầy đủ), IsDefault (bool),
  CreatedAtUtc. 3 mẫu mặc định được seed bằng migration với đúng chữ
  demo (xem V2-14-3).
- **ReminderLog:** Id, GroupId, Kind (Mẫu nhắc / Báo cáo tiến độ /
  Quét nhắc), TemplateId (nullable — chỉ khi Kind = Mẫu nhắc),
  MessageId (trỏ tin đã soạn trong ZaloMessages), Summary (dòng đầu
  của nội dung, tối đa 80 ký tự — để hiện trên S7), CreatedById,
  CreatedAtUtc. Trạng thái Đã soạn/Đã gửi lấy từ ZaloMessages.State
  của MessageId trỏ tới (không lưu trùng).
- **StockSlips.QuoteId (nullable, migration):** để máy tính BOM tính
  "nhu cầu còn lại" (xem V2-14-4). Phiếu XK tự sinh từ V2-4 và từ máy
  tính BOM ghi QuoteId của báo giá; phiếu nhập tay / phiếu xuất tay
  để null. Backfill 1 lần lúc migration: phiếu XK có ghi chú "Tự sinh
  từ báo giá BG-xxxxxx" thì gán QuoteId theo mã báo giá đó; phiếu nào
  không khớp ghi chú thì để null (không đoán) — ghi rõ trong log
  migration có bao nhiêu phiếu không backfill được.

### V2-14-2. S16 Zalo Hub — màn mới trong sidebar

- **Vị trí sidebar:** thêm nút "Zalo Hub" sau "Hợp đồng", trước "Cài
  đặt" (`MainWindow.xaml`: giữa `NavContracts` và `NavSettings`).
  Sidebar thành 12 mục; Cài đặt vẫn là mục cuối cùng. Chỉ Quản lý/
  Admin thấy mục này (như S11/S14); Giám sát/Thợ không thấy.
- **Tiêu đề + mô tả 1 dòng (chuẩn P-1):** "Zalo Hub" — "Nhóm Zalo
  từng công trình — soạn sẵn tin nhắn để tự gửi bằng Zalo của mình."
  Mô tả này nói thẳng app không gửi thật, tránh hiểu lầm.
- **Bố cục 3 cột theo đúng demo (lưới 12: trái 4 / giữa 5 / phải 3),
  khoảng cách 16px, thẻ bo 8px lề trong 16px:**
  - **Trái — danh sách nhóm:** tiêu đề "Danh sách Nhóm Zalo (N)".
    Mỗi nhóm 1 hàng: tên nhóm (chữ 14px đậm), huy hiệu "N TV" (số
    thành viên), tin cuối (1 dòng, chữ phụ 13px, cắt "..." khi dài),
    "Cập nhật: dd/MM/yyyy HH:mm" (giờ tin cuối cùng). Nhóm đang chọn
    tô nền khác (như demo: nền xanh nhạt trên theme sáng → trên theme
    tối nhà mình dùng nền thẻ sáng hơn 1 bậc `#2A2F3F`, không thêm
    màu mới). Bấm nhóm → đổi khung chat giữa + cột thành viên phải.
    Không có nhóm nào: trạng thái trống "Chưa có nhóm Zalo nào." +
    nút chính "+ Tạo nhóm Zalo".
  - **Giữa — khung chat:** cao cố định 560px (như demo), chia 3 phần:
    đầu (tên nhóm + dòng "Đưa nhóm vào Quét & Nhắc: Bật/Tắt" + nút
    chính "Soạn Báo Cáo Tiến Độ"), giữa (danh sách bong bóng, cuộn
    dọc), cuối (ô nhập + nút "Soạn tin").
    - Bong bóng: tin mình soạn (Kind = Soạn tay/Mẫu/Báo cáo/Quét)
      nằm PHẢI, nền tím `#7C3AED` chữ trắng (màu hành động chính nhà
      mình — demo dùng xanh Zalo, KHÔNG lấy); tin Hệ thống nằm TRÁI,
      nền thẻ `#1E222D` viền `#2A2F3F`. Mỗi bong bóng: tên người soạn
      • giờ (HH:mm) ở dòng đầu, nội dung ở dưới (giữ xuống dòng).
      Mỗi bong bóng tin đã soạn có 2 nút nhỏ bên dưới: "Sao chép"
      (copy nội dung vào clipboard) và "Đánh dấu đã gửi" (chuyển
      State thành Đã gửi bằng Zalo; đã đánh dấu rồi thì nút này biến
      mất, thay bằng chữ nhỏ "✓ Đã gửi bằng Zalo"). Tin Hệ thống
      không có 2 nút này.
    - Ô nhập: placeholder "Nhập tin nhắn để soạn sẵn vào nhóm...".
      Bấm "Soạn tin" (hoặc Enter) thì tin được lưu vào khung chat
      (Kind = Soạn tay, State = Đã soạn), KHÔNG gửi đi đâu. Ô nhập
      trống thì nút mờ đi.
    - Nút "Soạn Báo Cáo Tiến Độ": mở hộp thoại soạn báo cáo (xem
      dưới). KHÔNG dùng chữ "Gửi" — app không gửi gì đi (theo nguyên
      tắc nhãn trung thực ở quyết 8).
  - **Phải — thành viên + mẫu nhắc:** tiêu đề "Thành viên Nhóm (N)"
    + nút phụ "+ Thêm" (mở hộp thêm thành viên). Mỗi thành viên 1
    hàng: tên (đậm), "vai trò • SĐT" (chữ phụ), nút chữ "Xóa" màu đỏ
    nhạt `#F87171` bên phải. Dưới là khối "Mẫu Nhắc việc Nhanh
    (1 chạm)" — 3 nút mẫu mặc định (xem V2-14-3) + nút phụ "Quản lý
    mẫu..." mở hộp quản lý mẫu.
- **Thanh trên Hub (như demo, đã đổi chữ cho trung thực):** tiêu đề
  "Điều phối Nhóm Zalo Dự án & Soạn Nhắc việc" + mô tả "Tạo nhóm riêng
  cho từng công trình, thêm nhân sự (Sale, KTS, Xưởng, Thợ, Khách) và
  soạn sẵn báo cáo tiến độ để tự gửi bằng Zalo." + 2 nút bên phải:
  "+ Tạo Nhóm Zalo Dự Án Mới" (nút chính tím) và "🔔 Quét & Nhắc Việc
  Quá Hạn" (nút phụ). KHÔNG có nút quét ở sidebar chung — quét là
  hành động của Zalo Hub, chỉ nằm trong Hub.
- **Tạo nhóm mới (hộp thoại):** ô nhập: chọn công trình (ComboBox,
  bắt buộc — nhóm gắn 1 công trình), tên nhóm (tự điền "[CT-yyyy]
  {tên công trình}" khi chọn công trình, sửa được), tên chủ đầu tư
  (tự điền từ báo giá/hợp đồng của công trình đó nếu có, sửa được),
  SĐT Zalo khách hàng (tự điền tương tự, sửa được). Không tự thêm
  thành viên nội bộ cố định như demo (demo hardcode 3 người + SĐT —
  sai với app thật, không có dữ liệu đó). Sau khi tạo: nhóm mới có 1
  thành viên duy nhất là khách hàng (vai trò Khách hàng, SĐT vừa
  nhập); quản lý tự thêm nhân sự bằng nút "+ Thêm". Tin Hệ thống đầu
  tiên trong khung chat: "🎉 Nhóm ... đã được tạo. Soạn tin nhắn ở
  đây rồi tự gửi bằng Zalo của mình." (không ghi "hệ thống sẽ tự động
  nhắc" như demo — app không tự động gì).
- **Thêm thành viên (hộp thoại):** họ tên (bắt buộc), vai trò
  (ComboBox đúng 5 lựa chọn), SĐT (bắt buộc, chỉ kiểm tra không trống
  — không kiểm tra định dạng SĐT thật trong vòng này). Lưu xong: thêm
  vào danh sách + ghi tin Hệ thống "➕ Đã thêm {tên} ({vai trò}) vào
  nhóm dự án."
- **Quét & Nhắc Việc Quá Hạn (nút trong Hub):** bấm thì quét việc
  CHƯA XONG có hạn xong < HÔM NAY (ngày thật của máy, không hardcode
  như demo) thuộc các công trình có nhóm Zalo với IncludeInScan =
  Bật. Mỗi việc quá hạn → soạn 1 tin vào khung chat của nhóm đó
  (Kind = Quét nhắc, State = Đã soạn) + 1 dòng ReminderLog. Nội dung
  tin (theo mẫu demo, đã bỏ chữ "TỰ ĐỘNG" vì quét là bấm tay):
  "🔔 [NHẮC VIỆC] Công việc "{tên việc}" (Hạn: dd/MM/yyyy) đang ở
  trạng thái "{trạng thái}". Nhờ @{người phụ trách} cập nhật tiến độ
  ngay!" Xong quét: hiện tóm tắt "Đã soạn N bản nháp nhắc cho M
  nhóm — mở từng nhóm để sao chép và tự gửi bằng Zalo." (không ghi
  "đã gửi" — chưa gửi gì). Không có việc quá hạn: "Không có đầu việc
  nào quá hạn cần nhắc." Quét chỉ soạn nháp, không tạo việc mới,
  không đổi trạng thái việc.
- **Soạn Báo Cáo Tiến Độ (hộp thoại, từ nút trong khung chat và từ
  nút header "+ Gửi Báo Cáo Tiến Độ Zalo" — đổi chữ thành "Soạn Báo
  Cáo Tiến Độ"):** chọn nhóm (ComboBox, mặc định nhóm đang mở) +
  ô nội dung (textarea, sửa được) ĐÃ ĐIỀN SẴN báo cáo sinh từ dữ liệu
  thật của công trình đó:
  ```
  📊 [BÁO CÁO TIẾN ĐỘ]
  Công trình: {tên công trình}
  • {tên việc 1}: {X}%
  • {tên việc 2}: {Y}%
  Tiến độ trung bình: {Z}%
  ```
  Danh sách việc: tối đa 10 việc, xếp theo 5 bước (Đo đạc → Sản
  xuất → Vận chuyển → Lắp đặt → Nghiệm thu) rồi theo ngày tạo; mỗi
  việc "• {tên việc}: {X}%" (X = % checklist của việc). Không có
  việc nào: 1 dòng "• Đang triển khai hồ sơ kỹ thuật & chuẩn bị vật
  tư xưởng." (câu dự phòng của demo, giữ nguyên). Bấm "Lưu vào nhóm":
  lưu tin vào khung chat (Kind = Báo cáo tiến độ, State = Đã soạn) +
  1 dòng ReminderLog, đóng hộp, hiện toast "Đã soạn báo cáo vào
  nhóm — sao chép rồi tự gửi bằng Zalo."

### V2-14-3. Mẫu nhắc 1 chạm — 3 mẫu mặc định (giữ nguyên chữ demo)

- **3 mẫu mặc định (seed bằng migration, đúng nguyên văn demo — kể
  cả emoji đầu dòng):**
  1. Tên nút: "⏰ Nhắc lịch đo đạc & chốt 3D" — Nội dung: "⏰ [NHẮC
     LỊCH ĐO ĐẠC] KTS & Giám sát vui lòng có mặt đúng giờ tại công
     trình để kiểm tra kích thước thực tế trước khi sản xuất."
  2. Tên nút: "🚚 Báo xuất xưởng & giao hàng" — Nội dung: "🚚 [THÔNG
     BÁO GIAO HÀNG] Xe tải xưởng đã xuất phát chở hàng nội thất tới
     công trình. Nhờ đội lắp đặt chuẩn bị mặt bằng!"
  3. Tên nút: "💰 Nhắc thanh toán theo tiến độ" — Nội dung: "💰 [NHẮC
     THANH TOÁN ĐỢT 2] Hàng nội thất đã hoàn thiện 100% tại xưởng,
     kính nhờ Quý khách thanh toán đợt 2 để tiến hành lắp đặt."
- **Hành vi khi bấm 1 mẫu:** soạn ngay 1 tin vào khung chat của nhóm
  đang mở (Kind = Mẫu nhắc, State = Đã soạn, Sender = tên mẫu) + 1
  dòng ReminderLog. Không mở hộp xác nhận, không mở ô sửa — đúng
  nghĩa "1 chạm". Người dùng đọc lại tin trong khung chat rồi bấm
  "Sao chép" để tự gửi bằng Zalo của mình.
- **Giới hạn trung thực (ghi rõ trong thiết kế, không giấu):** nội
  dung mẫu là chữ CỐ ĐỊNH, app không tự điền số đợt/số tiền/tên khách
  vào trong mẫu ở vòng này (không có placeholder). Mẫu 3 ghi "đợt 2"
  và "100%" — nếu công trình đang ở đợt khác hoặc chưa xong 100% thì
  người dùng phải sửa mẫu (xem dưới) hoặc soạn tay. Trong khối mẫu
  có 1 dòng chú thích nhỏ (chữ phụ 13px): "Kiểm tra lại nội dung
  trước khi gửi — số đợt/số tiền trong mẫu là chữ mặc định." Điền
  tự động theo hợp đồng (số đợt, số tiền đợt) để vòng sau.
- **Quản lý mẫu (hộp thoại từ nút "Quản lý mẫu..."):** danh sách mẫu
  (tên + nội dung, mỗi mẫu có nút "Sửa" và "Xóa"), nút "+ Thêm mẫu
  mới" (tên ngắn + nội dung, cả 2 bắt buộc), nút phụ "Khôi phục mẫu
  mặc định" (đưa lại 3 mẫu demo nếu đã xóa/sửa — chỉ khôi phục mẫu
  nào đang thiếu, không ghi đè mẫu người dùng đã sửa). Xóa mẫu mặc
  định: cho xóa (không khóa); xóa xong vẫn khôi phục được bằng nút
  trên. Mẫu do người dùng thêm: sửa/xóa như mẫu mặc định.
- **Quyền:** mẫu nhắc là dữ liệu dùng chung toàn app (không theo
  nhóm) — chỉ Quản lý/Admin sửa/thêm/xóa (cùng quyền với Zalo Hub).

### V2-14-4. S13 khối "Tính nhanh" — máy tính BOM

- **Vị trí:** khối mới trong S13, nằm GIỮA bảng dòng BOM và khối
  "Nhu cầu mua" đã có (thứ tự đọc: dòng BOM → ước tính nhanh → nhu
  cầu đã lưu). Tiêu đề khối: "Tính nhanh vật tư" + mô tả 1 dòng:
  "Nhập % hao hụt chung để ước tính nhu cầu — phiếu XK tạo theo
  định mức đã lưu (xem ghi chú dưới bảng)."
- **Ô nhập duy nhất:** "% hao hụt chung" (ô số, 0–100, tối đa 2 chữ
  số thập phân, placeholder "Để trống = dùng % hao hụt đã lưu từng
  dòng"). Đổi số là tính lại bảng xem trước ngay, không có nút
  "Tính" (theo chuẩn S7: đổi là tính lại ngay). KHÔNG có ô "tổng
  m²" (app không có số đó — lượng tinh lấy từ từng dòng BOM đã có),
  KHÔNG có ô chọn công trình/báo giá (S13 đã mở đúng 1 báo giá).
- **Hộp công thức (thay hộp công thức demo):** ghi đúng quy tắc BOM
  V2 đã chốt (mục V2-5), KHÔNG ghi số 1,35/12m/4 cặp:
  "Định mức = Lượng tinh × (1 + % hao hụt). % hao hụt mặc định theo
  nhóm: Gỗ 10% · Phụ kiện 0% · Sơn 4% · Keo 5% · Điện nước 5% ·
  Khác 0% (sửa được từng dòng)."
- **Bảng xem trước (cùng cột với khối "Nhu cầu mua"):** Vật tư ·
  Định mức (ước tính) · Tồn kho · Đủ/Thiếu. Định mức ước tính = Σ
  theo mã vật tư của (lượng tinh × (1 + % hao hụt)) — với % hao hụt
  = số vừa nhập (áp cho TẤT CẢ dòng) hoặc % đã lưu từng dòng (khi
  để trống). Tồn kho = tồn hiện tại của vật tư (tồn đầu + nhập −
  xuất). Đủ/Thiếu: định mức ≤ tồn → "Đủ" (xanh lá); định mức > tồn
  → "Thiếu {số còn thiếu}" (vàng/đỏ theo mức cảnh báo S8). Bảng xem
  trước là ƯỚC TÍNH, không ghi gì vào DB khi đổi số.
- **Nút "Tạo phiếu XK" (nút chính tím của khối — S13 chưa có nút
  chính riêng, nút này là nút chính của khối Tính nhanh):**
  - **Điều kiện bật:** báo giá đã có dự án liên kết (ProjectId !=
    null — tức đã "Tạo dự án" ở V2-4, đã có việc để gắn phiếu; phiếu
    XK bắt buộc gắn việc: `StockSlip.TaskId` bắt buộc). Chưa có dự
    án: nút mờ + ghi chú "Báo giá chưa tạo dự án — bấm 'Tạo dự án'
    ở S11/S12 trước (mục V2-4), rồi mới tạo phiếu xuất kho cho các
    việc của dự án." Nhu cầu còn lại = 0 cho mọi vật tư: nút mờ +
    ghi chú "Đã xuất đủ theo định mức hiện tại."
  - **Nhu cầu còn lại (chống xuất trùng):** với mỗi mã vật tư, nhu
    cầu còn lại = tổng định mức (theo % hao hụt đang dùng trong bảng
    xem trước) − Σ số lượng phiếu XK đã tạo từ báo giá này
    (`StockSlips.QuoteId = báo giá hiện tại`, xem V2-14-1). Chỉ tạo
    phiếu cho phần còn lại; vật tư nào còn lại ≤ 0 thì bỏ qua, hiện
    "Đã xuất đủ" trong bảng xem trước.
  - **Hộp xác nhận (theo mẫu V2-4):** liệt kê phiếu sẽ tạo (vật tư
    × số lượng × việc gắn — việc gắn = việc của nhóm chứa dòng BOM
    đầu tiên của vật tư đó, đúng quy tắc V2-4) + số vật tư thiếu sẽ
    vào "Cần mua" + 1 dòng cảnh báo NẾU đã nhập % hao hụt chung:
    "Áp dụng {X}% hao hụt cho tất cả dòng BOM của báo giá này rồi
    mới tạo phiếu." 2 nút [Hủy] [Tạo phiếu] (nút chính tím là "Tạo
    phiếu", focus mặc định ở "Hủy" như N10).
  - **Khi bấm "Tạo phiếu":** 1 transaction — (a) NẾU đã nhập % hao
    hụt chung thì ghi % đó vào tất cả dòng BOM của báo giá (để BOM
    khớp với phiếu vừa tạo); (b) với mỗi vật tư: tồn ≥ nhu cầu còn
    lại → tạo phiếu XK (`CreateSlipTx`, ghi chú "Tự sinh từ báo giá
    {mã}", ghi QuoteId); tồn < nhu cầu còn lại → ghi đề xuất Thiếu
    với TỔNG nhu cầu còn lại (không phải số còn thiếu — đúng quy
    ước V2-4: Cần mua ở S8 tự tính số còn thiếu = tổng cần − tồn;
    ghi số còn thiếu sẽ khiến Cần mua trừ tồn 2 lần); nếu đã có đề
    xuất Thiếu cho cùng việc + vật tư từ báo giá này thì CẬP NHẬT
    số lượng, không tạo dòng mới. (c) Ghi audit "tạo phiếu XK từ
    máy tính BOM". Xong: toast "Đã tạo N phiếu XK, M vật tư thiếu
    vào Cần mua." + bảng xem trước tải lại (phần đã xuất hiện
    "Đã xuất đủ").
  - **Không làm trong vòng này:** tạo phiếu XK khi chưa có dự án;
    sửa/xóa phiếu XK từ khối Tính nhanh (sửa phiếu ở S9/S10 như
    hiện tại); xuất kho vượt tồn (quy tắc cứng V1.3, giữ nguyên).

### V2-14-5. S7 Dashboard — hàng KPI 4 thẻ + khối nhật ký nhắc

- **Hàng KPI (mới, trên cùng của S7, trước lưới 6 biểu đồ):** 4 thẻ
  trong 1 hàng (Grid 4 cột, cách nhau 16px), mỗi thẻ cao ~110px
  (nhỏ gọn — khác thẻ biểu đồ 260px), cùng style thẻ nhà (bo 8px,
  lề trong 16px, viền `#2A2F3F`, hover đổi viền như ChartCard).
  Dưới ~900px chuyển 2 cột × 2 hàng (cùng breakpoint với lưới biểu
  đồ, `ApplyResponsiveLayout` mở rộng sang hàng KPI). Mỗi thẻ: nhãn
  (13px chữ phụ) + số lớn (24px đậm, màu chữ chính `#F2F4F8`) +
  dòng dưới (13px). Bấm thẻ (chuột hoặc focus + Enter) thì
  drill-down sang màn chi tiết (như drill-down biểu đồ đã có).
  - **KPI 1 — "Doanh thu hợp đồng đã ký":** số = Σ `Contract.
    TotalValue` với Status ∈ {DaKy, HoanTatThanhToan} (giá trị hợp
    đồng = tổng cộng báo giá, không nhập tay — mục V2-7). Dòng dưới:
    "{N} hợp đồng đang triển khai" (N = số hợp đồng DaKy). Không có
    hợp đồng nào: số "0đ", dòng dưới "Chưa có hợp đồng đã ký".
    Drill-down → S14 Hợp đồng.
  - **KPI 2 — "Nhóm Zalo đang hoạt động":** số = số nhóm Zalo đã tạo
    trong app. Dòng dưới (trung thực, không ghi "tự động"): "Soạn
    sẵn tin nhắn — tự gửi bằng Zalo". Không có nhóm: số "0", dòng
    dưới "Chưa có nhóm Zalo". Drill-down → S16 Zalo Hub.
  - **KPI 3 — "Vật tư dưới định mức":** số = số mã vật tư có trạng
    thái tồn ∈ {Hết hàng, Nguy cấp, Tồn thấp} theo đúng quy tắc 2
    mức cảnh báo S8 (tồn = 0 → Hết hàng; 0 < tồn ≤ mức nguy cấp →
    Nguy cấp; mức nguy cấp < tồn ≤ mức cảnh báo → Tồn thấp).
    KHÔNG hiện "giá trị tồn kho" ở đâu trên thẻ (quyết 2). Dòng
    dưới: liệt kê các loại còn > 0, theo thứ tự Hết hàng → Nguy cấp
    → Tồn thấp, VD "2 mã Hết hàng · 1 mã Nguy cấp · 3 mã Tồn thấp"
    (màu đỏ nhạt `#F87171` khi có mã dưới định mức); tất cả = 0 thì
    dòng dưới "✓ Tồn kho an toàn" (xanh lá `#22C55E`). Drill-down
    → S8 Kho.
  - **KPI 4 — "Tiến độ thi công trung bình":** số = trung bình %
    tiến độ theo dự án (mỗi dự án = % checklist như BĐ5 S7; chỉ tính
    dự án có việc — dự án chưa có việc không tính). Dòng dưới: "{N}
    việc quá hạn" (màu đỏ nhạt `#F87171` khi N > 0) hoặc "Không có
    việc quá hạn" (xanh lá). Không có dự án nào có việc: số "—",
    dòng dưới "Chưa có dự án". Drill-down → S4 Dự án.
  - **Lọc:** KPI 1, KPI 2, KPI 4 theo bộ lọc Dự án của S7 (khi chọn
    1 dự án: doanh thu = hợp đồng của dự án đó; nhóm Zalo = nhóm
    của dự án đó; tiến độ = dự án đó). KPI 3 bỏ qua bộ lọc (tồn kho
    là toàn xưởng). Bộ lọc Người làm / Khoảng ngày không ảnh hưởng
    KPI nào (KPI không phải dữ liệu việc theo ngày). Dòng trạng thái
    nhỏ của S7 vẫn ghi giờ tính như hiện tại.
- **Khối "Tiến độ công trình trọng điểm" (như demo):** KHÔNG làm
  khối mới — BĐ5 "Tiến độ theo dự án" trong 6 biểu đồ S7 đã là khối
  này (mỗi dự án 1 thanh tiến độ + % + drill-down). Ghi rõ để Đội
  Code không làm trùng.
- **Khối "Nhật ký nhắc gần đây" (mới, cuối S7, sau lưới 6 biểu đồ,
  rộng toàn bộ, trong cùng ScrollViewer):** tiêu đề "Nhật ký nhắc
  gần đây" + nút phụ "Mở Zalo Hub →" ở góc phải tiêu đề. Hiện 5
  dòng `ReminderLog` mới nhất (toàn app, không theo bộ lọc S7).
  Mỗi dòng: giờ (HH:mm dd/MM) + tên nhóm + loại (Mẫu nhắc / Báo cáo
  tiến độ / Quét nhắc) + tóm tắt (dòng đầu nội dung, tối đa 80 ký
  tự) + trạng thái ("Đã soạn" / "✓ Đã gửi bằng Zalo" — lấy từ tin
  nhắn trỏ tới). Bấm 1 dòng → mở S16 Zalo Hub với nhóm đó đang
  chọn. Chưa có dòng nào: trạng thái trống "Chưa có nhắc việc nào —
  bấm 1 mẫu nhắc trong Zalo Hub để soạn tin đầu tiên." (không có
  nút trong khối này — nút chính nằm ở Zalo Hub).

### V2-14-6. Quyền, Web, trạng thái trống/lỗi, nghiệm thu

- **Quyền:** Zalo Hub + mẫu nhắc + máy tính BOM chỉ Quản lý/Admin.
  Thợ/Giám sát không thấy mục "Zalo Hub" trong sidebar, không thấy
  khối "Tính nhanh" trong S13 (S13 vốn chỉ Quản lý/Admin), không
  thấy nút quản lý mẫu. Hàng KPI + khối nhật ký trên S7: Quản lý/
  Admin thấy đủ 4 thẻ; Giám sát/Thợ thấy S7 như hiện tại (6 biểu đồ,
  không có hàng KPI, không có khối nhật ký — vì KPI 1/2 là dữ liệu
  bán hàng/khách hàng).
- **Web (điện thoại):** vòng này CHỈ làm WPF. Zalo Hub không có trên
  Web (mục sidebar ẩn trên Web); S7 Web giữ nguyên như hiện tại
  (không thêm hàng KPI, không thêm khối nhật ký); S13 Web giữ nguyên
  (chỉ xem). Ghi rõ để không ai tự mở rộng sang Web trong vòng này.
- **Trạng thái trống (chuẩn nhà: 1 câu + 1 nút):** Zalo Hub chưa có
  nhóm: "Chưa có nhóm Zalo nào." + nút "+ Tạo nhóm Zalo". Nhóm chưa
  có tin nhắn: "Chưa có tin nhắn — soạn tin nhắn đầu tiên hoặc bấm
  1 mẫu nhắc." (không nút). Khối mẫu trống (đã xóa hết): "Chưa có
  mẫu nhắc nào." + nút "Khôi phục mẫu mặc định". S13 chưa có dòng
  BOM: khối Tính nhanh hiện ghi chú "Chưa có dòng BOM — thêm vật tư
  vào định mức trước (mục V2-5)." và nút "Tạo phiếu XK" mờ.
- **Trạng thái lỗi (chuẩn nhà: giữ tiêu đề, ghi đúng lỗi, nút "Thử
  lại"):** tải nhóm/tin nhắn/KPI lỗi → giữ tiêu đề màn, hiện câu lỗi
  thật (VD "Không mở được cơ sở dữ liệu."), nút "Thử lại" tải lại
  cả màn. Sao chép thất bại (clipboard bị khóa): toast "Không sao
  chép được — thử lại." (không im lặng).
- **Không làm trong vòng này (ghi rõ để không mở rộng):** gửi Zalo
  thật / webhook / bot / tự động gửi (V2.1+ OA/ZNS); xóa nhóm Zalo;
  placeholder tự điền trong mẫu nhắc (số đợt/số tiền/tên khách);
  tạo nhóm tự động khi ký hợp đồng (như demo); Zalo Hub trên Web;
  giá trị tồn kho (đã bỏ theo quyết 2); dùng số 1,35/12m/4 cặp của
  demo làm công thức.

### Nghiệm thu vòng tính năng từ demo (cho Kiểm thử độc lập)

- S16: sidebar thành 12 mục, "Zalo Hub" nằm giữa "Hợp đồng" và "Cài
  đặt"; thợ/giám sát không thấy mục này; 3 cột đúng tỉ lệ 4/5/3;
  tạo nhóm → nhóm mới có đúng 1 thành viên là khách hàng + tin Hệ
  thống đầu tiên đúng chữ; thêm/xóa thành viên đúng; bấm mẫu → tin
  xuất hiện trong khung chat (State = Đã soạn) + 1 dòng ReminderLog;
  "Sao chép" copy đúng nội dung; "Đánh dấu đã gửi" đổi trạng thái;
  không có lời nào trong Hub ghi "đã gửi" khi chưa đánh dấu.
- Quét & Nhắc: tạo 1 việc quá hạn (hạn hôm qua) + 1 việc chưa quá
  hạn → quét chỉ soạn nháp cho việc quá hạn, vào đúng nhóm của công
  trình đó; nhóm tắt "Đưa nhóm vào Quét & Nhắc" thì không được quét;
  tóm tắt sau quét ghi "Đã soạn N bản nháp", không ghi "đã gửi".
- Soạn báo cáo: báo cáo sinh đúng từ việc thật của công trình (tên
  việc + % checklist đúng, tối đa 10 việc, đúng thứ tự 5 bước);
  công trình chưa có việc thì hiện đúng 1 dòng dự phòng của demo.
- Mẫu: 3 mẫu mặc định đúng nguyên văn demo (kể cả emoji); sửa/xóa/
  thêm mẫu được; xóa hết rồi "Khôi phục mẫu mặc định" đưa lại đủ 3.
- S13 Tính nhanh: nhập % hao hụt chung → bảng xem trước đổi ngay;
  để trống → dùng % đã lưu từng dòng; hộp công thức ghi đúng quy
  tắc V2-5, không có số 1,35/12m/4 cặp; báo giá chưa tạo dự án thì
  nút "Tạo phiếu XK" mờ + đúng ghi chú; tạo phiếu lần 1 đúng số
  lượng (đủ tồn → phiếu XK gắn đúng việc, thiếu → Cần mua đúng số);
  tạo lần 2 không xuất trùng (phần đã xuất hiện "Đã xuất đủ").
- S7: hàng KPI 4 thẻ đúng số thật (doanh thu = Σ TotalValue DaKy +
  Hoàn tất; nhóm Zalo = số nhóm; dưới định mức = đếm đúng 3 mức S8;
  tiến độ = trung bình theo dự án); thẻ không có chữ "giá trị tồn
  kho" ở đâu; bấm thẻ drill-down đúng màn; lọc Dự án đổi KPI 1/2/4,
  KPI 3 không đổi; khối nhật ký hiện đúng 5 dòng mới nhất, bấm dòng
  mở đúng nhóm trong S16.
