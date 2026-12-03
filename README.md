# Task Tracker Pro Nội thất — V1

Ứng dụng desktop theo dõi việc thi công nội thất: WPF + SQLite (offline-first,
1 máy 1 DB) + Web cho thợ trên điện thoại (cổng 8080).

- Code app: `code/` — xem `code/README.md`.
- Kế hoạch: `KE-HOACH.md`. Thiết kế UI (7 màn S0–S6): `THIET-KE-UI.md`.
- Kiểm thử độc lập: `test-team/` (vòng 1 CHƯA ĐẠT F1–F12, vòng test lại ĐẠT).

## Bộ cài Windows (v1.0.0)

Bộ cài được build **duy nhất trên GitHub Actions** (runner Windows, free tier):

- Workflow: `.github/workflows/build-installer.yml` — push lên `main` là build tự chạy.
- Publish WPF win-x64 self-contained (.NET 8 đóng gói kèm) rồi đóng gói bằng
  Inno Setup (`packaging/TaskTrackerPro.iss`) → `CaiDat-TaskTrackerPro-v1.0.0.exe`.
- File exe + hash nằm ở GitHub Release `v1.0.0` và `releases/v1.0.0/` (receipt build).
- Cài offline được, không cần mạng, không cài SDK, không build lúc cài.

**Đường build-trên-máy cũ (stub + setup.bat) ĐÃ NGỪNG** — xem
`packaging/setup.bat.DEPRECATED` (chỉ giữ để đối chiếu). Nguyên nhân:
`dotnet publish` trên máy Chủ tịch chạy nhầm SDK 10 và chết NU1301 ở restore
(log `ttpro_install.log`).

## Giới hạn đã biết

- F3: POST không `Content-Length` vẫn trả 411 ở tầng HttpListener — `app.js`
  đã gửi body rỗng tường minh nên trình duyệt thật không gặp; cần xác nhận
  trên điện thoại thật.
- WPF 7 màn bằng mắt, Web trên điện thoại thật, khôi phục sao lưu đầu-cuối
  trên Windows: chỉ kiểm chứng được trên máy thật của Chủ tịch.
