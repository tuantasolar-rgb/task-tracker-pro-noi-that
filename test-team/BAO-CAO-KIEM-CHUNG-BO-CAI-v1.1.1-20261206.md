# BÁO CÁO KIỂM CHỨNG BỘ CÀI — Task Tracker Pro v1.1.1 (Inno Setup, build CI mới)

> **Kết luận: ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH TEST MÁY THẬT — nhưng chưa kết luận ĐẠT cuối cùng cho bộ cài.**
> **Ngày kiểm chứng:** 06/12/2026 (trưa, giờ VN). **Người kiểm chứng:** Phòng Kiểm thử độc lập.
> **File được kiểm chứng:** `CaiDat-TaskTrackerPro-v1.1.1.exe` trong `~/workspace/task-tracker-pro-noi-that/releases/v1.1.1/`.
> **Không sửa code, không sửa bộ cài.** Chỉ kiểm chứng độc lập và báo cáo.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| File: dung lượng + SHA256 | **PASS** — 51.103.385 byte, SHA256 `896F7C3E…3A04D`, khớp BUILD-RECEIPT.md (lấy từ GitHub, commit receipt `2c5da8d8`) và SHA256SUMS.txt |
| Định dạng: Inno Setup | **PASS** — Inno Setup 6.7.0, VersionInfo **1.1.1.0** (đọc từ version resource UTF-16LE) |
| Nguồn gốc build | **PASS** — workflow run **47606844979**, commit `331079d2` ("Task Tracker Pro V1.1.1: sua chon nguoi dung mac dinh + banner mau"), receipt commit `2c5da8d8` trên main, 06/12/2026 04:12 UTC |
| Nội dung bộ cài (474 file) | **PASS** — danh sách file khớp 100% với publish-manifest của CI; 464/474 hash khớp với bản publish độc lập build lại trên VM; 10 hash lệch đã giải thích được hết (xem §3) |
| Mã nguồn trong bộ cài | **PASS** — 6 file then chốt (`TaskService.cs`, `App.xaml.cs`, `MainWindow.xaml.cs`, `SampleDataService.cs`, `uninstall.bat`, `TaskTrackerPro.iss`) của workspace khớp byte với GitHub tại commit `331079d2` |
| 2 sửa cho 1.1.1 có trong bản đóng gói | **PASS** — `PickDefaultUser` có trong `TaskService.cs` tại `331079d2`, `App.xaml.cs` dùng nó thay `users.First()`; constructor `MainWindow` gọi `RefreshSampleBanner()`. Cả 2 đã được kiểm chứng độc lập là hoạt động đúng ở vòng trước (probe v4b 7/7, SmokeTest 89/89 — xem §2.5) |
| Script Inno Setup | **PASS** — soát `TaskTrackerPro.iss`: phiên bản 1.1.1; logic lõi giữ nguyên (cài per-user, không SDK/winget/mạng lúc cài, selfcheck + rollback, shortcut qua registry Shell Folders, gỡ giữ dữ liệu) |
| `uninstall.bat` khóa `_is1` | **PASS** — khóa đúng `{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1` (kiểm ở tầng script; chạy thật trên Windows chưa kiểm chứng được) |
| Tài liệu đi kèm | **PASS** — `CHECKLIST.md` + `HUONG-DAN.md` đã lên 1.1.1; HUONG-DAN.md ghi đúng sửa mới ("Từ v1.1.1, app luôn mở với tài khoản Quản lý nên nhóm này luôn hiện"); mục "Giới hạn đã biết" đúng hiện trạng (F3, O5, O1, O2 + chưa kiểm chứng trên Windows thật) |
| Cài im lặng / gỡ / key uninstall / selfcheck / Web 8080 / shortcut | **CHƯA KIỂM CHỨNG ĐỘC LẬP** — không chạy được bộ cài trên VM này (xem §5). Bằng chứng duy nhất là bước verify của chính CI trên runner Windows (release tồn tại ⇒ bước verify đã qua — không phải kiểm chứng độc lập) |
| **Kết luận** | **Chưa đủ bằng chứng độc lập để đóng dấu ĐẠT cho bộ cài.** Cửa tiếp theo là test trên máy Windows thật của Chủ tịch — đúng quy trình. Không chặn việc trình Chủ tịch test; không coi bộ cài đã qua kiểm chứng độc lập. |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 File và nguồn gốc (đối chiếu trực tiếp với GitHub)

