# Task Tracker Pro Nội thất — BẢN XÂY LẠI (rebuild, v3.0.0)

> **Trạng thái:** R3 — Khung app + RBAC nền + hệ thống v3 + Web thợ + dữ liệu mẫu V2.1 (đợt 1, việc 112). Đã xong: MainWindow/sidebar 6 nhóm (5 cũ + Tài chính mới) + màn mở mặc định theo vai trò (Q7) + AppState.Tasks.CurrentUser một nguồn duy nhất + chặn quyền tầng service (Authorization) + ẩn tài chính theo vai trò (K7) + theme v3 sáng/tối (check_contrast ≥ 4,5:1 cả 2 theme) + Web thợ HttpListener 8080 (router test được, wwwroot 1 file) + seed mẫu V2.1 (Nguyễn Văn Mẫu, 120M, 40/40/20) + xóa code chết cầu nối P3 khỏi nhánh. Màn S0–S17 (trừ S6) là placeholder — ticket R5–R17 lấp đầy.
> **Nhánh:** `rebuild` (từ main 2.1.0, commit `185c1d1c`). Không động main, không động nhánh V2-15.
> **Căn cứ:** `../KE-HOACH-XAY-LAI-110.md` (§1 kiến trúc, §4.2 đợt 1, §7-Q1/Q2/Q9) + ticket R0.

## Cấu trúc

```text
TaskTrackerPro.sln               6 project (Core + Wpf + Tests + WpfSmokeTest + SmokeTest + DashboardWebProbe)
code/src/TaskTrackerPro.Core/     .NET 8, không WPF — AppInfo.cs (phiên bản 3.0.0) + Models.cs + AppDb.cs (schema mới v3 + migration 2.1.0) + 4 service CRUD (Supplier/ContractTemplate/Reservation/ChangeOrder) + AppState/TaskState (CurrentUser 1 nguồn) + Authorization/FinanceVisibility/Navigation/MarginFlag + SampleDataV21 + WebApi (HttpListener 8080, router thuần test được)
code/src/TaskTrackerPro.Wpf/     .NET 8 Windows + WPF — App/MainWindow khung v3 + --selfcheck + Views/SettingsView (S6, R2, đã nối WebApi.IsRunning) + Views/PlaceholderView (màn R5–R17) + Themes/ (Light/Dark/Controls, hệ v3)
code/src/TaskTrackerPro.Web/wwwroot/index.html  Web thợ 1 file (7 tab, thẻ số, biểu đồ cột)
tools/check_contrast.py          kiểm tương phản token v3 >= 4,5:1 cả 2 theme
code/tests/TaskTrackerPro.Tests/  xUnit — 78 test: AppInfo.Version = "3.0.0" + 33 test R1 (schema/migration/service) + 44 test R2 (S6), chạy bằng harness reflection trên VM (xem docs/HANDOFF-R2.md §5)
code/tests/SmokeTest/            console skeleton, 0 check (harness thật ở R4)
code/tests/WpfSmokeTest/         WPF skeleton, 0 check (chỉ chạy thật trên Windows; harness ở R4)
code/tests/DashboardWebProbe/    probe skeleton, 0 check (Web viết lại sau; probe thật ở R4)
packaging/                       stub.c + setup.bat + TaskTrackerPro.iss (3.0.0) + build_package.py
tools/restore-app-icon.py        khôi phục app.ico từ packaging/app.ico.b64 (như bước CI)
docs/LICENSES.md                 hồ sơ giấy phép nền tảng + thư viện
docs/HANDOFF-R0.md               bàn giao R0: cơ chế nhánh kế thừa, seam TDD, số đếm
docs/HANDOFF-R1.md               bàn giao R1: schema mới + migration + migration_release_gate
docs/HANDOFF-R2.md               bàn giao R2: S6 Tài chính + vai trò + nhà cung cấp + code-review 2 trục
.github/workflows/              quality-gate.yml + rebuild-test-windows.yml (HỒ SƠ — tạo qua web UI)
```

## Quy tắc nhánh kế thừa (đọc kỹ trước khi thêm file)

Nhánh `rebuild` kế thừa toàn bộ cây main 2.1.0, và công cụ đẩy (`github push-files`)
CHỈ tạo/cập nhật file, KHÔNG xóa file. Vì vậy mọi `.csproj` ở đây dùng
`<EnableDefaultCompileItems>false</EnableDefaultCompileItems>` + liệt kê
`<Compile Include="..."/>` tường minh cho từng file mới: build CHỈ biên dịch code
mới — file `.cs`/`.xaml` cũ còn nằm trong cây nhánh thành dead weight không được
biên dịch, chờ ticket của nó viết lại (ghi đè qua push-files) hoặc xóa dọn ở R23.
KHÔNG tự xóa hàng loạt file cũ trong vòng này.

## Build & chạy (VM Linux, .NET 8.0.428)

```bash
python3 tools/restore-app-icon.py            # khôi phục code/src/TaskTrackerPro.Wpf/app.ico
dotnet format code/TaskTrackerPro.sln --verify-no-changes --no-restore
dotnet build code/TaskTrackerPro.sln -c Release --warnaserror -p:EnableWindowsTargeting=true
dotnet test code/tests/TaskTrackerPro.Tests -c Release --nologo
dotnet run --project code/tests/SmokeTest -c Release --nologo
dotnet run --project code/tests/DashboardWebProbe -c Release --nologo
```

WpfSmokeTest chỉ build trên Linux (WPF cần Windows — chạy thật trên CI Windows).
`dotnet test` không chạy được trên VM do sandbox chặn TCP loopback — kiểm trên CI Windows.

## Đóng gói (Windows)

```powershell
dotnet publish code/src/TaskTrackerPro.Wpf/TaskTrackerPro.Wpf.csproj -c Release -r win-x64 --self-contained true -o publish
# Build stub: cl /O2 packaging\stub.c /Fe:packaging\stub.exe /link /SUBSYSTEM:WINDOWS  (MSVC trên runner)
python packaging/build_package.py            # -> releases/v3.0.0/CaiDat-TaskTrackerPro-v3.0.0.exe
```

Dữ liệu: `%LocalAppData%\TaskTrackerPro\tasktracker.db` + thư mục `Photos\`, `Backups\`
(đường dẫn giữ như bản 2.x để migration R1 đọc được DB cũ).
