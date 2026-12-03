# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Task Tracker Pro Nội thất V1

> **Kết luận: CHƯA ĐẠT — KHÔNG SHIP.**
> **Ngày test:** 02/12/2026 (buổi chiều, giờ VN). **Người test:** Phòng Kiểm thử độc lập (đội Gemini AI — team `qa`).
> **Bản được test:** Đội Code bàn giao 02/12/2026 09:24, code tại `~/workspace/task-tracker-pro-noi-that/code/` (WPF + SQLite + Web thợ, ~3.570 dòng).
> **Căn cứ:** `KE-HOACH.md` mục 7.1 (10 tính năng V1) + mục 11 (6 điểm đã chốt) và `THIET-KE-UI.md` (7 màn S0–S6, đã duyệt 02/12/2026 09:16).
> **Bàn giao qua:** Giám đốc Muse → Chủ tịch Trần. Đội kiểm thử **không sửa code**, chỉ báo lỗi kèm bằng chứng để Đội Code sửa.

## 1. Tóm tắt

| Hạng mục | Kết quả độc lập |
|---|---|
| SmokeTest của Đội Code, chạy lại từ đầu | **31/31 PASS** (tái hiện đúng, xem §2) |
| Web API live, host thật + curl độc lập | 11/15 PASS, 4 FAIL (xem §3) |
| Probe độc lập (12 kiểm tra mới, ngoài SmokeTest) | **3 PASS, 10 FAIL** (xem §4) |
| XAML 9 file + `app.js` | Parse OK 9/9, JS OK |
| Build `TaskTrackerPro.Core` trên Linux (.NET 8.0.134) | 0 warning, 0 error |
| Build `TaskTrackerPro.Wpf` trên Linux | **Không build được — MSB4019** (thiếu WindowsDesktop SDK; giới hạn nền tảng, không phải lỗi code — đã kiểm chứng lại) |
| Phạm vi KHÔNG làm ở V1 (`ChangeNote`, Gantt, chat, email/push, AI, "Đã đồng bộ") | **Không phát hiện vi phạm** (grep toàn repo, xem §5) |
| **Kết luận** | **CHƯA ĐẠT — 4 lỗi chặn ship (F1–F4) + 8 lỗi khác. Không đóng gói, không gửi Chủ tịch test máy thật cho tới khi F1–F4 sửa xong và test lại qua.** |

Lý do chặn ship ngắn gọn: **sao lưu ra file rỗng dữ liệu (F1)** — tính năng an toàn dữ liệu 7.1.9 mất tác dụng; **chụp 2 ảnh liên tiếp cùng loại làm app lỗi (F2)**; **Web bấm Bắt đầu/Gửi nghiệm thu có thể nhận lỗi 411 dù việc đã đổi trạng thái (F3)** — chưa kiểm chứng được trên trình duyệt điện thoại thật; **cầu nối P3 chỉ có xuất, không có nhập (F4)** dù giao diện ghi "xuất / nhập".

Đối chiếu chéo bằng Gemini (`gemini.py generate --team qa`, model `gemini-3-flash-preview`, ngày 02/12): Gemini đồng ý kết luận FAIL và xếp F1, F2, F4, F3 vào nhóm chặn ship. Lưu ý: Gemini có liệt kê 6 mục "chưa kiểm thử" (cổng ảnh, giới hạn 1 MB, % checklist, lịch sử nghiệm thu, phân trang, nút 48px) — **các mục này thực ra đã được kiểm chứng** trong SmokeTest chạy lại 31/31 (§2) và đối chiếu XAML (§5); đó là thiếu sót trong câu trả lời của Gemini, không phải lỗ hổng của đợt test này.

## 2. Đã kiểm chứng đúng — SmokeTest chạy lại độc lập

Lệnh chạy lại từ đầu trên máy này (không dùng kết quả của Đội Code):

```bash
dotnet build src/TaskTrackerPro.Core/TaskTrackerPro.Core.csproj -c Release   # 0 warning, 0 error
dotnet build tests/SmokeTest/SmokeTest.csproj -c Release                     # 0 error
dotnet run --project tests/SmokeTest -c Release --no-build
```

