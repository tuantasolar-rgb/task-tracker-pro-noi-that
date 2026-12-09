# Checklist đóng gói CaiDat-TaskTrackerPro-v2.1.0.exe — v2.1.0 (bản Inno Setup, 09/12/2026)

> Bản này THAY THẾ bản build-trên-máy cũ. Đường cũ (stub + setup.bat build)
> ĐÃ NGỪNG — xem `setup.bat.DEPRECATED`. Không ai được ship lại bản đó.

## Cách build mới (GitHub Actions + Inno Setup)

- Push lên `main` → workflow `.github/workflows/build-installer.yml` chạy trên
  `windows-latest` (free tier): setup-dotnet 8.x (global.json khóa SDK 8) →
  SmokeTest trên Windows → `dotnet publish` WPF win-x64 self-contained
  (KHÔNG `--source` tùy chỉnh, dùng NuGet mặc định) → manifest SHA256 của
  thư mục publish → choco cài Inno Setup 6 → `iscc packaging/TaskTrackerPro.iss`
  → tạo GitHub Release v2.1.0 (exe + SHA256SUMS + manifest) → commit receipt
  vào `releases/v2.1.0/` (BUILD-RECEIPT.md, SHA256SUMS.txt, publish-manifest.txt).
- Bộ cài CHỈ chứa file đã publish + TaskTrackerPro.bat + uninstall.bat +
  HUONG-DAN.md. Không mang mã nguồn, không mang gói NuGet, không gọi winget,
  không cài SDK, không restore/build lúc cài, không cần mạng lúc cài.

## Đã kiểm chứng trên VM (Linux)

- [ ] CI build xanh (workflow run link trong BUILD-RECEIPT.md).
- [ ] **Kiểm chứng chính (chạy trên runner Windows trong workflow):** cài silent
      bản installer vào thư mục tạm → đối chiếu TỪNG file + hash với
      publish-manifest.txt → kiểm tra shortcut Desktop/Start Menu, khóa registry
      Uninstall, DB tự tạo ở %LocalAppData% → gỡ silent → thư mục cài biến mất,
      shortcut biến mất, **dữ liệu vẫn còn**. Bước này đỏ thì không tạo release.
- [ ] Release v2.1.0 tồn tại, asset đúng tên + dung lượng, SHA256 trong
      SHA256SUMS.txt khớp hash tính lại từ file exe đã tải.
- [ ] innoextract liệt kê nội dung installer, đối chiếu TỪNG file + hash với
      publish-manifest.txt (khớp 100%, không thiếu/thừa file). **Lưu ý:**
      innoextract 1.9 trên Linux chỉ đọc được installer Inno Setup tới 6.0.5;
      nếu runner cài Inno mới hơn thì bước này có thể không chạy được — khi đó
      kiểm chứng chính trên runner (mục trên) là bằng chứng thay thế, ghi rõ
      vào báo cáo.
- [ ] Soát script ISS + nội dung installer: không còn bất kỳ bước SDK / winget /
      restore / build / `--source` nào.
- [ ] Kiểm tra trong installer có: TaskTrackerPro.exe, TaskTrackerPro.bat,
      uninstall.bat, HUONG-DAN.md.
- [ ] Kiểm tra ISS: DefaultDirName `{userpf}\TaskTrackerPro`,
      PrivilegesRequired `lowest`, AppId cố định, ArchitecturesAllowed `x64`.
- [ ] Wizard Inno Setup dùng tiếng Anh (Default.isl) — bản dịch tiếng Việt
      chính thức không có trong Inno Setup 6 (đã kiểm thư mục Languages trên
      GitHub jrsoftware/issrc ngày 03/12/2026), dùng bản dịch không chính
      thức thì rủi ro hơn lợi.
- [ ] Core build 0 lỗi, 0 warning; SmokeTest 263/263 PASS (chạy lại sau vòng đóng gói).
- [ ] app.ico thật (5211 byte) — lưu trong repo dạng base64
      (`packaging/app.ico.b64`, workflow giải mã + kiểm tra magic bytes
      `00 00 01 00` trước khi publish) vì MCP không đẩy được file nhị phân.

## CHƯA kiểm chứng được (chỉ Windows thật mới khẳng định được)

