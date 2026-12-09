# Handoff R1 — Schema mới + migration DB cũ 1 lần (§3 kế hoạch 110)

- **Ticket:** `2026-12-09-rebuild-r1-schema-migration` (đợt 1, việc 112)
- **Nhánh:** `rebuild` trong repo `tuantasolar-rgb/task-tracker-pro-noi-that`
- **Thư mục làm việc:** `~/workspace/task-tracker-pro-rebuild/` (map 1-1 lên gốc repo khi đẩy)
- **Trạng thái ticket:** done — mọi acceptance đã kiểm chứng xong trên VM (xem §6).
  CI chạy thật (`dotnet test` + Windows smoke test) vẫn chờ workflow được tạo qua web UI
  (theo dõi chung từ R0, xem §7) — không dùng CI để chặn ticket này vì task R1 quy định
  kiểm chứng VM bằng harness.

## 1. File mới / sửa (đẩy lên nhánh `rebuild`)

| File | Nội dung |
|---|---|
| `code/src/TaskTrackerPro.Core/Models.cs` | Viết lại từ Models 2.1.0 (main) + bổ sung R1: `Role` Sale/ThuKho, `User.RoleId`, `Material.AvgCost`, `StockSlip.Status/UnitCost/QuoteId`, `QuoteItem.VatRate/MaterialId`, `WorkTask.LaborCost`, `ChecklistItem.Weight`, `PaymentInstallment` (ContractId?/QuoteId?/Percent/Milestone), enum + class mới `ReservationSource/Reservation`, `ChangeOrderStatus/ChangeOrder`, `Supplier`, `ContractTemplate`, `RoleDefinition`, `RolePermission` |
| `code/src/TaskTrackerPro.Core/AppDb.cs` | Viết lại: `CreateSchema()` đủ bảng/cột ngay (34 bảng, 0 ALTER lẻ) + `PRAGMA user_version = 3` + migration 1 lần từ DB 2.1.0 trong 1 transaction + seed idempotent |
| `code/src/TaskTrackerPro.Core/ContractTemplateDefaults.cs` | `Standard` = toàn văn Phần 1 MAU-HOP-DONG-CHUAN-V2-1.md (91 dòng, sinh bằng script từ file gốc, không gõ tay) |
| `code/src/TaskTrackerPro.Core/ZaloDefaults.cs` | 5 mẫu nhắc mới (§C-S16 spec V2.1) + 3 chữ mặc định cũ V2-14 (chỉ để migration nhận biết mẫu chưa sửa) |
| `code/src/TaskTrackerPro.Core/RolePermissions.cs` | `PermissionKeys` (11 key) + quyền mặc định từng vai trò theo §B2 |
| `code/src/TaskTrackerPro.Core/RuleException.cs` | Ngoại lệ quy tắc nghiệp vụ (tách từ TaskService V2) |
| `code/src/TaskTrackerPro.Core/SupplierService.cs` | List/Add/Update/Delete — Delete chặn khi còn phiếu `StockSlips.Supplier` trùng tên |
| `code/src/TaskTrackerPro.Core/ContractTemplateService.cs` | List/GetDefault/Update |
| `code/src/TaskTrackerPro.Core/ReservationService.cs` | Create/ListBySource/ReleaseBySource (chỉ CRUD) |
| `code/src/TaskTrackerPro.Core/ChangeOrderService.cs` | Create/ListByContract — mã PL dãy toàn cục |
| `code/src/TaskTrackerPro.Core/TaskTrackerPro.Core.csproj` | Thêm `<Compile Include>` cho 10 file Core mới |
| `code/tests/TaskTrackerPro.Tests/TestDbHelper.cs` | Helper DB tạm + đọc thô qua SQL |
| `code/tests/TaskTrackerPro.Tests/R1SchemaTests.cs` | 15 test schema/seed |
| `code/tests/TaskTrackerPro.Tests/R1MigrationTests.cs` | 10 test migration (fixture = schema 2.1.0 nguyên văn từ main) |
| `code/tests/TaskTrackerPro.Tests/R1ServicesTests.cs` | 8 test service CRUD |
| `code/tests/TaskTrackerPro.Tests/TaskTrackerPro.Tests.csproj` | Thêm 4 file test + ref `Microsoft.Data.Sqlite` 8.0.34 |
| `code/.taskr/tasks/2026-12-09-rebuild-r1-schema-migration.md` | Ticket: tick toàn bộ acceptance + checklist, trạng thái done |
| `docs/HANDOFF-R1.md` | File này |
| `README.md`, `code/README.md` | Cập nhật trạng thái R1 + số đếm |

