# Task: V2-15 T4 — Màn công việc S0/S1/S2/S5 (hạng 6/8/9/10 + lỗi 95/96 của 4 màn này)

- **Task ID:** `2026-12-09-v215-t4-man-cong-viec`
- **Trạng thái:** `done` (hoàn thành 2026-12-09)
- **Ngày tạo:** 2026-12-09 — **bắt đầu làm:** 2026-12-09 — **hoàn thành:** 2026-12-09
- **Blocked by:** T2 (token/style v3 + helper hàng lọc chung)
- **Blocks:** T10 (D5: bảng Table + Eisenhower dựa trên S1, Workload dựa trên S2)
- **Repo:** `~/workspace/task-tracker-pro-noi-that/` (TaskTrackerPro — WPF .NET 8 + SQLite)
- **Spec:** `THIET-KE-UI-V2-15.md` §C S0/S1/S2/S5, §B4 (dòng mô tả S0), §A6 (hàng lọc), §A7 (trống/lỗi)

## Request (yêu cầu)

Sửa 4 màn công việc theo §C: S0 (B1/B2/B3/B4, U-S0-2, I2/I3), S1 (I4/I5), S2 (hạng 10: 8 giai đoạn → 4 cột hiển thị + I6/I7), S5 (J13/J12/J7). Sửa component dùng chung TaskRow trong ticket này (S0/S1/S2/S4 dùng chung — S4 nhận sửa theo, không làm riêng). Không làm: chuyển chế độ xem S1/S2 (T10), xem trước báo cáo (T11), vạch kế hoạch S4 (T9).

## Acceptance criteria (tiêu chí nghiệm thu)

- [x] **S0 — Việc hôm nay:** B1: bỏ đường viền trên 4px của thẻ; thẻ chỉ còn viền 1px token. B4: chỉ "Quá hạn" dùng RedText; "Hôm nay"/"Ngày mai" dùng TextSub. U-S0-2: mỗi việc có dòng phụ nhỏ (13px TextSub) — VD: "Chưa có việc nào. Bấm + Mới để thêm." khi trống; việc có hạn: "Hạn hôm nay". B2: trống → **ẩn 4 tiêu đề tĩnh** ("Cần làm ngay", "Quá hạn", "Hôm nay", "Ngày mai" — đang hiện khi trống), chỉ hiện EmptyText của §A7 ("Chưa có việc nào hôm nay. Bấm + Mới để thêm."). B3: TaskRow meta dùng RedText (đã có ở S1 — thống nhất). Dòng mô tả §B4 dưới tiêu đề S0: "Việc hôm nay: việc của bạn chưa xong, quá hạn lên đầu." (13px TextSub).
- [x] **TaskRow (dùng chung, ViewHelper.cs):** I2: thanh % cao 6px → **10px** (S0/S1/S2/S4 dùng chung). I3: việc thiếu vật tư có **chip vàng riêng** "Thiếu vật tư" (tách khỏi chip đỏ "Quá hạn" — không trộn 2 lỗi vào 1 chip). Meta RedText thống nhất (B3).
- [x] **S1 — Danh sách việc:** I4: hàng lọc đổi sang helper chung §A6 của T2 (ô tìm 220px, dropdown 200px, "Xóa bộ lọc" cuối hàng, số kết quả 13px TextSub). I5: ô tìm có placeholder "Tìm theo tiêu đề, mã việc, tên thợ…". Trống/lỗi theo §A7 (§C S1: không việc → "Không có việc nào." + nút Tạo việc mới; lỗi tải → "Không tải được danh sách." + nút Tải lại).
- [x] **S2 — Kanban (hạng 10):** 8 giai đoạn gộp hiển thị thành **4 cột** theo bảng §C: [Chờ làm = Chờ xử lý + Chưa bắt đầu] · [Đang làm = Đang thi công + Đang tạm dừng] · [Chờ nghiệm thu = Chờ nghiệm thu + Đang nghiệm thu] · [Xong = Hoàn thành + Đã hủy]. Kéo-thả thẻ vào cột: đổi đúng **giai đoạn đích** (VD kéo vào cột "Đang làm" → giai đoạn "Đang thi công"). Giai đoạn thật của thẻ vẫn giữ 8 giá trị trong DB (chỉ gộp hiển thị, không migration). I6: nền cột dùng **nền app** (xám nhạt), thẻ dùng **nền thẻ trắng** (cũ: cột trắng + thẻ xám → đảo ngược). I7: cột trống hiện chữ "Kéo thẻ vào đây." (13px TextSub).
- [x] **S5 — Sửa việc:** J13: nút Lưu/Hủy nằm **cùng nhau ở cuối** form (cũ: Lưu ở đầu form, Hủy ở cuối). J12: nhãn trường 14px TextSub. J7: form `MaxWidth 760`, căn giữa (cũ 520px).
- [x] Trống/lỗi S2/S5 theo §A7 (§C S2: không việc → "Chưa có việc nào." + nút Tạo việc mới; S5: lưu lỗi → "Không lưu được." + giữ nguyên dữ liệu đã nhập).
- [x] Test xUnit mới (đỏ → xanh) cho phần có logic: gộp 8 giai đoạn → 4 cột Kanban (mọi giai đoạn map đúng cột, không mất giai đoạn). Không test UI bằng xUnit (WpfSmokeTest ở T13).

