# BÁO CÁO KIỂM CHỨNG BỘ CÀI 2.0.1

> **Kết luận: ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH CÀI VÀ TEST MÁY THẬT — chưa kết luận ĐẠT cuối cùng cho bộ cài.**
> **Ngày kiểm chứng:** 08/12/2026 (chiều, giờ VN). **Người kiểm chứng:** Phòng Kiểm thử độc lập.
> **Phạm vi:** kiểm chứng bộ cài theo đúng quy trình đã dùng ở 2.0.0 (việc 58). Chỉ kiểm chứng — không sửa code, không tự trình Chủ tịch.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Exe + receipt + SHA256 | **PASS** — exe 53.416.047 byte, SHA256 khớp receipt; đủ 6 file ở `releases/v2.0.1/` |
| Receipt + manifest + SHA256SUMS trên GitHub `main` | **PASS** — khớp đĩa 100% (0 dòng khác) |
| Manifest 484 file vs 2.0.0 | **PASS** — tập file giống hệt, hash đổi đúng 14 file, giải thích đủ (xem §3) |
| Publish rebuild độc lập trên VM | **PASS** — 484/484 file, hash khớp 477/484 (7 lệch đúng mẫu cũ) |
| File nguồn then chốt vs commit `da3f7330` | **PASS** — 19/19 file khớp byte, gồm cả 2 file sửa sau CI đỏ |
| Log CI đọc trực tiếp (run 48045625580) | **PASS** — SUCCESS, WpfSmokeTest 16/16 chạy thật, mở app thật 15 giây PASS (xem §6) |
| Chuỗi sửa trong binary đã publish | **PASS** — F1/F2/Q1 (V2) + 2 sửa CI + polish S7/S0 đều có (xem §7) |
| Exe Inno + version | **PASS** — Inno Setup 6.7.0, VersionInfo 2.0.1.0, không còn dấu 2.0.0.0 |
| HUONG-DAN | **PASS** — đúng 16 màn S0–S15, có mục polish v2.0.1 mô tả đúng cả 2 vòng |
| 6 mục chạy thật trên VM | **CHƯA KIỂM CHỨNG** — chỉ có bằng chứng từ Verify CI (xem §8) |
| **Kết luận** | **ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH CÀI VÀ TEST MÁY THẬT.** |

## 2. Exe + receipt + 6 file

