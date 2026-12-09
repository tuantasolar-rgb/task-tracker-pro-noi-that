# PHÂN TÍCH TÀI LIỆU ERP — VIỆC 99 (ĐỌC DOCX GỐC)

- **Nguồn:** `~/workspace/user/files/Quy_Tac_Nghiep_Vu_Noi_That_Kien_Tao_ERP.docx` (40.270 byte, sửa lần cuối 09/12/2026 05:10, người sửa cuối "Anh Tuan", revision 3).
- **Phương pháp trích:** python-docx 1.1.0, đọc toàn bộ body theo thứ tự (đoạn văn + bảng xen kẽ). **60 đoạn văn, 5 bảng.** Đã kiểm thêm header/footer/footnotes/endnotes qua XML thô: header "NỘI THẤT KIẾN TẠO ERP | TÀI LIỆU QUY TẮC NGHIỆP VỤ & LIÊN KẾT HỆ THỐNG", footer "Tài liệu nội bộ phục vụ rà soát & chỉnh sửa quy trình vận hành phần mềm", footnotes/endnotes trống (chỉ mẫu mặc định). Không sửa file gốc.
- **Đối chiếu:** `THIET-KE-UI-V2-15.md` (spec V2-15 đã duyệt 10:35 09/12/2026, 529 dòng), `THIET-KE-UI.md` (hồ sơ V1–V2-14, 2.430 dòng), `NGHIEN-CUU-LAI-95.md` (290 dòng), `code/src/TaskTrackerPro.Core/Models.cs` (enum Role). Mọi điểm khác đều ghi rõ nguồn file + dòng/mục.
- **Lưu ý:** tài liệu có 1 lỗi chính tả trong bảng mục đích ("Dashborad" thay vì "Dashboard") và 1 mâu thuẫn nội bộ (bảo hành §VI nói 12–24 tháng nhưng bảng tham số dòng 07 ghi "Tùy chỉnh cài đặt") — xem §7 D29.

## 1. Thông tin chung

| Mục | Nội dung |
|---|---|
| Tên tài liệu | Bản Quy tắc Nghiệp vụ & Kiến trúc Liên kết Hệ thống — Nội Thất Kiến Tạo ERP (Phần mềm Quản trị Công ty Nội thất & Tự động hóa Zalo) |
| Phiên bản | V1.0 (Bản rà soát quy trình) |
| Ngày lập | 09/12/2026 |
| Trạng thái | **Chờ phê duyệt & chỉnh sửa** |
| Phạm vi áp dụng | Toàn bộ quy trình vận hành công ty nội thất: Dashboard động → Báo giá → Hợp đồng → Kho vật tư → Thi công → Zalo Group → Tài chính Lãi/Lỗ |
| Cách chỉnh sửa | Người đọc sửa trực tiếp tỉ lệ thanh toán, ngưỡng cảnh báo lợi nhuận/tồn kho hoặc bổ sung quy tắc riêng ngay trên file Word (hoặc ghi chú vào cột cuối bảng tham số) để hệ thống cập nhật trước khi bàn giao phần mềm chính thức |

## 2. RBAC — 5 vai trò (mục I)

Nguyên tắc: phân quyền truy cập, phạm vi nhìn thấy công trình và quyền xem số liệu tài chính theo 5 vai trò phòng ban tiêu chuẩn (cài đặt tùy chọn theo quyền admin).

| Vai trò / Chức danh | Phạm vi công trình | Số liệu Tài chính / Giá vốn / Lãi-Lỗ | Quyền thao tác cốt lõi |
|---|---|---|---|
| **Giám đốc / Admin** | Toàn bộ công trình | Hiển thị đầy đủ 100% | Toàn quyền cấu hình, duyệt, chốt hợp đồng, sửa mẫu HĐ, phân quyền nhân sự |
| **Kinh doanh (Sale)** | Công trình phụ trách | Xem doanh thu báo giá (ẩn giá vốn & Lãi-Lỗ) | Lập báo giá, chốt hợp đồng, tạo phụ lục phát sinh, quản lý nhóm Zalo khách hàng |
| **Kiến trúc sư 3D** | Công trình được giao | Ẩn toàn bộ số liệu tài chính | Cập nhật tiến độ thiết kế 3D, chốt mẫu vật liệu, báo cáo hiện trường |
| **Thủ kho & Vật tư** | Toàn bộ kho xưởng | Xem giá nhập vật tư (ẩn biên lợi nhuận HĐ) | Quản lý tồn kho, lập phiếu Nhập/Xuất kho, tạo đơn đặt mua hàng (PO) |
| **Giám sát Xưởng & Thi công** | Công trình được giao | Ẩn toàn bộ số liệu tài chính | Cập nhật % thi công, phân công Kanban, gửi báo cáo tiến độ Zalo |

Nhận xét: chỉ có 2 vai trò thấy được một phần tài chính (Giám đốc thấy 100%, Sale thấy doanh thu báo giá, Thủ kho thấy giá nhập); KTS 3D và Giám sát thi công bị ẩn toàn bộ số liệu tài chính. Không có vai trò Khách hàng trong hệ thống (khách chỉ ở trong nhóm Zalo).

## 3. Sáu phân hệ (mục II)

### 3.1. Menu 1 — Tổng quan Điều hành (Executive Dashboard)

- Nhiệm vụ: trung tâm theo dõi sức khỏe doanh nghiệp theo thời gian thực, dành cho cấp quản lý và điều phối.
- Bộ lọc động đa chiều: lọc toàn bộ biểu đồ và KPI theo Công trình, Giai đoạn thi công, Kỳ báo cáo (Ngày / Tuần / Tháng / Tất cả).
- 4 thẻ KPI tổng hợp: (1) Doanh thu hợp đồng đã ký; (2) Giá trị tồn kho thực tế (kèm cảnh báo mã dưới định mức); (3) Tiến độ thi công trung bình; (4) Tổng số nhóm Zalo dự án đang vận hành.
- Biểu đồ & cảnh báo vận hành: so sánh tiến độ Thực tế vs Kế hoạch từng dự án; biểu đồ phân bổ trạng thái công trình; danh sách đầu việc trễ hạn; dòng nhật ký thông báo Zalo mới nhất.