Kết quả: **31/31 PASS, "SMOKE TEST: TẤT CẢ PASS"**, exit 0 — khớp đúng báo cáo tự test của Đội Code. Các điểm đã qua gồm: mã `TT-000001/2/3` + `DA-000001` tăng tuần tự; checklist 2/4 = 50% tự tính; thợ chỉ bắt đầu được việc của mình; cổng ảnh (chưa có ảnh Sau thì chặn; việc ẩn thiếu ảnh Trước thì chặn; đủ Trước + Sau thì gửi được; ảnh 2 MB vượt 1 MB thì chặn; ảnh lưu file ngoài DB, file tồn tại); nghiệm thu (thợ không được duyệt; giám sát duyệt → Hoàn thành, giữ lịch sử; mở lại Hoàn thành → Đang làm; trả lại sửa không lý do thì chặn, có lý do thì về Đang làm); báo thiếu vật tư gắn cờ; nhắc quá hạn/hôm nay; tìm theo tiêu đề; phân trang 2/trang tổng 3; hủy giữ lịch sử; sao lưu "tạo file DB"; xuất CSV đủ 3 việc; cầu nối map Chờ nghiệm thu → `InProgress` + cờ; tổng quan dự án 3 việc 0%.

Lưu ý: SmokeTest chỉ kiểm tra **file sao lưu có tồn tại**, không kiểm tra **nội dung file sao lưu có đủ dữ liệu không** — đó chính là chỗ F1 lọt qua.

## 3. Web API live — host thật + curl độc lập

Host kiểm thử riêng (`test-team/evidence/WebHost-QA.cs`): `HttpListener` thật trên localhost, DB SQLite thật, seed 1 dự án + 1 việc `TT-000001` (Thợ An). Toàn văn log: `test-team/evidence/web-live-20261202.log`.

| # | Kiểm tra | Kết quả |
|---|---|---|
| W1 | GET `/` | 200 PASS |
| W2 | GET `/api/today?userId=3` | PASS (today = 1) |
| W3 | GET `/api/tasks/1` | PASS (`TT-000001`, Mới; lưu ý `priority = "Thuong"` — xem F9) |
| W6 | POST photo base64 10 KB | 200 PASS |
| W7 | POST submit (có `Content-Length: 0`) | 200 PASS |
| W8 | POST báo thiếu vật tư | 200 PASS |
| W9 | GET chi tiết sau submit | PASS (Chờ nghiệm thu, 1 ảnh, 1 vật tư Thiếu) |
| W13 | POST photo 2 MB | 400 PASS (chặn đúng, "1953 KB vượt giới hạn 1024 KB") |
| W14 | GET `/api/tasks/999` | 400 PASS ("Việc không tồn tại") |
| T1/T2 | POST start **không** `Content-Length` → **411 nhưng trạng thái đã đổi thành Đang làm**; POST start **có** `Content-Length: 0` → trả đúng lỗi nghiệp vụ 400 | **FAIL — F3** |
| W10 | POST `/reopen` (nút "Mở lại việc" trên Web) | **404 — FAIL, F8** |
| W11 | POST `/approve` | **404** (không có endpoint — xem O5) |
| W12 | GET `/api/today?userId=abc` | **500, lỗi thô tiếng Anh — xem O6** |

## 4. Probe độc lập — 12 kiểm tra mới ngoài SmokeTest

Probe riêng của Đội Kiểm thử (`test-team/evidence/Probe-Independent.cs`, chỉ dùng API public của Core, DB tạm riêng). Toàn văn log: `test-team/evidence/probe-doc-lap-20261202.log`. Chạy 2 lần, kết quả giống hệt nhau: **3 PASS, 10 FAIL**.

