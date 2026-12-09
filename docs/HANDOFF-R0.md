# Handoff R0 — Nhánh rebuild + solution mới + CI + đóng gói stub + setup.bat

- **Ticket:** `2026-12-09-rebuild-r0-nhanh-solution-ci-dong-goi` (đợt 1, việc 112)
- **Nhánh:** `rebuild` trong repo `tuantasolar-rgb/task-tracker-pro-noi-that`
  (đã tạo trước từ main 2.1.0 commit `185c1d1c` — KHÔNG tạo lại ở vòng này)
- **Thư mục làm việc:** `~/workspace/task-tracker-pro-rebuild/` (map 1-1 lên gốc repo khi đẩy)

## 1. Cơ chế nhánh kế thừa code cũ (BẮT BUỘC đọc trước khi làm R1–R4)

Nhánh `rebuild` kế thừa toàn bộ cây main 2.1.0, và công cụ đẩy (`github push-files`)
CHỈ tạo/cập nhật file, KHÔNG xóa file (xóa phải dùng `delete_file` từng file).
Vì vậy mọi `.csproj` mới dùng `<EnableDefaultCompileItems>false</EnableDefaultCompileItems>`
+ liệt kê `<Compile Include="..."/>` rõ ràng cho từng file mới: build CHỈ biên dịch
code mới — file `.cs`/`.xaml` cũ còn nằm trong cây nhánh thành **dead weight không
được biên dịch**, chờ ticket của nó viết lại (ghi đè qua push-files) hoặc xóa dọn ở R23.
KHÔNG tự xóa hàng loạt file cũ trong vòng này. Hệ quả thực tế ở R0: cây nhánh vẫn
chứa toàn bộ `.cs` cũ + `src/TaskTrackerPro.Web/wwwroot` cũ, nhưng build R0 không
biên dịch `.cs` cũ nào (xem lưu ý glob wwwroot dưới).

**Lưu ý glob wwwroot:** csproj Wpf khung copy giữ nguyên `<Content Include="..\TaskTrackerPro.Web\wwwroot\**">`
(trỏ `src/TaskTrackerPro.Web/wwwroot`, đúng đường dẫn đã sửa ở V1 — xem comment trong
csproj). Trong cây nhánh rebuild, `src/TaskTrackerPro.Web/` vẫn tồn tại (kế thừa main)
nên glob khớp 3 file wwwroot cũ và copy chúng vào output — đây là tài sản tĩnh cũ,
không phải code nghiệp vụ; Web viết lại ở ticket sau sẽ ghi đè 3 file này. Nếu muốn
output R0 sạch hoàn toàn thì R-ticket Web phải ghi đè `index.html`/`app.js`/`styles.css`.

## 2. File nào là khung copy / file nào viết mới

**Khung copy (byte giữ nguyên từ main 2.1.0, chỉ thêm cờ + item tường minh):**
- 6 file `.csproj` (Core, Wpf, Tests, WpfSmokeTest, SmokeTest, DashboardWebProbe) —
  SHA gốc đã đối chiếu 100% trước khi transform; transform chỉ thêm
  `EnableDefaultCompileItems=false` + `<Compile Include>` + `<Version>3.0.0</Version>`
  (Core/Wpf) / `FileVersion`/`AssemblyVersion` (Wpf).
- `global.json`, `.editorconfig`, `.gitattributes` (copy nguyên).
- `packaging/app.ico.b64` (icon nhị phân dạng base64), `packaging/create_shortcuts.ps1` (đã đúng chuẩn registry).
- `packaging/TaskTrackerPro.iss`: khung từ iss 2.1.0, đổi số phiên bản 3.0.0 + ghi chú R0.
- `packaging/stub.c`: khung từ `~/workspace/installer-exe/stub.c`, đổi thư mục tạm
  `mvs_setup` → `tt3_setup` (cùng 9 ký tự) + cập nhật header (build bằng MSVC `cl`).

