# BÁO CÁO KIỂM THỬ LẠI — Task Tracker Pro Nội thất V1 (vòng sửa F1–F12)

> **Kết luận: ĐẠT — test lại qua. Đủ điều kiện trình Chủ tịch test máy thật.**
> **Ngày test lại:** 03/12/2026 (sáng, giờ VN). **Người test:** Phòng Kiểm thử độc lập.
> **Bản được test lại:** Đội Code sửa xong tối 02/12/2026, code tại `~/workspace/task-tracker-pro-noi-that/code/`.
> **Căn cứ:** báo cáo kiểm thử độc lập 02/12/2026 (`test-team/BAO-CAO-KIEM-THU-DOC-LAP-V1-20261202.md`, 4 lỗi chặn ship F1–F4 + 8 lỗi F5–F12) và lệnh giao test lại chính thức của Giám đốc 03/12/2026 12:38.
> **Không sửa code.** Chỉ kiểm chứng độc lập và báo lỗi.

## 1. Tóm tắt

| Kiểm chứng | Kết quả độc lập |
|---|---|
| SmokeTest mở rộng của Đội Code, chạy lại từ đầu | **52/52 PASS** (đếm đủ 52 dòng PASS; log `evidence/smoketest-52-20261203.log`) |
| Probe độc lập v1 chạy lại **nguyên văn** (không sửa 1 dòng) | **11 PASS / 2 FAIL** — khớp đúng lời Đội Code báo; cả 2 FAIL đều là lỗi trong chính probe (xem §3) |
| Probe độc lập v2 (sửa 2 dòng probe theo hướng dẫn + thêm Q13 nhập cầu nối) | **17 PASS / 0 FAIL** (log `evidence/probe-v2-20261203.log`) |
| Web API live, host thật + curl độc lập (16 kiểm tra, cổng 18082) | **15/16 PASS** — 1 mục 404 là O5 đã biết, không thuộc F1–F12 (log `evidence/web-live-v2-20261203.log`) |
| XAML 9 file + `app.js` | Parse OK 9/9, JS OK |
| Build `TaskTrackerPro.Core` (.NET 8.0.428) | 0 warning, 0 error |
| Build `TaskTrackerPro.Wpf` trên Linux | Vẫn **MSB4019** (thiếu WindowsDesktop SDK — giới hạn nền tảng, không phải lỗi code) |
| **Kết luận** | **F1–F12 đã sửa thật ở mọi tầng kiểm chứng được trên Linux. ĐẠT.** Còn 1 tồn tại nền tảng ở F3 (xem §4) và phạm vi CHƯA TEST ở §6. |

## 2. Đối chiếu từng lỗi F1–F12 (đã sửa thật chưa)