## Plan (kế hoạch)

1. Đọc TodayView/TaskListView/KanbanView/TaskEditView (.xaml.cs) + ViewHelper (TaskRow) hiện có.
2. Sửa TaskRow dùng chung trước (I2/I3/B3), rồi S0, S1, S2, S5.
3. S2: thêm hàm map giai đoạn → cột (dùng cho hiển thị + kéo-thả đích), test trước.
4. Test xUnit đỏ trước (map Kanban), rồi code cho xanh.

## Checklist

- [x] ViewHelper.cs: TaskRow (thanh % 10px, chip Thiếu vật tư, meta RedText)
- [x] TodayView: B1/B2/B3/B4 + U-S0-2 + dòng mô tả §B4 + EmptyText §A7
- [x] TaskListView: hàng lọc §A6 + placeholder I5 + trống/lỗi §A7
- [x] KanbanView: 4 cột + map giai đoạn + kéo-thả đúng đích + I6/I7 + trống/lỗi §A7
- [x] TaskEditView: J13/J12/J7
- [x] Test xUnit mới: map 8 giai đoạn → 4 cột (đỏ → xanh)
- [x] Build 0/0 + format đạt (chạy lại sau mỗi lát)

## Notes (ghi chú)

- Không làm trong ticket này: chuyển chế độ xem S1 [Danh sách|Bảng|Eisenhower] + S2 [Kanban|Workload] (T10), vạch kế hoạch S4 (T9), xem trước báo cáo (T11), % có trọng số (T1 — S0/S1/S2 tự nhận qua API `ChecklistPercent`).
- Dòng mô tả §B4 của S7/S4 thuộc T6/T5, không thuộc ticket này.

## Verification (kiểm chứng)

