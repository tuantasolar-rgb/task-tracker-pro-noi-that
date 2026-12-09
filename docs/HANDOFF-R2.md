# Handoff R2 — S6 Cài đặt: nhóm Tài chính + Vai trò + Nhà cung cấp + Mẫu hợp đồng

- **Ticket:** `2026-12-09-rebuild-r2-s6-cau-hinh` (đợt 1, việc 112)
- **Nhánh:** `rebuild` trong repo `tuantasolar-rgb/task-tracker-pro-noi-that`
- **Thư mục làm việc:** `~/workspace/task-tracker-pro-rebuild/` (map 1-1 lên gốc repo khi đẩy)
- **Trạng thái ticket:** done — mọi acceptance đã kiểm chứng xong trên VM (xem §5).
  CI chạy thật (`dotnet test` + Windows smoke test) vẫn chờ workflow được tạo qua web UI
  (theo dõi chung từ R0, xem §7) — không dùng CI để chặn ticket này vì task R2 quy định
  kiểm chứng VM bằng harness.

## 1. File mới / sửa (đẩy lên nhánh `rebuild`)

| File | Nội dung |
|---|---|
| `code/src/TaskTrackerPro.Core/Models.cs` | `AppSettings`: `MarginWarnPercent`/`MarginRedPercent` (mặc định = 2 hằng `DefaultMarginWarnPercent = 22` / `DefaultMarginRedPercent = 10`) + `ValidateMarginThresholds()` (số nguyên 0–100, đỏ < vàng) |
| `code/src/TaskTrackerPro.Core/AppDb.cs` | `LoadSettings`/`SaveSettings`: thêm 2 key ngưỡng biên; giá trị lưu không phải số hoặc ngoài 0–100 → về mặc định |
| `code/src/TaskTrackerPro.Core/PaymentScheduleSettings.cs` | MỚI: `PaymentInstallmentDraft` + `Default()` 40/40/20 + `Parse`/`ToJson`/`Sum`/`Validate`/`RemoveAt` (đợt cuối chặn xóa); key `DefaultPaymentSchedule`; mốc cuối `FinalMilestone = "Nghiệm thu"` |
| `code/src/TaskTrackerPro.Core/RoleService.cs` | MỚI: `ListRoles` (kèm số người dùng) / `AddRole` / `RenameRole` / `DeleteRole` (built-in chặn; có người gán chặn — quyết việc 103 (9)) / `ListPermissions` / `SetPermissions` |
| `code/src/TaskTrackerPro.Core/UserService.cs` | MỚI: `List` (tên vai trò giải từ Roles) / `Add` (ghi `Users.RoleId`; vai trò tự thêm thì cột `Role` enum cũ ghi `Thợ` làm dự phòng — xem §2) |
| `code/src/TaskTrackerPro.Core/SupplierService.cs` | `Delete`: thông báo đổi thành đúng chữ ticket — `"Không xóa được vì còn N phiếu tham chiếu."` (R1 chỉ báo chung chung, không có N) |
| `code/src/TaskTrackerPro.Core/NumberToVietnameseWords.cs` | MỚI: đổi số tiền VNĐ thành chữ ("Một trăm hai mươi triệu đồng chẵn", có "lẻ" đúng quy tắc — xem §4) |
| `code/src/TaskTrackerPro.Core/ContractTemplatePreview.cs` | MỚI: `Sample()` dữ liệu mẫu cố định Q6 (KH "Nguyễn Văn Mẫu", 120.000.000đ, 40/40/20, ngày ký hôm nay) + `Render` (thay 5 placeholder đã biết, placeholder lạ giữ nguyên) |
| `code/src/TaskTrackerPro.Core/ThemeSettings.cs` | MỚI: theme Sáng/Tối qua Settings key `Theme`, mặc định Sáng; giá trị lạ → Sáng |
| `code/src/TaskTrackerPro.Wpf/Views/SettingsView.xaml` + `.xaml.cs` | MỚI: màn S6 — Chung / Giao diện / Thông tin công ty / Tài chính / Người dùng & quyền / Nhà cung cấp / Dữ liệu mẫu / Sao lưu. Style cục bộ trong file (App.xaml chưa có design system — R3 thay bằng resource dùng chung) |
| `code/src/TaskTrackerPro.Wpf/Views/PromptDialog.cs` | MỚI: hộp nhập 1 dòng (sửa tên vai trò) |
| `code/src/TaskTrackerPro.Wpf/Views/SupplierDialog.cs` | MỚI: hộp thêm/sửa NCC (tên + SĐT + ghi chú) |
| `code/src/TaskTrackerPro.Wpf/Views/AddRoleDialog.cs` | MỚI: hộp [+ Thêm vai trò] (tên + checklist 11 key `RolePermissions`) |
| `code/src/TaskTrackerPro.Wpf/Views/ContractPreviewWindow.cs` | MỚI: hộp [Xem trước] mẫu HĐ (chỉ xem, khổ ~A4) |
| `code/src/TaskTrackerPro.Core/TaskTrackerPro.Core.csproj` | Thêm `<Compile Include>` cho 6 file Core mới |
| `code/src/TaskTrackerPro.Wpf/TaskTrackerPro.Wpf.csproj` | Thêm `<Page Include>` SettingsView.xaml + `<Compile Include>` cho 5 file Views mới |
| `code/tests/TaskTrackerPro.Tests/R2*.cs` (7 file) | 44 test xUnit mới (xem §5) |
| `code/tests/TaskTrackerPro.Tests/TaskTrackerPro.Tests.csproj` | Thêm 7 file test |
| `code/.taskr/tasks/2026-12-09-rebuild-r2-s6-cau-hinh.md` | Ticket: tick toàn bộ 17 checkbox, trạng thái done |
| `docs/HANDOFF-R2.md` | File này |
| `README.md`, `code/README.md` | Cập nhật trạng thái R2 + số đếm (78 test) |

