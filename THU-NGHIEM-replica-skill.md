# Thử nghiệm replica-skill — replica-recon + replica-entrepreneur trên Fieldwire

> **Ngày:** 07/12/2026. **Người giao:** Chủ tịch (qua Giám đốc, 07/12
> 03:58). **Đối thủ chọn:** Fieldwire (quản lý việc hiện trường thi
> công, mobile + web) — đối thủ sát Task Tracker Pro nhất, đội đã nghiên
> cứu ở Đợt 1 nên so sánh được với cách làm hiện tại.
>
> **Phương pháp:** đọc 2 file SKILL.md gốc rồi áp dụng qua Gemini
> (`gemini.py generate --team research`, model `gemini-3.5-flash-lite`,
> lệnh tiếng Anh, nội dung tiếng Việt, format text có nhãn — không
> JSON), sau đó kiểm chứng bằng tìm kiếm. Tool `reviews.py` của skill
> **không chạy** (chạy code repo lạ cần duyệt riêng) — xếp hạng review
> làm tay theo đúng logic skill (chủ đề <3 review hoặc 1 nguồn = mỏng).
>
> **Tuân thủ luật chơi:** chỉ nguồn công khai (trang hãng, help center,
> G2, Capterra, Play Store, bài tổng hợp công khai), không cào sau đăng
> nhập/paywall/captcha, không copy code/asset/nội dung của app gốc —
> chỉ học tính năng/luồng kiểu clean-room, viết lại bằng lời của mình.
> Không sửa code, không ship.
>
> **Nguồn phương pháp:**
> - https://raw.githubusercontent.com/Jakeschincariol/replica-skill/main/replica-recon/SKILL.md
> - https://raw.githubusercontent.com/Jakeschincariol/replica-skill/main/replica-entrepreneur/SKILL.md
> - Bản đánh giá repo: `~/workspace/nghien-cuu-repo/replica-skill-danh-gia.md`
>   (kết luận: dùng được có điều kiện, chỉ lấy phương pháp nghiên cứu
>   đối thủ, không clone app đem bán).

## 1. Kết quả replica-recon — Fieldwire

### 1.1 Bảng nguồn (theo skill Bước 2)

| Nguồn | Cho gì |
|---|---|
| fieldwire.com (trang tính năng + pricing) | Danh sách tính năng đầy đủ nhất, gói nào khóa tính năng nào |
| help.fieldwire.com | Tài liệu + giá theo năm/tháng, giới hạn gói |
| G2 (592 review, 4.5/5) | Review thật + số lượt nhắc từng chủ đề (AI tổng hợp từ review) |
| Capterra (22 review UK / 60 AU) | Review thật, có mục Pros/Cons từng người |
| Google Play (listing) | Danh sách tính năng mobile + ngày cập nhật (02/11/2026) |
| Workyard (tổng hợp 476 review) | Nguồn thứ cấp: đã mã hóa 124 App Store + 230 Play + 12 Capterra + 10 G2 công khai + 100 Reddit |

### 1.2 Màn hình + luồng (Gemini làm khung, đã kiểm chứng bổ sung)

**Gemini nêu đúng vòng lõi (4 màn):** S01 Danh sách dự án → S02 Xem
bản vẽ + ghim việc → S03 Chi tiết việc (hạn, người, checklist, ảnh,
bình luận) → S04 Punch list / checklist. **Luồng:** F01 ghim task mới
lên bản vẽ (S01 → S02 → nhập nhanh → lưu); F02 chụp ảnh cập nhật tiến
độ (S02 → S03 → camera → ghi chú → gửi). Đếm bước happy path: F01
khoảng 5 thao tác — con số để Task Tracker Pro so khi làm tính năng
ghim bản vẽ V2 (mục tiêu: không nhiều bước hơn).

**Gemini bỏ sót — đã kiểm chứng có qua trang tính năng hãng + Play
Store:** Forms (báo cáo ngày, timesheet, mẫu tùy biến), RFIs,
Submittals, Change orders, Budget, Document management,
Specifications, Schedule (lịch + hạn), Inspections (nghiệm thu 2
bước), Reports (báo cáo PDF theo lịch), Integrations + REST API,
BIM viewer, Selective sync (đồng bộ chọn lọc), AI "Field
Intelligence" (hỏi đáp trên dữ liệu dự án, tạo việc bằng giọng nói —
tháng 10/2026, chỉ theo dõi). Đây là lỗ hổng chính của recon qua
Gemini (xem mục 3a).

### 1.3 Mô hình dữ liệu suy ra (Gemini — cần hạ 1 bậc tin cậy)

