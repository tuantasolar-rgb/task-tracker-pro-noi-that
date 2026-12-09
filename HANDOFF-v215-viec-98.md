# Handoff — Việc 98: Code vòng spec viết lại V2-15 — Phòng Code

- **Ngày:** 09/12/2026
- **Phạm vi:** Hạng 1–15 + bảng 96-1–96-11 + D1–D5 theo spec viết lại `THIET-KE-UI-V2-15.md` (531 dòng, Giám đốc duyệt 10:35 ngày 09/12/2026). Hạng 16–20 KHÔNG code.
- **Trạng thái:** Code xong toàn bộ 13 ticket (T1–T13), đã qua code-review 2 trục + sửa hết lỗi review tìm ra trong phạm vi vòng. Chỉ trên đĩa, **không đẩy `main`**, không sửa workflow, không tự ship.
- **Repo:** `tuantasolar-rgb/task-tracker-pro-noi-that`, code tại `~/workspace/task-tracker-pro-noi-that/code/`.
- **Bản chẻ:** 13 ticket Taskr tại `code/.taskr/tasks/2026-12-09-v215-t1-*.md … t13-*.md`, Giám đốc đã duyệt kèm 4 quyết (xem §4).

## 1. Đã làm (theo ticket)

| Ticket | Nội dung | Trạng thái |
|---|---|---|
| T1 | Migration: bảng Notifications + cột ChecklistItems.Weight + đổi công thức % checklist sang có trọng số + NotificationService CRUD | done |
| T2 | Hệ thống v3: theme sáng mặc định (tối tùy chọn), RedText theo theme, bo 12px, thang chữ 13/14/16/22, CompactButton/TextButton 32px, helper hàng lọc chung §A6, J11 3 hộp thoại, script kiểm tương phản | done |
| T3 | Khung chung: 1280×720, top bar 56px chừa chỗ chuông, sidebar 5 nhóm, màn mở mặc định theo vai trò | done |
| T4 | S0/S1/S2/S5 + TaskRow chung + Kanban 4 cột | done |
| T5 | S3/S4/S6 (xóa đúng nhóm "Cầu nối ERP cũ (P3)", giữ nhóm "Dữ liệu mẫu") | done |
| T6 | S7/S8/S9/S10 | done |
| T7 | S11/S12/S13/S14/S15 (S12 E1 hạng cao nhất nhóm code) | done |
| T8 | D1 nhắc tự động R1–R5 + chuông + badge + panel 360px | done |
| T9 | D2 kế hoạch/thực tế (BĐ5 + S4) | done |
| T10 | D5 Table / Eisenhower / Workload (ngưỡng Workload đặt nhóm "Chung" trong S6) | done |
| T11 | D3 xem trước báo cáo + S16 (theo J11 + luồng xem trước) | done |
| T12 | Web H1–H6 | done |
| T13 | Rà soát cuối vòng: quyền, trống/lỗi, quét tĩnh, tương phản, đối chiếu §H-1→§H-12, WpfSmokeTest | done |

## 2. Kiểm chứng cuối vòng (09/12/2026, VM Linux — sau sửa lỗi code-review)

- Build toàn solution: **0 Warning / 0 Error** (kể cả build riêng WpfSmokeTest + DashboardWebProbe, 2 project này không nằm trong `.sln`).
- `dotnet format --verify-no-changes --no-restore`: **exit 0** (chỉ cảnh báo đã biết "Required references did not load for TaskTrackerPro.Wpf" trên Linux).
- xUnit qua harness: **152 pass, 0 fail** (1 tiến trình; 151 trước vòng sửa + 1 test mới % S4 ở vòng sửa, xem §8). Test mới vòng này: 91 test (V215T1 17, T4 7, T6 4, T7 2, T8 19, T9 11, T10 26, ThemeSettings 5, review-fixes 5) + 60 test cũ.
- SmokeTest: **263 PASS, 0 FAIL**. DashboardWebProbe: **27/27 PASS**.
- WpfSmokeTest: **51 check** (43 cũ + 8 mới T13: 6 gốc + chuông/panel T8 + xem trước D3/S16 768px T11 — thêm 2 ở vòng sửa theo yêu cầu Giám đốc, xem §8), build 0/0 trên Linux, **chưa chạy thật** (WPF cần Windows) — chờ Kiểm thử độc lập.
- Quét tĩnh (grep = 0): nhóm P3 trong S6; "S12" trong ContractsView; `#EF4444` làm chữ phía WPF (kể cả qua resource `Red`); `FontSize 12/15` trong WPF; `font-size:12px` trong Web; emoji 🔔 trong nút; token chết Web đã xóa (H6).
- Tương phản: script `tools/check_contrast.py` **28/30** ở mức token (2 cặp token spec FAIL, xem §6.1); **chip live đã đạt ≥ 4,5:1** sau sửa (xem §3).

