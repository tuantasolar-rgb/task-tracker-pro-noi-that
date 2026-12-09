# Handoff — Việc 90: Vòng tính năng từ demo (V2-14) — Phòng Code

- **Ngày:** 09/12/2026
- **Phạm vi:** S16 Zalo Hub + mẫu nhắc 1 chạm + Quét & Nhắc + Soạn Báo Cáo Tiến Độ + S13 khối "Tính nhanh" + S7 hàng KPI 4 thẻ + khối nhật ký nhắc + quyền/trống/lỗi cuối vòng.
- **Trạng thái:** Code xong toàn bộ 7 ticket (T1–T7), Giám đốc đã xác nhận done cả 7 (T5 lúc 06:25, T6 lúc 07:03, T7 lúc 07:09). Chỉ trên đĩa, **không đẩy `main`**, không sửa workflow, không tự ship.
- **Đính chính (Giám đốc, 09/12/2026):** bản handoff lúc đầu ghi "T5/T6/T7 chờ xác nhận" là sai — T5 và T6 đã được xác nhận trước khi báo cáo T7 gửi đi; chỉ T7 là chờ xác nhận lúc đó. Đã sửa lại ở đây.
- **Repo:** `tuantasolar-rgb/task-tracker-pro-noi-that`, code tại `~/workspace/task-tracker-pro-noi-that/code/`.

## 1. Đã làm (theo ticket)

| Ticket | Nội dung | Trạng thái |
|---|---|---|
| T1 | Migration 5 bảng + `StockSlips.QuoteId` + seed 3 mẫu + backfill + ZaloService CRUD | done (Giám đốc xác nhận) |
| T2 | S16 shell: sidebar 12 mục, 3 cột 4/5/3, tạo nhóm, chat, thành viên | done (Giám đốc xác nhận, sau sửa màu nút "Xóa" sang RedText) |
| T3 | Mẫu nhắc 1 chạm + hộp quản lý mẫu | done (Giám đốc xác nhận; đính chính phạm vi đã chấp nhận) |
| T4 | Quét & Nhắc + Soạn Báo Cáo Tiến Độ + nút bật/tắt quét ở đầu khung chat | done (Giám đốc xác nhận, cả 3 quyết) |
| T5 | S13 khối "Tính nhanh" (ước tính + tạo phiếu XK chống trùng) | done (Giám đốc xác nhận 06:25) |
| T6 | S7 hàng KPI 4 thẻ + khối "Nhật ký nhắc gần đây" | done (Giám đốc xác nhận 07:03) |
| T7 | Quyền + trống/lỗi + rà soát cuối vòng | done (Giám đốc xác nhận 07:09) |

## 2. Kiểm chứng cuối vòng (09/12/2026, VM Linux)

- Build toàn solution: **0 Warning, 0 Error** (kể cả build riêng WpfSmokeTest).
- `dotnet format --verify-no-changes --no-restore`: exit 0.
- xUnit qua harness: **51 pass, 0 fail** (13 cũ + 12 Zalo + 7 QuickCalc + 3 TemplateUse + 8 ScanReport + 8 DashboardKpi).
- SmokeTest: **TẤT CẢ PASS**. DashboardWebProbe: **TẤT CẢ PASS**.
- WpfSmokeTest: **43 check**, build 0/0 trên Linux, **chưa chạy thật** (WPF cần Windows) — chờ CI Windows / Kiểm thử độc lập.
- Web không động vào: không có Zalo/KpiData/ReminderLog trong WebApi/wwwroot; không file Web nào sửa từ 05:40 hôm nay.

## 3. Code-review 2 trục (làm sau T7, trước handoff)

### Trục Standards — 3 phát hiện, đã sửa hết trong phạm vi V2-14

1. **H-1 (chữ đỏ trên nền thẻ):** `BomView` khối Tính nhanh dùng Red `#EF4444` (4,22:1) cho 2 chỗ chữ đỏ trên nền thẻ — dòng lỗi `% hao hụt` ("Nhập số 0–100…") và trạng thái "Thiếu …" trong bảng xem trước. Đã sửa cả 2 sang RedText `#F87171`. Thêm check WpfSmokeTest mới ("BomView S13 code-review: chu do H-1…") — tổng 43 check.
2. **Doc comment mồ côi:** `ZaloService.cs` có 2 khối `/// <summary>` chồng nhau trên `UseTemplate` (khối V2-14-2 "soạn tin" vốn thuộc về `ComposeMessage`). Đã chuyển khối V2-14-2 về đúng `ComposeMessage`, `UseTemplate` chỉ còn khối V2-14-3.
3. **Không còn phát hiện Standards nào khác:** không TODO/FIXME/debug còn sót; không thư viện mới; không số demo; toast theo đúng quy tắc đã chốt (thành công → dòng xanh, lỗi → MessageBox).

### Trục Spec — đối chiếu lại V2-14-1..6

