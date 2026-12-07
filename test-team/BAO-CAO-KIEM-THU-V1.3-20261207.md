# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Task Tracker Pro V1.3 Kho pha 1

> **Kết luận: ĐẠT — sau khi sửa F1 + F2 (kiểm lại tối 07/12/2026, xem §8). Đủ điều kiện đóng gói 1.3.0.**
> **Ngày kiểm thử:** 07/12/2026 (tối, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Căn cứ:** `THIET-KE-UI.md` mục V1.3-0..V1.3-11 (Giám đốc duyệt cả 5 điểm V1.3-11 tối 07/12).
> **Không sửa code.** Chỉ kiểm thử độc lập và báo cáo.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Build WPF | **PASS** — 0 warning / 0 error |
| SmokeTest | **PASS — 157/157** (46 check mới mục 16, V1.3) |
| DashboardWebProbe | **PASS — 27/27** (hồi quy V1.2) |
| WpfSmokeTest build | **PASS** — 0/0 (thêm 2 check S8/S10 với dữ liệu thật; chưa chạy thật được trên VM Linux — lần chạy thật đầu tiên là CI ở lần đóng gói 1.3.0) |
| Probe độc lập V1.3 (tự viết, không dùng lại test của Đội Code) | **PASS — 28/28** (migration DB 1.2.2 + Cần mua + FormatQty + mã phiếu + kiểm tra tồn theo tên) |
| Chốt chặn LICENSE (ClosedXML) | **PASS** — ClosedXML 0.105.0 **MIT**, DocumentFormat.OpenXml 3.1.1 **MIT** (đọc trực tiếp 2 file `.nuspec` trong cache NuGet); có ghi chú LICENSE trong `Core.csproj` như mẫu OxyPlot V1.2 |
| Đối chiếu code với thiết kế V1.3-0..11 | **PASS, trừ F1 + F2** (xem §3) |
| Không làm pha 2 / không thêm vật tư mẫu (N3) / không đổi hành vi V1 ngoài BĐ6 | **PASS** — xem §2.5 |
| **Kết luận** | **ĐẠT (sau kiểm lại F1/F2 — xem §8).** Lõi kho (tồn tự động, chặn xuất quá tồn, mã phiếu, import, quyền service, Web chỉ xem) đều đúng; 2 lỗi giao diện F1/F2 đã sửa đúng câu chữ thiết kế và kiểm lại xong. Đủ điều kiện đóng gói 1.3.0. |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 Chạy test (tự chạy lại toàn bộ, không tin lời bàn giao)

- **Build WPF:** `dotnet build … -p:EnableWindowsTargeting=true` → `Build succeeded. 0 Warning(s) 0 Error(s)`.
- **SmokeTest 157/157, 0 FAIL** (log: `test-team/evidence/v1.3/smoketest-157-20261207.log`). 46 check V1.3 gồm: ma trận trạng thái 2 mức; mã trùng (không phân biệt hoa thường ở mã ASCII); mức cảnh báo ≤ mức nguy cấp bị chặn; lọc + xếp hạng S8; phiếu NK-000001/NK-000002/XK-000001/XK-000002 + tồn 100→130→140→120→115; **chặn xuất quá tồn đúng từng chữ** (`"Tồn chỉ còn 115 m², không xuất được 200."`) + tồn không đổi sau khi chặn; xuất chưa chọn việc/người nhận, xuất cho việc đã hoàn thành, số lượng ≤ 0, thợ tạo phiếu đều bị chặn; tồn sau phiếu (130/120); **không có hàm sửa/xóa phiếu** (kiểm bằng reflection); lọc phiếu + mới nhất trước; sửa/xóa danh mục (đổi tên + mức, mã và tồn đầu không đổi; xóa vật tư chưa dùng được; xóa vật tư đã có phiếu/báo thiếu bị chặn đúng câu chữ); Cần mua (chỉ vật tư thiếu mà tồn = 0); tìm vật tư theo tên; kiểm tra tồn theo tên; import (file mẫu, file trộn 1 hợp lệ + 6 lỗi đúng lý do từng dòng, file > 2.000 dòng bị chặn, nhập xong không tự tạo phiếu NK); Web live (3 endpoint mới + báo thiếu trả stock + 503 khi chưa khởi tạo service).
- **DashboardWebProbe 27/27, 0 FAIL** (log: `test-team/evidence/v1.3/dashboard-web-probe-27-20261207.log`) — hồi quy V1.2 không vỡ.
- **WpfSmokeTest build 0/0.** 2 check mới (đọc code, chưa chạy thật được trên VM vì thiếu `Microsoft.WindowsDesktop.App`): `InventoryView.Refresh` với vật tư thật + lọc theo tên (luồng S3 → S8); `SlipEditView` khởi tạo + Refresh Nhập/Xuất đã chọn sẵn vật tư + việc. Lần chạy thật đầu tiên là CI ở lần đóng gói 1.3.0.
- **Probe độc lập V1.3 — 28/28 PASS** (tự viết, `test-team/evidence/v1.3-probe/`, log `test-team/evidence/v1.3/v13-probe-20261207.log`): những điểm SmokeTest của Đội Code không bao — migration từ DB 1.2.2 thật + Cần mua gom nhiều việc + FormatQty + mã phiếu NK/XK độc lập + kiểm tra tồn theo tên (xem §2.4).

### 2.2 Đối chiếu thiết kế V1.3 — đúng từng mục (trừ F1, F2)

- **V1.3-1 (3 màn + sidebar 8 mục):** S8 Kho / S9 Phiếu kho / S10 Tạo phiếu kho đủ; sidebar đúng thứ tự Việc hôm nay → Dashboard → Bảng tiến độ → Danh sách việc → Dự án → **Kho → Phiếu kho** → Cài đặt (cuối cùng); S10 không có trong sidebar, chỉ vào từ nút (`MainWindow.ShowSlip`); màn mở mặc định vẫn S0.
- **V1.3-2 (S8):** dòng tóm tắt đúng dạng `"N vật tư · M tồn thấp · K nguy cấp/hết hàng"`; lọc mã/tên + nhóm (6 nhóm) + trạng thái + "Xóa bộ lọc"; bảng đủ 6 cột; xếp Nguy cấp/Hết hàng trước → Tồn thấp → Đủ, trong nhóm tên A–Z; khối "Cần mua" thu gọn dưới bảng, ẩn khi không có; nút chính duy nhất "+ Nhập kho" (PrimaryButton tím) + 3 nút phụ Xuất kho / Thêm vật tư / Import Excel; bấm 1 dòng → hộp chi tiết (đủ 3 số Tồn đầu + Đã nhập − Đã xuất, 2 mức, 5 phiếu gần nhất, nút Nhập/Xuất đã chọn sẵn vật tư); trạng thái trống đúng 2 câu thiết kế ("Chưa có vật tư nào trong kho." / "Không có vật tư theo bộ lọc hiện tại.").
- **V1.3-3 (S9):** nút chính "+ Tạo phiếu"; bảng đủ 8 cột (Mã · Loại · Ngày · Vật tư · Số lượng · Việc/NCC · Người tạo · Ghi chú); lọc loại/vật tư/việc/khoảng ngày (Tuần này / 4 tuần qua / Tất cả) + tìm theo mã; mới nhất trước; bấm 1 dòng → hộp chi tiết chỉ xem, có "Tồn sau phiếu"; trống → "Chưa có phiếu nào."; **không có hàm sửa/xóa phiếu ở service** (kiểm bằng reflection trong SmokeTest + đã đọc hết `InventoryService.cs`).
- **V1.3-4 (S10):** form 1 cột; chọn loại Nhập/Xuất (2 nút, đổi loại giữ dữ liệu trường chung); trường chung Vật tư (tìm theo mã/tên, hiện tồn hiện tại bên cạnh) · Số lượng (tối đa 2 thập phân, > 0) · Ngày (mặc định hôm nay) · Ghi chú; riêng NK: Nhà cung cấp (text) · Đơn giá (VND, số nguyên); riêng XK: Việc (chỉ việc chưa hoàn thành/chưa hủy, bắt buộc) · Người nhận (mặc định người đăng nhập, bắt buộc); mã tự sinh NK-/XK-000001, tăng dần theo từng loại; **chặn xuất quá tồn đúng câu chữ thiết kế** (`"Tồn chỉ còn X [đơn vị], không xuất được Y."`) + nút lưu mờ, kiểm tra tồn trong transaction trước khi ghi — không lưu được phiếu âm tồn; lưu xong hiện đúng 1 dòng tóm tắt ("Đã nhập 20 m² gạch men — tồn mới 35 m²" theo mẫu) + nút "Xem kho" / "Tạo phiếu khác"; trường PoCode/QuoteCode chỉ có ở model + DB (luôn null ở pha 1), không hiện trên form.
- **V1.3-5 (danh mục + 2 mức cảnh báo):** đủ 7 trường; mã trùng → `"Mã này đã có (tên vật tư đó)."`; sửa được tên/nhóm/đơn vị/2 mức, **không sửa được mã và tồn đầu** (ô bị khóa + có câu giải thích); mức cảnh báo ≤ mức nguy cấp (cả 2 > 0) → `"Mức cảnh báo phải lớn hơn mức nguy cấp."`; quy tắc 2 mức đúng từng nhánh (tồn = 0 → Hết hàng đỏ; 0 < tồn ≤ nguy cấp → Nguy cấp đỏ; nguy cấp < tồn ≤ cảnh báo → Tồn thấp vàng; đủ → **không gắn chip**, chỉ hiện chữ "Đủ"); nhóm hiện bằng chữ, không icon.
- **V1.3-6 (nối báo thiếu V1 sang kho):** S3 thêm đúng 1 nút "Kiểm tra kho" trên mỗi dòng đề xuất Thiếu (diff với commit 1.2.2 chứng minh chỉ thêm nút, không sửa gì khác trong S3); bấm → S8 đã lọc đúng vật tư đó (tìm theo tên; tên chưa có trong danh mục → "Chưa có vật tư này trong kho." + nút "Thêm vật tư"); hộp chi tiết vật tư hiện đúng 1 dòng kết quả kiểm tra tồn theo từng nhánh ("Kho còn X [đơn vị] — bấm Xuất kho để xuất cho việc này." / "Kho đã hết — giữ nguyên báo thiếu, đã đưa vào danh sách Cần mua."); đề xuất giữ nguyên trạng thái Thiếu, không tự đổi; **BĐ6 đổi đích drill-down: bấm 1 hàng vật tư → S8 đã lọc vật tư đó** (diff với 1.2.2 chứng minh chỉ đổi đúng 1 dòng này trong `DashboardView.xaml.cs`); đường sang S3 vẫn còn: dòng tóm tắt BĐ6 trên Web → danh sách việc thiếu vật tư → chi tiết việc (S3) như cũ; trên desktop dòng tóm tắt BĐ6 vốn chỉ là chữ số lượng (không bấm được) nên không mất đường nào.
- **V1.3-7 (import Excel):** đúng 4 bước trong 1 hộp thoại (chọn file + "Tải file mẫu" 7 cột đúng mẫu → xem trước 10 dòng hợp lệ đầu + **toàn bộ dòng lỗi tô đỏ kèm lý do** → nút xác nhận `"Nhập N dòng hợp lệ, bỏ qua M dòng lỗi"` (ghi đúng số, dòng lỗi bị bỏ qua, không chặn cả đợt) → kết quả `"Đã nhập N vật tư · Bỏ qua M dòng lỗi"` + danh sách dòng lỗi + nút "Xem kho"); quá 2.000 dòng → `"File quá 2.000 dòng — chia nhỏ file rồi import từng phần."` và dừng; quy tắc cột đúng (Mã+Tên+Đơn vị bắt buộc; Nhóm trống → "Khác"; Tồn đầu/mức trống → 0; mã đã có trong kho → bỏ qua, lý do "Mã đã có trong kho"); **import không tự tạo phiếu nhập từ Tồn đầu** (kiểm bằng SmokeTest + probe: `ListSlips` của vật tư vừa import = 0).
- **V1.3-8 (Web chỉ xem):** `GET /api/inventory`, `/api/inventory/needs`, `/api/slips` — chỉ đọc, không có endpoint POST nào tạo phiếu/sửa danh mục/import trên Web (đã soát toàn bộ `switch` trong `HandleApi`); thiếu service → 503 tiếng Việt; tab Kho trên Web có bảng tồn + Cần mua + phiếu kho, 1 cột dọc; báo thiếu trên Web trả thêm dòng kết quả tồn đúng câu chữ thiết kế ("Kho còn X — quản lý sẽ xuất kho cho việc này." / "Kho đã hết — đã đưa vào danh sách Cần mua."); BĐ6 trên Web: bấm hàng vật tư → tab Kho đã lọc, dòng tóm tắt → danh sách việc thiếu vật tư.
- **V1.3-11 (5 điểm Giám đốc duyệt):** 1. import 2.000 dòng — đúng `MaxImportRows = 2000`; 2. chặn xuất quá tồn là quy tắc cứng — đúng (kiểm trong transaction, đúng câu chữ); 3. chỉ Quản lý/Admin tạo phiếu — **service đúng, UI thiếu 1 chỗ (F1)**; 4. không thêm vật tư mẫu — đúng (xem §2.5); 5. mã NK-/XK-000001 — đúng.

### 2.3 Quyền tạo phiếu (điểm Giám đốc dặn kiểm "service + UI")

- **Service — PASS:** `RequireManager()` chặn mọi thao tác ghi kho khi `CurrentUser.Role != Role.QuanLy` (tạo phiếu, thêm/sửa/xóa vật tư, import Excel). Thợ không tạo được phiếu bằng bất kỳ đường nào (SmokeTest đã kiểm: thợ gọi `CreateSlip` → `RuleException`).
- **UI — CHƯA ĐỦ (F1):** S8 ẩn đúng (nút "+ Nhập kho" + khối nút phụ + nút trống đều ẩn với thợ); hộp chi tiết vật tư ẩn đúng (Nhập/Xuất/Sửa/Xóa chỉ Quản lý thấy, thợ chỉ thấy "Đóng"). **Riêng S9 không ẩn nút "+ Tạo phiếu" với thợ** — xem §3.

### 2.4 Probe độc lập V1.3 — 28/28 PASS (điểm SmokeTest không bao)

- **Migration từ DB 1.2.2 thật:** dựng DB cũ từ đúng schema `AppDb.cs` tại commit 1.2.2 (`293814d`, đã lấy từ GitHub — không có bảng Materials/StockSlips), nạp 2 người dùng + 1 dự án + 4 việc + 5 đề xuất báo thiếu, mở bằng code V1.3: **bảng Materials + StockSlips + index được tạo, dữ liệu cũ nguyên vẹn (2/1/4/5), cột SampleBatchId vẫn được migrate thêm vào Tasks**. DB cũ của Trần mở lên sẽ có kho ngay, không cần tạo DB mới.
- **Cần mua gom nhiều việc:** "Bản lề giảm chấn" báo thiếu trên 4 việc (1+2+3+4 = 10 cái) → 1 dòng, hiện 3 việc + "+1 việc nữa", tổng 10; tên chưa có trong danh mục vẫn tính tồn = 0 và vẫn vào danh sách; thêm danh mục tồn đầu 0 → vẫn ở lại; nhập 5 → tồn > 0 → ra khỏi danh sách; vật tư còn tồn (Gạch 100) không bao giờ vào danh sách.
- **Mã phiếu độc lập:** lần đầu NK-000001 / XK-000001; sau 1 phiếu NK thì NK-000002, XK vẫn XK-000001.
- **FormatQty:** bỏ số 0 thừa, tối đa 2 thập phân (dấu thập phân theo culture máy — máy Trần vi-VN → "20,5", VM này en-US → "20.5"; probe kiểm tính chất, không hardcode dấu).
- **Kiểm tra tồn theo tên:** tên lạ → `(found=false, tồn 0)`; tên đúng như đã lưu → tìm được; chữ hoa ASCII ("KEO 502") → tìm được.

### 2.5 Không làm pha 2 / không thêm vật tư mẫu / không đổi hành vi V1

- **Không pha 2:** grep toàn bộ `src/` không có code chuyển kho / kiểm kê / mã vạch / PO; `PoCode`/`QuoteCode` chỉ tồn tại ở model + DB + service (luôn null), không hiện trên UI; không tính giá trị tồn kho (tiền) ở đâu; 1 phiếu = 1 vật tư (không có API hay form nào nhận nhiều vật tư).
- **Không vật tư mẫu (N3):** `SampleDataService.cs` không đổi (chỉ có `MaterialRequests` mẫu của V1.1, không có `Materials`/`StockSlips` mẫu); schema `Materials` **không có cột SampleBatchId** (có chú thích rõ trong `AppDb.cs`); ghi chú N3 đã có trong `V1.1-VIEC-NHO-VONG-SAU.md` ("thêm vật tư mẫu + phiếu mẫu vào đợt mẫu ở vòng sau, KHÔNG sửa trong V1.3 — Giám đốc duyệt 07/12 tối").
- **Không đổi hành vi V1 ngoài BĐ6:** đã đối chiếu từng file đổi với commit 1.2.2 (`293814d`) trên GitHub — `TaskDetailView` chỉ thêm nút "Kiểm tra kho"; `DashboardView` chỉ đổi đích drill-down BĐ6; `MainWindow` chỉ thêm S8/S9/S10 + sidebar; `App.xaml.cs` chỉ thêm `AppState.Inventory` + truyền vào `WebApi`; `WebApi` chỉ thêm 3 endpoint kho (GET) + 1 dòng kết quả tồn trong endpoint báo thiếu; `Models`/`AppDb` chỉ thêm model + bảng kho; `wwwroot` chỉ thêm tab Kho + drill-down BĐ6. BĐ1–BĐ5, quyền tối thiểu V1, luồng báo thiếu V1 đều giữ nguyên.

## 3. Lỗi FAIL (2 lỗi — đều ở tầng giao diện, sửa nhanh)

### F1 — S9: nút "+ Tạo phiếu" vẫn hiện với thợ (thiết kế V1.3-6 yêu cầu ẩn)

- **Thiết kế:** "Nút nhập/xuất/thêm/import không hiện với tài khoản thợ (không hiện rồi báo 'không có quyền' — ẩn luôn)."
- **Thực tế:** `SlipsView.xaml` có 2 nút "+ Tạo phiếu" (nút chính trên thanh trên + nút ở trạng thái trống), cả 2 đều không có `x:Name`, `SlipsView.xaml.cs` không có kiểm tra quyền nào (`grep` không ra `IsManager`/`Role.QuanLy`/`Visibility` cho nút tạo). Thợ mở S9 → thấy nút → bấm → vào S10 → điền form → bấm "Lưu phiếu" → mới bị chặn bằng lỗi đỏ "Chỉ Quản lý mới nhập/xuất kho…" — đúng kiểu "hiện rồi báo không có quyền" mà thiết kế cấm.
- **Mức độ:** không có rủi ro dữ liệu (service chặn ở tầng ghi), nhưng là điểm Giám đốc dặn kiểm ("service + UI") và là nút duy nhất thợ thấy được mà không dùng được.
- **Cách sửa (gợi ý):** đặt `x:Name` cho 2 nút "+ Tạo phiếu" ở S9, ẩn khi `CurrentUser.Role != Role.QuanLy` — đúng mẫu `InventoryView.Refresh()` đã làm ở S8 (`ImportButton` + `ManagerButtons`).

### F2 — Hộp chi tiết vật tư: nút "Xóa" vẫn hiện khi vật tư đã dùng (thiết kế V1.3-5 yêu cầu ẩn)

- **Thiết kế:** "Đã dùng rồi thì nút xóa ẩn, thay bằng câu 'Đã có phiếu/báo thiếu gắn vào — không xóa được.'"
- **Thực tế:** `MaterialDetailDialog.cs` hiện nút "Xóa" cho mọi Quản lý mà không kiểm tra vật tư đã dùng chưa; bấm vào mới bị chặn bằng `MessageBox` với câu của service ("Đã có phiếu kho gắn vào vật tư này — không xóa được." / "Đã có đề xuất/báo thiếu gắn vào vật tư này — không xóa được."). Quản lý bấm xóa vật tư đã dùng sẽ thấy nút xóa rồi mới biết không xóa được — ngược với thiết kế.
- **Mức độ:** chỉ ảnh hưởng Quản lý; không có rủi ro dữ liệu (service chặn, không tự xóa dữ liệu liên quan).
- **Cách sửa (gợi ý):** trong `MaterialDetailDialog`, trước khi vẽ nút "Xóa", kiểm tra đã có phiếu hoặc đề xuất/báo thiếu gắn vào vật tư này chưa (dùng đúng 2 kiểm tra đã có trong `InventoryService.DeleteMaterial`); nếu đã dùng thì ẩn nút "Xóa" và hiện đúng câu thiết kế: "Đã có phiếu/báo thiếu gắn vào — không xóa được."

## 4. Ghi nhận (không FAIL)

- **O-3 (mới):** `LOWER()`/`NOCASE` của SQLite chỉ gấp chữ hoa ASCII — tên vật tư gõ hoa có dấu (VD "GIẢM") sẽ không khớp "giảm" khi tìm theo tên. **Không ảnh hưởng luồng thật:** S3 → S8 và Web đều truyền đúng tên đã lưu nên luôn khớp; chỉ ảnh hưởng khi người dùng gõ tay tên khác hoa/thường có dấu vào ô tìm. Đây là hành vi có sẵn của mọi ô tìm trong app (V1 cũng dùng `LIKE NOCASE`), không phải lỗi V1.3 — để vòng polish sau, không chặn 1.3.0.
- **O-1 (từ V1.2, vẫn mở):** chốt chặn kiểm tra LICENSE thư viện lúc restore vẫn chưa có dạng tự động — hiện chỉ có ghi chú trong `csproj`. Giấy phép ClosedXML đã kiểm chứng độc lập là MIT nên không chặn V1.3, nhưng vòng nào thêm gói NuGet mới vẫn nên xử lý.
- **O-2 (từ V1.2, vẫn mở):** `WebApi.Dispose` gọi lần hai ném `ObjectDisposedException`; app thật chỉ Dispose một lần.
- **N2 (từ vòng sửa crash, vẫn mở):** `DockPanel.SetDock` thừa trong `ViewHelper.TaskRow` — tạo 1 chip rồi bỏ (có từ 1.0.0, không crash, sửa ở vòng polish sau).
- Lần kiểm này phát hiện 1 lỗi do chính phòng gây ra (đã tự sửa trong lúc kiểm, không ảnh hưởng kết quả): bản nháp đầu của probe độc lập hardcode dấu thập phân "20,5" trong khi VM chạy culture en-US (ra "20.5") — probe đã sửa thành kiểm tính chất (bỏ số 0 thừa, tối đa 2 thập phân) thay vì hardcode dấu; máy Trần vi-VN sẽ hiện "20,5" đúng thiết kế.

## 5. Chưa test

- Giao diện WPF 3 màn mới (S8/S9/S10) + 4 hộp thoại bằng mắt trên Windows thật: bố cục, màu chip vàng/đỏ, nút chính tím 48px, focus/tab, cuộn bảng dài.
- Web kho trên điện thoại thật (1 cột dọc, thẻ rộng toàn màn hình).
- WpfSmokeTest chạy thật trên Windows (2 check mới S8/S10) — chỉ CI ở lần đóng gói 1.3.0 mới chạy được.
- Import Excel với file thật do người dùng tạo (đã kiểm bằng file do code tạo + file trộn trong SmokeTest; file Excel từ máy khác có thể khác định dạng ô).
- Lệch local/UTC sát nửa đêm ở lọc khoảng ngày của S9.

## 6. Đề nghị

1. **Đóng gói 1.3.0** theo quy trình chuẩn (như vòng 1.2.2) để CI chạy WpfSmokeTest thật lần đầu (2 check S8/S10) + mở app thật 15 giây.
2. Vòng tiếp theo theo thứ tự đã chốt là **V2 báo giá pha 1** khi Đội Code bàn giao. Trước vòng nào thêm gói NuGet mới, xử lý ghi nhận O-1.

## 7. Bằng chứng kèm theo

- `test-team/evidence/v1.3/smoketest-157-after-f1f2-20261207.log` — SmokeTest 157/157 chạy lại sau khi sửa F1/F2.
- `test-team/evidence/v1.3/smoketest-157-20261207.log` — SmokeTest 157/157.
- `test-team/evidence/v1.3/dashboard-web-probe-27-20261207.log` — DashboardWebProbe 27/27.
- `test-team/evidence/v1.3/v13-probe-20261207.log` — probe độc lập V1.3 28/28.
- `test-team/evidence/v1.3-probe/` — mã nguồn probe độc lập (`V13Probe.csproj`, `Program.cs`) + DB cũ 1.2.2 dùng để kiểm migration (`old-122.db`).

## 8. Kiểm lại F1/F2 (07/12/2026 tối) — ĐẠT

Đội Code sửa đúng như đề nghị ở §3, Giám đốc đã kiểm chứng trên đĩa + chạy lại (build WPF 0 lỗi, SmokeTest 157/157 PASS). Phòng kiểm lại độc lập theo đúng phạm vi giao (đọc diff + build lại):

- **Phạm vi đổi:** đúng 4 file đổi sau khi phòng kiểm V1.3 xong (`find -newermt`): `InventoryService.cs`, `MaterialDetailDialog.cs`, `SlipsView.xaml`, `SlipsView.xaml.cs`. Không có file nguồn nào khác đổi.
- **F1 — PASS:** `SlipsView.xaml` đặt `x:Name="CreateButton"` (dòng 22, nút chính) và `x:Name="EmptyCreateButton"` (dòng 46, nút trạng thái trống); `SlipsView.xaml.cs` thêm `IsManager => Svc.CurrentUser.Role == Role.QuanLy` (đúng mẫu S8) và `Refresh()` ẩn cả 2 nút khi không phải Quản lý (`IsManager ? Visible : Collapsed`). Thợ không còn thấy nút "+ Tạo phiếu" ở S9 — đúng câu chữ thiết kế V1.3-6.
- **F2 — PASS:** `InventoryService.cs` thêm hàm chỉ-đọc `IsMaterialInUse(id)` dùng đúng 2 kiểm tra của `DeleteMaterial` (`COUNT StockSlips` + `COUNT MaterialRequests` theo tên, đã đối chiếu từng chữ); `DeleteMaterial` không sửa (đã đối chiếu toàn văn với bản đã kiểm — RequireManager, 2 kiểm tra, 2 câu báo, DELETE + Audit giữ nguyên); `MaterialDetailDialog.cs` kiểm tra trước khi vẽ nút "Xóa": đã dùng thì ẩn nút và hiện đúng câu thiết kế **"Đã có phiếu/báo thiếu gắn vào — không xóa được."** (đối chiếu từng chữ với V1.3-5), chưa dùng thì hiện nút "Xóa" như cũ. Câu này chỉ hiện với Quản lý (nằm trong khối `_isManager`), thợ không thấy.
- **Build lại độc lập:** WPF 0 warning / 0 error.
- **Chạy lại SmokeTest độc lập (thêm ngoài phạm vi giao, để chắc):** 157/157 PASS, 0 FAIL (log: `test-team/evidence/v1.3/smoketest-157-after-f1f2-20261207.log`) — khớp kết quả Giám đốc đã chạy.
- **Kết luận kiểm lại: F1 + F2 đều ĐẠT. V1.3 kho pha 1 đủ điều kiện đóng gói 1.3.0.**

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 07/12/2026.*