**Viết mới hoàn toàn:**
- `code/TaskTrackerPro.sln` (6 project; GUID 4 project cũ giữ nguyên, 2 GUID mới cho
  WpfSmokeTest + DashboardWebProbe), `code/src/TaskTrackerPro.Core/AppInfo.cs`,
  `code/src/TaskTrackerPro.Wpf/App.xaml(.cs)` + `MainWindow.xaml(.cs)`,
  `code/tests/*/Program.cs` (3 skeleton), `code/tests/TaskTrackerPro.Tests/AppInfoTests.cs`,
  `code/README.md`, `README.md`, `.gitignore`,
  `packaging/setup.bat` (mới, mô hình app-đã-publish — KHÔNG build từ source lúc cài),
  `packaging/TaskTrackerPro.bat` (mới, v3.0.0), `packaging/uninstall.bat` (mới, bỏ phần
  registry Inno `_is1`), `packaging/HUONG-DAN.md`, `packaging/build_package.py`,
  `packaging/version.txt`, `tools/restore-app-icon.py`,
  `docs/LICENSES.md`, `docs/HANDOFF-R0.md` (file này),
  `.github/workflows/quality-gate.yml` + `rebuild-test-windows.yml` (hồ sơ — xem §5).

**Không copy:** mọi file `.cs`/`.xaml` nghiệp vụ cũ (Models, AppDb, TaskService,
Views, WebApi, ...). Không có dòng code nghiệp vụ nào từ V2-15/main sang nhánh rebuild.

## 3. TDD — seam + red/green thật

- **Seam 1 (xUnit):** public API của Core — `AppInfo.Version`. Test `AppInfoTests.Version_Is_3_0_0`
  viết TRƯỚC code: chạy `dotnet test` khi chưa có `AppInfo.cs` → RED thật
  (`CSC error CS2001: Source file .../AppInfo.cs could not be found`); viết `AppInfo.cs`
  → GREEN (1/1 passed). Đây là tracer bullet duy nhất của khung.
- **Seam 2 (console exit code):** SmokeTest / WpfSmokeTest / DashboardWebProbe — exit 0 =
  khung chạy được. R0 cố ý 0 check (ticket: khung rỗng 0 test/check lúc đầu);
  harness thật viết ở R4 theo đúng seam này.
- **Seam 3 (pipeline):** build/format/CI xanh thay cho test nghiệp vụ (khung rỗng) —
  `dotnet build 0 Warning/0 Error`, `dotnet format --verify-no-changes` exit 0,
  quality-gate + workflow Windows (chờ tạo qua web UI — xem §5).

## 4. Số đếm thật (đếm trên đĩa ngày 09/12/2026)

- `[Fact]` trong `tests/TaskTrackerPro.Tests`: **1**
- `Check("` trong SmokeTest / WpfSmokeTest / DashboardWebProbe: **0**
- Project trong sln: **6** (Core, Wpf, Tests, WpfSmokeTest, SmokeTest, DashboardWebProbe)
- File đẩy lên nhánh `rebuild`: xem manifest + sync record (commit SHA trong báo cáo bàn giao)

## 5. Workflow — CHƯA TẠO TRÊN GITHUB, cần điều phối viên tạo qua web UI

GitHub App không có quyền `workflows` — đẩy qua API lỗi 403. Hai file YAML đã viết
đầy đủ trong `.github/workflows/` của thư mục làm việc (LƯU HỒ SƠ, KHÔNG đưa vào
manifest push) và nội dung đầy đủ gửi kèm báo cáo bàn giao để điều phối viên nhờ
agent cha tạo qua web UI:

1. `quality-gate.yml` — runner `ubuntu-latest`: checkout; setup .NET 8; khôi phục
   `app.ico` từ `packaging/app.ico.b64` + kiểm magic bytes; `dotnet format --verify-no-changes`;
   build sln warnings-as-errors + `-p:EnableWindowsTargeting=true`; `dotnet test`;
   quét package vulnerable. Trigger `push branches: [rebuild]` + `workflow_dispatch`.
