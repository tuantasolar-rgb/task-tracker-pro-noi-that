# BÁO CÁO REVIEW APPLE-DESIGN-SKILL — Màn Dashboard V1.2 (S7, bản thử)

**Dự án:** Task Tracker Pro Nội thất — WPF desktop, Windows, offline-first
**Màn hình review:** Dashboard V1.2 (S7) — trên design đã điều chỉnh `DESIGN-SYSTEM-DASHBOARD-S7.md` + bản sao thử ui-ux-pro-max (`thu-nghiem-ui-ux-pro-max/code/`), đối chiếu với dashboard đang ship (`code/src/TaskTrackerPro.Wpf/Views/DashboardView.xaml` + `.xaml.cs`) và thiết kế V1.2 trong `THIET-KE-UI.md` (V1.2-1..V1.2-7).
**Ngày review:** 08/12/2026 | **Trạng thái:** BẢN THỬ — chỉ review, chưa áp sửa nào vào code. Trình qua Giám đốc, Đội Kiểm thử độc lập kiểm tra lại, Giám đốc mới quyết giữ gì. Đội Thiết kế UI không tự quyết giữ/xóa.
**Ranh giới:** App Windows-first, WPF **không nằm trong danh sách framework skill hỗ trợ** — chỉ dùng nguyên tắc + nền tảng (accessibility, color, typography, layout, writing) của Apple HIG làm reviewer thứ hai, **không** vẽ lại theo kiểu iOS. Không có phát hiện nào thuộc loại "hãy làm giống iOS" trong đợt này (không đề xuất SF Symbols, tab bar iOS, sheet iOS, Liquid Glass, Apple Pay). Không mua gì, không đóng gói text HIG của Apple thành tài liệu bán (text đó không thuộc MIT).

## 0. Cách buổi review này được làm — và phần nào CHƯA làm được

- Đã đọc theo `GEMINI.md` (entry point của skill): `SKILL.md` đầy đủ + 12 file guideline — always-load (`accessibility.md`, `layout.md`, `typography.md`, `color.md`, `designing-for-macos.md`) + `cross-platform.md` + theo màn hình (`design-principles.md`, `charts.md`, `charting-data.md`, `buttons.md`, `lists-and-tables.md`, `dark-mode.md`). **Chỉ đọc file Markdown, KHÔNG chạy `pull-hig.mjs` hay bất kỳ script nào** (đúng lệnh Giám đốc, việc 67).
- Repo skill đã có trên đĩa do Giám đốc tự clone shallow: `~/workspace/nghien-cuu-repo/apple-design-skill/` (SKILL.md, GEMINI.md, references/hig/, cross-platform.md, hig-lookup.md). Không cài skill bằng `npx skills add`, không copy file repo vào workspace.
- Đối tượng review là **code + tài liệu thiết kế**, không phải ảnh chụp màn hình: đã đọc toàn văn `DashboardView.xaml` + `DashboardView.xaml.cs` (cả 6 biểu đồ, bộ lọc, drill-down, xuất báo cáo) + `App.xaml` (token màu, style nút, focus) + `THIET-KE-UI.md` §V1.2 + file design system đã điều chỉnh + diff bản sao (chỉ đổi đúng 1 style `ChartCard` + 6 dòng Border, đã kiểm chứng ở việc 62).
- Tương phản **tính lại bằng công thức WCAG từ giá trị hex thật**, không ước lượng từ ảnh: công thức đã kiểm đúng với 5 số đã biết của nhà mình (17,14 / 9,79 / 4,22 / 7,4 / 6,54) nên các số mới trong báo cáo này đáng tin.
- **Chưa kiểm chứng được trên VM này:** không xem bằng mắt trên Windows thật (VM Linux không chạy được WPF), không test DPI 125%/150%, không test bằng bàn phím thật hay screen reader. Các phát hiện dưới đây là từ đọc code + tài liệu; chỗ nào cần mắt thật thì ghi rõ "Kiểm thử xác nhận".
- Không trích dài text HIG của Apple vào tài liệu này; chỉ trích ngắn 1 câu mỗi chỗ theo đúng format của skill (`file.md › Heading` + quote), còn lại paraphrase nguyên tắc và ghi hướng sửa bằng WPF.

## 1. Bối cảnh (Step 1 của skill)

