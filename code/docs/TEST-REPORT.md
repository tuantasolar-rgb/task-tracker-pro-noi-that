# Báo cáo test — Task Tracker Pro Nội thất V1 (Đội Code)

Ngày: 02/12/2026. Người test: Đội Code (tự test nội bộ trước khi bàn giao Đội Kiểm thử độc lập).
Máy test: VM Linux, .NET SDK 8.0.134. **Chưa phải máy thật của Trần.**

## 1. Build

| Hạng mục | Kết quả |
|---|---|
| `TaskTrackerPro.Core` (net8.0, không WPF) | ✅ Build thành công, 0 warning, 0 error |
| `SmokeTest` (console end-to-end) | ✅ Chạy xong, **31/31 PASS**, exit 0 |
| Web API live test (`/tmp/webtest`, không lưu trong repo) | ✅ **9/9 PASS** (xem mục 3) |
| 9 file XAML | ✅ Parse XML hợp lệ hết |
| `wwwroot/app.js` | ✅ `node --check` hợp lệ |
| `TaskTrackerPro.Wpf` (net8.0-windows, WPF) | ⛔ **Không build được trên Linux** — thiếu `Microsoft.NET.Sdk.WindowsDesktop.targets` (lỗi MSB4019). Đây là giới hạn nền tảng, không phải lỗi code. WPF chỉ build/chạy trên Windows — chờ Đội Kiểm thử độc lập + máy thật. |

## 2. Smoke test lõi — 31 check (tests/SmokeTest/Program.cs)

- Mã việc `TT-000001/2/3` tăng tuần tự; mã dự án `DA-000001`.
- Checklist 2/4 = 50% (tự tính, không nhập tay).
- Quyền: thợ bắt đầu được việc của mình; thợ khác bắt đầu việc không phải của mình → chặn.
- Cổng ảnh: gửi nghiệm thu chưa có ảnh Sau → chặn; việc ẩn có ảnh Sau nhưng thiếu ảnh Trước → chặn;
  đủ Trước + Sau → gửi được. Ảnh 2 MB vượt 1 MB → chặn. Ảnh lưu file ngoài DB (file tồn tại).
- Nghiệm thu: thợ không được duyệt → chặn; giám sát duyệt → Hoàn thành, giữ lịch sử;
  mở lại Hoàn thành → Đang làm; trả lại sửa không lý do → chặn; trả lại có lý do → về Đang làm.
- Vật tư: báo thiếu gắn cờ. Nhắc việc: quá hạn / hôm nay đúng. Tìm theo tiêu đề, phân trang 2/trang tổng 3.
- Hủy giữ lịch sử (không xóa). Sao lưu tạo file DB, hết cờ quá hạn sau sao lưu. Xuất CSV đủ 3 việc.
- Cầu nối P3: Chờ nghiệm thu map `InProgress` + cờ `ChoNghiemThu: true`; map ERP Mới=Todo, Hoàn thành=Done.
- Tổng quan dự án: 3 việc, 0 hoàn thành, 0%.

2 check FAIL ở lần chạy đầu đều là **lỗi kỳ vọng trong test, không phải lỗi code**:
(1) "việc hôm nay của An" — test quên việc ẩn hạn hôm nay cũng tính vào nhóm Hôm nay;
(2) chuỗi kiểm bridge JSON sai chữ hoa/thường (`erpStatus` thay vì `ErpStatus`).
Đã sửa test, chạy lại: **31/31 PASS**.

## 3. Web API live test — 9 check

Khởi động `WebApi` thật trên `localhost:18080` với DB SQLite thật:
GET `/` → index.html; GET `/api/today` → đúng 1 việc hôm nay; POST start → 200;
GET chi tiết → trạng thái Đang làm, checklist 3 bước; POST submit chưa có ảnh → 400;
POST photo (base64 10 KB) → 200; POST submit sau khi có ảnh → 200; POST báo thiếu vật tư → 200.

## 4. Sửa trong lúc test

- `TaskStatus` (enum của app) trùng tên `System.Threading.Tasks.TaskStatus` khi `ImplicitUsings`
  bật → đổi tên enum thành `WorkTaskStatus` toàn repo (Models, TaskService, BridgeExport,
  WebApi, WPF, SmokeTest). `TaskStatusNames` giữ nguyên tên.
- Bản nháp XAML của Gemini **không dùng nguyên văn** (chứa số liệu giả "05/12/03") —
  XAML trong repo do đội Code viết lại, mọi số đọc từ DB.