| # | Kiểm tra | Kết quả |
|---|---|---|
| Q1/Q1b | Sửa việc với tiêu đề / vị trí rỗng (S5 ghi "bắt buộc") | **FAIL — F7** (lưu được tiêu đề `''`, vị trí `''`) |
| Q2 | Thợ (người nhận) sửa việc của mình | PASS (đã chặn) |
| Q3 | Thợ khác tick checklist việc không phải của mình | **FAIL — F5** (tick qua được, % = 50%) |
| Q4 | Báo thiếu vật tư số lượng âm | **FAIL — F10** (đã lưu −2) |
| Q5 | Tạo việc cho người không tồn tại (id 99999) | **FAIL — F11** (ném `SqliteException: FOREIGN KEY constraint failed`, không phải `RuleException`) |
| Q6 | Mở file sao lưu đọc lại số việc | **FAIL — F1** (đọc được **0/2** việc; kiểm chứng lại bằng `sqlite3` CLI: `Tasks = 0, Users = 1` — chỉ còn tài khoản seed) |
| Q7 | Lưu 2 ảnh Sau liên tiếp (cùng giây) | **FAIL — F2** (`IOException: The file '.../20261202-134306-Sau.jpg' already exists`) |
| Q8 | Công thức "tuần này" cho cả 7 ngày | **FAIL — F12** (Chủ nhật 06/12/2026 → weekStart = 07/12/2026, sai) |
| Q9 | Việc Chờ nghiệm thu hạn +10 ngày có hiện ở S0? | **FAIL — F6** (TodayFor trả 1 việc, WaitingApproval trả 2 việc, việc hạn xa KHÔNG có trong TodayFor) |
| Q10 | Ưu tiên hiển thị tiếng Việt | **FAIL — F9** (`Priority.Thuong.ToString() = 'Thuong'`) |
| Q11 | Thợ (người nhận) hủy việc của mình | PASS (đã chặn) |
| Q12 | Giám sát tự duyệt việc do chính mình làm | Ghi nhận — cho phép; chưa có quy định cấm (xem O1) |

## 5. Đối chiếu thiết kế + phạm vi KHÔNG làm (đọc code, chưa chạy GUI)

- **7 màn S0–S6 đều có mặt:** `TodayView`, `TaskListView`, `KanbanView`, `TaskDetailView`, `ProjectOverviewView`, `TaskEditView`, `SettingsView` + `MainWindow` (thanh trên 56px, sidebar 200px, 5 mục). XAML parse OK 9/9. Bảng màu đúng thiết kế (`#0F1117`, `#1E222D`, `#7C3AED`, `#06B6D4`, `#EF4444`, `#F59E0B`, `#22C55E`); nút chính cao 48px, chữ 16px đậm; trạng thái lưu ghi "Đã lưu trên máy", không ghi "Đã đồng bộ".
- **Kanban đúng cột = giai đoạn thi công (8 giai đoạn), trạng thái là chip trên thẻ** — không mắc lỗi Gemini từng mắc.
- **Không có `ChangeNote` / "Ghi chú thay đổi"** trong Models, DB, WPF, Web — đúng quyết định V2. Không có Gantt, chat, email/push, AI, sửa kho, import Excel.
- **Cầu nối P3:** map trạng thái đúng (Mới=Todo, Đang làm=InProgress, Chờ nghiệm thu=InProgress + cờ `ChoNghiemThu`, Hoàn thành=Done, Hủy=Cancelled); S6 ghi rõ "Chưa nối — dùng độc lập".
- **Ảnh:** lưu file ngoài DB (`Photos/TT-000001/`), DB chỉ lưu đường dẫn + metadata; ngày giờ lấy từ máy, không cho sửa tay; cảnh báo chặn gửi nghiệm thu hiện ngay dưới nhóm ảnh ở S3 và Web.
- **Nhắc sao lưu 7 ngày, giới hạn ảnh 1 MB** — đúng số đã chốt 02/12.

## 6. Lỗi phải sửa (Đội Code sửa, Đội Kiểm thử test lại)

### F1 — CHẶN SHIP: Sao lưu ra file rỗng dữ liệu (WAL) — 7.1.9
- **Bằng chứng:** Probe Q6: sau khi tạo 2 việc, `BackupNow()` tạo file `.db`, mở file đó ra đọc được **0/2 việc**; `sqlite3` CLI kiểm chứng độc lập: `Tasks = 0, Users = 1` (chỉ còn tài khoản seed lúc mở DB lần đầu). File `-wal` tồn tại sau khi ghi — dữ liệu mới nằm trong WAL, không nằm trong file `.db` đã copy.
- **Tái hiện:** xem `Probe-Independent.cs` Q6, chạy lại là ra ngay.
- **Vị trí:** `TaskService.cs:636 BackupNow()` — `File.Copy(AppPaths.DbPath, dest)` trong khi `AppDb.cs` đặt `PRAGMA journal_mode = WAL`. Khôi phục ở `SettingsView.xaml.cs` có cùng nguy cơ (copy đè file `.db` trong khi file `-wal` cũ còn đó).
- **Yêu cầu sửa:** checkpoint WAL (`PRAGMA wal_checkpoint(TRUNCATE)`) trước khi copy, hoặc copy cả `.db-wal` + `.db-shm`, hoặc đổi sang journal DELETE cho file sao lưu; và **test lại bằng cách mở file sao lưu ra đếm đủ dữ liệu** (không chỉ kiểm tra file tồn tại). Khôi phục phải xóa/xử lý `-wal` cũ trước khi copy đè.

