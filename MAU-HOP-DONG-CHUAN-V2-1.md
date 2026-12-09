# MẪU HỢP ĐỒNG CHUẨN — SEED CHO S6 (V2.1, VIỆC 105)

- **Ngày:** 09/12/2026 — việc 105, theo lệnh Giám đốc (handoff 13:45).
- **Mục đích:** văn bản mẫu hợp đồng A4 làm **mẫu mặc định trong S6** (§C-S6 spec V2.1) — Code seed làm mẫu chuẩn, Admin sửa được. Giám đốc duyệt văn bản này trước khi Code seed.
- **Cơ sở (không bịa điều khoản mới):** (1) `ContractPdfWriter` hiện có (`code/src/TaskTrackerPro.Core/QuotePdfWriter.cs:120` — nội dung/điều khoản đang dùng: tiêu đề, thông tin công ty, mã HĐ/mã báo giá, khách hàng, công trình, giá trị, lịch thanh toán, điều khoản thanh toán `quote.TermsText`, không bao gồm `quote.Exclusions`, ký tay — không ký điện tử ở pha 1); (2) Bộ quy tắc nghiệp vụ việc 99 (§3 đã chốt 13:25 09/12/2026 — D1/D2/D5/D6/D9/D12/D14/D15/D17); (3) các trường dữ liệu đã có trong app (`Contract`, `Quote`, `PaymentInstallment`, `AppSettings` — đã kiểm chứng `Models.cs`).
- **Phạm vi:** chỉ điều khoản thuộc V2.1. **Không** đưa vào: bảo hành (D16 — V2.1+), ký điện tử (V2.1+), chuỗi 5 bước tự động (D27 — V2.1+), webhook/Zalo thật (D8 — tầng trả phí).
- **Lưu ý về "đặt cọc 50%":** số 50% là **mặc định cũ của V2** (`Quote.DepositPercent = 50`, quyết V2-12) — §3.A-D1 đã chốt **lịch N đợt mặc định 40/40/20**, thay 50/50 làm mặc định mới. Mẫu này dùng lịch 40/40/20; đợt 1 (40% tạm ứng khi ký) chính là khoản đặt cọc. Hợp đồng đã ký trước V2.1 giữ lịch cũ 50/50 — không sửa ngược. Nếu Giám đốc muốn giữ câu "đặt cọc 50%" trong mẫu thì báo để sửa trước khi seed.
- **Chỗ trống có chủ đích:** các mục "Điều khoản chung" ở cuối mẫu là **khung chờ xưởng điền** (phạt chậm, bất khả kháng, tranh chấp...) — trên đĩa không có văn bản điều khoản chung của xưởng nên phòng không tự viết số liệu pháp lý (xem §3 "Cần xưởng bổ sung"). Mẫu vẫn seed được ngay (khung mục + placeholder) theo đúng lệnh — T1/T2 seed khung trước, không chặn Code.

---

# PHẦN 1 — VĂN BẢN MẪU (seed vào S6, Admin sửa được)

## HỢP ĐỒNG THI CÔNG NỘI THẤT

Số: {Mã hợp đồng} — Căn cứ Báo giá số {Mã báo giá}

**Căn cứ:**
- Báo giá số {Mã báo giá} ngày {Ngày báo giá} đã được Bên B xác nhận;
- Thỏa thuận giữa hai bên về việc thi công nội thất cho công trình {Tên công trình};
- Luật Giao dịch điện tử 2023 (Điều 8, 11) về giá trị pháp lý của biên bản nghiệm thu điện tử trong app.

**BÊN A — BÊN THI CÔNG:**
- Tên công ty: {Tên công ty}
- Địa chỉ: {Địa chỉ công ty}
- Liên hệ: {Liên hệ công ty}
- Mã số thuế: {Mã số thuế bên A — điền tay}
- Đại diện: {Đại diện bên A — điền tay} — Chức vụ: {Chức vụ đại diện bên A — điền tay}