## 5. Chưa test được — chuyển Đội Kiểm thử độc lập

1. Giao diện WPF trên Windows thật (7 màn S0–S6, kéo-thả Kanban, in/PDF, chọn + nén ảnh bằng BitmapEncoder).
2. Web trên điện thoại thật (camera, nén canvas, mạng LAN).
3. Cài đặt trên máy Trần (installer chưa đóng gói ở vòng này — chỉ code + test lõi).
4. Ảnh nén thật về ≤ 1 MB từ ảnh chụp thật (trên VM chỉ kiểm tra luật chặn theo kích thước file).

---

# VÒNG SỬA 02/12/2026 (chiều) — theo báo cáo kiểm thử độc lập

## Kết quả vòng sửa (tự test lại trên VM Linux, .NET 8.0.134)

| Kiểm chứng | Kết quả |
|---|---|
| `TaskTrackerPro.Core` build | ✅ 0 warning, 0 error |
| SmokeTest (mở rộng, giờ 52 check) | ✅ **52/52 PASS** |
| Probe độc lập của Đội Kiểm thử (chạy lại nguyên văn từ `test-team/evidence/Probe-Independent.cs`, copy ra /tmp) | **11 PASS, 2 FAIL** — cả 2 FAIL đều là lỗi trong chính probe, không phải lỗi app (xem dưới) |
| Web API live (HttpClient mô phỏng trình duyệt, 15 check) | ✅ **15/15 PASS** |
| Web API live bằng curl (host QA `WebHost-QA.cs`) | T1 không `Content-Length` vẫn 411 — là hành vi của HttpListener, xem F3 dưới |
| XAML 9 file + `app.js` | ✅ Parse OK 9/9, JS OK |
| `TaskTrackerPro.Wpf` trên Linux | ⛔ Vẫn MSB4019 (giới hạn nền tảng, không phải lỗi code) |

## Đã sửa F1–F12

- **F1 (sao lưu rỗng do WAL):** `BackupNow()` checkpoint WAL (`PRAGMA wal_checkpoint(TRUNCATE)`) trước khi copy, rồi **mở file sao lưu đọc lại** và so số việc/số người dùng với DB đang chạy — thiếu dữ liệu thì xóa file lỗi và ném lỗi tiếng Việt. Khôi phục ở S6 cũng checkpoint trước khi đóng DB rồi xóa file `-wal`/`-shm` cũ trước khi copy đè. SmokeTest giờ kiểm tra nội dung file sao lưu (đủ 3 việc), probe Q6 đọc được 2/2 việc.
- **F2 (trùng tên ảnh cùng giây):** tên file ảnh giờ có mili-giây + 8 ký tự GUID (`20261202-135654-064-Sau-be022f27.jpg`) — duy nhất tuyệt đối; trùng vẫn còn thì lỗi `RuleException` tiếng Việt thay vì `IOException` thô. Probe Q7 PASS.
- **F3 (POST không `Content-Length` → 411 nhưng việc vẫn đổi trạng thái):** server không đọc body với endpoint không cần body (start/submit/reopen) và `app.js` gửi `body: ''` tường minh để request luôn có `Content-Length: 0`. **Đã kiểm chứng bằng thí nghiệm tối thiểu:** một HttpListener không chạm vào `InputStream` vẫn trả 411 cho POST không `Content-Length` — đây là hành vi của chính HttpListener, không phải lỗi app, và không sửa được ở tầng server mà không thay toàn bộ lớp HTTP. Trình duyệt thật (fetch POST) luôn gửi `Content-Length: 0` — đã kiểm chứng qua HttpClient: POST start/submit/reopen đều 200, không 411. **Cần Đội Kiểm thử xác nhận lại trên trình duyệt điện thoại thật** (curl không có `Content-Length` không đại diện cho trình duyệt).
- **F4 (cầu nối chỉ xuất):** đã làm đủ **nhập** — `BridgeExport.ImportTasks` (đọc file `tasktracker-bridge-v1`, giữ nguyên mã TT-... gốc, bỏ qua mã đã có, tự tạo dự án/người chưa có theo tên, giữ đúng trạng thái/trình độ ưu tiên/giai đoạn; ảnh chỉ nhập đường dẫn). S6 có nút "Nhập việc (JSON cầu nối)". SmokeTest kiểm tra vòng xuất → nhập vào DB mới: nhập đủ 4/4, nhập lần 2 bỏ qua 4/4. Lưu ý đã phát hiện và sửa trong lúc test: import đọc sai tên trường (camelCase thay vì PascalCase như file xuất) và mã việc nhập không giữ mã gốc nên kiểm tra trùng sai — cả hai đã sửa, test lại PASS.
- **F5 (quyền checklist/ảnh/vật tư):** thêm `RequireCanContribute` — chỉ người làm / người hỗ trợ / người giao / quản lý mới được tick checklist, thêm bước, thêm ảnh, báo vật tư, xóa ảnh. Probe Q3 PASS.
- **F6 (S0 thiếu nhóm chờ nghiệm thu hạn xa):** `TodayFor` vẫn trả 3 nhóm (để probe cũ chạy được nguyên văn) nhưng việc Chờ nghiệm thu được đưa vào nhóm Sắp tới **bất kể hạn**; S0 (WPF) và Web tách chúng ra thành nhóm "Chờ nghiệm thu" riêng, 3 thẻ đếm đúng tập đang hiện. Probe Q9 PASS (việc hạn +10 ngày có trong TodayFor).
- **F7:** `UpdateTask` kiểm tra tiêu đề/vị trí rỗng như `AddTask`. Probe Q1/Q1b PASS.
- **F8:** thêm endpoint `POST /api/tasks/{id}/reopen` + xử lý ở `app.js`; `ReopenTask` cho phép cả người làm tự mở lại việc của mình (trước đây chỉ người giao/quản lý — nút Web hiện ra mà bấm thì bị chặn).
- **F9:** thêm `PriorityNames.NameOf()` ("Thấp/Thường/Cao") và dùng ở mọi chỗ hiển thị: S3, S5, bộ lọc S1, CSV, JSON Web.
- **F10:** `ReportMaterial` chặn số lượng ≤ 0. Probe Q4 PASS.
- **F11:** `AddTask`/`UpdateTask` kiểm tra người làm/người hỗ trợ tồn tại trước khi insert → `RuleException` tiếng Việt, không còn lỗi FK thô. Probe Q5 PASS.
- **F12:** tách `TaskService.WeekStart()` — công thức `today.AddDays(-(((int)today.DayOfWeek + 6) % 7))` đúng cả 7 ngày; `GetProjectStats` dùng hàm này.