- [ ] Wizard chạy thật: Welcome → chọn thư mục → chọn icon Desktop → Ready →
      Installing hiện tiến độ + tên bước → Finish tick "Chạy Task Tracker Pro" → app tự mở.
- [ ] `TaskTrackerPro.exe --selfcheck` chạy thật sau cài (mở DB + thử Web 8080; Web
      không mở được — vd. HttpListener bị từ chối khi chạy không quyền admin — chỉ
      ghi cảnh báo vào log, KHÔNG tính là lỗi cài, vì app desktop vẫn chạy khi
      thiếu Web; xem App.xaml.cs RunSelfCheck. Lỗi thật: DB không mở được hoặc
      thiếu wwwroot/index.html).
- [ ] Shortcut Desktop + Start Menu qua registry Shell Folders (kể cả máy có OneDrive).
- [ ] Đăng ký Add/Remove Programs + gỡ cài đặt giữ lại dữ liệu %LocalAppData%.
- [ ] Cài đè lên bản cũ (tắt app cũ, đổi thư mục app.old/app.new + rollback khi selfcheck fail).
- [ ] App chạy thật: 7 màn WPF bằng mắt, in/PDF, chọn + nén ảnh, Web trên điện thoại thật.
- [ ] Khôi phục sao lưu đầu-cuối trên Windows thật.
→ Nhờ Chủ tịch cài thử và báo lại hành vi thực tế; lỗi nào phát sinh ghi bổ sung vào đây.

## Ghi chú kỹ thuật

- Inno Setup 6 wizard tiếng Anh; PrivilegesRequired=lowest nên cài vào
  `%USERPROFILE%\TaskTrackerPro`, không cần quyền admin.
- Shortcut Desktop/Start Menu lấy đường thật từ registry Shell Folders
  (HKCU `...\Explorer\Shell Folders`), fallback về hằng Inno nếu đọc không được.
- Cài đè không mất dữ liệu: dữ liệu ở %LocalAppData%\TaskTrackerPro, riêng khỏi thư mục cài.
- F3: POST không Content-Length vẫn 411 ở tầng HttpListener — app.js đã gửi body rỗng tường minh nên trình duyệt thật không gặp. Xem HUONG-DAN.md mục Giới hạn đã biết.
- global.json khóa SDK 8.0.100+ (rollForward latestFeature) để không bao giờ
  build nhầm dưới SDK 10 như bản cũ (log ttpro_install.log, NU1301).

## ĐÃ SỬA ở 2.1.0 (09/12/2026 — vòng tính năng V2-14 từ demo Nội Thất Pro OS v2.0, việc id 90)

