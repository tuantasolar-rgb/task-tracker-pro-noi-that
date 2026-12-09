# THIẾT KẾ UI — SPEC V2.1 (file spec riêng)

- **Ngày:** 09/12/2026 — việc 101, theo lệnh Giám đốc (handoff 13:28).
- **Đầu vào:** `BO-QUY-TAC-NGHIEP-VU-MOI.md` (196 dòng, §3 đã chốt 13:25 09/12/2026 — Chủ tịch: "chốt việc nhé. hãy làm tốt", toàn bộ theo đề xuất của Phòng, 21 quyết ☑) + `BO-QUY-TAC-99-DOCX-PHAN-TICH.md` (228 dòng: 60 đoạn, 5 bảng, D1–D29) + `BO-QUY-TAC-99-SO-SANH-DOI-THU.md` (209 dòng, 8 trục, nguồn kiểm 09/12/2026) + tài liệu gốc của Chủ tịch `~/workspace/user/files/Quy_Tac_Nghiep_Vu_Noi_That_Kien_Tao_ERP.docx` (V1.0, 40.270 byte).
- **Đối chiếu:** `THIET-KE-UI.md` (hồ sơ V1–V2-14, 2.430 dòng) và `THIET-KE-UI-V2-15.md` (spec V2-15 đã duyệt 10:35 09/12/2026, 531 dòng; việc 98 đã xong — được chấp nhận 13:13, hiện đang sửa 8 điểm F1–F8 ở việc 102).
- **Phạm vi vòng này:** các mục V2.1 đã chốt ở §3.B (D9/D10/D11/D12/D14/D15/D20/D21) + §3.A (D1/D2/D3/D4/D5/D6/D7/D8 + ngưỡng biên + hạn bảo hành) + §3.D (D13/D18/D19/D22/D23/D24/D25/D26) + §3.C (5 mâu thuẫn đã sửa — chỉ áp dụng phần chạm tới app, xem bảng quyết).
- **Không làm trong vòng này:** D16 bảo hành (V2.1+), D27 chuỗi 5 bước tự động (V2.1+), ký điện tử, Zalo OA/ZNS tầng trả phí, kho theo lô/FEFO/giá vốn từng lô (hạng 20 V2-15 §G).
- **Vị trí file:** file spec riêng `THIET-KE-V2-1.md`, theo mẫu `THIET-KE-UI-V2-15.md`. Không append vào `THIET-KE-UI.md` hay `THIET-KE-UI-V2-15.md`. Hai file kia giữ nguyên (V2-15 là spec của vòng đang code — việc 98).
- **Luồng:** grill → spec → tickets → implement TDD → code-review → handoff. Việc này chỉ làm **bước spec** (bước grill đã có ở việc 99: phân tích tài liệu gốc + so sánh đối thủ + bảng quyết §3). Giám đốc duyệt spec rồi mới giao Code chẻ tickets. **Chỉ viết spec — không sửa code, không đẩy main.**

## Quyết đã có (áp dụng trong spec này, không bàn lại)

Chủ tịch chốt toàn bộ §3 lúc 13:25 09/12/2026. Bảng dưới map từng quyết sang mục spec.

| Quyết | Nội dung đã chốt | Mục spec |
|---|---|---|
| D1 | Lịch thanh toán **cấu hình N đợt + % từng đợt + mốc thi công**; mặc định **40/40/20** (Tạm ứng 40% / Giao hàng tại xưởng 40% / Nghiệm thu 20%); giữ % cuối khi nghiệm thu. Mặc định 50/50 của V2 chỉ là mặc định cũ, không phải cấu trúc cứng. | §C-S12, §C-S14, §C-S6 |
| D2 | VAT mặc định **10%**; mức **8% chỉ theo từng dòng thuộc diện giảm** + ghi chú hết hạn 31/12/2026 (NQ 204/2025/QH15 + NĐ 174/2025/NĐ-CP; từ 01/01/2027 quay lại 10% nếu không gia hạn; đồ gỗ/nội thất thuộc diện phải quay lại 10%). | §C-S12 |
| D3 | Giữ cả hai nhịp nhắc: **07:00** nhắc việc trong ngày (R1–R5, trong app) + **17:30** tóm tắt cuối ngày. | §C-S16, §D-R6 |
| D4 | Giữ **tạo tay nhóm Zalo** (không tự tạo khi ký hợp đồng; tự động chỉ ở tầng trả phí V2.1+). | §E |
| D5 | Giữ **mô hình 5 trạng thái báo giá**; 2 trạng thái của tài liệu chỉ làm **bộ lọc gộp** ("Chưa chốt" = Nháp/Đã gửi; "Đã chốt" = Khách duyệt). | §C-S11 |
| D6 | KPI "giá trị tồn kho" **khôi phục ở V2.1**, tính theo **giá vốn bình quân gia quyền**; **bắt buộc đơn giá nhập** trên phiếu nhập. | §C-S7, §C-S8, §C-S10, §D |
| D7 | Giữ **3 vai trò mặc định**; **thêm Sale + Thủ kho khi lớn lên** (vai trò cho Admin sửa tên/thêm, không hard-code 5 cái). KTS 3D chỉ thêm khi có module thiết kế 3D — chưa có. | §C-S6, §B |
| D8 | Giữ **2 tầng Zalo**; webhook chỉ cấu hình cho đầu OA/ZNS, không đẩy "Zalo thật" ngoài OA. | §E |
| Ngưỡng biên | Cảnh báo biên lợi nhuận: **vàng khi biên < 22%, đỏ tạm khi biên < 10%** — mức đỏ là **TẠM, đối chiếu số liệu thật của xưởng khi viết spec** (xem §F1). | §C-S17, §C-S6 |
| Bảo hành | **Kết cấu 24 tháng, phụ kiện 12 tháng, nhắc trước 30 ngày** — nhưng làm ở **V2.1+** (D16), không làm trong vòng này. | §G |
| D9 | **Giữ chỗ vật tư** cho báo giá/hợp đồng — làm ở V2.1 (Q-K5). | §C-S8, §C-S12, §C-S14, §D |
| D10 | **Tồn khả dụng** = Tồn cuối − Đang giữ chỗ — làm ở V2.1 (Q-K2). | §C-S8, §C-S12, §D |
| D11 | **Gợi ý kho trong báo giá + ẩn/hiện khi xuất PDF** — làm ở V2.1 (Q-B4). | §C-S12 |
| D12 | **Soạn hợp đồng A4 tự động + tiền bằng chữ** — làm ở V2.1 (Q-B8); **giữ mã HD-000001** (không đổi sang HDNT-...). | §C-S14 |
| D14 | **Phụ lục phát sinh (Change Order)** — làm ở V2.1 (Q-B9). | §C-S14, §C-S17 |
| D15 | **Module Tài chính P&L** — làm ở V2.1 (Q-F1/F2). | §C-S17 |
| D16 | Bảo hành & nhắc bảo trì — **V2.1+** (Q-F3). | §G |
| D17 | Đề xuất mua hàng (PO): **chỉ gợi ý, không tự tạo** (Q-K7). | §C-S8 |
| D20 | **Mẫu báo cáo hiện trường cuối ngày** — làm ở V2.1 (Q-T3). | §C-S16 |
| D21 | **Mở rộng 5 mẫu Zalo + bắt buộc placeholder** — làm ở V2.1 (Q-Z5). | §C-S16 |
| D27 | Chuỗi 5 bước khi chốt HĐ: **tự động dần ở V2.1+** (bước 1 + bước 3/4 làm trước; bước 2 là giữ chỗ, không phải trừ tồn; bước 5 chỉ ở tầng trả phí). | §G |
| D22 | Lọc Dashboard thêm **Giai đoạn thi công + Kỳ báo cáo** (Ngày/Tuần/Tháng/Tất cả) — §3.D, làm ở V2.1 (Q-D3). | §C-S7 |
| D25 | Quy chuẩn tên nhóm Zalo `[CT-yyyy] Tên dự án - Tên khách hàng` — áp cho cả nhóm tạo tay (Q-Z3). | §C-S16 |
| D26 | **Ẩn tài chính theo vai trò** (Q-R3): Sale chỉ xem doanh thu báo giá (ẩn giá vốn & Lãi-Lỗ); Thủ kho chỉ xem giá nhập (ẩn biên lợi nhuận); KTS 3D + Giám sát ẩn toàn bộ số liệu tài chính. | §B, §C-S6/S8/S17 |
| §3.C | 5 mâu thuẫn đã sửa trong tài liệu gốc: D29a (bảo hành chốt theo hạng mục — V2.1+), D29b (VAT mặc định 10% — áp dụng §C-S12), D29c ("Dashborad" → "Dashboard" — chỉ là lỗi chính tả trong tài liệu, không chạm app), D29d (dòng 08 thành ghi chú cuối bảng — không chạm app), D28 (tên menu "Thi công & Tiến độ 1Office" → "Thi công & Tiến độ" — là tên menu trong tài liệu gốc; menu S2 của TTP vẫn là "Bảng tiến độ", không đổi). | §E |

