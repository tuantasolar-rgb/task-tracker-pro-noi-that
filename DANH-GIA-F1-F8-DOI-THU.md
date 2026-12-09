# SO SÁNH ĐỐI THỦ CHO F1 + F4 — VIỆC 102 (09/12/2026)

- Mục đích: so sánh đối thủ cho 2 điểm chặn F1 (badge "N TV" tương phản 3,86:1) và F4 (Table S1 chỉ 4/7 cột sắp xếp được) của Kiểm thử độc lập V2-15, để Phòng kết luận lỗi thật hay hiểu sai spec.
- Phương pháp: dùng lại `NGHIEN-CUU-LAI-95.md` (§1 tiêu chí 5, §2 S1/S8/S16, §7.2) và `NGHIEN-CUU-LIEN-TUC.md` (Đợt 4/5: Buildertrend, ClickUp, 1Office, AMIS, KiotViet); kiểm thêm trên web công khai ngày 09/12/2026 (WCAG, Material Design, ClickUp, GitHub Primer, hướng dẫn thiết kế bảng dữ liệu). Không clone/cài/chạy code, không đăng nhập, không paywall/captcha. Chỗ nào không tìm được nguồn thì ghi rõ "chưa xác minh được", không đoán.
- Đối chiếu nội bộ (đã kiểm bằng code/spec trên đĩa, không phải ý kiến đối thủ): F1 — badge `{N} TV` ở `ZaloView.xaml.cs` (GroupRow, nền `CardBorder`, chữ `TextSub` 13px); F4 — `TaskListView.xaml.cs:225-231,258-305` (4 cột sắp xếp được, 3 cột không); spec `THIET-KE-UI-V2-15.md` §A1 (bảng token), §A3 (sàn chữ 13px), §D5 (Table S1, dòng 468).

## F1 — Badge "N TV" tương phản 3,86:1 theme sáng

### Sự thật đã kiểm chứng (nội bộ, không phải đối thủ)

- Badge là số thành viên nhóm Zalo: `{MemberCount} TV` (TV = thành viên), chữ 13px thường, `Foreground = TextSub`, `Background = CardBorder`, bo 4px, lề 6/2/6/2 — `ZaloView.xaml.cs`, hàm `GroupRow`. Giám đốc đã kiểm điểm: đúng TextSub trên CardBorder (khớp báo cáo Kiểm thử).
- Token theme sáng theo spec §A1: `TextSub = #64748B`, `CardBorder = #E2E8F0` (viền thẻ — code dùng màu viền làm nền badge, tạo ra cặp màu ngoài 30 cặp token đã kiểm).
- **Tự tính lại tỷ lệ từ token spec (công thức tương phản tương đối WCAG):** `#64748B` trên `#E2E8F0` = **3,86:1 — khớp đúng số của Kiểm thử** (không phải số bịa). Cùng cách tính: `TextSub` trên nền thẻ trắng `#FFFFFF` = 4,76:1 (đạt); `TextMain #0F172A` trên `#E2E8F0` = 14,48:1 (đạt). Theme tối: `TextSub #C6CBD8` trên `CardBorder #2A2F3F` = 8,21:1 (đạt) — **F1 chỉ sai ở theme sáng**.
- Spec §A1 quy tắc chữ màu: "Không bao giờ dùng màu tô làm màu chữ trên nền sáng — tương phản dưới 4,5:1" và §H nghiệm thu: "tương phản chữ ≥ 4,5:1 ở cả 2 theme (kiểm bằng script)". Badge này lọt qua vì cặp TextSub/CardBorder không nằm trong 30 cặp token đã kiểm.

### Ngưỡng WCAG — 3:1 không áp dụng cho badge này