- `CaiDat-TaskTrackerPro-v1.1.1.exe`: **51.103.385 byte**, SHA256 `896F7C3EA5DF6C311892C2F81D108CC0D49078D13480D00F315007E1F6E3A04D` — tính lại từ file trên đĩa, khớp `SHA256SUMS.txt`.
- `BUILD-RECEIPT.md` lấy từ GitHub (`releases/v1.1.1/BUILD-RECEIPT.md`, ref `main`, commit receipt `2c5da8d8`): ghi run `47606844979`, commit `331079d29908cc544139f445e392bc5a07784fa9`, size `51103385`, SHA256 `896F7C3E…3A04D`, publish files `474`, "dotnet publish win-x64 self-contained (.NET 8) + Inno Setup 6", "KHONG dung: winget / SDK tren may nguoi dung / restore luc cai / mang luc cai". **Khớp toàn bộ với file trên đĩa.**
- Lịch sử commit trên main (qua GitHub): `2c5da8d8` "Build v1.1.1: installer + receipt [skip ci]" ← `331079d2` "Task Tracker Pro V1.1.1: sua chon nguoi dung mac dinh + banner mau" ← `04883c9f` "Workflow 1.1.1 [skip ci]" ← `838dc29f` (receipt v1.1.0). Chuỗi này khớp đúng diễn biến đóng gói sáng 06/12 mà Giám đốc đã báo (workflow sửa qua trình duyệt, code đẩy qua API, CI chạy đúng 1 lượt).
- Chuỗi `strings` trên file exe: `Inno Setup Setup Data (6.7.0)`, `Inno Setup Messages (6.5.0)`, version resource UTF-16LE `1.1.1` / `1.1.1.0` (`FileVersion`/`ProductVersion`). **Không còn dấu vết của bản 1.1.0 hay bản stub/setup.bat cũ.**
- File exe nhỏ hơn 1.1.0 đúng 280 byte (51.103.385 so với 51.103.665) — lệch này nằm trong biên độ nén của payload khi mã nguồn đổi ít (2 sửa nhỏ); danh sách file publish vẫn đủ 474, không thiếu file nào (xem §2.2), nên không phải dấu hiệu thiếu nội dung.

### 2.2 Nội dung bộ cài — đối chiếu với publish-manifest của CI

- Lấy `publish-manifest.txt` từ GitHub (474 dòng) — **khớp 100% với file manifest trong `releases/v1.1.1/`** (so bằng `diff`, không khác 1 byte).
- So với bản publish độc lập build lại trên VM này (`~/dotnet8/dotnet publish … -r win-x64 --self-contained`, cùng mã nguồn, log trong `evidence/installer-v1.1.1/`):
  - **Danh sách file: 474/474 giống hệt nhau**, không thiếu, không thừa.
  - **464/474 hash khớp byte-for-byte** (toàn bộ runtime .NET 8, WPF, SQLite native, DLL thư viện).
  - **10 hash lệch — đã giải thích được hết, không phải lỗi nội dung (xem §3).**

### 2.3 Mã nguồn khớp với commit CI build

- `TaskService.cs`, `App.xaml.cs`, `MainWindow.xaml.cs`, `SampleDataService.cs`, `uninstall.bat`, `TaskTrackerPro.iss` của workspace **khớp byte** với GitHub tại commit `331079d2`. Suy ra: bộ cài mang đúng code đã qua kiểm thử độc lập (báo cáo kiểm chứng lại V1.1 + kiểm chứng nhanh 2 sửa: ĐẠT), không sửa code app sau test — đúng như Đội Code bàn giao.