## 3. Code-review 2 trục (làm sau T13, trước handoff)

### Trục Standards — 1 CHẶN + 5 NÊN SỬA, đã xử lý

1. **C-1 (CHẶN) — `SetChecklistWeight` thiếu guard quyền:** thợ đổi được trọng số checklist của việc không phải của mình. Đã sửa theo đúng mẫu `SetChecklistDone` (tra TaskId → `RequireCanContribute`); thêm test xUnit (đỏ trước, xanh sau).
2. **N-1 — Công thức % checklist lặp 3 chỗ** (`TaskService.cs` GetTask / hằng TaskSelect / hằng PercentOrderExpr): đã rút thành 1 hằng SQL dùng chung.
3. **N-2 — `NotificationEngine.Run()` nuốt lỗi từng quy tắc không ghi log:** đã thêm `LastErrors`, ghi qua `LogStartupError` ở timer + lúc mở app; 1 quy tắc lỗi vẫn không chặn quy tắc khác.
4. **N-3 — ZaloService không có kiểm quyền tầng service:** KHÔNG sửa vòng này (N1 việc 90 dặn bổ sung trước khi Zalo Hub lên Web/OA/ZNS ở V2.1+; thêm guard service có thể vỡ test hiện tại). Hiện chỉ chặn bởi guard UI T13 + sidebar ẩn; không có caller nào ngoài ZaloView/ZaloDialogs. Để Giám đốc quyết vòng sau.
5. **N-4 — Tương phản 2 cặp token:** xem §6.1.
6. **N-5 — Đọc Quote/Bom ở tầng service không chặn vai trò (chỉ ghi mới chặn):** KHÔNG sửa vòng này (cùng lý do N-3; đã có backstop WebApi `RequireManagerViewer` 403 + guard UI T13). Để Giám đốc quyết vòng sau.
7. Ghi chú (không sửa): `BridgeExport` chết (0 caller); `KanbanColumns` dùng `.First()`; "hôm nay" tính bằng UTC lệch giờ VN ~7 tiếng buổi sáng (quy ước sẵn của codebase); cap `PageSize = 1000` ở engine nhắc; `long.Parse` ở `Quadrant_Drop`; trùng lặp cũ từ V2-14 (`ZaloService.ListAllProjectTasks` vs `DashboardService.ListAll`); literal layout trong code-behind.

### Trục Spec — đối chiếu hạng 1–15 + D1–D5 + bảng 96-1–96-11 + §H-1→§H-12

