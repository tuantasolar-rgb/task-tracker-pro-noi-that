# BÁO CÁO KIỂM CHỨNG BỘ CÀI — Task Tracker Pro v1.0.0 (Inno Setup, build CI mới)

> **Kết luận: ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH TEST MÁY THẬT — nhưng chưa kết luận ĐẠT cuối cùng cho bộ cài.**
> **Ngày kiểm chứng:** 03/12/2026 (tối, giờ VN). **Người kiểm chứng:** Phòng Kiểm thử độc lập.
> **File được kiểm chứng:** `CaiDat-TaskTrackerPro-v1.0.0.exe` trong `~/workspace/task-tracker-pro-noi-that/releases/v1.0.0/`.
> **Không sửa code, không sửa bộ cài.** Chỉ kiểm chứng độc lập và báo cáo.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| File: dung lượng + SHA256 | **PASS** — 51.091.261 byte, SHA256 `afd4c76f…0340`, khớp BUILD-RECEIPT.md (lấy từ GitHub, commit receipt `d50bcdfa`) và SHA256SUMS.txt |
| Định dạng: Inno Setup | **PASS** — Inno Setup 6.7.0, VersionInfo 1.0.0.0, PE32 GUI |
| Nguồn gốc build | **PASS** — workflow run **47104216202**, commit `d35f2d17` ("Fix release step: them GH_TOKEN…"), receipt commit `d50bcdfa` trên main, 03/12/2026 12:19 UTC (đối chiếu trực tiếp qua GitHub) |
| Nội dung bộ cài (474 file) | **PASS** — danh sách file khớp 100% với publish-manifest của CI; 464/474 hash khớp với bản publish độc lập build lại trên VM; 10 hash lệch đã giải thích được hết (xem §3) |
| Mã nguồn | **PASS** — 3 file wwwroot + 3 file C# lõi (TaskService, App, WebApi) của workspace khớp byte với GitHub tại commit `d35f2d17` |
| Script Inno Setup | **PASS** — soát toàn bộ `TaskTrackerPro.iss`: cài per-user, không SDK/winget/restore/build/mạng lúc cài; selfcheck + rollback; shortcut qua registry Shell Folders; gỡ giữ dữ liệu (xem §4) |
| Cài im lặng / gỡ / key uninstall / selfcheck / Web 8080 / shortcut | **CHƯA KIỂM CHỨNG ĐỘC LẬP** — không chạy được bộ cài trên VM này (xem §5). Bằng chứng duy nhất hiện có là bước verify của chính CI trên runner Windows (release tồn tại ⇒ bước verify đã qua — không phải kiểm chứng độc lập) |
| **Kết luận** | **Chưa đủ bằng chứng độc lập để đóng dấu ĐẠT cho bộ cài.** Cửa tiếp theo là test trên máy Windows thật của Chủ tịch — đúng quy trình (Chủ tịch là cổng test máy thật). Không chặn việc trình Chủ tịch test; không coi bộ cài đã qua kiểm chứng độc lập. |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 File và nguồn gốc (đối chiếu trực tiếp với GitHub)

- `CaiDat-TaskTrackerPro-v1.0.0.exe`: **51.091.261 byte**, SHA256 `afd4c76f56fd50253765e7601a96c6537f21b7eec41e28c90dd516b0451a0340` — tính lại từ file trên đĩa, khớp `SHA256SUMS.txt`.
- `BUILD-RECEIPT.md` lấy từ GitHub (`releases/v1.0.0/BUILD-RECEIPT.md`, ref `main`, commit receipt `d50bcdfa`): ghi run `47104216202`, commit `d35f2d17f9c780585ca7aa3ddaf26d984dac5b94`, size `51091261`, SHA256 `AFD4C76F…0340`, publish files `474`, "dotnet publish win-x64 self-contained (.NET 8) + Inno Setup 6", "KHONG dung: winget / SDK tren may nguoi dung / restore luc cai / mang luc cai". **Khớp toàn bộ với file trên đĩa.**
- Lịch sử commit trên main (qua GitHub): `d50bcdfa` "Build v1.0.0: installer + receipt [skip ci]" ← `d35f2d17` "Fix release step…" ← `955be629` "Build v1.0.0 FAILED [skip ci]" (lượt 9 đỏ ở bước release) ← `e7dd2148` "Fix verify: khoa uninstall cua Inno co hau to _is1". Chuỗi này khớp đúng lời Giám đốc giao.
- Chuỗi `strings` trên file exe: `Inno Setup Setup Data (6.7.0)`, `Inno Setup Messages (6.5.0)`, `version="1.0.0.0"`. **Không còn dấu vết của bản stub/setup.bat cũ trong file exe mới.**

