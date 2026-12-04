# Task Tracker Pro Nội thất — V1

> **Trạng thái:** Đội Code bàn giao — đã test end-to-end phần lõi trên máy này.
> **Chưa ship:** phải qua Đội Kiểm thử độc lập, rồi Chủ tịch test máy thật mới ship.
> **Căn cứ:** `../KE-HOACH.md` (mục 7.1: 10 tính năng V1; mục 11: 6 điểm đã chốt)
> và `../THIET-KE-UI.md` (7 màn S0–S6, đã duyệt 02/12/2026 09:16).

## Quyết định đã chốt — code đúng theo đó, không tự đổi

- **P3:** độc lập trước, cầu nối sang module Giao việc của ERP cũ sau — V1 **chưa làm cầu nối đồng bộ**,
  chỉ xuất/nhập JSON cầu nối ở Cài đặt (`BridgeExport`: map mã TT với mã của ERP cũ, Chờ nghiệm thu → trạng thái đang làm + cờ; nhập giữ nguyên mã TT gốc, bỏ qua mã đã có).
- **Nền tảng A1 WPF + SQLite**, desktop offline-first, 1 máy 1 DB, không đồng bộ ở V1.
  Thợ dùng **Web trên điện thoại** (chỉ xem + cập nhật việc, không tạo việc mới).
