# Báo cáo cuối việc 92 — Đóng gói Task Tracker Pro 2.1.0

Ngày báo cáo: 09/12/2026. Phòng Code, công ty Nội thất.

## 1. Kết quả

**ĐÓNG GÓI XONG.** CI lần 11 xanh. Receipt commit `185c1d1c` (bot 14:10:02 giờ VN 09/12/2026).
Installer `CaiDat-TaskTrackerPro-v2.1.0.exe`, 53.446.252 byte,
SHA256 `8EBA59D5D12C4635C409FF7AC08D853FC7199F611753DCEEFBA6A202589F0080`,
publish 484 file, build `dotnet publish win-x64 self-contained (.NET 8) + Inno Setup 6`.
Đủ 6 file ở `releases/v2.1.0/` local: BUILD-RECEIPT.md, CHECKLIST.md,
CaiDat-TaskTrackerPro-v2.1.0.exe, HUONG-DAN.md, SHA256SUMS.txt, publish-manifest.txt (484 dòng).

Kiểm chứng bộ cài việc 109: **ĐẠT** — đủ điều kiện trình Chủ tịch cài và test máy thật.
Bản 2.1.0 đã trình Chủ tịch 14:23 ngày 09/12/2026. ĐẠT cuối cùng chỉ sau khi Trần test máy thật.

## 2. Các commit chính

- Workflow 2.1.0: `54178f27` (07:32 09/12, `[skip ci]`, blob `3d3a5e12` khớp đĩa).
  Nâng cơ học 2.0.2→2.1.0, không thêm bước CI. Đẩy qua GitHub web UI vì App không có
  quyền `workflows` (đẩy cây chứa `.github/workflows/*` qua API lỗi 403).
- Code V2-14 lần đầu: `8a88424f` (07:44 09/12, 26 file, blob khớp 26/26).
- Fix thiếu 4 file: `eb909751` (08:39 09/12, Models.cs, AppDb.cs, App.xaml.cs, MainWindow.xaml).
- Ba file version đã nâng trước khi đẩy: `TaskTrackerPro.iss` (4 chỗ),
  `CHECKLIST.md`, `HUONG-DAN.md` (16 màn → 17 màn, thêm Zalo Hub + Tính nhanh vật tư).

## 3. Lịch sử 11 lần CI (run ID làm định danh)

### Lần 1 — run 48198676005, commit 8a88424f, 07:44
Quality-gate đỏ, build skip. 28 lỗi `CS0246` thiếu `ZaloGroup`, `ZaloMemberRole`,
`ZaloMessage`, `ZaloMessageKind`, `ReminderLog`, `ReminderLogKind`, `ZaloGroupMember`.
Nguyên nhân: sót 4 file khi đẩy. Sửa: `eb909751`.

### Lần 2 — run 48206626934, commit eb909751, 08:39
Quality-gate xanh 2m01s; build cancelled 15m04s (chạm giới hạn job 15 phút);
WPF smoke test chạy 14m02s rồi bị hủy. 12 PASS rồi FAIL check T3 bấm mẫu:
`InvalidOperationException: Bam mau phai ghi 1 dong ReminderLog` — assert so
`ReminderLog.Summary` với toàn bộ text mẫu 118 ký tự, trong khi spec V2-14-1 quy định
Summary là dòng đầu tối đa 80 ký tự (lỗi test, không phải lỗi sản phẩm) — và treo ở
check quản lý mẫu T3 sau đó (`ShowDialog` không ai đóng; `Main()` dùng `t.Join()`
không timeout). Sửa: fix2 `26d7ca77` (assert Summary theo bản cắt 80 ký tự; assert
chỉ log mới nhất; helper `CloseOpenWindows` + finally đóng hộp; watchdog 5 phút).

### Lần 3 — run 48214978239, commit 26d7ca77 (fix2), 09:40
Quality-gate xanh 2m13s; build fail 6m25s; WPF 5m09s, 10 PASS rồi
`WPF SMOKE TEST: TIMEOUT sau 5 phut` ở check tạo nhóm Zalo. Nguyên nhân: **deadlock
do chính fix2 gây ra** — `CloseOpenWindows` dùng `Dispatcher.Invoke` đồng bộ sau khi
driver đã bấm nút đóng hộp; vòng dispatcher lồng nhau đã thoát nên Invoke chờ mãi.
Sửa: fix3 `8ece7455` (Invoke → BeginInvoke).