### 2.2 Nội dung bộ cài — đối chiếu với publish-manifest của CI

- Lấy `publish-manifest.txt` từ GitHub (474 dòng). So với bản publish độc lập build lại trên VM này (`~/dotnet8/dotnet publish … -r win-x64 --self-contained`, cùng mã nguồn, log trong `evidence/installer-v1.0.0/`):
  - **Danh sách file: 474/474 giống hệt nhau**, không thiếu, không thừa.
  - **464/474 hash khớp byte-for-byte** (toàn bộ runtime .NET 8, WPF, SQLite native, DLL thư viện).
  - **10 hash lệch — đã giải thích được hết, không phải lỗi nội dung (xem §3).**

### 2.3 Mã nguồn khớp với commit CI build

- `wwwroot/index.html`, `app.js`, `styles.css`: local **khớp byte** với GitHub tại `d35f2d17`.
- `TaskService.cs`, `App.xaml.cs`, `WebApi.cs`: local **khớp byte** với GitHub tại `d35f2d17`.
- Suy ra: bản publish độc lập trên VM dùng đúng mã nguồn CI đã build — khác biệt hash chỉ do môi trường build (xem §3), không do mã nguồn khác nhau.

### 2.4 Soát script Inno Setup (`packaging/TaskTrackerPro.iss`) — đọc toàn bộ

- `[Setup]`: `DefaultDirName={userpf}\Task Tracker Pro`, `PrivilegesRequired=lowest` (không cần admin), `AppId={CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}` cố định, `ArchitecturesAllowed=x64`, `Compression=lzma2/ultra`, `WizardStyle=modern`, `UninstallDisplayName=Task Tracker Pro 1.0.0`.
- `[Files]`: chỉ `..\publish\*` → `{app}\app`, cộng `TaskTrackerPro.bat`, `uninstall.bat`, `HUONG-DAN.md`. **Không mang mã nguồn, không mang gói NuGet.** Không có bước nào gọi winget/SDK/restore/build/mạng.
- `[Tasks]`: `desktopicon` cờ `checkedonce` — cài im lặng mặc định có icon Desktop.
- Shortcut: tự viết bằng `WScript.Shell`, lấy Desktop/Start Menu từ registry `Shell Folders` (chống OneDrive đổi hướng), fallback về hằng Inno. Ghi log `DESKTOP OK/FAIL`, `STARTMENU OK/FAIL`.
- Cài đè: `KillOldApp` (taskkill theo tên exe + chờ tối đa 5 giây, không tắt được thì dừng cài kèm hướng dẫn), `BackupOldApp` (đổi `app` → `app.old`), `RunSelfCheck` chạy `TaskTrackerPro.exe --selfcheck`, **fail thì rollback về `app.old` + báo lỗi**, pass thì xóa `app.old` rồi mới tạo shortcut.
- Gỡ cài đặt: `CurUninstallStepChanged` xóa shortcut + `app.old`; **không xóa `%LocalAppData%\TaskTrackerPro`** (dữ liệu giữ lại). Inno chỉ gỡ những gì nó đã cài.
- `[Run]`: mở app sau cài, cờ `skipifsilent` — cài im lặng không tự mở app (đúng thiết kế).

