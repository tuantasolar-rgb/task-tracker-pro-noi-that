# BÁO CÁO KIỂM CHỨNG BỘ CÀI — Task Tracker Pro v2.0.0

> **Kết luận: ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH CÀI VÀ TEST MÁY THẬT (mở app + thử báo giá/hợp đồng: S11 xem báo giá, S12 gửi/duyệt, S13 BOM, S14 tạo hợp đồng, S15 Gantt) — chưa kết luận ĐẠT cuối cùng cho bộ cài.**
> **Ngày kiểm chứng:** 08/12/2026 (sáng, giờ VN). **Người kiểm chứng:** Phòng Kiểm thử độc lập.
> **Quy trình:** chuẩn như vòng 1.3.0 (đối chiếu exe + receipt + manifest với GitHub, build lại publish độc lập trên VM, kiểm chuỗi trong binary, đối chiếu từng file nguồn với commit build, kiểm workflow + bằng chứng CI) + kiểm V2 trong bản đóng gói (chuỗi F1/F2/Q1 trong binary) + kiểm BUILD-FAILED.md của lượt CI 1 + kiểm HUONG-DAN đã sửa D1.
> **Không sửa code.** Chỉ kiểm chứng độc lập và báo cáo.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Exe `CaiDat-TaskTrackerPro-v2.0.0.exe` | **PASS** — 53.303.429 byte, SHA256 `CD655983D87ED2381CEECE36CB00EBC97AF440A56828C634D99BC4FE00675A6B`, khớp đĩa + `SHA256SUMS.txt` + receipt (đĩa + GitHub) |
| Receipt + manifest trên GitHub (`main`) | **PASS** — khớp 100% với đĩa (diff 0 dòng); 5 file release trên `main` khớp blob SHA với đĩa |
| Manifest | **PASS** — 484 file, cùng tập file với 1.3.0 (không thêm/không mất); 8 file đổi hash đều giải thích được (code V2) |
| Build lại publish độc lập trên VM | **PASS** — danh sách file 484/484 khớp; hash 474/484 (10 lệch = đúng mẫu các vòng trước: 7 file do compiler/SDK + 3 file `wwwroot` khớp sau khi đổi LF→CRLF) |
| Exe: Inno + version | **PASS** — Inno Setup 6.7.0; VersionInfo 2.0.0.0; không còn dấu vết 1.3.0.0/1.2.2.0 |
| Packaging | **PASS** — `version.txt` 2.0.0; `.iss` 2.0.0/2.0.0.0; `uninstall.bat` đúng khóa `_is1` |
| File nguồn khớp commit build `5b61582e` | **PASS** — 11 file then chốt khớp byte (gồm cả 4 file sửa F1/F2/Q1 + WpfSmokeTest + workflow) |
| Bằng chứng CI (đọc log trực tiếp) | **PASS** — run `47962621882` SUCCESS; WpfSmokeTest 14/14 chạy thật; Verify: selfcheck OK + mở app thật 15 giây OK; SmokeTest Windows toàn PASS |
| V2 trong bản đóng gói | **PASS** — chuỗi F1/F2/Q1 có trong binary đã publish; sửa crash + ghi log vẫn còn |
| BUILD-FAILED.md lượt CI 1 | **Ghi nhận (không chặn)** — file của run 1 vẫn còn trên repo tại `releases/v2.0.0/BUILD-FAILED.md`; cần Giám đốc cho dọn |
| Tài liệu đi kèm | **PASS** — D1 đã sửa: HUONG-DAN có mục Kho + Báo giá/Hợp đồng, ghi đúng 16 màn S0–S15 |
| **Kết luận** | **ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH CÀI VÀ TEST MÁY THẬT.** 6 mục chạy thật vẫn chưa kiểm chứng độc lập trên VM (như mọi vòng trước). |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 Exe + receipt + manifest

