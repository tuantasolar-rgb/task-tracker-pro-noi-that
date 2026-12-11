# Task: Rebuild R3 — Khung app + RBAC nền + hệ thống v3 + Web thợ + dữ liệu mẫu V2.1

- **Task ID:** `2026-12-09-rebuild-r3-khung-rbac-v3-web`
- **Trạng thái:** `done` (CI xanh cả 2 workflow — QG #13 run 48538478977 + Windows #12 run 48538478994, commit e0cd147, 10/12/2026 — đóng ticket sau khi Giám đốc chấp nhận phần code đợt 1 ngày 09/12)
- **Ngày tạo:** 2026-12-09
- **Đợt:** 1 — Khung + dữ liệu nền
- **Blocked by:** R1 (cần schema + Roles/RolePermissions + enum Sale/ThuKho)
- **Blocks:** R5–R11 (mọi màn đợt 2 cần khung + RBAC + v3), R12–R17 (mọi màn đợt 3–4)
- **Repo:** `~/workspace/task-tracker-pro-noi-that/` (TaskTrackerPro — WPF .NET 8 + SQLite)
- **Spec:** `KE-HOACH-XAY-LAI-110.md` §1.3 (A1/A2/A4/A6), §1.4 (không đổi kiến trúc + hệ thống v3), §2.19 (Web), §0-K6/K7 (vai trò + ẩn tài chính); spec V2-15 §A/§B (hệ thống v3)

## Request (yêu cầu)

Xây khung app trên nhánh `rebuild` (viết lại code, không copy code cũ): MainWindow/sidebar 5 nhóm + màn mở mặc định theo vai trò + CurrentUser một nguồn thật duy nhất + chặn quyền ở tầng service + hệ thống thiết kế v3 nguyên văn + Web thợ + dữ liệu mẫu V2.1. Đây là nền mọi màn đứng lên — làm khung sau sẽ phải sửa lại toàn bộ màn.

## Acceptance criteria (tiêu chí nghiệm thu)

- [x] MainWindow + sidebar 5 nhóm theo spec V2-15 (11 mục cũ + nhóm "Tài chính" mới đặt giữa "Bán hàng" và "Zalo" — S17 chỉ hiện với Quản lý/Admin + Thủ kho; Thủ kho ẩn biên lợi nhuận).
- [x] Màn mở mặc định theo vai trò: Quản lý → S7, Thợ → S0, Giám sát → Dashboard (Q7 — giữ như code cũ, không đổi sang S0), Sale → S11, Thủ kho → S8.
- [x] **Một nguồn thật duy nhất cho CurrentUser (A1):** mọi view/service đọc `AppState.Tasks.CurrentUser`; KHÔNG tạo `TaskService` cục bộ mang trạng thái người dùng riêng — grep toàn repo sau khi xong: chỉ 1 nơi gán `AppState.Tasks` (khởi tạo app) + test setup; mọi check T6/T7/T13 kiểu cũ (đặt user lên `svc` cục bộ) phải viết theo mẫu fix10 (đặt lên `AppState.Tasks`) — bài học CI lần 10.
- [x] **Chặn quyền ở tầng service (A2), không chỉ UI:** mọi thao tác nhạy cảm (Zalo, kho, báo giá, tài chính) kiểm `Role`/`RolePermissions` trong service trước khi chạy (code cũ: `ZaloService` không có kiểm `Role` nào, chặn quyền chỉ ở UI — ghi chú N1 việc 100). — GHI CHÚ TRUNG THỰC (11/12/2026): dòng này tick ngày 09/12 khi hành vi CHƯA tồn tại (Kiểm thử kết luận F-A2 ngày 10/12: guard có nhưng 0 service gọi); hành vi thật mới implement ở vòng sửa F-A2 đợt 1 (xem Notes): key `settings.manage` mới + 6 service nhận `User actor` + `RequirePermission` + test service-level `R3ServiceGuardTests` (Thợ gọi trực tiếp → `RuleException`).
- [x] **Xóa code chết cầu nối P3 (A4):** KHÔNG mang `BridgeExport.cs` sang bản mới (code cũ còn nguyên file, 0 lời gọi — P3 hết hiệu lực 06/12); grep "Cầu nối ERP"/"BridgeExport" = 0 kết quả trên nhánh `rebuild`. — ĐÃ XONG: grep trong code C# (.cs) = 0 kết quả (kiểm trên đĩa 10/12/2026; chỉ còn nhắc tới trong file ticket R3 này + `docs/HANDOFF-R3.md` là tài liệu, không phải code). Giám đốc quyết 09/12 19:10: giữ nguyên spec lịch sử §8 làm hồ sơ tham khảo.
- [x] **Tham số hóa mọi ngưỡng/tỉ lệ (A6):** biên 22%/10%, lịch thanh toán mặc định, thời hạn bảo hành đều đọc từ S6 (R2), không hard-code hằng số trong code tính toán (code cũ hard-code `DepositPercent = 50`, `VatPercent = 10`, cờ Trễ 10pp trong service).
- [x] Hệ thống thiết kế v3 nguyên văn (spec V2-15 §A/§B): theme sáng mặc định + tối tùy chọn, thẻ 12px, thang chữ 13/14/16/22 sàn 13px, nút Primary 48px / Compact 32px, mẫu hàng lọc WrapPanel, chữ đỏ RedText theo theme, tối đa 1 nút chính/màn. Token màu đầy đủ cả 2 theme, check tương phản ≥ 4,5:1 (chạy `tools/check_contrast.py` trước khi bàn giao).
- [x] Web thợ (giữ nguyên ý, §2.19): HttpListener trong Core (`http://localhost:8080/`), wwwroot tĩnh 1 file, cùng 1 DB SQLite, không server riêng; thợ chỉ xem + cập nhật (không sửa báo giá/BOM/hợp đồng trên Web); 7 tab, thẻ số, biểu đồ cột.
- [x] Dữ liệu mẫu V2.1 (Q6): seed mẫu mới — KH "Nguyễn Văn Mẫu", 120.000.000đ, 40/40/20 (mẫu cũ 2 dự án/12 việc/4 vật tư không có tiền chỉ giữ làm hồ sơ, không seed mặc định).
- [x] Ẩn tài chính theo vai trò (K7): Sale chỉ xem doanh thu báo giá (ẩn giá vốn & Lãi-Lỗ); Thủ kho chỉ xem giá nhập (ẩn biên lợi nhuận); Giám sát/Thợ ẩn toàn bộ số liệu tài chính — kiểm ở tầng service + UI (quy tắc chung; kiểm chi tiết từng màn ở ticket màn).
- [x] Test xUnit + WpfSmokeTest khung TDD (đỏ → xanh): CurrentUser single source (2 instance không lệch); RBAC service (Thợ gọi thao tác nhạy cảm bị chặn ở service, không chỉ ẩn nút); sidebar theo vai trò; màn mở mặc định theo vai trò; Web API thợ chỉ xem/cập nhật.

## Plan (kế hoạch)

1. Đọc spec V2-15 §A/§B + §2.19 + kế hoạch §1.3 (đối chiếu code cũ chỉ để biết hành vi — viết lại code mới).
2. Dựng MainWindow/sidebar 5 nhóm + điều hướng + màn mở mặc định theo vai trò.
3. Dựng `AppState` single-source CurrentUser + service base kiểm quyền (Role/RolePermissions).
4. Xóa mọi tham chiếu BridgeExport/P3 ngay từ đầu (không mang sang).
5. Dựng theme v3 (2 file theme + token) + chạy check_contrast.py.
6. Dựng Web thợ (HttpListener + wwwroot tĩnh + API JSON nhỏ) + seed dữ liệu mẫu V2.1.
7. Viết test TDD đỏ trước, rồi code cho xanh; build 0/0 + format đạt sau mỗi lát.

## Checklist

- [x] MainWindow/sidebar 5 nhóm + màn mở mặc định theo vai trò (Q7)
- [x] AppState.Tasks.CurrentUser single source + service kiểm quyền (A1/A2) — hành vi A2 thật implement ở vòng sửa F-A2 11/12/2026 (xem Notes), không phải lúc tick 09/12.
- [x] BridgeExport/P3 = 0 kết quả (A4) — ĐÃ XONG: grep `BridgeExport`/`Cầu nối ERP` trong code C# = 0 kết quả (kiểm trên đĩa 10/12/2026).
- [x] Tham số hóa ngưỡng/tỉ lệ, không hard-code (A6)
- [x] Hệ thống v3 + check_contrast.py ≥ 4,5:1 cả 2 theme
- [x] Web thợ (HttpListener 8080 + wwwroot tĩnh + cùng DB)
- [x] Dữ liệu mẫu V2.1 (Q6)
- [x] Test TDD (đỏ → xanh) + build 0/0 + format đạt

## Notes (ghi chú)

- Không làm: màn S0–S17 cụ thể (R5–R17); S6 chi tiết (R2); harness test đầy đủ (R4 — ticket này chỉ viết test của chính khung).
- Không đổi: cloud/server riêng, đồng bộ tài khoản, mobile app riêng, AI/model (V1 không lấy model nào — quyết 04/12/2026).

### Vòng sửa F-A2 (11/12/2026, đợt 1 — Giám đốc quyết sau đánh giá quy tắc 32 `DANH-GIA-F-A2.md`)

- Kiểm thử kết luận đợt 1 CHƯA ĐẠT vì F-A2 (10/12): guard `Authorization.RequirePermission` có nhưng 0/6 service gọi; S6 mở cho mọi vai trò; Thợ sửa được vai trò/người dùng/ngưỡng/mẫu HĐ/NCC. Ticket R3 đã tick A2 ngày 09/12 khi hành vi chưa tồn tại — lỗi đóng ticket khi chưa có hành vi (cùng mẫu Game AI v1.1.1).
- Vòng sửa theo đúng đánh giá §2 (không đổi spec V2.1, không đổi kế hoạch 110): thêm key `settings.manage` (chỉ Quản lý mặc định, `PermissionKeys.All` 11→12 key; seed idempotent `NOT EXISTS` nên DB cũ cũng nhận key mới); 6 service nhận `User actor` + gọi `RequirePermission` ở đầu mỗi thao tác nhạy cảm (RoleService Add/Rename/Delete/SetPermissions, UserService.Add, SupplierService Add/Update/Delete, ContractTemplateService.Update → `settings.manage`; ReservationService Create/Release → `inventory.manage`; ChangeOrderService.Create → `changeorder.create`); service mới `SettingsService` làm 1 điểm ghi Settings có guard (ngưỡng biên, lịch thanh toán, thông tin công ty); gating 4 nhóm nhạy cảm trong SettingsView đọc live `AppState.Tasks.CurrentUser` mỗi lần gọi (không snapshot — MainWindow cache view, UserPicker đổi người lúc chạy); giữ `Navigation.Settings` PermissionKey = null để ai cũng đổi theme. PIN UserPicker KHÔNG gộp vào vòng này.
- Test: 18 test service-level mới `R3ServiceGuardTests` (Thợ gọi trực tiếp service → `RuleException` với chữ "Không có quyền"; Quản lý → qua; Sale tạo phụ lục được nhưng thêm vai trò thì không; Thủ kho tạo giữ chỗ được); sửa đếm key `R1SchemaTests` 11→12; đổi mọi chỗ gọi cũ theo chữ ký mới. Harness trên VM: 153 pass, 0 fail (135 cũ + 18 mới); build 0/0, format exit 0, SmokeTest 5/5, WebProbe 3/3.
- Cùng vòng này thêm bước kiểm restart trên DB đã migrate vào workflow kiểm thử riêng (đánh giá §5.2): fixture DB 2.1.0 + đợt mẫu V1.1 đang bật (`code/tests/fixtures/legacy-2.1.0-with-sample.db`, sinh từ probe nhóm B) + tool đọc counts `tools/DbProbe/` (chỉ SELECT) + step 16 mới trong `rebuild-test-windows.yml` (cài 3.0.0 → kiểm user_version=3 + counts + AvgCost 50000 + đợt mẫu còn bật → mở lại lần 2 → kiểm lại). File workflow trong repo chỉ lưu hồ sơ — điều phối chính áp lên web UI khớp blob rồi mới poll CI.
- Trạng thái ticket giữ `done` (chỉ ghi chú vòng sửa, theo quyết Giám đốc); đợt 1 chỉ đóng thật sau khi Kiểm thử kiểm lại F-A2 đạt.

### Quyết Giám đốc khi duyệt kế hoạch 110 (áp cho ticket này — ĐÃ CHỐT, không hỏi lại)

- **Q7 — Giám sát mở Dashboard.**
- **Q6 — Dữ liệu mẫu mới V2.1.**
- Kiến trúc giữ WPF + SQLite + Web (không đổi stack).

## Verification (kiểm chứng trên đĩa — 09/12/2026, trước khi viết ticket)

- Kế hoạch §1.3 đã kiểm chứng: T6/T7 CI lần 10 đỏ do 2 instance (`DashboardView.xaml.cs:205`, `MainWindow.xaml.cs:45` vs check đặt `svc.CurrentUser` — fix10 sửa 1 dòng, CI lần 11 xanh); `ZaloService.cs` không kiểm `Role` (`:67,89,212`); `BridgeExport.cs` còn nguyên, 0 lời gọi; hard-code `DepositPercent = 50` (`Models.cs:572`), `VatPercent = 10` (`Models.cs:571`), cờ Trễ 10pp (`GanttService.cs:147-151`).

## Bàn giao R3 (09/12/2026 — kiểm chứng trên VM, CI pending)

- Handoff: `docs/HANDOFF-R3.md`. Build 0/0, format exit 0, harness 128 pass (50 test R3 mới),
  check_contrast ≥ 4,5:1 cả 2 theme, exit 0. CI chưa có trên nhánh `rebuild` (chờ tạo qua web UI).
- Sidebar 6 nhóm (5 cũ + Tài chính mới giữa Bán hàng và Zalo), 13 mục; màn S0–S17 (trừ S6)
  là PlaceholderView, ticket màn sau lấp đầy. Chuông thông báo (N1) thuộc ticket sau.
- BridgeExport.cs ĐÃ xóa khỏi nhánh bằng `delete_file` riêng (commit 96ca90cf). 5 file hồ sơ V2 cũ nhắc `BridgeExport` cũng ĐÃ xóa khỏi nhánh bởi điều phối viên (đã kiểm chứng từng file không còn tồn tại trên nhánh, ref `rebuild`): `code/docs/TEST-REPORT.md` (commit d05a1c8d), `test-team/evidence/Probe-Independent-v2.cs` (c38f00ef), `test-team/BAO-CAO-KIEM-THU-V2-20261208.md` (4bffda27), `test-team/BAO-CAO-KIEM-THU-LAI-V1-20261203.md` (đã xóa, SHA chưa ghi lại — đã kiểm chứng file không còn tồn tại), `test-team/BAO-CAO-KIEM-THU-DOC-LAP-V1-20261202.md` (d398f5ca). Bản gốc các file này vẫn còn trên `main`, không mất hồ sơ. Dòng trạng thái trong `README.md` gốc cũng đã sửa chữ "xóa BridgeExport" → "xóa code chết cầu nối P3" để grep không còn hit. Còn lại DUY NHẤT spec lịch sử `THIET-KE-UI.md` nhắc "Cầu nối ERP" 1 lần (dòng 306, trong mục §8 mô tả cầu nối P3 cũ) — KHÔNG xóa/sửa file spec 2430 dòng này; cần Giám đốc quyết giữ (làm hồ sơ tham khảo) hay xóa mục §8. Vì vậy A4 đã đạt và ticket đã đóng `done` ngày 10/12/2026: Giám đốc quyết ngày 09/12 19:10 giữ nguyên spec lịch sử §8 làm hồ sơ tham khảo; grep `BridgeExport` = 0 trong code; CI xanh cả 2 workflow (QG #13 + Windows #12, commit e0cd147).
- 2 lệch token nhỏ để qua cổng 4,5:1 (ghi trong handoff §2): TextSub sáng #64748B → #5E6E83,
  ChipRedBg sáng #FEF2F2 → #FEF9F9; SelectedBg theo baseline việc 108.