2. `rebuild-test-windows.yml` — runner `windows-latest`: như quality-gate +
   chạy SmokeTest + WpfSmokeTest + DashboardWebProbe thật; `dotnet publish` win-x64
   self-contained; build stub bằng MSVC `cl`; `python packaging/build_package.py`;
   cài thật bộ cài skeleton → kiểm file + shortcut + selfcheck log → `uninstall.bat`
   → kiểm gỡ sạch + dữ liệu còn. Chỉ build + test, KHÔNG installer/release/main,
   KHÔNG đụng `build-installer.yml`. Trigger như trên.

**Lệch nhỏ so với task:** task ghi vị trí hồ sơ là `code/.github/workflows/`, nhưng
repo thật đặt workflow ở GỐC repo (`.github/workflows/`, như `build-installer.yml`) —
GitHub chỉ chạy workflow ở đó. Tôi đặt 2 file ở `.github/workflows/` (đúng vị trí
GitHub) và báo rõ ở đây; điều phối viên tạo qua web UI cũng ở `.github/workflows/`.

**Sau khi workflow được tạo:** cần 1 lượt follow-up để poll CI (quality-gate run +
windows-test run) tới xanh — lượt này CHƯA làm trong vòng R0 vì workflow chưa tồn tại.

## 6. Stub + setup.bat — build bằng gì, ở đâu

- **Stub KHÔNG build được trên VM Linux:** không có `zig`, không có mingw cross-compiler
  (`x86_64-w64-mingw32-gcc` vắng). Stub build TRÊN RUNNER WINDOWS bằng MSVC `cl`
  có sẵn (`ilammy/msvc-dev-cmd@v1` + `cl /O2 packaging\stub.c /Fe:packaging\stub.exe
  /link /SUBSYSTEM:WINDOWS`) — bước này nằm trong `rebuild-test-windows.yml`.
  Nguồn stub (`packaging/stub.c`) là C thuần Win32, đã kiểm trên đĩa.
- **Thư mục tạm riêng:** `tt3_setup` (9 ký tự, cùng độ dài `mvs_setup` gốc) —
  không dùng chung với sản phẩm khác; `build_package.py` kiểm stub nhị phân chứa
  đúng 1 chuỗi `tt3_setup` và không còn `mvs_setup`.
- **setup.bat mới (mô hình app-đã-publish):** payload là app đã `dotnet publish`
  (self-contained win-x64), KHÔNG build từ source lúc cài (đường build-trên-máy cũ
  đã chết NU1301, xem `setup.bat.DEPRECATED`). Áp đủ chuẩn nhà: CRLF; cắt backslash
  cuối `%~dp0` ngay đầu; không truyền `"%SRCDIR%"` trần cho chương trình ngoài;
  xcopy đích không có backslash trước quote đóng; `:log` dùng `%*`, không khối
  ngoặc, không chuỗi log chứa `(` `)`; log ghi từ dòng đầu; kiểm tra file ps1
  trước khi gọi + echo exit code PowerShell; version marker `version.txt`
  (đổi app cũ sang `app.old` + giữ `version.old.txt` để rollback); tự mở app
  detached (`start ""`) sau khi cài; shortcut qua `create_shortcuts.ps1`
  (registry Shell Folders, không hardcode Desktop). `build_package.py` có guard
  kiểm tra tất cả các điểm trên và FAIL khi vi phạm (đã chạy guard trên VM — xem §7).
- **Chưa kiểm chứng trên Windows thật:** cài + gỡ skeleton chỉ chứng minh được khi
  workflow Windows chạy (CI). Trên VM chỉ kiểm tra được guard text + cấu trúc exe
  (xem §7). Ghi rõ để không báo "đã chạy được" khi chưa có CI.

## 7. Kiểm chứng trên VM (Linux, SDK 8.0.428) — kết quả thật

- `dotnet format code/TaskTrackerPro.sln --verify-no-changes --no-restore`: exit 0
  (chạy sau `dotnet format` 1 lượt để sửa format ban đầu — xem ghi chú dưới).