Gemini nêu 5 thực thể (Project, Plan, Task, Photo, Checklist) với độ
tin cậy "Cao" — **ghi rõ: mức này bị thổi phồng**, vì Gemini không
duyệt web nên "bằng chứng" của nó chỉ là suy luận chung, không phải
quan sát màn hình thật. Theo luật skill (mỗi thực thể cần bằng chứng +
độ tin cậy), 5 thực thể trên chỉ nên tính **Trung bình** cho tới khi
đối chiếu help center. Bổ sung (suy ra từ danh sách tính năng hãng,
tin cậy Thấp, ghi là đoán): Form, RFI, Submittal, ChangeOrder, Report.

### 1.4 Ma trận tính năng — đã kiểm chứng (đầy đủ hơn bản Gemini)

| Tính năng | Nhóm | Ưu tiên cho Task Tracker Pro | Ghi chú |
|---|---|---|---|
| Quản lý việc (giao, hạn, người, ưu tiên, nghề) | Việc | Must — đã có V1 | Lõi sản phẩm |
| Checklist / punch list | Việc | Must — đã có V1 | |
| Ảnh hiện trường + chú thích | Việc | Must — đã có V1 | |
| Xem bản vẽ HD + markup, offline | Bản vẽ | Should — V2 | V2 của mình: chỉ 2D đơn giản, không 3D |
| Ghim việc lên bản vẽ (tọa độ) | Bản vẽ | Should — V2 | Đợt 1 đã đề xuất; xem bài học ở mục 2 (phiên bản + ghim nhiều) |
| So sánh phiên bản bản vẽ (sheet compare) | Bản vẽ | Should — V2 | Kèm bài học: tải lại bản 100 trang phải nhanh |
| Lịch làm việc (scheduling) | Việc | Should — V1.2 | Đợt 1 đã đề xuất lịch chung V1.2 |
| Forms (báo cáo ngày, timesheet, mẫu tùy biến) | Báo cáo | Could — V2 | Mẫu tùy biến chỉ ở gói Business $64 |
| Báo cáo PDF theo lịch + xuất | Báo cáo | Must — đã có V1 (xuất/in) | Thêm mẫu tùy biến ở V1.2 (dashboard) |
| RFIs | Quản lý dự án | Could — V2.1 | Chỉ ở gói Business Plus $89 |
| Submittals | Quản lý dự án | Could — V2.1 | Như trên |
| Change orders | Quản lý dự án | Should — V2 pha 2 | Chính là "ghi chú thay đổi" đã chốt V2 (Đợt 4) |
| Budget | Quản lý dự án | Could — V2.1 | Cần báo giá trước (Đợt 4) |
| Document management + Specifications | Tài liệu | Could — V2 | |
| Tích hợp + REST API (Box, Dropbox...) | Tích hợp | Could — V2.1 | API chỉ qua hợp đồng enterprise |
| Đồng bộ chọn lọc (selective sync) | Hệ thống | Must — nguyên tắc | Offline-first: chỉ đồng bộ cái cần |
| BIM viewer 3D | Bản vẽ | Skip — không làm | Nặng, máy yếu không chạy |
| Sửa trực tuyến nhiều người thời gian thực | Hệ thống | Skip — không làm | Trái offline-first |
| AI Field Intelligence | AI | Chỉ theo dõi | Cần cloud; không chạy offline |

**Kích thước (skill Bước 9):** L cho phạm vi ghim bản vẽ 2D + V2
(Gemini đánh L — đồng ý); toàn bộ Fieldwire là XL (không làm).
**3 phần khó nhất (Gemini — đồng ý sau kiểm chứng):** hiển thị +
tương tác bản vẽ 2D mượt trên WPF máy yếu; ánh xạ tọa độ ghim khi
zoom/đổi kích thước; lưu ảnh + bản vẽ cục bộ không phình database.

### 1.5 Giá — kiểm chứng lại (lượt rà này bắt được điểm hay)

Giá trong file nghiên cứu cũ vẫn đúng (trả theo năm): Basic miễn phí
(tối đa 5 người, 3 dự án, 100 tờ bản vẽ); Pro $39, Business $64,
Business Plus $89 mỗi người/tháng. Trả theo tháng: $54 / $79 / $104
(theo help center hãng). Lưu ý: bảng so sánh G2 ghi Business tháng là
$74 — **sai so với help center ($79)**, lấy help center làm chuẩn.
Gói khóa tính năng: Reports + sheet compare ở Pro; Forms tùy biến +
BIM ở Business; RFI/submittal/change order/budget ở Business Plus.