## Nợ / điểm cần sửa rõ trong vòng này (từ §3.C + §7.2 tài liệu gốc)

| Điểm | Xử lý trong spec này |
|---|---|
| V2-3 VAT ghi "không ghi số mặc định" (đã sửa ở V2-15 thành 10%/50%) | V2.1 đổi tiếp: VAT thành **theo từng dòng** (mặc định 10%, chọn 8% theo dòng) + lịch thanh toán mặc định thành **40/40/20** (thay 50/50). Hợp đồng đã ký giữ nguyên lịch cũ — không sửa ngược dữ liệu đã có. |
| Phiếu kho chưa có trạng thái | Thêm trạng thái phiếu **Lưu tạm / Hoàn thành / Đã hủy** (Q-K4) — hiện code `StockSlip` chưa có trường trạng thái (đã kiểm chứng `Models.cs:401`). Chỉ trừ tồn khi phiếu **Hoàn thành**; phiếu Lưu tạm không trừ; hủy phiếu đã hoàn thành thì cộng lại tồn. |
| Đơn giá nhập chưa bắt buộc | Phiếu nhập **bắt buộc ghi đơn giá nhập** (Q-D2) — hiện `UnitPrice` nullable, "không bắt buộc" (đã kiểm chứng `Models.cs`). Không có đơn giá thì không lưu được phiếu nhập. |
| Mẫu nhắc 3 ghi cứng "đợt 2" và "100%" | V2.1 bắt buộc placeholder cho mọi mẫu (Q-Z5) — sửa mẫu 3 + thêm 2 mẫu mới (xem §C-S16). |

---

# A. HỆ THỐNG THIẾT KẾ — KẾ THỪA v3 (V2-15) + BỔ SUNG V2.1

Hệ thống v3 trong `THIET-KE-UI-V2-15.md` (§A1–§A9) giữ nguyên toàn bộ: theme sáng mặc định + tối tùy chọn, thẻ 12px, thang chữ 13/14/16/22 (sàn 13px), nút Primary 48px / Compact 32px / TextButton, mẫu hàng lọc WrapPanel, chữ đỏ RedText theo theme, icon vector + nhãn. V2.1 chỉ bổ sung:

## A1. Hiển thị tiền (P&L, giá trị tồn kho, phụ lục phát sinh)

- Tiền VNĐ: dấu phân cách hàng nghìn, không thập phân, hậu tố "đ" (giữ quy tắc cũ). Số tiền lớn (≥ 1 tỉ): hiện dạng rút gọn "1,2 tỉ đ" ở thẻ KPI + dòng phụ hiện số đầy đủ (13px TextSub) — tránh tràn số ở thẻ 110px.
- Số âm (lợi nhuận âm, phát sinh giảm): hiện dấu trừ + chữ đỏ RedText (VD "−12.500.000 đ").
- Biên lợi nhuận: phần trăm không thập phân (VD "18%"); vàng khi < 22% (chữ `#B45309` sáng / `#F59E0B` tối), đỏ khi < 10% (RedText theo theme) — xem §F1 về mức đỏ tạm.

## A2. Tham số cấu hình trong S6 (mẫu mới — dùng cho mọi ngưỡng/tỉ lệ V2.1)

- Mọi ngưỡng/tỉ lệ mà Chủ tịch chốt bằng số (ngưỡng biên, lịch thanh toán mặc định, thời hạn bảo hành sau này) đều là **tham số trong S6, Admin sửa được, không hard-code trong code**. Mỗi tham số hiện: tên + giá trị hiện tại + ghi chú nguồn quyết (VD "Chủ tịch chốt 13:25 09/12/2026").
- Tham số có giá trị "tạm" (mức đỏ biên < 10%) hiện thêm nhãn **"TẠM — chờ đối chiếu số liệu thật"** (13px, chữ vàng) cho tới khi Chủ tịch chốt cứng.

## A3. Màn mới S17 — dùng đúng hệ thống v3

- Màn Tài chính (P&L) dùng: tiêu đề 22px, thẻ 12px, lề trang 24px, bảng hàng 56px, chữ 13/14/16px như mọi màn. Không thêm màu/token mới ngoài §A1.

---

# B. KHUNG CHUNG — SIDEBAR + VAI TRÒ

## B1. Sidebar — thêm nhóm "Tài chính" + màn S17

Nhóm sidebar (V2-15 §B3) thêm 1 nhóm, đặt giữa "Bán hàng" và "Zalo" (theo thứ tự luồng: bán hàng → tài chính → Zalo):

| Nhóm | Các mục |
|---|---|
| Công việc | Việc hôm nay (S0) · Dashboard (S7) · Bảng tiến độ (S2) · Gantt (S15) · Danh sách việc (S1) · Dự án (S4) |
| Kho | Kho (S8) · Phiếu kho (S9) |
| Bán hàng | Báo giá (S11) · Hợp đồng (S14) |
| **Tài chính** | **Tài chính (S17)** |
| Zalo | Zalo Hub (S16) |
| Hệ thống | Cài đặt (S6) |

- S17 chỉ hiện với Quản lý/Admin và Thủ kho (Thủ kho ẩn biên lợi nhuận — xem §B2). Ẩn với Giám sát, Thợ, Sale, KTS (chưa có).
- Màn mở mặc định theo vai trò giữ nguyên (Quản lý → S7, Thợ → S0). Sale mở mặc định S11 (Báo giá); Thủ kho mở mặc định S8 (Kho).

## B2. Vai trò mới Sale / Thủ kho (Q-R2/R3 — D7/D26)

- `enum Role` thêm **Sale** và **Thủ kho** (giữ 3 vai trò cũ QuanLy/GiamSat/Tho). Admin thêm/sửa tên vai trò trong S6 — **không hard-code 5 cái** (KTS 3D chỉ thêm khi có module thiết kế 3D — chưa có trong V2.1).
- Quyền thao tác:
  - **Sale:** lập báo giá (S11/S12), chốt hợp đồng (S14), tạo phụ lục phát sinh (S14), quản lý nhóm Zalo khách hàng (S16). Không thấy S13 (BOM), S17 (Tài chính), giá vốn trong S8.
  - **Thủ kho:** quản lý kho (S8/S9/S10 — nhập/xuất/sửa danh mục/import), xem gợi ý PO (S8), xem giá nhập. Không thấy S11/S12/S13/S14 (như Thợ), không thấy biên lợi nhuận (S17 ẩn cột biên).
  - Giám sát/Thợ: giữ quyền cũ (Giám sát nhập/xuất kho + quản lý việc; Thợ chỉ xem + cập nhật việc được giao).
