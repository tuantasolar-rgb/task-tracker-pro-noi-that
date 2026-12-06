# BÁO CÁO KIỂM CHỨNG BỘ CÀI — Task Tracker Pro v1.1.0 (Inno Setup, build CI mới)

> **Kết luận: ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH TEST MÁY THẬT — nhưng chưa kết luận ĐẠT cuối cùng cho bộ cài.**
> **Ngày kiểm chứng:** 04/12/2026 (tối, giờ VN). **Người kiểm chứng:** Phòng Kiểm thử độc lập.
> **File được kiểm chứng:** `CaiDat-TaskTrackerPro-v1.1.0.exe` trong `~/workspace/task-tracker-pro-noi-that/releases/v1.1.0/`.
> **Không sửa code, không sửa bộ cài.** Chỉ kiểm chứng độc lập và báo cáo.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| File: dung lượng + SHA256 | **PASS** — 51.103.665 byte, SHA256 `697303E5…1F52F`, khớp BUILD-RECEIPT.md (lấy từ GitHub, commit receipt `838dc29f`) và SHA256SUMS.txt |
| Định dạng: Inno Setup | **PASS** — Inno Setup 6.7.0, VersionInfo **1.1.0.0** (đọc từ version resource UTF-16LE; chuỗi ASCII `version="1.0.0.0"` trong file là manifest của chính stub Inno, không phải phiên bản bộ cài — đã kiểm chứng riêng, xem §3) |
| Nguồn gốc build | **PASS** — workflow run **47334760195**, commit `07118159` ("Task Tracker Pro V1.1.0: du lieu mau + sua uninstall _is1"), receipt commit `838dc29f` trên main, 04/12/2026 12:31 UTC |
| Nội dung bộ cài (474 file) | **PASS** — danh sách file khớp 100% với publish-manifest của CI; 464/474 hash khớp với bản publish độc lập build lại trên VM; 10 hash lệch đã giải thích được hết (xem §3) |
| Mã nguồn trong bộ cài | **PASS** — đúng code V1.1 đã qua kiểm thử độc lập: `SampleDataService.cs`, `TaskService.cs`, `TaskTrackerPro.iss`, `uninstall.bat` của workspace khớp byte với GitHub tại commit `07118159` |
| Script Inno Setup | **PASS** — soát `TaskTrackerPro.iss`: phiên bản 1.1.0; logic lõi giữ nguyên (cài per-user, không SDK/winget/mạng lúc cài, selfcheck + rollback, shortcut qua registry Shell Folders, gỡ giữ dữ liệu) |
| Điểm mới (1) uninstall.bat sửa khóa _is1 | **PASS ở tầng script** — khóa đúng `{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1` (khuyết điểm D1 của v1.0.0 đã đóng); việc chạy thật `uninstall.bat` trên Windows chưa kiểm chứng được (xem §5) |
| Điểm mới (2) HUONG-DAN.md mục dữ liệu mẫu | **PASS** — mục "Dữ liệu mẫu để test (mới ở v1.1.0)" có trong cả `packaging/` và `releases/v1.1.0/`, nội dung đúng số liệu đã test (2 dự án, 12 việc, 4 vật tư, 9 ảnh giữ chỗ, checklist + nghiệm thu, chỉ Admin, không tự seed) |
| O1/O2 (ghi vòng sau) | **Đúng như chỉ đạo** — cả hai đã ghi vào `V1.1-VIEC-NHO-VONG-SAU.md`, không sửa trong bản này; code trong bộ cài vẫn còn O1/O2 như đã test (không tính lỗi) |
| Cài im lặng / gỡ / key uninstall / selfcheck / Web 8080 / shortcut | **CHƯA KIỂM CHỨNG ĐỘC LẬP** — không chạy được bộ cài trên VM này (xem §5). Bằng chứng duy nhất là bước verify của chính CI trên runner Windows (release tồn tại ⇒ bước verify đã qua — không phải kiểm chứng độc lập) |
| **Kết luận** | **Chưa đủ bằng chứng độc lập để đóng dấu ĐẠT cho bộ cài.** Cửa tiếp theo là test trên máy Windows thật của Chủ tịch — đúng quy trình (Chủ tịch là cổng test máy thật). Không chặn việc trình Chủ tịch test; không coi bộ cài đã qua kiểm chứng độc lập. |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 File và nguồn gốc (đối chiếu trực tiếp với GitHub)

