# WORKFLOW — Luồng kỹ thuật đứng của công ty Nội thất (Task Tracker Pro)

## Quyết định gốc

- **Chủ tịch chỉnh phương pháp 20:26, 08/12/2026:** các repo đưa nghiên cứu là để TỔNG HỢP và CHỌN PHƯƠNG ÁN TỐT NHẤT DUY NHẤT — không lấy mỗi nơi một tí áp dụng thành đống lộn xộn. **Mỗi tầng chỉ có một lựa chọn duy nhất.**
- **Workflow kỹ thuật cho Code/QA = TRỌN BỘ LUỒNG `mattpocock/skills`** (grill → spec → tickets → implement TDD → code-review → handoff, chuyển đổi cho đội Gemini + goal/bản đồ/memory). Tài liệu này là bản chuyển đổi đó.
- **Chuẩn viết custom skill mới = `spec/` + `template/` + skill `skill-creator` của repo `anthropics/skills`** (chính chủ Anthropic, repo gốc chuẩn Agent Skills, 205.751 sao) — định dạng SKILL.md, frontmatter name/description. Trước khi dùng skill nào trong repo đó, kiểm tra giấy phép trong chính thư mục skill đó (README ghi Apache 2.0 cho nhiều skill nhưng không thấy file LICENSE ở gốc repo).
- **Taskr chỉ là định dạng file task trong luồng** (trạng thái `pending_confirmation`), không phải hệ thống khác.
- Tài liệu này KHÔNG thay hệ thống goal/bản đồ/memory, KHÔNG thay quy trình Giám đốc duyệt + Kiểm thử độc lập. Mọi vòng vẫn đi qua 2 cổng đó.

## Nguồn

- Repo: `mattpocock/skills` — "Skills for Real Engineers", MIT (file LICENSE ở gốc repo + trang repo xác nhận MIT), commit `9169c92c5e536f285f006f878095963b4afc675e`, đọc ngày 08/12/2026 (342.550 sao lúc đọc).
- Chỉ đọc Markdown qua trình duyệt. Không clone, không chạy script nào trong `scripts/` khi chưa đọc kỹ code.
- **Giấy phép từng thư mục skill:** chỉ mới kiểm chứng MIT ở cấp repo (file LICENSE gốc). Chưa mở danh sách file của từng thư mục skill để kiểm tra có file LICENSE riêng không — kiểm tra trước khi port từng skill còn lại (xem mục "Việc chưa làm").
- Bản đồ luồng gốc trong repo: skill `ask-matt` (`skills/engineering/ask-matt/SKILL.md`) — mục "The main flow: idea → ship". Tài liệu này dựa vào đó, nhưng chuỗi đứng theo lệnh Chủ tịch là chuỗi ở mục dưới.

## Chuỗi đứng (một lựa chọn duy nhất mỗi tầng)

```
ý tưởng / yêu cầu
  → 1. GRILL (hỏi xoáy tới khi hiểu chung)
  → 2. SPEC (viết đặc tả, đăng lên tracker)
  → 3. TICKETS (chẻ thành lát dọc, khai báo chặn)
  → 4. IMPLEMENT (làm từng ticket, TDD trong từng lát, sửa bug bằng diagnosing-bugs khi cần)
  → 5. CODE-REVIEW (2 trục Standards + Spec)
  → 6. HANDOFF (bàn giao vòng làm việc cho phiên sau)
  → Giám đốc duyệt + Kiểm thử độc lập (cổng đứng ngoài luồng, không thay bằng skill nào)
```

- **Rẽ nhánh duy nhất trong chuỗi:** câu hỏi cần câu trả lời chạy được (trạng thái, logic, giao diện phải nhìn thấy) thì đi vòng qua `prototype` trước khi viết spec — prototype là bản nháp trả lời 1 câu hỏi thiết kế, đáp án gộp vào code thật, prototype giữ lại làm nguồn chính. Vòng này dùng `handoff` làm cầu nối cả 2 chiều (xem mục prototype ở bảng skill chưa port).
- **Bug cứng đi đường riêng:** bug khó (nhìn thoáng không ra, lỗi chập chờn, hồi quy len vào giữa 2 trạng thái tốt) thì vào `diagnosing-bugs` thay vì implement thường; sửa xong chạy `retro` trong cùng phiên để hỏi "cái gì đã ngăn được bug này" (xem mục on-ramp).

## Từng bước trong chuỗi

### 1. GRILL — hỏi xoáy tới khi hiểu chung

