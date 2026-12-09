# Task Tracker Pro — bản xây lại (nhánh rebuild, v3.0.0)

Khung R0: solution mới (Core + Wpf + tests), 0 tính năng. Xem `../README.md`.

## Số đếm thật (đếm trên đĩa, không ghi từ mong đợi)

- `[Fact]` trong `tests/TaskTrackerPro.Tests`: 1 (AppInfo.Version = "3.0.0")
- `Check("` trong SmokeTest / WpfSmokeTest / DashboardWebProbe: 0 (khung rỗng — harness thật ở R4)

## Seam TDD (R0)

- Test xUnit duy nhất đặt tại seam public API của Core: `AppInfo.Version`.
- SmokeTest / WpfSmokeTest / DashboardWebProbe: seam là exit code (0 = khung chạy được).
- Xem chi tiết trong `../docs/HANDOFF-R0.md`.
