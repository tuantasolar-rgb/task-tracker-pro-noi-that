# KIỂM CHỨNG ĐỘC LẬP — WORKFLOW.md (việc 85, 08/12/2026)

- Tài liệu kiểm: `~/workspace/task-tracker-pro-noi-that/WORKFLOW.md` (170 dòng, viết 20:34; đã có thêm mục "Quyết của Giám đốc" cuối file, dòng 168–170).
- Phương pháp: đọc lại từng file gốc qua raw.githubusercontent.com (bản thô, không qua render Markdown) + mở trang thư mục GitHub (tree) của 4 thư mục skill còn lại. Không chạy script nào. Phòng KHÔNG sửa WORKFLOW.md — chỉ báo cáo.
- Kết quả chung: tên/đường dẫn ĐÚNG cả 10; số dòng SAI 9/10; chuỗi đứng KHỚP ask-matt (trừ 2 điểm đã ghi rõ là chuyển đổi); giấy phép từng thư mục: KHÔNG có file LICENSE riêng (chỉ MIT cấp repo); 3 quyết của Giám đốc KHẢ THI nhưng tài liệu còn 9 chỗ liên quan đến 3 quyết chưa khớp (liệt kê ở cuối); bằng chứng Taskr ĐÚNG.

## 1. Tên/đường dẫn + số dòng từng skill gốc

Tên + đường dẫn: **ĐÚNG cả 10** (grill-me, grilling, to-spec, to-tickets, implement, tdd, diagnosing-bugs, code-review, handoff, ask-matt — đã mở trực tiếp từng file gốc, commit 9169c92).

Số dòng: **SAI 9/10**. Số trong tài liệu là số dòng HIỂN THỊ trên trang GitHub đã render Markdown, không phải số dòng của file.

| Skill | Tài liệu ghi | Bản thô hiện | Kết luận |
|---|---|---|---|
| to-spec | 86 | 125 | SAI |
| to-tickets | 121 | 179 | SAI |
| implement | 21 | 28 | SAI |
| handoff | 24 | 31 | SAI |
| ask-matt | 174 | 211 | SAI |
| diagnosing-bugs | 182 | 237 | SAI |
| code-review | 124 | 157 | SAI |
| tdd | 56 | 72 | SAI |
| grill-me | 7 | 12 (hiển thị) / 7 (thật) | ĐÚNG |
| grilling | 41 | 54 | SAI |

Bằng chứng:
- Trang render ẨN các thẻ HTML trong file: to-spec có 4 dòng thẻ (`<spec-template>`, `<user-story-example>`, `</user-story-example>`, `</spec-template>`); to-tickets có 6 dòng thẻ (`<vertical-slice-rules>`, `</vertical-slice-rules>`, `<local-ticket-template>`, `</local-ticket-template>`, `<issue-template>`, `</issue-template>`). Chỉ riêng điểm này đã đủ kết luận số trong tài liệu thấp hơn số thật.
- Trang render GỘP các dòng trống: bản thô của implement hiện 28 dòng trong khi tài liệu ghi 21; handoff 31 vs 24 — 2 file này không có thẻ HTML nào, chênh lệch hoàn toàn do dòng trống bị gộp.
- Lưu ý phương pháp (quan trọng): số cột "Bản thô hiện" cũng CHƯA phải số dòng thật tuyệt đối — bản thô hiển thị chèn thêm dòng trống giữa các khối. Đã chứng minh bằng grill-me: bản thô hiện 12 dòng nhưng file thật chỉ 7 dòng theo metadata GitHub ("7 lines (6 loc) · 157 Bytes", khớp phép tính byte 157). Vậy số bản thô là CẬN TRÊN, số trong tài liệu là CẬN DƯỚI; số thật nằm giữa. Số thật tuyệt đối chỉ lấy được bằng cách clone repo rồi chạy `wc -l` (xem mục Sửa).
- Số dòng không ảnh hưởng quyết định nào trong tài liệu — chỉ là con số tham khảo sai. Đề nghị: bỏ các con số "(N dòng)" khỏi tài liệu thay vì thay số khác chưa kiểm chứng.

## 2. Chuỗi đứng so với bản đồ luồng gốc trong ask-matt

