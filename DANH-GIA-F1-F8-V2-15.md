# KIỂM CHỨNG 8 ĐIỂM CHẶN F1–F8 — VIỆC 102

- **Nguồn:** báo cáo Kiểm thử độc lập `test-team/BAO-CAO-KIEM-THU-V2-15-20261209.md` (việc 100, kết luận CHƯA ĐẠT); spec `THIET-KE-UI-V2-15.md` (531 dòng, duyệt 10:35 09/12/2026).
- **Phương pháp:** trích nguyên văn spec từng điểm (ghi số dòng spec) → kiểm chứng claim bằng code trên đĩa (đọc trực tiếp file/dòng báo cáo nêu + grep toàn `src/`) → tính lại tỉ lệ tương phản bằng công thức WCAG (tự chạy, không lấy số báo cáo) → kết luận lỗi thật / hiểu sai spec / không cần sửa, kèm cách sửa gợi ý.
- **Trạng thái đĩa lúc kiểm (13:3x 09/12/2026):** mọi số dòng báo cáo nêu đều khớp đúng trên đĩa hiện tại (F1:167, F3:211-214, F4:258-280, F5:48, F6 S3:32, F6 S12:550-551, F7:65-68/917). Mtime các file Views 11:25–12:59 giờ VN ngày 09/12 — tức trạng thái code tại thời điểm báo cáo, không có lệch đĩa/báo cáo nào. (Bài học việc 98: đã kiểm mtime trước khi kết luận; vụ đổi tạm Program.cs fix7-only 12:39–12:56 chỉ chạm WpfSmokeTest, không chạm các file Views/Core dùng ở đây.)
- **So sánh đối thủ:** `DANH-GIA-F1-F8-DOI-THU.md` (87 dòng, nguồn kiểm 09/12/2026) — dùng cho F1 (badge chữ nhỏ: GitHub Primer Label, Material Design) và F4 (sắp xếp cột: ClickUp, Material Design, IBM Carbon/Polaris/Atlassian); chi tiết đã chèn vào §F1/§F4.
- **Chỉ đánh giá F1–F8.** Các ghi chú không chặn N1–N11 trong báo cáo để vòng polish sau, không đánh giá ở đây.

## Kết luận tóm tắt

| # | Điểm | Kết luận | Mức độ |
|---|---|---|---|
| F1 | Badge "N TV" tương phản 3,86:1 theme sáng | **Lỗi thật — cần sửa** | Nhỏ, 1 dòng code |
| F2 | S16 thiếu dòng gợi ý khi nhóm chưa bật quét | **Lỗi thật — cần sửa** | Nhỏ, thêm 1 dòng UI |
| F3 | "Xem tất cả" mở S0 không lọc | **Lỗi thật — cần sửa** | Nhỏ, cần thêm đường truyền bộ lọc (chưa có) |
| F4 | Table S1 chỉ 4/7 cột sắp xếp được | **Lệch chữ spec — cần quyết** | Nhỏ; đề xuất thêm 3 cột, hoặc giữ 4 cột + sửa chữ spec |
| F5 | Dòng "Web thợ" S6 sai chữ + thiếu trạng thái chạy/dừng | **Lỗi thật — cần sửa** | Nhỏ, có sẵn nguồn trạng thái thật |
| F6 | Trạng thái lỗi 4 màn không theo mẫu §A7 | **Lỗi thật — cần sửa (cả 4 màn)** | Nhỏ–vừa, 4 chỗ sửa riêng |
| F7 | S7 toàn màn trống: nút mở sai đích | **Lỗi thật — cần sửa** | Nhỏ, nút bấm mở form không hoàn thành được trên DB mới |
| F8 | S14 thiếu câu trống "Chưa có đợt thanh toán nào." | **Lỗi thật — cần sửa** | Rất nhỏ, 1 dòng; khó gặp trên thực tế |

**Tổng: 7/8 lỗi thật cần sửa; 1 điểm (F4) là lệch chữ spec, cần Giám đốc quyết hướng sửa.** Không điểm nào là hiểu sai spec của Kiểm thử. Không điểm nào cần sửa spec thay vì sửa code — trừ phương án dự phòng của F4.