### 2.4 Hai sửa cho 1.1.1 có trong bản đóng gói — đã kiểm chứng ở commit `331079d2`

- **F-D2 (mở app ưu tiên Quản lý):** `TaskService.cs` tại `331079d2` có `PickDefaultUser` (ưu tiên tài khoản Quản lý khi có, không có thì lấy người đầu tiên như trước); `App.xaml.cs` tại `331079d2` dùng `TaskService.PickDefaultUser(users)` thay `users.First()`.
- **F-D1 (banner refresh khi mở app):** constructor `MainWindow` tại `331079d2` gọi `RefreshSampleBanner()` (trước đây chỉ `RefreshAll()` mới gọi).
- **Cả 2 sửa đã được kiểm chứng độc lập là hoạt động đúng ở vòng trước** (báo cáo `BAO-CAO-KIEM-CHUNG-LAI-V1.1-20261206.md`, §8): probe v4b độc lập **7/7 PASS** (PickDefaultUser trên 5 danh sách người dùng + đối chiếu đường cũ), SmokeTest chạy lại độc lập **89/89 PASS**. Riêng F-D1 chỉ kiểm được bằng đọc code trên VM (WPF không chạy được trên Linux) — render thật vẫn phải nhờ Chủ tịch xác nhận trên máy thật sau khi cài 1.1.1: tạo đợt mẫu → tắt app → mở lại → banner còn hiện.

### 2.5 Soát script Inno Setup (`packaging/TaskTrackerPro.iss`)

- `#define MyAppVersion "1.1.1"`, `VersionInfoVersion=1.1.1.0`, `OutputBaseFilename=CaiDat-TaskTrackerPro-v1.1.1`, `AppVersion`/`UninstallDisplayName` đều 1.1.1.
- Logic lõi giữ nguyên như v1.0.0/v1.1.0 (đã soát ở các vòng trước): `DefaultDirName={userpf}\Task Tracker Pro`, `PrivilegesRequired=lowest`, `ArchitecturesAllowed=x64`, `AppId` cố định, selfcheck + rollback (`RunSelfCheck`, `KillOldApp`, `BackupOldApp`), shortcut qua registry Shell Folders, gỡ giữ dữ liệu `%LocalAppData%\TaskTrackerPro`. Không có bước nào gọi winget/SDK/restore/build/mạng.

### 2.6 `uninstall.bat` và tài liệu đi kèm

- `uninstall.bat` tại `331079d2` (khớp byte với đĩa): `reg delete "HKCU\...\Uninstall\{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1" /f` — đúng khóa Inno đăng ký. Chỉ kiểm được ở tầng script; chạy thật trên Windows chưa kiểm chứng được (bộ gỡ chuẩn `unins000.exe` không bị ảnh hưởng và đã được bước verify của CI kiểm tra).
- `CHECKLIST.md` + `HUONG-DAN.md` trong `releases/v1.1.1/` đã là bản 1.1.1 (không còn khuyết điểm tài liệu cũ như vòng v1.0.0). HUONG-DAN.md ghi đúng sửa mới của 1.1.1 ở mục dữ liệu mẫu; mục "Giới hạn đã biết (v1.1.1)" liệt kê đúng F3, O5, O1, O2 và ghi rõ phần chưa kiểm chứng trên Windows thật.

## 3. Giải thích 10 hash lệch với bản publish trên VM (đã kiểm chứng bằng tính lại)

Giống hệt mẫu ở v1.0.0 và v1.1.0 — không có lệch mới:

