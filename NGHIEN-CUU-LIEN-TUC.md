# Nghiên cứu liên tục — Đối thủ Task Tracker Pro

> **Chỉ thị đứng (Chủ tịch Trần giao trong sơ đồ công ty, 03/12/2026
> 09:56):** Đội Nghiên cứu làm việc liên tục — nghiên cứu các app đối
> thủ, cập nhật thêm tính năng mới. Việc đứng, không bao giờ đánh dấu xong.
>
> **Phạm vi — CHỈ công ty phần mềm nội thất (công ty 1):** Task Tracker
> Pro Nội thất. **Không nhận việc của công ty Dẫn đường,**
> không giao chéo giữa 2 công ty.
>
> **ĐÍNH CHÍNH PHẠM VI (06/12/2026, Giám đốc giao đợt 3): công ty Nội
> thất từ nay CHỈ làm Task Tracker Pro.**
> Từ đợt 3 trở đi chỉ đề xuất cho Task Tracker Pro.
>
> **ĐÃ QUYẾT 06/12/2026 (lệnh Chủ tịch sáng 06/12, Giám đốc giao đợt
> 4): kho và báo giá/hợp đồng làm ngay trong Task Tracker Pro
> (xem Đợt 4). Kết luận "kho/báo giá KHÔNG làm trong Task Tracker Pro,
> chỉ cầu nối đọc V2" ở mục Nghiên cứu lại 04/12 HỦY. Từ nay không
> viện dẫn dự án cũ làm nơi cầu nối hay nguồn tính năng nữa.**
>
> **Cách làm:** mỗi đợt phát hiện được tính năng/cập nhật đáng chú ý thì
> ghi ngay vào file này (ngày, app đối thủ, tính năng, nguồn, đánh giá có
> nên đưa vào sản phẩm mình không và đưa vào giai đoạn nào). Không chờ
> đủ nhiều mới ghi. Chỉ làm tài liệu, không sửa code, không tự ship.
> Bàn giao qua Giám đốc.
>
> **Cách chạy Gemini:** `python3
> ~/workspace/custom-connectors/custom.gemini/bin/gemini.py generate
> --team research --prompt "..."` — dùng key riêng của đội Nghiên cứu.
> Lưu ý kỹ thuật 03/12/2026: `gemini-3-flash-preview` quá tải (HTTP 503,
> 2 lần); `gemini-2.5-flash` đã ngừng với người dùng mới (HTTP 404, hãng
> gợi ý `gemini-3.5-flash-lite`); đợt 1 chạy được bằng
> `gemini-3.5-flash-lite`. Key chung (không `--team`) đã 401 từ 03/12 —
> luôn dùng `--team research`.
>
> **Mức độ tin cậy:** mỗi mục ghi rõ "đã kiểm chứng bằng tìm kiếm" hay
> "Gemini tổng hợp, chưa kiểm chứng độc lập". Số liệu/giá chỉ ghi khi có
> nguồn kiểm chứng kèm ngày; không bịa số liệu hay tính năng.
>
> **Nguyên tắc xếp giai đoạn:** Task Tracker Pro V1 đã chốt đủ 6 điểm
> (làm độc lập, A1 WPF + SQLite, desktop + Web, ảnh file ngoài DB + bắt buộc khi
> hoàn thành, đúng 10 mục 7.1, mã TT-000001) và đang chờ kiểm thử lại —
> **V1 đóng băng, không thêm tính năng mới vào V1.** Mọi đề xuất mới vào
> V1.2 hoặc V2. "Mẫu việc" và "ghi chú thay đổi" đã chốt để V2 (02/12).

---

## Đợt 1 — 03/12/2026

### 1. Procore — Punch Items tạo thẳng từ Assets + AI tìm kiếm/tóm tắt (11/2026)

- **App đối thủ:** Procore (quản lý thi công cho tổng thầu lớn).
- **Tính năng/cập nhật:** Release notes tháng 11/2026: tạo Punch Item
  trực tiếp từ công cụ Assets (17/11); trường tính toán (computed fields)
  cho Assets; action plan hàng loạt cho assets; liên kết assets với
  kiểm tra trên mobile; lịch sử phiên bản lịch trình + % hoàn thành khi
  so sánh; 360 Reporting thêm 31 cột, trong đó có mức tồn kho Materials;
  Procore AI: tìm kiếm bằng AI (11/11), AI Shortcuts 1 chạm trong RFI/
  submittal/daily log (10/11), Magpie 3.0 ra mắt chung (19/11), menu AI
  mới (Skills/Automations/Evaluations/Control Tower/Inbox).
- **Nguồn (đã kiểm chứng bằng tìm kiếm):**
  https://support.procore.com/product-releases/weekly-release-notes/november-2026 ,
  https://v2.support.procore.com/release-notes ,
  https://www.procore.com/en-ca/whats-new/more-project-data-in-360-reporting
- **Giá:** Procore không công bố giá, bán theo báo giá (quote-based) —
  theo nguồn so sánh tháng 9/2026. Không dùng để so sánh chi phí.
- **Đánh giá:** Punch Item là đúng "hạng mục cần sửa sau nghiệm thu" —
  Task Tracker Pro đã có "Trả lại sửa" ở nghiệm thu, nhưng chưa có danh
  sách punch-list riêng theo phòng/vị trí. AI tìm kiếm/tóm tắt là tính
  năng trả phí (gói Digital Coworker), không phù hợp làm tầng mặc định
  miễn phí + offline-first.
- **Đề xuất:** **Task Tracker Pro — V1.2:** màn "Danh sách lỗi cần sửa
  (punch list)" theo phòng/vị trí, gom từ các việc bị trả lại sửa.
  AI tóm tắt: chỉ theo dõi, không đưa vào V1.2.

### 2. Buildertrend — Cổng khách hàng + duyệt change order bằng số

- **App đối thủ:** Buildertrend (nhà thầu dân dụng / remodel).
- **Tính năng/cập nhật:** cổng khách hàng (homeowner portal) đẩy daily
  log, ảnh, tin nhắn; chủ nhà duyệt change order bằng số. Giá: từ 2026
  không còn công bố gói, bán theo báo giá riêng; các gói công bố cuối
  cùng $339–$829/tháng (theo nguồn so sánh, kiểm chứng 25/09/2026).
- **Nguồn (đã kiểm chứng bằng tìm kiếm):**
  https://subshare.app/blog/procore-buildertrend-fieldwire-plangrid-companycam ,
  https://contractorforeman.com/10-construction-communication-tools-for-2026/
- **Đánh giá:** đúng nhu cầu nội thất VN: khách đổi thiết kế bằng miệng
  là nguồn tranh chấp lớn nhất (đã ghi trong KE-HOACH.md mục 2.6).
  Buildertrend chứng minh "duyệt phát sinh bằng số" là tính năng chuẩn
  của phân khúc, không phải tính năng lạ.
- **Đề xuất:** **Task Tracker Pro — V2 (đã chốt):** "ghi chú thay đổi"
  kèm ảnh xác nhận + duyệt phát sinh — củng cố quyết định để V2 ngày
  02/12, không kéo lên V1.

### 3. Fieldwire — Task + ảnh + punch ghim đúng vị trí trên bản vẽ

- **App đối thủ:** Fieldwire (đội hiện trường, giám sát).
- **Tính năng/cập nhật:** task, ảnh, punch item ghim đúng vị trí trên
  bản vẽ/sheet; checklist theo bản vẽ. Giá (kiểm chứng 25/09/2026):
  miễn phí tới 5 người, sau đó $39/$64/$89 mỗi người/tháng; RFI chỉ ở
  gói cao nhất.
- **Nguồn (đã kiểm chứng bằng tìm kiếm):**
  https://subshare.app/blog/procore-buildertrend-fieldwire-plangrid-companycam ,
  https://contractorforeman.com/10-construction-communication-tools-for-2026/
- **Đánh giá:** ghim việc theo vị trí bản vẽ là điểm mạnh thật của
  Fieldwire, nhưng cần trình xem bản vẽ — nặng với máy yếu + offline-
  first, và Task Tracker Pro V1 đã có "vị trí (phòng/khu vực)" dạng text
  là đủ cho thợ. Gemini đợt 1 còn nói Fieldwire "nâng cấp xem bản vẽ
  2D/3D ngoại tuyến trên máy cấu hình thấp" — **chưa kiểm chứng độc lập,
  chỉ ghi nhận, không dùng làm căn cứ.**
- **Đề xuất:** **Task Tracker Pro — V2:** ghim việc lên sơ đồ mặt bằng
  (bản vẽ 2D đơn giản, không 3D). V1.2 không làm.

### 4. CompanyCam — Ảnh gắn tag theo dự án + AI sinh báo cáo từ ảnh

