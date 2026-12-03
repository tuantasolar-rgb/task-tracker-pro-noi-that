# Kế hoạch chi tiết — Task Tracker Pro Nội thất

> **Trạng thái:** CHỈ NGHIÊN CỨU — tài liệu + kế hoạch, không viết code.
> **Ngày lập:** 02/12/2026. **Lập bởi:** Phòng Nghiên cứu (đội Gemini AI).
> **Trình:** Giám đốc kiêm leader Muse → Chủ tịch Trần duyệt.
> **Quyết định cuối:** Chủ tịch Trần. Tài liệu này KHÔNG tự quyết phương án
> độc lập hay tích hợp (mục 8) — chỉ trình bày các phương án kèm ưu/nhược điểm.
>
> **Quyết định đã chốt 02/12/2026:** Chủ tịch Trần chốt **P3 — song song có
> cầu nối, độc lập trước gộp sau** (mục 8, mục 11). Các phương án P1/P2
> không chọn. Cùng ngày 02/12/2026, anh nói "Ok làm luôn" — chốt luôn
> 5 điểm còn lại theo đúng đề xuất trong kế hoạch (mục 11). **Cả 6 điểm
> đã chốt đủ.**

## 0. Tóm tắt 1 trang

**Sản phẩm:** công cụ theo dõi công việc cho đội thi công / thiết kế nội thất
(5–20 người: thiết kế, quản lý dự án, giám sát công trình, thợ mộc, điện,
sơn, vệ sinh). Một công việc = có dự án, có người làm, có hạn, có trạng thái,
có ảnh tiến độ, có vật tư liên quan — và có bằng chứng khi nghiệm thu.

**Vấn đề nó giải quyết:** hiện tại việc giao việc nằm rải rác ở Zalo, giấy,
Excel, trí nhớ. Việc ẩn (điện nước đi ngầm), việc thay đổi bằng miệng, ảnh
không gắn với đúng đầu việc là 3 nguồn tranh chấp và trễ tiến độ thường gặp
nhất. Giao việc v1 của InteriorERP chỉ giải được một nửa: giao + nhắc việc,
chưa có ảnh tiến độ, checklist, vật tư, nghiệm thu.

**Phạm vi V1 (đề xuất):** dự án → công việc → checklist → ảnh tiến độ
(trước/trong/sau, gắn ngày + người chụp) → vật tư đề xuất/đã dùng → nhắc
việc quá hạn/hôm nay/sắp tới → nghiệm thu từng việc (duyệt / trả lại sửa).
Desktop offline-first, tiếng Việt, miễn phí mặc định, chạy máy yếu.

**Không làm ở V1:** Gantt phức tạp, kế toán/chấm công/lương, chat nội bộ,
email/SMS/push, AI/VR, báo cáo tài chính. Xem mục 7.3.

**Điểm cần Trần chốt (mục 11):** (1) độc lập hay tích hợp vào module Giao
việc của InteriorERP; (2) nền tảng; (3) có app mobile cho thợ ở V1 hay chỉ
desktop + Web; (4) lưu ảnh ở đâu, giới hạn ra sao.

---

## Phương pháp nghiên cứu + mức độ tin cậy

- **Tổng hợp bằng Gemini:** 3 lệnh `gemini.py generate --model
  gemini-3-flash-preview` ngày 02/12/2026 — (a) so sánh đối thủ,
  (b) nhu cầu đội nội thất, (c) phương án nền tảng + giấy phép.
  Gemini dùng để tổng hợp, không phải nguồn sự thật cuối cùng.
- **Kiểm chứng bằng tìm kiếm:** giá các app đối thủ đối chiếu với trang
  giá/FAQ chính thức qua kết quả tìm kiếm ngày 02/12/2026 (xem mục Nguồn).
  Giá có thể đổi — ghi rõ ngày kiểm chứng, không dùng giá này để lập ngân
  sách mà không kiểm tra lại.
- **Nguồn nội bộ đã đọc:** `~/workspace/interior-erp/GIAO-VIEC-SPEC.md`
  (Giao việc v1: thực thể `TaskAssignment`, mã `NV-000001`, luồng
  Todo → InProgress → Done/Cancelled, 3 mã quyền `ASSIGNMENT_*`,
  nhắc việc chỉ trong app, Web-only ở v1).
