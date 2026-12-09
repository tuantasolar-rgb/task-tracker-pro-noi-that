# Task: V2-15 T11 — D3: Xem trước báo cáo (hộp xem trước) + S16 sửa lỗi 96-4 (G1–G6, U-S16-1)

- **Task ID:** `2026-12-09-v215-t11-xem-truoc-bao-cao`
- **Trạng thái:** `done`
- **Ngày tạo:** 2026-12-09 — **bắt đầu làm:** 2026-12-09 — **hoàn thành:** 2026-12-09
- **Blocked by:** T2 (token/style v3 + CompactButton/TextButton + J11)
- **Blocks:** (không — chỉ T13 rà soát cuối vòng)
- **Repo:** `~/workspace/task-tracker-pro-noi-that/` (TaskTrackerPro — WPF .NET 8 + SQLite)
- **Spec:** `THIET-KE-UI-V2-15.md` §D3 (xem trước báo cáo), §C S16 (G1–G6, U-S16-1), §A5 (J11), §A9 (emoji), §H-10 (S16 vừa màn 768px + 1 nút chính)

## Request (yêu cầu)

Triển khai D3: hộp xem trước báo cáo tiến độ (khung điện thoại 320px + nội dung đúng như khách nhận + nút theo J11) + sửa S16 theo 96-4 (G1–G6, U-S16-1). Giữ nguyên: luồng soạn báo cáo của V2-14 (ProgressReportDialog, ZaloService.BuildProgressReport), quy tắc "Gửi = Soạn" (không gửi thật), mẫu tin S16.

## Acceptance criteria (tiêu chí nghiệm thu)

- [x] **D3 — Hộp xem trước báo cáo (dialog mới, VD `PreviewReportDialog`):** khung điện thoại **320px** + bong bóng tin nhắn chứa **đúng nội dung báo cáo** (13px) + tên người gửi. Nút theo **J11 — nút chính trước**: **[Sao chép để gửi]** (chính — sao chép vào clipboard) rồi **[Sửa lại]** (quay về soạn, giữ nguyên nội dung). Sau khi sao chép, nút "Đánh dấu đã gửi" mới bật (giữ quy tắc V2-14: "Gửi" = "Soạn").
- [x] **Luồng D3:** sau khi soạn xong trong hộp Soạn Báo Cáo Tiến Độ → hiện hộp xem trước (thay cho lưu thẳng) → [Sao chép để gửi] sao chép + **lưu tin nhắn vào chat dạng Draft** (để "Đánh dấu đã gửi" có đối tượng) → [Sửa lại] quay về hộp soạn với nội dung giữ nguyên.
- [x] **S16 — G2 (1 nút chính):** chỉ 1 nút chính mỗi trạng thái — "Soạn Báo Cáo Tiến Độ" là nút chính; "+ Tạo Nhóm..." → **SecondaryButton**; "Soạn tin" → **SecondaryButton**; "+ Tạo nhóm Zalo" ở trạng thái trống → **PrimaryButton** (lúc đó nó là nút chính duy nhất).
- [x] **S16 — G1:** vùng chat co giãn theo chiều cao (`MinHeight 400`, `Stretch`); MainGrid cuộn khi cửa sổ < ~700px — S16 vừa màn 768px (§H-10).
- [x] **S16 — G3:** nút quét → **ToggleButton 32px** "Bật quét & nhắc" / "Đã bật quét & nhắc" (hiện đúng trạng thái).
- [x] **S16 — G4:** "Sao chép" / "Đánh dấu đã gửi" → **TextButton 32px, 13px**.
- [x] **S16 — G5:** "+ Thêm" thành viên → **CompactButton 32px**.
- [x] **S16 — G6:** bỏ emoji 🔔 khỏi nút "Quét & Nhắc" (§A9: không emoji trong nút).
- [x] **S16 — U-S16-1:** ô tìm trong chat + bộ lọc thành viên (tìm theo tên).
- [x] Trống/lỗi S16 theo §A7 (§C S16: chưa có nhóm → EmptyText + nút "+ Tạo nhóm Zalo" PrimaryButton; lỗi tải chat → "Không tải được tin nhắn." + nút Tải lại).
- [x] Test xUnit mới (đỏ → xanh) cho phần có logic: không có — D3/S16 là UI thuần. Ghi rõ trong ticket: nghiệm thu bằng WpfSmokeTest ở T13 (check xem trước + S16 1 nút chính + vừa 768px).