---

## F1 — Badge "N TV" tương phản 3,86:1 (theme sáng)

**Spec liên quan — §H-3 (spec dòng 519):** "Theme sáng là mặc định; chuyển sang tối trong S6 hoạt động; tương phản chữ ≥ 4,5:1 ở cả 2 theme (kiểm bằng script)." Token §A1: TextSub sáng `#64748B`, viền thẻ sáng `#E2E8F0`.

**Kiểm chứng code:**
- `ZaloView.xaml.cs:167` — đúng như báo cáo: badge `{MemberCount} TV` (13px), `Foreground = TextSub`, `Background = CardBorder`, `CornerRadius = 4`.
- Token thật trên đĩa: `Themes/LightTheme.xaml:10,12` — `CardBorder #E2E8F0`, `TextSub #64748B`; `Themes/DarkTheme.xaml:9,11` — `CardBorder #2A2F3F`, `TextSub #C6CBD8`. Khớp bảng §A1.
- **Tính lại độc lập (công thức WCAG, tự chạy):** sáng `#64748B` trên `#E2E8F0` = **3,86:1** — khớp đúng số báo cáo; tối `#C6CBD8` trên `#2A2F3F` = **8,20:1** — khớp. Dùng `TextMain #0F172A` thay TextSub = **14,48:1** — khớp số báo cáo.
- Vì sao script tương phản không bắt: cặp này không nằm trong 30 cặp token script kiểm (script 28/30, 2 cặp FAIL đã biết đều ở mức token) — badge dùng TextSub trên nền CardBorder là cặp ad-hoc ngoài bảng token. Đây là lỗ hổng của script, không phải lỗi tính toán của báo cáo.

**Kết luận: LỖI THẬT — cần sửa.** Vi phạm H-3 ở theme sáng (3,86 < 4,5). Theme tối đạt.
**Cách sửa gợi ý (2 phương án, đối chiếu đối thủ — xem `DANH-GIA-F1-F8-DOI-THU.md`):** Ngưỡng 3:1 **không** áp dụng cho badge này — badge là chữ thường 13px nên phải đạt 4,5:1 (WCAG 1.4.3; 3:1 chỉ cho chữ lớn ≥ 24px hoặc ≥ 18,66px bold và thành phần phi chữ). Tăng cỡ chữ hay in đậm cũng không đổi ngưỡng. (1) **Ưu tiên — viền outline kiểu GitHub Primer Label:** bỏ nền fill, để nền trong suốt + viền màu — chữ TextSub trên nền thẻ trắng = **4,76:1**, đạt, giữ vẻ nhẹ của badge, không đụng token toàn cục. (2) Đổi `Foreground` của TextBlock badge từ `TextSub` sang `TextMain` (1 dòng; sáng 14,48:1, tối `#F2F4F8` trên `#2A2F3F` = 12,09:1) — đạt nhưng badge nặng hơn. Sau sửa, bổ sung cặp màu đã chọn vào script `tools/check_contrast.py` để không tái diễn (cặp TextSub/CardBorder hiện chưa nằm trong 30 cặp script kiểm). Không đổi token TextSub toàn cục, không đổi nền badge sang màu khác mà không tính lại.

## F2 — S16 thiếu dòng gợi ý khi nhóm chưa bật quét

**Spec liên quan — §C S16 (spec dòng 400):** "Nhóm chưa bật quét: dòng gợi ý "Bật 'Quét & Nhắc' để hệ thống nhắc việc quá hạn của nhóm này." (13px TextSub)."

**Kiểm chứng code:**
- Grep toàn `src/` câu gợi ý ("Bật 'Quét & Nhắc' để hệ thống nhắc việc quá hạn của nhóm này.") = **0 kết quả** — khớp báo cáo.
- Nút bật/tắt thì có: `ZaloView.xaml.cs:218-219` — nhãn "Bật quét & nhắc" / "Đã bật quét & nhắc" (ToggleButton 32px, đúng G3). Chỉ thiếu dòng gợi ý khi chưa bật.
- Không có TextBlock gợi ý nào khác cho trạng thái chưa bật quét trong `ZaloView.xaml` / `.xaml.cs` (grep "Bật" chỉ ra dòng 218-219 và comment T4 dòng 468).

