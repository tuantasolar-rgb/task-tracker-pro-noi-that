# Handoff — Sửa 2 lỗi CI đợt 1 (việc 112): xUnit NRE race + log WPF không khớp code

Ngày: 09/12/2026. Nhánh `rebuild`. Trạng thái: code sửa xong, đã kiểm trên VM, CHƯA push (chờ push + poll CI).

## 1. Quality-gate: XANH (không động vào nữa)

- Run #2 (48299193283) attempt #1 fail step 5 Format check, log nguyên văn:
  "Unable to locate dotnet CLI. Ensure that it is on the PATH." / exit code 4 —
  KHÔNG phải lỗi format (dotnet CLI không có trên PATH dù step Setup .NET 8 SDK
  báo thành công trong 6s). Attempt #2 sau re-run: XANH (1m0s). Run #1
  (48299072695, commit 8fa3cb0): XANH (1m4s). → Nhất thời, không sửa gì.

## 2. Lỗi xUnit NRE — GỐC ĐÃ CHỨNG MINH + SỬA XONG

- Log CI attempt #2 run 48299193423 step 7: 1/131 test FAIL —
  `R3WebApiTests.StartTask_UnrelatedTho_Forbidden_403`, NRE tại
  `WebApiRouter.Viewer` (WebApi.cs:73) ← ChangeStatus (128) ← Route (45) ←
  test dòng 103. Cùng suite PASS hết ở attempt #1 → flaky.
- Gốc (chứng minh bằng tái hiện trên VM, không đoán): `AppState` là static dùng
  chung cả process; `dotnet test` chạy các class khác collection song song
  (mặc định xUnit); ctor các class R3/R4 đều làm Reset → Initialize → đọc lại
  `AppState.Tasks` (2 lần: `_admin` rồi `_router`). Luồng class khác Reset ở
  giữa → `AppState.Tasks` null đúng lúc capture `_router` → Route → Viewer
  dòng 73 `_tasks.GetUser(id)` NRE.
- Tái hiện (TDD đỏ): stress test mẫu cũ chạy trên VM — 4/4 lần đều ĐỎ, mọi NRE
  đều "at TaskTrackerPro.Core.WebApiRouter.Viewer(...)" (đúng site CI).
- Sửa 2 lớp (không bắt NRE chung chung để giấu lỗi):
  1. `AppState.InitializeForTests(AppDb)` — reset + khởi tạo NGUYÊN TỬ (lock)
     rồi TRẢ VỀ TaskState; 4 class test (R3WebApiTests, R3SampleDataTests,
     R3AppStateTests, R4HarnessTests) capture giá trị trả về 1 lần, không đọc
     lại static ở ctor. Lock cả `Initialize`/`ResetForTests` cùng `_sync`
     (nếu không lock Reset thì helper không nguyên tử được).
  2. `[assembly: CollectionBehavior(DisableTestParallelization = true)]`
     (AssemblyInfo.cs mới) — tắt song song ở mức assembly, vì test body nhiều
     class vẫn đọc static (R3AppStateTests kiểm chính static) nên helper một
     mình không chặn hết race. Fix thực chất dựa vào lớp (2); helper là lớp
     phòng thủ + làm setup từng class tự nhất quán.
  3. Fail-fast ở ctor `WebApiRouter` (review trục Spec): null tasks/db →
     `ArgumentNullException` ngay lúc dựng, không để NRE lọt tới Viewer.
- Test hồi quy mới (R3TestIsolationTests.cs, 4 test): attribute reflection,
  InitializeForTests trả về TaskState đúng DB, guard ctor null,
  stress 12 luồng với helper (siết đúng spec: Route phải trả đúng 403 +
  "Không có quyền", mọi exception đều tính fail).
