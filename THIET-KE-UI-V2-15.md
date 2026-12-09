# THIẾT KẾ UI — SPEC VIẾT LẠI V2-15 (file spec riêng)

- **Ngày:** 09/12/2026 — việc 97, theo lệnh Giám đốc (handoff 10:29).
- **Đầu vào:** `NGHIEN-CUU-LAI-95.md` (290 dòng, đã bổ sung việc 96 — Giám đốc đã đọc toàn bộ; kiểm chứng DU-LIEU-93: 42/44 đúng, loại D2, sửa H6 thành ~20 dòng; phát hiện mới J1–J14; bảng xếp hạng §4 hạng 1–20 + bảng 96-1–96-11; Q3 bảng LICENSE §7.2).
- **Phạm vi vòng này:** hạng 1–15 + bảng 96-1–96-11 (đích V1.2 + spec viết lại). Hạng 16–20 theo phiên bản đã ghi (V2/V2.1+) — chỉ ghi hướng, **không thiết kế chi tiết** trong vòng này (xem §G).
- **Vị trí file:** file spec riêng này thay thế `THIET-KE-UI.md` cho phạm vi trên. File `THIET-KE-UI.md` (2.430 dòng) giữ nguyên làm **hồ sơ bản đã ship (V1–V2-14)** — mọi hành vi không đổi trong vòng này vẫn theo file cũ, xem §F.
- **Chỉ viết spec — không sửa code, không đẩy main.** Giám đốc duyệt spec rồi giao Code làm 1 mạch lớn; Kiểm thử kiểm 1 lần.

## Quyết đã có (áp dụng trong spec này, không bàn lại)

| Quyết | Nội dung | Nguồn |
|---|---|---|
| Q1 | **Theme sáng, mặc định sáng, giữ tối làm tùy chọn** (chuyển theme trong S6, áp dụng khi khởi động lại app) | Trợ lý quyết 09/12 |
| Q2 | **Bo góc thẻ 12px** | Trợ lý quyết 09/12 |
| Q3 | **Giữ OxyPlot cho biểu đồ S7** — MIT thuần (LICENSE blob `bba637ad`, .nuspec MIT, đã duyệt V1.2, đang dùng 2.2.0 cho 6 PlotView). LiveCharts2 MIT theo LICENSE (blob `57afcafa`) nhưng **không chọn** (OxyPlot đã có trong build và đủ; có vướng "fair-code addendum" ngoài LICENSE nên không chắc). LiveCharts v0 không phải ứng viên. | Trợ lý chốt chính thức 09/12; bảng §7.2 nghiên cứu 95 |
| N8 | S12 giữ nút ↑/↓ đổi thứ tự (không kéo-thả) | Giám đốc quyết 08/12 |
| V2-14 | Hàng KPI S7 + S16 Zalo Hub + khối Tính nhanh S13 đã thiết kế xong cho 2.1.0 — **không thiết kế lại**, chỉ xác nhận có trong 2.1.0 | Giám đốc duyệt 09/12 05:40 |
| D2 | **Đã loại, không sửa:** nút chế độ [Danh sách \| Pipeline] S11 CÓ đổi style (Refresh() đặt nút đang chọn thành PrimaryButton tím) — kết luận "không biết đang ở chế độ nào" là sai | Việc 96 kiểm chứng bằng code |

## Nợ cũ — spec mới dọn sạch, không mang sang (hạng 14–15)

| Nợ trong `THIET-KE-UI.md` | Xử lý trong spec này |
|---|---|
| §8 cầu nối ERP cũ (dòng 375–393) + nhóm S6 "Cầu nối ERP cũ (P3)" | **Xóa hẳn.** P3 hết hiệu lực theo lệnh Chủ tịch 06/12. S6 không còn nhóm này; file spec mới không có §8. (J14 xác nhận bằng code: nhóm + 2 nút JSON vẫn còn trong SettingsView — xóa cả hai nút.) |
| V1.1-10 ghi "không làm kho/báo giá trong TTP, chỉ cầu nối đọc ở V2 theo P3" | **Xóa câu đó.** Kho (V1.3) và báo giá/hợp đồng (V2) làm trong TTP theo lệnh 06/12. |
| V2-3 VAT ghi "không ghi số mặc định" | **Sửa theo quyết Giám đốc 08/12:** VAT mặc định **10%** (sửa được từng báo giá); đặt cọc mặc định **50%** khi ký + 50% khi nghiệm thu (sửa được từng đợt); cờ "Trễ" Gantt khi thực tế thấp hơn kế hoạch **trên 10 điểm phần trăm**; mã `BG-000001` / `HD-000001`; hạn việc tạo từ báo giá = **ngày tạo + 30 ngày**; % hao hụt mặc định theo nhóm: Gỗ 10%, Phụ kiện 0%, Sơn 4%, Keo 5% (tạm), Điện nước 5% (tạm), Khác 0% — tất cả sửa được từng dòng. |
| "Cần mua" 2 định nghĩa (V1.3-2 chỉ tồn = 0; V1.3-6 cả thiếu một phần) | **Thống nhất theo quyết 08/12:** hiện cả thiếu một phần. Số còn thiếu = tổng cần − tồn. (U-S8-2) |
| Chưa chốt: giới hạn dung lượng ảnh, ngưỡng nhắc sao lưu, phạm vi "việc ẩn", thư viện biểu đồ | Thư viện biểu đồ **đã chốt: OxyPlot (Q3)**. Ba điểm còn lại chốt trong spec này: ảnh nén **~500KB–1MB/ảnh** (giữ đề xuất đã duyệt ở V1); nhắc sao lưu **7 ngày** (giữ đề xuất); "việc ẩn" = **chỉ giai đoạn thi công thô** (giữ đề xuất). |

---

# A. HỆ THỐNG THIẾT KẾ v3 (áp dụng toàn app, thay hệ thống cũ)

## A1. Theme — sáng mặc định, tối là tùy chọn (Q1)

Bảng màu sáng lấy từ demo đã kiểm chứng (demo dùng slate: nền `bg-slate-50`, thẻ `bg-white`, viền `border-slate-200`, chữ phụ `text-slate-500`) — giữ tím `#7C3AED` làm màu thương hiệu duy nhất cho hành động chính.

| Token | Sáng (mặc định) | Tối (tùy chọn, giữ nguyên hệ cũ) |
|---|---|---|
| Nền app | `#F8FAFC` | `#0F1117` |
| Nền thẻ | `#FFFFFF` | `#1E222D` |
| Viền thẻ | `#E2E8F0` | `#2A2F3F` |
| Chữ chính | `#0F172A` | `#F2F4F8` |
| Chữ phụ | `#64748B` | `#C6CBD8` |
| Nút chính (tím) | `#7C3AED`, chữ trắng (5,7:1) | `#7C3AED`, chữ trắng (5,7:1) |
| Cyan (tiến độ/trạng thái) | tô: `#06B6D4` · chữ: `#0E7490` | tô + chữ: `#06B6D4` (6,54:1) |
| Vàng (cảnh báo) | tô: `#F59E0B` · chữ: `#B45309` | tô + chữ: `#F59E0B` (7,4:1) |
| Đỏ (nguy hiểm/quá hạn) | tô: `#EF4444` · chữ: **`#DC2626`** | tô: `#EF4444` · chữ: **`#F87171`** (5,74:1) |
| Xanh lá (thành công) | tô: `#22C55E` · chữ: `#15803D` | tô + chữ: `#22C55E` (6,97:1) |
| Nền mờ chip | cyan `#ECFEFF` · vàng `#FFFBEB` · đỏ `#FEF2F2` · xanh `#F0FDF4` | giữ nền mờ hiện có |
| Nền cột Kanban S2 | `#EDEFF2` (tối hơn thẻ) | `#0F1117` (= nền app, thẻ nổi lên bằng viền) |

**Quy tắc chữ màu (áp dụng cả 2 theme):** chữ màu chỉ dùng màu "chữ" trong bảng trên (sáng: `#0E7490`/`#B45309`/`#DC2626`/`#15803D`; tối: `#06B6D4`/`#F59E0B`/`#F87171`/`#22C55E`). **Không bao giờ** dùng màu tô (`#06B6D4`, `#F59E0B`, `#EF4444`, `#22C55E`) làm màu chữ trên nền sáng — tương phản dưới 4,5:1. Màu tô chỉ dùng cho fill cột/bar/chip nền.
**Chữ đỏ toàn app (96-5):** mọi chỗ dùng `#EF4444` làm chữ (TaskRow, 2 cảnh báo S3, S10, S15, S14, S8, 2 hộp thoại MaterialDetailDialog/ImportDialog, nút xóa dữ liệu mẫu S6) đổi sang **RedText theo theme** (`#DC2626` sáng / `#F87171` tối) — sửa 1 lần toàn app, như Dashboard đã sửa ở việc 72. `#EF4444` chỉ còn dùng cho tô/fill.

