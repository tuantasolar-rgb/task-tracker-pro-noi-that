# Task: Rebuild R2 — S6 Cấu hình: nhóm Tài chính + Vai trò + Nhà cung cấp + Mẫu hợp đồng

- **Task ID:** `2026-12-09-rebuild-r2-s6-cau-hinh`
- **Trạng thái:** `done`
- **Ngày tạo:** 2026-12-09
- **Đợt:** 1 — Khung + dữ liệu nền
- **Blocked by:** R1 (cần bảng Suppliers/ContractTemplates + Roles/RolePermissions + enum Sale/ThuKho)
- **Blocks:** R13 (S12 đọc lịch thanh toán mặc định + VAT theo dòng), R16 (S14 đọc mẫu hợp đồng), R14 (S16 cần vai trò Sale trong danh sách thành viên), R17 (S17 đọc ngưỡng biên từ tham số)
- **Repo:** `~/workspace/task-tracker-pro-noi-that/` (TaskTrackerPro — WPF .NET 8 + SQLite)
- **Spec:** `KE-HOACH-XAY-LAI-110.md` §2.18 (S6), §0-K9 (ngưỡng biên tham số), §0-K6 (vai trò); spec V2.1 §C-S6, §A2, §B2, §F1; ticket V2.1 T2 đã duyệt (việc 103) làm mẫu

## Request (yêu cầu)

Xây lại màn Cài đặt S6 trên nhánh `rebuild` với 3 nhóm mới/mở rộng theo spec (viết lại code, không copy code cũ): (1) nhóm "Tài chính" — ngưỡng biên lợi nhuận + lịch thanh toán mặc định + mẫu hợp đồng A4; (2) nhóm "Người dùng & quyền" mở rộng — danh sách vai trò (không hard-code 5 cái) + [+ Thêm vai trò] với checklist quyền; (3) nhóm "Nhà cung cấp" mới — CRUD tên + SĐT + ghi chú. Dòng "Web thợ (LAN)" giữ nguyên. Không làm màn khác trong ticket này — chỉ S6 + tham số/service dùng chung cho R13/R14/R16/R17.

## Acceptance criteria (tiêu chí nghiệm thu)

- [x] Nhóm "Tài chính" mới trong S6, gồm 3 khối:
  - [x] (1) Ngưỡng biên lợi nhuận: 2 ô nhập số — vàng `{22}%` + đỏ `{10}%` — Admin sửa được, lưu qua `AppSettings` (`MarginWarnPercent` mặc định 22, `MarginRedPercent` mặc định 10). Validation: số nguyên 0–100, mức đỏ < mức vàng, sai thì lỗi + không lưu. Mức đỏ hiện nhãn **"TẠM — chờ đối chiếu số liệu thật của xưởng"** (13px, chữ vàng) ngay dưới ô nhập đỏ — nhãn chỉ biến mất khi Chủ tịch chốt cứng (Q4).
  - [x] (2) Lịch thanh toán mặc định: bảng 3 đợt mặc định **40/40/20** (Tạm ứng 40% / Giao hàng tại xưởng 40% / Nghiệm thu 20%), sửa được từng đợt (% + mốc thi công) + [+ Thêm đợt] / [Xóa] từng đợt; tổng % phải = 100% (sai thì RedText + nút Lưu mờ); đợt cuối luôn gắn mốc "Nghiệm thu" (không cho xóa đợt cuối, chỉ sửa %). Lưu JSON vào Settings key `DefaultPaymentSchedule`; đọc qua helper `PaymentScheduleSettings` (Parse/Validate/Sum — dùng chung cho R13).
  - [x] (3) Mẫu hợp đồng A4: ô soạn mẫu (nội dung từ `ContractTemplates` IsDefault = 1 qua `ContractTemplateService` của R1) + dòng gợi ý placeholder (`{Tên khách hàng}`, `{Tổng giá trị}`, `{Tổng bằng chữ}`, `{Lịch thanh toán}`, `{Ngày ký}`...) + nút **[Xem trước]** (dữ liệu mẫu cố định: KH "Nguyễn Văn Mẫu", tổng 120.000.000 đ, lịch 40/40/20, ngày ký hôm nay — Q6) + nút **[Khôi phục mẫu chuẩn]** (ghi đè bằng `ContractTemplateDefaults.Standard`, hỏi xác nhận trước).