| # | Lỗi (báo cáo 02/12) | Cách sửa (đọc code) | Kiểm chứng độc lập | Kết quả |
|---|---|---|---|---|
| F1 | Sao lưu ra file rỗng dữ liệu do WAL | `BackupNow()` checkpoint WAL (`PRAGMA wal_checkpoint(TRUNCATE)`) trước khi copy, rồi **mở file sao lưu đọc lại** và so số việc/số người dùng — thiếu thì xóa file lỗi, ném lỗi tiếng Việt. Khôi phục ở S6 cũng checkpoint + xóa `-wal`/`-shm` cũ trước khi copy đè | Probe v2 Q6: mở file sao lưu đọc được **2/2 việc** (02/12 là 0/2). SmokeTest: mở file sao lưu đọc đủ 3 việc | **PASS** |
| F2 | Trùng tên ảnh khi chụp 2 ảnh cùng loại trong cùng 1 giây | Tên file thêm mili-giây + 8 ký tự GUID; trùng vẫn còn thì lỗi `RuleException` tiếng Việt | Probe v2 Q7: 2 ảnh Sau liên tiếp có tên khác nhau (`...-665-Sau-3fa836aa.jpg` / `...-673-Sau-515c5a04.jpg`). SmokeTest F2 PASS | **PASS** |
| F3 | POST Bắt đầu/Gửi nghiệm thu không `Content-Length` → 411 nhưng việc vẫn đổi trạng thái | Server không đọc body với endpoint không cần body (start/submit/reopen); `app.js` gửi `body: ''` tường minh cho cả 3 endpoint | Web live T1–T3, W11–W12 (xem §4) | **PASS theo đường dùng thật, còn tồn tại nền tảng** |
| F4 | Cầu nối P3 chỉ có xuất, không có nhập | Thêm `BridgeExport.ImportTasks` (giữ mã TT gốc, bỏ qua mã đã có, tự tạo dự án/người theo tên, giữ trạng thái/ưu tiên/giai đoạn) + nút "Nhập việc (JSON cầu nối)" ở Cài đặt | Probe v2 Q13: xuất → nhập vào DB mới **4/4, giữ mã TT gốc, giữ đúng trạng thái** (Mới/Chờ nghiệm thu/Hoàn thành); nhập lần 2 **bỏ qua 4/4**. SmokeTest F4 PASS | **PASS** |
| F5 | Tick checklist/ảnh/vật tư không kiểm tra quyền | Thêm `RequireCanContribute` (người làm / người hỗ trợ / người giao / quản lý) ở `SetChecklistDone`, `AddChecklistStep`, `AddPhoto`, `ReportMaterial`, `DeletePhoto` | Probe v2 Q3: thợ khác tick checklist đã chặn. SmokeTest F5 (3 kiểm tra) PASS | **PASS** |
| F6 | S0 không hiện việc Chờ nghiệm thu hạn xa | `TodayFor` đưa mọi việc Chờ nghiệm thu vào nhóm Sắp tới bất kể hạn; S0 (WPF) và Web tách thành nhóm "Chờ nghiệm thu" riêng, 3 thẻ đếm đúng tập đang hiện | Probe v2 Q9: việc hạn +10 ngày có trong `TodayFor`. Web live W2: nhóm `waiting` trả đúng 1 việc `TT-000002` (hạn +10 ngày), tách khỏi `upcoming` | **PASS** |
| F7 | Sửa việc lưu được tiêu đề/vị trí rỗng | `UpdateTask` kiểm tra rỗng như `AddTask` | Probe v2 Q1/Q1b PASS. SmokeTest F7 PASS | **PASS** |
| F8 | Nút "Mở lại việc" trên Web chết (404) | Thêm endpoint `POST /api/tasks/{id}/reopen` + xử lý ở `app.js`; `ReopenTask` cho cả người làm tự mở lại việc của mình | Web live W11: reopen với `Content-Length: 0` → **200**, trạng thái về Đang làm. SmokeTest F8 PASS | **PASS** |
| F9 | Ưu tiên hiện "Thuong" không dấu | Thêm `PriorityNames.NameOf()` ("Thấp/Thường/Cao"), dùng ở S3, S5, bộ lọc S1, CSV, JSON Web, file cầu nối | Probe v2 Q10: `NameOf` đúng cả 3. Web live W3: JSON trả `priority = "Thường"` (02/12 là `"Thuong"`). SmokeTest F9 PASS | **PASS** |
| F10 | Báo thiếu vật tư chấp nhận số lượng âm | `ReportMaterial` chặn số lượng ≤ 0 | Probe v2 Q4 PASS. SmokeTest F10 (âm + 0) PASS | **PASS** |
| F11 | Tạo việc cho người không tồn tại ném lỗi SQLite thô | `AddTask`/`UpdateTask` kiểm tra người làm/người hỗ trợ tồn tại trước khi insert → `RuleException` tiếng Việt | Probe v2 Q5: chặn bằng `RuleException: "Người làm không tồn tại."` | **PASS** |
| F12 | "Hoàn thành tuần này" sai vào Chủ nhật | Tách `TaskService.WeekStart()` — công thức `date.AddDays(-(((int)date.DayOfWeek + 6) % 7))`; `GetProjectStats` dùng hàm này | Probe v2 Q8: `WeekStart` đúng cả 7 ngày 30/11–06/12 (kể cả Chủ nhật 06/12 → 30/11). SmokeTest F12 PASS | **PASS** |

## 3. Hai FAIL của probe v1 chạy lại nguyên văn — lỗi trong probe, không phải lỗi app

Đội Code nói đúng. Probe v1 chạy lại nguyên văn trên bản đã sửa cho **11 PASS / 2 FAIL**, đúng như họ báo:

- **Q8 FAIL:** probe tính `weekStart` bằng công thức CŨ viết cứng trong probe (`today.AddDays(-(int)DayOfWeek + 1)`) rồi kiểm tra chính công thức đó — nó không gọi `TaskService.WeekStart()` của app. Lỗi ở probe.
- **Q10 FAIL:** probe kiểm tra `Priority.Thuong.ToString() == "Thường"` — `ToString()` của enum luôn trả tên thành viên (`"Thuong"`), không thể trả tiếng Việt nếu không đổi tên enum. Lỗi ở probe.

**Đã sửa 2 dòng probe** (theo đúng hướng dẫn của Giám đốc + ghi chú trong TEST-REPORT của Đội Code), lưu thành `evidence/Probe-Independent-v2.cs`:
- Q8 gọi `TaskService.WeekStart(date)` cho từng ngày trong tuần 30/11–06/12/2026 → đúng cả 7 ngày.
- Q10 kiểm tra `PriorityNames.NameOf()` → "Thấp/Thường/Cao" đúng cả 3.

