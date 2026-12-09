# Task: V2-14 T7 — Quyền + trạng thái trống/lỗi + rà soát cuối vòng

- **Task ID:** `2026-12-09-v214-t7-quyen-loi-trong`
- **Trạng thái:** `done` (Giám đốc xác nhận 09/12/2026 — xem mục Completion summary)
- **Ngày tạo:** 2026-12-09 — **bắt đầu làm:** 2026-12-09 — **hoàn thành:** 2026-12-09
- **Blocked by:** T2, T3, T4, T5, T6 (rà soát sau khi các lát trên xong)
- **Blocks:** (không — ticket cuối vòng)
- **Repo:** `~/workspace/task-tracker-pro-noi-that/` (TaskTrackerPro — WPF .NET 8 + SQLite)
- **Spec:** `THIET-KE-UI.md` mục V2-14-6 (Quyền, Web, trạng thái trống/lỗi, nghiệm thu)

## Request (yêu cầu)

Khóa quyền + trạng thái trống/lỗi cho toàn bộ vòng V2-14 theo V2-14-6, và rà soát cuối vòng (không còn chữ "Gửi"/"đã gửi" sai chỗ, không còn số demo, Web không bị động vào). Ticket này chỉ sửa những gì T2–T6 còn thiếu ở 2 mặt này — không thêm tính năng mới.

## Acceptance criteria (tiêu chí nghiệm thu)

- [x] Quyền: Zalo Hub + mẫu nhắc + máy tính BOM chỉ Quản lý/Admin. Thợ/Giám sát không thấy mục "Zalo Hub" trong sidebar, không thấy khối "Tính nhanh" trong S13, không thấy nút quản lý mẫu. Hàng KPI + khối nhật ký trên S7: Quản lý/Admin thấy đủ 4 thẻ; Giám sát/Thợ thấy S7 như hiện tại (6 biểu đồ, không hàng KPI, không khối nhật ký).
- [x] Web: vòng này CHỈ làm WPF. Zalo Hub không có trên Web (mục sidebar ẩn trên Web); S7 Web giữ nguyên (không hàng KPI, không khối nhật ký); S13 Web giữ nguyên (chỉ xem). Không có thay đổi nào ở WebApi/wwwroot trong vòng này.
- [x] Trạng thái trống (chuẩn nhà: 1 câu + 1 nút): Zalo Hub chưa có nhóm: "Chưa có nhóm Zalo nào." + nút "+ Tạo nhóm Zalo". Nhóm chưa có tin nhắn: "Chưa có tin nhắn — soạn tin nhắn đầu tiên hoặc bấm 1 mẫu nhắc." (không nút). Khối mẫu trống (đã xóa hết): "Chưa có mẫu nhắc nào." + nút "Khôi phục mẫu mặc định". S13 chưa có dòng BOM: khối Tính nhanh hiện ghi chú "Chưa có dòng BOM — thêm vật tư vào định mức trước (mục V2-5)." và nút "Tạo phiếu XK" mờ.
- [x] Trạng thái lỗi (chuẩn nhà: giữ tiêu đề, ghi đúng lỗi, nút "Thử lại"): tải nhóm/tin nhắn/KPI lỗi → giữ tiêu đề màn, hiện câu lỗi thật (VD "Không mở được cơ sở dữ liệu."), nút "Thử lại" tải lại cả màn. Sao chép thất bại (clipboard bị khóa): toast "Không sao chép được — thử lại." (không im lặng).
- [x] Rà soát chữ: không còn chữ "Gửi" trong Hub (chỉ "Soạn"); không có lời nào ghi "đã gửi" khi chưa đánh dấu; không còn số 1,35/12m/4 cặp ở đâu; không còn chữ "tự động" gây hiểu là tự gửi (trừ nhãn "Đưa nhóm vào Quét & Nhắc" đã ghi rõ nghĩa).
- [x] Rà soát cuối vòng: build 0/0, format đạt, SmokeTest + DashboardWebProbe + xUnit + WpfSmokeTest build đều đạt; không file nào ngoài phạm vi V2-14 bị sửa.

