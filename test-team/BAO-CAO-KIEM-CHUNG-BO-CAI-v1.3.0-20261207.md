# BÁO CÁO KIỂM CHỨNG BỘ CÀI — Task Tracker Pro v1.3.0

> **Kết luận: ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH CÀI VÀ TEST MÁY THẬT (mở app + thử kho: S8 xem tồn, tạo phiếu nhập/xuất, import Excel nếu muốn) — chưa kết luận ĐẠT cuối cùng cho bộ cài.**
> **Ngày kiểm chứng:** 07/12/2026 (tối, giờ VN). **Người kiểm chứng:** Phòng Kiểm thử độc lập.
> **Quy trình:** chuẩn như vòng 1.2.2 (đối chiếu exe + receipt + manifest với GitHub, build lại publish độc lập trên VM, kiểm chuỗi trong binary, đối chiếu từng file nguồn với commit build, kiểm workflow + bằng chứng CI) + kiểm kho trong bản đóng gói (ClosedXML.dll trong manifest, sửa F1/F2 có trong binary).
> **Không sửa code.** Chỉ kiểm chứng độc lập và báo cáo.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Exe `CaiDat-TaskTrackerPro-v1.3.0.exe` | **PASS** — 53.224.617 byte, SHA256 `FFD3170E664007802B92107A100933DEBE859E35509B2F43687F5E1A93231B0D`, khớp đĩa + `SHA256SUMS.txt` + receipt (đĩa + GitHub) + số Giám đốc đã đối chiếu |
| Receipt + manifest trên GitHub (`main`) | **PASS** — khớp 100% với đĩa |
| Manifest | **PASS** — 484 file (477 + đúng 7 file mới = toàn bộ ClosedXML 0.105.0 + phụ thuộc); không mất file nào |
| Hash đổi so với manifest CI 1.2.2 | **PASS** — đúng 9 file (6 file app + 3 file `wwwroot`), đều giải thích được |
| Build lại publish độc lập trên VM | **PASS** — danh sách file 484/484 khớp; hash 474/484 (10 lệch = đúng mẫu các vòng trước: 7 file do compiler/SDK + 3 file `wwwroot` khớp sau khi đổi LF→CRLF) |
| Exe: Inno + version | **PASS** — Inno Setup 6.7.0; VersionInfo 1.3.0.0; không còn dấu vết 1.2.2.0/1.2.1.0 |
| Packaging | **PASS** — `version.txt` 1.3.0; `.iss` 1.3.0/1.3.0.0; `uninstall.bat` đúng khóa `_is1` |
| File nguồn khớp commit build `b76eb52c` | **PASS** — 10 file then chốt khớp byte (gồm cả 4 file sửa F1/F2 + WpfSmokeTest) |
| Bằng chứng CI mới | **PASS (gián tiếp mạnh)** — WpfSmokeTest chạy thật lần đầu trên CI (2 check S8/S10) + mở app thật 15 giây trong Verify; receipt + release tồn tại với đúng exe này, workflow tại `b76eb52c` chặn tạo release nếu Verify đỏ |
| Kho trong bản đóng gói | **PASS** — ClosedXML.dll + 6 DLL phụ thuộc có trong manifest (khớp byte với CI); chuỗi F1/F2 có trong binary đã publish |
| Dọn `BUILD-FAILED.md` dư | **PASS** — cả 2 file (v1.2.2 + v1.0.0) đã không còn trên GitHub; có 2 commit xóa trên `main` |
| Tài liệu đi kèm | **Ghi nhận D1 (không chặn)** — HUONG-DAN v1.3.0 chưa có mục hướng dẫn kho, vẫn viết "8 màn" trong khi app đã 11 màn (S0–S10) |
| **Kết luận** | **ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH CÀI VÀ TEST MÁY THẬT.** 6 mục chạy thật vẫn chưa kiểm chứng độc lập trên VM (như mọi vòng trước). |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 Exe + receipt + manifest

