# BẢNG KÊ NÚT/MENU/CHỨC NĂNG S0–S16 + KHUNG CHUNG + WEB — VIỆC 106 (CHUẨN BỊ KIỂM TAY)

> **Mục đích:** bảng kê để kiểm tay đầu-cuối trên máy Windows thật theo lệnh Chủ tịch 13:44 ngày 09/12/2026 ("phần mềm để SỬ DỤNG, không phải để nhìn").
> **Trạng thái:** CHUẨN BỊ — chỉ đọc code, KHÔNG phải kết luận kiểm thử. Chưa kiểm tay được vì Phòng không có máy Windows thật (đã báo Giám đốc ngay, đang chờ quyết leo thang lên Trợ lý/Chủ tịch).
> **Phạm vi:** toàn bộ nút/menu/chức năng nhìn thấy được trên S0–S16, top bar, sidebar, thanh trạng thái, và Web thợ. Code trên đĩa tại thời điểm kê (09/12/2026 chiều, sau khi Code đã sửa một phần F1–F8 của việc 104 trên đĩa).
> **Quy ước:** `Views/` = `code/src/TaskTrackerPro.Wpf/Views/`; `MW` = `MainWindow.xaml(.cs)`; `Web` = `code/src/TaskTrackerPro.Web/wwwroot/`. Lỗi trong handler `ViewHelper.Run(...)` đều hiện MessageBox (không lặng lẽ nuốt). Không có `NotImplementedException`, không có `TODO`/`FIXME` trong toàn bộ phạm vi đã kê.
> **Lưu ý F1–F8:** 8 điểm đã biết, đang sửa ở việc 104 — KHÔNG báo lại làm phát hiện mới; kiểm lại sau khi Code bàn giao việc 104. Trên đĩa đã thấy code sửa: F3 (S0 `SetFilter("attention")`), F4 (S1 sắp xếp 7 cột), F5 (S6 dòng Web thợ đúng chữ + trạng thái thật), F6 (S0/S3/S12/S14 panel lỗi inline + "Thử lại"), F7 (S7 tách 2 trạng thái nút trống), F8 (S14 câu "Chưa có đợt thanh toán nào."), F1 (S16 badge "N TV" đã sửa viền outline), F2 (S16 dòng gợi ý quét đã có).
> **Lưu ý Zalo:** `ZaloService` không có HttpClient, không gọi Zalo OA/ZNS — mọi tính năng S16 chỉ soạn nháp trong DB + sao chép clipboard, người dùng tự gửi bằng Zalo của mình (không có gửi tự động). Đây là thiết kế, không phải lỗi — khi kiểm tay cần phân biệt "gửi tay qua clipboard (đúng thiết kế)" với "chỉ để nhìn".

## 0. Dùng chung — Dòng việc `ViewHelper.TaskRow` (`Views/ViewHelper.cs:135`)

Dùng ở S0, S1 (Danh sách), S2 (thẻ Kanban), S4 (khối việc quá hạn). Toàn bộ thẻ là vùng bấm.

| # | Nút / vùng bấm | Vị trí | Handler → hành vi thật |
|---|---|---|---|
| R1 | Thẻ việc (bấm vào thẻ) | `ViewHelper.cs:222-224` | `MouseLeftButtonUp` → `onOpen(t)` — mở S3 của việc đó. Không ghi DB. |
| R2 | "Bắt đầu" (chỉ khi trạng thái Mới, chỉ S0) | `ViewHelper.cs:198-199` | `Run(() => svc.StartTask)` — Mới → Đang làm, ghi DB + `RefreshAll`. |
| R3 | "Chụp ảnh" (chỉ S0) | `ViewHelper.cs:200` | `PickAndStorePhoto(t)` — OpenFileDialog (jpg/png) → hộp `PhotoKindDialog` chọn loại Trước/Trong/Sau → nén JPEG ≤ `MaxPhotoBytes` → `Photos.Store` (file ngoài DB) → MessageBox "Đã lưu ảnh." → `RefreshAll`. |
| R4 | "Gửi nghiệm thu" (chỉ khi Đang làm, chỉ S0; nút chính) | `ViewHelper.cs:201-208` | `Run(...)` — kiểm `SubmitApprovalBlockReason`: bị chặn (thiếu ảnh Sau...) thì chỉ MessageBox cảnh báo, KHÔNG gửi; đủ thì `SubmitForApproval` → Chờ nghiệm thu, ghi DB. |

## 1. S0 — Việc hôm nay (`TodayView.xaml` / `.xaml.cs`)

| # | Nút / vùng bấm | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 0.1 | "+ Tạo việc nhanh" (nút chính, góc phải tiêu đề) | `TodayView.xaml:14` / `.xaml.cs:93` | `QuickCreate_Click` — mở S5 tạo nhanh (`Show("Edit", quickCreate: true)`) — chỉ 4 trường bắt buộc. |
| 0.2 | Thẻ số "Việc quá hạn" | `TodayView.xaml:21` / `.xaml.cs:94` | `CardOverdue_Click` — bật/tắt bộ lọc `overdue` cho danh sách dưới (bấm lần 2 về "all") + `Refresh()`. |
| 0.3 | Thẻ số "Việc hôm nay" | `TodayView.xaml:25` / `.xaml.cs:95` | `CardToday_Click` — bật/tắt bộ lọc `today`. |
| 0.4 | Thẻ số "Chờ nghiệm thu" | `TodayView.xaml:29` / `.xaml.cs:96` | `CardWaiting_Click` — bật/tắt bộ lọc `waiting`. |
| 0.5 | "Thử lại" (panel lỗi tải, chỉ hiện khi tải lỗi) | `TodayView.xaml:50` / `.xaml.cs:34` | `Retry_Click` — gọi lại `Refresh()`. **F6 đã biết (việc 104).** |
| 0.6 | `SetFilter("attention"/"overdue"/"waiting")` (gọi từ ngoài) | `.xaml.cs:87-92` | **F3 đã biết** — nút "Xem tất cả" ở panel thông báo mở S0 đã lọc quá hạn/chờ nghiệm thu. |

## 2. S1 — Danh sách việc (`TaskListView.xaml` / `.xaml.cs`)

| # | Nút / vùng bấm | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 1.1 | "+ Tạo việc" (nút chính) | `TaskListView.xaml:16` / `.xaml.cs:496` | `Create_Click` — mở S5 tạo việc đầy đủ (`Show("Edit")`). |
| 1.2 | "Danh sách" (chế độ xem) | `TaskListView.xaml:23` / `.xaml.cs:427` | `ListMode_Click` — đổi `_mode = List`, về trang 1, `Refresh()`. |
| 1.3 | "Bảng" (chế độ xem) | `TaskListView.xaml:24` / `.xaml.cs:428` | `TableMode_Click` — đổi `_mode = Table`, về trang 1, `Refresh()`. Bảng 7 cột, hàng 36px. |
| 1.4 | "Eisenhower" (chế độ xem) | `TaskListView.xaml:25` / `.xaml.cs:429` | `EisenhowerMode_Click` — đổi `_mode = Eisenhower`, về trang 1, `Refresh()`. Lưới 2×2 (Q1–Q4). |
| 1.5 | Ô tìm (placeholder "Tìm theo tiêu đề, mã việc, tên thợ…") | `.xaml.cs:60-62` | `TextChanged` → `Filter_Changed` — lọc theo `Search`, về trang 1, `Refresh()`. Gõ là lọc ngay. |
| 1.6 | Dropdown "Dự án" | `.xaml.cs:63` | `SelectionChanged` → `Filter_Changed` — lọc `ProjectId`; danh sách nạp lại mỗi `Refresh()`. |
| 1.7 | Dropdown "Người" | `.xaml.cs:64` | `SelectionChanged` → `Filter_Changed` — lọc `AssigneeId`. |
| 1.8 | Dropdown "Trạng thái" | `.xaml.cs:65` | `SelectionChanged` → `Filter_Changed` — lọc `Status` (5 trạng thái). |
| 1.9 | Dropdown "Ưu tiên" | `.xaml.cs:66` | `SelectionChanged` → `Filter_Changed` — lọc `Priority`. |
| 1.10 | Dropdown "Dữ liệu mẫu" | `.xaml.cs:67` | `SelectionChanged` → `Filter_Changed` — hiện cả thật và mẫu / chỉ mẫu / ẩn mẫu (`SampleFilter`). |
| 1.11 | Checkbox "Quá hạn" | `.xaml.cs:68-69` | `Checked/Unchecked` → `Filter_Changed` — lọc `Overdue = true`. |
| 1.12 | Checkbox "Chờ nghiệm thu" | `.xaml.cs:70-71` | `Checked/Unchecked` → `Filter_Changed` — lọc `WaitingApproval = true`. |
| 1.13 | "Xóa bộ lọc" (hàng lọc, TextButton) | `.xaml.cs:73-74` | `ClearFilter_Click` (`.xaml.cs:431`) — xóa `_preset` + reset hết ô lọc + về trang 1 + `Refresh()`. |
| 1.14 | "+ Tạo việc mới" (panel trống, chỉ khi trống hẳn) | `TaskListView.xaml:38` / `.xaml.cs:496` | `Create_Click` — như 1.1. |
| 1.15 | "Xóa bộ lọc" (panel trống do lọc) | `TaskListView.xaml:39` / `.xaml.cs:431` | `ClearFilter_Click` — như 1.13. |
| 1.16 | "Tải lại" (panel lỗi tải) | `TaskListView.xaml:44` / `.xaml.cs:451` | `Reload_Click` — gọi lại `Refresh()`. Lỗi hiện đúng lỗi thật (`ErrorText`). |
| 1.17 | "← Trước" (phân trang) | `TaskListView.xaml:54` / `.xaml.cs:497` | `Prev_Click` — lùi 1 trang nếu `_page > 1`; trang 1 thì không làm gì (không thông báo). PageSize 50. |
| 1.18 | "Sau →" (phân trang) | `TaskListView.xaml:56` / `.xaml.cs:498` | `Next_Click` — tiến 1 trang nếu `_page * 50 < _total`; hết trang thì không làm gì (không thông báo). |
| 1.19 | Tiêu đề cột chế độ Bảng — bấm để sắp xếp | `.xaml.cs:260-280` (gọi `TableSort_Click` `.xaml.cs:302`) | `MouseLeftButtonUp` trên nhãn — **F4 đã biết (việc 104)** — cả 7 cột đều sắp xếp được, cột đang sắp xếp hiện mũi tên ↑/↓; cùng cột → đảo chiều; cột mới → chiều mặc định (% thì giảm dần). |
| 1.20 | Hàng việc chế độ Bảng (bấm vào hàng) | `.xaml.cs:290-293` | `MouseLeftButtonUp` — mở S3 của việc đó. Không sửa inline. |
| 1.21 | Thẻ việc Eisenhower (bấm vào thẻ) | `.xaml.cs:389` | `MouseLeftButtonUp` — mở S3 của việc đó. |
| 1.22 | Kéo thẻ Eisenhower sang ô khác (kéo-thả) | `.xaml.cs:394` (`MouseMove`) + `.xaml.cs:404` (`Quadrant_Drop`) | `DragDrop.DoDragDrop` → thả vào ô — hỏi xác nhận MessageBox ("Đổi ưu tiên …? (Hạn không đổi.)") → `UpdatePriority` (ghi DB) + `Refresh()`. Kéo sang ô cùng ưu tiên thì không đổi gì, không hỏi. Hạn không đổi. |

## 3. S2 — Bảng tiến độ / Kanban (`KanbanView.xaml` / `.xaml.cs`)

| # | Nút / vùng bấm | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 2.1 | "+ Tạo việc" (nút chính) | `KanbanView.xaml:15` / `.xaml.cs:186-189` | `Create_Click` — mở S5 tạo việc, dự án chọn sẵn = dự án đang chọn ở `ProjectPicker` (`Show("Edit", null, projectId)`). |
| 2.2 | "Kanban" (chế độ xem) | `KanbanView.xaml:21` / `.xaml.cs:304` | `KanbanMode_Click` — đổi về Kanban 4 cột, `Refresh()`. |
| 2.3 | "Tải theo người" (chế độ xem) | `KanbanView.xaml:22` / `.xaml.cs:305` | `WorkloadMode_Click` — đổi sang Workload (lưới 7 ngày), `Refresh()`. |
| 2.4 | Dropdown "Dự án" | `KanbanView.xaml:29` / `.xaml.cs:185` | `ProjectPicker_Changed` — đổi dự án → `Refresh()` (nạp lại cột/lưới theo dự án). |
| 2.5 | "+ Tạo việc mới" (panel trống, khi dự án chưa có việc nào) | `KanbanView.xaml:32` / `.xaml.cs:186` | `Create_Click` — như 2.1. |
| 2.6 | Kéo thẻ Kanban vào nhóm giai đoạn trong cột | `.xaml.cs:144` (`Card_MouseMove`) + `.xaml.cs:152` (`StageGroup_Drop`) | `DragDrop` → thả — hỏi xác nhận MessageBox ("Chuyển {mã} sang giai đoạn …?") → `UpdateTask` đổi đúng giai đoạn của nhóm đó (ghi DB + ghi lịch sử) + `Refresh()`. Thả đúng giai đoạn cũ thì không làm gì. |
| 2.7 | Kéo thẻ Kanban vào khoảng trống của cột | `.xaml.cs:161` (`Column_Drop`) | `DragDrop` → thả — như 2.6 nhưng đổi về giai đoạn ĐẦU của cột (VD cột "Thi công" → "Thi công thô"). |
| 2.8 | Ô lưới Workload (bấm vào ô số việc / ô "–") | `.xaml.cs:238-249` | `MouseLeftButtonUp` — mở S1 đã lọc sẵn theo người + ngày đó (`ShowList(TaskFilter{ProjectId, AssigneeId, DueDate})`). Ô "–" (0 việc) cũng bấm được → mở S1 trống đã lọc. |

Ghi chú S2: chế độ Workload hiện cả khi dự án chưa có việc nào (toàn ô "–", không hiện EmptyPanel — đó chính là thông tin "không ai quá tải"). Ngưỡng tải mặc định 3 việc/ngày, đổi trong S6 nhóm "Chung"; ô vượt ngưỡng nền vàng nhạt, vượt 1,5× nền đỏ nhạt.

## 4. S3 — Chi tiết việc (`TaskDetailView.xaml` / `.xaml.cs`)