### 3.2. Menu 2 — Báo giá & Hợp đồng (Sales & Contract Studio)

Gồm 3 hạng mục con liên kết chặt chẽ với Kho vật tư và Tài chính.

**2.1. Báo giá (Quotations)**
- Lập dự toán chi phí nội thất gửi khách (mẫu báo giá theo mẫu công ty); kiểm soát tình trạng vật tư trước khi chốt ký. Khi tạo báo giá hiển thị thêm phần tình trạng trong kho, nhưng khi xuất PDF báo giá thì phần này bị ẩn; có lựa chọn ẩn/hiện các hạng mục khi xuất báo giá.
- Nhập liệu gợi ý trực tiếp từ Kho: thêm dòng sản phẩm mới, gõ tên → hệ thống tự gợi ý vật tư đang có trong Kho (hiển thị Mã VT, ĐVT, Tồn khả dụng, Đơn giá đề xuất). Chọn gợi ý sẽ gắn liên kết mã kho; vẫn cho nhập tự do các hạng mục sản xuất riêng ngoài kho.
- Tính toán tự động: Thành tiền từng dòng (Khối lượng × Đơn giá) → Trừ Chiết khấu (%) → Cộng Thuế VAT (%) → Tổng giá trị thanh toán.
- **Trạng thái báo giá chuẩn: chỉ gồm 2 trạng thái: [Báo giá] và [Chốt hợp đồng].**
- Chế độ giữ chỗ vật tư: giữ chỗ tạm thời lượng vật tư trong kho cho báo giá đang đàm phán để tránh xuất nhầm sang công trình khác.

**2.2. Hợp đồng Tự động (Contracts)**
- Tự động soạn thảo văn bản pháp lý, quản lý tiến độ thanh toán, in ấn hợp đồng.
- Cơ chế sinh hợp đồng tự động: ngay khi báo giá chuyển sang [Chốt hợp đồng], hệ thống tự tạo mã hợp đồng (`HDNT-...`) dựa trên Mẫu Hợp đồng chuẩn/mẫu hợp đồng có sẵn được thêm vào làm mẫu (tùy chỉnh điều khoản chung toàn công ty hoặc chỉnh riêng từng hợp đồng; tự động thay đổi thông tin liên quan khi chọn báo giá để làm hợp đồng).
- Tự động hóa nội dung & thanh toán: tự quy đổi tổng tiền sang Bằng chữ tiếng Việt; xuất bảng phụ lục khối lượng; chia Lịch thanh toán 3 đợt (mặc định: Đợt 1 Tạm ứng 40% – Đợt 2 Giao hàng tại xưởng 40% – Đợt 3 Nghiệm thu bàn giao 20%).
- Xuất bản in & Thu tiền: xem trước bản in chuẩn khổ A4 / Xuất PDF; nút xác nhận [Đã thu tiền] từng đợt để cập nhật dòng tiền thực tế.

**2.3. Phụ lục Phát sinh (Change Orders)**
- Quản lý hạng mục khách yêu cầu làm thêm hoặc điều chỉnh sau khi đã ký hợp đồng chính.
- Quy tắc liên kết: khi phụ lục được duyệt, giá trị phát sinh (tăng hoặc giảm) tự động cộng dồn vào Doanh thu thực tế của dự án trên bảng Lãi/Lỗ và đẩy thông báo xác nhận lên nhóm Zalo dự án.

### 3.3. Menu 3 — Kho vận & Vật tư Xưởng (Inventory & Procurement)

**3.1. Danh mục Tồn kho**
- Theo dõi lượng ván gỗ công nghiệp (MDF An Cường, Acrylic, Veneer...) và phụ kiện (bản lề Blum, ray trượt Hafele, chỉ PVC...).
- Công thức tồn kho chuẩn: **Tồn cuối = Tồn đầu + Tổng Nhập − Tổng Xuất** | **Tồn khả dụng = Tồn cuối − Đang giữ chỗ cho Báo giá**.
- Cảnh báo chạm định mức: tự động tô đỏ + bật huy hiệu cảnh báo khi **Tồn cuối ≤ Định mức tồn kho tối thiểu**.

**3.2. Phiếu Nhập / Xuất Kho (PNK / PXK)**
- Lưu vết toàn bộ giao dịch nhập hàng từ nhà cung cấp và xuất vật tư cho từng công trình.
- Quy tắc hạch toán giá vốn: **mỗi phiếu xuất kho bắt buộc gắn với Tên công trình cụ thể** để hệ thống tự cộng vào Chi phí vật tư thực tế của công trình đó.

**3.3. Đề xuất Mua hàng (PO)**
- Tự động tổng hợp các mã vật tư có **Tồn khả dụng < Nhu cầu báo giá** để tạo đơn đặt hàng gửi nhà cung cấp.

### 3.4. Menu 4 — Thi công & Tiến độ 1Office (Construction & Task Management)

Lưu ý: tên menu ghi rõ "1Office" — tài liệu lấy 1Office làm mẫu cho phân hệ này.

**4.1. Tiến độ Công trình**
- Theo dõi tiến độ từng hạng mục lớn qua **5 giai đoạn chuẩn: Đo đạc/Khảo sát → Sản xuất/Gia công → Vận chuyển → Lắp đặt → Nghiệm thu bàn giao**.
- Chức năng điều hành: tự thêm hạng mục công việc, cập nhật % hoàn thành trực tiếp, gán tổ đội thi công (Tổ Mộc, Tổ Đá, Tổ Điện LED), cảnh báo hạn bàn giao.

**4.2. Báo cáo Tiến độ Hiện trường**
- Chuẩn hóa báo cáo cuối ngày của giám sát xưởng và giám sát công trình.
- Cấu trúc mẫu báo cáo: Công trình → Khối lượng hoàn thành hôm nay → Kế hoạch ngày mai → Vướng mắc / Tồn đọng & Giải pháp xử lý → Đánh giá tiến độ (Đúng hạn / Nguy cơ trễ / Trễ hạn).