- **Skill gốc:** `grill-me` (`skills/productivity/grill-me/SKILL.md`, 7 dòng — chỉ là wrapper) + kỷ luật thật nằm ở `grilling` (`skills/productivity/grilling/SKILL.md`).
- **Đã port (việc 81):** `~/workspace/custom-skills/mattpocock-grill-me/SKILL.md`.
- **Làm gì:** phỏng vấn người ra yêu cầu tới khi hiểu chung. Vẽ cây quyết định: mỗi quyết định rẽ ra các quyết định phụ thuộc nó. Làm theo vòng: frontier = các quyết định đã đủ tiền đề để hỏi ngay; hỏi hết frontier trong 1 vòng (đánh số, kèm đáp án gợi ý, viết sao cho "yes" = chấp nhận gợi ý); chờ trả lời rồi mới tính vòng sau. Tìm fact là việc của đội (tự tra trong repo/file/công cụ), quyết định là việc của người được hỏi. Xong khi frontier rỗng — mọi nhánh đã đi qua, không còn gì âm thầm giả định. Chưa xác nhận hiểu chung thì chưa làm.
- **Chuyển đổi:** tìm fact qua đội Gemini dưới sự điều phối của Muse (không có sub-agent song song). Người được hỏi là Giám đốc (Muse) khi câu hỏi thuộc thẩm quyền điều phối; chỉ chuyển lên Chủ tịch khi cần thông tin chỉ anh có (tài khoản, chi phí, test máy thật).
- **Đầu ra:** cây quyết định đã chốt, không còn câu hỏi mở.

### 2. SPEC — viết đặc tả, đăng lên tracker

- **Skill gốc:** `to-spec` (`skills/engineering/to-spec/SKILL.md`). **CHƯA port** (xem mục "Việc chưa làm").
- **Làm gì:** KHÔNG phỏng vấn lại — chỉ tổng hợp những gì đã bàn thành đặc tả. Khám phá repo để hiểu trạng thái code hiện tại; dùng đúng thuật ngữ miền của dự án; tôn trọng quyết định đã ghi. Phác thảo seam sẽ test (ưu tiên seam có sẵn, seam cao nhất có thể; lý tưởng là 1 seam) và hỏi Giám đốc xem seam có khớp kỳ vọng không. Viết spec theo mẫu: Problem Statement, Solution, User Stories (danh sách dài, dạng "As an..., I want a..., so that..."), Implementation Decisions (module sẽ sửa, interface, quyết định kiến trúc, schema, API contract — KHÔNG ghi đường dẫn file hay đoạn code cụ thể, trừ đoạn code từ prototype mà diễn đạt quyết định chính xác hơn chữ), Testing Decisions (thế nào là test tốt, module nào được test, test mẫu có sẵn), Out of Scope, Further Notes. Đăng spec thành file trong workspace + việc trên bản đồ (theo quyết (a)).
- **Chuyển đổi:** tracker = file spec trong workspace + việc trên bản đồ (KHÔNG GitHub issue, theo quyết (a)). Thuật ngữ miền: KE-HOACH.md / THIET-KE-UI.md; quyết định đã ghi: MEMORY.md / KE-HOACH.md (dự án chưa có file GLOSSARY.md hay ADR riêng). Tín hiệu sẵn sàng làm việc = Giám đốc duyệt thiết kế + tạo việc Code trên bản đồ (thay cho nhãn `ready-for-agent`).

### 3. TICKETS — chẻ thành lát dọc, khai báo chặn

- **Skill gốc:** `to-tickets` (`skills/engineering/to-tickets/SKILL.md`). **CHƯA port.**
- **Làm gì:** chẻ spec/kế hoạch thành các ticket lát dọc (tracer bullet): mỗi lát cắt hẹp nhưng ĐẦY ĐỦ qua mọi tầng (schema, API, UI, test), làm xong 1 lát là demo/kiểm chứng được ngay, vừa 1 phiên làm việc. Mỗi ticket khai báo **blocking edges** (ticket nào phải xong trước mới bắt đầu được); ticket không bị chặn thì bắt đầu ngay. Refactor rộng (1 thay đổi cơ học lan khắp code, không lát dọc nào giữ xanh được) là ngoại lệ: làm theo expand–contract (thêm dạng mới cạnh dạng cũ → chuyển từng đợt theo blast radius → xóa dạng cũ). Đưa bản chẻ cho Giám đốc duyệt (độ hạt đúng chưa, cạnh chặn đúng chưa, có nên gộp/tách không) rồi mới đăng. Đăng xong thì làm theo **frontier**: ticket nào các ticket chặn nó đã xong thì lấy làm.
- **Chuyển đổi — định dạng file ticket = Taskr:** mỗi ticket là 1 file `.taskr/tasks/<ngày>-<tên-việc>.md` trong repo code, gồm: Task ID duy nhất, Trạng thái, Ngày tạo/bắt đầu/hoàn thành, Repo, Request, Acceptance criteria, Plan, Checklist, Notes, Verification, Commits, Completion summary. Trạng thái: `planned` → `in_progress` → `pending_confirmation` → `implemented` / `blocked`; `pending_confirmation` = đội làm + kiểm chứng xong, chờ Giám đốc xác nhận; `implemented` chỉ khi Giám đốc xác nhận. Footer commit (khi repo là git): `Taskr: <task-id>`. Mẫu ticket của skill gốc (What to build / Blocked by / Status: ready-for-agent / Acceptance criteria) map sang file Taskr: `Status: ready-for-agent` = trạng thái `planned`; "Blocked by" ghi trong file (Taskr chưa có native blocking link, nên cạnh chặn ghi bằng chữ + tên file ticket chặn). Không sửa file spec khi làm ticket (không còn issue cha).
- **Bằng chứng format đã thử:** công ty Xây kênh thử Taskr 1 vòng sửa lỗi sau kiểm thử vòng 3 MVP (08/12/2026), kết luận ĐÁNG GIỮ — checklist + tiêu chí nghiệm thu + file đổi + bằng chứng chạy thật nằm chung 1 file, Kiểm thử mở file là biết đúng 5 điểm cần kiểm lại; trạng thái `pending_confirmation` ngăn Đội Code tự tick xong.

