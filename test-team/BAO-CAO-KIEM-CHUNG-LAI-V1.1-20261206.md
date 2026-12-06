# BÁO CÁO KIỂM CHỨNG LẠI — Dữ liệu mẫu V1.1 (đường hiển thị)

> **Kết luận: CHƯA ĐẠT — đường dữ liệu ĐẠT, đường hiển thị của bản 1.1.0 đã phát hành có 2 lỗi.**
> **Ngày kiểm chứng:** 06/12/2026 (sáng, giờ VN). **Người kiểm chứng:** Phòng Kiểm thử độc lập.
> **Lý do kiểm chứng lại:** Chủ tịch nói bản 1.1.0 "nhìn không khác gì 1.0.0" (lệnh: giao việc tiếp theo ngay, không chờ kết quả test máy thật).
> **Bản được kiểm chứng:** code V1.1 tại commit `07118159` (bản đã đóng gói thành 1.1.0) + code trên đĩa hiện tại (đã đối chiếu từng file với commit đó — xem §4).
> **Không sửa code.** Chỉ kiểm thử độc lập và báo cáo.
>
> **Bổ sung sau khi Đội Code bàn giao sửa (10:52 cùng ngày):** 2 bản sửa cho 1.1.1 đã được kiểm chứng nhanh độc lập — **ĐẠT** (xem §8). Phòng này tìm ra 2 lỗi F-D1/F-D2 độc lập, trước khi đọc kết quả kiểm tra của Đội Code — kết luận hai bên khớp nhau hoàn toàn.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| SmokeTest chạy lại | **87/87 PASS** (log `evidence/smoketest-87-20261206.log`) |
| Probe v4 đường hiển thị (24 check) | **24 PASS, 0 FAIL** (log `evidence/probe-v4-20261206.log`) — mọi điều kiện dữ liệu mà UI đọc để hiển thị đều đúng |
| Tạo đợt mẫu → đủ 2 dự án / 12 việc + [MẪU] + chip + banner | **PASS** — trong cùng phiên làm việc, sau khi Quản lý bấm "Tạo dữ liệu mẫu" trong S6 |
| R1 (không tự seed) | **PASS — đã xác nhận** — DB mới hoàn toàn trống, mẫu chỉ xuất hiện sau khi Quản lý tạo đợt |
| F-D1: banner mất sau khi mở lại app (bản 1.1.0) | **FAIL** — constructor `MainWindow` của bản phát hành không gọi `RefreshSampleBanner()`; banner chỉ hiện lại khi có tác vụ gọi `RefreshAll()` |
| F-D2: app có thể khởi động bằng người dùng không phải Admin → nhóm S6 biến mất (bản 1.1.0) | **FAIL** — bản phát hành dùng `users.First()` (sắp theo Tên); người dùng tên xếp trước "Quản lý" (vd. "An") sẽ thành người khởi động, nhóm "Dữ liệu mẫu" biến mất, không còn đường nào tạo đợt mẫu |
| Điều kiện đúng thiết kế khiến mẫu không hiện | Chưa tạo đợt (R1); bộ lọc S1 chọn "Ẩn dữ liệu mẫu" — cả hai đều là hành vi đúng thiết kế, không phải lỗi |
| **Kết luận** | **CHƯA ĐẠT (bản 1.1.0).** 2 lỗi hiển thị nằm trong bản 1.1.0 đã phát hành. Cả 2 đã có bản sửa sẵn trên đĩa của Đội Code (chưa commit, chưa vào bản phát hành) — **đã kiểm chứng nhanh độc lập, ĐẠT (§8)** → đủ điều kiện đóng gói 1.1.1. Đường dữ liệu mẫu vẫn ĐẠT như kết luận ngày 04/12. |

## 2. Vì sao Chủ tịch thấy 1.1.0 "nhìn không khác gì 1.0.0" — giải thích có bằng chứng

**Nguyên nhân chính (đúng thiết kế, không phải lỗi): R1 — mẫu không tự seed.**