| # | Nút / vùng bấm | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 3.1 | Nút chính đầu màn (nhãn đổi theo trạng thái): "Bắt đầu làm" / "Gửi nghiệm thu" / "Duyệt" / "Mở lại việc" | `TaskDetailView.xaml:13` / `.xaml.cs:356-377` | `Primary_Click` — Mới → `StartTask`; Đang làm → kiểm `SubmitApprovalBlockReason` (bị chặn thì chỉ MessageBox cảnh báo, không gửi) rồi `SubmitForApproval`; Chờ nghiệm thu → `DecideApproval(approved: true)`; Hoàn thành → `ReopenTask`. Hủy → nút ẩn. Tất cả ghi DB + `RefreshAll`. |
| 3.2 | "Sửa" (đầu việc) | `.xaml.cs:86` | `ActionButton` — mở S5 sửa việc đó (`Show("Edit", t.Id)`). |
| 3.3 | "Hủy việc" (DangerTextButton; ẩn khi Hoàn thành/Hủy) | `.xaml.cs:87-94` | Click + `MessageBox.YesNo` — xác nhận "Hủy việc này? Lịch sử vẫn giữ lại." → `CancelTask(id, "Hủy từ màn chi tiết")`, ghi DB + `RefreshAll`. |
| 3.4 | Checkbox từng bước checklist (bấm tick/bỏ tick) | `.xaml.cs:146-148` | `Checked/Unchecked` — `SetChecklistDone(id, true/false)` → ghi DB + `Refresh()` (tính lại % checklist). |
| 3.5 | Chip "×N" (chỉ khi trọng số > 1; bấm mở menu) | `.xaml.cs:150-151` + `WeightChip` `.xaml.cs:296-317` | Click → mở `ContextMenu` — menu 5 mục "Trọng số 1..5" (mục đang chọn có tick) → `SetChecklistWeight` → ghi DB + `Refresh()`. |
| 3.6 | Ô nhập bước mới + "Thêm bước" | `.xaml.cs:156-163` | `ActionButton` — `AddChecklistStep(t.Id, stepBox.Text)` → ghi DB + `Refresh()`; lỗi thì MessageBox "Không lưu được. …", giữ dữ liệu đã nhập. |
| 3.7 | "Chụp ảnh Trước / Trong / Sau" (3 nút, 1 nút mỗi nhóm ảnh) | `.xaml.cs:179` | `ActionButton` → `PickAndStorePhoto(t)` — như R3 (mở file picker → hộp chọn loại ảnh → nén → lưu file → MessageBox "Đã lưu ảnh." → `RefreshAll`). |
| 3.8 | "Xóa ảnh" (dưới mỗi ảnh) | `.xaml.cs:166-171` | Click + `MessageBox.YesNo` — xác nhận "Xóa ảnh này? Không hoàn tác được." → `DeletePhoto(id)` (chỉ người làm/giao/quản lý theo luật F5 trong Core) → ghi DB + `Refresh()`. |
| 3.9 | "Kiểm tra kho" (CompactButton 32px; chỉ dòng vật tư trạng thái Thiếu) | `.xaml.cs:200-203` | Click — mở S8 đã lọc đúng vật tư đó (`ShowInventory(m.Name, t.Id)`). Chỉ xem, không sửa kho từ S3. |
| 3.10 | Ô nhập tên vật tư + ô số lượng + "Báo thiếu vật tư" | `.xaml.cs:193-214` | `ActionButton` — `ReportMaterial(t.Id, tên, số lượng, shortage: true)` → ghi DB + `Refresh()`; lỗi thì MessageBox "Không lưu được. …", giữ dữ liệu. Số lượng gõ sai → mặc định 1. |
| 3.11 | "Khách đã xác nhận" (nút chính; chỉ khi Chờ nghiệm thu VÀ vai trò khác Thợ) | `.xaml.cs:239-244` | `ActionButton(primary)` — `RecordAcceptance(t.Id, tên khách, SĐT)` — lấy tên/SĐT từ 2 ô nhập trên màn (mặc định từ báo giá/dự án) → ghi DB + `Refresh()`. 1 việc 1 biên bản, ghi lại thì cập nhật bản cũ. |
| 3.12 | "Xuất biên bản nghiệm thu (PDF)" (chỉ khi đã có biên bản xác nhận) | `.xaml.cs:245` | `ActionButton` → `ExportAcceptancePdf` (`.xaml.cs:334-350`) — mở `SaveFileDialog` → ghi file PDF biên bản (mẫu `AcceptancePdfWriter`, ảnh chỉ liệt kê tên/loại/giờ, không nhúng ảnh) → MessageBox báo đường dẫn file. |
| 3.13 | Ô "Lý do (bắt buộc khi trả lại sửa)" + "Trả lại sửa" (chỉ khi Chờ nghiệm thu) | `.xaml.cs:250-258` | `ActionButton` — `DecideApproval(t.Id, approved: false, reasonBox.Text)` → trả việc về Đang làm, ghi DB + `RefreshAll`. |
| 3.14 | "Thử lại" (panel lỗi khi việc không tồn tại) | `.xaml.cs:40-44` | Click — quay về S1 (`Show("List")`). **F6 đã biết (việc 104)** — lỗi inline "Không mở được việc này — việc không tồn tại." + "Thử lại", đã có code trên đĩa. |

## 5. S4 — Tổng quan dự án (`ProjectOverviewView.xaml` / `.xaml.cs`)

| # | Nút / vùng bấm | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 4.1 | "Xuất danh sách (in/PDF)" (nút chính) | `ProjectOverviewView.xaml:14` / `.xaml.cs:178-200` | `Export_Click` — mở `PrintDialog` in danh sách việc (FlowDocument, chữ đen ≥14px; có dòng "BẢN MẪU — KHÔNG CÓ GIÁ TRỊ THẬT" nếu có việc mẫu) → **đồng thời** ghi file CSV ra Desktop (`danh-sach-viec-{mã}.csv` qua `ExportProjectCsv`) → MessageBox báo đường dẫn CSV. Nếu chưa có dự án nào thì không làm gì (return lặng lẽ). |
| 4.2 | Dropdown chọn dự án | `ProjectOverviewView.xaml:19` / `.xaml.cs:141-144` | `ProjectPicker_Changed` — đổi dự án → `Refresh(id)` nạp lại toàn màn. |
| 4.3 | "+ Tạo dự án" | `ProjectOverviewView.xaml:20` / `.xaml.cs:147-161` | `CreateProject_Click` — mở hộp `ProjectCreateDialog` → `AddProject` (trống) hoặc `CreateProjectFromTemplate` (mẫu "Nội thất 5 bước" → tạo sẵn 5 việc + checklist mặc định, không gán ngày) → ghi DB + `Refresh(p.Id)`. |
| 4.4 | "Sửa dự án" | `ProjectOverviewView.xaml:21` / `.xaml.cs:163-176` | `EditProject_Click` — mở hộp `ProjectCreateDialog` với dự án hiện tại → `UpdateProject` → ghi DB + `Refresh(project.Id)`. Nếu chưa có dự án nào thì không làm gì (return lặng lẽ, không thông báo). |
| 4.5 | Hộp "Tạo dự án" / "Sửa dự án" (`ProjectCreateDialog`, `.xaml.cs:204-266`): ô Tên dự án (bắt buộc) / Khách hàng / Địa chỉ / Người phụ trách; dropdown "Chọn mẫu dự án" (chỉ khi tạo mới); nút "Lưu dự án" / "Lưu thay đổi" | `.xaml.cs:244-251` | Click nút Lưu — kiểm tên trống → MessageBox "Tên dự án không được để trống." (không đóng hộp); đủ tên → `DialogResult = true`, trả về cho 4.3/4.4 lưu. |

## 6. S5 — Tạo / sửa việc (`TaskEditView.xaml` / `.xaml.cs`)

Form 1 cột, MaxWidth 760. Mã việc tự sinh TT-000001, không sửa tay. Người giao tự lấy từ tài khoản đăng nhập. Chế độ tạo nhanh (từ S0) chỉ hiện 4 trường bắt buộc (Dự án, Vị trí, Tiêu đề, Người làm chính, Hạn xong) — ẩn Hạn bắt đầu, Ưu tiên, Giai đoạn, Mô tả, Checklist mẫu, Dùng mẫu việc.

| # | Ô / nút | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 5.1 | Dropdown "Dự án (bắt buộc)" | `.xaml.cs:38-41` | Chọn dự án cho việc. Mặc định chọn dự án truyền vào (từ S2/S4) hoặc dự án đầu tiên. |
| 5.2 | Ô "Vị trí — phòng / khu vực (bắt buộc)" | `.xaml.cs:43` | Nhập tay. |
| 5.3 | Ô "Tiêu đề — động từ + đối tượng (bắt buộc)" | `.xaml.cs:44` | Nhập tay. |
| 5.4 | Dropdown "Người làm chính (bắt buộc — chọn tài khoản, không gõ text)" | `.xaml.cs:45-46, 52-53` | Chọn tài khoản; mặc định = người đang đăng nhập. |
| 5.5 | Dropdown "Người hỗ trợ (tùy chọn)" | `.xaml.cs:47-48, 54` | Có mục "— Không có —". |
| 5.6 | DatePicker "Hạn xong (bắt buộc)" | `.xaml.cs:56-57` | Mặc định hôm nay + 3 ngày (tạo mới). |
| 5.7 | DatePicker "Hạn bắt đầu (tùy chọn)" — chỉ form đầy đủ | `.xaml.cs:60-61` | Tùy chọn. |
| 5.8 | Dropdown "Ưu tiên" — chỉ form đầy đủ | `.xaml.cs:62-64` | 4 mức; mặc định Thường. |
| 5.9 | Dropdown "Giai đoạn thi công" — chỉ form đầy đủ | `.xaml.cs:65-67` | 8 giai đoạn; mặc định Khảo sát. |
| 5.10 | Ô "Mô tả ngắn (tùy chọn)" — chỉ form đầy đủ | `.xaml.cs:68` | TextBox 1 dòng. |
| 5.11 | Ô "Checklist mẫu — mỗi bước 1 dòng (tùy chọn)" — chỉ form đầy đủ | `.xaml.cs:69-71` | Cao 96px, AcceptsReturn; mỗi dòng = 1 bước checklist khi lưu. |
| 5.12 | Dropdown "Dùng mẫu việc (tùy chọn)" — chỉ khi tạo mới, không sửa | `.xaml.cs:76-90` | `SelectionChanged` — chọn 1 trong 5 mẫu việc → tự điền checklist mặc định vào ô 5.11 + tự đặt giai đoạn theo mẫu (`TemplateSteps.ToStage`). Chọn "— Không dùng mẫu —" thì không làm gì. |
| 5.13 | "Lưu việc" (nút chính, cuối form) | `.xaml.cs:109-110` → `Save_Click` `.xaml.cs:153-193` | Kiểm: chưa chọn dự án → lỗi; chưa chọn người làm → lỗi; chưa chọn hạn xong → lỗi. Tạo mới → `AddTask` (mã tự sinh) → mở S3 việc mới; sửa → `UpdateTask` → mở S3. Lỗi hiện inline đỏ dưới nút Lưu ("Không lưu được. …"), giữ nguyên dữ liệu đã nhập, không xóa form. |
| 5.14 | "Hủy" (cuối form, cạnh nút Lưu) | `.xaml.cs:111-112` | Quay về S0 (`Show("Today")`), bỏ hết dữ liệu đã nhập, không hỏi xác nhận. |

## 7. S6 — Cài đặt & Sao lưu (`SettingsView.xaml` / `.xaml.cs`)

Màn dựng hoàn toàn bằng code-behind (`Refresh()` xây lại `Body`), chỉ có 1 nút trong XAML. Thứ tự bấm tay: từ trên xuống.

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 6.1 | "Sao lưu ngay" (PrimaryButton, góc phải tiêu đề) | `SettingsView.xaml:12` / `.xaml.cs:379` | `Backup_Click` — `AppState.Tasks.BackupNow()` → ghi file sao lưu DB (copy file DB + ngày giờ), cập nhật `LastBackupAtUtc`, MessageBox hiện đường dẫn file, `Refresh()`. **Ghi DB** (cài đặt lần sao lưu cuối). |
| 6.2 | Ô nhập ngưỡng tải Workload (TextBox, rộng 80) + nút "Lưu ngưỡng tải" (nhóm "Chung") | `.xaml.cs:56-68` | Lambda → `ViewHelper.Run` — parse số nguyên, lỗi nếu <1 hoặc >99 (`RuleException` → MessageBox lỗi). Đúng thì `s.WorkloadDailyThreshold = v`, `SaveSettings`, `MarkSaved`, MessageBox "Đã lưu ngưỡng tải: N việc/ngày.", `Refresh()`. **Ghi DB.** |
| 6.3 | RadioButton "Sáng" / "Tối" (nhóm "Giao diện") | `.xaml.cs:72-80` | `Checked` — ghi ngay vào DB khi chọn: `ThemeSettings.SetTheme(db, Light/Dark)` + `MarkSaved()`. **Không áp dụng ngay** — dòng ghi chú "Đổi theme áp dụng khi khởi động lại app." Kiểm tay: chọn Tối → đóng/mở lại app → toàn app tối. |
| 6.4 | Thẻ xem trước "Sáng" / "Tối" (2 Border 220px, con trỏ Hand) | `.xaml.cs:88-94, 340-368` | `MouseLeftButtonUp` — bấm thẻ = chọn radio tương ứng (`lightRadio.IsChecked = true`). Chỉ là shortcut chọn theme, không mở gì thêm. |
| 6.5 | 3 ô nhập Tên công ty / Địa chỉ / Liên hệ + nút "Lưu thông tin công ty" (nhóm "Thông tin công ty") | `.xaml.cs:104-128` | Lambda → `ViewHelper.Run` — trim 3 ô → `SaveSettings` → `MarkSaved` → MessageBox "Đã lưu thông tin công ty." → `Refresh()`. **Ghi DB.** Dùng khi xuất PDF báo giá/hợp đồng; để trống thì PDF hiện câu "Chưa nhập thông tin công ty". |
| 6.6 | Ô tên người (TextBox 240px) + dropdown vai trò (Quản lý/Giám sát/Thợ, mặc định Thợ) + nút "Thêm người" (nhóm "Người dùng & quyền") | `.xaml.cs:142-152` | Lambda → `ViewHelper.Run` — `svc.AddUser(name, role)` → `MarkSaved` → `Main.RefreshAll()`. **Ghi DB** (thêm user mới). Không có nút sửa/khóa/xóa/đổi vai trò từng người trên màn này — danh sách user chỉ là dòng `Info` chữ (`.xaml.cs:139-140`). |
| 6.7 | Expander "Dữ liệu mẫu" (chỉ Quản lý thấy; `FocusSampleGroup()` mở từ banner toàn app) | `.xaml.cs:182-192` | `IsExpanded` — bấm tiêu đề để mở/gập. Trạng thái A (chưa có đợt): hiện bảng "Sẽ tạo" + nút 6.8. Trạng thái B (đang có đợt): dòng trạng thái đợt + bảng "Đã tạo" + nút 6.9, 6.10. |
| 6.8 | "Tạo dữ liệu mẫu" (PrimaryButton, cao 48, chỉ trạng thái A) | `.xaml.cs:218-226` → `CreateSample_Click` (`.xaml.cs:271`) | MessageBox xác nhận (ghi rõ 18 bản ghi mẫu, tiền tố [MẪU]) → chạy nền `AppState.Samples.CreateBatch` có thanh tiến độ % + nút **Hủy** trên thanh tiến độ chung (`OnProgressCancel`) → xong: MessageBox tóm tắt mã đợt + số bản ghi, `RefreshAll()`; bấm Hủy: "Đã hủy — không tạo dòng nào."; lỗi: MessageBox lỗi + `Refresh()`. **Ghi DB** (2 dự án, 12 việc, 4 vật tư, 9 ảnh, ~36 checklist, 4 nghiệm thu). |
| 6.9 | "Xóa toàn bộ dữ liệu mẫu" (DangerTextButton, cao 48, chỉ trạng thái B) | `.xaml.cs:245-253` → `DeleteSample_Click` (`.xaml.cs:309`) | MessageBox xác nhận (không hoàn tác) → `CheckContamination`: nếu dữ liệu thật gắn vào mẫu thì **từ chối + liệt kê** các điểm chặn → nếu sạch: `DeleteBatch` 1 transaction, MessageBox số dòng đã xóa. **Ghi DB.** |
| 6.10 | "Xem việc hôm nay" (chỉ trạng thái B) | `.xaml.cs:254` | Lambda — `AppState.Main.Show("Today")` — chỉ chuyển màn S0, không làm gì khác. |
| 6.11 | "Khôi phục từ file sao lưu" (nhóm "Sao lưu / Khôi phục") | `.xaml.cs:177-197` | Lambda — MessageBox cảnh báo ghi đè → `OpenFileDialog` lọc `*.db` → `WalCheckpoint()` → `Dispose()` DB → xóa file `-wal`/`-shm` → `File.Copy` đè file DB → MessageBox "Đã khôi phục. Khởi động lại app…" → **`Application.Current.Shutdown()` (tắt app)**. Kiểm tay: phải mở lại app sau khôi phục; kiểm dữ liệu đã khôi phục đúng file đã chọn. |
| 6.12 | Dòng "Web thợ (LAN): http://localhost:8080 — đang chạy/dừng" (nhóm "Chung") | `.xaml.cs:48` | Chỉ đọc, không phải nút — text tĩnh, trạng thái lấy thật từ `AppState.Web.IsRunning`. **F5 đã biết (việc 104) — code trên đĩa đã đúng chữ spec.** Kiểm tay: dừng/chạy Web rồi mở lại S6 xem chữ đổi theo không. |