## A2. Bo góc — thẻ 12px (Q2)

| Thành phần | Bo góc |
|---|---|
| Thẻ (card) | **12px** |
| Nút, ô nhập, dropdown, DatePicker | 8px |
| Chip trạng thái (StatusChip) | 12px (dạng pill, giữ) |
| Badge nhỏ, chip vật tư | 6px |
| Drawer/sheet (Web) | 16px (chỉ bo phía trên, giữ) |

Web thống nhất theo cùng bảng này (sửa H3: chip 4px → 6px, tab/nút/stat 6px → 8px, thẻ 10px → 12px, drawer giữ 16px).

## A3. Thang chữ — 13/14/16/22, sàn 13px (96-7, J6)

| Vai trò | Cỡ | Ghi chú |
|---|---|---|
| Tiêu đề màn hình | 22px bold | S0–S16, giữ |
| Tiêu đề thẻ | 16px bold | giữ |
| Chữ thường (body) | 14px | **15px rải rác (S6, S14, hộp thoại) quy về 14px; dòng nhấn dùng 16px bold** (J6) |
| Chữ phụ, nhãn trục, dòng meta, nhãn cột | 13px | **sàn tối thiểu — không dùng 12px ở đâu** (nhãn tuần Gantt 12px → 13px, J5; badge Zalo 12px → 13px; chữ trong bong bóng chat 12px → 13px) |
| Số KPI | 24px bold | giữ (hàng KPI S7) |
| Số lớn S0 | 36px bold | giữ (3 thẻ số S0) |

**Không copy chữ 12px dày đặc của demo** (`text-xs` 68 lần) — giữ sàn 13px của TTP.

## A4. Khoảng cách — chuẩn chung + điền riêng từng màn (hạng 6)

Chuẩn chung: lề trang 24px; lề trong thẻ 16px; khoảng giữa thẻ 16px; khoảng giữa các khối trong màn 24px; khoảng giữa các dòng trong thẻ 8px. Mật độ riêng từng màn ghi ở §C (mỗi màn có bảng số của mình) — không để Code tự chọn.

## A5. Nút — thêm style nút nhỏ (96-3, nguyên nhân gốc của E1/C2/G3/G4/G5/I10)

Toàn app trước đây không có style nút nhỏ nên mọi hành động inline trong thẻ/dòng đều bị đội lên 48px. Thêm 2 style mới:

| Style | Cao | Chữ | Lề ngang | Dùng cho |
|---|---|---|---|---|
| **PrimaryButton** (giữ) | 48px | 14px | 24px | Nút chính duy nhất mỗi màn |
| **SecondaryButton** (giữ) | 48px | 14px | 24px | Nút phụ cấp màn (hủy, quay lại) |
| **CompactButton** (mới) | **32px** | 14px | 12px | Nút inline trong thẻ/dòng: ↑/↓ S12, "Mở Zalo Hub →", "+ Thêm", "Sao chép", "Đánh dấu đã gửi", "Kiểm tra kho", "Thu gọn/Mở rộng", "Đóng chi tiết" |
| **TextButton** (giữ, có màu) | 32px | 14px | 8px | Hành động chữ trong dòng: "Xóa bộ lọc", "Xem tất cả" |
| **DangerTextButton** | 32px | 14px đỏ | 8px | **Chỉ cho xóa/hủy dữ liệu** — không dùng cho hành động trung tính (J4: "Thu gọn/Mở rộng" S8 và "Đóng chi tiết" S14 đổi sang TextButton trung tính) |

**Quy tắc "tối đa 1 nút chính mỗi màn" giữ nguyên** — CompactButton/TextButton không tính là nút chính. Nút ↑/↓ S12 dùng CompactButton 32×32 (không còn MinWidth 120px — đó là gốc lỗi E1).

**Thứ tự nút trong hộp thoại (J11 — quyết Giám đốc 09/12, bổ sung sau khi duyệt spec): thống nhất mọi hộp thoại — nút chính trước, nút phụ/hủy sau.** Áp dụng cho MaterialDialog (đã đúng mẫu [Lưu vật tư][Hủy] — giữ), BaselineConfirmDialog ([Hủy][Chốt lại] → đổi thành [Chốt lại][Hủy]) và QuickCalcConfirmDialog ([Hủy][Tạo phiếu] → đổi thành [Tạo phiếu][Hủy]).

## A6. Hàng lọc — 1 mẫu chung cho toàn app (96-2)

4 màn S7/S11/S1/S9 cùng lỗi: StackPanel ngang không wrap, tràn và cắt nút "Xóa bộ lọc". **Mẫu chung (viết 1 lần, dùng cho mọi màn có lọc):**

- Dùng `WrapPanel`, khoảng ngang 12px, khoảng dọc giữa 2 hàng 8px.
- Cỡ ô: ô tìm kiếm 220px; dropdown 200px; DatePicker 150px; checkbox giữ nguyên.
- Nút "Xóa bộ lọc" là **TextButton**, luôn là phần tử cuối cùng của hàng lọc (tự xuống hàng 2 khi hết chỗ).
- Số lượng kết quả (VD "12 việc") hiện ở cuối hàng lọc, 13px TextSub.
- Kiểm chứng: S8 (~887px) và S15 (~780px) đã vừa — giữ nguyên, không đổi.

## A7. Trạng thái trống / lỗi / tải — mẫu chung + điền riêng từng màn (hạng 8)

Mẫu chung (§5 cũ) giữ: trạng thái trống = 1 câu + 1 nút; lỗi = giữ tiêu đề, ghi đúng lỗi, nút "Thử lại"; không hiện lỗi lặng lẽ thành "không có dữ liệu"; tải = skeleton (không xoay vòng chung chung). **Điền riêng từng màn** ở §C cho S1, S2, S3, S4, S14, S15 (các màn còn lại đã có trong thiết kế cũ — giữ).

## A8. Quy tắc số / ngày / tiền — giữ, sửa 15px

Giữ toàn bộ quy tắc cũ: số lượng/phần trăm không thập phân (trừ số lượng kho/BOM tối đa 2 chữ số thập phân, bỏ số 0 thừa); ngày `dd/MM/yyyy`, giờ `HH:MM`; tiền VNĐ dấu phân cách hàng nghìn, không thập phân, hậu tố "đ". **Tổng tiền S12 dùng 15px → 14px** (E3, theo thang chữ §A3).

## A9. Icon — vector + nhãn, không emoji

Giữ icon + nhãn cho mọi nút/nav. **Ngoại lệ duy nhất: tên 3 mẫu nhắc S16 giữ nguyên chữ demo (có emoji) theo quyết đã chốt** — ghi rõ là ngoại lệ, không phải quy tắc. Nút "🔔 Quét & Nhắc Việc Quá Hạn" **bỏ emoji** → "Quét & Nhắc Việc Quá Hạn" (G6).

---

# B. KHUNG CHUNG (MainWindow, top bar, sidebar)

## B1. Cửa sổ (96-8/A1)

- Kích thước mặc định **1280×720** (cũ 1280×800 cao hơn màn 1366×768 nên cắt nội dung).
- `MinWidth 1024`, `MinHeight 640`; cho phép maximize; mọi màn cuộn dọc bên trong (ScrollViewer) — không màn nào được cắt nội dung ở kích thước tối thiểu.
- Tiêu đề cửa sổ: "Task Tracker Pro — {Tên màn hình}".

## B2. Thanh trên (top bar, cao 56px)

- Trái: tên màn + mô tả 1 dòng (13px TextSub).
- Phải, theo thứ tự: **chuông thông báo (mới, §D1)** với badge số chưa đọc → UserPicker → nút Cài đặt (icon).
- UserPicker 48px → **32px** (A4: cao 48px trong thanh 56px là lỗi hiển thị).
- Dòng "Web thợ: localhost:8080" **xóa khỏi sidebar** (A3) → chuyển vào S6 dưới dạng dòng thông tin "Web thợ (LAN): http://localhost:8080 — đang chạy/dừng" (13px TextSub, chỉ đọc).

## B3. Sidebar — nhóm 12 mục thành 5 nhóm có tiêu đề (hạng 7)

Giữ thứ tự hiện có, chỉ nhóm lại. Không thêm mục mới.