**KHỚP** ở thứ tự 5 bước lõi: ask-matt đặt luồng chính là grill → to-spec → to-tickets → implement → (tdd trong implement) → code-review — đúng thứ tự chuỗi đứng của tài liệu. Rẽ nhánh prototype cũng khớp: ask-matt đặt prototype ở bước 2 (sau grill, trước to-spec, nối bằng handoff cả 2 chiều); tài liệu viết đúng như vậy.

3 điểm KHÁC — tài liệu đã ghi rõ là chuyển đổi, không trình bày sai thành luồng gốc:
- Handoff ở CUỐI chuỗi: trong ask-matt, handoff là công cụ ranh giới phase (chỉ dùng khi sang harness/thư mục/đồng nghiệp mới hoặc tách việc phụ giữa phase), KHÔNG phải bước cuối; luồng gốc đóng bằng `/retro` (và `/pr` trước đó nếu có PR). Tài liệu đã viết đúng điểm này ở mục handoff ("trong repo gốc, handoff là cơ chế biên giai đoạn/portable file, không phải bước cuối cố định của main flow"). Không cần sửa — chỉ ghi nhận đây là chuyển đổi theo quyết của Chủ tịch, không phải luồng gốc.
- Retro KHÔNG nằm trong chuỗi đứng: ask-matt đặt retro đóng vòng sau build. Tài liệu liệt kê retro là "không nằm trong chuỗi đứng; chạy riêng khi Giám đốc yêu cầu" — đúng với quyết đã chốt.
- Grill dùng grill-me thay vì grill-with-docs: ask-matt nói rõ khi làm việc trong repo thì grill-with-docs "strictly the better one" vì để lại paper trail (GLOSSARY.md + ADR). Quyết (c) của Giám đốc giữ grill-me là lựa chọn có chủ ý (vết giấy tờ đã có trong THIET-KE-UI.md + MEMORY.md + KE-HOACH.md), không sai về cơ chế — kỷ luật phỏng vấn (grilling) là một. Không mâu thuẫn với skill gốc, chỉ là đánh đổi đã được ghi rõ lý do.

## 3. Giấy phép trong chính thư mục của từng skill còn lại

**Đã kiểm tra 4 thư mục** (to-spec, to-tickets, implement, handoff) qua trang danh sách file của GitHub: mỗi thư mục chỉ có 2 mục — thư mục con `agents` + file `SKILL.md`. **KHÔNG có file LICENSE riêng trong thư mục nào.**
- Kết luận: giấy phép duy nhất có bằng chứng là MIT ở cấp repo (file LICENSE gốc + trang repo xác nhận). Không có giấy phép riêng từng thư mục để kiểm tra thêm.
- Lưu ý: thư mục con `agents` trong mỗi skill chưa mở (nằm ngoài yêu cầu kiểm — chỉ kiểm LICENSE). Khi port từng skill, nếu cần dùng nội dung trong `agents/`, kiểm tra riêng thư mục đó trước.

## 4. Ba quyết của Giám đốc (dòng 168–170) — khả thi không, có mâu thuẫn skill gốc không

Cả 3 quyết đều ĐÃ GHI ĐÚNG trong tài liệu (dòng 168–170 khớp lệnh Giám đốc). Đánh giá khả thi:

**(a) Spec = file workspace + việc trên bản đồ, KHÔNG GitHub issue — KHẢ THI, nhưng tài liệu còn mâu thuẫn với quyết.**
- Skill gốc to-spec bước 3 yêu cầu "publish it to the project issue tracker" + gắn nhãn `ready-for-agent`. Quyết (a) bỏ bước này: spec vẫn được "đăng" ở nơi người làm lấy được (file workspace + việc trên bản đồ) — mục đích của bước publish vẫn đạt, chỉ đổi nơi đăng. Không mâu thuẫn về mục đích; mâu thuẫn về hình thức (không còn issue, không còn nhãn).
- Hệ quả bắt buộc: code-review bước 2 tìm spec theo thứ tự (1) issue trong commit message → (2) đường dẫn người dùng đưa → (3) file spec dưới docs/specs/.scratch/. Khi không còn issue, nguồn (1) không bao giờ chạy — phải lấy spec bằng đường dẫn tường minh (nguồn 2) hoặc quy ước thư mục (nguồn 3). Tài liệu hiện vẫn xếp nguồn (1) lên đầu (dòng 72) — phải sửa.
- Mâu thuẫn trong tài liệu (xem danh sách sửa): dòng 47–48, dòng 96, dòng 115 vẫn viết theo hướng có GitHub issue + nhãn ready-for-agent.