- `CaiDat-TaskTrackerPro-v1.1.0.exe`: **51.103.665 byte**, SHA256 `697303E55B16FB5FFE5633B9EF25C85AA0B80226D1D793C6951B0E70CF91F52F` — tính lại từ file trên đĩa, khớp `SHA256SUMS.txt`.
- `BUILD-RECEIPT.md` lấy từ GitHub (`releases/v1.1.0/BUILD-RECEIPT.md`, ref `main`, commit receipt `838dc29f`): ghi run `47334760195`, commit `0711815921e8cdfc13e93cd0f79976e5480ab94c`, size `51103665`, SHA256 `697303E5…1F52F`, publish files `474`, "dotnet publish win-x64 self-contained (.NET 8) + Inno Setup 6", "KHONG dung: winget / SDK tren may nguoi dung / restore luc cai / mang luc cai". **Khớp toàn bộ với file trên đĩa.**
- Lịch sử commit trên main (qua GitHub): `838dc29f` "Build v1.1.0: installer + receipt [skip ci]" ← `07118159` "Task Tracker Pro V1.1.0: du lieu mau + sua uninstall _is1" ← `ab033bf` "Workflow 1.1.0 [skip ci]" ← `d50bcdfa` (receipt v1.0.0). Chuỗi này khớp đúng diễn biến đóng gói tối 04/12 mà Giám đốc đã báo (workflow sửa qua trình duyệt, code đẩy qua API lúc 19:29).
- Chuỗi `strings` trên file exe: `Inno Setup Setup Data (6.7.0)`, `Inno Setup Messages (6.5.0)`, version resource UTF-16LE `1.1.0` / `1.1.0.0` (`FileVersion`/`ProductVersion`). **Không còn dấu vết của bản v1.0.0 hay bản stub/setup.bat cũ trong file exe mới.**

### 2.2 Nội dung bộ cài — đối chiếu với publish-manifest của CI

- Lấy `publish-manifest.txt` từ GitHub (474 dòng) — **khớp 100% với file manifest trong `releases/v1.1.0/`** (so bằng `diff`, không khác 1 byte).
- So với bản publish độc lập build lại trên VM này (`~/dotnet8/dotnet publish … -r win-x64 --self-contained`, cùng mã nguồn, log trong `evidence/installer-v1.1.0/`):
  - **Danh sách file: 474/474 giống hệt nhau**, không thiếu, không thừa.
  - **464/474 hash khớp byte-for-byte** (toàn bộ runtime .NET 8, WPF, SQLite native, DLL thư viện).
  - **10 hash lệch — đã giải thích được hết, không phải lỗi nội dung (xem §3).**
- Hash wwwroot trong manifest CI đã đổi đúng theo code V1.1 so với v1.0.0 (`app.js` và `styles.css` khác — do thêm chip MẪU; `index.html` giữ nguyên) — khớp với thay đổi code đã test.

### 2.3 Mã nguồn khớp với commit CI build

- `SampleDataService.cs`, `TaskService.cs`, `TaskTrackerPro.iss`, `uninstall.bat` của workspace **khớp byte** với GitHub tại commit `07118159`. Suy ra: bộ cài mang đúng code V1.1 đã qua kiểm thử độc lập (báo cáo V1.1: ĐẠT), không sửa code app trong lần đóng gói này — đúng như Đội Code bàn giao.

### 2.4 Soát script Inno Setup (`packaging/TaskTrackerPro.iss`)

- `#define MyAppVersion "1.1.0"`, `VersionInfoVersion=1.1.0.0`, `OutputBaseFilename=CaiDat-TaskTrackerPro-v1.1.0`, `AppVersion`/`UninstallDisplayName` đều 1.1.0.
- Logic lõi giữ nguyên như v1.0.0 (đã soát ở vòng trước): `DefaultDirName={userpf}\Task Tracker Pro`, `PrivilegesRequired=lowest`, `ArchitecturesAllowed=x64`, `AppId` cố định, selfcheck + rollback (`RunSelfCheck`, `KillOldApp`, `BackupOldApp`), shortcut qua registry Shell Folders, gỡ giữ dữ liệu `%LocalAppData%\TaskTrackerPro`. Không có bước nào gọi winget/SDK/restore/build/mạng.