## Plan (kế hoạch)

1. Đối chiếu từng màn (S16, S13, S7) với V2-14-6 theo vai trò (Quản lý/Admin vs Giám sát/Thợ): bổ sung chỗ quyền còn thiếu.
2. Bổ sung trạng thái trống/lỗi còn thiếu (theo checklist trên).
3. Quét tĩnh toàn bộ diff vòng này: chữ "Gửi", "đã gửi", "1,35", "12m", "tự động" sai chỗ, thay đổi Web.
4. Chạy lại toàn bộ tự kiểm cuối vòng (build, format, SmokeTest, probe, xUnit harness, WpfSmokeTest build).

## Checklist

- [x] Quyền theo vai trò (S16/S13/S7)
- [x] Web không đổi (xác nhận bằng diff)
- [x] Trạng thái trống/lỗi đủ 4 chỗ
- [x] Quét tĩnh chữ + số demo
- [x] Tự kiểm cuối vòng đạt

## Notes (ghi chú)

- Quyền từng lát đã làm ở T2/T3/T5/T6 — ticket này chỉ khóa những chỗ còn thiếu, không làm lại từ đầu.
- **Kết quả đối chiếu quyền (T7, 09/12/2026):** MainWindow ẩn cả 3 mục NavQuotes/NavContracts/NavZaloHub với Thợ/Giám sát; S13 chỉ vào được từ QuoteEdit (Báo giá đã ẩn với Thợ) nên khối Tính nhanh không tới được tay Thợ/Giám sát; nút "Quản lý mẫu..." nằm trong Hub (chỉ Quản lý vào được); mọi đường gọi `ShowZaloHub()` đều từ S7 (KPI/log chỉ Quản lý thấy). Không còn lỗ quyền nào — không sửa code quyền, chỉ thêm check WpfSmokeTest (Thợ không thấy 3 mục sidebar).
- **Trạng thái trống còn thiếu duy nhất (T7):** nhóm chưa có tin nhắn — `RenderChat` trước đây không hiện gì khi nhóm 0 tin. Đã thêm đúng chữ spec (không nút). Bình thường không gặp được (tạo nhóm luôn kèm 1 tin Hệ thống) — phòng khi dữ liệu bị xóa tay.
- **Trạng thái lỗi còn thiếu (T7):** (1) `ZaloView.Refresh()` trước đây KHÔNG bắt lỗi — DB hỏng là ngoại lệ lan ra ngoài (crash màn). Đã thêm `LoadErrorPanel` (giữ tiêu đề, hiện `ex.Message` thật, nút "Thử lại" → `Refresh()`). (2) Lỗi tải KPI/log ở T6 chỉ hiện "—" + "Không tải được dữ liệu." — đã nâng lên chuẩn nhà: `KpiErrorCard` (lỗi thật + nút "Thử lại" tải lại cả màn) thay hàng KPI, khối nhật ký hiện `LogError` ("Không tải được nhật ký nhắc: ..."). Sao chép thất bại đã đúng từ T2 (MessageBox "Không sao chép được — thử lại." theo quy tắc toast lỗi của T5).
- **Quét tĩnh (T7, grep toàn bộ file V2-14):** "Gửi"/"gửi" chỉ trong các cụm cho phép ("tự gửi bằng Zalo", "Đánh dấu đã gửi", "✓ Đã gửi bằng Zalo", "trước khi gửi" trong chú thích mẫu); không có "đã gửi" nào khi chưa đánh dấu; không có số 1,35/12m/4 cặp; "tự động" chỉ xuất hiện trong 2 comment giải thích quy tắc (không phải chữ giao diện); "giá trị tồn kho" chỉ xuất hiện trong 1 comment cấm hiện nó. Web: không có Zalo/KpiData/ReminderLog trong WebApi/wwwroot; không file WebApi/wwwroot nào sửa từ 05:40 hôm nay (lệnh find -newermt trống).
- **Sửa 7 cảnh báo WpfSmokeTest (Giám đốc ghi 09/12/2026 khi kiểm chứng T4):** `tests/WpfSmokeTest/Program.cs:369–415` (driver `DriveManageTemplatesDialog` của T3) có 7 cảnh báo CS8604 (possible null reference khi truyền `root`/`dlg` có thể null vào `FindAll`/`Click`). WpfSmokeTest build 0 lỗi nhưng 7 cảnh báo — vòng 2.0.2 và T2/T5 đều build 0/0 nên T7 phải đưa lại về 0 cảnh báo (thêm kiểm null hoặc `!` có lý do). Giám đốc nhận lỗi này thuộc về mình: lúc xác nhận T3 đã không build riêng WpfSmokeTest nên 7 cảnh báo lọt qua; từ nay mỗi lần xác nhận đều build riêng WpfSmokeTest.
- **ĐÃ SỬA SỚM (Phòng Code, 09/12/2026, trước khi bắt đầu T6):** đổi chữ ký `WaitForWindow<T>` từ trả `T?` sang trả `T` (hàm vốn đã ném TimeoutException khi hết 10s không thấy hộp nên không bao giờ trả null — chữ ký cũ là sai kiểu, không phải thiếu kiểm null). Build riêng WpfSmokeTest: 0 Warning, 0 Error; build toàn solution: 0/0. Mục này trong T7 coi như xong sớm, T7 chỉ cần kiểm chứng lại 0 cảnh báo ở biên ticket.
- Không làm trong vòng này (nhắc lại để không mở rộng): gửi Zalo thật / webhook / bot / tự động gửi; xóa nhóm Zalo; placeholder tự điền trong mẫu; tạo nhóm tự động khi ký hợp đồng; Zalo Hub trên Web; giá trị tồn kho.