## 2. Kết quả replica-entrepreneur — đào review thật Fieldwire

### 2.1 Mẫu (thành thật về cỡ mẫu)

- **Trích dẫn nguyên văn thu thập trực tiếp: ~20** (G2 ~10, Capterra
  ~10), kèm link từng trích dẫn ở dưới.
- **Nguồn thứ cấp:** Workyard đã mã hóa 476 review (124 App Store +
  230 Google Play + 12 Capterra + 10 G2 công khai + 100 Reddit) —
  dùng để chéo kiểm chứng chủ đề, ghi rõ là thứ cấp.
- **Chưa đạt mốc 100+ review thô của skill.** G2 chỉ hiện 10 review
  công khai (phần còn lại cần đăng nhập); Capterra hiện 22–60;
  Play/App Store chưa đào trực tiếp. Muốn đủ 100+ phải đọc từng trang
  phân trang + RSS App Store — tốn ~1 ngày (xem mục 3c).

### 2.2 Ba danh sách (theo skill Bước 3 — chủ đề <3 review hoặc 1 nguồn = MỎNG)

**A. Người dùng ghét gì (vững: ≥3 review, ≥2 nguồn):**

1. **Giá theo người + khóa tính năng sau gói trả phí** — G2:
   "Monthly Price, it is rather steep to pay every month";
   Reddit (qua Workyard, r/ConstructionManagers, 03/2026): "They
   charge on a per user basis, every viewer (subs, outside architects,
   owner) require a paid user." Capterra: "certain useful features are
   only available in higher-tier plans". Workyard đếm 23 lượt nhắc.
   Nguồn: G2 + Capterra + Reddit. Link:
   https://www.g2.com/products/fieldwire-by-hilti/reviews?filters%5Bnps_score%5D%5B%5D=3 ,
   https://www.capterra.co.uk/software/142801/fieldwire?overall_rating_ge=4 ,
   https://www.workyard.com/compare/fieldwire-review
2. **Đồng bộ chậm / ảnh tải chậm / crash / báo sai** — G2: "Sometimes
   the photos do not load very quickly or the app disappears and i have
   to take the photos over again"; "The app often crashes and gives an
   incorrect message that the version is outdated and needs to sync with
   the cloud." Capterra: "syncing can occasionally be slow, particularly
   when working with large drawing files or in areas with weaker
   internet connectivity"; "Random bugs and slow loading affect
   workflow". Nguồn: G2 + Capterra. G2 tự đếm: slow performance 14
   lượt, update issues 12 lượt.
3. **Tùy biến + báo cáo hạn chế** — G2: "Lack of customizable
   reporting - this is something I would like to see changed. There are
   no current methods of working with the database to build custom
   reports."; "Being unable to use the templates to generate reports".
   G2 tự đếm: limited customization 18 lượt, limited functionality 16
   lượt. Capterra: "some advanced features can feel limited... level of
   customization or depth that larger projects may require". Nguồn:
   G2 + Capterra.
4. **Trình xem bản vẽ + quản lý phiên bản yếu** — G2 (Zachary M., VDC
   Project Manager, 3/5, 05/07/2026): "I do not like the sheet viewer
   for our in-house drawings and larger scaled projects. The viewer
   seems to be of lower quality compared to other ones like ACC Forma.
   It's better at times to just mark up a drawing on Bluebeam and
   re-upload it so that markups look nicer."; "The sheet versioning and
   control causes confusion and odd organization". Capterra: "It lags
   sometimes during revision on the drawings... we have drawings of 100
   pages, and we have to make change to page 59/100 and reupload it.
   While doing so, it takes a lot of time to reupload and make a
   revision." Nguồn: G2 + Capterra.
5. **Học khó / tạo dự án rườm rà** — G2: "It was a steep learning
   curve to using the app". Capterra: "Creating a new project,
   especially naming all the shots one by one, is atrocious sometimes."
   + "the layout of the screen can take some getting used to" +
   "the mobile app could offer more functionality similar to the desktop
   version". Nguồn: G2 + Capterra.
6. **Email thông báo tràn — MỎNG (1 review G2):** "I dont like the
   amount of emails i receive when tasks are being updated... when we do
   mass updates of a job i ususally end up with over 150 emails in my
   inbox of just fieldwire." Ghi là mỏng theo luật skill, không trình
   thành xu hướng — nhưng là lỗi rẻ, đáng sửa.
7. **Không SSO / tích hợp hạn chế — trung bình:** Capterra: "lack of
   single-sign-on", "less integrated to other softwares"; G2: missing
   features 13 lượt. Nguồn: Capterra + G2 (số lượt G2 là AI tổng hợp,
   không phải trích dẫn trực tiếp).