**4.3. Bảng Công việc**
- Chia nhỏ đầu việc cho từng nhân sự (Sale, KTS, Thợ) theo cột trạng thái (**Chờ duyệt → Đang làm → Hoàn thành**), gắn mức độ ưu tiên và nút Nhắc việc Zalo 1 chạm.

### 3.5. Menu 5 — Zalo Group Hub (Tự động hóa Giao tiếp & Nhắc việc)

- Nhiệm vụ: kết nối thông tin xuyên suốt giữa Nội bộ (Sale – KTS – Xưởng – Thợ) và Chủ đầu tư trên từng nhóm Zalo riêng biệt của dự án.
- Quản lý Nhóm Zalo Dự án: **tự động đặt tên theo quy chuẩn `[CT-2026] Tên dự án - Tên KH`**, phân quyền thành viên trong nhóm theo đúng vai trò.
- Bot Nhắc việc Tự động: quét toàn hệ thống tìm đầu việc sắp đến hạn hoặc quá hạn, tự động gửi tin nhắn nhắc đúng **@Tên_người_phụ_trách** vào đúng nhóm dự án.
- Mẫu gửi nhanh 1 chạm (5 mẫu): Báo lịch đo đạc; báo xe xuất xưởng giao hàng; nhắc thanh toán theo đợt; gửi tóm tắt hợp đồng; báo cáo tiến độ cuối ngày.
- **Cấu hình Webhook kết nối thật:** nhập URL Webhook (n8n, Make.com, Google Apps Script hoặc Zalo OA/ZCA) để **đẩy dữ liệu JSON ra Zalo thật**.

### 3.6. Menu 6 — Tài chính P&L & Bảo hành (Finance & After-Sales)

- Nhiệm vụ: kiểm soát biên lợi nhuận thực tế từng công trình và chăm sóc khách hàng sau bàn giao.
- Quy tắc tính Lãi/Lỗ Dự án (Project P&L): Tổng Doanh thu = Giá trị Hợp đồng chính + Phụ lục phát sinh đã duyệt. Tổng Giá vốn = Chi phí Vật tư từ Phiếu xuất kho + Chi phí Nhân công thi công. Lợi nhuận gộp = Tổng Doanh thu − Tổng Giá vốn. **Tự động cảnh báo khi biên lợi nhuận gộp < 22%.**
- Bảo hành & Bảo trì định kỳ: lưu ngày nghiệm thu bàn giao, **thời hạn bảo hành (12–24 tháng)** và nút gửi tin nhắn Zalo nhắc lịch bảo trì định kỳ cho khách hàng cũ.

## 4. Luồng dữ liệu end-to-end (mục III)

| Giai đoạn | Hành động của người dùng | Tác động tự động sang các phân hệ liên quan |
|---|---|---|
| **1. Lập Báo giá** | Gõ tên sản phẩm khi thêm dòng báo giá | Truy vấn trực tiếp [Kho Vật Tư], hiển thị gợi ý mã hàng, tồn khả dụng và đơn giá. Tính tự động chiết khấu, VAT và kiểm tra cảnh báo nếu tồn kho không đủ. |
| **2. Chốt Hợp đồng (chuỗi 5 bước)** | Chuyển trạng thái sang [Chốt hợp đồng] hoặc bấm nút Chốt HĐ | **Bước 1 [Hợp đồng]:** tự soạn Hợp đồng A4 theo mẫu, đọc tiền thành chữ, chia 3 đợt thanh toán. **Bước 2 [Kho xưởng]:** tự lập Phiếu Xuất Kho (PXK) trừ tồn các mã vật tư liên kết. **Bước 3 [Thi công]:** khởi tạo hạng mục thi công trên bảng Tiến độ công trình. **Bước 4 [Công việc]:** sinh các đầu việc chuẩn bị sản xuất & lắp đặt trên Kanban. **Bước 5 [Zalo Hub]:** tự tạo Nhóm Zalo Dự án, thêm Sale/KTS/Xưởng/KH & gửi tin chào mừng. |
| **3. Thi công & Phát sinh** | Cập nhật % tiến độ / Gửi báo cáo / Duyệt Phụ lục phát sinh | Báo cáo hiện trường & % tiến độ được định dạng chuẩn và bắn thẳng vào [Nhóm Zalo Dự án]. Phụ lục phát sinh được duyệt tự cộng vào Doanh thu trên bảng [Tài chính P&L]. |
| **4. Thu tiền & Bàn giao** | Xác nhận [Đã thu tiền] các đợt / Hoàn thành 100% thi công | Cập nhật dòng tiền thực thu, đối trừ giá vốn xuất kho để chốt Lợi nhuận gộp thực tế. Chuyển công trình sang danh sách [Bảo hành & Bảo trì] để nhắc lịch chăm sóc định kỳ. |

Điều kiện chuyển bước (đọc từ tài liệu):
- Báo giá → Hợp đồng: báo giá chuyển sang trạng thái [Chốt hợp đồng] (người dùng chuyển trạng thái hoặc bấm nút Chốt HĐ).
- Hợp đồng → Thi công: chuỗi 5 bước ở giai đoạn 2 chạy tự động ngay khi chốt (không có bước xác nhận tay nào được ghi).
- Thi công → Thu tiền/Bàn giao: xác nhận [Đã thu tiền] từng đợt + thi công đạt 100%.
- Dữ liệu sinh ra ở mỗi bước: gợi ý kho + tính toán báo giá (bước 1); hợp đồng A4 + PXK + hạng mục thi công + đầu việc Kanban + nhóm Zalo + tin chào mừng (bước 2); báo cáo hiện trường định dạng chuẩn + doanh thu phát sinh (bước 3); dòng tiền thực thu + lợi nhuận gộp thực tế + hồ sơ bảo hành (bước 4).

## 5. Bảng 8 tham số cần xác nhận (mục IV) + mọi quy tắc khác trong tài liệu