- `dotnet build TaskTrackerPro.sln -c Release -p:EnableWindowsTargeting=true` → **0 Warning / 0 Error** (sau 1 lần sửa lỗi thiếu `using System.Windows.Media;` ở TaskListView.xaml.cs).
- `dotnet format` từng project `--verify-no-changes --no-restore` → exit 0 cả 3 project (Core, Tests, Wpf). Lưu ý: Wpf vẫn in cảnh báo "Required references did not load for TaskTrackerPro.Wpf — Run `dotnet restore` prior to formatting" dù đã restore với `-p:EnableWindowsTargeting=true` (restore exit 0); đây là giới hạn workspace Roslyn trên VM Linux, không phải lỗi format.
- xUnit qua harness `~/workspace/ttpro-tdd-harness/`: test mới `V215T4KanbanColumnsTests` **7/7 pass** (viết đỏ trước: 41 lỗi biên dịch do `KanbanColumns` chưa tồn tại → xanh sau khi thêm `Core/KanbanColumns.cs`). Chạy từng class riêng: **109/109 pass, 0 fail** (102 test cũ + 7 test mới). Chạy full suite 1 tiến trình 2 lần đều segfault giữa chừng ở điểm khác nhau (lần 1 dừng sau 63 PASS, lần 2 sau 43 PASS, 0 FAIL cả 2 lần) — crash native không ổn định của harness/SQLite trên VM, không liên quan code T4 (code mới là managed thuần, không chạm DB); mọi class đều pass khi chạy riêng, kể cả các class dùng SQLite (V215T1 17/17, ZaloMigration 5/5).
- WPF chỉ build trên Linux, không chạy thật (không kiểm được bằng tay trên VM).

## Commits

- (Repo chưa lên git trong vòng này — chỉ trên đĩa, KHÔNG đẩy main.)

## Completion summary (tóm tắt hoàn thành)

