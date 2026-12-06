# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Task Tracker Pro V1.2 (Dashboard S7 + polish)

> **Kết luận: ĐẠT — đủ điều kiện trình Chủ tịch test máy thật.**
> **Ngày kiểm thử:** 06/12/2026 (trưa, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Phạm vi kiểm thử:** màn Dashboard S7 mới (6 biểu đồ + lọc + drill-down + xuất báo cáo in/PDF), Dashboard trên Web điện thoại, gói polish P-1..P-8, hồi quy V1 + V1.1.
> **Không sửa code.** Chỉ kiểm thử độc lập và báo cáo.
> **Chuẩn đối chiếu:** thiết kế `THIET-KE-UI.md` V1.2-0..V1.2-11 (đã duyệt 06/12/2026), số kiểm chứng theo đợt mẫu V1.1 (V1.2-5), 2 quy tắc Giám đốc đã duyệt (khoảng ngày chỉ áp cho BĐ3; BĐ4 chờ tính theo UpdatedAtUtc).

## 1. Tóm tắt kết quả

| Hạng mục | Kết quả |
|---|---|
| Build Core + WPF Release | **PASS** — 0 warning / 0 error cả 2 (chạy lại độc lập) |
| SmokeTest (chạy lại độc lập) | **111/111 PASS** (89 cũ + 22 mới mục 15) |
| DashboardWebProbe (chạy lại độc lập) | **27/27 PASS** |
| Probe độc lập v5 (mới, 27 check) | **27/27 PASS** — số 6 biểu đồ, quy tắc đã duyệt, quyền xem, drill-down, PDF, nhánh 503 live, trạng thái trống |
| Hồi quy V1.1 (probe v3, chạy lại) | **43/43 PASS** |
| Hồi quy F1–F12 (probe v2, chạy lại) | **17/17 PASS** |
| Hồi quy Web V1.1 (web-live v3, chạy lại) | **7/7 PASS** |
| License OxyPlot | **PASS** — OxyPlot.Wpf / Core / Wpf.Shared 2.2.0 đều `<license type="expression">MIT</license>` trong `.nuspec` thật ở cache NuGet (đối chiếu trực tiếp) |
| XAML + cấu trúc màn S7 | **PASS** — 10 file XAML parse OK; sidebar Dashboard ở vị trí thứ 2; lưới 2 cột × 3 hàng; hàng lọc 3 ô + nút "Xóa bộ lọc"; nút "Xuất báo cáo (in/PDF)"; dòng trạng thái; 6 thẻ có tiêu đề + mô tả + nút "Thử lại" |
| Polish P-1..P-8 (kiểm bằng hằng số + đọc code) | **PASS ở tầng kiểm được trên VM** — xem §4 (render thật bằng mắt vẫn chưa test được) |
| Nhánh BĐ4 "chờ quá 3 ngày" (chưa có dữ liệu mẫu) | **PASS** — đã kích hoạt bằng cách lùi UpdatedAtUtc 5 ngày: DaysWaiting=5, TooLong=true, đứng đầu danh sách |
| Nhánh 503 (WebApi chưa truyền DashboardService) | **PASS** — live: `/api/dashboard` và `/api/dashboard/export` đều 503 tiếng Việt; có truyền service thì 200 và số khớp service trực tiếp |
| **Kết luận** | **ĐẠT.** Mọi tầng kiểm được trên VM đều PASS. Phần còn lại chỉ Windows thật / điện thoại thật mới trả lời được (xem §6) — đúng quy trình các vòng trước. |

## 2. Số kiểm chứng 6 biểu đồ theo đợt mẫu V1.1 (probe v5, đối chiếu trực tiếp từ DB mẫu)

| Biểu đồ | Số kiểm chứng được (đợt mẫu: Mới 2 · Đang làm 4 · Chờ NT 2 · Hoàn thành 3 · Hủy 1) |
|---|---|
| BĐ1 Việc mở theo trạng thái | Mới 2 · Đang làm 4 · Chờ NT 2 · Hoàn thành 3, mở 8; % 18/36/18/27 (làm tròn, tổng 11, Hủy không tính); đủ 4 dòng đúng thứ tự |
| BĐ2 Quá hạn theo người | Quá hạn 2, cả 2 của Quản lý, đúng 1 hàng; đếm trực tiếp từ ListTasks cũng = 2 |
| BĐ3 Hoàn thành mỗi tuần | Tổng hoàn thành 3; mặc định 4 bucket, tuần cuối = tuần hiện tại (bucket 0,0,0,3); ThisWeek → 1 bucket; Custom 8 tuần → 8 bucket; 3 việc Hoàn thành đều có CompletedAtUtc 06/12, trong tuần hiện tại |
| BĐ4 Việc chờ nghiệm thu | Chờ 2; DaysWaiting = hôm nay UTC − ngày UpdatedAtUtc (cả 2 = 0 ngày, TooLong=false); nhánh vàng đã kiểm bằng dữ liệu lùi 5 ngày (xem §1) |
| BĐ5 Tiến độ theo dự án | 2 dự án: 20% (1/5) rồi 33% (2/6), xếp % tăng dần; mẫu số KHÔNG tính Hủy (dự án 20% có 6 việc nhưng mẫu số 5); quá hạn mỗi dự án 1 |
| BĐ6 Vật tư báo thiếu | Thiếu 1 ("[MẪU] Gạch men 60×60 — thiếu 20 m²"), TaskId trỏ đúng việc có đề xuất Thiếu tên đó; tóm tắt Đề xuất 2 · Đã duyệt 1 · Thiếu 1 |

## 3. Quy tắc Giám đốc đã duyệt — đã kiểm chứng độc lập

1. **Khoảng ngày CHỈ áp cho BĐ3** (BĐ1/BĐ2/BĐ4/BĐ5/BĐ6 không lọc theo ngày): probe v5-A2 — BĐ1 giống hệt nhau khi đổi khoảng ngày (Tuần này / 8 tuần qua / Tùy chọn 01/01–07/01/2020). Đúng thiết kế V1.2-3 + quyết định của Giám đốc.
2. **BĐ3: số tuần = (To−From)/7+1, tối đa 8, tuần cuối ở cuối danh sách**: 28 ngày → 4 bucket, 56 ngày → 8 bucket, tuần này → 1 bucket; tổng bucket luôn = 3 (số việc Hoàn thành). Đúng công thức đã duyệt.
3. **BĐ4 chờ tính theo UpdatedAtUtc** (đúng quy ước sẵn có trong GetReminders): DaysWaiting của 2 việc chờ khớp đúng (hôm nay UTC − ngày UpdatedAtUtc); lùi UpdatedAtUtc 5 ngày thì DaysWaiting=5, TooLong=true.

## 4. Các mục khác đã kiểm chứng

- **Quyền xem (V1.2-3):** Thợ chỉ thấy việc mình (BĐ1 Mới 1, mở 1 sau khi thêm 1 việc thật giao cho Thợ An); Quản lý thấy tất cả (Mới 3, mở 9 = mẫu 8 + thật 1); Thợ lọc dự án mẫu → toàn 0. ListTasks với VisibleToUserId chỉ trả đúng việc của Thợ.
- **Drill-down (V1.2-4, tầng dữ liệu):** bấm Chờ nghiệm thu → ListTasks Status đó ra đúng 2 việc; bấm hàng Quản lý BĐ2 → quá hạn + người đó ra đúng 2; bấm cột tuần này BĐ3 → Hoàn thành + khoảng tuần ra đúng 3, khoảng cũ 2 tháng trước ra 0; TaskId của hàng thiếu BĐ6 → đúng việc có đề xuất Thiếu. (Cú bấm cột trên màn thật chưa test được — xem §6.)
- **Trạng thái trống / lọc ra 0 (V1.2-5):** DB trống → IsEmpty=true, HasActiveSampleBatch=false, cả 6 biểu đồ 0; lọc dự án rỗng → IsEmpty=false, các biểu đồ 0. Đúng thiết kế (IsEmpty chỉ đúng khi DB không có việc nào).
- **Xuất báo cáo PDF (V1.2-7, tầng dữ liệu):** `DashboardPdfWriter.Build` ra PDF 2.581 byte, bắt đầu `%PDF-`, chứa "Bao cao Dashboard" + "BAN MAU" + đủ 6 mục có bảng số. (In thật / PrintDialog trên Windows chưa test được.)
- **Dashboard trên Web (V1.2-6, tầng code + API):** `index.html` có tab Dashboard + `dashboardView` đủ 6 biểu đồ cùng thứ tự BĐ1..BĐ6; `app.js` có drawer lọc, nút "Xuất báo cáo" tím dính đáy 56px, drill-down qua `data-status`, BĐ2 cột quá hạn đỏ `#EF4444`, BĐ3 cột đứng hiện cả cột 0; `styles.css` ghi rõ 1 cột duy nhất; 3 điểm gọi `/api/dashboard`. DashboardWebProbe 27/27 đã kiểm API + lọc + export live.
- **Polish P-1..P-8 (tầng kiểm được trên VM):** P-1 mô tả 1 dòng có ở cả 8 màn; P-2 thẻ DashboardView 6 thẻ bo 8px/lề 16px, Kanban build bằng code-behind bo 8px/lề 16px/cách 16px, TodayView 3 thẻ lề 16px (các thẻ còn lại không dùng hằng số lệch nhịp — không còn thẻ nào bo khác 8 trừ chip MẪU bo 4px theo đúng thiết kế V1.1); P-3 thumbnail duy nhất trong app là 160×90 (TaskDetailView), Kanban không có thumbnail; P-4 mọi màn đúng 1 nút PrimaryButton tím, không còn nền cyan làm nút chính; P-5 `PurpleFocusVisual` tím 2px trong App.xaml áp cho các style nút/ô nhập; P-6 `FormatQty` ở TaskDetailView, không còn chuỗi định dạng thập phân trong views; P-7 mỗi thẻ Dashboard có State + nút "Thử lại", trạng thái trống/lỗi theo mẫu; P-8 Web 1 cột + nút chính dính đáy 56px. **Render thật bằng mắt (focus tím/tab, layout 2 cột 1280px, Kanban đồng nhất) vẫn chưa test được — xem §6.**
- **Không migration mới, không thêm quyền, không đổi S0/S4:** đúng phạm vi V1.2-10 (chỉ thêm DashboardService/DashboardPdf/DashboardView + mở rộng TaskFilter/WebApi/wwwroot).

## 5. Ghi nhận (không FAIL)

- **O-1 — Chốt chặn license lúc restore CHƯA có dạng tự động.** Điều kiện Giám đốc duyệt OxyPlot là "kiểm tra license trong gói NuGet lúc restore" — trong repo hiện chỉ có 1 dòng chú thích trong `TaskTrackerPro.Wpf.csproj` ("LICENSE MIT đã kiểm chứng"), không có target/script/bước CI nào kiểm tra license lúc restore. Bản thân license đã kiểm chứng là MIT thuần (cả 3 gói 2.2.0), nên V1.2 không bị chặn; nhưng chốt chặn này nên được làm thành kiểm tra tự động trước vòng nào thêm gói NuGet mới (V1.3/V2), nếu không điều kiện duyệt chỉ nằm trên giấy.
- **O-2 — `WebApi.Dispose` không lũy thừa.** Gọi Dispose lần 2 trên cùng 1 WebApi ném `ObjectDisposedException` (HttpListener.Stop trên listener đã đóng). App thật chỉ Dispose 1 lần nên không ảnh hưởng người dùng; nhưng nên thêm cờ đã-dispose ở vòng sau cho chắc.
- **BĐ3 — hệ quả biên của công thức đã duyệt (đã biết, đội Code đã ghi):** khoảng ngày bắt đầu vào Chủ nhật thì tuần chứa ngày đầu có thể mất 1 phần (VD 28 ngày = 4 bucket nhưng chạm 5 tuần lịch). Đây là hệ quả tất yếu của "(To−From)/7+1", không có cách vừa 4 bucket vừa đủ 5 tuần lịch — Giám đốc đã duyệt công thức, ghi lại để Chủ tịch biết khi đọc BĐ3.
- **Lệch ngày local/UTC (đã biết):** dữ liệu mẫu tính hạn theo giờ local, dashboard tính theo ngày UTC — trên VM local = UTC nên số khớp; máy +07 sát nửa đêm UTC có thể lệch 1 ngày ở BĐ2/BĐ3. Chờ Chủ tịch test máy thật xác nhận.

## 6. CHƯA TEST (giới hạn VM, cần máy thật)

- Render OxyPlot thật trên WPF: hướng cột BĐ3, nhãn trục, cột 0, màu cột quá hạn đỏ; bấm cột/hàng/dòng (HitTest) để sang S1/S3/S4 — chỉ kiểm được tầng dữ liệu drill-down (§4), chưa kiểm được cú bấm thật.
- In / xuất PDF trên Windows (PrintDialog, PngExporter), focus tím + thứ tự Tab bằng mắt, layout 2 cột × 3 hàng ở 1280px, số dashboard hiển thị trên màn thật.
- Web trên điện thoại thật: render CSS 1 cột, drawer lọc chạm tay, tải PDF, drill-down chạm tay.
- Lệch ngày local/UTC sát nửa đêm (mục O-2 ở §5).
- Nhánh vàng "> 3 ngày" của BĐ4 trên màn thật (logic + dữ liệu đã kiểm bằng dữ liệu lùi 5 ngày; màu vàng trên màn chưa nhìn được).

## 7. Đề nghị

1. **Trình Chủ tịch test máy thật bản V1.2** sau khi đóng gói (V1.2 chưa đẩy GitHub, chưa có bộ cài — cần Đội Code đẩy + đóng gói theo quy trình 1.1.1, rồi Kiểm thử độc lập kiểm chứng bộ cài như các vòng trước). Các mục kiểm riêng trên máy thật: mở Dashboard lần đầu (mặc định 4 tuần qua), đổi 3 ô lọc, bấm 1 cột BĐ1 → S1 đã lọc đúng, bấm 1 hàng BĐ6 → S3 đúng việc, bấm "Xuất báo cáo" → in/PDF có đủ 6 mục + dòng "BẢN MẪU", Tab qua các nút xem viền tím, thu cửa sổ về 1280px xem 2 cột.
2. Làm chốt chặn license tự động (O-1) trước vòng thêm gói NuGet tiếp theo.
3. Không cần vòng kiểm chứng độc lập khác trên VM cho V1.2 — mọi tầng kiểm được trên Linux đã xong.

## 8. Bằng chứng kèm theo

- `test-team/evidence/smoketest-111-20261206.log` — SmokeTest 111/111.
- `test-team/evidence/dashboard-web-probe-27-20261206.log` — DashboardWebProbe 27/27.
- `test-team/evidence/probe-v5-20261206.log` — probe độc lập v5: 27/27 PASS (code: `test-team/evidence/probe-v5/Program.cs` + `ProbeV5.csproj`).
- `test-team/evidence/probe-v3-chay-lai-v12-20261206.log` — hồi quy V1.1: 43/43 PASS.
- `test-team/evidence/probe-v2-chay-lai-v12-20261206.log` — hồi quy F1–F12: 17/17 PASS.
- `test-team/evidence/web-live-v3-chay-lai-v12-20261206.log` — hồi quy Web V1.1: 7/7 PASS (lưu ý: `WebHost-QA-v3.cs` là host chạy vô hạn, không phải probe tự kết thúc — đã chạy nền + curl 7 check rồi tắt).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 06/12/2026.*