- **Ẩn tài chính theo vai trò (Q-R3) — áp dụng ở từng màn, xem §C:** Sale ẩn giá vốn & Lãi-Lỗ ở mọi màn (không thấy S17, không thấy cột "Giá trị tồn kho" tiền ở S8 — chỉ thấy số mã dưới định mức); Thủ kho ẩn biên lợi nhuận (S17 ẩn hàng/cột biên; S8 vẫn thấy giá nhập + giá trị tồn kho); Giám sát + Thợ ẩn toàn bộ số liệu tài chính (không thấy cột tiền nào ngoài đơn giá bán trong báo giá đã duyệt mà họ được giao thi công — thực tế Thợ không thấy S11/S12/S14 nên không chạm tiền).

## B3. Nhịp nhắc 17:30 (Q-Z6 — D3)

- Thêm quy tắc nhắc **R6** vào trung tâm thông báo (§D1 V2-15): **17:30 hằng ngày** — nhắc Quản lý soạn tóm tắt cuối ngày (mẫu báo cáo Q-T3, xem §C-S16). Tầng miễn phí: thông báo trong app + soạn trong S16 rồi sao chép; tầng trả phí (V2.1+): gửi qua OA/ZNS.
- R1–R5 (07:00) giữ nguyên.

---

# C. ĐẶC TẢ RIÊNG TỪNG MÀN (V2.1)

Quy ước: mỗi màn ghi **thay đổi so với V2-15** (kèm mã quyết Q-/D-). Hành vi không liệt kê = **giữ nguyên theo `THIET-KE-UI-V2-15.md` + `THIET-KE-UI.md`**.

## S7 — Dashboard

- **Q-D3 — thêm 2 bộ lọc (D22):** hàng lọc thêm **Giai đoạn thi công** (dropdown 8 giai đoạn, mặc định "Tất cả") + **Kỳ báo cáo** (dropdown: Ngày / Tuần / Tháng / Tất cả — mặc định "Tháng"). Hàng lọc dùng mẫu chung WrapPanel (§A6 V2-15) — thêm 2 ô thì xuống hàng 2 khi hết chỗ, không cắt nút "Xóa bộ lọc".
- **Q-D2 — KPI "giá trị tồn kho" (D6):** thẻ KPI 3 (KpiCard3 — "Vật tư dưới định mức") giữ số chính là **số mã dưới định mức** (không đổi cấu trúc hàng KPI) + thêm **dòng phụ tiền**: "Giá trị tồn kho: {X} đ" (13px TextSub) — giá trị = Σ(tồn × giá vốn bình quân gia quyền) toàn kho. Dòng phụ chỉ hiện với Quản lý/Admin + Thủ kho (Sale/Giám sát/Thợ ẩn dòng tiền theo §B2). *(Đính chính nhãn: spec bản đầu ghi "KPI 2" — trên đĩa KpiCard2 là nhóm Zalo (ShowZaloHub), thẻ kho là KpiCard3 (ShowInventory) — đã kiểm chứng `DashboardView.xaml.cs:769-771`.)*
- **Drill-down:** bấm thẻ KPI 3 → mở S8 đã lọc "dưới định mức" (giữ mẫu drill-down V2-15).
- **Trạng thái:** chưa có phiếu nhập nào ghi đơn giá (không tính được giá trị): dòng phụ hiện "Chưa đủ dữ liệu đơn giá nhập" (13px TextSub) thay vì số 0 — không hiện 0 đ gây hiểu lầm.

## S8 — Kho

- **Q-K2 — 2 cột mới (D10):** bảng vật tư thêm cột **"Đang giữ chỗ"** (số lượng đang giữ cho báo giá/hợp đồng, 13px) + cột **"Tồn khả dụng"** (Tồn cuối − Đang giữ chỗ, 14px bold khi ≤ 0 thì RedText). Tồn khả dụng dùng cho: gợi ý kho trong báo giá (§C-S12), cảnh báo thiếu, gợi ý PO (§C-S8 dưới).
- **Q-D2 — cột "Giá trị" (tiền):** thêm cột **"Giá trị tồn"** = Tồn cuối × giá vốn bình quân gia quyền (14px, hậu tố "đ"). Chỉ hiện với Quản lý/Admin + Thủ kho (ẩn với Sale/Giám sát/Thợ theo §B2).
- **Q-K7 — khối "Đề xuất mua hàng (PO)" (D17):** khối mới dưới khối "Cần mua" (cùng mẫu khối, lề trong 16px). Nội dung: danh sách mã có **Tồn khả dụng < Nhu cầu** (nhu cầu = tổng cần từ BOM các báo giá đã duyệt + hợp đồng đang thi công, trừ tồn khả dụng) — mỗi dòng: mã vật tư + số còn thiếu + số lượng đề xuất (= số còn thiếu, làm tròn lên đơn vị mua tối thiểu nếu có) + nhà cung cấp gần nhất (từ phiếu nhập gần nhất của mã đó) + nút **"Tạo phiếu nhập"** (CompactButton — tạo phiếu nhập nháp S10 đã điền sẵn mã + số lượng đề xuất; người dùng vẫn phải nhập đơn giá + xác nhận — **không tự tạo đơn đặt hàng**, giữ quyết Đợt 4).
- **Hộp chi tiết vật tư:** thêm 2 dòng: "Đang giữ chỗ: {X} {ĐVT} (cho {mã báo giá/hợp đồng})" + "Giá vốn bình quân: {Y} đ/{ĐVT}".
- **Nhà cung cấp:** ô "Nhà cung cấp" trên phiếu nhập (đã có dạng text) thành **dropdown** lấy từ danh sách nhà cung cấp trong S6 (Admin thêm/sửa/xóa: tên + số điện thoại). Vẫn cho nhập tay tên mới (thêm vào danh sách khi lưu phiếu).
- **Mật độ:** bảng thêm 3 cột → cột "Tên vật tư" thu từ 220px xuống 180px; các cột số rộng 90px; hàng cao 56px (giữ).

## S9 — Phiếu kho

- **Q-K4 — trạng thái phiếu (mới):** thêm cột **"Trạng thái"** (chip: Lưu tạm / Hoàn thành / Đã hủy) + 2 nút hành động trên phiếu Lưu tạm: **[Hoàn thành]** (PrimaryButton, Compact 32px) và **[Hủy]** (TextButton). Phiếu Hoàn thành/Đã hủy không sửa/không xóa (giữ quy tắc V1.3).
- **Quy tắc trừ tồn (ghi rõ trong spec — Q-K4):** chỉ trừ tồn khi phiếu xuất chuyển sang **Hoàn thành** (lúc xuất thật). Phiếu Lưu tạm không trừ tồn (tồn khả dụng vẫn tính như chưa xuất). Hủy phiếu đã Hoàn thành → **cộng lại tồn** (tạo phiếu điều chỉnh ngược tự động trong lịch sử, ghi rõ "Hoàn tác phiếu {mã}"). Phiếu nhập Hoàn thành → cộng tồn + tính lại giá vốn bình quân gia quyền (§D).
- **Hộp chi tiết phiếu:** thêm dòng trạng thái + ngày hoàn thành + người hoàn thành (nếu có).
- **Trạng thái:** lọc thêm theo trạng thái phiếu (dropdown: Tất cả / Lưu tạm / Hoàn thành / Đã hủy) — vào hàng lọc chung (§A6 V2-15).

## S10 — Tạo phiếu kho