### 5.1. Bảng tham số (nguyên văn, cột "Điều chỉnh của Công ty" đang để trống)

| STT | Tên tham số / Quy tắc nghiệp vụ | Giá trị mặc định hiện tại |
|---|---|---|
| 01 | Tỷ lệ chia các đợt thanh toán Hợp đồng mặc định | Đợt 1: 40% — Đợt 2: 40% — Đợt 3: 20% |
| 02 | Thuế suất VAT mặc định trên Báo giá & Hợp đồng | 8% (hoặc 10% tùy chọn) |
| 03 | Thời điểm trừ tồn kho vật tư liên kết | Khi lập phiếu xuất kho |
| 04 | Ngưỡng cảnh báo Biên lợi nhuận gộp tối thiểu | Dưới 22% sẽ bật cảnh báo đỏ (có thể tùy chỉnh) |
| 05 | Cấu trúc đặt tên Nhóm Zalo Dự án tự động | `[CT-2026] Tên dự án - Tên khách hàng` |
| 06 | Giờ quét nhắc việc tự động hàng ngày trên Zalo | 17:30 hàng ngày (và trước hạn 24h) |
| 07 | Thời hạn bảo hành nội thất mặc định sau bàn giao | Tùy chỉnh cài đặt |
| 08 | Yêu cầu bổ sung quy tắc / biểu mẫu riêng khác | Chưa có |

### 5.2. Mọi quy tắc/tham số khác rải rác trong tài liệu

| # | Quy tắc | Giá trị | Nguồn trong docx |
|---|---|---|---|
| R-a | Công thức tính tiền từng dòng báo giá | Thành tiền = Khối lượng × Đơn giá → trừ Chiết khấu (%) → cộng VAT (%) → Tổng thanh toán | §II.2.1 |
| R-b | Công thức tồn kho | Tồn cuối = Tồn đầu + Tổng Nhập − Tổng Xuất; Tồn khả dụng = Tồn cuối − Đang giữ chỗ cho Báo giá | §II.3.1 |
| R-c | Ngưỡng cảnh báo tồn kho | Tồn cuối ≤ Định mức tồn kho tối thiểu → tô đỏ + huy hiệu cảnh báo | §II.3.1 |
| R-d | Điều kiện tạo PO tự động | Mã vật tư có Tồn khả dụng < Nhu cầu báo giá → tổng hợp thành đơn đặt hàng | §II.3.3 |
| R-e | Công thức P&L | Doanh thu = HĐ chính + Phụ lục phát sinh đã duyệt; Giá vốn = Vật tư từ PXK + Nhân công thi công; Lợi nhuận gộp = Doanh thu − Giá vốn; cảnh báo khi biên < 22% | §II.6 |
| R-f | 5 giai đoạn thi công chuẩn | Đo đạc/Khảo sát → Sản xuất/Gia công → Vận chuyển → Lắp đặt → Nghiệm thu bàn giao | §II.4.1 |
| R-g | 3 cột trạng thái bảng công việc | Chờ duyệt → Đang làm → Hoàn thành | §II.4.3 |
| R-h | Cấu trúc báo cáo hiện trường | Công trình → Khối lượng hoàn thành hôm nay → Kế hoạch ngày mai → Vướng mắc/Tồn đọng & Giải pháp → Đánh giá tiến độ (Đúng hạn / Nguy cơ trễ / Trễ hạn) | §II.4.2 |
| R-i | Mã hợp đồng tự sinh | `HDNT-...` (mẫu: HD + NT + số chạy) | §II.2.2 |
| R-j | Quy tắc hạch toán giá vốn | Mỗi PXK bắt buộc gắn Tên công trình cụ thể | §II.3.2 |
| R-k | Nhắc việc Zalo | Quét toàn hệ thống, gửi đúng @Tên_người_phụ_trách vào đúng nhóm dự án; quét 17:30 hằng ngày và trước hạn 24h | §II.5 + bảng tham số 06 |
| R-l | Bảo hành | Thời hạn 12–24 tháng (mâu thuẫn nội bộ: bảng tham số dòng 07 ghi "Tùy chỉnh cài đặt" — xem §7 D29) | §II.6 + bảng tham số 07 |
| R-m | Ẩn/hiện khi xuất PDF báo giá | Tình trạng kho trong báo giá bị ẩn khi xuất PDF; có lựa chọn ẩn/hiện các hạng mục khi xuất | §II.2.1 |
| R-n | Giữ chỗ vật tư | Giữ tạm thời lượng vật tư trong kho cho báo giá đang đàm phán | §II.2.1 |
| R-o | Phân quyền xem tài chính | Giám đốc 100%; Sale chỉ doanh thu báo giá; Thủ kho chỉ giá nhập; KTS 3D + Giám sát thi công ẩn toàn bộ | §I |
| R-p | Tổ đội thi công | Tổ Mộc, Tổ Đá, Tổ Điện LED (gán theo hạng mục) | §II.4.1 |
| R-q | Vật tư ví dụ | MDF An Cường, Acrylic, Veneer; bản lề Blum, ray trượt Hafele, chỉ PVC | §II.3.1 |

## 6. Trạng thái báo giá, KPI, quy tắc Zalo, bảo hành, tài chính P&L (tóm tắt có đối chiếu nhanh)