- **App đối thủ:** CompanyCam (tài liệu ảnh công trình).
- **Tính năng/cập nhật:** mọi ảnh tự gắn timestamp + tag theo dự án
  ngay khi chụp; ghi chú/markup trực tiếp trên ảnh; báo cáo gửi khách
  từ ảnh. Giá (kiểm chứng 25/09/2026): $63–$199/tháng, sau đó $29 mỗi
  người. Theo nguồn so sánh thứ ba, CompanyCam đã có công cụ AI tự sinh
  báo cáo/checklist/caption từ ảnh — **chưa kiểm chứng từ nguồn chính
  thức của hãng, chỉ ghi nhận.**
- **Nguồn (đã kiểm chứng bằng tìm kiếm):**
  https://subshare.app/blog/procore-buildertrend-fieldwire-plangrid-companycam ,
  https://www.workreels.ai/blogs/workreels-vs-competitors-construction-photo-management-2026
- **Đánh giá:** đúng lõi Task Tracker Pro (ảnh là bằng chứng nghiệm
  thu). Điểm học được ngay: ảnh phải tự gắn ngày giờ + dự án/vị trí khi
  chụp, không để người dùng gõ tay — V1 đã có (ngày giờ + người chụp,
  không cho sửa tay). AI sinh báo cáo từ ảnh: hay, nhưng cần cloud/AI
  trả phí, trái tiêu chí offline-first + miễn phí mặc định.
- **Đề xuất:** **Task Tracker Pro — V1.2:** xem ảnh theo dự án dạng
  timeline (ảnh xếp theo ngày + phòng), không cần AI. AI gắn tag/tóm
  tắt ảnh: **chỉ theo dõi, V2 dưới dạng tầng tùy chọn (mặc định tắt)**,
  không hứa trước.

### 5. Todoist — Automations (beta) + mở team project cho gói miễn phí + Table layout (11/2026)

- **App đối thủ:** Todoist (task tracker chung).
- **Tính năng/cập nhật:** từ 16–23/11/2026: Automations (beta) lên gói
  Pro/Business; Comms (beta); team project mở cho cả Beginner và Pro
  (5 team project, tối đa 1.000 người, tối đa 5 khách — trước đây chỉ
  Business); Table layout lên Pro/Business; template sửa được (editable
  templates); tích hợp 90+ → 120+; Ramble 10 phiên/tháng ở gói miễn phí.
  Giá không đổi trong đợt này (Pro $5/tháng trả theo năm, Business
  $8/người/tháng trả theo năm — đã kiểm chứng 02/12).
- **Nguồn (đã kiểm chứng bằng tìm kiếm):**
  https://pricingsaas.com/companies/todoist/diffs/2026W48 ,
  https://releasebot.io/updates/todoist
- **Đánh giá:** 2 xu hướng đáng chú ý: (a) đối thủ đang mở tính năng
  nhóm xuống gói miễn phí — củng cố vị thế "miễn phí mặc định" của
  mình; (b) template sửa được + xem dạng bảng là tính năng rẻ, dễ làm,
  người dùng thật sự dùng.
- **Đề xuất:** **Task Tracker Pro — V1.2:** xem dạng bảng (Table) cho
  quản lý: việc xếp theo hạn/ưu tiên, sửa hạn + ưu tiên ngay trong bảng.
  **Task Tracker Pro — V2 (đã chốt):** mẫu việc sửa được (editable
  templates) — khớp quyết định "mẫu việc để V2" ngày 02/12, không kéo
  lên V1.2. Automations: chỉ theo dõi, không đưa vào V1.2 (Task Tracker
  Pro offline-first, automation cloud không phù hợp làm tầng mặc định).

### 6. ClickUp — Sheets, lịch làm việc chung, AI Live Artifacts + đổi tên gói, AI rời gói miễn phí (11/2026)

- **App đối thủ:** ClickUp (quản lý công việc all-in-one).
- **Tính năng/cập nhật:** release 4.10 (20/11): Sheets — bảng tính
  trong ClickUp (công thức phức tạp cho ngân sách/P&L); lịch làm việc
  chung toàn workspace (tuần làm việc, giờ làm, ngày nghỉ; Workload +
  Timesheets theo lịch đó); trigger automation từ Gmail/Outlook (mail
  mới tạo + giao việc); Brain²/Super Agent nối HubSpot/Salesforce.
  Ra mắt AI 19/11: Live Artifacts, Agent Workflows, Creative Studio.
  Trang giá đổi thành Free Forever, Core, Business, Enterprise, Max —
  **giải quyết mâu thuẫn giá đã ghi trong KE-HOACH.md mục 1.1** (nguồn
  tháng 8: Unlimited $7/Business $12; nguồn tháng 11: Core $9/Business
  $17 — hãng đã đổi tên gói). Brain² AI bị rút khỏi Free Forever, hết
  trial 500 credit.
- **Nguồn (đã kiểm chứng bằng tìm kiếm):**
  https://www.flowstream.io/blog/clickup-november-2026-updates/ ,
  https://pricingsaas.com/companies/todoist/diffs/2026W48 (mục ClickUp)
- **Đánh giá:** Sheets và lịch làm việc chung là 2 tính năng thực dụng
  cho đội nội thất; AI (Live Artifacts/Agent Workflows) là hướng đi
  chung của ngành nhưng đều ở tầng trả phí — xu hướng: AI đang rời khỏi
  gói miễn phí ở mọi hãng.
- **Đề xuất:** **Task Tracker Pro — V1.2:** lịch làm việc chung (tuần
  làm việc + ngày nghỉ lễ VN) để tính hạn/nhắc việc đúng ngày làm việc
  — lưu ý: hiện nhắc việc tính theo ngày UTC,
  thêm lịch làm việc phải chốt rõ cách tính trong đặc tả V1.2, không tự
  đổi quy ước.
  Email tạo việc tự động: **không đưa vào** (Task Tracker Pro
  offline-first, chưa có hạ tầng mail; trùng quy tắc "không email ở V1").

### 7. Trello — Bỏ Microsoft Teams khỏi Quick capture, bỏ focus blocks khỏi AI (11/2026)

- **App đối thủ:** Trello.
- **Tính năng/cập nhật:** 16–23/11/2026: Quick capture không còn
  Microsoft Teams (chỉ còn email + Slack); AI không còn mục lên lịch
  focus blocks. Giá không đổi (Standard $5, Premium $10, Enterprise
  $17,50, Atlassian Guard $4 — kiểm chứng 30/11/2026).
- **Nguồn (đã kiểm chứng bằng tìm kiếm):**
  https://pricingsaas.com/companies/trello/diffs/2026W48
- **Đánh giá:** tính năng nhỏ, đối thủ đang cắt bớt tích hợp AI rườm rà
  — củng cố hướng "ít tính năng, làm chắc" của Task Tracker Pro.
- **Đề xuất:** không đề xuất tính năng nào. Chỉ ghi nhận xu hướng cắt
  AI rườm rà.

### 8. Ghi chú Gemini đợt 1 (chưa kiểm chứng — không dùng làm căn cứ quyết định)

- Gemini (model `gemini-3.5-flash-lite`, `--team research`) đợt 1 nhận
  định: Procore "mở rộng Field Productivity, tối ưu đồng bộ mạng yếu"
  — không liên quan (quá lớn); Buildertrend "cải tiến change order trực
  quan" — xem xét học hỏi; Fieldwire "xem bản vẽ 2D/3D ngoại tuyến trên
  máy cấu hình thấp" — sao chép ý tưởng; CompanyCam "AI gắn nhãn ảnh
  theo phòng bằng AI cục bộ" — sao chép ý tưởng; Todoist "lọc task thời
  gian thực, app nhẹ" — không liên quan; ClickUp "gói offline tinh
  chỉnh" — không liên quan.
- **Đối chiếu:** các nhận định "sao chép ý tưởng" của Gemini về Fieldwire
  và CompanyCam trùng hướng với phát hiện đã kiểm chứng ở mục 3–4 (ghim
  việc theo vị trí, ảnh gắn tag), nhưng chi tiết cụ thể (2D/3D offline,
  AI cục bộ gắn nhãn theo phòng) **chưa kiểm chứng** — đã ghi rõ ở mục
  3–4, không đưa vào đề xuất V1.2/V2 dưới dạng sự thật.

---

## Đợt 2 — 03/12/2026 (chiều, 14:09)

**Kết quả: đợt 2 không có phát hiện mới.**

Đã rà lại cả 7 app của đợt 1 (Procore, Buildertrend, Fieldwire,
CompanyCam, Todoist, ClickUp, Trello) bằng tìm kiếm + Gemini
(`--team research`, model `gemini-3.5-flash-lite`): không có tính năng
mới, đổi giá hay đổi giấy phép nào xác minh được là xuất hiện từ sáng
nay (sau đợt 1) tới giờ. Gemini đợt 2 cũng kết luận "không xác minh
được thay đổi trong ngày 03/12" cho cả 7 app.