- Probe v4 (A1–A5): DB mới mở app lần đầu chỉ có đúng 1 người dùng "Quản lý", **0 dự án, 0 việc, 0 vật tư, 0 ảnh, 0 nghiệm thu, 0 đợt mẫu**. `GetActiveBatch()` = null → banner ẩn. Đây là thiết kế R1 đã chốt: mẫu chỉ xuất hiện sau khi Quản lý mở S6 → nhóm "Dữ liệu mẫu" → bấm "Tạo dữ liệu mẫu".
- Hệ quả: nếu Chủ tịch chỉ mở app và xem các màn S0–S5 mà **không tạo đợt mẫu**, bản 1.1.0 **giống hệt 1.0.0 theo đúng thiết kế** — điểm khác duy nhất là nhóm "Dữ liệu mẫu" trong S6 (dạng expander đang thu gọn, chỉ Admin thấy). Không có đợt mẫu thì không có banner, không có việc mẫu, không có chip.
- Checklist đã gửi Chủ tịch có dặn "vào S6 tạo/xóa 1 đợt mẫu", nhưng nếu anh chưa làm bước đó (hoặc mở S6 bằng tài khoản không phải Admin — xem F-D2) thì sẽ không thấy gì mới. Đây là khoảng trống hướng dẫn/trải nghiệm, không phải lỗi code: tính năng V1.1 gần như vô hình cho tới khi người dùng biết đường vào S6.

**Hai lỗi hiển thị trong bản phát hành làm tình hình tệ hơn (xem §3).** Nếu Chủ tịch đã tạo đợt mẫu trong phiên trước rồi mở lại app, F-D1 khiến banner biến mất; nếu máy anh có người dùng tên xếp trước "Quản lý", F-D2 khiến cả nhóm S6 biến mất.

## 3. Hai lỗi hiển thị trong bản 1.1.0 đã phát hành (đã kiểm chứng bằng code + probe)

### F-D1 — Banner dữ liệu mẫu không hiện khi mở lại app (đã có đợt mẫu đang bật)

- **Bằng chứng code (bản phát hành, commit `07118159`):** constructor `MainWindow()` (`MainWindow.xaml.cs`, bản 07118159) chỉ gọi `Show("Today")` + `RefreshSaveStatus()`, **không gọi `RefreshSampleBanner()`**. `RefreshSampleBanner()` chỉ được gọi trong `RefreshAll()` — tức chỉ chạy khi đổi người dùng, tạo/xóa đợt mẫu, hoặc các tác vụ khác gọi `RefreshAll()`. `Show()` (chuyển màn) cũng không gọi nó.
- **Bằng chứng dữ liệu (probe v4, C1–C2):** mở lại DB khi đợt mẫu đang bật, `GetActiveBatch()` vẫn trả về đúng đợt `MAU-20261206-01` — điều kiện dữ liệu cho banner vẫn đúng, nhưng UI của bản phát hành không đọc lại điều kiện đó lúc khởi động. Banner trong XAML (`MainWindow.xaml:30`) khởi đầu ở `Visibility="Collapsed"`.
- **Hệ quả:** tạo đợt mẫu xong → banner hiện (đúng, vì `CreateSample_Click` gọi `RefreshAll()`). Tắt app, mở lại → banner biến mất, dù đợt mẫu vẫn đang bật và các việc mẫu vẫn hiện `[MẪU]` + chip. Người dùng mất dấu hiệu rõ nhất cho biết "đang xem dữ liệu mẫu".
- **Đã có bản sửa trên đĩa (chưa vào bản phát hành):** `MainWindow.xaml.cs` trên đĩa đã thêm `RefreshSampleBanner()` cuối constructor, kèm ghi chú: *"banner đợt mẫu đang bật phải hiện ngay khi mở app (trước đây chỉ refresh khi đổi người dùng — mở lại app sau khi đã tạo đợt thì mất banner)"*. Đội Code đã tự phát hiện và sửa, nhưng chưa commit, chưa build lại — bản 1.1.0 Chủ tịch đang cầm vẫn còn lỗi này.