### F2 — CHẶN SHIP: Trùng tên file khi chụp 2 ảnh cùng loại trong cùng 1 giây — 7.1.4
- **Bằng chứng:** Probe Q7: `IOException: The file '.../Photos/TT-000001/20261202-134306-Sau.jpg' already exists.` Thợ chụp liên tiếp 2 ảnh Sau trong cùng 1 giây là thao tác bình thường.
- **Vị trí:** `PhotoService.cs:23 Store()` — tên file `yyyyMMdd-HHmmss-{kind}{ext}`, độ phân giải chỉ tới giây, `File.Copy(..., overwrite: false)`.
- **Yêu cầu sửa:** thêm phần phân biệt duy nhất vào tên file (VD mili-giây / GUID / số thứ tự) và trả lỗi `RuleException` tiếng Việt thay vì `IOException` thô khi vẫn trùng.

### F3 — CHẶN SHIP: POST Bắt đầu / Gửi nghiệm thu không `Content-Length` → 411 nhưng việc vẫn đổi trạng thái — Web thợ
- **Bằng chứng:** T1: `curl -X POST /api/tasks/1/start` (không body, không `Content-Length`) → `HTTP 411 Length Required`, **nhưng** GET sau đó cho thấy trạng thái đã thành **Đang làm**. Lặp lại ở lần chạy đầu: POST submit cũng 411 nhưng việc vẫn thành Chờ nghiệm thu. T2: cùng lệnh có thêm `Content-Length: 0` → trả đúng JSON nghiệp vụ (400 "Chỉ việc Mới mới bấm Bắt đầu được" vì việc đã bắt đầu rồi).
- **Vị trí:** `WebApi.cs:113` — `ReadBody` được gọi với **mọi** POST, kể cả các endpoint không cần body (`start`, `submit`); `app.js` gọi `fetch(..., {method: 'POST'})` không body cho đúng 2 endpoint này.
- **Chưa xác minh được trên máy này:** trình duyệt điện thoại thật gửi `fetch` POST không body có kèm `Content-Length: 0` hay không (VM không có trình duyệt để thử). Nếu có thì Web chạy đúng; nếu không thì thợ bấm nút sẽ thấy báo lỗi dù việc đã xong — và bấm lại sẽ nhận lỗi nghiệp vụ khó hiểu.
- **Yêu cầu sửa:** sửa phía server (không đọc body với endpoint không cần body, hoặc chấp nhận POST không `Content-Length`), đồng thời cho `app.js` gửi body rỗng/`Content-Length` tường minh; sau đó **test lại trên điện thoại thật** trước khi coi là xong.

### F4 — CHẶN SHIP (mức cao): Cầu nối P3 chỉ có xuất, không có nhập
- **Bằng chứng:** `BridgeExport.cs` chỉ có `ExportTasks`, không có hàm import nào; `SettingsView.xaml.cs` chỉ có nút "Xuất việc (JSON cầu nối)", không có nút nhập; trong khi dòng chữ ngay trên đó ghi "V1 chỉ xuất / nhập việc theo định dạng chung" và comment ở `BridgeExport.cs` cũng ghi "xuất / nhập".
- **Yêu cầu sửa:** hoặc làm đủ nhập JSON cầu nối (đúng thiết kế THIET-KE-UI §8/S6: "nút xuất/nhập"), hoặc sửa toàn bộ chữ + comment thành "chỉ xuất" và trình Giám đốc chốt lại phạm vi.

### F5 — Lỗi quyền: Tick checklist / thêm bước / thêm ảnh / báo vật tư không kiểm tra quyền — 7.1.10
- **Bằng chứng:** Probe Q3: Thợ Bình tick checklist của việc do Thợ An làm → qua được, % nhảy lên 50%. Đọc code: `SetChecklistDone` (`TaskService.cs:449`), `AddChecklistStep`, `AddPhoto`, `ReportMaterial`, `DeletePhoto` đều không kiểm tra người thao tác là ai; endpoint Web `/api/tasks/{id}/checklist` cũng không kiểm tra.
- **Yêu cầu sửa:** chỉ người làm / người giao / quản lý mới được tick/thêm checklist, thêm ảnh, báo vật tư cho việc đó; người khác thì chặn bằng `RuleException` tiếng Việt (như `StartTask` đã làm).

