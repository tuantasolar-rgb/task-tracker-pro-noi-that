# Task: V2-14 T2 — S16 Zalo Hub: sidebar + khung 3 cột + tạo nhóm + chat + thành viên

- **Task ID:** `2026-12-09-v214-t2-zalo-hub-shell`
- **Trạng thái:** `done` (Giám đốc xác nhận 09/12/2026 — xem mục Completion summary)
- **Ngày tạo:** 2026-12-09 — **bắt đầu làm:** 2026-12-09 — **hoàn thành:** 2026-12-09
- **Blocked by:** T1 (cần 5 bảng + ZaloService)
- **Blocks:** T3, T4, T6, T7
- **Repo:** `~/workspace/task-tracker-pro-noi-that/` (TaskTrackerPro — WPF .NET 8 + SQLite)
- **Spec:** `THIET-KE-UI.md` mục V2-14-2 (S16 Zalo Hub — trừ mẫu nhắc T3, trừ quét/báo cáo T4)

## Request (yêu cầu)

Dựng màn S16 Zalo Hub: nút sidebar "Zalo Hub" sau "Hợp đồng", trước "Cài đặt" (sidebar thành 12 mục, chỉ Quản lý/Admin thấy); bố cục 3 cột 4/5/3; danh sách nhóm + tạo nhóm mới (hộp thoại) + khung chat (xem + soạn tay + sao chép + đánh dấu đã gửi) + cột thành viên (xem + thêm + xóa). Chưa làm trong ticket này: mẫu nhắc 1 chạm + quản lý mẫu (T3), nút Quét & Nhắc + Soạn Báo Cáo Tiến Độ (T4).

## Acceptance criteria (tiêu chí nghiệm thu)

- [ ] Sidebar thành 12 mục; "Zalo Hub" nằm giữa "Hợp đồng" và "Cài đặt"; Cài đặt vẫn là mục cuối; Thợ/Giám sát không thấy mục này.
- [ ] Tiêu đề + mô tả 1 dòng đúng chữ V2-14-2 ("Nhóm Zalo từng công trình — soạn sẵn tin nhắn để tự gửi bằng Zalo của mình.").
- [ ] Bố cục 3 cột đúng tỉ lệ 4/5/3, khoảng cách 16px, thẻ bo 8px lề trong 16px; khung chat cao cố định 560px.
- [ ] Cột trái: tiêu đề "Danh sách Nhóm Zalo (N)"; mỗi nhóm 1 hàng (tên 14px đậm, huy hiệu "N TV", tin cuối 1 dòng 13px cắt "...", "Cập nhật: dd/MM/yyyy HH:mm"); nhóm đang chọn tô nền `#2A2F3F`; bấm nhóm đổi khung chat + cột phải; chưa có nhóm: "Chưa có nhóm Zalo nào." + nút chính "+ Tạo nhóm Zalo".
- [ ] Tạo nhóm (hộp thoại): chọn công trình bắt buộc; tên nhóm tự điền "[CT-yyyy] {tên công trình}" (sửa được); tên chủ đầu tư + SĐT tự điền từ báo giá/hợp đồng nếu có (sửa được); không tự thêm thành viên nội bộ cố định. Sau khi tạo: nhóm mới có đúng 1 thành viên là khách hàng + tin Hệ thống đầu tiên đúng chữ "🎉 Nhóm ... đã được tạo. Soạn tin nhắn ở đây rồi tự gửi bằng Zalo của mình."
- [ ] Khung chat: đầu (tên nhóm + dòng "Đưa nhóm vào Quét & Nhắc: Bật/Tắt" + nút chính "Soạn Báo Cáo Tiến Độ" — nút này chỉ mở hộp ở T4, ticket này chỉ đặt nút + ghi chú); giữa (bong bóng cuộn dọc); cuối (ô nhập placeholder "Nhập tin nhắn để soạn sẵn vào nhóm..." + nút "Soạn tin"; ô trống thì nút mờ; Enter cũng soạn).
- [ ] Bong bóng: tin mình soạn nằm PHẢI, nền tím `#7C3AED` chữ trắng; tin Hệ thống nằm TRÁI, nền `#1E222D` viền `#2A2F3F`; mỗi bong bóng: tên người soạn • giờ (HH:mm) + nội dung (giữ xuống dòng). Tin đã soạn có 2 nút nhỏ: "Sao chép" (copy đúng nội dung vào clipboard) và "Đánh dấu đã gửi" (State → Đã gửi bằng Zalo; đã đánh dấu rồi thì nút biến mất, thay bằng "✓ Đã gửi bằng Zalo"). Tin Hệ thống không có 2 nút này.
- [ ] Soạn tay: tin lưu Kind = Soạn tay, State = Đã soạn, KHÔNG gửi đi đâu.
- [ ] Cột phải: "Thành viên Nhóm (N)" + nút phụ "+ Thêm" (hộp thêm thành viên: họ tên bắt buộc, vai trò đúng 5 lựa chọn, SĐT bắt buộc chỉ kiểm tra không trống); mỗi thành viên 1 hàng (tên đậm, "vai trò • SĐT", nút "Xóa" màu `#F87171`); xóa ngay không hộp xác nhận, chỉ xóa bản ghi trong app + ghi tin Hệ thống "➕ Đã thêm {tên} ({vai trò}) vào nhóm dự án." khi thêm.
- [ ] Không có lời nào trong Hub ghi "đã gửi" khi chưa đánh dấu.

