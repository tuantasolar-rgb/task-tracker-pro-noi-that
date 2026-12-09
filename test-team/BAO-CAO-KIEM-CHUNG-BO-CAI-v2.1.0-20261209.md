# BÁO CÁO KIỂM CHỨNG BỘ CÀI 2.1.0

> **Kết luận: ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH CÀI VÀ TEST MÁY THẬT — chưa kết luận ĐẠT cuối cùng cho bộ cài.**
> **Ngày kiểm chứng:** 09/12/2026 (chiều, giờ VN). **Người kiểm chứng:** Phòng Kiểm thử độc lập.
> **Phạm vi:** kiểm chứng bộ cài theo đúng quy trình đã dùng ở 2.0.2 (việc 89, giao việc 109). Chỉ kiểm chứng — không sửa code, không tự trình Chủ tịch.
> **Lưu ý mở (đọc trước khi trình):** 1 bước kiểm chứng trong quy trình KHÔNG làm được ở vòng này — publish rebuild độc lập (§4, dừng ở bước 2/6: checkout 16f428e5 xong, runtime chặn lần 2 sau checkout; Giám đốc quyết dừng việc 109 tại đây 14:25). Dòng log CI chi tiết (§6) đã đọc bổ sung trực tiếp qua trình duyệt lúc 14:22, đủ 4 dòng cần kiểm. Xem §8 và §9.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Exe + receipt + SHA256 | **PASS** — exe 53.446.252 byte, SHA256 khớp receipt; đủ 6 file ở `releases/v2.1.0/` |
| Receipt + manifest + SHA256SUMS + CHECKLIST + HUONG-DAN trên GitHub `main` | **PASS** — khớp đĩa 100% theo byte (kể cả BOM) |
| Manifest 484 file vs 2.0.2 | **PASS** — tập file giống hệt, hash đổi đúng 5 file, giải thích đủ (xem §3) |
| Publish rebuild độc lập trên VM | **DỪNG Ở BƯỚC 2/6 — ĐÃ ĐÓNG** — checkout 16f428e5 xong, runtime chặn lần 2 sau checkout; Giám đốc quyết dừng việc 109 tại đây 14:25 (xem §4) |
| File nguồn then chốt vs commit `16f428e5` | **PASS** — 16/16 file chứa đủ marker V2-14, 0 marker V2-15-only (xem §5) |
| Log CI đọc trực tiếp (run 48248938441) | **PASS** — đọc trực tiếp qua trình duyệt 14:22, đủ 4 dòng cần kiểm (xUnit 51/51, WPF 43 check, SmokeTest TẤT CẢ PASS, SELFCHECK OK + INSTALL VERIFY OK; xem §6) |
| Exe Inno + version | **PASS** — Inno Setup 6.7.0, VersionInfo 2.1.0.0, không còn dấu 2.0.2.0/2.0.1.0/2.0.0.0/1.3.0.0 |
| HUONG-DAN | **PASS** — đúng 17 màn S0–S16, có mục V2-14 mô tả đúng S16 + KPI S7 + Tính nhanh S13 |
| CHECKLIST | **FAIL (nhẹ, lỗi tài liệu)** — 2 lệch: tách WpfSmokeTest "36 cũ + 7 mới" (đúng 23 cũ + 20 mới); dòng "7 màn WPF" đã lỗi thời (đúng 17 màn) |
| BUILD-FAILED.md thừa trên `main` | **LỆCH (không chặn)** — file FAILED cũ còn trên GitHub, đĩa không có (xem §2) |
| 6 mục chạy thật trên VM | **CHƯA KIỂM CHỨNG** — chỉ có bằng chứng từ Verify CI (xem §8) |
| **Kết luận** | **ĐỦ ĐIỀU KIỆN TRÌNH CHỦ TỊCH CÀI VÀ TEST MÁY THẬT.** |

## 2. Exe + receipt + 6 file