| Nhóm | Các mục (theo thứ tự) |
|---|---|
| **Công việc** | Việc hôm nay (S0) · Dashboard (S7) · Bảng tiến độ (S2) · Gantt (S15) · Danh sách việc (S1) · Dự án (S4) |
| **Kho** | Kho (S8) · Phiếu kho (S9) |
| **Bán hàng** | Báo giá (S11) · Hợp đồng (S14) |
| **Zalo** | Zalo Hub (S16) |
| **Hệ thống** | Cài đặt (S6) |

- Tiêu đề nhóm: 13px bold, TextSub, lề trên 16px (nhóm đầu 8px), lề dưới 4px.
- Nút nav: cao **44px** (cũ 52px — sidebar 12 mục + 5 tiêu đề nhóm phải vừa màn 720px), chữ 14px, icon + nhãn.
- Sidebar có ScrollViewer dọc riêng — không bao giờ cắt mục.
- Rộng 200px, giữ nguyên. Tài khoản không phải Quản lý chỉ thấy 9 mục (3 mục Báo giá/Hợp đồng/Zalo ẩn) — giữ quy tắc phân quyền cũ.
- **Màn mở mặc định theo vai trò (hạng 1):** Quản lý/Admin → **S7 Dashboard**; Thợ → **S0 Việc hôm nay**. (Cũ: mọi tài khoản đều mở S0 — U-S0-1: thứ đầu tiên Chủ tịch nhìn thấy là danh sách việc thợ, không phải sức khỏe doanh nghiệp.)

## B4. Vai trò từng màn tóm tắt (hạng 15, T2)

Ghi rõ ở đầu mỗi màn (dòng mô tả 1 dòng dưới tiêu đề) để người dùng biết mở màn nào để biết điều gì:

- **S0 — "Việc của tôi hôm nay":** xem việc cần làm và xử lý ngay.
- **S7 — "Sức khỏe toàn công ty":** số lớn, tiến độ, tiền (khi có) — màn quản lý mặc định.
- **S4 — "Sức khỏe 1 dự án":** tiến độ, tiền, việc tắc của đúng 1 dự án.

---

# C. ĐẶC TẢ RIÊNG TỪNG MÀN S0–S16

Quy ước: mỗi màn ghi **mục đích** (1 dòng) + **bố cục** + **mật độ** + **trạng thái trống/lỗi/tải** + **thay đổi so với thiết kế cũ** (kèm mã phát hiện nghiên cứu 95/96). Hành vi không liệt kê ở đây = **giữ nguyên theo `THIET-KE-UI.md`** (xem §F).

## S0 — Việc hôm nay (màn thợ, màn mở mặc định của Thợ)

- **Mục đích:** "Việc của tôi hôm nay — xem việc cần làm và xử lý ngay."
- **Bố cục:** 3 thẻ số lọc (quá hạn · hôm nay · chờ nghiệm thu) + danh sách nhóm quá hạn/hôm nay/sắp tới + 3 nút hành động/dòng. Giữ.
- **Thay đổi:**
  - **B1 — bỏ viền trên 4px màu** trên 3 thẻ số (`BorderThickness="0,4,0,0"` trên thẻ bo tròn là mẫu đã bị bắt ở Hallmark/Unslop). Thẻ dùng viền 1px theo token thẻ (§A1).
  - **B4 — chỉ 1 khoảnh khắc màu:** chỉ số **Quá hạn** tô đỏ; số "Việc hôm nay" và "Chờ nghiệm thu" dùng màu chữ chính (bỏ vàng ở số chờ nghiệm thu). Quy tắc "1 khoảnh khắc màu duy nhất là số Quá hạn đỏ" áp dụng toàn app.
  - **U-S0-2 — thêm dòng phụ ngữ cảnh cho 3 thẻ số** (13px TextSub, dưới số lớn):
    - Quá hạn: "Việc quá hạn lâu nhất {N} ngày".
    - Hôm nay: "{N} việc chưa bắt đầu".
    - Chờ nghiệm thu: "Chờ lâu nhất {N} ngày".
  - **B2 — màn trống:** khi cả 4 nhóm đều trống, **ẩn 4 tiêu đề mục tĩnh**; chỉ hiện EmptyText + nút chính "+ Tạo việc nhanh" (đã có ở đầu màn). Không hiện tiêu đề mục với danh sách trống bên dưới.
  - **B3 — chữ đỏ TaskRow:** dòng meta quá hạn dùng RedText theo theme (§A1), không dùng `#EF4444` 14px.
  - **I2 — thanh tiến độ trong thẻ việc 6px → 10px** (demo 10px, dễ thấy).
  - **I3 — cờ "Thiếu vật tư":** tách thành chip vàng riêng ở cuối dòng meta (không nhét chung vào TextBlock meta — cách cũ khiến cờ không bao giờ hiện vàng).
- **Mật độ:** thẻ số cao 96px, số 36px bold, dòng phụ 13px; khoảng giữa thẻ 16px; dòng việc cao 64px, lề trong 16px.
- **Trạng thái:** trống như trên; lỗi tải việc: giữ tiêu đề, "Không tải được danh sách việc — {lỗi}." + nút "Thử lại".

## S1 — Danh sách việc

- **Mục đích:** tìm, lọc và mở việc — 1 dữ liệu, nhiều cách nhìn cùng S2/S15 (xem §D5).
- **Bố cục:** hàng lọc (mẫu chung §A6) + bảng việc + phân trang. Thêm **chuyển chế độ xem [Danh sách | Bảng | Eisenhower]** (xem §D5) — nút chuyển dùng SecondaryButton/PrimaryButton theo chế độ đang chọn (cùng mẫu đúng như S11/D2).
- **Thay đổi:**
  - **I4 — hàng lọc tràn:** áp mẫu chung §A6 (WrapPanel; ô tìm 220px, dropdown 200px, checkbox giữ nguyên). Hàng lọc cũ ~1.400px > 1.118px vùng làm việc ở 1366px.
  - **I5 — SearchBox thêm placeholder** "Tìm mã / tiêu đề việc…" (13px TextSub) — ô tìm không nhãn là lỗi đã ghi.
- **Mật độ:** hàng lọc lề dưới 16px; dòng việc cao 56px; phân trang lề trên 16px.
- **Trạng thái (hạng 8 — điền riêng):**
  - Trống (không có việc nào): "Chưa có việc nào." + nút "Tạo việc".
  - Trống do lọc: "Không tìm thấy việc nào khớp bộ lọc." + nút TextButton "Xóa bộ lọc".
  - Lỗi: "Không tải được danh sách việc — {lỗi}." + "Thử lại".

## S2 — Bảng tiến độ (Kanban)

- **Mục đích:** nhìn dòng chảy thi công và kéo-thả đổi giai đoạn.
- **Bố cục (hạng 10): gộp 8 giai đoạn thành 4 cột** (cũ: 8 cột + cuộn ngang giấu việc — U-S2-1). Gộp là **hiển thị**, không đổi dữ liệu: mỗi cột chứa 2 giai đoạn, mỗi giai đoạn là 1 nhóm con trong cột (tiêu đề nhóm 13px TextSub + số việc), kéo-thả đổi giai đoạn như cũ (có xác nhận + ghi lịch sử).

| Cột (4) | Giai đoạn trong cột (2) |
|---|---|
| **Chuẩn bị** | Khảo sát + đo đạc · Thiết kế |
| **Sản xuất** | Báo giá + chốt vật tư · Đặt hàng + sản xuất / xuất kho |
| **Thi công** | Thi công thô · Lắp đặt nội thất gỗ |
| **Hoàn thiện & bàn giao** | Hoàn thiện · Nghiệm thu + bàn giao |

- **Thay đổi:**
  - **I6 — thẻ chìm vào nền cột:** nền cột dùng màu nền cột (§A1: sáng `#EDEFF2`, tối `#0F1117`), thẻ dùng nền thẻ (`#FFFFFF` / `#1E222D`) + viền 1px — thẻ phải nổi khỏi cột như demo (cột xám nhạt + thẻ trắng).
  - **I7 — cột trống:** thêm dòng gợi ý "Kéo thẻ vào đây." (13px TextSub) dưới tiêu đề nhóm trống — cùng mẫu S11 pipeline đã có.
  - Thêm **chế độ xem [Kanban | Tải theo người]** (Workload, xem §D5).
- **Mật độ:** cột rộng 280px, khoảng giữa cột 16px; thẻ việc lề trong 12px, khoảng giữa thẻ 8px; tiêu đề cột 16px bold + số việc 13px TextSub.
- **Trạng thái (hạng 8):** không có việc nào trong dự án: "Chưa có việc nào trong dự án này." + nút "Tạo việc". Cột trống: dòng gợi ý kéo thẻ (I7).

