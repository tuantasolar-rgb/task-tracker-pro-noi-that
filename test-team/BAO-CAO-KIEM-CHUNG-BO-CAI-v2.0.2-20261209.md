# BÁO CÁO KIỂM CHỨNG BỘ CÀI 2.0.2

> **Kết luận: ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH CÀI VÀ TEST MÁY THẬT — chưa kết luận ĐẠT cuối cùng cho bộ cài.**
> **Ngày kiểm chứng:** 09/12/2026 (sáng, giờ VN). **Người kiểm chứng:** Phòng Kiểm thử độc lập.
> **Phạm vi:** kiểm chứng bộ cài theo đúng quy trình đã dùng ở 2.0.1 (việc 79, giao việc 89). Chỉ kiểm chứng — không sửa code, không tự trình Chủ tịch.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Exe + receipt + SHA256 | **PASS** — exe 53.417.811 byte, SHA256 khớp receipt; đủ 6 file ở `releases/v2.0.2/` |
| Receipt + manifest + SHA256SUMS + CHECKLIST + HUONG-DAN trên GitHub `main` | **PASS** — khớp đĩa 100% theo byte (kể cả BOM) |
| Manifest 484 file vs 2.0.1 | **PASS** — tập file giống hệt, hash đổi đúng 5 file, giải thích đủ (xem §3) |
| Publish rebuild độc lập trên VM | **PASS** — 484/484 file, hash khớp 477/484 (7 lệch đúng mẫu cũ) |
| File nguồn then chốt vs commit `786b5127` | **PASS** — 19/19 file khớp byte |
| Log CI đọc trực tiếp (run 48074359942) | **PASS** — SUCCESS, WpfSmokeTest 23/23 + dotnet test 13/13 chạy thật, mở app thật 15 giây PASS (xem §6) |
| Chuỗi sửa trong binary đã publish | **PASS** — N5–N10/O1/O-3 (2.0.2) + F1/F2/Q1 (V2) đều có (xem §7) |
| Exe Inno + version | **PASS** — Inno Setup 6.7.0, VersionInfo 2.0.2.0, không còn dấu 2.0.1.0/2.0.0.0/1.3.0.0 |
| HUONG-DAN + CHECKLIST | **PASS** — đúng 16 màn S0–S15, có mục polish v2.0.2 mô tả đúng cả 10 mục; CHECKLIST ghi đúng số test |
| BUILD-FAILED.md thừa | **PASS** — không có file BUILD-FAILED.md nào trong `releases/v2.0.2/` (khác 2.0.1) |
| 6 mục chạy thật trên VM | **CHƯA KIỂM CHỨNG** — chỉ có bằng chứng từ Verify CI (xem §8) |
| **Kết luận** | **ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH CÀI VÀ TEST MÁY THẬT.** |

## 2. Exe + receipt + 6 file

- `releases/v2.0.2/` đủ 6 file: `CaiDat-TaskTrackerPro-v2.0.2.exe`, `BUILD-RECEIPT.md`, `CHECKLIST.md`, `HUONG-DAN.md`, `SHA256SUMS.txt`, `publish-manifest.txt`.
- Exe: **53.417.811 byte**, `sha256sum` = `494c7f5fbb2d5069a05b22ed7283f418170107ec05105ddfc6aa173f9d5ac914`, khớp receipt và `SHA256SUMS.txt`.
- Receipt ghi: run `48074359942`, commit code `786b51273a800d0983d00727519cd53638bd7570`, 484 publish file.
- **Lưu ý phân biệt 2 commit:** `786b5127` trong receipt là commit **code**; commit **receipt** (chứa 6 file trên `main`) là `86a41f8db2` ("Build v2.0.2: installer + receipt [skip ci]", 2026-12-08T13:53:43Z). Phòng đối chiếu file GitHub ở đúng commit receipt này.
- Receipt + manifest + SHA256SUMS + CHECKLIST + HUONG-DAN trên GitHub `main` so với đĩa = **khớp 100% theo byte** (kể cả BOM UTF-8 ở đầu 3 file do CI ghi).
- Blob SHA trên GitHub: receipt `aae380dd…`, manifest `7d74e66b…`, SHA256SUMS `afd5fca5…`.
- Chuỗi commit trên `main` (UTC): `86a41f8db2` 2026-12-08T13:53:43Z receipt ← `786b5127` 13:49:27Z code 2.0.2 (việc id 86) ← `e75eb850` 13:41:30Z workflow 2.0.2 (thêm dotnet test vào CI) ← `c8b1df95` 11:30:29Z dọn BUILD-FAILED.md cũ của run #27 ← `e5faf450` 11:05:29Z receipt 2.0.1.