| Loại nội dung | Ngưỡng AA (WCAG 2.1/2.2) | Áp cho badge "N TV"? |
|---|---|---|
| Chữ thường (< 18pt / < 14pt bold, tức < 24px / < 18,66px bold) | **4,5:1** (tiêu chí 1.4.3) | **Có — 13px thường → phải đạt 4,5:1** |
| Chữ lớn (≥ 24px, hoặc ≥ 18,66px bold) | 3:1 (tiêu chí 1.4.3) | Không — 13px thường không phải chữ lớn |
| Thành phần giao diện phi chữ (viền, icon, focus, biểu đồ) | 3:1 (tiêu chí 1.4.11) | Không — đây là chữ có nghĩa (số thành viên), không phải icon/viền trang trí |
| Chữ trang trí, logo, phần tử disabled | Miễn | Không — badge mang thông tin thật (số thành viên nhóm) |

Nguồn: W3C WCAG 2.1/2.2, tiêu chí 1.4.3 + 1.4.11 (kiểm 09/12/2026, nhiều nguồn khớp nhau — xem §Nguồn). **Kết luận ngưỡng: 3,86:1 KHÔNG chấp nhận được cho badge này.** Không có cách nào viện ngưỡng 3:1: tăng cỡ chữ hay in đậm cũng không đổi ngưỡng (chữ lớn phải từ 24px, hoặc 18,66px bold trở lên).

### Đối thủ / hệ thiết kế làm badge chữ nhỏ thế nào

| Nguồn | Cách làm | Liên hệ F1 |
|---|---|---|
| GitHub Primer — Label | Label 2 cỡ (medium/large), chữ ngắn dễ quét; màu label "được chọn lọc kỹ để đảm bảo tương phản tối ưu với nền"; có biến thể **outlined (nền trong suốt + viền màu)** bên cạnh filled (nền đặc + chữ tương phản). Label chuẩn 14px/500. | Mẫu đúng cho F1: hoặc filled với cặp chữ-nền đã kiểm tương phản, hoặc outlined — **không dùng màu viền làm nền + chữ phụ mờ**. |
| Material Design — Data tables (tiêu đề cột) | Tiêu đề cột 12sp Medium, 54% đen trên nền trắng — chữ phụ nhưng vẫn là cặp đã tính; cột đang sắp xếp dùng 87% đen (đậm hơn) + icon. | Nguyên tắc chung: chữ phụ được phép nhạt hơn chữ chính, nhưng vẫn phải đạt ngưỡng của cỡ chữ đó — không có ngoại lệ "chữ phụ được dưới 4,5:1". |
| Nghiên cứu 95 (§1 tiêu chí 5, §5) | Demo dùng `text-xs` (12px) 68 lần bị đánh là quá nhỏ/dày; chuẩn TTP giữ sàn 13px + tương phản 4,5:1 — "phải giữ". S8 demo: dòng sắp hết tô `bg-rose-50/60` (nền mờ + chữ, không phải chữ mờ trên nền đậm). | TTP đã tự đặt chuẩn 4,5:1 cho mọi chữ; badge 3,86:1 là **tự vi phạm chuẩn của chính mình**, không phải chuẩn đối thủ cao hơn chuẩn mình. |
| KiotViet / 1Office / AMIS / FastWork / Base.vn / Buildertrend | Chưa xác minh được cặp màu badge cụ thể của từng hãng (không có tài liệu công khai về token màu badge; mô tả giao diện trong nghiên cứu 95 chỉ bằng chữ, chưa quan sát ảnh chụp màn hình thật). | Không dùng làm căn cứ. Kết luận F1 dựa trên WCAG + Primer + chuẩn nội bộ TTP — đã đủ. |

### Kết luận F1 — LỖI THẬT, CẦN SỬA (mức nhỏ, sửa 1 chỗ)