- **Platform/framework:** desktop Windows, WPF (.NET 8), OxyPlot cho biểu đồ. Dịch từ vựng theo `cross-platform.md`: macOS ≈ Desktop (pointer + keyboard, multi-window); "menu bar" của macOS không có trên WPF — sidebar + nút trong màn là tương đương; "Dynamic Type" không có trên Windows — DPI scaling của Windows là tương đương.
- **Đối tượng:** quản lý xưởng nội thất xem tổng quan tiến độ toàn bộ dự án trong 30 giây rồi bấm xuống chi tiết. Không phải màn thợ mở đầu ca (màn mở mặc định vẫn là S0).
- **Luận điểm của màn (thesis):** "Xem rồi bấm biểu đồ để xuống chi tiết" — 6 biểu đồ cố định, mỗi cái trả lời đúng 1 câu hỏi, 1 bộ lọc chung, 1 nút chính duy nhất.
- **Phạm vi áp dụng của HIG:** nguyên tắc (8 nguyên tắc) + nền tảng (accessibility, color, typography, layout, writing) áp dụng đầy đủ; quy ước riêng của macOS (menu bar, Dock, window controls, Liquid Glass) **không** áp dụng theo nghĩa đen — chỉ lấy nguyên tắc đằng sau nó.

## 2. Summary

**Đánh giá chung: Good.** Không có phát hiện Critical; 2 High, 6 Medium, 3 Low. Màn hình có nền tốt: 1 nút chính duy nhất, focus bàn phím thấy được, tương phản chữ chính đạt 17,14:1, biểu đồ dùng trục gốc 0, trạng thái trống/lỗi đúng mẫu nhà, bản in đen trắng có bảng số. Điểm sẽ nhớ về màn này: **6 biểu đồ cố định, mỗi cái trả lời đúng 1 câu hỏi bằng tiếng Việt của thợ** — đó là điểm mạnh cần giữ, không phải điểm cần sửa. 2 điểm High đều sửa được bằng thay đổi nhỏ trong code (đổi 1 mã màu chữ, thêm focus + phím Enter cho thẻ bấm được) — không cần vẽ lại màn hình.

## 3. Critical

**Không có.** Không phát hiện nào làm màn hình không dùng được. Chữ đỏ 4,22:1 ở H-1 chỉ thiếu 0,28 so với chuẩn và chỉ là hậu tố trong 1 dòng (thông tin vẫn có bằng chữ "Quá hạn") nên xếp High, không xếp Critical. Drill-down chỉ dùng chuột ở H-2 có đường vòng qua sidebar bằng bàn phím nên cũng không phải Critical.

## 4. Improvements

### H-1 — Chữ đỏ "· Quá hạn N" trong BĐ5 chỉ đạt 4,22:1, dưới chuẩn 4,5:1
- **Mức:** High
- **What:** Trong BĐ5 "Tiến độ theo dự án", mỗi hàng có dòng `%` + hậu tố `· Quá hạn N` màu đỏ `#EF4444` (14px, Bold) trên nền thẻ `#1E222D` (`DashboardView.xaml.cs`, RenderChart5). Tương phản tính lại: **4,22:1**. Chữ 14px ≈ 10,5pt Bold — chưa tới ngưỡng chữ lớn của WCAG (14pt Bold) nên vẫn phải đạt 4,5:1.
- **Why:** `accessibility.md › Vision`: "Strive to meet color contrast minimum standards... Up to 17 pts | All | 4.5:1". Đây là chữ duy nhất trên màn không đạt chuẩn — mọi cặp chữ khác đều đạt (chữ chính 17,14:1; chữ phụ 9,79:1; trắng trên tím 5,7:1).
- **Fix:** Đổi **màu chữ** sang đỏ nhạt `#F87171` (**5,74:1** trên cùng nền thẻ, đã tính lại) — chỉ đổi chỗ dùng làm chữ. Giữ nguyên `#EF4444` cho **tô cột** BĐ2 (màu tô không phải chữ, không chịu chuẩn 4,5:1). Không đổi nghĩa màu: đỏ vẫn là quá hạn.

