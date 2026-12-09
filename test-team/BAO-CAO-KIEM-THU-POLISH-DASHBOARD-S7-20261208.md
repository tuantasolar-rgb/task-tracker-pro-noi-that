# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Vòng polish Dashboard S7 (việc 72)

> **Kết luận: ĐẠT — đủ 10 điểm đã giao, đủ điều kiện áp vòng polish.**
> **Ngày kiểm thử:** 08/12/2026 (chiều, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Nguồn:** Apple review dashboard V1.2 (`THU-NGHIEM-apple-design.md`, việc 67) + quyết của Giám đốc (10 điểm, việc 72).
> **Bản kiểm:** code trên đĩa, chưa đẩy main. Chỉ kiểm tra — không sửa code.
> **Baseline đối chiếu:** commit đóng gói 2.0.0 `5b61582e` trên GitHub (lấy bằng connector, 5 file: `DashboardView.xaml`, `DashboardView.xaml.cs`, `WpfSmokeTest/Program.cs`, `App.xaml`, `THIET-KE-UI.md`).

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Tương phản chữ đỏ BĐ5 sau đổi `#F87171` (tính lại độc lập) | **PASS** — **5,74:1** trên nền thẻ `#1E222D` (≥ 4,5:1); số cũ `#EF4444` tính lại đúng 4,22:1 |
| Đủ 10 điểm polish (đối chiếu diff với baseline 2.0.0) | **PASS** — đủ 10/10, đúng nội dung từng điểm (xem §2) |
| Tab/Enter/Space drill-down đúng màn đích 6 thẻ + dòng BĐ4/BĐ5 | **PASS (mức đọc code + test mô phỏng)** — đích đúng cả 8 đường (xem §3); test mô phỏng phím thật bằng WpfSmokeTest check mới, chỉ chạy thật trên Windows |
| Trạng thái nhấn đổi nền `#0F1117`, thả ra trả lại | **PASS (mức đọc code + test mô phỏng)** — MouseDown đổi nền/viền, MouseUp/MouseLeave trả lại bằng `ClearValue` |
| Lệch cơ chế M-6 (Border không có `IsPressed`) | **ĐÚNG, không phá `Plot_Click`** — làm bằng MouseDown/Up/Leave trong code-behind, **không dùng `CaptureMouse`** (grep: chỉ còn 2 dòng comment nhắc tới) |
| 2 check WpfSmokeTest mới (tổng 16) | **PASS** — đúng nội dung đã giao, kiểm cả tóm tắt, M-1, H-1, focus/TabIndex, trục 13px, responsive, drill-down bàn phím, trạng thái nhấn |
| Build WPF / WpfSmokeTest | **PASS** — cả hai **0 Warning, 0 Error** |
| SmokeTest | **PASS** — **263/263** (lượt chạy sạch; 2 lượt đầu crash do cổng bị tiến trình khác chiếm — xem §5, không phải lỗi vòng polish) |
| DashboardWebProbe | **PASS** — **27/27** |
| M-5 / L-2 / L-3 (đã quyết KHÔNG làm) | **XÁC NHẬN KHÔNG LÀM** — không theme sáng, MessageBox vẫn còn ở `Export_Click`, không phím tắt |
| Xem bằng mắt DPI 100%/150%, cửa sổ hẹp ~800px, Tab/Enter thật, chạy thật WpfSmokeTest trên Windows | **CHƯA KIỂM CHỨNG** — không làm được trên VM (xem §6) |
| **Kết luận** | **ĐẠT — đủ điều kiện áp vòng polish Dashboard S7.** |

## 2. Đối chiếu đủ 10 điểm (diff với baseline 2.0.0)

Phạm vi diff: đúng 5 file đổi — `DashboardView.xaml`, `DashboardView.xaml.cs`, `WpfSmokeTest/Program.cs`, `App.xaml` (chỉ thêm resource `RedText` + comment), `THIET-KE-UI.md` (chỉ sửa 2 chỗ V1.2-3). Không file nào khác đổi.

| # | Điểm | Bằng chứng |
|---|---|---|
| 1 | ChartCard hover | Style `ChartCard` thêm vào `DashboardView.xaml` (6 setter khớp hệt inline gốc: nền `CardBg` `#1E222D`, viền `CardBorder` `#2A2F3F`, dày 1, bo 8, padding 16, margin 8; hover `IsMouseOver` chỉ đổi viền → `#3A415A`); cả 6 Border dùng style này |
| 2 | Chữ đỏ `#F87171` (H-1) | `App.xaml` thêm `RedText #F87171`; `RenderChart5` dùng `RedText` cho hậu tố "Quá hạn N"; `Red #EF4444` chỉ còn dùng cho tô cột BĐ2 (dòng 47, 178, 762); tương phản tính lại **5,74:1** (xem §4) |
| 3 | Drill-down bàn phím (H-2) | 6 thẻ `Focusable="True"` + vòng focus `PurpleFocusVisual` + `TabIndex` 10/11/12/13/19/25 (đúng thứ tự đọc, xem §3) + `KeyDown="Card_KeyDown"` (Enter/Space); dòng BĐ4 `TabIndex` 14–18, dòng BĐ5 `TabIndex` 20–24, mỗi dòng có `KeyDown` riêng; `PlotView`/`ScrollViewer` trong thẻ đặt `Focusable="False"` để Tab không dừng 2 lần |
| 4 | Dấu hiệu "quá 3 ngày" (M-1) | Dòng BĐ4 `TooLong` ghi thêm chữ: `"chờ N ngày — quá 3 ngày"`, giữ màu vàng như cũ |
| 5 | Nhãn trục 13px (M-2) | `FontSize = 12` → `13` ở cả 3 chỗ tạo trục (danh mục + 2 trục số, cả cột ngang lẫn cột đứng, cả màn hình lẫn bản in); nhãn danh mục rút chỉ còn tên (BĐ1 tên trạng thái, BĐ2 tên người, BĐ6 tên vật tư; cả đường in cũng rút) — số + % đã hiện ngoài cột bằng `LabelFormatString = "{0}"` |
| 6 | Breakpoint ~900px (M-3) | `ApplyResponsiveLayout(width)`: `< 900` → 1 cột × 6 hàng (mỗi thẻ cao 260px), còn lại 2 cột × 3 hàng; gán lại `Grid.Row/Column` cho Card1–6 giữ đúng thứ tự BĐ1–BĐ6; gọi từ `SizeChanged` + gọi trực tiếp được khi test |
| 7 | Dòng tóm tắt đáp án (M-4) | Thêm `Summary1`–`Summary6` (13px, chữ chính, ngay dưới câu hỏi): BĐ1 "Mở N việc — nhiều nhất …", BĐ2 "Quá hạn N việc — nhiều nhất …", BĐ3 "Xong N việc trong N tuần — tuần cao nhất …", BĐ4 "Chờ lâu nhất N ngày", BĐ5 "Tiến độ trung bình N% — N dự án có việc quá hạn", BĐ6 "Đề xuất N · Đã duyệt N · Thiếu N" (BĐ6 vốn đã có dòng này ở cuối thẻ, nay đưa lên đúng vị trí như 5 thẻ còn lại, cùng cỡ/màu); trống/lỗi thì xóa dòng |
| 8 | Trạng thái nhấn (M-6) | `Card_MouseDown` đổi nền → `AppBg #0F1117` + viền → `#3A415A`; `Card_MouseUp`/`Card_MouseLeave` trả lại bằng `ClearValue` (về lại giá trị style `ChartCard`); hover vẫn chỉ đổi viền. Không dùng `CaptureMouse` — xem §3 |
| 9 | Tooltip "Thử lại" (L-1) | Cả 6 nút `Retry1`–`Retry6` đều có `ToolTip="Tải lại toàn bộ Dashboard"`; hành vi vẫn tải lại cả màn như cũ |
| 10 | Sửa tài liệu V1.2-3 | `THIET-KE-UI.md` sửa đúng 2 chỗ: bảng trạng thái tải/lỗi + mục lọc — thêm ngoại lệ "Dashboard (S7) tính đồng bộ trên SQLite local nên không có trạng thái 'Đang tải…' riêng" |

## 3. Drill-down bàn phím + trạng thái nhấn (đọc code + test mô phỏng)

### 3.1 Đích drill-down cấp thẻ — đúng cả 6

Hàm `DrillDownCard(cardName)` dùng chung cho chuột và bàn phím; mỗi thẻ vào đích chung đã lọc đúng phạm vi của biểu đồ:

| Thẻ | Đích (code) | Đúng quyết Giám đốc |
|---|---|---|
| BĐ1 (Card1) | `DrillDownStatus(0)` = nhóm lớn nhất (hàng đầu tiên, đã sắp giảm dần) — giống bấm cột đầu tiên | ✓ nhóm lớn nhất |
| BĐ2 (Card2) | `ShowList` với `Overdue = true` | ✓ toàn bộ quá hạn |
| BĐ3 (Card3) | `ShowList` hoàn thành từ tuần đầu tới tuần cuối + 6 ngày | ✓ hoàn thành cả 8 tuần |
| BĐ4 (Card4) | `ShowList` với `WaitingApproval = true` | ✓ toàn bộ chờ nghiệm thu |
| BĐ5 (Card5) | `Show("Projects")` | ✓ màn Dự án |
| BĐ6 (Card6) | `ShowInventory()` (không lọc) | ✓ Kho |

Đích cấp dòng: Enter trên dòng BĐ4 → `DrillDownWaiting(taskId)` → Chi tiết việc; Enter trên dòng BĐ5 → `DrillDownProject(projectId)` → màn Dự án. Đích chuột không đổi: `Plot_Click` tách thành các hàm `DrillDownStatus/Overdue/Week/Shortage` dùng chung cho cả 2 đường; logic HitTest + chặn chỉ số ngoài khoảng giữ nguyên.

### 3.2 Thứ tự Tab — không bị xen kẽ

`TabIndex`: nút Xuất báo cáo 1, 3 ô lọc 2–4, 2 DatePicker 5–6, nút Xóa bộ lọc 7, nút Tạo việc đầu tiên 8; Card1–Card4 = 10–13; dòng BĐ4 = 14–18; Card5 = **19**; dòng BĐ5 = 20–24; Card6 = **25**. Nhờ Card5/Card6 đặt 19/25 (không phải 14/15) nên thứ tự Tab đúng thứ tự đọc: thẻ → dòng của thẻ đó → thẻ tiếp theo. (Phòng đã suýt ghi nhầm là xen kẽ khi mới thấy dòng BĐ4 là 14–18 — kiểm lại số thật của Card5/Card6 thì không xen kẽ.)

### 3.3 Lệch cơ chế M-6 — đúng, không phá `Plot_Click`

`Border` không có thuộc tính `IsPressed` nên không làm bằng trigger trong style. Đội Code làm bằng 3 handler trong code-behind: `MouseDown` đổi nền/viền, `MouseUp` và `MouseLeave` trả lại bằng `ClearValue`. **Không dùng `CaptureMouse`** (grep toàn file chỉ còn 2 dòng comment giải thích vì sao không dùng). Vì không capture nên `MouseUp` vẫn nổi bọt bình thường từ `PlotView` lên `Border`: bấm vào biểu đồ thì `Plot_Click` (drill-down) và `Card_MouseUp` (trả màu) đều chạy, không xung đột. Trạng thái nhấn chỉ có ở chuột — bấm bằng Enter/Space thì drill-down ngay, không có trạng thái nhấn nhìn thấy (chấp nhận được: focus tím đã thấy, điều hướng diễn ra ngay).

## 4. Tương phản chữ đỏ — tính lại độc lập

Tính bằng công thức WCAG từ mã hex thật (không lấy số của Giám đốc hay của Đội Code):

- `#F87171` trên nền thẻ `#1E222D` = **5,74:1** → **ĐẠT** (≥ 4,5:1; chữ 14px Bold chưa tới ngưỡng chữ lớn nên vẫn phải đạt 4,5:1).
- Đối chiếu: `#EF4444` cũ trên cùng nền = **4,22:1** (khớp số trong Apple review).
- Tham chiếu thêm: `#F87171` trên nền app `#0F1117` = 6,82:1 (nếu dùng ở ngoài thẻ).
- `#EF4444` giữ cho tô cột BĐ2: màu tô không phải chữ, không chịu chuẩn 4,5:1 — đúng quyết giữ.

## 5. Build + test đã chạy

- Build WPF: **0 Warning, 0 Error**. Build WpfSmokeTest: **0 Warning, 0 Error**.
- **SmokeTest: 263/263 PASS, exit 0** (log `test-team/evidence/polish-s7/smoketest-263-polish-s7-20261208.log`). Hai lượt chạy trước đó crash giữa chừng — ghi trung thực: lượt 1 dừng ở 149/263 với `ObjectDisposedException` ở `WebApi.Dispose` (`Program.cs:810`, mục "V1.3 Web live") vì cổng **18083** đang bị 1 tiến trình khác giữ (`dotnet harness.dll`, pid 7691, cwd `/tmp/webrender`, chạy từ 08:26 — không phải tiến trình của phòng, phòng không kill); lượt 2 tới 249/263 rồi crash y hệt ở mục "V2 Web live" (`Program.cs:1303`, cổng 18085/18086) ngay sau khi tiến trình đó vừa thoát. Lượt 3 kiểm tra trước tất cả cổng 18081–18089 đều trống rồi chạy lại: đủ 263/263. Gốc là O-2 đã biết (`WebApi.Dispose` không lũy thừa — Dispose lần hai / Dispose sau khi Start lỗi thì ném `ObjectDisposedException`); vòng polish không đụng `WebApi` hay `SmokeTest` (diff chỉ 5 file ở §2), và Giám đốc chạy độc lập cũng PASS toàn bộ. O-2 vẫn mở như trước, không phải lỗi mới của vòng này.
- **DashboardWebProbe: 27/27 PASS, exit 0** (log `test-team/evidence/polish-s7/dashboard-web-probe-27-polish-s7-20261208.log`).
- **WpfSmokeTest: chỉ build được trên VM** (WPF không chạy thật được trên Linux); lần chạy thật là CI ở lần đóng gói sau. 2 check mới đã đối chiếu nội dung (xem dưới).

## 6. Hai check WpfSmokeTest mới — đúng nội dung (tổng 16 check)

1. **"DashboardView S7 polish: tom tat + M-1 + H-1 + focus/TabIndex + truc 13px + responsive"** — kiểm: 6 dòng tóm tắt có đủ số chính (kể cả "Đề xuất 0" ở BĐ6); có chữ "quá 3 ngày" (M-1); không còn Run nào dùng `Red #EF4444`, có Run dùng `RedText #F87171` (H-1); 6 thẻ đúng style `ChartCard`, `Focusable`, vòng focus tím, `TabIndex` đúng 10/11/12/13/19/25; không `PlotView` nào còn `Focusable`; dòng BĐ4/BĐ5 focusable đúng 1 dòng mỗi bên, `TabIndex` 14/20; trục danh mục + trục số đúng 13px, nhãn không còn " — số"; `ApplyResponsiveLayout(800)` → 1 cột × 6 hàng, BĐ6 ở hàng 6; `(1200)` → 2 cột × 3 hàng, BĐ2 ở hàng 1 cột 2, BĐ6 ở hàng 3 cột 2.
2. **"DashboardView S7: Tab/Enter/Space drill-down + trang thai nhan (H-2, M-6)"** — mô phỏng phím bằng `RaiseEvent` (không cần cửa sổ hiện): Enter trên Card1 → sang `TaskListView`; Space trên Card6 → sang `InventoryView`; Enter trên dòng BĐ4 → sang `TaskDetailView`; Enter trên dòng BĐ5 → sang `ProjectOverviewView`; nhấn chuột xuống Card1 → nền `#0F1117` + viền `#3A415A`; thả ra → nền về `#1E222D`.

Cả 2 check dùng cây logic (`LogicalTreeHelper`) để tìm control — đúng bài học từ lỗi AllText ở vòng đóng gói 2.0.0.

## 7. Ba điểm đã quyết KHÔNG làm — xác nhận không làm

- **M-5 (dark-only):** không có theme sáng nào thêm vào `App.xaml`/`DashboardView` (grep `light`/`sáng`: trống). App vẫn dark-only theo quyết brand.
- **L-2 (MessageBox):** `Export_Click` vẫn dùng `MessageBox.Show` ở 2 chỗ (dòng 658, 714) — giữ pattern chung của app như đã quyết.
- **L-3 (phím tắt):** không có `KeyBinding`/`InputBinding` nào trong code WPF (grep chỉ trúng DLL framework trong `bin/`, không trúng file nguồn).

## 8. Chưa kiểm chứng

- **Chạy thật WpfSmokeTest trên Windows (16 check):** không chạy được trên VM Linux — để CI ở lần đóng gói sau kiểm chứng.
- **Tab/Enter thật bằng bàn phím:** chỉ kiểm bằng đọc code + test mô phỏng phím trong WpfSmokeTest (check 2 ở §6, chạy thật trên CI) — chưa bấm thật trên máy Windows.
- **Xem bằng mắt trên Windows thật ở DPI 100% và 150%, cửa sổ hẹp ~800px (M-2/M-3/M-6):** không làm được trên VM — để dành máy thật của Chủ tịch. Đặc biệt cần nhìn: nhãn trục 13px có bị cắt ở DPI 150% không, lưới 1 cột ở ~800px có đúng không, trạng thái nhấn có nhìn thấy rõ không.

## 9. Bằng chứng kèm theo

- `test-team/evidence/polish-s7/smoketest-263-polish-s7-20261208.log` — SmokeTest 263/263 (lượt chạy sạch).
- `test-team/evidence/polish-s7/dashboard-web-probe-27-polish-s7-20261208.log` — DashboardWebProbe 27/27.
- `test-team/evidence/polish-s7/baseline-*.{xaml,cs,md,json}` — file baseline 2.0.0 lấy từ GitHub commit `5b61582e` để đối chiếu diff.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 08/12/2026.*