- `releases/v2.0.1/` đủ 6 file: `CaiDat-TaskTrackerPro-v2.0.1.exe`, `BUILD-RECEIPT.md`, `CHECKLIST.md`, `HUONG-DAN.md`, `SHA256SUMS.txt`, `publish-manifest.txt`.
- Exe: **53.416.047 byte**, `sha256sum` = `9580955d2f3d5919cf39307328ab2d82671efe248d38ca17f40970bf8f70851b`, khớp receipt và `SHA256SUMS.txt`.
- Receipt ghi: run `48045625580`, commit `da3f73300c81e014e5afcd2422dfd3074e19e6c1`, 484 publish file.
- Receipt + manifest + SHA256SUMS trên GitHub `main` diff với đĩa = **0 dòng khác**.
- Blob SHA receipt trên GitHub: `a6f67726…`; manifest: `3a9478af…`; SHA256SUMS: `eaf5270a…`.
- Chuỗi commit trên `main` (UTC): `e5faf450` 2026-12-08T11:05:29Z receipt ← `da3f7330` 11:01:36Z sửa PressKey ← `fcc54a9a` 09:37:28Z FAILED (run #27) ← `851acfb8` 09:35:22Z sửa 2 lỗi WpfSmokeTest S7 ← `a9ae4bb7` 09:07:24Z FAILED (run #26) ← `563c8429` 09:03:34Z code 2.0.1 (2 vòng polish + `.gitattributes`) ← `42f67344` 08:41:55Z workflow 2.0.1.

## 3. Manifest 484 file — hash đổi đúng 14 file

Tập file giống hệt 2.0.0 (không thêm, không bớt file). Hash đổi:

| Nhóm | File | Giải thích |
|---|---|---|
| App (6) | `TaskTrackerPro.Core.dll`, `TaskTrackerPro.Core.pdb`, `TaskTrackerPro.dll`, `TaskTrackerPro.exe`, `TaskTrackerPro.pdb`, `TaskTrackerPro.deps.json` | Code polish S7 + Web S0 biên dịch lại; `deps.json` đổi theo gói nâng (xem dưới) |
| Web (3) | `wwwroot\app.js`, `wwwroot\index.html`, `wwwroot\styles.css` | Vòng polish Web S0 (Hallmark + 2 sửa P1) |
| SQLite (5) | `Microsoft.Data.Sqlite.dll`, `SQLitePCLRaw.batteries_v2.dll`, `SQLitePCLRaw.core.dll`, `SQLitePCLRaw.provider.e_sqlite3.dll`, `e_sqlite3.dll` | **Nâng gói có chủ ý:** `Microsoft.Data.Sqlite` 8.0.11 → **8.0.34** trong `TaskTrackerPro.Core.csproj` (ghi chú trong code: "nâng từ 8.0.11, việc id 61"); `SQLitePCLRaw` 2.1.6 → 2.1.13 theo phụ thuộc. Publish độc lập trên VM cho ra đúng byte của 5 file này (khớp manifest 2.0.1), chứng tỏ đổi gói là nguyên nhân duy nhất — không phải đổi code lạ |

## 4. Publish rebuild độc lập trên VM

- `dotnet publish ... -r win-x64 --self-contained` trên VM (SDK 8.0.428): danh sách file **484/484 khớp**; hash khớp **477/484**.
- 7 lệch đúng mẫu cũ (như các vòng trước): 6 file app (`Core.dll/.pdb`, `.dll`, `.exe`, `.pdb`, `deps.json`) do SDK/compiler khác CI + `TaskTrackerPro.runtimeconfig.json` do phiên bản runtime local khác. 3 file `wwwroot` khớp byte 100% — nhờ `.gitattributes` mới ép LF khi checkout trên runner Windows, không còn lệch CRLF như các vòng trước (2.0.0 còn 3 file khớp sau LF→CRLF).
- Bằng chứng: `test-team/evidence/installer-v2.0.1/publish-ref/` + `publish-ref-manifest.txt`.

## 5. File nguồn then chốt vs commit `da3f7330` — 19/19 khớp byte

`QuoteService.cs`, `BomService.cs`, `QuotePdfWriter.cs`, `QuoteEditView.xaml.cs`, `ContractsView.xaml.cs`, `GanttView.xaml.cs`, `DashboardView.xaml.cs`, `DashboardView.xaml`, `App.xaml`, `WpfSmokeTest/Program.cs`, `wwwroot/app.js`, `wwwroot/index.html`, `wwwroot/styles.css`, `TaskTrackerPro.iss`, `version.txt`, `uninstall.bat`, `.github/workflows/build-installer.yml`, `.gitattributes`, `TaskTrackerPro.Core.csproj` — tất cả khớp byte với commit `da3f7330`.

Hai sửa sau CI đỏ đã có trong code (đọc trực tiếp trên đĩa):

- **Sửa CI #26** (`851acfb8`, `DashboardView.xaml.cs` RenderChart1): `Summary1.Text` nay chỉ tính việc mở — `$"Mở {openRows.Sum(s => s.Count)} việc — nhiều nhất {tên trạng thái} ({số})"`, không cộng Hoàn thành như trước.
- **Sửa CI #27** (`da3f7330`, `WpfSmokeTest/Program.cs`): sau `w.Show("Dashboard")` (chỉ đổi màn hình, không có HWND) thêm `w.Show()` mở cửa sổ thật trước khi `PressKey` giả lập phím — kèm comment ghi rõ lỗi run #27 ("Khong co PresentationSource").

## 6. Log CI đọc trực tiếp qua trình duyệt — run 48045625580

Đọc trực tiếp log run (tài khoản tuantasolar-rgb, chỉ đọc, không đổi gì trên repo):

- **Kết luận chung: SUCCESS** — run #28 workflow "Build installer", commit `da3f7330`, chạy 3m58s; cả 2 job xanh: `quality-gate` 1m12s, `build` 2m40s; 0 lỗi, 2 cảnh báo (đều là "Node.js 20 actions are deprecated" — đã có từ 2.0.0, không chặn).
- **WpfSmokeTest 16/16 PASS chạy thật trên Windows** (bước 10 giây): dòng tóm tắt `Tong: 16`, `Pass: 16`, dòng cuối `WPF SMOKE TEST: TAT CA PASS (16 check)`; 16 check đánh số [1/16]–[16/16].
- **Verify (mở app thật 15 giây): PASS** — `Selfcheck exit code: 0`, `SELFCHECK OK: DB mo duoc, 1 nguoi dung, Web 8080 mo duoc.`, `Thu muc cai C:\ttpro-verify-install: 489 file`, `App that dang chay sau 15 giay (PID 7444) - mo app OK.`, `INSTALL VERIFY OK`.
- **SmokeTest trên Windows: PASS** — dòng cuối `SMOKE TEST: TẤT CẢ PASS`, không có dòng FAIL nào. Ghi chú đếm: trình duyệt đếm được 265 dòng bắt đầu bằng "PASS" trong log 279 dòng, trong khi phòng chạy local đếm 263 dòng trong log 274 dòng (279 − 5 dòng lệnh chạy = 274, khớp đúng tổng số dòng local). Chênh 2 dòng là do cách đếm dòng bọc (wrapped) của trình đọc log, không phải thêm/bớt check — không có dòng FAIL, dòng cuối khẳng định TẤT CẢ PASS, và tổng số dòng sau khi trừ lệnh chạy khớp đúng log local. Không ảnh hưởng kết luận.
- `BUILD-FAILED.md` của run #27 **vẫn còn trên `main`** (`releases/v2.0.1/BUILD-FAILED.md`, blob `9bb31096…`, ghi run `48030971402`, commit `851acfb8`, marker `checkout-ok` + `icon-ok`). Workflow không tự xóa; receipt commit không xóa. **Cần Giám đốc cho dọn** (như đã dọn ở 2.0.0); không ảnh hưởng bộ cài.

## 7. Chuỗi sửa có trong binary đã publish

Kiểm bằng tìm byte UTF-16 trong DLL của publish độc lập (cùng mã nguồn với CI):

- **F1 (V2):** "Thông tin công ty", "Lịch sử đổi trạng thái", "Chưa nhập thông tin công ty", "Chưa có lần đổi trạng thái nào.", "Vào Cài đặt" — có trong `TaskTrackerPro.dll`.
- **F2 (V2):** mảnh "Đợt " và "Dot " — có trong `TaskTrackerPro.Core.dll` (chuỗi đầy đủ "Đợt 1:" không thể xuất hiện nguyên văn vì code nội suy `$"Đợt {inst.Order}:"`; bằng chứng hàm đúng là probe PDF Dot 1/Dot 2 ở việc 56 + SmokeTest + WpfSmokeTest CI).
- **Q1 (V2):** "sao y", `BomLines` — có trong Core DLL.
- **2 sửa CI:** "Mở ", "nhiều nhất" (Summary1 chỉ tính việc mở), "Tải lại toàn bộ Dashboard", "quá 3 ngày", "Tiến độ trung bình" — có trong WPF DLL.
- **Polish Web:** `ClosedXML` có trong Core DLL (phụ thuộc kho vẫn đủ).
- Exe: chứa `Inno Setup Setup Data (6.7.0)`, VersionInfo (UTF-16) `2.0.1.0`, tên `Task Tracker Pro`; không còn dấu vết `2.0.0.0`/`1.3.0.0`. `version.txt` 2.0.1; `.iss` 2.0.1/2.0.1.0; `uninstall.bat` đúng khóa `_is1`.

## 8. Chưa kiểm chứng

Sáu mục chạy thật **CHƯA KIỂM CHỨNG ĐỘC LẬP** trên VM (cài im lặng, gỡ cài đặt, khóa uninstall live, selfcheck live, Web 8080 live, shortcut Desktop/Start Menu) — Wine/`innoextract` không dùng được như các vòng trước; bằng chứng chỉ từ Verify CI (§6). Xem bằng mắt WPF 16 màn trên máy thật cũng chưa kiểm chứng — để dành máy thật của Chủ tịch.

## 9. Bằng chứng kèm theo

- `test-team/evidence/installer-v2.0.1/receipt-github.txt`, `publish-manifest-ci.txt`, `sha256sums-github.txt`, `build-failed-v2.json`, `commits-main.json`, `csproj-200.txt`, `csproj-201.txt`, `gitattributes-201.txt`.
- `test-team/evidence/installer-v2.0.1/publish-ref/` + `publish-ref-manifest.txt` — publish rebuild độc lập.
- Log CI đọc trực tiếp qua trình duyệt: run `48045625580` (job build `147406615012`, quality-gate `147405918653`).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 08/12/2026.*