### F6 — S0: Việc Chờ nghiệm thu hạn xa không hiện trong danh sách, dù thẻ đếm vẫn đếm
- **Bằng chứng:** Probe Q9: việc Chờ nghiệm thu hạn +10 ngày không có trong `TodayFor` (chỉ trả việc hạn trong khoảng quá hạn → +3 ngày), trong khi `ListTasks(WaitingApproval)` đếm đủ 2 việc. Thẻ "Chờ nghiệm thu" ở S0 đếm toàn bộ việc chờ (mọi người), còn danh sách dưới chỉ hiện việc của người đăng nhập trong cửa sổ 3 ngày — bấm thẻ không lọc đúng nhóm như thiết kế S0 yêu cầu. Web cũng chỉ render `overdue + today + upcoming`, không render nhóm chờ.
- **Yêu cầu sửa:** danh sách S0 (WPF + Web) phải hiện đủ nhóm Chờ nghiệm thu khi bấm thẻ đó, hoặc thẻ đếm phải đếm đúng tập đang hiện.

### F7 — Sửa việc lưu được tiêu đề / vị trí rỗng dù form ghi "bắt buộc" — 7.1.2
- **Bằng chứng:** Probe Q1/Q1b: `UpdateTask` với tiêu đề `""` và vị trí `"   "` đều lưu qua được. `AddTask` có kiểm tra rỗng, `UpdateTask` (`TaskService.cs:206`) không kiểm tra.
- **Yêu cầu sửa:** thêm kiểm tra rỗng vào `UpdateTask` giống `AddTask`.

### F8 — Web: nút "Mở lại việc" hiện nhưng bấm không làm gì
- **Bằng chứng:** `app.js:86` render nút "Mở lại việc" khi `statusId === 3`, nhưng `bindDetail` chỉ xử lý `statusId 0` (start) và `1` (submit); `WebApi.cs` không có endpoint `/reopen`; curl POST `/reopen` → 404.
- **Yêu cầu sửa:** thêm endpoint reopen + xử lý ở `app.js`, hoặc ẩn nút này trên Web.

### F9 — Ưu tiên hiện "Thuong"/"Thap" không dấu, sai yêu cầu "toàn bộ tiếng Việt"
- **Bằng chứng:** Probe Q10: `Priority.Thuong.ToString() = 'Thuong'`. Xuất hiện ở: `TaskDetailView.xaml.cs:36` ("Ưu tiên: {t.Priority}"), `TaskEditView.xaml.cs:65` (dropdown ưu tiên), `TaskListView.xaml.cs:25` (bộ lọc ưu tiên), `TaskService.cs:668` (CSV xuất), `WebApi.cs:121` (JSON Web).
- **Yêu cầu sửa:** thêm `PriorityNames.NameOf()` tiếng Việt ("Thấp/Thường/Cao") và dùng ở mọi chỗ trên.

### F10 — Báo thiếu vật tư chấp nhận số lượng âm — 7.1.7
- **Bằng chứng:** Probe Q4: `ReportMaterial(..., -2, ...)` lưu được số lượng −2. `ReportMaterial` (`TaskService.cs:537`) không kiểm tra số lượng.
- **Yêu cầu sửa:** chặn số lượng ≤ 0 bằng `RuleException`.

### F11 — Tạo việc cho người không tồn tại ném lỗi SQLite thô
- **Bằng chứng:** Probe Q5: `SqliteException: SQLite Error 19: 'FOREIGN KEY constraint failed'` thay vì `RuleException` tiếng Việt. Người dùng cuối không hiểu được lỗi này.
- **Yêu cầu sửa:** kiểm tra `AssigneeId`/`SupporterId` tồn tại trong `AddTask` (và `UpdateTask`) trước khi insert.