### H-2 — Drill-down chỉ dùng được bằng chuột, không có đường bàn phím
- **Mức:** High
- **What:** Bấm 1 cột/hàng trong 4 biểu đồ vẽ (Plot1/2/3/6) và bấm 1 dòng trong BĐ4/BĐ5 đều chỉ gắn `MouseLeftButtonUp` (`DashboardView.xaml.cs`, Plot_Click + 2 handler dòng). Không control nào trong 6 thẻ là focusable, không có `KeyDown` Enter/Space, không có vòng focus. Người dùng chỉ dùng bàn phím không bấm xuống chi tiết được từ dashboard — mà drill-down chính là tương tác định nghĩa của màn này.
- **Why:** `accessibility.md › Speech`: "Let people use the keyboard alone to navigate and interact with your app."; `charts.md › Best practices`: "Make an interactive chart easy to navigate when using keyboard commands (including full keyboard access) or Switch Control."
- **Fix:** Cho mỗi thẻ biểu đồ và mỗi dòng BĐ4/BĐ5 nhận focus (`Focusable`, `TabIndex` theo thứ tự đọc) + `KeyDown` Enter/Space gọi đúng hàm drill-down hiện có + vòng focus tím 2px đã có sẵn (`PurpleFocusVisual` trong `App.xaml`). Không cần vẽ lại: focus ring đã có, chỉ cần gắn vào thẻ/dòng. **Giảm nhẹ:** các màn đích (S1/S3/S4) đều tới được bằng bàn phím qua sidebar nên người dùng bàn phím vẫn lấy được dữ liệu — chỉ mất đường tắt từ dashboard.

### M-1 — "Chờ quá 3 ngày" chỉ khác nhau bằng màu, không có dấu hiệu khác
- **Mức:** Medium
- **What:** Trong BĐ4, dòng chờ quá 3 ngày (`TooLong`) và dòng chờ thường có cùng chữ "chờ N ngày", cùng cỡ 13px, cùng Bold — chỉ khác màu (vàng `#F59E0B` vs chữ phụ `#C6CBD8`) (`DashboardView.xaml.cs`, RenderChart4). Người không phân biệt được vàng/xám không nhận ra mốc "quá 3 ngày".
- **Why:** `color.md › Inclusive color`: "Avoid relying solely on color to differentiate between objects, indicate interactivity, or communicate essential information... provide the same information in alternative ways so people with color blindness or other visual disabilities can understand it."; `accessibility.md › Vision`: "Convey information with more than color alone... Offer visual indicators, like distinct shapes or icons, in addition to color."
- **Fix:** Thêm dấu hiệu không phải màu cho dòng quá 3 ngày — ví dụ chữ "quá 3 ngày" ngay sau số ngày, hoặc ký hiệu `▲`/`!` trước dòng. Giữ màu vàng như hiện tại; chỉ thêm 1 dấu hiệu. Kiểm thử xác nhận bằng mắt trên máy thật.

### M-2 — Nhãn trục biểu đồ 12px và chuỗi nhãn quá dài, có nguy cơ cắt khi phóng to chữ
- **Mức:** Medium
- **What:** Trục biểu đồ dùng `FontSize = 12` (≈ 9pt) cho mọi nhãn (`DashboardView.xaml.cs`, MakeCategoryAxis + 2 LinearAxis). Nhãn danh mục nối cả tên + số + phần trăm vào 1 chuỗi, ví dụ "Chờ nghiệm thu — 2 (17%)" (BĐ1), "Tên người — số" (BĐ2/BĐ6). OxyPlot không wrap nhãn trục; ở DPI 125%/150% của Windows, nhãn dài có thể bị cắt hoặc bóp hẹp vùng vẽ.
- **Why:** `typography.md › Ensuring legibility`: bảng macOS — default 13 pt, minimum 10 pt (≈ 13,3px); 12px (≈ 9pt) dưới mức tối thiểu. `charts.md › Axes`: "ensure that labels on a vertical axis are as short as possible without losing clarity."; `typography.md › Supporting Dynamic Type`: "Make sure your app's layout adapts to all font sizes... text isn't cropped or doesn't overlap."
- **Fix:** (1) Tăng nhãn trục lên **13px** (vừa đủ mức tối thiểu desktop, khớp cỡ chữ mô tả thẻ đã có). (2) Rút nhãn danh mục chỉ còn **tên** ("Chờ nghiệm thu", "Tên người") — số + % đã hiện sẵn ngoài cột bằng `LabelFormatString = "{0}"` nên không mất thông tin. Kiểm thử xác nhận ở DPI 150% trên máy thật trước khi chốt.

