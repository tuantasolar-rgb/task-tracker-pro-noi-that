# BÁO CÁO KIỂM CHỨNG BỘ CÀI — Task Tracker Pro v1.2.2 (Inno Setup, build CI mới)

> **Kết luận: ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH CÀI VÀ MỞ APP (lần này app phải mở được ngay, không còn crash khi mở) — nhưng chưa kết luận ĐẠT cuối cùng cho bộ cài.**
> **Ngày kiểm chứng:** 07/12/2026 (chiều, giờ VN). **Người kiểm chứng:** Phòng Kiểm thử độc lập.
> **File được kiểm chứng:** `CaiDat-TaskTrackerPro-v1.2.2.exe` trong `~/workspace/task-tracker-pro-noi-that/releases/v1.2.2/`.
> **Không sửa code, không sửa bộ cài.** Chỉ kiểm chứng độc lập và báo cáo.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| File: dung lượng + SHA256 | **PASS** — 51.453.388 byte, SHA256 `4145C6DD…BA410C`, khớp BUILD-RECEIPT.md (lấy từ GitHub, commit receipt `3dbfd8bf`) và SHA256SUMS.txt |
| Định dạng: Inno Setup | **PASS** — Inno Setup 6.7.0, VersionInfo **1.2.2.0** (đọc từ version resource UTF-16LE); không còn dấu vết 1.2.0/1.2.1 |
| Nguồn gốc build | **PASS** — workflow run **47782185314**, commit `293814d` ("Workflow: thay dau gach dai bang - trong Verify"), receipt commit `3dbfd8bf` trên main, 07/12/2026 08:40 UTC |
| Nội dung bộ cài (477 file) | **PASS** — danh sách file khớp 100% với publish-manifest của CI; 467/477 hash khớp với bản publish độc lập build lại trên VM; 10 hash lệch đã giải thích được hết (xem §3). So với 1.2.1: danh sách file giống hệt, chỉ 5 hash đổi (xem §2.2) |
| Mã nguồn trong bộ cài | **PASS** — 17 file then chốt của workspace khớp byte với GitHub tại commit `293814d` (xem §2.3), gồm cả 2 file sửa crash |
| Sửa crash có trong bản đóng gói | **PASS** — `RefreshUserPicker` (metadata) + chuỗi log guard + toàn bộ chuỗi `FormatExceptionChain` có trong `TaskTrackerPro.dll` đã publish (tìm bằng byte UTF-16LE — xem §2.4) |
| Phạm vi đổi so với 1.2.1 | **PASS** — trong `code/` chỉ `Wpf` (87bd5cb0d5: sửa crash) + `tests` (4424fce48a: sửa WpfSmokeTest) đổi; `Core` và `Web` không đụng (chạm lần cuối ở `0590dd36`, V1.2.0) |
| Script Inno Setup | **PASS** — soát `TaskTrackerPro.iss`: phiên bản 1.2.2; logic lõi giữ nguyên (cài per-user, không SDK/winget/mạng lúc cài, selfcheck + rollback, shortcut qua registry Shell Folders, gỡ giữ dữ liệu) |
| `uninstall.bat` khóa `_is1` | **PASS** — khóa đúng `{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1` (kiểm ở tầng script; chạy thật trên Windows chưa kiểm chứng được) |
| Tài liệu đi kèm | **PASS** — `CHECKLIST.md` có mục "ĐÃ SỬA ở 1.2.2" mô tả đúng sửa crash + trích kết luận ĐẠT của Kiểm thử độc lập; `HUONG-DAN.md` đã lên 1.2.2, viết "8 màn", có đường dẫn `startup_error.log`; bản trong `releases/` khớp byte với bản nguồn trong `packaging/` |
| Bằng chứng CI mới (WpfSmokeTest PASS + mở app thật 15 giây PASS, run 47782185314) | **GHI NHẬN CÓ CƠ SỞ — xem §2.5.** Không đọc được log từng bước trực tiếp (xem §4); bằng chứng là receipt + release tồn tại + workflow chặn release khi Verify đỏ + cơ chế này đã chứng minh hoạt động ở run lỗi trước đó |
| `BUILD-FAILED.md` trong `releases/v1.2.2/` trên GitHub | **DƯ CŨ, KHÔNG PHẢI LỖI MỚI** — của run 47780316981 (commit 4424fce48a), lỗi ở bước Verify do dấu — trong chuỗi ngoặc kép, đã sửa ở 293814d; không có trên đĩa local (đĩa chỉ có đúng 6 file) |
| Cài im lặng / gỡ / key uninstall / selfcheck / Web 8080 / shortcut | **CHƯA KIỂM CHỨNG ĐỘC LẬP** — không chạy được bộ cài trên VM này (xem §4). Bằng chứng duy nhất là bước Verify của chính CI trên runner Windows |
| **Kết luận** | **Chưa đủ bằng chứng độc lập để đóng dấu ĐẠT cho bộ cài.** Nhưng vòng này mạnh hơn 1.2.1: đường crash (mở app với việc thật) đã được WpfSmokeTest chạy thật trên Windows và PASS; bước mở app thật 15 giây cũng PASS. Cửa tiếp theo là Chủ tịch cài và mở app trên máy thật với DB đã có việc — đúng điều kiện từng gây crash |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 File và nguồn gốc (đối chiếu trực tiếp với GitHub)

