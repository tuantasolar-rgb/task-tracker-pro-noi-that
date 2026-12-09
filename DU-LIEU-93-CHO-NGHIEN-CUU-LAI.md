# Dữ liệu việc 93 cho đợt nghiên cứu lại từ đầu (việc 95)

> Lệnh Chủ tịch 10:05 ngày 09/12/2026: NGHIÊN CỨU LẠI Task Tracker Pro TỪ ĐẦU (giao diện + chức năng), THAY lệnh kiểm tra giao diện 2.0.2 lúc 10:04 (việc 93). Việc 94 (Kiểm thử kiểm lại danh sách 93) cũng đã dừng. Việc nghiên cứu lại là việc 95, Đội Nghiên cứu đang làm.
> File này KHÔNG phải danh sách sửa 2.0.2 — đó là đầu ra đã bị thay thế. Đây chỉ là dữ liệu đầu vào đã kiểm chứng bằng code cho việc 95: các điểm thiếu chuyên nghiệp cụ thể tìm được trước khi dừng.
> Phạm vi đã đọc: MainWindow + App.xaml, S0, S7, S11, S12, S13, S16, Web (wwwroot) — do Trưởng phòng tự đọc; S1, S2, S3, S4, ViewHelper — do phòng đọc (subagent, đã đối chiếu). CHƯA ĐỌC: S5 Tạo/sửa việc, S6 Cài đặt & Sao lưu, S8 Kho, S9 Phiếu kho, S10 Tạo phiếu kho, S14 Hợp đồng, S15 Gantt, các hộp thoại MaterialDialog/MaterialDetailDialog/SlipDetailDialog/ImportDialog/BaselineConfirmDialog/QuickCalcConfirmDialog — việc 95 cần đọc nốt.
> Mỗi điểm ghi file:line + giá trị hiện tại + vì sao thiếu chuyên nghiệp + sửa thành gì. Điểm nào là nhận định (không phải lỗi cứng) đã ghi rõ.

## Chuẩn đối chiếu đã kiểm chứng:

- Demo: thẻ bo rounded-xl 12px (44×) / rounded-2xl 16px (19×), padding p-5 20px (10×) / p-6 24px (3×), gap 16–24px, số KPI text-2xl 24px (4×), sidebar w-64 256px, nút h-10 40px, nhãn text-xs 12px (68×).
- Nhà: nền #0F1117, thẻ #1E222D, bo 8px, lề trong 16px, cách nhau 16px, viền #2A2F3F, tím #7C3AED, nút 48px, chữ 14px/tiêu đề 22px, 1 màn 1 nút chính.
- sloplint trên Web wwwroot đã chạy: clean 0 FAIL, 0 REFLEX, 0 WARN (2 file) — Web qua cổng Hallmark; các điểm Web dưới đây là chi tiết tinh, không phải slop.

## A. Toàn app (MainWindow + App.xaml)
- A1. Cửa sổ mặc định 1280×800 (MainWindow.xaml:5), không có MinWidth/MinHeight/WindowState trong MainWindow.xaml.cs (grep 0 kết quả) — trên màn 1366×768 cửa sổ cao hơn màn hình 32px, mép trên/dưới bị cắt.
- A2. Sidebar chỉ 200px (MainWindow.xaml:48) so với demo 256px; 12 mục NavButton cao 52px (App.xaml) = 624px + BackupWarn + dòng "Web thợ: localhost:8080" — chật ở cửa sổ 800px, tràn ở cửa sổ nhỏ hơn.
- A3. Dòng "Web thợ: localhost:8080" (MainWindow.xaml:66) nằm trong sidebar điều hướng — chuỗi kỹ thuật thô, không phải chỗ của nó (đưa vào Cài đặt hoặc dòng trạng thái).
- A4. UserPicker 180px là ComboBox cao 48px (style chung) đặt trong thanh trên cao 56px (MainWindow.xaml:24) — chỉ còn 4px lề trên/dưới, chật.
- A5. KHÔNG có style nút nhỏ (compact) trong toàn app: mọi nút inline đều dùng Primary/Secondary 48px (xem S7, S13, S16) — demo dùng nút inline 40px. Đây là nguyên nhân hệ thống của nhiều điểm dưới đây.

