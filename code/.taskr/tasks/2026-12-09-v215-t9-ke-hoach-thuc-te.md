# Task: V2-15 T9 — D2: So sánh kế hoạch/thực tế (BĐ5 trong S7 + vạch kế hoạch trong S4)

- **Task ID:** `2026-12-09-v215-t9-ke-hoach-thuc-te`
- **Trạng thái:** `done` (hoàn thành 2026-12-09 ~12:06)
- **Ngày tạo:** 2026-12-09 — **bắt đầu làm:** 2026-12-09 — **hoàn thành:** 2026-12-09
- **Blocked by:** T5 (S4 — thanh tiến độ tổng), T6 (S7 — BĐ5)
- **Blocks:** (không — chỉ T13 rà soát cuối vòng)
- **Repo:** `~/workspace/task-tracker-pro-noi-that/` (TaskTrackerPro — WPF .NET 8 + SQLite)
- **Spec:** `THIET-KE-UI-V2-15.md` §D2 (BĐ5 + S4), §H-6 (nghiệm thu: vạch kế hoạch + cờ Trễ 10pp)

## Request (yêu cầu)

Triển khai D2: so sánh kế hoạch/thực tế cho từng dự án — BĐ5 mới trong S7 (2 thanh/dự án: kế hoạch + thực tế) + vạch kế hoạch trên thanh tiến độ tổng trong S4. Kế hoạch lấy từ baseline S15 đã chốt (bảng `ProjectBaselines` + `GanttService.HasBaseline/SetBaseline` đã có — không tạo bảng mới). Tiền theo dự án KHÔNG làm (hạng 18, V2).

## Acceptance criteria (tiêu chí nghiệm thu)

- [x] **% kế hoạch (công thức chung, 1 chỗ):** % = (hôm nay − ngày bắt đầu kế hoạch) / (ngày kết thúc kế hoạch − ngày bắt đầu kế hoạch), kẹp 0–100%. Ngày bắt đầu/kết thúc kế hoạch của dự án = **min PlannedStart / max PlannedEnd** của các việc có baseline (GanttService đã có). Viết 1 hàm dùng chung cho BĐ5 + S4 (không tính 2 nơi).
- [x] **BĐ5 trong S7:** mỗi dự án có 2 thanh — thanh **kế hoạch** (xám, viền 1px) + thanh **thực tế** (cyan). Chú thích "■ Kế hoạch ■ Thực tế" 13px TextSub. Dự án chưa chốt kế hoạch → dòng "Chưa chốt kế hoạch." (13px TextSub) thay cho 2 thanh. **Cờ "Trễ"** (RedText) bên cạnh tên dự án khi thực tế chậm hơn kế hoạch **> 10pp** (cùng ngưỡng cờ Trễ Gantt V2).
- [x] **S4:** thanh tiến độ tổng có **vạch kế hoạch** (đánh dấu % kế hoạch trên thanh) + dòng "% kế hoạch" 13px TextSub + cùng cờ "Trễ" > 10pp.
- [x] Test xUnit mới (đỏ → xanh) cho phần có logic: % kế hoạch (trước bắt đầu = 0%, giữa kỳ, sau kết thúc = 100%, không baseline = không có %); cờ Trễ (chênh đúng 10pp → không Trễ; 11pp → Trễ). Không test UI bằng xUnit (WpfSmokeTest ở T13).

## Plan (kế hoạch)

1. Đọc GanttService (baseline) + DashboardView (BĐ5) + ProjectOverviewView (thanh tổng S4) hiện có.
2. Viết hàm % kế hoạch dùng chung (Core hoặc DashboardService).
3. BĐ5 trong S7: 2 thanh/dự án + chú thích + "Chưa chốt kế hoạch" + cờ Trễ > 10pp.
4. S4: vạch kế hoạch + % kế hoạch + cờ Trễ.
5. Test xUnit đỏ trước (% kế hoạch + cờ Trễ), rồi code cho xanh.

## Checklist

- [x] Hàm % kế hoạch dùng chung (min PlannedStart / max PlannedEnd từ baseline)
- [x] DashboardView: BĐ5 (2 thanh/dự án + chú thích + chưa chốt + cờ Trễ > 10pp)
- [x] ProjectOverviewView: vạch kế hoạch + % kế hoạch + cờ Trễ
- [x] Test xUnit mới: % kế hoạch + cờ Trễ (đỏ → xanh)
- [x] Build 0/0 + format đạt (chạy lại sau mỗi lát)

## Notes (ghi chú)