- `CaiDat-TaskTrackerPro-v1.2.2.exe`: **51.453.388 byte**, SHA256 `4145C6DDB608E1C712F42CD6F8EF34C9EDD0D4BA7175D15E60FF1CED38BA410C` — tính lại từ file trên đĩa, khớp `SHA256SUMS.txt` và số Giám đốc đã đối chiếu.
- `BUILD-RECEIPT.md` lấy từ GitHub (`releases/v1.2.2/BUILD-RECEIPT.md`, ref `main`, commit receipt `3dbfd8bf`): ghi run `47782185314`, commit `293814d166cbe31d03e36d256c3b0f9837614d22`, size `51453388`, SHA256 `4145C6DD…BA410C`, publish files `477`, "dotnet publish win-x64 self-contained (.NET 8) + Inno Setup 6", "KHONG dung: winget / SDK tren may nguoi dung / restore luc cai / mang luc cai". **Khớp toàn bộ với file trên đĩa.**
- Lịch sử commit trên main (qua GitHub): `3dbfd8bf` "Build v1.2.2: installer + receipt [skip ci]" (08:40 UTC) ← `293814d` "Workflow: thay dau gach dai bang - trong Verify (tranh loi parse PS 5.1)" (08:38) ← `2cbe7e1a` "Build v1.2.2 FAILED [skip ci]" (08:28) ← `4424fce4` "Task Tracker Pro V1.2.2: sua test WpfSmokeTest - goi InitializeComponent de nap App.xaml" (08:26) ← `7ff1165b` "Build v1.2.2 FAILED" (08:10) ← `06c4d38f` "Workflow: remove trailing spaces from blank line" (08:09) ← `84aaea2c` "Build v1.2.2 FAILED" (08:06) ← `22563668` "Workflow: sua thut le YAML (WpfSmokeTest + mo app that)" (08:05) ← `87bd5cb0` "Task Tracker Pro V1.2.2: sua triet de crash khi mo app" (06:50) ← `72cd0ffb` "Workflow 1.2.2 [skip ci]" (06:38) ← `c236675a` (workflow WpfSmokeTest + mở app thật) ← `144ac097` (receipt 1.2.1). Ba lần build FAILED trước khi thành công — đều đã có sửa tương ứng sau mỗi lần (xem §2.5).
- Chuỗi `strings` trên file exe: `Inno Setup Setup Data (6.7.0)`, version resource UTF-16LE `1.2.2` / `1.2.2.0` (`FileVersion`/`ProductVersion`). **Không còn dấu vết của bản 1.2.0 hay 1.2.1.**
- File exe **nhỏ hơn 1.2.1 đúng 414 byte** (51.453.802 → 51.453.388) và nhỏ hơn 1.2.0 đúng 27 byte — khớp với mức thay đổi của sửa crash (xóa 1 dòng + thêm 1 phương thức guard + chú thích), không thêm thư viện, không thêm file.

### 2.2 Nội dung bộ cài — đối chiếu với publish-manifest của CI và với 1.2.1