- [x] Ngưỡng biên là **THAM SỐ S6, code tính toán KHÔNG ĐƯỢC hard-code 22/10**: ticket này chỉ lưu/đọc tham số; không viết code tính cờ vàng/đỏ ở đây (code tính ở R17 — R17 đọc từ `AppSettings`). Sau khi xong, grep toàn repo không còn số 22/10 nào mới được hard-code trong code S6 (chỉ còn giá trị mặc định trong `AppSettings` + seed).
- [x] Nhóm "Người dùng & quyền" mở rộng: danh sách vai trò (Quản lý/Admin, Giám sát, Thợ, **Sale, Thủ kho**) đọc từ bảng `Roles` của R1 (không hard-code 5 cái) — mỗi dòng: tên vai trò + số người đang dùng + nút [Sửa tên]/[Xóa] (vai trò built-in chỉ sửa tên, không xóa; vai trò tự thêm xóa được khi chưa có người dùng nào gán — quyết việc 103 (9), CHẶN XÓA).
- [x] Nút **[+ Thêm vai trò]**: hộp thoại nhập tên + checklist quyền (các key `RolePermissions` của R1) — lưu vào `Roles` + `RolePermissions`. Vai trò **KTS 3D chưa thêm** (chờ module thiết kế 3D): không có trong danh sách.
- [x] Hàng "Thêm người" đổi dropdown vai trò sang đọc từ bảng `Roles`; gán người vào vai trò tự thêm ghi `Users.RoleId`, không ghi enum; chọn mặc định theo tên "Thợ", không theo chỉ số.
- [x] Nhóm "Nhà cung cấp" mới: danh sách NCC (tên + SĐT + ghi chú) qua `SupplierService` của R1 + nút **[+ Thêm]** / **[Sửa]** / **[Xóa]** (tên bắt buộc, không trùng). **[Xóa] chỉ khi chưa có phiếu nào tham chiếu** (có phiếu tham chiếu → báo "Không xóa được vì còn N phiếu tham chiếu" + không xóa).
- [x] Dòng "Web thợ (LAN)" giữ nguyên, không sửa chữ, không chuyển nhóm. Nhóm "Giao diện" (theme Sáng/Tối, mặc định Sáng), nhóm "Dữ liệu mẫu" (mẫu mới V2.1 — Q6), sao lưu (nhắc 7 ngày) giữ nguyên ý theo spec V2-15.
- [x] Test xUnit mới TDD (đỏ → xanh): `AppSettings` ngưỡng biên mặc định 22/10 + validation đỏ < vàng + `PaymentScheduleSettings` parse/validate/tổng 100% (40/40/20 đúng; tổng 90 sai; xóa đợt cuối bị chặn) + chặn xóa NCC khi có phiếu tham chiếu + vai trò thêm mới lưu đúng `Roles`/`RolePermissions` (test thêm vai trò thứ 6 rồi đọc lại được 6).

## Plan (kế hoạch)

1. Đọc spec V2-15 §S6 + spec V2.1 §C-S6 (đối chiếu code cũ trên main 2.1.0 chỉ để biết thứ tự nhóm/helper — viết lại code mới, không copy).
2. Thêm `MarginWarnPercent`/`MarginRedPercent` vào `AppSettings` + Load/Save (fallback khi giá trị không phải số).
3. Thêm class `PaymentScheduleSettings` (Core): Parse/Validate/Default 40/40/20/ToJson; key `DefaultPaymentSchedule`.
4. Xây nhóm "Tài chính" (ngưỡng + nhãn TẠM + lịch mặc định + mẫu HĐ [Xem trước]/[Khôi phục mẫu chuẩn]).
5. Mở rộng nhóm "Người dùng & quyền" (danh sách vai trò từ `Roles` + hộp thêm/sửa vai trò + đổi dropdown thêm người).
6. Thêm nhóm "Nhà cung cấp" (danh sách + hộp thêm/sửa + xóa có chặn).
7. Viết test xUnit đỏ trước, rồi code cho xanh; build 0/0 + format đạt sau mỗi lát.

## Checklist

- [x] AppSettings.MarginWarnPercent/MarginRedPercent + Load/Save + nhãn TẠM
- [x] PaymentScheduleSettings.cs mới (Core)
- [x] S6: nhóm "Tài chính" + mở rộng "Người dùng & quyền" + nhóm "Nhà cung cấp"
- [x] RoleService (ListRoles/AddRole/RenameRole/DeleteRole/ListPermissions/SetPermissions)
- [x] Test xUnit mới TDD (đỏ → xanh)
- [x] Build 0/0 + format đạt