### 2.5 Điểm mới (1) — `uninstall.bat` đã sửa khóa `_is1` (khuyết điểm D1 của v1.0.0 đã đóng)

- Dòng lệnh gỡ khóa giờ là: `reg delete "HKCU\...\Uninstall\{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1" /f` — **đúng khóa Inno đăng ký**. Lần trước là `...\Uninstall\TaskTrackerPro` (không bao giờ tồn tại).
- File bat cũng đã có sẵn cờ chống bẫy backslash cuối (`APPDIR` cắt `\` cuối ngay đầu file, theo bài học AGENTS.md).
- Giới hạn: chỉ kiểm chứng được ở **tầng nội dung script** — việc chạy thật `uninstall.bat` trên Windows (lệnh `reg delete` có xóa được khóa không, file dọn dẹp `ttpro_cleanup.bat` có chạy không) chưa kiểm chứng được trên VM. Bộ gỡ chuẩn `unins000.exe` của Inno không bị ảnh hưởng và đã được bước verify của CI kiểm tra (khóa `_is1` tồn tại sau cài, biến mất sau gỡ).

### 2.6 Điểm mới (2) — `HUONG-DAN.md` có mục dữ liệu mẫu

- Mục **"Dữ liệu mẫu để test (mới ở v1.1.0)"** có trong cả `packaging/HUONG-DAN.md` và `releases/v1.1.0/HUONG-DAN.md` (hai bản giống nhau). Nội dung đúng số liệu đã test: S6 → nhóm "Dữ liệu mẫu" (chỉ Quản lý thấy); tạo 1 đợt = 2 dự án, 12 việc, 4 vật tư, 9 ảnh giữ chỗ có chữ `[MẪU]` + checklist và nghiệm thu; tiền tố `[MẪU]` + chip MẪU; xóa toàn bộ trong 1 lần (nút trong nhóm hoặc link trên dải đầu màn hình); dữ liệu thật không bị ảnh hưởng, còn dữ liệu thật gắn vào thì app chặn xóa và liệt kê rõ; không tự tạo khi cài/mở app.
- Khác với v1.0.0: tài liệu trong `releases/v1.1.0/` lần này **đã là bản mới** (CHECKLIST.md cũng đã lên 1.1.0) — khuyết điểm D2 của vòng trước (tài liệu local cũ) không còn.

### 2.7 O1/O2 — ghi vòng sau, không sửa trong bản này

- File `V1.1-VIEC-NHO-VONG-SAU.md` đã ghi đủ O1 (xóa file ảnh mẫu sau commit DB) và O2 (tạo dòng Photo khi generator ảnh `null`), kèm vị trí code và hướng sửa — đúng chỉ đạo của Giám đốc. Code trong bộ cài vẫn còn O1/O2 như bản đã test (đã xác nhận trong báo cáo V1.1) — **không tính lỗi**.

## 3. Giải thích 10 hash lệch với bản publish trên VM (đã kiểm chứng bằng tính lại)

Giống hệt mẫu ở v1.0.0 — không có lệch mới:

| Nhóm | File | Nguyên nhân đã kiểm chứng |
|---|---|---|
| wwwroot (3 file) | `index.html`, `app.js`, `styles.css` | **Checkout trên runner Windows dùng CRLF.** Tính lại SHA256 của file local sau khi đổi LF→CRLF: khớp **100%** với manifest CI (cả 3 file). Nội dung giống hệt, chỉ khác ký tự xuống dòng do Git for Windows. Không phải lỗi. |
| App build (7 file) | `TaskTrackerPro.exe/.dll/.pdb`, `TaskTrackerPro.Core.dll/.pdb`, `TaskTrackerPro.deps.json`, `TaskTrackerPro.runtimeconfig.json` | **Khác phiên bản SDK/compiler giữa runner CI (`setup-dotnet 8.x` mới nhất) và VM này (8.0.428).** Mã nguồn đã chứng minh giống hệt (§2.3); runtime pack giống hệt (464 file runtime khớp). File do compiler sinh ra khác hash khi khác bản compiler — hành vi bình thường, không phải lỗi nội dung. |

**Lưu ý về chuỗi `version="1.0.0.0"`:** khi chạy `strings` thường sẽ thấy dòng này trong cả exe v1.0.0 và v1.1.0 — đó là `version` trong **XML manifest của chính stub Inno Setup** (`assemblyIdentity version="1.0.0.0"`, luôn là 1.0.0.0), không phải phiên bản của bộ cài. Phiên bản thật nằm trong version resource UTF-16LE: v1.1.0 exe ghi `1.1.0` / `1.1.0.0` (đã kiểm bằng `strings -e l`), v1.0.0 exe ghi `1.0.0` / `1.0.0.0`. Không có sai phiên bản.

## 4. Ghi nhận nhỏ (không tính lỗi)

- **N1 (cách diễn đạt trong HUONG-DAN.md):** mục dữ liệu mẫu viết link xóa nằm "trên dải vàng đầu màn hình" — thực ra dải banner có nền thẻ tối `#1E222D`, chỉ có viền trái vàng 3px (chữ "Xóa dữ liệu mẫu" màu đỏ). Người đọc vẫn tìm được, nhưng diễn đạt đúng hơn là "dải thông báo đầu màn hình (viền vàng bên trái)". Sửa 1 chữ ở lần đóng gói sau, không cần build lại.

## 5. Vì sao không chạy được bộ cài trên VM này (ghi rõ, như vòng v1.0.0)

Hai đường kiểm chứng trực tiếp đều bị chặn ở tầng môi trường, không phải do bộ cài (đã ghi chi tiết trong báo cáo v1.0.0, không nhắc lại dài):

1. **Wine 32-bit không cài được** — ảnh VM dùng `libzstd1:amd64` bản build riêng hậu tố `+hatch2`, luật multiarch bắt 2 kiến trúc cùng phiên bản nên `wine32:i386` không bao giờ giải quyết được phụ thuộc.
2. **`innoextract` 1.9 không đọc được Inno Setup 6.7.0.**

Hệ quả: **cài im lặng, gỡ cài đặt, khóa uninstall, selfcheck chạy thật, Web 8080 live, shortcut Desktop/Start Menu — 6 mục Giám đốc giao — đều chưa được kiểm chứng độc lập.** Bằng chứng duy nhất cho 6 mục này là bước "Verify silent install on runner" của chính workflow CI (đã đọc lại trong workflow hiện tại: cài thật → đối chiếu từng file + hash → kiểm shortcut/registry `_is1` → log selfcheck bắt buộc chứa `SELFCHECK OK` → gỡ → dữ liệu còn; in `INSTALL VERIFY OK` thì job mới chạy tiếp tới bước tạo release). Release v1.1.0 tồn tại với đúng file exe này chứng tỏ bước đó đã qua trên runner Windows — nhưng đó là tự kiểm của CI, không phải kiểm chứng độc lập.

## 6. Đề nghị

1. **Trình Chủ tịch test máy thật** — đây là cửa còn lại duy nhất cho 6 mục chưa kiểm chứng. Nhờ anh chạy wizard (chọn thư mục, tick icon Desktop), kiểm tra app tự mở, shortcut Desktop/Start Menu, Settings → Apps có "Task Tracker Pro 1.1.0", gỡ cài đặt rồi kiểm dữ liệu còn lại, thử `uninstall.bat` (điểm mới lần này) và gửi lại `%TEMP%\ttpro_selfcheck.log` nếu có lỗi. Thêm 1 mục cho anh: vào S6 → nhóm "Dữ liệu mẫu" tạo 1 đợt mẫu rồi xóa (luồng đã qua test độc lập, giờ kiểm trên máy thật).
2. Không cần vòng kiểm chứng độc lập khác trên VM cho bộ cài này — mọi tầng kiểm chứng được trên Linux đã xong; phần còn lại chỉ Windows thật mới trả lời được.

## 7. Bằng chứng kèm theo

- `test-team/evidence/installer-v1.1.0/publish-manifest-ci.txt` — manifest của CI (lấy từ GitHub).
- `test-team/evidence/installer-v1.1.0/publish-ref-manifest.txt` — manifest của bản publish độc lập build lại trên VM.
- Đối chiếu hash + giải thích CRLF: đã tính lại trực tiếp trong phiên kiểm chứng (wwwroot CRLF khớp 100% với manifest CI; 7 file app lệch do khác bản SDK).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 04/12/2026.*
