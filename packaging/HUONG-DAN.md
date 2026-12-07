# Task Tracker Pro Nội thất — Hướng dẫn cài đặt v1.3.0

> **Bản này build sẵn bằng GitHub Actions + Inno Setup.** Bộ cài chứa app +
> runtime .NET 8 đóng gói kèm. Cài offline được, không cần mạng, không cài
> SDK, không build lúc cài.

## Yêu cầu máy

- Windows 10 / 11, 64-bit.
- Không cần quyền admin (cài vào `%USERPROFILE%\TaskTrackerPro`).
- Không cần mạng lúc cài.

## Cài đặt

1. Chạy `CaiDat-TaskTrackerPro-v1.3.0.exe`.
2. Wizard: Welcome → chọn thư mục đích (mặc định `%USERPROFILE%\TaskTrackerPro`,
   đổi được) → chọn có tạo icon Desktop không → Ready → Installing (hiện tiến
   độ + tên từng bước) → Finish.
3. Ở màn Finish, tick "Chạy Task Tracker Pro" (mặc định đã tick) là app tự mở.
   App mở lên là dùng được. Lần đầu chỉ có 1 tài khoản "Quản lý" — thêm người
   ở màn Cài đặt.

Thư mục cài: `%USERPROFILE%\TaskTrackerPro` (app ở trong `app\`, file chạy
`TaskTrackerPro.bat`).
Dữ liệu: `%LocalAppData%\TaskTrackerPro` (file `tasktracker.db`, thư mục
`Photos\`, `Backups\`).
**Cài đè không mất dữ liệu** — dữ liệu nằm riêng khỏi thư mục cài; bộ cài tự
tắt app cũ trước khi ghi đè, tự kiểm tra bản mới sau khi cài, lỗi thì khôi
phục bản cũ.

## Dữ liệu mẫu để test (mới ở v1.1.0)

- Màn Cài đặt → nhóm "Dữ liệu mẫu" (chỉ tài khoản Quản lý mới thấy).
- Từ v1.1.1, app luôn mở với tài khoản Quản lý nên nhóm này luôn hiện; nếu đang
  dùng tài khoản khác thì chọn lại Quản lý ở ô chọn người dùng trên cùng.
- Bấm "Tạo dữ liệu mẫu" để tạo 1 đợt mẫu: 2 dự án, 12 việc, 4 vật tư,
  9 ảnh mẫu (ảnh giữ chỗ, có chữ [MẪU]) + checklist và nghiệm thu kèm theo.
  Việc/dự án mẫu có tiền tố `[MẪU]` và chip MẪU, dùng như việc thật để test.
- Xóa toàn bộ dữ liệu mẫu trong 1 lần bằng nút "Xóa toàn bộ dữ liệu mẫu"
  trong cùng nhóm (hoặc link "Xóa dữ liệu mẫu" trên dải vàng đầu màn hình).
  Dữ liệu thật không bị ảnh hưởng; nếu còn dữ liệu thật gắn vào dữ liệu mẫu
  thì app chặn xóa và liệt kê rõ.
- Dữ liệu mẫu không tự tạo khi cài/mở app — chỉ tạo khi Quản lý bấm nút và
  xác nhận.

## Dashboard (mới ở v1.2.0)

- Màn Dashboard ở sidebar (mục thứ 2, sau "Việc hôm nay"): tổng quan tiến độ
  toàn bộ dự án bằng 6 biểu đồ — việc mở theo trạng thái, quá hạn theo người,
  hoàn thành mỗi tuần (8 tuần gần nhất), việc chờ nghiệm thu, tiến độ theo dự
  án, vật tư báo thiếu.
- Lọc chung cho cả 6 biểu đồ: Dự án · Người làm · Khoảng ngày (mặc định 4 tuần
  qua). Bấm 1 cột/hàng/dòng trên biểu đồ để xuống xem chi tiết việc đó.
- Nút "Xuất báo cáo (in/PDF)" ở góc phải thanh trên: xuất bản tóm tắt theo bộ
  lọc đang chọn, mỗi biểu đồ kèm bảng số liệu để đọc được cả khi in đen trắng.
- Thợ xem Dashboard trên điện thoại trong phạm vi quyền của mình; Quản lý thấy
  toàn bộ.

## Web cho thợ trên điện thoại

- App tự mở Web thợ ở `http://localhost:8080/` trên máy tính.
- Điện thoại cùng mạng Wi-Fi muốn truy cập: trên máy tính chạy (quyền admin, một lần):
  `netsh http add urlacl url=http://+:8080/ user=%USERNAME%`
  rồi mở `http://<địa chỉ IP máy tính>:8080/` trên điện thoại.
- Thợ trên điện thoại chỉ xem + cập nhật việc, không tạo việc mới, không duyệt nghiệm thu.

## Gỡ cài đặt

- Mở Settings → Apps → tìm "Task Tracker Pro" → Uninstall, hoặc chạy
  `%USERPROFILE%\TaskTrackerPro\uninstall.bat`.
- Gỡ cài đặt **giữ lại dữ liệu** ở `%LocalAppData%\TaskTrackerPro`. Muốn xóa
  cả dữ liệu thì xóa tay thư mục đó sau khi gỡ.

## Giới hạn đã biết (v1.3.0)

1. **F3 — POST không Content-Length vẫn trả 411:** đây là hành vi của chính
   HttpListener (nền tảng .NET), không sửa được ở tầng server — đã kiểm chứng bằng
   thí nghiệm tối thiểu. Đường dùng thật không gặp: `app.js` gửi `body: ''` tường minh
   nên trình duyệt luôn gửi `Content-Length: 0` (đã kiểm bằng request tương đương fetch:
   200 OK). Client nào không gửi `Content-Length` vẫn nhận 411 dù việc đã đổi trạng thái.
   Cần xác nhận lại trên trình duyệt điện thoại thật.
2. **Chưa duyệt được nghiệm thu trên Web:** giám sát muốn duyệt phải dùng app desktop (O5, chờ chốt).
3. **Giám sát tự duyệt được việc của chính mình** (O1, chờ chốt); **thợ kéo-thả Kanban sẽ báo lỗi**
   vì chỉ người giao/quản lý mới được đổi giai đoạn (O2, chờ chốt).
4. **Chưa kiểm chứng trên Windows thật:** toàn bộ giao diện WPF 8 màn bằng mắt, in/PDF,
   chọn + nén ảnh, khôi phục sao lưu đầu-cuối, shortcut thật, gỡ cài đặt thật — nhờ
   Chủ tịch cài thử và báo lại hành vi thực tế.

## Gặp lỗi thì làm gì

- Log tự kiểm tra sau cài: `%TEMP%\ttpro_selfcheck.log`
- Log lỗi khởi động của app: `%LocalAppData%\TaskTrackerPro\startup_error.log`
  (bản sao ở `%TEMP%\ttpro_startup_error.log`)
- Gửi 1 trong các file log trên cho đội hỗ trợ kèm mô tả lỗi.
