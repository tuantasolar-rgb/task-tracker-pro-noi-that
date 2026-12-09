# Task Tracker Pro — bản xây lại (nhánh rebuild, v3.0.0)

Khung R0: solution mới (Core + Wpf + tests), 0 tính năng. Xem `../README.md`.

## Số đếm thật (đếm trên đĩa, không ghi từ mong đợi)

- `[Fact]` trong `tests/TaskTrackerPro.Tests`: 131 (R0: 1 AppInfo + R1: 33 = 15 schema + 10 migration + 8 service + R2: 44 = 6 settings + 10 lịch thanh toán + 10 vai trò + 4 người dùng + 2 NCC xóa + 8 xem trước/đổi số thành chữ + 4 theme + R3: 50 = 5 AppState + 8 authorization + 5 finance visibility + 7 navigation + 5 tham số + 5 mẫu V2.1 + 15 Web API + R4: 3 = helper seed + đường dẫn tạm duy nhất + dọn file tạm)
- `Check("` trong SmokeTest / WpfSmokeTest / DashboardWebProbe: 9 (SmokeTest 5: S1–S5; WpfSmokeTest 1: W1; DashboardWebProbe 3: P1–P3 — harness thật ở R4)

## Seam TDD (R0 + R1)

- Test xUnit duy nhất đặt tại seam public API của Core: `AppInfo.Version`.
- R1: seam public API của Core (`AppDb` mở DB + `Models` + 4 service CRUD) + seam
  migration (mở `AppDb` trên file DB 2.1.0 thật, đọc lại bằng SQL).
  Harness chạy trên VM: `LD_LIBRARY_PATH=.../runtimes/linux-x64/native dotnet run
  --project ~/workspace/ttpro-tdd-harness/harness.csproj -c Release --
  code/tests/TaskTrackerPro.Tests/bin/Release/net8.0/TaskTrackerPro.Tests.dll`.
- R2: seam public API của Core cho S6 (`AppSettings` ngưỡng biên + `PaymentScheduleSettings`
  + `RoleService`/`UserService` + `SupplierService.Delete` + `ContractTemplatePreview`/
  `NumberToVietnameseWords` + `ThemeSettings`). SettingsView (WPF) chỉ build trên VM
  Linux — hành vi chạy thật chờ CI Windows.
- SmokeTest / WpfSmokeTest / DashboardWebProbe: seam là exit code (0 = mọi check PASS).
- R3: seam public API của Core (`AppState`/`Authorization`/`FinanceVisibility`/`Navigation`
  + tham số S6 + mẫu V2.1) + `WebApiRouter.Route` (không socket) + build WPF.
- R4: harness kiểm chứng mới — xUnit helper `TestDbHelper.SeedSampleV21` + SmokeTest 5
  check + DashboardWebProbe 3 check (chạy được trên VM) + WpfSmokeTest khung driver đúng
  mẫu việc 92 (chỉ chạy thật trên Windows). Hướng dẫn ticket sau dùng harness:
  `../docs/HANDOFF-R4.md` §8.
- Xem chi tiết trong `../docs/HANDOFF-R0.md` + `../docs/HANDOFF-R1.md` + `../docs/HANDOFF-R2.md` + `../docs/HANDOFF-R3.md` + `../docs/HANDOFF-R4.md`.