### 2.5 Soát đường selfcheck (`App.xaml.cs` — `RunSelfCheck`)

- Chạy headless, **không mở cửa sổ chính**: mở DB SQLite, liệt kê người dùng (0 người → lỗi), thử mở WebApi cổng 8080 rồi tắt ngay.
- **Web 8080 không mở được không tính là lỗi cài** (ghi chú vào log, vì HttpListener có thể bị từ chối khi chạy không quyền admin; app desktop vẫn chạy) — chỉ DB không mở được hoặc thiếu `wwwroot/index.html` mới fail.
- Ghi `SELFCHECK OK/FAIL` ra `%TEMP%\ttpro_selfcheck.log`, thoát mã 0/1. Inno dựa vào mã thoát này để quyết định rollback.

## 3. Giải thích 10 hash lệch với bản publish trên VM (đã kiểm chứng bằng tính lại)

| Nhóm | File | Nguyên nhân đã kiểm chứng |
|---|---|---|
| wwwroot (3 file) | `index.html`, `app.js`, `styles.css` | **Checkout trên runner Windows dùng CRLF.** Tính lại SHA256 của file local sau khi đổi LF→CRLF: khớp **100%** với manifest CI (VD `index.html` CRLF = `09934ae3…`, đúng giá trị CI ghi). Nội dung giống hệt, chỉ khác ký tự xuống dòng do Git for Windows (`core.autocrlf=true`). HTML/JS/CSS chạy như nhau với CRLF. Không phải lỗi. |
| App build (7 file) | `TaskTrackerPro.exe/.dll/.pdb`, `TaskTrackerPro.Core.dll/.pdb`, `TaskTrackerPro.deps.json`, `TaskTrackerPro.runtimeconfig.json` | **Khác phiên bản SDK/compiler giữa runner CI (`setup-dotnet 8.x` mới nhất) và VM này (8.0.428).** Mã nguồn đã chứng minh giống hệt (§2.3); runtime pack giống hệt (464 file runtime khớp, framework 8.0.34 cả hai bên). File do compiler sinh ra khác hash khi khác bản compiler — hành vi bình thường, không phải lỗi nội dung. |

## 4. Khuyết điểm nhỏ phát hiện khi soát (không chặn ship, nên sửa)

- **D1 — `packaging/uninstall.bat` xóa sai khóa registry.** File bat ghi `reg delete …\Uninstall\TaskTrackerPro`, nhưng Inno đăng ký khóa `{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1`. Chạy `uninstall.bat` sẽ để lại mục "Task Tracker Pro" trong Settings → Apps (mục gỡ lỗi thời). Bộ gỡ chính `unins000.exe` của Inno xử lý đúng khóa nên không ảnh hưởng đường gỡ chuẩn. Sửa: đổi tên khóa trong `uninstall.bat` thành `{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1`.
- **D2 — Tài liệu trong thư mục `releases/v1.0.0/` trên đĩa local đã cũ (chỉ ảnh hưởng bản local, KHÔNG ảnh hưởng release trên GitHub).** `HUONG-DAN.md` + `CHECKLIST.md` local vẫn là bản của thiết kế cũ build-trên-máy (ghi "cần mạng, winget tải SDK, build lúc cài", ngày 03/12 06:26), trong khi file exe đã là bản Inno mới (12:26). Đã kiểm tra trên GitHub: `releases/v1.0.0/HUONG-DAN.md` trên main **là bản mới** ("build sẵn bằng GitHub Actions + Inno Setup… cài offline được, không cần mạng, không cài SDK"). Cần đồng bộ thư mục local từ repo trước khi gửi gì cho Chủ tịch — nếu anh đọc nhầm bản local cũ sẽ làm theo hướng dẫn sai.

## 5. Vì sao không chạy được bộ cài trên VM này (ghi rõ để lần sau khỏi mất thời gian)

Hai đường kiểm chứng trực tiếp đều bị chặn ở tầng môi trường, không phải do bộ cài:

