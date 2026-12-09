# Handoff R4 — Test harness mới TDD + check tương phản (Q8)

- **Ticket:** `2026-12-09-rebuild-r4-test-harness` (đợt 1, việc 112 — ticket CUỐI đợt 1)
- **Nhánh:** `rebuild` trong repo `tuantasolar-rgb/task-tracker-pro-noi-that`
- **Thư mục làm việc:** `~/workspace/task-tracker-pro-rebuild/` (map 1-1 lên gốc repo khi đẩy)
- **Trạng thái ticket:** pending_confirmation — mọi acceptance ĐÃ kiểm chứng xong trên VM
  TRỪ 2 mục chờ CI (xUnit thật trên Windows + WpfSmokeTest chạy thật + CI xanh — xem §7).
  CI chạy thật vẫn chờ workflow được tạo qua web UI (theo dõi chung từ R0) — không dùng
  CI để chặn ticket này vì task R4 quy định kiểm chứng VM bằng harness + check_contrast.

## 1. File mới / sửa (đẩy lên nhánh `rebuild`)

| File | Nội dung |
|---|---|
| `code/tests/TaskTrackerPro.Tests/TestDbHelper.cs` | Thêm `SeedSampleV21(AppDb)` — helper chung: seed mẫu V2.1 lên DB test đã mở (cần `AppState.Initialize` trước; dọn bằng `DeleteDbFiles` có sẵn) |
| `code/tests/TaskTrackerPro.Tests/R4HarnessTests.cs` | 3 test xUnit mới cho chính helper (xem §3) |
| `code/tests/TaskTrackerPro.Tests/TaskTrackerPro.Tests.csproj` | Thêm `<Compile Include>` R4HarnessTests.cs |
| `code/tests/SmokeTest/Program.cs` | VIẾT LẠI: harness `Check()` thật — 5 check (S1–S5), DB tạm + seed V2.1 + router thuần, exit 1 khi có FAIL |
| `code/tests/DashboardWebProbe/Program.cs` | VIẾT LẠI: probe thật — 3 check (P1–P3), wwwroot thật trong output + router thuần, exit 1 khi có FAIL |
| `code/tests/DashboardWebProbe/DashboardWebProbe.csproj` | Thêm `<Content Include>` copy `wwwroot/index.html` vào output |
| `code/tests/WpfSmokeTest/Program.cs` | VIẾT LẠI: `[STAThread] Main` — watchdog 5 phút + chó canh MessageBox + theme v3 + MainWindow trên DB tạm + 1 check tracer bullet W1 |
| `code/tests/WpfSmokeTest/CheckRunner.cs` | MỚI: `Check()` in START trước mỗi check + đếm PASS/FAIL (bài học run #35) |
| `code/tests/WpfSmokeTest/WpfDriver.cs` | MỚI: driver đúng mẫu việc 92 — `FindNamed`/`FindButton` (Invoke đồng bộ để tìm), `ClickBeginInvoke`, `ClickClose` (BeginInvoke + chờ `Closed` đúng hộp, timeout 10s, ném `TimeoutException`); KHÔNG có `CloseOpenWindows` |
| `code/tests/WpfSmokeTest/MessageBoxWatchdog.cs` | MỚI: chó canh MessageBox `#32770` trên luồng riêng (PostMessage WM_CLOSE, chỉ đóng hộp tiêu đề "Task Tracker Pro") |
| `code/tests/WpfSmokeTest/WpfSmokeTest.csproj` | Thêm `<Compile Include>` cho 3 file mới |
| `code/.taskr/tasks/2026-12-09-rebuild-r4-test-harness.md` | Ticket: tick acceptance + checklist đã kiểm chứng trên VM, trạng thái pending_confirmation (2 mục chờ CI để mở) |
| `docs/HANDOFF-R4.md` | File này |
| `README.md`, `code/README.md` | Cập nhật trạng thái R4 + số đếm (131 test, 9 check) |

## 2. Thiết kế harness

- **Seam (TDD):** public API của Core (xUnit) + exit code của 3 console (0 = mọi check
  PASS, 1 = có FAIL, 2 = watchdog WpfSmokeTest). WpfSmokeTest chạy check trên luồng UI
  qua `Dispatcher.BeginInvoke` (Background) rồi `Shutdown` — check W1 đọc `ScreenTitle`/
  `ContentHost` qua `FindName` (field `x:Name` của MainWindow là internal, assembly khác
  không đọc trực tiếp được).
- **WpfDriver — 4 quy tắc việc 92 (ghi trong header file, ticket sau phải giữ):**
  (1) mọi lệnh dispatcher SAU bước đóng hộp bắt buộc `BeginInvoke` (run #32);
  (2) bấm nút MỞ HỘP CON bắt buộc `BeginInvoke` (run #31/#34);
  (3) cú bấm ĐÓNG hộp bắt buộc `BeginInvoke` + chờ `Closed` của ĐÚNG hộp (10s, hết hạn
  `TimeoutException` FAIL gọn — run #37); KHÔNG dùng `CloseOpenWindows` bắn-quên
  (run #37/#38); (4) TÌM nút thì `Invoke` đồng bộ để báo lỗi ngay, chỉ cú BẤM mới
  `BeginInvoke`.
- **SmokeTest / WebProbe chạy được trên VM:** không mở socket (sandbox chặn loopback) —
  kiểm router thuần `WebApiRouter.Route` (như xUnit R3) + file wwwroot thật trong output.
  `HttpListener.Start` thật chỉ chứng minh được trên Windows/CI (ghi rõ trong header
  probe). SmokeTest S2 kiểm seed V2.1 bằng SQL qua `AppDb.Conn` (KH Nguyễn Văn Mẫu,
  tổng QuoteItems 120M, 3 việc, 3 đợt Percent 40/40/20).
- **Quy tắc đếm (việc 98):** `grep Check("` = 9 đúng bằng số check thật (5 + 1 + 3) —
  3 dòng comment hướng dẫn trong Program.cs ban đầu chứa `Check("` làm grep đếm thừa
  (12) nên đã sửa comment, đếm lại mới ghi. `grep CloseOpenWindows` trong
  `code/tests` = 2 — cả 2 đều là comment "KHÔNG dùng", 0 lần gọi thật.

## 3. TDD — seam + đỏ → xanh thật

- **Lát 1 (xUnit helper):** viết `R4HarnessTests` TRƯỚC → build đỏ thật
  (`CS0117: 'TestDbHelper' does not contain a definition for 'SeedSampleV21'`) → viết
  `SeedSampleV21` (+ thêm `using TaskTrackerPro.Core;` mà file R1 thiếu — build đỏ lần 2
  `CS0246`) → xanh 3/3.
- **Lát 2–4 (SmokeTest / WebProbe / WpfSmokeTest):** test (check) viết trước, code dưới
  test đã có sẵn từ R0–R3 nên check xanh ngay lần chạy đầu — đây là tracer bullet của
  harness, không phải code mới cần đỏ. WpfSmokeTest chỉ build trên Linux (không chạy).
- Tổng 4 lát, mỗi lát build + chạy lại harness ngay sau khi viết.

## 4. Code-review 2 trục (theo skill mattpocock-code-review — 2 pass riêng, không gộp)

### Standards (nguồn: .editorconfig + AGENTS.md + hệ thống v3; thêm smell baseline Fowler)

- **Vi phạm cứng: 0.** `dotnet format --verify-no-changes` exit 0; build 0/0. Mọi file
  `.cs` mới đều có `<Compile Include>` (đã đối chiếu từng file, xem §5); Content wwwroot
  có trong csproj probe. Không động main, V2-15, file R0–R3 (trừ ticket + README).
  Không copy code cũ: driver viết mới từ bài học AGENTS.md (không đọc Program.cs cũ
  của V2-15); chỉ giữ quy ước tên check S/P/W + chữ "START/PASS/FAIL" của khung R0.
  Không vi phạm quy tắc nào trong AGENTS.md (không chạm batch/stub/temp-dir).
- **Judgement call (smell — không phải vi phạm):**
  1. *Duplicated Code* — hàm `Check()` cục bộ lặp ở `SmokeTest/Program.cs` và
     `DashboardWebProbe/Program.cs` (~20 dòng cùng hình). Để nguyên: mỗi project là
     exe độc lập, tách assembly dùng chung cho 20 dòng là speculative.
  2. *Speculative Generality* (bề ngoài) — `WpfDriver.FindButton`/`ClickBeginInvoke`/
     `ClickClose` chưa được check nào gọi (W1 chỉ cần `FindNamed`). Giữ: ticket yêu cầu
     rõ helper driver là deliverable, ticket màn sau dùng ngay.
  3. *Message Chains* — `AppState.Tasks!.CurrentUser` trong check. Đây là thiết kế đã
     chốt (A1: một nguồn duy nhất), chuẩn repo thắng baseline — không phải smell cần sửa.

### Spec (nguồn: ticket R4 + kế hoạch 110 §5.1 + Q8)

- **(a) Yêu cầu còn thiếu / một phần: 3.**
  1. xUnit chạy trên CI Windows (`dotnet test`) — chưa kiểm được: CI chưa tồn tại trên
     nhánh `rebuild` (workflow chờ tạo qua web UI từ R0). Trên VM chỉ kiểm bằng harness
     reflection: 131 pass, 0 fail.
  2. WpfSmokeTest chạy được trên Windows thật — chưa kiểm được: chỉ build trên Linux
     (WPF cần Windows); lần chạy thật đầu tiên chờ CI Windows runner / máy thật.
  3. CI xanh (build + format + xUnit + SmokeTest + WebProbe + WpfSmokeTest) — chờ
     workflow như (1); trên VM mọi bước tương đương đều xanh (xem §5).
- **(b) Scope creep: 0.** `WpfDriver`/`MessageBoxWatchdog`/`CheckRunner` + helper
  `SeedSampleV21` + Content wwwroot đều phục vụ trực tiếp acceptance của ticket.
- **(c) Làm rồi nhưng có vẻ sai: 0.** Ghi chú 1 lệch số: ticket ghi SelectedBg sáng
  "17,06:1/4,55:1" cho TextSub, nhưng đo trên đĩa hiện là **17,06:1/4,98:1** (đúng
  baseline R3 đã kiểm chứng; script in đủ cả 2 theme, exit 0). Số 4,55:1 trong ticket
  đã cũ; cặp mỏng nhất sáng hiện là TextSub/KanbanColumnBg 4,52:1 — vẫn ≥ 4,5:1.

## 5. Số đếm thật (đếm trên đĩa ngày 09/12/2026)

- `[Fact]` trong `tests/TaskTrackerPro.Tests`: **131** (R0: 1; R1: 33; R2: 44; R3: 50;
  R4 mới: **3** = helper seed + đường dẫn tạm duy nhất + dọn file tạm)
- `Check("` trong SmokeTest / WpfSmokeTest / DashboardWebProbe: **9**
  (SmokeTest 5: S1–S5; WpfSmokeTest 1: W1; DashboardWebProbe 3: P1–P3)
- `CloseOpenWindows` trong `code/tests`: **0 lần gọi** (2 kết quả grep đều là comment
  "KHÔNG dùng"); `BeginInvoke` trong WpfSmokeTest: 10 kết quả (driver + Main)

## 6. Kiểm chứng trên VM (Linux, SDK 8.0.428) — kết quả thật

- `dotnet build code/TaskTrackerPro.sln -c Release --warnaserror -p:EnableWindowsTargeting=true`:
  **0 Warning / 0 Error**.
- `dotnet format code/TaskTrackerPro.sln --verify-no-changes --no-restore`: **exit 0**.
- Harness xUnit (`LD_LIBRARY_PATH=.../bin/Release/net8.0/runtimes/linux-x64/native`):
  **131 pass, 0 fail** — gồm 128 test cũ + 3 test R4 mới.
- SmokeTest trên VM: **5 pass, 0 fail, exit 0**.
- DashboardWebProbe trên VM: **3 pass, 0 fail, exit 0** (wwwroot/index.html đã copy
  vào output, đủ 7 tab).
- `tools/check_contrast.py`: **mọi cặp ≥ 4,5:1 ở cả 2 theme, exit 0** (sáng: thấp nhất
  TextSub/Kanban 4,52:1, RedText/ChipRed 4,63:1; tối: thấp nhất CyanText/ChipCyan
  4,59:1; SelectedBg sáng 17,06/4,98:1, tối 12,09/8,20:1 — khớp baseline việc 108
  trừ số 4,55:1 đã cũ, xem §4 Spec (c)).
- `dotnet test` không chạy được trên VM (sandbox chặn TCP loopback — như R0–R3).
  Test chạy thật chờ CI.
- WpfSmokeTest chỉ build trên Linux (WPF cần Windows — chạy thật trên CI Windows /
  test máy thật). Không có cách nào chạy thử UI khung trên VM.

## 7. Điểm còn chờ (không thuộc acceptance đã kiểm chứng trên VM)

1. **CI chưa có trên nhánh `rebuild`** (2 workflow đang chờ tạo qua web UI — điều phối
   viên lo riêng, như R0–R3): chưa có run quality-gate / rebuild-test-windows nào để
   poll. Cần follow-up poll CI sau khi workflow được tạo — lúc đó mới kiểm được
   `dotnet test` thật + WpfSmokeTest chạy thật trên Windows.
2. **Chạy thật WpfSmokeTest trên Windows** (mở app, W1 PASS, watchdog/MessageBox
   watchdog không kích hoạt sai) chỉ chứng minh được trên runner Windows / máy thật.
3. R5–R17 chưa làm (đúng phạm vi ticket). R4 là ticket cuối đợt 1 — điều phối viên làm
   handoff đợt 1 + báo cáo Giám đốc sau vòng này.

## 8. Hướng dẫn ticket sau dùng harness

- **xUnit:** test mới đặt trong `code/tests/TaskTrackerPro.Tests/R<N>*.cs`, dùng
  `TestDbHelper.NewTempPath()` + `new AppDb(path)` + `AppState.Initialize(_db)` rồi
  `TestDbHelper.SeedSampleV21(_db)` khi cần dữ liệu mẫu; `Dispose` phải
  `AppState.ResetForTests()` + `_db.Dispose()` + `TestDbHelper.DeleteDbFiles(_path)`.
  Thêm file vào `<Compile Include>` của `TaskTrackerPro.Tests.csproj`. Chạy trên VM
  bằng harness reflection (xem `code/README.md`); `dotnet test` thật chỉ trên CI.
- **SmokeTest (logic + API, chạy được trên VM):** thêm 1 dòng gọi `Check` trong khối
  try của `Program.cs` — 1 check = 1 hành vi qua public API Core / router. Chạy:
  `dotnet run --project code/tests/SmokeTest -c Release` (cần `LD_LIBRARY_PATH` tới
  `runtimes/linux-x64/native` để load `e_sqlite3`).
- **DashboardWebProbe (Web thợ, chạy được trên VM):** thêm 1 dòng gọi `Check` trong
  `Program.cs` — kiểm wwwroot trong output hoặc `WebApiRouter.Route` (không socket).
  Chạy như SmokeTest với project `DashboardWebProbe`.
- **WpfSmokeTest (chỉ chạy thật trên Windows):** thêm 1 dòng `runner.Check` trong
  `RunChecks` (`Program.cs`). Check màn mới lái hộp thoại thì dùng `WpfDriver`:
  tìm nút bằng `FindButton` (Invoke), bấm bằng `ClickBeginInvoke`, đóng hộp bằng
  `ClickClose` (chờ `Closed` đúng hộp, 10s). KHÔNG dùng `CloseOpenWindows` bắn-quên.
  Chó canh MessageBox + watchdog 5 phút đã có sẵn trong `Main()`. Chỉ build trên VM.
- **Tương phản:** sau mỗi lần đổi token trong `Themes/*.xaml`, chạy
  `python3 tools/check_contrast.py` — exit 1 nếu có cặp nào dưới 4,5:1.
- **Đếm:** chỉ ghi số sau khi đếm trên đĩa (`grep -rh '\[Fact\]'` /
  `grep -rh 'Check("'`); không viết số đếm vào comment chứa `Check("` (làm grep
  đếm thừa — bài học §2).
