# Hướng dẫn — Task Tracker Pro 3.0.0 (bản xây lại, nhánh rebuild)

> Bản skeleton R0: mới chỉ có khung app + pipeline đóng gói, CHƯA CÓ tính năng
> (việc, kho, báo giá... viết lại ở các đợt sau theo `KE-HOACH-XAY-LAI-110.md`).

## Cài đặt

Chạy `CaiDat-TaskTrackerPro-v3.0.0.exe`. Bộ cài giải nén vào thư mục tạm riêng
rồi chạy `setup.bat`: tắt app cũ nếu đang chạy, đổi app cũ sang `app.old` để
rollback khi cần, chép app đã publish vào `%USERPROFILE%\TaskTrackerPro`,
tạo shortcut Desktop + Start Menu (lấy thư mục thật từ registry Shell Folders),
tự kiểm tra bằng `--selfcheck`, rồi tự mở app.

Log cài đặt: `%TEMP%\ttpro_install.log`. Log tự kiểm tra: `%TEMP%\ttpro_selfcheck.log`.

## Gỡ cài đặt

Chạy `uninstall.bat` trong thư mục cài đặt. Dữ liệu làm việc tại
`%LocalAppData%\TaskTrackerPro` được GIỮ LẠI (không xóa) để cài lại không mất dữ liệu.

## Giấy phép

Xem `LICENSES.md` trong thư mục cài đặt (nền tảng .NET 8 MIT + các thư viện MIT/Apache-2.0).