- **CHƯA XÁC MINH — không được coi là sự thật khi giao code:**
  1. Động cơ DB thật của InteriorERP (đặc tả chỉ nhắc `AppDbContext`,
     không nêu rõ SQL Server hay SQLite trong các file đã đọc).
  2. Giá ClickUp hiện tại (xem mục 1.4 — các nguồn tháng 8 và tháng 11/2026
     mâu thuẫn nhau, hãng đã đổi tên gói).
  3. Giới hạn gói miễn phí của Todoist cho nhóm (Gemini nói "thường chỉ
     5 người" — chưa kiểm chứng, ghi là cần kiểm tra lại).
  4. Tính năng chi tiết của Microsoft To Do / Zalo To-Do trong phần Gemini
     tổng hợp — chỉ dùng làm hướng tham khảo, không phải đặc tả.
  5. Số liệu thị trường (số người dùng, thị phần) — tài liệu này không
     đưa số liệu thị trường vì không có nguồn kiểm chứng.

---

## 1. Nghiên cứu đối thủ

### 1.1. Bảng giá đã kiểm chứng (USD, tính theo tháng, thanh toán theo năm trừ khi ghi khác)

| App | Gói miễn phí | Gói trả phí (kiểm chứng 02/12/2026) | Ghi chú về giá |
|---|---|---|---|
| **Todoist** | Beginner: $0, tối đa 5 dự án cá nhân, 3 bộ lọc | Pro: $5/tháng ($60/năm), hoặc $7/tháng trả theo tháng. Business: $8/người/tháng ($96/người/năm), hoặc $10/người/tháng trả theo tháng | Nguồn: FAQ giá chính thức của Todoist, đọc lại 27/11/2026. Tăng giá 10/12/2025. Đội 10 người Business = $960/năm |
| **Asana** | Personal: $0, task + dự án không giới hạn, xem dạng list/board/calendar | Starter: $10,99/người/tháng, hoặc $13,49 trả theo tháng. Advanced: $24,99/người/tháng, hoặc $30,49 trả theo tháng | Nguồn: nhiều bảng giá độc lập, khớp nhau. Lưu ý: tài khoản miễn phí mới (từ 12/11/2025) có nguồn nói giới hạn 2 người, nguồn khác nói 10 người — mâu thuẫn, cần kiểm tra lại |
| **Trello** | Free: $0, tối đa 10 cộng tác viên + 10 bảng/workspace, 250 lượt automation/tháng, file 10 MB | Standard: $5/người/tháng ($6 trả theo tháng). Premium: $10 ($12,50). Enterprise: $17,50, chỉ trả theo năm, giá giảm khi đông người | Nguồn: trang giá Trello, kiểm chứng 10–11/2026. Automation (tên cũ Butler) là điểm phân biệt gói: Free 250 → Standard 1.000 → Premium không giới hạn lượt chạy |
| **ClickUp** | Free Forever: $0, task + thành viên không giới hạn, lưu trữ 60 MB, 5 Space | **MÂU THUẪN — cần kiểm tra lại:** nguồn tháng 8/2026: Unlimited $7, Business $12. Nguồn tháng 11/2026: Core $9, Business $17, Max $100. Hãng đã đổi tên gói cuối 2026 | Không dùng con số ClickUp trong tài liệu này để so sánh chi phí chính xác. Điểm chắc chắn: giá tính theo người, AI là gói cộng thêm ($9–$28/người/tháng theo nguồn cũ) |
| **Microsoft To Do** | Miễn phí với tài khoản Microsoft (theo tổng hợp Gemini — chưa kiểm chứng độc lập) | — | Chỉ dùng làm tham chiếu nhẹ, không phải đối thủ trực tiếp cho đội thi công |
| **Zalo To-Do** | Miễn phí, giao việc trong cửa sổ chat Zalo | — | Thực tế dùng nhiều nhất ở VN, nhưng không phải app quản lý dự án |

### 1.2. Tính năng, điểm mạnh, điểm yếu, bài học

**Todoist — nhẹ nhất, offline tốt nhất trong nhóm cloud.**
- Cốt lõi: danh sách việc, nhập nhanh bằng ngôn ngữ tự nhiên ("sơn phòng
  khách thứ 6"), ưu tiên, nhắc việc, xem dạng list/board/calendar (calendar
  chỉ gói Pro trở lên), subtask, nhãn, bộ lọc.
- Mạnh: app rất nhẹ, chạy tốt máy yếu; offline ổn định, đồng bộ lại khi có
  mạng; tiếng Việt khá tốt.
- Yếu cho đội nội thất: không có Gantt; không gắn ảnh tiến độ theo quy
  trình nghiệm thu; không quản lý vật tư; gói miễn phí giới hạn dự án/bộ
  lọc; làm việc nhóm thật sự phải lên Business ($8/người/tháng).
- Học được: nhập việc nhanh 1 dòng; màn "việc hôm nay" gọn; nhắc quá hạn
  rõ ràng. Tránh: dùng nó làm kho lưu tài liệu/bản vẽ.

**Asana — chuyên nghiệp nhất cho khâu thiết kế, đắt nhất.**
- Cốt lõi: task + subtask + phụ thuộc (task này chặn task kia), xem dạng
  list/board/timeline (Gantt)/calendar, trường tùy chỉnh, form, quy tắc
  tự động, phê duyệt, portfolio, workload.
- Mạnh: phân cấp Thiết kế sơ phác → 3D → bổ kỹ thuật rất rõ; luồng phê
  duyệt bản vẽ tốt; "My Tasks" gom việc của một người từ mọi dự án.
- Yếu cho đội nội thất: Timeline, trường tùy chỉnh, automation phải lên
  Starter ($10,99/người/tháng); automation Starter có nguồn nói giới hạn
  250 lượt/tháng; lên Advanced ($24,99) mới có goals/portfolio/workload
  — gấp 2,3 lần Starter. Nặng, cần đào tạo; hoàn toàn phụ thuộc mạng.
- Học được: task con + phụ thuộc; phê duyệt có lịch sử. Tránh: bê nguyên
  độ phức tạp (portfolio, goals) vào V1 cho đội 5–20 người.

**Trello — trực quan nhất cho thợ, trần thấp nhất.**
- Cốt lõi: bảng Kanban, thẻ kéo-thả qua các cột, checklist trong thẻ,
  đính kèm ảnh/file, trường tùy chỉnh (Standard trở lên), automation
  không cần code (trước đây gọi là Butler), xem thêm Calendar/Timeline/
  Table/Dashboard/Map (Premium trở lên).
- Mạnh: thợ nhìn là hiểu (cột = giai đoạn thi công: Khảo sát → Thiết kế
  → Đang thi công → Nghiệm thu); gắn ảnh vào thẻ rất nhanh; app mobile
  mượt tại công trình.
- Yếu cho đội nội thất: Free chỉ 10 bảng + 10 cộng tác viên/workspace,
  250 lượt automation/tháng — một bảng bận là hết quota giữa tháng;
  không có Gantt ở gói thấp; không quản lý vật tư/công nợ; dữ liệu ở
  cloud, offline hạn chế.
- Học được: cột theo tiến độ thật của công trình; checklist trong thẻ;
  automation đơn giản ("xong checklist → chuyển cột"). Tránh: nhồi quá
  nhiều ảnh nặng vào một thẻ; dựa vào automation miễn phí.

**ClickUp — nhiều tính năng nhất, nặng nhất.**
- Cốt lõi: task + subtask lồng nhau, nhiều người nhận, trường tùy chỉnh,
  phụ thuộc, task lặp lại, 15+ dạng xem (List, Board, Calendar, Gantt,
  Table, Timeline, Workload…), Docs, Chat, Dashboard, time tracking.
- Mạnh: gói miễn phí hào phóng (task không giới hạn); trường tùy chỉnh
  dùng được ngay cho vật tư (ví dụ: "số lượng gỗ", "đơn giá"); một
  workspace chứa task + tài liệu + báo cáo.
- Yếu cho đội nội thất: rất nặng — máy yếu chạy chậm; giao diện phức tạp,
  tốn thời gian đào tạo thợ; giá theo người + AI cộng thêm nên tổng chi
  phí thực cao hơn giá niêm yết gói cơ bản; hoàn toàn cloud.
- Học được: trường tùy chỉnh cho vật tư; trạng thái tùy chỉnh theo từng
  bảng; dashboard tổng quan. Tránh: bật mọi tính năng — rối đội ngũ.

**Nhóm tham chiếu Việt Nam / nhẹ:**
- **Zalo To-Do:** không cần học, ai cũng có Zalo, chạy tốt trên 4G yếu,
  gửi ảnh thi công từ điện thoại vào task rất nhanh. Nhưng quản lý rất
  sơ sài, không phân loại vật tư, không lưu trữ hồ sơ, file dễ trôi/mất.
  Bài học: giao việc phải làm được trong 30 giây, bằng nút bấm + ảnh,
  không bắt thợ gõ dài. Không dùng Zalo làm nơi lưu bản vẽ chính.
- **Microsoft To Do:** nhẹ, ổn định trên Windows, offline tốt, tiếng
  Việt đầy đủ, có màn "Ngày của tôi". Nhưng chỉ mạnh cho cá nhân/nhóm
  nhỏ việc đơn giản, thiếu phụ thuộc task, thiếu quản lý dự án.
  Bài học: màn "việc hôm nay" cho từng người.

### 1.3. Nhóm mã nguồn mở — chỉ học ý tưởng, phân rõ giấy phép

| App | Giấy phép (theo nguồn đã đọc) | Dùng được cho bản bán key? | Bài học |
|---|---|---|---|
| **Kanboard** | MIT | Được — permissive, an toàn | Bảng Kanban tối giản, chạy nhẹ trên SQLite; cách tổ chức cột/làn (swimlane) phù hợp tư duy thợ |
| **Super Productivity** | MIT | Được — permissive, an toàn | Local-first trên desktop, time tracking, dữ liệu ở máy, đồng bộ tự chọn (WebDAV/Dropbox) |
| **Plane** | Apache-2.0 | Được về giấy phép, nhưng kiến trúc nặng (Docker/cloud-native) | Giao diện hiện đại, phân quyền, chu kỳ/module — chỉ học UI, không bê kiến trúc |
| **Focalboard** | Apache-2.0 | Được về giấy phép | Bảng nhiều dạng xem (board/table/gallery/calendar), kiểu Notion/Trello nhẹ |
| **Vikunja** | AGPL-3.0 | **KHÔNG copy code vào bản bán key** — AGPL bắt buộc mở mã nguồn khi cung cấp qua mạng / bán bản sửa đổi | Chỉ học cấu trúc API/task, không lấy code |
| **OpenProject** | GPLv3 | **KHÔNG copy code vào bản bán đóng** | Chỉ học Gantt, time tracking, cost reporting, hỗ trợ BIM cho xây dựng |
| **Taiga** | AGPLv3 (client) + MPL 2.0 (back) | **KHÔNG copy phần AGPL vào bản bán key** | Chỉ học Scrum/Kanban, epic/user story — không phù hợp trực tiếp cho thi công |

**Quy tắc giấy phép (áp cho mọi vòng sau):** MIT / Apache-2.0 / BSD =
permissive, được sửa, đóng gói và bán mà không cần mở mã nguồn (vẫn phải
giữ thông báo bản quyền theo điều khoản từng giấy phép). GPL / AGPL =
copyleft, không nhúng/copy code vào sản phẩm đóng bán key. NC (phi thương
mại) = chỉ dùng cho bản Trần dùng riêng, gắn cờ rõ, không đưa vào bản bán
key. Mọi nguồn dùng làm tầng mặc định phải kiểm tra file LICENSE thật
trước khi giao code — không tin lời mô tả trên trang giới thiệu.

### 1.4. Kết luận phần đối thủ

Không có app cloud nào trong nhóm trên đạt đủ tiêu chí công ty cùng lúc:
chúng đều (a) tính phí theo người, (b) cần mạng, (c) nặng với máy yếu,
(d) không có khái niệm dự án nội thất (báo giá → hợp đồng → kho → thi
công → nghiệm thu). Khoảng trống của Task Tracker Pro chính là: **nhẹ +
offline + tiếng Việt + gắn với chuỗi nghiệp vụ nội thất + ảnh làm bằng
chứng nghiệm thu** — chứ không phải nhiều tính năng hơn ClickUp/Asana.

---

## 2. Đội thi công / thiết kế nội thất thực sự cần theo dõi gì

### 2.1. Chuỗi nghiệp vụ (kế thừa InteriorERP)

Khách hàng → Báo giá → Hợp đồng → Dự án → Đặt hàng (PO) → Kho/Vật tư →
Thi công → Nghiệm thu → Thanh toán. Task Tracker Pro sống ở khâu
**Dự án → Thi công → Nghiệm thu**, và phải đọc được (ít nhất là xem được)
dự án + vật tư từ các khâu trước, thay vì bắt người dùng nhập lại.

### 2.2. Các giai đoạn thi công điển hình (để làm cột Kanban / trạng thái)

1. Khảo sát + đo đạc → 2. Thiết kế (sơ phác → 3D → bổ kỹ thuật) →
   3. Báo giá + chốt vật tư → 4. Đặt hàng + sản xuất/xuất kho →
   5. Thi công thô (nề / điện nước đi ngầm) → 6. Lắp đặt nội thất gỗ →
   7. Hoàn thiện (sơn, vệ sinh) → 8. Nghiệm thu + bàn giao.
   Mỗi giai đoạn có "cửa phê duyệt": không qua cửa thì không được đánh
   dấu xong giai đoạn — đặc biệt với việc ẩn (điện nước đi ngầm phải có
   ảnh trước khi lấp).

### 2.3. Một đầu việc phải có gì (trường bắt buộc / tùy chọn)

| Trường | Bắt buộc? | Ghi chú |
|---|---|---|
| Dự án + vị trí (VD: Chung cư X — Phòng khách) | Bắt buộc | Vị trí là phòng/khu vực, không chỉ tên dự án chung |
| Tiêu đề việc | Bắt buộc | Ngắn, động từ + đối tượng: "Lắp tủ bếp dưới" |
| Người làm chính (+ người hỗ trợ, tùy chọn) | Bắt buộc | Link tài khoản người dùng, không gõ text tự do (bài học từ `ProjectTask` của InteriorERP: text tự gõ thì không lọc được "việc của tôi", không nhắc đúng người) |
| Người giao | Tự lấy từ tài khoản đăng nhập | Không cho chọn người giao khác để khỏi giả mạo (theo quy ước Giao việc) |
| Hạn bắt đầu / hạn xong | Hạn xong bắt buộc ở V1; hạn bắt đầu tùy chọn | Quá hạn tính theo ngày (quy ước UTC như InteriorERP — ghi rõ giới hạn lệch ngày vào ban đêm, xem mục 10) |
| Trạng thái | Bắt buộc | Đề xuất V1: Mới → Đang làm → Chờ nghiệm thu → Hoàn thành; + Hủy (giữ lịch sử, không xóa). Mở lại được từ Hoàn thành → Đang làm khi làm nhầm |
| Ưu tiên | Bắt buộc, mặc định Thường | Thấp / Thường / Cao |
| Checklist (việc con) | Tùy chọn | VD sơn: Bả → Xả nhám → Sơn lót → Sơn phủ. Tick từng bước, % xong = số bước đã tick / tổng bước (không nhập tay % như `ProjectTask`) |
| Ảnh tiến độ | Bắt buộc khi bấm Hoàn thành | Ít nhất 1 ảnh "sau khi xong"; việc ẩn bắt buộc ảnh "trước khi lấp". Mỗi ảnh có ngày giờ + người chụp + ghi chú ngắn |
| Vật tư liên quan | Tùy chọn | Link tới vật tư trong kho/PO (xem, không sửa kho từ đây ở V1); + nút "Đề xuất vật tư / Báo thiếu vật tư" nhanh từ công trường |
| Ghi chú thay đổi (change note) | Khi có thay đổi | Khách đổi thiết kế bằng miệng → phải ghi lại thành văn bản + ảnh xác nhận, nếu không khi tính tiền sẽ tranh cãi. Đây là trường riêng, không trộn vào ghi chú chung |
| Nghiệm thu | Khi chuyển sang Chờ nghiệm thu | Người nghiệm thu + kết quả Duyệt / Trả lại sửa + lý do. Trả lại thì việc quay về Đang làm, giữ lịch sử |

### 2.4. Thợ ở công trường làm được gì trong 30 giây (điện thoại)

- Xem "việc hôm nay của tôi" (đã lọc sẵn, không cần tìm).
- Bấm Bắt đầu / Hoàn thành.
- Chụp ảnh, tick checklist, bấm "Báo thiếu vật tư" / "Báo vấn đề".
- Không bắt: gõ mô tả dài, nhập số liệu, tạo dự án, sửa báo giá.
- Quy tắc thiết kế: mọi thao tác của thợ phải làm được bằng nút bấm +
  ảnh; nhập text chỉ là tùy chọn, không phải đường duy nhất.

### 2.5. Văn phòng làm gì (máy tính)

- Tạo dự án, chia giai đoạn, giao việc hàng loạt theo mẫu (VD mẫu
  "căn hộ 2 phòng ngủ" sinh sẵn checklist các việc).
- Điều phối người giữa nhiều công trình, xem bảng tổng quan: việc quá hạn,
  việc chờ nghiệm thu, vật tư sắp hết.
- Lưu hồ sơ kỹ thuật nặng, đối chiếu vật tư thực dùng với dự toán,
  chốt nghiệm thu + thanh toán theo đợt.

### 2.6. Nguyên nhân trễ / tranh chấp cần thiết kế để chặn

| Nguyên nhân | Thiết kế chặn ở V1 |
|---|---|
| Việc ẩn không có ảnh trước khi lấp | Bắt buộc ảnh trước khi đánh dấu xong việc ẩn; không có ảnh thì không cho chuyển trạng thái |
| Thay đổi bằng miệng, không văn bản | Trường "ghi chú thay đổi" + ảnh xác nhận; thay đổi phải gắn với đúng đầu việc, có ngày giờ |
| Vật tư chậm nhưng không ai báo sớm | Nút "báo thiếu/chậm vật tư" gắn với việc; việc đó tự gắn cờ cảnh báo cho người giao |
| Bản vẽ lệch thực tế 5–10 mm | Ảnh hiện trường + ghi chú sai lệch gắn với việc; việc trả lại sửa có lý do rõ ràng |
| Việc xong nhưng không ai nghiệm thu | Trạng thái "Chờ nghiệm thu" riêng; danh sách chờ nghiệm thu luôn hiện đầu trang cho giám sát |

### 2.7. Tối thiểu dùng được hằng ngày (MVP) vs cố tình bỏ

**MVP V1:** dự án + việc + người + hạn + trạng thái; Kanban theo giai đoạn
+ danh sách "việc hôm nay / quá hạn"; checklist; ảnh tiến độ; nhắc việc
trong app; nghiệm thu duyệt/trả lại; đề xuất vật tư nhanh; tìm kiếm + lọc
theo dự án/người/trạng thái/quá hạn; xuất danh sách việc (in/PDF) để đối
chiếu tại công trình khi không có máy.

**Để V2 (không làm ở V1):** Gantt/timeline; nhiệm vụ lặp lại theo lịch;
bình luận + file đính kèm ngoài ảnh; mẫu việc; báo cáo tiến độ theo dự án;
badge số lượng trên sidebar; nhắc qua email/push (cần hạ tầng gửi + job
nền — hiện InteriorERP chưa có hạ tầng này, xem GIAO-VIEC-SPEC mục 0);
đồng bộ nhiều máy qua mạng nội bộ/cloud (xem mục 4.4).

**Không làm (kể cả V2, trừ khi Trần đổi ý):** kế toán chuyên sâu, chấm
công/lương theo việc, chat nội bộ (dùng Zalo sẵn có, chỉ lưu kết luận
quan trọng vào app), AI/VR.

---

## 3. So với module Giao việc của InteriorERP — điểm giao và điểm khác

| Mặt | Giao việc v1 (InteriorERP, đã có đặc tả) | Task Tracker Pro (sản phẩm này) |
|---|---|---|
| Thực thể | `TaskAssignment`, mã `NV-000001` | Task theo dõi thi công, mã đề xuất `TT-000001` (chốt khi duyệt — giữ quy ước mã 6 số như `PO-`/`PN-`/`NV-`) |
| Trạng thái | Todo / InProgress / Done / Cancelled | Mới / Đang làm / Chờ nghiệm thu / Hoàn thành / Hủy (+ mở lại) |
| Người giao / nhận | Có, link `User` | Có, link `User` — dùng chung khái niệm, không gõ text tự do |
| Hạn + nhắc việc | Có, nhắc trong app (quá hạn / hôm nay / 1–3 ngày tới), không email/push | Kế thừa đúng cơ chế nhắc này; thêm nhắc "chờ nghiệm thu quá lâu" và "thiếu vật tư" |
| Checklist / việc con | Không có | Có — đây là điểm khác cốt lõi |
| Ảnh tiến độ | Không có | Có, bắt buộc khi hoàn thành — điểm khác cốt lõi |
| Vật tư | Không có | Có (xem + đề xuất/báo thiếu; không sửa kho ở V1) |
| Nghiệm thu | Không có (Done là xong) | Có cửa nghiệm thu Duyệt / Trả lại sửa |
| Bình luận, đính kèm ngoài ảnh, import Excel, task lặp lại | Không làm ở v1 | Không làm ở V1 (để V2) — trùng nhau, không được tự thêm |
| Nền tảng v1 | Web-only (`/tasks`), WPF chưa có | Xem mục 4 — phụ thuộc phương án Trần chọn |
| Quyền | 3 mã `ASSIGNMENT_VIEW/CREATE/EDIT` | Nếu tích hợp: tái dùng + thêm mã cho nghiệm thu/ảnh/vật tư (chốt khi duyệt). Nếu độc lập: quyền riêng, đơn giản hơn (xem mục 8) |

**Kết luận phần này:** Giao việc là "giao + nhắc". Task Tracker Pro là
"giao + làm + chứng minh đã làm + nghiệm thu". Hai cái chồng nhau ở
giao/nhắc — vì vậy không được xây Task Tracker Pro như một bản sao độc
lập mà phớt lờ Giao việc; phải chọn 1 trong 3 phương án ở mục 8, và
Trần là người chọn.

---

## 4. Phương án nền tảng (đo theo tiêu chí công ty)

Tiêu chí chấm (theo thứ tự): (1) desktop offline-first, (2) chạy máy yếu
(4–8 GB RAM, Intel UHD, không GPU), (3) tiếng Việt, (4) miễn phí mặc
định, không phí theo người, (5) giấy phép sạch cho bản bán key.

### 4.1. Bảng so sánh

| Phương án | Offline | Máy yếu | Dev / đóng gói | Giấy phép | Nhận xét |
|---|---|---|---|---|---|
| **A1. WPF + SQLite, app desktop Windows** | Tốt nhất — dữ liệu ở file SQLite trên máy, không cần mạng | Tốt nhất — WPF nhẹ, RAM thấp, chạy mượt Intel UHD (ước tính, cần test máy thật) | Thấp–vừa: đội đã quen WPF qua InteriorERP (WPF có sẵn ở đó, dù Web mới là chính); đóng gói 1 file cài như các app khác của công ty | An toàn (MIT/Apache cho thư viện thường dùng) | Nhẹ nhất, đúng tiêu chí offline + máy yếu. Nhược: UI hiện đại kém hơn web; chỉ Windows; không dùng chung code với phần Web của InteriorERP |
| **A2. Tái dùng stack InteriorERP: React Web + API .NET 9, chạy local trên 1 máy** | Được nếu đóng gói kèm server local + DB local; nhưng nặng hơn A1 và dễ lỗi cài đặt hơn | Trung bình — chạy cả trình duyệt + API nền | Vừa: tái dùng được nhiều code/quy ước (quyền, audit, mã sinh) nếu đi hướng tích hợp (mục 8) | An toàn | Chỉ hợp lý khi Trần chọn tích hợp (P2). Không nên chọn A2 cho bản độc lập chỉ vì "giống stack" |
| **B. .NET MAUI / WinUI 3** | Tốt | Trung bình — WinUI 3 tốn tài nguyên hơn WPF trên máy cũ | Trung bình; MAUI/WinUI còn lỗi vặt trên Windows cũ (theo tổng hợp Gemini) | An toàn (MIT) | Không ưu tiên cho máy yếu; để vòng sau nếu cần chạy đa nền tảng |
| **C. Tauri (web UI + Rust, WebView2 hệ thống) + SQLite** | Tốt | Tốt — nhẹ hơn Electron nhiều vì dùng WebView2 có sẵn | Trung bình — cần biết JS + một ít Rust; đội hiện chưa có kinh nghiệm Tauri đã kiểm chứng | An toàn (MIT/Apache) | Phương án dự phòng tốt nếu muốn UI hiện đại mà vẫn nhẹ; cần vòng thử nghiệm nhỏ trước khi chốt |
| **D. Web app + server local (Node/Docker) trên 1 máy** | Kém — cần cài môi trường, dễ lỗi với người không rành kỹ thuật | Kém — chạy cả browser + server nền, máy 4 GB dễ lag | Cao — khó đóng gói installer 1 chạm | Tùy framework | **Không khuyến nghị** cho người dùng cuối là đội thi công |
| **E. Electron** | Tốt | Kém — Electron nặng, RAM cao | Thấp (web tech quen thuộc) | An toàn | **Không khuyến nghị** cho máy yếu — đúng tiêu chí thì loại |

**Đính chính quan trọng:** tổng hợp Gemini gọi WPF + SQLite là "stack
InteriorERP". Điều này **chưa đúng hoàn toàn**: InteriorERP MVP là
Web-first (React + API .NET 9), WPF chỉ là phần đi sau V1 Web. Vì vậy
trong tài liệu này A1 được trình bày là "stack desktop nhẹ, đội đã biết
WPF", không phải "tái dùng stack InteriorERP". Động cơ DB của InteriorERP
cũng chưa xác minh (mục Phương pháp) — đội code không được giả định là
SQLite khi làm phương án tích hợp.

### 4.2. Học từ mã nguồn mở — ranh giới đỏ

- Được học ý tưởng + (với MIT/Apache) được tham khảo/tái dùng code theo
  điều khoản giấy phép: Kanboard (MIT, Kanban + SQLite), Super
  Productivity (MIT, local-first desktop), Plane (Apache-2.0, chỉ học UI),
  Focalboard (Apache-2.0, nhiều dạng xem).
- Chỉ học ý tưởng, **không copy code** vào bản bán key: Vikunja (AGPL-3.0),
  OpenProject (GPLv3), Taiga (phần AGPL).
- Mọi thư viện dùng ở tầng mặc định phải có file LICENSE đã đọc + ghi vào
  danh sách giấy phép của sản phẩm trước khi giao code.

### 4.3. Chấm điểm theo tiêu chí (thang: đạt / đạt một phần / không đạt)

| Tiêu chí | A1 WPF+SQLite | A2 React+.NET local | C Tauri | D Web+server local | B MAUI/WinUI |
|---|---|---|---|---|---|
| Offline-first | Đạt | Đạt một phần | Đạt | Đạt một phần | Đạt |
| Máy yếu | Đạt | Đạt một phần | Đạt | Không đạt | Đạt một phần |
| Tiếng Việt | Đạt | Đạt | Đạt | Đạt | Đạt |
| Miễn phí mặc định | Đạt | Đạt | Đạt | Đạt | Đạt |
| Giấy phép sạch | Đạt | Đạt | Đạt | Đạt | Đạt |

### 4.4. Đồng bộ nhiều máy — vấn đề chưa có đáp án ở V1

Offline-first trên 1 máy thì đơn giản. Đội thi công có nhiều người, nhiều
máy — đồng bộ là vấn đề khó (xung đột khi 2 người sửa 1 việc offline rồi
mới gặp mạng). Các lựa chọn để V2, không hứa ở V1:
(a) file SQLite + sao lưu/copy tay (đơn giản nhất, dễ mất mát);
(b) đồng bộ qua mạng nội bộ/LAN khi về văn phòng;
(c) server trung tâm tự host (đi ngược "miễn phí mặc định, không server");
(d) dùng chung DB của InteriorERP nếu tích hợp (P2) — đây là lợi thế lớn
nhất của phương án tích hợp, xem mục 8.
**V1 chốt:** 1 máy 1 DB, có xuất/import + sao lưu file. Không hứa đồng bộ
thời gian thực ở V1.

---

## 5. Hướng giao diện

- **Nguyên tắc chống rối:** 1 màn hình 1 nhiệm vụ, tối đa 3 vùng
  (theo chuẩn UI đã dùng ở AI Studio All-in-One — áp dụng làm hướng,
  đội thiết kế UI chốt chi tiết khi duyệt).
- **Tiếng Việt hoàn toàn**, chữ lớn, nút lớn cho thợ; không dùng thuật
  ngữ tiếng Anh trong thao tác chính (trừ tên đã quen như Kanban thì
  kèm tiếng Việt "Bảng tiến độ").
- **Các màn chính V1:**
  1. **Việc hôm nay** — mặc định khi mở app: việc của tôi, quá hạn tô đỏ
     lên đầu, hôm nay, sắp tới; mỗi dòng có nút Bắt đầu / Hoàn thành /
     Chụp ảnh.
  2. **Bảng tiến độ (Kanban)** — cột theo giai đoạn thi công (mục 2.2),
     kéo-thả thẻ; thẻ hiện ảnh đại diện, người làm, hạn, cờ quá hạn.
  3. **Danh sách việc** — lọc theo dự án / người / trạng thái / quá hạn /
     chờ nghiệm thu; tìm theo mã/tiêu đề.
  4. **Chi tiết việc** — checklist, ảnh (trước/trong/sau), vật tư, ghi
     chú thay đổi, lịch sử nghiệm thu.
  5. **Tổng quan dự án** — số việc theo trạng thái, việc quá hạn, việc
     chờ nghiệm thu, vật tư đã đề xuất/chưa xử lý.
- **Trạng thái offline luôn hiện rõ** trên màn hình (đang offline / đã
  lưu trên máy / cần sao lưu), để người dùng không tưởng là đã đồng bộ.
- **Ảnh:** chụp từ điện thoại/máy tính → nén vừa đủ (giới hạn dung lượng
  mỗi ảnh + tổng dung lượng dự án — chốt số khi duyệt, tránh phình DB);
  ảnh luôn kèm ngày giờ + người chụp, không cho sửa ngày giờ tay.

---

## 6. Mô hình dữ liệu sơ bộ (chưa phải đặc tả DB cuối cùng)

Chỉ để đội code ước lượng — đặc tả DB chi tiết do đội nghiên cứu lập ở
vòng đặc tả sau khi Trần duyệt hướng đi.

| Thực thể | Trường chính | Liên hệ |
|---|---|---|
| Project (Dự án) | Id, Code, Tên, Khách hàng, Địa chỉ/công trình, Ngày bắt đầu/kết thúc, Trạng thái, Người phụ trách | 1–n Task; link tới Khách hàng/Hợp đồng của InteriorERP nếu tích hợp |
| Task (Công việc) | Id, Code `TT-000001`, Tiêu đề, Mô tả, ProjectId, Vị trí (phòng/khu vực), AssignerId, AssigneeId, Priority, Status, DueDate, StartDate, CompletedAt, CreatedAt/UpdatedAt | n–1 Project; n–1 User (giao/nhận); 1–n ChecklistItem, Photo, MaterialRequest, ChangeNote, Approval |
| ChecklistItem | Id, TaskId, Tiêu đề, Thứ tự, IsDone, DoneAt, DoneBy | n–1 Task |
| Photo | Id, TaskId, Đường dẫn file/thumbnail, Loại (Trước/Trong/Sau), Chụp lúc, Người chụp, Ghi chú | n–1 Task; file lưu ngoài DB, DB chỉ lưu đường dẫn + metadata (tránh phình file DB) |
| MaterialRequest | Id, TaskId, Tên vật tư, Số lượng, Đơn vị, Trạng thái (Đề xuất / Đã duyệt / Đã xuất kho / Thiếu), Người đề xuất, Ngày đề xuất | n–1 Task; link tới kho/PO nếu tích hợp |
| ChangeNote | Id, TaskId, Nội dung thay đổi, Ảnh xác nhận, Người ghi, Ngày ghi | n–1 Task |
| Approval (Nghiệm thu) | Id, TaskId, Người nghiệm thu, Kết quả (Duyệt / Trả lại sửa), Lý do, Ngày nghiệm thu | n–1 Task |
| User / Role | Tái dùng tài khoản + vai trò của InteriorERP nếu tích hợp; nếu độc lập thì bảng người dùng riêng, tối giản (tên, vai trò, tài khoản đang hoạt động hay không) | — |
| AuditLog | Ai, làm gì (tạo/sửa/bắt đầu/hoàn thành/nghiệm thu/hủy/mở lại), lúc nào, snapshot đủ trường | Theo mẫu AuditLog sẵn có của InteriorERP nếu tích hợp |

**Quy ước kế thừa (nếu tích hợp):** mã sinh tăng tuần tự 6 số; ngày so
sánh theo ngày UTC (ghi rõ giới hạn lệch ngày ban đêm); không xóa việc —
sai thì hủy, giữ lịch sử; mọi thay đổi trạng thái đều ghi AuditLog.

---

## 7. Tính năng chi tiết theo vòng

### 7.1. V1 — MVP (đề xuất)

1. Dự án: tạo/xem/sửa dự án, gắn khách hàng, chia giai đoạn.
2. Việc: tạo/sửa, giao người, hạn, ưu tiên, vị trí; trạng thái Mới →
   Đang làm → Chờ nghiệm thu → Hoàn thành / Hủy; mở lại.
3. Checklist trong việc; % xong tính từ checklist, không nhập tay.
4. Ảnh tiến độ: Trước/Trong/Sau; bắt buộc ảnh khi hoàn thành (đặc biệt
   việc ẩn); xem ảnh theo việc/dự án.
5. Nhắc việc trong app: quá hạn / hôm nay / 1–3 ngày tới; nhóm "việc tôi
   giao đã quá hạn" cho người giao; nhóm "chờ nghiệm thu" cho giám sát.
6. Nghiệm thu: Duyệt / Trả lại sửa + lý do, giữ lịch sử.
7. Vật tư: xem vật tư liên quan + nút đề xuất/báo thiếu nhanh.
8. Lọc/tìm/phân trang: theo dự án, người, trạng thái, ưu tiên, quá hạn,
   chờ nghiệm thu; tìm theo mã/tiêu đề.
9. Xuất danh sách việc (in/PDF) + sao lưu/khôi phục file dữ liệu.
10. Quyền tối thiểu: ai cũng xem được việc của mình; chỉ người giao /
    quản lý mới giao/sửa việc của người khác; người nhận tự bắt đầu/
    hoàn thành việc của mình (theo quy ước Giao việc).

### 7.2. V2 — sau khi V1 chạy thật

- Gantt/timeline cho quản lý; nhiệm vụ lặp lại theo lịch; mẫu việc theo
  loại công trình; bình luận + đính kèm ngoài ảnh; báo cáo tiến độ theo
  dự án; badge nhắc việc; đồng bộ LAN/văn phòng (mục 4.4); app mobile
  cho thợ nếu V1 chứng minh thợ dùng desktop/Web không đủ.
- "Ghi chú thay đổi" (mục riêng) — để V2 theo quyết định 02/12/2026
  (mục 11); "báo thiếu vật tư" ở lại V1 (mục 7.1 mục 7).
- Nhắc qua email/push chỉ khi đã có hạ tầng gửi + job nền + quyết định
  ai nhận thông báo nào — không hứa trước.

### 7.3. KHÔNG làm ở V1 (không tự thêm)

Gantt phức tạp; kế toán/chấm công/lương; chat nội bộ; email/SMS/push;
AI/VR; báo cáo tài chính; import Excel hàng loạt; sửa kho/tài chính từ
Task Tracker; đổi múi giờ tính nhắc việc sang giờ địa phương (giữ UTC
theo quy ước chung, trừ khi Trần chốt đổi).

---

## 8. Quan hệ với module Giao việc của InteriorERP — 3 phương án, Trần quyết

> **Không tự quyết.** Phần này chỉ trình bày phương án + ưu/nhược điểm.
> Phòng Nghiên cứu không chọn thay Chủ tịch.

### P1 — Sản phẩm độc lập hoàn toàn

**Làm gì:** app riêng, DB riêng, tài khoản riêng, mã `TT-000001` riêng.
Giao việc của InteriorERP giữ nguyên, không đụng tới. Sau này có thể thêm
xuất/import để chuyển việc qua lại (không hứa ở V1).

| Ưu điểm | Nhược điểm |
|---|---|
| Làm nhanh nhất, không chờ vòng Giao việc / Thông tin công ty / sidebar hover; không xung đột code với InteriorERP | Người dùng có 2 nơi giao việc: Giao việc trong ERP + Task Tracker — dễ nhập trùng, dễ quên việc nằm ở đâu |
| Chọn nền tảng nhẹ nhất (A1 WPF + SQLite) không bị ràng buộc stack Web của ERP | Tài khoản, dự án, vật tư phải nhập lại (hoặc đồng bộ tay); không đọc được báo giá/hợp đồng/kho thật |
| Bán riêng được ngay như 1 sản phẩm độc lập, giá/key riêng | Bảo trì 2 sản phẩm song song; sửa 1 khái niệm (VD trạng thái việc) phải sửa 2 nơi |
| Rủi ro thấp với dữ liệu ERP đang chạy (không chạm DB ERP) | Đồng bộ sau này tốn thêm 1 vòng; nếu sau này mới quyết gộp thì công gộp lớn hơn làm chung từ đầu |

### P2 — Tích hợp vào InteriorERP, mở rộng module Giao việc

**Làm gì:** Task Tracker là module mở rộng của Giao việc: tái dùng
`TaskAssignment` làm lõi (hoặc mở rộng nó thành Task đầy đủ — chốt kỹ
thuật ở vòng đặc tả, không phá `ProjectTask` trong Dự án), tái dùng tài
khoản/quyền/dự án/kho của ERP, thêm checklist + ảnh + vật tư + nghiệm thu.
Route Web `/tasks` mở rộng; WPF theo quyết định riêng sau khi Web chạy.

| Ưu điểm | Nhược điểm |
|---|---|
| Một nơi duy nhất giao + theo dõi + nghiệm thu — không trùng việc, không nhập lại dự án/người/vật tư | Chậm nhất để bắt đầu: phải chờ vòng Thông tin công ty + sidebar hover xong (cùng đụng `Layout.jsx`, `auth.jsx`, menu) theo thứ tự đã chốt ở GIAO-VIEC-SPEC mục 6 |
| Tái dùng quyền (`ASSIGNMENT_*` + thêm mã nghiệm thu/ảnh), AuditLog, nhắc việc, tài khoản — ít code mới về hạ tầng | Bị ràng buộc stack Web-first (React + API .NET 9) — không chọn được nền tảng desktop nhẹ nhất A1 nếu muốn chung code |
| Đồng bộ nhiều máy "miễn phí" theo hạ tầng ERP sẵn có (nếu ERP đã có server/DB chung) | Rủi ro chạm vào ERP đang chạy: sai 1 chỗ có thể vỡ module khác; test hồi quy nặng hơn nhiều |
| Khách ERP hiện tại dùng được ngay, không mua/cài thêm app | Không bán riêng dễ như P1 — phải tách gói/key riêng cho module, cần quyết định thương mại riêng |

### P3 — Song song có cầu nối (độc lập trước, gộp sau)

**Làm gì:** làm app độc lập (như P1) nhưng ngay từ V1 đã chốt chung mô
hình dữ liệu + mã + trạng thái với Giao việc, và có xuất/import chuẩn
để chuyển việc/dự án qua lại. Khi nào Trần quyết gộp thì gộp theo mô
hình đã chốt, không làm lại từ đầu.

| Ưu điểm | Nhược điểm |
|---|---|
| Bắt đầu nhanh như P1, nhưng không khóa cửa gộp sau như P1 thuần | Vẫn có 2 nơi trong thời gian chạy song song — người dùng vẫn phải biết việc nào nằm ở đâu |
| Mô hình chung từ đầu nên chi phí gộp sau thấp hơn P1 | Tốn thêm công thiết kế cầu nối + giữ 2 bên đồng bộ khái niệm (mã, trạng thái, quyền) ngay từ V1 |
| Bán riêng được, đồng thời giữ đường về ERP | Phức tạp hơn P1 ở khâu đặc tả; cần kỷ luật giữ mô hình chung, nếu không cầu nối sẽ lệch dần |

**Bảng so sánh nhanh 3 phương án:**

| Tiêu chí | P1 Độc lập | P2 Tích hợp | P3 Cầu nối |
|---|---|---|---|
| Bắt đầu nhanh | Nhanh nhất | Chậm nhất (chờ vòng khác) | Nhanh |
| Một nơi duy nhất | Không | Có | Chưa (sau này mới có) |
| Tái dùng dữ liệu ERP | Không | Có, đầy đủ | Một phần (qua cầu nối) |
| Chọn nền tảng nhẹ nhất | Được | Khó (ràng buộc stack ERP) | Được |
| Bán riêng | Dễ nhất | Khó nhất | Dễ |
| Rủi ro chạm ERP đang chạy | Thấp nhất | Cao nhất | Thấp |
| Chi phí gộp sau này | Cao nhất | Không cần gộp | Trung bình |

---

## 9. Các mốc (ước tính, chưa phải cam kết)

Mốc chỉ có nghĩa sau khi Trần chốt phương án ở mục 8 + nền tảng ở mục 4.
Thời gian dưới đây là ước tính của phòng nghiên cứu, đội code/test chốt
lại khi nhận đặc tả — không dùng làm hẹn với khách.

| Mốc | Việc chính | Điều kiện vào |
|---|---|---|
| M0 — Duyệt kế hoạch này | Trần chốt: P1/P2/P3 + nền tảng + có mobile V1 hay không + giới hạn ảnh | Kế hoạch này |
| M1 — Đặc tả chi tiết | Đặc tả DB + API + quyền + UI (màn hình, luồng), checklist test độc lập | M0 xong |
| M2 — MVP V1 | Code theo đặc tả M1, 1 luồng dự án → việc → ảnh → nghiệm thu chạy end-to-end | M1 duyệt, code xong vòng đang chạy (nếu P2) |
| M3 — Test độc lập | Test chức năng (không chỉ test code): thợ làm được trong 30 giây? ảnh bắt buộc có chặn được? nghiệm thu có giữ lịch sử? | M2 xong, test độc lập qua |
| M4 — Đóng gói + test máy thật | Installer Windows, cài trên máy Trần, chạy offline thật | M3 qua, Trần báo muốn chạy thử |

**Quy tắc vòng:** mỗi vòng ≥1 thay đổi nhìn thấy được + test độc lập kiểm
bằng mắt; không ship vòng chưa qua test độc lập; báo cáo gom cuối ngày,
không báo lẻ từng vòng.

---

## 10. Rủi ro

| Rủi ro | Mức | Cách giảm |
|---|---|---|
| Trùng lặp với Giao việc, người dùng không biết giao việc ở đâu | Cao | Chỉ chọn 1 phương án mục 8, không làm song song 2 khái niệm "việc" khác nhau mà không có cầu nối |
| Ảnh phình dung lượng, DB/file sao lưu quá lớn, máy yếu chậm | Cao | Lưu file ảnh ngoài DB, chỉ lưu đường dẫn + thumbnail; giới hạn dung lượng mỗi ảnh + tổng/dự án; nén khi chụp |
| Đồng bộ nhiều máy xung đột (2 người sửa 1 việc offline) | Cao | V1 không hứa đồng bộ thời gian thực; chốt rõ "1 máy 1 DB + sao lưu" ở V1 (mục 4.4) |
| Scope creep: Gantt, kế toán, chat, AI nhét vào V1 | Cao | Danh sách KHÔNG làm ở mục 7.3 là chốt cứng; thêm tính năng phải qua Trần duyệt kế hoạch vòng sau |
| Giấy phép: copy nhầm code AGPL/GPL/NC vào bản bán key | Cao | Kiểm tra file LICENSE thật cho mọi nguồn/thư viện; danh sách giấy phép đi kèm sản phẩm; AGPL/GPL chỉ học ý tưởng |
| Thợ không dùng (bắt gõ nhiều, màn hình rối) | Trung bình | Thiết kế "30 giây" (mục 2.4); test độc lập kiểm bằng mắt với kịch bản thợ thật; 1 màn hình 1 nhiệm vụ |
| Lệch ngày nhắc việc do quy ước UTC vs giờ VN ban đêm | Trung bình | Ghi rõ giới hạn trong tài liệu + hướng dẫn; không tự đổi sang giờ địa phương ở V1 |
| Mất dữ liệu khi chỉ có 1 file trên 1 máy, không sao lưu | Trung bình | Sao lưu/khôi phục là tính năng V1 bắt buộc (mục 7.1), nhắc sao lưu định kỳ trong app |
| Giá đối thủ đổi, dùng giá cũ để quyết định | Thấp | Ghi ngày kiểm chứng giá; kiểm tra lại giá tại M0 trước khi chốt so sánh chi phí |

---

## 11. Những điểm trình Chủ tịch Trần chốt

> **ĐÃ CHỐT ngày 02/12/2026 — Chủ tịch Trần chốt P3:** Task Tracker Pro
> làm **độc lập trước, có cầu nối sang module Giao việc của InteriorERP,
> gộp sau** (mục 8). Các phương án P1/P2 không chọn.
>
> **ĐÃ CHỐT ĐỦ ngày 02/12/2026 — cả 6 điểm, Chủ tịch Trần chốt:**
>
> 1. **P3 — song song có cầu nối, độc lập trước gộp sau** (mục 8).
>    P1/P2 không chọn.
> 2. **Nền tảng: A1 WPF + SQLite** (mục 4).
> 3. **V1 chỉ desktop + Web, thợ dùng Web trên điện thoại; app mobile
>    riêng để V2 nếu cần** (không làm app mobile ở V1).
> 4. **Ảnh: lưu file ngoài DB, bắt buộc ảnh khi hoàn thành** (mục 7.1
>    mục 4, mục 6). Giới hạn dung lượng mỗi ảnh / tổng mỗi dự án chưa
>    chốt số — để vòng đặc tả chi tiết chốt.
> 5. **Phạm vi V1: đúng 10 mục 7.1.** Trong đó "báo thiếu vật tư" có
>    sẵn ở mục 7 của 7.1 nên ở lại V1; "ghi chú thay đổi" chưa có mục
>    riêng trong 7.1 nên **để V2**.
> 6. **Mã việc: `TT-000001`.**
>
> Lưu ý nhất quán (phòng nghiên cứu đối chiếu khi ghi): "ghi chú thay
> đổi" có xuất hiện ở mục 2.3 (trường trong việc), mục 2.6 (cách chặn
> tranh chấp) và mục 6 (thực thể `ChangeNote`) — theo quyết định trên,
> nó chỉ là nhu cầu đã ghi nhận, **tính năng riêng để V2**, không thuộc
> 10 mục V1 ở 7.1. Đội thiết kế/code đọc mục 11 này làm chuẩn khi có
> mâu thuẫn với các mục trên.