## 2. Quyết định kỹ thuật

- **Ngưỡng biên là tham số, không hằng số tính toán:** 2 giá trị mặc định duy nhất nằm ở
  `AppSettings.DefaultMarginWarnPercent/DefaultMarginRedPercent`. Không viết code tính cờ
  vàng/đỏ ở ticket này (R17 làm, đọc từ `AppSettings`). Grep §5 chứng minh.
- **`Users.Role` với vai trò tự thêm:** cột `Role` enum NOT NULL, không có giá trị cho vai trò
  tự thêm (Id > 4) → ghi `Role.Tho` làm dự phòng (ít quyền nhất), `RoleId` mới là nguồn thật.
  Đọc tên vai trò luôn qua `Roles` (join theo `RoleId`, dòng `RoleId NULL` thì theo cột `Role` cũ).
- **Đếm người dùng của vai trò:** `RoleId = id OR (RoleId IS NULL AND Role = id)` — dữ liệu cũ
  chưa backfill vẫn đếm đúng.
- **Lịch thanh toán:** `PaymentScheduleSettings` thuần (không DB) để R13 dùng chung. `Parse`
  JSON hỏng/rỗng → lịch mặc định (không ném). `Validate` kẹp tổng 100% (sai số 0.001) +
  đợt cuối phải là "Nghiệm thu". `RemoveAt` ném `RuleException` khi xóa đợt cuối.
- **Xem trước mẫu HĐ:** chỉ thay 5 placeholder Q6; placeholder khác giữ nguyên chữ để Admin
  thấy mẫu còn thiếu dữ liệu nào (render đầy đủ từ báo giá/hợp đồng thật ở R16, khi đó
  placeholder không có dữ liệu thì bỏ cả dòng theo `Models.cs`).