## B. S0 Việc hôm nay (TodayView)
- B1. 3 thẻ số dùng BorderThickness="0,4,0,0" (TodayView.xaml:20,24,28) — viền trên 4px màu trên thẻ bo tròn: đúng pattern Hallmark/Impeccable/Unslop đã bắt (border-accent-on-rounded). Web đã bỏ, WPF S0 vẫn còn cả 3 thẻ.
- B2. Màn trống: TodayView.xaml.cs:43 chỉ hiện EmptyText, 4 tiêu đề mục ("Quá hạn"/"Hôm nay"/"Sắp tới"/"Chờ nghiệm thu") là XAML tĩnh nên VẪN hiện với danh sách trống bên dưới — màn trống hiện 1 câu + 4 tiêu đề đậm không có nội dung.
- B3. Dòng meta việc quá hạn dùng Red #EF4444 (ViewHelper.cs:86-88) ở 14px = tương phản 4,22:1, dưới ngưỡng 4,5:1. Dashboard đã sửa sang RedText #F87171 (việc 72) nhưng TaskRow chưa sửa.
- B4. Số "Chờ nghiệm thu" màu vàng + viền trên vàng: 3 thẻ = 3 khoảnh khắc màu, vi phạm nguyên tắc Unslop đã chốt "1 khoảnh khắc màu duy nhất là số Quá hạn đỏ".

## C. S7 Dashboard
- C1. Hàng lọc là StackPanel ngang không wrap (DashboardView.xaml:60-73): Dự án 200 + Người 170 + Khoảng ngày 150 + Từ 150 + Đến 150 + nút Xóa ~140 + nhãn/lề ≈ 1.350px khi hiện Từ/Đến, ≈ 930px khi không — rộng nội dung ở cửa sổ 1280 chỉ 1.032px → nút "Xóa bộ lọc" bị cắt khi chọn khoảng ngày tùy chọn.
- C2. Nút "Mở Zalo Hub →" trong tiêu đề thẻ nhật ký là SecondaryButton 48px (DashboardView.xaml:333) — nút 48px trong đầu thẻ 16px, lấn át thẻ. Cùng họ với A5.
- C3. ChartCard Margin="8" (DashboardView.xaml:25) → lề ngoài 24+8=32px, khoảng cách giữa thẻ 16px — không đều (ngoài gấp đôi trong).
- C4. 4 thẻ KPI cùng TabIndex="9" (DashboardView.xaml, KpiCard1-4) — trùng TabIndex (chạy được nhờ thứ tự tài liệu nhưng cẩu thả).
- ĐÃ KIỂM TRA, KHÔNG PHẢI LỖI: lưới KPI có 2 hàng 110px trong XAML nhưng ApplyResponsiveLayout (DashboardView.xaml.cs:723-772) xóa và dựng lại lúc chạy (rộng 1 hàng, hẹp 2 hàng) — không có dải trống 110px. Nhãn trục biểu đồ đã là 13px (.cs:209,342,359,482,509,543) — sửa Apple đã vào.

## D. S11 Báo giá
- D1. Hàng lọc StackPanel không wrap (QuotesView.xaml:44-53): 170+260+150+150+nút ~140+nhãn/lề ≈ 1.180px > 1.032px → nút "Xóa bộ lọc" bị cắt ở cửa sổ mặc định 1280.
- D2. Chuyển chế độ [Danh sách | Pipeline] là 2 SecondaryButton giống hệt nhau (QuotesView.xaml:36-39); ListMode_Click/PipelineMode_Click (QuotesView.xaml.cs:318-320) chỉ đổi cờ, KHÔNG đổi trạng thái hiển thị nút — không biết đang ở chế độ nào nếu không nhìn nội dung.
- D3. Hàng danh sách: Margin dưới 8px + Padding dọc 10px (QuotesView.xaml.cs:127-128) so với chuẩn nhà 16px/16px — mật độ khác S0 (thẻ việc cách nhau 16px, lề trong 16px). Hai màn cùng app, hai nhịp khác nhau.

## E. S12 Soạn báo giá
- E1. Hàng hạng mục TRÀN và BỊ CẮT: mô tả 320 + SL 70 + đơn vị 70 + đơn giá 130 + loại 110 + thành tiền 140 + ↑ 120 (SecondaryButton MinWidth 120) + ↓ 120 + Xóa ~60 + lề ≈ 1.188px, trong khi chỗ chứa trong Expander ở cửa sổ 1280 chỉ ≈ 1.000px. ScrollViewer S12 chỉ cuộn dọc, KHÔNG cuộn ngang → nút "Xóa" (và 1 phần nút ↓) bị cắt, không bấm được ở cửa sổ mặc định. Nguyên nhân gốc: nút ↑/↓ 1 ký tự mà rộng tối thiểu 120px vì dùng style SecondaryButton (QuoteEditView.xaml.cs:417-419).
- E2. Hàng hạng mục KHÔNG có tiêu đề cột — 7 ô nhập không nhãn (mô tả/SL/đơn vị/đơn giá/loại/thành tiền) — người dùng phải đoán ô nào là ô nào. Demo luôn có tiêu đề cột cho bảng.
- E3. Tổng tiền dùng FontSize 15 (QuoteEditView.xaml.cs:234) — cỡ chữ lẻ, không có trong thang nhà (13/14/16/22).