## S3 — Chi tiết việc (màn thợ dùng nhiều nhất)

- **Mục đích:** xem và xử lý 1 việc — checklist, ảnh, vật tư, nghiệm thu, lịch sử.
- **Bố cục (hạng 9): 2 cột trên desktop** (cũ: 1 cột phí chiều rộng — U-S3-1).
  - Trái (rộng 640px): đầu việc + checklist + ảnh Trước/Trong/Sau.
  - Phải (rộng 440px): vật tư + nghiệm thu + lịch sử.
  - Web giữ 1 cột.
- **Thay đổi:**
  - **Hạng 5 — checklist có tỷ trọng (§D4):** mỗi mục checklist có trọng số 1–5 (mặc định 1); % tiến độ = Σ(đã tick × trọng số) / Σ(trọng số), làm tròn số nguyên. UI: trọng số hiện dạng chip "×N" cạnh mục khi N > 1; bấm chip để đổi 1–5.
  - **I8 — 2 câu cảnh báo** dùng RedText theo theme (bỏ `#EF4444` 14px).
  - **I9 — chiều rộng:** MaxWidth **1.100px** (ngoại lệ của J7 — vì 2 cột), căn giữa; không căn trái 900px như cũ.
  - **I10 — nút "Kiểm tra kho"** trong dòng chữ 15px → **CompactButton 32px** (không đội chiều cao dòng).
- **Mật độ:** khối lề trong 16px, khoảng giữa khối 16px; mục checklist cao 40px; ảnh thumbnail 160×90px (giữ).
- **Trạng thái (hạng 8):**
  - Trống checklist: "Chưa có bước nào — thêm bước đầu tiên." + nút "Thêm bước".
  - Trống ảnh: "Chưa có ảnh {Trước/Trong/Sau}." + nút "Chụp/Thêm ảnh" (giữ quy tắc bắt buộc ảnh khi hoàn thành).
  - Trống vật tư: "Chưa gắn vật tư cho việc này." + nút "Thêm vật tư".
  - Lỗi tải việc: "Không mở được việc này — {lỗi}." + "Thử lại" (quay về S1).

## S4 — Tổng quan dự án

- **Mục đích:** "Sức khỏe 1 dự án — tiến độ, tiền, việc tắc của đúng 1 dự án."
- **Bố cục:** đầu dự án + thanh tiến độ tổng + 4 thẻ số + danh sách việc 5–10 dòng, việc tắc trước. Giữ.
- **Thay đổi:**
  - **U-S4-1 — thêm so sánh kế hoạch/thực tế vào thanh tiến độ tổng:** vạch kế hoạch (theo baseline S15, cùng cơ chế §D2) + % thực tế cyan như cũ; cờ "Trễ" khi thực tế thấp hơn kế hoạch trên 10pp (quyết đã chốt). Tiền theo dự án (thu–chi–ngân sách) là **hạng 18, V2 — không làm trong vòng này**.
  - **Thêm dòng phụ ngữ cảnh cho 4 thẻ số** (13px TextSub, cùng mẫu S0/U-S0-2): quá hạn → "Việc quá hạn lâu nhất {N} ngày"; chờ nghiệm thu → "Chờ lâu nhất {N} ngày"; vật tư thiếu → "{N} mã dưới định mức"; hoàn thành tuần này → "Trong {N} việc của tuần".
- **Mật độ:** thẻ số cao 96px, số 24px bold; thanh tiến độ cao 10px; dòng việc cao 56px.
- **Trạng thái (hạng 8):** dự án chưa có việc: "Dự án chưa có việc nào." + nút "Tạo việc đầu tiên". Không có việc tắc: ẩn khối việc tắc (không hiện tiêu đề trống).

## S5 — Tạo / sửa việc

- **Mục đích:** tạo/sửa 1 việc — form 1 cột, giữ (U-S5-1: đã tốt hơn demo).
- **Thay đổi:**
  - **J13 — nút Lưu/Hủy tách 2 đầu:** đặt cả 2 nút **cùng nhau ở cuối form** (sau ô ghi chú): [Lưu việc] chính + [Hủy] phụ. Bỏ nút "Lưu việc" ở tiêu đề trên.
  - **J12 — nhãn trường:** tất cả nhãn 14px, màu TextSub (thống nhất toàn app).
  - **J7 — chiều rộng form:** MaxWidth **760px**, căn giữa (thống nhất S5/S6/S10).
- **Mật độ:** nhãn trên–ô nhập dưới, khoảng nhãn–ô 4px, khoảng giữa các trường 16px; ô nhập cao 48px; ô ghi chú AcceptsReturn, cao ~96px (cùng mẫu J10).
- **Trạng thái:** lỗi lưu (VD trùng mã): hiện đúng lỗi dưới nút Lưu (RedText) + giữ toàn bộ dữ liệu đã nhập — không xóa form.

## S6 — Cài đặt & Sao lưu

- **Mục đích:** cài đặt app, người dùng & quyền, dữ liệu mẫu, sao lưu.
- **Thay đổi:**
  - **Hạng 14 — xóa nhóm "Cầu nối ERP cũ (P3)"** + 2 nút "Xuất việc (JSON cầu nối)" / "Nhập việc (JSON cầu nối)" (J14). Không còn nhóm này trong S6.
  - **Thêm nhóm "Giao diện":** chọn theme [Sáng | Tối] (mặc định Sáng, Q1) + xem trước 2 theme bằng 2 thẻ mẫu nhỏ.
  - **Thêm dòng thông tin "Web thợ (LAN)"** (từ sidebar, B2): "http://localhost:8080 — đang chạy/dừng", 13px TextSub, chỉ đọc.
  - **J3g — nút "Xóa toàn bộ dữ liệu mẫu":** chữ dùng RedText theo theme (bỏ `#EF4444` 15px bold).
  - **J6 — cỡ chữ 15px** (Info, CountsTable, dòng trạng thái đợt mẫu) → 14px.
  - **J7 — chiều rộng:** MaxWidth **760px**, căn giữa.
- **Mật độ:** nhóm thu gọn, tiêu đề nhóm 16px bold, lề trong nhóm 16px, khoảng giữa nhóm 16px.
- **Trạng thái:** nhóm "Dữ liệu mẫu" trống: "Chưa có đợt dữ liệu mẫu nào." + nút "Tạo đợt mẫu".

## S7 — Dashboard

- **Mục đích:** "Sức khỏe toàn công ty — số lớn, tiến độ, tiền (khi có)." Màn mở mặc định của Quản lý/Admin (hạng 1).
- **Bố cục:** hàng KPI 4 thẻ (V2-14, 2.1.0 — **không thiết kế lại**, chỉ xác nhận có trong 2.1.0) + khối "Nhật ký nhắc gần đây" (V2-14) + hàng lọc (mẫu §A6) + lưới 6 biểu đồ cố định 2 cột × 3 hàng, thẻ cao ~260px + drill-down + nút chính "Xuất báo cáo (in/PDF)".
- **Thay đổi:**
  - **Hạng 3 — so sánh kế hoạch/thực tế (§D2):** BĐ5 (tiến độ theo dự án) thêm thanh/cột kế hoạch (từ baseline S15) bên cạnh % thực tế; thêm chú giải (kế hoạch = xám, thực tế = cyan). Cờ "Trễ" giữ quy tắc 10pp.
  - **C1 — hàng lọc tràn:** áp mẫu chung §A6 (WrapPanel; Từ/Đến 150px; nút "Xóa bộ lọc" TextButton cuối hàng).
  - **C2 — nút "Mở Zalo Hub →"** trong đầu thẻ 16px → **CompactButton 32px**.
  - **C3 — lề thẻ không đều:** lưới biểu đồ đặt `Margin="-8,0,-8,0"` để lề ngoài = 24px (bằng lề trang), khoảng giữa thẻ = 16px (thẻ giữ Margin 8).
  - **C4 — 4 thẻ KPI trùng TabIndex 9:** đặt TabIndex riêng 9, 10, 11, 12 theo thứ tự thẻ.
  - Tiền theo dự án (U-S7-3) là **hạng 18, V2 — không làm trong vòng này**.