**Kết luận: LỖI THẬT — cần sửa.**
**Cách sửa gợi ý:** `ZaloView.xaml.cs` (chỗ render nút bật/tắt, khoảng dòng 218) — thêm TextBlock 13px TextSub với đúng câu spec khi `group.IncludeInScan == false`; ẩn khi đã bật. Chỉ hiện ở nhóm đang mở (đúng phạm vi câu spec: "nhóm chưa bật quét").

## F3 — "Xem tất cả" mở S0 không lọc

**Spec liên quan — §D1 (spec dòng 424):** "Bấm chuông → panel thả xuống (rộng 360px, tối đa 5 thông báo mới nhất + "Xem tất cả" → mở S0 đã lọc quá hạn/chờ nghiệm thu)."

**Kiểm chứng code:**
- `MainWindow.xaml.cs:211-214` — đúng như báo cáo: `ViewAllNotificationsButton_Click` chỉ làm `NotificationPopup.IsOpen = false; Show("Today");`, không truyền bộ lọc nào.
- `TodayView.xaml.cs:11` — `_filter` là **private**, chỉ nhận 4 giá trị `"all"/"overdue"/"today"/"waiting"`, chỉ đổi được bằng bấm 3 thẻ số (dòng 63-65). Không có phương thức công khai nào đặt filter từ ngoài.
- `MainWindow.Show()` (dòng 302) không có tham số lọc (`Show(string screen, long? taskId, long? projectId, bool quickCreate)`). Có `ShowList(TaskFilter preset)` (dòng 411) cho S1, nhưng **không có hàm tương đương cho S0**.
- Lưu ý nhỏ: spec ghi "đã lọc quá hạn/chờ nghiệm thu" — tức hợp của 2 nhóm; nhưng `_filter` hiện tại chỉ nhận 1 giá trị đơn (quá hạn HOẶC chờ nghiệm thu, không có giá trị hợp). Đây là khoảng trống cần quyết khi sửa, không phải lỗi của báo cáo.

**Kết luận: LỖI THẬT — cần sửa.**
**Cách sửa gợi ý:** thêm vào `TodayView` một phương thức công khai đặt filter (VD `SetFilter(string)`) + thêm giá trị filter hợp "quá hạn + chờ nghiệm thu" (VD `"attention"`: `t.IsOverdue || t.Status == ChoNghiemThu`); `ViewAllNotificationsButton_Click` gọi nó trước/sau `Show("Today")`. Không đổi hành vi bấm 3 thẻ số hiện có.

## F4 — Table S1 chỉ 4/7 cột sắp xếp được

**Spec liên quan — §D5 (spec dòng 468):** "Bảng dày đặc: cột Mã · Tiêu đề · Dự án · Người · Hạn · Trạng thái · % — hàng cao 36px, chữ 13px, bấm tiêu đề cột để sắp xếp (mũi tên ↑/↓ 13px). Dùng cùng bộ lọc S1 + phân trang." — **không giới hạn cột nào.**