## 2 FAIL còn lại của probe — lỗi trong chính probe, không phải lỗi app

- **Q8:** probe tính `weekStart` bằng công thức CŨ viết cứng trong probe (`today.AddDays(-(int)DayOfWeek + 1)`) rồi kiểm tra chính công thức đó — nó không gọi `TaskService.WeekStart()` của app. Công thức mới của app đã được SmokeTest kiểm tra đủ 7 ngày trong tuần 30/11–06/12 (PASS, mục F12). Đội Kiểm thử cần sửa Q8 để gọi `TaskService.WeekStart(date)` thay vì tính tay công thức cũ.
- **Q10:** probe kiểm tra `Priority.Thuong.ToString() == "Thường"` — `ToString()` của enum luôn trả về tên thành viên ("Thuong"), không thể trả tiếng Việt nếu không đổi tên enum. Yêu cầu đúng là **nơi hiển thị** phải tiếng Việt — đã làm qua `PriorityNames.NameOf()` ở mọi chỗ (S3, S5, S1, CSV, JSON Web; SmokeTest F9 + Web test F9 đều PASS). Đội Kiểm thử cần sửa Q10 để kiểm tra `PriorityNames.NameOf(Priority.Thuong)`.

## Thêm ngoài F1–F12 (ghi rõ để Đội Kiểm thử biết)

- **Sửa dự án (7.1.1):** thêm `UpdateProject` + nút "Sửa dự án" ở S4 dùng chung dialog tạo dự án (đã có sẵn tên/khách/địa chỉ/người phụ trách).
- **O3:** bộ lọc S1/S2 và chọn dự án S4 nạp lại mỗi lần Refresh (giữ lựa chọn đang chọn, có cờ chống vòng lặp SelectionChanged).
- **O4:** thêm nút "Xóa ảnh" từng ảnh ở S3 (hộp xác nhận, theo luật quyền F5).
- **O6:** mã việc/mã người dùng sai định dạng trên Web giờ trả 400 tiếng Việt ("Mã việc không hợp lệ." / "Mã người dùng không hợp lệ."), không 500 thô.
- **Chưa làm (cần Giám đốc/Chủ tịch chốt):** O1 (giám sát tự duyệt việc của mình), O2 (thợ kéo-thả Kanban), O5 (duyệt nghiệm thu trên Web — endpoint `/approve` vẫn 404).