- **Thư viện biểu đồ (Q3): OxyPlot 2.2.0** — giữ 6 PlotView hiện có; không vẽ hình khối. Lưu ý cho Code: kiểm tra bộ cài có kèm file LICENSE của OxyPlot không (MIT yêu cầu kèm thông báo bản quyền).
- **Mật độ:** thẻ KPI cao 110px, số 24px bold; thẻ biểu đồ cao ~260px; khoảng giữa thẻ 16px.
- **Trạng thái:** không có dữ liệu trong khoảng ngày đã lọc: mỗi biểu đồ hiện "Không có dữ liệu trong khoảng đã chọn." (không để biểu đồ trống); toàn màn trống (chưa có dự án): EmptyText + nút "Tạo dự án đầu tiên".

## S8 — Kho

- **Mục đích:** xem tồn kho, cảnh báo thiếu, "Cần mua".
- **Bố cục:** dòng tóm tắt + hàng lọc + bảng vật tư + khối "Cần mua" + hộp chi tiết (Tồn = Tồn đầu + Nhập − Xuất). Giữ — đã tốt hơn demo (U-S8-1).
- **Thay đổi:**
  - **U-S8-2 — thống nhất "Cần mua":** hiện cả thiếu một phần (quyết 08/12). Số còn thiếu = tổng cần − tồn. Khối "Cần mua" liệt kê từng mã + số còn thiếu (không chỉ mã tồn = 0).
  - **J2 — tiêu đề cột lệch ~16px khỏi ô dữ liệu:** hàng tiêu đề dùng cùng lề ngang 16px như hàng dữ liệu (tiêu đề Grid đủ 1.032px, hàng dữ liệu trong Border Padding 16 → lưới trong chỉ 1.000px; cột `*` hấp thụ hết 32px chênh lệch).
  - **J3d — chip "Nguy cấp"/"Hết":** chữ dùng RedText theo theme (bỏ `#EF4444` 13px bold).
  - **J4 — nút "Thu gọn"/"Mở rộng" khối Cần mua:** DangerTextButton → **TextButton trung tính** (đỏ chỉ cho xóa/hủy dữ liệu).
  - **J9 — dòng "Cần mua" có thể bị cắt phải:** bỏ StackPanel ngang trong (TextBlock TextWrapping=Wrap trong StackPanel ngang được cấp chiều rộng vô hạn nên Wrap không kích hoạt); đặt TextBlock trực tiếp vào NeedsList (hoặc đặt MaxWidth) để Wrap hoạt động thật.
- **Mật độ:** hàng vật tư cao 56px; chip cao 24px, chữ 13px bold; khối "Cần mua" lề trong 16px.
- **Trạng thái:** kho trống: "Chưa có vật tư nào." + nút "Thêm vật tư". Không có mã cần mua: "Không có mã nào cần mua." (không hiện khối trống).

## S9 — Phiếu kho

- **Mục đích:** xem lịch sử phiếu nhập/xuất — phiếu đã lưu không sửa/không xóa (giữ, U-S9-1: dấu vết kiểm toán, chuyên nghiệp hơn demo).
- **Thay đổi:**
  - **J1 — hàng lọc tràn:** áp mẫu chung §A6 (hàng lọc cũ ~1.247px > 1.032px, cắt nút "Xóa bộ lọc").
  - **J2 — tiêu đề cột lệch** như S8: hàng tiêu đề cùng lề ngang 16px như hàng dữ liệu.
- **Mật độ:** hàng phiếu cao 56px; hộp chi tiết lề trong 16px.
- **Trạng thái:** chưa có phiếu: "Chưa có phiếu kho nào." + nút "Tạo phiếu nhập". Lọc không khớp: "Không tìm thấy phiếu nào khớp bộ lọc." + "Xóa bộ lọc".

## S10 — Tạo phiếu kho

- **Mục đích:** tạo phiếu nhập NK / xuất XK (1 phiếu = 1 vật tư; chặn xuất vượt tồn — giữ, U-S10-1).
- **Thay đổi:**
  - **J3a — chữ lỗi:** dùng RedText theo theme (bỏ `#EF4444` 14px).
  - **J10 — ô "Ghi chú":** AcceptsReturn=true, cao ~96px (cũ: TextBox 1 dòng cao 48px).
  - **J6 — cỡ chữ 15px → 14px.**
  - **J12 — nhãn trường:** 14px, màu TextSub (S10 cũ dùng trắng).
  - **J7 — chiều rộng form:** MaxWidth **760px**, căn giữa.
  - Nút chọn loại phiếu (Nhập/Xuất) đổi style đúng theo loại đang chọn — **đã đúng, giữ** (kiểm tra dương tính).
- **Mật độ:** form 1 cột tối đa 8 trường; khoảng giữa trường 16px; thông báo chặn xuất ("Tồn chỉ còn X, không xuất được Y.") hiện ngay dưới ô số lượng + nút lưu mờ.
- **Trạng thái:** lỗi lưu: hiện đúng lỗi dưới nút Lưu (RedText) + giữ dữ liệu đã nhập.

## S11 — Báo giá

- **Mục đích:** quản lý pipeline bán hàng — 1 dữ liệu, 2 cách nhìn (danh sách/pipeline).
- **Bố cục:** chuyển chế độ [Danh sách | Pipeline] + 5 cột pipeline (Tư vấn → Khảo sát → Báo giá → Ký hợp đồng → Bàn giao), kéo-thả đổi giai đoạn; lọc ngày; dòng nhật ký tỉ lệ thắng. Giữ — đã tốt hơn demo (U-S11-1).
- **Thay đổi:**
  - **D1 — hàng lọc tràn:** áp mẫu chung §A6 (hàng lọc cũ ~1.180px > 1.032px, cắt nút "Xóa bộ lọc").
  - **D3 — nhịp hàng danh sách:** Margin dưới 8px + Padding dọc 10px → **Margin dưới 16px, Padding dọc 16px** (chuẩn nhà §A4; hai màn cùng app không được hai nhịp khác nhau).
  - **J2 — kiểm lại tiêu đề cột:** tiêu đề Grid không có lề trong khi hàng dữ liệu trong Border Padding 16 → cho hàng tiêu đề `Margin="16,0,16,4"` để các cột thẳng hàng với ô dữ liệu (cùng mẫu S8/S9/S14).
  - **D2 — không sửa** (nút chế độ đã đổi style đúng).
- **Mật độ:** cột pipeline rộng 240px, khoảng giữa cột 16px; thẻ thương vụ lề trong 12px, khoảng giữa thẻ 8px; cột trống hiện "Kéo thương vụ vào đây." (giữ).
- **Trạng thái:** chưa có báo giá: "Chưa có báo giá nào." + nút "Tạo báo giá". Cột pipeline trống: "Kéo thương vụ vào đây." Lọc không khớp: "Không tìm thấy báo giá nào khớp bộ lọc." + "Xóa bộ lọc".

## S12 — Soạn báo giá

- **Mục đích:** soạn 1 báo giá — 1 luồng duy nhất, tự lưu nháp, xuất PDF/Excel 1 chạm.
- **Bố cục:** form 1 cột, 4 nhóm thu gọn; hạng mục theo nhóm có tổng nhóm; chip Vật liệu/Nhân công; nút chính đổi theo trạng thái (Nháp → "Gửi báo giá"; Đã gửi → "Xuất PDF"; Đã duyệt → "Tạo dự án"). Giữ.
- **Thay đổi (96-1 — lỗi chức năng hạng cao nhất nhóm code):**
  - **E1 — hàng hạng mục tràn, nút "Xóa" bị cắt không bấm được ở cửa sổ mặc định 1280:** nguyên nhân gốc là nút ↑/↓ dùng SecondaryButton (MinWidth 120px cho 1 ký tự) làm hàng rộng ≈ 1.188px trong khi chỗ chứa chỉ ≈ 1.000px, ScrollViewer chỉ cuộn dọc. **Sửa gốc (không bỏ nút ↑/↓ — quyết N8 giữ):**
    - Nút ↑/↓ dùng **CompactButton 32×32** (MinWidth 0).
    - Nút "Xóa" dùng **TextButton** (không phải SecondaryButton).
    - Cỡ cột mới (tổng vừa 1.000px, tính cả lề): Mô tả **300** · Số lượng **70** · Đơn vị **70** · Đơn giá **130** · % hao hụt **110** · Thành tiền **130** · khoảng giữa các ô **8px** · ↑ 32 + 4 · ↓ 32 + 4 · Xóa ~56 → **≈ 978px**, vừa trong 1.000px với 22px dự phòng.
  - **E2 — thêm hàng tiêu đề cột** cho bảng hạng mục (13px TextSub, cùng cỡ cột với hàng nhập): Mô tả · Số lượng · Đơn vị · Đơn giá · % hao hụt · Thành tiền · (cột nút để trống).
  - **E3 — tổng tiền 15px → 14px** (thang chữ §A3).
  - **U-S12-1 — ghi rõ màu 2 chip:** Vật liệu = chữ cyan (`#0E7490` sáng / `#06B6D4` tối) trên nền mờ cyan; Nhân công = chữ xanh lá (`#15803D` sáng / `#22C55E` tối) trên nền mờ xanh lá. Chip là dấu phân loại, không phải trạng thái.