- **Trạng thái báo giá:** chỉ 2 trạng thái — **[Báo giá]** và **[Chốt hợp đồng]**. Không có trạng thái Nháp/Đã gửi/Từ chối/Hết hạn; không có trạng thái thu hồi. (Đối chiếu chi tiết §7 D5.)
- **KPI Dashboard:** 4 thẻ — Doanh thu hợp đồng đã ký; **Giá trị tồn kho thực tế** (kèm cảnh báo mã dưới định mức); Tiến độ thi công trung bình; Tổng số nhóm Zalo dự án đang vận hành. (Đối chiếu §7 D6.)
- **Quy tắc Zalo:** tự tạo nhóm khi chốt hợp đồng (chuỗi 5 bước, bước 5); tên nhóm `[CT-2026] Tên dự án - Tên khách hàng`; phân quyền thành viên theo vai trò; bot quét nhắc 17:30 + trước hạn 24h, nhắc đúng @người phụ trách; 5 mẫu gửi nhanh 1 chạm; **webhook đẩy JSON ra Zalo thật** (n8n / Make.com / Google Apps Script / Zalo OA/ZCA). (Đối chiếu §7 D4, D8, D25.)
- **Bảo hành:** lưu ngày nghiệm thu bàn giao; thời hạn 12–24 tháng (nhưng bảng tham số dòng 07 ghi "Tùy chỉnh cài đặt"); nút gửi tin Zalo nhắc lịch bảo trì định kỳ cho khách cũ. (Đối chiếu §7 D16, D29.)
- **Tài chính P&L:** module đầy đủ ngay từ đầu — doanh thu (HĐ chính + phụ lục đã duyệt), giá vốn (vật tư PXK + nhân công), lợi nhuận gộp, cảnh báo biên < 22%. (Đối chiếu §7 D15.)

## 7. Mọi điểm KHÁC với quyết định đã duyệt của Task Tracker Pro

Quy tắc: **không tự ý ghi đè quyết định đã duyệt** — mỗi điểm dưới đây ghi rõ tài liệu nói gì / TTP đã duyệt nói gì / nguồn, để Chủ tịch chốt. 8 điểm đã biết (D1–D8) đã kiểm chứng lại bằng file; D9–D29 là điểm khác tìm thêm được.

### 7.1. Tám điểm khác đã biết (đã kiểm chứng lại)

| # | Điểm khác | Tài liệu ERP nói | TTP đã duyệt nói | Nguồn TTP |
|---|---|---|---|---|
| D1 | Đợt thanh toán | 3 đợt: 40% tạm ứng – 40% giao hàng tại xưởng – 20% nghiệm thu bàn giao | 2 đợt: **đặt cọc 50% khi ký + 50% khi nghiệm thu**; không ghi sẵn tỉ lệ cố định trong S14 — tỉ lệ lấy từ % đặt cọc đã nhập trong báo giá | `THIET-KE-UI.md` mục V2-3 (sửa theo quyết Giám đốc 08/12) + mục S14 "Lịch thanh toán sinh từ điều khoản báo giá"; `THIET-KE-UI-V2-15.md` §Nợ cũ |
| D2 | VAT mặc định | **8%** (hoặc 10% tùy chọn) | **VAT mặc định 10%**, sửa được từng báo giá | `THIET-KE-UI.md` mục V2-3; `THIET-KE-UI-V2-15.md` §Nợ cũ + §E |
| D3 | Giờ quét nhắc | **17:30 hằng ngày** (và trước hạn 24h), gửi tin Zalo thật vào nhóm dự án | **R1 07:00 hằng ngày**, 1 lần/việc/ngày, chỉ thông báo trong app (không gửi Zalo thật); R2–R5 kèm theo; Zalo OA/ZNS là tầng trả phí, bước sau | `THIET-KE-UI-V2-15.md` §D1 (bảng R1–R5); `NGHIEN-CUU-LAI-95.md` §4 hạng 2 (F1) |
| D4 | Tạo nhóm Zalo | **Tự tạo nhóm Zalo Dự án khi ký hợp đồng** (bước 5 trong chuỗi 5 bước), thêm Sale/KTS/Xưởng/KH + gửi tin chào mừng | **Không tự tạo nhóm khi ký hợp đồng** — nhóm tạo tay bằng nút "+ Tạo Nhóm Zalo Dự Án Mới" trong S16; sau khi tạo, nhóm mới chỉ có 1 thành viên là khách hàng | `THIET-KE-UI.md` mục V2-14 (tạo nhóm mới, hộp thoại); `THIET-KE-UI-V2-15.md` §S16 |
| D5 | Trạng thái báo giá | Chỉ **2 trạng thái: [Báo giá] và [Chốt hợp đồng]** | **5 trạng thái: Nháp → Đã gửi → Duyệt (Khách duyệt) / Từ chối / Hết hạn** (tự chuyển Hết hạn khi quá ngày hiệu lực lúc mở màn; Duyệt/Từ chối/Hết hạn là trạng thái cuối) | `THIET-KE-UI.md` dòng 1291, 1419–1428 (mục V2-2/V2-3) |
| D6 | KPI "giá trị tồn kho" | KPI Dashboard: **Giá trị tồn kho thực tế** (tiền) kèm cảnh báo mã dưới định mức | **Đã BỎ HẲN "giá trị tồn kho" khỏi thẻ KPI** — KPI 3 S7 là **"Vật tư dưới định mức"** (đếm số mã, không phải tiền). Lý do ghi trong thiết kế: ước lượng sai lệch (đơn giá nhập không phản ánh đúng giá trị) | `THIET-KE-UI.md` dòng 2040–2041 ("BỎ HẲN giá trị tồn kho khỏi thẻ"), dòng 1222 ("Không giá trị tồn kho (tiền) — pha 2 (V2.1)"), dòng 2331–2335 (KPI 3); `NGHIEN-CUU-LAI-95.md` §4 F12 |
| D7 | Số vai trò | **5 vai trò:** Giám đốc/Admin, Kinh doanh (Sale), Kiến trúc sư 3D, Thủ kho & Vật tư, Giám sát Xưởng & Thi công | **3 vai trò:** `QuanLy` (Quản lý/Admin), `GiamSat`, `Tho` — không có Sale, KTS 3D, Thủ kho riêng | `code/src/TaskTrackerPro.Core/Models.cs:115` (`enum Role { QuanLy = 0, GiamSat = 1, Tho = 2 }`); `THIET-KE-UI.md` dòng 2109, 2372 (quyền xem theo vai trò) |
| D8 | Webhook / Zalo thật | **Cấu hình Webhook đẩy dữ liệu JSON ra Zalo thật** (n8n, Make.com, Google Apps Script, Zalo OA/ZCA) | **S16 chỉ giao diện — không gửi thật, không webhook/bot**; "Gửi" = "Soạn" (sao chép tay sang Zalo); Zalo thật là **OA/ZNS trả phí, V2.1+** | `THIET-KE-UI-V2-15.md` §S16 ("chỉ giao diện — không gửi thật, không webhook/bot"); §D1 ("Zalo OA/ZNS là tầng trả phí, bước sau"); `NGHIEN-CUU-LAI-95.md` Đợt 6 (GMF/ZNS trả phí) |