### F12 — "Hoàn thành tuần này" tính sai vào Chủ nhật — S4
- **Bằng chứng:** Probe Q8: công thức `TaskService.cs:622` — `today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday)`. Tính tay đủ 7 ngày trong tuần 30/11–06/12/2026: thứ 2–thứ 7 đúng (weekStart = 30/11), **Chủ nhật 06/12 → weekStart = 07/12 (thứ 2 tuần sau)**, nên ngày Chủ nhật số "Hoàn thành tuần này" luôn sai.
- **Yêu cầu sửa:** tính đầu tuần đúng cho cả Chủ nhật (VD `today.AddDays(-(((int)today.DayOfWeek + 6) % 7))`).

## 7. Ghi nhận thêm (không tính FAIL, cần Giám đốc / Chủ tịch chốt)

- **O1 — Giám sát tự duyệt việc do chính mình làm:** Probe Q12 cho phép (chỉ kiểm tra role, không kiểm tra người duyệt có phải người làm không). Kế hoạch không cấm rõ. Cần chốt: có cấm tự duyệt việc của mình không?
- **O2 — Kéo-thả Kanban của thợ sẽ lỗi:** `KanbanView` cho kéo-thả đổi giai đoạn, nhưng `UpdateTask` yêu cầu người giao/quản lý — thợ kéo thẻ việc của mình sẽ nhận hộp thoại lỗi. Cần chốt: thợ có được đổi giai đoạn không, hay chỉ quản lý/giám sát?
- **O3 — Bộ lọc S1/S2 nạp 1 lần:** `TaskListView`/`KanbanView` chỉ nạp danh sách dự án/người vào bộ lọc khi danh sách còn trống — thêm dự án/người mới xong phải khởi động lại app thì bộ lọc mới thấy.
- **O4 — Không có chức năng xóa ảnh:** `DeletePhoto` có trong Core nhưng không màn nào gọi; thiết kế §5 có nhắc hộp xác nhận "Xóa ảnh" như thể có chức năng này. Không thuộc 10 mục 7.1 nên không tính FAIL.
- **O5 — Web không duyệt được:** không có endpoint approve/reject; giám sát trên điện thoại chỉ xem được lịch sử nghiệm thu, muốn duyệt phải dùng desktop. Cần chốt có thuộc V1 Web không (quyết định 02/12: "thợ trên điện thoại chỉ xem + cập nhật").
- **O6 — Lỗi 500 thô:** `GET /api/today?userId=abc` → 500 kèm thông điệp .NET tiếng Anh ("The input string 'abc' was not in a correct format"). Nên trả 400 tiếng Việt.
- **O7 — Web LAN cần làm tay:** app chỉ mở `http://localhost:8080/`; muốn điện thoại cùng LAN truy cập phải chạy quyền admin hoặc `netsh http add urlacl` (README đã ghi rõ). Chưa kiểm chứng được trên mạng thật.
- **O8 — Thumbnail:** `PhotoService` ghi `ThumbnailPath` trùng file gốc (không sinh thumbnail riêng); WPF hiển thị thu nhỏ bằng `DecodePixelWidth` nên vẫn đúng chức năng.

## 8. Đối chiếu 10 mục 7.1

| # | Tính năng 7.1 | Kết luận |
|---|---|---|
| 1 | Dự án: tạo/xem/sửa, gắn khách hàng, chia giai đoạn | PASS (SmokeTest + đọc code; sửa dự án chưa có UI riêng — tạo qua dialog ở S4, sửa chưa thấy UI — xem ghi chú dưới) |
| 2 | Việc: tạo/sửa, giao người, hạn, ưu tiên, vị trí; trạng thái + mở lại | **FAIL — F7** (sửa lưu được rỗng); F9 (ưu tiên không dấu) |
| 3 | Checklist, % tự tính | PASS về %; **FAIL — F5** (không kiểm tra quyền tick) |
| 4 | Ảnh Trước/Trong/Sau; bắt buộc khi hoàn thành, việc ẩn bắt buộc ảnh Trước | PASS về cổng chặn; **FAIL — F2** (trùng tên file cùng giây) |
| 5 | Nhắc việc trong app | PASS về logic nhắc (quá hạn/hôm nay/1–3 ngày, chờ nghiệm thu quá lâu, thiếu vật tư); **FAIL — F6** (S0 không hiện đủ nhóm chờ); **FAIL — F12** (tuần này sai Chủ nhật) |
| 6 | Nghiệm thu Duyệt/Trả lại + lý do, giữ lịch sử | PASS (SmokeTest); O1 cần chốt |
| 7 | Vật tư: xem + đề xuất/báo thiếu nhanh | PASS về gắn cờ; **FAIL — F10** (số lượng âm) |
| 8 | Lọc/tìm/phân trang | PASS (SmokeTest + đọc S1); O3 (bộ lọc nạp 1 lần) |
| 9 | Xuất danh sách (in/PDF) + sao lưu/khôi phục | **FAIL — F1** (sao lưu rỗng dữ liệu); xuất CSV PASS |
| 10 | Quyền tối thiểu | PASS một phần (Start/Hủy/Sửa có chặn đúng); **FAIL — F5** (checklist/ảnh/vật tư không chặn) |
| — | Cầu nối P3 (mục 11, ngoài 7.1) | **FAIL — F4** (thiếu nhập) |
| — | Thiết kế 7 màn S0–S6 | Đủ màn, đúng màu/nút 48px theo code; **CHƯA TEST bằng mắt trên Windows thật** |

