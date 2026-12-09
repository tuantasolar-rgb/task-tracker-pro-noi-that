# Task: V2-15 việc 108 — Nền hàng nhóm đang chọn theo theme (phát hiện thêm từ việc 104)

- **Task ID:** `2026-12-09-v215-viec-108-nen-hang-dang-chon`
- **Trạng thái:** `done` (hoàn thành 2026-12-09 — xem Verification)
- **Ngày tạo:** 2026-12-09 — **bắt đầu làm:** 2026-12-09 — **hoàn thành:** 2026-12-09
- **Blocked by:** việc 104 (phát hiện thêm ngoài phạm vi — Giám đốc QUYẾT SỬA NGAY)
- **Blocks:** Kiểm thử kiểm lại V2-15 cùng việc 104 trong việc 106 (máy Windows thật); implement V2.1 (việc 103) chỉ bắt đầu sau khi vòng sửa V2-15 xong + Kiểm thử kiểm lại ĐẠT
- **Repo:** `~/workspace/task-tracker-pro-noi-that/` (TaskTrackerPro — WPF .NET 8 + SQLite)
- **Nguồn:** quyết Giám đốc (không bàn lại) + kiểm chứng trên đĩa
- **Phạm vi:** chỉ trên đĩa, KHÔNG đẩy main, KHÔNG sửa spec V2.1, KHÔNG thêm/bớt check WpfSmokeTest, KHÔNG đổi màu chữ

## Request (yêu cầu)

Hàng nhóm đang chọn trong S16 (GroupRow) đặt nền hardcode `#2A2F3F` (tối) ở cả 2 theme — ở theme sáng (mặc định V2-15), chữ badge TextSub `#64748B` trên nền đó chỉ 2,8:1, tên nhóm TextMain còn tệ hơn (~1,35:1); cả hàng đang chọn gần như không đọc được. Cùng lỗi tương phản với F1 nhưng nặng hơn. Sửa: nền hàng đang chọn theo theme — thêm token vào cả 2 file theme, GroupRow dùng token thay hardcode; bổ sung cặp tương phản vào `tools/check_contrast.py` và kiểm ≥ 4,5:1 ở cả 2 theme; không đổi màu chữ.

## Đã sửa (marker "việc 108" trong code)

- [x] **Token `SelectedBg` — theme sáng** (`Themes/LightTheme.xaml:38`): `#F8FAFC` — tông nhạt nhất còn giữ TextSub ≥ 4,5:1 (TextSub 4,55:1; TextMain 17,06:1). Mọi tông đậm hơn đều rớt dưới 4,5:1 (đã tính lại bằng công thức WCAG trước khi chốt): `#F1F5F9` 4,34:1 · `#F5F3FF` 4,34:1 · `#EDE9FE` 4,01:1 · `#EDEFF2` 4,13:1 · `#EEF2FF` 4,26:1 · `#EFF6FF` 4,37:1. Cùng giá trị AppBg sáng nên hài hòa hệ thống (nền app vs nền thẻ đã dùng cặp này sẵn trong app).
- [x] **Token `SelectedBg` — theme tối** (`Themes/DarkTheme.xaml:31`): `#2A2F3F` — giữ đúng màu hardcode cũ (TextMain 12,09:1; TextSub 8,20:1 — đều đạt).
- [x] **GroupRow dùng token** (`ZaloView.xaml.cs:197-201`): `Background = selected ? Resources["SelectedBg"] : Resources["CardBg"]` — hết hardcode `Color.FromRgb(0x2A, 0x2F, 0x3F)` (grep = 0 trong `ZaloView.xaml.cs`; hardcode `0x2A2F3F` còn lại duy nhất ở `DashboardView.xaml.cs:51` là `GridLine` của OxyPlot, không phải nền chữ — ngoài phạm vi, để nguyên).
- [x] **Script tương phản** (`tools/check_contrast.py`): bổ sung 2 cặp `("TextMain", "SelectedBg")` + `("TextSub", "SelectedBg")` — cả 2 cặp ĐẠT ở cả 2 theme (sáng 17,06:1 / 4,55:1; tối 12,09:1 / 8,20:1). Tổng script nay **30/32** (28 cũ + 2 mới); 2 cặp FAIL còn lại đúng 2 cặp đã biết từ trước (RedText/ChipRedBg sáng 4,41:1; TextSub/KanbanColumnBg sáng 4,13:1) — không thêm FAIL mới. Chữ trong hàng không đổi (đã dùng token TextMain/TextSub của theme).

## Verification (số thật đếm/chạy trên đĩa, VM Linux 09/12/2026)

- Build solution: **0 Warning / 0 Error** (`dotnet build TaskTrackerPro.sln -c Release -p:EnableWindowsTargeting=true`).
- Build WpfSmokeTest + DashboardWebProbe riêng: **0 Error** mỗi project.
- `dotnet format --verify-no-changes --no-restore`: **exit 0** (cảnh báo reference Linux thường gặp, không lỗi format).
- xUnit qua harness `~/workspace/ttpro-tdd-harness/`: **156 pass, 0 fail** (grep `[Fact]` trên đĩa = **156**, không đổi so với việc 104 — vòng này không thêm test).
- SmokeTest: **263 PASS, 0 FAIL** (grep `^PASS` = 263).
- DashboardWebProbe: **27 PASS, 0 FAIL** (grep `^PASS` = 27).
- WpfSmokeTest: build 0/0 + `grep -c 'Check("'` = **51** (không thêm/bớt check).
- `tools/check_contrast.py`: **30/32** (2 cặp FAIL đúng 2 cặp đã biết, không đổi; 2 cặp SelectedBg mới đều PASS ở cả 2 theme).
- Tỉ lệ tương phản tính lại độc lập bằng công thức WCAG (tự chạy, khớp script): vấn đề cũ xác nhận đúng số Giám đốc — TextSub trên `#2A2F3F` = 2,80:1, TextMain trên `#2A2F3F` = 1,34:1 ở theme sáng.
- Kiểm bằng mắt qua XAML/code: token `SelectedBg` có ở cả 2 theme, GroupRow đọc token theo đúng mẫu các chỗ khác (`Application.Current.Resources[...]`), không còn hardcode nền hàng. **Giới hạn:** WPF không chạy thật được trên Linux — giao diện chỉ kiểm bằng mắt qua code, Kiểm thử kiểm lại trên máy Windows thật cùng việc 104 (việc 106).
- Marker "việc 108": **4 vị trí** (2 file theme + GroupRow + script — grep `việc 108` = 4).

## Notes

- Không chạm việc 92 (fix10/CI lần 11) và việc 103 (chẻ tickets V2.1) đang chạy song song; không đẩy main; không sửa spec V2.1.
- Token sáng `#F8FAFC` đạt 4,55:1 — biên mỏng (0,05 trên ngưỡng) nhưng là hệ quả bắt buộc của toán học: TextSub `#64748B` trên trắng chỉ 4,76:1 nên mọi tông đậm hơn trắng đều rớt nhanh dưới 4,5:1; không có tông đậm hơn nào đạt. Script kiểm lại sau mỗi lần đổi token nên không tái diễn âm thầm.
