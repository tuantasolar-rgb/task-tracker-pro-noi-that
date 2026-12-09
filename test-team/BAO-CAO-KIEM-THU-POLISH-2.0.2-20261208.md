# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Vòng polish 2.0.2 (việc 84)

> **Kết luận: ĐẠT — đủ điều kiện đóng gói 2.0.2.**
> **Ngày kiểm thử:** 08/12/2026 (tối, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Nguồn:** thiết kế `THIET-KE-UI.md` mục V2-13 + báo cáo bàn giao việc 83 (Đội Code).
> **Bản kiểm:** `code/` trên đĩa, chưa đẩy main, chưa sửa workflow. Chỉ kiểm tra — không sửa code, không đóng gói.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Đối chiếu code với V2-13 từng mục (N5–N10, O1, O2, O-3, N2) | **PASS 10/10 mục** (xem §2) |
| Móc nối O1 lúc mở app | **PASS** — `StartApp()` gọi `SweepOrphanSamplePhotos()` ngay sau khi tạo `AppState.Samples`, bọc try/catch chỉ ghi log (xem §3) |
| Build toàn solution (`--warnaserror`) | **PASS** — **0 Warning, 0 Error** |
| `dotnet format --verify-no-changes` | **PASS** — exit 0, không drift |
| SmokeTest | **PASS** — **263/263** |
| DashboardWebProbe | **PASS** — **27/27** |
| xUnit (harness reflection, do `dotnet test` không chạy được trên VM) | **PASS** — **13/13** (2 cũ + 11 mới) |
| WpfSmokeTest build | **PASS** — **0 Warning, 0 Error**; đủ **23 check** (16 cũ + 7 mới N2, N5 UI, N6 UI, N7, N8, N9, N10), nối đúng |
| Phạm vi | **PASS** — đúng 12 file đổi + 2 file mới + 5 file test mới; không làm N3/N4, không sửa workflow, không thêm tính năng |
| Đánh giá 4 skill mattpocock | **ĐÃ THU HỒI theo quyết Chủ tịch 20:26** — thay bằng đối chiếu luồng ở §5 |
| Chạy thật WpfSmokeTest 23 check trên Windows + xem bằng mắt WPF | **CHƯA KIỂM CHỨNG** — để CI lúc đóng gói 2.0.2 + máy thật của Chủ tịch (xem §4) |
| **Kết luận** | **ĐẠT — đủ điều kiện đóng gói 2.0.2.** |

## 2. Đối chiếu từng mục với V2-13 — PASS 10/10

Diff độc lập với baseline 2.0.1 (commit `da3f7330`): đúng 12 file đổi
(`InventoryService.cs`, `QuoteService.cs`, `SampleDataService.cs`,
`App.xaml.cs`, `ViewHelper.cs`, `QuotesView.xaml`, `QuotesView.xaml.cs`,
`QuoteEditView.xaml.cs`, `MaterialDialog.cs`, `BomView.xaml.cs`,
`GanttView.xaml.cs`, `WpfSmokeTest/Program.cs`) + 2 file mới
(`TextNormalize.cs`, `BaselineConfirmDialog.cs`) + 5 file test xUnit mới.
Không file nào khác đổi trong `code/`.

### N5 — S11 lọc khoảng ngày: PASS

- XAML: nhãn "Từ ngày:" + `FromPicker` 150px + nhãn "Đến ngày:" + `ToPicker`
  150px, sau ô Tìm, trước nút "Xóa bộ lọc"; `SelectedDateChanged` →
  `Filter_Changed`; nhãn cùng kiểu nhãn hiện có (không set FontSize riêng).
- Cao 48px: có qua style `DatePicker` trong `App.xaml` (Height 48) — giống
  hệt `FromPicker`/`ToPicker` của S7 mà spec chỉ làm mẫu.
- `Refresh()` gán `From`/`To` vào `QuoteFilter` (ngày báo giá `QuoteDate`);
  ở Pipeline, `RenderPipeline()` gọi `DealFilter.Default`, không nhận
  filter ngày — ngày không rò sang Pipeline. Ngày đã chọn giữ nguyên khi
  đổi chế độ (chỉ `IsEnabled` đổi) — đúng quyết Q3.
- Từ > Đến: hiện đúng câu "Khoảng ngày chưa đúng — ngày bắt đầu phải
  trước ngày kết thúc." trong vùng danh sách, không MessageBox; nút "Xóa
  bộ lọc" trong vùng trống hiện khi bất kỳ 1 trong 4 bộ lọc bật.
- "Xóa bộ lọc" xóa cả 4 (Trạng thái + Tìm + Từ + Đến).
- Test: xUnit `QuoteDateFilterTests` khóa lọc service (1 trong khoảng,
  mở 1 đầu đúng 2/1) + WpfSmokeTest check N5 UI (rộng 150, lọc vào/ra,
  câu lỗi, xóa cả 4, Pipeline mờ + tooltip, về Danh sách ngày còn).

### N6 — S11 cột "Ngày gửi" = ngày gửi lần đầu: PASS

- `QuoteService.GetSentDate(quoteId)` mới: lấy dòng Nháp→Đã gửi **đầu
  tiên** trong `QuoteStatusHistory` (`ListHistory` sắp xếp
  `ChangedAtUtc, Id` nên `FirstOrDefault` là lần đầu); `ChangedAtUtc` →
  giờ địa phương → `DateOnly`; chưa gửi thì null. Thu hồi rồi gửi lại
  vẫn lấy lần đầu.
- `BuildListRow` dùng `GetSentDate` thay cho `UpdatedAtUtc`: có ngày thì
  `dd/MM/yyyy`, không thì "—".
- Test: xUnit `QuoteSentDateTests` (chưa gửi null; gửi xong = ngày hôm
  nay; thu hồi + gửi lại = ngày gửi đầu, dời lần đầu về 3 ngày trước để
  phân biệt) + WpfSmokeTest check N6 UI (Nháp "—"; Duyệt vẫn hiện ngày
  gửi đầu, khác ngày duyệt).

### N7 — Pipeline cột trống: PASS

- `RenderPipeline`: cột 0 thương vụ thêm đúng 1 dòng TextBlock
  "Kéo thương vụ vào đây." 13px, màu chữ phụ, ngay dưới dòng đếm; không
  viền/nền, không bấm được; cột có thẻ thì không hiện. Lề trái 16px có
  qua Padding 16 của cột (cùng mép với tên giai đoạn).
- Test: WpfSmokeTest check N7 (5 cột; cột trống đúng 1 dòng ở vị trí
  thứ 3, 13px; cột có thẻ 0 dòng; cần ít nhất 1 cột trống).

### N8 — S12 giữ nút ↑/↓, mờ đầu/cuối: PASS

- `BuildItemRow` nhận `isFirst`/`isLast` theo từng nhóm; nút ↑
  `IsEnabled = !isFirst`, nút ↓ `IsEnabled = !isLast`. `MoveItem` không
  đổi. Không làm kéo-thả. Đúng quyết (a) của Giám đốc.
- Test: WpfSmokeTest check N8 (3 hạng mục: đúng 3↑ + 3↓; ↑ đầu mờ, ↓
  cuối mờ, các nút giữa bật).

### N9 — S13 "＋ Thêm vật tư mới…": PASS

- Ô chọn thêm mục cuối "＋ Thêm vật tư mới…" (Tag null); chọn thì mở
  ngay `MaterialDialog` của S8 (không làm hộp mới); `MaterialDialog`
  thêm thuộc tính `SavedMaterial` (chỉ set khi tạo mới, lấy từ giá trị
  trả về của `AddMaterial`).
- Lưu xong: nạp lại ô chọn, chọn sẵn vật tư vừa thêm, ở yên S13 (không
  `Refresh()` toàn màn — ô số lượng giữ nguyên); hủy: về lựa chọn trước
  đó (`_prevMatId`). Nạp lại có cờ `_reloadingMatBox` chặn đệ quy
  `SelectionChanged`.
- Phòng thủ: mục thêm mới Tag null nên không bao giờ là vật tư; nút
  "Thêm dòng BOM" vẫn báo đúng lỗi cũ "Chọn vật tư trong kho trước
  (thêm vật tư ở S8 nếu chưa có)." nếu ô chọn không có vật tư thật.
- Test: WpfSmokeTest check N9 (mục cuối đúng chữ + Tag null; lái hộp
  thật bằng `DriveMaterialDialog`: lưu xong vật tư mới có mặt + được
  chọn sẵn + ô số lượng vẫn "7"; hủy xong về lựa chọn cũ). Thứ tự 3 ô
  nhập đầu của hộp (Mã/Tên/Đơn vị) đã đối chiếu đúng với
  `MaterialDialog` — lái hộp điền đúng trường.

### N10 — Hộp xác nhận baseline [Hủy] [Chốt lại]: PASS

- `BaselineConfirmDialog` mới (Window riêng theo mẫu `MaterialDialog`):
  tiêu đề "Cập nhật baseline", nội dung đúng nguyên văn "Chốt lại sẽ
  thay baseline cũ — các so sánh trước đây mất hiệu lực.", nút "Hủy"
  (`SecondaryButton`, `IsCancel = true` → Esc = Hủy) + "Chốt lại"
  (Primary, nút chính tím), focus mặc định Hủy
  (`FocusManager.SetFocusedElement`). `GanttView` dùng hộp này thay
  `MessageBox`; logic `SetBaseline` không đổi.
- Test: WpfSmokeTest check N10 (tiêu đề, đúng 1 dòng nội dung, đúng
  style 2 nút, `IsCancel`, focus ở Hủy).

### O1 — Quét dọn file `mau_*` mồ côi: PASS

- `SweepOrphanSamplePhotos()` mới: chỉ xóa file tên `mau_*` trong
  `Photos/mau/` mà không dòng Photo nào tham chiếu (kiểm cả
  `RelativePath` và `ThumbnailPath` — ảnh mẫu lưu 2 cột cùng giá trị
  `mau/...` nên so sánh `"mau/" + tên file` đúng); lỗi từng file không
  hỏng lần quét; thư mục `mau/` chưa có thì trả 0. Thứ tự xóa sau
  commit trong `DeleteBatch` giữ nguyên; vòng xóa sau commit nay chịu
  lỗi từng file (try/catch mỗi file).
- Test: xUnit `SampleOrphanSweepTests` (chỉ xóa đúng 1 file mồ côi;
  file không mang tiền tố `mau_*` còn; file đang được trỏ còn; thư mục
  chưa có trả 0; đường dẫn ảnh bị đầu độc bằng ký tự NUL thì
  `DeleteBatch` vẫn xong, đợt đánh dấu Đã xóa).

### O2 — `CreateBatch` không generator → 0 dòng Photo: PASS

- `CreatePlaceholder` trả `null` khi không có hàm tạo ảnh **hoặc** hàm
  trả đường dẫn nhưng file không tồn tại; bên gọi bỏ qua dòng Photo đó.
  Không dòng Photo nào trỏ file chưa tồn tại. Ghi chú đã thêm trên hàm.
- Đợt mẫu không generator vẫn tạo đủ 12 việc; có generator vẫn đủ 9 ảnh
  giữ chỗ. Không phải sửa kỳ vọng đếm ảnh nào trong SmokeTest — đã xác
  minh: mọi `SampleDataService` trong SmokeTest/DashboardWebProbe đều
  dùng generator thật (đúng kết luận Q5).
- Test: xUnit `SampleBatchPhotoTests` (0 ảnh khi không generator; 9 ảnh
  khi có generator; đếm qua interface public `ListTasks` +
  `ListPhotos`, không đếm bằng SQL).

### O-3 — Tìm vật tư chuẩn hóa không dấu: PASS

- `TextNormalize.Normalize` mới: FormD → bỏ NonSpacingMark → Đ/đ thành
  D/d → `ToLowerInvariant`. `ListMaterials` bỏ `LIKE ... COLLATE NOCASE`
  cho từ tìm, lọc trong bộ nhớ bằng `Contains` sau khi chuẩn hóa cả 2
  phía (mã + tên); lọc Nhóm vẫn trong SQL; `ORDER BY Name COLLATE
  NOCASE` giữ nguyên. Lọc Status vẫn trong bộ nhớ như code cũ (Status
  tính từ tồn kho, không phải cột DB) — không đổi.
- Test: xUnit `MaterialSearchTests` đúng 3 ví dụ V2-13 ("GIẢM"→"giảm
  chấn", "ONG"→"Ống nước", "dinh"→"ĐINH") + "MDF" như cũ. Tìm báo
  giá/việc không sửa (ngoài phạm vi vòng này).

### N2 — `ViewHelper.TaskRow` gán Dock cho đúng chip: PASS

- Tạo chip 1 lần duy nhất, `DockPanel.SetDock(chip, Dock.Right)`, thêm
  đúng chip đó; xóa dòng `SetDock` thừa + lần tạo `StatusChip` thứ hai.
  `LastChildFill = true` giữ nguyên.
- Test: WpfSmokeTest check N2 (chip duy nhất là Border, text đúng tên
  trạng thái, `GetDock == Dock.Right`, `top` đúng 2 con).

## 3. Móc nối O1 lúc mở app — PASS (kiểm riêng theo giao)

`App.xaml.cs`, trong `StartApp()` (dòng 131), ngay sau dòng tạo
`AppState.Samples = new SampleDataService(db, AppState.Tasks, AppState.Photos, SamplePlaceholderImage.Create)`:

```csharp
try { AppState.Samples.SweepOrphanSamplePhotos(); }
catch (Exception ex) { LogStartupError("Quét dọn ảnh mẫu mồ côi lỗi: " + FormatExceptionChain(ex)); }
```

Đúng Q4: quét lỗi chỉ ghi log, không chặn mở app, không hiện lỗi cho
người dùng. Đã đối chiếu trực tiếp trên đĩa (không chỉ tin báo cáo Code).

## 4. Test đã chạy lại độc lập trên VM

- Build solution `--warnaserror`: **0 Warning, 0 Error**.
- `dotnet format --verify-no-changes`: exit 0 (chạy với
  `EnableWindowsTargeting=true` theo bài học đã ghi trong `AGENTS.md`).
- **SmokeTest: 263/263 PASS**, exit 0 (log
  `test-team/evidence/polish-202/smoketest-polish-202-20261208.log`).
- **DashboardWebProbe: 27/27 PASS**, exit 0 (log
  `test-team/evidence/polish-202/dashboard-web-probe-polish-202-20261208.log`).
- **xUnit: 13/13 PASS** bằng harness reflection do phòng tự viết
  (`test-team/evidence/polish-202/XunitHarness/`, log
  `test-team/evidence/polish-202/xunit-harness-polish-202-20261208.log`).
  Ghi chú trung thực: lượt chạy harness đầu tiên crash vì harness chưa
  nạp `xunit.core.dll` (lỗi của harness, không phải của test) — đã sửa
  harness rồi chạy lại đủ 13/13. `dotnet test` vẫn không chạy được trên
  VM (sandbox chặn loopback cho testhost) — xUnit sẽ chạy thật bằng
  `dotnet test` trên CI lúc đóng gói 2.0.2.
- **WpfSmokeTest build: 0 Warning, 0 Error**; đếm được **23 lệnh
  `Check(`** (16 cũ + 7 mới); 7 check mới nằm đúng trong luồng chạy
  chính (không phải code chết). Chạy thật 23 check trên Windows + xem
  bằng mắt WPF (chip phải S0/S1, S11, S13, hộp baseline) **chưa kiểm
  chứng được trên VM** — để CI lúc đóng gói 2.0.2 + máy thật của Chủ tịch.

## 5. Đối chiếu luồng — vòng này so với trọn bộ luồng mattpocock

> **Ghi chú phạm vi (điều chỉnh của Giám đốc sau khi báo cáo xong):**
> phần đánh giá thử 4 skill mattpocock để quyết giữ/bỏ từng skill lẻ
> **ĐÃ THU HỒI** theo quyết Chủ tịch 20:26 — workflow kỹ thuật = trọn
> bộ luồng mattpocock (`WORKFLOW.md`), không còn quyết giữ/bỏ từng
> skill lẻ nữa. Mục này thay thế phần đánh giá đó: đối chiếu quy trình
> vòng 82–84 với trọn bộ luồng (grill → spec → tickets → implement TDD
> → code-review → handoff). Bằng chứng thu thập trong vòng này (câu hỏi
> grill-me, 12 seam, 12 lát TDD, 2 trục code-review) được giữ lại dưới
> dạng bằng chứng cho từng bước luồng, không còn là verdict giữ/bỏ
> từng skill.

Chuỗi đứng (`WORKFLOW.md`): ý tưởng → **1. GRILL → 2. SPEC → 3. TICKETS
→ 4. IMPLEMENT** (TDD trong từng lát; diagnosing-bugs khi bug cứng) →
**5. CODE-REVIEW** (2 trục) → **6. HANDOFF** → Giám đốc duyệt + Kiểm thử
độc lập (cổng đứng ngoài luồng).

| Bước luồng | Vòng 82–84 | Kết luận |
|---|---|---|
| 1. GRILL | Code phỏng vấn Giám đốc 2 vòng (Q1–Q5 + Q6, 12 seam), đúng format skill (câu hỏi đánh số + đáp án gợi ý, yes = chấp nhận). Q3/Q4 bắt được 2 chỗ V2-13 không ghi (giữ ngày khi đổi chế độ; quét lỗi chỉ ghi log); Q5 ra câu hỏi kỳ vọng đếm ảnh; Q6 ra 12 seam + chỗ đặt test. | **CÓ, nhưng đảo thứ tự** — grill diễn ra SAU khi spec (V2-13) đã viết xong ở việc 82, thay vì grill → spec. Đáp án grill chỉ nằm trong tin nhắn chat, không gộp lại vào V2-13. |
| 2. SPEC | V2-13 trong `THIET-KE-UI.md` là đặc tả đầy đủ (đã duyệt) và là spec Code thực sự dùng. Nhưng: (a) viết trước grill, không phải tổng hợp sau grill; (b) không theo mẫu to-spec (Problem Statement, Solution, User Stories, Implementation Decisions, Testing Decisions, Out of Scope); (c) không đăng lên tracker với nhãn `ready-for-agent` (không có GitHub issue, không có file task nào gắn nhãn — phòng đã kiểm: không chỗ nào có nhãn này ngoài `WORKFLOW.md`); (d) skill to-spec **CHƯA port**. | **THIẾU theo đúng nghĩa của luồng** — có nội dung spec, thiếu bước spec. |
| 3. TICKETS | Không có file ticket Taskr nào (thư mục `.taskr/` không tồn tại — phòng đã kiểm), không khai báo blocking edges, không duyệt độ hạt/cạnh chặn trước khi làm. Thay thế tạm: danh sách 12 seam (Q6) + todo list 12 lát trong đoạn chat Đội Code. 12 lát này ĐÚNG là lát dọc (mỗi lát cắt qua các tầng cần thiết, làm xong kiểm chứng được), nhưng không có file ticket, không trạng thái `pending_confirmation`, không footer `Taskr: <task-id>`. Skill to-tickets **CHƯA port**. | **THIẾU.** |
| 4. IMPLEMENT (TDD) | 12 lát đỏ → xanh theo đúng 12 seam đã thống nhất; test ở đúng seam (5 file xUnit + 7 check WpfSmokeTest); build `--warnaserror` + format + chạy test suite cuối vòng. Phòng kiểm lại độc lập: xUnit 13/13, SmokeTest 263/263, probe 27/27. Skill mattpocock-tdd đã port và được dùng đúng bản (refactoring thuộc review, không trong vòng lặp — mùi "Walk lặp 4 lần" để lại vòng sau). | **CÓ** (phần TDD). Thiếu 2 điểm nhỏ của bước implement: (a) không lấy ticket từ tracker vì không có ticket; (b) 12 lát làm liền trong 1 phiên chat, trong khi luồng yêu cầu mỗi implement bắt đầu với context mới chỉ nhận ticket + spec của nó. |
| 4b. diagnosing-bugs (đường riêng) | Không cần trong vòng này: không bug, không CI đỏ (code trên đĩa, workflow chưa sửa nên không có lượt CI). Không có artifact nào của skill trong vòng 83 — phòng đã tìm khắp workspace. | **KHÔNG CẦN DÙNG** — đúng luồng (chỉ dùng khi cần), không phải thiếu sót. |
| 5. CODE-REVIEW | 2 lượt Gemini riêng biệt, trục Standards + trục Spec, không gộp/không xếp hạng chéo — đúng skill đã port. 1 phát hiện đúng đã sửa (chuỗi tooltip N5 trùng → hằng `DateFilterPipelineTooltip`); 4 phát hiện sai đã bác có căn cứ (Allman — format đạt; N5 48px/nhãn — style `App.xaml`; N7 lề 16px — Padding cột; O-3 lọc Status — code cũ); 2 smell đúng dạng judgement call. Phòng kiểm lại độc lập cả 4 lần bác trên code và xác nhận đúng. | **CÓ.** |
| 6. HANDOFF | Không có file handoff nào (phòng đã kiểm: không file `*handoff*` nào trong dự án). Thay thế tạm: tin báo cáo hoàn thành việc 83 gửi Giám đốc trong chat + tin giao việc 84. Theo `WORKFLOW.md` bước 6, handoff là tài liệu nén cuộc trò chuyện để agent sau tiếp tục được việc (ngày giờ viết, khẳng định chỉ đúng lúc viết, mục "suggested skills", trỏ tới artifact bằng đường dẫn, redact bí mật), lưu vào workspace để sống qua VM. Skill handoff **CHƯA port**. | **THIẾU.** |
| Cổng ngoài luồng | Giám đốc chấp nhận việc 83 sau khi tự kiểm chứng độc lập (20:29); Kiểm thử độc lập làm việc 84 (báo cáo này). | **CÓ.** |

**Lệch thêm so với luồng (vệ sinh context):** `WORKFLOW.md` yêu cầu giữ
grill → spec → tickets trong **1 cửa sổ context không ngắt**. Vòng này
spec viết ở phòng Thiết kế (việc 82), grill chạy ở phòng Code + Giám đốc
(việc 83) — khác đoạn chat, khác phiên — nên dòng suy nghĩ bị ngắt; đó là
một phần lý do đáp án grill không gộp lại vào spec.

### Vòng sau cần thêm gì để chạy đúng trọn bộ luồng

1. **Port 4 skill còn thiếu trước vòng sau** (to-spec, to-tickets,
   implement, handoff — theo mục "Việc chưa làm" trong `WORKFLOW.md`,
   sau khi Giám đốc duyệt; kiểm tra giấy phép từng thư mục skill trước
   khi port). **Đính chính:** 3 điểm còn mở trong `WORKFLOW.md` Giám
   đốc **ĐÃ QUYẾT lúc 20:37** (ghi cuối `WORKFLOW.md`, mục "Quyết của
   Giám đốc (08/12/2026, việc 85)") — (a) spec = file trong workspace
   + việc trên bản đồ, KHÔNG đăng GitHub issue (tín hiệu
   "ready-for-agent" = Giám đốc duyệt thiết kế + tạo việc Code trên
   bản đồ); (b) ticket chỉ ở `.taskr/tasks/`, KHÔNG giữ thêm
   `.scratch/`; (c) giữ grill-me, KHÔNG port grill-with-docs lúc này.
   Phòng không cần chờ 3 quyết này nữa — vòng sau cứ theo đó mà làm
   sau khi `WORKFLOW.md` được duyệt (việc 85 đang kiểm chứng tài liệu).
2. **Grill trước spec, rồi gộp đáp án vào spec:** vòng sau grill xong
   mới viết/refresh spec theo mẫu to-spec, đăng lên tracker với nhãn
   `ready-for-agent`; đáp án grill (như Q3/Q4 của vòng này) phải nằm
   trong spec, không chỉ trong tin nhắn chat.
3. **Tickets bằng file Taskr:** chẻ spec thành ticket lát dọc
   (`.taskr/tasks/<ngày>-<tên>.md`), mỗi ticket khai báo blocking
   edges, Giám đốc duyệt độ hạt + cạnh chặn trước khi implement; làm
   theo frontier; trạng thái `pending_confirmation` khi xong chờ xác
   nhận; commit kèm footer `Taskr: <task-id>`.
4. **Implement theo ticket:** mỗi lát bắt đầu với context mới, chỉ nhận
   ticket + spec của nó; giữ grill → spec → tickets trong 1 cửa sổ
   context không ngắt.
5. **Handoff bằng file:** cuối vòng viết file handoff vào workspace
   (theo mẫu bước 6), để phiên sau (đóng gói 2.0.2, Kiểm thử) tiếp tục
   được việc mà không phải đọc lại toàn bộ chat.
6. **Giữ nguyên:** TDD bản mattpocock, code-review 2 trục, diagnosing-bugs
   chỉ khi cần, và 2 cổng Giám đốc duyệt + Kiểm thử độc lập đứng ngoài luồng.

## 6. Ghi chú khác

- `WORKFLOW.md` (tài liệu luồng kỹ thuật đứng, sửa 13:34) không thuộc
  vòng code 2.0.2 — là tài liệu quy trình của Giám đốc/Chủ tịch, không
  file code nào tham chiếu; phòng chỉ ghi nhận, không kiểm tra nội dung.
- Không phát hiện lỗi mới nào trong vòng này (0 lỗi F). Backlog không
  chặn còn lại từ các vòng trước vẫn mở (O-1, O-2, N3, N4...).

## 7. Bằng chứng kèm theo

- `test-team/evidence/polish-202/baseline-201-*` — file gốc 2.0.1
  (commit `da3f7330`) dùng để diff.
- `test-team/evidence/polish-202/smoketest-polish-202-20261208.log` —
  SmokeTest 263/263.
- `test-team/evidence/polish-202/dashboard-web-probe-polish-202-20261208.log` —
  DashboardWebProbe 27/27.
- `test-team/evidence/polish-202/xunit-harness-polish-202-20261208.log` —
  xUnit 13/13 (harness reflection).
- `test-team/evidence/polish-202/XunitHarness/` (`XunitHarness.csproj` +
  `Program.cs`) — harness phòng tự viết (đã sửa 1 lỗi nạp
  `xunit.core.dll`, xem §4).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 08/12/2026.*