**Kiểm chứng code:**
- `TaskListView.xaml.cs:225-231` — đúng như báo cáo: chỉ Mã (`TaskSortColumn.Code`), Hạn (`DueDate`), Trạng thái (`Status`), % (`Percent`) được truyền `sortColumn`; Tiêu đề (cột 1), Dự án (cột 2), Người (cột 3) truyền `null` → chỉ là nhãn.
- Comment trong code dòng 258-259 ghi rõ: "Cột sắp xếp được (Mã/Hạn/Trạng thái/%) bấm được, hiện mũi tên ↑/↓ 13px ở cột đang sắp xếp; cột thường chỉ là nhãn." — Code cố ý chỉ làm 4 cột, không phải sót ngẫu nhiên.
- `TaskService.cs:21` — `enum TaskSortColumn { DueDate, Code, Status, Percent }` (chỉ 4 giá trị); `TaskService.cs:494-501` — `ORDER BY` chỉ có 4 nhánh tương ứng. Thêm cột = thêm enum + nhánh ORDER BY + nối header — việc nhỏ.
- **So sánh đối thủ:** hồ sơ nghiên cứu ghi mẫu tham chiếu là ClickUp/Procore — "tự sắp xếp (kiểu ClickUp/Procore)" (`NGHIEN-CUU-LIEN-TUC.md:397`). Table view của ClickUp sắp xếp được mọi cột; bảng dữ liệu chuẩn (Excel, Jira, Notion) cũng sắp xếp mọi cột có dữ liệu hiển thị. Sắp xếp Tiêu đề (A→Z), Dự án (theo tên dự án), Người (theo tên người) đều là thao tác chuẩn, không có lý do nghiệp vụ để cấm.
- **Bổ sung đối chiếu đối thủ (kiểm 09/12/2026, xem `DANH-GIA-F1-F8-DOI-THU.md`):** Material Design — sắp xếp là tính năng theo từng cột; cột sắp xếp được thì hover hiện icon mờ, cột đang sắp xếp hiện mũi tên ↑/↓. ClickUp sắp xếp được theo Name (A–Z), Priority, Due date, Start date, Assignee (theo tên A–Z), Custom fields; chỉ cột "chỉ-để-hiển thị, không có thứ tự" mới không sắp xếp được. Hướng dẫn bảng dữ liệu (IBM Carbon/Material/Polaris/Atlassian): sắp xếp được = số, ngày, trạng thái có thứ tự, tên chữ (A–Z); không sắp xếp được = văn bản tự do không thứ tự, cột hành động, cột chỉ có icon. Cả 7 cột TTP đều thuộc nhóm sắp xếp được. Chi tiết sắp xếp từng cột của 1Office/AMIS/KiotViet/Buildertrend: chưa xác minh được — không dùng làm căn cứ.

**Kết luận: LỆCH CHỮ SPEC — cần Giám đốc quyết hướng sửa (không phải lỗi hiểu sai của Kiểm thử).**
**Đề xuất của Phòng (hướng chính): thêm 3 cột sắp xếp** — Tiêu đề (`t.Title`), Dự án (tên dự án), Người (tên người được giao) — đúng chữ spec §D5 và đúng chuẩn đối thủ. Chi phí nhỏ (enum + ORDER BY + header). Lưu ý kỹ thuật khi giao Code: sắp xếp Người phải theo **tên hiển thị** (join Users), không sắp xếp theo `AssigneeId` số (không có nghĩa alfabet).
**Phương án dự phòng (nếu Giám đốc quyết giữ 4 cột):** sửa chữ spec §D5 thành "bấm tiêu đề cột Mã/Hạn/Trạng thái/% để sắp xếp" — và ghi rõ 3 cột còn lại là nhãn. Không để spec viết "mọi cột" trong khi code chỉ làm 4 cột.

## F5 — Dòng "Web thợ" trong S6 sai chữ spec, thiếu trạng thái chạy/dừng

**Spec liên quan — §B2 (spec dòng 138) và §C S6 (spec dòng 267):** "Dòng "Web thợ: localhost:8080" **xóa khỏi sidebar** (A3) → chuyển vào S6 dưới dạng dòng thông tin "Web thợ (LAN): http://localhost:8080 — đang chạy/dừng" (13px TextSub, chỉ đọc)."

**Kiểm chứng code:**
- `SettingsView.xaml.cs:48` — đúng như báo cáo, nguyên văn: `"Web thợ: localhost:8080 — mở trình duyệt trên điện thoại cùng mạng LAN"` (13px TextSub). Sai 3 chỗ so với spec: thiếu `"(LAN)"`, thiếu `"http://"`, thiếu trạng thái `"đang chạy/dừng"` (thay bằng câu hướng dẫn mở trình duyệt).
- Grep "Đang chạy"/"đang chạy"/"IsRunning" trong `SettingsView.xaml.cs` = **0** — không hiển thị trạng thái ở đâu trong S6, khớp báo cáo.
- **Nguồn trạng thái thật có sẵn:** `App.xaml.cs:241-244` khởi động `AppState.Web = new WebApi(...); AppState.Web.Start("http://localhost:8080/")`; nếu Start lỗi thì đã hiện MessageBox (dòng 248). `WebApi.cs:34,51-57` — `_listener` private, `Start()` tạo `HttpListener` + `_listener.Start()`; trạng thái thật = `_listener.IsListening` (dòng 62 dùng trong vòng lặp). Chỉ cần mở 1 property công khai đọc `_listener?.IsListening`.

