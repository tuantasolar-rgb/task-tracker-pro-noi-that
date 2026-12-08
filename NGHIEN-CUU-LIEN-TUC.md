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
>
> **Mẫu deep-dive đối thủ — recon chuẩn (Giám đốc duyệt 07/12/2026, từ
> thử nghiệm replica-skill trên Fieldwire; file thử nghiệm:
> `THU-NGHIEM-replica-skill.md`). Dùng cho mỗi đợt deep-dive 1 đối
> thủ (không thay lịch quét tin hằng tháng):**
> 1. **Bảng nguồn** — help/docs, pricing, changelog, store listing,
>    video walkthrough công khai, trang hãng, API docs công khai; kèm
>    URL từng dòng.
> 2. **Màn hình S01...** — màn, cách tới, mục đích, thành phần chính,
>    trạng thái (trống / đang tải / đã điền / lỗi / mobile).
> 3. **Luồng F01...** — mục tiêu, màn hình đi qua, đếm bước happy path
>    (con số để so khi làm tính năng tương tự), edge case.
> 4. **Components lặp lại** — nút, bảng, modal, badge trạng thái...
> 5. **Data model suy ra** — thực thể, trường, quan hệ, bằng chứng, độ
>    tin cậy; đoán thì ghi là đoán. Độ tin cậy Gemini tự đánh phải hạ
>    1 bậc nếu chưa kiểm chứng (Gemini không duyệt web).
> 6. **Ma trận tính năng** — tính năng, nhóm, ưu tiên must / should /
>    could, ghi chú cho Task Tracker Pro.
> 7. **Skip-list** — không được / không nên clone + lý do.
> 8. **Size S/M/L/XL + 3 phần khó nhất.**
> 9. **Đào review** (mức 20 trích dẫn: G2, Capterra, Play/App Store,
>    Reddit) — xếp 3 danh sách: ghét gì / thiếu gì / chưa ai giải quyết
>    (góc định vị); kèm kế hoạch sửa cho Task Tracker Pro. Chỉ làm
>    100+ khi đối thủ là đầu vào trực tiếp cho V1.2/V2.
>
> **Quy tắc bắt buộc khi deep-dive:**
> - Luôn có **lượt kiểm chứng bằng tìm kiếm** (trang help + pricing +
>   listing) vì Gemini không duyệt web nên bỏ sót tính năng (Fieldwire:
>   bỏ ~15 tính năng: forms, RFI, submittal, change order, budget...).
> - Review: **trích dẫn nguyên văn + link**, không bịa review. Chủ đề
>   <3 review hoặc 1 nguồn = **MỎNG**, ghi rõ là mỏng, không trình
>   thành xu hướng. Nguồn tổng hợp thứ cấp ghi rõ là thứ cấp.
> - Chỉ học tính năng/luồng kiểu clean-room; không copy code/asset/
>   nội dung app gốc; không cào sau đăng nhập/paywall/captcha; không
>   clone app đem bán.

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

## Đợt 5 — 07/12/2026 (deep-dive Buildertrend theo mẫu recon chuẩn + phát hiện phụ Fieldwire)

> **Phương pháp:** mẫu recon chuẩn ở đầu file (Giám đốc duyệt 07/12).
> Gemini (`gemini-3.5-flash-lite`) làm khung recon, sau đó kiểm chứng
> bằng tìm kiếm (trang hãng, trang tính năng, G2, Capterra, bài tổng
> hợp). Đào review mức 20 trích dẫn (G2, Capterra, bài tổng hợp thứ
> cấp ghi rõ là thứ cấp).

### 5.1 Buildertrend — deep-dive recon

**Chọn trước ClickUp vì sát thi công nội thất hơn** (quản lý dự án nhà
ở/sửa chữa: lịch, ngân sách, cổng khách, phát sinh). Đối thủ đã biết
từ Đợt 1 (cổng khách + duyệt change order bằng số; giá công khai cuối
$339–$829/tháng — nay đã lỗi thời, xem mục giá bên dưới).

**Bảng nguồn (đã kiểm chứng):** buildertrend.com (trang tính năng +
cổng khách); projectmanager.com (danh sách tính năng + 3 gói);
list.solar + connecteam (tính năng, AI 2025–2026); G2 (232 review,
4.3/5); Capterra (1.461 review CA / 665 IL; Software Advice 2.486
review, 4.5/5; Trustpilot chỉ 8 review, 2.4/5 — mẫu quá nhỏ, không
dùng làm căn cứ chính).

**Màn hình (Gemini nêu 4, đã kiểm chứng bổ sung):** S01 Dashboard dự
án (tài chính + tiến độ + thông báo); S02 Lịch trình / Gantt; S03
Phát sinh (Change Orders); S04 Cổng khách (timeline rút gọn, album
ảnh, duyệt chọn mẫu). **Bổ sung đã kiểm chứng có qua trang tính năng
hãng:** Daily Logs (nhật ký + ảnh + thời tiết), Budget/Invoices/Bills
(dự toán, hóa đơn, thanh toán), Selections (chọn vật liệu + hạn mức +
ký duyệt), Documents/Files, Messages, Time Clock (chấm công GPS +
geofencing), Lead/CRM, Warranties. Web app có 5 khu vực cấp cao:
Sales, Jobs, Project Management, Files, Messaging.

**Luồng (Gemini):** F01 lên lịch + phân công thợ (S01 → S02 → thêm
việc → ngày bắt đầu/kết thúc → giao thợ → lưu; edge: thợ trùng lịch,
ngày kết thúc trước ngày bắt đầu); F02 tạo + duyệt phát sinh khi khách
đổi mẫu (S01 → S03 → tạo mới → mô tả + chi phí → gửi khách duyệt;
edge: khách không đồng ý giá). **F03 suy ra từ trang cổng khách hãng
(chưa quan sát trực tiếp):** khách duyệt selection/phát sinh + thanh
toán trên portal (S04 → xem → ký → trả tiền).