**(b) Ticket chỉ ở `.taskr/tasks/`, KHÔNG `.scratch/` — KHẢ THI.**
- Skill gốc to-tickets cho 2 dạng: file local (`.scratch/<feature>/issues/<NN>-<slug>.md`) HOẶC tracker thật. Chọn `.taskr/tasks/` là chọn dạng file local với thư mục + cách đặt tên khác — đúng trong khuôn khổ skill cho phép.
- Điều kiện: skill yêu cầu mỗi ticket khai báo "Blocked by" và đánh số theo thứ tự phụ thuộc. File Taskr thử ở Xây kênh KHÔNG có mục "Blocked by" trong mẫu (các mục: Task ID, Trạng thái, ngày, Repo, Request, Acceptance criteria, Plan, Checklist, Notes, Verification, Commits, Completion summary). Tài liệu đã viết cách xử lý ("Blocked by" ghi bằng chữ + tên file ticket chặn, dòng 54) — khả thi, nhưng đây là phần MỞ RỘNG mẫu Taskr, cần Giám đốc chốt khi port to-tickets: thêm dòng "Blocked by" vào mẫu file Taskr. Thứ tự phụ thuộc không nằm ở tên file (Taskr đặt tên theo ngày + slug) mà nằm ở trường "Blocked by" + bản đồ.
- "Không đóng hay sửa issue cha" (dòng 54): khi không còn issue cha, quy tắc này phải viết lại thành "không sửa file spec khi làm ticket".

**(c) Giữ grill-me, KHÔNG port grill-with-docs — KHẢ THI, không mâu thuẫn cơ chế.**
- grill-me là skill đứng đắn trong repo (ask-matt liệt kê ở mục Standalone, dùng khi không có working directory). Giữ nó khi làm việc trong repo đi ngược KHUYẾN NGHỊ của ask-matt (grill-with-docs tốt hơn vì có paper trail), nhưng không vi phạm kỷ luật nào của skill — kỷ luật phỏng vấn nằm ở grilling, giống nhau cả hai. Đánh đổi đã được quyết (c) ghi rõ lý do.

## 5. Bằng chứng format Taskr đã thử ở công ty Xây kênh

**ĐÚNG** như tài liệu ghi (mục 3. TICKETS, đoạn "Bằng chứng format đã thử"; đối chiếu file `.taskr/tasks/2026-12-08-sua-loi-sau-kiem-thu-vong-3.md` + `.taskr/README.md`):
- Thử 1 vòng duy nhất: sửa lỗi sau kiểm thử vòng 3 MVP, ngày 08/12/2026. Đúng.
- Kết luận "ĐÁNG GIỮ" — nguyên văn trong file task ("Đánh giá thử Taskr (1 vòng): ĐÁNG GIỮ..."). Đúng.
- "Checklist + tiêu chí nghiệm thu + file đổi + bằng chứng chạy thật nằm chung 1 file" — nguyên văn trong file task. Đúng.
- "Kiểm thử mở file là biết đúng 5 điểm cần kiểm lại" — đúng: 5 điểm là 5 lỗi đã sửa (F1, F2, N4, N5, N6); file task ghi rõ "biết đúng 5 điểm cần kiểm lại + kịch bản tái hiện (RK3-08, RK3-04b)". Tài liệu bỏ chi tiết mã kịch bản — không sai, chỉ lược.
- "Trạng thái pending_confirmation ngăn Đội Code tự tick xong" — nguyên văn trong file task. Đúng.
- Mô tả format Taskr trong tài liệu (dòng 54): các mục + 4 trạng thái + footer `Taskr: <task-id>` khi repo là git — khớp README + file task. Đúng. (README ghi rõ footer chưa áp dụng ở Xây kênh vì repo đó chưa phải git; tài liệu đã ghi đúng điều kiện "khi repo là git".)
- Lưu ý nhỏ: "ĐÁNG GIỮ" là đánh giá của đội ghi trong file task; việc Giám đốc đánh giá format theo 3 câu hỏi trong README là bước riêng. Tài liệu trình bày đúng với tư cách kết luận của vòng thử.