- Lấy `publish-manifest.txt` từ GitHub (477 dòng) — **khớp 100% với file manifest trong `releases/v1.2.2/`** (so bằng `diff`, không khác 1 byte).
- So với bản publish độc lập build lại trên VM này (`~/dotnet8/dotnet publish … -r win-x64 --self-contained`, cùng mã nguồn, log trong `evidence/installer-v1.2.2/`):
  - **Danh sách file: 477/477 giống hệt nhau**, không thiếu, không thừa.
  - **467/477 hash khớp byte-for-byte** (toàn bộ runtime .NET 8, WPF, SQLite native, DLL thư viện, **cả 3 file OxyPlot**).
  - **10 hash lệch — đã giải thích được hết, không phải lỗi nội dung (xem §3).**
- So với manifest 1.2.1 (477 file): **danh sách file giống hệt, không thêm không bớt**; chỉ **5 hash đổi** — `TaskTrackerPro.Core.dll`, `TaskTrackerPro.Core.pdb`, `TaskTrackerPro.dll`, `TaskTrackerPro.exe`, `TaskTrackerPro.pdb`. Đúng với sửa crash (2 file `ViewHelper.cs` + `MainWindow.xaml.cs` nằm trong assembly Wpf) — `Core.dll` đổi mà không đổi mã nguồn (xem §2.4 về compiler drift, cùng mẫu 1.2.0→1.2.1).

### 2.3 Mã nguồn khớp với commit CI build

- 17 file then chốt của workspace **khớp byte** với GitHub tại commit `293814d`: `ViewHelper.cs`, `MainWindow.xaml.cs`, `MainWindow.xaml`, `App.xaml.cs`, `TaskService.cs`, `DashboardService.cs`, `SampleDataService.cs`, `WebApi.cs` (lưu ý: nằm ở `Core`, không phải `Wpf`), `DashboardView.xaml/.xaml.cs`, `TaskDetailView.xaml.cs`, `TaskTrackerPro.Wpf.csproj`, `TaskTrackerPro.iss`, `uninstall.bat`, `version.txt` (`1.2.2`), `wwwroot/app.js`, `wwwroot/index.html`. Suy ra: bộ cài mang đúng code đã qua kiểm thử độc lập kiểm sửa crash (báo cáo `BAO-CAO-KIEM-THU-SUA-CRASH-TRIET-DE-20261207.md`: ĐẠT — build 0/0, SmokeTest 111/111, DashboardWebProbe 27/27), cộng đúng 1 sửa test sau đó (xem §2.5) — không sửa code app sau test.
- Phạm vi đổi so với 1.2.1 (kiểm bằng `list_commits` theo thư mục tại `293814d`): `Core` chạm lần cuối ở `0590dd36` (V1.2.0), `Web` cũng vậy — **mã nguồn Core/Web không đổi**. `Wpf` chỉ đổi ở `87bd5cb0d5` (sửa crash); `tests` chỉ đổi ở `4424fce48a` (sửa WpfSmokeTest) sau `87bd5cb0d5`.

### 2.4 Sửa crash + ghi log có trong bản đóng gói — kiểm ở tầng binary

- Build lại publish độc lập từ mã nguồn trên đĩa, đọc `TaskTrackerPro.dll` đã publish: tên phương thức `RefreshUserPicker` có trong metadata (UTF-8); chuỗi log guard `"MainWindow: UserPicker null="` có trong binary (UTF-16LE); toàn bộ chuỗi định dạng của `FormatExceptionChain` có trong binary (UTF-16LE): `"Lỗi cấp"`, `"cắt ở cấp 10"`, `"chuỗi lỗi quá dài"`, cùng `"Lỗi khởi động"`, `"Self-check thất bại"`.
- Lưu ý kỹ thuật (như vòng 1.2.1): lệnh `strings -e l` cho 0 kết quả với mọi chuỗi .NET trên — do cách .NET lưu chuỗi trong heap metadata; đã kiểm lại bằng tìm byte UTF-16LE trực tiếp: tất cả đều có. **Không phải lỗi thiếu chuỗi.**

### 2.5 Sửa WpfSmokeTest sau vòng kiểm thử độc lập (commit 4424fce48a) — ĐÃ KIỂM LẠI, KHÔNG LÀM YẾU TEST