### 4. IMPLEMENT — làm từng ticket, TDD trong từng lát

- **Skill gốc:** `implement` (`skills/engineering/implement/SKILL.md`). **CHƯA port.**
- **Làm gì:** lấy ticket (+ spec nếu có) từ tracker, nêu tên ticket trước khi bắt đầu; nếu tham chiếu mơ hồ thì hỏi. Chạy TDD ở seam đã thỏa thuận trước. Chạy typecheck thường xuyên, chạy từng file test thường xuyên, chạy toàn bộ test suite 1 lần cuối. Xong thì commit lên branch hiện tại, rồi chạy code-review, commit phần sửa chồng lên trên.
- **Chuyển đổi:** đội làm trực tiếp trên main (không có PR, không có integration branch — xem bảng lựa chọn). "Commit lên branch hiện tại" = commit lên main, kèm footer `Taskr: <task-id>`. Typecheck = `dotnet build` (warnings-as-errors, job quality-gate trên CI kiểm tra `dotnet format --verify-no-changes`); test suite = `dotnet test` trên CI (không chạy được trên VM Linux do sandbox chặn loopback — dùng `dotnet build` + SmokeTest tại chỗ để kiểm tra biên dịch). Mỗi lần implement chỉ nhận đúng ticket + spec của nó (context mới, không mang context của ticket trước).
- **TDD trong implement:**
  - **Skill gốc:** `tdd` (`skills/engineering/tdd/SKILL.md`) + `tests.md` + `mocking.md`.
  - **Đã port (việc 81):** `~/workspace/custom-skills/mattpocock-tdd/SKILL.md`.
  - **Làm gì:** vòng red → green theo lát dọc (1 test → 1 code tối thiểu → lặp lại). Chỉ test ở seam đã thỏa thuận trước với Giám đốc; không test ở seam chưa xác nhận. Test tốt = kiểm tra hành vi qua interface công khai, đọc như đặc tả, sống sót qua refactor. Không mock code của mình; chỉ mock ở biên hệ thống (API ngoài, DB, thời gian/ngẫu nhiên, file system) và thiết kế interface ở biên sao cho dễ mock (dependency injection, interface kiểu SDK). **Refactoring KHÔNG nằm trong vòng lặp** — thuộc bước review (skill code-review). Đây là điểm khác skill addyosmani đã thử (việc 60, TDD 7/10) vốn giữ refactor trong vòng lặp — tầng TDD chỉ có 1 lựa chọn là mattpocock-tdd, nên việc 80 (đo lại TDD addyosmani lần 2) đã DỪNG ngày 08/12/2026, không bàn giao kết quả đo nữa.

### 5. CODE-REVIEW — 2 trục Standards + Spec

- **Skill gốc:** `code-review` (`skills/engineering/code-review/SKILL.md`).
- **Đã port (việc 81):** `~/workspace/custom-skills/mattpocock-code-review/SKILL.md`.
- **Làm gì:** review diff kể từ 1 điểm cố định (commit SHA, branch, tag, `main`, `HEAD~5`... — hỏi nếu người dùng không chỉ rõ; xác nhận ref đúng + diff không rỗng trước khi review). Trục **Standards**: code có theo chuẩn đã ghi của repo không (với Task Tracker Pro: `.editorconfig`, `AGENTS.md`, `THIET-KE-UI.md`, KE-HOACH.md §7.1) + baseline 12 smell Fowler (Mysterious Name, Duplicated Code, Feature Envy, Data Clumps, Primitive Obsession, Repeated Switches, Shotgun Surgery, Divergent Change, Speculative Generality, Message Chains, Middle Man, Refused Bequest) — chuẩn repo luôn thắng baseline; smell luôn là judgement call, không phải vi phạm cứng; bỏ qua thứ tooling đã kiểm tra. Trục **Spec**: spec yêu cầu gì mà thiếu/làm dở, hành vi nào trong diff mà spec không hỏi (scope creep), yêu cầu nào nhìn như đã làm nhưng làm sai — trích đúng dòng spec cho mỗi phát hiện. Trình bày 2 báo cáo dưới 2 tiêu đề riêng, KHÔNG gộp, KHÔNG xếp hạng chéo; kết bằng 1 dòng tổng kết mỗi trục + vấn đề nặng nhất TRONG từng trục.
- **Chuyển đổi:** 2 trục chạy bằng 2 lượt rà riêng rẽ nối tiếp (2 lệnh Gemini riêng, context mới) thay cho sub-agent song song của bản gốc. Nguồn spec theo thứ tự: đường dẫn spec do Giám đốc đưa (file workspace + việc trên bản đồ) → file spec trong workspace khớp tên tính năng → hỏi Giám đốc; không có spec thì trục Spec báo "no spec available". (Không còn nguồn issue trong commit message vì không dùng GitHub issue.)