- **Mật độ:** nhóm thu gọn lề trong 16px; hàng hạng mục cao 48px (ô nhập) + tiêu đề cột cao 20px; khoảng giữa hàng 8px.
- **Trạng thái:** báo giá chưa có hạng mục: "Chưa có hạng mục nào — thêm hạng mục đầu tiên." + nút "Thêm hạng mục". Lỗi lưu nháp: hiện đúng lỗi dưới nút chính (RedText) + giữ dữ liệu.

## S13 — Định mức vật tư (BOM)

- **Mục đích:** tính định mức vật tư theo công thức đã kiểm chứng + nhu cầu mua.
- **Bố cục:** bảng BOM (lượng tinh × (1 + % hao hụt) riêng từng dòng) + khối "Tính nhanh" (2.1.0) + khối Nhu cầu mua. Giữ.
- **Thay đổi:**
  - **F1 — chữ trùng:** placeholder "% hao hụt chung" trong ô nhập và dòng giải thích dưới ô nói cùng 1 ý 2 lần → **bỏ placeholder trong ô, giữ dòng giải thích dưới ô**.
  - **U-S13-1 — giữ hộp công thức hiển thị** (mẫu UI, đã có trong "Tính nhanh" 2.1.0). **Không copy công thức demo** ("1m² ≈ 1,35 tấm MDF + 12m chỉ PVC + 4 cặp bản lề" — sai: code demo chỉ tính MDF, thiếu định nghĩa đơn vị). % hao hụt mặc định theo nhóm đã chốt ở §Nợ cũ (Gỗ 10%, Phụ kiện 0%, Sơn 4%, Keo 5% tạm, Điện nước 5% tạm, Khác 0%).
  - Kiểm tra dương tính — **giữ, không sửa:** nút "Tạo phiếu XK" đúng PrimaryButton 48px; hộp công thức 13px đúng chuẩn, không có số demo sai.
- **Mật độ:** hàng BOM cao 48px; khối "Tính nhanh" lề trong 16px; bảng nhu cầu mua cao 56px/dòng.
- **Trạng thái:** BOM trống: "Chưa có dòng định mức nào." + nút "Thêm dòng". Không có nhu cầu mua: "Tồn kho đủ cho toàn bộ định mức." (không hiện khối trống).

## S14 — Hợp đồng

- **Mục đích:** quản lý hợp đồng + lịch thanh toán theo đợt + đính kèm ảnh/scan hợp đồng đã ký.
- **Bố cục:** bảng hợp đồng + chi tiết (lịch thanh toán + đính kèm). Giữ.
- **Thay đổi:**
  - **J2 — tiêu đề cột lệch** (2 cột `*`, lệch rõ nhất): hàng tiêu đề cùng lề ngang 16px như hàng dữ liệu.
  - **J3c — chip "Hủy":** chữ dùng RedText theo theme (bỏ `#EF4444` 13px bold).
  - **J4 — nút "Đóng chi tiết":** DangerTextButton → **TextButton trung tính**.
  - **J6 — cỡ chữ 15px** (dòng thông tin, "Đã thu/Còn lại", dòng tiền đợt, "Đợt N:") → 14px.
  - **J8 — EmptyText lộ mã nội bộ "S12":** "Chưa có hợp đồng nào — tạo từ báo giá đã duyệt ở S12." → **"Chưa có hợp đồng nào — tạo từ một báo giá đã duyệt."**
- **Mật độ:** hàng hợp đồng cao 56px; khối chi tiết lề trong 16px; dòng đợt thanh toán cao 40px.
- **Trạng thái (hạng 8):** chưa có hợp đồng: EmptyText mới (J8) + nút "Tạo hợp đồng" (mở S12 chọn báo giá đã duyệt). Hợp đồng chưa có đợt thanh toán: "Chưa có đợt thanh toán nào." Lỗi tải: "Không tải được hợp đồng — {lỗi}." + "Thử lại".

## S15 — Gantt

- **Mục đích:** so sánh tiến độ thực tế với kế hoạch (baseline) theo dự án.
- **Bố cục:** chọn 1 dự án + 2 thanh/việc (baseline viền tím + thực tế cyan) + cờ "Trễ" ±10pp + nút chính "Chốt kế hoạch". Giữ — đã hơn demo (demo không có Gantt).
- **Thay đổi:**
  - **J3b — cờ "Trễ":** chữ dùng RedText theo theme (bỏ `#EF4444` 13px bold).
  - **J5 — nhãn tuần "dd/MM" 12px → 13px** (sàn chữ §A3).
  - Kiểm tra dương tính — **giữ:** hàng chọn dự án vừa (~780px), không tràn.
- **Mật độ:** hàng việc cao 48px (2 thanh, mỗi thanh cao 10px, khoảng giữa thanh 4px); nhãn tuần 13px; khoảng giữa hàng 8px.
- **Trạng thái (hạng 8):** dự án chưa có baseline: "Chưa chốt kế hoạch — bấm 'Chốt kế hoạch' để chụp baseline." + nút chính "Chốt kế hoạch". Dự án chưa có việc: "Dự án chưa có việc nào." + nút "Tạo việc".

## S16 — Zalo Hub (V2-14, 2.1.0 — chỉ sửa lỗi mức code, không thiết kế lại)

- **Mục đích:** soạn tin nhắn Zalo (chỉ giao diện — không gửi thật, không webhook/bot) + quét & nhắc việc quá hạn theo ngày thật của máy.
- **Bố cục:** 3 cột 4/5/3 (nhóm · khung chat · thành viên). Giữ bố cục demo (parity đã đạt).
- **Thay đổi (96-4 — vi phạm "tối đa 1 nút chính mỗi màn" + mất ô nhập):**
  - **G2 — 4 nút PrimaryButton tím 48px cùng hiện → chỉ còn 1 nút chính:** nút chính duy nhất là **"Soạn Báo Cáo Tiến Độ"** (đầu khung chat). "+ Tạo Nhóm Zalo Dự Án Mới" (toolbar) → SecondaryButton; "Soạn tin" (ô nhập) → SecondaryButton; nút "+ Tạo nhóm Zalo" ở màn trống → PrimaryButton (khi chưa có nhóm, đây là hành động chính duy nhất của màn — mỗi trạng thái chỉ có đúng 1 nút chính).
  - **G1 — khung chat cao cố định 560px cắt ô nhập ở màn 768px:** bỏ chiều cao cố định; khung chat **co giãn theo chiều cao cửa sổ** (MinHeight 400px, VerticalAlignment Stretch); MainGrid được cuộn ngoài khi cửa sổ thấp hơn ~700px. Ô nhập + nút "Soạn tin" luôn nhìn thấy.
  - **G3 — nút bật/tắt "Đưa nhóm vào Quét & Nhắc":** SecondaryButton 48px → **ToggleButton nhỏ cao 32px** với nhãn "Bật quét & nhắc" / "Đã bật quét & nhắc" (ghi rõ nghĩa, không chỉ hiện trạng thái).
  - **G4 — nút "Sao chép" / "Đánh dấu đã gửi" trong bong bóng chat:** SecondaryButton 48px chữ 12px → **TextButton 32px, chữ 13px**.
  - **G5 — nút "+ Thêm" thành viên:** SecondaryButton 48px → **CompactButton 32px**.
  - **G6 — nút "🔔 Quét & Nhắc Việc Quá Hạn":** bỏ emoji → "Quét & Nhắc Việc Quá Hạn", SecondaryButton (giữ).
  - **U-S16-1 — thêm tìm kiếm/lọc** (điểm yếu copy theo demo, mức thấp–trung bình): ô tìm trong khung chat (lọc tin nhắn theo chữ, 13px placeholder "Tìm trong đoạn chat…") + ô lọc thành viên ở cột phải.
  - **Emoji:** chỉ tên 3 mẫu nhắc giữ emoji (ngoại lệ đã chốt — §A9); mọi nhãn khác không emoji.
- **Mật độ:** cột nhóm 4 phần · chat 5 phần · thành viên 3 phần (giữ tỉ lệ 4/5/3); bong bóng chat lề trong 12px; ô nhập cao 48px.
- **Trạng thái:** chưa có nhóm: EmptyText + nút chính "+ Tạo nhóm Zalo" (G2). Chưa có tin nhắn: "Chưa có tin nhắn nào." Nhóm chưa bật quét: dòng gợi ý "Bật 'Quét & Nhắc' để hệ thống nhắc việc quá hạn của nhóm này." (13px TextSub).

