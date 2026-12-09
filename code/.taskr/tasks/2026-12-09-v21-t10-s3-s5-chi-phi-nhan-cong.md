# Task: V2.1 T10 — S3/S5 Chi phí nhân công (phục vụ P&L)

- **Task ID:** `2026-12-09-v21-t10-s3-s5-chi-phi-nhan-cong`
- **Trạng thái:** `pending_confirmation`
- **Ngày tạo:** 2026-12-09 — **bắt đầu làm:** — **hoàn thành:** —
- **Blocked by:** T1 (migration V2.1: cột `Tasks.LaborCost`)
- **Blocks:** T11 (P&L cộng tổng LaborCost theo việc vào giá vốn), T12 (rà soát §H-10)
- **Repo:** `~/workspace/task-tracker-pro-noi-that/` (TaskTrackerPro — WPF .NET 8 + SQLite)
- **Spec:** `THIET-KE-V2-1.md` §C-S3/S5, §D2 (`Tasks.LaborCost`), §F2 điểm 1 (cách nhập đã chốt), §H-10

## Request (yêu cầu)

Thêm trường **"Chi phí nhân công"** vào S3 (chi tiết việc) và S5 (form tạo/sửa việc), cộng dồn theo việc để làm giá vốn nhân công cho P&L S17 (T11). Đây là ticket nhỏ, chỉ thêm trường + hiển thị + quyền sửa — không tính P&L trong ticket này (T11).

## Acceptance criteria (tiêu chí nghiệm thu)

- [ ] Trường mới **"Chi phí nhân công"** (VNĐ, số nguyên, mặc định 0) vào **S3 khối đầu việc** (dưới dòng % tiến độ) + **S5 form** (ô nhập, sau ô "Người thực hiện").
- [ ] **QUYẾT GIÁM ĐỐC ĐÃ XÁC NHẬN (không bàn lại): nhập TỔNG TIỀN trực tiếp theo việc — KHÔNG giờ công, KHÔNG đơn giá giờ.** Không thêm cột giờ công/đơn giá giờ ở bất cứ đâu trong ticket này. (Spec §F2 điểm 1: tài liệu gốc chỉ ghi "Chi phí Nhân công thi công" mà không ghi cách nhập; spec đã chọn nhập tổng tiền trực tiếp và Giám đốc xác nhận khi duyệt spec.)
- [ ] Quyền sửa: **Quản lý/Admin + Giám sát** sửa được; **Thợ chỉ xem** (ô nhập mờ/không sửa được ở S5, S3 chỉ hiện số).
- [ ] S3 hiện "Chi phí nhân công: {X} đ" (**13px TextSub**).
- [ ] S4 (tổng quan dự án) hiện **tổng chi phí nhân công của dự án** trong dải tiền (tổng `LaborCost` của mọi việc thuộc dự án).
- [ ] Chi phí nhân công tính vào **Giá vốn P&L của dự án (cộng dồn theo việc)** — ticket này chỉ lưu đúng số theo việc + cung cấp hàm tổng theo dự án cho T11 (VD `TaskService.GetLaborCostByProject(projectId)` hoặc tương đương); công thức P&L là của T11, không tính ở đây.
- [ ] Giá trị nhập: số nguyên ≥ 0 (VNĐ); nhập sai (âm/chữ) → báo lỗi + không lưu; để trống = 0.
- [ ] Test xUnit mới (đỏ → xanh): lưu/đọc `LaborCost` theo việc (mặc định 0, cập nhật đúng số); tổng theo dự án cộng dồn đúng nhiều việc; việc cũ (trước migration) mặc định 0, không lỗi.

## Plan (kế hoạch)

1. Đọc `TaskService` (lưu/đọc việc) + `TaskDetailView` (S3 khối đầu việc) + `TaskEditView` (S5 form) + màn S4 (dải tiền dự án): xác định đúng chỗ thêm trường.
2. Thêm cột `Tasks.LaborCost` (thuộc T1 — nếu T1 chưa thêm, ticket này thêm cột + migration theo mẫu `EnsureColumn` đã có, ghi rõ trong code).
3. Thêm ô nhập S5 sau "Người thực hiện" (số nguyên VNĐ, mặc định 0, validate ≥ 0) + lưu qua `TaskService`.
4. Thêm dòng hiển thị S3 dưới % tiến độ ("Chi phí nhân công: {X} đ", 13px TextSub).
5. Thêm tổng chi phí nhân công dự án vào dải tiền S4.
6. Thêm hàm tổng `LaborCost` theo dự án cho T11 dùng (không tính P&L ở đây).
7. Quyền: Thợ chỉ xem (S5 ô mờ, S3 chỉ hiện số); Quản lý/Admin + Giám sát sửa được.
8. Viết test xUnit đỏ trước, code cho xanh; build/format đạt sau mỗi lát.