### M-3 — Không có breakpoint responsive trên WPF: 2 cột bóp lại khi cửa sổ hẹp
- **Mức:** Medium
- **What:** Lưới dashboard là 2 cột `*` cố định × 3 hàng, không có trigger đổi bố cục theo chiều rộng cửa sổ (`DashboardView.xaml`). Thu hẹp cửa sổ (ví dụ nửa màn hình ~800px) thì mỗi thẻ chỉ còn ~360px — nhãn trục dài (xem M-2) và hàng lọc 1 hàng sẽ bị bóp. Bản Web của cùng màn (V1.2-6) đã có quy tắc 1 cột trên điện thoại hẹp.
- **Why:** `layout.md › Adaptability`: "Design a layout that adapts gracefully and consistently... Layout follows available space, not device or orientation, with the same functions at any size."
- **Fix:** Thêm 1 breakpoint theo chiều rộng (ví dụ dưới ~900px chuyển lưới sang 1 cột, 6 thẻ xếp dọc) — mirror đúng quy tắc 1 cột đã có của bản Web. Giữ nguyên thứ tự BĐ1–BĐ6 và giữ đủ chức năng ở mọi chiều rộng.

### M-4 — Mô tả thẻ hỏi câu hỏi nhưng không tóm tắt đáp án
- **Mức:** Medium
- **What:** Mỗi thẻ có tiêu đề + 1 dòng mô tả dạng câu hỏi ("Còn bao nhiêu việc đang mở, ở trạng thái nào?"). Không thẻ nào (trừ BĐ4 có số lớn) tóm tắt đáp án ngay dưới tiêu đề — người xem phải đọc hết biểu đồ mới biết kết luận. Đây là quyết định P-1 đã chốt ở V1.2, nên phát hiện này là đề xuất, không phải lỗi.
- **Why:** `charts.md › Descriptive content`: "Summarize the main message of your chart to help make it approachable and useful for everyone... provide a title and subtitle that succinctly describe the expected [message], giving people the most important information without requiring them to examine the details of the chart."; `charting-data.md › Designing effective charts`: "Aid comprehension by adding descriptive text to the chart... a brief descriptive text that serves as a headline or summary for a chart."
- **Fix:** Giữ câu hỏi làm mô tả, thêm 1 dòng tóm tắt ngắn mang con số chính — ví dụ BĐ1: "Mở 8 việc — nhiều nhất Đang làm (4)"; BĐ3: "Tuần này xong 3, cao nhất 8 tuần qua". Nếu thêm dòng làm thẻ chật thì thay câu hỏi bằng tóm tắt (câu hỏi chuyển vào tooltip "Bấm để xem chi tiết" đã có). Quyết định thuộc Giám đốc — không tự đổi.

### M-5 — Chỉ có giao diện tối, không theo chế độ sáng/tối của hệ thống
- **Mức:** Medium
- **What:** App chỉ có 1 theme tối (`#0F1117`/`#1E222D`), không có bản sáng, không theo cài đặt Light/Dark của Windows. Đây là quyết định brand đã chốt từ V1 (dark brand), nên phát hiện này là nêu trade-off, không phải yêu cầu đổi ngay.
- **Why:** `dark-mode.md › Best practices`: "Ensure that your app looks good in both appearance modes."; `color.md › Best practices`: "Make sure all your app's colors work well in light, dark, and increased contrast contexts... If you define a custom color, make sure to supply light and dark variants."
- **Fix:** Ghi nhận quyết định dark-only vào thiết kế (đã là brand) và kiểm tra tối thiểu: bật Increase Contrast trên Windows xem chữ phụ `#C6CBD8` còn đọc được không. Bản sáng chỉ làm khi Chủ tịch quyết đổi brand — không làm trong V1.2.