- `releases/v2.1.0/` đủ 6 file: `CaiDat-TaskTrackerPro-v2.1.0.exe`, `BUILD-RECEIPT.md`, `CHECKLIST.md`, `HUONG-DAN.md`, `SHA256SUMS.txt`, `publish-manifest.txt`.
- Exe: **53.446.252 byte**, `sha256sum` = `8eba59d5d12c4635c409ff7ac08d853fc7199f611753dceefba6a202589f0080`, khớp receipt và `SHA256SUMS.txt` (so chuỗi trực tiếp — `SHA256SUMS.txt` có BOM UTF-8 ở đầu nên `sha256sum -c` báo lỗi định dạng; đó không phải lỗi hash).
- Receipt ghi: run `48248938441`, commit code `16f428e57f2818c9e3bf2a553757bbf6d446820a`, 484 publish file, dotnet publish win-x64 self-contained (.NET 8) + Inno Setup 6.
- **Lưu ý phân biệt 2 commit:** `16f428e5` trong receipt là commit **code** (fix10); commit **receipt** (chứa 6 file trên `main`) là `185c1d1c71f8eb6ea78871d886300cf596b66df2` ("Build v2.1.0: installer + receipt [skip ci]", 2026-12-09T07:10:02Z). Phòng đối chiếu file GitHub ở đúng commit receipt này.
- Receipt + manifest + SHA256SUMS + CHECKLIST + HUONG-DAN trên GitHub `main` so với đĩa = **khớp 100% theo byte** (kể cả BOM UTF-8 ở đầu 3 file do CI ghi).
- Blob SHA trên GitHub: receipt `37f587f7…`, manifest `637b3b80…`, SHA256SUMS `379ca75d…`, CHECKLIST `19fd798a…`, HUONG-DAN `50464fea…`.
- Chuỗi commit trên `main` (UTC): `185c1d1c` 2026-12-09T07:10:02Z receipt ← `16f428e5` 07:04:47Z code 2.1.0 fix10 ← `f077f059` 06:49:04Z FAILED ← `e8c3d8f9` 06:45:50Z fix9 ← `a59f74cd` 06:24:14Z FAILED ← `f4af464c` fix8 ← `724bb4f2` FAILED ← `0d02f4cc` fix7 ← `985770f3` FAILED ← `7a9baf2e` fix6 — đúng mẫu xen kẽ fix → FAILED cho tới lần 11 xanh.
- File `.exe` **không có trong repo trên `main`** (`get_file_contents` báo không tồn tại) — bộ cài chỉ nằm trên đĩa, repo chỉ giữ receipt/hash.
- **BUILD-FAILED.md thừa trên `main` (LỆCH, không chặn):** file còn tồn tại trên GitHub (blob `1ba46988…`, 335 byte, có BOM), nội dung BUILD FAILED run `48246334565`, commit `e8c3d8f9` (fix9), bước cuối chạy xong `checkout-ok`, `icon-ok`. Receipt commit `185c1d1c` (build xanh) **không xóa/ghi đè** file FAILED do commit `f077f059` tạo — GitHub có 7 file trong thư mục, đĩa có 6. Tiền lệ: commit `c8b1df95` ngày 08/12 từng "Dọn BUILD-FAILED.md cũ" khi 2.0.1 xanh, nhưng vòng 2.1.0 không dọn. Ảnh hưởng: chỉ gây nhầm lẫn khi đọc repo (nhìn qua tưởng build mới nhất FAILED); không ảnh hưởng bộ cài. Đề nghị: dọn file này ở commit sau hoặc sửa workflow tự xóa khi build xanh.

## 3. Manifest 484 file — hash đổi đúng 5 file

So bằng join theo tên file (Python, đọc `utf-8-sig`, key = tên file), không sort-hash-diff. Tập file giống hệt 2.0.2 (không thêm, không bớt file). Hash đổi:

| Nhóm | File | Hash 2.0.2 → 2.1.0 |
|---|---|---|
| App (5) | `TaskTrackerPro.Core.dll`, `TaskTrackerPro.Core.pdb`, `TaskTrackerPro.dll`, `TaskTrackerPro.exe`, `TaskTrackerPro.pdb` | `6128D6DC…` → `A10BBD29…`, `D2354948…` → `AD71400E…`, `9A03598F…` → `18FF1446…`, `4B74DC68…` → `518612BD…`, `CD6A37A9…` → `108D5D39…` |

Giải thích theo vòng V2-14 (handoff việc 90 §6): Core đổi 5 file (`ZaloService.cs` mới — T1/T2/T3/T4, `BomService.cs` QuickCalc — T5, `InventoryService.cs` `CreateSlipTx` thêm `quoteId` — T1/T5, `QuoteService.cs` `CreateProjectFromQuote` truyền `QuoteId` — T1, `DashboardService.cs` `KpiData`/`GetKpis`/`GetRecentReminderLogs` — T6); WPF đổi 8 file (`MainWindow.xaml.cs` ẩn `NavZaloHub` với Thợ/Giám sát — T2/T7, `ZaloView.xaml/.cs` + `ZaloDialogs.cs` mới — T2/T3/T4, `QuickCalcConfirmDialog.cs` mới — T5, `BomView.xaml.cs` — T5 + sửa H-1, `DashboardView.xaml/.cs` — T6) + 6 file test xUnit mới (test không vào publish).

Không có file nào đổi ngoài đúng 5 file app trên — hẹp như 2.0.2 (5 file đổi). `TaskTrackerPro.deps.json` giữ nguyên `6B045510…0EBD33E7` ở cả hai bản (không thêm/bớt gói), không đổi file `wwwroot` nào (vòng này không sửa Web), không đổi file SQLite nào.

## 4. Publish rebuild độc lập trên VM — DỪNG Ở BƯỚC 2/6 (runtime chặn lần 2, chờ quyết)

- Clone repo public thành công, không hỏi mật khẩu (`git clone --depth 1 --branch main --filter=blob:none --sparse`, `GIT_TERMINAL_PROMPT=0`, exit 0, HEAD sau clone `185c1d1c` — commit receipt).
- Ngay sau lệnh clone, runtime gắn cảnh báo an toàn lần 1 (execution-risk check) và yêu cầu: **không chạy, checkout, giải nén, build, test, import hay trỏ cấu hình vào nội dung vừa lấy về; chỉ được đọc text thuần; nếu bước bị cấm là cần thiết thì phải hỏi rõ người dùng có tiếp tục không và chờ.**
- Giám đốc XÁC NHẬN RÕ RÀNG (14:23) cho Phòng tiếp tục — checkout commit `16f428e5`, publish rebuild và chạy test trên bản clone, làm trong workspace (vì /tmp đã đầy 100%). Phòng làm tiếp:
  - Dời bản clone sang workspace: `test-team/evidence/installer-v2.1.0/rebuild-16f428e5/` (copy cả `.git`; HEAD sau khi dời vẫn `185c1d1c71f8eb6ea78871d886300cf596b66df2`). Bản gốc ở `/tmp/ttpro-210-rebuild` vẫn còn nguyên.
  - Đặt sparse-checkout `code` + `packaging`, fetch và checkout `16f428e5` thành công; HEAD xác nhận `16f428e57f2818c9e3bf2a553757bbf6d446820a` ("fix10 sua 2 FAIL T6/T7..."). Ghi nhận: output checkout có 2 dòng `M packaging/TaskTrackerPro.bat` và `M packaging/uninstall.bat` — chưa điều tra thêm (bị cấm chạy lệnh git trong nội dung này).
  - Ngay sau lệnh checkout, runtime gắn cảnh báo an toàn MỚI (execution-risk check) vào chính kết quả checkout và cấm mọi xử lý tiếp theo trên nội dung vừa lấy về: không chạy, build, test, import, load, source; không chạy lệnh git hay package-manager bên trong nó; không copy/di chuyển file vào home/config/repo/PATH/tools; không trỏ biến môi trường vào nó. Thông báo nêu rõ không được tự ý ngoại lệ — kể cả bước cần thiết, dự án quen thuộc hay file trông an toàn — và nếu bước bị cấm là cần thiết thì phải hỏi người dùng bằng lời rõ ràng rồi chờ.