### 6. HANDOFF — bàn giao vòng làm việc cho phiên sau

- **Skill gốc:** `handoff` (`skills/productivity/handoff/SKILL.md`). **CHƯA port.**
- **Làm gì:** nén cuộc trò chuyện hiện tại thành tài liệu bàn giao để 1 agent mới tiếp tục được việc. Bắt đầu bằng ngày giờ viết; nói rõ mọi khẳng định chỉ đúng lúc viết — agent sau phải kiểm tra lại trạng thái (branch, PR, issue) trước khi làm theo. Có mục "suggested skills" nêu rõ agent sau nên gọi skill nào. KHÔNG chép lại nội dung đã có trong artifact khác (spec, plan, ADR, issue, commit, diff) — chỉ trỏ tới bằng đường dẫn/URL. Redact mọi thông tin nhạy cảm (API key, mật khẩu, PII). Tham số người dùng đưa = phiên sau tập trung vào việc gì.
- **Chuyển đổi:** "agent sau" trong luồng này thường là phiên làm việc tiếp theo do Giám đốc điều phối (đội Gemini khác, hoặc cùng đội ở vòng sau). Tài liệu bàn giao gốc lưu ở thư mục tạm của OS (`$TMPDIR` / `/tmp`, `%TEMP%` trên Windows), KHÔNG lưu trong workspace — lưu ý: `/tmp` trên VM này chỉ 512 MB và có thể bị xóa khi VM thay mới, nên tài liệu bàn giao cần sống qua VM thì Giám đốc yêu cầu lưu vào workspace của dự án thay vì để mặc định. Trong thực tế các vòng của công ty, báo cáo chữ gửi Giám đốc trong đoạn chat của công ty chính là hình thức bàn giao; file handoff chỉ viết khi phiên sau chạy ở đoạn chat/thư mục khác và cần đủ ngữ cảnh.

## Vệ sinh context (lấy từ ask-matt)

- Giữ grill → spec → tickets trong **1 cửa sổ context không ngắt** (không compact/clear cho tới sau to-tickets), để việc hỏi xoáy, spec và ticket xây trên cùng 1 dòng suy nghĩ.
- Mỗi implement bắt đầu với context mới, chỉ nhận ticket + spec của nó; context của ticket trước là đồ bỏ.
- Chạy retro trong chính phiên mà nó nhìn lại; sau khi clear thì chỉ nó tới log của phiên đó.
- Khi phiên tiệm cận giới hạn mà mô hình còn suy luận sắc (~150k token theo skill gốc — "smart zone"), đừng cố đẩy khi đã suy giảm: compact ở ranh giới phase gần nhất rồi làm tiếp.
- Ranh giới phase có 5 lựa chọn: Continue (ở yên, không mất gì) → handoff (chỉ khi sang harness mới, thư mục mới, đồng nghiệp, hoặc tách việc phụ giữa phase) → clear → compact (mặc định khi phải thu gọn). Subagent trong bản gốc được thay bằng "Giám đốc điều phối 1 lệnh Gemini khác" (không có sub-agent song song).

## Bảng lựa chọn duy nhất mỗi tầng

| Tầng | Lựa chọn duy nhất | Đã loại (không dùng song song) |
|---|---|---|
| Workflow kỹ thuật Code/QA | Trọn bộ luồng mattpocock/skills theo tài liệu này | Thử lẻ từng skill mattpocock, webapp-testing/frontend-design riêng lẻ (đã thu hồi 08/12/2026) |
| Chuẩn viết custom skill mới | `spec/` + `template/` + `skill-creator` của anthropics/skills | Lấy mỗi repo 1 mảnh ghép thành chuẩn riêng |
| TDD | mattpocock-tdd (red → green theo lát dọc, refactor thuộc review) | addyosmani TDD/CI (việc 60 đã thử, TDD 7/10, CI 9/10; việc 80 đo lại đã DỪNG 08/12/2026 vì tầng này đã có lựa chọn duy nhất) |
| Định dạng file task | Taskr (`.taskr/tasks/*.md`, trạng thái `pending_confirmation`) | File task tự do không trạng thái; CLI/Kanban/extension Taskr (không bắt buộc) |
| Issue tracker | Bản đồ 3D + file spec/task trong workspace (KHÔNG GitHub issue, theo quyết (a)) | GitLab, local files dạng khác, tracker khác |
| Nhánh / PR | Làm trực tiếp trên main, commit kèm footer `Taskr: <task-id>` | PR, integration branch, implement-spec chạy song song (không hợp đội Gemini qua API) |
| Cổng duyệt + kiểm thử | Giám đốc duyệt + Kiểm thử độc lập (đứng ngoài luồng) | Tự ship, tự duyệt thay, bỏ qua kiểm thử độc lập |

## 4 skill đã port nằm ở đâu trong luồng