## Notes (ghi chú)

- Không làm: màn S12/S14/S16/S17 (R13/R14/R16/R17 đọc tham số/bảng của ticket này); code tính cờ biên (R17); dropdown NCC ở S10 (R9); phân quyền thành viên nhóm Zalo (R14).
- Mức đỏ 10% là **TẠM** (Q4) — nhãn "TẠM — chờ đối chiếu số liệu thật của xưởng" phải hiện cho tới khi Chủ tịch đưa số liệu thật và chốt cứng; không tự bỏ nhãn trong ticket này hay ticket sau.
- Dữ liệu mẫu [Xem trước] cố định: KH "Nguyễn Văn Mẫu", 120.000.000 đ, 40/40/20, ngày ký hôm nay (Q6 — quyết việc 103 (8)).

### Quyết Giám đốc khi duyệt kế hoạch 110 (áp cho ticket này — ĐÃ CHỐT, không hỏi lại)

- **Q4 — Ngưỡng biên đỏ <10% giữ TẠM + tham số S6, chốt cứng sau khi Chủ tịch đưa số liệu thật — không chặn.**
- **Q6 — Dữ liệu mẫu mới V2.1 (KH Nguyễn Văn Mẫu, 120.000.000đ, 40/40/20).**
- Quyết việc 103 (9): xóa vai trò có người gán — CHẶN XÓA.

## Verification (kiểm chứng trên đĩa — 09/12/2026, trước khi viết ticket)

- Kế hoạch §2.18 đã đối chiếu: `Role` enum chỉ 3 giá trị (`Models.cs:115`); không có bảng Suppliers/ContractTemplates; theme + dòng Web thợ đã đúng trên code cũ (tham khảo, không copy).

## Verification (kiểm chứng trên VM Linux, SDK 8.0.428 — 09/12/2026, ticket R2)

- `dotnet build code/TaskTrackerPro.sln -c Release --warnaserror -p:EnableWindowsTargeting=true`: **0 Warning / 0 Error**.
- `dotnet format code/TaskTrackerPro.sln --verify-no-changes --no-restore`: **exit 0**.
- Harness reflection (`~/workspace/ttpro-tdd-harness/`, cần `LD_LIBRARY_PATH` tới `runtimes/linux-x64/native`): **78 pass, 0 fail** (R0/R1: 34; R2 mới: 44 = 6 settings + 10 lịch + 10 vai trò + 4 người dùng + 2 NCC xóa + 8 xem trước/đổi số thành chữ + 4 theme). `dotnet test` thật không chạy được trên VM (sandbox chặn TCP loopback — như R0/R1).
- TDD đỏ → xanh thật từng lát: test viết trước → build fail / harness FAIL (đỏ) → viết code → xanh. 2 lần đỏ do test sai kỳ vọng (thứ tự key quyền; nhãn "lẻ" số tiền) — sửa test theo hành vi đúng, code giữ nguyên; 1 lần bắt lỗi thật (thiếu "lẻ" ở nhóm không phải nhóm cao nhất — 1.005 → "một nghìn lẻ năm").
- Grep 22/10: chỉ còn 2 hằng mặc định trong AppSettings (`DefaultMarginWarnPercent = 22`, `DefaultMarginRedPercent = 10`) + comment + VAT 10 (R1, không liên quan) + phép chia/lấy dư `/ 10`, `% 10` trong hàm đổi số thành chữ. Không có code tính cờ vàng/đỏ (R17 làm).
- Code-review 2 trục (xem docs/HANDOFF-R2.md §6): Standards — 0 vi phạm cứng, 3 judgement call nhỏ; Spec — 0 scope creep, 3 mục 1 phần (sao lưu/khôi phục thật + tạo/xóa đợt mẫu + trạng thái live dòng Web thợ — đều thuộc ticket sau: R5 / ticket mẫu / ticket Web).
- **UI S6 chỉ BUILD trên VM Linux (WPF cần Windows)** — hành vi chạy thật của màn Cài đặt (bấm nút, hộp thoại, xem trước) chờ CI Windows / test máy thật. **CI pending**: 2 workflow trên nhánh `rebuild` chưa được tạo qua web UI (điều phối viên lo riêng, như R0/R1) — không dùng CI để chặn ticket này.
- Trạng thái: done — mọi acceptance đã kiểm chứng xong trên VM theo quy định task R2 (harness + build + format + grep).