## F. S13 BOM + khối Tính nhanh
- F1. Chữ trùng: placeholder trong ô "% hao hụt chung" ghi "Để trống = dùng % đã lưu" (BomView.xaml.cs:197-202) VÀ ngay dưới ô nhập lại có 1 dòng "Để trống = dùng % hao hụt đã lưu từng dòng." (BomView.xaml.cs:215-218) — cùng 1 ý nói 2 lần, 1 trong ô 1 ngoài ô.
- F2. Nút "Tạo phiếu XK" là ActionButton primary — ĐÃ KIỂM TRA dùng đúng style PrimaryButton 48px, không phải lỗi.
- F3. Hộp công thức 13px + ghi chú 13px — đúng chuẩn; không có số demo 1,35/12m/4 cặp — đúng thiết kế.

## G. S16 Zalo Hub
- G1. Khung chat cao CỐ ĐỊNH 560px (ZaloView.xaml:58), VerticalAlignment Top — ở cửa sổ 800px vừa khít, ở màn 768px thì ô nhập + nút "Soạn tin" ở đáy bị cắt khỏi vùng nhìn thấy (MainGrid không cuộn ngoài).
- G2. 4 nút PrimaryButton tím 48px cùng hiện trên 1 màn: "+ Tạo Nhóm Zalo Dự Án Mới" (toolbar), "Soạn Báo Cáo Tiến Độ" (đầu khung chat), "Soạn tin" (ô nhập), "+ Tạo nhóm Zalo" (màn trống) — vi phạm "tối đa 1 nút chính mỗi màn".
- G3. Nút bật/tắt "Đưa nhóm vào Quét & Nhắc" là SecondaryButton 48px (ZaloView.xaml:75) với FontSize 13 — công tắc mà to bằng nút hành động chính.
- G4. Nút "Sao chép" / "Đánh dấu đã gửi" trong bong bóng chat là SecondaryButton 48px với FontSize 12 (ZaloView.xaml.cs:246,251) — nút 48px, chữ 12px, nằm trong bong bóng chat Padding 12 — lấn át cả bong bóng.
- G5. Nút "+ Thêm" thành viên là SecondaryButton 48px trong đầu thẻ phải (ZaloView.xaml:118) — cùng họ A5/C2.
- G6. Nút "🔔 Quét & Nhắc Việc Quá Hạn" có emoji trong nhãn (ZaloView.xaml:36) — nhà không dùng emoji trong nhãn nút (trừ tên mẫu nhắc đã chốt giữ nguyên chữ demo).

## H. Web (wwwroot đã đăng — Hallmark, sloplint clean)
- H1. 7 tab flex:1, wrap 2 hàng (styles.css: .tabs) — hàng 1 có 4 tab, hàng 2 có 3 tab kéo giãn bằng flex:1 → 3 tab hàng dưới RỘNG HƠN hẳn 4 tab hàng trên, không đều.
- H2. Thẻ số .stat padding 12px 4px (styles.css) — lề ngang chỉ 4px, nhãn "Việc chờ nghiệm thu" 13px phải ngắt 2–3 dòng trong thẻ ~102px; chuẩn nhà 16px, demo 16–20px.
- H3. 4 bán kính bo khác nhau trên Web: chip 4px, tab/nút/stat 6px, thẻ 10px, drawer 16px — trong khi WPF thống nhất 8px. Hai mặt không cùng 1 hệ bo.
- H4. Tab đang chọn dùng nền --color-cool-soft (xanh dương nhạt, styles.css: .tabs button.active) — không phải tím #7C3AED, mâu thuẫn chú thích trong chính file ("tím là màu thương hiệu, giữ nguyên ở mọi độ sâu").
- H5. Nhãn trục biểu đồ cột .col-label vẫn 12px (styles.css) — WPF đã sửa lên 13px (việc 72), Web chưa sửa.
- H6. styles.css còn ~90 dòng token landing-page chết: --section-gap 144px/176px, --container 1440px, --gutter 64px, quy tắc [data-slot] duotone ảnh — không màn nào dùng; cặn từ template Hallmark, không ảnh hưởng hiển thị nhưng làm file nặng/rối. (Ưu tiên thấp.)

## I. Phần phòng đọc thêm (S1/S2/S3/S4, ViewHelper)