- **3,86:1 không chấp nhận được.** Badge là chữ thường 13px có nghĩa → ngưỡng 4,5:1. Lỗi thật, vi phạm quy tắc chữ màu §A1 + nghiệm thu §H của chính spec V2-15.
- **Cách sửa gợi ý (xếp theo thứ tự ưu tiên):**
  1. **Bỏ nền fill, giữ viền outline** (mẫu Primer `Label--outline`): `Background` trong suốt + `BorderBrush = CardBorder` + `BorderThickness = 1`, giữ chữ `TextSub` 13px — chữ lúc này nằm trên nền thẻ trắng `#FFFFFF` = **4,76:1, đạt**, giữ nguyên vẻ nhẹ của badge, không đụng token toàn cục.
  2. **Đổi chữ sang `TextMain #0F172A`, giữ nền `CardBorder`** = 14,48:1, đạt — nhưng badge nặng hơn (chữ đậm như tiêu đề), chỉ dùng nếu muốn badge nổi.
  3. **Không làm:** tăng cỡ chữ hay in đậm (13px bold vẫn dưới ngưỡng chữ lớn 18,66px bold nên vẫn cần 4,5:1); đổi token `TextSub` toàn cục (ảnh hưởng mọi chữ phụ trong app); đổi nền badge sang màu khác mà không tính lại (nền càng đậm thì TextSub càng chìm — VD nền `#CBD5E1` chỉ còn ~3,2:1).
- **Ghi chú cho vòng sửa:** cặp TextSub/CardBorder phải đưa vào danh sách cặp token kiểm bằng script (hiện 30 cặp chưa có cặp này) để không lọt lỗi tương tự ở badge/chip khác.

## F4 — Table S1 chỉ 4/7 cột sắp xếp được

### Sự thật đã kiểm chứng (nội bộ, không phải đối thủ)

- 7 cột Table S1 (spec §D5, dòng 468): Mã · Tiêu đề · Dự án · Người · Hạn · Trạng thái · % — hàng cao 36px, chữ 13px, "bấm tiêu đề cột để sắp xếp (mũi tên ↑/↓ 13px)".
- Code `TaskListView.xaml.cs:225-231`: sắp xếp được — **Mã** (`TaskSortColumn.Code`), **Hạn** (`DueDate`), **Trạng thái** (`Status`), **%** (`Percent`); không sắp xếp được — **Tiêu đề, Dự án, Người** (truyền `null`). Chú thích code dòng 258-259 ghi rõ: "Cột sắp xếp được (Mã/Hạn/Trạng thái/%) bấm được, hiện mũi tên ↑/↓ 13px ở cột đang sắp xếp; cột thường chỉ là nhãn." Sắp xếp mặc định: Hạn tăng dần; bấm % lần đầu thì giảm dần (hợp lý — % cao trước).
- Spec §D5 viết "bấm tiêu đề cột để sắp xếp" **không giới hạn cột nào** — đọc theo chữ thì là cả 7 cột. Code làm 4/7. Đây là chỗ spec và code lệch nhau.

### Đối thủ / chuẩn thiết kế: sắp xếp là tính năng theo từng cột, nhưng cột chữ TÊN thì sắp xếp được