- `releases/v2.0.0/` trên đĩa đủ 6 file: exe, `BUILD-RECEIPT.md`, `CHECKLIST.md`, `HUONG-DAN.md`, `SHA256SUMS.txt`, `publish-manifest.txt`.
- Exe: **53.303.429 byte**, SHA256 `cd655983d87ed2381ceece36cb00ebc97af440a56828c634d99bc4fe00675a6b` — khớp `SHA256SUMS.txt`, receipt trên đĩa, receipt trên GitHub (`main`).
- Receipt: run `47962621882`, commit build `5b61582eb1f140922e75bef4c6931f36c93af2ec`, 484 publish file. **Receipt GitHub vs đĩa: diff 0 dòng. Manifest GitHub vs đĩa: diff 0 dòng** (bằng chứng: `test-team/evidence/installer-v2.0.0/receipt-github.txt`, `publish-manifest-ci.txt`). 5 file release trên `main` khớp blob SHA với đĩa: BUILD-RECEIPT.md `774e05d7…`, SHA256SUMS.txt `85f0d6d3…`, publish-manifest.txt `093b4fe2…`, HUONG-DAN.md `29a3ee0f…`, CHECKLIST.md `be9f695f…`.
- Chuỗi commit chính trên `main`, giờ UTC:
  - `d1819d50` — 2026-12-08 01:29:35Z — "Build v2.0.0: installer + receipt [skip ci]" (receipt commit).
  - `5b61582e` — 01:26:48Z — "Sua WpfSmokeTest AllText: di cay logic thay vi cay visual (headless chua measure thi VisualTreeHelper tra 0 con) — CI 2.0.0 run 47959528557 do 2/14" (commit build).
  - `79be3762` — 01:06:28Z — "Build v2.0.0 FAILED [skip ci]" (receipt lỗi lượt CI 1).
  - `ec65c4ea` — 01:05:19Z — "Task Tracker Pro V2.0.0: bao gia/hop dong pha 1 (S11-S15, BOM, Gantt, nghiem thu trong app, mau 5 buoc)" (code V2).
  - `70d3863` — "Workflow 2.0.0 [skip ci]" (nâng workflow 1.3.0 → 2.0.0).
- Exe tăng 78.812 byte so với 1.3.0 (53.224.617 → 53.303.429): hợp lý vì V2 chỉ biên dịch thêm code vào các assembly đã có, không thêm gói NuGet/assembly mới.

### 2.2 Manifest: 484 file, cùng tập file với 1.3.0

- Manifest 2.0.0 có 484 dòng; manifest 1.3.0 cũng 484 dòng. **Không thêm file nào, không mất file nào** — đúng kỳ vọng (V2 không thêm thư viện mới).
- Hash đổi giữa manifest CI 1.3.0 và 2.0.0 (cùng tên file): đúng 8 file — `TaskTrackerPro.Core.dll`, `TaskTrackerPro.Core.pdb`, `TaskTrackerPro.dll`, `TaskTrackerPro.exe`, `TaskTrackerPro.pdb`, `wwwroot\app.js`, `wwwroot\index.html`, `wwwroot\styles.css`. Giải thích: 5 file app = code V2 (QuoteService/BomService/ContractService/GanttService, 5 màn S11–S15, sửa F1/F2/Q1) + khác bản SDK/compiler; 3 file `wwwroot` = code Web V2 (tab Báo giá/Hợp đồng/Gantt) + CRLF khi checkout Windows. `deps.json` và `runtimeconfig.json` không đổi — đúng vì không thêm tham chiếu NuGet mới.

### 2.3 Build lại publish độc lập trên VM

- Chạy đúng lệnh CI (bổ sung `-p:EnableWindowsTargeting=true` vì VM là Linux): `dotnet publish code/src/TaskTrackerPro.Wpf/TaskTrackerPro.Wpf.csproj -c Release -r win-x64 --self-contained true -o publish-ref`.
- **Danh sách file khớp 100% (484/484)** với manifest CI.
- **Hash khớp 474/484.** Đúng 10 hash lệch, cùng mẫu các vòng trước: 7 file app (`TaskTrackerPro.Core.dll/.pdb`, `TaskTrackerPro.deps.json`, `TaskTrackerPro.dll/.exe/.pdb`, `TaskTrackerPro.runtimeconfig.json`) do khác bản SDK/compiler + 3 file `wwwroot` (đã kiểm: **khớp hash CI sau khi đổi LF→CRLF**, vì runner Windows checkout file với CRLF).
- Bằng chứng: `test-team/evidence/installer-v2.0.0/publish-ref/` + `publish-ref-manifest.txt`.