**Components (Gemini):** thanh Gantt, thẻ tóm tắt tài chính, badge
duyệt (Đã duyệt/Từ chối/Đang chờ), ô chọn mẫu kèm ảnh nhỏ.

**Data model suy ra (độ tin cậy đã hạ 1 bậc theo quy tắc mới — Gemini
không duyệt web):** Project (id, tên, khách, ngân sách, ngày bắt
đầu/kết thúc) — Trung bình; Schedule Task (id, project_id, tên, ngày
bắt đầu/kết thúc, người phụ trách, trạng thái) — Trung bình; Change
Order (id, project_id, mô tả, chi phí, trạng thái) — Thấp (đoán);
Client Selection (id, project_id, hạng mục, lựa chọn, trạng thái
duyệt) — Thấp (đoán). Bổ sung (suy ra từ tính năng hãng, Thấp, đoán):
DailyLog, Invoice, Document, TimeEntry.

**Ma trận tính năng — đã kiểm chứng:**

| Tính năng | Nhóm | Ưu tiên cho Task Tracker Pro | Ghi chú |
|---|---|---|---|
| Lịch trình Gantt (phụ thuộc, critical path, baseline, đồng bộ lịch) | Tiến độ | Must — V1.2 | Đợt 1 đã đề xuất lịch chung V1.2; thêm phụ thuộc/baseline ở V2 |
| Daily Logs (nhật ký + ảnh + thời tiết + báo trễ) | Hiện trường | Should — V1.2 | Nhật ký ngày = dạng báo cáo tiến độ theo ngày |
| Quản lý phát sinh (Change Orders) | Tài chính | Should — V2 | Chính là "ghi chú thay đổi" đã chốt V2 (Đợt 4) |
| Báo giá/đề xuất (Estimates/Proposals) | Tài chính | Must — V2 | Báo giá V2 pha 1 (Đợt 4); Buildertrend tách Proposals và Estimates thành 2 module gây nhập trùng — bài học: gộp 1 luồng |
| Ngân sách + chi phí thực tế (Budget, estimate-vs-actual) | Tài chính | Should — V2 | Cần dữ liệu báo giá (Đợt 4) |
| Selections (chọn vật liệu + hạn mức + ký duyệt) | Khách | Could — V2.1 | Khách nội thất hay đổi mẫu; làm đơn giản, không portal cloud |
| Hóa đơn + thanh toán online | Tài chính | Skip thanh toán online; hóa đơn để V2 | Thu tiền mặt/chuyển khoản là đủ cho xưởng VN |
| Cổng khách (Client Portal) | Khách | Skip — cloud | Không làm portal cloud; Web thợ V1 đã là kênh nội bộ |
| Cổng thầu phụ (Sub Portal) | Đội | Skip | Thợ dùng Web V1, không cần tài khoản phức tạp |
| Chấm công GPS + geofencing | Nhân sự | Could — V2.1 | Chỉ khi cần tính giờ vào ngân sách |
| Lead/CRM + bán hàng | Bán hàng | Skip | Ngoài phạm vi quản lý thi công |
| Bảo hành (Warranties) | Sau bàn giao | Could — V2.1 | |
| Quản lý tài liệu + tin nhắn | Tài liệu | Could — V2 | Ảnh/file đã có V1; tin nhắn dùng kênh sẵn có |
| AI (AI Client Updates, AI Bill Capture, AI Plans, AI Submittals) | AI | Chỉ theo dõi | Cần cloud; không chạy offline |
| Tổ chức file/ảnh (tìm lại được) | Tài liệu | Must — đã có V1 | Bài học: ảnh tải sai chỗ là tìm không ra (review G2) |

**Skip-list:** cổng khách cloud, thanh toán online, Lead/CRM, AI
cloud — lý do: cần server/cloud, trái offline-first, ngoài phạm vi
quản lý thi công nội bộ.

**Size:** XL toàn bộ Buildertrend; thu gọn (lịch + phát sinh + báo
giá) thì L (Gemini — đồng ý). **3 phần khó nhất (Gemini — đồng ý):**
Gantt trên WPF (không có thư viện Gantt cao cấp sẵn, phải tự viết
Custom Control); liên kết phát sinh với tổng chi phí dự án cho khớp
số trên SQLite; tránh xếp 1 thợ trùng lịch 2 nơi cùng lúc.

**Giá — kiểm chứng lại, CÓ THAY ĐỔI so với Đợt 1:** Buildertrend
**bỏ công bố giá trong 2026, chuyển sang báo giá theo doanh thu xây
dựng hằng năm** (điền form → gặp sale → báo giá). Gói công khai cuối
(late 2024): Essential $449/tháng trả năm ($499 trả tháng), Advanced
$719 ($799), Complete $989 ($1.099). Ước tính bên thứ ba 2026:
$339–$1.099/tháng (nguồn: werxapp, submittal.io, toolsvine — kiểm
chứng trang giá hãng 28/11/2026). **Một giá cho cả công ty, không
tính theo người** (unlimited users) — khác Fieldwire tính theo đầu
người. Kèm: hợp đồng tối thiểu 1 năm, phí setup $400–$1.500+, tự động
gia hạn có tăng giá sẵn tới 10%, không hoàn tiền; hỗ trợ Tier 1
$100/tháng hoặc Tier 2 $300/tháng; phí thanh toán thẻ 2,99%, ACH $15.
Nguồn: https://www.werxapp.com/compare/buildertrend/ ,
https://submittal.io/blog/buildertrend-pricing ,
https://toolsvine.com/blog/best-software-for-commercial-contractors-2026/
— giá cũ $339–$829/tháng ở Đợt 1 đã lỗi thời, lấy mức này thay thế.