- **Q-D2 — đơn giá nhập bắt buộc:** phiếu nhập (NK) **bắt buộc ghi "Đơn giá nhập"** (VNĐ, số nguyên, > 0) — không có đơn giá thì nút Lưu mờ + dòng lỗi "Phiếu nhập phải ghi đơn giá nhập để tính giá vốn bình quân." (RedText). Phiếu xuất (XK) không có ô đơn giá (giá vốn lấy từ bình quân gia quyền khi hoàn thành).
- **Trạng thái khi tạo:** phiếu mới tạo ở trạng thái **Lưu tạm** (chưa trừ/cộng tồn) — người dùng bấm [Hoàn thành] ở S9 để ghi nhận thật. Nút chính trên form đổi thành **"Lưu phiếu tạm"** (ghi rõ nghĩa, không gây hiểu lầm là đã ghi kho).
- **Nhà cung cấp:** dropdown từ danh sách S6 (§C-S8) + nhập tay tên mới.
- **Mật độ:** giữ form 1 cột, MaxWidth 760px (V2-15 §S10).

## S11 — Báo giá

- **Q-B3/D5 — bộ lọc gộp "Chưa chốt / Đã chốt":** thêm dropdown lọc nhanh ở đầu hàng lọc: **Tất cả / Chưa chốt (Nháp + Đã gửi) / Đã chốt (Khách duyệt)**. Đây chỉ là bộ lọc gộp — mô hình 5 trạng thái + pipeline 5 cột giữ nguyên.
- **Hiển thị tồn khả dụng:** thẻ thương vụ trong pipeline thêm dòng nhỏ (13px TextSub): "Tồn khả dụng: đủ/thiếu {N} mã" — tính từ BOM của báo giá (nếu có) so với tồn khả dụng. Chỉ hiện khi báo giá đã có BOM (S13).
- **Quyền:** Sale thấy S11/S12 (lập báo giá, chốt hợp đồng) — thêm vào quyền V2 (cũ: chỉ Quản lý/Admin). Thủ kho/Giám sát/Thợ không thấy S11 (giữ).

## S12 — Soạn báo giá

Bốn thay đổi lớn trong màn này (D2, D11, D1, + ẩn/hiện PDF).

- **Q-B2 — VAT theo từng dòng (D2):** mỗi dòng hạng mục có thêm ô **"VAT"** (dropdown: 10% / 8%, mặc định 10%). Tổng tiền dòng = Khối lượng × Đơn giá − Chiết khấu (%) + VAT (theo tỉ lệ dòng đó). Ô VAT dòng 8% hiện dòng chú thích dưới ô (13px, chữ vàng `#B45309` sáng / `#F59E0B` tối): "Mức giảm 8% theo NQ 204/2025/QH15 + NĐ 174/2025/NĐ-CP, hết hạn 31/12/2026 — từ 01/01/2027 quay lại 10% nếu không có văn bản gia hạn." Nếu ngày hiện tại sau 31/12/2026 mà dòng vẫn chọn 8% → cảnh báo (không chặn lưu): "Mức 8% đã hết hạn — kiểm tra lại trước khi gửi." (RedText). Ô VAT tổng ở cuối báo giá (mức VAT chung cũ) **bỏ** — VAT giờ theo dòng.
- **Q-B4 — gợi ý kho khi soạn (D11):** ô "Mô tả" hạng mục khi gõ ≥ 2 ký tự → dropdown gợi ý vật tư trong kho (tối đa 5 gợi ý): **Mã VT · Tên · ĐVT · Tồn khả dụng · Đơn giá đề xuất**. Chọn gợi ý → gắn liên kết mã kho vào dòng (hiện chip mã VT cạnh mô tả + đơn giá tự điền bằng đơn giá đề xuất, sửa được). Vẫn cho nhập tự do hạng mục sản xuất riêng ngoài kho (không chọn gợi ý thì dòng không gắn mã kho).
  - Dòng có gắn mã kho hiện thêm dòng nhỏ (13px TextSub): "Tồn khả dụng: {X} {ĐVT}" — nếu số lượng dòng > tồn khả dụng thì dòng này chuyển vàng: "Tồn khả dụng chỉ còn {X} — cân nhắc giữ chỗ hoặc đề xuất mua."
  - Khi xuất PDF: **ẩn phần tình trạng kho** (không hiện tồn khả dụng, không hiện chip mã VT — khách chỉ thấy tên + số lượng + đơn giá).
- **Ẩn/hiện hạng mục khi xuất PDF (D11):** mỗi **nhóm** hạng mục có checkbox **"Hiện khi xuất PDF"** trong tiêu đề nhóm (mặc định bật). Nhóm tắt → không xuất hiện trong PDF/Excel (vẫn tính vào tổng). Hộp xuất PDF hiện dòng tóm tắt: "Xuất {N}/{M} nhóm hạng mục."
- **Q-B5 — lịch thanh toán cấu hình N đợt (D1):** khối "Lịch thanh toán" mới trong S12 (dưới khối tổng tiền): bảng các đợt, mỗi đợt có **% + mốc thi công** (text, VD "Tạm ứng", "Giao hàng tại xưởng", "Nghiệm thu") + nút [+ Thêm đợt] / [Xóa] từng đợt (CompactButton). Mặc định **3 đợt 40/40/20** (Tạm ứng 40% / Giao hàng tại xưởng 40% / Nghiệm thu 20%). Quy tắc: tổng % phải = 100% (hiện tổng ở cuối bảng, sai thì RedText + nút "Gửi báo giá" mờ); đợt cuối cùng luôn gắn mốc "Nghiệm thu" (giữ % cuối khi nghiệm thu — không cho xóa đợt cuối, chỉ sửa %). Lịch này chuyển sang S14 khi tạo hợp đồng (xem §C-S14).
  - Hợp đồng/báo giá đã tạo trước V2.1 giữ lịch cũ (50/50) — không sửa ngược dữ liệu đã có.
- **Cỡ hàng hạng mục (thêm cột VAT 70px):** Mô tả thu từ 300px xuống **250px**, "Đơn vị" thu 70px xuống **60px**; các cột còn lại giữ nguyên (Số lượng 70 · Đơn giá 130 · **Loại 110** · Thành tiền 130 · VAT 70). Tổng hàng = 250+70+60+130+110+130+70 + lề 6×8 + nút ↑/↓/Xóa (32+4+32+4+56) = **≈ 996px**, vừa trong 1.000px với 4px dự phòng. (Tính đúng như V2-15 §S12: kiểm lại bằng code trước khi giao Kiểm thử — nếu vượt thì thu thêm Mô tả, không thu cột số. Xem §F.) *(Ghi chú: cột 110px là "Loại" (Vật liệu/Nhân công) — spec V2-15 §C S12 ghi nhầm nhãn "% hao hụt"; % hao hụt chỉ có ở dòng BOM (S13), không có ở dòng báo giá — đã kiểm chứng `QuoteItemRowLayout.cs`.)*
- **Quyền:** Sale lập/sửa báo giá như Quản lý (trừ xem giá vốn — S12 không hiện giá vốn nên Sale dùng được toàn màn).

## S13 — Định mức vật tư (BOM)

- **Nhu cầu mua dùng Tồn khả dụng (D10):** khối "Nhu cầu mua" đổi công thức: số còn thiếu = tổng định mức − **tồn khả dụng** (cũ: − tồn cuối). Hiển thị thêm cột "Tồn khả dụng" cạnh "Tồn cuối" trong bảng nhu cầu (để người dùng thấy vì sao thiếu — VD tồn cuối đủ nhưng đang giữ chỗ cho báo giá khác).
- **Giữ chỗ từ BOM:** khi báo giá chuyển sang "Khách duyệt", hệ thống **tự giữ chỗ** lượng vật tư theo BOM của báo giá đó (xem §D — bảng Reservations). S13 hiện dòng trạng thái giữ chỗ dưới bảng BOM (13px TextSub): "Đã giữ chỗ cho báo giá {mã}: {N} mã, {X} đơn vị" + nút TextButton "Xem giữ chỗ" → mở S8 đã lọc mã đang giữ.
- **Khối "Tính nhanh" (V2-14):** không đổi (chỉ tính nháp, không giữ chỗ).

## S14 — Hợp đồng