**Kết luận: LỖI THẬT — cần sửa.**
**Cách sửa gợi ý:** (1) `WebApi.cs` — thêm property công khai `IsRunning` trả `_listener?.IsListening == true`. (2) `SettingsView.xaml.cs:48` — đổi đúng chữ spec: `"Web thợ (LAN): http://localhost:8080 — đang chạy"` / `"... — dừng"` theo `AppState.Web.IsRunning` (13px TextSub, chỉ đọc). Không thêm nút bấm (spec ghi chỉ đọc).

## F6 — Trạng thái lỗi 4 màn không theo mẫu chung §A7

**Spec liên quan:**
- §A7 (spec dòng 113): "lỗi = giữ tiêu đề, ghi đúng lỗi, nút "Thử lại"; không hiện lỗi lặng lẽ thành "không có dữ liệu"."
- §C S0 (dòng 188): 'lỗi tải việc: giữ tiêu đề, "Không tải được danh sách việc — {lỗi}." + nút "Thử lại".'
- §C S3 (dòng 239): 'Lỗi tải việc: "Không mở được việc này — {lỗi}." + "Thử lại" (quay về S1).'
- §C S14 (dòng 373): 'Lỗi tải: "Không tải được hợp đồng — {lỗi}." + "Thử lại".'
- §C S12 (dòng 349): "Lỗi lưu nháp: hiện đúng lỗi dưới nút chính (RedText) + giữ dữ liệu."

**Kiểm chứng code (từng màn):**
- **S0:** grep `Error|Lỗi|Thử lại` trong `TodayView.xaml` + `TodayView.xaml.cs` = **0** — không có panel lỗi nào. `TodayView.Refresh()` không có try/catch; `MainWindow.Show("Today")` (dòng 311) và `RefreshAll()` (dòng 259) gọi `Refresh()` trực tiếp, không bọc try/catch. *Đính chính nhỏ với báo cáo:* lỗi không "nổi qua MessageBox của ViewHelper.Run" — `Refresh()` không được bọc trong `ViewHelper.Run` ở đường này; lỗi sẽ nổi lên qua handler toàn cục `DispatcherUnhandledException` (`App.xaml.cs:134-141`: MessageBox chung "Lỗi không xử lý được: ..." + ghi `startup_error.log`, màn hình giữ nội dung cũ/tĩnh). Về bản chất vẫn đúng như báo cáo: **không panel lỗi inline + không nút "Thử lại"** theo §A7/§C S0.
- **S3:** `TaskDetailView.xaml.cs:32` — đúng như báo cáo: `if (_task is null) return;` — lặng lẽ return. Thêm chi tiết: `Body.Children.Clear()` nằm **sau** dòng return này, nên khi việc không tồn tại, màn hình giữ nguyên nội dung của việc xem trước đó mà không có dấu hiệu gì — người dùng bấm thông báo của việc đã xóa sẽ thấy nhầm sang việc khác. Grep `Error|Lỗi|Thử lại|Không mở` trong `TaskDetailView.xaml` + `.xaml.cs` = **0**.
- **S14:** đã đọc toàn bộ `ContractsView.Refresh()` — **không có try/catch**, không có panel lỗi inline. Grep `Error|Lỗi|Thử lại` trong `ContractsView.xaml` + `.xaml.cs` = **0**. Khớp báo cáo.
- **S12:** `QuoteEditView.xaml.cs:550-551` — đúng như báo cáo: 2 catch đều `MessageBox.Show(...)` (RuleException → Warning, Exception → Error). Grep `ErrorText|Lỗi` trong file chỉ ra dòng 551 — **không có TextBlock lỗi inline nào**. Phần "giữ dữ liệu" của spec thì code đã đúng (catch không xóa form); chỉ sai kênh hiển thị lỗi.