### F-D2 — App có thể khởi động bằng tài khoản không phải Admin → nhóm "Dữ liệu mẫu" biến mất khỏi S6

- **Bằng chứng code (bản phát hành, commit `07118159`):** `App.xaml.cs:106` dùng `users.First()` để chọn người dùng khởi động; `ListUsers()` sắp theo `ORDER BY Name`. Người dùng có tên xếp trước "Quản lý" theo thứ tự tên (vd. "An", "Bình", "Giám sát") sẽ thành người dùng khởi động. Nhóm S6 chỉ hiện khi `CurrentUser.Role == Role.QuanLy` (`SettingsView.xaml.cs:97-98`) — nếu người khởi động là Thợ/Giám sát thì **nhóm "Dữ liệu mẫu" không được tạo ra, không có nút tạo, không có đường nào vào tính năng V1.1 từ UI**.
- **Bằng chứng probe (v4, D1–D3):** thêm người dùng "An" (Thợ) → `ListUsers().First()` = "An" (Thợ), không phải "Quản lý"; điều kiện nhóm S6 sai → nhóm biến mất; Thợ tạo đợt mẫu bị chặn đúng thiết kế ("Chỉ Quản lý mới được tạo dữ liệu mẫu") — nên trong trạng thái này **không ai tạo được đợt mẫu từ UI** (chỉ đổi người dùng ở thanh trên sang "Quản lý" mới mở lại được nhóm).
- **Phạm vi:** trên DB mới tinh chỉ có "Quản lý" nên lỗi này không cắn. Nó chỉ cắn khi máy đã có thêm người dùng tên xếp trước "Quản lý" — hoàn toàn có thể xảy ra trên máy Chủ tịch nếu anh đã thêm người dùng khi test. Không xác nhận được trạng thái DB trên máy anh từ VM này.
- **Đã có bản sửa trên đĩa (chưa vào bản phát hành):** `TaskService.PickDefaultUser()` mới + `App.xaml.cs` đã đổi sang `TaskService.PickDefaultUser(users)` — ưu tiên tài khoản Quản lý khi có, kèm ghi chú mô tả đúng lỗi này (*"ListUsers xếp theo Tên nên First() có thể là thợ (vd. 'An' xếp trước 'Quản lý') — khi đó nhóm Dữ liệu mẫu (V1.1, chỉ Admin thấy) biến mất và không có đường nào tạo đợt mẫu"*).

## 4. Đối chiếu code trên đĩa với commit đã phát hành (để biết probe test đúng bản nào)

Probe v4 + SmokeTest chạy trên code tại `~/workspace/task-tracker-pro-noi-that/code/` (đĩa hiện tại). Đã đối chiếu từng file liên quan với commit `07118159` qua GitHub:

| File | Đĩa so với 07118159 | Ý nghĩa |
|---|---|---|
| `SampleDataService.cs`, `AppDb.cs` | **Giống hệt** | Kết quả probe về tạo/xóa/seed/migrate áp dụng đúng cho bản 1.1.0 |
| `SettingsView.xaml.cs`, `ViewHelper.cs`, `TaskListView.xaml.cs`, `KanbanView.xaml.cs`, `TodayView.xaml.cs`, `ProjectOverviewView.xaml.cs`, `TaskDetailView.xaml.cs`, `MainWindow.xaml` | **Giống hệt** | Mọi đường hiển thị (nhóm S6, chip, bộ lọc, banner XAML) áp dụng đúng cho bản 1.1.0 |
| `TaskService.cs`, `App.xaml.cs`, `MainWindow.xaml.cs` | **Khác — chỉ 3 chỗ, đúng 2 bản sửa F-D1/F-D2** | Đĩa đã có sửa (chưa commit); bản 1.1.0 vẫn là code cũ có lỗi |