Ba thay đổi lớn trong màn này (D1, D12, D14) + hiển thị giữ chỗ.

- **Q-B5 — lịch thanh toán N đợt (D1):** khối "Lịch thanh toán" chuyển từ "sinh từ % đặt cọc" sang **bảng N đợt** (lấy từ S12 khi tạo hợp đồng, sửa được từng đợt trong S14): mỗi đợt có **% + mốc thi công + ngày dự kiến thu + trạng thái (Chưa thu / Đã thu) + nút [Đã thu tiền]** (ghi ngày thu + phương thức — giữ Q-B6). Mặc định 3 đợt **40/40/20**. Quy tắc: tổng % = 100% (sai thì RedText + nút "Đã ký" mờ); đợt cuối gắn mốc "Nghiệm thu" (không xóa được đợt cuối). Hợp đồng đã ký trước V2.1 giữ lịch cũ (50/50) — không sửa ngược.
- **Q-B8 — soạn hợp đồng A4 tự động + tiền bằng chữ (D12):** nút chính mới trong màn chi tiết hợp đồng: **[Soạn hợp đồng]** (PrimaryButton — màn S14 trước đây không có nút chính cố định; nút này là nút chính của màn chi tiết).
  - Bấm → hộp xem trước bản hợp đồng A4 (khổ A4, lề 20mm) theo **mẫu hợp đồng chuẩn của công ty** (mẫu lưu trong S6, Admin sửa được — xem §C-S6): các trường tự điền từ báo giá + hợp đồng (bên A/B, công trình, hạng mục + khối lượng + đơn giá, tổng tiền, lịch thanh toán N đợt, điều khoản chung). **Tổng tiền tự quy đổi sang bằng chữ tiếng Việt** (VD "Một trăm hai mươi triệu đồng chẵn") — hàm đổi số thành chữ viết trong code (thuật toán xác định, không dùng thư viện ngoài).
  - Nút hộp xem trước: [Sửa mẫu] (mở mẫu trong S6) + [Xuất PDF] (chính — xuất file A4) + [Đóng]. Không tự ký, không tự gửi — người dùng in ra ký tay như cũ (ký điện tử là V2.1+).
  - **Giữ mã HD-000001** (không đổi sang HDNT-... — D12 đã chốt).
- **Q-B9 — phụ lục phát sinh / Change Order (D14):** khối mới "Phụ lục phát sinh" trong màn chi tiết hợp đồng (dưới khối lịch thanh toán):
  - Danh sách phụ lục: mỗi dòng có mã (`PL-000001` — mã riêng, tự sinh theo hợp đồng), tiêu đề, số tiền (+/−, VD "+15.000.000 đ" / "−5.000.000 đ"), trạng thái (Nháp / Chờ duyệt / Đã duyệt / Từ chối), ngày tạo.
  - Nút **[+ Thêm phụ lục]** (CompactButton) → hộp thoại: tiêu đề + hạng mục (dòng tiền như S12, có VAT theo dòng) + lý do phát sinh + nút [Lưu nháp] / [Gửi duyệt].
  - **Duyệt phụ lục** (Quản lý/Admin): trạng thái → Đã duyệt → **giá trị tự cộng vào Doanh thu thực tế của dự án trên S17** (xem §C-S17) + **thông báo lên nhóm Zalo dự án** (soạn sẵn tin trong S16 theo mẫu "gửi tóm tắt hợp đồng" — không tự gửi, tầng miễn phí).
  - Từ chối phụ lục → trạng thái Từ chối + lý do (bắt buộc nhập lý do).
- **Hiển thị giữ chỗ:** khối chi tiết hợp đồng thêm dòng "Vật tư đang giữ chỗ cho hợp đồng này: {N} mã" + nút TextButton "Xem giữ chỗ" → mở S8 đã lọc. Khi hợp đồng chuyển "Hủy" (chỉ khi Chưa ký) → **giải phóng toàn bộ giữ chỗ** của hợp đồng.
- **Quyền:** Sale được tạo phụ lục + soạn hợp đồng (như Quản lý); duyệt phụ lục chỉ Quản lý/Admin.

## S16 — Zalo Hub

Ba thay đổi (D25, D21, D20/D3) + phân quyền thành viên (Q-Z4).

- **Q-Z3 — quy chuẩn đặt tên nhóm (D25):** hộp tạo nhóm tự điền tên theo mẫu **`[CT-yyyy] Tên dự án - Tên khách hàng`** (yyyy = năm hiện tại; VD "[CT-2026] Biệt thự Thảo Điền - A.Minh"). Tên chủ đầu tư lấy từ trường riêng trong dữ liệu dự án (đã có) — nếu chưa có tên KH thì để trống phần sau dấu "–" và nhắc "Chưa có tên khách hàng — nhập tên KH để đặt tên nhóm đúng quy chuẩn." (13px, chữ vàng). Tên nhóm sửa được tay (không khóa).
- **Q-Z5 — 5 mẫu nhắc + placeholder bắt buộc (D21):** mở rộng từ 3 mẫu lên **5 mẫu**; mọi mẫu dùng **placeholder `{...}`** — khi bấm mẫu, app tự điền placeholder từ dữ liệu nhóm đang mở (tên dự án, số đợt, % hoàn thiện, tổng giá trị, ngày); placeholder nào không có dữ liệu thì **để trống + tô vàng** trong tin đã soạn để người dùng điền tay trước khi sao chép (không gửi tin có placeholder trống).
  - Mẫu 1 (giữ, sửa placeholder): "⏰ Nhắc lịch đo đạc & chốt 3D" — "⏰ [NHẮC LỊCH ĐO ĐẠC] KTS & Giám sát vui lòng có mặt đúng giờ tại công trình **{Tên dự án}** để kiểm tra kích thước thực tế trước khi sản xuất."
  - Mẫu 2 (giữ, thêm placeholder): "🚚 Báo xuất xưởng & giao hàng" — "🚚 [THÔNG BÁO GIAO HÀNG] Xe tải xưởng đã xuất phát chở hàng nội thất tới công trình **{Tên dự án}**. Nhờ đội lắp đặt chuẩn bị mặt bằng!"
  - Mẫu 3 (sửa — bỏ ghi cứng "đợt 2" và "100%"): "💰 Nhắc thanh toán theo tiến độ" — "💰 [NHẮC THANH TOÁN ĐỢT {Số đợt}] Hàng nội thất đã hoàn thiện **{% hoàn thiện}** tại xưởng, kính nhờ Quý khách thanh toán đợt **{Số đợt}** (**{Số tiền đợt}**) để tiến hành lắp đặt."
  - Mẫu 4 (mới): "📄 Gửi tóm tắt hợp đồng" — "📄 [TÓM TẮT HỢP ĐỒNG] Công trình **{Tên dự án}** — Hợp đồng **{Mã hợp đồng}**, tổng giá trị **{Tổng giá trị}**, thanh toán **{Số đợt}** đợt (**{Lịch đợt}**). Cảm ơn Quý khách đã tin tưởng!"
  - Mẫu 5 (mới — mẫu báo cáo cuối ngày, xem Q-T3): "📋 Báo cáo tiến độ cuối ngày" — nội dung theo cấu trúc 5 mục §C-S16 dưới (mỗi mục 1 dòng, placeholder tự điền từ dữ liệu hôm nay).
  - Migration: 3 mẫu cũ được cập nhật thành 5 mẫu mới (seed lại); mẫu do người dùng đã sửa/tự thêm **giữ nguyên** (không ghi đè); nút "Khôi phục mẫu mặc định" đưa lại 5 mẫu chuẩn.
  - Dòng chú thích trong khối mẫu đổi thành: "Placeholder {…} tự điền từ dữ liệu dự án — kiểm tra lại trước khi gửi." (13px TextSub).