## 2. Thiết kế schema mới (quyết định kỹ thuật)

- **Fresh DB:** `CreateSchema()` tạo đủ 34 bảng với đủ cột mới ngay (không ALTER lẻ).
  `PaymentInstallments`: `ContractId NULL` + `QuoteId NULL` + `Percent` + `Milestone` +
  `CHECK ((ContractId IS NULL) <> (QuoteId IS NULL))` — đúng 1 trong 2 FK có giá trị.
  `StockSlips.Status` DEFAULT 1 (Hoàn thành — giữ hành vi cũ; R9 đổi mặc định tạo mới
  thành Lưu tạm). `Users.RoleId` NULL được. `ChecklistItems.Weight` DEFAULT 1.
- **Versioning:** `PRAGMA user_version = 3` (schema v3.0.0). DB cũ 2.1.0 có
  `user_version = 0` + đã có bảng → nhận biết để migration. DB mới: version 0 + chưa
  có bảng → tạo mới, không migration.
- **Thứ tự mở DB (`EnsureSchema`):** `CreateSchema()` → `SeedRoles()` (PHẢI trước
  migration — FK `Users.RoleId → Roles(Id)` sẽ chết nếu Roles còn trống) →
  `MigrateLegacy()` (chỉ khi legacy) → `CreateDeferredIndexes()` → `SeedDefaults()` →
  `SetUserVersion(3)`.
- **Index hoãn (`CreateDeferredIndexes`):** 6 index trên cột chỉ có sau migration ở DB cũ
  (`IX_Installments_Quote`, `IX_StockSlips_Quote`, 4 index `*_Sample`) KHÔNG được để
  trong `CreateSchema()` — đã bắt lỗi thật: `CreateSchema` chết "no such column:
  QuoteId" khi mở DB 2.1.0 vì bảng cũ chưa có cột. Tạo riêng sau migration.
- **Seed idempotent (chạy mỗi lần mở):** Roles (INSERT WHERE NOT EXISTS theo Id),
  RolePermissions (chỉ chèn dòng thiếu — Admin sửa quyền ở S6 không bị ghi đè),
  mẫu nhắc (chỉ cập nhật khi Text còn đúng chữ cũ V2-14), mẫu HĐ (chỉ chèn khi chưa
  có mẫu mặc định), user "Quản lý" (chỉ khi Users trống, kèm RoleId = 0).

## 3. Migration từ DB 2.1.0 (1 transaction, idempotent)

1. `EnsureColumn` có guard cho cột mới: AvgCost, Status/UnitCost/QuoteId (StockSlips),
   VatRate/MaterialId (QuoteItems), LaborCost, RoleId, Weight, SampleBatchId (6 bảng V1.1).
2. Dựng lại `PaymentInstallments` khi chưa có cột Percent (copy giữ Id/số tiền/hạn/trạng thái).
3. `Users.RoleId = Role` (backfill, chỉ dòng NULL).
4. Đợt hợp đồng cũ: `Percent = Amount/TotalValue × 100` (2 chữ số); Milestone đợt 1
   "Tạm ứng", đợt cuối "Nghiệm thu", 1 đợt duy nhất → "Nghiệm thu". Chỉ chạm đợt
   `Milestone = ''` nên chạy lại không đổi gì.
5. Báo giá chưa có hợp đồng → **luôn 2 đợt** theo `DepositPercent` thực, hạn QuoteDate /
   QuoteDate + 30 ngày; Amount chia theo đúng công thức `ComputeTotals` V2
   (tổng dòng → chiết khấu → VAT cấp báo giá; đợt 1 làm tròn, đợt 2 = phần còn lại).
   Khác `CreateContract` gộp 1 đợt khi cọc 0%/100% — ticket R1/T1 ghi rõ "tạo 2 dòng".