**BÊN B — KHÁCH HÀNG (CHỦ ĐẦU TƯ):**
- Họ tên: {Tên khách hàng}
- Địa chỉ: {Địa chỉ khách hàng}
- Điện thoại: {Số điện thoại khách hàng}
- Mã số thuế / CCCD: {Mã số thuế bên B — điền tay}

Hai bên thỏa thuận ký hợp đồng thi công nội thất với các điều khoản sau:

### Điều 1. Đối tượng hợp đồng

1.1. Bên A nhận thi công nội thất cho công trình {Tên công trình} theo đúng hạng mục trong bảng phụ lục khối lượng kèm theo (lấy từ Báo giá số {Mã báo giá}):

{Bảng hạng mục}

1.2. Vật tư sử dụng theo đúng chủng loại, quy cách trong báo giá đã duyệt. Vật tư thay đổi (nếu có) chỉ thực hiện qua phụ lục phát sinh (Điều 5).

### Điều 2. Giá trị hợp đồng

2.1. Tổng giá trị hợp đồng: **{Tổng giá trị}** (Bằng chữ: *{Tổng bằng chữ}*).

2.2. Giá trên đã bao gồm thuế VAT theo từng hạng mục: mặc định **10%**; hạng mục thuộc diện giảm áp dụng **8%** theo NQ 204/2025/QH15 + NĐ 174/2025/NĐ-CP (mức giảm 8% hết hạn 31/12/2026 — từ 01/01/2027 quay lại 10% nếu không có văn bản gia hạn).

2.3. Giá trị hợp đồng chỉ thay đổi khi có phụ lục phát sinh đã duyệt (Điều 5). Mọi thay đổi khác phải được hai bên xác nhận bằng văn bản.

### Điều 3. Lịch thanh toán

3.1. Bên B thanh toán cho Bên A theo lịch sau (mặc định 3 đợt — cấu hình được số đợt + % + mốc thi công):

{Lịch thanh toán}

3.2. Đợt 1 (tạm ứng) thanh toán khi ký hợp đồng. Đợt cuối thanh toán khi nghiệm thu bàn giao. Mỗi đợt Bên B xác nhận [Đã thu tiền] kèm ngày thu + phương thức thanh toán.

3.3. Số tiền mỗi đợt = % đợt × Tổng giá trị hợp đồng (Điều 2.1). Trường hợp có phụ lục phát sinh, tổng giá trị tính theo Điều 5.2.

### Điều 4. Tiến độ thi công và nghiệm thu

4.1. Tiến độ thi công theo kế hoạch đã thống nhất trong app (bảng tiến độ Gantt của công trình). Ngày bắt đầu: {Ngày bắt đầu — điền tay}. Ngày bàn giao dự kiến: {Ngày bàn giao — theo Gantt}.

4.2. Nghiệm thu thực hiện trong app theo từng giai đoạn thi công (8 giai đoạn: Khảo sát + đo đạc · Thiết kế · Báo giá + chốt vật tư · Đặt hàng + sản xuất/xuất kho · Thi công thô · Lắp đặt nội thất gỗ · Hoàn thiện · Nghiệm thu + bàn giao). Nghiệm thu bàn giao cuối cùng kèm biên bản điện tử trong app; biên bản có giá trị làm bằng chứng theo Luật Giao dịch điện tử 2023 (Điều 8, 11).

4.3. Điều khoản thanh toán riêng (từ báo giá): {Điều khoản thanh toán}

4.4. Không bao gồm: {Không bao gồm}

### Điều 5. Phụ lục phát sinh

5.1. Hạng mục làm thêm hoặc điều chỉnh sau khi ký hợp đồng được quản lý bằng phụ lục phát sinh (mã PL-000001...). Phụ lục chỉ có hiệu lực khi được hai bên duyệt.