### 5.2 Buildertrend — đào review thật (mức 20 trích dẫn)

**Mẫu:** ~20 trích dẫn nguyên văn trực tiếp (G2 ~12, Capterra ~8) +
2 bài tổng hợp thứ cấp (ressiosoftware, getonecrew — ghi rõ là thứ
cấp, trích lại review Capterra có tên người). G2: 232 review, 4.3/5.
Chưa đạt 100+ review thô — đủ xếp chủ đề (xem quy tắc ở đầu file).

**A. Người dùng ghét gì:**

1. **Giá cao + hợp đồng năm + gia hạn không báo trước, từ chối hoàn
   tiền — VỮNG (G2 + Capterra, nhiều review):** Sam L., Director, 0/5,
   07/11/2026: "We were charged $7,428.97 for another year of
   subscription without any prior warning or renewal notification...
   Buildertrend refused to refund the payment, insisting that we were
   committed to a two-year contract." Amber A., Owner, 0/5, 28/09/2026:
   "After being a long-term customer, I was strong armed in de signing
   an annual contract... I have to pay almost $1000 a month through the
   end of May because of the contract." Capterra, 28/09/2026, 1.0: "I
   felt pressured to sign because I was told our pricing was increasing
   and that signing would keep our current rate... They refused and are
   requiring us to stay under contract through May 2027." Shaun V.,
   5/5, G2: "I think Buildertrend is expensive. Although it is one of
   the best tools in the industry, I believe it may be overpriced."
   G2 tự đếm: expensive 4 lượt. Link:
   https://www.g2.com/products/buildertrend/reviews?filters%5Bnps_score%5D%5B%5D=1 ,
   https://www.capterra.ca/software/70092/buildertrend?page=2&countries[]=us
2. **Học khó / quá nhiều tính năng / giao diện cồng kềnh — VỮNG (G2 +
   Capterra):** Capterra, 10/10/2026, 4.0: "Steep Learning Curve &
   Clunky Interface: Navigating the platform can feel tedious and
   redundant, requiring multiple clicks and deep menus to complete basic
   tasks." Capterra, 08/04/2026, 5.0: "The main drawback of
   Buildertrend is that it can be overwhelming at first due to the sheer
   number of features and options." G2 tự đếm: complexity 3 lượt,
   learning curve 2 lượt. Link như trên +
   https://www.capterra.co.il/software/70092/buildertrend?company_size[]=B
3. **Cập nhật liên tục đổi giao diện/tính năng, mất chức năng cũ,
   không auto-save — VỮNG (G2 + Capterra):** Kari S., 1.5/5, G2: "The
   software update at the end of last year really messed everything up.
   There is no auto-save; then, when you press save five times and try
   to close a window, it still says there are unsaved changes. There
   are no shortcut keys for save, ok, cancel, NO CTRL F, so much time
   is wasted scrolling through the windows. Windows aren't movable or
   resizeable" + "The format of the proposals used to be very
   streamlined and easy to customize... Now there is no way to show the
   totals of sub groups or to even make sub groups at all, and the
   formatting of the line items is big, bulky, looks terrible and can't
   be customized!" G2: "Frequent updates that change features I have
   been using"; "The hardest part is they are always changing things".
   Capterra 10/10/2026: "lack of modern quality-of-life features like
   reliable auto-save functionality". G2 tự đếm: update issues 2 lượt.
4. **Thợ/thầu phụ không chịu dùng app — VỮNG (Capterra, qua tổng hợp
   thứ cấp Ressio — trích lại review Capterra có tên):** Ben T., PM
   sửa chữa: "not all subcontractors were fast to transition to the
   app"; Salina T., điều phối: "the adoption of the technology would be
   challenging for our labour force that was used to paper". Nguồn:
   https://www.ressiosoftware.com/blog/buildertrend-reviews-what-builders-say
   (thứ cấp — chưa đọc trực tiếp trang Capterra của 2 review này).
5. **Chậm / lag, không xuất PDF trực tiếp, tùy biến hạn chế — TRUNG
   BÌNH (G2, nhiều review ngắn):** Eduardo R., 2/5, 20/05/2026: "The
   slow loading speed and the lack of manageability are my main issues."
   G2: "No direct option to export the report in pdf. Sometimes it
   lags"; "Sometimes when you want to be more free to customize, you
   can't." G2 tự đếm: file organization 1 lượt ("photos uploaded
   incorrectly become hard to locate").
6. **Khó xuất dữ liệu khi rời đi (khóa dữ liệu) — MỎNG (1 review
   Capterra, nhưng chi tiết + khớp chủ đề hợp đồng ở A1):** 04/12/2025,
   2.0: "it's extremely difficult to export your information if you
   ever decide to leave... there is no simple or bulk way to download
   years' worth of files, photos, proposals, and customer information...
   I've been forced to continue paying for a platform I'm no longer
   actively using simply because I need access to my historical project
   data." Ghi là mỏng theo luật skill.
7. **Nhập liệu trùng lặp / Proposals và Estimates tách rời — MỎNG (1
   review G2):** "Proposals and Estimates are separate modules. You can
   import proposals to estimates, but not if you want to template any of
   your allowances or selections. Basically, no matter what you do,
   you're stuck doing a bunch of manual entry every time you set up a
   new job. Also lots of duplicate entry with allowances and
   selections." + "Having to set up a new account for repeat customers
   instead of combining for a second job." Ghi là mỏng.