- `releases/v1.3.0/` trên đĩa đủ 6 file: exe, `BUILD-RECEIPT.md`, `CHECKLIST.md`, `HUONG-DAN.md`, `SHA256SUMS.txt`, `publish-manifest.txt`.
- Exe: **53.224.617 byte**, SHA256 `ffd3170e664007802b92107a100933debe859e35509b2f43687f5e1a93231b0d` — khớp `SHA256SUMS.txt`, receipt trên đĩa, receipt trên GitHub (`main`) và số Giám đốc đã đối chiếu.
- Receipt: run `47818189524`, commit build `b76eb52c4d6ce83f0ff6607c850510ba9036623f`, 484 publish file. **Receipt GitHub vs đĩa: diff 0 dòng. Manifest GitHub vs đĩa: diff 0 dòng** (đã lưu bằng chứng: `test-team/evidence/installer-v1.3.0/receipt-github.txt`, `publish-manifest-ci.txt`).
- Chuỗi commit chính trên `main`, giờ UTC:
  - `b08216db` — 2026-12-07 12:23:23Z — "Xoa BUILD-FAILED.md du cua v1.2.2 [skip ci]".
  - `264e88e5` — 12:22:49Z — "Xoa BUILD-FAILED.md du cua v1.0.0 [skip ci]".
  - `d94d2f8d` — 12:17:53Z — "Build v1.3.0: installer + receipt [skip ci]" (receipt commit).
  - `b76eb52c` — 12:15:27Z — "Task Tracker Pro V1.3.0: kho pha 1 (danh muc + phieu nhap/xuat + ton tu dong)" (commit build).
  - `856f7aef` — 12:06:15Z — "Workflow 1.3.0 [skip ci]".
  - Không có commit "Build v1.3.0 FAILED" nào — bản này CI xanh ngay lần đầu (khác 1.2.2 phải qua 3 lần FAILED).

### 2.2 Manifest: 484 file, đúng 7 file mới

- Manifest 1.3.0 có 484 dòng; manifest 1.2.2 có 477 dòng. **Không mất file nào.**
- Đúng 7 file chỉ có ở 1.3.0 — toàn bộ là ClosedXML 0.105.0 + phụ thuộc (đã kiểm LICENSE MIT ở vòng V1.3):
  `ClosedXML.dll`, `ClosedXML.Parser.dll`, `DocumentFormat.OpenXml.dll`, `DocumentFormat.OpenXml.Framework.dll`, `ExcelNumberFormat.dll`, `RBush.dll`, `SixLabors.Fonts.dll`.
- Hash đổi giữa manifest CI 1.2.2 và 1.3.0 (cùng tên file): đúng 9 file — `TaskTrackerPro.Core.dll`, `TaskTrackerPro.Core.pdb`, `TaskTrackerPro.deps.json`, `TaskTrackerPro.dll`, `TaskTrackerPro.exe`, `TaskTrackerPro.pdb`, `wwwroot\app.js`, `wwwroot\index.html`, `wwwroot\styles.css`. Giải thích: 6 file app = code V1.3 (InventoryService, S8/S9/S10, F1/F2) + khác bản SDK/compiler; `deps.json` = thêm tham chiếu ClosedXML; 3 file `wwwroot` = code Web kho + CRLF khi checkout Windows (đã kiểm: khớp hash CI sau khi đổi LF→CRLF, xem §2.3). `runtimeconfig.json` không đổi giữa 2 lần chạy CI (cùng image runner) nhưng lệch so với bản build trên VM — đúng mẫu các vòng trước.

### 2.3 Build lại publish độc lập trên VM

- Chạy đúng lệnh CI (bổ sung `-p:EnableWindowsTargeting=true` vì VM là Linux): `dotnet publish … -r win-x64 --self-contained true`.
- **Danh sách file khớp 100% (484/484)** với manifest CI.
- **Hash khớp 474/484.** Đúng 10 hash lệch, cùng mẫu các vòng trước: 7 file app (`TaskTrackerPro.Core.dll/.pdb`, `TaskTrackerPro.deps.json`, `TaskTrackerPro.dll/.exe/.pdb`, `TaskTrackerPro.runtimeconfig.json`) do khác bản SDK/compiler + 3 file `wwwroot` (đã kiểm: **khớp hash CI sau khi đổi LF→CRLF**). 7 DLL ClosedXML mới **khớp byte 100%** với CI (file nhị phân từ NuGet, không qua compiler).
- Bằng chứng: `test-team/evidence/installer-v1.3.0/publish-ref/` + `publish-ref-manifest.txt`.
- Exe tăng 1.771.229 byte so với 1.2.2 (51.453.388 → 53.224.617): 7 DLL mới nặng 9.904.864 byte chưa nén, nén LZMA trong Inno còn ~1,77 MB — hợp lý, không bất thường.

### 2.4 Exe + packaging