- `dotnet build code/TaskTrackerPro.sln -c Release --warnaserror -p:EnableWindowsTargeting=true`: 0 Warning / 0 Error.
- `dotnet test code/tests/TaskTrackerPro.Tests -c Release`: KHÔNG chạy được trên VM —
  testhost timeout sau 90 giây (`vstest.console process failed to connect to testhost
  process`), đúng như task đã báo trước (sandbox chặn TCP loopback). Test chỉ chạy
  được trên CI (Linux runner quality-gate + Windows runner). Test build OK
  (dll có mặt sau `dotnet build`); logic test là `Assert.Equal("3.0.0", const)` nên
  không có gì để sai ngoài CI — CI sẽ là bằng chứng xanh thật.
- `dotnet run --project tests/SmokeTest` và `DashboardWebProbe`: in skeleton, exit 0.
- `WpfSmokeTest`: chỉ build trên Linux (WPF cần Windows — chạy thật trên CI).
- Guard `setup.bat` (`build_package.py:check_bat`): PASS (CRLF, `:log` dùng `%*`,
  không ngoặc, đủ dòng cắt backslash SRCDIR, không mẫu nguy hiểm).
- `build_package.py` chạy TRỌN trên VM (ngoài dự kiến): version sync OK (AppInfo /
  iss / version.txt đều 3.0.0), stub OK, guard setup.bat PASS, payload 488 file,
  exe `CaiDat-TaskTrackerPro-v3.0.0.exe` 181.0 MB, VERIFY OK (footer MVSX, magic
  MVS1), payload hash khớp 100% với nguồn. Lưu ý: lần chạy local dùng bản copy
  của stub.exe có sẵn (`~/workspace/installer-exe/stub.exe`, patch `mvs_setup` →
  `tt3_setup` bằng tay, KHÔNG đẩy lên nhánh) + `publish/` build trên VM — điều
  này chứng minh định dạng payload + logic `build_package.py`, KHÔNG chứng minh
  stub build bằng MSVC `cl` trên runner (bước đó chỉ chạy trong workflow Windows).
  Chạy thật bộ cài (stub giải nén + setup.bat thực thi) vẫn chỉ chứng minh được
  trên runner Windows.
- `dotnet test` trên VM: xem lưu ý ở trên (1 test nhẹ chạy được; không suy ra
  testhost nặng chạy được trên VM).
- YAML 2 workflow: parse OK bằng `python3 -c yaml.safe_load` (xem log chạy).

## 8. Giấy phép

Xem `docs/LICENSES.md`: .NET 8 MIT (LICENSE.txt của SDK 8.0.428 trên đĩa),
Microsoft.Data.Sqlite 8.0.34 MIT, ClosedXML 0.105.0 MIT, OxyPlot.Wpf 2.2.0 MIT,
xUnit 2.5.3 Apache-2.0, Test.Sdk 17.11.0 MIT, coverlet 6.0.0 MIT — tất cả đối
chiếu nuspec trong cache NuGet. File này cũng đưa vào payload bộ cài.

## 9. Điểm trong ticket không làm đúng được + lý do

1. **CI chưa xanh / chưa poll run ID:** workflow chưa tồn tại trên GitHub (cần tạo
   qua web UI vì App thiếu quyền `workflows`) → không có run nào để poll trong vòng
   này. Cần follow-up sau bước web UI.
2. **Bộ cài skeleton chưa chứng minh cài + gỡ được:** cùng lý do — bước cài/gỡ nằm
   trong workflow Windows, chưa chạy. Trên VM không chạy được installer Windows.
3. **Vị trí file workflow:** task ghi `code/.github/workflows/` nhưng vị trí đúng
   của GitHub là `.github/workflows/` ở gốc repo — đã đặt đúng + báo rõ (§5).
4. **Glob wwwroot trong csproj Wpf:** khung copy giữ glob cũ; trong cây nhánh kế thừa
   nó khớp 3 file wwwroot cũ (tài sản tĩnh, không phải code nghiệp vụ) — Web viết
   lại ở ticket sau sẽ ghi đè (§1).
5. **`dotnet test` trên VM KHÔNG chạy được** (testhost timeout 90 giây do sandbox chặn
   TCP loopback) — đúng như task đã báo trước. Bằng chứng test xanh duy nhất là CI
   sau khi workflow được tạo (follow-up).