### 7.2. Điểm khác tìm thêm được

| # | Điểm khác | Tài liệu ERP nói | TTP đã duyệt nói | Nguồn TTP |
|---|---|---|---|---|
| D9 | Giữ chỗ vật tư cho báo giá | **Có chế độ giữ chỗ tạm thời** lượng vật tư trong kho cho báo giá đang đàm phán, tránh xuất nhầm sang công trình khác | **Không có tính năng giữ chỗ** — TTP không có khái niệm giữ chỗ vật tư (tìm "giữ chỗ" trong `THIET-KE-UI.md` chỉ ra ảnh giữ chỗ mẫu và hạn việc, không có giữ chỗ kho) | `THIET-KE-UI.md` (grep "giữ chỗ" 0 kết quả về kho) |
| D10 | Tồn khả dụng | **Tồn khả dụng = Tồn cuối − Đang giữ chỗ cho Báo giá** (dùng cho gợi ý kho, cảnh báo, PO) | **Không có khái niệm "tồn khả dụng"** (grep 0 kết quả) — TTP chỉ có Tồn cuối = Tồn đầu + Nhập − Xuất và "Cần mua" = tổng cần − tồn | `THIET-KE-UI.md` (grep "khả dụng" 0 kết quả) |
| D11 | Gợi ý kho + tình trạng kho trong báo giá | Gõ tên sản phẩm → **gợi ý vật tư từ Kho** (Mã VT, ĐVT, Tồn khả dụng, Đơn giá đề xuất); **hiện tình trạng kho khi tạo báo giá, ẩn khi xuất PDF**; lựa chọn **ẩn/hiện hạng mục khi xuất** | **Không có** gợi ý kho trong S12, không hiện tình trạng kho trong báo giá, không có lựa chọn ẩn/hiện hạng mục khi xuất PDF — S12 soạn hạng mục theo nhóm, tự nhập; BOM (S13) mới nối kho thành nhu cầu mua | `THIET-KE-UI.md` mục V2-2/V2-5 (S12, S13); grep "gợi ý.*kho", "tình trạng kho" 0 kết quả |
| D12 | Soạn hợp đồng tự động | **Tự soạn Hợp đồng A4 theo mẫu** ngay khi chốt; **tự quy đổi tổng tiền sang Bằng chữ tiếng Việt**; mã `HDNT-...` | **Không soạn văn bản hợp đồng tự động, không có "bằng chữ"** — S14 quản lý hợp đồng + lịch thanh toán + đính kèm ảnh/scan hợp đồng đã ký tay; mã tự sinh `HD-000001`; giá trị tự điền từ báo giá | `THIET-KE-UI.md` mục V2-6 (S14: tạo hợp đồng, mã `HD-000001`, đính kèm ảnh/scan); grep "bằng chữ" 0 kết quả |
| D13 | Trạng thái hợp đồng | Không ghi trạng thái hợp đồng (hợp đồng tồn tại ngay khi báo giá thành [Chốt hợp đồng]) | **3 trạng thái: Chưa ký → Đã ký → Hoàn tất thanh toán** (+ Hủy chỉ khi Chưa ký); "Đã ký" yêu cầu nhập ngày ký + đính kèm ảnh/scan | `THIET-KE-UI.md` mục V2-6 (S14) |
| D14 | Phụ lục phát sinh (Change Order) | **Có ngay**: quản lý hạng mục làm thêm/điều chỉnh sau khi ký; khi duyệt, giá trị tự cộng vào Doanh thu P&L + thông báo lên nhóm Zalo | **Để V2.1 pha 2** (chưa làm trong V2 pha 1) | `THIET-KE-UI.md` dòng 1267 ("V2.1 pha 2 (ký điện tử, change order, hạng mục tùy chọn, bảo hành)") |
| D15 | Tài chính P&L | **Có module P&L đầy đủ ngay**: doanh thu, giá vốn, lợi nhuận gộp, **cảnh báo biên < 22%** | **Chưa có P&L** — tiền theo dự án là hạng 18 (V2, chưa làm); dự toán + định biên + cảnh báo vượt là hạng 16 (V2, chưa làm); **không có ngưỡng biên lợi nhuận nào** trong TTP | `THIET-KE-UI-V2-15.md` §G (hạng 16, 18); `NGHIEN-CUU-LAI-95.md` §4 F2/F6 |
| D16 | Bảo hành & nhắc bảo trì | **Có ngay**: lưu ngày nghiệm thu, **bảo hành 12–24 tháng**, nút gửi Zalo nhắc lịch bảo trì định kỳ | **Để V2.1+** (hạng 20, F10) — V2 pha 1 chỉ làm nghiệm thu + biên bản, không làm bảo hành | `THIET-KE-UI.md` dòng 1580–1581, 1686; `THIET-KE-UI-V2-15.md` §G hạng 20; `NGHIEN-CUU-LAI-95.md` §4 F10 |
| D17 | Đề xuất mua hàng (PO) | **Tự động tổng hợp** mã có Tồn khả dụng < Nhu cầu báo giá → tạo đơn đặt hàng gửi NCC | **Để V2.1 kho** — V1.3 không có nhà cung cấp + PO; "gợi ý PO không tự tạo" (Đợt 4); phiếu nhập chỉ ghi tay NCC, không có đơn đặt mua | `THIET-KE-UI.md` dòng 962, 1219, 1679; `NGHIEN-CUU-LAI-95.md` Đợt 4 (V2.1) |
| D18 | Giai đoạn thi công | **5 giai đoạn chuẩn**: Đo đạc/Khảo sát → Sản xuất/Gia công → Vận chuyển → Lắp đặt → Nghiệm thu bàn giao | **8 giai đoạn** (Khảo sát + đo đạc · Thiết kế · Báo giá + chốt vật tư · Đặt hàng + sản xuất/xuất kho · Thi công thô · Lắp đặt nội thất gỗ · Hoàn thiện · Nghiệm thu + bàn giao), gộp hiển thị thành **4 cột Kanban** (V2-15) | `THIET-KE-UI-V2-15.md` §S2 (bảng 4 cột / 8 giai đoạn) |
| D19 | Cột trạng thái bảng công việc | **3 cột: Chờ duyệt → Đang làm → Hoàn thành** | **4 cột Kanban** (Chuẩn bị · Sản xuất · Thi công · Hoàn thiện & bàn giao), mỗi cột 2 giai đoạn, kéo-thả đổi giai đoạn | `THIET-KE-UI-V2-15.md` §S2 |
| D20 | Báo cáo hiện trường cuối ngày | **Mẫu báo cáo có cấu trúc**: Công trình → Khối lượng hoàn thành hôm nay → Kế hoạch ngày mai → Vướng mắc/Tồn đọng & Giải pháp → Đánh giá tiến độ (Đúng hạn / Nguy cơ trễ / Trễ hạn) | **Không có mẫu báo cáo hiện trường có cấu trúc** — V2-15 D3 chỉ làm **soạn–xem trước–sao chép báo cáo tiến độ Zalo** (tin nhắn); S16 có 3 mẫu nhắc cố định, không có trường "kế hoạch ngày mai" hay "vướng mắc" | `THIET-KE-UI-V2-15.md` §D3; `THIET-KE-UI.md` mục V2-14-3 (3 mẫu nhắc) |
| D21 | Mẫu gửi nhanh Zalo 1 chạm | **5 mẫu**: báo lịch đo đạc; báo xe xuất xưởng giao hàng; nhắc thanh toán theo đợt; gửi tóm tắt hợp đồng; báo cáo tiến độ cuối ngày | **3 mẫu cố định** (giữ nguyên chữ demo): "⏰ Nhắc lịch đo đạc & chốt 3D"; "🚚 Báo xuất xưởng & giao hàng"; "💰 Nhắc thanh toán theo tiến độ" — nội dung cố định, **không có placeholder** (mẫu 3 ghi cứng "đợt 2" và "100%"); không có mẫu "tóm tắt hợp đồng" hay "báo cáo tiến độ cuối ngày" riêng | `THIET-KE-UI.md` mục V2-14-3 (dòng 2209–2223) |
| D22 | Bộ lọc Dashboard | Lọc theo **Công trình, Giai đoạn thi công, Kỳ báo cáo (Ngày/Tuần/Tháng/Tất cả)** | Lọc theo **Dự án, Người làm, Khoảng ngày** + drill-down; **không có lọc theo giai đoạn thi công**, không có kỳ báo cáo Ngày/Tuần/Tháng | `THIET-KE-UI.md` dòng 739, 782 (hàng lọc S7); `THIET-KE-UI-V2-15.md` §S7 |
| D23 | Cảnh báo tồn kho | **1 ngưỡng**: Tồn cuối ≤ Định mức tối thiểu → tô đỏ + huy hiệu | **2 mức**: chip "Nguy cấp"/"Hết" (đỏ) và "Tồn thấp" (vàng); khối "Cần mua" hiện cả thiếu một phần với số còn thiếu = tổng cần − tồn | `THIET-KE-UI.md` mục V1.3 (S8); `THIET-KE-UI-V2-15.md` §S8 (U-S8-2) |
| D24 | PXK gắn với đâu (hạch toán giá vốn) | PXK bắt buộc gắn **Tên công trình cụ thể** | PXK gắn **việc thi công cụ thể** (chọn từ danh sách việc) — hạt nhỏ hơn công trình; giá vốn theo việc, không theo công trình | `THIET-KE-UI.md` dòng 1059–1065 (phiếu xuất XK gắn việc); mục V1.3 |
| D25 | Tên nhóm Zalo | `[CT-2026] Tên dự án - Tên khách hàng` (tên KH nằm trong tên nhóm) | Hộp tạo nhóm **tự điền `[CT-yyyy] {tên công trình}`** khi chọn công trình (sửa được); **tên chủ đầu tư là trường riêng**, không nằm trong tên nhóm | `THIET-KE-UI.md` dòng 2070 (VD "[CT-2026] Biệt thự Thảo Điền - A.Minh"), dòng 2159–2165 (hộp tạo nhóm) |
| D26 | Phân quyền chi tiết (ai được làm gì) | **Sale được lập báo giá, chốt hợp đồng, tạo phụ lục phát sinh, quản lý nhóm Zalo KH**; KTS 3D cập nhật tiến độ thiết kế 3D + chốt mẫu vật liệu; Thủ kho quản lý kho + PO | **S11/S12/S13/S14 chỉ Quản lý/Admin** — Giám sát/Thợ không thấy cả mục trong sidebar; kho (S8/S9/S10) thì **Giám sát cũng được nhập/xuất/sửa danh mục/import** (không có Thủ kho riêng); **không có theo dõi tiến độ thiết kế 3D hay chốt mẫu vật liệu** trong TTP | `THIET-KE-UI.md` dòng 1139–1141 (quyền kho), 1355, 1489, 1530, 2109, 2372 |
| D27 | Chuỗi 5 bước khi chốt hợp đồng | **Tự động cả 5 bước**: (1) soạn HĐ A4, (2) tự lập PXK trừ tồn, (3) khởi tạo hạng mục thi công, (4) sinh đầu việc Kanban, (5) tự tạo nhóm Zalo | **Chưa tự động**: (1) không soạn HĐ tự động (D12); (2) PXK tự sinh là **hạng 17, V2, chưa làm** (hiện tại: nút "Tạo phiếu XK" bấm tay ở S13 + "Tạo dự án" bấm tay khi báo giá Đã duyệt); (3) dự án tạo tay từ báo giá duyệt; (4) **không sinh đầu việc Kanban tự động khi chốt**; (5) không tự tạo nhóm (D4) | `THIET-KE-UI-V2-15.md` §G hạng 17 (F7); `NGHIEN-CUU-LAI-95.md` §4 F7; `THIET-KE-UI.md` mục V2-4/V2-5 |
| D28 | Menu Thi công ghi "1Office" | Tên menu là **"Thi công & Tiến độ 1Office"** — tài liệu lấy 1Office làm mẫu cho phân hệ này | TTP không lấy tên đối thủ đặt cho menu; 1Office là đối thủ đã nghiên cứu (Đợt 4/Đợt 5, nghiên cứu 95 §3) — chỉ là điểm tham chiếu khi so sánh, không phải tính năng | Tài liệu §II.4 (tiêu đề mục); `NGHIEN-CUU-LAI-95.md` §3 (1Office) |
| D29 | Mâu thuẫn nội bộ trong tài liệu | (a) Bảo hành: §II.6 nói **12–24 tháng** nhưng bảng tham số dòng 07 ghi **"Tùy chỉnh cài đặt"** — chưa chốt số. (b) VAT: bảng tham số ghi "8% (hoặc 10% tùy chọn)" — mặc định 8% nhưng cho chọn 10%, cần Chủ tịch chốt 1 số. (c) Lỗi chính tả "Dashborad" ở bảng mục đích. (d) Bảng tham số dòng 08 "Yêu cầu bổ sung" không phải tham số — chỉ là chỗ ghi chú. | — (không phải điểm khác với TTP, mà là điểm cần Chủ tịch làm rõ trong chính tài liệu trước khi chốt bộ quy tắc mới) | Tài liệu §II.6 + §IV dòng 07, 02, 08 |