- 3 mẫu mặc định đối chiếu từng ký tự với V2-14-3: **khớp nguyên văn** (kể cả emoji).
- S16: huy hiệu "N TV", "Cập nhật: dd/MM/yyyy HH:mm", bong bóng tím `#7C3AED`/hệ thống `#1E222D`, khung chat 560px, 3 cột 4/5/3 — **khớp**.
- S13: hộp công thức đúng V2-5, không số demo — **khớp**.
- S7 KPI + nhật ký: theo T6 (3 quyết đã được Giám đốc duyệt lúc xác nhận T6 — xem §4).
- Quyền/Web/trống/lỗi: theo T7 (đối chiếu xong, không còn lỗ).
- Ghi chú (không sửa trong vòng này): `ZaloService.ListAllProjectTasks` trùng logic với `DashboardService.ListAll` (mỗi service tự lật trang riêng — mẫu sẵn có của codebase); `MarkMessageSent`/`RemoveMember`/`UpdateTemplate`/`DeleteTemplate` không kiểm tra số dòng bị ảnh hưởng (khác `SetIncludeInScan` có kiểm tra) — hành vi no-op khi id không tồn tại là vô hại qua UI; `BomView` khối "Nhu cầu mua" (code V2 cũ, ngoài V2-14) và `SettingsView`/`TaskDetailView` còn dùng Red `#EF4444` làm chữ đỏ — để vòng polish sau, không sửa trong vòng này.

## 4. Quyết Giám đốc đã duyệt (từ báo cáo T6 — DUYỆT hết, 09/12/2026)

1. **KPI 4:** % tiến độ 1 dự án = công thức BĐ5 (việc xong/tổng việc, không tính Hủy), không phải trung bình % checklist — BĐ5 vốn không phải trung bình % checklist nên chữ "% checklist như BĐ5" trong spec là cách nói lỏng của đội Thiết kế. Số việc quá hạn của KPI 4 dùng cùng định nghĩa UtcNow như BĐ5/BĐ2.
2. **KPI 1 khi trống:** hiện "0đ" đúng chữ spec; có doanh thu thì dùng `MoneyFormat.Vnd` của app như S14 ("11.000.000 đ").
3. **TabIndex 4 thẻ KPI đều = 9** (Tab đi theo thứ tự cây KPI 1→4; không đổi TabIndex các thẻ biểu đồ đã kiểm chứng).

Các quyết T4 (vị trí nút bật/tắt quét, "hôm nay" = ngày địa phương, trung bình của việc được liệt kê) và 5 quyết T5 Giám đốc đã duyệt.

## 5. Ghi chú cho Kiểm thử độc lập (khi vào việc kiểm)

- Nghiệm thu vòng theo mục "Nghiệm thu vòng tính năng từ demo" cuối V2-14-6 trong `THIET-KE-UI.md`.
- WpfSmokeTest (43 check) chỉ build trên Linux — chạy thật trên Windows để xác nhận UI (đặc biệt: 2 check T4 hộp báo cáo, 2 check T6 KPI, 4 check T7 lỗi/trống/quyền, 1 check H-1 màu đỏ).
- Trạng thái trống "Chưa có tin nhắn…" bình thường không gặp được (tạo nhóm luôn kèm 1 tin Hệ thống) — kiểm bằng cách xóa tay tin nhắn của nhóm rồi mở Hub.
- Quét không chống trùng (bấm 2 lần soạn 2 bộ nháp) — spec không yêu cầu, để vòng sau nếu cần (Giám đốc đã ghi nhận).
- Bộ cài 2.0.2: việc 89 (kiểm chứng bộ cài) ĐÃ XONG và 2.0.2 đã trình Chủ tịch lúc 05:51 ngày 09/12/2026, đang chờ anh test máy thật — việc 90 là vòng tính năng mới trên đĩa, chưa đóng gói, không thay đổi cửa test 2.0.2.

## 6. File đã đổi trong vòng (để đối chiếu, không đẩy main)

- Core: `ZaloService.cs` (mới), `BomService.cs` (QuickCalc), `InventoryService.cs` (`CreateSlipTx` thêm `quoteId`), `QuoteService.cs` (`CreateProjectFromQuote` truyền `QuoteId`), `DashboardService.cs` (`KpiData`/`ReminderLogRow`/`GetKpis`/`GetRecentReminderLogs`; `GetDashboard` không đổi).
- WPF: `MainWindow.xaml.cs` (ẩn NavZaloHub với Thợ/Giám sát), `ZaloView.xaml/.cs`, `ZaloDialogs.cs`, `QuickCalcConfirmDialog.cs` (mới), `BomView.xaml.cs`, `DashboardView.xaml/.cs`.
- Test: `ZaloMigrationTests`/`ZaloServiceTests`/`ZaloTemplateUseTests`/`ZaloScanReportTests`/`DashboardKpiTests`/`QuickCalcTests` (mới), `WpfSmokeTest/Program.cs` (43 check).
- Ticket: `code/.taskr/tasks/2026-12-09-v214-t*.md` (T1–T7).