| Skill đã port (việc 81) | Vị trí trong chuỗi | File |
|---|---|---|
| mattpocock-grill-me | Bước 1. GRILL (kỷ luật `grilling` nằm trong file này vì `grill-me` gốc chỉ là wrapper 7 dòng) | `~/workspace/custom-skills/mattpocock-grill-me/SKILL.md` |
| mattpocock-tdd | Bước 4. IMPLEMENT — chạy TDD trong từng lát (kèm `tests.md` + `mocking.md` đã gộp vào file) | `~/workspace/custom-skills/mattpocock-tdd/SKILL.md` |
| mattpocock-diagnosing-bugs | Đường riêng khi bug cứng (on-ramp, xem dưới); cũng dùng trong implement khi bug kháng cự | `~/workspace/custom-skills/mattpocock-diagnosing-bugs/SKILL.md` |
| mattpocock-code-review | Bước 5. CODE-REVIEW (2 trục, 12 smell Fowler giữ nguyên) | `~/workspace/custom-skills/mattpocock-code-review/SKILL.md` |

- Quy tắc port chung (việc 81, áp cho mọi lần port sau): map "issue tracker" sang repo GitHub + file task/bản đồ của mình; Claude Code solo → Gemini API dưới sự điều phối của Muse; bỏ phần PR/subagent song song không hợp; GIỮ NGUYÊN kỷ luật kỹ thuật, không cắt lõi; giữ nội dung tiếng Anh như bản gốc; format custom-skills hiện có (tiêu đề + nguyên tắc kèm lý do).

## Skill trong chuỗi CHƯA port — cần gì để port (KHÔNG port trong việc này)

| Skill | Đường dẫn gốc (đã xác minh) | Cần gì để port |
|---|---|---|
| to-spec | `skills/engineering/to-spec/SKILL.md` | Spec là file workspace + việc trên bản đồ (quyết (a) đã chốt); mẫu spec dịch sang tiếng Việt hay giữ tiếng Anh. |
| to-tickets | `skills/engineering/to-tickets/SKILL.md` | Map dạng local-files sang file Taskr (đã có trong tài liệu này: 1 file/ticket, "Blocked by" ghi bằng chữ); chỉ `.taskr/tasks/` (quyết (b) đã chốt); cần thêm dòng "Blocked by" vào mẫu file Taskr khi port. |
| implement | `skills/engineering/implement/SKILL.md` | Map "commit lên branch hiện tại" sang commit lên main + footer Taskr (đã có trong tài liệu này); map typecheck/test suite sang lệnh `dotnet` của dự án (đã có trong tài liệu này). |
| handoff | `skills/productivity/handoff/SKILL.md` | Quyết nơi lưu file bàn giao khi cần sống qua VM (mặc định skill: thư mục tạm OS; VM này `/tmp` có thể bị xóa — xem bước 6); map "agent sau" sang phiên Gemini tiếp theo do Giám đốc điều phối. |

- Port 4 skill trên chỉ sau khi Giám đốc duyệt tài liệu này.
- Trước khi port từng skill: kiểm tra giấy phép trong chính thư mục skill đó (chưa kiểm tra riêng từng thư mục — xem mục Nguồn).

## Các skill khác trong repo — trạng thái

Lấy từ `ask-matt` (bản đồ luồng của repo). Không skill nào dưới đây nằm trong chuỗi đứng; không port trừ khi Giám đốc giao riêng.