- Sau khi Kiểm thử độc lập kết luận ĐẠT cho sửa crash (13:35), Đội Code sửa thêm WpfSmokeTest ở commit `4424fce48a` (08:26): diff với bản đã kiểm (`87bd5cb0d5`) chỉ đúng 1 chỗ — thay `_ = new App();` bằng `var app = new App(); app.InitializeComponent();` kèm chú thích giải thích.
- Lý do sửa là đúng: `new App()` một mình KHÔNG nạp App.xaml (chỉ `InitializeComponent()` mà `Main` tự sinh gọi trước `Run()` mới nạp) — bản test cũ chạy trên Windows sẽ ném lỗi khi `TaskRow` chạm `Resources["Red"]`... trước cả khi tới được đường crash cần kiểm. Đây chính là nguyên nhân 2 lần build FAILED đầu tiên (08:06, 08:10). 5 check của test không đổi — đường crash vẫn được bao đúng như đã kiểm.
- **Bằng chứng CI mới (WpfSmokeTest PASS + mở app thật 15 giây PASS, run 47782185314):** không đọc được log từng bước trực tiếp — `list_workflow_runs` không nằm trong tập read-only của connector GitHub (cần phê duyệt write-capable qua `call-tool`), và `gh` CLI chưa đăng nhập. Bằng chứng gián tiếp nhưng chắc:
  1. Receipt trên GitHub gắn exe này đúng với run 47782185314 (đã đối chiếu 100%).
  2. Workflow chặn release khi Verify đỏ — bước release (tạo GitHub Release + commit receipt) nằm cùng job, sau bước Verify; job dừng ở bước lỗi đầu tiên; chú thích trong workflow ghi rõ "Neu buoc nay do thi khong tao release (khong ship ban loi)".
  3. Release v1.2.2 tồn tại với đúng exe này — suy ra Verify đã qua trên run đó.
  4. Cơ chế này đã chứng minh hoạt động: run 47780316981 lỗi ở Verify (dấu —) thì KHÔNG tạo release mà ghi `BUILD-FAILED.md` (xem §5).
  5. Dấu — gây lỗi đã sửa đúng ở 293814d: dòng 170 trong workflow nay dùng `-` trong chuỗi ngoặc kép (`"App that dang chay sau 15 giay (PID $($appProc.Id)) - mo app OK."`); 12 dấu — còn lại đều nằm trong comment, chuỗi ngoặc đơn, hoặc here-string — đều an toàn theo bài học PS 5.1 đã ghi (AGENTS.md).
- **Nói rõ phạm vi của 2 bằng chứng này (quan trọng, đừng đọc quá):** bước mở app thật 15 giây cài mới (DB trống, 0 việc) KHÔNG tự nó tái hiện được crash — `TaskRow` chỉ chạy khi TodayView có việc để hiện. Đường crash với việc thật được bao bởi **WpfSmokeTest PASS** (render TaskRow + TodayView.Refresh + MainWindow ctor với việc thật ở cả 4 nhóm); bước 15 giây bao việc mở app thật + MainWindow ctor + chọn người dùng + banner trên DB mới. Cả hai đều PASS trên run 47782185314. Cửa cuối vẫn là Chủ tịch mở app trên máy thật với DB đã có việc — đúng điều kiện từng gây crash.

### 2.6 Soát script Inno Setup (`packaging/TaskTrackerPro.iss`)

- `#define MyAppVersion "1.2.2"`, `VersionInfoVersion=1.2.2.0`, `OutputBaseFilename=CaiDat-TaskTrackerPro-v1.2.2`, `AppVersion`/`UninstallDisplayName` đều 1.2.2.
- Logic lõi giữ nguyên như v1.0.0–v1.2.1 (đã soát ở các vòng trước): `DefaultDirName={userpf}\Task Tracker Pro`, `PrivilegesRequired=lowest`, `ArchitecturesAllowed=x64`, `AppId` cố định, selfcheck + rollback (`RunSelfCheck`, `KillOldApp`, `BackupOldApp`), shortcut qua registry Shell Folders, gỡ giữ dữ liệu `%LocalAppData%\TaskTrackerPro`. Không có bước nào gọi winget/SDK/restore/build/mạng.

### 2.7 `uninstall.bat` và tài liệu đi kèm