- Exe chứa chuỗi `Inno Setup Setup Data (6.7.0)`; tìm byte UTF-16LE thấy `1.3.0.0`, `1.3.0`, `Task Tracker Pro`; **không còn dấu vết `1.2.2.0` hay `1.2.1.0`**.
- `packaging/version.txt` là `1.3.0`. `packaging/TaskTrackerPro.iss`: `MyAppVersion "1.3.0"`, `VersionInfoVersion=1.3.0.0`, `OutputBaseFilename=CaiDat-TaskTrackerPro-v1.3.0`.
- `packaging/uninstall.bat` xóa đúng khóa `HKCU\...\Uninstall\{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1`.
- `CHECKLIST.md` + `HUONG-DAN.md` trong `releases/v1.3.0/` khớp byte với bản nguồn trong `packaging/`. CHECKLIST có mục "ĐÃ SỬA ở 1.3.0" mô tả đúng kho pha 1 + sửa F1/F2 + số test (157/157, 27/27, WpfSmokeTest +2 check chạy thật lần đầu trên CI bản này) + dòng "Kiểm thử độc lập kết luận ĐẠT sau khi kiểm lại nhanh F1/F2 (việc id 48)".

### 2.5 File nguồn khớp commit build b76eb52c

10 file then chốt trên đĩa khớp byte commit build `b76eb52c` (lấy từ GitHub bằng full SHA):
`InventoryService.cs`, `MaterialDetailDialog.cs`, `SlipsView.xaml`, `SlipsView.xaml.cs`, `WpfSmokeTest/Program.cs`, `InventoryView.xaml.cs`, `SlipEditView.xaml.cs`, `TaskTrackerPro.iss`, `version.txt`, `uninstall.bat`.

### 2.6 Bằng chứng CI mới: WpfSmokeTest chạy thật + mở app thật 15 giây

- Workflow tại `b76eb52c` (`.github/workflows/build-installer.yml`, 15.299 ký tự) có:
  - Bước WpfSmokeTest (dòng 52): `dotnet run --project code/tests/WpfSmokeTest -c Release --nologo` — chạy thật trên runner Windows, gồm 2 check mới ở V1.3 (`InventoryView.Refresh` với vật tư thật + lọc theo tên; `SlipEditView` khởi tạo + Refresh Nhập/Xuất đã chọn sẵn vật tư + việc) mà VM Linux không chạy được.
  - Bước Verify silent install (dòng 93): mở app thật, đợi 15 giây (dòng 157–170): app phải còn sống + không có log lỗi khởi động mới, nếu không `throw` (crash khi mở / ghi log lỗi trong 15 giây đầu).
  - Chặn tạo release nếu Verify đỏ (dòng 97): "khong tao release (khong ship ban loi)".
- **Chưa đọc trực tiếp được log/status của run `47818189524`**: `list_workflow_runs` không nằm trong tập read-only được duyệt của GitHub connector; `gh` CLI có trên VM nhưng chưa đăng nhập (cùng giới hạn như vòng 1.2.2). Vì vậy WpfSmokeTest PASS và mở app 15 giây PASS được corroborate bằng lời báo của Giám đốc + receipt/release/workflow gating, chưa phải bằng chứng log CI độc lập trực tiếp.
- Điểm quan trọng (đã nói ở vòng 1.2.2, vẫn đúng): bước mở app thật 15 giây trên DB trống **không tự nó tái hiện crash** (vì `TaskRow` chỉ chạy khi TodayView có việc). Đường crash với việc thật được bao bởi **WpfSmokeTest PASS**; bước 15 giây bao mở app thật + MainWindow ctor trên DB mới.
- Điểm mới ở 1.3.0: WpfSmokeTest lần này có 2 check kho với dữ liệu thật (S8/S10) — lần đầu tiên CI chạy thật các check kho, không chỉ build.

### 2.7 Kho trong bản đóng gói

- **ClosedXML.dll có trong manifest** (cùng 6 DLL phụ thuộc, xem §2.2) và có trong bản publish rebuild độc lập — import Excel có đủ thư viện để chạy trên máy Trần.
- **Sửa F1/F2 có trong binary đã publish** (tìm byte UTF-16LE trong bản publish rebuild):
  - `TaskTrackerPro.dll` (Wpf): câu F2 `"Đã có phiếu/báo thiếu gắn vào — không xóa được."` **CÓ**; `"Tồn chỉ còn"` (chặn xuất quá tồn ở S10) **CÓ**; `"Kho còn"` (kiểm tra tồn ở S3) **CÓ**; `IsMaterialInUse` (metadata, MemberRef từ `MaterialDetailDialog`) **CÓ**; `RefreshUserPicker` (sửa crash 1.2.2) **CÓ**; `"Lỗi cấp"` + `"cắt ở cấp 10"` (FormatExceptionChain 1.2.1) **CÓ**.
  - `TaskTrackerPro.Core.dll`: `"Chỉ Quản lý mới nhập/xuất kho, sửa danh mục và import Excel."` (F1, `RequireManager`) **CÓ**; `"Đã có phiếu kho gắn vào vật tư này — không xóa được."` (F2, `DeleteMaterial`) **CÓ**; `"Tồn chỉ còn"` **CÓ**; `IsMaterialInUse` **CÓ**; `ClosedXML` **CÓ** (tham chiếu import).

