# BÁO CÁO KIỂM CHỨNG BỘ CÀI — Task Tracker Pro v1.2.0 (Inno Setup, build CI mới)

> **Kết luận: ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH TEST MÁY THẬT — nhưng chưa kết luận ĐẠT cuối cùng cho bộ cài.**
> **Ngày kiểm chứng:** 06/12/2026 (trưa, giờ VN). **Người kiểm chứng:** Phòng Kiểm thử độc lập.
> **File được kiểm chứng:** `CaiDat-TaskTrackerPro-v1.2.0.exe` trong `~/workspace/task-tracker-pro-noi-that/releases/v1.2.0/`.
> **Không sửa code, không sửa bộ cài.** Chỉ kiểm chứng độc lập và báo cáo.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| File: dung lượng + SHA256 | **PASS** — 51.453.415 byte, SHA256 `048C25FC…89827`, khớp BUILD-RECEIPT.md (lấy từ GitHub, commit receipt `63f16d8d`) và SHA256SUMS.txt |
| Định dạng: Inno Setup | **PASS** — Inno Setup 6.7.0, VersionInfo **1.2.0.0** (đọc từ version resource UTF-16LE) |
| Nguồn gốc build | **PASS** — workflow run **47612586056**, commit `0590dd36` ("Task Tracker Pro V1.2.0: dashboard S7 + polish"), receipt commit `63f16d8d` trên main, 06/12/2026 05:22 UTC |
| Nội dung bộ cài (477 file) | **PASS** — danh sách file khớp 100% với publish-manifest của CI; 467/477 hash khớp với bản publish độc lập build lại trên VM; 10 hash lệch đã giải thích được hết (xem §3). So với 1.1.1 chỉ thêm đúng 3 file OxyPlot, không bớt file nào |
| Mã nguồn trong bộ cài | **PASS** — 14 file then chốt (`DashboardService.cs`, `DashboardPdf.cs`, `DashboardView.xaml/.xaml.cs`, `MainWindow.xaml/.xaml.cs`, `TaskService.cs`, `App.xaml.cs`, `WebApi.cs`, `uninstall.bat`, `TaskTrackerPro.iss`, `TaskTrackerPro.Wpf.csproj`, `wwwroot/app.js`, `wwwroot/index.html`) của workspace khớp byte với GitHub tại commit `0590dd36` |
| Dashboard S7 + polish + OxyPlot có trong bản đóng gói | **PASS** — `DashboardService.GetDashboard` + quy tắc BĐ3 đã duyệt có trong `DashboardService.cs` tại `0590dd36`; `DashboardView` có mặt; `OxyPlot.Wpf 2.2.0` trong csproj; 3 file DLL OxyPlot có trong manifest CI và khớp byte với gói NuGet 2.2.0 thật (xem §2.5) |
| Script Inno Setup | **PASS** — soát `TaskTrackerPro.iss`: phiên bản 1.2.0; logic lõi giữ nguyên (cài per-user, không SDK/winget/mạng lúc cài, selfcheck + rollback, shortcut qua registry Shell Folders, gỡ giữ dữ liệu) |
| `uninstall.bat` khóa `_is1` | **PASS** — khóa đúng `{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1` (kiểm ở tầng script; chạy thật trên Windows chưa kiểm chứng được) |
| Tài liệu đi kèm | **PASS** — `CHECKLIST.md` + `HUONG-DAN.md` đã lên 1.2.0; HUONG-DAN.md có mục "Dashboard (mới ở v1.2.0)" mô tả đúng 6 biểu đồ, lọc, drill-down, xuất báo cáo, quyền xem; mục "Giới hạn đã biết" đúng hiện trạng, trừ 1 chữ cũ (ghi nhận N1, §5) |
| Cài im lặng / gỡ / key uninstall / selfcheck / Web 8080 / shortcut | **CHƯA KIỂM CHỨNG ĐỘC LẬP** — không chạy được bộ cài trên VM này (xem §4). Bằng chứng duy nhất là bước verify của chính CI trên runner Windows (release tồn tại ⇒ bước verify đã qua — không phải kiểm chứng độc lập) |
| **Kết luận** | **Chưa đủ bằng chứng độc lập để đóng dấu ĐẠT cho bộ cài.** Cửa tiếp theo là test trên máy Windows thật của Chủ tịch — đúng quy trình. Không chặn việc trình Chủ tịch test; không coi bộ cài đã qua kiểm chứng độc lập. |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 File và nguồn gốc (đối chiếu trực tiếp với GitHub)