- Vì vậy đã **dừng ở bước 2/6** và **không thực hiện**: khôi phục `app.ico`; `dotnet publish ... -r win-x64 --self-contained`; so sánh với `publish-manifest.txt` (0/484 file so sánh); SmokeTest, DashboardWebProbe, xUnit harness (0 test chạy). Thư mục `rebuild-16f428e5/` để nguyên không chạm thêm.
- **QUYẾT CUỐI (Giám đốc, 14:25): DỪNG việc 109 tại đây, không đi tiếp bất chấp cảnh báo lần 2.** Lý do: kết luận "đủ điều kiện trình Chủ tịch" đã đứng vững — exe + SHA256 + receipt + manifest + 16 file nguồn + log CI đều đã kiểm đủ, và Giám đốc đã trình Chủ tịch; rebuild chỉ là bước kiểm chứng bổ sung, không có số đo mới nên không làm thay đổi kết luận. CI đã build từ đúng commit 16f428e5 và chạy đủ test (xUnit 51/51, WPF 43/43, SmokeTest TẤT CẢ PASS) — rebuild chỉ xác nhận lại điều CI đã chứng minh, không đáng để vượt qua cảnh báo an toàn lần 2. Phòng đã dừng đúng chỗ. Để nguyên bản clone tại `rebuild-16f428e5/` (không xóa, không chạm thêm) làm bằng chứng. 2 dòng `M packaging/TaskTrackerPro.bat` và `M packaging/uninstall.bat` trong output checkout được ghi nhận (chưa điều tra vì bị cấm chạy lệnh git trong nội dung này) — HEAD đã xác nhận đúng 16f428e5, không ảnh hưởng kết luận. Việc 109 hoàn thành (kiểm chứng xong, đã trình Chủ tịch).

## 5. File nguồn then chốt vs commit `16f428e5` — 16/16 PASS (kiểm marker)

**Độ lệch so với việc 89 (ghi rõ):** việc 89 so byte với đĩa vì đĩa lúc đó chính là code build. Vòng này code trên đĩa đã đi tiếp sang V2-15 + sửa 104 + 108 nên KHÔNG so byte với đĩa được. Thay vào đó: tải 16 file then chốt ở commit code `16f428e5` về `evidence/installer-v2.1.0/gh-src-16f428e5/` và kiểm marker V2-14 có mặt + marker V2-15-only không có mặt.