Ghi chú mục 1: "sửa dự án" — code có `AddProject`/`GetProject`/`ListProjects`, S4 có dialog **tạo** dự án, nhưng không tìm thấy UI **sửa** dự án trong WPF. Kế hoạch 7.1.1 ghi "tạo/xem/sửa dự án" — Đội Code xác nhận lại xem sửa dự án có thuộc V1 hay để vòng sau; tạm ghi là điểm cần làm rõ, không tính FAIL riêng.

## 9. Phạm vi CHƯA TEST (không bịa kết quả)

- **Toàn bộ giao diện WPF trên Windows thật:** 7 màn S0–S6 nhìn bằng mắt, kéo-thả Kanban, in/PDF (PrintDialog), chọn + nén ảnh bằng `BitmapEncoder` (`ImageCompressor.cs` — chỉ chạy trên Windows), dialog xác nhận, empty state, chữ có bị cắt/che ở màn hẹp không. Lý do: WPF không build/chạy được trên Linux (MSB4019, đã kiểm chứng).
- **Web trên điện thoại thật:** camera, nén canvas về ≤ 1 MB từ ảnh chụp thật, bấm Bắt đầu/Gửi nghiệm thu bằng `fetch` (xem F3), truy cập qua LAN (xem O7).
- **Installer:** vòng này chưa đóng gói (Đội Code đã ghi rõ) — chưa test cài đặt trên máy Trần.
- **Khôi phục sao lưu end-to-end trên Windows thật** (sau khi F1 sửa xong phải test lại cả đường sao lưu → xóa dữ liệu → khôi phục → đếm đủ).
- **Nén ảnh thật về ≤ 1 MB** từ ảnh chụp thật (trên VM chỉ kiểm tra luật chặn theo kích thước file).
- **Đồng thời / nhiều người dùng / dữ liệu lớn** (phân trang đã test ở mức 3 việc; chưa test với hàng trăm việc).
- **Sửa dự án** (xem ghi chú §8 mục 1).

## 10. Bằng chứng kèm theo

- `test-team/evidence/probe-doc-lap-20261202.log` — log probe độc lập (chạy 2 lần, giống hệt nhau).
- `test-team/evidence/Probe-Independent.cs` — mã nguồn probe (chạy lại được: `dotnet run` trong thư mục chứa file, cần tham chiếu tới `TaskTrackerPro.Core.csproj`).
- `test-team/evidence/web-live-20261202.log` — log Web API live (host thật + curl).
- `test-team/evidence/WebHost-QA.cs` — mã nguồn host Web kiểm thử.
- Lệnh chạy lại SmokeTest: xem §2.

## 11. Đề nghị

1. **Đội Code sửa F1–F4 trước** (F1 là khẩn nhất — sao lưu rỗng là mất dữ liệu), rồi tới F5–F12.
2. **Test lại độc lập toàn bộ** sau khi sửa (chạy lại SmokeTest + probe + Web live), không chỉ test riêng chỗ sửa — đặc biệt test lại đường sao lưu → khôi phục và F3 trên điện thoại thật.
3. **Chủ tịch Trần chưa test máy thật vòng này** — WPF chưa qua test độc lập thì chưa đủ điều kiện đưa lên máy thật.
4. Giám đốc chốt các điểm O1, O2, O5 và ghi chú sửa dự án (§8 mục 1) trước vòng sửa, để khỏi sửa rồi lại đổi.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 02/12/2026.*
