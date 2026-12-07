# BÁO CÁO KIỂM CHỨNG BỘ CÀI — Task Tracker Pro v1.2.1 (Inno Setup, build CI mới)

> **Kết luận: ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH TEST MÁY THẬT (chạy lại lấy log chẩn đoán) — nhưng chưa kết luận ĐẠT cuối cùng cho bộ cài.**
> **Ngày kiểm chứng:** 06/12/2026 (chiều, giờ VN). **Người kiểm chứng:** Phòng Kiểm thử độc lập.
> **File được kiểm chứng:** `CaiDat-TaskTrackerPro-v1.2.1.exe` trong `~/workspace/task-tracker-pro-noi-that/releases/v1.2.1/`.
> **Không sửa code, không sửa bộ cài.** Chỉ kiểm chứng độc lập và báo cáo.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| File: dung lượng + SHA256 | **PASS** — 51.453.802 byte, SHA256 `464AEAF7…0DAB`, khớp BUILD-RECEIPT.md (lấy từ GitHub, commit receipt `144ac097`) và SHA256SUMS.txt |
| Định dạng: Inno Setup | **PASS** — Inno Setup 6.7.0, VersionInfo **1.2.1.0** (đọc từ version resource UTF-16LE) |
| Nguồn gốc build | **PASS** — workflow run **47627367338**, commit `258763f4` ("Task Tracker Pro V1.2.1: sua ghi log khoi dong"), receipt commit `144ac097` trên main, 06/12/2026 08:22 UTC |
| Nội dung bộ cài (477 file) | **PASS** — danh sách file khớp 100% với publish-manifest của CI; 467/477 hash khớp với bản publish độc lập build lại trên VM; 10 hash lệch đã giải thích được hết (xem §3). So với 1.2.0: danh sách file giống hệt, chỉ 5 hash nhị phân đổi (xem §2.2) |
| Mã nguồn trong bộ cài | **PASS** — 18 file then chốt (`App.xaml.cs`, `DashboardService.cs`, `DashboardPdf.cs`, `DashboardView.xaml/.xaml.cs`, `MainWindow.xaml/.xaml.cs`, `TaskService.cs`, `WebApi.cs`, `SampleDataService.cs`, `uninstall.bat`, `TaskTrackerPro.iss`, `version.txt`, `HUONG-DAN.md`, `CHECKLIST.md`, `TaskTrackerPro.Wpf.csproj`, `wwwroot/app.js`, `wwwroot/index.html`) của workspace khớp byte với GitHub tại commit `258763f4` |
| FormatExceptionChain có trong bản đóng gói | **PASS** — tên phương thức có trong metadata của `TaskTrackerPro.dll` đã publish; toàn bộ chuỗi định dạng ("Lỗi cấp", "cắt ở cấp 10", "chuỗi lỗi quá dài") có trong binary (tìm bằng byte UTF-16LE — xem §2.5) |
| Phạm vi đổi so với 1.2.0 | **PASS** — trong `code/` chỉ `App.xaml.cs` đổi; `Core` và `Web` không đụng (commit mới nhất chạm tới 2 thư mục này vẫn là `0590dd36`); còn lại chỉ `version.txt`, `.iss`, workflow và tài liệu |
| Script Inno Setup | **PASS** — soát `TaskTrackerPro.iss`: phiên bản 1.2.1; logic lõi giữ nguyên (cài per-user, không SDK/winget/mạng lúc cài, selfcheck + rollback, shortcut qua registry Shell Folders, gỡ giữ dữ liệu) |
| `uninstall.bat` khóa `_is1` | **PASS** — khóa đúng `{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1` (kiểm ở tầng script; chạy thật trên Windows chưa kiểm chứng được) |
| Tài liệu đi kèm | **PASS** — `CHECKLIST.md` có mục "ĐÃ SỬA ở 1.2.1" mô tả đúng sửa ghi log + ghi rõ N1 đã sửa; `HUONG-DAN.md` đã viết **"8 màn"** (N1 đóng), có đường dẫn `startup_error.log`; bản trong `releases/` khớp byte với bản nguồn trong `packaging/` |
| Cài im lặng / gỡ / key uninstall / selfcheck / Web 8080 / shortcut | **CHƯA KIỂM CHỨNG ĐỘC LẬP** — không chạy được bộ cài trên VM này (xem §4). Bằng chứng duy nhất là bước verify của chính CI trên runner Windows (release tồn tại ⇒ bước verify đã qua — không phải kiểm chứng độc lập) |
| **Kết luận** | **Chưa đủ bằng chứng độc lập để đóng dấu ĐẠT cho bộ cài.** Cửa tiếp theo là Chủ tịch chạy lại bản 1.2.1 trên máy thật để lấy log chẩn đoán lỗi gốc — đúng mục đích của bản này. Không chặn việc trình Chủ tịch test; không coi bộ cài đã qua kiểm chứng độc lập. |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 File và nguồn gốc (đối chiếu trực tiếp với GitHub)

