# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Task Tracker Pro V1.1 (dữ liệu mẫu)

> **Kết luận: ĐẠT — đủ điều kiện trình Chủ tịch test máy thật.**
> **Ngày kiểm thử:** 04/12/2026 (tối, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Bản được test:** code tại `~/workspace/task-tracker-pro-noi-that/code/` (Đội Code bàn giao ~18:35, 21 file, không push GitHub).
> **Không sửa code, không sửa thiết kế.** Chỉ kiểm thử độc lập và báo cáo.
>
> **Lịch sử 1 điểm số (ghi rõ để không ai đọc nhầm):** lệnh giao đầu ghi nghiệm thu 5 dòng DB (4 Duyệt + 1 Trả lại). Trong lúc phòng đang test, Giám đốc đã đính chính (18:41, xác nhận lại 18:52, đã đối chiếu trực tiếp code): số đúng là **4 dòng (3 Duyệt + 1 Trả lại)** — dòng thứ 5 là 1 Duyệt gắn trên việc vẫn Chờ nghiệm thu, mâu thuẫn trạng thái; con số "4 dòng con" trong thiết kế từ đầu đã đúng. Probe chạy theo lệnh giao đầu đã bắt đúng điểm này (FAIL V5b trong log đầu); probe chạy lại theo số đã đính chính: **43/43 PASS**. Tin đính chính Giám đốc gửi lại vào phòng này không hiện trong lịch sử phòng (Giám đốc đã báo lại ở khung Giám đốc) — phòng đã tự đối chiếu từ khung Giám đốc và kiểm theo số 4 dòng.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| SmokeTest chạy lại độc lập | **87/87 PASS** (log `evidence/smoketest-87-20261204.log`) |
| Build Core / WPF Release | **0 warning / 0 error** cả hai; XAML 9/9 parse OK; `app.js` node --check OK |
| Probe v2 chạy lại (hồi quy F1–F12 của V1) | **17/17 PASS** — V1.1 không làm hỏng sửa chữa vòng trước |
| Probe v3 độc lập (V1.1 chuyên sâu, 43 check) | **43 PASS, 0 FAIL** (log đầu `probe-v3-20261204.log` có 1 FAIL V5b — bắt đúng lệnh giao đầu ghi sai 5 dòng nghiệm thu; log chạy lại theo số đã đính chính `probe-v3-20261204-final.log`: 43/43) |
| Web live v3 (HttpListener cổng 18083, curl độc lập) | **7/7 PASS** — mẫu hiện đúng, không có endpoint tạo/xóa mẫu |
| Hủy giữa lúc tạo (rollback) | **PASS** — ném `OperationCanceledException`, rollback toàn bộ, 0 dòng mẫu còn lại |
| **Kết luận** | **ĐẠT.** Toàn bộ tính năng V1.1 khớp thiết kế và khớp số đã được Giám đốc đính chính. Trình Chủ tịch test máy thật được. Phạm vi chưa test được trên VM vẫn ghi rõ ở §4 — Chủ tịch test máy thật sẽ là cửa kiểm chứng cuối cho phần giao diện WPF. |

## 2. Điểm số đã đính chính — nghiệm thu 4 dòng (đúng), không phải 5 dòng (lệnh giao đầu sai)

**Bằng chứng đo được (probe v3, V5a/V5b):** 1 đợt mẫu tạo ra đúng **4 dòng Approvals — 3 Duyệt + 1 Trả lại** (lý do "mặt đá bếp chưa phẳng"); xóa đợt đúng **67 dòng** (2 dự án + 12 việc + 36 checklist + 9 ảnh + 4 vật tư + 4 nghiệm thu). SmokeTest của Đội Code cũng assert đúng 4/67. Mã nguồn `SampleDataService.cs` gọi `InsertApproval` đúng 4 lần và ghi rõ: *"KHÔNG thêm dòng Duyệt (việc đã Duyệt thì phải Hoàn thành, không còn Chờ nghiệm thu)"*.

**Lệnh giao đầu (18:40) ghi:** "tổng 5 dòng DB (4 Duyệt + 1 Trả lại). Đúng, giữ nguyên." — đây là xác nhận của Giám đốc dựa trên báo cáo bàn giao đầu của Đội Code (ghi "5 dòng nghiệm thu").

**Đính chính của Giám đốc (18:41, xác nhận lại 18:52 sau cảnh báo của watcher):** số đúng là **4 dòng (3 Duyệt + 1 Trả lại)**, xóa đợt **67 dòng** — Giám đốc đã đối chiếu trực tiếp code, không tin lời đội. Lý do: dòng thứ 5 là 1 Duyệt gắn trên việc vẫn đang Chờ nghiệm thu — việc đã Duyệt thì phải Hoàn thành, không thể còn Chờ nghiệm thu; con số "4 dòng con" trong thiết kế V1.1-3 từ đầu đã đúng, không cần sửa. Phòng Code cũng đã tự sửa 5 → 4 trước đó và chạy lại test sạch.

**Kiểm chứng độc lập của phòng này — số 5 không thể đúng, vì mâu thuẫn với 3 điểm khác:**

1. **Mâu thuẫn với chính thiết kế V1.1-3.** Thiết kế ghi "Nghiệm thu (dòng con): **4**" và "Tổng dòng gốc: 18 + **~49 dòng con (checklist ~36 + ảnh 9 + nghiệm thu 4)**" = 67 dòng. Code làm đúng y thiết kế.
2. **Mâu thuẫn với phân bổ trạng thái đã xác nhận.** 4 Duyệt nghĩa là có 4 việc đã được duyệt. Nhưng chỉ có đúng 3 việc Hoàn thành; việc thứ 4 (đang Chờ nghiệm thu, đã bị trả lại 1 lần) mà có thêm 1 dòng Duyệt thì nó phải là Hoàn thành — khi đó Chờ nghiệm thu còn 1 và Hoàn thành thành 4, phá vỡ phân bổ Mới 2 · Đang làm 4 · Chờ nghiệm thu 2 · Hoàn thành 3 · Hủy 1.
3. **Mâu thuẫn với logic nghiệp vụ.** Việc bị trả lại đang ở Chờ nghiệm thu chính là thể hiện "đã gửi lại, đang chờ duyệt" — trạng thái của việc đã nói lên điều đó, không cần thêm 1 dòng Duyệt cho 1 việc chưa được duyệt.

**Kết luận điểm này:** code đúng, thiết kế đúng, đính chính của Giám đốc đúng. Probe chạy lại theo số 4 dòng: PASS. Không cần sửa code, không cần sửa thiết kế ở điểm này (chỉ cần đội thiết kế sửa Đang làm 3 → 4 trong V1.1-3 như Giám đốc đã nhờ — đó là điểm lệch số học còn lại của thiết kế, code đã làm đúng 4).

## 3. Đã kiểm chứng PASS (probe v3 + SmokeTest + Web live v3)

- **R1 không tự seed:** DB mới mở ra không có đợt mẫu, không có việc mẫu. `App.xaml.cs` không gọi `CreateBatch` ở đâu ngoài nút bấm.
- **Tạo đợt:** mã `MAU-20261204-01` đúng định dạng, `RootCount` 18, trạng thái Đang bật. Tạo lại khi đang bật → chặn. Thợ tạo/xóa → chặn (chỉ Quản lý).
- **Nội dung đợt:** 2 dự án mẫu (tên `[MẪU]`, mã DA-) · 12 việc (Mới 2 · Đang làm 4 · Chờ nghiệm thu 2 · Hoàn thành 3 · Hủy 1) · nhóm nhắc việc quá hạn 2 · hôm nay 2 · sắp tới 3 · xa (+7 ngày) 1 · xong 3 · hủy 1 · 36 checklist (3/việc, tick đúng: Hoàn thành 3/3, Đang làm 1–2/3, Mới/Hủy 0/3) · 9 ảnh mẫu (Trước 3 · Trong 3 · Sau 3, file tồn tại 9/9 trên đĩa) · 4 vật tư (Đề xuất 2 · Đã duyệt 1 · Thiếu 1, gạch men thiếu 20 m²) · việc ẩn thi công thô có ảnh Trước.
- **Đánh dấu mẫu:** mọi dòng mẫu mang đúng `SampleBatchId` (đếm trực tiếp bằng SQL trên cả 6 bảng, tổng 67); mọi tiêu đề việc + tên dự án mẫu đều có tiền tố `[MẪU]`; sửa việc/dự án mẫu gỡ tiền tố thì hệ thống thêm lại; sửa khi đã có tiền tố thì không nhân đôi `[MẪU] [MẪU]`.
- **Bộ lọc mẫu (S1):** chỉ mẫu = 12, chỉ thật = tổng − 12, mặc định cả hai. `TodayFor` xếp việc mẫu đúng nhóm (quá hạn 2 · hôm nay 1 · sắp tới 5 gồm 2 Chờ nghiệm thu — việc Chờ nghiệm thu không nằm nhóm Hôm nay theo đúng luật F6).
- **Kiểm tra nhiễm (đủ 5 biến thể, mỗi biến thể đều chặn xóa + liệt kê cụ thể, gỡ xong thì xóa được):** vật tư thật, checklist thật, nghiệm thu thật trên việc mẫu; việc thật trong dự án mẫu; ảnh thật trên việc mẫu (SmokeTest). Không biến thể nào bị lọt.
- **Xóa đợt:** đúng 67 dòng; file ảnh mẫu đã mất tay trước vẫn xóa được (lũy đẳng file); các file ảnh mẫu còn lại bị xóa khỏi đĩa; dữ liệu thật còn nguyên; header đợt giữ lại làm audit (Đã xóa + ngày xóa + 67 dòng); xóa lại trả 0, không lỗi; tạo lại sau xóa ra mã `MAU-20261204-02`.
- **Hủy giữa lúc tạo:** ném `OperationCanceledException`, rollback toàn bộ transaction, không còn đợt mẫu, không còn việc mẫu.
- **Sao lưu khi có mẫu (V1.1-8 S6):** `BackupNow` khi đang có mẫu tạo bản sao lưu chứa đủ mẫu (đợt đang bật + 12 việc mẫu + dữ liệu thật); khôi phục từ bản đó thì đợt mẫu về đúng trạng thái lúc sao lưu (đang bật, 12 việc).
- **Migrate DB thời V1:** dựng DB theo đúng schema V1 (không có bảng `SampleBatches`, không có cột `SampleBatchId`, có dữ liệu thật cũ) rồi mở bằng code V1.1 — migration thêm đủ cột cho 6 bảng, dữ liệu thật cũ còn nguyên (TT-000001), tạo đợt mẫu được ngay (12 việc, mã -01).
- **Web (thợ):** `/api/today` có việc mẫu kèm `isSample: true` + tiền tố `[MẪU]` (quá hạn 2 · hôm nay 1 · sắp tới 3 · chờ NT 2); `GET/POST /api/samples` → 404 (không có endpoint tạo/xóa mẫu trên Web); ảnh mẫu phục vụ được qua `/photos/mau/…` (200); bắt đầu việc mẫu qua Web được như việc thật (200, trạng thái → Đang làm); trang chính + `app.js` không có nút tạo/xóa dữ liệu mẫu.
- **Hồi quy V1:** probe v2 chạy lại nguyên văn trên code V1.1: **17/17 PASS** (F1 sao lưu WAL, F2 trùng tên ảnh, F3 411, F6 chờ NT hạn xa, F8 reopen, F9 "Thường", F12 WeekStart Chủ nhật, Q13 cầu nối xuất→nhập…).

## 4. Phạm vi CHƯA TEST (ghi rõ, không bịa)

- **Giao diện WPF chạy thật trên Windows:** nhóm Dữ liệu mẫu trong S6 (trạng thái A/B, bảng "Sẽ tạo"/"Đã tạo", nút tím 48px, nút xóa chữ đỏ), banner 40px, chip MẪU, luồng tạo/xóa có tiến độ % + nút Hủy trên giao diện thật, generator ảnh giữ chỗ `RenderTargetBitmap` (chỉ biên dịch sạch, chưa chạy — đường stub PNG của Core đã test, đường WPF thật chưa), dòng "BẢN MẪU — KHÔNG CÓ GIÁ TRỊ THẬT" trên bản in. Code XAML đã soát bằng mắt: banner 40px nền `#1E222D` viền trái vàng 3px chữ 14px + link đỏ "Xóa dữ liệu mẫu"; chip vàng `#F59E0B` chữ đen 13px đậm bo 4px; nhóm mẫu chỉ hiện khi `Role == QuanLy`; hộp xác nhận đúng chữ thiết kế V1.1-5/V1.1-6 — nhưng **chưa thấy chạy thật**, vẫn cần Windows thật.
- **Web trên điện thoại thật** (camera, mạng LAN) — giới hạn cũ từ V1.
- **Migrate trên DB thật của Chủ tịch (bản V1.0.0 đã cài)** — chỉ test trên DB V1 tái dựng theo schema, chưa test trên file DB thật từ máy Chủ tịch.
- **Đóng gói V1.1** — không thuộc phạm vi bàn giao này (không đụng `packaging/`; lỗi `uninstall.bat` thiếu `_is1` vẫn để lần đóng gói sau như đã chốt).

## 5. Ghi nhận (không tính FAIL, để đội Code / Giám đốc biết)

- **O1:** `DeleteBatch` xóa file ảnh mẫu SAU khi transaction DB đã commit. Nếu app chết đúng khoảng giữa thì còn sót file mẫu mồ côi trong `Photos/mau/` (không hại dữ liệu, file nào cũng mang tên `mau_*`).
- **O2:** `CreateBatch` với hàm tạo ảnh `null` vẫn ghi dòng Photo trỏ tới file chưa tồn tại (đường fallback trong `SampleDataService.CreatePlaceholder`). Trong app thật không chạm được (WPF luôn truyền `SamplePlaceholderImage.Create` ở `App.xaml.cs:111`) — chỉ là đường chết, nên thêm chặn hoặc ghi chú để sau này không ai gọi nhầm.
- **O3 (quy trình — đã được đính chính):** báo cáo bàn giao đầu của Đội Code ghi "5 dòng nghiệm thu" trong khi code trên đĩa là 4 dòng — bàn giao viết theo trạng thái đã qua, không theo code hiện tại. Đội Code cần đối chiếu lại số trong báo cáo với code trước khi bàn giao. Quyết định đã được Giám đốc xác nhận (5 dòng) sau đó đã được chính Giám đốc đính chính lại thành 4 dòng (18:41) sau khi đối chiếu code — quy trình đính chính đã chạy đúng, chỉ có tin đính chính gửi vào phòng Kiểm thử bị thất lạc (không hiện trong lịch sử phòng), nên phòng phải tự đối chiếu từ khung Giám đốc.

## 6. Bằng chứng kèm theo

- `test-team/evidence/smoketest-87-20261204.log` — SmokeTest chạy lại độc lập: 87 PASS / 0 FAIL.
- `test-team/evidence/probe-v2-chay-lai-v11-20261204.log` — probe v2 hồi quy: 17 PASS / 0 FAIL.
- `test-team/evidence/Probe-Independent-v3.cs` + `test-team/evidence/probe-v3-20261204.log` (lượt chạy đầu theo lệnh giao 5 dòng: 42 PASS / 1 FAIL V5b — bằng chứng bắt đúng điểm sai) + `test-team/evidence/probe-v3-20261204-final.log` (chạy lại theo số đã đính chính 4 dòng: **43 PASS / 0 FAIL**).
- `test-team/evidence/WebHost-QA-v3.cs` + `test-team/evidence/web-live-v3-20261204.log` — Web live v3: 7/7 PASS.
- `test-team/evidence/cancel-mid-create-20261204.log` — hủy giữa lúc tạo: rollback toàn bộ.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 04/12/2026.*