## Web (thợ dùng trên điện thoại, 1 cột)

Sloplint ngày 09/12: **clean, 0 FAIL, 0 REFLEX, 0 WARN** trên 2 file — chỉ còn chi tiết tinh (H1–H6, không xếp hạng chung với desktop). Sửa trong vòng này:

- **H1 — 7 tab flex:1 wrap 2 hàng, hàng dưới 3 tab rộng hơn hàng trên 4 tab:** mỗi tab `flex: 1 1 25%` → hàng 1: 4 tab (25% mỗi tab), hàng 2: 3 tab 25% căn trái (không giãn).
- **H2 — thẻ số `.stat` padding 12px 4px:** → **16px 12px** (nhãn "Việc chờ nghiệm thu" không ngắt 2–3 dòng).
- **H3 — 4 bán kính bo khác nhau:** thống nhất theo §A2 (thẻ 12px, chip 6px, tab/nút 8px, drawer 16px).
- **H4 — tab đang chọn nền xanh dương nhạt:** → nền mờ tím + viền tím `#7C3AED` (đồng nhất thương hiệu).
- **H5 — nhãn trục biểu đồ cột `.col-label` 12px → 13px** (WPF đã sửa, Web sửa theo).
- **H6 — token chết ~20 dòng (không phải ~90 dòng như DU-LIEU-93 ghi):** xóa các token không dùng (`--section-gap*`, `--container`/`--gutter` trong quy tắc `.container` không xuất hiện trong `index.html`, `[data-slot]`). Đã kiểm chứng bằng grep — tổng ~20 dòng.
- Giữ: Web 1 cột, thợ chỉ xem + cập nhật (không sửa báo giá/BOM/hợp đồng trên Web); S3 Web giữ 1 cột.

---

# D. TÍNH NĂNG MỚI TRONG VÒNG NÀY (hạng 2–5, 11–12 — đích V1.2)

## D1. Hạng 2 — Nhắc việc / nhắc hạn / cảnh báo trễ tự động + thông báo trong app (F1)

Tính năng thiếu có giá trị cao nhất: app "sống" thay vì tĩnh. **Chỉ thông báo trong app** — không email/SMS/push (trái offline-first). Zalo OA/ZNS là tầng trả phí, bước sau — không thay nhắc trong app.

**Trung tâm thông báo (mới):**
- Chuông ở thanh trên (§B2) + badge số chưa đọc (nền đỏ, chữ trắng, 13px bold).
- Bấm chuông → panel thả xuống (rộng 360px, tối đa 5 thông báo mới nhất + "Xem tất cả" → mở S0 đã lọc quá hạn/chờ nghiệm thu). Mỗi thông báo: icon loại + tiêu đề 14px + dòng phụ 13px TextSub (VD "Quá hạn 3 ngày") + thời gian. Bấm thông báo → mở màn liên quan (S3/S12/S14). Nút "Đánh dấu đã đọc tất cả" (TextButton).
- Lưu trữ: bảng `Notifications` (Id, Loại, Tiêu đề, Nội dung, Mã liên quan, Ngày tạo, Đã đọc, Tài khoản). Giữ tối đa 100 thông báo/tài khoản, cũ hơn tự xóa.

**Quy tắc tự động (chạy khi mở app + mỗi 60 phút khi app đang mở):**

| # | Quy tắc | Người nhận | Chống trùng |
|---|---|---|---|
| R1 | Việc quá hạn → nhắc | Người được giao + Quản lý, lúc 07:00 hằng ngày | 1 lần/việc/ngày |
| R2 | Việc chờ nghiệm thu quá 3 ngày → nhắc | Quản lý | 1 lần/việc/ngày |
| R3 | Báo giá Đã gửi còn ≤ 3 ngày hết hiệu lực → nhắc | Quản lý | 1 lần/báo giá/ngày |
| R4 | Vật tư ở/below mức nguy cấp → nhắc | Quản lý | 1 lần/mã/ngày |
| R5 | Nhắc sao lưu dữ liệu mỗi 7 ngày | Mọi tài khoản | giữ quy tắc cũ |

- Thông báo không tự biến mất khi vấn đề hết (người dùng đánh dấu đã đọc); số chưa đọc chỉ đếm thông báo chưa đọc.
- Không thông báo cho việc đã Hủy/Hoàn thành.

## D2. Hạng 3 — So sánh kế hoạch vs thực tế trên dashboard (F2, phần so sánh)

- **BĐ5 (S7, tiến độ theo dự án):** mỗi dự án hiện 2 thanh: **kế hoạch** (xám, viền 1px, từ baseline S15) + **thực tế** (cyan, như cũ). Thêm chú giải dưới biểu đồ (13px TextSub): "■ Kế hoạch ■ Thực tế".
- **% kế hoạch** = (hôm nay − ngày bắt đầu kế hoạch) / (ngày kết thúc kế hoạch − ngày bắt đầu kế hoạch), kẹp 0–100%. Lấy từ baseline S15 (đã có). Chưa có baseline → chỉ hiện thanh thực tế + dòng "Chưa chốt kế hoạch" (13px TextSub).
- **Cờ "Trễ":** thực tế thấp hơn kế hoạch **trên 10 điểm phần trăm** (quyết đã chốt) — hiện cờ đỏ RedText cạnh tên dự án (cùng quy tắc S15).
- **S4:** thanh tiến độ tổng thêm vạch kế hoạch (cùng cơ chế) + % kế hoạch 13px TextSub.
- Tiền theo dự án (thu–chi–ngân sách) là **hạng 18, V2 — không làm trong vòng này**.

## D3. Hạng 4 — Soạn–xem trước–gửi báo cáo tiến độ (F3)

- Áp dụng cho **báo cáo tiến độ S16** ("Soạn Báo Cáo Tiến Độ"): sau khi soạn xong, hiện **hộp xem trước** trước khi sao chép/gửi.
- Hộp xem trước hiện đúng thứ khách sẽ nhận: khung giả điện thoại (rộng 320px) + bong bóng tin nhắn chứa đúng nội dung báo cáo (13px, giữ định dạng dòng) + tên người gửi.
- Nút hộp xem trước: [Sửa lại] (quay về soạn, giữ nội dung) + [Sao chép để gửi] (chính, sao chép nội dung vào clipboard). Sau khi sao chép, nút "Đánh dấu đã gửi" mới bật (giữ quy tắc V2-14: "Gửi" = "Soạn", không gửi thật).
- "Soạn tin" thường trong S16 không cần xem trước riêng (bong bóng chat đã là WYSIWYG).

## D4. Hạng 5 — Checklist có tỷ trọng, tự tính % (F4)

- Mỗi mục checklist có **trọng số 1–5** (mặc định 1). % tiến độ việc = Σ(đã tick × trọng số) / Σ(trọng số), làm tròn số nguyên (thay công thức cũ tick/tổng — mọi bước nặng như nhau).
- UI (S3): trọng số hiện dạng chip "×N" cạnh mục khi N > 1 (13px, TextSub); bấm chip → chọn 1–5 (dropdown nhỏ). Mục có trọng số 1 không hiện chip (giao diện không đổi với dữ liệu cũ).
- Migration: thêm cột `Weight` (int, mặc định 1) cho checklist — dữ liệu cũ tự có trọng số 1, % tính ra không đổi.
- % hiển thị ở S0/S1/S2/S3/S4 dùng cùng công thức có trọng số (1 chỗ tính, dùng chung).

## D5. Hạng 11–12 — Chế độ xem Table + Workload + Eisenhower (F5, F8)

Một nguồn dữ liệu, nhiều cách nhìn (ClickUp/FastWork/AMIS làm mẫu). Không nhân đôi dữ liệu.

**Table (S1, chế độ xem mới):**
- Chuyển chế độ S1: [Danh sách | Bảng | Eisenhower] (nút chuyển dùng mẫu S11/D2).
- Bảng dày đặc: cột Mã · Tiêu đề · Dự án · Người · Hạn · Trạng thái · % — hàng cao 36px, chữ 13px, bấm tiêu đề cột để sắp xếp (mũi tên ↑/↓ 13px). Dùng cùng bộ lọc S1 + phân trang.
- Không sửa trực tiếp trong bảng (giữ quy tắc S1 cũ).