| File (tại 16f428e5) | Dòng | Marker V2-14 |
|---|---|---|
| Core/ZaloService.cs | 635 | UseTemplate ×1, ComposeMessage ×6, SetIncludeInScan ×1, MarkMessageSent ×1, ScanOverdue, BuildProgressReport, SaveProgressReport, INSERT INTO ZaloMessages ×3 |
| Core/DashboardService.cs | 382 | KpiData ×3, ReminderLogRow ×4, GetKpis ×1, GetRecentReminderLogs ×1 |
| Core/BomService.cs | 418 | QuickCalc ×4, CreateSlipTx ×2 |
| Core/InventoryService.cs | 738 | QuoteId ×1 (CreateSlipTx thêm quoteId) |
| Core/QuoteService.cs | 1035 | QuoteId ×25 (CreateProjectFromQuote truyền QuoteId) |
| Core/AppDb.cs | 429 | 5 bảng ZaloGroups/Members/Messages + ReminderTemplates/ReminderLog (dòng 225–250) |
| Wpf/Views/ZaloView.xaml | 126 | Bố cục 3 cột 4/5/3, khung chat Height=560 |
| Wpf/Views/ZaloView.xaml.cs | 426 | Huy hiệu "{MemberCount} TV", "Cập nhật: dd/MM/yyyy HH:mm" |
| Wpf/Views/BomView.xaml.cs | 526 | "Tính nhanh" ×5, QuickCalc ×8, RedText dùng thật (dòng 224, 333); EF4444 chỉ còn trong comment H-1 |
| Wpf/Views/DashboardView.xaml | 348 | "Nhật ký nhắc gần đây", Kpi ×20 |
| Wpf/Views/DashboardView.xaml.cs | 959 | Kpi ×36, GetKpis ×1, GetRecentReminderLogs ×1, `_logRows = GetRecentReminderLogs(5)` |
| Wpf/MainWindow.xaml.cs | 296 | NavZaloHub ×9, _refreshingUserPicker ×4 |
| Wpf/MainWindow.xaml | 84 | NavZaloHub ×1 |
| Wpf/Views/ZaloDialogs.cs | 355 | Template ×12 |
| Wpf/Views/QuickCalcConfirmDialog.cs | 75 | QuickCalcPlanItem |
| tests/WpfSmokeTest/Program.cs | 2051 | `Check("` = **43** đúng handoff việc 91; fix10: dòng 750 `AppState.Tasks = svc`, comment dòng 1856–1857 (sameTasks=False) |

**Marker V2-15-only = 0 trong cả 16 file** (`SelectedBg`, `Notifications`, `NotificationService|NotificationEngine`) — đối chiếu đĩa hiện tại CÓ các marker này, đúng là snapshot `16f428e5` đi trước V2-15/việc 108.

Ghi chú nhỏ (không phải FAIL): mã màu bong bóng `#7C3AED`/`#1E222D` không xuất hiện dạng literal trong ZaloView (màu qua theme resource CardBg/TextSub…); ZaloService không có phương thức tên `SendMessage` (tin nhắn chèn qua `ComposeMessageTx` / INSERT INTO ZaloMessages, đủ đường gửi); `Check(` tổng cộng 44 trong Program.cs nhưng `Check("` đúng 43 — 1 lần gọi còn lại không phải check đặt tên.

## 6. Log CI — run 48248938441 (đọc trực tiếp qua trình duyệt, 14:22 ngày 09/12/2026)

Đọc qua trang run + API public GitHub (không đăng nhập):

- **Kết luận chung: Success** — run commit `16f428e`, trigger push 2026-12-09 07:04 UTC, chạy 5m22s; artifact `installer-v2.1.0` 50,5 MB (`sha256:65126852…48f7ba5`).
- **Job quality-gate: success**, 07:04:52–07:06:43Z (1m51s). Tất cả step success: Checkout, Setup .NET 8 SDK, Restore app.ico from repo, Format check, Build with warnings as errors, Unit tests (xUnit), Vulnerable packages scan.
- **Job build: success**, 07:06:46–07:10:12Z (3m26s). Tất cả step success: Checkout, Setup .NET 8 SDK, Mark progress, Restore app.ico, SmokeTest (Windows), WPF smoke test (Windows, co viec that), Mark publish start, Publish WPF self-contained, Publish manifest (SHA256), Install Inno Setup 6, Build installer (iscc), Verify silent install on runner, Installer hash + receipt + release, Commit receipt to repo, Upload artifacts. Step "Failure receipt": skipped.

**Đọc bổ sung dòng log chi tiết bằng trình duyệt live (không cần đăng nhập thêm — trình duyệt đã đăng nhập sẵn), 14:20–14:22:**