### M-6 — Thẻ biểu đồ bấm được nhưng không có trạng thái nhấn, dấu hiệu bấm yếu
- **Mức:** Medium
- **What:** 6 thẻ đều bấm được (drill-down) nhưng nhìn y hệt thẻ tĩnh: dấu hiệu duy nhất là con trỏ Hand + tooltip "Bấm để xem chi tiết" khi rê chuột. Bản sao thử (việc 62) chỉ thêm hover đổi viền `#2A2F3F` → `#3A415A` — vẫn là hover-only, không có trạng thái nhấn, không có dấu hiệu thường trực nào cho biết thẻ bấm được.
- **Why:** `buttons.md › Best practices`: "Always include a press state for a custom button. Without a press state, a button can feel unresponsive, making people wonder if it's accepting their input."; `layout.md › Visual hierarchy`: "Differentiate controls from content."
- **Fix:** Thêm trạng thái nhấn cho thẻ (ví dụ viền tối hơn/đậm hơn khi nhấn, dùng trigger `IsPressed` trong style `ChartCard` đã có ở bản sao) + giữ hover hiện tại. Không thêm nút "Xem chi tiết" vào từng thẻ (thừa, phá nhịp 6 thẻ đã chốt). Kiểm thử xác nhận bằng mắt: hover + nhấn phải nhìn thấy rõ trên máy thật.

### L-1 — Nút "Thử lại" trong từng thẻ tải lại cả màn, rộng hơn vị trí của nó
- **Mức:** Low
- **What:** Mỗi thẻ lỗi có nút "Thử lại" riêng, nhưng bấm nút ở thẻ nào cũng gọi `Refresh()` tải lại cả 6 thẻ (`DashboardView.xaml.cs`, Retry_Click + ghi chú đầu file). Người dùng tưởng chỉ tải lại thẻ đó.
- **Why:** `design-principles.md › Agency`: "Help people recover from mistakes... make it easy." — nút sửa lỗi nên làm đúng phạm vi mà vị trí của nó hứa hẹn.
- **Fix:** Giữ hành vi (tải lại cả màn là rẻ nhất vì dữ liệu tính chung 1 lần — đã ghi rõ trong code), chỉ sửa nhãn cho đúng phạm vi: tooltip "Tải lại toàn bộ Dashboard" trên nút "Thử lại". Không cần tách tải lại từng thẻ.

### L-2 — Lỗi xuất báo cáo dùng MessageBox modal, thay vì phản hồi trong giao diện
- **Mức:** Low
- **What:** Khi chưa có dữ liệu hoặc xuất lỗi, code dùng `MessageBox.Show` (modal, chặn toàn màn) (`DashboardView.xaml.cs`, Export_Click). Trong lúc xuất thì đã làm đúng (thanh tiến độ % + nút Hủy, không khóa app) — chỉ bước báo lỗi là modal.
- **Why:** `SKILL.md › Lens 4`: "Feedback lives in the interface, not in alerts. Alerts are rare, direct, never shown on launch, never used for common undoable actions."
- **Fix:** Hiện lỗi xuất ngay trên dòng trạng thái của màn ("Không xuất được báo cáo — bấm Xuất báo cáo để thử lại") thay vì MessageBox. Đây là pattern chung của app (MessageBox dùng ở nhiều màn V1) nên chỉ đổi ở S7 khi Giám đốc đồng ý đổi pattern — không tự đổi riêng 1 màn.

### L-3 — Không có phím tắt nào cho thao tác chính của màn
- **Mức:** Low
- **What:** Grep toàn bộ project WPF: không có `KeyBinding`/`InputBinding` nào. Dashboard không có phím tắt cho Xuất báo cáo (Ctrl+P) hay tải lại (F5/Ctrl+R).
- **Why:** `designing-for-macos.md › Best practices`: "Handle keyboard shortcuts to help people accelerate actions and use keyboard-only work styles."; `cross-platform.md › Desktop`: "standard shortcuts" là 1 trong các quy ước desktop cần kiểm.
- **Fix:** Thêm 2 phím tắt chuẩn ở mức app (không riêng S7): Ctrl+P = Xuất báo cáo, F5 = tải lại màn hiện tại. Ghi vào thiết kế để các màn sau theo cùng 1 bộ. Không thêm phím tắt riêng lẻ cho từng biểu đồ.

## 5. Craft notes

