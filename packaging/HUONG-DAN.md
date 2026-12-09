# Task Tracker Pro Nội thất — Hướng dẫn cài đặt v2.1.0

> **Bản này build sẵn bằng GitHub Actions + Inno Setup.** Bộ cài chứa app +
> runtime .NET 8 đóng gói kèm. Cài offline được, không cần mạng, không cài
> SDK, không build lúc cài.

## Yêu cầu máy

- Windows 10 / 11, 64-bit.
- Không cần quyền admin (cài vào `%USERPROFILE%\TaskTrackerPro`).
- Không cần mạng lúc cài.

## Cài đặt

1. Chạy `CaiDat-TaskTrackerPro-v2.1.0.exe`.
2. Wizard: Welcome → chọn thư mục đích (mặc định `%USERPROFILE%\TaskTrackerPro`,
   đổi được) → chọn có tạo icon Desktop không → Ready → Installing (hiện tiến
   độ + tên từng bước) → Finish.
3. Ở màn Finish, tick "Chạy Task Tracker Pro" (mặc định đã tick) là app tự mở.
   App mở lên là dùng được. Lần đầu chỉ có 1 tài khoản "Quản lý" — thêm người
   ở màn Cài đặt.

Thư mục cài: `%USERPROFILE%\TaskTrackerPro` (app ở trong `app\`, file chạy
`TaskTrackerPro.bat`).
Dữ liệu: `%LocalAppData%\TaskTrackerPro` (file `tasktracker.db`, thư mục
`Photos\`, `Backups\`).
**Cài đè không mất dữ liệu** — dữ liệu nằm riêng khỏi thư mục cài; bộ cài tự
tắt app cũ trước khi ghi đè, tự kiểm tra bản mới sau khi cài, lỗi thì khôi
phục bản cũ.

## Dữ liệu mẫu để test (mới ở v1.1.0)

- Màn Cài đặt → nhóm "Dữ liệu mẫu" (chỉ tài khoản Quản lý mới thấy).
- Từ v1.1.1, app luôn mở với tài khoản Quản lý nên nhóm này luôn hiện; nếu đang
  dùng tài khoản khác thì chọn lại Quản lý ở ô chọn người dùng trên cùng.
- Bấm "Tạo dữ liệu mẫu" để tạo 1 đợt mẫu: 2 dự án, 12 việc, 4 vật tư,
  9 ảnh mẫu (ảnh giữ chỗ, có chữ [MẪU]) + checklist và nghiệm thu kèm theo.
  Việc/dự án mẫu có tiền tố `[MẪU]` và chip MẪU, dùng như việc thật để test.
- Xóa toàn bộ dữ liệu mẫu trong 1 lần bằng nút "Xóa toàn bộ dữ liệu mẫu"
  trong cùng nhóm (hoặc link "Xóa dữ liệu mẫu" trên dải vàng đầu màn hình).
  Dữ liệu thật không bị ảnh hưởng; nếu còn dữ liệu thật gắn vào dữ liệu mẫu
  thì app chặn xóa và liệt kê rõ.
- Dữ liệu mẫu không tự tạo khi cài/mở app — chỉ tạo khi Quản lý bấm nút và
  xác nhận.

## Dashboard (mới ở v1.2.0)

- Màn Dashboard ở sidebar (mục thứ 2, sau "Việc hôm nay"): tổng quan tiến độ
  toàn bộ dự án bằng 6 biểu đồ — việc mở theo trạng thái, quá hạn theo người,
  hoàn thành mỗi tuần (8 tuần gần nhất), việc chờ nghiệm thu, tiến độ theo dự
  án, vật tư báo thiếu.
- Lọc chung cho cả 6 biểu đồ: Dự án · Người làm · Khoảng ngày (mặc định 4 tuần
  qua). Bấm 1 cột/hàng/dòng trên biểu đồ để xuống xem chi tiết việc đó.
- Nút "Xuất báo cáo (in/PDF)" ở góc phải thanh trên: xuất bản tóm tắt theo bộ
  lọc đang chọn, mỗi biểu đồ kèm bảng số liệu để đọc được cả khi in đen trắng.
- Thợ xem Dashboard trên điện thoại trong phạm vi quyền của mình; Quản lý thấy
  toàn bộ.

## Kho (mới ở v1.3.0)

- Màn Kho (S8) ở sidebar (sau "Dự án"): danh mục vật tư + tồn kho tự động
  (tồn đầu + nhập − xuất), cảnh báo Hết hàng / Nguy cấp / Tồn thấp theo mức
  đã đặt cho từng vật tư.
- Màn Phiếu kho (S9) + Tạo phiếu (S10): phiếu nhập (NK-000001) và phiếu xuất
  (XK-000001), 1 phiếu = 1 vật tư; phiếu đã lưu không sửa/xóa, điều chỉnh bằng
  phiếu ngược; chặn cứng xuất quá tồn.
- Màn Kho có nút "Import Excel" để nhập danh mục vật tư từ file Excel
  (tối đa 2.000 dòng/lần; dòng lỗi bị bỏ qua kèm lý do, dòng đúng vẫn nhập).
- Danh sách "Cần mua" ở màn Kho gom các vật tư báo thiếu: hiện cả thiếu một
  phần với số còn thiếu (tổng cần − tồn).
- Chỉ Quản lý tạo/sửa vật tư và phiếu kho; thợ chỉ xem kho trên Web.

## Báo giá / Hợp đồng (mới ở v2.0.0)

- Màn Báo giá (S11) ở sidebar (sau "Phiếu kho"): danh sách báo giá + chế độ
  xem pipeline bán hàng 5 cột (Tư vấn → Khảo sát → Báo giá → Ký hợp đồng →
  Bàn giao), kéo-thả đổi giai đoạn; gửi báo giá thì thương vụ tự sang cột
  "Báo giá", khách duyệt thì tự sang "Ký hợp đồng".
- Màn Soạn báo giá (S12, vào từ S11): hạng mục theo nhóm có tổng nhóm,
  chiết khấu + VAT (mặc định 10%) + tổng cộng tự tính, tự động lưu nháp,
  xuất PDF/Excel; nút chính theo trạng thái (Nháp → "Gửi báo giá",
  Đã gửi → "Xuất PDF", Đã duyệt → "Tạo dự án").
- Màn Định mức vật tư (S13, vào từ S12): bảng định mức theo hạng mục báo giá,
  % hao hụt mặc định theo nhóm vật tư (sửa được từng dòng), gợi ý đổi tấm,
  khối Nhu cầu mua cuối màn.
- Màn Hợp đồng (S14) ở sidebar: hợp đồng tạo từ báo giá đã duyệt (tối đa
  1 hợp đồng/báo giá, mã HD-000001), lịch thanh toán theo đợt (đặt cọc
  mặc định 50%), đính kèm ảnh/scan hợp đồng đã ký.
- Màn Gantt (S15) ở sidebar (sau "Bảng tiến độ"): tiến độ thực tế so với kế
  hoạch đã chốt (nút "Chốt kế hoạch"), cờ Trễ khi thực tế chậm hơn kế hoạch
  trên 10 điểm phần trăm.
- Nghiệm thu trong app: việc ở trạng thái Chờ nghiệm thu có nhóm "Khách hàng
  xác nhận" ở màn Chi tiết việc — quản lý bấm cùng khách tại hiện trường,
  sau đó xuất biên bản nghiệm thu (PDF).
- Mẫu dự án 5 bước: khi tạo dự án mới, chọn mẫu "Nội thất 5 bước" để tạo sẵn
  5 việc (Đo đạc → Sản xuất → Vận chuyển → Lắp đặt → Nghiệm thu) kèm checklist
  mặc định.
- Báo giá/hợp đồng/BOM chỉ Quản lý thấy (thợ không thấy giá/BOM/hợp đồng);
  trên Web chỉ xem, mọi thao tác tạo/sửa làm trên app desktop.

## Vòng polish giao diện (mới ở v2.0.1)

- Màn Dashboard (S7): chữ đỏ "Quá hạn" tương phản rõ hơn trên nền thẻ; dùng
  bàn phím Tab để tới từng thẻ biểu đồ/dòng rồi Enter/Space để mở chi tiết;
  cửa sổ hẹp tự xếp 6 thẻ thành 1 cột; mỗi thẻ có thêm 1 dòng tóm tắt con số
  chính dưới tiêu đề.
- Web cho thợ (màn "Việc hôm nay"): 3 ô thống kê trên cùng không còn là nút
  bấm (trước đây bấm vào không làm gì); tab "Chi tiết việc" mờ đi khi chưa
  chọn việc nào; chữ đỏ quá hạn tương phản rõ hơn.

## Vòng polish giao diện (mới ở v2.0.2)

- Màn Báo giá (S11): lọc báo giá theo khoảng ngày (ô Từ ngày / Đến ngày);
  cột "Ngày gửi" hiện ngày gửi báo giá đầu tiên (chưa gửi thì hiện "—");
  cột pipeline trống có dòng gợi ý "Kéo thương vụ vào đây."
- Màn Soạn báo giá (S12): nút ↑/↓ đổi thứ tự hạng mục mờ đi ở đầu/cuối nhóm.
- Màn Định mức vật tư (S13): chọn "＋ Thêm vật tư mới…" cuối ô chọn vật tư
  để tạo vật tư ngay tại chỗ, không cần sang màn Kho.
- Màn Gantt (S15): cập nhật baseline hỏi xác nhận trước ("Chốt lại sẽ thay
  baseline cũ — các so sánh trước đây mất hiệu lực.").
- Màn Việc hôm nay: chip trạng thái của thẻ việc nằm ở mép phải.
- Màn Kho (S8): tìm vật tư không cần gõ dấu (gõ GIẢM vẫn tìm thấy "giảm chấn").

## Zalo Hub + Tính nhanh vật tư (mới ở v2.1.0)

- Màn Zalo Hub (S16) ở sidebar (sau "Hợp đồng", trước "Cài đặt"), chỉ Quản lý
  thấy: 3 cột — trái là danh sách nhóm Zalo theo công trình, giữa là khung
  chat, phải là thành viên nhóm + khối mẫu nhắc. Bấm "+ Tạo nhóm Zalo" để tạo
  nhóm cho 1 công trình: tên nhóm tự điền theo dạng `[CT-năm] tên công trình`,
  tên + số điện thoại khách tự điền từ báo giá mới nhất của công trình đó.
- **App chỉ soạn tin sẵn, không gửi gì:** tin soạn xong nằm trong khung chat
  của nhóm — bấm "Sao chép" rồi tự gửi bằng Zalo trên điện thoại; xong bấm
  "Đánh dấu đã gửi" để ghi lại trạng thái. Không có nút "Gửi" nào trong app.
- Khối "Mẫu Nhắc việc Nhanh (1 chạm)": 3 mẫu nhắc có sẵn (nhắc lịch đo đạc
  & chốt 3D, báo xuất xưởng & giao hàng, nhắc thanh toán theo tiến độ) — bấm
  1 lần là soạn ngay tin vào khung chat; bấm "Quản lý mẫu..." để sửa/thêm/
  xóa mẫu hoặc khôi phục lại 3 mẫu mặc định. Số đợt/số tiền trong mẫu là chữ
  mặc định — kiểm tra lại nội dung trước khi gửi.
- Nút "Quét & Nhắc Việc Quá Hạn" ở thanh trên Hub: quét các việc chưa xong
  đã quá hạn, soạn nháp nhắc vào đúng nhóm Zalo của công trình đó (chỉ nhóm
  nào đang bật "Đưa nhóm vào Quét & Nhắc" mới được quét). Nút "Soạn Báo Cáo
  Tiến Độ": soạn báo cáo % hoàn thành của tối đa 10 việc theo đúng thứ tự
  5 bước (Đo đạc → Sản xuất → Vận chuyển → Lắp đặt → Nghiệm thu).
- Màn Định mức vật tư (S13): khối "Tính nhanh vật tư" — nhập % hao hụt
  chung để ước tính nhu cầu vật tư ngay (để trống = dùng % hao hụt đã lưu
  từng dòng); bấm "Tạo phiếu XK" để tạo phiếu xuất kho theo định mức đã lưu,
  phiếu tạo lần 2 không xuất trùng số đã xuất đủ.
- Màn Dashboard (S7): thêm hàng KPI 4 thẻ trên cùng (doanh thu hợp đồng đã
  ký, nhóm Zalo đang hoạt động, vật tư dưới định mức, tiến độ thi công trung
  bình — bấm 1 thẻ để xuống xem màn chi tiết) và khối "Nhật ký nhắc gần đây"
  ở cuối màn (5 dòng nhắc mới nhất, bấm 1 dòng để mở đúng nhóm Zalo đó).
- Tổng số màn hình: 17 (S0–S16).

## Web cho thợ trên điện thoại

- App tự mở Web thợ ở `http://localhost:8080/` trên máy tính.
- Điện thoại cùng mạng Wi-Fi muốn truy cập: trên máy tính chạy (quyền admin, một lần):
  `netsh http add urlacl url=http://+:8080/ user=%USERNAME%`
  rồi mở `http://<địa chỉ IP máy tính>:8080/` trên điện thoại.
- Thợ trên điện thoại chỉ xem + cập nhật việc, không tạo việc mới, không duyệt nghiệm thu.

## Gỡ cài đặt

- Mở Settings → Apps → tìm "Task Tracker Pro" → Uninstall, hoặc chạy
  `%USERPROFILE%\TaskTrackerPro\uninstall.bat`.
- Gỡ cài đặt **giữ lại dữ liệu** ở `%LocalAppData%\TaskTrackerPro`. Muốn xóa
  cả dữ liệu thì xóa tay thư mục đó sau khi gỡ.

## Giới hạn đã biết (v2.1.0)

1. **F3 — POST không Content-Length vẫn trả 411:** đây là hành vi của chính
   HttpListener (nền tảng .NET), không sửa được ở tầng server — đã kiểm chứng bằng
   thí nghiệm tối thiểu. Đường dùng thật không gặp: `app.js` gửi `body: ''` tường minh
   nên trình duyệt luôn gửi `Content-Length: 0` (đã kiểm bằng request tương đương fetch:
   200 OK). Client nào không gửi `Content-Length` vẫn nhận 411 dù việc đã đổi trạng thái.
   Cần xác nhận lại trên trình duyệt điện thoại thật.
2. **Chưa duyệt được nghiệm thu trên Web:** giám sát muốn duyệt phải dùng app desktop (O5, chờ chốt).
3. **Giám sát tự duyệt được việc của chính mình** (O1, chờ chốt); **thợ kéo-thả Kanban sẽ báo lỗi**
   vì chỉ người giao/quản lý mới được đổi giai đoạn (O2, chờ chốt).
4. **Chưa kiểm chứng trên Windows thật:** toàn bộ giao diện WPF 17 màn bằng mắt, in/PDF,
   chọn + nén ảnh, khôi phục sao lưu đầu-cuối, shortcut thật, gỡ cài đặt thật — nhờ
   Chủ tịch cài thử và báo lại hành vi thực tế.

## Gặp lỗi thì làm gì

- Log tự kiểm tra sau cài: `%TEMP%\ttpro_selfcheck.log`
- Log lỗi khởi động của app: `%LocalAppData%\TaskTrackerPro\startup_error.log`
  (bản sao ở `%TEMP%\ttpro_startup_error.log`)
- Gửi 1 trong các file log trên cho đội hỗ trợ kèm mô tả lỗi.