**Kết luận: LỖI THẬT — cần sửa cả 4 màn.**
**Cách sửa gợi ý (theo đúng §A7 + chữ từng màn):**
- S0: thêm panel lỗi inline trong `TodayView` (câu "Không tải được danh sách việc — {lỗi}." + nút "Thử lại" gọi lại `Refresh()`); bọc phần tải trong `Refresh()` bằng try/catch ghi lỗi vào panel thay vì để văng lên handler toàn cục.
- S3: trong `Refresh(taskId)`, khi `_task is null` thì xóa Body + hiện "Không mở được việc này — {lỗi}." + nút "Thử lại" (quay về S1) thay vì `return` lặng lẽ.
- S14: bọc `Refresh()` bằng try/catch + panel lỗi inline "Không tải được hợp đồng — {lỗi}." + "Thử lại".
- S12: thêm TextBlock lỗi inline (RedText) dưới nút chính; catch ghi lỗi vào đó thay vì (hoặc kèm) MessageBox; giữ nguyên việc giữ dữ liệu.
- Lưu ý: mẫu này nên làm 1 lần cho 4 màn (cùng mẫu §A7), không sửa rời rạc từng màn.

## F7 — S7 toàn màn trống: nút mở sai đích

**Spec liên quan — §C S7 (spec dòng 287):** "toàn màn trống (chưa có dự án): EmptyText + nút "Tạo dự án đầu tiên"."

**Kiểm chứng code:**
- `DashboardView.xaml:65-68` — đúng như báo cáo: chỉ có nút `"+ Tạo việc đầu tiên"` (PrimaryButton, `Click="CreateFirst_Click"`), **không có EmptyText** ở cấp màn (chỉ có câu từng biểu đồ "Chưa có việc nào để thống kê." ở `DashboardView.xaml.cs:313`).
- `DashboardView.xaml.cs:917` — đúng như báo cáo: `CreateFirst_Click` → `AppState.Main.Show("Edit")` (mở màn tạo việc).
- **Hậu quả thật (đã kiểm chứng):** `TaskEditView.xaml.cs:42` — ô "Dự án (bắt buộc)"; khi DB chưa có dự án nào, dropdown dự án trống → form tạo việc **không hoàn thành được**. Nút này trên DB mới là đường cụt.
- **Đích đúng đã có sẵn:** `ProjectOverviewView.xaml.cs:147` — `CreateProject_Click` mở `ProjectCreateDialog` ("Tạo dự án", có mẫu "Nội thất 5 bước" tạo sẵn 5 việc). S4 cũng đã có câu trống "Chưa có dự án nào — bấm "+ Tạo dự án"." (dòng 36).
- **Lưu ý về điều kiện hiện nút:** `DashboardService.cs:228` — `IsEmpty = CountTable("Tasks") == 0` (không có **việc** nào), trong khi spec ghi "chưa có **dự án**". Hai trạng thái khác nhau: đã có dự án nhưng chưa có việc → nút "Tạo việc đầu tiên" là đúng; chưa có dự án → phải là "Tạo dự án đầu tiên". Code hiện tại gộp cả hai trạng thái vào 1 nút sai đích.

**Kết luận: LỖI THẬT — cần sửa.**
**Cách sửa gợi ý:** tách 2 trạng thái ở `DashboardView.xaml.cs:185` (cần thêm cờ "có dự án hay không" từ `DashboardService`, VD `HasProjects = CountTable("Projects") > 0`): (a) chưa có dự án → EmptyText + nút **"Tạo dự án đầu tiên"** mở S4 (`Show("Projects")`, nơi đã có "+ Tạo dự án") hoặc mở thẳng `ProjectCreateDialog`; (b) đã có dự án nhưng chưa có việc → giữ nút "+ Tạo việc đầu tiên" → `Show("Edit")` (lúc này form hoàn thành được vì đã có dự án để chọn).

## F8 — S14 thiếu câu trống "Chưa có đợt thanh toán nào."

