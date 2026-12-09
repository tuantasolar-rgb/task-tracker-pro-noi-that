# GHI CHÚ ĐỌC DEMO — Nội Thất Pro OS v2.0 (việc 88)

**File:** `noi-that-pro-os-v2-gemini.html` — 68.333 byte, 1.267 dòng, đã đọc toàn bộ
(09/12/2026). Chỉ đọc code/bố cục, KHÔNG chạy (file bị cắt ngắn ở cuối —
thiếu thẻ đóng `</script></body></html>`; nội dung hàm đã đủ để đọc hết
8 màn + mọi hành động). Không mở vòng nghiên cứu riêng (lệnh Chủ tịch).

## Demo là gì (vỏ, không dữ liệu thật)

- 1 file HTML Tailwind, theme SÁNG, brand nâu `#c27838`, Zalo xanh `#0068ff`.
  (App mình theme TỐI `#0F1117`, tím `#7C3AED` — KHÔNG lấy màu demo.)
- Toàn bộ dữ liệu hardcode trong `defaultState` (localStorage): 3 nhóm Zalo,
  3 báo giá, 5 vật tư (có `unitCost`), 3 hạng mục thi công, 4 việc, 2 bảo hành.
- Mọi "gửi Zalo" đều GIẢ: `pushZaloGroupLog` chỉ thêm tin vào state local;
  webhook `https://hooks.zalo.me/...` là chuỗi giả; pill "Zalo Bot & Webhook:
  Sẵn sàng" là chữ tĩnh; nút "Gửi Lịch Bảo Trì ZNS" chỉ hiện toast.
- Sidebar 8 mục: Tổng quan Điều hành, Nhóm Zalo & Báo cáo (badge 3),
  Bán hàng & Báo giá, Định mức Vật tư (BOM), Xuất Nhập Kho (badge tồn thấp),
  Thi công & Điều phối thợ, Công việc & Kanban, Nghiệm thu & Bảo hành.

## 4 ý lấy vào app (theo lệnh giao việc 88)

### (1) Zalo Hub — 3 cột, lưới 12: trái 4 / giữa 5 / phải 3

- Trái: danh sách nhóm — tên nhóm, badge "N TV", tin cuối (1 dòng),
  "Cập nhật: ...". Bấm nhóm → đổi khung chat giữa.
- Giữa: khung chat cao 560px — tên nhóm, "Bot nhắc việc tự động: Đang bật/Tắt",
  nút "📊 Gửi Báo Cáo Tiến Độ", bong bóng (Bot: trái, nền trắng viền xanh;
  người: phải, nền xanh Zalo), ô nhập + nút Gửi.
- Phải: thành viên — tên, vai trò • SĐT, nút Xóa từng người, nút "+ Thêm";
  dưới là "Mẫu Nhắc việc Nhanh (1 chạm)" — đúng 3 mẫu (xem mục (3)).
- Thanh trên Hub: tiêu đề + mô tả + 2 nút "+ Tạo Nhóm Zalo Dự Án Mới" và
  "🔔 Quét & Nhắc Việc Quá Hạn". Sidebar có nút "🔔 Quét & Nhắc việc Zalo
  ngay"; header có nút "+ Gửi Báo Cáo Tiến Độ Zalo" (mở hộp chọn nhóm +
  ô nội dung).
- Tạo nhóm mới (modal): tên nhóm, tên chủ đầu tư, SĐT Zalo khách; tự thêm
  3 thành viên nội bộ CỐ ĐỊNH (Sale Lê Hoàng 0911222333, KTS Thảo Vy
  0922333444, Anh Tuấn Xưởng 0933444555) + tin chào mừng của Bot.
- Thêm thành viên (modal): họ tên, vai trò (Thi công / Thiết kế 3D /
  Giám sát SX / Kinh doanh / Khách hàng), SĐT; thêm xong Bot ghi log
  "➕ Đã thêm ... vào nhóm dự án."
- Quét nhắc quá hạn (demo): tìm việc chưa xong có `dueDate <= '2026-12-07'`,
  đăng tin Bot vào nhóm khớp tên công trình, toast "Đã tự động gửi N tin
  nhắn" — GIẢ, ngày '2026-12-07' hardcode (sai ngày thật vào hôm khác).
- Gửi báo cáo tiến độ (demo): gom hạng mục thi công của công trình thành
  danh sách "• ...: X% (giai đoạn)", đăng tin Bot "[BÁO CÁO TIẾN ĐỘ CUỐI
  NGÀY]".

### (2) Máy tính BOM — form 4 ô + hộp công thức + nút tạo phiếu XK

- Ô nhập: chọn công trình (từ báo giá) + tổng m² (mặc định 18) + % hao hụt
  (mặc định 10) + nút "📦 Tạo Phiếu Xuất Kho Tự Động".
- Hộp công thức (chữ demo, CHƯA KIỂM CHỨNG — KHÔNG copy làm sự thật):
  "1 m² tủ tiêu hao trung bình 1,35 tấm ván MDF 17mm + 12m chỉ cạnh PVC +
  4 cặp bản lề giảm chấn."
- Code `calculateAndDispatchBOM()`: `boardsNeeded = ceil(m² × 1,35 ×
  (1 + hao hụt%))` — **chỉ xuất MDF (VT-AC01)**, KHÔNG tính chỉ PVC/bản lề
  dù hộp công thức ghi có. Demo tự mâu thuẫn + tính sai nghiệp vụ (Chủ
  tịch đã phê bình). App mình tính theo quy tắc BOM V2 đã chốt (V2-5):
  định mức từng vật tư = lượng tinh × (1 + % hao hụt theo nhóm).