- `CaiDat-TaskTrackerPro-v1.2.1.exe`: **51.453.802 byte**, SHA256 `464AEAF74AD5CABA79EDF4897EC2401596FED61A8A8F676D7B39847AEEA10DAB` — tính lại từ file trên đĩa, khớp `SHA256SUMS.txt`.
- `BUILD-RECEIPT.md` lấy từ GitHub (`releases/v1.2.1/BUILD-RECEIPT.md`, ref `main`, commit receipt `144ac097`): ghi run `47627367338`, commit `258763f4448812c7b18118d94bd5d610b841f010`, size `51453802`, SHA256 `464AEAF7…0DAB`, publish files `477`, "dotnet publish win-x64 self-contained (.NET 8) + Inno Setup 6", "KHONG dung: winget / SDK tren may nguoi dung / restore luc cai / mang luc cai". **Khớp toàn bộ với file trên đĩa.**
- Lịch sử commit trên main (qua GitHub): `144ac097` "Build v1.2.1: installer + receipt [skip ci]" ← `258763f4` "Task Tracker Pro V1.2.1: sua ghi log khoi dong" ← `b52b73ba` "Workflow 1.2.1 [skip ci]" ← `63f16d8d` (receipt v1.2.0). Chuỗi này khớp đúng diễn biến đóng gói sáng 06/12 mà Giám đốc đã báo.
- Chuỗi `strings` trên file exe: `Inno Setup Setup Data (6.7.0)`, version resource UTF-16LE `1.2.1` / `1.2.1.0` (`FileVersion`/`ProductVersion`). **Không còn dấu vết của bản 1.2.0 hay bản stub/setup.bat cũ.**
- File exe lớn hơn 1.2.0 đúng **387 byte** — khớp với mức tăng của 1 sửa nhỏ chỉ thêm code ghi log (không thêm thư viện, không thêm file).

### 2.2 Nội dung bộ cài — đối chiếu với publish-manifest của CI và với 1.2.0

- Lấy `publish-manifest.txt` từ GitHub (477 dòng) — **khớp 100% với file manifest trong `releases/v1.2.1/`** (so bằng `diff`, không khác 1 byte).
- So với bản publish độc lập build lại trên VM này (`~/dotnet8/dotnet publish … -r win-x64 --self-contained`, cùng mã nguồn, log trong `evidence/installer-v1.2.1/`):
  - **Danh sách file: 477/477 giống hệt nhau**, không thiếu, không thừa.
  - **467/477 hash khớp byte-for-byte** (toàn bộ runtime .NET 8, WPF, SQLite native, DLL thư viện, **cả 3 file OxyPlot**).
  - **10 hash lệch — đã giải thích được hết, không phải lỗi nội dung (xem §3).**
- So với manifest 1.2.0 (477 file): **danh sách file giống hệt, không thêm không bớt**; chỉ **5 hash đổi** — `TaskTrackerPro.Core.dll`, `TaskTrackerPro.Core.pdb`, `TaskTrackerPro.dll`, `TaskTrackerPro.exe`, `TaskTrackerPro.pdb`. Đúng với sửa 1 file `App.xaml.cs` (nằm trong assembly Wpf) — xem §2.4 về `Core.dll`.

### 2.3 Mã nguồn khớp với commit CI build

- 18 file then chốt của workspace **khớp byte** với GitHub tại commit `258763f4`. Suy ra: bộ cài mang đúng code đã qua kiểm thử độc lập kiểm nhanh sửa ghi log (báo cáo `BAO-CAO-KIEM-NHANH-LOG-CHAIN-20261206.md`: ĐẠT — build 0/0, SmokeTest 111/111, DashboardWebProbe 27/27, chương trình mẫu 9/9), không sửa code app sau test — đúng như Đội Code bàn giao.

### 2.4 Phạm vi đổi so với 1.2.0 — đúng 1 file code