5.2. Khi phụ lục được duyệt, giá trị phát sinh (tăng hoặc giảm) tự động cộng vào tổng doanh thu thực tế của công trình, và Bên A thông báo xác nhận lên nhóm Zalo dự án.

### Điều 6. Quyền và nghĩa vụ hai bên

6.1. **Bên A:** thi công đúng hạng mục, chủng loại vật tư và tiến độ đã thống nhất; cập nhật % hoàn thành và ảnh Trước/Trong/Sau theo từng việc trong app; thông báo kịp thời khi có vướng mắc ảnh hưởng tiến độ.

6.2. **Bên B:** thanh toán đúng lịch (Điều 3); tạo điều kiện mặt bằng thi công; xác nhận nghiệm thu trong app theo từng giai đoạn (Điều 4.2).

6.3. Mỗi phiếu xuất kho vật tư cho công trình này gắn với việc thi công cụ thể trong app (để hạch toán giá vốn theo việc).

### Điều 7. Điều khoản chung — [XƯỞNG BỔ SUNG]

*[Chưa có văn bản trên đĩa — xưởng bổ sung trước khi dùng mẫu này làm văn bản ký chính thức. Các mục cần có: bảo hành (kết cấu 24 tháng, phụ kiện 12 tháng — số đã chốt §3.A, áp dụng khi tính năng bảo hành làm ở V2.1+); phạt chậm thanh toán / chậm bàn giao (mức % + cách tính); bất khả kháng; giải quyết tranh chấp (thương lượng → tòa án có thẩm quyền); chấm dứt hợp đồng; số bản hợp đồng + hiệu lực.]*

---

**ĐẠI DIỆN BÊN A** (Ký, ghi rõ họ tên, đóng dấu nếu có)

Ngày ký: {Ngày ký}

**BÊN B — KHÁCH HÀNG** (Ký, ghi rõ họ tên)

Ngày ký: {Ngày ký}

*(Ký tay trên giấy — không ký điện tử ở V2.1. Đính kèm ảnh/scan hợp đồng đã ký khi chuyển trạng thái "Đã ký" trong app.)*

---

# PHẦN 2 — BẢNG PLACEHOLDER (app tự điền khi soạn — theo §C-S6 spec V2.1)

| Placeholder | Tự điền từ dữ liệu app | Điền tay nếu trống |
|---|---|---|
| {Mã hợp đồng} | `Contract.Code` (HD-000001) | — |
| {Mã báo giá} | `Quote.Code` (BG-000001) | — |
| {Ngày báo giá} | `Quote.QuoteDate` (dd/MM/yyyy) | — |
| {Tên công ty} | `AppSettings.CompanyName` (nhập ở S6) | Hiện "Chưa nhập thông tin công ty — vào Cài đặt" như `ContractPdfWriter` hiện tại |
| {Địa chỉ công ty} | `AppSettings.CompanyAddress` | Bỏ dòng nếu trống |
| {Liên hệ công ty} | `AppSettings.CompanyContact` | Bỏ dòng nếu trống |
| {Tên khách hàng} | `Contract.CustomerName` | — |
| {Địa chỉ khách hàng} | `Quote.CustomerAddress` | Bỏ dòng nếu trống |
| {Số điện thoại khách hàng} | `Quote.CustomerPhone` | Bỏ dòng nếu trống |
| {Tên công trình} | `Contract.ProjectName` | — |
| {Bảng hạng mục} | Dòng hạng mục của báo giá (Mô tả · Số lượng · Đơn vị · Đơn giá · VAT · Thành tiền) | — |
| {Tổng giá trị} | `Contract.TotalValue` (VNĐ, = tổng cộng báo giá) | — |
| {Tổng bằng chữ} | Hàm đổi số thành chữ tiếng Việt (viết trong code, §F3 spec V2.1) | — |
| {Lịch thanh toán} | `PaymentInstallments` của hợp đồng (Đợt · % · Số tiền · Mốc thi công · Hạn · Trạng thái) — mặc định 3 đợt 40/40/20 (D1) | — |
| {Ngày ký} | `Contract.SignDate` (dd/MM/yyyy) | Điền tay khi in trước khi ký |
| {Điều khoản thanh toán} | `Quote.TermsText` | Bỏ mục 4.3 nếu trống |
| {Không bao gồm} | `Quote.Exclusions` | Bỏ mục 4.4 nếu trống |
| {Ngày bắt đầu} / {Ngày bàn giao} | Chưa có trường trong app — lấy từ Gantt (kế hoạch) khi có; hiện tại điền tay | **Điền tay** |
| {Mã số thuế bên A/B}, {Đại diện bên A}, {Chức vụ đại diện bên A} | Chưa có trường trong app | **Điền tay** |