## 3. Manifest 484 file — hash đổi đúng 5 file

Tập file giống hệt 2.0.1 (không thêm, không bớt file). Hash đổi:

| Nhóm | File | Giải thích |
|---|---|---|
| App (5) | `TaskTrackerPro.Core.dll`, `TaskTrackerPro.Core.pdb`, `TaskTrackerPro.dll`, `TaskTrackerPro.exe`, `TaskTrackerPro.pdb` | Vòng polish 2.0.2 (việc 83) biên dịch lại: Core đổi 4 file (`TextNormalize.cs` mới, `InventoryService.cs`, `QuoteService.cs`, `SampleDataService.cs`); WPF đổi 8 file (`App.xaml.cs`, `ViewHelper.cs`, `QuotesView.xaml/.cs`, `QuoteEditView.xaml.cs`, `MaterialDialog.cs`, `BomView.xaml.cs`, `BaselineConfirmDialog.cs` mới, `GanttView.xaml.cs`) + 5 file test xUnit mới (test không vào publish). Không đổi `deps.json` (không thêm/bớt gói), không đổi `wwwroot` (vòng này không sửa Web), không đổi SQLite (không nâng gói) |

Không có file nào đổi ngoài đúng 5 file app trên — hẹp hơn 2.0.1 (14 file đổi, gồm 3 file Web + 5 file SQLite do nâng gói).

## 4. Publish rebuild độc lập trên VM

- `dotnet publish ... -r win-x64 --self-contained` trên VM (SDK 8.0.428): danh sách file **484/484 khớp**; hash khớp **477/484**.
- 7 lệch đúng mẫu cũ (như các vòng trước): 6 file app (`Core.dll/.pdb`, `TaskTrackerPro.dll`, `.exe`, `.pdb`, `deps.json`) do SDK/compiler khác CI + `TaskTrackerPro.runtimeconfig.json` do phiên bản runtime local khác.
- Bằng chứng: `test-team/evidence/installer-v2.0.2/publish-rebuild/` (484 file).

## 5. File nguồn then chốt vs commit `786b5127` — 19/19 khớp byte

`TextNormalize.cs`, `InventoryService.cs`, `QuoteService.cs`, `SampleDataService.cs`, `App.xaml.cs`, `ViewHelper.cs`, `QuotesView.xaml`, `QuotesView.xaml.cs`, `QuoteEditView.xaml.cs`, `MaterialDialog.cs`, `BomView.xaml.cs`, `BaselineConfirmDialog.cs`, `GanttView.xaml.cs`, `WpfSmokeTest/Program.cs`, `MaterialSearchTests.cs`, `QuoteSentDateTests.cs`, `QuoteDateFilterTests.cs`, `SampleBatchPhotoTests.cs`, `SampleOrphanSweepTests.cs` — tất cả khớp byte với commit `786b5127` (12 file đổi + 2 file mới + 5 file test mới của vòng polish 2.0.2).

## 6. Log CI đọc trực tiếp qua trình duyệt — run 48074359942

Đọc trực tiếp log run (chỉ đọc, không đổi gì trên repo):