- Không làm trong ticket này: tiền theo dự án (hạng 18, V2 — không code), thay đổi baseline S15 (đã có), đổi ngưỡng cờ Trễ (giữ 10pp V2).
- "Chưa chốt kế hoạch" chỉ hiện khi dự án không có baseline nào (`HasBaseline` = false).
- Điểm cần Giám đốc chốt: **% thực tế dùng làm cờ Trễ khác nhau giữa S4 và BĐ5** (kế thừa từ T5/T6, không phải do T9 tạo ra). S4 dùng `GetProjectStats.Percent` = việc xong / TỔNG việc (kể cả việc Hủy); BĐ5 dùng việc xong / tổng việc KHÔNG tính Hủy. Cờ Trễ ở mỗi màn so với đúng % thực tế màn đó đang hiện (nhất quán trong màn), nhưng 1 dự án có việc Hủy có thể Trễ ở S4 mà không Trễ ở BĐ5 (hoặc ngược lại). Nếu muốn đồng nhất thì đổi S4 sang công thức BĐ5 — cần Giám đốc quyết.
- Vạch kế hoạch S4 đặt bằng 2 cột star (kế hoạch / còn lại) nên không cần đo chiều rộng thật của thanh; vạch cao 14px, thanh cao 10px (theo §C S4 — thanh cũ cao 6px đã nâng lên 10px).
- BĐ5: đầu dòng mỗi dự án hiện thêm "· KH {n}%" (13px TextSub) cạnh % thực tế; bảng in/xuất báo cáo BĐ5 thêm cột "Kế hoạch" (chưa chốt → "Chưa chốt") để bản in khớp màn hình.
- Trong lúc làm: build test từng đỏ 1 lần do file test của T10 (chạy song song) chưa có `UpdatePriority` — T10 đã xong sau đó, build lại xanh; không sửa file của T10.

## Verification (kiểm chứng)

- Build toàn solution: `dotnet build TaskTrackerPro.sln -c Release -p:EnableWindowsTargeting=true` → **0 Warning / 0 Error**.
- `dotnet format --verify-no-changes --no-restore` → exit 0 (chỉ cảnh báo đã biết "Required references did not load for TaskTrackerPro.Wpf" trên Linux).
- xUnit qua harness `~/workspace/ttpro-tdd-harness/`: test mới `V215T9PlanVsActualTests` **11 pass / 0 fail** (viết đỏ trước: 20 lỗi biên dịch thiếu API, rồi code cho xanh); toàn bộ test **146 pass / 0 fail** (chạy 1 tiến trình, ~266 giây).
- WPF chỉ build trên Linux, KHÔNG chạy thật — BĐ5/S4 chưa kiểm bằng mắt trên Windows; WpfSmokeTest ở T13.

## Commits

- (Repo chưa lên git trong vòng này — chỉ trên đĩa, KHÔNG đẩy main.)

## Completion summary (tóm tắt hoàn thành)

- Hàm dùng chung (1 chỗ): `GanttService.PlannedPercentForRange(baselines, today)` (static, null khi không có baseline) + `ProjectPlannedRange(projectId)` (min PlannedStart / max PlannedEnd từ `ProjectBaselines`) + `ProjectPlannedPercent(projectId, today?)`; tái dùng `PlannedPercent`/`FlagOf` đã có (ngưỡng Trễ 10pp V2), không tính lại ở 2 nơi.
- BĐ5 (S7, `DashboardView.RenderChart5`): mỗi dự án có thanh kế hoạch xám viền 1px + thanh thực tế cyan; đầu dòng thêm "· KH {n}%"; cờ "Trễ" RedText cạnh tên khi `Flag == Late`; chưa chốt baseline → chỉ thanh thực tế + dòng "Chưa chốt kế hoạch." 13px TextSub; chú giải "■ Kế hoạch ■ Thực tế" 13px TextSub dưới biểu đồ. `DashboardService.ProjectProgress` thêm `PlannedPercent`/`HasBaseline`/`Flag`.
- S4 (`ProjectOverviewView`): thanh tiến độ tổng cao 10px có vạch kế hoạch (Border 2px, màu TextMain) + dòng "· Kế hoạch {n}%" 13px TextSub + cờ "· Trễ" RedText khi `FlagOf` = Late; chưa chốt → "· Chưa chốt kế hoạch.".
- Test mới: `tests/TaskTrackerPro.Tests/V215T9PlanVsActualTests.cs` (11 test: % kế hoạch 0%/50%/100%/không baseline/min-max, cờ Trễ đúng 10pp → không Trễ / 11pp → Trễ, BĐ5 có/không baseline/đúng tiến độ).
- Điểm mở: % thực tế S4 vs BĐ5 khác mẫu số khi có việc Hủy — xem Notes, cần Giám đốc chốt.
