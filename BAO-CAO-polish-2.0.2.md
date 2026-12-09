# BÁO CÁO BÀN GIAO — Thiết kế vòng polish 2.0.2 (việc 82)

**Ngày:** 08/12/2026 | **Nguồn:** `V1.1-VIEC-NHO-VONG-SAU.md` + báo cáo
`test-team/BAO-CAO-KIEM-THU-V2-20261208.md` (N1–N6).
**Kết quả:** đã thêm mục **V2-13** vào cuối `THIET-KE-UI.md` (thiết kế
đầy đủ cho cả vòng). Chỉ làm trên đĩa, không đẩy main, không sửa code.

## 1. Phạm vi đã thiết kế (10 mục)

| Mục | Màn | Nội dung 1 dòng |
|---|---|---|
| N5 | S11 | Thêm lọc khoảng ngày: 2 ô DatePicker "Từ ngày"/"Đến ngày" (150px, như S7), nối `QuoteFilter.From/To` đã có; chỉ chế độ Danh sách, Pipeline mờ 2 ô + tooltip |
| N6 | S11 | Cột "Ngày gửi" = ngày gửi lần đầu (dòng Nháp→Đã gửi đầu tiên trong `QuoteStatusHistory`); Nháp hiện "—" |
| N7 | S11 | Cột pipeline trống hiện đúng chữ "Kéo thương vụ vào đây." dưới dòng "0 thương vụ" |
| N8 | S12 | Đổi thứ tự hạng mục — **khuyến nghị giữ nút ↑/↓, sửa 1 dòng thiết kế V2-3; chờ Giám đốc quyết (mục 2 dưới đây)** |
| N9 | S13 | Thêm mục "＋ Thêm vật tư mới…" cuối ô chọn mã vật tư → mở đúng `MaterialDialog` của S8; lưu xong chọn sẵn vật tư mới, ở yên S13 |
| N10 | S15 | Hộp xác nhận "Cập nhật baseline" đúng chữ thiết kế + 2 nút [Hủy] [Chốt lại]; làm Window nhỏ mới (MessageBox không đổi được nhãn nút); focus mặc định Hủy |
| O1 | — | `DeleteBatch`: giữ xóa file sau commit + vòng xóa chịu lỗi từng file + quét dọn file `mau_*` mồ côi khi mở app |
| O2 | — | `CreatePlaceholder`: không có hàm tạo ảnh thì không INSERT dòng Photo (không dòng nào trỏ file chưa tồn tại) |
| O-3 | S8 | Tìm vật tư chuẩn hóa không dấu (chỉ tìm vật tư, vòng này); lọc trong bộ nhớ bằng Contains sau chuẩn hóa 2 phía |
| N2 | S0/S1 | `ViewHelper.TaskRow`: gán Dock cho đúng chip được thêm (chip chuyển sang mép phải, đúng ý định) |

**Không làm:** N3 (vật tư + phiếu mẫu vào đợt mẫu V1.1) và N4 (dữ liệu
mẫu V2) — vòng riêng, phải chạy lại toàn bộ test đợt mẫu.

## 2. Câu hỏi duy nhất cần Giám đốc quyết khi nhận bàn giao — N8

Thiết kế V2-3 ghi "Kéo-thả để đổi thứ tự dòng trong nhóm", code hiện
dùng nút ↑/↓ (chức năng đúng, SmokeTest đã kiểm). Đội đề xuất:

- **(a) Giữ nút ↑/↓ + sửa V2-3 cho khớp (đội đề xuất):** nút dùng
  được bằng bàn phím (Tab + Space/Enter); không đụng với các ô nhập
  sửa trực tiếp trong dòng; khớp API `MoveItem(id, up)` sẵn có (chỉ
  đổi 1 bước); đường nút đã qua SmokeTest; nhất quán với nút Xóa
  trong cùng dòng. Kèm điểm nhỏ: nút ↑ dòng đầu và nút ↓ dòng cuối
  trong mỗi nhóm phải mờ đi (hiện bấm vào không làm gì, tưởng nút
  hỏng).
- **(b) Làm kéo-thả đúng chữ thiết kế cũ:** cần tay cầm kéo ở đầu mỗi
  dòng + chỉ báo vị trí chèn + API mới đổi tới vị trí đích (không
  dùng `MoveItem` 1 bước). Đội sẽ viết bổ sung spec kéo-thả sau khi
  Giám đốc quyết — không tự code kéo-thả trong vòng này khi chưa có
  quyết.