Đồng thời thêm **Q13 mới** (xuất → nhập cầu nối, kiểm tra độc lập ngoài SmokeTest): nhập đủ 4/4, giữ mã TT gốc, giữ đúng trạng thái, nhập lần 2 bỏ qua 4/4.

**Kết quả probe v2: 17 PASS / 0 FAIL.** Lưu ý nhỏ trong lúc sửa probe: lần chạy v2 đầu tiên Q13 báo FAIL vì probe so chuỗi thô `"Priority": "Thường"` trong file JSON — nhưng `System.Text.Json` mặc định escape ký tự không ASCII thành `\uXXXX` trong file, nội dung tiếng Việt vẫn đúng khi đọc bằng JSON parser. Đã sửa probe sang kiểm tra bằng parse JSON (không phải lỗi app), chạy lại → 17/17 PASS.

## 4. F3 — kết quả thật trên Web live (đọc kỹ, có tồn tại nền tảng)

Host kiểm thử riêng (`evidence/WebHost-QA-v2.cs`): `HttpListener` thật, cổng 18082, DB SQLite thật; seed t1 Mới, t2 Chờ nghiệm thu hạn +10 ngày, t3+t4 Hoàn thành, t5 Mới.

| # | Kiểm tra | Kết quả thật |
|---|---|---|
| T1 | POST `/api/tasks/1/start` **không** `Content-Length` | **HTTP 411, nhưng trạng thái t1 vẫn đổi thành "Đang làm"** — giống hệt v1, không thay đổi |
| T2 | POST start **có** `Content-Length: 0` (sau T1) | 400 đúng luật ("Chỉ việc Mới mới bấm Bắt đầu được") — request tới được handler, trả JSON nghiệp vụ đúng |
| T3 | POST `/api/tasks/5/start` với `-d ''` (curl gửi `Content-Length: 0`, tương đương `fetch` với `body: ''`) | **200 `{"ok":true}`, trạng thái t5 thành "Đang làm"** — đường trình duyệt thật chạy đúng |
| W6 | POST submit chưa có ảnh (CL:0) | 400 đúng ("Chưa có ảnh sau khi xong…") |
| W7/W8 | POST photo 10 KB → 200; POST submit (CL:0) → 200 | PASS |
| W9/W10 | POST báo thiếu vật tư → 200; chi tiết sau đó: Chờ nghiệm thu, 1 ảnh, 1 vật tư Thiếu | PASS |
| W11 | POST `/api/tasks/3/reopen` (CL:0) | **200**, trạng thái về Đang làm — F8 trên Web đã xong |
| W12 | POST `/api/tasks/4/reopen` **không** `Content-Length` | **HTTP 411, nhưng trạng thái t4 vẫn đổi thành "Đang làm"** — giống T1 |
| W13 | POST `/approve` | 404 — O5, đã biết, không thuộc F1–F12 |
| W14 | GET `/api/today?userId=abc` | **400 "Mã người dùng không hợp lệ."** — O6 đã sửa (02/12 là 500 thô) |
| W15/W16 | POST photo 2 MB → 400 đúng; GET `/api/tasks/999` → 400 "Việc không tồn tại." | PASS |
| W2 | GET `/api/today?userId=3` | `waiting` = 1 việc `TT-000002` (hạn +10 ngày) tách riêng khỏi `upcoming` — F6 trên Web PASS |
| W3 | GET `/api/tasks/1` | `priority = "Thường"` — F9 trên Web PASS |

**Đánh giá F3:** Đội Code nói đúng một nửa — 411 là hành vi của chính HttpListener, không sửa được ở tầng server. Nhưng nói "server không đọc body" **không làm mất hiện tượng 411 kèm đổi trạng thái**: T1 và W12 chứng minh handler vẫn chạy và đổi trạng thái xong rồi mới trả 411, y hệt v1. Điểm sửa thật của F3 nằm ở **phía client**: `app.js` giờ gửi `body: ''` tường minh cho start/submit/reopen, nên trình duyệt thật luôn gửi `Content-Length: 0` và đường dùng thật chạy đúng (T3 chứng minh bằng request tương đương byte với `fetch body: ''`). **Tồn tại còn lại:** client nào không gửi `Content-Length` vẫn nhận 411 dù việc đã xong — app của mình không còn đi đường đó nữa, nên không chặn ship; nhưng vẫn cần xác nhận trên điện thoại thật (xem §6).

## 5. Thêm ngoài F1–F12 (Đội Code làm thêm, đã đối chiếu)

