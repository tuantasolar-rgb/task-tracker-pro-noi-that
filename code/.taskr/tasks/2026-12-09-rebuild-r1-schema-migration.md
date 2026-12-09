# Task: Rebuild R1 — Schema mới + migration DB cũ 1 lần (§3 kế hoạch)

- **Task ID:** `2026-12-09-rebuild-r1-schema-migration`
- **Trạng thái:** `done`
- **Ngày tạo:** 2026-12-09
- **Đợt:** 1 — Khung + dữ liệu nền
- **Blocked by:** R0 (cần nhánh `rebuild` + solution mới)
- **Blocks:** R2 (S6 cần bảng Suppliers/ContractTemplates + Roles), R3 (khung + RBAC cần Roles/schema), R5–R17 (mọi màn cần schema)
- **Repo:** `~/workspace/task-tracker-pro-noi-that/` (TaskTrackerPro — WPF .NET 8 + SQLite)
- **Spec:** `KE-HOACH-XAY-LAI-110.md` §3 (mô hình dữ liệu), §1.3-A3 (schema mới + migration 1 lần), §3.4 (migration dữ liệu cũ), §7-Q9 (migrate DB cũ, phiên bản 3.0.0); spec V2.1 §D1–§D4; ticket V2.1 T1 đã duyệt (việc 103, 14 quyết) làm mẫu thứ tự

## Request (yêu cầu)

Tạo nền dữ liệu cho toàn bộ vòng xây lại TRÊN NHÁNH `rebuild`: schema mới từ đầu (đủ bảng/cột ngay, có versioning — bỏ chuỗi ALTER TABLE lẻ tẻ của code cũ) + 5 bảng liên quan + cột mới + vai trò Sale/Thủ kho + migration 1 lần từ DB cũ (người dùng 2.1.0 không mất dữ liệu). Không làm UI trong ticket này — chỉ schema + service CRUD tối thiểu cho các ticket sau. Không đổi logic trừ/cộng tồn, không đổi công thức tính tiền — các ticket màn sau mới dùng các cột/bảng này. Áp dụng skill `migration_release_gate` cho migration này.

## Acceptance criteria (tiêu chí nghiệm thu)