Quy tắc render (theo mẫu `ContractPdfWriter` hiện tại): placeholder nào không có dữ liệu thì **bỏ cả dòng** (không in "{...}" thô ra giấy); riêng các mục "điền tay" thì in dòng trống có gạch chân để ký tay điền vào.

---

# PHẦN 3 — NGUỒN TỪNG ĐIỀU KHOẢN (theo lệnh bàn giao)

| Mục trong mẫu | Nguồn | Ghi chú |
|---|---|---|
| Tiêu đề + Số HĐ + Căn cứ Báo giá | `ContractPdfWriter` (dòng "HOP DONG", "Ma hop dong / Bao gia goc") | Giữ nguyên nội dung, chỉ trình bày lại dạng hợp đồng A4 |
| Căn cứ Luật GDĐT 2023 Điều 8, 11 | `AcceptancePdfWriter` (dòng "Bien ban co gia tri lam bang chung theo Luat Giao dich dien tu 2023 (Dieu 8, 11)") | Đã có trong app — dùng lại nguyên văn |
| Thông tin Bên A (tên/địa chỉ/liên hệ) | `AppSettings.CompanyName/Address/Contact` + `ContractPdfWriter` (in đầu HĐ, trống thì nhắc vào Cài đặt) | Không bịa địa chỉ/MST — MST + đại diện là placeholder điền tay |
| Thông tin Bên B (tên/địa chỉ/SĐT) | `Contract.CustomerName` + `Quote.CustomerPhone/CustomerAddress` | Đã có trong dữ liệu |
| Điều 1 — Đối tượng + bảng hạng mục | Tài liệu gốc §II.2.2 ("xuất bảng phụ lục khối lượng") + `QuotePdfWriter` (bảng dòng báo giá) | Bảng hạng mục lấy từ báo giá đã duyệt |
| Điều 1.2 — Vật tư đúng chủng loại; thay đổi qua phụ lục | Q-B9 (phụ lục phát sinh) + Q-K5 (giữ chỗ vật tư theo báo giá/HĐ) | Diễn đạt từ luồng đã duyệt, không thêm nghĩa vụ mới |
| Điều 2.1 — Tổng giá trị + tiền bằng chữ | Q-B8 (D12): "tự quy đổi tổng tiền sang Bằng chữ tiếng Việt khi chốt" | Hàm đổi số thành chữ viết trong code (§F3 spec V2.1) |
| Điều 2.2 — VAT 10% / 8% + hết hạn 31/12/2026 | §3.A-D2 đã chốt + NQ 204/2025/QH15 + NĐ 174/2025/NĐ-CP (nguồn kiểm 09/12/2026) | Chữ ghi chú lấy nguyên văn từ §C-S12 spec V2.1 |
| Điều 2.3 — Giá trị chỉ đổi khi có phụ lục duyệt | Q-B9 (D14): phụ lục duyệt → cộng vào doanh thu thực tế | — |
| Điều 3.1 — Lịch N đợt, mặc định 40/40/20 | §3.A-D1 đã chốt (40/40/20: Tạm ứng / Giao hàng tại xưởng / Nghiệm thu) | Đợt 1 = đặt cọc (xem lưu ý đầu file về 50%) |
| Điều 3.2 — Đợt 1 khi ký; đợt cuối khi nghiệm thu; [Đã thu tiền] | Q-B6 (V2 đã duyệt: nút [Đã thu tiền] từng đợt, ghi ngày + phương thức) + `PaymentInstallment` ("Đợt 1 = đặt cọc (hạn = ngày ký)") | — |
| Điều 4.1 — Tiến độ theo Gantt; 8 giai đoạn | Q-T1 (8 giai đoạn TTP đã duyệt, V2) | Ngày bắt đầu/bàn giao: điền tay (chưa có trường riêng) |
| Điều 4.2 — Nghiệm thu trong app + biên bản điện tử | Q-F4 (V2 đã duyệt) + Luật GDĐT 2023 Điều 8, 11 | — |
| Điều 4.3/4.4 — Điều khoản thanh toán / Không bao gồm | `ContractPdfWriter` (`quote.TermsText` / `quote.Exclusions`) | Lấy nguyên văn từ báo giá |
| Điều 5 — Phụ lục phát sinh | Q-B9 (D14): quản lý hạng mục làm thêm/điều chỉnh; duyệt → cộng doanh thu P&L + thông báo Zalo | Mã PL-000001 theo §C-S14 spec V2.1 |
| Điều 6.1 — Cập nhật % + ảnh Trước/Trong/Sau | V1 đã duyệt (ảnh bắt buộc khi hoàn thành, nhất là việc ẩn) | Diễn đạt từ luồng đã duyệt |
| Điều 6.3 — Phiếu xuất gắn việc thi công | Q-K6 (V1.3 đã có: mỗi PXK bắt buộc gắn việc cụ thể) | — |
| Điều 7 — Điều khoản chung | **Chưa có văn bản trên đĩa** | Khung chờ xưởng điền (xem §3 dưới) |
| Chữ ký — ký tay, không ký điện tử | `ContractPdfWriter` ("Ky tay tren giay — khong ky dien tu o pha 1") + Q-B7 ("Đã ký" yêu cầu ngày ký + đính kèm ảnh/scan) | Ký điện tử là V2.1+ |