- **Vòng tính năng V2-14 (việc id 90, thiết kế V2-14 đã duyệt, việc id 88):** S16 Zalo Hub — màn mới ở sidebar giữa Hợp đồng và Cài đặt, chỉ Quản lý thấy, bố cục 3 cột (danh sách nhóm / khung chat / thành viên + mẫu nhắc); tạo nhóm tự điền tên `[CT-yyyy]` + tên/SĐT khách từ báo giá mới nhất; soạn tin sẵn trong khung chat rồi tự gửi bằng Zalo (app KHÔNG gửi gì); 3 mẫu nhắc 1 chạm (Nhắc lịch đo đạc & chốt 3D, Báo xuất xưởng & giao hàng, Nhắc thanh toán theo tiến độ); nút "Quét & Nhắc Việc Quá Hạn" soạn nháp nhắc việc quá hạn vào đúng nhóm công trình (chỉ nhóm bật "Đưa nhóm vào Quét & Nhắc"); nút "Soạn Báo Cáo Tiến Độ" soạn báo cáo % checklist tối đa 10 việc theo đúng thứ tự 5 bước. Migration 5 bảng mới (ZaloGroups, ZaloGroupMembers, ZaloMessages, ReminderTemplates, ReminderLog) + `StockSlips.QuoteId`; S13 khối "Tính nhanh vật tư" — nhập % hao hụt chung để ước tính nhu cầu (để trống = dùng % đã lưu từng dòng), nút "Tạo phiếu XK" tạo phiếu xuất kho theo định mức đã lưu, chống xuất trùng; S7 hàng KPI 4 thẻ (doanh thu hợp đồng đã ký, nhóm Zalo đang hoạt động, vật tư dưới định mức, tiến độ thi công trung bình) + khối "Nhật ký nhắc gần đây" (5 dòng mới nhất, bấm mở đúng nhóm Zalo). Chỉ WPF, không Web; chữ "Gửi" đổi thành "Soạn" cho trung thực; không còn chữ "giá trị tồn kho".
- **Test:** build 0/0, format đạt, xUnit 51/51 (13 cũ + 38 mới V2-14), SmokeTest 263/263, DashboardWebProbe 27/27, WpfSmokeTest build 0/0 (43 check — 36 cũ + 7 mới V2-14, chạy thật trên CI). Kiểm thử độc lập kết luận ĐẠT (việc id 91). Code-review 2 trục xong trước đóng gói (sửa 2 chỗ chữ đỏ H-1 trong khối Tính nhanh sang RedText #F87171 + doc comment mồ côi trong ZaloService).
- **HUONG-DAN:** thêm mục "Zalo Hub + Tính nhanh vật tư (mới ở v2.1.0)"; số màn hình 17 (S0–S16).

## ĐÃ SỬA ở 2.0.2 (08/12/2026 — vòng polish N5–N10 + O1/O2/O-3/N2, không tính năng mới)

- **Vòng polish 2.0.2 (việc id 83, thiết kế V2-13):** N5 — lọc khoảng ngày ở S11 (ô Từ ngày/Đến ngày, giữ ngày đã chọn khi đổi Danh sách ↔ Pipeline, nút "Xóa bộ lọc" xóa cả 4 bộ lọc, lỗi Từ > Đến hiện trong vùng danh sách, 2 ô ngày mờ + tooltip ở Pipeline); N6 — cột "Ngày gửi" ở S11 (ngày gửi đầu tiên, chưa gửi hiện "—"); N7 — cột pipeline trống hiện "Kéo thương vụ vào đây."; N8 — giữ nút ↑/↓, nút ↑ dòng đầu / nút ↓ dòng cuối mỗi nhóm mờ đi (quyết Giám đốc, việc id 82); N9 — mục "＋ Thêm vật tư mới…" cuối ô chọn vật tư ở S13 mở hộp thoại vật tư S8 rồi chọn sẵn vật tư vừa thêm; N10 — cập nhật baseline ở S15 hỏi xác nhận bằng hộp "Cập nhật baseline" [Hủy] [Chốt lại], Esc = Hủy; N2 — chip trạng thái thẻ việc sang mép phải; O-3 — tìm vật tư không cần gõ dấu (GIẢM tìm thấy "giảm chấn"); O1 — quét file mẫu mồ côi lúc mở app (chỉ ghi log, không chặn mở app); O2 — đợt mẫu không có hàm tạo ảnh thì có 0 ảnh giữ chỗ (không tạo dòng Photo trỏ file chưa tồn tại).
- **Test:** build 0/0, format đạt, xUnit 13/13 (2 cũ + 11 mới O-3/N6/N5/O2/O1), SmokeTest 263/263, DashboardWebProbe 27/27, WpfSmokeTest build 0/0 (23 check — 16 cũ + 7 mới N2/N5/N6/N7/N8/N9/N10, chạy thật lần đầu trên CI bản này). Kiểm thử độc lập kết luận ĐẠT (việc id 84). Workflow thêm bước `dotnet test` cho tests/TaskTrackerPro.Tests vào job quality-gate (chạy thật trên CI Windows, test đỏ làm đỏ cả lượt CI).
- **HUONG-DAN:** thêm mục "Vòng polish giao diện (mới ở v2.0.2)"; số màn hình vẫn 16 (S0–S15).

## ĐÃ SỬA ở 2.0.1 (08/12/2026 — vòng polish Dashboard S7 + Web S0, không tính năng mới)

- **Vòng polish Dashboard S7 (việc id 72):** style ChartCard cho 6 thẻ (hover đổi viền #2A2F3F → #3A415A; nhấn đổi nền về #0F1117 + viền #3A415A); chữ đỏ "· Quá hạn N" trong BĐ5 dùng màu chữ riêng #F87171 (tương phản 5,74:1 trên nền thẻ, ≥ 4,5:1; tô cột BĐ2 giữ #EF4444); 6 thẻ + dòng BĐ4/BĐ5 nhận focus (TabIndex theo thứ tự đọc) + Enter/Space mở đúng drill-down; mốc "chờ quá 3 ngày" ghi thêm chữ "quá 3 ngày" (không chỉ màu); nhãn trục 12px → 13px, chỉ còn tên danh mục; responsive dưới ~900px xếp 1 cột; mỗi thẻ thêm 1 dòng tóm tắt con số chính dưới tiêu đề; tooltip nút "Thử lại" đổi thành "Tải lại toàn bộ Dashboard"; sửa tài liệu V1.2-3 cho khớp code (không có trạng thái "Đang tải…" riêng).
- **Vòng polish Web S0 (việc id 75):** áp bản Hallmark đã sửa F-H1 (styles.css nhúng sẵn tokens/base, tự chứa đủ token) + 2 sửa P1 của Unslop: 3 ô thống kê `<button>` → `<div>` (hết nút chết); tab "Chi tiết việc" mờ (opacity 0,45) khi chưa chọn việc; chữ đỏ quá hạn dùng token bad của Hallmark (--color-bad, tương phản 6,15:1 trên nền thẻ — KHÔNG dùng #F87171 trên Web). Sloplint --kept clean 0 FAIL / 0 REFLEX / 0 WARN; render jsdom qua WebApi thật 14/14 PASS (S0 đủ 8 việc, bấm "Bắt đầu" đổi trạng thái thật, 0 lỗi JS).
- **Test:** SmokeTest 263/263, DashboardWebProbe 27/27, WpfSmokeTest build 0/0 (16 check — lần đầu 2 check mới S7 chạy thật trên CI bản này). Kiểm thử độc lập kết luận ĐẠT cho cả 2 vòng (việc id 76 cho S7, việc id 77 cho S0).
- **HUONG-DAN:** thêm mục "Vòng polish giao diện (mới ở v2.0.1)"; số màn hình vẫn 16 (S0–S15).

## ĐÃ SỬA ở 2.0.0 (08/12/2026 — V2 báo giá / hợp đồng pha 1)

- **V2 báo giá/hợp đồng pha 1 (QuoteService + ContractService + BomService + GanttService + 5 màn S11–S15):** báo giá BG-000001 (VAT mặc định 10%, hiệu lực 30 ngày, đặt cọc 50%), pipeline bán hàng 5 cột kéo-thả, soạn báo giá 4 nhóm thu gọn + tự lưu nháp + xuất PDF (viết tay) / Excel (ClosedXML đã có), BOM với % hao hụt mặc định theo nhóm vật tư (Gỗ 10, Phụ kiện 0, Sơn 4, Keo 5 TẠM, Điện nước 5 TẠM, Khác 0), hợp đồng HD-000001 (tối đa 1/báo giá, lịch thanh toán theo đợt), Gantt 2 thanh kế hoạch/thực tế + cờ Trễ 10 điểm phần trăm, tạo dự án từ báo giá duyệt trong 1 transaction + tự sinh phiếu XK, nghiệm thu trong app + biên bản PDF, mẫu dự án 5 bước. Sidebar 11 mục; Web chỉ xem; quyền báo giá/hợp đồng/BOM chỉ Quản lý/Admin.
- **Đổi quy tắc "Cần mua" (quyết Giám đốc 08/12, theo V2-4):** hiện cả thiếu một phần với số còn thiếu = tổng cần − tồn; chỉ loại khi tồn ≥ tổng cần (trước đây bỏ qua mọi vật tư còn tồn > 0).
- **Sửa F1 + F2 + Q1 theo kiểm thử độc lập V2:** F1 — nhóm (1) của S12 vẽ thêm lịch sử đổi trạng thái + thông tin công ty; F2 — bỏ "+ 1" ở 5 chỗ hiện số đợt (DB lưu Order 1-based); Q1 — nhân bản báo giá sao y cả BOM, ánh xạ lại theo hạng mục mới.
- **Test:** SmokeTest 263/263 (mục 17 V2: +103 check), DashboardWebProbe 27/27, WpfSmokeTest build 0/0 (14 check, gồm 5 check màn V2 + 2 check mới F1/F2 — chạy thật lần đầu trên CI bản này). Kiểm thử độc lập kết luận ĐẠT sau kiểm lại nhanh (§8 báo cáo V2), probe độc lập 57/57.
- **HUONG-DAN (D1):** thêm mục Kho (V1.3) + mục Báo giá/Hợp đồng (V2); số màn hình 16 (S0–S15).

## ĐÃ SỬA ở 1.3.0 (07/12/2026 — kho pha 1: danh mục + phiếu nhập/xuất + tồn tự động)

- **V1.3 kho pha 1 (InventoryService.cs + 3 màn S8/S9/S10):** danh mục vật tư, phiếu nhập/xuất NK-/XK-000001, tồn tự động = Tồn đầu + nhập − xuất, cảnh báo 2 mức, chặn cứng xuất quá tồn, import Excel danh mục (ClosedXML 0.105.0, LICENSE MIT đã kiểm chứng), khối "Cần mua", nút "Kiểm tra kho" ở S3, BĐ6 đổi drill-down sang S8, kho trên Web chỉ xem.
- **Sửa F1 + F2 theo kiểm thử độc lập (chỉ đổi hiển thị):** F1 — ẩn cả 2 nút "+ Tạo phiếu" ở S9 khi không phải Quản lý; F2 — ẩn nút "Xóa" trong hộp chi tiết vật tư khi vật tư đã dùng, hiện đúng câu "Đã có phiếu/báo thiếu gắn vào — không xóa được."
- **Test:** SmokeTest 157/157 (mục 16 V1.3: +46 check), DashboardWebProbe 27/27, WpfSmokeTest build 0/0 (+2 check khởi tạo S8/S10 với dữ liệu thật — chạy thật lần đầu trên CI bản này).
- Kiểm thử độc lập kết luận ĐẠT sau khi kiểm lại nhanh F1/F2 (việc id 48).

## ĐÃ SỬA ở 1.2.2 (07/12/2026 — sửa triệt để crash khi mở app)

- **Sửa lỗi gốc (ViewHelper.cs, đúng 1 dòng xóa):** bỏ biến chết `header` — dòng
  `new StackPanel { Children = { left } }` đã gán `left` làm con của `header`, rồi
  `top.Children.Add(left)` gán lại `left` cho `top` → InvalidOperationException
  "already the logical child" mỗi khi TodayView có việc để hiện. Lỗi có từ 1.0.0.
- **Phòng thủ NRE thoáng qua (MainWindow.xaml.cs):** `RefreshUserPicker()` kiểm tra
  null (UserPicker / AppState.Tasks) rồi mới gán ItemsSource — nếu null thì ghi log
  rõ bên nào null và bỏ qua chọn người dùng, app vẫn mở.
- **Test hồi quy mới `tests/WpfSmokeTest/` (5 check):** TaskRow + TodayView.Refresh +
  MainWindow ctor với việc thật ở cả 4 nhóm (quá hạn / hôm nay / sắp tới / chờ
  nghiệm thu). Chỉ chạy thật trên Windows (CI).
- **CI Verify:** thêm bước chạy WpfSmokeTest + mở app thật 15 giây sau khi cài
  (không chỉ --selfcheck) rồi mới gỡ — lần chạy thật đầu tiên của WpfSmokeTest
  là CI bản này; nếu bước đó đỏ thì dừng đóng gói.
- Kiểm thử độc lập kết luận ĐẠT (build 0/0, WpfSmokeTest build 0/0, SmokeTest
  111/111, DashboardWebProbe 27/27, quét lại toàn bộ Views sạch).
- Ghi nhận để vòng sau (không chặn 1.2.2): N2 `DockPanel.SetDock` thừa trong
  TaskRow (tạo 1 chip rồi bỏ, có từ 1.0.0, không crash) — sửa ở vòng polish sau.

## ĐÃ SỬA ở 1.2.1 (06/12/2026 — sửa ghi log để chẩn đoán crash khi mở app)

- **Chỉ sửa ghi log khởi động (1 file App.xaml.cs):** thêm `FormatExceptionChain`
  ghi toàn bộ chuỗi lỗi (tên type đầy đủ + message + stack trace từng cấp, cắt
  ở cấp 10) và nối vào cả 4 chỗ ghi log (UnhandledException,
  DispatcherUnhandledException, catch StartApp, catch selfcheck). Trước đây chỉ
  ghi message + stack của lỗi ngoài nên 3 lần crash trên máy thật (04/12, 06/12
  10:44, 06/12 14:48 — TargetInvocationException khi tạo MainWindow) đều không
  cho biết nguyên nhân thật. Không đổi hành vi nào khác ngoài nội dung log.
- Kiểm thử độc lập kiểm nhanh kết luận ĐẠT (build 0/0, SmokeTest 111/111,
  DashboardWebProbe 27/27, chương trình mẫu trích nguyên văn 9/9).
- Bản này để Trần chạy lại lấy log chẩn đoán lỗi gốc; sửa crash thật làm sau
  khi có log mới. Ghi nhận nhỏ N1 (HUONG-DAN viết "7 màn") đã sửa thành "8 màn"
  ở bản này.

## ĐÃ SỬA ở 1.2.0 (06/12/2026 — V1.2 Dashboard)

- **Mới: màn Dashboard S7** — 6 biểu đồ cố định + bộ lọc chung + drill-down +
  nút "Xuất báo cáo (in/PDF)" + gói polish P-1..P-8 cho S0–S7 + Dashboard trên
  Web điện thoại. Thư viện biểu đồ OxyPlot.Wpf 2.2.0 (LICENSE MIT đã kiểm chứng
  cả file LICENSE gốc lẫn .nuspec trong gói NuGet). Giữ nguyên 10 mục V1 + dữ
  liệu mẫu V1.1, không migration mới.
- Kiểm thử độc lập kết luận ĐẠT (build 0/0, SmokeTest 111/111,
  DashboardWebProbe 27/27, probe v5 27/27, hồi quy v3 43/43, v2 17/17,
  web-live 7/7).
- Ghi nhận để vòng sau (không chặn 1.2.0): O-1 chốt chặn license lúc restore
  chưa tự động (chỉ có chú thích trong csproj) — làm tự động trước vòng thêm
  gói NuGet mới; O-2 WebApi.Dispose gọi 2 lần ném lỗi — thêm cờ đã-dispose
  ở vòng sau.

## ĐÃ SỬA ở 1.1.1 (06/12/2026 — Chủ tịch báo 1.1.0 nhìn không khác 1.0.0)

- **App mở với thợ, nhóm Dữ liệu mẫu biến mất:** `StartApp` lấy `users.First()`
  trong khi `ListUsers` xếp theo Tên — DB có "An" thì app mở với "An" (Thợ),
  nhóm mẫu (chỉ Admin thấy) ẩn hoàn toàn. Sửa: `TaskService.PickDefaultUser`
  ưu tiên tài khoản Quản lý khi có; banner mẫu refresh ngay khi mở app
  (trước đây chỉ refresh khi đổi người dùng). Kiểm thử độc lập xác nhận ĐẠT
  (probe 7/7 cho PickDefaultUser, SmokeTest chạy lại 89/89 PASS).
- SmokeTest 89/89 (87 cũ + 2 check mới cho quy tắc chọn người dùng mặc định).

## ĐÃ SỬA ở 1.1.0 (trước đây là "Lỗi đã biết — sửa ở lần đóng gói sau")

- (04/12/2026, Đội Kiểm thử độc lập tìm ra trên bản v1.0.0 build d35f2d17)
  `packaging/uninstall.bat` dòng 16 trước đây xóa sai tên khóa registry gỡ cài đặt
  (`...\Uninstall\TaskTrackerPro` — khóa này KHÔNG BAO GIỜ tồn tại, Inno không
  tạo khóa theo tên app) nên sau khi chạy uninstall.bat, mục Task Tracker Pro
  vẫn còn trong Add/Remove Programs. ĐÃ SỬA ở lần đóng gói 1.1.0 này thành khóa
  đúng: `reg delete "HKCU\...\Uninstall\{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1" /f`
  (Inno luôn thêm hậu tố `_is1` vào AppId — cùng lỗi script verify lượt 8).
  Bộ gỡ chuẩn unins000.exe của Inno không bị ảnh hưởng và vẫn xóa khóa đúng cách.