## Checklist

- [ ] `Tasks.LaborCost` (VNĐ số nguyên, mặc định 0) — qua T1 hoặc thêm tại ticket này nếu T1 chưa có
- [ ] S5: ô "Chi phí nhân công" sau "Người thực hiện" + validate số nguyên ≥ 0
- [ ] S3: dòng "Chi phí nhân công: {X} đ" (13px TextSub) dưới % tiến độ
- [ ] S4: tổng chi phí nhân công của dự án trong dải tiền
- [ ] Hàm tổng LaborCost theo dự án cho T11
- [ ] Quyền: Quản lý/Admin + Giám sát sửa; Thợ chỉ xem
- [ ] Test xUnit mới (mặc định 0 + cập nhật + tổng theo dự án) đỏ → xanh
- [ ] Build 0/0 + format đạt

## Notes (ghi chú)

- Không làm: giờ công/đơn giá giờ (đã quyết là không có), P&L S17 (T11), chấm công.
- Chi phí nhân công là 1 thành phần giá vốn P&L (§C-S17: Giá vốn = Vật tư từ phiếu xuất Hoàn thành + Nhân công tổng LaborCost theo việc) — T11 đọc tổng từ hàm của ticket này, không tự cộng `LaborCost` ở tầng view.
- **Quyết Giám đốc 13:45 09/12/2026 (duyệt bản chẻ việc 103): Q14 — Code đối chiếu vị trí "dải tiền" S4 trên đĩa lúc làm**, giữ đúng vị trí hiện có, không tự thêm khối mới; nếu dải tiền không tồn tại như spec mô tả thì báo Giám đốc trước khi làm.

## Kiểm chứng code trước khi viết (09/12/2026, trên đĩa — Code không cần kiểm lại)

- **`WorkTask` chưa có `LaborCost`: ĐÚNG.** `src/TaskTrackerPro.Core/Models.cs:152` — class `WorkTask` có Id/Code/Title/Description/ProjectId/Stage/AssignerId/AssigneeId/.../ChecklistTotal/ChecklistDone/PhotoCount/HasMaterialShortage, không có trường chi phí nào. Grep `LaborCost` toàn `src/` không có hit.
- **`TaskService` chưa tính chi phí việc: ĐÚNG.** Grep `Cost|Chi phí` trong `src/TaskTrackerPro.Core/TaskService.cs` không có hit — chưa có hàm tính chi phí nào để tái dùng.
- **S5 form hiện có gì: ĐÃ KIỂM.** `src/TaskTrackerPro.Wpf/Views/TaskEditView.xaml.cs:42-81` — form gồm Dự án / Vị trí / Tiêu đề / Người làm chính (ComboBox tài khoản, bắt buộc) / Người hỗ trợ / Ưu tiên / Giai đoạn / Mô tả / Checklist mẫu / mẫu việc. Ô "Chi phí nhân công" thêm sau ô "Người làm chính" (chính là ô "Người thực hiện" theo cách gọi của spec).
- **S3 khối đầu việc: ĐÃ KIỂM.** `src/TaskTrackerPro.Wpf/Views/TaskDetailView.xaml.cs:96-97` — khối đầu việc hiện "Checklist — {%} xong" + ProgressBar; dòng chi phí nhân công thêm dưới dòng % tiến độ này.
- **Lưu ý:** ticket T1 của V2.1 đã có trên đĩa (`2026-12-09-v21-t1-migration.md`) và khớp giả định: T1 thêm cột `Tasks.LaborCost` REAL NOT NULL DEFAULT 0. Vị trí chính xác của "dải tiền" trên S4 chưa kiểm chứng trên đĩa (spec §C-S3/S5 ghi "S4 hiện tổng chi phí nhân công của dự án trong dải tiền") — Code đối chiếu màn S4 lúc làm, giữ đúng vị trí dải tiền hiện có, không tự thêm khối mới.