- Kiểm chứng trên VM (SDK 8.0.428): build toàn solution 0 Warning/0 Error;
  format exit 0; harness xUnit 135 pass, 0 fail (2 lần); SmokeTest 5 pass;
  DashboardWebProbe 3 pass; check_contrast mọi cặp ≥ 4,5:1. [Fact] = 135
  (131 cũ + 4 mới); Check(" trong code = 9; CloseOpenWindows( = 0.
- Code-review 2 trục (skill mattpocock-code-review): Standards 0 vi phạm cứng
  (chỉ smell judgement call: comment race lặp, helper Q trùng — đã gom Q về
  TestDbHelper + rút gọn comment); Spec: đã xử lý hết — siết stress test về
  đúng 403, thêm guard ctor + test, giữ lock (cần cho tính nguyên tử của
  helper), mốc kiểm giờ là 135 (không còn 131).

## 3. Log WPF attempt #1 — KHÔNG KHỚP CODE NÀO, KHÔNG SỬA GÌ PHÍA WPF

- Log step 9 attempt #1: banner "WPF SMOKE TEST - TaskTrackerPro (R0)" +
  NRE tại `TaskTrackerPro.WpfSmokeTest.MainWindow.TryOpenFile()`
  (MainWindow.xaml.cs:40) ← Program.Main() (Program.cs:34). Không có dòng
  [PASS]/[FAIL] nào.
- Kiểm chứng: `TryOpenFile` = 0 kết quả trong cả 2 workspace (rebuild + code cũ
  V2-15); namespace `TaskTrackerPro.WpfSmokeTest` = 0; file
  `code/tests/WpfSmokeTest/MainWindow.xaml.cs` KHÔNG tồn tại trên nhánh rebuild
  (API báo không có file); `WpfSmokeTest.csproj` RootNamespace `WpfSmokeTest`,
  chỉ biên dịch 4 file (Program/CheckRunner/WpfDriver/MessageBoxWatchdog);
  Program.cs trên nhánh (SHA 5f3a55204fe62c65a2e435d3cba14924c34db191) khớp đĩa,
  in banner "(R4)"; Program.cs ở commit R0 (26fca47) cũng là skeleton nhỏ,
  không có TryOpenFile; trang job fetch lại xác nhận job 148286617584 thuộc
  đúng run 48299193423, commit 147722f, step 9, fail 3m47s.
- Kết luận: log step 9 attempt #1 không khớp bất kỳ code nào tìm được — KHÔNG
  sửa code WPF theo phỏng đoán. Sau khi push fix xUnit, CI chạy lại thì step 9
  sẽ chạy thật trên code hiện tại và cho log thật: nếu xanh thì log cũ là
  nhầm/phantom; nếu đỏ lại với cùng trace TryOpenFile thì là vấn đề môi trường
  runner (cần điều tra riêng); nếu đỏ với lỗi khác thì sửa theo log mới.

## 4. File đổi trong vòng này (so với commit b88abb2a, R4)

- `code/src/TaskTrackerPro.Core/AppState.cs` — lock + InitializeForTests.
- `code/src/TaskTrackerPro.Core/WebApi.cs` — guard null ở ctor WebApiRouter.
- `code/tests/TaskTrackerPro.Tests/R3WebApiTests.cs` — ctor capture 1 lần; Q
  dùng chung TestDbHelper.Q (bỏ helper Q riêng).
- `code/tests/TaskTrackerPro.Tests/R3SampleDataTests.cs` — ctor + field `_tasks`.
- `code/tests/TaskTrackerPro.Tests/R3AppStateTests.cs` — ctor dùng helper.
- `code/tests/TaskTrackerPro.Tests/R4HarnessTests.cs` — ctor dùng helper.
- `code/tests/TaskTrackerPro.Tests/TestDbHelper.cs` — thêm `Q()` dùng chung.
- `code/tests/TaskTrackerPro.Tests/AssemblyInfo.cs` (MỚI) — tắt parallelization.
- `code/tests/TaskTrackerPro.Tests/R3TestIsolationTests.cs` (MỚI) — 4 test.
- `code/tests/TaskTrackerPro.Tests/TaskTrackerPro.Tests.csproj` — thêm 2 Compile.

## 5. Việc còn lại

1. Push các file trên lên nhánh `rebuild` (qua GitHub API; không động main,
   không động V2-15, không sửa file workflow qua API) + append sync record.
2. Poll CI tới xanh cả 2 workflow (quality-gate + rebuild-test-windows, tối đa
   45 phút). Nếu đỏ lại: đọc log thật, sửa đúng gốc, push lại, poll tiếp.
3. Chỉ khi cả 2 workflow xanh mới đóng checkbox CI (R0: 6 mục; R4: 2 mục) +
   đóng ticket R3. KHÔNG giao đợt 2 trong việc này.