- File đổi sau giờ đóng gói 1.2.0 (12:30): `code/src/TaskTrackerPro.Wpf/App.xaml.cs`, `packaging/version.txt` (nay là `1.2.1`), `packaging/HUONG-DAN.md`, `packaging/CHECKLIST.md`, `packaging/TaskTrackerPro.iss`, `.github/workflows/build-installer.yml`. Không file code nào khác đổi.
- Kiểm bằng `list_commits` theo thư mục tại commit `258763f4`: `Core` chạm lần cuối ở `0590dd36` (V1.2.0), `Web` cũng vậy — **mã nguồn Core/Web không đổi**. Vì vậy hash `TaskTrackerPro.Core.dll/.pdb` đổi giữa 2 lần build CI là do khác bản compiler/SDK giữa 2 lượt chạy CI (cùng họ với 7 file nhị phân lệch ở mọi vòng trước — xem §3), không phải do sửa code.
- `App.xaml.cs` tại `258763f4` chứa `FormatExceptionChain` (định nghĩa + 5 chỗ gọi = 6 lần xuất hiện) và đúng 4 chỗ ghi log đã nối (UnhandledException, DispatcherUnhandledException, catch StartApp, catch selfcheck × 2 nơi ghi).

### 2.5 FormatExceptionChain có trong bản đóng gói — kiểm ở tầng binary

- Build lại publish độc lập từ mã nguồn trên đĩa, đọc `TaskTrackerPro.dll` đã publish: tên `FormatExceptionChain` có trong metadata (UTF-8); toàn bộ chuỗi định dạng của phương thức có trong binary (tìm bằng byte UTF-16LE): `"Lỗi cấp"`, `"cắt ở cấp 10"`, `"chuỗi lỗi quá dài"`, cùng các chuỗi log quen thuộc `"Lỗi khởi động"`, `"Self-check thất bại"`, `"Lỗi không xử lý được"`.
- Lưu ý kỹ thuật: lệnh `strings -e l` cho 0 kết quả với mọi chuỗi trên (kể cả chuỗi đã biết chắc có) — do cách .NET lưu chuỗi trong heap metadata làm công cụ `strings` không nhận ra. Đã kiểm lại bằng tìm byte UTF-16LE trực tiếp: tất cả đều có. **Không phải lỗi thiếu chuỗi.**

### 2.6 Soát script Inno Setup (`packaging/TaskTrackerPro.iss`)

- `#define MyAppVersion "1.2.1"`, `VersionInfoVersion=1.2.1.0`, `OutputBaseFilename=CaiDat-TaskTrackerPro-v1.2.1`, `AppVersion`/`UninstallDisplayName` đều 1.2.1.
- Logic lõi giữ nguyên như v1.0.0/v1.1.0/v1.1.1/v1.2.0 (đã soát ở các vòng trước): `DefaultDirName={userpf}\Task Tracker Pro`, `PrivilegesRequired=lowest`, `ArchitecturesAllowed=x64`, `AppId` cố định, selfcheck + rollback (`RunSelfCheck`, `KillOldApp`, `BackupOldApp`), shortcut qua registry Shell Folders, gỡ giữ dữ liệu `%LocalAppData%\TaskTrackerPro`. Không có bước nào gọi winget/SDK/restore/build/mạng.

### 2.7 `uninstall.bat` và tài liệu đi kèm