| Nguồn | Cách làm | Liên hệ F4 |
|---|---|---|
| Material Design — Data tables | Sắp xếp là tính năng **theo từng cột** (không phải cả bảng hoặc không cột nào): cột sắp xếp được thì hover hiện icon sắp xếp mờ (báo cho người dùng biết cột đó bấm được); cột đang sắp xếp hiện mũi tên ↑/↓ + tên cột đậm hơn; bấm lần nữa đảo chiều. | Chuẩn cho phép chỉ một số cột sắp xếp được — **nhưng phải báo rõ cột nào bấm được** (icon khi hover). Code TTP đã có mũi tên ở cột đang sắp xếp; cần kiểm tra cột sắp xếp được có hiện icon mờ khi hover không (hiện tooltip "Bấm để sắp xếp" ở dòng 279 — chỉ kiểm tra khi sửa). |
| ClickUp — Table/List view | Bấm tiêu đề cột để sắp xếp (tăng dần → giảm dần → bỏ sắp xếp); sắp xếp được theo **Name (A–Z), Priority, Due date, Start date, Assignee (theo tên A–Z), Custom fields** (số, dropdown...); mũi tên nhỏ hiện ở cột đang sắp xếp. **Ngoại lệ: "some columns may not be sortable if they are only for display and do not support ordering"** — chỉ cột chỉ-để-hiển thị, không có thứ tự, mới không sắp xếp được. | **Trực tiếp áp cho F4:** Tiêu đề (Name), Dự án và Người (Assignee) là đúng loại cột ClickUp sắp xếp được theo A–Z. Không có lý do theo chuẩn để 3 cột chữ này không sắp xếp được. |
| Hướng dẫn thiết kế bảng dữ liệu (tổng hợp IBM Carbon, Material Design, Shopify Polaris, Atlassian; tham chiếu NN/g "Designing Better Data Tables") | "Make columns sortable where comparison is meaningful" — **sắp xếp được:** số (giá, số lượng, điểm), ngày (tạo, cập nhật), trạng thái (trạng thái có thứ tự: Active > Pending > Inactive), tên chữ (A–Z). **Không sắp xếp được:** trường văn bản tự do không có thứ tự có nghĩa, cột hành động, cột chỉ có icon. Hiển thị trạng thái sắp xếp: chưa sắp xếp `↕`, tăng dần `↑`, giảm dần `↓` — không bao giờ để người dùng đoán. | Cả 7 cột TTP đều thuộc nhóm "sắp xếp được": Mã/Tiêu đề/Dự án/Người = tên chữ (A–Z); Hạn = ngày; Trạng thái = trạng thái có thứ tự; % = số. **Không cột nào thuộc nhóm "không sắp xếp được"** (không có cột hành động, không có cột văn bản tự do). |
| W3C — ví dụ bảng sắp xếp được (APG) | Tiêu đề cột sắp xếp được đặt trong `<button>` thật, `aria-sort` trên đúng 1 cột đang sắp xếp; hướng sắp xếp báo bằng hình mũi tên (không chỉ bằng màu). | Mẫu affordance: cột bấm được phải nhìn ra là bấm được (button + mũi tên), cột không bấm được không có button. |
| 1Office / AMIS / KiotViet / Buildertrend | **Chưa xác minh được** chi tiết sắp xếp theo từng cột của 4 hãng này (tài liệu help công khai không ghi rõ cột nào sắp xếp được; nghiên cứu 95/Đợt 4-5 không ghi). | Không dùng làm căn cứ. Kết luận F4 dựa trên Material Design + ClickUp + hướng dẫn bảng dữ liệu — đã đủ, vì đây là chuẩn chung của bảng dữ liệu, không phải tính năng riêng của một hãng. |

### Kết luận F4 — LỖI THẬT, NÊN SỬA THÀNH SẮP XẾP CẢ 7 CỘT

- **Nên sắp xếp cả 7 cột.** Cả 7 cột đều thuộc loại sắp xếp được theo chuẩn chung; 3 cột chữ (Tiêu đề, Dự án, Người) là đúng loại ClickUp sắp xếp theo A–Z. Giữ 4 cột là đi ngược chuẩn — người dùng bấm tiêu đề cột chữ mà không có gì xảy ra thì tưởng bảng hỏng (spec §D5 lại viết như thể bấm được).
- **Cách sửa gợi ý:** thêm 3 giá trị vào `TaskSortColumn` (Tiêu đề, Dự án, Người — sắp xếp theo chuỗi A–Z, không phân biệt hoa/thường); Trạng thái giữ sắp xếp theo thứ tự pipeline (không sắp xếp theo A–Z — trạng thái có thứ tự riêng, như hướng dẫn đã ghi); % giữ số học; Hạn giữ ngày. Chi phí thấp: sắp xếp trong bộ nhớ trên dữ liệu đã tải, không đổi truy vấn. Giữ nguyên affordance hiện có (mũi tên ↑/↓ 13px ở cột đang sắp xếp + tooltip "Bấm để sắp xếp"); kiểm tra cột sắp xếp được có hiện icon mờ khi hover không, theo mẫu Material Design.
- **Phương án dự phòng (chỉ dùng nếu Giám đốc quyết giữ 4 cột):** giữ code 4 cột, nhưng **sửa chữ spec §D5** thành "bấm tiêu đề cột Mã / Hạn / Trạng thái / % để sắp xếp" + ghi rõ "Tiêu đề, Dự án, Người không sắp xếp được" — và tiêu đề 3 cột đó không được có con trỏ tay/tooltip gợi bấm. Phương án này đi ngược chuẩn đối thủ (ClickUp sắp xếp được cả Name lẫn Assignee) nên chỉ là dự phòng, không phải đề xuất chính.