## Verification (kiểm chứng)

- Build toàn solution: **0 Warning, 0 Error**; build riêng WpfSmokeTest: **0 Warning, 0 Error** (7 cảnh báo CS8604 đã hết).
- `dotnet format TaskTrackerPro.sln --verify-no-changes --no-restore`: exit 0 (cảnh báo nạp reference trên Linux như các vòng trước).
- xUnit qua harness: **51 pass, 0 fail** (không test mới ở T7 — thay đổi là trạng thái lỗi/trống ở view, phủ bằng WpfSmokeTest).
- SmokeTest: **TẤT CẢ PASS**. DashboardWebProbe: **TẤT CẢ PASS**.
- WpfSmokeTest: chỉ build trên Linux, **chưa chạy thật** (WPF cần Windows) — 4 check T7 mới ("lỗi tải S16 hiện lỗi thật + Thử lại", "lỗi tải KPI hiện thẻ lỗi + Thử lại", "nhóm chưa có tin hiện đúng chữ trống", "Thợ không thấy NavQuotes/NavContracts/NavZaloHub") chờ CI Windows/Kiểm thử độc lập. Tổng WpfSmokeTest: 42 check.
- Quét tĩnh: xem Notes (chữ "Gửi"/"đã gửi"/số demo/"tự động"/"giá trị tồn kho"/Web).

## Commits

- `src/TaskTrackerPro.Wpf/Views/ZaloView.xaml` — `ToolbarGrid`/`MainGrid` đặt tên + mới `LoadErrorPanel` (lỗi thật + nút "Thử lại").
- `src/TaskTrackerPro.Wpf/Views/ZaloView.xaml.cs` — `Refresh()` bắt lỗi tải (hiện panel lỗi), `Retry_Click`, `RenderChat` thêm trạng thái trống "Chưa có tin nhắn…".
- `src/TaskTrackerPro.Wpf/Views/DashboardView.xaml` — mới `KpiErrorCard` (lỗi thật + nút "Thử lại" `KpiRetryButton`) + `LogError` trong khối nhật ký.
- `src/TaskTrackerPro.Wpf/Views/DashboardView.xaml.cs` — `_kpiError`, `RenderKpis`/`RenderLogs` theo chuẩn lỗi nhà, `KpiRetry_Click`.
- `tests/WpfSmokeTest/Program.cs` — 4 check T7 mới (tổng 42 check).