### 2.4 Exe + packaging

- Exe chứa chuỗi `Inno Setup Setup Data (6.7.0)`; tìm byte UTF-16LE thấy `2.0.0.0`, `Task Tracker Pro`; **không còn dấu vết `1.3.0.0` hay `1.2.2.0`**.
- `packaging/version.txt` là `2.0.0`. `packaging/TaskTrackerPro.iss`: `MyAppVersion "2.0.0"`, `VersionInfoVersion=2.0.0.0`, `OutputBaseFilename=CaiDat-TaskTrackerPro-v2.0.0`.
- `packaging/uninstall.bat` xóa đúng khóa `HKCU\...\Uninstall\{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1`.
- `CHECKLIST.md` trong `releases/v2.0.0/` ghi đúng: SmokeTest 263/263, DashboardWebProbe 27/27, WpfSmokeTest 14 check (5 màn V2 + 2 mới F1/F2, chạy thật lần đầu trên CI bản này), kiểm thử độc lập ĐẠT sau kiểm lại nhanh (§8 báo cáo V2), probe độc lập 57/57.

### 2.5 File nguồn khớp commit build 5b61582e

11 file then chốt trên đĩa khớp byte commit build `5b61582e` (lấy từ GitHub bằng full SHA, đối chiếu blob SHA):
`QuoteService.cs`, `BomService.cs`, `QuotePdfWriter.cs`, `QuoteEditView.xaml.cs`, `ContractsView.xaml.cs`, `GanttView.xaml.cs`, `WpfSmokeTest/Program.cs`, `TaskTrackerPro.iss`, `version.txt`, `uninstall.bat`, `.github/workflows/build-installer.yml` (blob `e773403e`, khớp lời báo của Đội Code).

### 2.6 Bằng chứng CI: đọc log trực tiếp run 47962621882

Lần này phòng đọc được log CI trực tiếp qua trình duyệt (đăng nhập tài khoản tuantasolar-rgb), không chỉ suy từ receipt như vòng 1.3.0:

- **Kết luận chung: SUCCESS.** Run "Build installer" #22, attempt 2, commit `5b61582e`, 2m54s. Job `build` duy nhất thành công, mọi bước đều dấu check xanh.
- **WpfSmokeTest chạy thật trên CI — 14/14 PASS.** Bước "WPF smoke test (Windows, co viec that)" chạy 9 giây, 14 check đều PASS, dòng cuối nguyên văn: `WPF SMOKE TEST: TAT CA PASS (14 check)`. Không có FAIL. (Lưu ý: log không ghi cụm "14/14 PASS" mà ghi "TAT CA PASS (14 check)" — cùng ý.)
- **Verify — cài im lặng + mở app thật 15 giây — PASS.** Bước "Verify silent install on runner" chạy 33 giây, các dòng cuối nguyên văn: `SELFCHECK OK: DB mo duoc, 1 nguoi dung, Web 8080 mo duoc.`; `Thu muc cai C:\ttpro-verify-install: 489 file`; `App that dang chay sau 15 giay (PID 5112) - mo app OK.`; `INSTALL VERIFY OK`. Không có throw/lỗi.
- **SmokeTest trên Windows — toàn PASS.** Bước "SmokeTest (Windows)" chạy 30 giây, log 279 dòng toàn PASS (gồm check V1.3 + V2), dòng cuối: `SMOKE TEST: TAT CA PASS`. Không có FAIL (12 lần xuất hiện chữ "FAIL" trong tìm kiếm log chỉ là biến `$fail` trong script PowerShell của bước, không phải check lỗi).
- Workflow tại `5b61582e` có thứ tự chặn đúng: SmokeTest → WpfSmokeTest → publish → Verify (cài im lặng + mở app 15 giây) → tạo release; bước nào đỏ thì job dừng, không tạo release. Receipt + release tồn tại với đúng exe này nên các bước trước đều đã qua — nay đã có log trực tiếp xác nhận.
- Ghi nhận nhỏ: CI có 1 cảnh báo "Node.js 20 actions are deprecated" — cảnh báo của GitHub Actions, không chặn, không liên quan app.