8. **Lịch trình đơn giản, không đủ cho việc phức tạp — MỎNG (1 review
   Capterra, qua tổng hợp thứ cấp OneCrew):** Dillon B., PM, 07/04/2026:
   "scheduling function works but stays very simple, and it would not
   allow for the complexity needed on larger commercial projects."
   Nguồn:
   https://www.getonecrew.com/post/buildertrend-reviews (thứ cấp).
   Lưu ý cho mình: đội nhỏ thì lịch đơn giản là ưu điểm, nhưng phải có
   phụ thuộc/mốc khi việc lớn dần.
9. **Tích hợp hạn chế — MỎNG (1 review Capterra, qua OneCrew):**
   Michael D., COO, 08/03/2026: "Not being able to link a job page to
   an ERP or another CRM, in his words, is a huge opportunity lost."

**B. Người dùng xin thêm:** auto-save đáng tin + phím tắt (A3); xuất
dữ liệu hàng loạt 1 chạm (A6); tổng theo nhóm con + định dạng báo giá
tùy biến (A3); gộp tài khoản khách quen (A7); xuất PDF trực tiếp (A5);
tích hợp AI tốt hơn (Capterra 28/09/2026: "I wish it had better AI
integration").

**C. Chưa ai giải quyết (góc định vị):** xưởng nhỏ bị khóa vào hợp
đồng năm + giá báo kín + tăng giá khi gia hạn, dữ liệu khó lấy ra,
thợ giấy không chịu đăng nhập app. **Góc định vị cho Task Tracker
Pro:** "Cho xưởng nội thất nhỏ ghét hợp đồng năm, giá báo kín và dữ
liệu bị khóa — Task Tracker Pro mua một lần, dữ liệu SQLite nằm trên
máy mình, thợ dùng Web không cần tài khoản phức tạp." Bằng chứng: A1
(nhiều review, 2 nguồn) + A4 + A6 (mỏng).

**Kế hoạch sửa cho Task Tracker Pro (top 8):**

| # | Sửa gì | Cỡ | Bằng chứng |
|---|---|---|---|
| 1 | Không hợp đồng năm, không gia hạn tự động, giá công khai một lần | S — đã có (bán key một lần) | A1 |
| 2 | Auto-save + phím tắt + cửa sổ tùy biến được (không bẫy "unsaved changes") | S/M — V1.2 polish | A3 |
| 3 | Xuất dữ liệu đầy đủ 1 chạm + xuất PDF báo cáo trực tiếp | S/M — V1.2 | A6 (mỏng) + A5 |
| 4 | Báo giá 1 luồng (không tách Proposals/Estimates), hạng mục theo nhóm có tổng nhóm | M — V2 báo giá | A7 (mỏng) + A3 |
| 5 | Tạo việc/dự án từ mẫu, không nhập trùng (mẫu việc V2, mẫu dự án) | S/M — V2 | A7 (mỏng) |
| 6 | Thợ dùng Web đơn giản, không bắt đăng nhập phức tạp | S — đã có V1 Web | A4 |
| 7 | Lịch có phụ thuộc + mốc/baseline (V1.2 lịch chung, thêm phụ thuộc ở V2) | M — V1.2/V2 | A8 (mỏng) |
| 8 | Xuất Excel cho kế toán (không cần ERP) | S — V1.2 | A9 (mỏng) |

**Kết luận deep-dive Buildertrend:** recon qua Gemini lại bỏ sót
~10 tính năng (daily logs, estimates/proposals, budget/invoices,
selections chi tiết, sub portal, time clock, lead/CRM, warranties,
AI) — xác nhận lần 2 quy tắc "luôn kiểm chứng bằng tìm kiếm". Bài học
lớn nhất cho V2 báo giá: **gộp Proposals + Estimates thành 1 luồng,
hạng mục theo nhóm có tổng nhóm** (tránh lỗi nhập trùng của
Buildertrend); và **auto-save + xuất dữ liệu 1 chạm** là 2 tính năng
rẻ nhưng người dùng nhắc nhiều nhất.

### 5.3 Phát hiện phụ — Fieldwire (từ thử nghiệm replica-skill 07/12)

- **AI "Field Intelligence" (10/2026):** hỏi đáp trên dữ liệu dự án
  (ai làm việc gì, hệ thống nào đã duyệt), tạo việc bằng giọng nói,
  gợi ý làm rõ RFI, chuyển cập nhật nói thành báo cáo có cấu trúc,
  biến vấn đề trên form thành việc có người phụ trách. Cần cloud —
  chỉ theo dõi, không làm.
- **Giá Fieldwire kiểm chứng lại:** trả năm Basic $0 (5 người, 3 dự
  án, 100 tờ), Pro $39, Business $64, Business Plus $89 mỗi
  người/tháng — đúng như Đợt 1. Trả tháng: $54 / $79 / $104 (theo help
  center hãng). Lưu ý: bảng so sánh G2 ghi Business tháng là $74 —
  sai so với help center ($79), lấy help center làm chuẩn. Nguồn:
  https://help.fieldwire.com/hc/en-us/articles/202634054-Fieldwire-Pricing-and-Overages ,
  https://www.workyard.com/compare/fieldwire-review

## Đợt 6 — 07/12/2026 (đánh giá nguồn Chủ tịch gửi: hội thoại Gemini "Xây Dựng Task Tracker Pro" → Nội Thất Pro OS v2.0)

> **Nguồn:** link chia sẻ Gemini do Chủ tịch gửi tối 07/12:
> https://share.gemini.google/MrcyPBSOMyGh (kèm
> https://share.gemini.google/bIOJOeSa9dvU). Hội thoại 4 lượt, tạo
> 26/11/2026, xuất bản 07/12/2026. Trợ lý đã tóm tắt toàn bộ vào
> `NGHIEN-CUU-Gemini-NoiThatProOS.md` — đợt này đánh giá từ file tóm
> tắt đó, không mở lại link.
>
> **Phạm vi đánh giá:** từng ý tưởng của Gemini theo tiêu chí công ty
> (desktop offline-first, máy yếu, tiếng Việt, miễn phí mặc định, giấy
> phép sạch), đối chiếu V1.3 kho / V2 báo giá / V2.1 hiện có (Đợt 4).
> Kiến trúc web 1 file + Tailwind CDN + localStorage **không đạt**
> offline-first → chỉ lấy ý tưởng, **KHÔNG copy mã nguồn Gemini vào
> app** (giấy phép không rõ, mã demo web, chưa qua kiểm thử).

### 6.1 Zalo — kiểm chứng trước (kết quả ngược với lo ngại ban đầu)

**Tự động tạo nhóm theo công trình: LÀM ĐƯỢC bằng API chính thức —
nhưng TRẢ PHÍ, không miễn phí.** Zalo OA OpenAPI có sẵn tính năng
Quản lý nhóm (GMF): endpoint `v3.0/oa/group/create`,
`v3.0/oa/group/invite`, `v3.0/oa/group/message`, `v3.0/oa/group/quota`
— OA tạo + quản lý nhóm, OA làm admin mặc định (nguồn chính thức:
docs.zaloplatforms.com, oa.zalo.me). Điều kiện: OA phải dùng **Gói
Dịch vụ OA trả phí**; mua thêm nhóm cần liên kết tài khoản ZBS; người
thao tác phải là admin OA + admin/biên tập viên ZBS; nhóm bị giới hạn
hạn mức (quota); thành viên được **mời** (phải chấp nhận, không ép
thêm lặng lẽ). Lưu ý phân biệt: Zalo **Bot API** (sản phẩm khác) thì
KHÔNG hỗ trợ nhóm ("coming soon") — đường đúng là OA GMF, không phải
bot.

**ZNS (nay là ZBS Template Message, từ 01/01/2026): gửi được cho
khách chưa quan tâm OA — nhưng TRẢ PHÍ + duyệt mẫu + chỉ gửi người đã
giao dịch.** Tin theo mẫu Zalo duyệt trước, gửi dưới tên OA tới số
điện thoại đã giao dịch với doanh nghiệp (trừ mã OTP cho tài khoản
mới). Giá: mẫu tùy chỉnh 300đ/tin, xác thực/voucher 400đ/tin (bảng
giá ZBS 11/2026); cần OA đã xác thực + **gói Tăng trưởng trở lên
(1.400.000đ/6 tháng hoặc 2.500.000đ/năm, đã gồm VAT)** + tài khoản
ZBS giữ số dư. Nội dung cấm link/số điện thoại trong thân tin (dùng
nút CTA), phải đúng chính tả tiếng Việt có dấu. Nhắc việc cho **thợ**
qua ZNS là dùng sai mục đích (ZNS là tin giao dịch/chăm sóc khách,
không phải nhắc nội bộ) — nhắc nội bộ đi qua nhóm GMF hoặc nhắc
trong app.

**Webhook: cần máy chủ.** OA OpenAPI đẩy sự kiện về webhook URL của
doanh nghiệp — app desktop offline-first không có máy chủ để nhận.
Cầu nối phải chạy trên server (n8n tự cài hoặc Make cloud). Trung
gian đã kiểm chứng: **Make gói miễn phí 1.000 credits/tháng, 2
scenario, chạy tối thiểu mỗi 15 phút; n8n Community tự cài miễn phí
bản quyền (fair-code), cần máy chủ riêng; Zapier miễn phí 100
task/tháng, Zap 2 bước.** Cả 3 đều **không có sẵn connector Zalo** —
phải gọi API Zalo qua HTTP Request tự viết. **Pancake / Nhanh.vn:
chưa kiểm chứng** giá/gói miễn phí — không kết luận.

**Kết luận Zalo:** ý tưởng đúng hướng nhưng **vi phạm "miễn phí mặc
định"** nếu làm đủ (OA trả phí + tin trả phí + máy chủ webhook).
Chia 2 tầng (xem 6.4): tầng miễn phí trong app + tầng trả phí tùy
chọn ở V2.1+.

### 6.2 BOM / hao hụt 8%–12% — kiểm chứng: ĐÚNG cho tủ chuẩn, SAI nếu dùng 1 số cho mọi thứ

- **8%–12% đúng cho tủ áo/tủ sách/tủ giày** (thân tủ chuẩn, ít cắt
  cong) — nguồn: bảng hao hụt xưởng CNC hiện đại 2026
  (mhomevietnam.vn). Nhưng **tủ bếp 12%–18%** (nhiều ngăn, cắt lỗ
  bồn rửa), **cửa ép màng PVC/PET 15%–22%**, **CNC 3D 25%–40%**,
  **sơn PU/UV tấm lớn chỉ 3%–5%**. Xưởng cắt tay hao hụt 18%–22%;
  nesting tối ưu bằng phần mềm (Bazis/Cabinet Vision) + CNC Homag
  kéo xuống **dưới 7%** (AZ Decor).
- Công thức đúng: **Định mức = lượng dùng tinh × (1 + % hao hụt)**,
  % riêng từng vật tư, không dùng chung 1 số (Cloudify: 1m tủ bếp
  dưới dùng 3,6 m² MDF, hao hụt 10% → định mức 3,96 m²).
- Công thức Gemini "1m² ≈ 1,35 tấm MDF 17mm + 12m chỉ PVC + 4 cặp
  bản lề": số tấm **khớp** ví dụ Cloudify (3,96 m² ≈ 1,33 tấm
  1220×2440) **nếu đơn vị là 1 mét dài tủ bếp dưới — nhưng Gemini
  ghi "1m²" không rõ đơn vị**, và 4 cặp bản lề (8 chiếc) có vẻ cao
  (thường 2 cánh × 2 bản lề = 2 cặp). **Kết luận: hướng đúng, số
  chưa kiểm chứng nguyên văn** — BOM phải xây từ định mức thật của
  xưởng (lượng tinh + % hao hụt riêng từng dòng, sửa được), không
  lấy công thức Gemini làm chuẩn mặc định. Tấm MDF chuẩn 1220×2440
  (2,98 m²) và 1220×2745 (3,35 m²); tấm 4×9 giảm hao hụt 2–3% cho
  tủ cao trần.