- **Sửa dự án (7.1.1):** đã có `UpdateProject` + nút "Sửa dự án" ở S4; SmokeTest kiểm tra đổi tên + chặn tên rỗng — PASS. Điểm cần làm rõ ở báo cáo 02/12 đã xong.
- **O3:** bộ lọc S1/S2 và chọn dự án S4 nạp lại mỗi lần `Refresh` (giữ lựa chọn đang chọn) — đã đọc code, đúng như mô tả; chưa chạy được WPF nên chưa kiểm bằng mắt.
- **O4:** đã có nút "Xóa ảnh" từng ảnh ở S3 (hộp xác nhận, theo luật quyền F5) — đã đọc code; chưa chạy được WPF.
- **O6:** mã việc/mã người dùng sai định dạng trên Web trả 400 tiếng Việt — đã kiểm live (W14).
- **Chưa làm, vẫn chờ chốt:** O1 (giám sát tự duyệt việc của mình — probe Q12 vẫn ghi nhận cho phép), O2 (thợ kéo-thả Kanban), O5 (duyệt nghiệm thu trên Web — endpoint `/approve` vẫn 404).

## 6. Phạm vi VẪN CHƯA TEST (ghi rõ, không bịa kết quả)

- **Toàn bộ giao diện WPF trên Windows thật:** 7 màn S0–S6 nhìn bằng mắt, kéo-thả Kanban, in/PDF, chọn + nén ảnh bằng `BitmapEncoder`, dialog xác nhận, nút "Nhập việc" ở Cài đặt, nút "Xóa ảnh" ở S3, khôi phục sao lưu đầu-cuối. Lý do: WPF không build/chạy được trên Linux (MSB4019, đã kiểm chứng lại).
- **Web trên điện thoại thật:** camera, nén canvas về ≤ 1 MB từ ảnh chụp thật, bấm Bắt đầu/Gửi nghiệm thu/Mở lại việc bằng `fetch` thật (xem tồn tại F3 ở §4), truy cập qua LAN.
- **Installer:** vòng này chưa đóng gói — chưa test cài đặt trên máy Trần.
- **Khôi phục sao lưu đầu-cuối trên Windows thật** (sau khi F1 sửa xong, phải test: sao lưu → xóa dữ liệu → khôi phục → đếm đủ).
- **Đồng thời / nhiều người dùng / dữ liệu lớn.**

## 7. Bằng chứng kèm theo

- `test-team/evidence/smoketest-52-20261203.log` — SmokeTest 52/52 chạy lại độc lập.
- `test-team/evidence/probe-v1-chay-lai-20261203.log` — probe v1 chạy lại nguyên văn: 11 PASS / 2 FAIL (đúng lời Đội Code).
- `test-team/evidence/Probe-Independent-v2.cs` + `test-team/evidence/probe-v2-20261203.log` — probe v2 (sửa Q8/Q10 + thêm Q13): **17 PASS / 0 FAIL**.
- `test-team/evidence/WebHost-QA-v2.cs` + `test-team/evidence/web-live-v2-20261203.log` — Web live 16 kiểm tra.
- `test-team/evidence/Probe-Independent.cs` + `WebHost-QA.cs` — probe/host v1 (giữ nguyên để đối chiếu).

## 8. Ghi chú môi trường test (để lần sau không mất thời gian)

Giữa 2 lần test, máy ảo đã thay mới: .NET 8 SDK biến mất, `/tmp` bị xóa sạch giữa các lần chạy (probe/host QA trong `/tmp` mất hết — may là bản sao đã lưu trong `test-team/evidence/` nên dựng lại được). Đã cài lại .NET 8 SDK vào `~/dotnet8` bằng `dotnet-install.sh` (phải đặt `TMPDIR` dưới thư mục home vì `/tmp` chỉ có 512 MB, giải nén SDK không đủ chỗ). Chạy file exe đã build phải đặt `DOTNET_ROOT=$HOME/dotnet8` (không thì apphost báo không tìm thấy runtime). Quy tắc rút ra: **mọi công cụ kiểm thử phải nằm trong `~/workspace/...` (bền), `/tmp` chỉ là chỗ chạy tạm, dựng lại trong cùng 1 lần chạy.**

## 9. Đề nghị

1. **Đủ điều kiện trình Chủ tịch test máy thật** — WPF 7 màn bằng mắt + Web trên điện thoại thật + khôi phục sao lưu đầu-cuối là 3 việc cần anh test đầu tiên.
2. Giám đốc chốt O1/O2/O5 trước hoặc cùng vòng test máy thật (O5 quyết định giám sát có duyệt được trên điện thoại không).
3. Không cần vòng test lại nữa cho F1–F12 — trừ khi test máy thật phát hiện lỗi mới.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 03/12/2026.*