- **Q-T3 — mẫu báo cáo hiện trường cuối ngày (D20):** mẫu 5 có cấu trúc 5 mục (mỗi mục 1 dòng trong tin nhắn, placeholder tự điền):
  1. Công trình: {Tên dự án}
  2. Khối lượng hoàn thành hôm nay: {tóm tắt việc hoàn thành hôm nay — tự điền từ việc chuyển sang Hoàn thành hôm nay, sửa được}
  3. Kế hoạch ngày mai: {tóm tắt việc đến hạn ngày mai, sửa được}
  4. Vướng mắc / Tồn đọng & Giải pháp xử lý: {để trống — người dùng điền tay}
  5. Đánh giá tiến độ: {Đúng hạn / Nguy cơ trễ / Trễ hạn — tự điền từ cờ Trễ Gantt (thực tế vs kế hoạch 10pp), sửa được}
- **Q-Z6 — nhịp 17:30 (D3):** thông báo R6 lúc 17:30 hằng ngày (xem §B3) → mở S16 với mẫu 5 đã soạn sẵn (điền placeholder từ dữ liệu hôm nay). Tầng miễn phí: soạn + sao chép tay; tầng trả phí (V2.1+): gửi qua OA/ZNS.
- **Q-Z4 — phân quyền thành viên nhóm theo vai trò:** cột thành viên hiện vai trò từng người (Quản lý / Sale / Giám sát / Thợ / Khách hàng). Khi thêm thành viên: chọn vai trò trong hệ thống (Sale mới ở V2.1; KTS 3D chưa có — không hiện trong danh sách vai trò). Khách hàng là vai trò ngoài hệ thống (chỉ hiển thị, không có tài khoản app).
- **Giữ nguyên:** tạo tay nhóm (D4), không tự tạo khi ký HĐ; không gửi thật/webhook/bot (D8); 1 nút chính mỗi màn (V2-15 §S16).

## S6 — Cài đặt & Sao lưu

- **Nhóm "Tài chính" (mới):** (1) Ngưỡng biên lợi nhuận: **vàng {22}%** + **đỏ {10}%** — 2 ô nhập số, Admin sửa được; mức đỏ hiện nhãn **"TẠM — chờ đối chiếu số liệu thật của xưởng"** (xem §F1). (2) Lịch thanh toán mặc định: 3 đợt 40/40/20 (sửa được: thêm/xóa đợt, sửa % + mốc — cùng quy tắc tổng 100% như §C-S12). (3) Mẫu hợp đồng A4 (Q-B8): ô soạn mẫu (text, có placeholder `{Tên khách hàng}`, `{Tổng giá trị}`, `{Tổng bằng chữ}`, `{Lịch thanh toán}`, `{Ngày ký}`...) + nút [Xem trước] + [Khôi phục mẫu chuẩn].
- **Nhóm "Người dùng & quyền" (mở rộng — Q-R2):** danh sách vai trò (Quản lý/Admin, Giám sát, Thợ, **Sale, Thủ kho**) + nút [+ Thêm vai trò] (tên + chọn quyền theo checklist: xem báo giá / lập báo giá / quản lý kho / xem tài chính / xem giá vốn / duyệt phụ lục...) — **không hard-code 5 cái**. Vai trò KTS 3D chưa thêm (chờ module thiết kế 3D).
- **Nhóm "Nhà cung cấp" (mới — Q-K7):** danh sách nhà cung cấp (tên + số điện thoại + ghi chú) — dùng làm dropdown ở S10 + khối PO ở S8. Nút [+ Thêm] / [Sửa] / [Xóa] (xóa khi chưa có phiếu nào tham chiếu).
- **Dòng "Web thợ (LAN)"** giữ (V2-15 §B2).

## S3 / S5 — Chi phí nhân công (phục vụ P&L — Q-F1)

- **Trường mới "Chi phí nhân công" (VNĐ, số nguyên, mặc định 0):** thêm vào S3 khối đầu việc (dưới dòng % tiến độ) + S5 form (ô nhập, sau ô "Người thực hiện"). Quản lý/Admin + Giám sát sửa được; Thợ chỉ xem.
- **Quy tắc:** chi phí nhân công tính vào Giá vốn P&L của dự án (cộng dồn theo việc — xem §C-S17). Không có giờ công/đơn giá giờ trong V2.1 — nhập tổng tiền trực tiếp theo việc. **Đây là quyết spec (không có trong tài liệu gốc — tài liệu chỉ ghi "Chi phí Nhân công thi công" mà không ghi cách nhập). Giám đốc xác nhận khi duyệt spec.**
- **Hiển thị:** S3 hiện "Chi phí nhân công: {X} đ" (13px TextSub); S4 (tổng quan dự án) hiện tổng chi phí nhân công của dự án trong dải tiền (khi V2.1 có tiền — hạng 18 V2-15 §G nay làm ở V2.1 qua S17).

## S17 — Tài chính (P&L) — MÀN MỚI

- **Mục đích:** "Lãi/lỗ từng công trình — doanh thu, giá vốn, biên lợi nhuận." Màn Quản lý/Admin (+ Thủ kho ẩn biên).
- **Bố cục:** hàng lọc (Dự án / Kỳ báo cáo: Tháng này / Quý này / Năm nay / Tất cả — dùng mẫu §A6 V2-15) + 4 thẻ KPI (Tổng doanh thu · Tổng giá vốn · Lợi nhuận gộp · Biên lợi nhuận TB) + bảng P&L theo dự án + khối "Giá trị tồn kho".
- **Công thức P&L (Q-F1 — lấy từ tài liệu, R-e):**
  - Tổng Doanh thu = Giá trị Hợp đồng chính (hợp đồng Đã ký) + Phụ lục phát sinh **Đã duyệt** (Q-B9).
  - Tổng Giá vốn = Chi phí Vật tư từ Phiếu xuất kho **Hoàn thành** (số lượng × giá vốn bình quân gia quyền tại thời điểm xuất) + Chi phí Nhân công (tổng trường mới §C-S3/S5 theo việc).
  - Lợi nhuận gộp = Tổng Doanh thu − Tổng Giá vốn. Biên lợi nhuận gộp = Lợi nhuận gộp / Tổng Doanh thu.
  - Chỉ tính dự án có hợp đồng Đã ký (chưa ký thì không vào P&L — hiện ở bảng riêng "Chưa ký hợp đồng" với doanh thu dự kiến từ báo giá Đã duyệt, chữ xám, không cộng vào tổng).
- **Bảng P&L theo dự án:** cột Dự án · Doanh thu · Giá vốn (Vật tư + Nhân công) · Lợi nhuận gộp · Biên % · Trạng thái (cờ vàng/đỏ theo §F1). Bấm dòng → mở S14 (hợp đồng) của dự án. Sắp xếp theo biên % tăng dần (dự án lãi thấp nhất lên đầu — để quản lý thấy rủi ro trước).
- **Cảnh báo biên (Q-F2):** cờ vàng khi biên < 22% (chữ vàng §A1), cờ đỏ khi biên < 10% (RedText) + dòng cảnh báo trên đầu bảng: "{N} dự án dưới ngưỡng biên — xem chi tiết." Mức đỏ là **TẠM** (xem §F1) — ngưỡng lấy từ tham số S6 (§C-S6), không hard-code.
- **Khối "Giá trị tồn kho":** tổng giá trị tồn kho toàn công ty (Σ tồn × bình quân gia quyền) + top 5 mã theo giá trị + nút TextButton "Xem kho" → mở S8. Chỉ Quản lý/Admin + Thủ kho thấy khối tiền (Sale/Giám sát/Thợ không thấy S17).
- **Xuất báo cáo:** nút chính "Xuất báo cáo (in/PDF)" (giữ mẫu S7) — in bảng P&L + KPI; thêm nút phụ "Xuất Excel".
- **Mật độ:** thẻ KPI cao 110px, số 24px bold (giữ mẫu S7); hàng bảng cao 56px; khối giá trị tồn kho lề trong 16px.
- **Trạng thái:** chưa có hợp đồng Đã ký nào: "Chưa có dự án nào ký hợp đồng — P&L sẽ hiện khi có hợp đồng đã ký." + nút "Mở Báo giá". Chưa có phiếu xuất Hoàn thành: giá vốn vật tư hiện 0 đ + dòng chú thích "Chưa có phiếu xuất hoàn thành."