## Plan (kế hoạch)

1. Đọc ZaloView/ProgressReportDialog (ZaloDialogs.cs)/ZaloService (BuildProgressReport + Draft) hiện có.
2. Viết PreviewReportDialog (khung 320px + bong bóng 13px + nút J11) + gắn vào luồng soạn → xem trước → sao chép (lưu Draft) / sửa lại.
3. S16: G2 (đổi style nút theo trạng thái) + G1 (chat co giãn) + G3/G4/G5/G6 + U-S16-1 (tìm chat + lọc thành viên) + trống/lỗi.
4. Build 0/0 + format đạt (chạy lại sau mỗi lát).

## Checklist

- [x] PreviewReportDialog mới (khung 320px + bong bóng 13px + [Sao chép để gửi][Sửa lại] theo J11)
- [x] Luồng soạn → xem trước → sao chép (lưu Draft) / sửa lại (giữ nội dung)
- [x] ZaloView: G2/G1/G3/G4/G5/G6 + U-S16-1 + trống/lỗi §A7
- [x] Build 0/0 + format đạt (chạy lại sau mỗi lát)

## Notes (ghi chú)

- **Cần Giám đốc chốt (không chặn ticket — ticket làm theo cách hiểu dưới đây, Giám đốc sửa ở bản chẻ nếu muốn khác):**
  1. **§D3 vs J11 — thứ tự nút:** §D3 liệt kê hộp xem trước là [Sửa lại] + [Sao chép để gửi] (chính), nhưng J11 (§A5, quyết SAU khi duyệt spec, áp dụng **mọi** hộp thoại) yêu cầu nút chính trước → **[Sao chép để gửi][Sửa lại]**. Ticket này theo J11. Giám đốc xác nhận ở bản chẻ.
  2. **Luồng D3:** spec nói "sau khi soạn xong, hiện hộp xem trước trước khi sao chép/gửi" — ticket này hiểu là xem trước **thay cho bước lưu thẳng** (soạn → xem trước → sao chép + lưu Draft). Nếu Giám đốc muốn xem trước mở từ tin nhắn đã lưu trong chat (nút "Xem trước" trên bong bóng), nói rõ ở bản chẻ — đổi luồng, không đổi dialog.
- Không làm trong ticket này: gửi Zalo thật (giữ quy tắc V2-14), đổi nội dung mẫu báo cáo, đổi mẫu tin S16 (chỉ giữ emoji trong tên 3 mẫu — §A9).

## Verification (kiểm chứng)