## 8. S7 — Dashboard (`DashboardView.xaml` / `.xaml.cs`)

Quyền: hàng KPI + khối nhật ký **chỉ Quản lý** thấy (Thợ/Giám sát không thấy cả hai). 6 biểu đồ ai cũng thấy (dữ liệu tự phạm vi theo user).

### A. Tiêu đề + hàng lọc

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 7.1 | "Xuất báo cáo (in/PDF)" (PrimaryButton duy nhất, TabIndex 1) | `DashboardView.xaml:56` / `.xaml.cs:930` | `Export_Click` — nếu chưa có dữ liệu/lỗi tải → MessageBox cảnh báo "Chưa có dữ liệu… bấm Thử lại". Nếu có: dựng `FlowDocument` (tiêu đề + ngày xuất + mô tả bộ lọc + dòng "BẢN MẪU — KHÔNG CÓ GIÁ TRỊ THẬT" nếu đang bật đợt mẫu) → render 6 biểu đồ thành ảnh PNG 900×300 (BĐ4/BĐ5 không phải biểu đồ vẽ → chỉ bảng số liệu) + bảng số liệu từng mục, thanh tiến độ % có nút **Hủy** → mở `PrintDialog` → in (`PrintDocument`). Bấm Hủy ở hộp thoại in thì thoát im lặng, không báo gì. Lỗi trong lúc xuất → MessageBox "Không xuất được báo cáo: …". |
| 7.2 | Dropdown "Dự án:" (200px, "Tất cả dự án" + từng dự án) | `.xaml.cs:82, 125-136` | `SelectionChanged` → `Filter_Changed` — đổi là `Refresh()` ngay (tải lại cả 6 biểu đồ + KPI + nhật ký theo `DashboardFilter`). |
| 7.3 | Dropdown "Người làm:" (200px) | `.xaml.cs:83` | `SelectionChanged` → `Filter_Changed` — như 7.2. |
| 7.4 | Dropdown "Khoảng ngày:" (Tuần này / 4 tuần qua / 8 tuần qua / Tùy chọn; mặc định 4 tuần qua) | `.xaml.cs:84, 112-116` | `SelectionChanged` → `Range_Changed` — chọn "Tùy chọn" thì hiện 2 ô ngày 7.5; các mục khác ẩn 2 ô ngày. Đổi là `Refresh()`. |
| 7.5 | DatePicker "Từ:" / "Đến:" (150px, ẩn trừ khi chọn "Tùy chọn") | `.xaml.cs:85-86, 100-101` | `SelectedDateChanged` → `Filter_Changed` — đổi ngày là `Refresh()`. |
| 7.6 | "Xóa bộ lọc" (TextButton, TabIndex 7) | `.xaml.cs:107-108` | `ClearFilter_Click` (`.xaml.cs:906`) — reset: dự án = Tất cả, người = Tất cả, khoảng ngày = 4 tuần qua, xóa 2 ngày, ẩn 2 ô ngày → `Refresh()`. |
| 7.7 | Số kết quả "N việc" (TextBlock cuối hàng lọc) | `.xaml.cs:90, 180` | Chỉ hiển thị — tổng việc trong phạm vi lọc; rỗng khi lỗi tải. |

### B. Trạng thái trống toàn màn

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 7.8 | "Tạo dự án đầu tiên" (chỉ khi DB chưa có dự án nào) / "+ Tạo việc đầu tiên" (đã có dự án nhưng chưa có việc) — cùng 1 nút `CreateFirstButton`, đổi chữ theo trạng thái | `DashboardView.xaml:65-68`; `.xaml.cs:185-186, 922-928` | `CreateFirst_Click` — chưa có dự án → `Show("Projects")` (mở S4, nơi có "+ Tạo dự án"); đã có dự án → `Show("Edit")` (mở form tạo việc). **F7 đã biết (việc 104) — code trên đĩa đã tách 2 trạng thái.** |

### C. Hàng KPI — 4 thẻ bấm được (chỉ Quản lý; TabIndex 9–12)

Mỗi thẻ là `Border` Focusable: bấm chuột (`MouseLeftButtonUp` → `KpiCard_MouseUp`) hoặc Enter/Space (`Card_KeyDown`) đều drill-down. Không có nút con bên trong.

| # | Thẻ | File:dòng | Đích khi bấm |
|---|---|---|---|
| 7.9 | KPI 1 "Doanh thu hợp đồng đã ký" (số: "0đ" hoặc "11.000.000 đ") | `.xaml:105-115`; `.xaml.cs:760-761` (`DrillDownCard`) | `Show("Contracts")` → S14 Hợp đồng. |
| 7.10 | KPI 2 "Nhóm Zalo đang hoạt động" (số nhóm) | `.xaml:118-127`; `.xaml.cs:762` | `ShowZaloHub()` → S16 Zalo Hub. |
| 7.11 | KPI 3 "Vật tư dưới định mức" (số mã; dòng phụ "✓ Tồn kho an toàn" hoặc "N mã Hết hàng · …") | `.xaml:130-140`; `.xaml.cs:763` | `ShowInventory()` → S8 Kho. |
| 7.12 | KPI 4 "Tiến độ thi công trung bình" (số %; dòng phụ "N việc quá hạn" hoặc "Không có việc quá hạn") | `.xaml:143-153`; `.xaml.cs:764` | `Show("Projects")` → S4 Tổng quan dự án. |
| 7.13 | "Thử lại" trong thẻ lỗi KPI (chỉ hiện khi tải KPI/nhật ký lỗi, chỉ Quản lý) | `.xaml:138-139` | `KpiRetry_Click` (`.xaml.cs:329`) → `Refresh()` tải lại **cả màn** (6 biểu đồ + KPI + nhật ký), không chỉ KPI. |

### D. 6 biểu đồ BĐ1–BĐ6 — mỗi thẻ bấm được 2 cấp

Cấp 1: bấm **vào 1 cột/hàng cụ thể** trong biểu đồ (`Plot_Click`, HitTest theo chỉ số) → drill-down đúng hàng đó. Cấp 2: bấm **thẻ** (Enter/Space khi focus, `Card_KeyDown` → `DrillDownCard`) → drill-down đích chung của cả thẻ. Bấm vào vùng trống của biểu đồ (HitTest không trúng) thì không làm gì. Thẻ nhận focus bàn phím, TabIndex 13 (BĐ1), 14 (BĐ2), 15 (BĐ3), 16 (BĐ4), 22 (BĐ5), 28 (BĐ6).

| # | Biểu đồ | File:dòng | Bấm cột/hàng → | Bấm thẻ (Enter/Space) → |
|---|---|---|---|---|
| 7.14 | BĐ1 "Việc mở theo trạng thái" (Plot1, cột ngang) | `.xaml:158-183`; `.xaml.cs:646-663, 734-738` | `ShowList` S1 lọc đúng trạng thái của cột | `DrillDownStatus(0)` — S1 lọc trạng thái đông việc mở nhất |
| 7.15 | BĐ2 "Quá hạn theo người" (Plot2, cột ngang, cột quá hạn đỏ) | `.xaml:186-211`; `.xaml.cs:664-671, 740-747` | `ShowList` S1: quá hạn + đúng người đó | `ShowList` S1: quá hạn (mọi người) |
| 7.16 | BĐ3 "Hoàn thành mỗi tuần" (Plot3, cột đứng, 8 tuần) | `.xaml:214-239`; `.xaml.cs:673-680, 749-756` | `ShowList` S1: việc hoàn thành trong đúng tuần đó | `ShowList` S1: việc hoàn thành trong toàn khoảng tuần hiển thị |
| 7.17 | BĐ4 "Việc chờ nghiệm thu" (số lớn 36px + tối đa 5 dòng, không phải biểu đồ vẽ) | `.xaml:242-267`; `.xaml.cs:401-465` | Bấm 1 dòng → `Show("Detail", taskId)` mở S3 chi tiết việc đó. Dòng nhận focus, TabIndex 17–21. | `ShowList` S1: việc đang chờ nghiệm thu |
| 7.18 | BĐ5 "Tiến độ theo dự án" (thanh ngang/dự án: kế hoạch xám trên + thực tế cyan dưới, cờ "· Trễ" khi thực tế < kế hoạch trên 10pp, chú giải "■ Kế hoạch ■ Thực tế") | `.xaml:270-295`; `.xaml.cs:467-564` | Bấm 1 dòng dự án → `Show("Projects", null, projectId)` mở S4 đúng dự án đó. Dòng nhận focus, TabIndex 23–27. | `Show("Projects")` → S4 |
| 7.19 | BĐ6 "Vật tư báo thiếu" (Plot6, cột ngang, tối đa 5 hàng) | `.xaml:298-323`; `.xaml.cs:566-578, 758-764` | `ShowInventory(materialName)` → S8 đã lọc đúng vật tư đó | `ShowInventory()` → S8 |
| 7.20 | "Thử lại" trong từng thẻ (Retry1–Retry6, chỉ hiện khi tải lỗi — `_loadFailed`) | `.xaml:175, 203, 231, 259, 287, 315` | `Retry_Click` (`.xaml.cs:920`) → `Refresh()` tải lại **cả màn**. (Ghi chú trong code: 6 thẻ tính chung 1 lần nên tải lại 1 thẻ riêng không rẻ hơn.) |

Lưu ý kiểm tay S7: (a) bấm cột ở mép biểu đồ / vùng không có cột → không chuyển màn (đúng); (b) drill-down S1 với user không phải Quản lý thì tự thêm `VisibleToUserId = CurrentUser.Id` (`.xaml.cs:857-861`) — kiểm bằng tài khoản Thợ xem có thấy việc người khác không; (c) responsive <900px: lưới 2 cột → 1 cột, KPI 4 cột → 2×2 (`.xaml.cs:789-855`) — kiểm ở cửa sổ hẹp.

### E. Khối "Nhật ký nhắc gần đây" (chỉ Quản lý, cuối S7)

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 7.21 | "Mở Zalo Hub →" (CompactButton, góc phải tiêu đề khối) | `DashboardView.xaml:326` | `OpenZaloHub_Click` (`.xaml.cs:327`) — `ShowZaloHub()` → S16 (không chọn nhóm cụ thể). |
| 7.22 | Từng dòng nhật ký (tối đa 5 dòng mới nhất; Border bấm được, TabIndex 30+) | `.xaml.cs:271-322` | `MouseLeftButtonUp` / `KeyDown` (Enter/Space) — `ShowZaloHub(groupId)` → S16 mở đúng nhóm đó. Dòng hiện "HH:mm dd/MM — tên nhóm · loại nhắc · tóm tắt · ✓ Đã gửi bằng Zalo / Đã soạn". Khi tải nhật ký lỗi: hiện câu lỗi thật trong khối (không có nút riêng — nút "Thử lại" ở thẻ lỗi KPI 7.13 tải lại cả màn). Khi trống: dòng "Chưa có nhắc việc nào — bấm 1 mẫu nhắc trong Zalo Hub…" (chỉ chữ, không nút). |

## 9. S8 — Kho (`InventoryView.xaml` / `.xaml.cs`)

Quyền: nút "+ Nhập kho" + cụm "Xuất kho / Thêm vật tư / Import Excel" **ẩn hẳn với Thợ** (`Refresh()` đặt `Collapsed`, không hiện rồi báo không có quyền). Tồn tính tại chỗ (Tồn đầu + nhập − xuất), không lưu DB.

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 8.1 | "+ Nhập kho" (PrimaryButton duy nhất, góc phải) | `InventoryView.xaml:27` | `Import_Click` (`.xaml.cs:348`) — `AppState.Main.ShowSlip(SlipType.Nhap)` → mở S10 phiếu nhập. Chỉ Quản lý thấy. |
| 8.2 | "Xuất kho" (SecondaryButton, cụm quản lý) | `.xaml:37` | `Export_Click` (`.xaml.cs:350`) — `ShowSlip(SlipType.Xuat)` → mở S10 phiếu xuất. Chỉ Quản lý thấy. |
| 8.3 | "Thêm vật tư" (SecondaryButton, cụm quản lý) | `.xaml:38` | `AddMaterial_Click` (`.xaml.cs:352`) — `OpenMaterialDialog(null)` → hộp `MaterialDialog` tạo mới (xem 8.11). Chỉ Quản lý thấy. |
| 8.4 | "Import Excel" (SecondaryButton, cụm quản lý) | `.xaml:39` | `ImportExcel_Click` (`.xaml.cs:354-359`) — mở hộp `ImportDialog` (xem 8.12) → đóng hộp thì `Refresh()` lại bảng. Chỉ Quản lý thấy. |
| 8.5 | Ô tìm (TextBox 220px, gõ là lọc) | `.xaml.cs:31, 43` | `TextChanged` → `Filter_Changed` — lọc theo mã/tên (không dấu, xem service). Gõ là `Refresh()` bảng. |
| 8.6 | Dropdown "Nhóm:" (Tất cả nhóm + 6 nhóm vật tư) | `.xaml.cs:32, 54-57` | `SelectionChanged` → `Filter_Changed` — lọc theo nhóm. |
| 8.7 | Dropdown "Trạng thái:" (Tất cả / Tồn thấp / Nguy cấp / Hết hàng / Đủ) | `.xaml.cs:33, 58-62` | `SelectionChanged` → `Filter_Changed` — lọc theo trạng thái tồn. |
| 8.8 | "Xóa bộ lọc" (TextButton cuối hàng lọc) | `.xaml.cs:36-37` | `ClearFilter_Click` (`.xaml.cs:336-343`) — xóa ô tìm + reset 2 dropdown về Tất cả + xóa trạng thái chờ kiểm tra tồn (`_checkName/_checkTaskId`) → `Refresh()`. |
| 8.9 | Bấm 1 dòng vật tư (thẻ Border, con trỏ Hand, tooltip "Bấm để xem chi tiết") | `.xaml.cs:193-215` | `MouseLeftButtonUp` → `OpenDetail` (`.xaml.cs:283`) — mở hộp `MaterialDetailDialog` (xem 8.10). Sau khi hộp đóng: nếu bấm "Nhập/Xuất kho" trong hộp → mở S10 đúng loại + đúng vật tư (+ đúng việc nếu đi từ luồng kiểm tra tồn S3); nếu bấm "Sửa" → mở `MaterialDialog` sửa; nếu không → `Refresh()`. |
| 8.10 | "Thu gọn" / "Mở rộng" (TextButton cạnh tiêu đề "Cần mua") | `InventoryView.xaml:61` | `NeedsToggle_Click` (`.xaml.cs:345`) — đảo `_needsCollapsed` → `RenderNeeds()`: thu gọn thì chỉ còn tiêu đề + số lượng, mở rộng thì liệt kê từng dòng "Tên — thiếu N đơn vị · việc A, việc B (+N việc nữa)". Nút **ẩn hẳn khi không có mã nào cần mua** (khi đó khối chỉ hiện câu "Không có mã nào cần mua."). Các dòng Cần mua là chữ thường, **không bấm được**. |
| — | Trạng thái trống (chưa có vật tư / lọc ra 0) | `.xaml:46-55`; `.xaml.cs:82-105` | Chưa có vật tư: nút **"Thêm vật tư"** (→ 8.3) + **"Import Excel"** (→ 8.4), cả hai ẩn với Thợ. Lọc ra 0 / vật tư báo thiếu chưa có trong kho ("Chưa có vật tư này trong kho."): chỉ nút **"Xóa bộ lọc"** (→ 8.8); riêng trường hợp báo thiếu thì nút "Thêm vật tư" vẫn hiện để tạo đúng vật tư đó. |