### (3) Mẫu nhắc 1 chạm — đúng 3 mẫu, nguyên văn demo

1. ⏰ "[NHẮC LỊCH ĐO ĐẠC] KTS & Giám sát vui lòng có mặt đúng giờ tại công
   trình để kiểm tra kích thước thực tế trước khi sản xuất."
2. 🚚 "[THÔNG BÁO GIAO HÀNG] Xe tải xưởng đã xuất phát chở hàng nội thất
   tới công trình. Nhờ đội lắp đặt chuẩn bị mặt bằng!"
3. 💰 "[NHẮC THANH TOÁN ĐỢT 2] Hàng nội thất đã hoàn thiện 100% tại xưởng,
   kính nhờ Quý khách thanh toán đợt 2 để tiến hành lắp đặt."
- Demo bấm là đăng tin Bot vào khung chat (giả). App mình: bấm là SOẠN SẴN
  nội dung để người dùng tự gửi bằng Zalo của mình + ghi nhật ký nhắc
  trong app, KHÔNG tự gửi.

### (4) Dashboard 4 KPI + 2 khối dưới

- KPI 1: Doanh thu hợp đồng đã ký = Σ báo giá có stage 'Ký hợp đồng'
  (tổng = tạm tính × (1 − CK%) × (1 + VAT%)); dòng dưới "▲ N hợp đồng
  đang triển khai".
- KPI 2: Nhóm Zalo đang hoạt động = số nhóm; dòng dưới "Tự động nhắc việc
  & báo cáo 17:30".
- KPI 3: Giá trị tồn kho = Σ(tồn cuối × đơn giá `unitCost`); dòng dưới
  "⚠️ N mã vật tư dưới định mức!" hoặc "✓ Tồn kho an toàn".
- KPI 4: Tiến độ thi công trung bình = trung bình % của các hạng mục thi
  công; dòng dưới "N đầu việc cần nhắc hạn hôm nay" (việc chưa xong,
  `dueDate <= '2026-12-07'` — hardcode, sai ngày thật).
- Dưới: "Tiến độ Các công trình Trọng điểm" (2/3 rộng): mỗi hạng mục —
  công trình + tên hạng mục, thanh tiến độ %, đội + giai đoạn, hạn chót.
  "Nhật ký Bot Zalo Gần đây" (1/3): tin cuối của mỗi nhóm (tên nhóm +
  nội dung + người gửi • giờ).

## Đối chiếu dữ liệu thật app đã lưu (kiểm chứng 09/12 trên code 2.0.0)

- **Đơn giá vật tư: app KHÔNG lưu trong danh mục kho.** `Material`
  (Models.cs:327-338) chỉ có Mã/Tên/Đơn vị/Nhóm/Tồn đầu/Mức cảnh báo/
  Mức nguy cấp — KHÔNG có trường giá. Đơn giá chỉ có ở: dòng BOM
  (`BomLines.UnitPrice` — lấy từ phiếu nhập gần nhất hoặc nhập tay,
  BomService.cs:150) và phiếu nhập. → KPI "giá trị tồn kho" KHÔNG tính
  trực tiếp được như demo; phương án gần nhất là Σ(tồn × đơn giá phiếu
  nhập gần nhất) hoặc đổi số chính thành "số mã dưới định mức" (app đã
  tính sẵn ở S8/Cần mua). Hỏi Giám đốc ở grill-me.
- **Doanh thu:** `Contract.TotalValue` (VNĐ, = tổng cộng báo giá,
  Models.cs:636; ContractService.cs:171 lấy từ
  `ComputeTotals(quoteId).GrandTotal`); trạng thái `DaKy` (đã ký) /
  `HoanTatThanhToan` (hoàn tất thanh toán) / `ChuaKy` / `Huy`.
- **Tiến độ:** S7 BĐ5 đã có % tiến độ theo dự án (checklist); S0/S7 đã
  có số việc quá hạn. Chưa có "trung bình tiến độ" tổng.
- **Sidebar hiện tại (V2, 11 mục):** Việc hôm nay → Dashboard → Bảng
  tiến độ → Gantt → Danh sách việc → Dự án → Kho → Phiếu kho → Báo giá
  → Hợp đồng → Cài đặt. S7 đã có 6 thẻ biểu đồ (ChartCard), chưa có
  hàng KPI.
- **Zalo trong app hiện tại: chưa có bảng nào** (nhóm/thành viên/tin
  nhắn/mẫu/nhật ký nhắc đều phải thêm mới). Quyết đứng: KHÔNG gửi thật,
  KHÔNG webhook, KHÔNG bot, KHÔNG tự động Zalo thật (OA/ZNS trả phí để
  V2.1+).

## Grill-me đã gửi cho Giám đốc (09/12, chờ trả lời)

Xem tin gửi trong đoạn "Nội thất — Giám đốc": 8 câu (vị trí Zalo Hub;
số KPI tồn kho; màn đặt máy tính BOM + bộ ô nhập; chỗ hiện nhật ký nhắc;
doanh thu có tính hợp đồng hoàn tất thanh toán không; tiến độ trung bình
theo dự án hay theo việc; ai được dùng Zalo Hub; 3 mẫu nhắc giữ nguyên
chữ demo làm mặc định không + nghĩa của nút "nhắc tự động").
Sau khi Giám đốc trả lời → viết V2-14 → Giám đốc duyệt → giao Code sau
khi đóng gói 2.0.2 (việc 86) xong.