Nói cách khác: **mọi kết quả PASS của probe v4 đều áp dụng cho bản 1.1.0 đã phát hành**, trừ 2 điểm F-D1/F-D2 — ở đó đĩa đã sửa, bản phát hành chưa. Không có commit mới nào trên main từ 04/12 (`838dc29f` vẫn là HEAD) — 2 bản sửa đang nằm trên đĩa, chưa đẩy lên GitHub.

## 5. Chi tiết kiểm chứng đường hiển thị (probe v4 — 24 PASS / 0 FAIL)

Điều kiện dữ liệu mà UI đọc để hiển thị — đã đo bằng probe độc lập, không tin lời đội:

- **Khởi động lần đầu (R1):** DB mới có đúng 1 người dùng "Quản lý" (QuanLy); 0 dự án/việc; `GetActiveBatch()` = null → banner ẩn; điều kiện nhóm S6 đúng (Role QuanLy) → nhóm hiện cho người mặc định.
- **Sau khi tạo đợt mẫu:** mã `MAU-20261206-01`, RootCount 18; `GetActiveBatch()` != null → banner hiện với chữ "Đang hiển thị dữ liệu mẫu — đợt MAU-20261206-01 (18 bản ghi) — [Xóa dữ liệu mẫu]"; `ListProjects()` (không lọc) thấy đủ 2 dự án mẫu, cả 2 `IsSample` + tên bắt đầu `[MẪU]` → chip dự án hiện; `ListTasks` với `TaskFilter` mặc định (`Sample = All`) trả đủ 12 việc mẫu → Kanban/S4 thấy đủ mẫu; bộ lọc S1 mặc định "Hiện cả thật và mẫu" → 12/12; cả 12 việc `IsSample` + tiêu đề `[MẪU]` → `ViewHelper.TaskRow` gắn chip MẪU (dùng chung cho S0/S1/S2/S4); `TodayFor` có việc mẫu (quá hạn 2 · hôm nay 1 · sắp tới 5); chi tiết việc mẫu có `IsSample` → chip ở đầu màn S3 hiện.
- **Sau "khởi động lại" (mở lại DB):** đợt mẫu vẫn đang bật trong DB (C1) — dữ liệu bền, không mất.
- **Xóa đợt:** xóa 67 dòng, không còn đợt bật, danh sách rỗng lại như lúc mới cài.

**Chưa test được trên VM (như mọi vòng trước):** render thật của WPF trên màn hình Windows (banner/chip/nhóm S6 nhìn bằng mắt), thao tác bấm nút tạo/xóa trên UI thật. Phần này chỉ máy Windows thật trả lời được.

## 6. Đề nghị

1. **Đóng gói 1.1.1 với 2 bản sửa đã kiểm chứng ĐẠT (§8)** — Giám đốc đã quyết đóng gói lại thành 1.1.1 (không build lại 1.1.0 vì đã phát hành); bản 1.1.0 bị thay thế, Chủ tịch không cần test nữa. Sau khi đóng gói, kiểm chứng độc lập bộ cài 1.1.1 như quy trình v1.0.0/v1.1.0 (file/hash/manifest + 6 mục chạy thật qua CI verify) rồi mới trình Chủ tịch test máy thật.
2. **Nhắn Chủ tịch cách thấy dữ liệu mẫu ngay trên bản 1.1.0 hiện tại** (không cần chờ bản vá): mở app → màn Cài đặt (S6) → mở nhóm "Dữ liệu mẫu" (đang thu gọn, chỉ thấy khi đang dùng tài khoản "Quản lý" — kiểm tra tên ở thanh trên) → bấm "Tạo dữ liệu mẫu". Sau đó các màn S0/S1/S2/S4 hiện việc mẫu kèm `[MẪU]` + chip vàng, banner vàng hiện trên đầu mọi màn. Nếu mở S6 mà không thấy nhóm "Dữ liệu mẫu" thì đổi người dùng ở thanh trên sang "Quản lý" rồi mở lại S6.
3. **Ghi nhận cho V1.2 (không tính lỗi lần này):** tính năng mẫu gần như vô hình cho tới khi người dùng biết đường vào S6 — cân nhắc để nhóm "Dữ liệu mẫu" mở sẵn (expanded) khi chưa có đợt, hoặc thêm 1 dòng gợi ý trên màn S0 khi DB trống ("Chưa có việc nào — Quản lý có thể tạo dữ liệu mẫu trong Cài đặt").