- `uninstall.bat` tại `293814d` (khớp byte với đĩa): `reg delete "HKCU\...\Uninstall\{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1" /f` — đúng khóa Inno đăng ký. Chỉ kiểm được ở tầng script; chạy thật trên Windows chưa kiểm chứng được (bộ gỡ chuẩn `unins000.exe` không bị ảnh hưởng và đã được bước verify của CI kiểm tra).
- `CHECKLIST.md` trong `releases/v1.2.2/` đã là bản 1.2.2, có mục "ĐÃ SỬA ở 1.2.2" mô tả đúng: sửa lỗi gốc đúng 1 dòng xóa, phòng thủ `RefreshUserPicker()`, test hồi quy WpfSmokeTest 5 check, CI Verify thêm mở app thật 15 giây; trích kết luận ĐẠT của Kiểm thử độc lập; ghi nhận N2 để vòng sau.
- `HUONG-DAN.md` trong `releases/v1.2.2/` đã là bản 1.2.2: mục "Giới hạn đã biết (v1.2.2)" viết **"toàn bộ giao diện WPF 8 màn bằng mắt"** — N1 đã đóng từ 1.2.1; mục "Gặp lỗi thì làm gì" có đường dẫn `startup_error.log` (`%LocalAppData%\TaskTrackerPro\` + bản sao `%TEMP%\ttpro_startup_error.log`). Cả 2 tài liệu trong `releases/` khớp byte với bản nguồn trong `packaging/`.

## 3. Giải thích 10 hash lệch với bản publish trên VM (đã kiểm chứng bằng tính lại)

Giống hệt mẫu ở v1.0.0, v1.1.0, v1.1.1, v1.2.0 và v1.2.1 — không có lệch mới:

| Nhóm | File | Nguyên nhân đã kiểm chứng |
|---|---|---|
| wwwroot (3 file) | `index.html`, `app.js`, `styles.css` | **Checkout trên runner Windows dùng CRLF.** Tính lại SHA256 của file local sau khi đổi LF→CRLF: khớp **100%** với manifest CI (cả 3 file). Nội dung giống hệt, chỉ khác ký tự xuống dòng do Git for Windows. Không phải lỗi. |
| App build (7 file) | `TaskTrackerPro.exe/.dll/.pdb`, `TaskTrackerPro.Core.dll/.pdb`, `TaskTrackerPro.deps.json`, `TaskTrackerPro.runtimeconfig.json` | **Khác phiên bản SDK/compiler giữa runner CI (`setup-dotnet 8.x` mới nhất) và VM này (8.0.428).** Mã nguồn đã chứng minh giống hệt (§2.3); runtime pack giống hệt (467 file khớp, **kể cả 3 DLL OxyPlot** — do NuGet sinh ra, không phụ thuộc compiler). File do compiler sinh ra khác hash khi khác bản compiler — hành vi bình thường, không phải lỗi nội dung. (Riêng `Core.dll` đổi giữa 2 lần build CI trong khi mã nguồn Core không đổi — cùng nguyên nhân: 2 lượt CI dùng bản compiler khác nhau.) |

## 4. Vì sao không chạy được bộ cài trên VM này (ghi rõ, như vòng v1.0.0–v1.2.1)

Hai đường kiểm chứng trực tiếp đều bị chặn ở tầng môi trường, không phải do bộ cài:

1. **Wine 32-bit không cài được** — ảnh VM dùng `libzstd1:amd64` bản build riêng hậu tố `+hatch2`, luật multiarch bắt 2 kiến trúc cùng phiên bản nên `wine32:i386` không bao giờ giải quyết được phụ thuộc.
2. **`innoextract` 1.9 không đọc được Inno Setup 6.7.0.**

Hệ quả: **cài im lặng, gỡ cài đặt, khóa uninstall, selfcheck chạy thật, Web 8080 live, shortcut Desktop/Start Menu — 6 mục Giám đốc giao — đều chưa được kiểm chứng độc lập.** Bằng chứng duy nhất cho 6 mục này là bước "Verify silent install on runner" của chính workflow CI (đã đọc lại trong workflow tại 293814d: cài thật → đối chiếu từng file + hash → kiểm shortcut/registry `_is1` → chạy WpfSmokeTest → mở app thật 15 giây → log selfcheck bắt buộc chứa `SELFCHECK OK` → gỡ → dữ liệu còn; in `INSTALL VERIFY OK` thì job mới chạy tiếp tới bước tạo release). Release v1.2.2 tồn tại với đúng file exe này chứng tỏ bước đó đã qua trên runner Windows — nhưng đó là tự kiểm của CI, không phải kiểm chứng độc lập.

Thêm: **log từng bước của run 47782185314 chưa đọc được trực tiếp** — `list_workflow_runs` không nằm trong tập read-only của connector GitHub (cần phê duyệt write-capable), `gh` CLI chưa đăng nhập. Bằng chứng cho WpfSmokeTest PASS + 15 giây PASS là chuỗi gián tiếp ở §2.5 — đủ chắc để ghi nhận, nhưng phòng nói rõ đây không phải đọc log trực tiếp.

## 5. `BUILD-FAILED.md` trong `releases/v1.2.2/` trên GitHub — dư cũ, không phải lỗi mới

- File này (385 byte) ghi: "Task Tracker Pro v1.2.2 — BUILD FAILED. Workflow run: …/actions/runs/47780316981. Commit: 4424fce48a… Bước cuối cùng chạy xong: checkout-ok, icon-ok, smoketest-ok, publish-ok, manifest-ok, innosetup-ok, iscc-ok."
- Thuộc về run **47780316981** (commit 4424fce48a) — run lỗi ở bước Verify do dấu — trong chuỗi ngoặc kép của PowerShell 5.1, trước khi commit 293814d sửa. Không liên quan tới run thành công 47782185314.
- Không có trên đĩa local (`releases/v1.2.2/` trên đĩa chỉ có đúng 6 file). Tương tự còn 1 file `BUILD-FAILED.md` cũ trong `releases/v1.0.0/` trên GitHub (dư từ lần build 1.0.0 lỗi). Đề nghị dọn 2 file này ở lần đóng gói sau để khỏi nhầm — không chặn bản này.

## 6. Ghi nhận (không FAIL)

- **N2 (từ vòng kiểm sửa crash, vẫn còn hiệu lực):** `DockPanel.SetDock` thừa trong `ViewHelper.TaskRow` — tạo 1 chip rồi bỏ (có từ 1.0.0, chip nằm trái thay vì phải — không crash, sửa ở vòng polish sau). Đã ghi trong CHECKLIST "ĐÃ SỬA ở 1.2.2".
- Ghi nhận từ vòng kiểm nhanh sửa log vẫn còn hiệu lực: `FormatExceptionChain` chỉ đi theo chuỗi `InnerException` đơn — `AggregateException` có nhiều inner cùng lúc thì chỉ ghi inner đầu tiên (đường khởi động không sinh loại này, không ảnh hưởng bản này).
- Lần kiểm này phát hiện 1 lỗi do chính phòng gây ra (đã tự sửa trong lúc kiểm, không ảnh hưởng kết quả): lúc đối chiếu file then chốt, phòng dùng sai đường dẫn `code/src/TaskTrackerPro.Wpf/WebApi.cs` — file này thật ra nằm ở `code/src/TaskTrackerPro.Core/WebApi.cs`. Lần đối chiếu sai báo "KHAC" giả; đã kiểm lại đúng đường dẫn: khớp byte với commit build.

## 7. Đề nghị

1. **Trình Chủ tịch cài bản 1.2.2 trên máy thật và mở app ngay** (cài đè lên 1.2.0/1.2.1 đều được, không cần gỡ trước): lần này app phải mở được ngay với DB đã có việc — đúng điều kiện từng gây crash 3 lần. Nếu còn crash thì gửi `%LocalAppData%\TaskTrackerPro\startup_error.log` (log lần này có đủ chuỗi lỗi từng cấp).
2. Không cần vòng kiểm chứng độc lập khác trên VM cho bộ cài này — mọi tầng kiểm chứng được trên Linux đã xong; phần còn lại chỉ Windows thật mới trả lời được.
3. Dọn 2 file `BUILD-FAILED.md` dư trên GitHub (`releases/v1.0.0/`, `releases/v1.2.2/`) ở lần đóng gói sau.

## 8. Bằng chứng kèm theo

- `test-team/evidence/installer-v1.2.2/publish-manifest-ci.txt` — manifest của CI (lấy từ GitHub).
- `test-team/evidence/installer-v1.2.2/publish-ref-manifest.txt` — manifest của bản publish độc lập build lại trên VM.
- `test-team/evidence/installer-v1.2.2/receipt-github.txt` — receipt lấy từ GitHub (khớp 100% với đĩa).
- `test-team/evidence/installer-v1.2.2/publish-ref/` — bản publish độc lập build lại trên VM (477 file).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 07/12/2026.*