| Skill | Đường dẫn (theo README; chưa đọc toàn văn từng file) | Trạng thái với công ty |
|---|---|---|
| ask-matt | `skills/engineering/ask-matt/SKILL.md` | Bản đồ luồng của repo (đã đọc toàn văn để viết tài liệu này). Bộ định tuyến: hỏi skill/luồng nào hợp tình huống. Chưa port — Giám đốc đã chốt chuỗi đứng, không cần bộ định tuyến nữa, trừ khi chuỗi đổi. |
| grill-with-docs | `skills/engineering/grill-with-docs` | Biến thể grill CÓ lưu vết (xây GLOSSARY.md + ADR trong lúc hỏi). Theo ask-matt thì khi làm việc trong repo, nó tốt hơn grill-me vì để lại paper trail. KHÔNG port lúc này (quyết (c) đã chốt); xem lại khi thuật ngữ bắt đầu lộn xộn. |
| triage | `skills/engineering/triage` | Đưa issue thô (bug report, yêu cầu mới từ ngoài) qua các vai trò triage thành issue sẵn cho agent. Chỉ dùng cho issue đội KHÔNG tự tạo — ticket do to-tickets sinh ra đã sẵn cho agent, KHÔNG triage lại. Chưa port — cần quyết bộ từ vựng nhãn triage. |
| wayfinder | `skills/engineering/wayfinder` | Nỗ lực lớn, mù mờ, quá 1 phiên: vẽ bản đồ chung các ticket quyết định trên tracker, giải quyết từng cái tới khi đường đi rõ; xong thì bàn giao ở to-spec, KHÔNG tự xây. Chưa port — cần map "bản đồ quyết định" sang bản đồ 3D + goal của mình. |
| implement-spec | `skills/engineering/implement-spec` | Làm cả spec trên 1 integration branch bằng sub-agent song song trên frontier sẵn sàng. KHÔNG ÁP DỤNG — không có sub-agent song song, không có integration branch; thay bằng implement từng ticket nối tiếp. Không port. |
| retro | `skills/engineering/retro` | Sau 1 vòng build (nhất là vòng lỗi), gợi ý cải tiến MÔI TRƯỜNG của agent (điểm điều hướng, check tự động, chuẩn code, file steering, tooling) — lỗi cơ học thành check xác định, judgement call thành chuẩn code. Không nằm trong chuỗi đứng; chạy riêng khi Giám đốc yêu cầu. Port sau cần map "môi trường" sang AGENTS.md / custom-skills / CI, mỗi thay đổi qua Giám đốc duyệt. |
| research | `skills/engineering/research` | Giao việc đọc cho agent nền: nghiên cứu câu hỏi theo nguồn chính, để lại file Markdown có trích dẫn trong repo. Đội Nghiên cứu của công ty ĐÃ làm việc này liên tục (việc đứng 25) — skill này chỉ formalize lại cách làm. Chưa port riêng. |
| prototype | `skills/engineering/prototype` | Bản nháp trả lời 1 câu hỏi thiết kế (state model, UI) — đáp án gộp vào code thật, prototype giữ làm nguồn chính. Là rẽ nhánh duy nhất trong chuỗi đứng (xem đầu tài liệu). Chưa port — cần quyết: prototype để ở đâu (thư mục thử riêng, ngoài `code/`), đặt tên branch ra sao. |
| domain-modeling | `skills/engineering/domain-modeling` | Lớp từ vựng dưới các skill khác: mài sắc ngôn ngữ miền, thách thức thuật ngữ mờ, ghi quyết định khó đảo ngược thành ADR. Chưa port — cần quyết chỗ đặt GLOSSARY.md/ADR (như grill-with-docs). |
| codebase-design | `skills/engineering/codebase-design` | Lớp từ vựng dưới các skill khác: module sâu, interface, depth, seam, adapter, leverage, locality. TDD và improve-codebase-architecture đều dùng từ vựng này. Chưa port — tdd đã port liệt kê từ vựng inline để dùng tạm. |
| improve-codebase-architecture | `skills/engineering/improve-codebase-architecture` | Quét code tìm cơ hội làm sâu module, trình bày báo cáo HTML, hỏi xoáy cái được chọn. Chưa port — cần quyết: chạy quét khi nào, báo cáo HTML để đâu, cái được chọn vào luồng chính ở grill. |
| pr | `skills/engineering/pr` | Hình dạng thân PR (tóm tắt bằng hình nhỏ nhất, bằng chứng trước/sau, gọi 1-way/2-way door + blast radius). KHÔNG ÁP DỤNG — đội làm trực tiếp trên main, không có PR. Không port. |
| setup-matt-pocock-skills | `skills/engineering/setup-matt-pocock-skills` | Cấu hình 1 lần cho mỗi repo: chọn issue tracker, nhãn triage, chỗ lưu tài liệu. KHÔNG CẦN — tài liệu này đã chốt cố định 3 thứ đó cho công ty. Không port. |
| teach | `skills/productivity/teach` | Dạy 1 khái niệm qua nhiều phiên, dùng thư mục hiện tại làm workspace có trạng thái. Ngoài luồng kỹ thuật. Chưa port. |
| to-questionnaire | `skills/productivity/to-questionnaire` | Việc bị chặn không nằm trong đầu mình hay code mà nằm trong đầu NGƯỜI KHÁC: viết questionnaire gửi họ. Ngoài luồng kỹ thuật. Chưa port. |
| wait-what | `skills/productivity/wait-what` | Tin nhắn vừa gửi không tới nơi: diễn đạt lại bằng ngữ cảnh còn thiếu, dùng từ vựng GLOSSARY.md. Dùng giữa chừng trong skill khác, không phải bước trong chuỗi. Chưa port. |
| writing-for-agents | `skills/productivity/writing-for-agents` | Tài liệu tham khảo để viết tài liệu cho agent (skill, AGENTS.md, tài liệu được trỏ tới). Là chuẩn viết — nhưng chuẩn viết custom skill của công ty đã chốt là anthropics/skills (xem mục Quyết định gốc), không phải skill này. Không port. |
| wizard | `skills/productivity/wizard` | Sinh script bash tương tác dẫn người qua các bước chỉ người làm được (cấp hạ tầng, credential, CI secret, dashboard lạ, migration). CHÚ Ý: nó sinh script bash — theo quy tắc đứng, không chạy script nào khi chưa đọc kỹ code. Chưa port. |

## Đường riêng khi bug cứng (on-ramp diagnosing-bugs)