- [x] Schema mới tạo đủ bảng/cột ngay trong `CreateSchema()` (không ALTER TABLE lẻ tẻ sau đó): bảng `Reservations`, `ChangeOrders`, `Suppliers`, `ContractTemplates` (MỚI) + `PaymentInstallments` mở rộng (thêm `Percent`, `Milestone`, `QuoteId`; giữ tên cột `[Order]`/`PaidAtUtc`, giữ `Amount` — quyết việc 103 (4)).
- [x] Cột mới: `Materials.AvgCost` (REAL, mặc định 0); `StockSlips.Status` (Lưu tạm/Hoàn thành/Đã hủy) + `UnitCost` (snapshot, nullable) + `UnitPrice` bắt buộc khi Type = Nhập (validation ở ticket màn, không chặn dữ liệu cũ — phiếu nhập cũ không đơn giá giữ null); `QuoteItems.VatRate` (mặc định 10) + `MaterialId?`; `Tasks.LaborCost` (mặc định 0); `Users.RoleId` + bảng `Roles`/`RolePermissions`.
- [x] Enum `Role` thêm `Sale`, `ThuKho` + bảng `Roles` seed 5 vai trò built-in + `RolePermissions` seed quyền mặc định theo spec V2.1 §B2 (Sale: lập báo giá/chốt hợp đồng/tạo phụ lục/quản lý nhóm Zalo; Thủ kho: quản lý kho/xem giá nhập/xem gợi ý PO; Quản lý: tất cả; Giám sát: quản lý kho, không xem tài chính/giá vốn/biên; Thợ: không key nào) — key quyền: `quote.view`, `quote.create`, `contract.create`, `changeorder.create`, `changeorder.approve`, `bom.view`, `finance.view`, `inventory.cost.view`, `inventory.manage`, `margin.view`, `zalo.manage`.
- [x] Schema versioning: `PRAGMA user_version` ghi phiên bản schema mới (code cũ = 0, không có versioning — kế hoạch §1.3-A3); migration chạy idempotent (chạy 2 lần không lỗi/không trùng).
- [x] Migration dữ liệu cũ 1 lần (theo §3.4, quy tắc V2.1 §D đã duyệt): phiếu cũ → Hoàn thành; báo giá/hợp đồng cũ → 2 đợt 50/50 (hợp đồng cũ backfill Percent = Amount/TotalValue, Milestone đợt 1 "Tạm ứng"/đợt cuối "Nghiệm thu"; báo giá cũ chưa có hợp đồng → 2 đợt theo DepositPercent thực, DueDate QuoteDate / QuoteDate + 30 ngày — quyết việc 103 (7)); dòng báo giá cũ → VatRate = 10; mẫu nhắc cũ → 5 mẫu mới, giữ mẫu người dùng đã sửa/tự thêm; `ChecklistItem.Weight` đã có (không migration thêm).
- [x] Backfill `AvgCost`: CÓ, từ phiếu nhập cũ có UnitPrice theo công thức §D4, theo SlipDate tăng dần; phiếu không đơn giá bỏ qua (quyết việc 103 (5)).
- [x] Backfill giữ chỗ: CÓ, cho báo giá Duyet chưa có hợp đồng, theo BOM `AggregateRequired` (quyết việc 103 (13)).
- [x] Seed mẫu hợp đồng chuẩn: hằng `ContractTemplateDefaults.Standard` — seed TOÀN VĂN Phần 1 của `MAU-HOP-DONG-CHUAN-V2-1.md` (168 dòng, việc 105, Giám đốc duyệt 13:50), placeholder theo Phần 2, Điều 7 giữ dạng khung; KHÔNG giữ câu "đặt cọc 50%" — mẫu giữ lịch 40/40/20 (quyết việc 103 (6) + việc 105).
- [x] Mã phụ lục `PL-000001`: DÃY TOÀN CỤC (quyết việc 103 (3)), không khởi động lại theo từng hợp đồng.
- [x] Service CRUD tối thiểu (Core, không UI): `SupplierService` (List/Add/Update/Delete — Delete chặn khi còn phiếu tham chiếu) + `ContractTemplateService` (List/GetDefault/Update) + `ReservationService` (Create/ListBySource/ReleaseBySource — chỉ CRUD, vòng đời giữ chỗ §D3 ở ticket màn) + `ChangeOrderService` (Create/ListByContract — chỉ CRUD, duyệt/từ chối ở R16). Không timer, không logic trừ tồn trong ticket này.
- [x] Test xUnit mới TDD (đỏ → xanh): schema 5 bảng + cột mới (mặc định đúng) + migration chạy 2 lần + backfill Percent/Milestone/AvgCost/giữ chỗ + phiếu cũ → Hoàn thành + Roles/RolePermissions seed + service CRUD tối thiểu. Test cũ chỉ làm tài liệu tham khảo (Q8) — test mới viết từ spec mới, đếm lại trên đĩa khi bàn giao.

## Plan (kế hoạch)

1. Đọc `AppDb.cs` trên main 2.1.0 (mẫu CREATE TABLE + seed idempotent) — chỉ để đối chiếu, KHÔNG copy code cũ sang (viết lại schema mới trên nhánh `rebuild`).
2. Viết schema mới đủ bảng/cột ngay + `PRAGMA user_version`; viết migration 1 lần từ DB cũ (§3.4) trong 1 transaction.
3. Thêm enum/model mới + `Roles`/`RolePermissions` + `ContractTemplateDefaults.Standard` (toàn văn Phần 1).
4. Backfill AvgCost + giữ chỗ theo đúng công thức/quyết đã chốt.
5. Viết test xUnit đỏ trước, rồi code cho xanh; build 0/0 + format đạt sau mỗi lát; kiểm migration bằng skill `migration_release_gate` (app khởi động sạch trên DB đã migrate).

## Checklist

- [x] Schema mới: 4 bảng mới + PaymentInstallments mở rộng + cột mới + Roles/RolePermissions + user_version
- [x] Migration 1 lần từ DB cũ (§3.4) + backfill AvgCost + backfill giữ chỗ
- [x] ContractTemplateDefaults.Standard (toàn văn Phần 1, Điều 7 khung, lịch 40/40/20)
- [x] Service CRUD tối thiểu (Supplier/ContractTemplate/Reservation/ChangeOrder)
- [x] Test xUnit mới TDD (đỏ → xanh) + migration_release_gate PASS
- [x] Build 0/0 + format đạt

## Notes (ghi chú)