| Nhóm | File | Nguyên nhân đã kiểm chứng |
|---|---|---|
| wwwroot (3 file) | `index.html`, `app.js`, `styles.css` | **Checkout trên runner Windows dùng CRLF.** Tính lại SHA256 của file local sau khi đổi LF→CRLF: khớp **100%** với manifest CI (cả 3 file). Nội dung giống hệt, chỉ khác ký tự xuống dòng do Git for Windows. Không phải lỗi. |
| App build (7 file) | `TaskTrackerPro.exe/.dll/.pdb`, `TaskTrackerPro.Core.dll/.pdb`, `TaskTrackerPro.deps.json`, `TaskTrackerPro.runtimeconfig.json` | **Khác phiên bản SDK/compiler giữa runner CI (`setup-dotnet 8.x` mới nhất) và VM này (8.0.428).** Mã nguồn đã chứng minh giống hệt (§2.3); runtime pack giống hệt (464 file runtime khớp). File do compiler sinh ra khác hash khi khác bản compiler — hành vi bình thường, không phải lỗi nội dung. |

## 4. Vì sao không chạy được bộ cài trên VM này (ghi rõ, như vòng v1.0.0/v1.1.0)

Hai đường kiểm chứng trực tiếp đều bị chặn ở tầng môi trường, không phải do bộ cài:

1. **Wine 32-bit không cài được** — ảnh VM dùng `libzstd1:amd64` bản build riêng hậu tố `+hatch2`, luật multiarch bắt 2 kiến trúc cùng phiên bản nên `wine32:i386` không bao giờ giải quyết được phụ thuộc.
2. **`innoextract` 1.9 không đọc được Inno Setup 6.7.0.**

Hệ quả: **cài im lặng, gỡ cài đặt, khóa uninstall, selfcheck chạy thật, Web 8080 live, shortcut Desktop/Start Menu — 6 mục Giám đốc giao — đều chưa được kiểm chứng độc lập.** Bằng chứng duy nhất cho 6 mục này là bước "Verify silent install on runner" của chính workflow CI (đã đọc lại trong workflow hiện tại: cài thật → đối chiếu từng file + hash → kiểm shortcut/registry `_is1` → log selfcheck bắt buộc chứa `SELFCHECK OK` → gỡ → dữ liệu còn; in `INSTALL VERIFY OK` thì job mới chạy tiếp tới bước tạo release). Release v1.1.1 tồn tại với đúng file exe này chứng tỏ bước đó đã qua trên runner Windows — nhưng đó là tự kiểm của CI, không phải kiểm chứng độc lập.

## 5. Đề nghị

1. **Trình Chủ tịch test máy thật bản 1.1.1** (thay cho 1.1.0 đã bị thay thế): chạy wizard, app tự mở, shortcut Desktop/Start Menu, Settings → Apps có "Task Tracker Pro 1.1.1", gỡ rồi kiểm dữ liệu còn lại, thử `uninstall.bat`, vào S6 → nhóm "Dữ liệu mẫu" tạo 1 đợt mẫu rồi xóa, gửi `%TEMP%\ttpro_selfcheck.log` nếu có lỗi. Thêm 2 mục kiểm riêng cho 2 sửa lần này: (a) thêm người dùng tên "An" (Thợ) rồi tắt app mở lại — app vẫn mở với "Quản lý", nhóm S6 vẫn hiện; (b) tạo đợt mẫu → tắt app → mở lại — banner vàng vẫn hiện trên đầu màn hình.
2. Không cần vòng kiểm chứng độc lập khác trên VM cho bộ cài này — mọi tầng kiểm chứng được trên Linux đã xong; phần còn lại chỉ Windows thật mới trả lời được.

## 6. Bằng chứng kèm theo

- `test-team/evidence/installer-v1.1.1/publish-manifest-ci.txt` — manifest của CI (lấy từ GitHub).
- `test-team/evidence/installer-v1.1.1/publish-ref-manifest.txt` — manifest của bản publish độc lập build lại trên VM.
- Đối chiếu hash + giải thích CRLF: đã tính lại trực tiếp trong phiên kiểm chứng (wwwroot CRLF khớp 100% với manifest CI; 7 file app lệch do khác bản SDK).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 06/12/2026.*
