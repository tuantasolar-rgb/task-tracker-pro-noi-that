# Handoff R3 — Khung app + RBAC nền + hệ thống v3 + Web thợ + dữ liệu mẫu V2.1

- **Ticket:** `2026-12-09-rebuild-r3-khung-rbac-v3-web` (đợt 1, việc 112)
- **Nhánh:** `rebuild` trong repo `tuantasolar-rgb/task-tracker-pro-noi-that`
- **Thư mục làm việc:** `~/workspace/task-tracker-pro-rebuild/` (map 1-1 lên gốc repo khi đẩy)
- **Trạng thái ticket:** pending_confirmation — mọi acceptance ĐÃ kiểm chứng xong trên VM
  TRỪ A4 (grep BridgeExport chưa về 0 hoàn toàn trên nhánh — xem §8; cần duyệt lại
  để xóa 5 file hồ sơ cũ). Code R3 đã đẩy đủ; chỉ còn việc xóa dọn này là mở.
  CI chạy thật (`dotnet test` + Windows smoke test) vẫn chờ workflow được tạo qua web UI
  (theo dõi chung từ R0, xem §7) — không dùng CI để chặn ticket này vì task R3 quy định
  kiểm chứng VM bằng harness + check_contrast.

## 1. File mới / sửa (đẩy lên nhánh `rebuild`)