- **ĐÚNG phần lớn hạng 1–15 + D1–D5**; hạng 16–20 xác nhận không có code lọt vào (grep `ThuChi|DoanhThu|NganSach|Budget`, `MauDuAn|ProjectTemplate`, `BaoHanh|warranty` = 0; `CreateProjectFromQuote` chỉ gọi từ nút bấm tay, không trigger tự động khi duyệt).
- **96-6 / 96-9 / 96-10 / 96-11: ĐÚNG toàn bộ** (tra `NGHIEN-CUU-LAI-95.md §4` sau review): 96-6 J2 (4 tiêu đề `Margin(16,0,16,4)`); 96-9 B1/B2/B4; 96-10 I6/I7/I9/F1/C3/C4; 96-11 J4/J11/J13/J12/J7/J10/J8/J5/I2/I3.
- **2 mục bắt buộc sửa trước khi giao Kiểm thử — ĐÃ SỬA:**
  1. **Tương phản chip theme sáng:** chip trạng thái S11/S14/S8 dùng nền alpha 0x33 + chữ token, đo trên nền live thật chỉ 3,72–4,44:1. Đã đổi chữ chip sang sắc tối riêng cùng hue (KHÔNG đổi định nghĩa token): đỏ `#B91C1C` **4,99:1**, cyan `#155E75` **6,02:1**, vàng `#854D0E` **5,89:1**, xanh lá `#166534` **5,99:1**, xám `#475569` **6,95:1**. Lưu ý: màu gợi ý ban đầu (#0E7490 cyan 4,44:1, #A16207 vàng 4,24:1, #15803D xanh lá 4,22:1) KHÔNG đạt trên nền alpha nên worker đã đậm thêm 1 nấc. Theme tối giữ token `*Text` (4,59–5,05:1, đều đạt).
  2. **Web còn `#EF4444`/`#06B6D4` làm màu chữ** (`app.js`: cờ Trễ BĐ5 + ghi chú meta): đã đổi sang đỏ `#B91C1C` **6,47:1**, cyan `#0E7490` **5,36:1** trên nền trắng.
  3. **Badge chuông** trắng trên `#EF4444` = 3,76:1 → nền badge `#B91C1C` = **6,47:1** (ghi rõ trong ticket: Giám đốc xác nhận lại màu khi duyệt vì spec §D1 ghi "nền đỏ").
- **Phát hiện thêm sau sửa (chưa sửa — ngoài danh sách giao):** `ViewHelper.StatusChip` dùng cùng mẫu nền alpha 0x33 + chữ token nên cũng dưới 4,5:1 ở theme sáng (cyan 4,44 / vàng 4,32 / xanh lá 4,22). Chip loại S12 đã kiểm: dùng nền đặc nên đạt (5,15:1 / 4,79:1), không cần sửa.
- **§H-1 / §H-2 / §H-8 / §H-9 / §H-10 / layout 7 tab Web (H-11): CHƯA KIỂM ĐƯỢC trên VM** — chỉ kiểm bằng mắt trên Windows thật (xem §5).

## 4. Quyết Giám đốc đã áp đúng trong vòng

1. **J11 vs §D3 (T11):** theo J11 — [Sao chép để gửi][Sửa lại], nút chính trước, áp mọi hộp thoại.
2. **R1 "07:00" (T8):** nhịp hằng ngày nhờ chống trùng 1/ngày (lần quét đầu trong ngày tạo thông báo), KHÔNG hẹn giờ tường 07:00.
3. **Luồng D3 (T11):** xem trước thay cho lưu thẳng (soạn → xem trước → sao chép + lưu Draft).
4. **Ngưỡng Workload (T10):** đặt nhóm "Chung" trong S6.
5. **J14 (T5):** xóa nhóm "Cầu nối ERP cũ (P3)" + 2 nút JSON; nhóm "Dữ liệu mẫu" GIỮ NGUYÊN, không xóa.
6. **Q1/Q2/Q3 (việc 96):** theme sáng mặc định, giữ tối tùy chọn; bo góc thẻ 12px; giữ OxyPlot MIT cho S7.

## 5. Ghi chú cho Kiểm thử độc lập (khi vào việc kiểm)

- Nghiệm thu vòng theo §H-1→§H-12 cuối spec `THIET-KE-UI-V2-15.md`.
- WpfSmokeTest (51 check) chỉ build trên Linux — chạy thật trên Windows để xác nhận UI, đặc biệt: 8 check mới T13 (guard quyền S12/S13/S16, Kanban 4 cột, S1/S2 chế độ xem, S12 tiêu đề cột, S16 1 nút chính, S3 chip ×N, chuông + panel T8, hộp xem trước D3 + S16 768px T11), Table/Eisenhower/Workload (T10), BĐ5 2 thanh + S4 vạch kế hoạch (T9), S12 vừa 1.000px (T7).
- **Chỉ kiểm được bằng mắt trên Windows thật:** H-1 (không nút nào bị cắt ở 1280×720, 1366×768), H-2 (đúng 1 nút chính/màn — lưu ý: nút chế độ đang chọn ở S1/S2/S11 cũng dùng style PrimaryButton nên nhìn thấy 2 nút tím, xem §6.4), H-8 (S12 đo render thật), H-9 (Kanban kéo-thả), H-10 (S16 ô nhập ở màn 768px), layout 7 tab Web H-11 (T12 thêm `max-width:calc(25% - 6px)` ngoài chữ spec để đạt đúng kết quả spec — chưa đo bằng trình duyệt thật).
- Chạy full xUnit trên máy rảnh nếu còn gặp segfault flaky của harness (đã gặp ở nhiều ticket: crash native ở điểm khác nhau, 0 FAIL; chạy theo class đều pass).
- Vòng đóng gói tiếp theo (sau việc 98 + Kiểm thử đạt): thay Inno bằng **stub + setup.bat** theo quyết Trần 10:47 ngày 09/12/2026; quy trình kiểm chứng bộ cài giữ nguyên (receipt, SHA256, đủ file, Kiểm thử độc lập kiểm chứng trước khi trình).

## 6. Điểm còn mở — cần Giám đốc chốt (đã xác nhận lại bằng code)

### 6.1 Tương phản token spec (script 28/30 — KHÔNG tự đổi token)

- RedText `#DC2626` trên nền chip đỏ `#FEF2F2` = **4,41:1** (< 4,5:1). Chip live đã đạt bằng sắc tối riêng (§3), nhưng cặp token vẫn FAIL.
- TextSub `#64748B` trên nền cột Kanban `#EDEFF2` = **4,13:1**. Chỗ dùng thật đã đổi sang TextMain (I7 + số việc cột + tiêu đề nhóm giai đoạn) nên FAIL chỉ còn ở mức token.
- 2 checkbox tương phản trong ticket T13 để trống có chủ ý vì script 28/30.

### 6.2 D1 nhắc tự động (T1/T8)

- **R2 "quá 2 ngày" (ticket, đã làm — `NotificationEngine.WaitingDays = 2`) vs "quá 3 ngày" (bảng §D1 spec + `GetReminders` cũ).** Đổi 1 hằng + 2 test biên nếu muốn 3 ngày.
- **R1 không hẹn giờ 07:00** (chỉ chạy khi mở app + mỗi 60 phút). Giám đốc chốt có cần đúng 07:00 không. (Lưu ý ngoài vòng: tài liệu ERP việc 99 đề xuất thêm nhịp 17:30 — giữ cả hai nhịp hay không là quyết của Chủ tịch ở §3 tài liệu đó, không thuộc vòng này.)
- **HasToday dedupe theo Kind + RelatedId, KHÔNG theo tài khoản** (theo lưu ý T1: engine gọi HasToday 1 lần trước khi tạo cho cả 2 người nhận R1). Nếu muốn dedupe theo từng tài khoản thì T8 cần thêm tham số userId.

### 6.3 Các lệch ticket-vs-spec (code làm đúng ticket, ticket viết khác spec)

- **T3:** vai trò Giám sát mở Dashboard; nếu muốn Giám sát mở S0 thì đổi 1 dòng `DefaultScreen.ForRole` + test. Đổi tài khoản bằng UserPicker giữa chừng không tự chuyển màn mặc định (chỉ áp lúc mở app).
- **T4:** tên 4 cột Kanban làm theo bảng §C (Chuẩn bị/Sản xuất/Thi công/Hoàn thiện & bàn giao) vì tên giai đoạn trong ticket (Chờ làm/Đang làm/…) không tồn tại trong code — Stage thật là 8 giai đoạn thi công. Muốn cột theo trạng thái việc thì cần đổi cả model.
- **T4 (lệch chữ nhỏ):** B4 số "Hôm nay" dùng TextSub (spec: màu chữ chính); I5 placeholder "Tìm theo tiêu đề, mã việc, tên thợ…"; dòng mô tả §B4 S0/S7/S4 theo chữ ticket; EmptyText S0 "Bấm + Mới để thêm." nhưng nút thật là "+ Tạo việc nhanh"; trống S2 "Chưa có việc nào."; "Chờ lâu nhất N ngày" tính từ `UpdatedAtUtc` (DB không có mốc vào chờ nghiệm thu).
- **T5:** S4 khối "Việc đang tắc" đã đổi thành chỉ liệt kê việc quá hạn (spec: "việc tắc trước. Giữ."); "Chờ lâu nhất {N} ngày" tính theo hạn (DB không lưu thời điểm gửi nghiệm thu); S4 trống không có nút "Tạo việc đầu tiên" (spec có; S4 không có sẵn luồng tạo việc); class `BridgeExport` còn đó nhưng 0 caller.
- **T6:** S8 khối Cần mua ẩn hẳn khi trống (spec có câu "Không có mã nào cần mua." — 2 cách đọc mâu thuẫn trong cùng dòng spec); S9 câu trống theo ticket ("Chưa có phiếu nào.") khác spec ("Chưa có phiếu kho nào."); KPI TabIndex đã dời chuỗi sau (BĐ1–BĐ6 → 13,14,15,16,22,28; BĐ4 → 17–21; BĐ5 → 23–27; nhật ký giữ 30+).
- **T7:** cột 110 S12 là cột **Loại**, spec ghi "% hao hụt" là **nhầm nhãn** (`QuoteItem` không có trường % hao hụt; % hao hụt nằm ở dòng BOM, S13). Thêm cột % hao hụt thật = đổi model + migration, ngoài phạm vi. Chip loại dòng chỉ hiện khi báo giá đã khóa (lúc Nháp vẫn là ComboBox). Nút "Tạo hợp đồng" ở trạng thái trống S14 chưa làm (cần picker chọn báo giá đã duyệt — tính năng mới).
- **T9:** % thực tế cờ Trễ khác nhau giữa S4 (việc xong / TỔNG việc, tính cả Hủy) và BĐ5 (không tính Hủy). Một dự án có việc Hủy có thể Trễ ở S4 mà không Trễ ở BĐ5. Giám đốc quyết có đổi S4 sang công thức BĐ5 không.
- **T10:** ánh xạ kéo-thả Eisenhower Q3→Thường, Q4→Thấp (spec không ghi rõ); việc không gấp kéo sang Q1 → Cao nhưng sau Refresh về lại Q2 (hệ quả tất yếu của luật, không phải lỗi); Workload theo dự án đang chọn (muốn toàn công ty thì sửa 1 chỗ ở `RenderWorkload`); hàng Workload gồm mọi người đang hoạt động (kể cả Giám sát; spec §D5 ghi "thợ + quản lý").

### 6.4 Điểm mới từ T13 / review

- **§H-2 "1 nút chính" vs mẫu chuyển chế độ:** nút chế độ đang chọn ở S1/S2/S11 cũng dùng style PrimaryButton → nhìn thấy 2 nút tím/màn. Giám đốc chốt có tính nút chế độ đang chọn là "nút chính" thứ hai không.
- **Màu trục biểu đồ OxyPlot hardcode tông tối** (`AxisText #C6CBD8`, 1,62:1 nếu nền sáng) — hỏi Kiểm thử độc lập.
- **`ViewHelper.StatusChip` còn dưới 4,5:1 ở theme sáng** (cyan 4,44 / vàng 4,32 / xanh lá 4,22) — phát hiện sau đợt sửa chip, chưa sửa.
- **Web còn ~29 biến CSS 0 lượt `var()`** (VD `--z-*`, `--ease-*`, `--text-xs…`) ngoài phạm vi H6 — Giám đốc quyết có làm ticket dọn tiếp không.
- **Token tím nhạt Web `--purple-soft` là token riêng của Web**, WPF không có token tương ứng.
- **T2 thêm token ngoài spec:** `PrimaryText` tối `#A78BFA` (5,84:1) vì `#7C3AED` làm chữ trên nền tối chỉ 2,79:1.

## 7. File đã đổi trong vòng (để đối chiếu, không đẩy main)

- Core (mới): `NotificationEngine.cs`, `NotificationService.cs`, `KanbanColumns.cs`, `Eisenhower.cs`, `Workload.cs`, `DefaultScreen.cs`, `ThemeSettings.cs`, `QuoteItemRowLayout.cs`. Core (sửa): `AppDb.cs`, `Models.cs`, `TaskService.cs`, `DashboardService.cs`, `GanttService.cs`, `AppSettings.cs`, `TaskFilter`/`TaskService.UpdatePriority`.
- WPF: `App.xaml` + `App.xaml.cs` (theme + engine nhắc), `MainWindow.xaml/.cs` (khung chung + chuông), `ViewHelper.cs`, `Themes/LightTheme.xaml` + `DarkTheme.xaml`, toàn bộ Views S0–S16 (xem từng ticket), `ZaloDialogs.cs` (PreviewReportDialog mới).
- Web: `wwwroot/styles.css` (H1–H6) + `wwwroot/app.js` (màu chữ cờ/meta sau review).
- Test: `V215T1MigrationTests`, `ThemeSettingsTests`, `DefaultScreenTests`, `V215T4KanbanColumnsTests`, `V215T6NeedsToBuyTests`, `V215T7QuoteItemRowTests`, `V215T8NotificationEngineTests`, `V215T9PlanVsActualTests`, `V215T10ViewModesTests`, `V215T13ReviewFixesTests` (mới); `WpfSmokeTest/Program.cs` (51 check).
- Ticket: `code/.taskr/tasks/2026-12-09-v215-t*.md` (T1–T13, đều `done`).

**Lưu ý về việc 92 (đóng gói 2.1.0, đang chạy song song):** vòng này chỉ code V2-15 trên đĩa, không động vào việc đóng gói 2.1.0. CI lần 7 của việc 92 (commit fix6 `7a9baf2e`) vẫn đang được agent giám sát poll riêng; kết quả CI lần 7 và bộ cài 2.1.0 báo cáo riêng, không nằm trong handoff này.

## 8. Vòng sửa theo yêu cầu Giám đốc sau kiểm chứng (09/12/2026)

Giám đốc kiểm chứng độc lập handoff trên (build 0/0, format 0, xUnit 151/151, SmokeTest 263/263, probe 27/27, 13/13 done) nhưng CHƯA CHẤP NHẬN — 1 thiếu sót lớn + 7 sửa nhỏ. Đã sửa đủ 8 mục, chỉ trên đĩa, không đẩy main.

**Đính chính số check:** handoff cũ ghi "50 check (44 cũ + 6 mới)" là SAI ở gốc cũ — gốc cũ đúng là **43**, tổng trước vòng sửa là **49** (43 + 6 T13). Giám đốc đếm được 43 vì lúc kiểm chứng, đĩa đang tạm giữ file fix7-only 43 check (Phòng đổi tạm để đẩy fix7 việc 92 mà không báo trước — đã nhận lỗi; quy tắc đứng mới: đổi tạm file phải báo Giám đốc trước kèm giờ đổi/khôi phục; khôi phục 12:50:09, kiểm lại đủ 49).

**(1) Thêm 2 check mới T13 (thực sự chưa có):** (a) chuông + panel thông báo T8 — `Program.cs:2171` (tạo thông báo qua NotificationService, bấm chuông, assert panel + badge); (c) hộp xem trước D3 + S16 vừa màn 768px T11 — `Program.cs:2218` + driver mới `DrivePreviewReportDialog` (`Program.cs:706`, khung 320px + bong bóng 13px + J11 [Sao chép để gửi][Sửa lại], `ShowDialog()` trả `false`). Giới hạn: phần 768px chỉ đo với nhóm trống mới tạo. Tổng sau khi thêm: **51 check (43 cũ + 8 mới T13)**. Driver mới theo quy tắc sau run #37/#38 (xem dưới) — KHÔNG gọi `CloseOpenWindows` bắn-quên; chờ `Closed` của đúng instance 10s.
**(2)** R2 `WaitingDays` 2 → 3 (`NotificationEngine.cs:17-19`) + 2 test biên đổi sang 3 ngày. **(3)** `ViewHelper.StatusChip` sắc tối riêng cùng hue (cyan #155E75, vàng #854D0E, xanh lá #166534, xám #475569; không khai đỏ vì không trạng thái nào map đỏ), token không đổi. **(4)** OxyPlot AxisText theo theme (`DashboardView.xaml.cs:51-74`, sáng dùng token `TextMain`, tối giữ #C6CBD8). **(5)** S4 % theo công thức BĐ5 (`TaskService.GetProjectStats` không tính Hủy; test mới `ProjectStats_Percent_ExcludesCancelledTasks`: 1 xong/1 mở/1 hủy → 50%). **(6)** S8 hiện "Không có mã nào cần mua." thay vì ẩn khối. **(7)** S9 → "Chưa có phiếu kho nào." **(8)** S0 → "Bấm + Tạo việc nhanh để thêm."

**Các mục §6 đã sửa xong ở vòng này:** §6.1 (StatusChip — chip live đạt; 2 cặp token vẫn 28/30 theo quyết giữ token); §6.2 R2 (đã 3 ngày); §6.3 T9 S4 % (đã theo BĐ5), T6 S8/S9 (đã đúng chữ spec), T4 S0 (đã khớp nút); §6.4 StatusChip (đã sửa). **Quyết Giám đốc cho các điểm mở còn lại (ghi nhận, không sửa):** §H-2 segmented control; token 28/30 giữ nguyên; R1 giữ nhịp hằng ngày; T3 Giám sát → Dashboard; T4 tên cột theo bảng §C; T7 cột 110 là "Loại" (errata spec); N-3/N-5 hoãn V2.1+; badge chuông #B91C1C xác nhận; PrimaryText chấp nhận; ~29 biến CSS chết để vòng sau; HasToday dedupe giữ nguyên; T5 proxy quá hạn; T5 thiếu nút "Tạo việc đầu tiên"; T6 TabIndex; T10 Eisenhower Q3→Thường/Q4→Thấp; T10 Workload theo dự án + gồm Giám sát; T7 chưa có nút "Tạo hợp đồng"; T4 lệch chữ nhỏ; BridgeExport chết để nguyên. (Chi tiết đầy đủ trong ticket T13, mục "Sửa theo yêu cầu Giám đốc".)

**Quy tắc driver mới (gốc treo run #37/#38):** `CloseOpenWindows` BeginInvoke bắn-quên đóng nhầm hộp mở sau → treo 5 phút. Driver đóng hộp PHẢI đóng đúng hộp đã lái + chờ sự kiện `Closed` của đúng hộp đó (timeout 10s, hết hạn FAIL gọn). Driver mới `DrivePreviewReportDialog` đã theo quy tắc này; các driver cũ trên đĩa vẫn dùng `CloseOpenWindows` — fix8 sửa chúng trên bản fix7 của main (tách riêng khỏi file đĩa V2-15, để merge không lệch).

**Kiểm chứng vòng sửa (09/12, VM Linux — số liệu thật):** build 0/0; format exit 0; xUnit **152 pass, 0 fail** ([Fact] = 152); SmokeTest **263 PASS**; probe **27 PASS**; WpfSmokeTest build 0/0 + **`grep -c 'Check("'` = 51**. Chi tiết trong ticket T13.

## 9. Vòng sửa việc 104 — sửa 8 điểm chặn F1–F8 (Kiểm thử việc 100 CHƯA ĐẠT)

Giám đốc chấp nhận đánh giá Phòng Nghiên cứu việc 102 (`DANH-GIA-F1-F8-V2-15.md`, 151 dòng: 7/8 lỗi thật, F4 lệch chữ spec) và giao sửa theo đúng quyết đã chốt. Đã sửa đủ 8 mục, chỉ trên đĩa, không đẩy main, không sửa spec V2.1. Ticket: `code/.taskr/tasks/2026-12-09-v215-viec-104-sua-f1-f8.md` (`done`).

- **F1** badge "N TV": bỏ nền fill, viền outline kiểu GitHub Primer (`ZaloView.xaml.cs:164-168`, `BorderBrush = CardBorder`); chữ TextSub trên nền thẻ trắng 4,76:1 (đạt H-3); cặp màu bổ sung vào `tools/check_contrast.py:24`.
- **F2** S16: thêm `ScanHint` đúng câu spec (`ZaloView.xaml:81`, `ZaloView.xaml.cs:225`), hiện khi nhóm đang mở chưa bật quét.
- **F3** "Xem tất cả": filter `"attention"` (quá hạn HOẶC chờ nghiệm thu) + `SetFilter` (`TodayView.xaml.cs:67-68,87`); nút gọi sau `Show("Today")` (`MainWindow.xaml.cs:215`).
- **F4** S1: thêm 3 cột sắp xếp Tiêu đề/Dự án/Người (`TaskService.cs:24` enum + ORDER BY theo tên hiển thị, không theo Id; `TaskListView.xaml.cs:226-228`); 3 test xUnit mới.
- **F5** S6: `WebApi.IsRunning` (`WebApi.cs:52`); dòng "Web thợ (LAN): http://localhost:8080 — đang chạy/dừng" (`SettingsView.xaml.cs:50`).
- **F6** trạng thái lỗi 4 màn theo mẫu §A7: S0 panel lỗi inline + try/catch (`TodayView`); S3 `_task is null` xóa Body + lỗi + "Thử lại" về S1 (`TaskDetailView.xaml.cs:32-36`); S14 panel lỗi inline + try/catch (`ContractsView`); S12 `SaveErrorText` RedText, catch ghi vào đó, giữ dữ liệu (`QuoteEditView.xaml.cs:549-554`).
- **F7** S7 tách 2 trạng thái: `HasProjects` từ `DashboardService` (`DashboardService.cs:81,233`); chưa có dự án → "Tạo dự án đầu tiên" mở S4, đã có dự án → "+ Tạo việc đầu tiên" mở Edit (`DashboardView.xaml:67-68`, `.xaml.cs:188-190,926`); 1 test xUnit mới.
- **F8** S14: "Chưa có đợt thanh toán nào." khi không có đợt (`ContractsView.xaml.cs:271`).

**Kiểm chứng vòng sửa (09/12, VM Linux — số liệu thật):** build 0/0; build WpfSmokeTest + DashboardWebProbe 0 lỗi; format exit 0; xUnit **156 pass, 0 fail** ([Fact] = 156 = 152 + 4 test mới); SmokeTest **263 PASS, 0 FAIL**; probe **27 PASS**; WpfSmokeTest build 0/0 + `grep -c 'Check("'` = **51**; contrast **28/30** (2 cặp token đã biết, không đổi); kiểm bằng mắt F1–F8 khớp code; marker "việc 104" = 23 vị trí / 19 file. Giới hạn: WPF không chạy thật được trên Linux — giao diện chỉ kiểm bằng mắt qua code, Kiểm thử kiểm lại trên máy Windows thật. Không điểm nào trong đánh giá việc 102 sai trên đĩa.

**Phát hiện thêm ngoài phạm vi (chưa sửa):** hàng nhóm đang chọn nền hardcode `#2A2F3F` (tối) ở cả 2 theme — theme sáng chữ badge TextSub trên nền đó chỉ 2,8:1 (cả hàng cùng chịu); cần Giám đốc quyết màu nền hàng đang chọn theo theme.

## 10. Vòng sửa việc 108 — nền hàng nhóm đang chọn theo theme (phát hiện thêm từ việc 104)

Giám đốc chấp nhận việc 104 và QUYẾT SỬA NGAY điểm phát hiện thêm: GroupRow đặt nền hàng đang chọn hardcode `#2A2F3F` ở cả 2 theme — theme sáng TextSub chỉ 2,8:1, TextMain ~1,35:1, cả hàng gần như không đọc được. Đã sửa xong, chỉ trên đĩa, không đẩy main, không sửa spec V2.1. Ticket: `code/.taskr/tasks/2026-12-09-v215-viec-108-nen-hang-dang-chon.md` (`done`).

- **Token `SelectedBg`**: sáng `#F8FAFC` (tông nhạt nhất còn giữ TextSub ≥ 4,5:1 — TextSub 4,55:1, TextMain 17,06:1; mọi tông đậm hơn đều rớt: `#F1F5F9` 4,34:1 · `#F5F3FF` 4,34:1 · `#EDEFF2` 4,13:1); tối giữ `#2A2F3F` (TextMain 12,09:1, TextSub 8,20:1). Thêm vào cả 2 file theme (`LightTheme.xaml:38`, `DarkTheme.xaml:31`).
- **GroupRow dùng token** (`ZaloView.xaml.cs:197-201`): `Background = selected ? Resources["SelectedBg"] : Resources["CardBg"]` — hết hardcode nền hàng (hardcode `0x2A2F3F` còn lại duy nhất ở `DashboardView.xaml.cs:51` là `GridLine` OxyPlot, không phải nền chữ — ngoài phạm vi, để nguyên). Không đổi màu chữ (đã dùng token theme).
- **Script tương phản** (`tools/check_contrast.py`): bổ sung 2 cặp `("TextMain", "SelectedBg")` + `("TextSub", "SelectedBg")` — cả 2 ĐẠT ở cả 2 theme; tổng nay **30/32** (2 cặp FAIL còn lại đúng 2 cặp đã biết từ trước, không thêm FAIL mới).

**Kiểm chứng vòng sửa (09/12, VM Linux — số liệu thật):** build 0/0; build WpfSmokeTest + DashboardWebProbe 0 lỗi; format exit 0; xUnit **156 pass, 0 fail** ([Fact] = 156, không đổi — vòng này không thêm test); SmokeTest **263 PASS, 0 FAIL**; probe **27 PASS**; WpfSmokeTest build 0/0 + `grep -c 'Check("'` = **51**; contrast **30/32**; tỉ lệ tính lại độc lập bằng công thức WCAG khớp script (vấn đề cũ: TextSub 2,80:1, TextMain 1,34:1 trên `#2A2F3F` ở theme sáng); kiểm bằng mắt token + GroupRow khớp code; marker "việc 108" = 4 vị trí. Giới hạn: WPF không chạy thật được trên Linux — giao diện chỉ kiểm bằng mắt qua code, Kiểm thử kiểm lại cùng việc 104 trên máy Windows thật (việc 106). Lưu ý: token sáng `#F8FAFC` đạt 4,55:1 — biên mỏng (0,05 trên ngưỡng) nhưng là hệ quả bắt buộc của toán học (TextSub trên trắng chỉ 4,76:1); script kiểm lại sau mỗi lần đổi token nên không tái diễn âm thầm.