Nếu Giám đốc chọn (a), đội sửa 1 dòng V2-3 thành "Nút ↑/↓ để đổi thứ
tự dòng trong nhóm (dòng đầu không có ↑, dòng cuối không có ↓)."
**Mọi mục còn lại đã chốt, không còn câu hỏi mở.**

## 3. Cho vòng code — đủ rõ để Đội Code phỏng vấn Giám đốc bằng grill-me

- **API đã có, chỉ nối UI:** `QuoteFilter.From/To` + `ListQuotes`
  (N5); `QuoteStatusHistory` + `ListHistory` (N6); `MoveItem`
  (N8); `MaterialDialog` + `AddMaterial` (N9).
- **Mới, đã spec sẵn trong V2-13:** hàm lấy ngày gửi
  (`QuoteService.GetSentDate` — mục N6); hàm chuẩn hóa không dấu
  (mục O-3); quét dọn `Photos/mau/` khi mở app (mục O1); Window
  xác nhận nhỏ cho N10 (mẫu `MaterialDialog`); `CreatePlaceholder`
  trả null khi không tạo được file (mục O2).
- **Hành vi không đổi (ghi rõ trong V2-13 để khỏi sửa nhầm):** N10
  chỉ đổi chữ + nút, service vẫn chụp ngày kế hoạch hiện tại; N8
  giữ nguyên `MoveItem`; O1 giữ nguyên thứ tự xóa sau commit.
- **Nghiệm thu cho Kiểm thử độc lập:** đã ghi cuối mục V2-13 (từng
  mục 1 dòng kiểm chứng, kể cả xem bằng mắt S0/S1 cho N2 và render
  pipeline trống cho N7).

## 4. Kiểm chứng khi viết thiết kế (đọc code 2.0.0, không sửa code)

- N5: `QuoteFilter.From/To` có thật (`QuoteService.cs:13-18`);
  `ListQuotes` đã áp `QuoteDate >= $from / <= $to`; hàng lọc S11
  hiện chỉ có Trạng thái + Tìm + "Xóa bộ lọc" (`QuotesView.xaml`).
- N6: `QuotesView.xaml.cs:97` hiện `UpdatedAtUtc` cho báo giá không
  phải Nháp; `SendQuote` → `ChangeStatus` → `InsertHistory` ghi
  dòng Nháp→Đã gửi; `ListHistory` trả theo `ChangedAtUtc, Id`.
- N7: `RenderPipeline` cột trống chỉ hiện tên giai đoạn + "0 thương
  vụ" (không có dòng "Kéo thương vụ vào đây.").
- N8: `QuoteEditView.xaml.cs:414-418` dùng nút ↑/↓ gọi
  `MoveItem(id, up)`; `MoveItem` ở đầu/cuối thì return không làm gì
  (`QuoteService.cs:685`).
- N9: `BomView.xaml.cs:94-105` — ô chọn chỉ liệt kê vật tư đã có;
  chưa chọn thì `RuleException` "Chọn vật tư trong kho trước (thêm
  vật tư ở S8 nếu chưa có)."; `MaterialDialog` có đủ 7 trường
  (Mã/Tên/Đơn vị/Nhóm/Tồn đầu/Mức cảnh báo/Mức nguy cấp).
- N10: `GanttView.xaml.cs:217-218` — `MessageBox` "Cập nhật baseline
  sẽ thay toàn bộ baseline cũ bằng ngày hiện tại của các việc. Tiếp
  tục?", nút Có/Không; app chưa có Window xác nhận chung (chỉ có
  các dialog riêng như `MaterialDialog`).
- O1: `SampleDataService.DeleteBatch` (dòng 242-300) — thu thập đường
  dẫn trước transaction, commit rồi mới xóa file; O2:
  `CreatePlaceholder` (dòng 422-443) — generator null vẫn INSERT
  dòng Photo với `FileSizeBytes = 0`.
- O-3: `InventoryService.cs:189` — `Code/Name LIKE $q COLLATE
  NOCASE`; N2: `ViewHelper.cs:96-97` — `SetDock` trên chip không
  được thêm + `StatusChip` thứ hai không có Dock.
- **Chưa kiểm chứng:** không chạy code, không test trên Windows —
  đây là thiết kế trên giấy, Đội Code + Kiểm thử độc lập kiểm chứng
  khi làm vòng code.