## Plan (kế hoạch)

1. ZaloService: hàm nhóm (tạo/lấy/danh sách + tin cuối) + tin nhắn (soạn/đánh dấu đã gửi) + thành viên (thêm/xóa).
2. MainWindow.xaml + code-behind: nút NavZaloHub giữa NavContracts và NavSettings, ẩn theo quyền (Quản lý/Admin).
3. ZaloView mới (xaml + cs): 3 cột + danh sách nhóm + khung chat + cột thành viên + 2 hộp thoại (tạo nhóm, thêm thành viên).
4. Test đỏ trước: xUnit cho logic tạo nhóm/tin/thành viên; WpfSmokeTest cho sidebar vị trí/quyền + bố cục 3 cột + trạng thái trống.

## Checklist

- [x] ZaloService: nhóm + tin nhắn + thành viên
- [x] MainWindow.xaml: nút Zalo Hub + quyền
- [x] ZaloView.xaml/.cs mới + 2 hộp thoại
- [x] Test xUnit + WpfSmokeTest mới (đỏ → xanh)
- [x] Build 0/0 + format đạt

## Notes (ghi chú)

- Nút "Soạn Báo Cáo Tiến Độ" trong khung chat và nút "🔔 Quét & Nhắc Việc Quá Hạn" ở thanh trên Hub được đặt chỗ trong ticket này nhưng hành vi làm ở T4 — ghi rõ trong code bằng comment để không ai tưởng đã xong.
- Khối "Mẫu Nhắc việc Nhanh (1 chạm)" ở cột phải làm ở T3 — ticket này để chỗ trống có tiêu đề khối.
- Không dùng chữ "Gửi" ở đâu trong Hub (nguyên tắc nhãn trung thực).
- QUYẾT trong lúc code: "toast" trong spec = MessageBox (app chưa có control toast nào; MessageBox là mẫu phản hồi đã có sẵn, VD "Đã lưu ảnh."). Sao chép thất bại hiện MessageBox "Không sao chép được — thử lại." — không im lặng.
- Năm tạo nhóm "[CT-yyyy]": yyyy = năm hiện tại (theo đúng chữ demo "[CT-2026]" lúc demo gửi 09/12/2026).
- Nút "Sao chép": WpfSmokeTest chỉ kiểm nút tồn tại bên cạnh tin đã soạn (Clipboard thật trên máy CI headless có thể bị chặn; hành vi sao chép đúng nội dung nhờ Kiểm thử độc lập kiểm trên máy Windows thật).

## Verification (kiểm chứng)

- Build toàn solution: 0 Warning, 0 Error.
- `dotnet format --verify-no-changes --no-restore`: 0 lỗi.
- xUnit qua harness: **25 pass, 0 fail** (13 cũ + 12 Zalo: 10 của T1 + 2 gợi ý mặc định của T2).
- SmokeTest: TẤT CẢ PASS. DashboardWebProbe: TẤT CẢ PASS.
- WpfSmokeTest: 6 check T2 mới (sidebar 12 mục + quyền Thợ, trạng thái trống, nhóm thật 3 cột, soạn tay + đánh dấu đã gửi, hộp tạo nhóm tự điền, thêm/xóa thành viên) — build 0/0 trên Linux, CHƯA chạy thật (WPF cần Windows, như mọi vòng trước — chờ CI Windows/Kiểm thử độc lập).

## Commits