### Lần 4 — run 48217028845, commit 8ece7455 (fix3), ~10:00
Quality-gate xanh 2m08s; build fail 6m32s; WPF 5m12s, 13 PASS rồi TIMEOUT ở check
quản lý mẫu T3. Nguyên nhân: nút "+ Thêm mẫu mới" và "Sửa" mở hộp con bằng
`ShowDialog()`; driver bấm bằng `Dispatcher.Invoke` đồng bộ nên chờ hộp con đóng
trong khi chính driver là luồng duy nhất lái hộp con đó — deadlock xác định.
Sửa: fix4 `658490a4` (helper `ClickAsync`: tìm nút bằng Invoke, bấm bằng BeginInvoke).

### Lần 5 — run 48219696113, commit 658490a4 (fix4), 10:17
Quality-gate xanh 1m59s; build fail 5m56s; WPF 5m05s, 15 PASS rồi TIMEOUT ở check
T4 hộp báo cáo tiến độ. Nghi ngờ: `ViewHelper.Run` bắt exception và hiện MessageBox
modal, driver và luồng chính đều kẹt. Sửa: fix5 `bf8aded7` (chó canh MessageBox chạy
trên luồng riêng, đóng cửa sổ Win32 lớp `#32770` tiêu đề "Task Tracker Pro" bằng
PostMessage WM_CLOSE mỗi 500ms; `Check()` in `START` trước mỗi check; trace T4).

### Lần 6 — run 48223082741, commit bf8aded7 (fix5), 10:47
Build fail 1m30s; WPF 16s, **5/43 FAIL**, 38 PASS, không TIMEOUT. T4 PASS cả 2 lượt.
5 FAIL:
1. T5 BomView S13 nhập % chung: `KeyNotFoundException: key '11'` — `QuoteService.CreateProjectFromQuote`
   tra `groupTasks[taskId]` bằng Id việc trong khi dict key theo GroupId (lỗi sản phẩm).
2. T5 tạo phiếu lần 2: hệ quả của (1) — nút "Tạo phiếu XK" mờ đúng vì chưa có dự án.
3. S7 polish: `Thieu tom tat BĐ1` — check hardcode số đếm trên DB dùng chung (lỗi test).
4. T6 KPI: `Tho khong duoc thay hang KPI` — chưa rõ gốc lúc đó.
5. T7 nav: `Tho khong duoc thay muc Bao gia` — chưa rõ gốc lúc đó.
Sửa: fix6 `7a9baf2e` (tra việc trực tiếp `_svc.GetTask(taskId)!`, bỏ dict `groupTasks`;
chặn `UserPicker.SelectionChanged` tái nhập bằng cờ `_refreshingUserPicker`;
S7 tính kỳ vọng BĐ1–BĐ6 từ `DashboardService.GetDashboard`; trace T6/T7).

### Lần 7 — run 48226166322, commit 7a9baf2e (fix6), 11:16
Quality-gate xanh 2m02s; build fail 6m16s; WPF 5m09s TIMEOUT ở T4 lượt Hủy
(chỉ tới "bam nut dong hop" rồi kẹt). Không chứng minh được fix6 sửa xong 5 FAIL
(run treo trước T5/T6/T7). Giả thuyết: cú bấm đóng hộp bằng Invoke đồng bộ kẹt khi
vòng dispatcher lồng nhau thoát quanh cú bấm. Sửa: fix7 `0d02f4cc` (5 finally đổi
nút đóng hộp sang BeginInvoke + helper `ClickClose` chờ sự kiện `Closed` 10s).

### Lần 8 — run 48239024502, commit 0d02f4cc (fix7), 12:58
Quality-gate xanh 2m04s; build fail 6m11s; WPF 5m07s TIMEOUT; 15 PASS; treo ở
pha kiểm tra lần mở thứ hai của T4 (chưa tới cú bấm đóng hộp). Nguyên nhân:
`CloseOpenWindows` BeginInvoke bắn-quên đóng nhầm hộp vừa mở ở lần mở sau →
`ShowDialog` trả về → luồng chính kẹt ở `GetResult()`. Cùng gốc giải thích run #37
và #38, chỉ khác thứ tự race. Sửa: fix8 `f4af464c` (bỏ `CloseOpenWindows`; helper
`CloseDialog` đóng đúng instance đã lái + chờ sự kiện `Closed` của đúng instance
đó tối đa 10s, hết hạn ném `TimeoutException`; áp 6 driver).