### Dùng chung — ViewHelper.cs (ảnh hưởng S0/S1/S2/S4)
- I1. ViewHelper.cs:87 — dòng meta của TaskRow dùng Resources["Red"] (#EF4444) cho chữ quá hạn 14px → 4,22:1, dưới chuẩn 4,5:1. Sửa thành Resources["RedText"] (#F87171). (Trưởng phòng + phòng cùng kiểm chứng độc lập — 2 lần.)
- I2. ViewHelper.cs:109 — thanh tiến độ trong thẻ việc Height = 6 — mỏng, khó thấy so với demo (thanh 10px). Đề xuất tăng lên 8–10px. (Nhỏ.)
- I3. ViewHelper.cs, dòng meta — cờ "Thiếu vật tư" nằm chung trong cùng 1 TextBlock nên chỉ hiện màu xám phụ (hoặc đỏ khi quá hạn), không bao giờ hiện vàng #F59E0B như quy tắc ngữ nghĩa "thiếu vật tư = vàng". Đề xuất: tách "Thiếu vật tư" thành chip/đoạn chữ vàng riêng. (Nhỏ.)

### S1 Danh sách việc (TaskListView.xaml)
- I4. TaskListView.xaml:21–27 — hàng lọc 1 hàng gồm 6 ô (260+200+170+170+130+190 = 1.120px) + 6 khoảng cách 12px + 2 checkbox "Quá hạn"/"Chờ nghiệm thu" (~200px) → tổng ~1.400px, vùng làm việc ở cửa sổ 1366px chỉ còn ~1.118px (trừ sidebar 200px + lề 24px×2). StackPanel ngang không wrap, không cuộn ngang → các ô bên phải (lọc mẫu, 2 checkbox) bị cắt mất trên laptop thường. Sửa: WrapPanel hoặc chia 2 hàng lọc. (Cùng họ với C1/D1.)
- I5. TaskListView.xaml:21 — SearchBox không có nhãn hay placeholder — người dùng không biết ô đó để tìm gì. Sửa: thêm nhãn "Tìm:" trước ô hoặc placeholder "Tìm theo mã/tiêu đề…".

### S2 Bảng tiến độ Kanban (KanbanView.xaml.cs)
- I6. KanbanView.xaml.cs:41–44 — cột Width = 300, Padding = 16, nền CardBg (#1E222D); thẻ việc TaskRow bên trong cũng nền CardBg → thẻ chìm hẳn vào nền cột, chỉ phân biệt bằng viền 1px, nhìn phẳng và thiếu chiều sâu (demo dùng nền cột xám nhạt + thẻ trắng, tách bạch rõ). Sửa: nền cột dùng màu tối hơn 1 bậc (VD AppBg #0F1117) hoặc tăng viền thẻ.
- I7. KanbanView — cột trống: cột 0 việc chỉ hiện tên + "0 việc", không có câu gợi ý thả thẻ (trong khi pipeline S11 đã sửa theo N7: "Kéo thương vụ vào đây."). Sửa: thêm dòng 13px chữ phụ "Kéo thẻ vào đây." dưới dòng đếm khi cột trống.

### S3 Chi tiết việc (TaskDetailView.xaml / .xaml.cs)
- I8. TaskDetailView.xaml.cs:125, 127 — 2 câu cảnh báo ("Chưa có ảnh sau khi xong — chụp ít nhất 1 ảnh rồi gửi nghiệm thu." và "Việc ẩn (thi công thô) chưa có ảnh Trước khi lấp.") dùng Resources["Red"] (#EF4444), FontSize = 14 → 4,22:1, dưới chuẩn. Sửa thành Resources["RedText"] (#F87171). (Cùng họ với B3/I1.)
- I9. TaskDetailView.xaml:24 — Body có MaxWidth="900", căn trái → trên màn hình rộng (≥1600px) phía phải trống một khoảng lớn (~700px), nhìn như màn chưa làm xong (demo dàn nội dung full chiều rộng). Sửa: nâng MaxWidth lên ~1100–1200 hoặc căn giữa nội dung. (Điểm nhận định, không phải lỗi cứng.)
- I10. TaskDetailView.xaml.cs, khối vật tư — nút "Kiểm tra kho" (ActionButton, cao 48px) nằm trong dòng chữ 15px → chiều cao dòng bị đội lên 48px, nút to lấn dòng chữ. Sửa: dùng nút nhỏ hơn cho nút kẹp trong dòng (cao ~32px) hoặc tách nút ra khỏi dòng chữ. (Nhỏ; cùng họ với A5.)

### Không tìm thấy điểm ở các mục phòng đã đọc
- Tiêu đề 22px + mô tả 1 dòng (chuẩn P-1) có đủ ở S1/S2/S3/S4; nút chính các màn đều dùng style PrimaryButton tím cao 48px; StatusChip bo 12px, chữ 13px đậm đúng chuẩn; hộp thoại PhotoKindDialog (360×260, lề 24) đúng chuẩn.