### Hộp thoại mở từ S8

| # | Hộp / nút | File:dòng | Hành vi thật theo code |
|---|---|---|---|
| 8.11a | `MaterialDetailDialog` — "Nhập kho" (primary) / "Xuất kho" (chỉ Quản lý) | `MaterialDetailDialog.cs:93-94` | Đặt `SlipAction` + `DialogResult = true` → đóng hộp, S8 mở S10 đúng loại + đúng vật tư. ("Nhập kho" xóa `SlipTaskId`; "Xuất kho" giữ `SlipTaskId` để S10 chọn sẵn việc.) |
| 8.11b | `MaterialDetailDialog` — "Sửa" (chỉ Quản lý) | `:95` | Đặt `EditRequested = true` → đóng hộp, S8 mở `MaterialDialog` sửa vật tư đó. |
| 8.11c | `MaterialDetailDialog` — "Xóa" (DangerTextButton, chỉ Quản lý, chỉ khi vật tư **chưa dùng**) | `:111-115, 124-141` | `MessageBox` xác nhận → `DeleteMaterial` → lỗi `RuleException` thì `MessageBox` "Không xóa được". Nếu vật tư đã có phiếu/báo thiếu gắn vào: **nút ẩn hẳn**, thay bằng dòng chữ "Đã có phiếu/báo thiếu gắn vào — không xóa được." **Ghi DB** khi xóa thành công. Thợ chỉ thấy nút "Đóng". |
| 8.11d | `MaterialDetailDialog` — "Đóng" | `:116-117` | `DialogResult = false`, đóng hộp, S8 `Refresh()`. Hộp còn hiện: tồn = Tồn đầu + Đã nhập − Đã xuất (đủ 3 số), trạng thái + 2 mức cảnh báo, dòng kết quả kiểm tra tồn (luồng S3 → S8: "Kho còn N — bấm Xuất kho…" hoặc "Kho đã hết — giữ nguyên báo thiếu…"), 5 phiếu gần nhất (chỉ chữ, không bấm). |
| 8.12a | `MaterialDialog` (thêm/sửa vật tư) — "Lưu vật tư" (primary) | `MaterialDialog.cs:71` | `Save` → validate (lỗi → `MessageBox` cảnh báo) → lưu qua service → `DialogResult = true`. **Ghi DB.** |
| 8.12b | `MaterialDialog` — "Hủy" | `MaterialDialog.cs:72` | Đóng hộp, không lưu. |
| 8.13a | `ImportDialog` — "Chọn file .xlsx" (primary) | `ImportDialog.cs:50` | `ChooseFile` → `OpenFileDialog` → đọc file, hiện bản xem trước số dòng hợp lệ/lỗi. |
| 8.13b | `ImportDialog` — "Tải file mẫu" | `ImportDialog.cs:51` | `DownloadTemplate` → `SaveFileDialog` → ghi file mẫu .xlsx → `MessageBox` đường dẫn file. **Ghi file ra đĩa.** |
| 8.13c | `ImportDialog` — "Nhập N dòng hợp lệ" (primary; **mờ khi 0 dòng hợp lệ**, `:128-130`) | `ImportDialog.cs:62` | `ConfirmImport` → nhập các dòng hợp lệ vào DB → hiện kết quả. **Ghi DB.** |
| 8.13d | `ImportDialog` — "Chọn file khác" | `ImportDialog.cs:64` | Quay lại bước chọn file (reset preview). |
| 8.13e | `ImportDialog` — "Xem kho" (nút đóng sau khi nhập xong) | `ImportDialog.cs:75` | Đóng hộp, về S8. |

Lưu ý kiểm tay S8: (a) `ShowForMaterial` (đi từ S3 "Kiểm tra kho" hoặc BĐ6) đặt ô tìm = tên vật tư và hiện câu "Chưa có vật tư này trong kho." nếu tên chưa có — kiểm luồng này đầu-cuối; (b) chip trạng thái "Nguy cấp/Hết" đỏ, "Tồn thấp" vàng, "Đủ" không chip — chỉ hiển thị.

## 10. S9 — Phiếu kho (`SlipsView.xaml` / `.xaml.cs`)

Quyền: nút "+ Tạo phiếu" **ẩn hẳn với Thợ** (cả nút chính lẫn nút ở trạng thái trống). Phiếu đã lưu không sửa, không xóa (thiết kế).

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 9.1 | "+ Tạo phiếu" (PrimaryButton duy nhất, góc phải) | `SlipsView.xaml:21` | `Create_Click` (`.xaml.cs:213`) — `AppState.Main.ShowSlip(SlipType.Nhap)` → mở S10 phiếu nhập (mặc định Nhập; đổi loại trong S10). Chỉ Quản lý thấy. |
| 9.2 | Dropdown "Loại:" (Tất cả / Nhập / Xuất) | `.xaml.cs:25, 57-59` | `SelectionChanged` → `Filter_Changed` — lọc theo loại phiếu. |
| 9.3 | Dropdown "Vật tư:" (Tất cả vật tư + từng vật tư "Mã — Tên") | `.xaml.cs:26, 76-79` | `SelectionChanged` → `Filter_Changed` — lọc theo vật tư. |
| 9.4 | Dropdown "Việc:" (Tất cả việc + từng việc "Mã — Tiêu đề", tối đa 1000 việc) | `.xaml.cs:27, 80-83` | `SelectionChanged` → `Filter_Changed` — lọc theo việc gắn phiếu. |
| 9.5 | Dropdown "Khoảng ngày:" (Tuần này / 4 tuần qua / Tất cả; mặc định Tất cả) | `.xaml.cs:28, 60-62` | `SelectionChanged` → `Filter_Changed` — lọc theo ngày phiếu (Tuần này = từ đầu tuần đến hôm nay; 4 tuần qua = 27 ngày trở lại). |
| 9.6 | Ô "Tìm mã:" (TextBox 220px) | `.xaml.cs:29` | `TextChanged` → `Filter_Changed` — tìm theo mã phiếu. |
| 9.7 | "Xóa bộ lọc" (TextButton cuối hàng lọc) | `.xaml.cs:35-36` | `ClearFilter_Click` (`.xaml.cs:203-210`) — reset: loại = Tất cả, vật tư = Tất cả, việc = Tất cả, khoảng ngày = Tất cả, xóa ô tìm → `Refresh()`. |
| 9.8 | Bấm 1 dòng phiếu (thẻ Border, con trỏ Hand, tooltip "Bấm để xem chi tiết") | `.xaml.cs:138-162` | `MouseLeftButtonUp` — mở hộp `SlipDetailDialog(slipId)` — chỉ xem (xem 9.10). Không sửa/xóa được từ đây (đúng thiết kế). |
| 9.9 | Trạng thái trống | `.xaml:32-38`; `.xaml.cs:103-114` | Chưa có phiếu: câu "Chưa có phiếu kho nào." + nút **"+ Tạo phiếu"** (→ 9.1, chỉ Quản lý). Lọc không khớp: câu "Không tìm thấy phiếu nào khớp bộ lọc." + nút **"Xóa bộ lọc"** (→ 9.7). |
| 9.10 | `SlipDetailDialog` — "Đóng" (nút duy nhất trong hộp) | `SlipDetailDialog.cs:50` | Click → đóng. Hộp chỉ hiển thị chi tiết phiếu (mã, loại, ngày, vật tư, số lượng, việc/NCC, người tạo, ghi chú). Không có nút sửa/xóa/in. |

Lưu ý kiểm tay S9: (a) dropdown "Việc:" nạp tối đa 1000 việc (`PageSize = 1000`, `.xaml.cs:82`) — kiểm tay với DB nhiều việc xem dropdown có chậm/lag không; (b) khoảng ngày tính từ `DateTime.UtcNow` (`.xaml.cs:87`) — kiểm ở khung 00:00–07:00 giờ VN xem "Tuần này" có lệch 1 ngày không (quy ước UTC đã biết của codebase).

## 11. S10 — Tạo phiếu kho (`SlipEditView.xaml` / `.xaml.cs`)

Form 1 cột, tối đa 8 trường. 1 phiếu = 1 vật tư. Mã phiếu tự sinh, không sửa được. Phiếu đã lưu không sửa, không xóa.

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| 10.1 | "Nhập kho" (nút chọn loại) | `SlipEditView.xaml:22` | `TypeIn_Click` (`.xaml.cs:166`) — `_type = Nhap` → `ApplyType()`: nút này thành Primary, nút "Xuất kho" thành Secondary, hiện `InPanel` (NCC + đơn giá), ẩn `OutPanel`, cập nhật `CodeText` "Mã phiếu: NK-000xxx (tự sinh, không sửa được)", kiểm tra lại xuất quá tồn. Dữ liệu trường chung đã nhập được giữ lại. |
| 10.2 | "Xuất kho" (nút chọn loại) | `.xaml:23` | `TypeOut_Click` (`.xaml.cs:172`) — như 10.1 ngược lại: hiện `OutPanel` (việc + người nhận), ẩn `InPanel`, mã `XK-000xxx`. |
| 10.3 | ComboBox "Vật tư (gõ mã/tên để tìm)" (editable) | `.xaml:29` | `SelectionChanged` → `Material_Changed`; gõ chữ → lọc trong dropdown (`FilterMaterials`, `.xaml.cs:82-103`) — gõ mã/tên lọc danh sách (không phân biệt hoa/thường); chọn 1 vật tư → hiện dòng **"Tồn hiện tại: N đơn vị"** (`StockText`, `.xaml.cs:119-126`) + kiểm tra xuất quá tồn. |
| 10.4 | TextBox "Số lượng" (bắt buộc > 0, tối đa 2 thập phân) | `.xaml:31` | `TextChanged` → `Qty_Changed` → `ValidateOverStock` (`.xaml.cs:137-152`) — mỗi lần gõ là kiểm tra: nếu là phiếu Xuất và số lượng > tồn → `ErrorText` đỏ "Tồn chỉ còn X đơn vị, không xuất được Y." **+ nút "Lưu phiếu" mờ (không cho lưu)**. Nhập kho không chặn. |
| 10.5 | DatePicker "Ngày" (mặc định hôm nay) | `.xaml:33` | Đọc khi lưu — ngày phiếu; để trống khi lưu thì lấy hôm nay. |
| 10.6 | TextBox "Nhà cung cấp" (chỉ phiếu Nhập, không bắt buộc) | `.xaml:39` | Đọc khi lưu — lưu vào phiếu nhập. |
| 10.7 | TextBox "Đơn giá nhập — VND, số nguyên" (chỉ phiếu Nhập, không bắt buộc) | `.xaml:41` | Đọc khi lưu, validate ở 10.11 — để trống = không có đơn giá. Nhập chữ/số âm/số thập phân → lỗi khi bấm Lưu. |
| 10.8 | ComboBox "Việc thi công" (chỉ phiếu Xuất, bắt buộc — chỉ việc chưa hoàn thành, chưa hủy) | `.xaml:46` | Đọc khi lưu — chọn sẵn việc nếu mở S10 từ S8/S9/luồng báo thiếu (`Refresh(type, materialId, taskId)`). |
| 10.9 | ComboBox "Người nhận" (chỉ phiếu Xuất, bắt buộc — mặc định chính user đang đăng nhập) | `.xaml:48` | Đọc khi lưu — danh sách mọi user đang hoạt động. |
| 10.10 | TextBox "Ghi chú" (không bắt buộc, AcceptsReturn, cao 96px) | `.xaml:52` | Đọc khi lưu — lưu vào phiếu. |
| 10.11 | "Lưu phiếu" (PrimaryButton) | `.xaml:55` | `Save_Click` (`.xaml.cs:179-224`) — validate theo thứ tự, lỗi hiện **dưới nút Lưu** (`ErrorText` đỏ, giữ toàn bộ dữ liệu đã nhập): chưa chọn vật tư → "Chưa chọn vật tư."; số lượng ≤ 0/không phải số → "Số lượng phải là số lớn hơn 0."; đơn giá nhập không phải số nguyên không âm → "Đơn giá nhập phải là số nguyên (VND), không âm."; phiếu Xuất chưa chọn việc → "Phiếu xuất phải chọn việc thi công."; chưa chọn người nhận → "Phiếu xuất phải chọn người nhận."; lỗi luật từ service (vd. xuất quá tồn) → hiện đúng câu luật + mờ nút Lưu; lỗi khác → "Không lưu được." (giữ form). Lưu thành công → **ghi DB 1 phiếu** (mã tự sinh NK-/XK-), ẩn form, hiện panel kết quả (10.12). |
| 10.12 | "Xem kho" (PrimaryButton, chỉ sau khi lưu xong) | `.xaml:60` | `ViewInventory_Click` (`.xaml.cs:226`) — `Show("Inventory")` → về S8. |
| 10.13 | "Tạo phiếu khác" (SecondaryButton, chỉ sau khi lưu xong) | `.xaml:61` | `CreateAnother_Click` (`.xaml.cs:228`) — `Refresh(_type, null, null)` — mở lại form trống, **giữ nguyên loại phiếu vừa lưu** (Nhập vẫn Nhập, Xuất vẫn Xuất). |

Lưu ý kiểm tay S10: (a) `MaterialBox` là ComboBox editable — gõ tên không khớp mục nào rồi bấm Lưu → phải báo "Chưa chọn vật tư." (vì `SelectedMaterialId` null); (b) sau lỗi luật "Tồn chỉ còn…" nút Lưu mờ — sửa lại số lượng nhỏ hơn tồn thì nút phải sáng lại (do `Qty_Changed` → `ValidateOverStock` đặt `IsEnabled = true` đầu hàm); (c) đổi loại Nhập↔Xuất giữa chừng: kiểm dữ liệu trường chung (vật tư/số lượng/ngày/ghi chú) có giữ lại không, trường riêng có reset không.

## 12. Khung chung — MainWindow (`MainWindow.xaml` / `.xaml.cs`)

**Top bar (MainWindow.xaml)**

