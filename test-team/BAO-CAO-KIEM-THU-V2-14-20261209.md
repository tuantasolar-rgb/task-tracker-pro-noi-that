# BÁO CÁO KIỂM THỬ ĐỘC LẬP VÒNG TÍNH NĂNG TỪ DEMO — V2-14 (việc 91)

> **Kết luận: ĐẠT — đủ điều kiện đóng gói.**
> **Ngày kiểm thử:** 09/12/2026 (sáng, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Phạm vi:** kiểm thử vòng tính năng từ demo V2-14 (việc 90, code trên đĩa, CHƯA đẩy `main`) — 1 vòng lớn duy nhất, kiểm 1 lần. Spec = `THIET-KE-UI.md` mục V2-14 (đủ 7 mục con) + mục "Nghiệm thu vòng tính năng từ demo" cuối V2-14-6. Handoff việc 90: `HANDOFF-v214-viec-90.md`. Chỉ kiểm thử — không sửa code, không đẩy `main`, không đóng gói.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Đối chiếu code trên đĩa với V2-14 từng mục (T1–T7) | **PASS 7/7 ticket** — xem §2 |
| Build toàn solution `--warnaserror` | **PASS** — 0 Warning, 0 Error |
| `dotnet format --verify-no-changes` | **PASS** — exit 0 (biến môi trường `EnableWindowsTargeting=true`) |
| SmokeTest | **PASS 263/263**, exit 0 |
| DashboardWebProbe | **PASS 27/27**, exit 0 |
| xUnit (harness reflection, do `dotnet test` không chạy được trên VM) | **PASS 51/51, 0 FAIL** — 13 cũ + 38 mới (12 Zalo + 7 QuickCalc + 3 TemplateUse + 8 ScanReport + 8 DashboardKpi) |
| WpfSmokeTest build | **PASS** — 0 Warning, 0 Error; đủ **43 check** (23 cũ + 20 mới T2–T7, nối đúng trong luồng chạy chính) |
| Web (điện thoại) | **PASS** — không động vào: không có Zalo/KpiData/ReminderLog trong WebApi/wwwroot; WebApi.cs và wwwroot không đổi từ trước vòng |
| Ticket Taskr T1–T7 | **PASS** — đủ 7 file ở `code/.taskr/tasks/`, trạng thái `done`, có blocking edges (T1 chặn T2–T7; T2 chặn T3/T4/T6/T7; T3/T4/T5/T6 chặn T7) |
| Code-review 2 trục (H-1 + doc comment mồ côi) | **PASS** — đã sửa đúng, có check WpfSmokeTest mới cho H-1 |
| **Kết luận** | **ĐẠT — đủ điều kiện đóng gói.** |

## 2. Đối chiếu code với V2-14 từng mục

### T1 — Migration 5 bảng + `StockSlips.QuoteId` + seed 3 mẫu (V2-14-1)

- **PASS.** `AppDb.cs`: 5 bảng `ZaloGroups` / `ZaloGroupMembers` / `ZaloMessages` / `ReminderTemplates` / `ReminderLog` đúng cột theo spec (không có cột trạng thái nhóm, không có xóa/lưu trữ nhóm); `StockSlips.QuoteId` nullable + index; seed 3 mẫu bằng `ZaloDefaults.Templates` (idempotent, chỉ chèn mẫu thiếu theo tên); backfill 1 lần cho phiếu XK có ghi chú "Tự sinh từ báo giá BG-xxxxxx", số phiếu không khớp ghi vào Settings `V214.BackfillUnmatchedSlips`.
- `Models.cs`: enum `ZaloMemberRole` đúng 5 lựa chọn, `ZaloMessageKind` (5 loại, Hệ thống riêng), `ZaloMessageState` (Đã soạn/Đã gửi), `ReminderLogKind` (3 loại), các class đúng trường (Summary tối đa 80 ký tự — kiểm bằng `WriteLogTx`).
- 3 mẫu mặc định đối chiếu từng ký tự với V2-14-3: **khớp nguyên văn, kể cả emoji** (⏰/🚚/💰).
- Kiểm chứng bằng test: `Schema_FiveZaloTablesAndQuoteIdColumnExist`, `SeedTemplates_ThreeDefaultsWithExactDemoText`, `SeedTemplates_IdempotentOnReopen`, `Backfill_AssignsQuoteIdFromNoteOnReopen`, `Backfill_UnmatchedNoteStaysNullAndCounted` — đều PASS trong 51/51.

### T2 — S16 Zalo Hub: sidebar + khung 3 cột + tạo nhóm + chat + thành viên (V2-14-2)

- **PASS.** Sidebar thành 12 mục, thứ tự đúng `Today, Dashboard, Kanban, Gantt, List, Projects, Inventory, Slips, Quotes, Contracts, ZaloHub, Settings` (check WpfSmokeTest so sánh đúng thứ tự); `NavZaloHub` ẩn với Thợ/Giám sát (`MainWindow.xaml.cs`, kiểm bằng check T7 + check sidebar đổi user qua lại).
- Tiêu đề + mô tả 1 dòng đúng chữ; thanh trên Hub đúng tiêu đề/mô tả + 2 nút ("+ Tạo Nhóm Zalo Dự Án Mới" tím, "🔔 Quét & Nhắc Việc Quá Hạn" phụ); không có nút quét ở sidebar chung.
- 3 cột đúng tỉ lệ 4/5/3, thẻ bo 8px lề trong 16px; khung chat cao 560px; hàng nhóm: tên 14px đậm + huy hiệu "N TV" + tin cuối cắt "…" (50 ký tự) + "Cập nhật: dd/MM/yyyy HH:mm"; nhóm đang chọn nền `#2A2F3F`.
- Bong bóng: tin soạn nằm phải, nền tím `#7C3AED` chữ trắng; tin Hệ thống nằm trái, nền thẻ `#1E222D` viền `#2A2F3F` (đúng giá trị `CardBg`/`CardBorder` trong `App.xaml`); đầu bong bóng "Tên • HH:mm"; tin soạn có 2 nút "Sao chép" + "Đánh dấu đã gửi" (đã đánh dấu thì thay bằng "✓ Đã gửi bằng Zalo" xanh lá); tin Hệ thống không có 2 nút này.
- Tạo nhóm: hộp thoại chọn công trình (bắt buộc) + tên tự điền "[CT-yyyy] {tên công trình}" + tên/SĐT khách tự điền từ báo giá mới nhất của công trình (không có thì từ công trình); lưu xong nhóm mới có đúng 1 thành viên là khách hàng + tin Hệ thống đầu tiên đúng chữ ("🎉 Nhóm ... đã được tạo. Soạn tin nhắn ở đây rồi tự gửi bằng Zalo của mình."); không tự thêm thành viên nội bộ cố định như demo.
- Thêm thành viên: họ tên + vai trò đúng 5 lựa chọn + SĐT (chỉ kiểm tra không trống); lưu xong thêm vào danh sách + tin Hệ thống "➕ Đã thêm {tên} ({vai trò}) vào nhóm dự án."; xóa thành viên ngay, không hộp xác nhận.
- Soạn tay: ô nhập placeholder đúng chữ; nút "Soạn tin" mờ khi ô trống, sáng khi có chữ; Enter cũng soạn; tin lưu Kind = Soạn tay, State = Đã soạn, không gửi đi đâu.
- Không có lời nào trong Hub ghi "đã gửi" khi chưa đánh dấu: "đã gửi" chỉ xuất hiện trong nhãn nút "Đánh dấu đã gửi" và trạng thái "✓ Đã gửi bằng Zalo" sau khi đánh dấu; tóm tắt quét ghi "Đã soạn N bản nháp", không ghi "đã gửi".

### T3 — Mẫu nhắc 1 chạm + quản lý mẫu (V2-14-3)

- **PASS.** 3 nút mẫu đúng tên (kèm emoji); bấm 1 mẫu soạn ngay 1 tin vào khung chat nhóm đang mở (Kind = Mẫu nhắc, State = Đã soạn, Sender = tên mẫu) + 1 dòng ReminderLog (đúng TemplateId/MessageId); không hộp xác nhận, không ô sửa.
- Dòng chú thích trung thực đúng chữ: "Kiểm tra lại nội dung trước khi gửi — số đợt/số tiền trong mẫu là chữ mặc định." (13px, chữ phụ).
- Hộp quản lý mẫu: danh sách tên + nội dung, mỗi mẫu "Sửa"/"Xóa"; "+ Thêm mẫu mới" (tên + nội dung, cả 2 bắt buộc); "Khôi phục mẫu mặc định" chỉ đưa lại mẫu đang thiếu, không ghi đè mẫu đã sửa; xóa mẫu mặc định được và khôi phục lại được.

### T4 — Quét & Nhắc + Soạn Báo Cáo Tiến Độ (V2-14-2)

- **PASS.** Quét: việc CHƯA XONG có hạn < hôm nay (ngày địa phương `DateTime.Today`, theo quyết T4) thuộc công trình có nhóm IncludeInScan = Bật. Check WpfSmokeTest kiểm đủ 4 trường hợp: 1 quá hạn → đúng 1 nháp; hạn hôm nay không nhắc; hạn ngày mai không nhắc; đã xong dù quá hạn không nhắc. Tin nháp đúng nguyên văn ("🔔 [NHẮC VIỆC] Công việc ... (Hạn: dd/MM/yyyy) đang ở trạng thái ... Nhờ @... cập nhật tiến độ ngay!"), Kind = Quét nhắc, State = Đã soạn, Sender = "Quét & Nhắc" + 1 dòng ReminderLog. Tóm tắt đúng chữ ("Đã soạn N bản nháp nhắc cho M nhóm — mở từng nhóm để sao chép và tự gửi bằng Zalo." / "Không có đầu việc nào quá hạn cần nhắc."). Nút bật/tắt "Đưa nhóm vào Quét & Nhắc: Bật/Tắt" đổi đúng trạng thái; nhóm tắt thì quét lại không soạn thêm. Quét không tạo việc mới, không đổi trạng thái việc (test `ScanOverdue_DoesNotChangeTasks`).
- Báo cáo: hộp thoại chọn nhóm (mặc định nhóm đang mở, đổi nhóm thì điền lại) + ô nội dung đã điền sẵn từ việc thật. Check kiểm: đúng thứ tự 5 bước (Đo đạc trước Lắp đặt — nhờ map `TemplateSteps.ToStage`: DoDac→KhaoSat(1), SanXuat/VanChuyen→DatHang(4), LapDat→LapDatGo(6), NghiemThu→NghiemThu(8), rồi theo ngày tạo); % checklist đúng (1/2 checklist = 50%, không checklist = 0%); tối đa 10 việc; tiến độ trung bình = trung bình của các việc ĐƯỢC LIỆT KÊ (theo quyết T4 — ví dụ trong check: (50+0)/2 = 25%); công trình chưa có việc thì đúng 1 dòng dự phòng của demo; bấm "Lưu vào nhóm" lưu tin Kind = Báo cáo tiến độ, State = Đã soạn, Sender = người dùng + 1 dòng ReminderLog, đóng hộp, hiện dòng xanh "Đã soạn báo cáo vào nhóm — sao chép rồi tự gửi bằng Zalo."; bấm Hủy thì không lưu gì.

### T5 — S13 khối "Tính nhanh" — máy tính BOM (V2-14-4)

- **PASS.** Khối nằm giữa bảng dòng BOM và khối "Nhu cầu mua"; tiêu đề + mô tả đúng chữ; ô nhập duy nhất "% hao hụt chung" (0–100, tối đa 2 chữ số thập phân, placeholder "Để trống = dùng % đã lưu"); đổi số tính lại bảng xem trước ngay, không có nút "Tính"; không có ô "tổng m²", không có ô chọn công trình/báo giá.
- Hộp công thức đúng quy tắc V2-5 ("Định mức = Lượng tinh × (1 + % hao hụt). % hao hụt mặc định theo nhóm: Gỗ 10% · Phụ kiện 0% · Sơn 4% · Keo 5% · Điện nước 5% · Khác 0% (sửa được từng dòng)."); **không có số 1,35/12m/4 cặp của demo** ở đâu trong code V2-14.
- Bảng xem trước đúng 4 cột (Vật tư · Định mức (ước tính) · Tồn kho · Đủ/Thiếu); định mức = Σ (lượng tinh × (1 + % hao hụt)) — % chung áp cho tất cả dòng khi nhập, để trống thì dùng % đã lưu từng dòng (check: 10 × 1,1 = 11 m3 → nhập 20% đổi ngay thành 12 m3 → xóa về 11 m3); tồn = tồn đầu + nhập − xuất; "Đủ" xanh lá / "Thiếu {số còn thiếu}" chữ đỏ / "Đã xuất đủ" xanh lá khi đã xuất đủ. Đổi số không ghi gì vào DB (chỉ `PreviewEstimate`).
- Nút "Tạo phiếu XK": báo giá chưa tạo dự án thì mờ + đúng ghi chú (mục V2-4); chưa có dòng BOM thì mờ + ghi chú "Chưa có dòng BOM — thêm vật tư vào định mức trước (mục V2-5)."; nhu cầu còn lại = 0 cho mọi vật tư thì mờ + ghi chú "Đã xuất đủ theo định mức hiện tại."
- Hộp xác nhận đúng mẫu: liệt kê phiếu sẽ tạo (vật tư × số lượng × việc gắn — việc gắn = việc của nhóm chứa dòng BOM đầu tiên của vật tư, đúng quy tắc V2-4) + số vật tư thiếu vào Cần mua + cảnh báo khi đã nhập % chung ("Áp dụng {X}% hao hụt cho tất cả dòng BOM của báo giá này rồi mới tạo phiếu."); 2 nút [Hủy] [Tạo phiếu], focus mặc định Hủy, Esc = Hủy.
- Bấm "Tạo phiếu": 1 transaction — (a) có % chung thì ghi % đó vào tất cả dòng BOM của báo giá; (b) tồn ≥ nhu cầu còn lại → tạo phiếu XK (`CreateSlipTx`, ghi chú "Tự sinh từ báo giá {mã}", ghi QuoteId); tồn < nhu cầu còn lại → đề xuất Thiếu với TỔNG nhu cầu còn lại (không phải số còn thiếu), đã có đề xuất cùng việc + vật tư thì CẬP NHẬT số lượng, không tạo dòng mới; (c) ghi audit "tạo phiếu XK từ máy tính BOM". Xong: toast "Đã tạo N phiếu XK, M vật tư thiếu vào Cần mua." + bảng xem trước tải lại.
- Check "tạo phiếu lần 1 đúng + lần 2 không trùng": hủy trước thì không tạo phiếu nào; tạo thật với % chung 20% → đã xuất 12 m3 (10 × 1,2); hàng hiện "Đã xuất đủ"; nút mờ + ghi chú "Đã xuất đủ theo định mức hiện tại."; gọi lại `CreateSlipsFromEstimate` lần 2 tạo 0 phiếu.
- Không xuất vượt tồn (quy tắc cứng V1.3 giữ nguyên — `CreateSlipTx` kiểm lại trong transaction). `CreateSlipsFromEstimate` có `RequireManager()` ở tầng service.

### T6 — S7 hàng KPI 4 thẻ + khối nhật ký nhắc (V2-14-5)

- **PASS.** Hàng KPI trên cùng S7, trước lưới 6 biểu đồ; 4 thẻ 1 hàng (Grid 4 cột, cách nhau 16px), mỗi thẻ cao ~110px, style ChartCard, focus tím, TabIndex đều = 9 (theo quyết Giám đốc 09/12); dưới ~900px chuyển 2 cột × 2 hàng (check `ApplyResponsiveLayout(800)` → 2×2, KPI 4 ở hàng 2 cột 2; 1200px → 4×1).
- KPI 1 "Doanh thu hợp đồng đã ký": Σ `Contract.TotalValue` với Status ∈ {DaKy, HoanTatThanhToan}; dòng dưới "{N} hợp đồng đang triển khai"; trống hiện "0đ" + "Chưa có hợp đồng đã ký"; có doanh thu thì dùng `MoneyFormat.Vnd` như S14. Drill-down → S14 Hợp đồng.
- KPI 2 "Nhóm Zalo đang hoạt động": số nhóm Zalo đã tạo; dòng dưới "Soạn sẵn tin nhắn — tự gửi bằng Zalo"; trống "0" + "Chưa có nhóm Zalo". Drill-down → S16.
- KPI 3 "Vật tư dưới định mức": đếm đúng 3 mức S8 (Hết hàng/Nguy cấp/Tồn thấp, qua `InventoryService.StatusOf`); **không có chữ "giá trị tồn kho" ở đâu** (chỉ xuất hiện trong 1 comment code, không hiện trên UI — check assert `!text.Contains("giá trị tồn kho")`); dòng dưới liệt kê theo thứ tự Hết hàng → Nguy cấp → Tồn thấp, màu đỏ nhạt `#F87171` khi có mã dưới định mức, "✓ Tồn kho an toàn" xanh lá khi tất cả = 0. Drill-down → S8 Kho.
- KPI 4 "Tiến độ thi công trung bình": trung bình % tiến độ theo dự án theo đúng công thức BĐ5 (việc xong/tổng việc, không tính Hủy — theo quyết Giám đốc 09/12, không phải trung bình % checklist); test: dự án A 50% + dự án B 0% → 25%; dòng dưới "{N} việc quá hạn" (đỏ nhạt khi N > 0) hoặc "Không có việc quá hạn" (xanh lá); không có dự án nào có việc: số "—" + "Chưa có dự án". Drill-down → S4 Dự án.
- Lọc: KPI 1/2/4 theo bộ lọc Dự án của S7 (test `Revenue_FilteredByProject`, `ZaloGroups_CountsByProject`, KPI 4 lọc theo dự án A → 50%); KPI 3 bỏ qua lọc (test `Stock_CountsByStatus_IgnoresProjectFilter`).
- Khối "Nhật ký nhắc gần đây": cuối S7, sau lưới 6 biểu đồ, rộng toàn bộ; tiêu đề + nút "Mở Zalo Hub →"; hiện 5 dòng `ReminderLog` mới nhất toàn app (không theo bộ lọc S7); mỗi dòng: giờ (HH:mm dd/MM) + tên nhóm + loại + tóm tắt (tối đa 80 ký tự) + trạng thái ("Đã soạn" / "✓ Đã gửi bằng Zalo"); bấm dòng mở S16 với nhóm đó đang chọn (check assert `ChatGroupName` đúng tên nhóm); trống: "Chưa có nhắc việc nào — bấm 1 mẫu nhắc trong Zalo Hub để soạn tin đầu tiên."
- Quyền: Quản lý/Admin thấy đủ 4 thẻ + khối nhật ký; Thợ không thấy cả 2 (check đổi user sang Thợ rồi trả lại Quản lý).
- Không làm khối "Tiến độ công trình trọng điểm" mới — BĐ5 đã là khối này (đúng spec).

### T7 — Quyền + trạng thái trống/lỗi + rà soát cuối vòng (V2-14-6)

- **PASS.** Quyền: Thợ không thấy `NavQuotes`/`NavContracts`/`NavZaloHub` (check `MainWindow` với user Thợ); Thợ không thấy hàng KPI + khối nhật ký (check T6); nút quản lý mẫu nằm trong Zalo Hub nên Thợ không tới được.
- Trạng thái trống đúng chữ: Hub chưa có nhóm "Chưa có nhóm Zalo nào." + nút "+ Tạo nhóm Zalo"; nhóm chưa có tin (kiểm bằng cách xóa tay tin nhắn của nhóm rồi mở Hub, theo ghi chú handoff) "Chưa có tin nhắn — soạn tin nhắn đầu tiên hoặc bấm 1 mẫu nhắc." (không nút); khối mẫu trống "Chưa có mẫu nhắc nào." + nút "Khôi phục mẫu mặc định".
- Trạng thái lỗi đúng chuẩn nhà: tải nhóm/tin lỗi → giữ tiêu đề màn, hiện lỗi thật, nút "Thử lại" tải lại cả màn (check dùng DB đã đóng để tạo lỗi thật: retry khi DB vẫn hỏng → vẫn lỗi; sửa DB xong → retry tải lại được, nội dung Hub hiện lại); tải KPI lỗi → ẩn hàng KPI, hiện thẻ lỗi + nút "Thử lại" tải lại cả màn; sao chép thất bại → thông báo "Không sao chép được — thử lại." (xem N3 ở §5).
- Không làm trong vòng này: không gửi Zalo thật/webhook/bot (không có code gửi — `ZaloService` chỉ ghi DB); không xóa nhóm Zalo (không có `DeleteGroup` — các kết quả "Xóa nhóm" tìm được đều là nhóm hạng mục báo giá của `QuoteEditView`, code cũ); không placeholder tự điền trong mẫu; không tạo nhóm tự động khi ký hợp đồng; không Zalo Hub trên Web; không giá trị tồn kho.

### Code-review 2 trục — đã sửa, kiểm lại

- **H-1 (Standards): PASS.** 2 chỗ chữ đỏ trong khối Tính nhanh đã sang RedText `#F87171` (5,74:1): dòng lỗi "% hao hụt" và trạng thái "Thiếu …" trong bảng xem trước. Có check WpfSmokeTest mới ("BomView S13 code-review: chu do H-1…") assert cả 2 chỗ dùng đúng màu `RedText` (resource `#F87171` trong `App.xaml`). Nút "Xóa" thành viên trong S16 cũng dùng `RedText` (đã sửa ở T2 theo review).
- **Doc comment mồ côi (Standards): PASS.** `ZaloService.cs`: khối `/// <summary>` V2-14-2 "soạn tin" nay ở đúng `ComposeMessage`, `UseTemplate` chỉ còn khối V2-14-3.
- Không TODO/FIXME/debug còn sót trong code V2-14; không thư viện mới; không số demo.

## 3. Test đã chạy lại độc lập trên VM

- Build solution `--warnaserror`: **0 Warning, 0 Error**.
- `dotnet format --verify-no-changes`: exit 0 (biến môi trường `EnableWindowsTargeting=true`; lưu ý: truyền `-p:EnableWindowsTargeting=true` vào lệnh format sẽ bị hiểu nhầm thành đường dẫn workspace và lỗi — phải dùng biến môi trường).
- **SmokeTest: 263/263 PASS**, exit 0 (log `test-team/evidence/v214/smoketest-v214-20261209.log`). Số 263 không đổi so với 2.0.2 — vòng này không thêm case SmokeTest mới; migration 5 bảng chạy sạch trên DB mới là bằng chứng migration không lỗi cú pháp.
- **DashboardWebProbe: 27/27 PASS**, exit 0 (log `test-team/evidence/v214/dashboard-web-probe-v214-20261209.log`).
- **xUnit: 51/51 PASS, 0 FAIL** bằng harness reflection do phòng tự viết (log `test-team/evidence/v214/xunit-harness-v214-20261209.log`). Đếm `[Fact]` độc lập: 51 — khớp handoff (13 cũ + 12 Zalo + 7 QuickCalc + 3 TemplateUse + 8 ScanReport + 8 DashboardKpi; "12 Zalo" = ZaloServiceTests 5 + ZaloMigrationTests 5 + ZaloGroupDefaultsTests 2).
- **WpfSmokeTest build: 0 Warning, 0 Error; đủ 43 lệnh `Check("`** (23 cũ + 20 mới: T2 6, T3 2, T4 2, T5 4 gồm H-1, T6 2, T7 4). Đã đọc nội dung từng check mới: các check assert đúng chuỗi spec, đúng số thật (không hardcode số tuyệt đối mà đọc từ service), đúng thứ tự/role/lỗi — đặc biệt 2 check T4 hộp báo cáo, 2 check T6 KPI, 4 check T7 lỗi/trống/quyền, 1 check H-1 màu đỏ `#F87171`.

## 4. Chưa kiểm chứng

- **43 check WpfSmokeTest chạy thật trên Windows/máy thật: CHƯA KIỂM CHỨNG trên VM** (WPF không chạy được trên Linux — chỉ build + đọc code + xác nhận check có mặt và nối đúng trong luồng chạy chính). Cần chạy thật trên CI Windows/máy thật khi đóng gói, đặc biệt 2 check T4 hộp báo cáo, 2 check T6 KPI, 4 check T7 lỗi/trống/quyền, 1 check H-1.
- **Xem bằng mắt WPF trên Windows thật: CHƯA KIỂM CHỨNG** — bố cục 3 cột S16, bong bóng tím/hệ thống, hàng KPI 4 thẻ ở DPI 100%/150% và cửa sổ hẹp ~800px, chip "N TV", hộp xác nhận tạo phiếu.
- **Migration/backfill trên DB thật đã có dữ liệu: CHƯA KIỂM CHỨNG** — backfill chỉ được kiểm bằng xUnit trên DB test; DB máy thật của Chủ tịch (nếu đã có phiếu XK tự sinh từ V2-4) sẽ backfill khi mở app lần đầu sau khi cài bản mới — cần đối chiếu `V214.BackfillUnmatchedSlips` sau lần mở đầu.
- Sao chép vào clipboard thật trên Windows: chưa kiểm chứng (headless CI có thể khác máy thật).

## 5. Ghi chú không chặn (N)

- **N1 — `ZaloService` chưa chặn quyền ở tầng service.** Các phương thức đổi dữ liệu của `ZaloService` (tạo nhóm/thành viên, soạn tin, dùng mẫu, quét, lưu báo cáo, quản lý mẫu, bật/tắt quét) không gọi `RequireManager()`, trong khi `QuoteService` có 17 chỗ và `BomService` có 5 chỗ gọi. Hiện tại không có đường nào người dùng Thợ/Giám sát chạm tới được (UI ẩn mục Hub + hàng KPI + khối nhật ký; Web không có endpoint Zalo nào) nên hành vi qua giao diện vẫn đúng — chỉ là thiếu lớp phòng thủ theo đúng quy ước của codebase. Đề nghị bổ sung ở vòng sau, trước khi Zalo Hub có mặt trên Web hay OA/ZNS (V2.1+).
- **N2 — "Thiếu" luôn dùng chữ đỏ.** Spec V2-14-4 ghi "vàng/đỏ theo mức cảnh báo S8" nhưng không định nghĩa ngưỡng vàng/đỏ cho số còn thiếu; đội Code chọn đỏ (`RedText`) cho mọi trường hợp thiếu và check H-1 assert đúng màu này. Chấp nhận được; nếu muốn vàng cho thiếu nhẹ thì cần quyết rõ ngưỡng.
- **N3 — Sao chép thất bại hiện MessageBox, spec ghi "toast".** Chữ thông báo đúng nguyên văn ("Không sao chép được — thử lại."); khác nhau chỉ ở vật chứa (MessageBox thay vì dòng xanh) và đúng quy tắc đã chốt của đội (thành công → dòng xanh, lỗi → MessageBox). Chấp nhận được.
- **N4 — Hai định nghĩa "hôm nay" khác nhau trong vòng.** Quét dùng ngày địa phương (`DateTime.Today`, theo quyết T4) còn KPI 4 đếm quá hạn dùng `DateTime.UtcNow` (theo quyết Giám đốc cho KPI 4 — cùng định nghĩa với BĐ5/BĐ2). Trong khung 00:00–07:00 giờ VN, hai nơi có thể lệch nhau 1 ngày. Cả hai đều làm đúng quyết đã duyệt của mình; code đã ghi chú rõ. Nếu muốn thống nhất thì cần quyết mới, không sửa trong vòng này.
- **N5 — Quét không chống trùng.** Bấm nút quét 2 lần sẽ soạn 2 bộ nháp cho cùng 1 việc quá hạn — spec không yêu cầu chống trùng, Giám đốc đã ghi nhận trong handoff. Để vòng sau nếu cần.

## 6. Đối chiếu luồng (ngắn)

Vòng này đi đúng trọn bộ luồng đã chốt: grill (8 quyết ở V2-14-0, trả lời grill-me vòng 1) → spec (V2-14 đủ 7 mục con trong `THIET-KE-UI.md`) → tickets (7 file Taskr ở `code/.taskr/tasks/`, có blocking edges, trạng thái `done` sau khi Giám đốc xác nhận từng ticket) → implement TDD (51 test xUnit + 20 check WpfSmokeTest mới ở đúng seam từng ticket) → code-review 2 trục (H-1 + doc comment, đã sửa) → handoff (`HANDOFF-v214-viec-90.md`, đủ bảng ticket + kiểm chứng cuối vòng + quyết đã duyệt + ghi chú cho kiểm thử). Hai cổng đứng ngoài luồng (Giám đốc duyệt + Kiểm thử độc lập) đều đã chạy: Giám đốc xác nhận cả 7 ticket, phòng kiểm thử bàn giao báo cáo này.

## 7. Bằng chứng kèm theo

- `test-team/evidence/v214/baseline-202/` — 13 file gốc ở commit `786b5127` (2.0.2) đã tải về để đối chiếu diff.
- `test-team/evidence/v214/smoketest-v214-20261209.log` — SmokeTest 263/263.
- `test-team/evidence/v214/dashboard-web-probe-v214-20261209.log` — DashboardWebProbe 27/27.
- `test-team/evidence/v214/xunit-harness-v214-20261209.log` — xUnit 51/51.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 09/12/2026.*