**Workload (S2, chế độ xem mới):**
- Chuyển chế độ S2: [Kanban | Tải theo người].
- Lưới: hàng = người (thợ + quản lý), cột = 7 ngày tiếp theo (từ hôm nay). Ô = số việc đang làm đến hạn ngày đó (13px, căn giữa).
- Ngưỡng tải: mặc định **3 việc/ngày** (đổi được trong S6). Ô vượt ngưỡng: nền mờ vàng; vượt 1,5× ngưỡng: nền mờ đỏ. Ô trống: dấu "–" TextSub.
- Bấm ô → mở S1 đã lọc (người + ngày đó).

**Eisenhower (S1, chế độ xem mới):**
- 4 ô theo **Mức độ ưu tiên** (Cao/Trung bình/Thấp — đã có ở S1) × **Hạn** (khẩn cấp = quá hạn hoặc đến hạn ≤ 2 ngày):
  - Q1 Khẩn cấp & Quan trọng: ưu tiên Cao + khẩn cấp.
  - Q2 Quan trọng, không khẩn: ưu tiên Cao + hạn > 2 ngày.
  - Q3 Khẩn cấp, không quan trọng: ưu tiên không Cao + khẩn cấp.
  - Q4 Còn lại.
- Thẻ việc trong ô: mã + tiêu đề + hạn (13px). Kéo-thả thẻ sang ô khác → đổi mức độ ưu tiên (hạn không đổi). Bấm thẻ → mở S3.

---

# E. GIỮ NGUYÊN (không thiết kế lại trong vòng này)

Mọi hành vi sau giữ nguyên theo `THIET-KE-UI.md` (file hồ sơ V1–V2-14) — chỉ liệt kê để Code không sửa nhầm:

- V1 (10 tính năng §7.1), V1.1 dữ liệu mẫu, V1.2 dashboard (6 biểu đồ, drill-down, nút "Xuất báo cáo"), V1.3 kho (S8/S9/S10, chặn xuất vượt tồn, import Excel 2.000 dòng), V2 báo giá/hợp đồng (S11/S12/S13/S14/S15, VAT 10%, đặt cọc 50%, mã BG-/HD-000001, Gantt baseline, mẫu 5 bước), V2-14 (S16, 3 mẫu nhắc, khối Tính nhanh S13, hàng KPI S7, khối nhật ký nhắc).
- Quyền: S11/S12/S13/S14 chỉ Quản lý/Admin; thợ không thấy báo giá/BOM/giá tiền/chiết khấu/hợp đồng; Gantt xem trong phạm vi dự án mình tham gia; chỉ Quản lý/Admin chốt/cập nhật baseline.
- Phiếu đã lưu không sửa/không xóa (S9); phiếu xuất tự sinh chỉ cho phần tồn đủ, phần thiếu vào "Cần mua" (tổng nhu cầu, không trừ tồn 2 lần); BOM nối kho thành nhu cầu mua; nghiệm thu trong app với xác nhận khách/biên bản điện tử (không chữ ký gõ tên/ảnh dán, không GPS, không ID thiết bị, khách không có tài khoản Web).
- Kiểm tra dương tính (đã kiểm chứng, không sửa): nút chọn loại phiếu S10 đổi style đúng; hàng lọc S8 vừa (~887px); hàng chọn dự án S15 vừa (~780px); nút "Tạo phiếu XK" S13 đúng PrimaryButton 48px; hộp công thức S13 13px đúng chuẩn; lưới KPI S7 dựng lại lúc chạy nên không có dải trống 110px; nhãn trục biểu đồ S7 đã là 13px.
- **Không copy từ demo:** chữ 12px dày đặc; icon emoji; thiếu empty state/lọc/phân trang (TTP đã có — không lùi); Zalo "tự động" giả; công thức BOM sai; localStorage + Tailwind CDN (trái offline-first); Kanban không kéo-thả thật; kiến trúc 1 file HTML + CDN.

# F. GHI CHÉP CHO CODE (1 mạch lớn sau khi spec duyệt)

- **Phạm vi code vòng này:** hạng 1–15 + 96-1–96-11 + D1–D5. Hạng 16–20 không code trong vòng này.
- **Migration DB (mới):** bảng `Notifications` (§D1); cột `Weight` int mặc định 1 cho checklist (§D4). Không migration cho Kanban 4 cột — gộp cột là hiển thị, `Stage` (8 giai đoạn) giữ nguyên trong DB.
- **OxyPlot:** giữ 2.2.0; kiểm tra bộ cài có kèm file LICENSE của OxyPlot không (MIT yêu cầu kèm thông báo bản quyền + giấy phép).
- **Theme:** thêm cài đặt theme trong S6 (Sáng/Tối, mặc định Sáng); áp dụng khi khởi động app; mọi màu chữ theo bảng §A1 (kiểm tra tương phản ≥ 4,5:1 bằng script trước khi giao Kiểm thử).
- **Không sửa:** code 2.1.0 đang đóng gói ở việc 92 (KPI S7, S16, Tính nhanh S13 đã code xong) — vòng này chỉ sửa theo §C/§D trên nền đó.

# G. HẠNG 16–20 — THEO PHIÊN BẢN, KHÔNG THIẾT KẾ CHI TIẾT TRONG VÒNG NÀY

| Hạng | Việc | Đích | Ghi chú (từ nghiên cứu 95 §3–§4) |
|---|---|---|---|
| 16 | Dự toán + định biên vật tư theo dự án, cảnh báo vượt | V2 | F6. Điểm mới của đợt này — cầu nối báo giá–kho–BOM. |
| 17 | Báo giá duyệt → tự tạo dự án + tự tạo phiếu xuất kho (không bấm tay) | V2 | F7. Nâng Đợt 6 #10 từ "tự sinh phiếu" lên "tự động". |
| 18 | Tiền theo dự án trên S7 + S4 (thu–chi–ngân sách) | V2 | F2 (phần tiền), U-S7-3, U-S4-1. |
| 19 | Mẫu dự án + import Excel + đa bảng giá + việc con/việc lặp lại | V2 | F9, F13, F14. |
| 20 | Bảo hành + nhắc bảo trì; chữ ký số (sau nghiên cứu pháp lý riêng); kho theo lô/FEFO/giá vốn | V2.1+ | F10, F11, F12. |

# H. TIÊU CHÍ NGHIỆM THU (cho Kiểm thử độc lập, kiểm 1 lần)

1. Mọi màn S0–S16 ở cửa sổ 1280×720 và 1366×768: **không nút nào bị cắt** (đặc biệt: nút "Xóa" hạng mục S12; nút "Xóa bộ lọc" ở S7/S11/S1/S9).
2. Mỗi màn có **đúng 1 nút chính** (PrimaryButton) — trừ hộp thoại (nút chính của hộp thoại) và trạng thái trống S16 (nút chính là "+ Tạo nhóm Zalo").
3. Theme sáng là mặc định; chuyển sang tối trong S6 hoạt động; tương phản chữ ≥ 4,5:1 ở cả 2 theme (kiểm bằng script).
4. Màn mở mặc định: Quản lý/Admin → S7; Thợ → S0.
5. Thông báo: R1–R5 kích hoạt đúng quy tắc, không trùng lặp trong ngày; badge số chưa đọc đúng.
6. BĐ5 + S4 hiện vạch kế hoạch từ baseline S15; cờ "Trễ" đúng ngưỡng 10pp.
7. Checklist có trọng số: % tính đúng công thức §D4 (kiểm tay 3 trường hợp: toàn trọng số 1; có trọng số 3; chưa tick mục nặng).
8. S12: hàng hạng mục vừa 1.000px ở cửa sổ 1280 (đo bằng code, không nhìn mắt); có hàng tiêu đề cột.
9. Kanban 4 cột: đủ 8 giai đoạn trong 4 cột (2 giai đoạn/cột); kéo-thả đổi đúng giai đoạn (kiểm cả kéo trong cột và kéo sang cột khác).
10. S16: ô nhập + nút "Soạn tin" nhìn thấy ở màn cao 768px; chỉ 1 nút chính ở mỗi trạng thái.
11. Web: 7 tab 2 hàng đều nhau; tab đang chọn tím; `.col-label` 13px; không còn token chết (grep 0 kết quả cho các token đã xóa).
12. Không còn nhóm "Cầu nối ERP cũ" trong S6; không còn chữ "S12" trong EmptyText S14; không còn chữ `#EF4444` làm màu chữ trong code (grep `Foreground.*#EF4444` và `EF4444` ở vị trí chữ = 0; fill vẫn dùng `#EF4444`).

---
*Bàn giao: Trưởng phòng Thiết kế UI → Giám đốc. Giám đốc duyệt spec rồi giao Code làm 1 mạch lớn.*