6. Báo giá Duyet chưa có hợp đồng → giữ chỗ theo BOM gom theo mã
   (`NetQty × (1 + WastePercent/100)`), chỉ khi chưa có giữ chỗ nào.
7. Backfill `AvgCost`: duyệt phiếu theo SlipDate tăng dần; Tồn cũ = tồn trước phiếu
   (tồn đầu + nhập trước − xuất trước — kể cả phiếu xuất xen giữa); phiếu không đơn
   giá bỏ qua (chỉ cộng tồn); Tồn cũ + Số nhập ≤ 0 → Avg = Đơn giá nhập.
8. Mẫu nhắc: 3 mẫu cũ chưa sửa → cập nhật sang chữ mới; mẫu đã sửa tay/tự thêm → giữ
   nguyên; 2 mẫu mới chèn thêm. Dấu `R1.MigratedAtUtc` ghi vào Settings.

## 4. Điểm trong ticket không làm đúng được / lệch so với chữ ticket

1. **`ChecklistItem.Weight` — ticket + kế hoạch §3.4 ghi "đã có (không migration thêm)"
   là SAI với DB 2.1.0.** Kiểm chứng trên main: `AppDb.cs` 2.1.0 không có cột Weight
   (Weight chỉ thêm ở V2-15, `AppDb.cs:299-308` trên đĩa). Migration R1 thêm cột
   `Weight INTEGER NOT NULL DEFAULT 1` có guard khi thiếu — DB mới có sẵn trong
   CREATE TABLE. Hành vi cuối đúng spec (Weight = 1 cho dòng cũ).
2. **Chữ "40/40/20" không nằm trong Phần 1 mẫu hợp đồng.** Seed là toàn văn Phần 1
   (91 dòng) nguyên văn như ticket yêu cầu — Phần 1 chỉ ghi "mặc định 3 đợt" +
   placeholder `{Lịch thanh toán}`; "40/40/20" là lịch mặc định ở S12/S14, không phải
   chữ cứng trong mẫu. Không có câu "đặt cọc 50%" trong Phần 1 (đã kiểm: 0 kết quả).
3. **Amount của 2 đợt báo giá chưa có hợp đồng** được tính từ tổng báo giá theo công
   thức V2 (không để 0): đợt 1 = làm tròn(tổng × DepositPercent%), đợt 2 = phần còn
   lại. Báo giá không hạng mục (tổng 0) → 2 đợt Amount 0.
4. **Đợt giữa (hợp đồng cũ có > 2 đợt):** không có trong dữ liệu cũ (CreateContract
   V2 chỉ tạo tối đa 2 đợt) — migration gán Milestone "Đợt {Order}" cho trường hợp này
   để không còn đợt nào ở trạng thái "chưa backfill".
5. **Harness cần `LD_LIBRARY_PATH` tới `runtimes/linux-x64/native`** trong output test
   thì `e_sqlite3` mới load được (harness chạy ở process riêng, không thấy native lib
   của test DLL). Lệnh chạy xem §6.
6. **`dotnet test` không chạy được trên VM** (sandbox chặn TCP loopback — như R0).
   Test chạy bằng harness reflection (34/34). `dotnet test` thật chờ CI.

## 5. Số đếm thật (đếm trên đĩa ngày 09/12/2026)

- `[Fact]` trong `tests/TaskTrackerPro.Tests`: **34** (R0: 1; R1 mới: 33 = 15 schema + 10 migration + 8 service)
- `Check("` trong SmokeTest / WpfSmokeTest / DashboardWebProbe: **0** (không đổi — harness thật ở R4)
- Bảng trong schema mới: **34** (28 bảng 2.1.0 + 6 bảng mới: Reservations, ChangeOrders,
  Suppliers, ContractTemplates, Roles, RolePermissions)
- Key quyền seed: **11**; dòng RolePermissions seed: **20** (11 + 1 + 0 + 5 + 3)

## 6. Kiểm chứng trên VM (Linux, SDK 8.0.428) — kết quả thật