- `CaiDat-TaskTrackerPro-v1.2.0.exe`: **51.453.415 byte**, SHA256 `048C25FC2B4D5EB569E9ABBAA052C29F0E590CE91F4D40AF9D7A744A05189827` — tính lại từ file trên đĩa, khớp `SHA256SUMS.txt`.
- `BUILD-RECEIPT.md` lấy từ GitHub (`releases/v1.2.0/BUILD-RECEIPT.md`, ref `main`, commit receipt `63f16d8d`): ghi run `47612586056`, commit `0590dd367d22221e7f69f04a0fd7ac9e4fdaa48d`, size `51453415`, SHA256 `048C25FC…89827`, publish files `477`, "dotnet publish win-x64 self-contained (.NET 8) + Inno Setup 6", "KHONG dung: winget / SDK tren may nguoi dung / restore luc cai / mang luc cai". **Khớp toàn bộ với file trên đĩa.**
- Lịch sử commit trên main (qua GitHub): `63f16d8d` "Build v1.2.0: installer + receipt [skip ci]" ← `0590dd36` "Task Tracker Pro V1.2.0: dashboard S7 + polish" ← `d99d6c75` "Workflow 1.2.0 [skip ci]" ← `2c5da8d8` (receipt v1.1.1). Chuỗi này khớp đúng diễn biến đóng gói sáng 06/12 mà Giám đốc đã báo.
- Chuỗi `strings` trên file exe: `Inno Setup Setup Data (6.7.0)`, version resource UTF-16LE `1.2.0` / `1.2.0.0` (`FileVersion`/`ProductVersion`). **Không còn dấu vết của bản 1.1.1 hay bản stub/setup.bat cũ.**
- File exe lớn hơn 1.1.1 đúng 350.030 byte — giải thích được: 3 file DLL OxyPlot mới trong gói (xem §2.2); danh sách file publish đủ 477, không thiếu file nào.

### 2.2 Nội dung bộ cài — đối chiếu với publish-manifest của CI

- Lấy `publish-manifest.txt` từ GitHub (477 dòng) — **khớp 100% với file manifest trong `releases/v1.2.0/`** (so bằng `diff`, không khác 1 byte).
- So với bản publish độc lập build lại trên VM này (`~/dotnet8/dotnet publish … -r win-x64 --self-contained`, cùng mã nguồn, log trong `evidence/installer-v1.2.0/`):
  - **Danh sách file: 477/477 giống hệt nhau**, không thiếu, không thừa.
  - **467/477 hash khớp byte-for-byte** (toàn bộ runtime .NET 8, WPF, SQLite native, DLL thư viện, **cả 3 file OxyPlot mới**).
  - **10 hash lệch — đã giải thích được hết, không phải lỗi nội dung (xem §3).**
- So với manifest 1.1.1 (474 file): **chỉ thêm đúng 3 file** — `OxyPlot.dll`, `OxyPlot.Wpf.dll`, `OxyPlot.Wpf.Shared.dll`; **không bớt file nào**. Đúng phạm vi V1.2 (chỉ thêm thư viện biểu đồ).

### 2.3 Mã nguồn khớp với commit CI build

- 14 file then chốt của workspace **khớp byte** với GitHub tại commit `0590dd36`. Suy ra: bộ cài mang đúng code đã qua kiểm thử độc lập V1.2 (báo cáo `BAO-CAO-KIEM-THU-V1.2-20261206.md`: ĐẠT — build 0/0, SmokeTest 111/111, DashboardWebProbe 27/27, probe v5 27/27), không sửa code app sau test — đúng như Đội Code bàn giao.

### 2.4 Dashboard S7 + polish + OxyPlot có trong bản đóng gói — đã kiểm chứng ở commit `0590dd36`