| # | Nút/chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| A1 | Chuông thông báo (icon vector, 32px) | `MainWindow.xaml:44` | `NotificationBellButton_Click` (MW.cs:197) — mở/đóng panel 360px, 5 TB mới nhất. |
| A2 | Badge số chưa đọc trên chuông | `MainWindow.xaml:53` | Chỉ hiển thị: nền `#B91C1C`, chữ trắng 13px bold, cap "99+", ẩn khi 0. |
| A3 | "Đánh dấu đã đọc tất cả" (TextButton, trong panel) | `MainWindow.xaml:63` | `MarkAllReadButton_Click` (MW.cs:203) — `Notifications.MarkAllRead(user)` → ghi DB, cập nhật badge. |
| A4 | Bấm 1 thông báo trong panel | `MainWindow.xaml.cs:136` | `OnNotificationItemClick` (MW.cs:218) — đánh dấu đã đọc (ghi DB) + mở đúng màn: R1/R2 → S3 chi tiết việc; R3 → S12 soạn báo giá; R4 → S8 kho đã lọc đúng vật tư; R5 → S6 Cài đặt. |
| A5 | "Xem tất cả" (TextButton, trong panel) | `MainWindow.xaml:71` | `ViewAllNotificationsButton_Click` (MW.cs:210) — đóng panel, mở S0 + lọc "attention" (quá hạn/chờ nghiệm thu). **F3 đã biết — đã sửa ở việc 104.** |
| A6 | UserPicker (ComboBox 180×32) | `MainWindow.xaml:75` | `UserPicker_SelectionChanged` (MW.cs:427) — `SwitchUser(u)`: đổi người dùng hiện tại (có chặn tái nhập `_refreshingUserPicker`); đổi vai trò → quyền/màn mặc định đổi theo. |
| A7 | Nút Cài đặt "⚙" (CompactButton 32px) | `MainWindow.xaml:76` | `SettingsButton_Click` (MW.cs:101) — mở S6 Cài đặt. |
| A8 | "Xóa dữ liệu mẫu" (trên banner mẫu, DangerTextButton) | `MainWindow.xaml:79` | `SampleBannerDelete_Click` (MW.cs:289) — **không xóa trực tiếp**: mở S6 + focus nhóm dữ liệu mẫu để xóa ở đó. |
| A9 | Dòng cảnh báo sao lưu dưới sidebar (`BackupWarn`) | `MainWindow.xaml:193` | Chỉ hiển thị khi quá hạn sao lưu ("Chưa sao lưu N ngày — vào Cài đặt để sao lưu."). |

**Sidebar — 12 nút nav (44px, cùng `Nav_Click` → `Show(tag)`, MW.cs:425), S12/S13 KHÔNG có trong sidebar:**

| Nút | Tag → màn | Nút | Tag → màn |
|---|---|---|---|
| Việc hôm nay | `Today` → S0 | Kho | `Inventory` → S8 |
| Dashboard | `Dashboard` → S7 | Phiếu kho | `Slips` → S9 |
| Bảng tiến độ | `Kanban` → S2 | Báo giá | `Quotes` → S11 |
| Gantt | `Gantt` → S15 | Hợp đồng | `Contracts` → S14 |
| Danh sách việc | `List` → S1 | Zalo Hub | `ZaloHub` → S16 |
| Dự án | `Projects` → S4 | Cài đặt | `Settings` → S6 |

**Thanh trạng thái dưới**

| # | Nút/chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| A10 | "Hủy" (DangerTextButton, chỉ hiện khi có tác vụ chạy) | `MainWindow.xaml:201` | `CancelTask_Click` (MW.cs:434) — gọi hook `OnProgressCancel` + ẩn thanh (VD: hủy tạo dữ liệu mẫu → rollback). |

## 13. S11 — Báo giá (`QuotesView.xaml` / `.xaml.cs`)

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| B1 | "+ Tạo báo giá" (PrimaryButton, góc phải, **chỉ Quản lý** — ẩn với vai trò khác) | `QuotesView.xaml:24` | `Create_Click` (.cs:416) — mở hộp Tạo báo giá → `Quotes.CreateQuote` (tạo thương vụ giai đoạn Tư vấn + báo giá Nháp) → mở S12 soạn luôn. Ghi DB. |
| B2 | "+ Tạo báo giá" ở trạng thái trống (SecondaryButton) | `QuotesView.xaml:48` | Cùng `Create_Click` (B1). Chỉ hiện khi 0 báo giá và không có bộ lọc. |
| B3 | "Xóa bộ lọc" ở trạng thái trống do lọc (SecondaryButton) | `QuotesView.xaml:49` | `ClearFilter_Click` (.cs:406) — xóa trạng thái + tìm + từ ngày + đến ngày → Refresh. |
| B4 | "Danh sách" / "Pipeline" (chuyển chế độ) | `QuotesView.xaml:33-34` | `ListMode_Click` / `PipelineMode_Click` (.cs:398-400) — đổi `_pipelineMode` + Refresh; nút đang chọn dùng PrimaryButton. |
| B5 | Hàng lọc: dropdown Trạng thái (5 trạng thái + Tất cả), ô Tìm, Từ ngày, Đến ngày | `.xaml.cs:22-50` | `Filter_Changed` — đổi giá trị → Refresh, lọc lại danh sách/pipeline (lọc khoảng ngày theo ngày báo giá). |
| B6 | "Xóa bộ lọc" trong hàng lọc (TextButton) | `.xaml.cs:40` | Cùng `ClearFilter_Click` (B3). |
| B7 | Bấm thẻ báo giá (danh sách) | `.xaml.cs:165` | `ShowQuote(quoteId)` — mở S12 soạn báo giá đó. |
| B8 | Bấm thẻ thương vụ (pipeline) | `.xaml.cs:359` | Có báo giá → mở S12; **chưa có báo giá → chỉ MessageBox** "Thương vụ này chưa có báo giá — tạo báo giá mới từ nút '+ Tạo báo giá'." — **NGHI NGỜ:** không mở hộp tạo báo giá điền sẵn khách/công trình từ thương vụ, người dùng phải nhập lại từ đầu. |
| B9 | Kéo-thả thẻ pipeline sang cột khác | `.xaml.cs:373,380` | `Card_MouseMove` (kéo `deal:{id}`) + `Column_Drop` — hộp xác nhận "Đổi giai đoạn" (Yes/No) → `Quotes.MoveDealStage` → Refresh. Ghi DB. |
| B10 | Hộp Tạo báo giá — nút "Tạo báo giá" (PrimaryButton) | `.xaml.cs:456` | Kiểm tra bắt buộc (tên KH, tên công trình — trống thì MessageBox) → `DialogResult=true` → tạo (B1). **NGHI NGỜ:** hộp **không có nút "Hủy"** — chỉ đóng bằng nút X của cửa sổ. |

## 14. S12 — Soạn báo giá (`QuoteEditView.xaml` / `.xaml.cs`)

**Nút chính theo trạng thái** (`BuildButtons`, .cs:85-141; nút chính là PrimaryButton, nội dung đổi theo trạng thái):

| # | Nút | Khi nào hiện | Handler → hành vi thật |
|---|---|---|---|
| C1 | Nút chính: "Gửi báo giá" / "Xuất PDF" / "Tạo dự án" / "Nhân bản báo giá" | Nháp / Đã gửi / Duyệt / Từ chối-Hết hạn | `Primary_Click` (.cs:143): Nháp → `SendQuote` (Nháp→Đã gửi, ghi lịch sử); Đã gửi → Xuất PDF (C3); Duyệt → Tạo dự án (C16); Từ chối/Hết hạn → nhân bản sang nháp mới. Ghi DB. |
| C2 | "Xuất PDF" | Luôn | `ExportPdf` (.cs:564) — SaveFileDialog → `QuotePdfWriter.Build` → ghi file PDF thật → MessageBox xác nhận đường dẫn. |
| C3 | "Xuất Excel" | Luôn | `ExportExcel` (.cs:578) — SaveFileDialog → `QuoteExcelWriter.Build` → ghi file .xlsx thật → MessageBox xác nhận. |
| C4 | "Khách duyệt" | Chỉ khi Đã gửi | `Quotes.MarkApproved` → trạng thái Duyệt + Refresh. Ghi DB. |
| C5 | "Khách từ chối" | Chỉ khi Đã gửi | Mở hộp `ReasonDialog` (lý do bắt buộc 1 dòng) → `Quotes.MarkRejected(id, lý do)`. Ghi DB + lịch sử. |
| C6 | "Thu hồi về nháp" | Chỉ khi Đã gửi | Mở hộp `ReasonDialog` → `Quotes.RecallQuote`. Ghi DB + lịch sử. |
| C7 | "Nhân bản báo giá" | Luôn | `Quotes.DuplicateQuote` (sao y cả BOM) → mở bản sao ở S12. Ghi DB. |
| C8 | "Tạo hợp đồng" | Chỉ khi Duyệt | `Contracts.CreateContract(q.Id)` → mở S14 chi tiết HĐ mới (tối đa 1 HĐ/báo giá, service chặn). Ghi DB. |
| C9 | "Định mức vật tư (BOM)" | Luôn | `ShowBom(q.Id)` — mở S13. |
| C10 | "Xem dự án đã tạo" | Chỉ khi đã có ProjectId | `Show("Projects", projectId)` — mở S4 đúng dự án. |

**Nhóm Thông tin chung** (.cs:175-230):

| # | Chức năng | File:dòng | Hành vi thật |
|---|---|---|---|
| C11 | Các ô: Tên KH, SĐT, Địa chỉ, Tên công trình, Ngày báo giá (DatePicker), Hiệu lực (ngày), % VAT, % đặt cọc | `.xaml.cs:175-190` | Rời ô (`LostFocus`/`SelectedDateChanged`) → `SaveDraft()` tự động lưu nháp (`UpdateQuote`, 1 lần) + dòng "Đã lưu tự động lúc HH:MM". Lỗi lưu hiện inline `SaveErrorText` đỏ — **F6 đã biết, đã sửa ở việc 104**. Khi báo giá đã khóa (`_locked`): các ô `IsEnabled=false`. |
| C12 | "Vào Cài đặt" | `.xaml.cs:204` | Chỉ hiện khi chưa nhập thông tin công ty → `Show("Settings")`. |
| C13 | Lịch sử đổi trạng thái | `.xaml.cs:213-230` | Chỉ hiển thị: ngày giờ + người đổi + Từ→Đến + lý do; trống thì "Chưa có lần đổi trạng thái nào.". |

**Nhóm Hạng mục** (.cs:285-410):

| # | Nút/chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| C14 | Tên nhóm (TextBox) + dropdown Giai đoạn | `.xaml.cs:302-311` | Rời ô / đổi dropdown → `UpdateGroup` (ghi DB); đổi giai đoạn vẽ lại nhóm. |
| C15 | "Xóa nhóm" (DangerTextButton, chỉ khi chưa khóa) | `.xaml.cs:315` | MessageBox xác nhận Yes/No → `DeleteGroup` (xóa cả hạng mục trong nhóm) → Refresh. Ghi DB. |
| C16 | Ô hàng hạng mục: Mô tả / Số lượng / Đơn vị / Đơn giá / Loại (ComboBox Vật liệu-Nhân công) | `.xaml.cs:444-490` | Rời ô / đổi Loại → `SaveItem` (`UpdateItem`, tính lại thành tiền + tổng tiền). Khi báo giá đã khóa: Loại hiện dạng chip (không sửa được). |
| C17 | "↑" / "↓" (CompactButton 32×32) | `.xaml.cs:492-495` | `MoveItem(up/down)` → đổi thứ tự hạng mục → Refresh. Nút ↑ dòng đầu / ↓ dòng cuối mờ (`IsEnabled=false`). |
| C18 | "Xóa" hạng mục (TextButton) | `.xaml.cs:497` | MessageBox xác nhận → `DeleteItem` (xóa cả dòng BOM gắn vào) → Refresh. Ghi DB. |
| C19 | "Thêm hạng mục" (hàng nhập: Mô tả/SL/Đơn vị/Đơn giá/Loại) | `.xaml.cs:345` | `AddItem` — sai định dạng số thì `RuleException` (MessageBox lỗi) → Refresh. Ghi DB. |
| C20 | "Thêm nhóm" (ô tên + dropdown giai đoạn, mặc định Lắp đặt) | `.xaml.cs:380` | `AddGroup` → Refresh. Ghi DB. |

**Nhóm Tổng tiền + Điều khoản:**

| # | Chức năng | File:dòng | Hành vi thật |
|---|---|---|---|
| C21 | Ô Chiết khấu % / Chiết khấu (đồng) | `.xaml.cs:238-246` | Nhập 1 bên, bên kia tự tính; lưu khi rời ô (`SaveDraft(discount...Edited)`). |
| C22 | Dòng tổng tự tính | `.xaml.cs:244,555` | Chỉ hiển thị: Tạm tính · Chiết khấu · VAT · TỔNG CỘNG. |
| C23 | Ô Điều khoản thanh toán (72px, AcceptsReturn), Không bao gồm, Đơn giá phát sinh thêm | `.xaml.cs:250-254` | Rời ô → tự lưu nháp. |

**Các hộp thoại của S12:**

| # | Hộp — nút | File:dòng | Hành vi thật |
|---|---|---|---|
| C24 | `ReasonDialog` — nút "Xác nhận" (PrimaryButton) | `.xaml.cs:638` | Bắt buộc nhập lý do 1 dòng (trống → MessageBox) → `DialogResult=true`. **NGHI NGỜ:** hộp **không có nút "Hủy"** — chỉ đóng bằng X. |
| C25 | Tạo dự án — hộp xác nhận MessageBox Yes/No | `.xaml.cs:594-611` | Hiện trước: N việc + M phiếu XK + K vật tư thiếu + hạn xong mặc định hôm nay+30 ngày + "tạo trong 1 lần — lỗi giữa chừng thì không tạo gì cả" → `CreateProjectFromQuote` (1 transaction) → hộp `ProjectCreatedDialog`. |
| C26 | `ProjectCreatedDialog` — "Xem dự án" (Primary) / "Xem kho" (Secondary) / "Đóng" (Secondary) | `.xaml.cs:681-686` | Chọn xong đóng hộp: Xem dự án → S4 đúng dự án; Xem kho → S8; Đóng → Refresh S12. |

## 15. S13 — Định mức vật tư / BOM (`BomView.xaml` / `.xaml.cs`)

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| D1 | "← Về soạn báo giá" (SecondaryButton) | `BomView.xaml:19` | `Back_Click` (.cs:516) — `ShowQuote(quoteId)` (hoặc S11 nếu không có quoteId). |
| D2 | Chặn quyền Thợ | `.xaml.cs:43-56` | Thợ mở trực tiếp → chỉ hiện "Chỉ Quản lý mới xem được định mức vật tư." + **ẩn luôn nút Về**. |
| D3 | "Thêm dòng BOM" (hàng nhập: dropdown Hạng mục, dropdown Vật tư, ô Lượng tinh) | `.xaml.cs:124` | Kiểm tra chọn hạng mục/vật tư + định dạng số → `Bom.AddBomLine` (hao hụt mặc định theo nhóm vật tư: Gỗ 10% · Phụ kiện 0% · Sơn 4% · Keo 5% · Điện nước 5% · Khác 0%) → MessageBox "Đã thêm dòng BOM: ..." → Refresh. Ghi DB. Chỉ khi báo giá còn Nháp và có hạng mục. |
| D4 | Mục "+ Thêm vật tư mới…" (cuối dropdown Vật tư) | `.xaml.cs:432` | `MatBox_SelectionChanged` — mở `MaterialDialog` (S8) → lưu xong nạp lại dropdown + chọn sẵn vật tư vừa thêm; hủy → về lựa chọn trước đó. |
| D5 | Dòng BOM: ô Lượng tinh / % hao hụt / Đơn vị / Đơn giá | `.xaml.cs:488-491` | Rời ô → `SaveLine` (`UpdateBomLine`) → Refresh (tính lại định mức + thành tiền). Gợi ý đổi tấm (`SheetSizes.Hint`) chỉ là text hiển thị. |
| D6 | "Xóa" dòng BOM (DangerTextButton, chỉ khi chưa khóa) | `.xaml.cs:494` | MessageBox xác nhận → `DeleteBomLine` → Refresh. Ghi DB. |
| D7 | Ô "% hao hụt chung" (khối Tính nhanh) | `.xaml.cs:207,261` | Gõ → tính lại bảng xem trước ngay (`PreviewEstimate`); sai định dạng → dòng lỗi đỏ inline "Nhập số 0–100, tối đa 2 chữ số thập phân."; để trống = dùng % đã lưu từng dòng. |
| D8 | "Tạo phiếu XK" (PrimaryButton, khối Tính nhanh) | `.xaml.cs:237,382` | `PlanSlips` → hộp `QuickCalcConfirmDialog` → "Tạo phiếu" → `CreateSlipsFromEstimate` → tạo phiếu XK + vật tư thiếu vào Cần mua → dòng kết quả xanh + Refresh. Ghi DB. **Mờ (`IsEnabled=false`) khi: chưa tạo dự án / chưa có dòng BOM / đã xuất đủ** — kèm dòng ghi chú giải thích đúng lý do mờ (.cs:357-379). Làm việc cả khi báo giá đã khóa. |
| D9 | Hộp `QuickCalcConfirmDialog` — "Tạo phiếu" (Primary) / "Hủy" (Secondary, IsCancel) | `QuickCalcConfirmDialog.cs:65-68` | "Tạo phiếu" → `DialogResult=true` (tạo phiếu, D8); "Hủy" → false. |
| D10 | "Xem kho" (mỗi dòng thiếu trong khối Nhu cầu mua) | `.xaml.cs:175` | `ShowInventory(mat.Name)` — mở S8 đã lọc đúng vật tư đó. |