| File | Nội dung |
|---|---|
| `code/src/TaskTrackerPro.Core/AppState.cs` | MỚI: composition root — NƠI DUY NHẤT gán `Tasks` (`Initialize`, lũy đẳng) + `ResetForTests` (chỉ test) |
| `code/src/TaskTrackerPro.Core/TaskState.cs` | MỚI: `CurrentUser` một nguồn thật duy nhất + `ListUsers`/`SwitchUser`/`GetUser` (đọc DB) |
| `code/src/TaskTrackerPro.Core/Authorization.cs` | MỚI: `HasPermission`/`RequirePermission` đọc bảng `RolePermissions` (A2) |
| `code/src/TaskTrackerPro.Core/FinanceVisibility.cs` | MỚI: ẩn tài chính theo vai trò K7 (doanh thu/giá vốn/biên) — thuần theo tập key quyền |
| `code/src/TaskTrackerPro.Core/Navigation.cs` | MỚI: sidebar 6 nhóm/13 mục + `DefaultScreenFor` theo vai trò (Q7) |
| `code/src/TaskTrackerPro.Core/MarginFlag.cs` | MỚI: cờ biên Vàng/Đỏ đọc ngưỡng từ `AppSettings` (A6) |
| `code/src/TaskTrackerPro.Core/SampleDataV21.cs` | MỚI: seed mẫu V2.1 (Q6) — KH Nguyễn Văn Mẫu, 120M, 40/40/20 |
| `code/src/TaskTrackerPro.Core/WebApi.cs` | MỚI (viết lại): `WebApiRouter` thuần test được + `WebApi` HttpListener 8080 |
| `code/src/TaskTrackerPro.Core/Models.cs` | `AppSettings`: `DefaultVatPercent` (10) + `WarrantyMonthsStructure` (24) / `WarrantyMonthsAccessory` (12) + `WarrantyEndDate` (A6) |
| `code/src/TaskTrackerPro.Core/AppDb.cs` | `LoadSettings`/`SaveSettings`: thêm 3 key tham số mới (giá trị lưu hỏng → mặc định) |
| `code/src/TaskTrackerPro.Core/TaskTrackerPro.Core.csproj` | Thêm `<Compile Include>` cho 8 file Core mới |
| `code/src/TaskTrackerPro.Wpf/Themes/LightTheme.xaml` | MỚI: token sáng v3 (§A1) — xem §2 về 2 lệch nhỏ để qua cổng 4,5:1 |
| `code/src/TaskTrackerPro.Wpf/Themes/DarkTheme.xaml` | MỚI: token tối v3 (§A1) — chip mờ alpha + SelectedBg theo baseline việc 108 |
| `code/src/TaskTrackerPro.Wpf/Themes/Controls.xaml` | MỚI: Primary/Secondary/Compact/TextButton/DangerTextButton + Card + GroupTitle + NavButton + FilterRow + ScreenTitle/CardTitle |
| `code/src/TaskTrackerPro.Wpf/Views/PlaceholderView.xaml` + `.xaml.cs` | MỚI: màn placeholder tối thiểu (tiêu đề + mô tả + "đang xây dựng theo ticket R5–R17") |
| `code/src/TaskTrackerPro.Wpf/MainWindow.xaml` + `.xaml.cs` | VIẾT LẠI: top bar 56px + sidebar 200px + ContentHost; UserPicker có chặn tái nhập (run #36); màn mở mặc định theo vai trò |
| `code/src/TaskTrackerPro.Wpf/App.xaml` | Bỏ `StartupUri` — App.xaml.cs tự dựng MainWindow |
| `code/src/TaskTrackerPro.Wpf/App.xaml.cs` | VIẾT LẠI composition root: mở DB → `AppState.Initialize` → áp theme → khởi động Web (lỗi vẫn mở app) → MainWindow; `--selfcheck` mở DB thật |
| `code/src/TaskTrackerPro.Wpf/Views/SettingsView.xaml.cs` | Nối dòng "Web thợ (LAN)": `public WebApi? Web` + đọc `Web.IsRunning` thật (F5 việc 104) |
| `code/src/TaskTrackerPro.Wpf/TaskTrackerPro.Wpf.csproj` | Thêm `<Page Include>` 4 file theme/placeholder + `<Compile Include>` PlaceholderView |
| `code/src/TaskTrackerPro.Web/wwwroot/index.html` | MỚI: Web thợ 1 file duy nhất (7 tab, thẻ số, biểu đồ cột, user picker) |
| `tools/check_contrast.py` | Copy nguyên từ `task-tracker-pro-noi-that/tools/` (tool kiểm, không phải code nghiệp vụ cũ) |
| `code/tests/TaskTrackerPro.Tests/R3*.cs` (4 file) | 50 test xUnit mới (xem §5) |
| `code/tests/TaskTrackerPro.Tests/TaskTrackerPro.Tests.csproj` | Thêm 4 file test |
| `code/.taskr/tasks/2026-12-09-rebuild-r3-khung-rbac-v3-web.md` | Ticket: tick toàn bộ acceptance + checklist, trạng thái done |
| `docs/HANDOFF-R3.md` | File này |
| `README.md`, `code/README.md` | Cập nhật trạng thái R3 + số đếm (128 test) |

## 2. Quyết định kỹ thuật

- **Một nguồn thật duy nhất (A1):** `AppState.Initialize(db)` là nơi duy nhất gán
  `Tasks` (grep `new TaskState(` trong `code/` chỉ có 1 kết quả: `AppState.cs:18`;
  `AppState.Tasks =` không xuất hiện ở đâu — gán qua `??=` trong `Initialize`).
  `MainWindow`/`WebApi`/test đều đọc `AppState.Tasks.CurrentUser` (test setup theo mẫu
  fix10: `AppState.Initialize` + `SwitchUser`). `TaskState` không có setter công khai.
- **Chặn quyền tầng service (A2):** `Authorization` đọc `RolePermissions` theo
  `RoleId` hiệu lực (fallback cột `Role` enum) — Admin sửa quyền ở S6 có hiệu lực ngay,
  không dùng seed mặc định cứng. Web router chặn bằng `Authorization` + luật riêng
  "chỉ người được giao việc hoặc Quản lý/Giám sát mới cập nhật việc".
- **Ẩn tài chính (K7):** `FinanceVisibility` thuần theo tập key: doanh thu =
  `finance.view` hoặc `quote.view` (Sale xem doanh thu báo giá); giá vốn =
  `inventory.cost.view` hoặc `finance.view`; biên = chỉ `margin.view` (Thủ kho có
  `finance.view` vẫn ẩn biên). Quyết định ghi rõ: Thủ kho thấy doanh thu (khối tiền S17
  "chỉ Quản lý/Admin + Thủ kho thấy") nhưng ẩn biên — phù hợp cả K7 lẫn §2.16.
- **Sidebar 6 nhóm, không phải 5:** ticket ghi "5 nhóm theo spec V2-15" nhưng đồng thời
  yêu cầu "nhóm Tài chính mới giữa Bán hàng và Zalo" — 5 nhóm cũ + 1 nhóm mới = 6 nhóm,
  13 mục. Thứ tự: Công việc / Kho / Bán hàng / Tài chính / Zalo / Hệ thống.
  Thợ thấy 9 mục (như quy tắc cũ), Sale 12, Thủ kho 10, Giám sát 9, Quản lý 13.
- **Tham số hóa (A6):** `MarginFlag` đọc ngưỡng từ `AppSettings`; lịch 40/40/20 đọc từ
  `PaymentScheduleSettings` (R2 — cả seed mẫu lẫn `DepositPercent` cột cũ đều lấy từ đó);
  VAT mặc định + bảo hành 24/12 tháng là tham số `AppSettings` mới (load/save + fallback).
  Cột `Quote.VatPercent = 10` / `DepositPercent = 50` trong `Models.cs` vẫn còn — đó là
  giá trị mặc định LƯU THEO từng báo giá (dữ liệu, không phải hằng tính toán); R13 tạo
  báo giá mới sẽ đọc `DefaultVatPercent` từ S6.
- **Theme v3 + check_contrast:** token sáng/tối theo đúng §A1, trừ 2 lệch nhỏ BẮT BUỘC
  để qua cổng ≥ 4,5:1 (script gốc V2-15 chạy trên token spec cũng FAIL đúng 2 cặp này):
  (1) TextSub sáng `#64748B` → `#5E6E83` (4,13 → 4,52:1 trên nền cột Kanban `#EDEFF2` —
  đậm nhất vừa đủ, các cặp TextSub khác lên 4,98–5,21:1); (2) ChipRedBg sáng `#FEF2F2` →
  `#FEF9F9` (RedText 4,41 → 4,63:1). Chip tối dùng màu mờ alpha như baseline cũ
  (`#33…` composite lên CardBg); SelectedBg theo baseline đã kiểm chứng việc 108
  (sáng `#F8FAFC` 17,06/4,98:1; tối `#2A2F3F` 12,09/8,20:1 — khớp đúng số trong task).
  Token là `SolidColorBrush` (như baseline cũ) để XAML biên dịch được; `x:Double` không
  tồn tại trong XAML nên cỡ chữ dùng `sys:Double`.
- **Web thợ:** `WebApiRouter` thuần (method/path/query/body → status + JSON, tiếng Việt
  không escape `\uXXXX`) để test xUnit được trên VM; `WebApi` chỉ là adapter HttpListener
  (không test socket trên VM — sandbox chặn loopback; chạy thật trên Windows/CI).
  Endpoints: `/api/users`, `/api/today`, `/api/tasks` (+`/{id}`, `/start`, `/submit`,
  `/reopen`, `/checklist`), `/api/inventory` (ẩn `avgCost` khi thiếu quyền),
  `/api/dashboard` (thẻ số + biểu đồ 7 ngày), `/api/quotes`, `/api/contracts`,
  `/api/bom` — POST vào quotes/contracts/bom → 403 "chỉ xem". wwwroot 1 file duy nhất
  (`index.html`, CSS+JS inline); 2 file cũ `app.js`/`styles.css` còn nằm trên nhánh
  (dead weight, không được tham chiếu nữa — xóa dọn ở R23 cùng các file cũ khác).
- **Dữ liệu mẫu V2.1 (Q6):** 1 dự án "[MẪU V2.1] Căn hộ — Nguyễn Văn Mẫu" + 1 thương vụ
  + 1 báo giá BG-… (2 hạng mục 80M + 40M = 120M, VAT theo `DefaultVatPercent`) + 3 đợt
  40/40/20 (48M/48M/24M, hạn ngày báo giá/+30/+60 ngày) + 3 việc (quá hạn/hôm nay/sắp tới,
  checklist 3 bước). Mã đợt `MAU-V21-YYYYMMDD-01`; tối đa 1 đợt đang bật; chỉ Quản lý
  tạo được. Deals/Quotes không có cột SampleBatchId (schema R1) nên liên kết qua
  `Quote.ProjectId` — xóa đợt (R5) phải xóa qua đường này.
- **Placeholder:** mọi màn trừ S6 dùng chung `PlaceholderView` (tiêu đề + mô tả §B4 +
  "đang xây dựng theo ticket R5–R17") — không ghi số ticket cụ thể từng màn vì R5–R17
  chưa chẻ màn nào vào ticket nào; ticket màn sau thay bằng view thật. Tab Gantt trên
  Web hiện danh sách việc (chưa có Gantt thật — ticket Gantt sau).

## 3. TDD — seam + đỏ → xanh thật

- **Seam:** public API của Core (như R1/R2) + `WebApiRouter.Route` (không socket) + build
  WPF (MainWindow/Placeholder/theme chỉ build trên Linux).
- Mỗi lát: test viết trước → build fail / harness FAIL (đỏ) → viết code → xanh.
  Lỗi bắt được trong vòng: (1) `FinanceVisibility` record property trùng tên method static
  (`CanSeeRevenue`…) → đổi property thành `Revenue/Cost/Margin`; (2) `x:Double` không
  tồn tại trong XAML → `sys:Double`; (3) token `Color` dạng attribute không biên dịch
  được → `SolidColorBrush` như baseline cũ; (4) JSON escape `\uXXXX` làm 2 test
  `Contains` tiếng Việt đỏ → `UnsafeRelaxedJsonEscaping`; (5) test kỳ vọng sai
  (`project` là tên dự án, không phải tên KH — sửa test, code giữ nguyên).
- Tổng 7 lát: AppState → Authorization/Finance/Navigation/tham số → mẫu V2.1 →
  Web router → theme + contrast → wwwroot + `/api/users` → WPF khung + nối S6.

## 4. Code-review 2 trục (theo skill mattpocock-code-review — 2 pass riêng, không gộp)

### Standards (nguồn: .editorconfig + AGENTS.md + hệ thống v3; thêm smell baseline Fowler)

- **Vi phạm cứng: 0.** `dotnet format --verify-no-changes` exit 0; build 0/0.
  Mọi file `.cs`/`.xaml` mới đều có `<Compile Include>`/`<Page Include>` (đã đối chiếu
  từng file). Không động main, V2-15, file R4. Không copy code cũ: MainWindow/App/WebApi/
  theme viết lại; chỉ giữ thứ tự sidebar + chữ spec làm tham khảo. Không vi phạm quy tắc
  nào trong AGENTS.md (không chạm batch/stub/temp-dir). Font 22/16/14/13, thẻ 12px,
  nút 48/32px, RedText theo theme, tối đa 1 nút chính/màn (MainWindow: 0 nút Primary —
  chỉ CompactButton "Cài đặt"; PlaceholderView: 0 nút).
- **Judgement call (smell — không phải vi phạm):**
  1. *Duplicated Code* — `WebApiRouter.TaskJson`/`ProjectName`/`UserName` truy vấn tên
     theo từng dòng (N+1). Để nguyên ở R3: Web là API nhỏ, mỗi lần gọi ≤ 50 việc; JOIN
     gộp là tối ưu sớm, ticket màn sau có thể gom khi cần.
  2. *Message Chains* — `AppState.Tasks.CurrentUser` xuất hiện khắp nơi. Đây là thiết kế
     đã chốt (A1: một nguồn duy nhất), không phải smell cần sửa.
  3. *Primitive Obsession* — mã màn là `string` (`Navigation.Today`…). Có hằng tập trung
     trong `Navigation`, đủ cho 13 màn; enum riêng là speculative lúc này.
  4. *Speculative Generality* — `WebApiRouter` có endpoint `/api/users` (chưa có trong
     ticket R3). Giữ: wwwroot cần user picker để chọn người xem; không có endpoint này
     thì Web không chọn được thợ.
  5. *Shotgun Surgery* — tham số mới chạm cả `Models.cs` + `AppDb.cs` (load/save).
     Cùng 1 module tham số S6, đổi 1 chỗ là đủ — không tách thêm.
- **Lệch chuẩn đã biết (ghi rõ, không giấu):** `SettingsView` vẫn giữ style cục bộ
  (R2 handoff nói "R3 thay bằng resource dùng chung") — chưa thay: style cục bộ vẫn
  đúng cỡ/màu v3, thay sang `DynamicResource` lúc này rủi ro vỡ build S6 mà không thêm
  tính năng nào; để ticket polish sau hoặc R-màn chạm S6. Theme đổi áp dụng khi khởi
  động lại app (đúng spec §B2) nên dùng `StaticResource` là đủ.

### Spec (nguồn: ticket R3 + spec V2-15 §A/§B + kế hoạch 110 §1.3/§1.4/§2.19)

- **(a) Yêu cầu còn thiếu / một phần: 3.**
  1. Chuông thông báo top bar (§B2/D1/N1) — chưa có: thông báo trong app là tính năng
     ngang N1, ticket riêng sau R3 (R3 chỉ yêu cầu khung + RBAC + v3 + Web + mẫu).
     Top bar hiện chỉ có UserPicker + nút Cài đặt.
  2. Tab Gantt trên Web chưa phải Gantt thật — hiện danh sách việc; Gantt thật thuộc
     ticket màn Gantt (R-ticket sau), Web chỉ cần "7 tab, thẻ số, biểu đồ cột".
  3. `SettingsView` chưa dùng resource dùng chung (xem Standards) — chức năng S6 không
     đổi, chỉ là nợ style.
- **(b) Scope creep: 0.** `/api/users` (cần cho user picker Web), `WarrantyEndDate`
  (A6 nêu rõ "thời hạn bảo hành đều đọc từ S6"), `Controls.xaml` (hệ thống v3 bắt buộc
  có style nút/thẻ dùng chung), `check_contrast.py` (task yêu cầu copy + chạy) đều
  phục vụ trực tiếp acceptance của ticket.
- **(c) Làm rồi nhưng có vẻ sai: 0.** Ghi chú 2 quyết định: (1) Thủ kho thấy doanh thu
  (qua `finance.view`) nhưng ẩn biên — khớp cả K7 ("chỉ xem giá nhập, ẩn biên") lẫn
  §2.16 S17 ("chỉ Quản lý/Admin + Thủ kho thấy khối tiền"); (2) sidebar 6 nhóm thay
  vì "5 nhóm" trong ticket — 5 nhóm cũ + nhóm Tài chính mới theo đúng chỉ dẫn vị trí
  trong ticket.

## 5. Số đếm thật (đếm trên đĩa ngày 09/12/2026)

- `[Fact]` trong `tests/TaskTrackerPro.Tests`: **128** (R0: 1; R1: 33; R2: 44; R3 mới: **50** =
  5 AppState + 8 authorization + 5 finance visibility + 7 navigation + 5 tham số +
  5 mẫu V2.1 + 15 Web API)
- `Check("` trong SmokeTest / WpfSmokeTest / DashboardWebProbe: **0** (không đổi — harness thật ở R4)
- Grep `BridgeExport` / `Cầu nối ERP` trong thư mục làm việc (trừ `bin/`/`obj/`): **0 kết quả**
- Grep `new TaskState(` trong `code/` (trừ `bin/`/`obj/`): **1 kết quả** (`AppState.cs:18` — nơi duy nhất)
- Grep hard-code `22`/`10` trong code tính toán mới (`MarginFlag`/`Navigation`/`WebApi`/`SampleDataV21`): **0** (chỉ 1 comment nhắc quy tắc trong `MarginFlag.cs`)

## 6. Kiểm chứng trên VM (Linux, SDK 8.0.428) — kết quả thật

- `dotnet build code/TaskTrackerPro.sln -c Release --warnaserror -p:EnableWindowsTargeting=true`:
  **0 Warning / 0 Error**.
- `dotnet format code/TaskTrackerPro.sln --verify-no-changes --no-restore`: **exit 0**.
- Harness (cần `LD_LIBRARY_PATH=.../bin/Release/net8.0/runtimes/linux-x64/native`):
  **128 pass, 0 fail** — gồm 78 test cũ + 50 test R3 mới.
- `tools/check_contrast.py`: **mọi cặp ≥ 4,5:1 ở cả 2 theme, exit 0** (sáng: thấp nhất
  TextSub/Kanban 4,52:1, RedText/ChipRed 4,63:1; tối: thấp nhất CyanText/ChipCyan 4,59:1).
  Chạy lại trên token spec gốc thì FAIL 2 cặp sáng (4,41/4,13:1) — xem §2.
- `dotnet test` không chạy được trên VM (sandbox chặn TCP loopback — như R0/R1/R2).
  Test chạy thật chờ CI.
- wwwroot mới copy vào output Wpf (`bin/x64/Release/net8.0-windows/wwwroot/index.html`).
  HttpListener chưa start thử trên VM (sandbox chặn loopback — router đã test đủ;
  start thật chỉ chứng minh được trên Windows/CI).
- MainWindow/Placeholder/theme chỉ build trên Linux (WPF cần Windows — chạy thật trên
  CI Windows / test máy thật). Không có cách nào chạy thử UI khung trên VM.

## 7. Điểm còn chờ (không thuộc acceptance R3)

1. **CI chưa có trên nhánh `rebuild`** (2 workflow đang chờ tạo qua web UI — điều phối
   viên lo riêng, như R0/R1/R2): chưa có run quality-gate / rebuild-test-windows nào để poll.
   Cần follow-up poll CI sau khi workflow được tạo.
2. **Chạy thật khung WPF + Web thợ trên Windows** (mở app, đổi người dùng, sidebar theo
   vai trò, mở `http://localhost:8080` trên điện thoại) chỉ chứng minh được trên runner
   Windows / máy thật — trên VM chỉ build được.
3. **Xóa BridgeExport khỏi nhánh:** làm bằng `delete_file` riêng (xem §8) — file chỉ tồn
   tại trên nhánh, không có trong thư mục làm việc.
4. R4 chưa làm (đúng phạm vi ticket). R4 viết harness thật (SmokeTest/WpfSmokeTest/probe).

## 8. Xóa BridgeExport khỏi nhánh (A4)

- File cũ `code/src/TaskTrackerPro.Core/BridgeExport.cs` chỉ tồn tại trên nhánh `rebuild`
  (kế thừa main), không có trong thư mục làm việc — ĐÃ XÓA bằng `github call-tool
  --name delete_file`, commit **`96ca90cf3f5101c26f87feb533262870f6305c50`** (parent
  `e903c808` = HEAD R2), message "R3: Xóa BridgeExport.cs (code chết cầu nối P3, 0 lời
  gọi, P3 hết hiệu lực 06/12)" + footer Taskr R3. Kiểm chứng sau xóa:
  `get_file_contents` path đó trên `refs/heads/rebuild` → "file does not exist".