- Build toàn solution (`dotnet build TaskTrackerPro.sln -c Release -p:EnableWindowsTargeting=true`, 09/12): **Build succeeded, 0 Warning / 0 Error**. Lưu ý: giữa buổi build từng FAIL do các ticket song song khác đang sửa dở trên cùng cây (DashboardView/QuotesView/TaskListView/TaskDetailView/ProjectOverviewView + test T7 `QuoteItemRowLayout` chưa tồn tại) — không file nào thuộc T11; tới cuối buổi các file đó đã được sửa xong và build toàn solution xanh. XAML codegen của ZaloView tái sinh đúng (`MainScroll` ScrollViewer, `ChatScanToggle` ToggleButton, `ChatSearchBox`/`MemberSearchBox`, handler đã nối).
- `dotnet format TaskTrackerPro.sln --verify-no-changes --no-restore`: exit 0, nhưng formatter trên VM Linux KHÔNG nạp được project WPF ("Required references did not load for TaskTrackerPro.Wpf") nên thực chất chỉ kiểm được Core + Tests; 3 file T11 đã kiểm tay: không tab, không trailing whitespace, kết thúc bằng newline, đúng style 4-space của file.
- xUnit bằng harness `~/workspace/ttpro-tdd-harness/` trên cây thật: **109 pass, 0 fail** (gồm cả test mới của các ticket song song; T11 không thêm test mới vì D3/S16 là UI thuần — xem dưới). Log: `/tmp/t11-harness-real.log`.
- WPF chỉ build trên Linux, không chạy thật — hộp xem trước, ToggleButton, ô tìm/lọc và vừa màn 768px chưa kiểm bằng mắt: nghiệm thu bằng WpfSmokeTest ở T13 (check xem trước + S16 1 nút chính + vừa 768px).
- Không có test xUnit mới: D3/S16 là UI thuần (dialog + style nút + tìm/lọc hiển thị); logic lưu Draft dùng lại `ZaloService.SaveProgressReport` đã có test (`SaveProgressReport_SavesMessageAndLog`, `SaveProgressReport_EmptyTextThrows` — đều PASS).

## Commits

- (Repo chưa lên git trong vòng này — chỉ trên đĩa, KHÔNG đẩy main.)

## Completion summary (tóm tắt hoàn thành)

- Tạo `PreviewReportDialog` (`ZaloDialogs.cs`): khung giả điện thoại 320px (bo 24px) + tên người gửi + bong bóng tím chứa đúng nội dung báo cáo (13px, giữ định dạng dòng); nút theo J11 — [Sao chép để gửi] chính trước (sao chép vào clipboard, lỗi sao chép báo MessageBox và ở lại hộp), [Sửa lại] phụ sau (IsCancel, focus mặc định); sau sao chép hộp soạn mới lưu Draft qua `SaveProgressReport` (State = Đã soạn → nút "Đánh dấu đã gửi" bật).
- `ProgressReportDialog`: nút chính đổi thành [Xem trước] (J11: chính trước, [Hủy] sau) mở hộp xem trước thay cho lưu thẳng; [Sửa lại] quay về hộp soạn, nội dung giữ nguyên; nội dung trống chặn bằng MessageBox trước khi mở xem trước; toast sau khi xong đổi thành "Đã sao chép báo cáo — dán vào Zalo để gửi, rồi bấm \"Đánh dấu đã gửi\"."
- `ZaloView.xaml` / `.xaml.cs` (S16): G2 — "Soạn Báo Cáo Tiến Độ" giữ PrimaryButton duy nhất, "+ Tạo Nhóm Zalo Dự Án Mới" và "Soạn tin" → SecondaryButton, "+ Tạo nhóm Zalo" lúc trống giữ PrimaryButton; G1 — bỏ `Height=560`, khung chat `MinHeight=400` + `Stretch`, `MainGrid` bọc trong `ScrollViewer` (cuộn ngoài khi cửa sổ < ~700px); G3 — nút quét thành `ToggleButton` 32px "Bật quét & nhắc"/"Đã bật quét & nhắc" theo đúng `IncludeInScan`; G4 — "Sao chép"/"Đánh dấu đã gửi" → TextButton 32px, 13px; G5 — "+ Thêm" → CompactButton 32px; G6 — bỏ emoji 🔔 khỏi "Quét & Nhắc Việc Quá Hạn"; U-S16-1 — ô "Tìm trong đoạn chat…" lọc tin theo nội dung/người gửi + ô "Lọc thành viên theo tên…" lọc theo tên (không khớp → dòng "Không tìm thấy…"); lỗi tải chat → "Không tải được tin nhắn." + lỗi thật + nút "Tải lại" ngay trong khung chat; chữ 12px còn sót trong bong bóng/dòng nhóm S16 nâng lên 13px (sàn §A3).
- Không đổi: không gửi Zalo thật, không đổi nội dung mẫu báo cáo (`BuildProgressReport`), không đổi mẫu tin S16 (emoji trong tên 3 mẫu giữ nguyên theo §A9).