## 16. S14 — Hợp đồng (`ContractsView.xaml` / `.xaml.cs`)

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| E1 | Ô "Tìm" (mã/khách/công trình) | `ContractsView.xaml:22` | `TextChanged` → Refresh, lọc lại bảng. |
| E2 | "Xóa bộ lọc" (SecondaryButton) | `ContractsView.xaml:23` | `ClearFilter_Click` (.cs:467) — xóa ô tìm → Refresh. |
| E3 | "Thử lại" (panel lỗi tải) | `ContractsView.xaml:32` | `Retry_Click` (.cs:47) — Refresh. **F6 đã biết — đã sửa ở việc 104.** |
| E4 | Bấm thẻ hợp đồng | `.xaml.cs:126` | Chọn hợp đồng → hiện khối chi tiết trong cùng màn. |
| E5 | "Đóng chi tiết" (TextButton) | `.xaml.cs:245` | Bỏ chọn + Refresh. |
| E6 | "Xem báo giá gốc ({mã})" | `.xaml.cs:262` | `ShowQuote(quote.Id)` — mở S12. |
| E7 | "Xem dự án" (chỉ khi báo giá đã tạo dự án) | `.xaml.cs:264` | `Show("Projects", projectId)` — mở S4. |
| E8 | "Mở file" (mỗi đính kèm) | `.xaml.cs:296` | `Process.Start` (UseShellExecute) — mở file bằng app mặc định hệ thống; file không còn trên đĩa → MessageBox "Không thấy file trên đĩa:". |
| E9 | "Xóa" đính kèm (DangerTextButton) | `.xaml.cs:304` | MessageBox xác nhận → `DeleteAttachment` (xóa DB + file trên đĩa) → Refresh. Ghi DB. |
| E10 | "Đính kèm ảnh/scan" | `.xaml.cs:313` | `OpenFileDialog` (jpg/jpeg/png/pdf) → `AddAttachment` (copy file vào thư mục ảnh, tối đa 1MB/ảnh) → Refresh. Ghi DB + file. |
| E11 | "Đánh dấu đã ký" (PrimaryButton, chỉ khi Chưa ký) + DatePicker "Ngày ký" | `.xaml.cs:333` | `MarkSigned(id, ngày ký)` → trạng thái Đã ký; nếu có cảnh báo (chưa đính kèm ảnh/scan) → MessageBox cảnh báo nhưng **vẫn lưu**. Ghi DB. |
| E12 | "Hủy hợp đồng" (chỉ khi Chưa ký) | `.xaml.cs:344` | Mở hộp `ReasonDialog` (lý do bắt buộc) → `CancelContract`. Ghi DB. |
| E13 | "Ghi nhận đã thu (đợt N)" (PrimaryButton, chỉ khi Đã ký + còn đợt chưa thu) | `.xaml.cs:358` | Mở hộp `PaymentDialog` (E15) cho đợt chưa thu sớm nhất theo hạn. |
| E14 | "Ghi nhận đã thu" (mỗi đợt chưa thu, khi Đã ký) | `.xaml.cs:445` | Cùng `RecordPayment_Click` (E13) cho đúng đợt đó. |
| E15 | Hộp `PaymentDialog` — "Ghi nhận đã thu" (PrimaryButton) | `.xaml.cs:495` | Ngày thu (mặc định hôm nay) + phương thức (Chuyển khoản/Tiền mặt) → `RecordPayment` → Refresh. Ghi DB. |
| E16 | "Xuất hợp đồng (PDF)" | `.xaml.cs:363` | SaveFileDialog → `ContractPdfWriter.Build` → ghi file PDF thật → MessageBox xác nhận đường dẫn. |
| E17 | Đợt thanh toán: ô Số tiền + DatePicker Hạn (chỉ khi Chưa ký) | `.xaml.cs:414` | Rời ô / đổi ngày → `SaveInst` (`UpdateInstallment`) → Refresh. Ghi DB. Khi Đã ký chỉ hiển thị. |

Ghi chú S14: không có nút "Tạo hợp đồng" trong S14 (đúng thiết kế: HĐ chỉ tạo từ S12 khi báo giá Duyệt, tối đa 1 HĐ/báo giá). Câu "Chưa có đợt thanh toán nào." khi 0 đợt đã có — **F8 đã biết, đã sửa ở việc 104.**

## 17. S15 — Gantt (`GanttView.xaml` / `.xaml.cs`)

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| F1 | Ô chọn dự án (ComboBox, bắt buộc) | `GanttView.xaml:22` | `ProjectPicker_Changed` (.cs:198) — vẽ lại lưới + bảng theo dự án đã chọn. |
| F2 | "Chốt kế hoạch" (PrimaryButton, **chỉ Quản lý** — ẩn với vai trò khác) | `GanttView.xaml:23` | `SetBaseline_Click` (.cs:204) — `Gantt.SetBaseline(projectId)` (chụp baseline toàn bộ việc của dự án) → MessageBox "Đã chốt kế hoạch (baseline) cho dự án này." → Refresh. Ghi DB. |
| F3 | "Cập nhật baseline" (SecondaryButton, **chỉ Quản lý**) | `GanttView.xaml:24` | `UpdateBaseline_Click` (.cs:216) — mở hộp `BaselineConfirmDialog` ("Chốt lại" Primary / "Hủy" Secondary IsCancel) → `SetBaseline` lại → Refresh. Ghi DB. |
| — | Lưới tuần + bảng việc (2 thanh kế hoạch/thực tế + cờ Trễ/Vượt) | — | **Chỉ hiển thị, không bấm được vào việc nào** (không có Click/MouseLeftButtonUp nào trong `GanttView.xaml.cs`) — theo thiết kế chỉ xem + chốt/cập nhật baseline. Người kiểm không cần tìm nút mở việc ở S15. |

## 18. S16 — Zalo Hub (`ZaloView.xaml` / `.xaml.cs` + `ZaloDialogs.cs`)

**Thanh công cụ + cột trái (danh sách nhóm):**

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| G1 | "+ Tạo Nhóm Zalo Dự Án Mới" (SecondaryButton, toolbar phải) | `ZaloView.xaml:32` | `CreateGroup_Click` (.cs:414) — mở hộp Tạo nhóm (G17) → tạo xong Refresh + chọn nhóm mới. |
| G2 | "Quét & Nhắc Việc Quá Hạn" (SecondaryButton, toolbar) | `ZaloView.xaml:33` | `Scan_Click` (.cs:461) — `ZaloService.ScanOverdue()` → quét việc quá hạn → **soạn nháp nhắc vào từng nhóm đã bật quét** → dòng xanh ToastLine ("Đã soạn N bản nháp nhắc cho M nhóm — mở từng nhóm để sao chép và tự gửi bằng Zalo." / "Không có đầu việc nào quá hạn cần nhắc."). Ghi DB (tin nháp + ReminderLog). **KHÔNG gửi Zalo thật.** |
| G3 | "+ Tạo nhóm Zalo" ở trạng thái trống (PrimaryButton) | `ZaloView.xaml:52` | Cùng `CreateGroup_Click` (G1). |
| G4 | Bấm hàng nhóm Zalo (cột trái) | `.xaml.cs:208` | `SelectGroup` — mở nhóm đó (chat + thành viên + mẫu). Hiển thị: tên nhóm + badge "N TV" (**F1 đã biết — đã sửa viền outline ở việc 104**) + tin cuối + giờ cập nhật. |

**Khung chat (cột giữa):**

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| G5 | ToggleButton "Bật quét & nhắc" / "Đã bật quét & nhắc" (32px) | `ZaloView.xaml:79` | `ScanToggle_Click` (.cs:474) — `SetIncludeInScan(nhóm, !hiện tại)` → Refresh. Ghi DB. Dòng gợi ý "Bật 'Quét & Nhắc' để hệ thống nhắc việc quá hạn của nhóm này." hiện khi nhóm chưa bật — **F2 đã biết, đã sửa ở việc 104.** |
| G6 | "Soạn Báo Cáo Tiến Độ" (PrimaryButton, đầu khung chat) | `ZaloView.xaml:81` | `Report_Click` (.cs:489) — mở hộp Soạn báo cáo (G19) → sao chép xong → Refresh + dòng xanh "Đã sao chép báo cáo — dán vào Zalo để gửi, rồi bấm 'Đánh dấu đã gửi'.". Mờ khi chưa chọn nhóm. |
| G7 | Ô tìm trong khung chat (lọc tin nhắn theo chữ) | `ZaloView.xaml:88` | `TextChanged` → `RenderChat()` lọc lại tin nhắn. |
| G8 | Ô nhập tin nhắn + nút "Soạn tin" (SecondaryButton) | `ZaloView.xaml:103-105` | `ComposeButton_Click` (.cs:444) / Enter trong ô nhập (.cs:439) → `ComposeMessage` (Kind=Manual) → lưu tin "Đã soạn" vào khung chat → xóa ô nhập. Ghi DB. Mờ khi chưa chọn nhóm hoặc ô trống. **Không gửi Zalo thật.** |
| G9 | "Sao chép" (TextButton, mỗi tin nhắn) | `.xaml.cs:302` | `CopyMessage` — `Clipboard.SetText` (lỗi → MessageBox "Không sao chép được — thử lại."). |
| G10 | "Đánh dấu đã gửi" (TextButton) | `.xaml.cs:307` | **Chỉ hiện khi tin ở trạng thái Đã soạn (Draft)** → `MarkMessageSent` → tin chuyển Đã gửi → Refresh. Ghi DB. |
| G11 | "Tải lại" (trong khung chat khi lỗi tải tin) | `.xaml.cs:252` | `RenderChat()` — tải lại tin nhắn. |
| G12 | "Thử lại" (panel lỗi tải toàn màn) | `ZaloView.xaml:151` | `Retry_Click` (.cs:69) — Refresh toàn màn. |

**Cột phải (thành viên + mẫu nhắc):**

| # | Nút / chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| G13 | "+ Thêm" thành viên (CompactButton) | `ZaloView.xaml:129` | `AddMember_Click` (.cs:421) — mở hộp Thêm thành viên (G18) → thêm xong tin Hệ thống "Đã thêm ..." xuất hiện trong khung chat. Ghi DB. |
| G14 | Ô lọc thành viên theo tên | `ZaloView.xaml:132` | `TextChanged` → lọc lại danh sách thành viên. |
| G15 | "Xóa" thành viên (DangerTextButton, mỗi hàng) | `.xaml.cs:398` | `RemoveMember` → Refresh. Ghi DB. **NGHI NGỜ: xóa trực tiếp, không có hộp xác nhận.** |
| G16 | Nút mẫu nhắc nhanh (mỗi mẫu 1 nút SecondaryButton, tên mẫu) | `.xaml.cs:79` | `UseTemplate` — soạn ngay tin vào nhóm đang mở (thay placeholder bằng dữ liệu thật của nhóm/công trình) → Refresh. Mờ khi chưa chọn nhóm. Ghi DB (tin + ReminderLog). Dưới khối có dòng chú thích "Kiểm tra lại nội dung trước khi gửi — số đợt/số tiền trong mẫu là chữ mặc định." |
| G17 | "Khôi phục mẫu mặc định" (chỉ hiện khi 0 mẫu) | `.xaml.cs:106` | `RestoreDefaultTemplates` → nạp lại danh sách mẫu. |
| G18 | "Quản lý mẫu..." | `.xaml.cs:128` | Mở hộp `ManageTemplatesDialog` (G21) → đóng hộp thì nạp lại danh sách mẫu. |

**Các hộp thoại S16 (`ZaloDialogs.cs`):**

| # | Hộp — nút | File:dòng | Hành vi thật |
|---|---|---|---|
| G19 | Tạo nhóm Zalo — dropdown Công trình; nút "Tạo nhóm" (Primary) / "Hủy" (Secondary, IsCancel) | `ZaloDialogs.cs:20-75` | Chọn công trình → tự điền tên nhóm/tên chủ đầu tư/SĐT từ gợi ý (sửa được); "Tạo nhóm" kiểm tra chọn công trình + tên nhóm không trống (MessageBox nếu thiếu) → `CreateGroup` (1 transaction: nhóm mới + đúng 1 thành viên là khách hàng + tin Hệ thống đầu tiên). Ghi DB. |
| G20 | Thêm thành viên — nút "Thêm" (Primary) / "Hủy" (IsCancel) | `ZaloDialogs.cs:130-145` | Họ tên + Vai trò (5 lựa chọn: Khách hàng, Sale, KTS 3D, Giám sát SX, Thi công) + SĐT. **NGHI NGỜ:** dialog không kiểm tra tên/SĐT trống (chỉ kiểm `roleBox.SelectedIndex < 0` thì return lặng); lỗi nếu có do service ném → MessageBox qua `ViewHelper.Run`. Kiểm tay nhập trống xem báo lỗi gì. |
| G21 | Quản lý mẫu — mỗi mẫu: "Sửa" / "Xóa"; "+ Thêm mẫu mới" (Primary); "Khôi phục mẫu mặc định"; "Đóng" (IsCancel) | `ZaloDialogs.cs:170-230` | "Sửa" → hộp Sửa mẫu (G22); **"Xóa" → `DeleteTemplate` trực tiếp, không hộp xác nhận — NGHI NGỜ**; "Khôi phục mẫu mặc định" chỉ đưa lại mẫu đang thiếu, không ghi đè mẫu đã sửa. |
| G22 | Thêm/Sửa mẫu — "Lưu" (Primary) / "Hủy" (IsCancel) | `ZaloDialogs.cs:270-285` | Tên ngắn (hiện trên nút) + Nội dung — cả 2 bắt buộc (service kiểm tra) → `AddTemplate`/`UpdateTemplate`. Ghi DB. |
| G23 | Soạn Báo Cáo Tiến Độ — dropdown Nhóm Zalo; nút "Xem trước" (Primary, IsDefault) / "Hủy" (IsCancel) | `ZaloDialogs.cs:395-425` | Ô nội dung **đã điền sẵn** báo cáo sinh từ việc thật (`BuildProgressReport`); đổi nhóm → điền lại nội dung theo nhóm mới. "Xem trước" → hộp G24 (không lưu thẳng); nội dung trống → MessageBox. |
| G24 | Xem trước báo cáo — "Sao chép để gửi" (Primary, trước) / "Sửa lại" (Secondary, IsCancel, Esc, focus mặc định) | `ZaloDialogs.cs:340-375` | Khung giả điện thoại 320px + bong bóng đúng nội dung 13px + tên người gửi. "Sao chép để gửi" → `Clipboard.SetText` → lưu tin vào khung chat dạng Đã soạn + 1 dòng ReminderLog (để "Đánh dấu đã gửi" có đối tượng). "Sửa lại" → quay về hộp soạn, nội dung giữ nguyên. Lỗi sao chép → MessageBox. |