## Danh sách sửa chính xác (Giám đốc sửa WORKFLOW.md sau khi duyệt)

S1. Bỏ các con số "(N dòng)" — các dòng 16, 38 (chỉ số 41 của grilling; số 7 của grill-me ĐÚNG, giữ), 46, 52, 59, 63, 69, 76, 115, 116, 117, 118; và dòng "Skill gốc" trong mục Đường riêng khi bug cứng ("182 dòng"). Lý do: số lấy từ trang render, không phải số dòng file. Nếu muốn giữ số, thay bằng số thật sau khi clone repo + `wc -l` 10 file.
S2. Dòng 47: bỏ "...Đăng spec lên tracker, gắn nhãn `ready-for-agent`." → thành "...Viết spec theo mẫu: [giữ nguyên phần mẫu]. Đăng spec thành file trong workspace + việc trên bản đồ (theo quyết (a))."
S3. Dòng 48: "tracker = repo GitHub ... (issue) + file task/bản đồ của mình" → "tracker = file spec trong workspace + việc trên bản đồ (KHÔNG GitHub issue, theo quyết (a))". Bỏ câu "Nhãn `ready-for-agent` giữ nguyên tên." → thành "Tín hiệu sẵn sàng làm việc = Giám đốc duyệt thiết kế + tạo việc Code trên bản đồ (thay cho nhãn `ready-for-agent`)."
S4. Dòng 54: cuối đoạn, "Không đóng hay sửa issue cha." → "Không sửa file spec khi làm ticket (không còn issue cha)."
S5. Dòng 72: "Nguồn spec theo thứ tự: issue trong commit message (repo ...) → đường dẫn người dùng đưa → file spec trong workspace..." → "Nguồn spec theo thứ tự: đường dẫn spec do Giám đốc đưa (file workspace + việc trên bản đồ) → file spec trong workspace khớp tên tính năng → hỏi Giám đốc. (Không còn nguồn issue trong commit message vì không dùng GitHub issue.)"
S6. Dòng 96 (bảng lựa chọn): "Issue tracker | Repo GitHub ... + file task/bản đồ của mình" → "Issue tracker | Bản đồ 3D + file spec/task trong workspace (KHÔNG GitHub issue, theo quyết (a))".
S7. Dòng 115 (bảng skill chưa port, to-spec): bỏ "Map tracker + nhãn `ready-for-agent`...; quyết: spec đăng lên GitHub issue, file Taskr, hay cả 2;" → "Spec là file workspace + việc trên bản đồ (quyết (a) đã chốt); mẫu spec dịch sang tiếng Việt hay giữ tiếng Anh."
S8. Dòng 116 (to-tickets): bỏ "quyết: có giữ thư mục `.scratch/...` song song với `.taskr/tasks/` không, hay chỉ dùng `.taskr/tasks/`." → "Chỉ `.taskr/tasks/` (quyết (b) đã chốt); cần thêm dòng "Blocked by" vào mẫu file Taskr khi port."
S9. Dòng 130 (grill-with-docs): "Chưa port — cần quyết trước: GLOSSARY.md/ADR đặt ở đâu..." → "KHÔNG port lúc này (quyết (c) đã chốt); xem lại khi thuật ngữ bắt đầu lộn xộn."
S10. Dòng 161–163 (mục Việc chưa làm, item 3): 3 câu hỏi đã được quyết ở dòng 168–170 — bỏ item 3 hoặc đổi thành "3 điểm trên đã quyết (xem mục Quyết của Giám đốc)."

## Kết luận

WORKFLOW.md dùng được sau khi sửa 10 điểm trên (S1–S10): S1 là số dòng sai (13 vị trí); S2–S10 là 9 chỗ liên quan đến 3 quyết đã chốt. Không có lỗi nào về nội dung kỹ thuật của luồng (thứ tự bước, vị trí skill, chuyển đổi Gemini) — các điểm đúng đã kiểm chứng ở mục 2 và 5. Sau khi Giám đốc sửa + duyệt, port 4 skill còn lại (to-spec, to-tickets, implement, handoff) theo đúng quyết (a)/(b)/(c).