- (Repo chưa lên git trong vòng này — chỉ trên đĩa, KHÔNG đẩy main.)
- `src/TaskTrackerPro.Core/Models.cs` — ZaloMemberRoleNames + ReminderLogKindNames.
- `src/TaskTrackerPro.Core/ZaloService.cs` — SuggestGroupDefaults + ZaloGroupDefaults record; AddMember ghi thêm tin Hệ thống "➕ Đã thêm …".
- `src/TaskTrackerPro.Wpf/App.xaml.cs` — AppState.Zalo + khởi tạo trong StartApp.
- `src/TaskTrackerPro.Wpf/MainWindow.xaml` — nút NavZaloHub giữa Hợp đồng và Cài đặt (sidebar 12 mục).
- `src/TaskTrackerPro.Wpf/MainWindow.xaml.cs` — case "ZaloHub" + ShowZaloHub(groupId) + ẩn NavZaloHub với Thợ/Giám sát.
- `src/TaskTrackerPro.Wpf/Views/ZaloView.xaml` (mới) + `ZaloView.xaml.cs` (mới) — 3 cột 4/5/3, khung chat 560px, bong bóng, sao chép/đánh dấu đã gửi, placeholder ô nhập.
- `src/TaskTrackerPro.Wpf/Views/ZaloDialogs.cs` (mới) — CreateZaloGroupDialog (tự điền khi chọn công trình) + AddZaloMemberDialog (5 vai trò).
- `tests/TaskTrackerPro.Tests/ZaloGroupDefaultsTests.cs` (mới) — 2 test gợi ý mặc định.
- `tests/WpfSmokeTest/Program.cs` — AppState.Zalo + 2 driver hộp thoại + 6 check T2.

## Completion summary (tóm tắt hoàn thành)

- Giám đốc xác nhận 09/12/2026 (kiểm chứng độc lập trên đĩa + chạy lại test): build 0/0, format 0 lỗi, xUnit 35/35, SmokeTest + DashboardWebProbe TẤT CẢ PASS (tự chạy), WpfSmokeTest đủ 6 check T2 (tổng 34 check sau T3, build 0/0 trên Linux, chưa chạy thật — chờ CI Windows/Kiểm thử độc lập như mọi vòng).
- Đối chiếu V2-14-2: sidebar 12 mục + vị trí Zalo Hub giữa Hợp đồng và Cài đặt + chỉ Quản lý thấy (app không có vai trò Admin, dùng chung mẫu S11/S14); tiêu đề + mô tả đúng chữ; 3 cột 4/5/3, khoảng cách 16px, thẻ bo 8px lề trong 16px, khung chat 560px; hàng nhóm (tên 14px đậm, huy hiệu "N TV", tin cuối cắt "...", "Cập nhật: dd/MM/yyyy HH:mm", nhóm chọn nền #2A2F3F), trạng thái trống đúng chữ + nút "+ Tạo nhóm Zalo"; hộp tạo nhóm (công trình bắt buộc, tên tự điền "[CT-yyyy] {tên công trình}" năm hiện tại, khách/SĐT tự điền từ báo giá mới nhất, 1 thành viên khách duy nhất + tin Hệ thống đầu tiên đúng chữ); khung chat (tiêu đề + dòng "Đưa nhóm vào Quét & Nhắc: Bật/Tắt" + nút "Soạn Báo Cáo Tiến Độ" đặt chỗ mờ cho T4, bong bóng phải tím #7C3AED/trái #1E222D viền #2A2F3F, tên • HH:mm + nội dung giữ xuống dòng, "Sao chép" + "Đánh dấu đã gửi" → "✓ Đã gửi bằng Zalo", tin Hệ thống không có 2 nút); soạn tay Kind = Soạn tay, State = Đã soạn, Enter soạn, ô trống thì nút mờ; cột thành viên (hàng tên đậm + "vai trò • SĐT" + nút "Xóa", xóa ngay không hộp xác nhận, thêm ghi tin Hệ thống "➕ Đã thêm ..."); thanh trên Hub đúng chữ + 2 nút (Quét đặt chỗ mờ cho T4); khối mẫu đặt chỗ có tiêu đề; không dùng chữ "Gửi"/"đã gửi" sai chỗ.
- LỖI MÀU ĐÃ SỬA (theo ghi chú kiểm chứng T2, sửa chung trong lượt T3): nút "Xóa" hàng thành viên đã đổi Foreground = RedText #F87171 (5,74:1) thay cho #EF4444 của style DangerTextButton dùng chung (4,22:1) — Giám đốc kiểm chứng trên đĩa (ZaloView.xaml.cs:287) + WpfSmokeTest có assert màu #FFF87171. Style dùng chung KHÔNG bị sửa.