- **Dashboard S7:** `DashboardService.cs` tại `0590dd36` có `GetDashboard` + đúng quy tắc BĐ3 đã duyệt (`(to.DayNumber - from.DayNumber) / 7 + 1`, tối đa 8); `DashboardView.xaml` + `DashboardView.xaml.cs` có mặt; `MainWindow.xaml/.xaml.cs` có mục Dashboard thứ 2.
- **Polish P-1..P-8:** `App.xaml.cs` tại `0590dd36` có nối `DashboardService` vào WebApi (sửa lỗi 503); các file view đã kiểm ở vòng V1.2.
- **OxyPlot:** `TaskTrackerPro.Wpf.csproj` tại `0590dd36` có `PackageReference OxyPlot.Wpf 2.2.0`; 3 DLL OxyPlot trong manifest CI khớp byte với bản publish độc lập build lại trên VM; `OxyPlot.dll` trong manifest (SHA256 `1D3E6BD6…`) khớp đúng file gói NuGet 2.2.0 trong cache (`~/.nuget/packages/oxyplot.core/2.2.0/`, 705.536 byte) — **đúng là nhị phân NuGet gốc, không phải DLL lạ**.

### 2.5 Soát script Inno Setup (`packaging/TaskTrackerPro.iss`)

- `#define MyAppVersion "1.2.0"`, `VersionInfoVersion=1.2.0.0`, `OutputBaseFilename=CaiDat-TaskTrackerPro-v1.2.0`, `AppVersion`/`UninstallDisplayName` đều 1.2.0.
- Logic lõi giữ nguyên như v1.0.0/v1.1.0/v1.1.1 (đã soát ở các vòng trước): `DefaultDirName={userpf}\Task Tracker Pro`, `PrivilegesRequired=lowest`, `ArchitecturesAllowed=x64`, `AppId` cố định, selfcheck + rollback (`RunSelfCheck`, `KillOldApp`, `BackupOldApp`), shortcut qua registry Shell Folders, gỡ giữ dữ liệu `%LocalAppData%\TaskTrackerPro`. Không có bước nào gọi winget/SDK/restore/build/mạng.

### 2.6 `uninstall.bat` và tài liệu đi kèm

- `uninstall.bat` tại `0590dd36` (khớp byte với đĩa): `reg delete "HKCU\...\Uninstall\{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1" /f` — đúng khóa Inno đăng ký. Chỉ kiểm được ở tầng script; chạy thật trên Windows chưa kiểm chứng được (bộ gỡ chuẩn `unins000.exe` không bị ảnh hưởng và đã được bước verify của CI kiểm tra).
- `CHECKLIST.md` + `HUONG-DAN.md` trong `releases/v1.2.0/` đã là bản 1.2.0. HUONG-DAN.md có mục "Dashboard (mới ở v1.2.0)" mô tả đúng: 6 biểu đồ, lọc chung 3 ô (mặc định 4 tuần qua), bấm biểu đồ để xuống chi tiết, nút "Xuất báo cáo (in/PDF)" kèm bảng số để in đen trắng, Thợ xem trong phạm vi quyền. Mục "Giới hạn đã biết (v1.2.0)" liệt kê đúng F3, O5, O1, O2 và ghi rõ phần chưa kiểm chứng trên Windows thật — trừ 1 chữ cũ (ghi nhận N1, §5).

## 3. Giải thích 10 hash lệch với bản publish trên VM (đã kiểm chứng bằng tính lại)

Giống hệt mẫu ở v1.0.0, v1.1.0 và v1.1.1 — không có lệch mới:

| Nhóm | File | Nguyên nhân đã kiểm chứng |
|---|---|---|
| wwwroot (3 file) | `index.html`, `app.js`, `styles.css` | **Checkout trên runner Windows dùng CRLF.** Tính lại SHA256 của file local sau khi đổi LF→CRLF: khớp **100%** với manifest CI (cả 3 file). Nội dung giống hệt, chỉ khác ký tự xuống dòng do Git for Windows. Không phải lỗi. |
| App build (7 file) | `TaskTrackerPro.exe/.dll/.pdb`, `TaskTrackerPro.Core.dll/.pdb`, `TaskTrackerPro.deps.json`, `TaskTrackerPro.runtimeconfig.json` | **Khác phiên bản SDK/compiler giữa runner CI (`setup-dotnet 8.x` mới nhất) và VM này (8.0.428).** Mã nguồn đã chứng minh giống hệt (§2.3); runtime pack giống hệt (467 file khớp, **kể cả 3 DLL OxyPlot** — do NuGet sinh ra, không phụ thuộc compiler). File do compiler sinh ra khác hash khi khác bản compiler — hành vi bình thường, không phải lỗi nội dung. |