### Lần 9 — run 48243036524, commit f4af464c (fix8), 13:24
Quality-gate xanh 1m58s; build fail 1m18s; WPF 16s, **4/43 FAIL**, 39 PASS,
không TIMEOUT. T4 PASS cả 2 lần mở. 4 FAIL:
1. T5 tạo phiếu: kỳ vọng "1 vật tư thiếu" sai — tồn 100 ≥ nhu cầu 12 nên shortage = 0 (lỗi test).
2. S7 polish BĐ5: hardcode 1 dòng, DB dùng chung có 4 dự án nên 4 dòng là đúng (lỗi test).
3. T6 KPI: `Tho khong duoc thay hang KPI` — chưa rõ gốc, thêm trace.
4. T7 nav: `Tho khong duoc thay muc Bao gia` — chưa rõ gốc, thêm trace.
Sửa: fix9 `e8c3d8f9` (kỳ vọng T5 tính từ `PlanSlips(q.Id, 20)`; BĐ5/BĐ4 từ
`dashData.ByProject.Count` / `dashData.WaitingTop.Count` + guard ≥ 1 dòng;
trace T6/T7 chi tiết: AppState.Tasks.CurrentUser vs svc.CurrentUser,
ReferenceEquals, UserPicker.SelectedItem).

### Lần 10 — run 48246334565, commit e8c3d8f9 (fix9), 13:45
Quality-gate xanh 1m43s; SmokeTest PASS; build fail 1m28s; WPF 17s,
**2/43 FAIL**, 41 PASS, không TIMEOUT, không watchdog, không TimeoutException
(bản log ổn định, đọc lại 3 lần khớp; lần đọc đầu hiện bản cache cũ có dòng
TIMEOUT nhưng bước WPF chỉ chạy 17s nên TIMEOUT 5 phút là không thể).
T5 tạo phiếu PASS, S7 polish PASS. Chỉ còn T6/T7. Trace chứng minh gốc:
`AppState.Tasks.CurrentUser = Quản lý (Id=1)`, `svc.CurrentUser = Thợ`,
`sameTasks=False`. `DashboardView.RenderKpis` (dòng 205) và `MainWindow` (dòng 45)
đều đọc `AppState.Tasks.CurrentUser` — app thấy Quản lý nên KpiGrid/nav hiện
Visible là **hành vi đúng của sản phẩm**; test đặt người dùng Thợ lên `svc` cục bộ
(TaskService mới tạo ở dòng 817), không phải instance các view đọc. Check T2 dùng
đúng `AppState.SwitchUser` (dòng 918) đã PASS, chứng minh đường đổi người dùng của
sản phẩm chạy đúng. Kết luận: **lỗi test (sai instance), không phải lỗi sản phẩm,
không phải driver treo.** Sửa: fix10 `16f428e5` (đặt người dùng lên
`AppState.Tasks.CurrentUser`, 1 file test).

### Lần 11 — run 48248938441, commit 16f428e5 (fix10), 14:10
**XANH.** Quality-gate xanh; SmokeTest PASS ("TẤT CẢ PASS"); WPF smoke test
**43/43 PASS**, không FAIL, không treo. Receipt commit `185c1d1c`.

## 4. Đối chiếu bộ cài (Phòng tự làm, không tin theo lời đội)

- Tải exe từ GitHub Release `v2.1.0` về, tính lại đúng 53.446.252 byte và SHA256
  khớp đúng receipt + SHA256SUMS.txt.
- Lưu ý: SHA256SUMS.txt có BOM UTF-8 ở đầu file nên `sha256sum -c` báo lỗi định
  dạng — Phòng đã so chuỗi hash trực tiếp, khớp; không phải lỗi hash.
