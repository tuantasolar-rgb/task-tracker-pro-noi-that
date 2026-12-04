# Nghiên cứu liên tục — Đối thủ Task Tracker Pro

> **Chỉ thị đứng (Chủ tịch Trần giao trong sơ đồ công ty, 03/12/2026
> 09:56):** Đội Nghiên cứu làm việc liên tục — nghiên cứu các app đối
> thủ, cập nhật thêm tính năng mới. Việc đứng, không bao giờ đánh dấu xong.
>
> **Phạm vi — CHỈ công ty phần mềm nội thất (công ty 1):** Task Tracker
> Pro Nội thất. **Không nhận việc của công ty Dẫn đường,**
> không giao chéo giữa 2 công ty.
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
> (P3, A1 WPF + SQLite, desktop + Web, ảnh file ngoài DB + bắt buộc khi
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
Nội thất". Nếu Chủ tịch muốn đánh giá cho InteriorERP thì kết quả là
**"đã có đủ cả 4 nhóm, không cần thêm"** (xem bảng đối chiếu ngay dưới)
— không phải "thêm". Hiện trạng đã kiểm chứng trong code và thiết kế:
- V1 đúng 10 mục 7.1 (KE-HOACH.md): dự án, việc, checklist, ảnh tiến
  độ, nhắc việc, nghiệm thu, xem vật tư + báo thiếu, lọc/tìm, xuất
  in/PDF + sao lưu, quyền tối thiểu. **Không có dữ liệu mẫu nghiệp vụ**
  (lần mở đầu chỉ seed 1 người dùng mặc định "Quản lý" —
  `AppDb.cs:106`, ghi rõ "không phải dữ liệu mẫu nghiệp vụ"), **không
  có dashboard** (S0 "Việc hôm nay" và S4 "Tổng quan dự án" là màn cố
  định, không cấu hình được), **không có kho/báo giá** (mục 7.3 chốt
  cứng: không import Excel hàng loạt, không sửa kho/tài chính, không báo
  cáo tài chính).
- **Cả 4 nhóm đều đã có trong InteriorERP (sản phẩm anh em, cùng công
  ty 1):** dữ liệu mẫu Web 1.1.8 (Trần duyệt 10/11, đợt mẫu "Đầy đủ",
  tiền tố `[MẪU]`, huy hiệu MẪU, xóa 1 đợt trong 1 transaction, chặn
  xóa khi dữ liệu thật tham chiếu mẫu, không tự seed bao giờ); kho có
  phiếu nhập NK / xuất XK / chuyển / kiểm kê + import chứng từ bằng
  Excel; báo giá + hợp đồng có Duyệt/Từ chối + change order (4.0.0);
  dashboard Web có 9 thẻ số CEO + 5 biểu đồ (vòng 1.1.5) + module báo
  cáo. **Kết luận này quyết định hướng đề xuất: không xây lại trong
  Task Tracker Pro những gì InteriorERP đã có — theo P3 (độc lập trước,
  cầu nối, gộp sau).**

### Kết luận chung (thứ tự làm)

1. **Dữ liệu mẫu — LÀM TRƯỚC, V1.1, ngay sau V1.0.0.** Mức cần thiết:
   **CAO.**
2. **Dashboard động (dạng cố định 6 biểu đồ + lọc) — LÀM SAU, V1.2.**
   Mức cần thiết: **CAO.**
3. **Xuất nhập kho — KHÔNG làm trong Task Tracker Pro.** Mức cần thiết
   cho Task Tracker: **THẤP.** Chỉ cầu nối đọc (V2) từ InteriorERP.
4. **Báo giá / hợp đồng — KHÔNG làm trong Task Tracker Pro.** Mức cần
   thiết cho Task Tracker: **THẤP.** Chỉ cầu nối đọc (V2) từ
   InteriorERP.
5. **Về cảm giác "quá đơn giản":** V1 đơn giản là do chốt thiết kế
   (10 mục 7.1), không phải do thiếu kho/báo giá — kho và báo giá là
   nghiệp vụ ERP, không phải nghiệp vụ theo dõi việc. Cảm giác đơn giản
   chủ yếu đến từ 2 chỗ: (a) mở app lần đầu thấy DB trống (chỉ có người
   dùng "Quản lý") → dữ liệu mẫu khắc phục ngay; (b) không có số liệu
   tổng quan → dashboard khắc phục. Hai việc này đủ làm V1.1/V1.2 trông
   "đầy đặn" mà không phá phạm vi V1.

### 1. Dữ liệu mẫu để kiểm tra — Mức cần thiết: CAO — Làm trước (V1.1)

- **Đối thủ nào có:** không tìm thấy hãng nào có nút "tạo dữ liệu mẫu
  để kiểm tra rồi xóa sạch" như kiểu InteriorERP 1.1.8. Cái đối thủ có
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
  dùng nguyên thiết kế dữ liệu mẫu của InteriorERP 1.1.8 (Trần đã duyệt
  10/11)** — không cần quyết thiết kế mới, chỉ thu nhỏ cho 10 mục 7.1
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

### 3. Xuất nhập kho — Mức cần thiết cho Task Tracker Pro: THẤP — KHÔNG làm, chỉ cầu nối đọc (V2)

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
- **Vì sao không làm trong Task Tracker Pro:** InteriorERP đã có toàn
  bộ (phiếu NK/XK/chuyển/kiểm kê + import chứng từ Excel, đã qua các
  vòng code + test). Xây lại trong Task Tracker Pro là trùng lặp, trái
  P3 (độc lập trước, cầu nối, gộp sau). Nhu cầu thật của thợ trong Task
  Tracker Pro chỉ là "vật tư này còn hay hết" — V1 đã có "xem vật tư
  liên quan + báo thiếu". Đề xuất: **V2, cầu nối đọc:** Task Tracker
  Pro hiển thị tồn kho của vật tư liên quan (đọc từ InteriorERP qua cầu
  nối P3), không nhập/xuất trong Task Tracker.
- **Phân biệt 2 loại kho (để khỏi nhầm khi quyết):** kho xưởng (tồn
  kho thật, cần Fishbowl/Foundation kiểu ERP) khác với tiêu thụ tại
  công trường (vật tư mua thẳng cho từng dự án, gắn ngân sách — kiểu
  Buildertrend/Procore). Đội nội thất 5–20 người phần lớn ở loại thứ
  hai, và InteriorERP đã phủ loại này.

### 4. Báo giá / hợp đồng — Mức cần thiết cho Task Tracker Pro: THẤP — KHÔNG làm, chỉ cầu nối đọc (V2)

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
- **Vì sao không làm trong Task Tracker Pro:** InteriorERP đã có module
  Báo giá + Hợp đồng (4.0.0, có Duyệt/Từ chối + change order). Đề xuất:
  **V2, cầu nối đọc:** Task Tracker Pro hiển thị trạng thái báo
  giá/hợp đồng của dự án (đọc từ InteriorERP qua cầu nối P3), không soạn
  báo giá trong Task Tracker. Khi gộp theo P3, 2 sản phẩm dùng chung 1
  module báo giá/hợp đồng của InteriorERP.
- **Lưu ý pháp lý (chưa kiểm chứng, không tự quyết):** ký điện tử trên
  proposal/hợp đồng ở VN có yêu cầu riêng — nếu sau này làm ký số trong
  InteriorERP thì cần nghiên cứu riêng, không đưa vào đề xuất này.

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
  cần) **đã được điều chỉnh trong báo cáo này** theo 2 căn cứ Gemini
  không có: (a) InteriorERP đã có sẵn kho + báo giá + dashboard + dữ
  liệu mẫu; (b) quyết định P3 đã chốt 02/12 (độc lập trước, cầu nối,
  gộp sau). Mức "cao" của Gemini cho kho/báo giá là cao cho **công ty**,
  không phải cao cho **Task Tracker Pro**.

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

---

*Cập nhật cuối: 04/12/2026 (Nghiên cứu lại — dữ liệu mẫu V1.1,
dashboard V1.2, kho/báo giá không làm trong Task Tracker Pro). Đợt sau
ghi tiếp xuống dưới, không xóa đợt cũ.*