### 6.3 Đối thủ Gemini nêu — kiểm chứng: KHÔNG trùng nghiên cứu hiện có, nhưng cũng KHÔNG phải đối thủ trực tiếp

Grep toàn file: **FastWork, Base.vn, MISA AMIS, KiotViet, 1Office,
Zalo, BOM, hao hụt — 0 lần xuất hiện.** 5 tên này mới hoàn toàn với
nghiên cứu liên tục (không trùng lặp). Đã kiểm chứng phạm vi từng
hãng:

| Hãng | Thực chất (đã kiểm chứng) | Có làm Xưởng–Kho–Công trình không? |
|---|---|---|
| FastWork | SaaS VN quản trị công việc/quy trình/dự án (WORK+), CRM/HRM/Office; giao việc, nhắc việc, KPI; cloud, bán qua demo | Không — quản lý công việc văn phòng chung |
| Base.vn | SaaS VN mô-đun (Wework Kanban, Request duyệt, HRM+, Finance, CRM, Message); Starter 450k/tháng (30 tài khoản), Growth 900k (60 tài khoản), cam kết dài hạn | Không — quy trình văn phòng chung |
| MISA AMIS | Nền tảng quản trị hợp nhất (kế toán, CRM, nhân sự, Công việc có AI Agent, Gantt/Kanban, ký số); AMIS HRM 10,8–16,2tr/năm | Không — quản trị doanh nghiệp chung |
| KiotViet | POS bán lẻ (200–370k/cửa hàng/tháng): bán hàng + kho + thu chi cho cửa hàng | Không — bán lẻ, không có quản lý thi công |
| 1Office | Nền tảng quản trị tổng thể "Make in Vietnam" (1Work, 1HRM, 1CRM); HRM từ 5tr/tháng (<50 nhân sự) | Không — quản trị văn phòng chung |