### 2.7 V2 trong bản đóng gói

Tìm chuỗi trong bản publish rebuild độc lập (`publish-ref/`):

- `TaskTrackerPro.dll` (Wpf): `"Thông tin công ty"`, `"Lịch sử đổi trạng thái"`, `"Chưa nhập thông tin công ty — vào Cài đặt"`, `"Chưa có lần đổi trạng thái nào."`, `"Vào Cài đặt"` (F1) **CÓ**; mảnh `"Đợt "`, `"Ghi nhận đã thu (đợt "`, `"Ghi nhận đã thu — đợt "` (F2) **CÓ**; `RefreshUserPicker` (sửa crash 1.2.2) **CÓ**; `FormatExceptionChain` (ghi log 1.2.1) **CÓ**.
- `TaskTrackerPro.Core.dll`: mảnh `"Dot "` (F2) **CÓ**; `"sao y"` (audit nhân bản Q1) **CÓ**; `BomLines` **CÓ**; `ClosedXML` **CÓ**.
- Lưu ý trung thực về cách kiểm F2 ở tầng binary: chuỗi đầy đủ `"Đợt 1:"` / `"Dot 1:"` không thể xuất hiện nguyên văn trong DLL vì code dùng nội suy (`$"Đợt {inst.Order}:"`, `$"Dot {inst.Order}:"`) — các mảnh literal bị tách ra trong binary. Bằng chứng hàm đúng đã có ở tầng chạy thật: probe độc lập chạy `ContractPdfWriter.Build` trên code này cho PDF chứa "Dot 1:"/"Dot 2:", không "Dot 3:"; SmokeTest + WpfSmokeTest trên CI kiểm S14 hiện "Đợt 1:"/"Đợt 2:", nút sau khi ký là "Ghi nhận đã thu (đợt 1)".

### 2.8 BUILD-FAILED.md của lượt CI 1 — VẪN CÒN, cần dọn

- `releases/v2.0.0/BUILD-FAILED.md` **vẫn còn trên `main`** (blob `2f321ad1…`). Nội dung nguyên văn: run `47959528557`, commit `ec65c4ea`, marker cuối chỉ có `checkout-ok` + `icon-ok` — đúng file lỗi của lượt CI 1 (WpfSmokeTest đỏ 2/14 do helper `AllText` đi cây visual, đã sửa ở commit `5b61582e`).
- Workflow không tự xóa file lỗi cũ; receipt commit `d1819d50` cũng không xóa nó. Các file `BUILD-FAILED.md` ở v1.3.0/v1.2.2/v1.0.0 đã kiểm lại: đều không còn trên GitHub.
- **Đề nghị Giám đốc cho dọn:** xóa `releases/v2.0.0/BUILD-FAILED.md` trên `main` (như đã dọn 2 file ở vòng 1.3.0). File này không ảnh hưởng bộ cài — receipt v2.0.0 đã xanh và exe đã khớp — nhưng để lại sẽ gây hiểu nhầm là bản 2.0.0 lỗi.

### 2.9 Tài liệu đi kèm — D1 đã sửa

- HUONG-DAN v2.0.0 **đã sửa D1**: có mục "Kho (mới ở v1.3.0)" (S8/S9/S10, import Excel, Cần mua thiếu một phần) và mục "Báo giá / Hợp đồng (mới ở v2.0.0)" (S11–S15, nghiệm thu, mẫu 5 bước, quyền Quản lý); dòng giới hạn ghi đúng "**16 màn**" (S0–S15). Không còn lỗi "8 màn" như v1.3.0.

## 3. Ghi nhận (không chặn)