**Spec liên quan — §C S14 (spec dòng 373):** "Hợp đồng chưa có đợt thanh toán: "Chưa có đợt thanh toán nào.""

**Kiểm chứng code:**
- `ContractsView.xaml.cs:219-255` (`RenderDetail`) — đúng như báo cáo: tiêu đề "Lịch thanh toán theo đợt" (dòng ~252), `foreach (var inst in installments)` (0 vòng khi rỗng), rồi dòng "Đã thu: ... · Còn lại: ..." (dòng 253). **Không có câu trống nào.**
- Mẫu đúng đã có ngay trong cùng hàm: đính kèm rỗng thì hiện "Chưa đính kèm file nào." (`if (attachments.Count == 0)`, dòng ~259) — chỉ thiếu câu tương tự cho đợt thanh toán.
- **Mức độ gặp thực tế (đã kiểm chứng):** `ContractService.cs:192-213` — tạo hợp đồng **luôn** chèn ≥ 1 đợt (đặt cọc 0%/100% → 1 đợt toàn bộ; ngược lại → 2 đợt). Hợp đồng 0 đợt chỉ xảy ra với dữ liệu cũ/sửa tay DB. Báo cáo đã ghi đúng điểm này — không phóng đại.

**Kết luận: LỖI THẬT — cần sửa (rất nhỏ).**
**Cách sửa gợi ý:** `ContractsView.xaml.cs` (trong `RenderDetail`, sau tiêu đề "Lịch thanh toán theo đợt"): thêm `if (installments.Count == 0)` hiện TextBlock "Chưa có đợt thanh toán nào." (13px TextSub, cùng mẫu câu đính kèm trống ngay dưới).

---

## Ghi chú kiểm chứng

1. **Đính chính nhỏ với báo cáo (F6 S0):** lỗi tải S0 không nổi qua `ViewHelper.Run` — `Refresh()` không được bọc trong `Run` ở đường `Show`/`RefreshAll`; lỗi văng lên handler toàn cục `DispatcherUnhandledException` (`App.xaml.cs:134-141`). Bản chất không đổi (không panel inline + không "Thử lại"), chỉ khác cơ chế. Đề xuất sửa như §F6.
2. **F3 — khoảng trống spec nhỏ:** "đã lọc quá hạn/chờ nghiệm thu" là hợp của 2 nhóm, nhưng `_filter` hiện tại chỉ nhận 1 giá trị đơn. Khi giao Code sửa, ghi rõ: thêm giá trị filter hợp (VD `"attention"`), không ép thành chỉ "quá hạn".
3. **F7 — không sửa bằng cách đổi nhãn đơn thuần:** đổi nhãn thành "Tạo dự án đầu tiên" mà giữ điều kiện `IsEmpty` (không có việc) thì sai khi đã có dự án nhưng chưa có việc. Phải tách 2 trạng thái như §F7.
4. **Đối chiếu chéo với spec V2.1** (`THIET-KE-V2-1.md`, 346 dòng, xong 13:28–13:35 09/12): spec V2.1 không sửa điểm F1–F8 nào (V2.1 làm: S9/S10 trạng thái phiếu + chỉ trừ tồn khi Hoàn thành; S12 VAT theo dòng + gợi ý kho; S14 lịch N đợt + soạn HĐ A4; S16 5 mẫu + nhịp 17:30 R6; S6 nhóm Tài chính + vai trò Sale/Thủ kho). F1–F8 vẫn thuộc vòng sửa V2-15. Lưu ý khi sửa F8: S14 sẽ có lịch N đợt ở V2.1 — câu trống thêm ở vòng này giữ nguyên khi hợp nhất V2.1 (không xung đột).
5. **Không có điểm nào trong F1–F8 do spec viết sai mà code đúng** — trừ phương án dự phòng của F4 (giữ 4 cột + sửa chữ spec). Mọi điểm khác đều sửa code theo đúng chữ spec hiện có.

---
*Kiểm chứng: Phòng Nghiên cứu Nội thất — việc 102, 09/12/2026. Chỉ đọc/kiểm chứng, không sửa code, không đẩy main.*