## Completion summary (tóm tắt hoàn thành)

- Giám đốc xác nhận 09/12/2026 (kiểm chứng độc lập trên đĩa + chạy lại test): build solution 0/0, format 0 lỗi, xUnit 51/51, SmokeTest + DashboardWebProbe TẤT CẢ PASS (tự chạy), WpfSmokeTest đủ 4 check T7 mới (tổng 42 check, build riêng 0/0 trên Linux, chưa chạy thật — chờ CI Windows/Kiểm thử độc lập như mọi vòng).
- Đối chiếu V2-14-6: quyền — MainWindow ẩn NavQuotes/NavContracts/NavZaloHub với Thợ/Giám sát (kiểm chứng trên đĩa + WpfSmokeTest check Thợ không thấy 3 mục); S13 chỉ vào được từ QuoteEdit (ShowBom chỉ có 1 nơi gọi là nút "Định mức vật tư (BOM)" trong QuoteEdit) nên khối Tính nhanh không tới được tay Thợ/Giám sát; nút "Quản lý mẫu..." nằm trong Hub; mọi đường gọi ShowZaloHub() đều từ S7 (KPI/log chỉ Quản lý thấy) — không còn lỗ quyền, không sửa code quyền ở T7. Trạng thái trống đủ 4 chỗ: Hub chưa có nhóm (T2), nhóm chưa có tin nhắn (MỚI ở T7 — đúng chữ spec, không nút; bình thường không gặp vì tạo nhóm luôn kèm 1 tin Hệ thống), khối mẫu trống (T3), S13 chưa có dòng BOM (T5). Trạng thái lỗi: ZaloView.Refresh() bắt lỗi → LoadErrorPanel (giữ tiêu đề màn, hiện ex.Message thật, nút "Thử lại" → Refresh tải lại cả màn); lỗi tải KPI/log đã nâng lên chuẩn nhà — KpiErrorCard (lỗi thật + "Thử lại" → Refresh) thay hàng KPI (chỉ Quản lý thấy), khối nhật ký hiện "Không tải được nhật ký nhắc: ..."; sao chép thất bại đã đúng từ T2 (MessageBox "Không sao chép được — thử lại.").
- Quét tĩnh (Giám đốc tự grep lại toàn bộ file V2-14): "Gửi"/"gửi" chỉ trong các cụm cho phép ("tự gửi bằng Zalo", "Đánh dấu đã gửi", "✓ Đã gửi bằng Zalo", "trước khi gửi" trong chú thích mẫu, "Báo giá đã gửi" là trạng thái báo giá V2 — không có nút/hành động "Gửi" nào trong Hub); không có "đã gửi" nào khi chưa đánh dấu; không có số 1,35/12m/4 cặp; "tự động" không còn trong chữ giao diện (chỉ còn 1 comment trong ZaloView.xaml ghi rõ không dùng chữ này + các comment "tồn tự động" có sẵn từ V1.3 không liên quan Zalo); "giá trị tồn kho" chỉ còn 1 comment cấm hiện nó. Web không động vào: không có Zalo/KpiData/ReminderLog trong WebApi/wwwroot, không file Web nào sửa từ 05:40 hôm nay.
- 7 cảnh báo CS8604 đã về 0 (kiểm chứng lại ở biên T7: build riêng WpfSmokeTest 0/0).
- ĐÍNH CHÍNH số ticket: T1–T6 đều đã `done` (Giám đốc đã xác nhận T5 lúc 06:25 và T6 lúc 07:03) — chỉ T7 là chờ xác nhận, không phải "T5/T6/T7 chờ xác nhận" như tin bàn giao T7 ghi. Cả 7 ticket T1–T7 nay đều done; bước tiếp theo của vòng là code-review 2 trục + handoff bằng file.