## Tổng kết

| Điểm | Kết luận | Mức | Cách sửa gợi ý |
|---|---|---|---|
| F1 | **Lỗi thật** — 3,86:1 dưới ngưỡng 4,5:1 cho chữ thường 13px; ngưỡng 3:1 không áp dụng (không phải chữ lớn, không phải phi chữ); theme tối 8,21:1 đạt nên chỉ sai theme sáng | Nhỏ | Bỏ nền fill, dùng viền outline (TextSub trên nền trắng = 4,76:1); hoặc chữ TextMain trên nền CardBorder (14,48:1). Đưa cặp này vào danh sách kiểm script. |
| F4 | **Lỗi thật** — cả 7 cột đều thuộc loại sắp xếp được theo chuẩn chung (ClickUp sắp xếp cả Name/Assignee A–Z); spec §D5 viết như thể bấm được cả 7 cột | Nhỏ | Sắp xếp cả 7 cột (thêm Tiêu đề/Dự án/Người A–Z; Trạng thái theo thứ tự pipeline). Dự phòng: giữ 4 cột + sửa chữ spec + bỏ gợi ý bấm ở 3 cột còn lại. |

## Nguồn

**Dùng lại (đã kiểm chứng các đợt trước):** `NGHIEN-CUU-LAI-95.md` (§1 tiêu chí 5; §2 S1/S8/S16; §7.2 bảng LICENSE); `NGHIEN-CUU-LIEN-TUC.md` (Đợt 4/5: Buildertrend, ClickUp, 1Office, AMIS, KiotViet).

**Nguồn mới kiểm ngày 09/12/2026:**
- WCAG 2.1/2.2 ngưỡng tương phản (4,5:1 chữ thường, 3:1 chữ lớn + phi chữ, 1.4.3/1.4.11): https://www.webtoolkit.tech/guides/color-contrast-and-wcag-accessibility ; https://labcolor.net/colour-accessibility-in-design-contrast-legibility-and-standards/ ; https://datatoolings.com/blog/wcag-color-contrast-guide/
- Material Design — Data tables (sắp xếp theo cột, icon mờ khi hover, mũi tên ở cột đang sắp xếp): https://m1.material.io/components/data-tables.html ; https://m2.material.io/components/data-tables
- ClickUp — Table/List view (sắp xếp theo tiêu đề cột; Name/Assignee A–Z; cột chỉ-để-hiển thị không sắp xếp được): https://consultevo.com/clickup-table-view-guide/ ; https://consultevo.com/clickup-sort-tasks-list-view/ ; https://clickup.com/features/table-view
- GitHub Primer — Label (cặp màu chọn lọc để tương phản tối ưu; biến thể outlined): https://primer-d384b3afcb-26139705.drafts.github.io/brand/components/Label/
- Hướng dẫn thiết kế bảng dữ liệu (cột nào sắp xếp được; ký hiệu ↕/↑/↓; tham chiếu NN/g + W3C APG): https://skills.lc/jeffreytse/grimoire-hub/jeffreytse-grimoire-hub-skills-design-ui-ux-skills-design-data-tables-skill-md ; https://artofstyleframe.com/blog/data-table-design-patterns-dashboards/ ; https://design.ramoslabs.com/patterns/data-tables/

**Chưa xác minh được (không đoán):** cặp màu badge cụ thể của KiotViet/1Office/AMIS/FastWork/Base.vn/Buildertrend; chi tiết sắp xếp theo từng cột của 1Office/AMIS/KiotViet/Buildertrend.