**B. Người dùng xin thêm (what is missing):** báo cáo tùy biến (mục
A3); tích hợp tốt hơn (A7); **ghim nhiều pin + checklist cùng lúc —
MỎNG (1 review Capterra):** "Can't multi drop pins and checklists onto
a plan."; công cụ truy cập nhanh tùy biến / Apple Pencil chống chạm
nhầm (Capterra); mobile đủ chức năng như desktop (A5).

**C. Chưa ai giải quyết (what is unsolved — góc định vị):** đội nhỏ
trả tiền theo đầu người cho cả người chỉ xem (chủ nhà, kiến trúc sư,
thầu phụ) + tính năng hay bị khóa sau gói cao. **Góc định vị cho Task
Tracker Pro:** "Cho đội nội thất nhỏ ghét trả tiền theo đầu người cho
cả người chỉ xem — Task Tracker Pro miễn phí mặc định, chạy offline,
không thu phí người xem." Bằng chứng: chủ đề A1, 23 lượt nhắc
(Workyard) trên 3 nguồn.

### 2.3 Kế hoạch sửa (skill Bước 4 — top 8, xếp theo bằng chứng × rẻ)

| # | Sửa gì cho Task Tracker Pro | Cỡ | Bằng chứng |
|---|---|---|---|
| 1 | Không thu phí theo người xem, không khóa tính năng sau gói | S — đã có (miễn phí mặc định) | A1 |
| 2 | Đồng bộ offline đúng nghĩa: không báo "outdated" sai, ảnh nén trước khi lưu | M — V1.1/V1.2 | A2 |
| 3 | Báo cáo tùy biến + mẫu báo cáo (dashboard V1.2) | M — V1.2 | A3 |
| 4 | Ghim bản vẽ V2: phiên bản đơn giản, tải lại nhanh, ghim nhiều pin cùng lúc | L — V2 | A4 + B (multi-pin) |
| 5 | Tạo dự án 1 chạm + dữ liệu mẫu (V1.1 đã có mẫu) | S — V1.1 | A5 |
| 6 | Gom thông báo theo đợt, không spam | S — V1.2 | A6 (mỏng) |
| 7 | Trường/trạng thái việc tùy biến | M — V1.2 | A3/A7 |
| 8 | Web thợ đủ chức năng như desktop | M — V1 | A5 |

## 3. Trả lời 4 điểm

### (a) Bảng tính năng có đầy đủ hơn cách hiện tại không?

**Về khung: CÓ, rõ rệt.** Cách hiện tại: Fieldwire chỉ có 1 mục ở Đợt
1 (~15 dòng: ghim việc + ảnh lên bản vẽ → V2, giá $39/$64/$89, miễn
phí 5 người) + vài câu rải rác. Recon cho: bảng nguồn, 4 màn hình, 2
luồng có đếm bước, components, data model có độ tin cậy, ma trận có
ưu tiên must/should/could, skip-list có lý do, size L + 3 phần khó
nhất. Đây là thứ cách hiện tại không có.

**Về nội dung thô: CHƯA đủ nếu chỉ chạy Gemini.** Gemini không duyệt
web nên chỉ ra được vòng lõi (5 tính năng), bỏ sót ~15 tính năng đã
kiểm chứng (forms, RFI, submittal, change order, budget, schedule,
inspection 2 bước, document/spec, integration/API, reports, selective
sync, AI). Phải có lượt kiểm chứng bằng tìm kiếm mới đầy — và lượt đó
là phần việc mới skill thêm vào quy trình (trước đây đội không rà
trang help/pricing một cách có hệ thống). Sau lượt kiểm chứng, bảng ở
mục 1.4 đầy đủ hơn hẳn cách hiện tại.

**Kết luận (a): đầy đủ hơn — với điều kiện luôn kèm lượt kiểm chứng.**

### (b) Review đào được có dùng được không?

**CÓ, dùng được để xếp hạng chủ đề.** 5/7 chủ đề vững (≥3 review, ≥2
nguồn), trích dẫn nguyên văn + link, và G2 tự đếm số lượt nhắc
(customization 18, functionality 16, slow performance 14, missing
features 13, update issues 12) khớp với chủ đề tự xếp — chéo kiểm
chứng độc lập. 2 chủ đề ghi rõ MỎNG theo luật skill.