## 19. Web thợ (`wwwroot/index.html` + `app.js`, cổng 8080, chỉ xem + cập nhật việc)

**Header + 7 tab** (`index.html:17-27`, `app.js:265-272`): tab Việc hôm nay / Dashboard / Chi tiết việc / Báo giá / Hợp đồng / Gantt. **Tab Báo giá + Hợp đồng ẩn hẳn với Thợ** (`syncManagerTabs`, app.js:33-39; đang ở 2 tab đó mà đổi sang Thợ → về Việc hôm nay). Tab "Chi tiết việc" mờ (disabled) khi chưa chọn việc (`updateDetailTab`, app.js:65) — bấm không làm gì. Header có UserPicker (select đổi người dùng → tải lại dữ liệu theo user).

| # | Nút/chức năng | File:dòng | Handler → hành vi thật |
|---|---|---|---|
| H1 | Thẻ việc — "Bắt đầu" (chỉ khi Mới) | `app.js:88,243` | `POST /api/tasks/{id}/start` → tải lại danh sách. Ghi DB. |
| H2 | Thẻ việc — "Gửi nghiệm thu" (chỉ khi Đang làm) | `app.js:90,243` | `POST /api/tasks/{id}/submit` → tải lại. Ghi DB. |
| H3 | Thẻ việc — "Chụp ảnh" | `app.js:89,243` | Mở camera/chọn file (`photoInput`, ảnh Trong mặc định kind=2) → nén trên máy (canvas → JPEG ≤ 1MB) → `POST /api/tasks/{id}/photo` → alert "Đã lưu ảnh." → mở lại chi tiết. |
| H4 | Thẻ việc — "Chi tiết" | `app.js:91,243` | Mở màn chi tiết việc đó (nút "Về" quay lại đúng màn đã mở). |
| H5 | Chi tiết việc — checkbox checklist | `app.js:160` | `onchange` → `POST /api/tasks/{id}/checklist`; lỗi → alert + trả lại trạng thái cũ. |
| H6 | Chi tiết việc — "Chụp ảnh Trước / Trong / Sau" | `app.js:165` | Mở camera/chọn file theo loại ảnh (kind 0/1/2) → nén ≤ 1MB → POST photo (như H3). |
| H7 | Chi tiết việc — "Báo thiếu vật tư" (ô Tên + Số lượng) | `app.js:168` | Tên trống → alert "Nhập tên vật tư trước."; có tên → `POST /api/tasks/{id}/material` (kiểm tra tồn ngay) → alert "Đã báo thiếu vật tư." + ghi chú tồn ("Kho còn X..." / "Kho đã hết: đã đưa vào danh sách Cần mua.") → mở lại chi tiết. Ghi DB. |
| H8 | Chi tiết việc — nút chính: "Bắt đầu làm" (Mới) / "Gửi nghiệm thu" (Đang làm) / "Mở lại việc" (ChoNghiemThu) | `app.js:185` | `POST /start` / `/submit` / `/reopen` tương ứng → tải lại + mở lại chi tiết. Ghi DB. |
| H9 | Chi tiết việc — "Tải biên bản nghiệm thu (PDF)" | `app.js:196` | **Chỉ Quản lý + chỉ khi đã có biên bản** → download `/api/tasks/{id}/acceptance.pdf`. |
| H10 | "← Về việc hôm nay" | `app.js:258` | Quay lại màn trước (Việc hôm nay / Dashboard / danh sách việc) theo `detailReturn`. |
| H11 | Dashboard — "Lọc" (mở drawer) | `app.js:586` | `openDrawer` — đồng bộ ô lọc + mở drawer. |
| H12 | Drawer lọc — dropdown Dự án / Người làm / Khoảng ngày | `app.js:589-605` | Đổi giá trị → **áp dụng ngay + tự đóng drawer** (trừ "Tùy chọn" → hiện ô Từ ngày–Đến ngày, mặc định 4 tuần qua, giữ drawer mở). |
| H13 | Drawer lọc — ô Từ ngày / Đến ngày | `app.js:601-602` | Đổi ngày → tải lại Dashboard (giữ drawer mở). |
| H14 | Drawer lọc — "Xóa bộ lọc" | `app.js:605` | Về mặc định (Tất cả, Tất cả, 4 tuần qua) + áp dụng + đóng drawer. |
| H15 | Drawer lọc — "Xong" | `app.js:588` | **NGHI NGỜ (chỉ là lưu ý cho người kiểm): chỉ `closeDrawer` — không áp dụng thêm gì** (áp dụng đã xảy ra khi đổi từng ô, H12). Kiểm tay xem đổi Dự án có áp dụng ngay thật không. |
| H16 | Drawer — bấm nền mờ (backdrop) | `app.js:587` | Đóng drawer. |
| H17 | Dashboard — bấm biểu đồ/hàng/dòng (drill-down) | `app.js:436` | Theo loại: trạng thái / quá hạn theo người / tuần hoàn thành / dự án (BĐ5) / thiếu vật tư → màn danh sách việc đã lọc; hàng vật tư BĐ6 → tab Kho đã lọc vật tư đó; bấm việc → chi tiết việc. |
| H18 | Dashboard — "Thử lại" (khi lỗi tải) | `app.js:437,477` | Tải lại Dashboard / tải lại danh sách việc. |
| H19 | Dashboard — "+ Tạo việc đầu tiên" (chỉ khi DB trống) | `app.js:545` | Mở màn danh sách việc + thông báo "Tạo việc mới trên app desktop." — **Web KHÔNG tạo việc** (chỉ để nhìn, đúng thiết kế). |
| H20 | Dashboard — "Xuất báo cáo (PDF)" (dính đáy) | `app.js:550` | Download `/api/dashboard/export` (PDF chỉ có bảng số liệu, không có hình biểu đồ — ghi ngay dưới nút). |
| H21 | Màn danh sách việc — "← Về Dashboard" | `app.js:280` | Ẩn màn danh sách → mở lại Dashboard. |
| H22 | Tab Kho — ô tìm, dropdown Nhóm vật tư, dropdown Trạng thái tồn | `index.html:93-106`, `app.js:283-285` | Đổi → lọc lại bảng tồn. **Chỉ xem**: bảng tồn + Cần mua + 20 phiếu kho mới nhất; không tạo phiếu/sửa danh mục/import trên Web. |
| H23 | Tab Báo giá (chỉ Quản lý) — dropdown Giai đoạn, dropdown Trạng thái, ô tìm | `index.html:125-140`, `app.js:273-275` | Đổi → lọc lại danh sách (lọc giai đoạn làm ở client qua `/api/deals`). |
| H24 | Tab Báo giá — bấm thẻ báo giá → "Tải PDF báo giá" / "Định mức vật tư (BOM)" / "Đóng chi tiết" | `app.js:669,702-704` | Tải PDF → download `/api/quotes/{id}/pdf`; BOM → hiện BOM + Nhu cầu mua trong trang (`/api/quotes/{id}/bom`); Đóng → xóa chi tiết. |
| H25 | Tab Hợp đồng (chỉ Quản lý) — bấm thẻ hợp đồng → "Tải hợp đồng (PDF)" / "Đóng chi tiết" | `app.js:741,765-766` | Tải PDF → download `/api/contracts/{id}/pdf`; Đóng → xóa chi tiết. Đính kèm: link `<a>` mở file trong tab mới. |
| H26 | Tab Gantt — dropdown chọn dự án | `app.js:272,282` | Đổi dự án → tải lại Gantt. **Chỉ xem**: mỗi việc 2 thanh + cờ Trễ; không chốt/cập nhật baseline trên Web. |

## 20. Tổng hợp điểm NGHI NGỜ (chỉ theo code, KHÔNG kết luận — người kiểm tay xác minh trên máy thật)

### S0–S5

| # | Chỗ | Nội dung nghi ngờ |
|---|---|---|
| S-1 | S3 `ViewHelper.cs:PickAndStorePhoto` | Nút "Chụp ảnh Trước/Trong/Sau" không khóa loại ảnh: bấm "Chụp ảnh Trước" vẫn mở hộp `PhotoKindDialog` hỏi lại "Ảnh này là loại nào?" và cho chọn loại khác với nút đã bấm. Kiểm tay: bấm "Chụp ảnh Trước" rồi chọn loại "Sau" trong hộp → ảnh lưu vào loại nào? |
| S-2 | S4 `ProjectOverviewView.xaml.cs:218-243` | Hộp "Tạo dự án" không có ô nhập ngày bắt đầu/kết thúc; `dlg.Start`/`dlg.End` không bao giờ được gán (luôn null) nhưng `CreateProject_Click` vẫn truyền vào `AddProject`/`CreateProjectFromTemplate`. Kiểm tay: dự án tạo ra có ngày bắt đầu/kết thúc không; Gantt/BĐ5 (dùng ngày dự án) có bị ảnh hưởng không? |
| S-3 | S4 `ProjectOverviewView.xaml.cs:163-167` | "Sửa dự án" im lặng khi chưa có dự án nào: `EditProject_Click` return lặng lẽ khi `_projectId` null, không có thông báo gì. Kiểm tay: mở app với DB trống, bấm "Sửa dự án" → có phản hồi gì không? |
| S-4 | S4 `ProjectOverviewView.xaml.cs:193-200` | "Xuất danh sách (in/PDF)": CSV vẫn ghi dù hủy in — nếu hủy hộp thoại in (`PrintDialog` trả false) thì không in nhưng vẫn ghi CSV ra Desktop và hiện MessageBox "Đã lưu bản CSV đối chiếu ra Desktop". Kiểm tay: hủy in → có file CSV trên Desktop không, thông báo có gây hiểu nhầm là đã in không? |
| S-5 | S3 `TaskDetailView.xaml.cs:250-258` | "Trả lại sửa": nhãn ghi lý do bắt buộc nhưng code không kiểm tra rỗng ở tầng view — truyền thẳng `reasonBox.Text` vào `DecideApproval(false, ...)` (có thể service chặn — chưa đọc Core). Kiểm tay: trả lại sửa mà để trống lý do → có bị chặn không, hay lưu được với lý do trống? |
| S-6 | S3 `TaskDetailView.xaml.cs:156-163, 205-213` | "Thêm bước" / "Báo thiếu vật tư": chưa kiểm tra rỗng ở tầng view — tên bước trống và tên vật tư trống đều đi thẳng vào service; lỗi (nếu service chặn) chỉ hiện MessageBox "Không lưu được.". Kiểm tay: nhập rỗng rồi bấm → có tạo được bước/vật tư rỗng không? |
| S-7 | S1 `TaskListView.xaml.cs:497-498` | Phân trang ở trang biên im lặng: "← Trước" ở trang 1 và "Sau →" ở trang cuối đều không làm gì, không thông báo. Kiểm tay: có gây cảm giác nút chết không (nút không mờ đi ở biên)? |
| S-8 | S1 `TaskListView.xaml.cs:404-424` | Kéo thẻ Eisenhower sang ô cùng ưu tiên im lặng: `Quadrant_Drop` return khi ưu tiên đích bằng ưu tiên hiện tại, không có phản hồi. Kiểm tay: kéo Q1→Q2 (cùng Cao) → có gì xảy ra không? |
| S-9 | S5 `TaskEditView.xaml.cs:111-112` | "Hủy" bỏ dữ liệu không hỏi: nút "Hủy" về S0 ngay, không xác nhận dù form đã nhập nhiều. Kiểm tay: nhập form rồi bấm Hủy → dữ liệu mất hẳn, có nên hỏi xác nhận không (chỉ ghi nhận, không kết luận). |
| S-10 | S0 `TodayView.xaml.cs` | Thẻ số lọc có thể gây nhầm khi danh sách trống do lọc: bấm thẻ "Việc quá hạn" khi không có việc quá hạn nào → danh sách dưới trống nhưng không có câu giải thích "đang lọc quá hạn" (chỉ EmptyText chung "Chưa có việc nào hôm nay…"). Kiểm tay: bấm thẻ lọc rồi nhìn màn — có rõ là đang lọc không? |

### S6–S10

| # | Chỗ | Nội dung nghi ngờ |
|---|---|---|
| S-11 | S7 `DashboardView.xaml.cs:857-861` | Drill-down S1 với user không phải Quản lý thì tự thêm `VisibleToUserId = CurrentUser.Id` — kiểm bằng tài khoản Thợ xem có thấy việc người khác không. |
| S-12 | S7 `DashboardView.xaml.cs:789-855` | Responsive <900px: lưới 2 cột → 1 cột, KPI 4 cột → 2×2 — kiểm ở cửa sổ hẹp. |
| S-13 | S7 | Bấm cột ở mép biểu đồ / vùng không có cột → không chuyển màn (đúng thiết kế) — kiểm để khỏi tưởng lỗi. |
| S-14 | S8 | `ShowForMaterial` (đi từ S3 "Kiểm tra kho" hoặc BĐ6) đặt ô tìm = tên vật tư và hiện câu "Chưa có vật tư này trong kho." nếu tên chưa có — kiểm luồng này đầu-cuối. |
| S-15 | S9 `SlipsView.xaml.cs:82` | Dropdown "Việc:" nạp tối đa 1000 việc (`PageSize = 1000`) — kiểm tay với DB nhiều việc xem dropdown có chậm/lag không. |
| S-16 | S9 `SlipsView.xaml.cs:87` | Khoảng ngày tính từ `DateTime.UtcNow` — kiểm ở khung 00:00–07:00 giờ VN xem "Tuần này" có lệch 1 ngày không (quy ước UTC đã biết của codebase). |
| S-17 | S10 | `MaterialBox` là ComboBox editable — gõ tên không khớp mục nào rồi bấm Lưu → phải báo "Chưa chọn vật tư." (vì `SelectedMaterialId` null). |
| S-18 | S10 `SlipEditView.xaml.cs:137-152` | Sau lỗi luật "Tồn chỉ còn…" nút Lưu mờ — sửa lại số lượng nhỏ hơn tồn thì nút phải sáng lại (do `Qty_Changed` → `ValidateOverStock` đặt `IsEnabled = true` đầu hàm). |
| S-19 | S10 | Đổi loại Nhập↔Xuất giữa chừng: kiểm dữ liệu trường chung (vật tư/số lượng/ngày/ghi chú) có giữ lại không, trường riêng có reset không. |

### S11–S16 + khung chung + Web

