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
  3. **Cầu nối InteriorERP (P3):** trạng thái cầu nối (chưa nối ở V1 —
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
| Trạng thái tải / lỗi | Đang tải: 1 dòng "Đang tải…" + thanh tiến độ. Tải lỗi: giữ tiêu đề, hiện câu "Không tải được dữ liệu — Thử lại" + nút "Thử lại". Không bao giờ hiện lỗi lặng lẽ thành "không có dữ liệu". |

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

## 8. Cầu nối sang InteriorERP (P3 — giữ chung từ V1, gộp sau)

Thiết kế giữ chung khái niệm để sau này gộp không làm lại:

| Khái niệm | Task Tracker Pro (V1) | Module Giao việc InteriorERP | Ghi chú cho đội code |
|---|---|---|---|
| Mã việc | `TT-000001` | `NV-000001` | V1 dùng mã riêng; cầu nối map 1–1 qua trường mã ngoài, không đổi mã đã có |
| Trạng thái | Mới / Đang làm / Chờ nghiệm thu / Hoàn thành / Hủy | Todo / InProgress / Done / Cancelled | Map: Mới=Todo, Đang làm=InProgress, Hoàn thành=Done, Hủy=Cancelled. "Chờ nghiệm thu" là trạng thái mới, không có bên Giao việc — khi xuất sang ERP thì map tạm thành InProgress + cờ "chờ nghiệm thu", ghi rõ trong file xuất |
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

*Hết bản thiết kế. Chỉ làm thiết kế + tài liệu, không viết code.
Bàn giao qua Giám đốc để trình Chủ tịch Trần duyệt.*