- **SettingsView nhận `AppDb` qua ctor** (không tự mở DB, không dùng AppState — chưa có ở bản
  xây lại). R3 nối màn này vào khung app. Style cục bộ trong `SettingsView.xaml` (màu/chữ
  theo hệ v3: tiêu đề 22, nhóm 16, chữ 14, chữ phụ 13; accent tím #6D28D9, đỏ #DC2626,
  vàng #B45309) — R3 thay bằng resource dùng chung.
- **Dòng "Web thợ (LAN)" giữ nguyên chữ**, trạng thái tạm là "dừng" (chưa có WebApi ở bản xây
  lại — nối `WebApi.IsRunning` ở ticket Web sau).
- **Sao lưu/khôi phục thật + tạo/xóa đợt dữ liệu mẫu: KHÔNG làm ở R2** (thuộc R5 / ticket mẫu
  sau) — nút bấm hiện hộp thông báo đúng như vậy, không làm giả chức năng. Nhóm Dữ liệu mẫu
  hiện thông tin mẫu mới V2.1 (Q6); nhóm Sao lưu hiện nhắc 7 ngày + lần sao lưu cuối.

## 3. TDD — seam + đỏ → xanh thật

- **Seam:** public API của Core (như R1) + build SettingsView (WPF chỉ build trên Linux).
- Mỗi lát: test viết trước → build fail / harness FAIL (đỏ) → viết code → xanh.
  Lỗi bắt được trong vòng: (1) thứ tự key quyền trả về theo `PermissionKeys.All`
  (test kỳ vọng sai — sửa test, code giữ nguyên); (2) thiếu "lẻ" ở nhóm không phải nhóm
  cao nhất trong hàm đổi số thành chữ (1.005 → "một nghìn năm" sai → sửa code + thêm test).
- Tổng 8 lát: settings → lịch thanh toán → vai trò → người dùng → NCC xóa → xem trước/
  đổi số thành chữ → theme → SettingsView (build-only).

## 4. Lỗi bắt được sau vòng TDD đầu (đổi số thành chữ — "lẻ" nhóm dưới)

- `NumberToVietnameseWords` ban đầu chỉ thêm "lẻ" khi nhóm có hàng trăm
  (105 → "một trăm lẻ năm" đúng) nhưng thiếu khi nhóm dưới 100 không phải nhóm cao nhất:
  1.005 → "một nghìn năm" (sai), đúng là "một nghìn lẻ năm"; 1.000.005 → "một triệu lẻ năm".
- Sửa: `ReadGroup(value, isMostSignificant)` — nhóm không cao nhất, dưới 100 (hàng trăm = 0,
  hàng chục = 0, hàng đơn vị > 0) thì thêm "lẻ". Thêm test `NumberWords_NonLeadingGroupBelow100_NeedsLe`
  (đỏ → xanh). Các trường hợp đã có (15, 21, 105, 120.000.000, 1.234.567) không đổi.

## 5. Số đếm thật (đếm trên đĩa ngày 09/12/2026)

- `[Fact]` trong `tests/TaskTrackerPro.Tests`: **78** (R0: 1; R1: 33; R2 mới: **44** =
  6 settings + 10 lịch thanh toán + 10 vai trò + 4 người dùng + 2 NCC xóa +
  8 xem trước/đổi số thành chữ + 4 theme)
- `Check("` trong SmokeTest / WpfSmokeTest / DashboardWebProbe: **0** (không đổi — harness thật ở R4)
- Grep `22`/`10` trong file R2 mới/sửa: chỉ còn 2 hằng mặc định trong `AppSettings`
  (`DefaultMarginWarnPercent = 22`, `DefaultMarginRedPercent = 10`) + 1 comment nhắc quy tắc
  + VAT 10 (R1, không liên quan ngưỡng biên) + phép `/ 10`, `% 10` trong hàm đổi số thành chữ.
  Không có code tính cờ vàng/đỏ nào trong ticket này.

## 6. Kiểm chứng trên VM (Linux, SDK 8.0.428) — kết quả thật

- `dotnet build code/TaskTrackerPro.sln -c Release --warnaserror -p:EnableWindowsTargeting=true`:
  **0 Warning / 0 Error**.
- `dotnet format code/TaskTrackerPro.sln --verify-no-changes --no-restore`: **exit 0**
  (1 lượt `dotnet format` sửa whitespace ở `RoleService.cs` trước khi verify).
- Harness (cần `LD_LIBRARY_PATH=.../bin/Release/net8.0/runtimes/linux-x64/native`):
  **78 pass, 0 fail**.
- `dotnet test` không chạy được trên VM (sandbox chặn TCP loopback — như R0/R1).
  Test chạy thật chờ CI.
- SettingsView chỉ build trên Linux (WPF cần Windows — chạy thật trên CI Windows /
  test máy thật). Không có cách nào chạy thử UI S6 trên VM.

## 7. Code-review 2 trục (theo skill mattpocock-code-review — 2 pass riêng, không gộp)

### Standards (nguồn: .editorconfig + AGENTS.md + hệ thống v3; thêm smell baseline Fowler)

- **Vi phạm cứng: 0.** `dotnet format --verify-no-changes` exit 0 (format do tooling kiểm —
  bỏ qua theo skill). Mọi file `.cs`/`.xaml` mới đều có `<Compile Include>`/`<Page Include>`
  (đã đối chiếu từng file, xem §5). Không động main, V2-15, file R3. Không copy code cũ:
  SettingsView viết lại (không dùng `ViewHelper`/`AppState` — chưa có ở bản xây lại),
  chỉ giữ thứ tự nhóm + chữ spec của S6 cũ làm tham khảo. Không vi phạm quy tắc nào trong
  AGENTS.md (không chạm batch/stub/temp-dir). Font 22/16/14/13 + màu theo hệ v3.
- **Judgement call (smell — không phải vi phạm):**
  1. *Duplicated Code* — 3 hộp thoại (`PromptDialog`/`SupplierDialog`/`AddRoleDialog`) lặp
     khung cửa sổ (Title/Width/CenterOwner/hàng nút Lưu-Hủy). Để nguyên: mỗi hộp < 100 dòng,
     phần chung chỉ ~4 dòng setup; tách base class lúc này là speculative.
  2. *Mysterious Name* — `SettingsView.Run(Action)` (bọc try/catch hiện MessageBox) tên chung
     chung; tên rõ hơn là `RunWithErrorDialog`. Nhỏ, không sửa trong vòng này.
  3. *Feature Envy* — `UserService.Add` tạo `new RoleService(_db)` chỉ để kiểm vai trò tồn tại.
     Nhỏ, 1 call site, không ảnh hưởng hành vi.

### Spec (nguồn: ticket R2 + spec V2.1 §C-S6/§A2/§B2/§F1 + kế hoạch 110 §2.18)

- **(a) Yêu cầu còn thiếu / một phần: 3.**
  1. Sao lưu ngay / khôi phục thật — chỉ có hộp thông báo "thuộc ticket sau (R5)".
     Nhắc 7 ngày + lần sao lưu cuối vẫn hiện (giữ nguyên ý). Thuộc R5 theo kế hoạch §2.18.
  2. Dữ liệu mẫu — nhóm chỉ hiện thông tin mẫu mới V2.1 (Q6); tạo/xóa đợt mẫu chưa có
     (chưa có SampleService ở bản xây lại, ticket sau).
  3. Dòng Web thợ — chữ đúng spec, nhưng trạng thái là "dừng" cố định (chưa có WebApi để
     đọc `IsRunning` — nối ở ticket Web sau).
- **(b) Scope creep: 0.** `ThemeSettings` (nhóm Giao diện), `UserService` (hàng Thêm người),
  `NumberToVietnameseWords` ({Tổng bằng chữ} — spec §C-S14 yêu cầu hàm này), 4 hộp thoại
  đều phục vụ trực tiếp acceptance của ticket.
- **(c) Làm rồi nhưng có vẻ sai: 0.** Ghi chú 1 quyết định: xem trước giữ nguyên placeholder
  lạ (không bỏ dòng) — render đầy đủ + bỏ dòng khi thiếu dữ liệu là việc R16.

## 8. Điểm còn chờ (không thuộc acceptance R2)

1. **CI chưa có trên nhánh `rebuild`** (2 workflow đang chờ tạo qua web UI — điều phối
   viên lo riêng, như R0/R1): chưa có run quality-gate / rebuild-test-windows nào để poll.
   Cần follow-up poll CI sau khi workflow được tạo.
2. **Chạy thật màn S6 trên Windows** (bấm nút, hộp thoại, xem trước, đổi theme) chỉ chứng
   minh được trên runner Windows / máy thật — trên VM chỉ build được.
3. R3–R4 chưa làm (đúng phạm vi ticket). R3 nối SettingsView vào khung app.