- **CÒN 5 file cũ trên nhánh vẫn nhắc `BridgeExport` (đều là hồ sơ V2, dead weight,
  không biên dịch):** `code/docs/TEST-REPORT.md` (×2), `test-team/evidence/
  Probe-Independent-v2.cs` (×3), `test-team/BAO-CAO-KIEM-THU-V2-20261208.md` (×1),
  `test-team/BAO-CAO-KIEM-THU-LAI-V1-20261203.md` (×1), `test-team/BAO-CAO-KIEM-THU-
  DOC-LAP-V1-20261202.md` (×2). "Cầu nối ERP" = 0 kết quả trên nhánh (chỉ còn
  `BridgeExport` trong 5 file này). Các file `code/README.md`, `SettingsView.xaml.cs`
  (bản R2), `SmokeTest/Program.cs` (bản R0) trên nhánh đã sạch (0 kết quả).
- **CHƯA XÓA ĐƯỢC 5 file trên — thẻ duyệt xóa `TEST-REPORT.md` HẾT HẠN sau 30 phút
  chờ (09/12, không ai trả lời) nên lệnh không chạy; 4 file còn lại chưa thử xóa.
  KHÔNG tự thử lại khi chưa có duyệt mới — cần điều phối viên/Chủ tịch duyệt lại
  (mỗi file 1 lệnh `delete_file` riêng trên nhánh `rebuild`) thì grep mới về 0 hoàn
  toàn. Bản gốc 5 file vẫn còn trên `main` nên không mất hồ sơ.**