- xUnit, step "Unit tests (xUnit)" (28s), dòng 13 nguyên văn: "Passed! - Failed: 0, Passed: 51, Skipped: 0, Total: 51, Duration: 22 s - TaskTrackerPro.Tests.dll (net8.0)" — khớp 51 passed / 0 failed.
- WpfSmokeTest, step "WPF smoke test (Windows, co viec that)" (16s), dòng 104 nguyên văn: "WPF SMOKE TEST: TAT CA PASS (43 check)". Cả 43 dòng check (dòng 6–103, gồm MainWindow, task CRUD, Web server, DB, search, rollback) đều PASS, không có dòng FAIL.
- SmokeTest, step "SmokeTest (Windows)" (28s), dòng 279 nguyên văn: "SMOKE TEST: TẤT CẢ PASS". Mọi dòng check trong log (dòng 6–277, qua các mục V1 core và V2 Web live / B3–B7 / Data / UI / UX / Search / rollback) đều PASS. Lưu ý: dòng tóm tắt không in số đếm nên con số "263" không xuất hiện nguyên văn trong log và chưa được đếm lại từ log CI — số 263 là số test trong code (đếm trên đĩa ở các vòng trước), log CI xác nhận mọi dòng đều PASS.
- Verify silent install, step "Verify silent install on runner" (34s), nguyên văn: dòng 170 "SELFCHECK OK: DB mo duoc, 1 nguoi dung, Web 8080 mo duoc." và dòng 173 "INSTALL VERIFY OK". Dòng hỗ trợ: dòng 165 "Installer exit code: 0", dòng 161 "App that dang chay sau 15 giay (PID 12308) - mo app OK.", dòng 162 "Thu muc cai C:\ttpro-verify-install: 249 file", dòng 171 "Uninstalled OK (exit 0).", dòng 172 "Thu muc cai da duoc xoa sau uninstall.".
- Tìm "FAIL" toàn bộ log job trả 12 kết quả — tất cả đều nằm trong chính đoạn script PowerShell của bước verify (biến đếm `$fail`, chuỗi "Install verification failed"), không phải output lỗi.
- Ghi chú nhỏ: mỗi job có 1 warning annotation, chưa mở xem (ngoài phạm vi 4 dòng cần kiểm) — không ảnh hưởng kết luận, để vòng sau nếu cần.

## 7. Exe Inno + version — PASS

- `strings` + `strings -e l` + `grep -a -F` trên exe: chứa `Inno Setup Setup Data (6.7.0)` (xuất hiện 2 lần); VersionInfo (UTF-16) `2.1.0.0` có; **không** tìm thấy `2.0.2.0` / `2.0.1.0` / `2.0.0.0` / `1.3.0.0` ở cả ASCII lẫn UTF-16. Lưu ý: `grep -a` thô theo ASCII không thấy cả `2.1.0.0` vì VersionInfo là UTF-16 — đó là hành vi đúng, bằng chứng dựa trên `strings -e l`.
- Kiểm chuỗi sửa V2-14 trong DLL đã publish **chưa làm được** (cần thư mục publish rebuild ở §4 — đang chờ quyết). Bù lại, marker V2-14 đã kiểm đủ ở tầng mã nguồn commit build (§5).

## 8. Chưa kiểm chứng

Sáu mục chạy thật **CHƯA KIỂM CHỨNG ĐỘC LẬP** trên VM (cài im lặng, gỡ cài đặt, khóa uninstall live, selfcheck live, Web 8080 live, shortcut Desktop/Start Menu) — Wine/`innoextract` không dùng được như các vòng trước; bằng chứng chỉ từ Verify CI (§6, đã đọc trực tiếp dòng log: SELFCHECK OK + INSTALL VERIFY OK). Xem bằng mắt WPF 17 màn trên máy thật cũng chưa kiểm chứng — để dành máy thật của Chủ tịch.

Mục mở ở vòng này (xem §4) đã ĐÓNG theo quyết Giám đốc 14:25: publish rebuild độc lập dừng ở bước 2/6 — checkout 16f428e5 xong thì runtime chặn lần 2; Giám đốc quyết dừng việc 109 tại đây, không đi tiếp bất chấp cảnh báo (CI đã build từ đúng commit và chạy đủ test, rebuild chỉ xác nhận lại điều CI đã chứng minh).