---

## Nguồn

- Tổng hợp Gemini, model `gemini-3-flash-preview`, 3 lệnh ngày
  02/12/2026 (đối thủ; nhu cầu đội nội thất; nền tảng + giấy phép).
  Lệnh chạy bằng `python3
  ~/workspace/custom-connectors/custom.gemini/bin/gemini.py generate
  --model gemini-3-flash-preview --prompt "..."`.
- Giá Todoist — FAQ giá chính thức, đọc lại 27/11/2026:
  https://www.todoist.com/help/account-and-billing/plans/todoist-plans-pricing-and-billing-faq-Vq2z0HWL6
- Giá Asana — bảng giá độc lập, khớp nhau giữa các nguồn:
  https://www.saasworthy.com/blog/asana-pricing
- Giá Trello — trang giá Trello, kiểm chứng 10–11/2026:
  https://superdupr.com/blog/trello-pricing
- Giá ClickUp — các nguồn tháng 8 và tháng 11/2026 mâu thuẫn nhau
  (đổi tên gói), xem mục 1.1: https://www.rock.so/blog/clickup-pricing
  và https://www.revoyant.com/product/clickup
- Mã nguồn mở — so sánh, kiểm chứng tháng 10/2026:
  https://super-productivity.com/compare/best-open-source-task-managers/
  và https://www.femaleswitch.com/directories/tpost/open-source-todoist-alternatives?amp=true
- Quy trình thi công — theo dõi tiến độ + ảnh:
  https://buildbite.com/insights/construction-progress-monitoring ,
  https://companycam.com/resources/blog/how-to-track-construction-job-progress-without-driving-to-every-site
- Đặc tả nội bộ: `~/workspace/interior-erp/GIAO-VIEC-SPEC.md`
  (Giao việc v1, TaskAssignment, mã NV-, quyền ASSIGNMENT_*).

---

*Hết kế hoạch. Chỉ làm tài liệu + kế hoạch, không viết code.
Bàn giao qua Giám đốc để trình Chủ tịch Trần duyệt.*