- Khi có bug khó (nhìn thoáng không ra, lỗi chập chờn, hồi quy len vào giữa 2 trạng thái tốt), vào thẳng `diagnosing-bugs` thay vì implement thường.
- **Skill gốc:** `skills/engineering/diagnosing-bugs/SKILL.md`. **Đã port (việc 81):** `~/workspace/custom-skills/mattpocock-diagnosing-bugs/SKILL.md`.
- **Làm gì:** 6 phase có cổng: (1) dựng vòng phản hồi chặt (1 lệnh đã chạy ít nhất 1 lần, đi đỏ đúng bug này, xác định, nhanh, chạy không cần người) — đây là cả skill, không có vòng này thì không được giả thuyết; (2) tái hiện + thu nhỏ tới mức mọi phần tử còn lại đều load-bearing; (3) 3–5 giả thuyết xếp hạng, mỗi cái phải falsifiable ("Nếu X là nguyên nhân, thì Y sẽ làm bug biến mất/nặng hơn"), đưa danh sách cho Giám đốc xem trước khi test; (4) đo đạc — mỗi probe map đúng 1 dự đoán, đổi 1 biến mỗi lần, debugger > log có mục tiêu > không bao giờ "log hết rồi grep", log debug gắn tag `[DEBUG-xxxx]`; (5) sửa + test hồi quy (viết test TRƯỚC khi sửa, chỉ khi có seam đúng; không có seam đúng thì ĐÓ chính là phát hiện — kiến trúc đang ngăn bug bị khóa lại); (6) dọn dẹp (chạy lại vòng phase 1, test hồi quy pass, xóa hết log `[DEBUG-...]`, xóa prototype dùng 1 lần, ghi giả thuyết đúng vào commit message).
- Sửa xong thì chạy `retro` trong cùng phiên để hỏi "cái gì đã ngăn được bug này" — phát hiện nào là "không có seam tốt để khóa bug" thì chuyển thành việc cho `improve-codebase-architecture` (chưa port).
- **Chuyển đổi:** bí mật redact thành `<REDACTED>`, không dán key/token từ Secure Vault; `dotnet test` không chạy được trên VM nên vòng phản hồi phải dùng lệnh chạy được tại chỗ (`dotnet build`, SmokeTest, Web probe, curl) và để CI chạy `dotnet test`; vòng HITL (người bấm tay) mô tả bằng quy trình viết, KHÔNG copy script `hitl-loop.template.sh` chưa kiểm tra.

## Việc chưa làm (chờ Giám đốc duyệt tài liệu này rồi mới làm)

1. Port 4 skill còn lại trong chuỗi: to-spec, to-tickets, implement, handoff (theo quy tắc port chung ở trên). — **ĐÃ XONG (việc 87, 08/12/2026), Giám đốc đã duyệt.** File: `~/workspace/custom-skills/mattpocock-{to-spec,to-tickets,implement,handoff}/SKILL.md` (+ `skill.yaml` mỗi thư mục).
2. Kiểm tra giấy phép trong chính thư mục của từng skill còn lại trước khi port (hiện chỉ kiểm chứng MIT cấp repo). — **ĐÃ XONG (việc 85): không có file LICENSE riêng trong 4 thư mục, chỉ MIT cấp repo.**
3. 3 điểm trên đã quyết (xem mục Quyết của Giám đốc cuối tài liệu).
4. Không thử mảnh lẻ song song nữa: mọi thử nghiệm skill sau này đi trong chuỗi này, không tách riêng từng skill để đo nữa (việc 80 là lần cuối đo lẻ — đã dừng).

## Quyết của Giám đốc (08/12/2026, việc 85) — 3 điểm còn mở ở trên

- **a. Spec đăng ở đâu: file trong workspace + việc trên bản đồ, KHÔNG đăng GitHub issue.** Bản đồ 3D + file task của mình đã là tracker đang chạy (thiết kế V2-13 sống trong THIET-KE-UI.md, việc 82 trên bản đồ); thêm GitHub issue là tracker thứ hai, trái quy tắc một lựa chọn duy nhất. Tín hiệu "ready-for-agent" = Giám đốc duyệt thiết kế + tạo việc Code trên bản đồ.
- **b. Ticket chỉ lưu ở `.taskr/tasks/`, KHÔNG giữ thêm `.scratch/<feature>/issues/` của bản gốc.** Một nơi duy nhất cho ticket; bản đồ 3D soi lại các file Taskr để nhìn thấy tiến độ (cùng id/tiêu đề/trạng thái).
- **c. Grill giữ grill-me (đã port, đã chứng minh ở vòng 83); KHÔNG port grill-with-docs lúc này.** Vết giấy tờ đã có sẵn: quyết định thiết kế trong THIET-KE-UI.md, quyết định chung trong MEMORY.md, kế hoạch trong KE-HOACH.md — thêm GLOSSARY.md/ADR riêng là mảnh thứ ba cho cùng một kiến thức. Xem lại khi thuật ngữ bắt đầu lộn xộn.

## Quyết của Chủ tịch (09/12/2026, sáng) — cách chạy vòng, thước đo duy nhất

