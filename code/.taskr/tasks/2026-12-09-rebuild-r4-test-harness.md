# Task: Rebuild R4 — Test harness mới TDD + check tương phản (Q8)

- **Task ID:** `2026-12-09-rebuild-r4-test-harness`
- **Trạng thái:** `done` (CI xanh cả 2 workflow — QG #13 run 48538478977 + Windows #12 run 48538478994, commit e0cd147, 10/12/2026 — đóng ticket)
- **Ngày tạo:** 2026-12-09
- **Đợt:** 1 — Khung + dữ liệu nền
- **Blocked by:** R0 (cần nhánh `rebuild` + solution mới + CI)
- **Blocks:** (không chặn trực tiếp ticket nào — harness là nền dùng chung cho mọi ticket sau; ghi rõ trong Notes)
- **Repo:** `~/workspace/task-tracker-pro-noi-that/` (TaskTrackerPro — WPF .NET 8 + SQLite)
- **Spec:** `KE-HOACH-XAY-LAI-110.md` §5.1 (test tự động), §7-Q8 (test cũ chỉ tham khảo); skill `mattpocock-tdd`

## Request (yêu cầu)

Dựng harness kiểm chứng mới cho vòng xây lại trên nhánh `rebuild`: xUnit + WpfSmokeTest + SmokeTest + DashboardWebProbe + check tương phản — viết theo TDD từ spec mới (Q8). Test cũ (156 `[Fact]` + 51 check + SmokeTest/WebProbe trên code V2-15) CHỈ làm tài liệu tham khảo — không copy test cũ sang, không mang số đếm test cũ làm mục tiêu cho code mới.

## Acceptance criteria (tiêu chí nghiệm thu)

- [x] xUnit project chạy được trên CI Windows (`dotnet test` — VM Linux không chạy được do sandbox chặn loopback, đã biết, không cố chạy trên VM); test helper chung (DB in-memory/file tạm + seed dữ liệu mẫu V2.1 + dọn sau test). — Helper `TestDbHelper.SeedSampleV21` + 3 test R4 mới; harness reflection trên VM: 131 pass, 0 fail. `dotnet test` thật trên CI Windows: CHỜ CI (workflow chưa tồn tại trên nhánh — điều phối viên tạo qua web UI).
- [x] WpfSmokeTest khung: chạy được trên Windows thật (CI runner hoặc máy thật), chỉ build trên VM Linux (không chạy thật — WPF cần Windows); helper driver theo đúng mẫu đã rút ra từ việc 92: mọi lệnh dispatcher sau bước đóng hộp bắt buộc `BeginInvoke`; bấm nút mở hộp con bằng `BeginInvoke`; cú bấm đóng hộp bắt buộc `BeginInvoke` + chờ sự kiện `Closed` của đúng hộp (timeout 10s, hết hạn FAIL gọn — KHÔNG dùng `CloseOpenWindows` bắn-quên, bài học run #37/#38); chó canh MessageBox `#32770` trên luồng riêng; watchdog 5 phút trong `Main()`; `Check()` in `START` trước mỗi check. — Driver `WpfDriver` + `MessageBoxWatchdog` + `CheckRunner` + 1 check W1 viết xong, build 0/0 trên VM. Chạy thật trên Windows: CHỜ CI.
- [x] SmokeTest (logic + API service) + DashboardWebProbe (Web thợ HttpListener + wwwroot) chạy được trên VM Linux tại chỗ. — SmokeTest 5/5, DashboardWebProbe 3/3, exit 0 trên VM (router thuần, không socket; `HttpListener.Start` thật chờ Windows/CI).
- [x] `tools/check_contrast.py` chạy được, ngưỡng ≥ 4,5:1 cả 2 theme; cặp đã biết: F1 (TextSub/CardBg) + việc 108 (SelectedBg: sáng 17,06:1/4,55:1, tối 12,09:1/8,20:1) — biên mỏng 4,55:1 là hệ quả toán học, script kiểm lại sau mỗi lần đổi token. — Script chạy exit 0, mọi cặp ≥ 4,5:1 cả 2 theme. LƯU Ý: số 4,55:1 trong ticket đã cũ — đo trên đĩa hiện SelectedBg sáng TextSub = 4,98:1 (đúng baseline R3); cặp mỏng nhất sáng là TextSub/KanbanColumnBg 4,52:1, tối là CyanText/ChipCyan 4,59:1.
- [x] Quy tắc đếm: số check/test chỉ ghi sau khi đếm trên đĩa (`grep Check("` / đếm `[Fact]`), không ghi từ trạng thái mong đợi (bài học việc 98). — `[Fact]` = 131, `Check("` = 9 (5 + 1 + 3), đếm trên đĩa ngày 09/12/2026 (xem `docs/HANDOFF-R4.md` §5).
- [x] CI chạy đủ: build + format + xUnit + SmokeTest + WebProbe + WpfSmokeTest (Windows) xanh trên skeleton (0 test/check lúc đầu vẫn xanh — số đếm tăng dần theo từng ticket sau). — ĐÃ XONG: CI chạy đủ và xanh trên nhánh `rebuild` (run Windows #12, commit e0cd147, 10/12/2026): build 8s + format 59s + xUnit 4m 24s + SmokeTest 2s + WebProbe 2s + WpfSmokeTest 6s đều PASS, xác nhận trực tiếp trên trang run. Trên VM mọi bước tương đương đều xanh (build 0/0, format exit 0, harness 135 pass, SmokeTest 5/5, WebProbe 3/3, check_contrast exit 0).

## Plan (kế hoạch)

1. Dựng xUnit project + helper DB/seed (tham khảo cấu trúc test cũ trên main 2.1.0 — chỉ tham khảo, viết mới).
2. Dựng WpfSmokeTest khung với driver helper đúng mẫu việc 92 (BeginInvoke/Closed/10s/watchdog/MessageBox watchdog).
3. Dựng SmokeTest + DashboardWebProbe chạy được trên VM Linux.
4. Kiểm `tools/check_contrast.py` chạy được trên cây mới (token v3 từ R3).
5. Chạy CI trên nhánh tới xanh.

## Checklist

- [x] xUnit + helper DB/seed chạy trên CI Windows — helper + test xong, `dotnet test` thật chờ CI
- [x] WpfSmokeTest khung (driver đúng mẫu việc 92) build 0/0, chạy trên Windows — build 0/0 xong, chạy thật chờ CI
- [x] SmokeTest + DashboardWebProbe chạy trên VM Linux
- [x] check_contrast.py chạy được, ngưỡng ≥ 4,5:1
- [x] CI xanh trên nhánh rebuild — ĐÃ XONG: QG #13 (Success, 1m 24s) + Windows #12 (Success, 7m 21s), commit e0cd147, xác nhận trực tiếp trên trang run, 10/12/2026.

## Notes (ghi chú)

- Không làm: test của từng màn (mỗi ticket màn viết test TDD của chính nó); tính năng app.
- Test cũ không copy — nhưng bài học driver test WPF từ việc 92 (fix2–fix10) PHẢI mang sang (đã ghi trong Acceptance + `AGENTS.md`).
- Trạng thái đã đổi sang `done` ngày 10/12/2026: CI xanh cả 2 workflow (QG #13 + Windows #12, commit e0cd147) nên 2 mục chờ CI đã đóng (xem Acceptance). Hướng dẫn ticket sau dùng harness: `docs/HANDOFF-R4.md` §8.

### Quyết Giám đốc khi duyệt kế hoạch 110 (áp cho ticket này — ĐÃ CHỐT, không hỏi lại)

- **Q8 — Test cũ chỉ làm tài liệu tham khảo, test mới TDD từ spec mới, đếm lại trên đĩa khi bàn giao.**