## 7. Bằng chứng kèm theo

- `test-team/evidence/Probe-Independent-v4.cs` + `test-team/evidence/probe-v4-20261206.log` — probe hiển thị mẫu: 24 PASS / 0 FAIL.
- `test-team/evidence/smoketest-87-20261206.log` — SmokeTest chạy lại lần đầu: 87/87 PASS (trước khi Đội Code thêm 2 test mới).
- `test-team/evidence/Probe-Independent-v4b.cs` + `test-team/evidence/probe-v4b-20261206.log` — probe kiểm chứng nhanh 2 bản sửa 1.1.1: 7 PASS / 0 FAIL.
- `test-team/evidence/smoketest-89-20261206.log` — SmokeTest chạy lại sau khi thêm 2 test mới: **89/89 PASS**.
- Đối chiếu commit `07118159` qua GitHub (13 file): 10 file giống hệt, 3 file khác đúng 2 bản sửa F-D1/F-D2 (chưa commit).

## 8. Kiểm chứng nhanh 2 bản sửa cho 1.1.1 — ĐẠT (bổ sung sau bàn giao sửa của Đội Code, 10:52)

Đội Code bàn giao sửa lúc 10:52 (SmokeTest 89/89) — phòng này kiểm chứng lại độc lập, **không tin lời đội**:

| Bản sửa | Cách kiểm chứng độc lập | Kết quả |
|---|---|---|
| F-D2: `TaskService.PickDefaultUser()` + `App.xaml.cs` dùng nó thay `users.First()` | Probe v4b độc lập (7 check, khác hẳn 2 test của SmokeTest): [Quản lý, An] → Quản lý; [An, Quản lý, Giám sát Hà] → Quản lý; [An, Thợ Bình] không có Quản lý → An (fallback như trước); [Giám sát Hà] → Giám sát Hà; [Quản lý] → Quản lý; đối chiếu đường cũ `First()` trên [An, Quản lý] = An (đúng lỗi 1.1.0); người khởi động sau sửa là Quản lý → điều kiện nhóm S6 đúng. SmokeTest chạy lại độc lập trên đĩa: **89/89 PASS** (2 test mới của đội đều PASS). | **ĐẠT** |
| F-D1: constructor `MainWindow` gọi `RefreshSampleBanner()` | Đọc code trực tiếp: `MainWindow.xaml.cs` trên đĩa đã thêm `RefreshSampleBanner()` cuối constructor (kèm ghi chú đúng lỗi); `App.xaml` xác nhận `StartupUri="MainWindow.xaml"` nên constructor chạy khi mở app; bản thân `RefreshSampleBanner()` đã đọc ở §3 — đọc `GetActiveBatch()`, có đợt thì hiện banner + ghi chữ, không có thì ẩn. **Không có cách kiểm headless trên VM** (WPF không chạy được trên Linux) — phần render thật vẫn phải nhờ Chủ tịch xác nhận trên máy thật sau khi đóng gói 1.1.1: tạo đợt mẫu → tắt app → mở lại → banner còn hiện. | **ĐẠT ở mức kiểm được trên VM** |

**Kết luận §8:** 2 bản sửa đúng, đủ, không đụng đường dữ liệu đã test ĐẠT. Đủ điều kiện đóng gói 1.1.1. Lưu ý: F-D1 chỉ kiểm được bằng đọc code trên VM — cửa cuối vẫn là Chủ tịch test máy thật bản 1.1.1.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 06/12/2026.*