**Đã rà — danh sách kiểm chứng:**
- Procore: trang "Project Execution December 2026 Updates" + "What's
  New" (mở đọc ngày 03/12) — không có ngày đăng trên trang, kết quả
  tìm kiếm cho thấy trang đã tồn tại trước đợt 1 sáng nay; các mục ghi
  "Available December 15" là lịch phát hành tương lai, không phải mới
  trong ngày.
- Buildertrend, Fieldwire, CompanyCam: không có tin/tính năng mới ghi
  ngày 03/12; giá vẫn như đợt 1 (kiểm chứng 25/09–15/11/2026).
- Todoist, ClickUp, Trello: không có release note ghi ngày 03/12;
  ClickUp Task View 3.0 đăng 01/12 và ClickUpdates 2.137 đăng 01/12 —
  trước đợt 1 nên không tính là mới (xem ghi chú dưới).

**Đã thấy nhưng không tính là phát hiện mới (để đợt sau khỏi đếm trùng):**
- Procore tháng 12/2026 (trang cập nhật tháng 12, đã tồn tại trước đợt
  1): Daily Log — từ chối phải ghi lý do, từ chối hàng loạt trên
  mobile; Find Open Work by Location — lọc việc còn mở theo vị trí.
  Đánh giá nhanh: trùng với đề xuất đã có — "Trả lại sửa + lý do" đã
  ở V1 Task Tracker Pro, punch list theo vị trí đã đề xuất V1.2 ở đợt 1
  mục 1 — nên không thêm đề xuất mới.
- ClickUp Task View 3.0 (đăng 01/12/2026): bố cục task toàn màn hình /
  sidebar, sidebar điều hướng giữa task cha và subtask, nhóm quan hệ
  task lại với nhau. Nguồn: https://typefully.com/productive_will/introducing-task-view-30-in-clickup-gisUddx
  Đánh giá nhanh: chỉ theo dõi cho UI V1.2 (điều hướng task cha/con),
  không phải phát hiện mới của đợt 2.
- Gemini đợt 2 nói Fieldwire "cải thiện đồng bộ bản vẽ offline" và
  CompanyCam "ghim chú thích lên ảnh" công bố đầu tháng 12 — **không
  có ngày cụ thể, chưa kiểm chứng độc lập, không ghi làm phát hiện.**

---

## Nghiên cứu lại — 04/12/2026 (việc Chủ tịch giao trên Bản đồ 3D Tổng Công ty lúc 10:50, bị mất khỏi danh sách bản đồ, Chủ tịch quyết giữ lại làm tiếp)

**Câu hỏi của Chủ tịch:** phần mềm hiện quá đơn giản — đánh giá việc
thêm (1) dữ liệu mẫu để kiểm tra, (2) xuất nhập kho, (3) báo giá hợp
đồng, (4) dashboard động: phạm vi, mức độ cần thiết, đối thủ nào đã có,
làm trước/sau. **Phạm vi lần này: chỉ nghiên cứu + đề xuất, chưa code.**

**Phần mềm được đánh giá là Task Tracker Pro** — giả định ghi rõ để
Giám đốc/Chủ tịch đính chính nếu sai: việc này được giao ghi vào file
nghiên cứu của Task Tracker Pro, V1.0.0 vừa đóng gói 03/12 đang chờ
test máy thật, và bản đồ tổng nay chỉ ghi công ty 1 là "Task Tracker Pro
Nội thất". Hiện trạng đã kiểm chứng trong code và thiết kế:
- V1 đúng 10 mục 7.1 (KE-HOACH.md): dự án, việc, checklist, ảnh tiến
  độ, nhắc việc, nghiệm thu, xem vật tư + báo thiếu, lọc/tìm, xuất
  in/PDF + sao lưu, quyền tối thiểu. **Không có dữ liệu mẫu nghiệp vụ**
  (lần mở đầu chỉ seed 1 người dùng mặc định "Quản lý" —
  `AppDb.cs:106`, ghi rõ "không phải dữ liệu mẫu nghiệp vụ"), **không
  có dashboard** (S0 "Việc hôm nay" và S4 "Tổng quan dự án" là màn cố
  định, không cấu hình được), **không có kho/báo giá** (mục 7.3 chốt
  cứng: không import Excel hàng loạt, không sửa kho/tài chính, không báo
  cáo tài chính).
- **Lưu ý phạm vi (đã cập nhật 06/12):** kết luận "không xây lại những
  gì đã có" ở đoạn này đã HỦY theo quyết định 06/12 — kho và báo
  giá/hợp đồng làm ngay trong Task Tracker Pro (xem Đợt 4). Thiết kế
  dữ liệu mẫu (đợt mẫu "Đầy đủ", tiền tố `[MẪU]`, huy hiệu MẪU, xóa
  1 đợt trong 1 transaction, không tự seed) đã tái dùng cho V1.1.

### Kết luận chung (thứ tự làm)

1. **Dữ liệu mẫu — LÀM TRƯỚC, V1.1, ngay sau V1.0.0.** Mức cần thiết:
   **CAO.**
2. **Dashboard động (dạng cố định 6 biểu đồ + lọc) — LÀM SAU, V1.2.**
   Mức cần thiết: **CAO.**
3. **Xuất nhập kho — LÀM trong Task Tracker Pro (V1.3 pha 1, V2.1
   pha 2 — xem Đợt 4).** Mức cần thiết cho Task Tracker: **CAO**
   (Chủ tịch đánh dấu QUAN TRỌNG, thiếu vật tư chặn thi công hằng ngày).
4. **Báo giá / hợp đồng — LÀM trong Task Tracker Pro (V2 pha 1, V2.1
   pha 2 — xem Đợt 4).** Mức cần thiết cho Task Tracker: **CAO**
   (theo đánh giá kinh doanh; làm sau kho vì báo giá trên Excel hiện
   vẫn chạy được).
5. **Về cảm giác "quá đơn giản":** V1 đơn giản là do chốt thiết kế
   (10 mục 7.1). Cảm giác đơn giản chủ yếu đến từ 2 chỗ: (a) mở app
   lần đầu thấy DB trống (chỉ có người dùng "Quản lý") → dữ liệu mẫu
   khắc phục ngay; (b) không có số liệu tổng quan → dashboard khắc phục.
   Hai việc này đủ làm V1.1/V1.2 trông "đầy đặn" mà không phá phạm vi V1.

### 1. Dữ liệu mẫu để kiểm tra — Mức cần thiết: CAO — Làm trước (V1.1)