- **Point of view:** Màn này có luận điểm rõ — "6 câu hỏi, 6 biểu đồ, bấm xuống chi tiết" — và nó là thứ sẽ được nhớ. Đây là utility yên tĩnh có chủ đích (deliberate quiet utility): không hero, không gradient, không decoration. Đúng với nguyên tắc Simplicity ("Include just what's necessary") và Delight ("Don't mistake delight for decoration"). **Không cần thêm điểm nhấn trang trí nào.**
- **Không phải template:** Nền tối + tím phẳng đặc + chữ tiếng Việt của thợ + 6 biểu đồ trả lời câu hỏi xưởng — không rơi vào 3 mẫu generated mà skill nêu (cream/serif/terracotta, near-black/acid-green, broadsheet hairline). Bản deal sáng của ui-ux-pro-max (nền `#F8FAFC`, primary xám, accent cam) đã bị loại đúng — giữ brand là quyết định đúng.
- **Typography:** 1 typeface (Segoe UI), thang rõ 22/16/14/13/12, weight 400/700 — đúng "Minimize the number of typefaces you use" (`typography.md › Conveying hierarchy`). Điểm trừ duy nhất là 12px ở trục (M-2).
- **Boldness spent in one place:** Tím chỉ dùng cho 1 nút chính duy nhất — đúng `branding.md` (brand color saved for primary actions). Cyan làm màu dữ liệu thống nhất 6 thẻ; đỏ/vàng/xanh lá mỗi màu 1 nghĩa. Không có màu thừa.
- **Remove one accessory:** Không còn gì để bỏ. Dòng trạng thái "Dữ liệu tính tới HH:MM · Đã lưu trên máy" tưởng thừa nhưng là feedback về độ tươi của dữ liệu — giữ. Nếu phải bỏ 1 thứ thì bỏ câu hỏi trong mô tả thẻ khi đã có dòng tóm tắt (M-4) — nhưng đó là quyết định của Giám đốc.
- **Bản sao thử (việc 62) qua góc nhìn này:** hover đổi viền là dịch đúng "card hover" sang WPF — không nâng/không bóng/không lệch layout, đúng chính rule của skill gốc. Giữ được; chỉ cần thêm trạng thái nhấn (M-6) thì mới đủ.

## 6. What works — giữ nguyên khi sửa

- **1 nút chính duy nhất** "Xuất báo cáo (in/PDF)" tím, 48px, góc phải thanh trên — đúng `buttons.md › Style`: "use a button that has a prominent visual style for the most likely action... Keep the number of prominent buttons to one or two per view."
- **Focus bàn phím thấy được:** viền tím 2px (`PurpleFocusVisual`) trên mọi nút/ô nhập, thứ tự tab = thứ tự nhìn thấy (`App.xaml`, P-5). Chỉ thiếu gắn focus vào thẻ/dòng bấm được (H-2).
- **Tương phản chữ chính đạt chuẩn, đã tính từ số thật:** chữ chính 17,14:1; chữ phụ trên thẻ 9,79:1; trắng trên tím 5,7:1; vàng 7,4:1; cyan 6,54:1; xanh lá 6,97:1 — tất cả ≥ 4,5:1.
- **Trục gốc 0 cho mọi biểu đồ cột** (`Minimum = 0, AbsoluteMinimum = 0`) — đúng `charts.md › Axes`: bar charts dùng 0 làm gốc để so sánh chiều cao cột được.
- **Tiêu đề + mô tả 1 dòng cho mọi thẻ** (P-1) — đúng `charts.md › Descriptive content`: "Write descriptions that help people understand what a chart does before they view it."
- **Trạng thái trống/lỗi đúng mẫu nhà:** giữ tiêu đề thẻ + 1 câu + nút "Thử lại"; không bao giờ hiện lỗi lặng lẽ thành "không có dữ liệu"; DB trống hiện 1 nút "+ Tạo việc đầu tiên" thay vì 6 biểu đồ rỗng.
- **Bản in đen trắng đọc được:** chữ đen nền trắng + bảng số liệu dưới mỗi biểu đồ (V1.2-7) — không chỉ dựa vào màu.
- **Không pie/donut, không 3D, không 2 trục** — đúng `charting-data.md`: "prefer using common chart types."
- **Drill-down giữ đúng phạm vi quyền:** user không phải Quản lý thì preset thêm `VisibleToUserId` — đúng nguyên tắc Responsibility.
- **Bộ lọc áp dụng ngay, không nút "Áp dụng"** — đúng Simplicity/Agency; nút "Xóa bộ lọc" về lại mặc định đã chốt.
- **Không có thông tin quan trọng ở đáy cửa sổ** — nút chính ở thanh trên, dòng trạng thái ở gần trên; đúng `layout.md › Desktop`: "Avoid placing controls or critical information at the bottom of a window."
- **Không dùng màu làm thông tin duy nhất ở các biểu đồ chính:** BĐ1/BĐ2/BĐ6 đều có nhãn số ngoài cột; BĐ5 có % bằng chữ; BĐ4 có số ngày bằng chữ. Chỉ mốc "quá 3 ngày" là ngoại lệ (M-1).