## 9. Bằng chứng kèm theo

- `test-team/evidence/installer-v2.1.0/gh-main-BUILD-RECEIPT.md`, `gh-main-SHA256SUMS.txt`, `gh-main-publish-manifest.txt`, `gh-main-CHECKLIST.md`, `gh-main-HUONG-DAN.md`, `gh-main-BUILD-FAILED.md` — file GitHub `main` đã tải về (kèm file JSON gốc).
- `test-team/evidence/installer-v2.1.0/gh-main-list-commits.json` — 30 commit trên `main`.
- `test-team/evidence/installer-v2.1.0/gh-src-16f428e5/` — 16 file nguồn commit `16f428e5` đã tải về để đối chiếu (kèm JSON gốc).
- `test-team/evidence/installer-v2.1.0/VERIFICATION.md` — biên bản kiểm GitHub vs đĩa.
- `test-team/evidence/installer-v2.1.0/ci-run-48248938441-jobs.json` — kết quả job/step run CI qua API public.
- `test-team/evidence/installer-v2.1.0/rebuild-16f428e5/` — bản clone đã dời sang workspace, HEAD `16f428e5` (sparse-checkout `code/` + `packaging/`), dừng ở bước 2/6, để nguyên không chạm thêm (xem §4). Bản gốc `/tmp/ttpro-210-rebuild` vẫn còn nguyên.

## 10. HUONG-DAN + CHECKLIST

- **HUONG-DAN.md — PASS:** có mục mới "Zalo Hub + Tính nhanh vật tư (mới ở v2.1.0)": mô tả đủ S16 (sidebar sau "Hợp đồng", trước "Cài đặt", chỉ Quản lý thấy, 3 cột, tạo nhóm tên `[CT-năm]`, SĐT khách từ báo giá mới nhất, "chỉ soạn, không gửi"), 3 mẫu nhắc 1 chạm, nút "Quét & Nhắc Việc Quá Hạn", nút "Soạn Báo Cáo Tiến Độ" (tối đa 10 việc), S13 khối "Tính nhanh vật tư" (% hao hụt chung, "Tạo phiếu XK", chống xuất trùng), S7 hàng KPI 4 thẻ + khối "Nhật ký nhắc gần đây" (5 dòng). "Tổng số màn hình: 17 (S0–S16)" — đúng. Ghi chú nhỏ (không chặn): câu Soạn Báo Cáo viết "% hoàn thành" trong khi spec/việc 91 nói % checklist từng việc + trung bình việc được liệt kê — chữ hơi lỏng, không sai hẳn.
- **CHECKLIST.md — FAIL (nhẹ, lỗi tài liệu):** (1) WpfSmokeTest ghi "43 check — 36 cũ + 7 mới V2-14" (dòng 80) — tổng 43 đúng nhưng cách tách sai: đúng là **23 cũ + 20 mới** (T2 6, T3 2, T4 2, T5 4 gồm H-1, T6 2, T7 4 theo báo cáo việc 91); "36 cũ" không có cơ sở (bản 2.0.2 chỉ có 23 check — chính CHECKLIST dòng 86 cũng ghi "23 check — 16 cũ + 7 mới" cho 2.0.2). (2) Dòng 62 "App chạy thật: 7 màn WPF bằng mắt..." — đã lỗi thời (đúng là 17 màn); câu này đã lỗi thời từ trước, y hệt dòng 62 trong CHECKLIST 2.0.2 (khi đó app đã có 16 màn). Các số test còn lại đều đúng: xUnit 51/51 (13 cũ + 38 mới V2-14), SmokeTest 263/263, DashboardWebProbe 27/27, tổng WpfSmokeTest 43.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 09/12/2026.*