**NHƯNG chưa đạt mốc 100+ review thô của skill:** chỉ ~20 trích dẫn
trực tiếp (G2 chỉ hiện 10 công khai; Capterra 22–60; Play/App Store
chưa đào). Tổng hợp Workyard (476 review đã mã hóa) dùng làm nguồn
thứ cấp được, phải ghi rõ là thứ cấp. Muốn đủ 100+ phải đọc trực tiếp
từng trang (phân trang G2/Capterra, RSS App Store, listing Play) —
tốn ~1 ngày. Mức 20 trích dẫn đủ để ra chủ đề + kế hoạch sửa; mức
100+ chỉ cần khi đối thủ là đầu vào trực tiếp cho V1.2/V2.

### (c) Tốn bao nhiêu công chuyển đổi sang quy trình Gemini?

- **Recon: rẻ.** SKILL.md là text nên dịch thẳng thành prompt (lệnh
  tiếng Anh, nội dung tiếng Việt, format text có nhãn — đúng bài học
  đội đã rút ra với model nhỏ). ~30 phút viết prompt + mẫu chuẩn 1
  lần. Mỗi đối thủ: 1 lệnh Gemini (vài giây) + lượt kiểm chứng tìm
  kiếm ~1 giờ. Không cần Claude Code; mẫu `recon-map.md` /
  `features.csv` chỉ là định dạng — viết bằng Markdown trong báo cáo
  là đủ.
- **Entrepreneur: Gemini KHÔNG đào review được** (không duyệt web).
  Phần đào phải làm tay qua tìm kiếm/đọc trang: ~1–2 giờ cho ~20 trích
  dẫn; ~1 ngày cho 100+. Tool `reviews.py` không chạy (chạy code repo
  lạ cần duyệt riêng) — mẫu nhỏ xếp hạng tay vẫn được; mẫu 100+ thì
  hoặc viết lại logic xếp hạng thành script nhỏ của mình, hoặc dán CSV
  vào Gemini để nó cụm chủ đề.
- **Tổng mỗi đối thủ (recon + đào 20 review + kiểm chứng): ~nửa
  ngày.** Quy mô đầy đủ (100+ review): ~1–1,5 ngày.
- **Không chuyển đổi:** pipeline còn lại của replica-skill
  (architect/design/build/backend/test/diff/brand/launch/deploy) theo
  hướng web SaaS — không khớp WPF/offline, không dùng.

### (d) Kết luận: CÓ áp dụng 2 skill vào nghiên cứu liên tục — với điều chỉnh

1. **recon — áp dụng làm mẫu chuẩn cho mỗi đợt deep-dive đối thủ:**
   bảng nguồn → màn hình → luồng (đếm bước) → components → data model
   (ghi độ tin cậy, hạ 1 bậc nếu Gemini chưa kiểm chứng) → ma trận
   tính năng must/should/could → skip-list → size. **Không thay lịch
   quét tin hằng tháng** — recon là deep-dive theo đối thủ, quét tin
   vẫn giữ nguyên. Luôn kèm lượt kiểm chứng tìm kiếm (trang help +
   pricing + listing).
2. **entrepreneur — áp dụng đào review theo quý / theo đối thủ, ở mức
   20 trích dẫn.** Chỉ làm 100+ khi đối thủ là đầu vào trực tiếp cho
   V1.2/V2 (VD: trước khi làm ghim bản vẽ V2 thì đào đủ Fieldwire).
   Ghi rõ chủ đề mỏng là mỏng; không trình 3 bình luận thành xu hướng;
   trích dẫn nguyên văn + link, không bịa review.
3. **Không dùng:** clone app đem bán; pipeline build/deploy của skill.
4. **Đề xuất tiếp theo:** ghi mẫu recon vào đầu file
   `NGHIEN-CUU-LIEN-TUC.md` (chờ Giám đốc giao — em chưa tự sửa đầu
   file); đối thủ deep-dive tiếp theo khi Giám đốc giao: Buildertrend
   hoặc ClickUp (2 đối thủ lớn còn lại chưa deep-dive).
5. **Phát hiện phụ đáng ghi vào nghiên cứu liên tục:** AI Field
   Intelligence của Fieldwire (10/2026) + giá tháng/năm đã kiểm chứng
   lại — sẽ ghi vào Đợt 5 khi có đợt quét tin tiếp theo, không ghi vội
   trong bản thử nghiệm này.

---

*Tuân thủ: chỉ nguồn công khai, không cào sau đăng nhập/paywall/
captcha, không copy code/asset/nội dung app gốc. Mọi trích dẫn review
là nguyên văn từ trang nguồn kèm link; chỗ nào snippet bị cắt thì chỉ
trích phần câu đầy đủ.*