- **Mã việc `TT-000001`** tăng tuần tự; trạng thái Mới → Đang làm → Chờ nghiệm thu → Hoàn thành / Hủy; mở lại được.
- **Ảnh:** lưu file ngoài DB (`%LocalAppData%\TaskTrackerPro\Photos\TT-000001\`), DB chỉ lưu đường dẫn + metadata.
  Nén ngay khi chụp về **≤ 1 MB/ảnh** (WPF: `ImageCompressor`; Web: canvas trong `app.js`).
  **Bắt buộc ảnh Sau** khi gửi nghiệm thu; **việc ẩn (giai đoạn thi công thô) bắt buộc thêm ảnh Trước**.
  Cảnh báo khi tổng ảnh/dự án vượt 500 MB (chỉnh được ở Cài đặt — số này chưa chốt cuối, chờ Trần chốt).
- **Nhắc sao lưu 7 ngày** (cờ vàng khi quá hạn).
- **"Ghi chú thay đổi" (ChangeNote) KHÔNG có ở V1** — để V2. Không có khối này trong Chi tiết việc, không có bảng này trong DB.
- **Mẫu việc theo loại công trình để V2.** Không Gantt, không kế toán/chấm công, không chat, không email/push, không AI.
- Màu: nền `#0F1117`, thẻ `#1E222D`, tím `#7C3AED` (chỉ nút chính), cyan `#06B6D4` (chỉ tiến độ).
  1 màn 1 nhiệm vụ, tối đa 1 nút chính/màn, nút cao 48px.

## Cấu trúc

```
TaskTrackerPro.sln
src/TaskTrackerPro.Core/     .NET 8, không WPF — build + test được trên Linux/Windows
  Models.cs                  enum + thực thể (Stage 8 giai đoạn, TaskStatus, PhotoKind, ...)
  AppDb.cs                   schema SQLite + cài đặt (MaxPhotoBytes, BackupWarnDays=7, ...)
  TaskService.cs             nghiệp vụ 10 mục 7.1: mã TT, trạng thái, checklist %, cổng ảnh,
                             nghiệm thu, vật tư, nhắc việc, lọc/tìm/phân trang, sao lưu, xuất CSV
  PhotoService.cs            lưu file ảnh ngoài DB + kiểm tra lại giới hạn
  BridgeExport.cs            xuất JSON cầu nối P3 (map TT→NV, trạng thái → Todo/InProgress/Done/Cancelled)
  WebApi.cs                  HttpListener phục vụ Web thợ (xem + cập nhật, không tạo việc)
src/TaskTrackerPro.Wpf/      .NET 8 Windows + WPF — CHỈ build/chạy trên Windows
  App.xaml(.cs)              theme + khởi động (mở DB, chạy Web cổng 8080)
  MainWindow.xaml(.cs)       thanh trên 56px + sidebar 5 mục + trạng thái "Đã lưu trên máy"
  Views/                     S0 Việc hôm nay · S1 Danh sách việc · S2 Bảng tiến độ (Kanban theo giai đoạn)
                             S3 Chi tiết việc · S4 Tổng quan dự án (in/PDF + CSV) · S5 Tạo/sửa việc
                             S6 Cài đặt & Sao lưu (người dùng, cầu nối "Chưa nối", sao lưu/khôi phục)
  ImageCompressor.cs         nén JPEG về ≤ 1 MB bằng BitmapEncoder
src/TaskTrackerPro.Web/wwwroot/  Web thợ trên điện thoại (index.html + styles.css + app.js)
tests/SmokeTest/             kiểm tra end-to-end phần lõi (console, exit 0 = pass hết)
```

## Build & chạy (Windows, máy Trần)

```bat
dotnet build TaskTrackerPro.sln -c Release
dotnet run --project tests\SmokeTest            :: kiểm tra lõi, phải in "TẤT CẢ PASS"
src\TaskTrackerPro.Wpf\bin\Release\net8.0-windows\TaskTrackerPro.exe
```

Dữ liệu: `%LocalAppData%\TaskTrackerPro\tasktracker.db` + thư mục `Photos\`, `Backups\`.
Lần mở đầu: 1 tài khoản Quản lý tên "Quản lý" (đổi tên + thêm người ở Cài đặt).
Web thợ: mở `http://<IP-máy-desktop>:8080/` trên điện thoại cùng mạng LAN
(mặc định app mở `http://localhost:8080/`; muốn mở LAN thì chạy app với quyền admin
hoặc đăng ký URL `http://+:8080/` bằng `netsh http add urlacl`).

## Đã test trên máy này (VM Linux, .NET 8.0.134)

```bash
dotnet build src/TaskTrackerPro.Core/TaskTrackerPro.Core.csproj -c Release
dotnet run --project tests/SmokeTest -c Release
```

Kết quả: xem `docs/TEST-REPORT.md` (vòng sửa 02/12 chiều: SmokeTest 52/52 PASS; probe độc lập 11 PASS + 2 FAIL do lỗi trong chính probe — Q8 tính tay công thức cũ, Q10 kiểm tra `enum.ToString()`; Web live 15/15 PASS). **Chưa test được trên máy này:** giao diện WPF
(WPF chỉ chạy trên Windows) và Web trên điện thoại thật — 2 mục này chờ
Đội Kiểm thử độc lập + Chủ tịch test máy thật. Lưu ý F3: HttpListener không nhận POST thiếu
`Content-Length` ở tầng platform (đã kiểm chứng bằng thí nghiệm tối thiểu) — `app.js` gửi `body: ''`
tường minh nên trình duyệt thật không gặp lỗi này; cần xác nhận lại trên điện thoại thật.

## Những gì Gemini làm / không làm

- Đội Thiết kế UI đã dùng Gemini tổng hợp dàn ý, rồi tự sửa 8 điểm sai (ghi ở THIET-KE-UI mục 9).
- Đội Code dùng 1 lệnh Gemini (`gemini.py generate --team code`, model gemini-3-flash-preview)
  để lấy bản nháp XAML 7 màn — **không dùng nguyên văn**: bản nháp chứa số liệu giả
  ("05", "12", "03") và chữ "CHỜ DUYỆT" sai tên trạng thái; XAML trong repo này do đội Code
  viết lại, không có số liệu giả, mọi số đều đọc từ DB.
- Key Gemini đội Code chưa gắn riêng — lệnh trên dùng tạm key chung (theo quyết định 02/12 08:25).