- **Phê bình của Chủ tịch:** 1 Gemini riêng làm 1 mạch ra demo hoàn chỉnh (file `noi-that-pro-os-v2-gemini.html`, demo là vỏ — không dữ liệu thật, Zalo giả, tính sai nghiệp vụ), còn đội mình nhiều vòng vẫn chưa có bản chạy tốt trên máy anh; ý tưởng nghèo, Nghiên cứu kém hiệu quả. Đội mình chậm là thật.
- **Cách chạy vòng mới:** Code làm 1 mạch lớn rồi Kiểm thử độc lập kiểm 1 lần — bớt chia nhỏ nhiều vòng chờ nhau. Nghiên cứu chỉ làm khi có việc cụ thể, phải kiểm chứng nguồn trước khi bàn giao (quy tắc recon + verification giữ nguyên, Giám đốc kiểm lại trước khi nhận). Trọn bộ luồng (grill → spec → tickets → implement → code-review → handoff) vẫn giữ — nhưng implement là 1 vòng lớn duy nhất cho cả bộ tính năng, không chia thành nhiều vòng nhỏ chờ nhau.
- **Thước đo duy nhất từ nay: bản chạy được trên máy thật của Chủ tịch. Không tính vòng, tính bản chạy.**

## Quyết của Giám đốc (09/12/2026, việc 91) — GIỮ trọn bộ luồng mattpocock

- Sau 1 vòng chạy trọn bộ luồng (việc 88–91: grill 8 quyết → spec V2-14 đủ 7 mục con → 7 ticket Taskr có blocking edges, Giám đốc duyệt bản chẻ trước khi code → implement TDD 1 mạch lớn → code-review 2 trục → handoff bằng file), Kiểm thử độc lập đánh giá ở §6 báo cáo việc 91 (`test-team/BAO-CAO-KIEM-THU-V2-14-20261209.md`): luồng chạy đúng, cả 2 cổng (Giám đốc duyệt + Kiểm thử độc lập) đều chạy.
- Giám đốc quyết bằng **MỘT quyết định duy nhất: GIỮ trọn bộ luồng (grill → spec → tickets → implement TDD → code-review → handoff) làm workflow kỹ thuật đứng cho công ty Nội thất**; không thử/bỏ từng skill lẻ nữa, không mở vòng đo lẻ nào thêm. `diagnosing-bugs` đã có trong luồng, dùng khi có bug/CI đỏ thật.

## Quyết của Chủ tịch + Trợ lý (09/12/2026, 10:47) — THỐNG NHẤT công cụ build Windows: stub.exe + setup.bat

- **Quyết:** công cụ duy nhất cho mọi phần mềm Windows là **stub.exe + setup.bat** (chuẩn nhà đã kiểm chứng — chạy được cả trên VM Linux lẫn GitHub Actions Windows; Inno Setup chỉ chạy trên Windows nên không build được trên VM). Xây kênh đã dùng chuẩn này.
- **Nội thất hiện dùng:** Inno Setup 6 qua GitHub Actions (`.iss` + `iscc` + bước Verify silent install trong workflow `build-installer.yml`).
- **Thời điểm chuyển:** việc 92 (đóng gói 2.1.0) đang kẹt CI thì **GIỮ NGUYÊN Inno cho xong vòng này, không phá vòng đang chạy**; chuyển đổi ở **vòng đóng gói tiếp theo sau 2.1.0** (đóng gói V2-15 / việc 98).
- **Người làm:** Đội Code (đóng gói), Giám đốc giám sát. Không mở vòng nghiên cứu riêng — chuẩn stub + setup.bat đã có sẵn ở công ty Xây kênh, chỉ áp dụng sang.
- **Phạm vi chuyển:** thay bước Inno (TaskTrackerPro.iss + iscc + Verify silent install) bằng stub + setup.bat theo chuẩn nhà; quy trình kiểm chứng bộ cài giữ nguyên (receipt, SHA256, đủ file, Kiểm thử độc lập kiểm chứng bộ cài trước khi trình Chủ tịch).

## Quy tắc đứng của Chủ tịch (09/12/2026, 11:37) — Kiểm thử độc lập kết luận lỗi → Nghiên cứu so sánh/đánh giá trước khi giao sửa

- **Quy tắc (áp dụng mọi công ty):** khi nội dung hay phần mềm bị Kiểm thử độc lập kết luận lỗi/không đạt, Giám đốc phải chuyển lại cho Phòng Nghiên cứu làm thêm bước so sánh, đánh giá — kiểm tính chân thực của nội dung, chức năng, nhiệm vụ, và so sánh với app đối thủ — rồi mới giao sửa.
- **Nghiên cứu không đứng chờ:** lỗi kiểm thử chính là việc cụ thể của Nghiên cứu (nối với lệnh Chủ tịch 09/12 "nghiên cứu chỉ làm khi có việc cụ thể").
- **Yêu cầu chất lượng:** kết quả nghiên cứu phải có thay đổi thực chất (so sánh thật, đánh giá thật, đề xuất thật), không đưa ý nghèo nàn, không thay đổi bản chất.
- **Áp dụng ngay từ vòng đang chạy:** việc 92 (đóng gói 2.1.0) + việc 98 (Code V2-15) — lần tới Kiểm thử độc lập kết luận lỗi/không đạt ở vòng nào, Giám đốc giao Nghiên cứu làm bước so sánh/đánh giá trước rồi mới giao Code sửa. (CI đỏ không phải kết luận của Kiểm thử độc lập — vòng 92 đang kẹt CI thì Code sửa trực tiếp theo luồng diagnosing-bugs như đang làm.)