- Không làm: UI (mọi màn), logic trừ/cộng tồn theo Status (R9/R10), vòng đời giữ chỗ §D3 (R12/R13/R16), công thức P&L (R17), gợi ý PO (R10).
- Khác ticket V2.1 T1 ở 2 điểm: (a) schema mới từ đầu trên nhánh `rebuild` (không dựng lại bảng PaymentInstallments từ code cũ — viết mới luôn với đủ cột); (b) có versioning `PRAGMA user_version` + migration 1 lần thay cho chuỗi ALTER TABLE lẻ tẻ. Nội dung bảng/cột/migration/backfill giữ nguyên theo 14 quyết việc 103 đã chốt.
- `StockSlips.Status` mặc định khi tạo mới ở ticket này là Hoàn thành (giữ hành vi cũ cho migration); R9 đổi mặc định tạo mới thành Lưu tạm + quy tắc chỉ trừ tồn khi Hoàn thành.
- Đếm check/test trên đĩa khi bàn giao, không ghi từ trạng thái mong đợi (bài học việc 98).

### Quyết Giám đốc khi duyệt kế hoạch 110 (áp cho ticket này — ĐÃ CHỐT, không hỏi lại)

- **Q9 — Migrate DB cũ theo §3.4, số phiên bản 3.0.0.** Các quyết việc 103 (3)(4)(5)(6)(7)(13) giữ nguyên hiệu lực cho nội dung migration/backfill/seed.

## Verification (kiểm chứng trên đĩa — 09/12/2026, trước khi viết ticket)

- Kế hoạch §3.1/§3.2 đã kiểm chứng từng bảng/cột chưa có trên đĩa (Reservations/ChangeOrders/Suppliers/ContractTemplates = 0 kết quả; PaymentInstallments đã có dạng V2 `Models.cs:675-686` chỉ Amount/DueDate/Status; `AppDb.cs` 4 lệnh ALTER TABLE rải rác `:274,285,305,315`, `PRAGMA user_version` = 0).
- `MAU-HOP-DONG-CHUAN-V2-1.md` 168 dòng, Giám đốc duyệt 13:50 (việc 105).


## Kiểm chứng khi bàn giao (09/12/2026, việc 112, ticket R1 — Giám đốc/điều phối viên đọc)

- **Trạng thái:** done — mọi acceptance đã kiểm chứng xong trên VM (build 0/0, format exit 0,
  harness 34/34 pass: 1 test R0 + 33 test R1 mới = 15 schema + 10 migration + 8 service).
  Chi tiết đầy đủ: `~/workspace/task-tracker-pro-rebuild/docs/HANDOFF-R1.md`.
- **migration_release_gate (chạy độc lập với xUnit, DB 2.1.0 dựng bằng sqlite3 CLI từ schema
  main nguyên văn):** migration lần 1 đúng số (số dòng + tổng tiền bảng người dùng giữ nguyên);
  lần 2 dump giống hệt lần 1 (idempotent); khởi động lại trên DB đã migrate OK; restore bản
  copy của DB đã migrate → mở OK, dump giống hệt; preflight chỉ đếm dữ liệu người dùng
  (loại seed Roles/RolePermissions/ContractTemplates/mẫu nhắc). Regenerate sample data chưa
  kiểm đủ — bản rebuild chưa có bộ sinh dữ liệu mẫu (code sinh mẫu thuộc ticket sau);
  tương đương đã kiểm: chạy lại migration/seed không tạo dòng trùng, mã PL chưa có gì để đụng.
- **CI chờ:** workflow quality-gate + rebuild-test-windows trên nhánh `rebuild` vẫn chờ tạo
  qua web UI (theo dõi chung từ R0) — `dotnet test` thật + Windows smoke test chỉ chạy được
  khi workflow có. Không dùng CI để chặn ticket này (task R1 quy định kiểm chứng VM bằng harness).
- **Lệch so với chữ ticket (đã ghi trong HANDOFF-R1.md §4):**
  1. `ChecklistItem.Weight` — ticket + kế hoạch §3.4 ghi "đã có" là SAI với DB 2.1.0
     (kiểm chứng trên main: không có cột này; chỉ thêm ở V2-15). Migration R1 thêm cột có guard.
  2. Chữ "40/40/20" không nằm trong Phần 1 mẫu HĐ — seed toàn văn Phần 1 (91 dòng) nguyên văn,
     chỉ ghi "mặc định 3 đợt" + placeholder `{Lịch thanh toán}`; không có câu "đặt cọc 50%".
  3. Amount 2 đợt báo giá chưa có HĐ tính từ tổng báo giá theo công thức V2 (không để 0).