- `uninstall.bat` tại `258763f4` (khớp byte với đĩa): `reg delete "HKCU\...\Uninstall\{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1" /f` — đúng khóa Inno đăng ký. Chỉ kiểm được ở tầng script; chạy thật trên Windows chưa kiểm chứng được (bộ gỡ chuẩn `unins000.exe` không bị ảnh hưởng và đã được bước verify của CI kiểm tra).
- `CHECKLIST.md` trong `releases/v1.2.1/` đã là bản 1.2.1, có mục "ĐÃ SỬA ở 1.2.1" mô tả đúng: chỉ sửa ghi log (1 file App.xaml.cs, FormatExceptionChain, cắt ở cấp 10, nối 4 chỗ ghi log), không đổi hành vi khác; ghi rõ bản này để Trần chạy lại lấy log chẩn đoán, sửa crash thật làm sau khi có log mới; ghi nhận N1 đã sửa thành "8 màn".
- `HUONG-DAN.md` trong `releases/v1.2.1/` đã là bản 1.2.1: mục "Giới hạn đã biết (v1.2.1)" viết **"toàn bộ giao diện WPF 8 màn bằng mắt"** — N1 từ vòng 1.2.0 đã đóng; mục "Gặp lỗi thì làm gì" có đường dẫn `startup_error.log` (`%LocalAppData%\TaskTrackerPro\` + bản sao `%TEMP%\ttpro_startup_error.log`). Cả 2 tài liệu trong `releases/` khớp byte với bản nguồn trong `packaging/`.

## 3. Giải thích 10 hash lệch với bản publish trên VM (đã kiểm chứng bằng tính lại)

Giống hệt mẫu ở v1.0.0, v1.1.0, v1.1.1 và v1.2.0 — không có lệch mới:

| Nhóm | File | Nguyên nhân đã kiểm chứng |
|---|---|---|
| wwwroot (3 file) | `index.html`, `app.js`, `styles.css` | **Checkout trên runner Windows dùng CRLF.** Tính lại SHA256 của file local sau khi đổi LF→CRLF: khớp **100%** với manifest CI (cả 3 file). Nội dung giống hệt, chỉ khác ký tự xuống dòng do Git for Windows. Không phải lỗi. |
| App build (7 file) | `TaskTrackerPro.exe/.dll/.pdb`, `TaskTrackerPro.Core.dll/.pdb`, `TaskTrackerPro.deps.json`, `TaskTrackerPro.runtimeconfig.json` | **Khác phiên bản SDK/compiler giữa runner CI (`setup-dotnet 8.x` mới nhất) và VM này (8.0.428).** Mã nguồn đã chứng minh giống hệt (§2.3); runtime pack giống hệt (467 file khớp, **kể cả 3 DLL OxyPlot** — do NuGet sinh ra, không phụ thuộc compiler). File do compiler sinh ra khác hash khi khác bản compiler — hành vi bình thường, không phải lỗi nội dung. (Riêng `Core.dll` đổi giữa 2 lần build CI trong khi mã nguồn Core không đổi — cùng nguyên nhân: 2 lượt CI dùng bản compiler khác nhau.) |

## 4. Vì sao không chạy được bộ cài trên VM này (ghi rõ, như vòng v1.0.0/v1.1.0/v1.1.1/v1.2.0)

Hai đường kiểm chứng trực tiếp đều bị chặn ở tầng môi trường, không phải do bộ cài:

1. **Wine 32-bit không cài được** — ảnh VM dùng `libzstd1:amd64` bản build riêng hậu tố `+hatch2`, luật multiarch bắt 2 kiến trúc cùng phiên bản nên `wine32:i386` không bao giờ giải quyết được phụ thuộc.
2. **`innoextract` 1.9 không đọc được Inno Setup 6.7.0.**

Hệ quả: **cài im lặng, gỡ cài đặt, khóa uninstall, selfcheck chạy thật, Web 8080 live, shortcut Desktop/Start Menu — 6 mục Giám đốc giao — đều chưa được kiểm chứng độc lập.** Bằng chứng duy nhất cho 6 mục này là bước "Verify silent install on runner" của chính workflow CI (đã đọc lại trong workflow hiện tại: cài thật → đối chiếu từng file + hash → kiểm shortcut/registry `_is1` → log selfcheck bắt buộc chứa `SELFCHECK OK` → gỡ → dữ liệu còn; in `INSTALL VERIFY OK` thì job mới chạy tiếp tới bước tạo release). Release v1.2.1 tồn tại với đúng file exe này chứng tỏ bước đó đã qua trên runner Windows — nhưng đó là tự kiểm của CI, không phải kiểm chứng độc lập.

## 5. Ghi nhận (không FAIL)

- Không có ghi nhận mới. N1 từ vòng 1.2.0 ("7 màn") đã sửa xong trong bản này. Ghi nhận từ vòng kiểm nhanh sửa log vẫn còn hiệu lực: `FormatExceptionChain` chỉ đi theo chuỗi `InnerException` đơn — `AggregateException` có nhiều inner cùng lúc thì chỉ ghi inner đầu tiên (đường khởi động không sinh loại này, không ảnh hưởng bản này).

## 6. Đề nghị

1. **Trình Chủ tịch chạy lại bản 1.2.1 trên máy thật để lấy log chẩn đoán lỗi gốc** (đúng mục đích bản này): cài đè lên 1.2.0 (không cần gỡ trước), mở app — nếu còn crash thì gửi `%LocalAppData%\TaskTrackerPro\startup_error.log` (hoặc `%TEMP%\ttpro_startup_error.log`). Log lần này sẽ có đủ chuỗi lỗi từng cấp (tên type + message + stack) để chỉ đúng chỗ ném lỗi. Nếu app mở được bình thường thì báo luôn (khi đó lỗi gốc có thể đã hết theo đường khác, hoặc chỉ tái hiện theo điều kiện máy thật).
2. Không cần vòng kiểm chứng độc lập khác trên VM cho bộ cài này — mọi tầng kiểm chứng được trên Linux đã xong; phần còn lại chỉ Windows thật mới trả lời được.

## 7. Bằng chứng kèm theo

- `test-team/evidence/installer-v1.2.1/publish-manifest-ci.txt` — manifest của CI (lấy từ GitHub).
- `test-team/evidence/installer-v1.2.1/publish-ref-manifest.txt` — manifest của bản publish độc lập build lại trên VM.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 06/12/2026.*