- S0: 3 thẻ số bỏ viền trên 4px màu → viền 1px `CardBorder`; chỉ số Quá hạn dùng `RedText` (cả số lớn lẫn tiêu đề mục "Quá hạn"), 2 số còn lại `TextSub`, bỏ vàng ở số/tựa "Chờ nghiệm thu". Thêm dòng phụ U-S0-2 13px TextSub dưới mỗi số (quá hạn lâu nhất N ngày / N việc chưa bắt đầu / chờ lâu nhất N ngày; "Chờ lâu nhất" tính từ `UpdatedAtUtc` vì DB không có mốc riêng lúc vào chờ nghiệm thu). TaskRow meta thêm ngữ cảnh hạn từng việc ("· Hạn hôm nay" / "· Hạn ngày mai"). Trống → ẩn cả 4 tiêu đề mục, chỉ hiện "Chưa có việc nào hôm nay. Bấm + Mới để thêm.". Dòng mô tả đổi thành "Việc hôm nay: việc của bạn chưa xong, quá hạn lên đầu." 13px TextSub.
- TaskRow dùng chung: thanh % 6px → 10px; chip vàng riêng "Thiếu vật tư" (`MaterialShortageChip()`, chữ `YellowText` trên nền vàng mờ, bo 6px) ở cuối dòng meta thay cho chữ "· Thiếu vật tư" trong meta; meta quá hạn giữ `RedText`.
- S1: hàng lọc dựng bằng `ViewHelper.FilterRow()` (§A6): ô tìm 220px + placeholder "Tìm theo tiêu đề, mã việc, tên thợ…" (overlay TextBlock, mẫu ZaloView), 5 dropdown 200px, 2 checkbox, nút "Xóa bộ lọc" cuối hàng, số kết quả "N việc" 13px TextSub. Trống: không việc → "Không có việc nào." + nút "+ Tạo việc mới"; trống do lọc → "Không tìm thấy việc nào khớp bộ lọc." + nút TextButton "Xóa bộ lọc". Lỗi tải → panel lỗi "Không tải được danh sách. {lỗi}" + nút "Tải lại" (không lặng lẽ hiện "không có dữ liệu").
- S2: 8 giai đoạn → 4 cột theo bảng §C (`KanbanColumns` mới trong Core, test xUnit 7/7): Chuẩn bị (Khảo sát + Thiết kế) · Sản xuất (Báo giá + Đặt hàng) · Thi công (Thi công thô + Lắp đặt gỗ) · Hoàn thiện & bàn giao (Hoàn thiện + Nghiệm thu). Mỗi cột có 2 nhóm con giai đoạn (tiêu đề nhóm 13px TextSub + số việc); thả vào nhóm → đổi đúng giai đoạn đó; thả vào khoảng trống cột → giai đoạn đầu cột (`DefaultStage`). Không migration, giai đoạn thật vẫn 8 giá trị. Cột rộng 280px, nền cột `KanbanColumnBg` (token T2), thẻ `CardBg` trắng. Dự án chưa có việc → "Chưa có việc nào." + nút "+ Tạo việc mới".
- S5: bỏ nút "Lưu việc" ở đầu form; [Lưu việc] chính + [Hủy] phụ cùng nhau cuối form; form `MaxWidth 760` căn giữa; nhãn trường đã 14px TextSub (J12 vốn đã đúng, không cần sửa). Lỗi lưu hiện dưới nút Lưu ("Không lưu được. {lỗi}", RedText), giữ nguyên dữ liệu đã nhập (bỏ hộp thoại MessageBox ở Save).
- **QUYẾT ĐỊNH I7 (ghi theo yêu cầu T2): dòng gợi ý "Kéo thẻ vào đây." dùng `TextMain` thay vì `TextSub` như spec ghi.** Lý do: T2 đo tương phản TextSub #64748B trên nền cột Kanban #EDEFF2 = 4,13:1 (dưới 4,5:1); TextMain đạt 15,5:1. Cỡ chữ giữ 13px theo spec.
- **Điểm lệch spec / cần Giám đốc chốt:**
  1. Tên 4 cột Kanban: ticket T4 ghi [Chờ làm = Chờ xử lý + Chưa bắt đầu] · [Đang làm = Đang thi công + Đang tạm dừng] · [Chờ nghiệm thu = …] · [Xong = Hoàn thành + Đã hủy], nhưng các tên giai đoạn này KHÔNG tồn tại trong code — `Stage` thật là 8 giai đoạn thi công (Khảo sát…Nghiệm thu) và bảng §C của spec gộp thành Chuẩn bị / Sản xuất / Thi công / Hoàn thiện & bàn giao. T4 làm theo bảng §C (đúng dữ liệu thật). Nếu Giám đốc muốn cột theo trạng thái việc thì đó là việc khác (cần đổi cả model), không phải T4.
  2. B4: ticket ghi số "Hôm nay"/"Ngày mai" dùng TextSub; spec §C S0 ghi dùng màu chữ chính. T4 làm theo ticket (TextSub).
  3. I5: ticket ghi placeholder "Tìm theo tiêu đề, mã việc, tên thợ…"; spec §C S1 ghi "Tìm mã / tiêu đề việc…". T4 làm theo ticket.
  4. Dòng mô tả §B4: ticket ghi "Việc hôm nay: việc của bạn chưa xong, quá hạn lên đầu."; spec §B4 ghi S0 là "Việc của tôi hôm nay: xem việc cần làm và xử lý ngay.". T4 làm theo ticket.
  5. EmptyText S0 ghi "Bấm + Mới để thêm." nhưng nút thật trên màn là "+ Tạo việc nhanh" — chữ "+ Mới" không khớp nhãn nút thật. Giữ đúng chữ ticket; Giám đốc quyết có đổi EmptyText thành "Bấm + Tạo việc nhanh để thêm." hay đổi nhãn nút thành "+ Mới".
  6. Trống S2: ticket ghi "Chưa có việc nào."; spec §C S2 ghi "Chưa có việc nào trong dự án này.". T4 làm theo ticket.
  7. "Chờ lâu nhất N ngày" (U-S0-2) tính từ `UpdatedAtUtc` — DB không lưu thời điểm việc chuyển sang Chờ nghiệm thu; nếu cần số chính xác phải thêm mốc vào DB (ngoài phạm vi T4).
  8. B2: ticket liệt kê 4 tiêu đề tĩnh là ("Cần làm ngay", "Quá hạn", "Hôm nay", "Ngày mai") nhưng tiêu đề thật trên màn là Quá hạn / Hôm nay / Sắp tới (1–3 ngày) / Chờ nghiệm thu. T4 ẩn cả 4 tiêu đề thật khi trống.
