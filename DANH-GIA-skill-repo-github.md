# ĐÁNH GIÁ REPO SKILL GITHUB ĐỂ VIẾT PHẦN MỀM — áp dụng cho Task Tracker Pro

Ngày đánh giá: 08/12/2026 (đọc trực tiếp trang repo GitHub + trang tổng hợp skill).
Người yêu cầu: Chủ tịch Trần (qua Giám đốc, việc bản đồ id 59).
Phương pháp: như đánh giá replica-skill 07/12 — chỉ đọc công khai (README,
SKILL.md qua trang tổng hợp, mục License, số sao/commit), **không clone,
không chạy code, không cài skill**. Mọi số liệu là lúc đọc 08/12/2026.

## Tiêu chí công ty (áp cho từng repo)

- Giấy phép sạch: MIT/Apache-2.0 ưu tiên; AGPL chỉ dùng nội bộ, không nhúng
  vào app bán. **Lưu ý riêng cho skill: skill là file text hướng dẫn
  (SKILL.md) — dùng làm prompt thì không nhúng code vào app, nên rủi ro
  giấy phép thấp hơn nhiều so với thư viện code; chỉ khi copy script/tool
  của skill vào app mới phải kiểm tra giấy phép của phần đó.**
- Miễn phí mặc định, không yêu cầu key trả phí bắt buộc.
- Chạy máy yếu / offline-first: skill là text thì nhẹ; loại repo đòi máy
  mạnh (Docker nặng, cloud) hoặc dịch vụ trả phí làm lõi.