### 7.3. Điểm TRÙNG KHỚP (không cần chốt lại — giữ nguyên, ghi để tránh sửa nhầm)

| Điểm trùng | Tài liệu | TTP |
|---|---|---|
| Công thức tồn kho | Tồn cuối = Tồn đầu + Tổng Nhập − Tổng Xuất | Giống hệt (V1.3) |
| Công thức tính tiền báo giá | Dòng (SL × Đơn giá) → Chiết khấu (%) → VAT (%) → Tổng | Giống hệt (V2) |
| 3/4 KPI Dashboard | Doanh thu HĐ đã ký; Tiến độ thi công trung bình; Số nhóm Zalo đang vận hành | Giống 3/4 (KPI 1, KPI 4, KPI 2 S7) — chỉ KPI giá trị tồn kho là khác (D6) |
| Hợp đồng từ báo giá duyệt | Báo giá [Chốt hợp đồng] → sinh hợp đồng | 1 báo giá Đã duyệt → tối đa 1 hợp đồng (S14) |
| Ghi nhận thu tiền từng đợt | Nút [Đã thu tiền] từng đợt → cập nhật dòng tiền thực tế | Nút "Ghi nhận đã thu" từng đợt (ngày thu + phương thức) (S14) |
| Nghiệm thu trong app | Nghiệm thu bàn giao → chuyển sang bảo hành | Nghiệm thu trong app + biên bản điện tử (V2-7, theo Luật GDĐT 2023 Điều 8, 11) |
| Nhắc việc | Quét tìm việc sắp đến hạn/quá hạn, nhắc đúng người phụ trách | R1–R5 (V2-15 §D1) — khác giờ (D3) và kênh (trong app thay vì Zalo thật) |
| Tên nhóm Zalo họ `[CT-...]` | `[CT-2026] Tên dự án - Tên KH` | `[CT-yyyy] {tên công trình}` tự điền (D25: khác ở phần tên KH) |
| 5 giai đoạn ≈ 8 giai đoạn | 5 giai đoạn thi công chuẩn | 8 giai đoạn TTP bao phủ đủ 5 giai đoạn của tài liệu + tách thêm Thiết kế, Báo giá + chốt vật tư, Đặt hàng + sản xuất/xuất kho, Hoàn thiện |