- **BUILD-FAILED.md lượt CI 1 còn trên repo** (xem §2.8) — đề nghị dọn, không chặn trình Chủ tịch.
- O-1 (từ V1.2, vẫn mở): chốt chặn kiểm tra LICENSE thư viện lúc restore vẫn chưa có dạng tự động — V2 không thêm gói NuGet mới nên không chặn vòng này.
- O-2 (từ V1.2, vẫn mở): `WebApi.Dispose` gọi lần hai ném `ObjectDisposedException`.
- N2 (từ vòng sửa crash, vẫn mở): `DockPanel.SetDock` thừa trong `ViewHelper.TaskRow`.
- O-3 (từ V1.3, vẫn mở): SQLite `LOWER()`/`NOCASE` không gấp chữ hoa có dấu tiếng Việt.
- N1–N8 của V2 (lọc ngày S11, cột Ngày gửi, pipeline cột trống, đổi thứ tự hạng mục, thêm vật tư mới ở S13, câu xác nhận baseline, nghiệm thu Giám sát, hạn giữ chỗ mẫu 5 bước) để vòng polish sau, không chặn 2.0.0.

## 4. Chưa kiểm chứng độc lập

Sáu mục chạy thật vẫn **CHƯA KIỂM CHỨNG ĐỘC LẬP** trên VM (như mọi vòng trước, lý do không đổi: Wine 32-bit không cài được trên ảnh VM do xung đột `libzstd1` multiarch; `innoextract` 1.9 không đọc được Inno Setup 6.7.0):

1. Cài im lặng thật trên Windows (máy Trần).
2. Gỡ cài đặt thật.
3. Khóa uninstall chạy thật (chỉ kiểm được `uninstall.bat` đúng khóa ở tầng script).
4. Selfcheck chạy thật sau cài (máy Trần).
5. Web 8080 live sau cài (máy Trần).
6. Shortcut Desktop/Start Menu thật.

Bằng chứng cho 6 mục này chỉ có từ bước Verify của CI (run `47962621882`, xem §2.6) — trong đó selfcheck OK + mở app thật 15 giây + 489 file sau cài là bằng chứng chạy thật mới nhất và mạnh nhất cho việc app mở được trên Windows.

## 5. Đề nghị

1. **Trình Chủ tịch cài 2.0.0 và test máy thật:** mở app (kiểm crash đã sửa triệt để ở 1.2.2 vẫn đúng trên DB đã có việc) + thử báo giá/hợp đồng: S11 xem báo giá + pipeline, S12 gửi/duyệt, S13 BOM, S14 tạo hợp đồng + lịch thanh toán, S15 Gantt. Nhờ Chủ tịch báo lại hành vi thực tế (đặc biệt giao diện 5 màn mới + Web trên điện thoại thật).
2. **Dọn `releases/v2.0.0/BUILD-FAILED.md`** trên `main` (file lỗi lượt CI 1, xem §2.8).
3. Sau khi Chủ tịch test xong 2.0.0, vòng tiếp theo theo thứ tự đã chốt là V2.1 khi có lệnh mới (hiện chưa giao).

## 6. Bằng chứng kèm theo

- `test-team/evidence/installer-v2.0.0/receipt-github.txt` — receipt từ GitHub `main`.
- `test-team/evidence/installer-v2.0.0/publish-manifest-ci.txt` — manifest từ GitHub `main` (484 dòng).
- `test-team/evidence/installer-v2.0.0/publish-manifest-github.json` — output thô `get_file_contents` của manifest.
- `test-team/evidence/installer-v2.0.0/receipt-github.json` — output thô `get_file_contents` của receipt.
- `test-team/evidence/installer-v2.0.0/build-failed-v2.json` — output thô `get_file_contents` của BUILD-FAILED.md lượt CI 1.
- `test-team/evidence/installer-v2.0.0/publish-ref/` — bản publish rebuild độc lập trên VM (484 file).
- `test-team/evidence/installer-v2.0.0/publish-ref-manifest.txt` — manifest của bản publish rebuild.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 08/12/2026.*
