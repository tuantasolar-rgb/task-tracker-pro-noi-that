# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Sửa crash triệt để cho 1.2.2 (ViewHelper + MainWindow + WpfSmokeTest + CI Verify)

> **Kết luận: ĐẠT — đủ điều kiện đóng gói 1.2.2.**
> **Ngày kiểm:** 07/12/2026 (sáng). **Người kiểm:** Phòng Kiểm thử độc lập.
> **Bối cảnh:** log 1.2.1 Trần gửi sáng 07/12 đã tìm ra lỗi gốc: `ViewHelper.cs` dòng 87 gán `left` làm con của `header` (biến chết), dòng 91 gán lại `left` cho `top` → InvalidOperationException "already the logical child" mỗi khi TodayView có việc để hiện (crash 04/12, 06/12, 07/12 08:34:06). Đội Code sửa triệt để + thêm test hồi quy + bổ sung CI Verify mở app thật.

## 1. Đọc code — sửa đúng 2 lỗi, không còn chỗ gán 1 element vào 2 cha

### 1.1 Lỗi gốc: ViewHelper.cs — ĐÃ SỬA ĐÚNG

- Diff với commit 1.2.1 (`258763f4`): **đúng 1 dòng bị xóa** — `var header = new StackPanel { Orientation = Orientation.Horizontal, Children = { left } };` — thay bằng chú thích giải thích. Không còn dòng nào khác đổi trong file.
- Sau sửa: `left` chỉ được gán 1 lần duy nhất (`top.Children.Add(left)`); `titleRow`/`sub`/`meta` mỗi cái chỉ vào `left` 1 lần; `top` vào `body` 1 lần; `body` là `Child` của `card` 1 lần. Không còn đường nào gán 1 element vào 2 cha trong `TaskRow`.
- Khớp đúng chữ ký crash trong log 1.2.1 (TargetInvocationException → InvalidOperationException khi tạo MainWindow qua StartupUri → TodayView.Refresh → TaskRow) và giải thích vì sao CI không bắt được: selfcheck không tạo MainWindow, DB mới không có việc để hiện nên `TaskRow` không bao giờ chạy.

### 1.2 Phòng thủ NRE: MainWindow.xaml.cs — ĐÃ SỬA ĐÚNG

- Diff với `258763f4`: ctor thay 3 dòng gán trực tiếp bằng `RefreshUserPicker()`; thêm phương thức `RefreshUserPicker()` có guard null (`UserPicker is null || AppState.Tasks is null` → ghi log rõ bên nào null rồi bỏ qua, app vẫn mở); `RefreshAll()` cũng gọi `RefreshUserPicker()` trước.
- Đúng như mô tả: lỗi thoáng qua 1 lần (08:34:01, bản 1.2.1), không có đường code xác định; guard không giấu lỗi thật (Tasks null vẫn lộ ở `Show()` ngay sau đó). `App.LogStartupError` không bao giờ ném lỗi.

### 1.3 Quét lại toàn bộ Views — KHÔNG còn lỗi gán 2 cha

- Quét bằng script qua mọi file `*.xaml.cs` trong `Views/` + `MainWindow.xaml.cs`, tìm mọi biến được gán làm con ở 2 chỗ: **4 ứng viên, cả 4 đều không phải lỗi**:
  - `DashboardView`: `line`/`row` xuất hiện 2 lần nhưng ở 2 phương thức khác nhau (`RenderChart4` vs `RenderChart5`), mỗi lần là biến mới trong vòng lặp của riêng phương thức đó.
  - `MainWindow`: `_list` gán cho `MainContent.Content` ở 2 chỗ (`Show("List")` và `ShowList`) — cùng 1 cha, ở 2 thời điểm điều hướng khác nhau; gán lại cùng cha là hợp lệ, không ném lỗi (đã chạy thật từ 1.0.0).
- `TaskDetailView:117` (đội đã rà, phòng kiểm lại): `cell = new StackPanel { Children = { img, cap, delBtn } }` — mỗi element tạo mới trong vòng lặp, gán 1 lần; `cell` vào `thumbs` 1 lần; `thumbs` vào `group` 1 lần. Sạch.

### 1.4 Test hồi quy mới: tests/WpfSmokeTest/ — ĐÚNG THIẾT KẾ, ĐÚNG LOGIC

- `WpfSmokeTest.csproj`: `net8.0-windows`, `UseWPF`, tham chiếu đúng `TaskTrackerPro.Wpf.csproj`.
- `Program.cs` (5 check): chạy trên luồng STA riêng, không mở cửa sổ; DB tạm trong `%TEMP%`, dọn trong `finally`; thoát 0 + ghi "SKIP" trên hệ không phải Windows.
- **Đã đối chiếu logic dữ liệu với `TaskService.TodayFor`:** kỳ vọng quá hạn=1 / hôm nay=1 / sắp tới=2 là ĐÚNG — `TodayFor` cố tình cộng mọi việc Chờ nghiệm thu vào Upcoming (có chú thích trong code), nên việc chờ nghiệm thu hạn +10 ngày vẫn nằm trong Upcoming. `ForceStatus` có thật; `SampleDataService` chấp nhận `placeholderImage = null` (chỉ dùng khi tạo đợt mẫu, test không tạo).
- 5 check bao đúng đường crash: TaskRow với việc quá hạn / việc có checklist + nút hành động / việc chờ nghiệm thu hạn xa; `TodayView.Refresh` với việc thật ở cả 4 nhóm; `MainWindow` ctor với việc thật (Show "Today" ngay trong ctor).