### 2.8 Dọn BUILD-FAILED.md dư — ĐÃ XONG

- Cả 3 đường (`releases/v1.2.2/BUILD-FAILED.md`, `releases/v1.0.0/BUILD-FAILED.md`, `releases/v1.3.0/BUILD-FAILED.md`) trên GitHub đều trả "file does not exist".
- Trên `main` có 2 commit xóa (12:22:49Z và 12:23:23Z, qua web-flow). Đề nghị dọn từ báo cáo 1.2.2 đã đóng.

## 3. Ghi nhận (không chặn)

- **D1 — HUONG-DAN v1.3.0 chưa cập nhật theo kho (tài liệu):** (a) không có mục "Kho (mới ở v1.3.0)" — guide có mục "Dữ liệu mẫu (mới ở v1.1.0)" và "Dashboard (mới ở v1.2.0)" nhưng nhảy thẳng từ Dashboard sang Web, không hướng dẫn S8/S9/S10 hay import Excel; (b) dòng 85 vẫn viết "toàn bộ giao diện WPF **8 màn**" trong khi app đã có **11 màn** (S0–S10). Cùng lỗi với N1 ở 1.2.0 (đã sửa ở 1.2.1). Không chặn 1.3.0 vì tính năng kho dùng được từ giao diện trong app + Chủ tịch đã có báo cáo kiểm thử V1.3; sửa ở lần đóng gói sau (1.3.1 hoặc V2).
- O-1 (từ V1.2, vẫn mở): chốt chặn kiểm tra LICENSE thư viện lúc restore vẫn chưa có dạng tự động — ClosedXML đã kiểm chứng thủ công MIT + ghi chú csproj.
- O-2 (từ V1.2, vẫn mở): `WebApi.Dispose` gọi lần hai ném `ObjectDisposedException`.
- N2 (từ vòng sửa crash, vẫn mở): `DockPanel.SetDock` thừa trong `ViewHelper.TaskRow`.
- O-3 (từ V1.3, vẫn mở): SQLite `LOWER()`/`NOCASE` không gấp chữ hoa có dấu tiếng Việt.

## 4. Chưa kiểm chứng độc lập

Sáu mục chạy thật vẫn **CHƯA KIỂM CHỨNG ĐỘC LẬP** trên VM (như mọi vòng trước, lý do không đổi: Wine 32-bit không cài được trên ảnh VM do xung đột `libzstd1` multiarch; `innoextract` 1.9 không đọc được Inno Setup 6.7.0):

1. Cài im lặng thật trên Windows.
2. Gỡ cài đặt thật.
3. Khóa uninstall chạy thật (chỉ kiểm được `uninstall.bat` đúng khóa ở tầng script).
4. Selfcheck chạy thật sau cài.
5. Web 8080 live sau cài.
6. Shortcut Desktop/Start Menu thật.

Bằng chứng cho 6 mục này chỉ có từ bước Verify của CI (run `47818189524`, xem §2.6) — trong đó bước mở app thật 15 giây là bằng chứng chạy thật mới nhất và mạnh nhất cho việc app mở được trên Windows.

## 5. Đề nghị

1. **Trình Chủ tịch cài 1.3.0 và test máy thật:** mở app (kiểm crash đã sửa triệt để ở 1.2.2 vẫn đúng trên DB đã có việc) + thử kho: S8 xem tồn, tạo phiếu nhập/xuất (kiểm chặn xuất quá tồn + mã NK-/XK-000001), import Excel nếu muốn. Nhờ Chủ tịch báo lại hành vi thực tế (đặc biệt giao diện 3 màn mới + Web trên điện thoại thật).
2. **Sửa D1 ở lần đóng gói sau:** thêm mục "Kho (mới ở v1.3.0)" vào HUONG-DAN + sửa "8 màn" thành "11 màn".
3. Vòng tiếp theo theo thứ tự đã chốt là **V2 báo giá pha 1** khi Đội Code bàn giao.

## 6. Bằng chứng kèm theo

- `test-team/evidence/installer-v1.3.0/receipt-github.txt` — receipt từ GitHub `main`.
- `test-team/evidence/installer-v1.3.0/publish-manifest-ci.txt` — manifest từ GitHub `main` (484 dòng).
- `test-team/evidence/installer-v1.3.0/publish-ref/` — bản publish rebuild độc lập trên VM (484 file).
- `test-team/evidence/installer-v1.3.0/publish-ref-manifest.txt` — manifest của bản publish rebuild.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 07/12/2026.*