**Nhận định "đứt gãy Xưởng–Kho–Công trình–Khách hàng" của Gemini:
đánh giá đúng hướng nhưng chưa kiểm chứng được là Gemini đã "xem"
thật** (mẫu quen thuộc: Gemini không duyệt web). Kiểm chứng độc lập
cho thấy cả 5 đều là SaaS quản trị chung, **không hãng nào làm chuỗi
nội thất Xưởng→Kho→Công trình→Khách hàng, không hãng nào có BOM/hao
hụt hay nghiệm thu công trình** — nên khoảng trống định vị là thật,
nhưng 5 hãng này là **đối thủ gián tiếp** (xưởng có thể dùng để quản
lý văn phòng), không phải đối thủ trực tiếp của Task Tracker Pro.
Đối thủ trực tiếp vẫn là nhóm thi công quốc tế (Procore /
Buildertrend / Fieldwire / CompanyCam). Ghi 5 hãng VN vào đây làm
nhóm "SaaS chung VN" để khỏi nghiên cứu lại.

### 6.4 Đánh giá từng ý tưởng → đưa vào đợt nào (hoặc loại)

| # | Ý tưởng Gemini | Đánh giá + đợt |
|---|---|---|
| 1 | Dashboard 5 KPI + biểu đồ + Ma trận Eisenhower 80/20 + Lịch thông minh (kỳ lặp tự tạo) | **V1.2** — trùng phạm vi dashboard V1.2 (Đợt 4: 4 KPI + 6 biểu đồ); thêm **ma trận Eisenhower làm 1 chế độ xem phụ** (rẻ, 1 màn). Lịch lặp tự tạo → **V2** (cần engine lặp). |
| 2 | Kanban 5 cột kéo thả | **V1 đã có Kanban**; kéo thả mượt → **V1.2** polish. Không tính là tính năng mới. |
| 3 | Pipeline bán hàng (Tư vấn → Khảo sát → Báo giá → Ký hợp đồng → Bàn giao) | **V2 pha 1** — thêm chế độ xem pipeline cho module báo giá (ánh xạ đúng trạng thái Nháp → Đã gửi → Duyệt/Từ chối/Hết hạn + hợp đồng ở Đợt 4). |
| 4 | Kho ván & phụ kiện (MDF An Cường, Acrylic, Veneer Óc Chó, bản lề, ray, đá Vicostone) | **V1.3 pha 1** — không phải tính năng mới, mà là **dữ liệu mẫu danh mục kho** cho xưởng nội thất (kèm mức cảnh báo). |
| 5 | Thi công 5 bước (Đo đạc → Sản xuất → Vận chuyển → Lắp đặt → Nghiệm thu) | **V2** — làm **mẫu dự án/mẫu việc** cho nội thất (mẫu việc đã chốt V2); 5 bước này là nội dung mẫu cụ thể, không cần code riêng. |
| 6 | Điều phối đội thợ + cảnh báo trùng lịch (Tổ mộc/đá/điện nước) | **V1.2** — lịch làm việc chung đã có ở V1.2 (Đợt 1); thêm kiểm tra trùng lịch khi giao việc (rẻ, chặn lỗi ngay lúc giao). |
| 7 | Nhóm Zalo theo công trình + nhắc tự động + báo cáo tiến độ 1 chạm | **Chia 2 tầng.** Tầng miễn phí **V1.2**: app soạn sẵn tin (tiến độ % + ảnh nghiệm thu) → người dùng bấm 1 chạm **copy/chia sẻ vào nhóm Zalo tự tạo tay** (không API, không phí, không rủi ro điều khoản). Tầng trả phí **V2.1+ (tùy chọn)**: GMF tự tạo nhóm + ZNS nhắc khách — chỉ khi xưởng trả gói OA Tăng trưởng (~2,5tr/năm) + tin 300đ + máy chủ webhook; cần duyệt mẫu ZNS trước. **Loại** nhắc thợ qua ZNS (sai mục đích). |
| 8 | BOM: tự tính vật tư từ báo giá đã chốt + hao hụt riêng từng dòng | **V2 pha 1** — bảng định mức theo hạng mục báo giá (mã vật tư, lượng tinh, % hao hụt riêng, đơn giá) → nối kho (nhu cầu mua) + gợi ý PO ở V2.1. **Không lấy công thức Gemini làm mặc định** (xem 6.2); % hao hụt mặc định lấy từ bảng đã kiểm chứng (tủ chuẩn 8–12%, bếp 12–18%...) và cho sửa. |
| 9 | Nghiệm thu & bảo hành điện tử QR/link (bảo hành 12–24 tháng, nhắc bảo trì qua Zalo) | **V2**: nghiệm thu trong app (ảnh + checklist + xác nhận khách, lưu biên bản điện tử) — có giá trị làm bằng chứng theo Luật Giao dịch điện tử 2023 (Điều 8, 11). **V2.1**: theo dõi bảo hành + nhắc bảo trì (nhắc trong app miễn phí; qua Zalo theo tầng trả phí ở #7). **Chữ ký số** (giá trị ngang chữ ký tay, Điều 23.2) để **V2.1+ sau nghiên cứu pháp lý riêng** — đã có trong danh sách theo dõi; chữ ký gõ tên/ảnh dán không đủ giá trị pháp lý, không làm. |
| 10 | Pipeline 1 chạm: báo giá duyệt → thi công + phiếu xuất kho | **V2 pha 1** — đã có ở Đợt 4 ("Tạo dự án từ báo giá đã duyệt"); bổ sung **tự sinh phiếu xuất kho** từ hạng mục báo giá khi tạo dự án. |
| 11 | Gantt so sánh % thực tế/kế hoạch | **V2** — V1.2 đã có tiến độ % theo dự án (Đợt 4, biểu đồ 4); so sánh thực tế/kế hoạch cần baseline lịch → để V2 cùng lịch phụ thuộc. |
| 12 | Kiến trúc web 1 file + Tailwind CDN + localStorage | **LOẠI** — không đạt offline-first (CDN cần mạng; localStorage thay SQLite; không phải WPF). Chỉ lấy ý tưởng, không copy mã. |

**Tóm tắt Đợt 6:** 12 ý tưởng → 9 đưa vào (V1.2: 4 ý — Eisenhower, Kanban polish, trùng lịch, Zalo tầng miễn phí + báo cáo 1 chạm; V2: 5 ý — pipeline báo giá, mẫu 5 bước, BOM, nghiệm thu, báo giá→dự án+xuất kho; V2.1+: Zalo tầng trả phí, bảo hành, chữ ký số sau nghiên cứu pháp lý); 1 ý là dữ liệu mẫu kho V1.3; 1 ý loại kiến trúc. Không phát hiện nào đổi phạm vi V1.2/V1.3/V2 đã chốt ở Đợt 4 — chỉ làm đầy chi tiết từng đợt.

## Đợt 7 — 08/12/2026 (đánh giá repo skill GitHub để viết phần mềm, việc bản đồ id 59)

> **Nguồn:** Giám đốc giao sáng 08/12 theo lệnh Chủ tịch: tìm repo
> skill dạng SKILL.md phục vụ viết phần mềm desktop, ưu tiên
> WPF/.NET/SQLite, kiểm thử, đóng gói Windows (Inno Setup, CI GitHub
> Actions), quy trình code → test → đóng gói. Chi tiết từng repo trong
> file riêng: `DANH-GIA-skill-repo-github.md` (26168 byte). Chỉ đọc
> công khai, không clone/chạy/cài; cùng phương pháp với đánh giá
> replica-skill 07/12.

**Kết quả chính (13 repo đã đọc trực tiếp trang GitHub):**

- **Thử trước (số 1): addyosmani/agent-skills** — MIT, 123.366 sao, 26
  skill theo vòng đời Define → Plan → Build → Verify → Review → Ship.
  2 skill thử đầu: `test-driven-development` + `ci-cd-and-automation`
  (cổng kiểm tra + GH Actions + đưa lỗi CI trả lại cho agent). Không
  gắn ngôn ngữ nên không kẹt .NET 10; hỗ trợ Gemini CLI chính thức.
  Điểm trừ: ví dụ trong skill CI lấy từ Node — phải dịch lệnh sang
  `dotnet test` / `dotnet build`.
- **Thử số 2: dotnet/skills (Microsoft, chính thức)** — MIT, 6.500
  sao. Plugin `dotnet-test` (QA) + `dotnet-msbuild` (chẩn đoán lỗi
  build). Không có plugin WPF. Không dùng `sqlite-adonet` (viết cho
  người sửa mã nguồn EF Core) và `optimizing-ef-core-queries` (app
  mình dùng ADO.NET thô, không EF Core).
- **Thử số 3: managedcode/dotnet-skills** — MIT, 530 sao, 204 skill.
  Repo duy nhất có skill WPF riêng + bundle test (xUnit/NUnit/MSTest).
  Phải đọc trực tiếp SKILL.md `wpf` trước khi tin.
- **Thử số 4: novotnyllc/dotnet-artisan** — MIT, 239 sao. Bao trọn
  vòng trong 1 repo (`dotnet-ui` có WPF + `dotnet-testing` +
  `dotnet-devops` có GH Actions). Cộng đồng nhỏ nhất; đối chiếu với
  (3) rồi chọn 1 bộ .NET duy nhất, tránh dùng 2 catalog song song.
- **Lấy lẻ file:** `desktop-mvvm` (codewithmukesh, MIT, 864 sao —
  skill MVVM/WPF sát nhất, nhưng cả kit kẹt .NET 10 nên chỉ lấy 1
  file); `dotnet-slopwatch` + `crap-analysis` + `snapshot-testing`
  (Aaronontheweb, MIT, 1.287 sao — slopwatch rất cần vì code đội do
  Gemini viết); `playwright-dotnet` (github/awesome-copilot, MIT,
  41.920 sao — chỉ test Web thợ cổng 8080, không test WPF);
  `dotnet-test` SQLite (AI-Unified-Process, Apache-2.0);
  `xunit-skill` + `flaky-test-fixes-skill` (lambdatest, MIT — repo là
  phễu bán cloud TestMu AI, chỉ lấy 2 file text).
- **Thử sau:** obra/superpowers (MIT, 100k+ sao) — TDD bắt buộc +
  `systematic-debugging` mạnh, nhưng cứng nhắc (xóa code viết trước
  test) và mất nửa tính năng khi chuyển sang Gemini; chỉ thử khi vòng
  TDD ở (1) chạy được. anthropics/skills (205.606 sao, Apache 2.0 cho
  nhiều skill nhưng không có LICENSE ở gốc) — chỉ lấy `webapp-testing`
  làm tham khảo QA Web thợ.
- **Tạm chưa:** christian289/dotnet-with-claudecode (MIT, 43 sao —
  skill format XAML/C# hay nhưng kẹt .NET SDK 10.0.300+ + 3 plugin +
  Serena MCP).
- **Không dùng:** ComposioHQ/awesome-claude-skills (81.028 sao nhưng
  GitHub không hiện giấy phép + README xin API key dịch vụ trả phí +
  ngừng commit từ 24/07/2026); wshaddix/dotnet-skills (không giấy
  phép); pst-build-ci (skill cho 1 app Python cụ thể); Aspire /
  Akka.NET / Testcontainers / Blazor trong các repo trên (không khớp
  desktop offline-first).

**2 khoảng trống lớn (phát hiện quan trọng nhất của đợt này):**

1. **Đóng gói Windows: không có skill Inno Setup nào.** Đề xuất tự
   viết skill `windows-packaging` từ bài học trong `AGENTS.md` (CRLF,
   bẫy xcopy, thư mục TEMP, Desktop OneDrive...) + workflow CI hiện
   có — nối tiếp 3 skill tự viết đã có.
2. **Kiểm thử UI desktop WPF: chưa kiểm chứng được.** 1 ứng viên
   (FlaUI/WinAppDriver) không qua được kiểm tra an toàn của hệ thống
   nên đã loại khỏi nguồn — cần vòng kiểm chứng riêng. Playwright chỉ
   test được Web thợ.

**Cảnh báo chung (áp cho mọi lần thử):** hầu hết repo skill .NET viết
cho .NET 10/11, app mình .NET 8 — phần gắn phiên bản không áp mù được;
mọi prompt thử phải ghi rõ ".NET 8, WPF, SQLite ADO.NET, offline-
first". Skill là file text nên dùng làm prompt không nhúng code vào
app — rủi ro giấy phép thấp hơn thư viện code; chỉ khi copy script/
tool của skill vào app mới phải kiểm tra giấy phép phần đó. Cách thử:
mỗi lần 1 repo/1–2 skill qua Gemini (dán SKILL.md vào prompt), đo rồi
mới thử tiếp — như cách thử replica-skill.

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
- Buildertrend: giá đã chuyển sang báo giá theo doanh thu (2026) — theo
  dõi có công bố lại giá không; AI Bill Capture / AI Plans có xuống
  gói thấp không.
- Zalo GMF: số nhóm gồm trong từng gói OA + giá mua thêm nhóm (chưa
  tra bảng giá chi tiết oa.zalo.me); Pancake / Nhanh.vn: gói miễn phí
  và kết nối Zalo chưa kiểm chứng.
- BOM: định mức mặc định cần đối chiếu với định mức thật của 1 xưởng
  nội thất (khi có) trước khi đưa vào V2.
- ClickUp Artifacts (4.11, 04/12): thuộc gói nào, có xuống gói miễn
  phí không — để biết xu hướng "AI tạo dashboard" có rẻ dần không.
- Procore: các mục ghi "Available December 15" có chạy thật ngày
  15/12 không (Production Tracking Tool, đóng/mở kỳ chấm công).
- Màu riêng cho dự án của Todoist + mã màu ưu tiên của Fieldwire:
  kiểm chứng từ trang hãng khi cần đưa vào đặc tả V1.1.

---

*Cập nhật cuối: 08/12/2026 (Đợt 7 — đánh giá repo skill GitHub để viết phần mềm: thử trước addyosmani TDD+CI, rồi dotnet/skills Microsoft; khoảng trống: không có skill Inno Setup và chưa kiểm chứng được skill test UI desktop WPF. Đợt sau ghi tiếp xuống dưới, không xóa đợt cũ.*