### 1.5 Workflow CI — ĐÃ SỬA ĐÚNG (trên GitHub, commit c236675a)

- Đọc trực tiếp file `.github/workflows/build-installer.yml` trên main (commit mới nhất chạm workflow: `c236675a` "Workflow: them WpfSmokeTest + mo app that vao Verify [skip ci]", 07/12 02:06 UTC): diff với bản local chỉ có **đúng 2 chèn** như Giám đốc đã nói:
  1. Bước "WPF smoke test (Windows, co viec that)" ngay sau bước SmokeTest: `dotnet run --project code/tests/WpfSmokeTest -c Release --nologo`.
  2. Khối mở app thật 15 giây trong bước Verify: xóa log lỗi cũ → chạy `app\TaskTrackerPro.exe` thật → đợi 15 giây → FAIL nếu có file `ttpro_startup_error.log` mới HOẶC process đã thoát → tắt app → đợi 3 giây. Chú thích trong workflow ghi rõ bẫy MessageBox giữ process sống nên chỉ kiểm `HasExited` là không đủ.
- Lưu ý: file workflow trên đĩa local vẫn là bản 1.2.1 (sửa qua web UI nên chỉ có trên GitHub). CI đóng gói chạy workflow trên GitHub nên không ảnh hưởng lần đóng gói 1.2.2; Đội Code nên đồng bộ về đĩa cho khớp.

## 2. Chạy lại — không hồi quy

| Hạng mục | Kết quả |
|---|---|
| Build WPF Release | **Build succeeded — 0 warning / 0 error** |
| Build WpfSmokeTest | **Build succeeded — 0 warning / 0 error** |
| SmokeTest | **111/111 PASS** (0 FAIL) |
| DashboardWebProbe | **27/27 PASS** (0 FAIL) |
| WpfSmokeTest chạy thật | **CHƯA CHẠY ĐƯỢC trên VM Linux** — xem §3 |

## 3. WpfSmokeTest chưa chạy thật được trên VM Linux — ghi rõ

- Chạy `dotnet run --project tests/WpfSmokeTest` trên VM: apphost từ chối chạy — `You must install or update .NET to run this application. Framework: 'Microsoft.WindowsDesktop.App', version '8.0.0' (x64)... No frameworks were found.` (mã thoát 150). Đây là hành vi đúng (WPF chỉ chạy trên Windows), không phải lỗi test.
- Lần chạy thật đầu tiên của WpfSmokeTest là **CI ở lần đóng gói 1.2.2** (bước mới trong workflow, §1.5). Nếu bước đó đỏ thì đóng gói dừng lại đúng như thiết kế — đó chính là chốt chặn mới.
- Phòng đã kiểm được trên VM: build 0/0 + logic dữ liệu của test đúng (§1.4). Phần render thật (TaskRow/TodayView/MainWindow trên Windows) chỉ CI mới trả lời được.

## 4. Phạm vi đổi — đúng 4 nhóm, không đụng releases/ hay file phiên bản

- File đổi sau giờ đóng gói 1.2.1: `code/src/TaskTrackerPro.Wpf/Views/ViewHelper.cs`, `code/src/TaskTrackerPro.Wpf/MainWindow.xaml.cs`, `code/tests/WpfSmokeTest/WpfSmokeTest.csproj`, `code/tests/WpfSmokeTest/Program.cs` (+ workflow trên GitHub, commit `c236675a`).
- `releases/` vẫn chỉ có v1.0.0–v1.2.1; không file phiên bản nào đổi; không đụng `packaging/`, không đụng Core/Web.

## 5. Ghi nhận nhỏ (không FAIL, không chặn đóng gói)

- **N2 — `DockPanel.SetDock` thừa trong `ViewHelper.TaskRow` (có từ 1.0.0, không phải lỗi mới):** dòng `DockPanel.SetDock(StatusChip(t.Status), Dock.Right)` tạo 1 chip rồi set Dock cho nó, nhưng chip đó không bao giờ được thêm vào cây; chip được thêm là 1 `StatusChip` khác tạo ở dòng sau, không có Dock (mặc định Left). Chỉ là lãng phí 1 object + chip nằm bên trái thay vì bên phải như ý định — không crash, không ảnh hưởng chức năng. Sửa ở vòng polish sau, không sửa trong bản 1.2.2 để giữ phạm vi sửa crash gọn.

## 6. Đề nghị

**Đủ điều kiện đóng gói 1.2.2** theo quy trình 1.2.1. Sau khi CI xanh, Kiểm thử độc lập sẽ kiểm chứng bộ cài 1.2.2 như các vòng trước rồi mới trình Chủ tịch test máy thật (lần này app phải mở được ngay, không còn crash khi mở).

## 7. Bằng chứng kèm theo

- `test-team/evidence/smoketest-111-20261207-122.log` — SmokeTest 111/111.
- `test-team/evidence/dashboard-web-probe-27-20261207-122.log` — DashboardWebProbe 27/27.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 07/12/2026.*