---

# D. MÔ HÌNH DỮ LIỆU MỚI (cho Code — migration)

## D1. Bảng mới

| Bảng | Trường chính | Ghi chú |
|---|---|---|
| `Reservations` | Id, MaterialId, Qty, SourceType (Báo giá/Hợp đồng), SourceId, CreatedAtUtc | Giữ chỗ vật tư. Vòng đời xem §D3. |
| `ChangeOrders` | Id, ContractId, Code (`PL-000001` theo hợp đồng), Title, Amount (+/−), VatRate, Status (Nháp/Chờ duyệt/Đã duyệt/Từ chối), RejectReason, CreatedAtUtc, ApprovedAtUtc | Phụ lục phát sinh (§C-S14). |
| `Suppliers` | Id, Name, Phone, Note | Nhà cung cấp (§C-S6/S8/S10). |
| `ContractTemplates` | Id, Name, BodyText (có placeholder `{...}`), IsDefault | Mẫu hợp đồng A4 (§C-S14/S6). Seed 1 mẫu chuẩn. |
| `PaymentInstallments` | Id, QuoteId/ContractId, Ordinal, Percent, Milestone, DueDate, Status (Chưa thu/Đã thu), PaidDate, PaidMethod | Lịch thanh toán N đợt (§C-S12/S14). |

## D2. Trường mới trên bảng đã có

| Bảng | Trường mới | Ghi chú |
|---|---|---|
| `Materials` | `AvgCost` (double, VNĐ, mặc định 0) | Giá vốn bình quân gia quyền (§D4). |
| `StockSlips` | `Status` (Lưu tạm/Hoàn thành/Đã hủy, mặc định Lưu tạm khi tạo mới) | Q-K4. Phiếu đã có trên đĩa (trước V2.1) migration thành **Hoàn thành** (giữ nguyên số tồn đã tính). |
| `StockSlips` | `UnitCost` (double?, snapshot) | Giá vốn tại lúc phiếu xuất Hoàn thành (= AvgCost lúc đó) — dùng cho P&L, không tính lại sau. |
| `StockSlips` | `UnitPrice` bắt buộc khi Type = Nhập | Q-D2 — validation ở tầng service + form (§C-S10). Phiếu nhập cũ không có đơn giá giữ null (không chặn dữ liệu cũ). |
| `QuoteLines` | `VatRate` (10/8, mặc định 10), `MaterialId?` (link kho khi chọn gợi ý) | Q-B2, Q-B4. Dòng cũ migration VatRate = 10. |
| `Quotes` / `Contracts` | Lịch thanh toán chuyển sang bảng `PaymentInstallments` | Báo giá/hợp đồng cũ migration thành 2 đợt 50/50 (giữ lịch cũ, không sửa ngược). |
| `Tasks` | `LaborCost` (double, VNĐ, mặc định 0) | Chi phí nhân công (§C-S3/S5). |
| `Roles` | Thêm Sale, Thủ kho ( + bảng quyền theo vai trò nếu chưa có) | Q-R2/R3 — quyền cấu hình trong S6, không hard-code. |

## D3. Vòng đời giữ chỗ (Q-K5/D9)

1. **Tạo:** báo giá chuyển sang "Khách duyệt" → tự giữ chỗ lượng vật tư theo BOM của báo giá (đủ nhu cầu, kể cả khi tồn khả dụng âm — số âm chính là tín hiệu thiếu cho PO).
2. **Chuyển:** tạo hợp đồng từ báo giá → giữ chỗ chuyển sang hợp đồng (SourceType đổi Báo giá → Hợp đồng, cùng SourceId mới).
3. **Chuyển thành trừ tồn:** phiếu xuất Hoàn thành → giảm giữ chỗ theo số lượng xuất (phần xuất của mã đó), đồng thời trừ tồn cuối (§C-S9).
4. **Giải phóng:** báo giá Từ chối/Hết hạn → giải phóng toàn bộ giữ chỗ của báo giá; hợp đồng Hủy (chỉ khi Chưa ký) → giải phóng toàn bộ giữ chỗ của hợp đồng.
5. **Hết hạn:** giữ chỗ không có hạn riêng — chỉ giải phóng theo 4 trường hợp trên (không tự hết hạn theo ngày).

## D4. Giá vốn bình quân gia quyền (Q-D2/D6 — mẫu KiotViet)

- Công thức tính lại mỗi lần phiếu nhập **Hoàn thành**: `AvgMới = (Tồn cũ × Avg cũ + Số nhập × Đơn giá nhập) / (Tồn cũ + Số nhập)`. Tồn cũ = 0 → AvgMới = Đơn giá nhập.
- Giá trị tồn kho = Σ(Tồn cuối × AvgCost). Chỉ đúng khi phiếu nhập ghi đủ đơn giá — phiếu nhập cũ không có đơn giá không tham gia tính (AvgCost giữ nguyên, S7/S8 hiện chú thích "Chưa đủ dữ liệu đơn giá nhập" khi vật tư chưa có lần nhập nào có giá).
- Giá vốn phiếu xuất = Số xuất × AvgCost tại lúc hoàn thành (snapshot vào `UnitCost` — không tính lại khi AvgCost đổi sau đó).

## D5. Quy tắc nhắc R6 (bổ sung vào §D1 V2-15)

| # | Quy tắc | Người nhận | Chống trùng |
|---|---|---|---|
| R6 | 17:30 hằng ngày — nhắc soạn tóm tắt cuối ngày (mẫu Q-T3) | Quản lý | 1 lần/ngày |

---

# E. GIỮ NGUYÊN (không đổi trong V2.1)

- Mô hình 5 trạng thái báo giá + pipeline 5 cột (D5); 2 mức cảnh báo tồn (D23); 8 giai đoạn / 4 cột Kanban (D18/D19); PXK gắn việc, không gắn công trình (D24); tạo tay nhóm Zalo (D4); 2 tầng Zalo, không webhook ra "Zalo thật" (D8); mã HD-000001 (D12); VAT mặc định 10% ở cấp báo giá cũ — nay chuyển xuống cấp dòng (§C-S12).
- Không tự động chuỗi 5 bước khi chốt hợp đồng (D27 — V2.1+); không ký điện tử; không bảo hành (D16 — V2.1+); không tự tạo PO (D17); không kho theo lô/FEFO (hạng 20 V2-15 §G).
- Hệ thống thiết kế v3 (V2-15 §A) giữ nguyên; file spec V2-15 giữ nguyên hiệu lực cho vòng 98.

# F. GHI CHÉP CHO CODE (sau khi spec duyệt — chẻ tickets rồi implement TDD)

## F1. Ngưỡng biên lợi nhuận — ĐÃ ĐỐI CHIẾU, MỨC ĐỎ VẪN LÀ "TẠM"

Theo lệnh Giám đốc ("đối chiếu số liệu thật của xưởng khi viết spec"), phòng đã kiểm chứng:

- File so sánh đối thủ xác nhận: **22% là chính sách nội bộ của công ty, không phải chuẩn ngành** — không có nguồn đối thủ nào xác nhận 22% là ngưỡng đúng (tham chiếu: biên ròng thi công Mỹ chỉ 5–6% theo Procore — khác chỉ tiêu, chỉ để tham khảo).
- **Không có số liệu P&L thật của xưởng trên đĩa để đối chiếu:** dữ liệu mẫu V1.1 (2 dự án, 12 việc, 4 vật tư) không có doanh thu/giá vốn; số demo là hardcode giả, không phải số thật. Không có hợp đồng thật nào trên đĩa để tính biên thực tế.
- **Kết luận — spec xử lý như sau (không chốt cứng số đỏ):** cả hai ngưỡng (vàng 22%, đỏ 10%) là **tham số trong S6, Admin sửa được, không hard-code** (§C-S6, §A2). Mức đỏ hiện nhãn "TẠM — chờ đối chiếu số liệu thật của xưởng" cho tới khi Chủ tịch đưa số liệu hợp đồng thật và chốt cứng. Code **không được** ghi 22/10 thành hằng số trong code tính toán — đọc từ tham số S6.
- Giám đốc xác nhận cách xử lý này khi duyệt spec (đây là điểm duy nhất spec chưa có số cứng — do không có dữ liệu thật để đối chiếu).

## F2. Điểm cần Giám đốc xác nhận khi duyệt spec (không có trong tài liệu gốc)

1. **Cách nhập chi phí nhân công (§C-S3/S5):** tài liệu chỉ ghi "Chi phí Nhân công thi công" mà không ghi cách nhập. Spec chọn: nhập tổng tiền trực tiếp theo từng việc (ô "Chi phí nhân công" trong S3/S5). Nếu Giám đốc muốn cách khác (VD đơn giá giờ × giờ công), báo trước khi Code chẻ tickets.
2. **Đề xuất mua hàng (§C-S8):** spec chọn không tạo entity PO riêng — gợi ý là danh sách tính toán + nút "Tạo phiếu nhập" điền sẵn. Nếu Giám đốc muốn có đơn đặt mua (PO) lưu riêng, báo trước khi Code chẻ tickets.

## F3. Lưu ý kỹ thuật

- **Tiền bằng chữ (§C-S14):** viết hàm đổi số thành chữ tiếng Việt trong code (thuật toán xác định: tỉ/triệu/nghìn/trăm/chục/đơn vị + "chẵn/lẻ") — không dùng thư viện ngoài, không gọi API. Test với 0, 1.000, 1.000.000, 1.234.567.890.
- **Hàng hạng mục S12 (§C-S12):** tổng ≈ 996px trong 1.000px — **đo bằng code trước khi giao Kiểm thử** (đo `ActualWidth` của hàng ở cửa sổ 1280, không nhìn mắt). Nếu vượt thì thu thêm Mô tả, không thu cột số.
- **Đếm check/test trên đĩa:** khi bàn giao, đếm số check SmokeTest / [Fact] **trên đĩa** (grep `Check("` / đếm `[Fact]`) rồi mới ghi vào ticket/handoff — không ghi từ trạng thái mong đợi (bài học việc 98 lặp lại lỗi việc 90 — xem `AGENTS.md`).
- **Migration:** phiếu cũ → Hoàn thành; báo giá/hợp đồng cũ → 2 đợt 50/50; dòng báo giá cũ → VAT 10%; mẫu nhắc cũ → cập nhật thành 5 mẫu (giữ mẫu người dùng đã sửa).
- **Không sửa:** code V2-15 của việc 98 (đang code 1 mạch lớn) — V2.1 làm trên nền V2-15 sau khi việc 98 xong + Kiểm thử xong.

# G. HẠNG V2.1+ — KHÔNG LÀM TRONG VÒNG NÀY (chỉ ghi hướng)

| Hạng | Việc | Ghi chú |
|---|---|---|
| D16 | Bảo hành & nhắc bảo trì (Q-F3) | Kết cấu 24 tháng, phụ kiện 12 tháng, nhắc trước 30 ngày — đã chốt số, làm ở V2.1+. |
| D27 | Chuỗi 5 bước tự động khi chốt HĐ | Bước 1 (soạn HĐ — Q-B8 đã làm ở V2.1) + bước 3/4 (khởi tạo hạng mục + đầu việc Kanban) làm trước; bước 2 là giữ chỗ (đã có ở V2.1); bước 5 chỉ ở tầng trả phí. |
| — | Zalo OA GMF tự tạo nhóm + ZNS nhắc khách (Q-Z1/Z7) | Tầng trả phí — cần gói OA + duyệt mẫu tin + máy chủ webhook. |
| — | Ký điện tử | Sau nghiên cứu pháp lý riêng. |
| — | Kho theo lô/FEFO/giá vốn từng lô (F12) | Hạng 20 V2-15 §G. |

# H. TIÊU CHÍ NGHIỆM THU (cho Kiểm thử độc lập, kiểm 1 lần sau khi Code xong)

1. Hàng hạng mục S12 vừa 1.000px ở cửa sổ 1280 (đo bằng code, không nhìn mắt).
2. VAT theo dòng: dòng 8% hiện đúng ghi chú + cảnh báo sau 31/12/2026; tổng tiền đúng công thức (kiểm tay 3 báo giá: toàn 10%, có dòng 8%, có chiết khấu).
3. Lịch thanh toán: mặc định 40/40/20; tổng % phải = 100% (sai thì nút mờ); hợp đồng cũ giữ 50/50.
4. Giữ chỗ: duyệt báo giá → giữ chỗ đúng số BOM; từ chối/hết hạn → giải phóng; xuất hoàn thành → chuyển thành trừ tồn; hủy hợp đồng → giải phóng. Kiểm đủ 4 chuyển đổi.
5. Tồn khả dụng = Tồn cuối − Đang giữ chỗ (kiểm tay 3 mã: không giữ chỗ / giữ một phần / giữ vượt tồn → âm, hiện đỏ).
6. PO: chỉ gợi ý khi tồn khả dụng < nhu cầu; bấm "Tạo phiếu nhập" chỉ tạo phiếu nháp (không tự tạo đơn đặt hàng, không tự trừ tồn).
7. Phiếu nhập không có đơn giá thì không lưu được; phiếu Lưu tạm không đổi tồn; Hoàn thành mới đổi tồn; hủy phiếu Hoàn thành cộng lại tồn.
8. Soạn hợp đồng: xem trước A4 đúng mẫu + tiền bằng chữ đúng (kiểm 3 số: 0, 1.000.000, 1.234.567.890); xuất PDF được; mã vẫn HD-000001.
9. Phụ lục phát sinh: duyệt → doanh thu S17 tăng đúng số + tin Zalo soạn sẵn trong S16 (không tự gửi).
10. P&L: doanh thu/giá vốn/lợi nhuận/biên đúng công thức với dữ liệu mẫu tự tạo (tính tay đối chiếu); cờ vàng < 22% / đỏ < 10% theo tham số S6 (đổi tham số → cờ đổi theo; không có hằng số 22/10 trong code tính toán).
11. 5 mẫu Zalo: placeholder tự điền đúng từ dữ liệu; placeholder thiếu dữ liệu → tô vàng, không gửi tin còn `{...}`.
12. Nhắc 17:30 (R6) kích hoạt đúng giờ; R1–R5 (07:00) không đổi.
13. Vai trò: Sale thấy S11/S12/S14/S16, không thấy S13/S17/cột tiền; Thủ kho thấy S8/S9/S10 + S17 ẩn biên; không có vai trò KTS 3D trong danh sách.
14. S7: lọc Giai đoạn + Kỳ báo cáo hoạt động; dòng phụ giá trị tồn kho đúng số; ẩn với vai trò không được xem tiền.
15. Không lọt phạm vi V2.1+: không màn bảo hành, không gửi OA/ZNS, không ký điện tử, không tự tạo nhóm Zalo, không tự động chuỗi 5 bước, không kho lô/FEFO.

---
*Bàn giao: Trưởng phòng Thiết kế UI → Giám đốc. Giám đốc duyệt spec rồi giao Code chẻ tickets (theo luồng grill → spec → tickets → implement TDD → code-review → handoff).*