## 7. Platform notes

- **WPF ≠ Apple platform:** các quy ước riêng của macOS (menu bar chứa mọi lệnh, Dock, window controls hệ thống, Liquid Glass) không áp dụng theo nghĩa đen. Đã dịch sang tương đương WPF: sidebar là điều hướng chính (6 mục, tối đa 2 cấp — đúng tinh thần `sidebars.md`); mọi lệnh đều tới được qua sidebar + nút trong màn; cửa sổ resize được (khung WPF chuẩn).
- **Không có Dynamic Type trên Windows:** tương đương là DPI scaling của Windows (125%/150%). Thiết kế chưa ghi rõ hành vi ở DPI lớn — Kiểm thử cần xác nhận M-2/M-3 trên máy thật ở 150%.
- **Không dùng SF Symbols / icon:** màn này không có icon nào — không phải thiếu sót, không cần thêm icon trang trí. Nếu sau này thêm icon (ví dụ cho mốc "quá 3 ngày" ở M-1) thì dùng 1 bộ icon thống nhất, cùng weight với chữ bên cạnh (`icons.md` qua `typography.md`).
- **Không dùng blur/translucency:** thẻ phẳng, không bóng — đúng `color.md › Liquid Glass color` (blur chỉ dùng cho lớp chức năng nổi, không dùng trong nội dung). Không cần thêm Liquid Glass cho màn này.
- **Bản Web (V1.2-6) không thuộc phạm vi review này:** cùng 6 biểu đồ + bộ lọc nhưng bố cục 1 cột + drawer lọc. Các phát hiện về màu chữ (H-1), nhãn trục (M-2), tóm tắt đáp án (M-4), dark-only (M-5) áp dụng chung cho cả 2 bản; phát hiện về breakpoint (M-3) và bàn phím (H-2) chỉ áp cho bản WPF.
- **Chữ hoa:** Apple dùng title-style cho nút/tiêu đề; tiếng Việt không có quy tắc đó — màn dùng sentence case nhất quán ("Xuất báo cáo (in/PDF)", "Xóa bộ lọc") là đúng, không phải phát hiện.

## 8. Ghi chú kiểm chứng (không phải phát hiện)

- **Tài liệu vs code lệch 1 chỗ:** `THIET-KE-UI.md` V1.2-3 ghi đổi lọc thì "hiện 'Đang tải…' 1 dòng trên mỗi thẻ đang tải", nhưng code ghi rõ **không có** trạng thái "Đang tải…" riêng (dữ liệu tính đồng bộ trên SQLite local, không chạy nền). Không phải lỗi thiết kế — chỉ cần sửa 1 trong 2 bên cho khớp (hoặc thêm trạng thái tải, hoặc sửa câu trong tài liệu).
- **Bản sao thử việc 62:** diff với code đang ship chỉ đúng style `ChartCard` + 6 dòng Border; Giám đốc đã tự build lại 0 Warning, 0 Error. Review này xác nhận hover đổi viền không phá gì — chỉ cần thêm trạng thái nhấn (M-6).
- **Thư viện biểu đồ:** thiết kế ghi "không chốt" và yêu cầu kiểm LICENSE thật trước khi giao code (LiveCharts/OxyPlot). Code đang dùng OxyPlot — Kiểm thử độc lập xác nhận LICENSE khi kiểm tra bản sao (việc 68) thì ghi vào hồ sơ; review này không kiểm lại giấy phép.

**Cho Kiểm thử độc lập:** (1) đo lại tương phản sau khi đổi `#F87171` cho chữ đỏ (phải ≥ 4,5:1); (2) test bàn phím: Tab tới từng thẻ/dòng, Enter drill-down đúng màn đã lọc; (3) xem bằng mắt trên Windows thật ở DPI 100% và 150%, cửa sổ hẹp ~800px (M-2/M-3/M-6); (4) xác nhận code đang ship không đổi (review này chỉ đọc, không sửa file nào).