1. **Wine 32-bit không cài được.** File exe là PE32 (32-bit) nên cần `wine32:i386`. `apt-get install wine32:i386` thất bại ở khâu giải quyết phụ thuộc: ảnh VM này dùng `libzstd1:amd64` bản build riêng có hậu tố `+hatch2` (`1.5.5+dfsg2-2build1.1+hatch2`), trong khi bản i386 trên kho Ubuntu là `1.5.5+dfsg2-2build1.1` — luật multiarch bắt hai kiến trúc phải cùng phiên bản nên không bao giờ cài chung được. Các gói i386 nền tảng (`libsystemd0`…) cũng bị kéo theo. Đã thử 2 lần (kèm `apt-get update` lại, mirror có lúc chậm 7,6 KB/s, lúc chạy được) — kết quả như nhau. Đây là giới hạn của ảnh VM, không sửa được bằng cách cài thêm gói.
2. **`innoextract` 1.9 không đọc được Inno Setup 6.7.0.** Đã thử: `Warning: Unexpected setup loader revision: 2 / Setup loader checksum mismatch! / Could not determine setup data version!` — đúng như cảnh báo sẵn trong `packaging/CHECKLIST.md` (chỉ đọc tới 6.0.5). Không có công cụ giải nén Inno 6.7 nào khác trên VM.

Hệ quả: **cài im lặng, gỡ cài đặt, khóa uninstall, selfcheck chạy thật, Web 8080 live, shortcut Desktop/Start Menu — 6 mục Giám đốc giao — đều chưa được kiểm chứng độc lập.** Bằng chứng duy nhất cho 6 mục này là bước "Verify silent install on runner" của chính workflow CI (cài thật → đối chiếu từng file + hash → kiểm shortcut/registry → gỡ → dữ liệu còn; log ghi `INSTALL VERIFY OK` thì job mới chạy tiếp tới bước tạo release). Release v1.0.0 tồn tại với đúng file exe này chứng tỏ bước đó đã qua trên runner Windows — nhưng đó là tự kiểm của CI, không phải kiểm chứng độc lập.

## 6. Đề nghị

1. **Trình Chủ tịch test máy thật** — đây là cửa còn lại duy nhất cho 6 mục chưa kiểm chứng. Nhờ anh chạy wizard (chọn thư mục, tick icon Desktop), kiểm tra app tự mở, shortcut Desktop/Start Menu, Settings → Apps có "Task Tracker Pro", gỡ cài đặt rồi kiểm dữ liệu còn lại, và gửi lại `%TEMP%\ttpro_selfcheck.log` + `%TEMP%\ttpro_install.log` nếu có lỗi.
2. Trước khi gửi cho Chủ tịch: đồng bộ `releases/v1.0.0/HUONG-DAN.md` + `CHECKLIST.md` local từ GitHub (D2), và sửa khóa registry trong `uninstall.bat` (D1) ở lần build sau (không cần build lại gấp vì đường gỡ chuẩn không bị ảnh hưởng).
3. Không cần vòng kiểm chứng độc lập khác trên VM cho bộ cài này — mọi tầng kiểm chứng được trên Linux đã xong; phần còn lại chỉ Windows thật mới trả lời được.

## 7. Bằng chứng kèm theo

- `test-team/evidence/installer-v1.0.0/publish-manifest-ci.txt` — manifest của CI (lấy từ GitHub).
- `test-team/evidence/installer-v1.0.0/publish-ref-manifest.txt` — manifest của bản publish độc lập build lại trên VM.
- `test-team/evidence/installer-v1.0.0/publish-ref/` — cây publish độc lập (474 file, 164 MB; chỉ dùng để đối chiếu, không chạy).
- Đối chiếu hash + giải thích CRLF: đã tính lại trực tiếp trong phiên kiểm chứng (wwwroot CRLF khớp 100% với manifest CI).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 03/12/2026.*