| # | Chỗ | Nội dung nghi ngờ |
|---|---|---|
| N1 | S11 `.xaml.cs:359` | Thẻ thương vụ chưa có báo giá chỉ hiện MessageBox, không mở hộp tạo báo giá điền sẵn khách/công trình từ thương vụ — người dùng phải nhập lại từ đầu. |
| N2 | S11 `.xaml.cs:431` | Hộp Tạo báo giá không có nút "Hủy" (chỉ nút "Tạo báo giá" + đóng bằng X). |
| N3 | S12 `.xaml.cs:626` | Hộp `ReasonDialog` (từ chối/thu hồi/hủy HĐ) không có nút "Hủy" (chỉ nút "Xác nhận" + đóng bằng X). |
| N4 | S16 `.xaml.cs:398` | Xóa thành viên nhóm Zalo không hỏi xác nhận. |
| N5 | S16 `ZaloDialogs.cs:200` | Xóa mẫu nhắc không hỏi xác nhận. |
| N6 | S16 `ZaloDialogs.cs:130` | Hộp Thêm thành viên không kiểm tra tên/SĐT trống trong dialog (chỉ kiểm vai trò); lỗi do service ném → MessageBox — kiểm tay nhập trống xem báo lỗi gì. |
| N7 | S15 | Lưới Gantt + bảng việc chỉ hiển thị, không bấm được vào việc nào (đúng thiết kế chỉ xem). |
| N8 | S12 | Khi báo giá đã khóa, các nút ↑/↓/Xóa/Thêm hạng mục/Thêm nhóm/Xóa nhóm biến mất; nút chính đổi theo trạng thái — kiểm đủ 5 trạng thái (Nháp/Đã gửi/Duyệt/Từ chối/Hết hạn). |
| N9 | S13 | Nút "Tạo phiếu XK" mờ trong 3 trường hợp (chưa tạo dự án / chưa có dòng BOM / đã xuất đủ) kèm dòng ghi chú — kiểm cả 3 trạng thái mờ. |
| N10 | S14 | Nút "Ghi nhận đã thu (đợt N)" chỉ hiện khi Đã ký + còn đợt chưa thu; khi Chưa ký thì đợt sửa được tiền+hạn trực tiếp — kiểm cả 2 trạng thái. |
| N11 | Web `app.js:588` | Nút "Xong" trong drawer lọc chỉ đóng drawer (áp dụng xảy ra khi đổi từng ô) — kiểm tay đổi Dự án có áp dụng ngay không. |
| N12 | Web `app.js:65,267` | Tab "Chi tiết việc" mờ khi chưa chọn việc — bấm không làm gì. |
| N13 | MW `MainWindow.xaml:79` | Nút "Xóa dữ liệu mẫu" trên banner không xóa trực tiếp mà mở S6 + focus nhóm dữ liệu mẫu. |
| N14 | S12 `.xaml.cs:609` | Tạo dự án dùng MessageBox Yes/No (không phải dialog riêng); hộp 3 nút chỉ hiện sau khi tạo xong. |

## 21. Thứ tự kiểm tay gợi ý trên máy thật (dùng bảng trên làm checklist)

1. **S0:** bấm lần lượt 3 thẻ số (bật/tắt lọc) → bấm vào 1 dòng việc (mở S3) → bấm "Bắt đầu" trên dòng Mới → bấm "Chụp ảnh" trên dòng → bấm "Gửi nghiệm thu" trên dòng Đang làm (cả trường hợp thiếu ảnh Sau) → bấm "+ Tạo việc nhanh" (kiểm form nhanh chỉ 4 trường).
2. **S1:** gõ ô tìm → đổi từng dropdown/checkbox → bấm "Xóa bộ lọc" → chuyển 3 chế độ xem → chế độ Bảng: bấm từng tiêu đề cột sắp xếp 2 chiều, bấm 1 hàng → chế độ Eisenhower: bấm 1 thẻ, kéo 1 thẻ sang ô khác (cả cùng ưu tiên) → phân trang Trước/Sau ở biên → trạng thái trống (lọc không khớp) và nút "Tải lại" (khó kích hoạt lỗi tải — chỉ kiểm khi gặp).
3. **S2:** đổi dự án ở dropdown → kéo 1 thẻ sang nhóm giai đoạn khác trong cùng cột và sang cột khác (cả thả vào khoảng trống cột) → bấm "Tải theo người" → bấm 1 ô lưới (cả ô "–") → bấm "+ Tạo việc" (kiểm dự án chọn sẵn).
4. **S3:** bấm nút chính theo từng trạng thái (Bắt đầu làm → Gửi nghiệm thu → Duyệt → Mở lại việc) → "Sửa" → "Hủy việc" (cả hủy rồi kiểm lịch sử còn) → tick/bỏ tick checklist → chip "×N" đổi trọng số → "Thêm bước" (cả rỗng) → 3 nút "Chụp ảnh" (kiểm S-1) → "Xóa ảnh" → "Kiểm tra kho" trên dòng Thiếu → "Báo thiếu vật tư" (cả tên rỗng) → khối nghiệm thu: "Khách đã xác nhận" (cả vai trò Thợ), "Xuất biên bản PDF", "Trả lại sửa" (cả lý do trống) → "Thử lại" khi mở việc không tồn tại (mở S3 bằng id đã xóa, nếu làm được).
5. **S4:** đổi dự án → "+ Tạo dự án" (cả mẫu 5 bước — kiểm S-2) → "Sửa dự án" (cả khi chưa có dự án — S-3) → "Xuất danh sách" (in thật + hủy in — S-4) → bấm 1 dòng việc quá hạn (mở S3).
6. **S5:** tạo việc đầy đủ (đủ trường, kiểm mã tự sinh TT-000001 + mở S3 sau khi lưu) → tạo việc thiếu trường bắt buộc (kiểm lỗi inline dưới nút Lưu) → chọn "Dùng mẫu việc" (kiểm checklist + giai đoạn tự điền) → sửa 1 việc → bấm "Hủy" sau khi nhập (S-9).
7. **S6:** "Sao lưu ngay" (kiểm file sao lưu + đường dẫn) → đổi ngưỡng tải (cả sai <1/>99) → chọn theme Tối → đóng/mở lại app (kiểm toàn app tối) → lưu thông tin công ty → thêm người (cả 3 vai trò) → tạo dữ liệu mẫu (cả bấm Hủy giữa chừng) → xóa dữ liệu mẫu (cả trường hợp dữ liệu thật gắn vào mẫu) → khôi phục từ file sao lưu (app tắt → mở lại kiểm dữ liệu) → kiểm dòng Web thợ đổi trạng thái chạy/dừng (F5).
8. **S7:** đổi từng ô lọc (cả "Tùy chọn" hiện 2 ô ngày) → "Xóa bộ lọc" → bấm từng KPI (cả bằng Enter/Space) → bấm từng cột biểu đồ (cả mép/vùng trống) → bấm thẻ biểu đồ bằng Enter → bấm dòng BĐ4/BĐ5 (mở S3/S4 đúng việc/dự án) → "Mở Zalo Hub →" → bấm dòng nhật ký → "Xuất báo cáo" (in thật + hủy in) → trạng thái trống (F7: 2 trạng thái nút) → kiểm bằng tài khoản Thợ (KPI + nhật ký ẩn; drill-down không thấy việc người khác) → kiểm ở cửa sổ hẹp <900px.
9. **S8:** đổi ô tìm/dropdown → "Xóa bộ lọc" → bấm 1 dòng vật tư (hộp chi tiết: Nhập/Xuất/Sửa/Xóa/Đóng) → "Thêm vật tư" → "Import Excel" (chọn file, tải mẫu, nhập, chọn file khác) → "Thu gọn/Mở rộng" khối Cần mua → kiểm luồng S3 "Kiểm tra kho" → S8 → S10 → kiểm bằng tài khoản Thợ (cụm quản lý ẩn).
10. **S9:** đổi từng dropdown/ô tìm → "Xóa bộ lọc" → bấm 1 dòng phiếu (hộp chỉ xem) → "+ Tạo phiếu" (cả trạng thái trống) → kiểm bằng tài khoản Thợ (nút ẩn).
11. **S10:** đổi loại Nhập↔Xuất giữa chừng (S-19) → gõ vật tư (cả tên không khớp — S-17) → nhập số lượng vượt tồn ở phiếu Xuất (kiểm nút Lưu mờ rồi sáng lại — S-18) → lưu phiếu thiếu trường (kiểm từng câu lỗi inline) → lưu thành công → "Xem kho" (kiểm tồn đã đổi) và "Tạo phiếu khác" (kiểm giữ loại phiếu).
12. **S11:** "+ Tạo báo giá" (cả trạng thái trống) → đổi chế độ Danh sách/Pipeline → đổi hàng lọc → bấm thẻ báo giá → bấm thẻ thương vụ chưa có báo giá (N1) → kéo-thả thẻ pipeline sang cột khác → hộp Tạo báo giá (N2: không có nút Hủy).
13. **S12:** kiểm đủ 5 trạng thái (Nháp/Đã gửi/Duyệt/Từ chối/Hết hạn — N8): nút chính đổi theo trạng thái; sửa ô thông tin (kiểm tự lưu nháp + dòng "Đã lưu tự động lúc HH:MM"); thêm/sửa/xóa nhóm + hạng mục; ↑/↓ đổi thứ tự; "Xuất PDF" + "Xuất Excel" (kiểm file thật); "Khách duyệt"/"Khách từ chối"/"Thu hồi về nháp" (N3: hộp lý do không có nút Hủy); "Nhân bản báo giá" (kiểm BOM sao y); "Tạo hợp đồng" (chỉ khi Duyệt); "Tạo dự án" (kiểm 1 transaction: N việc + M phiếu XK + K vật tư thiếu + hạn +30 ngày; hộp 3 nút sau khi tạo); "Định mức vật tư (BOM)" → S13.
14. **S13:** "Thêm dòng BOM" (cả "+ Thêm vật tư mới…") → sửa Lượng tinh/% hao hụt/Đơn vị/Đơn giá → "Xóa" dòng BOM → ô "% hao hụt chung" (cả sai định dạng) → "Tạo phiếu XK" (kiểm cả 3 trạng thái mờ — N9) → "Xem kho" từng dòng thiếu.
15. **S14:** ô tìm → "Xóa bộ lọc" → bấm thẻ hợp đồng → "Xem báo giá gốc"/"Xem dự án" → "Đính kèm ảnh/scan" (cả file >1MB) → "Mở file" (cả file đã xóa khỏi đĩa) → "Xóa" đính kèm → "Đánh dấu đã ký" (cả chưa đính kèm ảnh/scan) → "Hủy hợp đồng" → "Ghi nhận đã thu" từng đợt (N10: cả 2 trạng thái Chưa ký/Đã ký) → "Xuất hợp đồng (PDF)" → kiểm câu "Chưa có đợt thanh toán nào." (F8).
16. **S15:** đổi dự án → "Chốt kế hoạch" (chỉ Quản lý) → "Cập nhật baseline" (hộp xác nhận) → kiểm lưới chỉ xem, không bấm được vào việc (N7) → kiểm bằng tài khoản Thợ (2 nút baseline ẩn).
17. **S16:** "+ Tạo Nhóm Zalo Dự Án Mới" → "Quét & Nhắc Việc Quá Hạn" (kiểm tin nháp soạn vào nhóm đã bật quét; KHÔNG gửi Zalo thật) → bấm hàng nhóm → ToggleButton quét (kiểm dòng gợi ý F2) → "Soạn Báo Cáo Tiến Độ" → hộp xem trước (kiểm khung 320px + "Sao chép để gửi" + clipboard thật + "Sửa lại") → "Soạn tin" + Enter (kiểm tin lưu "Đã soạn") → "Sao chép" từng tin (kiểm clipboard) → "Đánh dấu đã gửi" (chỉ hiện khi Đã soạn) → "+ Thêm" thành viên (cả tên/SĐT trống — N6) → "Xóa" thành viên (N4: không hỏi xác nhận) → mẫu nhắc nhanh (kiểm placeholder thay bằng dữ liệu thật) → "Quản lý mẫu..." (N5: xóa mẫu không hỏi xác nhận; sửa mẫu; thêm mẫu; khôi phục mẫu mặc định).
18. **Khung chung:** bấm chuông (panel 360px) → "Đánh dấu đã đọc tất cả" → bấm 1 thông báo (mở đúng màn R1–R5) → "Xem tất cả" (kiểm S0 lọc quá hạn/chờ nghiệm thu — F3) → đổi UserPicker (kiểm quyền/màn mặc định đổi theo) → nút Cài đặt → banner mẫu "Xóa dữ liệu mẫu" (N13: mở S6 chứ không xóa trực tiếp) → 12 nút sidebar (kiểm S12/S13 không có trong sidebar, chỉ vào được từ S11/S12) → thanh trạng thái "Hủy" khi tạo dữ liệu mẫu (kiểm rollback).
19. **Web thợ (điện thoại thật, cùng mạng LAN, cổng 8080):** đổi UserPicker → 7 tab (kiểm Báo giá/Hợp đồng ẩn với Thợ; tab Chi tiết việc mờ khi chưa chọn việc — N12) → thẻ việc: Bắt đầu/Gửi nghiệm thu/Chụp ảnh/Chi tiết → chi tiết việc: checklist, 3 nút chụp ảnh, Báo thiếu vật tư, nút chính theo trạng thái, Tải biên bản PDF (chỉ Quản lý) → Dashboard: drawer lọc (đổi từng ô — N11: nút "Xong" chỉ đóng drawer), drill-down, "Thử lại", "+ Tạo việc đầu tiên" (chỉ để nhìn, đúng thiết kế), "Xuất báo cáo (PDF)" → tab Kho (chỉ xem) → tab Báo giá/Hợp đồng (chỉ Quản lý: lọc, tải PDF, BOM) → tab Gantt (chỉ xem).

## 22. Dữ liệu thật cần chuẩn bị trước khi kiểm tay

- Ít nhất 1 dự án + vài việc ở các trạng thái (Mới/Đang làm/Chờ nghiệm thu/Hoàn thành/Hủy) + 1 việc quá hạn + 1 việc chờ nghiệm thu quá 3 ngày; 1 hợp đồng đã ký (KPI 1); 1 nhóm Zalo (KPI 2); vài vật tư ở đủ 4 trạng thái tồn (Đủ/Tồn thấp/Nguy cấp/Hết hàng) + 1 vật tư báo thiếu (BĐ6, khối Cần mua); vài phiếu nhập/xuất; 1 nhóm Zalo có nhắc (khối nhật ký S7); 1 đợt dữ liệu mẫu (để kiểm trạng thái B của S6) — hoặc kiểm cả hai trạng thái A/B của nhóm mẫu.
- Kiểm mỗi màn bằng cả 2 tài khoản — **Quản lý** (thấy đủ nút) và **Thợ** (S8 ẩn "+ Nhập kho" + cụm quản lý; S9 ẩn "+ Tạo phiếu"; hộp chi tiết vật tư chỉ còn nút "Đóng"; S6 nhóm "Dữ liệu mẫu" chỉ Quản lý thấy; S12/S13/S16 chặn quyền khi mở trực tiếp). Giám sát: S8/S9 đối xử như Thợ (không phải Quản lý) — kiểm lại.
- **Luồng liên màn cần kiểm đầu-cuối:** S7 BĐ6 → S8 đã lọc vật tư → hộp chi tiết → S10 xuất cho việc (luồng S3 "Kiểm tra kho" → S8 → S10); S8 "Import Excel" → nhập nhiều dòng → bảng S8 + S9 đều đổi; S10 lưu xong → "Xem kho" (S8, tồn đã đổi) và "Tạo phiếu khác" (giữ loại phiếu); S9 bấm dòng → hộp chi tiết chỉ xem, không sửa/xóa; S6 khôi phục sao lưu → app tắt → mở lại kiểm dữ liệu; S12 Duyệt → "Tạo hợp đồng" → S14 → "Đánh dấu đã ký" → "Ghi nhận đã thu"; S12 Duyệt → "Tạo dự án" → S4 → S15 chốt baseline → S16 quét nhắc.

---
*Hết bảng kê. Phòng Kiểm thử độc lập — 09/12/2026. Đây là tài liệu chuẩn bị, KHÔNG phải kết luận kiểm thử.*