### 7.4. Ghi chú cho bước tổng hợp thành BỘ QUY TẮC MỚI (để phòng dùng tiếp)

- Tài liệu ERP là **tài liệu nghiệp vụ của một công ty cụ thể** (có tên vật tư thật: MDF An Cường, bản lề Blum, ray Hafele; có tổ đội thật: Tổ Mộc/Đá/Điện LED) — không phải tài liệu thiết kế phần mềm chung. Khi viết bộ quy tắc mới, giữ lại các quy tắc nghiệp vụ có giá trị (công thức, ngưỡng, luồng) nhưng đừng copy tên riêng/thương hiệu vật tư vào quy tắc chung.
- Các điểm D14–D17, D20 (phụ lục phát sinh, P&L, bảo hành, PO, báo cáo hiện trường) là **tính năng TTP chưa có** (V2/V2.1+) — bộ quy tắc mới nên lấy thiết kế nghiệp vụ của tài liệu làm đầu vào cho các pha đó, thay vì chỉ ghi "khác".
- Các điểm D9–D11 (giữ chỗ, tồn khả dụng, gợi ý kho trong báo giá) là **tính năng mới hoàn toàn so với TTP** — chưa từng có trong bất kỳ quyết định nào; cần Chủ tịch chốt có làm hay không (ảnh hưởng công thức tồn kho và S12).
- Điểm so sánh đối thủ cho bước tổng hợp (đã có sẵn trong hồ sơ, không cần nghiên cứu lại từ đầu): 1Office (Đợt 4 + nghiên cứu 95 §3: định biên vật tư + cảnh báo vượt dự toán — khớp D15), Buildertrend (Đợt 5: Proposals/Estimates một luồng, Change Orders, Warranties, Gantt — khớp D14/D16/D18), FastWork/Base.vn/MISA AMIS/KiotViet/ClickUp (Đợt 4 + nghiên cứu 95 §3: AMIS checklist tỷ trọng, 1Office định biên — khớp D15/D20; ClickUp pipeline + Workload — khớp D5/D19). Kiểm chứng lại nguồn trước khi đưa số liệu/giá vào bộ quy tắc mới theo quy tắc recon.
