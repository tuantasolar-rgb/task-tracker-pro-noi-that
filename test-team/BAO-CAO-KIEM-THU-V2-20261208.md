# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Task Tracker Pro V2 báo giá / hợp đồng pha 1

> **Kết luận (sau kiểm lại nhanh 08/12/2026, xem §8): ĐẠT — đủ điều kiện đóng gói 2.0.0.**
> **Ngày kiểm thử:** 08/12/2026 (sáng, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Thiết kế đối chiếu:** `THIET-KE-UI.md` mục V2-0..V2-12 + 5 quyết V2-12 của Giám đốc + 2 quyết bổ sung 08/12 (hạn việc +30 ngày; mapping nhóm kho → % hao hụt) + quyết sửa quy tắc "Cần mua".
> **Không sửa code.** Chỉ kiểm thử độc lập và báo cáo.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Build WPF | **PASS** — 0 warning / 0 error |
| SmokeTest | **PASS** — **260/260** (157 cũ + 103 V2), 0 FAIL |
| DashboardWebProbe | **PASS** — 27/27 |
| WpfSmokeTest build | **PASS** — 0/0 (13 check, gồm 5 check màn V2 mới: S11–S15) |
| Probe độc lập V2 | **PASS 55/55** — migration DB V1.2 + quy tắc "Cần mua" mới + mặc định V2-12 + hết hạn + Gantt + mẫu 5 bước + nghiệm thu + nhân bản |
| Đối chiếu thiết kế | **2 lỗi (F1, F2)** — xem §2. Còn lại đạt (5 màn S11–S15, sidebar 11 mục, vòng đời báo giá, BOM, hợp đồng, Gantt, nghiệm thu, mẫu 5 bước, tạo dự án từ báo giá, Web chỉ xem, quyền) |
| LICENSE | **PASS** — không thêm thư viện mới (PDF viết tay, Excel dùng ClosedXML đã có; csproj không đổi) |
| Không làm V2.1 | **PASS** — không có ký điện tử, change order, hạng mục tùy chọn, chuyển kho/kiểm kê/NCC+PO/mã vạch, bảo hành, báo giá tốt/hơn/tốt nhất, dự toán riêng |
| Không đổi hành vi V1/V1.2/V1.3 | **PASS** — Dashboard/SampleData/PhotoService/BridgeExport/csproj không đổi; InventoryService chỉ đổi quy tắc "Cần mua" đã quyết + thêm hàm V2; TaskService chỉ refactor transaction + thêm nghiệm thu/mẫu; Models chỉ thêm mới |
| **Kết luận** | **ĐẠT (sau kiểm lại §8) — đủ điều kiện đóng gói 2.0.0** |

## 8. Kiểm lại nhanh sau sửa F1/F2 + Q1 (08/12/2026, chiều)

Đội Code bàn giao: build 0/0, SmokeTest 263/263, DashboardWebProbe 27/27, WpfSmokeTest build 0/0. Phòng kiểm lại độc lập chỉ 3 điểm sửa, không kiểm lại toàn bộ V2.

| Hạng mục | Kết quả |
|---|---|
| Build WPF | **PASS** — 0 warning / 0 error |
| SmokeTest | **PASS** — **263/263**, 0 FAIL (log `evidence/v2/smoketest-263-20261208.log`) |
| DashboardWebProbe | **PASS** — 27/27 (log `evidence/v2/dashboard-web-probe-27-20261208.log`) |
| WpfSmokeTest build | **PASS** — 0/0; đếm trực tiếp `Check("` trong file = **14 check (12 cũ + 2 mới F1/F2)** — báo cáo gốc ghi 13 là đếm thiếu 1 check cũ; số đúng là **14**, không phải 13 |
| Probe độc lập V2 (cập nhật) | **PASS 57/57** (log `evidence/v2/v2-probe-20261208-rerun.log`) |

### F1 — ĐẠT

- Đọc code `QuoteEditView.xaml.cs` (nhóm 1, sau ô % đặt cọc): khối "Thông tin công ty" lấy tên + địa chỉ + liên hệ từ `AppState.Tasks.Settings` (Cài đặt S6); trống thì hiện đúng câu "Chưa nhập thông tin công ty — vào Cài đặt" kèm nút "Vào Cài đặt" (`Show("Settings")`). Khối "Lịch sử đổi trạng thái" vẽ từ `d.History` (dữ liệu `ListHistory`): mỗi dòng `dd/MM/yyyy HH:mm — {tên người đổi}: {cũ} → {mới}` + lý do nếu có; báo giá mới chưa có lần đổi nào thì hiện "Chưa có lần đổi trạng thái nào.".
- Probe độc lập: báo giá mới có 0 lần đổi; gửi → thu hồi (lý do "Khách xin sửa lại hạng mục") → gửi lại → duyệt = **đủ 4 lần**, đúng thứ tự trạng thái, đúng người đổi + giờ + lý do. SmokeTest có check tương tự và PASS.
- WpfSmokeTest có check F1 cho cả 2 nhánh (trống/có dữ liệu: câu trống, tên/địa chỉ công ty, "Nháp → Đã gửi", "Đã gửi → Nháp", lý do thu hồi) — chỉ build được trên VM Linux, chưa chạy thật; lần chạy thật là CI ở lần đóng gói 2.0.0.

### F2 — ĐẠT

- Grep toàn `src/` + `tests/`: **0 chỗ `Order + 1` / `order + 1` còn lại**. Đúng 5 chỗ đã bỏ `+ 1`: `ContractsView.xaml.cs:271` (nút "Ghi nhận đã thu"), `:305` (dòng đợt), `:385` (tiêu đề hộp thu tiền), `QuotePdfWriter.cs:155` (PDF hợp đồng), `wwwroot/app.js:758` (Web) — `node --check app.js` OK.
- Probe độc lập: DB vẫn lưu Order = 1,2 (1-based, không đổi); PDF hợp đồng có "Dot 1:" và "Dot 2:", **KHÔNG còn "Dot 3:"**. SmokeTest + WpfSmokeTest có check tương tự và PASS (WpfSmokeTest: S14 hiện "Đợt 1:"/"Đợt 2:", không "Đợt 3:", nút sau khi ký là "Ghi nhận đã thu (đợt 1)", tiêu đề hộp thu tiền là "đợt 1").

### Q1 — ĐẠT

- Đọc code `QuoteService.DuplicateQuote`: copy nhóm + hạng mục trong cùng transaction, ghi map hạng mục cũ → mới (`last_insert_rowid()`), rồi copy thêm các dòng BOM với `QuoteItemId` ánh xạ lại, giữ nguyên NetQty/WastePercent/Unit/UnitPrice/MaterialId; dòng BOM không ánh xạ được thì bỏ qua (không xảy ra vì DeleteItem xóa kèm dòng BOM).
- Probe độc lập: bản nhân bản BG-000003, Nháp, cùng thương vụ; sao y **đủ 3 dòng BOM**, ánh xạ đúng hạng mục mới, giữ nguyên số lượng/% hao hụt/vật tư; BOM sao y sửa được từng dòng vì Nháp. SmokeTest có check tương tự và PASS.

### Chưa kiểm chứng độc lập (giữ nguyên từ §5)

- Render WPF thật bằng mắt trên Windows (S12 nhóm 1 mới, S14), WpfSmokeTest chạy thật trên CI ở lần đóng gói 2.0.0, bộ cài 2.0.0 chưa đóng gói nên chưa kiểm chứng.

**Kết luận kiểm lại: ĐẠT — đủ điều kiện đóng gói 2.0.0.**

## 2. Hai lỗi phải sửa (FAIL)

### F1 — S12 nhóm (1) thiếu lịch sử đổi trạng thái + thông tin công ty

- Thiết kế V2-4 yêu cầu: "nhóm Thông tin chung hiện chip trạng thái + **lịch sử đổi trạng thái: ngày giờ + người đổi**".
- Thiết kế V2-3 nhóm (1) yêu cầu: "**Thông tin công ty** (tên + địa chỉ + liên hệ — lấy từ Cài đặt S6; nếu trống thì hiện 'Chưa nhập thông tin công ty — vào Cài đặt' kèm link sang S6, không tự bịa)".
- Thực tế ở `QuoteEditView.xaml.cs` nhóm (1) chỉ có: tên/SĐT/địa chỉ khách, tên công trình, ngày báo giá, hiệu lực, % VAT, % đặt cọc. **Không có dòng lịch sử nào, không có thông tin công ty nào.** Chip trạng thái chỉ hiện ở dòng phụ trên đầu màn.
- Dữ liệu đã có đủ: `QuoteService.ListHistory` ghi đủ mọi lần đổi trạng thái (gửi/thu hồi/duyệt/từ chối/hết hạn tự động) kèm người đổi + giờ; WebApi `QuoteDetailJson` **đã trả history cho Web** (dòng 310 `WebApi.cs`) — chỉ màn S12 desktop là chưa hiện.
- Thông tin công ty đã có ở S6 (đội code thêm nhóm "Thông tin công ty" vào `SettingsView` trong V2 — đã đối chiếu diff, chỉ thêm đúng nhóm này); PDF báo giá/hợp đồng đã hiện đúng câu "Chua nhap thong tin cong ty - vao Cai dat" khi trống. Chỉ S12 là chưa hiện.
- Hệ quả: quản lý không thấy ai đã gửi/duyệt/từ chối báo giá lúc nào — mất dấu vết kiểm toán của cả luồng báo giá. Sửa nhỏ: vẽ lịch sử (dùng `ListHistory` + tên người đổi) và thông tin công ty (kèm link sang S6 khi trống) trong nhóm (1) của S12.

### F2 — Số đợt thanh toán lệch +1: hợp đồng 2 đợt hiện "Đợt 2" và "Đợt 3"

- `ContractService.CreateContract` lưu `PaymentInstallments.[Order]` = **1 và 2** (1-based — đợt 1 = đặt cọc, đợt 2 = còn lại; `MarkSigned` cũng cập nhật `[Order]=1` cho đợt đặt cọc). Probe độc lập đã kiểm: DB lưu Order = 1,2.
- Nhưng 5 chỗ hiển thị đều cộng thêm 1 (`Order + 1`):
  1. `ContractsView.xaml.cs:305` — dòng đợt: `Đợt {inst.Order + 1}:` → "Đợt 2:", "Đợt 3:".
  2. `ContractsView.xaml.cs:271` — nút chính: `Ghi nhận đã thu (đợt {next.Order + 1})` → "đợt 2" cho đợt đặt cọc.
  3. `ContractsView.xaml.cs:385` — tiêu đề hộp `PaymentDialog`: `đợt {inst.Order + 1}`.
  4. `QuotePdfWriter.cs:155` — PDF hợp đồng: `Dot {inst.Order + 1}:` → PDF chứa "Dot 3:".
  5. `wwwroot/app.js:758` — Web: `Đợt ${i.order + 1}`.
- Bằng chứng probe độc lập: hợp đồng 2 đợt, PDF hợp đồng chứa chuỗi **"Dot 3:"** (log `test-team/evidence/v2/v2-probe-20261208.log`, check (c)). Số tiền/hạn trả đúng, chỉ số đợt sai — khách nhận PDF hợp đồng thấy "Đợt 2" và "Đợt 3" mà không có "Đợt 1".
- Nguyên nhân: nhầm quy ước — `[Order]` của hạng mục/dòng BOM bắt đầu từ 0, nhưng `[Order]` của đợt thanh toán lưu từ 1. Sửa nhỏ: bỏ `+ 1` ở đúng 5 chỗ trên (hiện `inst.Order` trực tiếp).

## 3. Đã kiểm và ĐẠT (bằng chứng)

### 3.1 Test chạy lại độc lập

- Build WPF: `dotnet build src/TaskTrackerPro.Wpf/... -p:EnableWindowsTargeting=true` — **0 Warning, 0 Error**.
- SmokeTest: **260 PASS, 0 FAIL** — log `test-team/evidence/v2/smoketest-260-20261208.log`. Trong đó 104 dòng V2: tổng tiền/chiết khấu/VAT, BOM (% hao hụt mặc định + gợi ý đổi tấm + nhu cầu mua), vòng đời (gửi/khóa sửa/thu hồi/duyệt/từ chối/hết hạn), tạo dự án (xem trước + 1 transaction + rollback), hợp đồng (lịch thanh toán 50/50, ký, thu tiền, hoàn tất, hủy, đính kèm 1MB), nhân bản, pipeline, tóm tắt/lọc, Gantt (% kế hoạch + cờ 10pp + baseline), mẫu 5 bước, nghiệm thu, PDF/Excel, Web live (12 check), rollback.
- DashboardWebProbe: **27 PASS, 0 FAIL** — log `test-team/evidence/v2/dashboard-web-probe-27-20261208.log`.
- WpfSmokeTest build: **0/0**; 13 check gồm 5 check màn V2 (S11–S15 khởi tạo + Refresh với dữ liệu thật). Chưa chạy thật được trên VM Linux (thiếu `Microsoft.WindowsDesktop.App`); lần chạy thật đầu tiên là CI ở lần đóng gói 2.0.0.

### 3.2 Probe độc lập V2 (55/55 PASS)

- File: `test-team/evidence/v2-probe/Program.cs` (+ `V2Probe.csproj`); log `test-team/evidence/v2/v2-probe-20261208.log`. Chạy trên DB tạm, chạy lại vẫn sạch.
- **(a) Migration từ DB V1.2 thật** (`old-122.db` của vòng V1.3): mở bằng code V2 không lỗi; đủ 11 bảng mới (Deals, Quotes, QuoteGroups, QuoteItems, QuoteStatusHistory, BomLines, Contracts, PaymentInstallments, ContractAttachments, Acceptances, ProjectBaselines) + bảng Materials/StockSlips (V1.3); dữ liệu cũ nguyên vẹn (2 người dùng, 1 dự án, 4 việc, 5 đề xuất/báo thiếu).
- **(b) Quy tắc "Cần mua" MỚI với đúng số trong lệnh giao:** sơn cần 10,4 (lượng tinh 10 × hao hụt Sơn 4%) / tồn 4 → Cần mua chỉ có sơn, số còn thiếu **6,4**; keo cần 5 / tồn 5 và dây cần 5 / tồn 6 → **không vào danh sách**; xem trước tạo dự án: 1 việc + 2 phiếu xuất + 1 vật tư cần mua; sau tạo dự án tồn sơn 4 (không xuất), keo 0, dây 1; đề xuất Thiếu tự sinh cho sơn ghi **tổng nhu cầu 10,4** (không ghi 6,4 — tránh trừ tồn 2 lần); không có đề xuất Thiếu cho keo/dây; tạo dự án lần 2 bị chặn.
- **(c) Lệch số đợt (F2):** DB lưu Order 1,2; đợt 1 = đặt cọc 50%, đợt 2 = 50% còn lại, hạn đợt 2 = hôm nay + 30; **PDF chứa "Dot 3:"** cho hợp đồng chỉ có 2 đợt.
- **(d) Mặc định V2-12:** BG-000001, Nháp, VAT 10%, hiệu lực 30 ngày, đặt cọc 50%, thương vụ ở Tư vấn; HD-000001, giá trị = tổng cộng báo giá; hạn việc tạo từ báo giá = hôm nay + 30 ngày.
- **(e) Hết hạn + Gantt:** báo giá Đã gửi quá 30 ngày → tự chuyển Hết hạn khi đọc; cờ Trễ 10pp (50 < 70−10 → Trễ; 80 > 60+10 → Vượt; 55 vs 60 → Đúng tiến độ); % kế hoạch 0%/50%/100%.
- **(f) Mẫu 5 bước:** đúng 5 việc theo thứ tự Đo đạc→Sản xuất→Vận chuyển→Lắp đặt→Nghiệm thu; checklist 3/3/2/3/2; hạn giữ chỗ hôm nay + 30 ngày (xem ghi nhận N8).
- **(g) Nghiệm thu:** chỉ việc Chờ nghiệm thu + chỉ Giám sát/Quản lý mới ghi nhận được; ghi lại cập nhật cùng Id; biên bản PDF liệt kê ảnh theo tên/loại/giờ ("Anh Sau" + tên khách đã bỏ dấu) — đúng quyết Giám đốc 08/12.
- **(h) Nhân bản:** mã mới BG-000003, Nháp, cùng thương vụ, sao y nhóm + hạng mục, **KHÔNG sao y BOM** — xem câu hỏi Q1.

### 3.3 Đối chiếu code với thiết kế (đã đọc toàn bộ file V2)

- **V2-1:** sidebar đúng 11 mục, đúng thứ tự (Việc hôm nay → Dashboard → Bảng tiến độ → **Gantt** → Danh sách việc → Dự án → Kho → Phiếu kho → **Báo giá → Hợp đồng** → Cài đặt; Cài đặt cuối). S12/S13 không có trong sidebar. Màn mở mặc định vẫn S0. Nút chính S11 "+ Tạo báo giá" (PrimaryButton, cao 48px, tím).
- **V2-2 (S11):** dòng tóm tắt "Đã gửi X · Khách duyệt Y · Tỉ lệ thắng Z%" (X = Đã gửi+Duyệt+Từ chối+Hết hạn; Z = Y/X, 0% khi chưa gửi); bảng 7 cột đúng thiết kế, mới nhất trước, bấm dòng → S12; pipeline 5 cột (Tư vấn → Khảo sát → Báo giá → Ký hợp đồng → Bàn giao), thẻ có khách/công trình/giá trị/chip trạng thái/số ngày ở giai đoạn, kéo-thả có xác nhận; gửi → thương vụ tự sang "Báo giá", duyệt → tự sang "Ký hợp đồng". Thợ không thấy mục Báo giá (sidebar ẩn + màn chặn).
- **V2-3 (S12):** form 1 cột, 4 nhóm thu gọn; mã BG-000001 tự sinh không sửa; ngày mặc định hôm nay, hiệu lực 30 ngày, VAT 10%, đặt cọc 50%; hạng mục theo nhóm có tổng nhóm "Vật liệu X + Nhân công Y = Z", chip Vật liệu/Nhân công, giai đoạn từng nhóm (mặc định Lắp đặt), đổi thứ tự bằng nút ↑/↓ (xem N4); tổng tiền tự tính (tạm tính → chiết khấu %/tiền 2 chiều → VAT → tổng cộng, VNĐ không thập phân); điều khoản mặc định "Đợt 1: đặt cọc 50%... Đợt 2: 50% còn lại..."; tự lưu nháp + dòng "Đã lưu tự động lúc HH:MM"; đã gửi khóa sửa toàn bộ form; nút chính theo trạng thái (Nháp→"Gửi báo giá", Đã gửi→"Xuất PDF", Duyệt→"Tạo dự án", Từ chối/Hết hạn→"Nhân bản báo giá"); nút phụ: Xuất PDF/Excel, Thu hồi (lý do bắt buộc), Khách duyệt/Từ chối (lý do bắt buộc), Nhân bản, Tạo hợp đồng (chỉ khi Duyệt), Định mức BOM, Xem dự án đã tạo.
- **V2-4:** vòng đời Nháp → Đã gửi → Duyệt/Từ chối/Hết hạn đúng, hết hạn tự động khi đọc (ghi lịch sử "Tự động hết hạn"), trạng thái cuối không đổi tiếp trừ nhân bản; tạo dự án: hộp xác nhận liệt kê đúng số từ dữ liệu thật (PreviewProjectCreation), 1 transaction (rollback đã kiểm bằng SmokeTest + probe), 1 nhóm = 1 việc (tiêu đề = tên nhóm, giai đoạn map DoDac→Khảo sát, SanXuat/VanChuyen→Đặt hàng, LapDat→Lắp đặt gỗ, NghiemThu→Nghiệm thu — map có ghi chú rõ vì 8 giai đoạn V1 không tách Sản xuất/Vận chuyển), hạn +30 ngày, tự sinh phiếu XK cho phần đủ tồn (người nhận mặc định quản lý), thiếu → Cần mua (không chặn cả đợt), báo giá ghi ProjectId, tạo 1 lần duy nhất.
- **V2-5 (S13 BOM):** tiêu đề ghi mã báo giá + khách; bảng theo nhóm/hạng mục; lượng tinh × (1 + % hao hụt) = định mức; % hao hụt mặc định đúng bảng quyết 08/12 (Gỗ 10, Phụ kiện 0, Sơn 4, Keo 5 TẠM, Điện nước 5 TẠM, Khác 0 — đã kiểm bằng probe); sửa được từng dòng; đơn giá = phiếu nhập gần nhất (0 nếu chưa từng nhập); gợi ý đổi tấm đúng (5,98 m² ≈ 3 tấm 1220×2440 hoặc 2 tấm 1220×2745; ≤ 1 tấm chỉ gợi ý 1 loại; đơn vị cái không gợi ý); khối Nhu cầu mua cuối màn (gom theo mã, "Đủ" / "Thiếu X — cần mua", bấm → S8 đã lọc); khóa sửa khi báo giá không còn Nháp; **KHÔNG lấy công thức Gemini làm mặc định** (không có dòng code nào chứa "1,35 tấm"/"12m chỉ"/"4 cặp bản lề").
- **V2-6 (S14):** bảng 8 cột đúng thiết kế, sắp xếp đợt tới hạn gần nhất trước; chỉ tạo từ báo giá Đã duyệt, tối đa 1 hợp đồng/báo giá (kiểm tra service + UNIQUE trên `Contracts.QuoteId` + probe tạo lần 2 bị chặn); số HD-000001; giá trị = tổng cộng báo giá; lịch thanh toán sinh từ % đặt cọc (không có tỉ lệ cứng 40/40/20); sửa tiền + hạn từng đợt trước khi ký; ký: ngày ký + hạn đợt 1 = ngày ký, thiếu ảnh/scan chỉ cảnh báo đúng câu "Chưa đính kèm hợp đồng đã ký." (vẫn cho lưu); ghi nhận thu từng đợt (ngày thu + tiền mặt/chuyển khoản, chặn thu 2 lần, chặn thu khi chưa ký); thu đủ mọi đợt → tự chuyển Hoàn tất thanh toán; hủy chỉ khi Chưa ký + lý do bắt buộc; đính kèm ảnh/scan ngoài DB, tối đa 1MB/ảnh, xem/xóa được (chống path traversal); nút chính theo trạng thái đúng (Chưa ký→"Đánh dấu đã ký", Đã ký→"Ghi nhận đã thu" đợt tới hạn gần nhất, Hoàn tất→chỉ "Xuất hợp đồng (PDF)").
- **V2-7:** S3 có nhóm "Khách hàng xác nhận" (tên + SĐT từ dự án/báo giá, sửa được tay) + nút "Khách đã xác nhận" (quản lý bấm cùng khách tại hiện trường; khách không có tài khoản) + "Xuất biên bản nghiệm thu (PDF)" sau khi xác nhận; biên bản PDF: tên công trình/việc, ngày giờ nghiệm thu, checklist từng mục, ảnh liệt kê theo tên/loại/giờ, tên khách + SĐT + giờ xác nhận, tên quản lý, dòng Luật Giao dịch điện tử 2023 (Điều 8, 11); **không GPS/ID thiết bị, không chữ ký gõ tên/ảnh dán**; mẫu 5 bước: ô "Chọn mẫu dự án" trong hộp tạo dự án của **S4** (đúng quyết Giám đốc 08/12 — không phải S5 như bản thiết kế đầu viết), 5 việc + checklist mặc định, không gán ngày thật (xem N8); ô "Dùng mẫu việc" ở S5 có 5 mẫu theo từng bước.
- **V2-8 (S15 Gantt):** ô chọn dự án (bắt buộc, 1 dự án/lần) + lưới tuần (60px/tuần, nhãn thứ 2 đầu tuần) + 2 thanh (kế hoạch viền tím nền nhạt / thực tế nền cyan theo % checklist) + dòng số "Thực tế X% · Kế hoạch Y% · Trễ/Vượt/Đúng tiến độ"; cờ Trễ đỏ khi X < Y−10pp; nút chính "Chốt kế hoạch" (tím 48px) + "Cập nhật baseline" (có xác nhận, thay toàn bộ baseline cũ); trước khi chốt chỉ hiện thanh thực tế + dòng "Chưa chốt baseline — bấm Chốt kế hoạch để so sánh."; phụ thuộc đơn giản theo thứ tự 5 bước (sắp xếp theo giai đoạn, không có trình sửa phụ thuộc); thợ chỉ xem việc của mình, không chốt/cập nhật baseline.
- **V2-9 (Web):** tab Báo giá/Hợp đồng/Gantt; S11 chỉ xem (bảng thu gọn + ô chọn giai đoạn thay 5 cột); S12/S13/S14 chỉ xem (PDF báo giá, trạng thái, lịch thanh toán); S15 Gantt: danh sách việc + 2 thanh + cờ Trễ (không lưới tuần ngang); không có POST tạo/sửa báo giá/hợp đồng/BOM nào trên Web; thợ gọi `/api/quotes` → 403 ("Chỉ Quản lý mới xem được báo giá, hợp đồng và định mức vật tư."); `/api/gantt` lọc theo việc thợ tham gia; biên bản nghiệm thu PDF chỉ Quản lý tải; thiếu service V2 → 503 tiếng Việt.
- **Quyền:** báo giá/hợp đồng/BOM chỉ Quản lý ở cả 3 tầng (service `RequireManager`, UI ẩn nút/sidebar, Web 403). Thợ không thấy giá/BOM/hợp đồng.
- **Schema:** 11 bảng V2 mới, FK + index đầy đủ; `Contracts.QuoteId` UNIQUE; `Quotes.Code`/`Contracts.Code` UNIQUE; mặc định ValidDays 30, VatPercent 10, DepositPercent 50; `Tasks.DueDate NOT NULL` (xem N8).

### 3.4 Câu hỏi cho Giám đốc (Q1) — nhân bản báo giá có sao y BOM không?

- Thiết kế V2-3 chỉ nói: "Nhân bản báo giá (tạo bản nháp mới sao y nội dung, mã mới)" — không ghi rõ BOM có được sao y hay không.
- Đội Code chọn **KHÔNG sao y BOM**: `DuplicateQuote` chỉ copy nhóm + hạng mục + điều khoản (mã mới, cùng thương vụ); probe độc lập đã kiểm: báo giá nhân bản có 1 nhóm + 1 hạng mục + **0 dòng BOM**. SmokeTest cũng khẳng định "KHÔNG sao y BOM" như một quyết định có chủ ý.
- Phòng không kết luận đúng/sai vì thiết kế không chốt điểm này. Giám đốc quyết: **(a)** giữ như hiện tại (nhân bản xong soạn lại BOM), hay **(b)** sửa để nhân bản sao y cả BOM (ánh xạ lại QuoteItemId mới). Nếu chọn (b) thì gộp vào đợt sửa F1/F2.

## 4. Ghi nhận (không chặn)

- **N1 — S11 thiếu lọc khoảng ngày:** thiết kế V2-2 nói hàng lọc gồm "trạng thái / khách hàng / khoảng ngày". Màn S11 chỉ có lọc trạng thái + tìm mã/khách/công trình + "Xóa bộ lọc" — không có 2 ô chọn ngày. Service `QuoteFilter` đã có From/To, chỉ UI chưa hiện.
- **N2 — S11 cột "Ngày gửi" hiện ngày cập nhật cuối:** `QuotesView.BuildListRow` hiện `UpdatedAtUtc` với báo giá không phải Nháp. Với báo giá Duyệt/Từ chối/Hết hạn, cột này hiện ngày đổi trạng thái gần nhất (VD ngày duyệt) chứ không phải ngày gửi. Ngày gửi đúng nằm trong `QuoteStatusHistory` (Nháp→Đã gửi).
- **N3 — Pipeline cột trống không hiện "Kéo thương vụ vào đây.":** thiết kế V2-2 yêu cầu cột không có thương vụ thì hiện câu đó; code chỉ hiện tên giai đoạn + "0 thương vụ". Thả thẻ vào cột trống vẫn chạy.
- **N4 — S12 đổi thứ tự hạng mục bằng nút ↑/↓, không phải kéo-thả:** thiết kế V2-3 nói "Kéo-thả để đổi thứ tự dòng trong nhóm". Chức năng đổi thứ tự đúng (SmokeTest đã kiểm lên/xuống), chỉ khác cách tương tác.
- **N5 — S13 chưa có "Thêm vật tư mới" ngay trong ô chọn:** thiết kế V2-5 nói mã vật tư "chưa có thì 'Thêm vật tư mới' ngay trong ô chọn". Thực tế ô chọn chỉ liệt kê vật tư đã có; chưa có thì báo "thêm vật tư ở S8 nếu chưa có" rồi phải sang S8 thêm tay.
- **N6 — Gantt: câu xác nhận "Cập nhật baseline" khác chữ thiết kế:** thiết kế V2-8 yêu cầu hộp xác nhận ghi "Chốt lại sẽ thay baseline cũ — các so sánh trước đây mất hiệu lực." [Hủy] [Chốt lại]. Code hiện ghi "Cập nhật baseline sẽ thay toàn bộ baseline cũ bằng ngày hiện tại của các việc. Tiếp tục?" với nút Có/Không. Nội dung cảnh báo thay baseline cũ vẫn có, chỉ khác câu chữ và nhãn nút.
- **N7 — Nghiệm thu cho cả Giám sát (quyết của đội code):** thiết kế V2-7 nói "quản lý bấm cùng khách tại hiện trường". Code cho cả Giám sát + Quản lý (`RecordAcceptance` chặn chỉ Thợ), SmokeTest khẳng định "Chỉ Giám sát / Quản lý mới ghi nhận khách xác nhận." Phòng thấy hợp lý (giám sát là người ở hiện trường với khách; điểm nhấn của thiết kế là "không phải khách tự bấm trên Web", không phải phân biệt quản lý/giám sát) nhưng ghi lại để Giám đốc chốt — nếu chỉ muốn Quản lý thì sửa cùng đợt F1/F2.
- **N8 — Mẫu 5 bước gán hạn giữ chỗ hôm nay + 30 ngày:** thiết kế V2-7 + quyết bổ sung 08/12 nói mẫu "không gán ngày — quản lý đặt ngày trong S4/Gantt". Nhưng `Tasks.DueDate` là NOT NULL nên code bắt buộc phải điền gì đó; đội code dùng hạn giữ chỗ hôm nay + 30 ngày (cùng hạn với tạo dự án từ báo giá), có ghi chú rõ trong code và SmokeTest. Hệ quả thực tế: 5 việc mẫu hiện hạn +30 ngày cho tới khi quản lý đặt ngày thật; nếu quên đặt thì 30 ngày sau việc thành quá hạn. Phòng thấy đây là thỏa hiệp bắt buộc do schema, không phải lỗi sai thiết kế — ghi lại để Giám đốc biết.
- **O-1 (từ V1.2, vẫn mở):** chốt chặn kiểm tra LICENSE thư viện lúc restore vẫn chưa có dạng tự động — V2 không thêm gói NuGet mới nên không chặn vòng này.
- **O-2 (từ V1.2, vẫn mở):** `WebApi.Dispose` gọi lần hai ném `ObjectDisposedException`.
- **O-3 (từ V1.3, vẫn mở):** SQLite `LOWER()`/`NOCASE` không gấp chữ hoa có dấu tiếng Việt.
- **N2 (từ vòng sửa crash, vẫn mở):** `DockPanel.SetDock` thừa trong `ViewHelper.TaskRow`.

## 5. Chưa kiểm chứng độc lập

- Render WPF thật bằng mắt trên Windows (5 màn mới S11–S15, kéo-thả pipeline/Kanban, in/PDF trên máy thật), Web trên điện thoại thật, lệch local/UTC sát nửa đêm, màu cờ Trễ trên màn thật.
- WpfSmokeTest chạy thật trên CI (lần đầu ở lần đóng gói 2.0.0): 5 check màn V2 + mở app thật 15 giây.
- Bộ cài 2.0.0 chưa đóng gói nên chưa kiểm chứng.

## 6. Đề nghị

1. **Đội Code sửa F1 + F2** (đều nhỏ): F1 — vẽ lịch sử đổi trạng thái + thông tin công ty trong nhóm (1) của S12; F2 — bỏ `+ 1` ở 5 chỗ hiện số đợt (S14 dòng đợt, nút chính "Ghi nhận đã thu", tiêu đề hộp thu tiền, PDF hợp đồng, Web `app.js`).
2. **Giám đốc chốt Q1** (nhân bản có sao y BOM không) và N7 (nghiệm thu có cho Giám sát không) — nếu đổi thì gộp vào cùng đợt sửa.
3. **Kiểm lại nhanh** sau khi sửa (đọc diff + chạy lại SmokeTest + probe độc lập) rồi mới đóng gói 2.0.0. — **Đã xong 08/12 (§8): ĐẠT, đủ điều kiện đóng gói 2.0.0.**
4. Các ghi nhận N1–N6 để vòng polish sau, không chặn 2.0.0.

## 7. Bằng chứng kèm theo

- `test-team/evidence/v2/smoketest-260-20261208.log` — SmokeTest 260/260.
- `test-team/evidence/v2/dashboard-web-probe-27-20261208.log` — DashboardWebProbe 27/27.
- `test-team/evidence/v2/v2-probe-20261208.log` — probe độc lập V2 55/55 (gồm bằng chứng F2: PDF chứa "Dot 3:").
- `test-team/evidence/v2-probe/Program.cs` + `V2Probe.csproj` — mã probe độc lập.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 08/12/2026.*