- Khớp stack Task Tracker Pro: WPF / .NET 8 / SQLite (raw ADO.NET, không
  EF Core) / Inno Setup / GitHub Actions CI / quy trình code → test →
  đóng gói. **CẢNH BÁO CHUNG: hầu hết repo skill .NET hiện nay viết cho
  .NET 10 (thậm chí .NET 11) — app mình đang .NET 8. Phần hướng dẫn theo
  phiên bản (EF Core 10, Aspire, `dotnet dnx`, C# 14) KHÔNG được áp mù
  cho .NET 8; chỉ phần không phụ thuộc phiên bản (mẫu MVVM, mẫu xUnit,
  quy trình TDD, cổng kiểm tra CI) mới chuyển được. Mọi lần thử phải ghi
  rõ ".NET 8" trong prompt, như bài học replica-skill.**
- Chuyển được sang Gemini: đội mình chạy Gemini qua API `generate`, không
  có Claude Code. Skill nào chỉ là SKILL.md text thì dán vào prompt dùng
  được; phần hook / MCP server / subagent / slash command của Claude Code
  sẽ mất khi chuyển (ghi rõ từng repo).

## 1. Repo workflow chung (không gắn .NET) — thử trước

### 1.1 addyosmani/agent-skills — THỬ TRƯỚC (số 1)

- Link: https://github.com/addyosmani/agent-skills
- Giấy phép: **MIT** (đã kiểm chứng trên trang repo). Sao: **123.366**,
  957 commit, 21 release, tạo 15/02/2026.
- Làm được gì: 26 skill theo vòng đời Define → Plan → Build → Verify →
  Review → Ship: `spec-driven-development` (viết PRD trước khi code),
  `planning-and-task-breakdown`, `incremental-implementation`,
  `test-driven-development` (red-green-refactor, tháp test 80/15/5),
  `code-review-and-quality` (review 5 trục trước merge),
  `ci-cd-and-automation` (cổng kiểm tra: lint/test/build/security; GH
  Actions; E2E; đưa lỗi CI trả lại cho agent sửa),
  `constraint-driven-development` (viết CONSTRAINTS.md + bắt agent không
  được tắt check để lấy xanh), `source-driven-development`,
  `doubt-driven-development`, `frontend-ui-engineering`.
- Hỗ trợ Gemini CLI chính thức (cài native skill qua `gemini skills
  install`), cùng Claude Code / Cursor / Codex / Copilot / OpenCode.
- Đánh giá: **ÁP DỤNG — thử trước.** Lý do: đúng vòng code → test →
  đóng gói của đội; không gắn ngôn ngữ nên không kẹt .NET 10; không key
  trả phí, không hook/MCP bắt buộc; skill là text thuần nên chuyển sang
  Gemini dễ nhất. Điểm trừ: ví dụ trong skill CI lấy từ Node
  (eslint/jest/`npm test`) — phải dịch lệnh sang `dotnet test` /
  `dotnet build` khi dùng cho Task Tracker Pro; skill không biết WPF,
  Inno Setup hay SQLite.
- Thử: 2 skill `test-driven-development` + `ci-cd-and-automation` trên 1
  tính năng nhỏ V1.2 (qua Gemini, như cách thử replica-skill) + rà lại
  file workflow GH Actions hiện có; đo: agent có tuân cổng kiểm tra
  không, file workflow có tốt lên không.

### 1.2 obra/superpowers — THỬ SAU (số 2, sau khi TDD chạy được)

- Link: https://github.com/obra/superpowers
- Giấy phép: **MIT** (đã kiểm chứng qua 2 trang tổng hợp độc lập).
  Sao: **124.700+** (bài review 10/2026; một số nguồn ghi cao hơn nhiều,
  con số thay đổi theo thời điểm đo — chỉ chắc chắn ở mức 100k+).
  15 skill, bản v7.0.2 ngày 03/11/2026, 5 release trong 90 ngày.
- Làm được gì: `brainstorming`, `writing-plans` (chia việc 2–5 phút),
  `subagent-driven-development`, `executing-plans`,
  `test-driven-development` (BẮT BUỘC red-green-refactor),
  `systematic-debugging` (tìm nguyên nhân gốc 4 pha),
  `requesting-code-review`, `finishing-a-development-branch`,
  `using-git-worktrees`, `verification-before-completion`.
  Hỗ trợ 15+ agent, gồm Gemini CLI.
- Đánh giá: **ÁP DỤNG CÓ ĐIỀU KIỆN — thử sau addyosmani.** Mạnh nhất ở
  TDD + debug có hệ thống (đúng điểm yếu của đội: sửa lỗi hay chữa
  ngọn). Nhưng rất cứng nhắc: **skill TDD xóa code viết trước test** —
  xung đột với cách đội đang làm (viết code rồi QA test sau); phần
  subagent/worktree giả định có Claude Code, chuyển sang Gemini mất một
  nửa. Không có CI workflow trong repo. README tự khai 1 request đi ra
  ngoài (tải ảnh logo cho trang trực quan, có biến tắt) — đã khai báo,
  không giấu.
- Thử: chỉ khi vòng TDD ở 1.1 chạy được thì mới thử
  `systematic-debugging` trên 1 lỗi thật của Task Tracker Pro (vd. lỗi
  crash đã biết), so với cách debug hiện tại.

### 1.3 anthropics/skills (repo chính thức của Anthropic) — LẤY LẺ 1 SKILL

- Link: https://github.com/anthropics/skills
- Giấy phép: README ghi **"nhiều skill là mã nguồn mở (Apache 2.0)"**,
  riêng 4 skill tài liệu docx/pdf/pptx/xlsx; **không có file LICENSE ở
  gốc repo** (chỉ README + THIRD_PARTY_NOTICES.md) — phải kiểm tra từng
  skill trước khi dùng. Sao: **205.606**, 66 commit, tạo 22/09/2025.
  Repo tự ghi là demo/giáo dục ("provided for demonstration and
  educational purposes only... Always test skills thoroughly").
- Làm được gì: skill mẫu theo chuẩn Agent Skills (kèm spec + template
  để tự viết skill). Skill liên quan duy nhất: `webapp-testing` (quy
  trình lập kế hoạch test, tìm edge case, báo cáo có cấu trúc — cho
  WEB app).
- Đánh giá: **LẤY LẺ — chỉ `webapp-testing`, làm tài liệu tham khảo cho
  QA phần Web thợ (cổng 8080).** Không có skill .NET/WPF/đóng gói nào.
  Không lấy cả repo.

## 2. Repo skill .NET — thử theo thứ tự

### 2.1 dotnet/skills (Microsoft, chính thức) — THỬ SỐ 2

- Link: https://github.com/dotnet/skills
- Giấy phép: **MIT** (đã kiểm chứng trên trang repo). Sao: **6.500**,
  1.467 commit, 2 release, tạo 03/02/2026.
- Làm được gì: 18 plugin của chính đội .NET: `dotnet` (chung),
  `dotnet-data` (EF Core), `dotnet-msbuild` (chẩn đoán lỗi build, tối
  ưu hiệu năng build, hiện đại hóa), `dotnet-nuget`,
  `dotnet-upgrade` (nâng cấp .NET / migration), `dotnet-test` (chạy,
  sinh, phân tích, cải thiện test .NET: coverage, MSTest),
  `dotnet-test-migration` (xUnit↔MSTest, VSTest→Microsoft.Testing.
  Platform), `dotnet-winforms`, `dotnet-diag` (debug hiệu năng),
  `dotnet-template-engine`, `dotnet-aspnetcore`, `dotnet-blazor`,
  `dotnet-maui`, `dotnet-ai`. Skill đã đọc tên: `optimizing-ef-core-
  queries` (MIT, 276 dòng — review query EF Core chậm/sai) và các
  skill test `mtp-hot-reload`, `exp-test-maintainability`,
  `migrate-vstest-to-mtp` (3 skill test .NET điểm cao nhất theo bảng
  xếp hạng độc lập skillcheatsheet.com, đều "verified").
- Đánh giá: **ÁP DỤNG — thử số 2.** Nguồn chính thức, MIT sạch, cập
  nhật theo tài liệu Microsoft. Hai plugin dùng được ngay cho đội:
  `dotnet-test` (QA) + `dotnet-msbuild` (chẩn đoán lỗi build/CI).
  Điểm trừ lớn: **không có plugin WPF** (chỉ có WinForms); có plugin
  `dotnet11` (hướng .NET 11) — phải ghim ".NET 8" trong prompt.
  **Không dùng `sqlite-adonet`** trong repo này: skill đó viết cho
  người sửa mã nguồn EF Core ("Use when changing files under
  src/Microsoft.Data.Sqlite.Core/"), không phải cho app dùng SQLite.
  `optimizing-ef-core-queries` cũng không dùng được vì app mình dùng
  ADO.NET thô, không dùng EF Core.
- Thử: `dotnet-test` + `dotnet-msbuild` trên 1 vòng test + 1 lần lỗi
  build thật của Task Tracker Pro.

### 2.2 managedcode/dotnet-skills — THỬ SỐ 3 (đọc SKILL.md wpf trước)

- Link: https://github.com/managedcode/dotnet-skills
- Giấy phép: **MIT** (đã kiểm chứng). Sao: **530**, 305 commit, 127
  release, tạo 15/03/2026.
- Làm được gì: **204 skill** ánh xạ 54 gói NuGet + CLI `dotnet-skills`
  (control center, `install --auto` quét `.csproj` rồi gợi ý skill,
  bundle). Skill `wpf`: "Build and modernize WPF applications on .NET
  with correct XAML, data binding, commands, threading, styling, and
  Windows desktop migration decisions" (MIT, đọc qua trang tổng hợp).
  Bundle liên quan: `quality`, `testing-base`, `testing-xunit`,
  `testing-nunit`, `testing-mstest`, `testing-tunit`,
  `testing-migrations`, `frontend-quality`.
- Đánh giá: **ÁP DỤNG CÓ ĐIỀU KIỆN — thử số 3.** Repo duy nhất có skill
  WPF riêng + bundle test đầy đủ; hỗ trợ Gemini (ghi rõ trong README).
  Điểm trừ: catalog 204 skill, chất lượng từng skill khác nhau (cộng
  đồng duy trì, theo tài liệu Microsoft — phải đọc trực tiếp SKILL.md
  `wpf` trước khi tin); badge repo ghi .NET 10+; CLI cài global tool
  qua NuGet (miễn phí nhưng cần mạng).
- Thử: đọc SKILL.md `wpf` + bundle `testing-xunit`, rồi áp 1 skill lên
  1 màn WPF V1.2 (qua Gemini).

### 2.3 novotnyllc/dotnet-artisan — THỬ SỐ 4

- Link: https://github.com/novotnyllc/dotnet-artisan
- Giấy phép: **MIT** (đã kiểm chứng). Sao: **239**, 613 commit, 12
  release, tạo 12/02/2026.
- Làm được gì: 10 skill (2 routing + 8 domain) + 14 agent chuyên môn,
  159 file tham khảo (~62K dòng, nạp theo nhu cầu). Skill liên quan:
  `dotnet-ui` (Blazor, MAUI, Uno, **WPF**, WinUI, WinForms),
  `dotnet-testing` (xUnit v3, integration/E2E, Playwright, snapshot),
  `dotnet-devops` (**GitHub Actions**, Azure DevOps, containers,
  NuGet, **MSIX**, observability), `dotnet-tooling` (MSBuild, Native
  AOT, profiling), `dotnet-debugging` (WinDbg, dump), `dotnet-csharp`,
  `dotnet-api` (EF Core...).
- Đánh giá: **ÁP DỤNG CÓ ĐIỀU KIỆN — thử số 4.** Bao trọn vòng của đội
  trong 1 repo (UI có WPF + test + devops có GH Actions) — đầy đủ nhất
  trong các repo .NET. Điểm trừ: cộng đồng nhỏ nhất trong nhóm (239
  sao, 14 fork); 62K dòng tham khảo là nặng — phải đọc SKILL.md từng
  cái trước khi dùng; `dotnet-devops` dùng MSIX (không phải Inno Setup
  của mình); `dotnet-library-docs` gọi API Context7 qua mạng (cần
  internet, chỉ dùng khi tra tài liệu).
- Thử: sau 2.2, lấy 3 skill `dotnet-ui` + `dotnet-testing` +
  `dotnet-devops` đối chiếu với 2.2 rồi chọn 1 bộ duy nhất cho đội
  (tránh dùng 2 catalog .NET song song).

### 2.4 Aaronontheweb/dotnet-skills — LẤY LẺ 4 SKILL (không lấy cả repo)

- Link: https://github.com/Aaronontheweb/dotnet-skills
- Giấy phép: **MIT** (đã kiểm chứng). Sao: **1.287**, 97 commit, 11
  release, tạo 12/11/2025.
- Làm được gì: 30 skill + 5 agent. Liên quan: `efcore-patterns`,
  `database-performance`, `modern-csharp-coding-standards`,
  `csharp-concurrency-patterns`, `cscheck` (property-based testing),
  `snapshot-testing` (thư viện Verify — test snapshot/chống hồi quy),
  `crap-analysis` (điểm CRAP + ngưỡng coverage + ReportGenerator),
  `dotnet-slopwatch` (phát hiện mẫu chống chỉ định do LLM sinh ra),
  `project-structure`, `package-management` (Central Package
  Management), `aspire-integration-testing`, `testcontainers-
  integration-tests`, `playwright-blazor-testing`.
- Đánh giá: **LẤY LẺ, không lấy cả repo.** 4 skill đáng lấy:
  `dotnet-slopwatch` (code đội do Gemini viết — rất cần), `crap-
  analysis` (cổng chất lượng cho QA), `snapshot-testing` (chống hồi
  quy), `project-structure`. **Không dùng:** `aspire-integration-
  testing` (Aspire = cloud, không phải desktop offline), Akka.NET
  (hệ phân tán, không liên quan), `testcontainers-integration-tests`
  (cần Docker — máy yếu/VM test không có), `playwright-blazor-
  testing` (Blazor web, không phải WPF), `efcore-patterns` (app mình
  không dùng EF Core).
- Thử: `dotnet-slopwatch` chạy rà 1 lần trên code Task Tracker Pro
  hiện có (qua Gemini, đọc kết quả, không sửa code).

### 2.5 codewithmukesh/dotnet-agent-kit — CHỈ LẤY FILE `desktop-mvvm`

- Link: https://github.com/codewithmukesh/dotnet-claude-kit
  (đã đổi tên thành dotnet-agent-kit)
- Giấy phép: **MIT** (đã kiểm chứng). Sao: **864**, 279 commit, 9
  release, tạo 20/02/2026.
- Làm được gì: 37 skill + 3 agent + 8 rule + Roslyn MCP server (24
  tool chỉ đọc) + hook + 11 lệnh (`/verify` kiểm tra 7 pha: build,
  analyzers, antipattern, test, security, format, diff; `/tdd`;
  `/scaffold`; `/migrate`; `/build-fix`; `/code-review`). Skill
  `desktop-mvvm`: MVVM cho WPF/Avalonia/WinForms/MAUI với
  CommunityToolkit.Mvvm 8.4+, `[ObservableProperty]`,
  `[RelayCommand]`, dispatch UI-thread. Template `desktop-app`
  CLAUDE.md. Có eval tự đo (26 case, điểm 0,99 so với 0,62 không dùng
  plugin — tự báo cáo, mẫu nhỏ, chỉ đọc làm hướng).
- Đánh giá: **CHỈ LẤY 1 FILE `desktop-mvvm`, không cài cả kit.**
  Đây là skill MVVM/WPF sát nhất với Task Tracker Pro. Nhưng cả kit
  **viết cho .NET 10 + C# 14, yêu cầu .NET 10 SDK** — app mình .NET 8;
  Roslyn MCP chạy qua `dotnet dnx` (cần .NET 10 + tải tool qua mạng);
  hook/subagent là đồ Claude Code, chuyển sang Gemini mất. Lệnh
  `/verify` hay (đúng cổng QA của đội) nhưng cũng gắn .NET 10.
- Thử: đọc trực tiếp file `desktop-mvvm/SKILL.md`, dịch sang prompt
  Gemini cho 1 màn WPF, đo xem mẫu MVVM có sạch hơn code hiện tại
  không. Không cài kit cho tới khi lên .NET 10.

### 2.6 christian289/dotnet-with-claudecode — TẠM CHƯA DÙNG (kẹt .NET 10)

- Link: https://github.com/christian289/dotnet-with-claudecode
- Giấy phép: **MIT** (đã kiểm chứng). Sao: **43**, 222 commit, 30
  release, tạo 09/12/2025. Tác giả Hàn Quốc (README song ngữ Hàn/Anh).
- Làm được gì: plugin `wpf-dev-pack` cho WPF. Skill
  `wpf-and-c-code-formatting` (XamlStyler + `dotnet format`,
  Settings.XamlStyler + .editorconfig), `implementing-wpf-dragdrop`
  (324 dòng), `developing-wpf-customcontrols` (195 dòng) — 2 skill sau
  được trang tổng hợp chấm quét an toàn hạng A, 0 lỗi.
- Đánh giá: **TẠM CHƯA DÙNG.** Skill format XAML/C# đúng nhu cầu (đội
  chưa có chuẩn format chung), nhưng **yêu cầu .NET SDK 10.0.300+**
  (dùng `dotnet dnx`) + 3 plugin khác (context7, microsoft-docs,
  csharp-lsp) + Serena MCP cài qua `uv` — chuỗi phụ thuộc nặng nhất
  trong các repo; cộng đồng nhỏ nhất (43 sao). Drag-drop và custom
  control hiện chưa cần (dashboard V1.2 chưa chốt có cần control riêng
  không).
- Thử lại khi: đội lên .NET 10, hoặc khi cần chuẩn format XAML/C# thì
  lấy riêng file format (đọc trước, bỏ phần `dotnet dnx`).

### 2.7 AI-Unified-Process/marketplace — LẤY LẺ 1 SKILL `dotnet-test`

- Link: https://github.com/AI-Unified-Process/marketplace
- Giấy phép: **Apache-2.0** (đã kiểm chứng qua trang tổng hợp).
  Sao repo: **177**. Skill `dotnet-test`: 159 dòng, hướng dẫn viết
  unit + integration test cho code C# backend (EF Core DbContext,
  repository, domain service) bằng **xUnit hoặc NUnit với in-memory
  hoặc SQLite test database**.
- Đánh giá: **LẤY LẺ.** Khớp trực tiếp nhất với app mình ở điểm test
  bằng **SQLite** (app dùng SQLite thật; test trên SQLite thay vì
  in-memory là đúng hướng). Điểm trừ: skill viết cho backend web
  (vertical-slice handlers) + Blazor plugin (3 skill đi kèm) — phải
  lọc phần web khi dùng cho WPF; repo nhỏ.
- Thử: cùng lúc với 2.1 (`dotnet-test` của Microsoft) — so 2 skill
  test, giữ 1.

## 3. Repo skill test (không gắn .NET) — lấy lẻ

### 3.1 github/awesome-copilot — LẤY LẺ `playwright-dotnet`

- Link: https://github.com/github/awesome-copilot
- Giấy phép: **MIT** (đã kiểm chứng). Sao: **41.920**, 3.625 commit,
  tạo 11/06/2025. Tuyển tập cộng đồng (agent, instruction, skill,
  plugin, cookbook); README tự dặn kiểm tra từng món trước khi cài.
- Skill liên quan: `playwright-dotnet` — sinh test Playwright .NET
  (xUnit/NUnit/MSTest, `PageTest`, locator theo role, assertion
  web-first). `scoutqa-test` — test khám phá web (login flow, lỗi,
  accessibility).
- Đánh giá: **LẤY LẺ — chỉ cho phần Web thợ (cổng 8080).** Playwright
  test được web, **không test được WPF desktop**. Dùng cho E2E luồng
  thợ trên điện thoại (xem + cập nhật việc). Chất lượng từng skill
  khác nhau vì là tuyển tập cộng đồng — đọc SKILL.md trước khi dùng.

### 3.2 lambdatest/agent-skills — LẤY LẺ 2 FILE, KHÔNG LẤY CẢ REPO

- Link: https://github.com/lambdatest/agent-skills
- Giấy phép: **MIT** (đã kiểm chứng). Sao: **404**, 50 commit, 0
  release, tạo 17/02/2026. (LambdaTest đã đổi tên TestMu AI ngày
  12/01/2026.)
- Làm được gì: ~70 skill test (xunit, nunit, mstest, playwright,
  playwright-patterns, flaky-test-fixes, cicd-pipeline...). Skill
  `xunit-skill`: mẫu xUnit (Fact/Theory, fixture,
  FluentAssertions, CI/CD). Skill `flaky-test-fixes-skill`: tái hiện,
  phân loại, sửa test chập chờn.
- Đánh giá: **LẤY LẺ 2 FILE, không lấy cả repo.** Repo là phễu bán
  hàng của hãng cloud TestMu AI: hướng dẫn setup **bắt buộc tài khoản
  TestMu AI + username/access key**, phần lớn skill là "migration"
  (chuyển suite từ BrowserStack/Sauce Labs/Azure... sang TestMu AI —
  dịch vụ trả phí). Chỉ 2 file text có giá trị độc lập:
  `xunit-skill` (mẫu xUnit) và `flaky-test-fixes-skill` (QA đội hay
  gặp test chập chờn). Không dùng phần cloud/Kane CLI/Rook.

### 3.3 davila7/claude-code-templates — CHƯA KIỂM CHỨNG, KHÔNG KẾT LUẬN

- Chỉ thấy qua bảng xếp hạng skill test (skillcheatsheet.com):
  `test-fixing` (chạy test, gom lỗi, sửa test hỏng) và
  `playwright-e2e-builder` (dựng suite Playwright E2E theo Page
  Object + CI). Giấy phép repo chưa kiểm chứng → **không kết luận**,
  để vòng sau kiểm tra rồi mới xếp hạng.

## 4. Tuyển tập lớn (chỉ làm chỉ mục, không phải skill dùng trực tiếp)

| Tuyển tập | Giấy phép | Sao | Dùng làm gì |
|---|---|---|---|
| sickn33/agentic-awesome-skills | MIT | 50.846 | Chỉ mục tốt nhất để đào thêm skill: 3.288+ skill, 294 PR gộp/30 ngày, còn duy trì mạnh |
| VoltAgent/awesome-agent-skills | MIT | 37.803 | Chỉ mục link (1.000+ mục), 80 PR gộp/30 ngày |
| Prat011/awesome-llm-skills | chưa rõ | — | Chỉ mục, ghi rõ chạy được với Gemini CLI |
| hesreallyhim/awesome-claude-code | GitHub không nhận diện được | 59.409 | Chỉ mục link, không lấy làm nguồn (giấy phép không rõ) |
| travisvn / BehiSecc awesome-claude-skills | GitHub không nhận diện được | 16.010 / 10.527 | Chỉ mục link, không lấy làm nguồn; 2 repo này 0 PR gộp/30 ngày, tồn đọng lớn |
| jackspace/claudeskillz | MIT | 16 | **Đã lưu trữ 08/2026** — ảnh chụp cuối 2025, skill có thể lỗi thời (ghi phiên bản cũ); chỉ tham khảo, trong đó có skill `windows-expert` (Windows/PowerShell/WSL) |
| **ComposioHQ/awesome-claude-skills** | **GitHub không hiện giấy phép** | 81.028 | **KHÔNG DÙNG.** README quảng cáo gateway Composio + xin API key; 832/864 file SKILL.md nằm trong `composio-skills/` gắn với dịch vụ của họ; commit cuối 24/07/2026 (ngừng 4+ tháng). Muốn skill `webapp-testing` thì lấy từ repo gốc anthropics/skills (mục 1.3) |

## 5. Khoảng trống: không tìm thấy skill nào cho 2 việc

### 5.1 Đóng gói Windows (Inno Setup) — KHÔNG CÓ skill chuyên

Không repo nào có SKILL.md chuyên Inno Setup. Gần nhất chỉ là:
`dotnet-devops` của dotnet-artisan (dùng **MSIX**, không phải Inno
Setup), `ci-cd-and-automation` của addyosmani (GH Actions chung, ví
dụ Node), skill `pst-build-ci` của deafdudecomputers (chỉ cho 1 app
Python cụ thể, Nuitka/cx_Freeze — không dùng được cho .NET). Các repo
app có sẵn `.iss` + workflow (manuc66/ImgTagFanOut, RedNotebook,
pre_workbench) chỉ là **mẫu tham khảo**, không phải skill.
**Đề xuất: tự viết skill `windows-packaging` của đội** từ bài học đã
có trong `AGENTS.md` (CRLF bắt buộc cho setup.bat; bẫy xcopy
backslash+quote; thư mục TEMP cố định; cắt backslash cuối `%~dp0`;
Desktop thật lấy từ registry vì OneDrive; tự mở app sau cài; dò
server cũ trước khi cài đè; Inno Setup 6.7 + Minionguyjpro/Inno-Setup-
Action) + workflow CI hiện có. Đội mình đã có 3 skill tự viết
(`windows_installer_packaging`, `migration_release_gate`,
`visual_ui_gate`) — skill mới này nối tiếp chúng, không trùng.

### 5.2 Kiểm thử UI desktop WPF (FlaUI) — CHƯA KIỂM CHỨNG ĐƯỢC

Trong đợt này có 1 ứng viên skill kiểm thử UI desktop (FlaUI /
WinAppDriver) nhưng **kết quả tìm kiếm chứa nó không qua được kiểm tra
an toàn của hệ thống nên không được dùng làm nguồn** — không trích,
không cài, không chạy theo bất cứ thứ gì trong đó. Vì vậy **chưa có
skill kiểm thử UI desktop nào được kiểm chứng trong đợt này**.
Playwright chỉ test được phần Web thợ, không test được WPF. Cần 1 vòng
kiểm chứng riêng cho kiểm thử UI desktop (FlaUI / WinAppDriver /
NovaWindows) trước khi kết luận. Đây là khoảng trống lớn nhất còn lại,
vì QA độc lập của đội hiện test WPF bằng tay + SmokeTest.

## 6. Đề xuất thử theo thứ tự (cho Giám đốc quyết)

| Thứ tự | Repo + skill | Thử cái gì | Tốn công ước tính |
|---|---|---|---|
| 1 | **addyosmani/agent-skills** — `test-driven-development` + `ci-cd-and-automation` | 1 tính năng nhỏ V1.2 qua Gemini + rà workflow GH Actions hiện có | ~nửa ngày (như thử replica-skill) |
| 2 | **dotnet/skills (Microsoft)** — `dotnet-test` + `dotnet-msbuild` | 1 vòng test + 1 lỗi build thật | ~nửa ngày |
| 3 | **managedcode/dotnet-skills** — `wpf` + bundle `testing-xunit` | Đọc SKILL.md `wpf` trước, rồi áp 1 màn WPF V1.2 | ~nửa ngày + thời gian đọc |
| 4 | **novotnyllc/dotnet-artisan** — `dotnet-ui` + `dotnet-testing` + `dotnet-devops` | Đối chiếu với (3), chọn 1 bộ .NET duy nhất cho đội | ~nửa ngày |
| 5 | **Lấy lẻ file** (song song, không cần thử cả repo) | `desktop-mvvm` (codewithmukesh); `dotnet-slopwatch` + `crap-analysis` + `snapshot-testing` (Aaronontheweb); `playwright-dotnet` (awesome-copilot, chỉ Web thợ); `dotnet-test` SQLite (AI-Unified-Process); `xunit-skill` + `flaky-test-fixes-skill` (lambdatest) | Mỗi file ~1–2 giờ đọc + áp thử |
| 6 | **Sau khi TDD chạy được** | `systematic-debugging` (superpowers) trên 1 lỗi thật | ~nửa ngày |
| 7 | **Viết mới** | Skill `windows-packaging` từ `AGENTS.md` (Inno Setup + CI) | ~nửa ngày viết + 1 vòng rà |
| — | **Tạm chưa** | christian289 (kẹt .NET 10); ComposioHQ, wshaddix (giấy phép không rõ); pst-build-ci (app Python cụ thể); Aspire/Akka/Testcontainers/Blazor trong các repo trên | — |

Quy tắc thử (kế thừa thử replica-skill): mỗi lần thử chỉ 1 repo/1–2
skill, qua Gemini bằng cách dán SKILL.md vào prompt (lệnh tiếng Anh,
nội dung tiếng Việt), ghi rõ ".NET 8, WPF, SQLite ADO.NET, offline-
first, miễn phí mặc định" trong prompt; đo kết quả rồi mới thử tiếp;
không cài plugin Claude Code, không chạy script lạ, không đưa key vào
skill. Skill nào có hook/MCP/subagent thì chỉ lấy phần text.

## Giới hạn của đợt đánh giá này

- Chỉ đọc công khai, không clone/chạy/cài — chưa đọc hết từng file
  SKILL.md của 204 skill trong managedcode hay 70 skill trong
  lambdatest; kết luận "áp dụng" ở trên là theo README + mô tả skill
  đã đọc, vòng thử mới là kiểm chứng thật.
- Số sao/commit là lúc đọc 08/12/2026, thay đổi theo ngày.
- 1 kết quả tìm kiếm (ứng viên skill kiểm thử UI desktop) không qua
  được kiểm tra an toàn nên đã loại khỏi nguồn — khoảng trống mục 5.2
  cần vòng kiểm chứng riêng.
- Không đánh giá lại replica-skill (đã xong 07/12, recon +
  entrepreneur đã áp dụng vào nghiên cứu liên tục).