---

# PHẦN 4 — CẦN XƯỞNG BỔ SUNG / GIÁM ĐỐC QUYẾT TRƯỚC KHI DÙNG LÀM VĂN BẢN KÝ CHÍNH THỨC

1. **Điều khoản chung (Điều 7):** phạt chậm thanh toán / chậm bàn giao (mức % + cách tính), bất khả kháng, giải quyết tranh chấp, chấm dứt hợp đồng, số bản hợp đồng + hiệu lực. Phòng không tự viết số liệu pháp lý vì trên đĩa không có văn bản điều khoản chung của xưởng.
2. **Bảo hành:** số đã chốt §3.A (kết cấu 24 tháng, phụ kiện 12 tháng, nhắc trước 30 ngày) — nhưng tính năng bảo hành làm ở **V2.1+** (D16) nên chưa đưa điều khoản bảo hành vào mẫu này. Khi làm V2.1+, thêm Điều bảo hành vào mẫu.
3. **"Đặt cọc 50%":** xem lưu ý đầu file — mẫu dùng 40/40/20 theo D1 đã chốt. Nếu Giám đốc muốn giữ câu "đặt cọc 50%" thì báo để sửa mẫu trước khi seed.
4. **Trường điền tay:** mã số thuế, đại diện pháp luật, ngày bắt đầu/bàn giao — xưởng điền tay khi ký, hoặc Giám đốc quyết thêm trường vào app ở vòng sau (không thêm trong V2.1 — ngoài phạm vi spec đã duyệt).

---
*Bàn giao: Trưởng phòng Thiết kế UI → Giám đốc (việc 105). Giám đốc duyệt văn bản này rồi giao Code seed làm mẫu mặc định trong S6 (T1/T2 seed khung mục + placeholder trước để không chặn Code). Không sửa code, không đẩy main.*