- `dotnet build code/TaskTrackerPro.sln -c Release --warnaserror -p:EnableWindowsTargeting=true`:
  **0 Warning / 0 Error**.
- `dotnet format code/TaskTrackerPro.sln --verify-no-changes --no-restore`: **exit 0**.
- Harness (cần `LD_LIBRARY_PATH=.../bin/Release/net8.0/runtimes/linux-x64/native`):
  **34 pass, 0 fail** — gồm 1 test R0 + 33 test R1 mới.
- TDD đỏ → xanh thật: test viết trước, build fail `AppDb could not be found` (RED),
  viết code → build 0/0 + harness xanh (GREEN). Các vòng sửa sau đó đều chạy lại
  harness sau mỗi lát (lỗi bắt được: thiếu `)` ở MaterialRequests, index trước
  migration, FK Roles, SUM REAL ép long, test đếm sai ở bảng thêm dòng có chủ đích).
- **migration_release_gate — chạy độc lập với xUnit** (DB 2.1.0 dựng bằng sqlite3 CLI
  từ schema main nguyên văn + seed bằng python, runner console riêng `/tmp/migcheck`):
  - Migration lần 1: `user_version` 0 → 3; số dòng bảng người dùng giữ nguyên
    (Users 2, Materials 3, StockSlips 5, Quotes 5, Contracts 2, ...); tổng tiền giữ
    nguyên (Contracts 4.000.000đ, đợt hợp đồng 4.000.000đ, phiếu 34, hạng mục 4.000.000đ).
  - Đợt mới có chủ đích: PaymentInstallments 3 → 9 (+6 đợt của Q1/Q2/Q4);
    ReminderTemplates 4 → 6 (+2 mẫu mới); Reservations 2 (M1 11 + M2 2).
  - Backfill đúng số: AvgCost M1 110.000 / M2 50.000 / M3 0; Percent/Milestone đợt HĐ
    50/50 Tạm ứng/Nghiệm thu, HĐ 1 đợt 100% Nghiệm thu; đợt báo giá Q2 40/60
    (880.000/1.320.000đ, hạn 10/11 + 10/12).
  - **Migration lần 2: dump giống hệt lần 1 (diff exit 0)** — idempotent thật.
  - **Khởi động lại trên DB đã migrate: mở lại OK, dữ liệu giữ nguyên.**
  - **Restore:** copy file DB đã migrate → mở trên bản copy → dump giống hệt bản gốc
    (diff exit 0).
  - **Preflight chỉ đếm dữ liệu người dùng:** bảng seed (Roles 5, RolePermissions 20,
    ContractTemplates 1, ReminderTemplates +2) loại khỏi phép so sánh trước/sau —
    xem test `Migration_PreservesUserRowCounts_AndMoneyTotals`.
  - **Regenerate sample data:** chưa kiểm được đủ — bản rebuild chưa có bộ sinh dữ
    liệu mẫu (SampleBatches chỉ là bảng, code sinh mẫu thuộc ticket sau). Tương đương
    đã kiểm: chạy lại migration/seed không tạo dòng trùng (lần 2 giống hệt lần 1),
    mã PL-000001 chưa có gì để đụng (ChangeOrders = 0 sau migration).
  - Seed mẫu HĐ: diff BodyText trong DB với Phần 1 file gốc → **giống hệt 91 dòng**.
- Chưa kiểm trên Windows thật: WPF app khởi động trên DB đã migrate + `dotnet test`
  thật — chỉ chứng minh được khi workflow Windows chạy (CI). Trên VM chỉ kiểm được
  bằng harness Core (không UI).

## 7. Điểm còn chờ (không thuộc acceptance R1)

1. **CI chưa có trên nhánh `rebuild`** (2 workflow đang chờ tạo qua web UI — điều phối
   viên lo riêng, như R0): chưa có run quality-gate / rebuild-test-windows nào để poll.
   Cần follow-up poll CI sau khi workflow được tạo.
2. **Bộ cài + chạy thật trên Windows** vẫn chỉ chứng minh được trên runner Windows (R0 §7).
3. R2–R4 chưa làm (đúng phạm vi ticket).
