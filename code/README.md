# Task Tracker Pro — bản xây lại (nhánh rebuild, v3.0.0)

Khung R0: solution mới (Core + Wpf + tests), 0 tính năng. Xem `../README.md`.

## Số đếm thật (đếm trên đĩa, không ghi từ mong đợi)

- `[Fact]` trong `tests/TaskTrackerPro.Tests`: 34 (R0: 1 AppInfo + R1: 33 = 15 schema + 10 migration + 8 service)
- `Check("` trong SmokeTest / WpfSmokeTest / DashboardWebProbe: 0 (khung rỗng — harness thật ở R4)

## Seam TDD (R0 + R1)

- Test xUnit duy nhất đặt tại seam public API của Core: `AppInfo.Version`.
- R1: seam public API của Core (`AppDb` mở DB + `Models` + 4 service CRUD) + seam
  migration (mở `AppDb` trên file DB 2.1.0 thật, đọc lại bằng SQL).
  Harness chạy trên VM: `LD_LIBRARY_PATH=.../runtimes/linux-x64/native dotnet run
  --project ~/workspace/ttpro-tdd-harness/harness.csproj -c Release --
  code/tests/TaskTrackerPro.Tests/bin/Release/net8.0/TaskTrackerPro.Tests.dll`.
- SmokeTest / WpfSmokeTest / DashboardWebProbe: seam là exit code (0 = khung chạy được).
- Xem chi tiết trong `../docs/HANDOFF-R0.md` + `../docs/HANDOFF-R1.md`.