- **Đối thủ nào có:** không tìm thấy hãng nào có nút "tạo dữ liệu mẫu
  để kiểm tra rồi xóa sạch". Cái đối thủ có
  là **thư viện mẫu dự án (template):** ClickUp, Asana, Trello,
  monday.com đều có mẫu dự án mở bằng 1 chạm (mẫu có sẵn việc, trạng
  thái, chế độ xem, KPI) trên gói miễn phí — đã kiểm chứng qua tổng hợp
  tháng 11/2026 (https://www.thecollaborativeorganization.com/blog/project-management-templates-free ,
  https://weekblast.com/blog/project-management-templates).
  Gemini đợt này nói "hầu hết SaaS đều có project mẫu khi tạo tài khoản
  mới" — **nói quá, chỉ ghi nhận ở mức thư viện mẫu, không dùng làm
  căn cứ chi tiết.**
- **Phạm vi (NHỎ):** 1 đợt mẫu "Đầy đủ" tạo trong 1 transaction + xóa
  toàn bộ trong 1 transaction; mọi dòng mẫu đánh dấu, tên có tiền tố
  `[MẪU]`, huy hiệu MẪU trên danh sách, không tự chạy bao giờ (không
  seed, không migration, không first-run). Nội dung mẫu theo đúng chuỗi
  nghiệp vụ nội thất: 2–3 dự án mẫu (căn hộ + nhà phố), việc mẫu đủ các
  trạng thái + checklist, ảnh mẫu, vật tư mẫu + 1 báo thiếu mẫu. **Tái
  dùng nguyên thiết kế dữ liệu mẫu đã được Trần duyệt 10/11** — không
  cần quyết thiết kế mới, chỉ thu nhỏ cho 10 mục 7.1
  của Task Tracker Pro.
- **Vì sao làm trước:** gói V1.0.0 đã đóng gói xong, Trần sắp test trên
  máy thật — không có dữ liệu mẫu thì người test phải nhập tay toàn bộ
  dự án/việc/người mới thấy được Kanban, nhắc việc, nghiệm thu; dữ liệu
  mẫu còn dùng để demo/bán. Đây là việc duy nhất trong 4 nhóm phục vụ
  **ngay vòng test V1 đang chờ**, nên làm trước.
- **Lưu ý:** dữ liệu mẫu là tính năng tùy chọn, mặc định tắt, chỉ
  Admin — không phá phạm vi V1 đã chốt; đóng gói thành V1.1 riêng, test
  độc lập lại trước khi gửi Trần.

### 2. Dashboard động — Mức cần thiết: CAO — Làm sau dữ liệu mẫu (V1.2)

- **Đối thủ nào có:** gần như mọi app quản lý việc chuyên nghiệp đều
  có, và đều ở gói trả phí — đã kiểm chứng qua tổng hợp tháng 11/2026:
  Asana dashboard + báo cáo tổng thể từ Starter $10,99/người/tháng
  (biểu đồ tùy chỉnh theo người giao, trường tùy chỉnh, trạng thái,
  thời gian + ô chữ); ClickUp dashboard từ các thẻ, tối đa 100 thẻ,
  dùng thử ở Free/Core, đầy đủ ở Business $17; Trello Dashboard view
  ở Premium $10 (cùng Calendar, Timeline, Table, Map); Procore 360
  Reporting + trình tạo dashboard tùy chỉnh (đợt 1 đã kiểm chứng 31 cột
  mới tháng 11/2026 trên procore.com). Nguồn:
  https://tasktrackersoft.com/task-tracker-dashboard ,
  https://www.cucopilot.com/article/which-project-management-solutions-offer-customizable-dashboards-for
- **Phạm vi (TRUNG BÌNH, nếu làm đúng mức V1.2):** 6 biểu đồ cố định
  trả lời câu hỏi quản lý hằng tuần (việc mở theo trạng thái, quá hạn
  theo người, hoàn thành mỗi tuần, việc chờ nghiệm thu, tiến độ theo dự
  án, vật tư báo thiếu) + lọc theo dự án/người/khoảng ngày; dữ liệu đã
  có sẵn trong SQLite (truy vấn COUNT/SUM), không migration mới. Thư
  viện biểu đồ WPF (LiveCharts / OxyPlot) **phải kiểm tra file LICENSE
  thật trước khi giao code** (theo tiêu chí công ty: giấy phép sạch;
  cả 2 thư viện này theo hiểu biết hiện tại là MIT, nhưng chưa kiểm
  chứng — không giao code khi chưa kiểm chứng).
- **Vì sao làm sau dữ liệu mẫu:** dashboard chỉ có ý nghĩa khi đã có
  dữ liệu để tổng hợp — chạy dashboard trên DB trống thì toàn số 0.
  Thứ tự đúng: dữ liệu mẫu (V1.1) → dashboard (V1.2). Kéo-thả widget
  tự sắp xếp (kiểu ClickUp/Procore) là **V2**, không làm ở V1.2 —
  V1.2 chỉ cần 6 biểu đồ cố định + lọc là đủ cho chủ xưởng nhìn nhanh
  "dự án nào trễ, ai đang quá tải".
- **Hiện trạng V1:** S0 "Việc hôm nay" + S4 "Tổng quan dự án" đã có
  nhưng là màn cố định — dashboard V1.2 là màn mới, không sửa S0/S4.

### 3. Xuất nhập kho — Mức cần thiết cho Task Tracker Pro: CAO — LÀM trong Task Tracker Pro (V1.3 pha 1, V2.1 pha 2)

- **Đối thủ nào có:** chỉ các nền tảng ERP thi công mới có kho thật —
  đã kiểm chứng:
  - **Procore Materials** (hướng dẫn chính thức
    support.procore.com): nhận/quản lý tồn kho vật tư, xuất vật tư ra
    công trường, import danh sách vật tư + import PO bằng file .xlsx
    (tối đa 20.000 dòng/lần), đặt hàng cần gói Project Financials.
  - **JobTread:** CRM, takeoff, báo giá, hợp đồng, PO, ngân sách, job
    costing ($199/tháng + $20/người — kiểm chứng 10/2026).
  - **Contractor Foreman:** báo giá, PO, nhà thầu phụ, change order,
    chấm công ($49–$332/tháng theo số người).
  - **Buildertrend:** PO gắn ngân sách từng job + cổng nhà cung cấp,
    **nhưng KHÔNG phải hệ kho — không theo dõi tồn kho hiện có**
    (theo so sánh tháng 04/2026).
  - **Không có:** Fieldwire, CompanyCam, Trello, Todoist, Asana (theo
    Gemini đợt này, khớp nghiên cứu đợt trước — các app này là theo dõi
    việc/ảnh, không phải ERP).
  - Nguồn: https://support.procore.com/products/online/materials-user-guide-with-project-financials ,
    https://contractorofficestack.com/jobtread-vs-buildertrend-vs-contractor-foreman ,
    https://comparisoft.com/best-inventory-for-construction-companies/
- **Phạm vi (LỚN nếu tự làm):** bảng vật tư + phiếu nhập/xuất/chuyển +
  tồn kho + kiểm kê + import Excel + chặn xuất quá tồn + quyền kho —
  gần như 1 module ERP thu nhỏ, vượt xa "theo dõi việc".
- **Kết luận (đã cập nhật 06/12 — kết luận cũ HỦY):** kho làm trong
  Task Tracker Pro — V1.3 pha 1 (danh mục vật tư, phiếu nhập/xuất gắn
  việc, tồn tự động, cảnh báo 2 mức, import Excel danh mục), V2.1 pha 2
  (chuyển kho, kiểm kê theo chu kỳ, nhà cung cấp + PO, mã vạch).
  Xem Đợt 4. Nhu cầu thật của thợ trong Task Tracker Pro là "vật tư
  này còn hay hết" — V1 đã có "xem vật tư liên quan + báo thiếu".
- **Phân biệt 2 loại kho (để khỏi nhầm khi quyết):** kho xưởng (tồn
  kho thật, cần Fishbowl/Foundation kiểu ERP) khác với tiêu thụ tại
  công trường (vật tư mua thẳng cho từng dự án, gắn ngân sách — kiểu
  Buildertrend/Procore). Đội nội thất 5–20 người phần lớn ở loại thứ
  hai.

### 4. Báo giá / hợp đồng — Mức cần thiết cho Task Tracker Pro: CAO — LÀM trong Task Tracker Pro (V2 pha 1, V2.1 pha 2)

- **Đối thủ nào có:** các nền tảng thi công trọn gói — đã kiểm chứng
  (nguồn đọc trên trang hãng tháng 10–11/2026):
  - **Buildertrend:** proposal theo mẫu (hạng mục, điều khoản, dự phòng),
    change order có chữ ký khách, ký số, đồng bộ ngân sách.
  - **JobTread:** báo giá good/better/best, chuyển proposal thành hợp
    đồng ký điện tử, change order khách duyệt online.
  - **Houzz Pro:** báo giá, proposal, takeoff, mặt bằng 3D, xuất hóa
    đơn ($199/tháng 1 người; Teams $399/tháng 5 người).
  - **Contractor Foreman:** báo giá, takeoff số, thầu, PO, change
    order, hóa đơn.
  - **Procore:** change order, ngân sách (phân khúc tổng thầu thương
    mại).
  - **Không có:** ClickUp, Asana, Trello, Todoist, Fieldwire (theo
    Gemini đợt này, khớp nghiên cứu đợt trước).
  - Nguồn: https://setell.ai/blog/best-general-contractor-quoting-software-2026 ,
    https://www.followupcrm.com/blog/construction-proposal-software ,
    https://www.getaccept.com/blog/construction-proposal-software
- **Phạm vi (LỚN nếu tự làm):** bóc tách khối lượng, đơn giá, chiết
  khấu, VAT, mẫu in hợp đồng, ký điện tử, đồng bộ change order với ngân
  sách — là 1 sản phẩm khác, không phải tính năng thêm vào task tracker.
- **Kết luận (đã cập nhật 06/12 — kết luận cũ HỦY):** báo giá/hợp đồng
  làm trong Task Tracker Pro — V2 pha 1 (soạn báo giá, xuất PDF, trạng
  thái, tạo dự án từ báo giá duyệt, hợp đồng), V2.1 pha 2 (ký điện tử
  — cần nghiên cứu pháp lý VN riêng; change order; hạng mục tùy chọn).
  Xem Đợt 4.
- **Lưu ý pháp lý (chưa kiểm chứng, không tự quyết):** ký điện tử trên
  proposal/hợp đồng ở VN có yêu cầu riêng — nếu sau này làm ký số trong
  Task Tracker Pro thì cần nghiên cứu riêng, không đưa vào đề xuất này.

### Ghi chú Gemini đợt này (chưa kiểm chứng — không dùng làm căn cứ quyết định)

- Gemini (model `gemini-3.5-flash-lite`, `--team research`) nhận định:
  dữ liệu mẫu "hầu hết SaaS đều có project mẫu khi tạo tài khoản" —
  nói quá, đã đính chính ở mục 1 (chỉ có thư viện mẫu); kho "Fieldwire,
  CompanyCam, Trello, Todoist, Asana không có" — khớp nghiên cứu trước,
  giữ; báo giá "ClickUp, Asana, Trello, Todoist, Fieldwire không có" —
  khớp nghiên cứu trước, giữ; dashboard "Procore, Buildertrend,
  Fieldwire, ClickUp, Asana, Trello đều có" — đã kiểm chứng lại ở mục 2
  (trừ Fieldwire/Buildertrend: dashboard của 2 hãng này chỉ thấy qua
  nguồn thứ ba, không kiểm chứng từ trang hãng — ghi rõ, không dùng
  làm căn cứ chính).
- Đánh giá mức độ cần thiết của Gemini (mẫu: trung bình-khá; kho: quan
  trọng với xưởng sản xuất; báo giá: cao về kinh doanh; dashboard: rất
  cần) **đã được điều chỉnh trong báo cáo này** — xem kết luận chung
  và Đợt 4 để biết mức cuối (kho + báo giá/hợp đồng làm trong
  Task Tracker Pro theo quyết định 06/12).

---

## Đợt 3 — 06/12/2026 (trọng tâm: tính năng mới + giao diện bớt đơn điệu)

**Bối cảnh:** Chủ tịch nhận xét giao diện hiện tại đơn điệu. Lệnh làm
việc liên tục, không chờ kết quả test máy thật. Đợt này rà tính năng
mới từ 04/12 tới nay + tham khảo giao diện đối thủ để bớt đơn điệu.
**Chỉ nghiên cứu Task Tracker Pro** (phạm vi mới 06/12, xem đầu file).

**Chẩn đoán "đơn điệu" — căn cứ THIET-KE-UI.md (đã kiểm chứng trong
file thiết kế):** nền tối `#0F1117`, thẻ `#1E222D`, chỉ **1 màu nhấn
duy nhất** là tím `#7C3AED` (chỉ nút chính + mục đang chọn), màu ngữ
nghĩa (đỏ/vàng/xanh lá) chỉ là chip nhỏ, không gradient/glow/animation
(cấm theo thiết kế — máy yếu + ngoài nắng), không ảnh bìa, không màu
riêng cho từng dự án, không avatar trên thẻ, mở app lần đầu DB trống
(chỉ có người dùng "Quản lý") nên màn đầu tiên trơ trụi. Khắc phục đúng
hướng là **màu phẳng + ảnh tĩnh** (không tốn GPU, chạy máy yếu), không
phải hiệu ứng. Mọi đề xuất dưới đây giữ nguyên quy tắc cứng của thiết
kế: tương phản tối thiểu 4.5:1, vùng bấm tối thiểu 48×48px, không
glassmorphism/glow/animation. V1 đã đóng gói (V1.0.0, 03/12) nên mọi
đổi giao diện vào **V1.1 (mục rẻ) / V1.2 / V2**, không sửa V1.

### A. Tính năng mới từ 04/12 tới nay

- **ClickUp 4.11 — Artifacts (04/12/2026) — MỚI, đã kiểm chứng:**
  ClickUp ra mắt Artifacts: dùng Brain (AI) để tạo app tùy chỉnh,
  dashboard và deck từ prompt hoặc file, dữ liệu live từ task/Docs;
  Artifacts đồng bộ live, sửa bằng Brain hoặc sửa tay, gắn làm view
  trong List/Folder/Space, xuất bản lên web, lưu thành mẫu dùng lại.
  Nguồn (đã kiểm chứng bằng tìm kiếm):
  https://feedback.clickup.com/changelog ,
  https://releasebot.io/updates/clickup
  **Đánh giá:** chỉ theo dõi, **không đưa vào** Task Tracker Pro.
  Artifacts cần AI cloud (Brain) + tài khoản ClickUp — trái tiêu chí
  offline-first + miễn phí mặc định. Nhưng nó xác nhận hướng dashboard
  V1.2 đã chọn là đúng: đối thủ đang làm dashboard dễ tạo hơn; mình
  làm theo cách offline (6 biểu đồ cố định + lọc, đã đề xuất V1.2 ở
  mục Nghiên cứu lại), không làm theo cách AI cloud. Lưu ý: Gemini đợt
  3 nói "không xác minh được thay đổi nào 04–06/12" — **sai ở điểm
  này**, tìm kiếm đã kiểm chứng ClickUp 4.11 ngày 04/12; đã đính chính
  trong mục này, không tin lời Gemini khi chưa đối chiếu.
- **Todoist tháng 12/2026 — chỉ sửa nhỏ, đã kiểm chứng:**
  lịch (giữ task ở mép lịch thì hiện mũi tên + vòng tròn), phím tắt
  lịch hẹn (3 ngày / 1 tuần / 1 tháng), Quick Add nhận diện dự án có
  sẵn, task hoàn thành nhân bản được, sắp xếp theo hạn ưu tiên việc
  ưu tiên cao hơn. Không có tính năng lớn mới. Nguồn:
  https://releasebot.io/updates/todoist/todoist
  **Đánh giá:** không đề xuất gì. Phím tắt lịch hẹn là ý hay nhưng nhỏ,
  để đội thiết kế cân nhắc ở V1.2 (không phải tính năng riêng).
- **Trello — không có gì mới:** bản Android 2026.9.2 chỉ sửa lỗi +
  hiệu năng. **Procore — chưa có gì mới chạy thật:** các mục ghi
  "Available December 15" (đóng/mở kỳ chấm công, Production Tracking
  Tool...) vẫn là lịch phát hành tương lai, chưa chạy ngày 06/12 — đã
  ghi ở đợt 2, không tính lại. **Buildertrend / Fieldwire / CompanyCam
  / JobTread — không có tin/tính năng mới nào kiểm chứng được từ
  04/12 tới nay** (Fieldwire × Hilti chỉ là video quảng cáo, không
  phải tính năng).

### B. Giao diện bớt đơn điệu — 9 đề xuất đã xếp thứ tự

**1. Màu riêng cho từng dự án — V1.1 (rẻ nhất, làm đầu tiên).**
- **Đối thủ:** Asana cho dự án mang màu + icon + ảnh bìa riêng (đã
  kiểm chứng qua so sánh tháng 12/2026:
  https://project-management.relokia.com/?p=59572). Todoist có icon
  cho dự án (đã kiểm chứng qua ghi chú sửa lỗi tháng 12/2026: "Project
  icons..."); màu riêng cho dự án theo Todoist là theo tổng hợp Gemini,
  **chưa kiểm chứng độc lập**.
- **Áp dụng:** thêm 1 cột màu cho mỗi dự án (chọn trong ~8 màu phẳng
  đã định sẵn, vẫn đạt 4.5:1 trên nền tối); màu đó hiện ở chấm màu
  sidebar, vạch trên thẻ dự án và tiêu đề màn S4. Chi phí: 1 cột DB +
  binding XAML.
- **Vì sao làm đầu tiên:** 1 thay đổi nhỏ phá được cảm giác "toàn tím
  trên nền đen" ở mọi màn, dự án nào nhìn cũng nhận ra ngay.

**2. Viền trái màu theo loại việc / ưu tiên (3–4px) — V1.1.**
- **Đối thủ:** Trello có 30 màu nhãn + chế độ thân thiện với mù màu
  (đã kiểm chứng, nguồn tháng 09/2026:
  https://www.citeables.com/article/how-can-i-use-tags-and-labels-to-organize-tasks-more-effectively).
  Fieldwire "mã hóa màu theo ưu tiên" là theo Gemini, **chưa kiểm
  chứng**.
- **Áp dụng:** viền trái 3–4px trên thẻ việc ở Kanban S2 + danh sách
  S1, màu theo nhóm nghề (mộc / điện nước / sơn) hoặc theo ưu tiên.
  Chi phí: chỉ đổi style thẻ, không thêm dữ liệu mới (nhóm nghề đã có
  ở trường vị trí/loại việc).
- **Vì sao:** Kanban có nhịp màu mà không cần sơn cả thẻ.

**3. Avatar chữ cái đầu của người nhận trên thẻ — V1.1.**
- **Đối thủ:** Trello hiện thành viên (người nhận) ngay trên thẻ (đã
  kiểm chứng qua so sánh Trello–Asana). Asana/ClickUp tương tự theo
  tổng hợp Gemini.
- **Áp dụng:** vòng tròn nhỏ 32px, 2 chữ cái đầu tên thợ (VD "NV"),
  nền màu phẳng theo người (tái dùng bảng màu dự án). Không dùng ảnh
  thật — offline, không tốn dung lượng, không lộ ảnh cá nhân.
- **Vì sao:** màn hình có "người" thì bớt trơ; thợ nhìn thẻ biết ngay
  việc của ai mà không cần đọc chữ.

**4. Màn trống có hình + chữ hướng dẫn (empty state) — V1.1.**
- **Đối thủ:** Todoist dùng empty state mô tả sinh động (theo tổng
  hợp Gemini, **chưa kiểm chứng từ trang hãng**); đây là mẫu chung
  của app quản lý việc.
- **Áp dụng:** khi danh sách/Kanban/dự án trống thì hiện hình phẳng
  đơn giản + 1 câu hướng dẫn + nút hành động ("Tạo việc đầu tiên",
  "Tạo dữ liệu mẫu"). Gắn với dữ liệu mẫu V1.1 (mục Nghiên cứu lại):
  DB trống là lý do lớn nhất khiến lần mở đầu tiên trông đơn điệu —
  empty state + dữ liệu mẫu giải quyết cùng lúc.
- **Vì sao:** rẻ nhất trong danh sách (chỉ thêm 1 khối UI khi rỗng),
  tác động lớn nhất vào ấn tượng đầu tiên.

**5. Thumbnail ảnh mới nhất trên thẻ việc — V1.2.**
- **Đối thủ:** Trello có **card covers** — màu đặc hoặc ảnh, chỉ ở
  dải trên của thẻ (đã kiểm chứng qua cộng đồng Atlassian + tài liệu
  chính thức:
  https://community.atlassian.com/forums/discussion/3178200/can-i-colour-code-whole-cards-not-just-labels).
  Buildertrend có ảnh trong daily log (đã kiểm chứng các đợt trước);
  "thumbnail ngay trên thẻ việc" là suy ra từ đó, **chưa kiểm chứng
  trực tiếp**.
- **Áp dụng:** trên thẻ việc ở Kanban S2 + danh sách S1, hiện thumbnail
  nhỏ (ảnh tiến độ mới nhất của việc đó, đã lưu file ngoài DB ở V1).
  Chi phí: nhỏ — ảnh đã có sẵn, chỉ thêm hiển thị + cache thumbnail.
- **Vì sao:** thẻ việc hết là chữ khô — thợ nhìn ảnh biết ngay việc gì,
  đúng bản chất "ảnh là bằng chứng nghiệm thu" của sản phẩm.

**6. Ảnh bìa dự án — V1.2.**
- **Đối thủ:** Asana cho dự án thêm ảnh bìa (đã kiểm chứng qua so
  sánh Trello–Asana, nguồn trên).
- **Áp dụng:** mỗi dự án chọn 1 ảnh bìa (ảnh công trình thật), hiện ở
  đầu màn S4 + trên thẻ dự án. Tái dùng kho ảnh V1 (file ngoài DB).
  Chi phí: nhỏ–trung bình (chọn/cắt/lưu ảnh bìa).
- **Vì sao:** S4 là màn quản lý nhìn nhiều nhất; có ảnh bìa thì mỗi dự
  án có "mặt" riêng, khác hẳn thẻ xám hiện tại.

**7. Thanh tiến độ nhiều màu trong Tổng quan dự án (S4) — V1.2.**
- **Đối thủ:** ClickUp dashboard widgets / progress bar (đã kiểm
  chứng các đợt trước: dashboard từ các thẻ, tối đa 100 thẻ).
- **Áp dụng:** một phần của dashboard V1.2 đã đề xuất ở mục Nghiên cứu
  lại (6 biểu đồ cố định + lọc) — thanh tiến độ theo trạng thái (xanh
  lá hoàn thành / vàng đang làm / đỏ trễ) vẽ bằng hình phẳng 2D, không
  animation.
- **Vì sao:** S4 hiện tại là màn cố định ít số liệu; thêm tiến độ màu
  là bước rẻ nhất của dashboard mà không cần làm cả màn dashboard mới.

**8. Chủ đề sáng (light theme) + mật độ hiển thị — V2.**
- **Đối thủ:** ClickUp/Todoist có theme + tùy chọn hiển thị (theo
  tổng hợp Gemini, **chưa kiểm chứng chi tiết từ trang hãng**).
- **Áp dụng:** V2 — cần làm lại toàn bộ token màu WPF (hiện chỉ có 1
  bộ token tối) + tùy chọn mật độ (thoải mái/gọn). Chi phí: lớn.
- **Vì sao để V2:** đổi theme là việc lớn, không làm trong V1.1/V1.2;
  ngoài nắng thì nền tối hiện tại vẫn hợp lý hơn nền sáng.

**9. KHÔNG làm — ghi rõ để đội thiết kế khỏi thử:**
- Gradient/glow/glassmorphism/animation: thiết kế V1 cấm, máy yếu +
  ngoài nắng không cần.
- **Tô nền cả thẻ việc bằng màu:** chính Trello cũng KHÔNG làm được
  (đã kiểm chứng: "not possible to color the entire card" — màu chỉ
  ở nhãn + dải cover trên cùng). Muốn màu thì dùng viền trái (mục 2)
  + cover trên (mục 5), không sơn cả thẻ — sơn cả thẻ phá tương phản
  chữ 4.5:1.

### C. Ghi chú Gemini đợt 3 (chưa kiểm chứng — không dùng làm căn cứ quyết định)

- Gemini (model `gemini-3.5-flash-lite`, `--team research`) nói không
  có thay đổi nào 04–06/12 — **sai**: tìm kiếm đã kiểm chứng ClickUp
  4.11 Artifacts ngày 04/12 (mục A). Bài học: đợt nào cũng phải đối
  chiếu tìm kiếm, không tin lời Gemini về "không có gì mới".
- 6 ý giao diện của Gemini (màu dự án Todoist, avatar Asana, cover
  Trello, widget ClickUp, mã màu Fieldwire, thumbnail Buildertrend)
  đã được kiểm chứng lại từng ý ở mục B: ý nào kiểm chứng được thì ghi
  nguồn, ý nào chưa thì ghi rõ "chưa kiểm chứng" — không ý nào bị
  loại, nhưng mức tin cậy khác nhau như đã ghi.

---

## Đợt 4 — 06/12/2026 (lệnh Chủ tịch sáng 06/12: 1.1.0 quá đơn điệu, sơ sài — thêm dashboard động, xuất nhập kho, báo giá hợp đồng)

**Bối cảnh:** Chủ tịch nhắn thẳng trong đoạn Giám đốc 06/12 10:49:
"Task tracker pro 1.1.0 quá đơn điệu sơ sài, giao đội nghiên cứu liên
tục nghiên cứu đối thủ, phát triển thêm tính năng mới. Thêm báo cáo
dashboard động, xuất nhập kho, báo giá hợp đồng..." (1.1.0 đã gửi link
cho Chủ tịch sáng 06/12, gồm dữ liệu mẫu + sửa uninstall). Thiết kế
V1.2 (dashboard động + polish giao diện) đang làm. **Đính chính lớn
nhất đợt này:** kết luận ở mục Nghiên cứu lại 04/12 — "xuất nhập kho +
báo giá/hợp đồng KHÔNG làm trong Task Tracker Pro, chỉ cầu nối đọc V2" — **HỦY**
theo quyết định 06/12. **Kho và báo giá/hợp đồng phải làm ngay trong Task Tracker
Pro.** Từ nay không viện dẫn dự án cũ nữa.

**Phân kỳ chung (trước/sau) — xem chi tiết từng nhóm dưới đây:**
1. **V1.2 (đang thiết kế):** dashboard động (6 biểu đồ + lọc +
   drill-down) + polish giao diện V1.1 (màu dự án, viền trái, avatar,
   màn trống — đợt 3) + ảnh bìa/thumbnail (đợt 3).
2. **V1.3:** kho pha 1 — danh mục vật tư + phiếu nhập/xuất gắn việc +
   tồn tự động + cảnh báo 2 mức + import Excel danh mục.
3. **V2:** báo giá/hợp đồng pha 1 — báo giá + xuất PDF + trạng thái +
   tạo dự án từ báo giá duyệt + hợp đồng; dashboard thêm 2 biểu đồ chi
   phí (cần giá trị hợp đồng nên chỉ làm được sau pha này).
4. **V2.1:** kho pha 2 (chuyển kho, kiểm kê theo chu kỳ, nhà cung cấp
   + PO, mã vạch) + báo giá pha 2 (ký điện tử — cần nghiên cứu pháp lý
   VN riêng; change order/phát sinh; hạng mục tùy chọn; nhật ký báo
   giá).
- **Vì sao kho làm trước báo giá** (dù luồng nghiệp vụ là báo giá →
  hợp đồng → dự án → việc → vật tư): (a) Chủ tịch đánh dấu kho là QUAN
  TRỌNG; (b) đau nhất hằng ngày là thi công — thiếu vật tư chặn việc
  ngay hôm nay, còn báo giá hiện làm trên Excel vẫn chạy được, không
  chặn thi công; (c) dữ liệu tồn kho nuôi biểu đồ dashboard số 6; (d)
  sản phẩm đã có sẵn dự án/việc ổn định nên kho gắn vào được ngay, còn
  liên kết báo giá → dự án thì thiết kế ở V2 pha 1, không làm sớm.
  Luồng nghiệp vụ không bị phá: V2 pha 1 mới nối báo giá → dự án, và
  kho pha 1 đã thiết kế để nhận liên kết PO/báo giá sau này (không
  đóng cửa dữ liệu).

### 1. Dashboard động — hỗ trợ thiết kế V1.2 đang làm

- **Biểu đồ/chỉ số nên có (6 biểu đồ + 4 thẻ KPI) — theo mẫu chung
  của đối thủ + hướng dẫn dashboard thi công:**
  - 4 thẻ KPI trên cùng: việc đang mở, việc quá hạn, việc chờ nghiệm
    thu, vật tư tồn thấp (thẻ thứ 4 chỉ có số thật sau kho V1.3; trước
    đó hiện số "báo thiếu" đã có ở V1).
  - Biểu đồ 1 — việc mở theo trạng thái (cột): Mới / Đang làm / Chờ
    nghiệm thu / Hoàn thành.
  - Biểu đồ 2 — quá hạn theo người (cột ngang, xếp theo số lượng): ai
    đang ngập việc.
  - Biểu đồ 3 — hoàn thành theo tuần (đường, 8–12 tuần): nhịp làm việc
    có đều không.
  - Biểu đồ 4 — tiến độ % theo dự án (cột): dự án nào trễ.
  - Biểu đồ 5 — chờ nghiệm thu theo dự án + số ngày chờ (aging): việc
    nào ngâm lâu.
  - Biểu đồ 6 — vật tư báo thiếu / tồn thấp theo dự án (sau kho V1.3;
    trước đó dùng số "báo thiếu" của V1).
  - Nguồn (đã kiểm chứng bằng tìm kiếm): mẫu 6 biểu đồ cho quản lý
    tuần — việc mở theo trạng thái, quá hạn theo người, hoàn thành mỗi
    tuần (https://tasktrackersoft.com/task-tracker-dashboard, đợt 3);
    panel dashboard thi công chuẩn — % hoàn thành so với kế hoạch, mốc
    14–30 ngày tới, hạng mục tới hạn, ngân sách vs thực tế, change
    order, RFI theo tuổi, PO chờ + ngày giao
    (https://www.buildaec.ai/blog/what-a-good-construction-project-dashboard-should-show);
    KPI thi công — tiến độ kế hoạch vs thực tế, mốc, rủi ro đường găng,
    ngân sách vs cam kết, chi phí thực tế, chênh lệch, phơi nhiễm change
    order, % hoàn thành theo khu vực/nghề/giai đoạn
    (https://www.fanruan.com/en/blog/construction-dashboard-centralizes-project-data-for-teams).
- **Đối thủ làm ra sao (đã kiểm chứng các đợt trước):** Asana nhóm
  biểu đồ theo người giao / trường tùy chỉnh / trạng thái / thời gian +
  ô chữ; ClickUp dashboard từ các thẻ (tối đa 100 thẻ), dùng thử ở
  Free/Core, đầy đủ ở Business $17; Trello Dashboard view theo danh
  sách / hạn / thành viên / nhãn (Premium $10); Procore 360 Reporting
  thêm 31 cột tháng 11/2026, trong đó có mức tồn kho Materials.
- **Lọc / xem theo gì:** lọc toàn cục theo dự án, người, khoảng ngày
  (tuần này / tháng này / tùy chọn), trạng thái; nhóm theo dự án /
  người / ưu tiên / khoảng thời gian (mẫu Asana). **Drill-down:** bấm
  vào 1 cột / 1 con số KPI thì mở danh sách việc đã lọc sẵn đúng tiêu
  chí đó — mẫu chung của dashboard Asana/ClickUp, theo tổng hợp Gemini
  đợt này, **chưa kiểm chứng từng thao tác trên trang hãng** (ghi rõ,
  đội thiết kế tự quyết chi tiết bấm-chạm).
- **KHÔNG làm ở V1.2:** biểu đồ ngân sách vs chi phí thực tế, phơi
  nhiễm change order theo giá trị, dự báo chi phí hoàn thành — các panel
  này cần dữ liệu báo giá/hợp đồng nên **chỉ làm được ở V2** sau báo
  giá pha 1. Dashboard V1.2 chỉ dùng dữ liệu việc + vật tư đã có.
- **Nguyên tắc (từ hướng dẫn dashboard thi công, đã kiểm chứng):**
  dashboard chỉ hiện **ngoại lệ** (cái lệch, cái sắp tới hạn), không đổ
  toàn bộ dữ liệu lên màn hình; mỗi trạng thái đỏ/vàng phải bấm vào
  thấy được việc + người + bước tiếp theo.

### 2. Xuất nhập kho — QUAN TRỌNG, làm trong Task Tracker Pro (V1.3 pha 1, V2.1 pha 2)

- **Đối thủ làm kho/vật tư ra sao (đã kiểm chứng):**
  - **Procore Materials** (hướng dẫn chính thức
    support.procore.com, đợt 04/12): nhận/quản lý tồn kho, xuất vật
    tư ra công trường, chuyển kho, import danh sách vật tư + import PO
    bằng file .xlsx (tối đa 20.000 dòng/lần); đặt hàng cần gói Project
    Financials.
  - **Buildertrend:** PO gắn ngân sách từng job + cổng nhà cung cấp,
    **nhưng KHÔNG phải hệ kho — không theo dõi tồn kho hiện có**
    (đợt 04/12).
  - **JobTread / Contractor Foreman:** PO + ngân sách + job costing
    (JobTread $199/tháng; Contractor Foreman $49–$332/tháng — đợt
    04/12); cả 2 đều có mục quản lý tồn kho trong bảng tính năng (theo
    bảng so sánh SoftwareWorld, đợt 04/12).
  - **Fishbowl:** kho xưởng thật — tồn kho, điểm đặt lại, nhiều vị trí
    kho (đợt 04/12). **Sortly:** theo dõi dụng cụ/vật tư tiêu hao nhỏ
    (đợt 04/12).
  - **Thực hành kho chuẩn (đã kiểm chứng hôm nay):** tồn = tồn đầu +
    nhập − xuất; điểm đặt lại tính từ thời gian giao hàng + tồn an
    toàn; 2 mức cảnh báo — dưới mức cảnh báo → "Tồn thấp" (vàng), dưới
    mức nguy cấp / bằng 0 → "Nguy cấp"/"Hết hàng" (đỏ/xám); phân biệt
    Tồn thực / Khả dụng (tồn thực − đã giữ) / Đã giữ / Đang về; kiểm
    kê theo chu kỳ (đếm 1 lát nhỏ mỗi tuần) thay cho kiểm kê tổng cuối
    năm. Nguồn: https://www.appfarm.io/blog/how-to-improve-inventory-management ,
    https://www.equosnine.com/docs/v2/guides/managing-stock/
- **Phạm vi V1.3 — pha 1 (làm trước):**
  - Danh mục vật tư: mã, tên, đơn vị, nhóm (gỗ / phụ kiện / sơn / keo
    / điện nước...), tồn tối thiểu (mức cảnh báo + mức nguy cấp).
  - 1 kho xưởng duy nhất ở pha 1 (đội 5–20 người thường chỉ có 1 kho;
    nhiều kho để pha 2). Phiếu nhập (NK): mua về đưa vào xưởng, ghi
    nhà cung cấp + đơn giá nhập (để sau này tính giá trị tồn). Phiếu
    xuất (XK): **gắn với việc thi công cụ thể** (xuất cho việc nào, ai
    nhận) — đây là điểm nối kho với việc, đối thủ làm vậy (Procore
    xuất vật tư theo vị trí/công việc).
  - Tồn tự động: tồn đầu + nhập − xuất; trạng thái màu theo 2 mức cảnh
    báo; danh sách "tồn thấp" xếp theo mức độ gấp.
  - Nối với "báo thiếu vật tư" đã có ở V1: khi thợ báo thiếu, app kiểm
    tra tồn — còn hàng thì gợi ý xuất kho, hết hàng thì giữ nguyên báo
    thiếu + đưa vào danh sách cần mua.
  - Import Excel danh mục vật tư đầu vào (file mẫu .xlsx, theo mẫu
    Procore) — đội nhỏ nhập 1 lần lúc bắt đầu dùng kho.
  - Quyền: chỉ quản lý/giám sát được nhập/xuất; thợ chỉ xem tồn + báo
    thiếu (theo quyền tối thiểu V1).
- **Pha 2 — V2.1 (làm sau):** chuyển kho (xưởng ↔ công trường); kiểm
  kê theo chu kỳ + điều chỉnh chênh lệch; nhà cung cấp + PO (đặt mua
  khi chạm điểm đặt lại — chỉ gợi ý, không tự tạo PO); mã vạch; giá trị
  tồn kho theo đơn giá nhập.
- **Thiết kế để khỏi đóng cửa dữ liệu:** bảng vật tư + phiếu nhập/xuất
  làm từ pha 1 đã có chỗ gắn PO và báo giá sau này (mã PO, mã báo giá
  để trống ở pha 1, không sửa cấu trúc khi lên V2).

### 3. Báo giá → hợp đồng — làm trong Task Tracker Pro (V2 pha 1, V2.1 pha 2)

- **Luồng đối thủ (đã kiểm chứng 04/12):** khảo sát/yêu cầu → báo giá
  (estimate) → đề xuất (proposal, JobTread có gói tốt/hơn/tốt nhất) →
  khách duyệt + ký điện tử → hợp đồng → tự động sinh dự án + việc;
  change order khách duyệt online, đồng bộ ngân sách. Hãng có:
  Buildertrend (proposal theo mẫu, chữ ký số), JobTread (proposal →
  hợp đồng ký điện tử), Houzz Pro (báo giá, proposal, takeoff), 
  Contractor Foreman (báo giá, takeoff, thầu).
- **Mẫu biểu + dữ liệu cần có (đã kiểm chứng hôm nay qua 4 mẫu báo
  giá chuẩn):** tiêu đề (tên + địa chỉ + liên hệ công ty, thông tin
  khách, số báo giá, ngày báo giá); bảng hạng mục — mỗi dòng: mô tả,
  số lượng, đơn vị, đơn giá, thành tiền (tách riêng vật liệu và nhân
  công); chiết khấu; thuế (VAT); tổng cộng; hiệu lực báo giá (thường
  30 ngày); điều khoản thanh toán + đặt cọc (đợt 1/đợt 2); mục "không
  bao gồm" + đơn giá phát sinh thêm; dòng ký chấp nhận. Phân biệt: báo
  giá là giá cố định cho việc đã rõ phạm vi; dự toán (estimate) chỉ là
  ước tính, giá cuối có thể đổi. Nguồn:
  https://www.wps.com/blog/how-to-make-a-construction-quote-template-free-download/ ,
  https://ventora.cc/tools/quote-template ,
  https://buildworkpro.com/templates/construction-quote/ ,
  https://inite.ai/en/blog/quote-template
- **Phạm vi V2 — pha 1 (làm trước):**
  - Soạn báo giá: bảng hạng mục (vật liệu + nhân công riêng), số
    lượng × đơn giá = thành tiền từng dòng, chiết khấu, VAT, tổng cộng,
    hiệu lực 30 ngày, điều khoản thanh toán + đặt cọc, mục không bao
    gồm. Xuất PDF theo mẫu (V1 đã có xuất in/PDF ở mục 7.1-9 — tái
    dùng).
  - Trạng thái: Nháp → Đã gửi → Khách duyệt / Từ chối / Hết hạn; nhật
    ký báo giá (số đã gửi, số duyệt, tỉ lệ thắng — mẫu BuildWorkPro có
    sẵn bảng log này).
  - **Nút "Tạo dự án từ báo giá đã duyệt":** sinh dự án + việc từ các
    hạng mục báo giá (gom theo giai đoạn thi công) — đây là mối nối báo
    giá → dự án, làm ngay ở pha 1.
  - Hợp đồng: từ báo giá đã duyệt tạo hợp đồng (số hợp đồng, giá trị,
    ngày ký, lịch thanh toán theo đợt) — lưu trong app, chưa cần ký
    điện tử ở pha 1 (khách ký tay, đính kèm ảnh/scan hợp đồng đã ký
    như ảnh tiến độ).
- **Pha 2 — V2.1 (làm sau):** ký điện tử — **cần nghiên cứu pháp lý VN
  riêng trước khi làm** (chưa kiểm chứng; ghi chú cũ 04/12 giữ nguyên:
  không tự quyết); change order/phát sinh — khách đổi mẫu giữa chừng,
  duyệt online + đồng bộ ngân sách (đây chính là "ghi chú thay đổi" đã
  chốt để V2 ngày 02/12 — nay có chỗ ở trong báo giá pha 2, không còn
  là mục riêng lẻ); hạng mục tùy chọn (upsell ngoài tổng tiền — mẫu
  BuildWorkPro); báo giá tốt/hơn/tốt nhất (mẫu JobTread).
- **Lưu ý:** báo giá pha 1 không cần AI, không cần kết nối kế toán
  (đồng bộ QuickBooks của đối thủ là tầng cloud trả phí — không làm).
  Tiền tệ: VNĐ, thuế VAT theo quy định VN — đội đặc tả chốt số liệu
  khi làm V2, không đoán trong nghiên cứu này.

### Ghi chú Gemini đợt 4 (chưa kiểm chứng — không dùng làm căn cứ quyết định)

- Gemini (model `gemini-3.5-flash-lite`, `--team research`) đề xuất:
  4 thẻ KPI + 4 biểu đồ dashboard (việc theo trạng thái, quá hạn theo
  người, hoàn thành theo tuần, tiến độ % theo dự án); lọc theo dự án /
  người / ưu tiên / thời gian; drill-down bấm biểu đồ → danh sách lọc
  sẵn; kho pha 1 (danh mục + nhập/xuất tay + cảnh báo tồn thấp + gắn
  mã vật tư vào việc), pha sau (nhà cung cấp, lịch sử giá, mã vạch);
  báo giá pha 1 (bóc tách + đơn giá + PDF + trạng thái hợp đồng + tạo
  dự án từ báo giá duyệt), pha sau (ký điện tử, change order). Các ý
  này **đã được đối chiếu tìm kiếm ở các mục trên**: biểu đồ/lọc khớp
  mẫu đối thủ; drill-down chưa kiểm chứng từng thao tác; kho pha sau
  thiếu chuyển kho + kiểm kê (đã bổ sung từ thực hành kho chuẩn);
  "lịch sử nhập giá" của Gemini đã gộp vào pha 2 (đơn giá nhập ở phiếu
  nhập pha 1).

---

## Đang theo dõi tiếp (chưa có phát hiện mới — chỉ để không quên)

- Giá ClickUp gói Max mới + giá Brain² sau khi rời gói miễn phí.
- Procore AI (Assist/Magpie) có xuống gói thấp hơn không, giá Digital
  Coworker có công bố không.
- Buildertrend có công bố lại giá không (từ 2026 chỉ bán theo báo giá).
- Fieldwire/CompanyCam có ra tính năng AI nào chạy được offline/không
  cần cloud không.
- Todoist Automations (beta) hết beta thì tính phí ra sao, có xuống gói
  miễn phí không.
- Thư viện biểu đồ WPF cho dashboard V1.2 (LiveCharts / OxyPlot):
  kiểm tra file LICENSE thật trước khi giao code.
- ClickUp Artifacts (4.11, 04/12): thuộc gói nào, có xuống gói miễn
  phí không — để biết xu hướng "AI tạo dashboard" có rẻ dần không.
- Procore: các mục ghi "Available December 15" có chạy thật ngày
  15/12 không (Production Tracking Tool, đóng/mở kỳ chấm công).
- Màu riêng cho dự án của Todoist + mã màu ưu tiên của Fieldwire:
  kiểm chứng từ trang hãng khi cần đưa vào đặc tả V1.1.
- Tiến độ thiết kế V1.2 (dashboard động + polish) — Giám đốc giao Đội
  Thiết kế UI sáng 06/12; đợt nghiên cứu sau đối chiếu thiết kế V1.2
  với danh mục biểu đồ/lọc ở Đợt 4 xem còn thiếu gì.
- Ký điện tử ở VN (pháp lý, chữ ký số) — nghiên cứu riêng trước khi
  làm báo giá pha 2 (V2.1).
- ClickUp Artifacts (4.11, 04/12): thuộc gói nào, có xuống gói miễn
  phí không — để biết xu hướng "AI tạo dashboard" có rẻ dần không.
- Procore: các mục ghi "Available December 15" có chạy thật ngày
  15/12 không (Production Tracking Tool, đóng/mở kỳ chấm công).
- Màu riêng cho dự án của Todoist + mã màu ưu tiên của Fieldwire:
  kiểm chứng từ trang hãng khi cần đưa vào đặc tả V1.1.

---

*Cập nhật cuối: 06/12/2026 (Đợt 4 — lệnh Chủ tịch: thêm dashboard động,
xuất nhập kho, báo giá hợp đồng; dashboard V1.2 chi tiết, kho V1.3 pha 1,
báo giá/hợp đồng V2 pha 1). Đợt sau ghi tiếp xuống dưới, không xóa đợt
cũ.*