## 4. Vì sao không chạy được bộ cài trên VM này (ghi rõ, như vòng v1.0.0/v1.1.0/v1.1.1)

Hai đường kiểm chứng trực tiếp đều bị chặn ở tầng môi trường, không phải do bộ cài:

1. **Wine 32-bit không cài được** — ảnh VM dùng `libzstd1:amd64` bản build riêng hậu tố `+hatch2`, luật multiarch bắt 2 kiến trúc cùng phiên bản nên `wine32:i386` không bao giờ giải quyết được phụ thuộc.
2. **`innoextract` 1.9 không đọc được Inno Setup 6.7.0.**

Hệ quả: **cài im lặng, gỡ cài đặt, khóa uninstall, selfcheck chạy thật, Web 8080 live, shortcut Desktop/Start Menu — 6 mục Giám đốc giao — đều chưa được kiểm chứng độc lập.** Bằng chứng duy nhất cho 6 mục này là bước "Verify silent install on runner" của chính workflow CI (đã đọc lại trong workflow hiện tại: cài thật → đối chiếu từng file + hash → kiểm shortcut/registry `_is1` → log selfcheck bắt buộc chứa `SELFCHECK OK` → gỡ → dữ liệu còn; in `INSTALL VERIFY OK` thì job mới chạy tiếp tới bước tạo release). Release v1.2.0 tồn tại với đúng file exe này chứng tỏ bước đó đã qua trên runner Windows — nhưng đó là tự kiểm của CI, không phải kiểm chứng độc lập.

## 5. Ghi nhận nhỏ (không FAIL)

- **N1 — HUONG-DAN.md còn viết "7 màn".** Mục "Giới hạn đã biết (v1.2.0)" mục 4 ghi "toàn bộ giao diện WPF 7 màn bằng mắt" — V1.2 đã thêm màn Dashboard S7 nên app giờ có **8 màn** (S0–S7). Chỉ là chữ cũ chưa cập nhật theo V1.2 (cùng loại với ghi nhận "dải vàng" ở vòng v1.1.0). Sửa chữ ở lần đóng gói sau.

## 6. Đề nghị

1. **Trình Chủ tịch test máy thật bản 1.2.0** (thay cho 1.1.1 đã bị thay thế): chạy wizard, app tự mở, shortcut Desktop/Start Menu, Settings → Apps có "Task Tracker Pro 1.2.0", gỡ rồi kiểm dữ liệu còn lại, thử `uninstall.bat`, vào S6 → nhóm "Dữ liệu mẫu" tạo 1 đợt mẫu rồi xóa, gửi `%TEMP%\ttpro_selfcheck.log` nếu có lỗi. Thêm các mục kiểm riêng cho V1.2: mở Dashboard lần đầu (mặc định 4 tuần qua, 6 biểu đồ có số), đổi 3 ô lọc, bấm 1 cột BĐ1 → S1 đã lọc đúng, bấm 1 hàng BĐ6 → S3 đúng việc, bấm "Xuất báo cáo" → in/PDF có đủ 6 mục + dòng "BẢN MẪU", Tab qua các nút xem viền tím, thu cửa sổ về 1280px xem 2 cột.
2. Không cần vòng kiểm chứng độc lập khác trên VM cho bộ cài này — mọi tầng kiểm chứng được trên Linux đã xong; phần còn lại chỉ Windows thật mới trả lời được.

## 7. Bằng chứng kèm theo

- `test-team/evidence/installer-v1.2.0/publish-manifest-ci.txt` — manifest của CI (lấy từ GitHub).
- `test-team/evidence/installer-v1.2.0/publish-ref-manifest.txt` — manifest của bản publish độc lập build lại trên VM.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 06/12/2026.*