- **Kết luận chung: SUCCESS** — run #29, commit `786b5127`, chạy 4m22s; cả 2 job xanh: `quality-gate` 1m27s, `build` 2m50s.
- **dotnet test (xUnit) chạy thật trên CI Windows — 13/13 PASS** (bước "Unit tests (xUnit)" trong job quality-gate, mới thêm ở workflow 2.0.2): `Passed! - Failed: 0, Passed: 13, Skipped: 0, Total: 13, Duration: 6 s - TaskTrackerPro.Tests.dll (net8.0)`. Đây là lần đầu `dotnet test` chạy trong CI của dự án (trước đây chỉ chạy bằng harness reflection trên VM vì `dotnet test` không chạy được trên VM).
- **WpfSmokeTest 23/23 PASS chạy thật trên Windows**: dòng cuối `WPF SMOKE TEST: TAT CA PASS (23 check)`, trước đó 23 dòng `PASS:` riêng lẻ — gồm 16 check cũ + 7 check mới N2/N5/N6/N7/N8/N9/N10, chạy thật lần đầu trên CI bản này.
- **SmokeTest trên Windows: PASS** — dòng cuối `SMOKE TEST: TẤT CẢ PASS`, trước đó một loạt dài dòng `PASS:`.
- **Verify (mở app thật 15 giây): PASS** — `SELFCHECK OK: DB mo duoc, 1 nguoi dung, Web 8080 mo duoc.`, `Thu muc cai C:\ttpro-verify-install: 489 file`, `App that dang chay sau 15 giay (PID 2432) - mo app OK.`, `INSTALL VERIFY OK`. (489 file sau cài = 484 file publish + 5 file do trình cài tạo thêm, giống các bản trước.)
- **Không có BUILD-FAILED.md thừa:** `releases/v2.0.2/` trên `main` không có file này (khác 2.0.1 còn sót file của run #27). CI lượt này xanh ngay lần đầu — không có lượt CI đỏ nào trong vòng đóng gói 2.0.2.

## 7. Chuỗi sửa có trong binary đã publish

Kiểm bằng tìm byte trong DLL của publish độc lập (cùng mã nguồn với CI):

- **N6 (2.0.2):** tên phương thức `GetSentDate` — có trong `TaskTrackerPro.Core.dll` (heap #Strings, UTF-8).
- **O1 (2.0.2):** tên phương thức `SweepOrphanSamplePhotos` — có trong Core DLL.
- **O-3 (2.0.2):** tên kiểu `TextNormalize` — có trong Core DLL.
- **N7 (2.0.2):** "Kéo thương vụ vào đây." — có trong `TaskTrackerPro.dll` (UTF-16).
- **N9 (2.0.2):** "＋ Thêm vật tư mới…" — có trong WPF DLL (UTF-16).
- **N10 (2.0.2):** "Cập nhật baseline", "Chốt lại sẽ thay baseline cũ — các so sánh trước đây mất hiệu lực." — có trong WPF DLL (UTF-16).
- **N5 (2.0.2):** "Khoảng ngày chưa đúng — ngày bắt đầu phải trước ngày kết thúc.", giá trị tooltip "Lọc khoảng ngày chỉ áp dụng ở chế độ Danh sách." — có trong WPF DLL (UTF-16). Nhãn "Từ ngày:" có trong DLL dạng UTF-8 (chuỗi XAML trong BAML); file `QuotesView.xaml` đã khớp byte commit (§5), và check N5 chạy thật trên CI (§6).
- **F1 (V2):** "Thông tin công ty", "Lịch sử đổi trạng thái" — có trong WPF DLL.
- **F2 (V2):** "Chưa đính kèm hợp đồng đã ký." — có trong Core DLL.
- Exe: chứa `Inno Setup Setup Data (6.7.0)`, VersionInfo (UTF-16) `2.0.2.0`; không còn dấu vết `2.0.1.0`/`2.0.0.0`/`1.3.0.0`.

## 8. Chưa kiểm chứng

Sáu mục chạy thật **CHƯA KIỂM CHỨNG ĐỘC LẬP** trên VM (cài im lặng, gỡ cài đặt, khóa uninstall live, selfcheck live, Web 8080 live, shortcut Desktop/Start Menu) — Wine/`innoextract` không dùng được như các vòng trước; bằng chứng chỉ từ Verify CI (§6). Xem bằng mắt WPF 16 màn trên máy thật cũng chưa kiểm chứng — để dành máy thật của Chủ tịch.

## 9. Bằng chứng kèm theo

- `test-team/evidence/installer-v2.0.2/gh-main-BUILD-RECEIPT.md`, `gh-main-SHA256SUMS.txt`, `gh-main-publish-manifest.txt`, `gh-main-CHECKLIST.md`, `gh-main-HUONG-DAN.md` — file GitHub `main` đã tải về (kèm file JSON gốc).
- `test-team/evidence/installer-v2.0.2/gh-src-786b5127/` — 19 file nguồn commit `786b5127` đã tải về để đối chiếu.
- `test-team/evidence/installer-v2.0.2/publish-rebuild/` — publish rebuild độc lập (484 file).
- `test-team/evidence/installer-v2.0.2/smoketest-263-20261209.log` — SmokeTest 263/263 trên VM.
- `test-team/evidence/installer-v2.0.2/dashboard-web-probe-27-20261209.log` — DashboardWebProbe 27/27 trên VM.
- `test-team/evidence/installer-v2.0.2/xunit-harness-13-20261209.log` — xUnit 13/13 bằng harness reflection trên VM.
- Log CI đọc trực tiếp qua trình duyệt: run `48074359942` (run #29, commit `786b5127`).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 09/12/2026.*