- `publish-manifest.txt` 484 dòng, khớp receipt "Publish files: 484".
- Việc 109 kiểm chứng bộ cài: đọc log CI trực tiếp đủ 4 dòng (xUnit 51/51,
  WPF 43 check, SmokeTest TẤT CẢ PASS, SELFCHECK OK + INSTALL VERIFY OK — cài
  exit 0, app chạy 15 giây, 249 file, gỡ xong); manifest 484 file, hash đổi đúng
  5 file app giải thích đủ theo V2-14 T1–T7; 16/16 file nguồn commit 16f428e5 đủ
  marker V2-14, 0 marker V2-15-only; exe Inno Setup 6.7.0, VersionInfo 2.1.0.0;
  HUONG-DAN đúng 17 màn.

## 5. Điểm phải nêu

- Đã đẩy **7 file test xUnit mới thay vì 6** (ghi "6 file" nhưng đẩy đủ 7;
  `ZaloGroupDefaultsTests.cs` thuộc T2, thiếu sẽ không đủ 51 test).
- 2 lệch không chặn trình, dọn ở vòng sau: CHECKLIST.md sai tài liệu
  (WpfSmokeTest "36 cũ + 7 mới", đúng 23 cũ + 20 mới; dòng "7 màn WPF" đã lỗi
  thời, đúng 17 màn); BUILD-FAILED.md cũ (run fix9) còn sót trên main.
- Publish rebuild độc lập việc 109 dừng ở bước 2/6 theo quyết Giám đốc (không
  vượt cảnh báo an toàn lần 2) — kết luận "đủ điều kiện trình" đã đứng vững,
  CI đã build từ đúng commit 16f428e5 và chạy đủ test.

## 6. Phạm vi kiểm chứng — VM Linux vs máy Windows thật

- Trên VM Linux chỉ: build toàn solution 0/0, `dotnet format`, xUnit qua harness
  (51 pass), SmokeTest 263/263, DashboardWebProbe 27/27, build WpfSmokeTest 0/0.
  WpfSmokeTest 43 check **chỉ build trên Linux, chưa chạy thật vì WPF cần Windows**;
  CI Windows là nơi đầu tiên các check này chạy thật.
- Trên CI Windows thật: quality-gate, SmokeTest, WpfSmokeTest 43 check, publish,
  cài silent thật, mở app 15 giây, gỡ cài đặt giữ dữ liệu (INSTALL VERIFY OK).
- 6 mục chạy thật trên VM + xem bằng mắt 17 màn để dành máy thật của Chủ tịch.

## 7. Mức độ chứng minh của cơ chế T6/T7

Đã chứng minh bằng trace CI lần 10 (4 dòng trace giống nhau ở mọi lần đọc) +
đối chiếu code trên đĩa (RenderKpis dòng 205, MainWindow dòng 45 đọc
AppState.Tasks.CurrentUser; check T6 dòng 1923, T7 dòng 2056 đặt user lên svc
cục bộ dòng 817; T2 dùng AppState.SwitchUser dòng 918 đã PASS) + CI lần 11 xanh
43/43 sau khi sửa đúng 1 dòng đó. Chưa chứng minh dứt khoát bằng đọc tĩnh là
`StartApp` chạy qua đường nào trong test (test không gọi `Run()` nên `OnStartup`
không nên chạy theo code đọc được) — nhưng hướng sửa không phụ thuộc trigger đó:
test phải đặt user lên instance các view thực sự đọc (`AppState.Tasks`).

## 8. Quyết cho vòng sau (đã thay đổi theo lệnh Chủ tịch 14:32)

Quyết cũ 10:48 ngày 09/12: vòng đóng gói V2-15 thay Inno bằng stub + setup.bat
theo chuẩn nhà — **ĐÃ HỦY** theo lệnh Chủ tịch 14:32 đập xây lại Task Tracker Pro
từ đầu theo bộ quy tắc. Code V2-15 trên đĩa giữ nguyên làm tài liệu tham khảo;
snapshot V2-15 (đã merge fix8+fix9+fix10 + sửa check T13 theo mẫu fix10) được
đẩy lên nhánh `V2-15` làm tài liệu tham khảo cho vòng xây lại (kế hoạch việc 110).
File đĩa V2-15 trước khi merge vẫn mang mẫu `CloseOpenWindows` cũ ở các driver cũ —
bài học đã ghi: driver đóng hộp phải đóng đúng hộp đã lái + chờ sự kiện `Closed`
của đúng hộp đó, timeout 10s, hết hạn FAIL gọn; không dùng BeginInvoke bắn-quên.
