# Thử đối đầu Taste vs Hallmark trên màn "Việc hôm nay" (Web Task Tracker Pro)

- Lệnh Chủ tịch 14:24 ngày 08/12/2026, việc bản đồ id 63.
- Màn hình: **"Việc hôm nay" (tên thật trong code: `todayView`, màn S0)** — giao diện Web thợ dùng trên điện thoại, cổng 8080.
- Yêu cầu: mỗi bên redesign **cùng màn hình đó** trên bản sao/nhánh riêng, tuyệt đối không đụng code/bản đang ship, không đẩy lên main, không mua gì. Kết quả: file này (kết quả từng bên, so sánh, đề xuất giữ 1 builder) + 2 bản redesign trên bản sao.
- **Bản sao thử nghiệm (từ wwwroot gốc, đã kiểm giống hệt lúc tạo):**
  - Taste: `~/workspace/task-tracker-pro-noi-that/thu-nghiem-taste/wwwroot/`
  - Hallmark: `~/workspace/task-tracker-pro-noi-that/thu-nghiem-hallmark/wwwroot/`
- **Kiểm tra an toàn (AGENTS.md, Giám đốc tự kiểm):** Taste + Hallmark ĐÃ QUA kiểm tra để chạy. Taste: chỉ `start.mjs` (deal/css) + `check/gate/consistency/effects/icons/moments` (kèm `copy-lint`), không credential, không eval, không ghi ngoài project. Hallmark: chỉ `theme.mjs` (deal/draw/scaffold/log) + `sloplint.mjs` (+ `sloplint-render.mjs`); **cấm** `theme.mjs photos` (tải ảnh Wikimedia), `imagegen.mjs` (dịch vụ ảnh trả phí), `install.mjs/install-hook/lint-hook.mjs` (hook), `capture/picture/refcheck`. Điều kiện chung: **không tải thêm ảnh/font qua mạng** (không chèn link Google Fonts — deal chỉ là gợi ý, giữ font brand); không key API, không MCP; output chỉ vào 2 bản sao; Taste finish gate tối đa 3 vòng; Hallmark ghi lại trước/sau, fail nếu làm mất thứ gì; ghi rõ lệnh + output vào báo cáo. **Đã tuân thủ đủ.**
- **Giới hạn môi trường chung (cả 2 bên):** trình duyệt duy nhất trên VM (`/opt/meta-chromium/chrome`, Muse Browser 158.0.8127.123) **từ chối khởi động khi script gọi trực tiếp** ("Hatch WebGL domain policy is required for browser startup" — đã kiểm bằng lệnh headless trực tiếp). Mọi bước cần trình duyệt thật đều không chạy được trên VM này; chỉ kiểm chứng được trên máy có Chrome thật (máy Windows của Chủ tịch / runner CI). `/tmp` (tmpfs 512M) đầy 100% trong lúc thử (do file tạm của các đội khác: xks-verify 320M, kt-vong* …) — bước sao lưu tạm bị chặn, đã làm việc khác bằng diff trực tiếp với code gốc, không xóa file của đội khác.

## 1. Taste — deal + redesign + kiểm tra

### 1.1. Deal (chạy được, exit 0)

Lệnh (từ thư mục thử nghiệm, history vào `.taste-skill/history.json`):

```bash
node <skill>/scripts/start.mjs deal --page software --trade saas --history .taste-skill/history.json
# (lần đầu dùng --trade construction bị từ chối: trade phải là 1 trong
#  cafe, bakery, restaurant, hotel, wellness, studio, workshop, wedding, retail,
#  law, clinic, agency, saas, devtool, fintech, ai, game, hardware, consumer-product)
node <skill>/scripts/start.mjs css --page software --palette cool-white-slate --type urbanist --radius soft --history .taste-skill/history.json
```

- **3 palette cho software (lấy cái đầu, theo luật skill): `cool-white-slate`** — Frost and slate: bg `#f7f9fa`, surface `#ecf0f2`, ink `#1f3038`, muted `#5d6b72`, accent teal `#0d7480` ("off-white ground, teal accent; made for saas"). 2 palette sau: `mint-pink-accounts` (accent xanh lá `#1f6b3a`), `cool-grey-cobalt` (accent xanh dương `#1f2de6`).
- **3 cặp font (lấy cái đầu): `urbanist`** — Urbanist + DM Mono. Chỉ là gợi ý: **giữ font brand system-ui, không chèn link Google Fonts** (đúng điều kiện kiểm tra).
- **Plan line 2:** "palette cool-white-slate" — nền sáng + accent teal hợp phần mềm SaaS (nền sáng, chữ tối, 1 accent duy nhất).
- **Không áp dụng:** deal hero (`assets/layout/deal.mjs`), `moments.mjs pick`, `effects.mjs`, `photos.mjs`, `shoot.mjs` — đều là phần của trang landing (hero, section, moment, hiệu ứng, ảnh); màn này là màn ứng dụng (danh sách việc), không có hero/section/ảnh. Ghi rõ để không nhầm là "chưa làm".

### 1.2. Redesign đã áp (chỉ `styles.css`, 22 dòng đổi)

- **Nền sáng theo deal:** `--bg #f7f9fa`, `--card #ecf0f2`, `--text #1f3038`, `--sub #5d6b72`. `--border` tự suy ra từ surface (`#d5dbde`, deal không có token viền — đã ghi chú trong file).
- **Accent teal `#0d7480` thay tím `#7C3AED`** ở mọi chỗ dùng tím (nút chính, tab active, focus, thanh tiến độ tím). Skill cấm violet ("never violet: deal again") nên deal không có tím — **bản Taste mất màu thương hiệu tím**. Đây là điểm xung đột lớn nhất với brand nhà (xem §4).
- **Màu trạng thái phải chỉnh sang bản sáng** — phát hiện quan trọng, đã tính lại bằng công thức WCAG: giá trị tối gốc trên nền sáng rớt xuống **đỏ 3,28:1, vàng 1,87:1, cyan 2,12:1, xanh lá 1,99:1** (đều dưới 4,5:1; vàng gần như không đọc được). Deal không cho màu trạng thái. Đã chỉnh sang bản sáng đạt ≥4,5:1 trên surface: đỏ `#B91C1C` (5,64:1), vàng `#92400E` (6,18:1), cyan `#0E7490` (4,67:1), xanh lá `#166534` (6,22:1). Mực/chữ trên nền sáng đều đạt: ink 12,93:1, muted 5,22:1, trắng trên accent 5,49:1.
- **Bỏ viền trên 4px của 3 ô thống kê** (cùng pattern Impeccable + Unslop đã bắt); số trong ô lấy màu trạng thái (mặc định accent, quá hạn đỏ, chờ nghiệm thu vàng).
- Không đổi bố cục, không đổi copy, không đổi font, không thêm ảnh/hiệu ứng. `index.html`/`app.js` không đổi.

### 1.3. Kiểm tra

- **Gate đã arm** trong thư mục thử nghiệm (`gate.mjs --start wwwroot/index.html --kind software --category "construction task tracking" --primary "Bắt đầu việc"` — round 0 of 3).
- **copy-lint: 0 FAIL, 1 WARN** (`copy-stat-strip` — dải 3 ô thống kê chỉ toàn số). WARN này giữ lại có lý do (skill cho phép nói rõ vì sao giữ): các số là dữ liệu thật từ app (số việc quá hạn/hôm nay/chờ nghiệm thu), không phải số trang trí — không phải lỗi copy.
- **consistency.mjs: KHÔNG CHẠY ĐƯỢC** (exit 1, "Chrome exited early (13)" — binary từ chối khởi động, xem đầu file).
- **check.mjs: KHÔNG CHẠY ĐƯỢC** (exit 2, "check: Chrome did not start").
- **gate.mjs (vòng 1/3): `GATE: ERROR`** (exit 2) — "no FAIL in what ran, but not everything ran; 1 WARN (not blocking); not checked: consistency.mjs gave no report; check.mjs could not run. Do not rerun it: put the GATE line and what was not checked in your report, then finish." **Đã dừng theo đúng luật skill, không chạy lại.**
- `perf.mjs`, `shoot.mjs`, `moments.mjs`, `effects.mjs`, `icons.mjs`: không chạy (cần Chrome, hoặc không áp dụng cho màn ứng dụng — xem §1.1). Không có ảnh chụp màn hình nào từ Taste trên VM này.

**Kết luận Taste:** deal chạy được và cho palette/type rõ ràng; bản redesign áp dụng được (nền sáng + teal). Nhưng **phần kiểm chứng bằng trình duyệt thật (consistency/check/gate) chưa chứng minh được trên VM này** — cần máy có Chrome thật. Và deal xung đột trực tiếp với brand nhà (sáng thay tối, teal thay tím).

## 2. Hallmark — audit trước + deal + redesign + sweep

### 2.1. Audit trước (`sloplint --before`, chạy tĩnh, không cần trình duyệt)

Lệnh (từ thư mục thử nghiệm):

```bash
node <skill>/scripts/sloplint.mjs wwwroot --genre modern-minimal --scope app --before
```

**Trước: 9 FAIL, 6 REFLEX, 6 WARN** (ghi vào `.hallmark/before.txt` + `.hallmark/before.json`; record: 0 link, 0 field, 0 handler, 0 test hook, 2 script hook):

- FAIL 19 — dấu "—" trong copy (`<title>`).
- FAIL 34 — thiếu `overflow-x: clip` trên html/body.
- FAIL 39a — nút disabled chỉ dùng opacity.
- FAIL 48 x4 — màu literal ngoài token (`.chip.sample`: `#F59E0B`, `#0F1117`).
- FAIL 63 x2 — chuỗi meta nối bằng dấu "·" ("Tất cả · Tất cả · 4 tuần qua" x2).
- REFLEX 24b x5 — `.chip` padding/margin lệch thang 4px.
- REFLEX 26b — không có style `:active` ở đâu.
- WARN 41 x2 — `.task-card`/`.dash-card` nền tối nhưng không ghi màu chữ.
- WARN F6 x2 — số hiển thị (`.stat .num`, `.big-num`) không có tabular figures.
- WARN F7 — 9 selector dùng chung 1 công thức hộp.
- WARN F23 — thiếu meta description.

**Đọc 4 dòng (theo redesign.md):** (1) Màn này để thợ xem việc hôm nay và cập nhật (bắt đầu/hoàn thành/chụp ảnh), 1 cột trên điện thoại. (2) Được và giữ: bố cục 1 cột, mục bấm 48px, token dark, focus nhìn thấy được, nhãn có chữ kèm màu. (3) Đọc như đồ tạo sẵn: chuỗi meta nối dấu "·", dấu "—" trong tiêu đề, màu literal trong chip MẪU, 9 control cùng 1 công thức hộp, không có `overflow-x: clip`. (4) Hỏng: disabled chỉ opacity, không có `:active`, thẻ tối không ghi màu chữ.

### 2.2. Deal theme (exit 0)

```bash
node <skill>/scripts/theme.mjs deal --genre modern-minimal --prompt "phone task list for construction workers to see today's jobs and update them" --log .hallmark/log.json
```

3 theme (chọn 1, nói rõ lý do):

1. **Blueprint** — mid/geometric-sans/neutral, giấy xanh Prussian + chữ trắng + mono đo đạc, ảnh cyanotype. Không chọn: nền mid sáng lệch brand tối; chữ hoa (label hoa bị Floor cấm).
2. **Vantage** — dark/grotesk-sans/chromatic-lime, nền xanh-đen + 1 tín hiệu lime. Không chọn: lime làm tín hiệu chính sẽ thay tím thương hiệu.
3. **Console (CHỌN, 3/3)** — dark/grotesk-sans/chromatic-amber: nền graphite 3 bước sáng, chữ nhạt, panel hairline cắt từ 1 bề mặt, Host Grotesk 500 + Atkinson Hyperlegible Mono cho số đo, amber cho người, xanh dương lạnh cho thiết bị. Chọn vì: dark khớp brand tối; 3 bước nền khớp đúng 3 mức bg/card/border nhà mình; hairline panel khớp thẻ hiện có; mono cho số đo khớp màn số liệu.

Đã đọc `references/themes/console.md` đầy đủ trước khi scaffold.

### 2.3. Scaffold + redesign (full depth, app screen)

```bash
node <skill>/scripts/theme.mjs scaffold console --dealt "3/3, seed phone-task-list-construction-8056·1c2ef0cb·2026-12-08·r0" --redesign full --scope app --dir wwwroot
```

Scaffold viết `wwwroot/tokens.css` (token Console + thang chung) và `wwwroot/base.css` (luật Floor: `overflow-x: clip`, `:focus-visible`, reduced-motion, `.num` tabular). Không sửa 2 file này (file của skill).

**Picks block (Hallmark):**

```markdown
**Hallmark · v2.0.0**
- **Redesign** · full · 1 app screen (todayView + 6 màn con trong cùng wwwroot)
- **Before** · Floor 9 FAIL · Reflex 6 · Warn 6 · màn tối dùng token nhưng copy còn dấu "—"/"·", chip MẪU dùng màu literal, disabled chỉ opacity
- **Keeps** · mọi link/field/handler (0 link, 0 field, 0 handler, 2 script hook — giữ đủ 2/2) · tím thương hiệu #7C3AED · mọi nội dung/số liệu · bố cục 1 cột
- **Files** · edit: wwwroot/styles.css, wwwroot/index.html, wwwroot/app.js · create: wwwroot/tokens.css, wwwroot/base.css · delete: none
- **Shape** · app screen, không có hero stage/review (theo redesign.md § Full depth on an app screen)
- **Theme** · Console, dealt 3/3 (graphite, Host Grotesk 500, Atkinson Hyperlegible Mono cho số đo) · clears Blueprint (nền mid) và Vantage (lime thay tím)
- **Chrome** · nav: tabs giữ, tab đang chọn lên tint cool (theo theme: chosen pair on the cool tint) · footer: none
- **Hero** · none (app screen)
- **Signature** · số quá hạn, set lớn bằng mặt mono (the reading)
- **Sections** · stats (readings) · task list (trail) · dashboard/inventory/quotes/contracts/gantt (giữ nguyên cấu trúc, đổi system)
- **Material** · real: mọi số/chữ trên màn là dữ liệu thật của app · pictures: none (màn không có ảnh) · absent: logo, quote, metric bịa
- **Sweep** · sloplint --kept: clean 0/0/0 · render tier: not run (no puppeteer-core)
```

**Thay đổi chính trong bản Hallmark** (`styles.css` 141 dòng đổi, `app.js` 170 dòng đổi, `index.html` đổi):

- **Token:** `:root` cũ ánh xạ sang token Console (`--bg`→paper, `--card`→paper-2, `--border`→rule, `--text`→ink, `--sub`→muted). **Tím `#7C3AED` giữ nguyên** (brand, ở mọi độ sâu — theo redesign.md; tím phẳng không phải gradient tím-xanh nên không vi phạm Floor). `--cyan`→cool, `--red`→bad, `--green`→ok, `--yellow`→accent (amber). Amber dùng cho tín hiệu chờ/lệch trên màn này (chờ nghiệm thu, tồn thấp, chờ quá 3 ngày); nghĩa "người" của theme không có phần tử nào trên màn này nên không dùng — đã ghi chú trong file.
- **Tương phản đã tính lại (oklch→sRGB, công thức WCAG):** ink 16,53:1, muted 7,43:1 trên paper; cool 8,64:1, ok 8,74:1, bad 6,15:1, accent 10,0:1 trên paper-2; trắng trên tím 5,7:1; chữ trên tint mềm: cool 6,86:1, ok 7,93:1, bad 5,69:1, accent 8,0:1. **Tất cả ≥4,5:1.** (Lưu ý: tím làm CHỮ trên nền tối chỉ 3,11:1 — nhưng tím không bao giờ làm chữ trong thiết kế này, chỉ làm nền nút/viền; stamp ghi "contrast: pass" đúng cho chữ như đã thiết kế.)
- **Số đo thành readings:** `.stat .num`, `.big-num`, `.bar-value`, `.prog-pct` dùng mặt mono (fallback ui-monospace, không chèn Google Fonts) + `tabular-nums slashed-zero`, weight 500 (theme cấm 700 cho display).
- **Chip theo đúng mẫu theme:** 1px rule + tint mềm theo nghĩa (Đang làm cool-soft, Chờ nghiệm thu accent-soft, Hoàn thành ok-soft, Nguy cấp bad-soft), radius 4px, padding/margin về thang 4px. Chip MẪU: nền accent + chữ accent-ink (10,64:1) — amber ở đây nghĩa là "lệch khỏi dữ liệu thật", khớp nghĩa "deviation" của theme.
- **Sửa hết 9 FAIL + 6 REFLEX:** stamp Hallmark dòng 1 + `@import` tokens/base; `overflow-x: clip` (từ base.css); disabled 3 kênh (nền paper-3 + chữ muted + `cursor:not-allowed`, bỏ opacity); `:active`/`:hover` cho nút + hàng bấm; thẻ tối ghi rõ màu chữ; số hiển thị tabular; meta description; **copy: dấu "—" → ":" hoặc "," , dấu "·" → "," trong toàn bộ copy hiển thị** — cả `index.html` (tiêu đề, save-state, screen-desc, filterSummary) lẫn `app.js` (28 chuỗi template: meta/sub/figcaption/summary — đổi separator, không đổi logic; `node --check` đạt). Không có test nào assert chuỗi đó (đã grep `code/src/` + tests/: chỉ có comment + `WebApi.cs:200` dùng cùng format — code server không đụng).
- **Khoảng cách về token:** 55 khai báo padding/margin/gap đổi sang `var(--space-*)` (2/4/8/12/16/24/96px); 6px→8px, 10px→12px (về thang 4px); 20px giữ (không có token, vẫn trên thang 4px).
- **Vary theo vai (F7):** thẻ việc/dashboard radius 10px + paper-2; ô thống kê radius 6px + paper-2 (sau vòng sweep 2 đã tách khỏi nhóm input); input/select radius 6px + nền paper-3 (đúng luật theme: "Inputs sit on paper-3"); ảnh radius 10px; nút chính tím, tab chọn tint cool.
- **Không đổi:** bố cục 1 cột, 7 tab, thứ tự các màn, mọi id/handler/selector mà `app.js` đọc, mọi số liệu/nội dung.

### 2.4. Sweep (`--kept`, tĩnh)

```bash
node <skill>/scripts/sloplint.mjs wwwroot --genre modern-minimal --scope app --kept
```

- Vòng 1: **11 FAIL, 3 REFLEX, 1 WARN** — 9 FAIL cũ hết, nhưng scaffold kéo theo FAIL mới: 24a (mọi khoảng cách thô phải dùng token `--space-*` vì tokens.css đã có thang) + 48 (`#fff` ở nút chính, `rgba(0,0,0,.5)` ở drawer-backdrop) + 24b (10px, gap 6px) + F7 còn 6 selector.
- Vòng 2 (sau khi sửa): **0 FAIL, 0 REFLEX, 1 WARN** (F7 còn 6 — đã tách `.stat` ra khỏi nhóm input).
- Vòng 3 (sau khi đổi nền `.stat` về paper-2): **`sloplint: clean. 0 FAIL, 0 REFLEX, 0 WARN across 4 file(s).`** (exit 0)
- **`kept: script hooks 2/2; before 9 FAIL, 6 REFLEX, now 0 FAIL, 0 REFLEX`** — không mất wiring nào.
- **Render tier: not run** — "no puppeteer-core found locally, globally or via HALLMARK_PUPPETEER" (skill không kèm dependency; không cài thêm ngoài phạm vi kiểm tra). Không có ảnh chụp before/after, không có `.hallmark/compare.html` (cần render tier).
- **Finish review (gates.md §6, fresh context): chưa chạy** — không có reviewer ngữ cảnh mới trong thử này; Kiểm thử độc lập xem bằng mắt trên điện thoại thật sẽ là bước tương đương.

## 3. So sánh trên cùng màn Việc hôm nay

|  | Taste | Hallmark |
|---|---|---|
| Vai trong skill | Builder/deal (art direction) + checker/gate | Builder/redesign + cổng kiểm tra (Floor/Reflex/Finish) |
| Deal | 3 palette + 3 cặp font; lấy đầu: cool-white-slate + Urbanist | 3 theme; chọn Console 3/3 (dark, graphite, mono số đo) |
| Đổi lớn nhất | Nền tối → nền sáng; tím → teal | Giữ nền tối + tím; hệ token Console + chip tint mềm + số mono |
| Brand | **Mất tím, đổi sáng** (xung đột brand) | **Giữ tím + tối** (đúng luật brand của redesign) |
| Số kiểm chứng | copy-lint 0 FAIL/1 WARN; consistency/check/gate **không chạy được** (Chrome) | sloplint **chạy đủ, tĩnh**: 9F/6R/6W → **0/0/0**, kept 2/2 |
| Trình duyệt thật | Cần Chrome (consistency/check/gate/shoot/perf) — **chưa chứng minh được** | Render tier cần puppeteer-core — **not run**; phần tĩnh chứng minh được |
| Cái bắt được | Palette lệch brand (phát hiện bằng tính tương phản tay) | 9 FAIL thật (dash/dot/literal/disabled/overflow) + 6 Reflex |
| Cái chưa bắt được | Layout/overflow/tap-size ở 390/320 (cần check.mjs) | Render (tương phản thực tế, vỡ layout, tap-size) |
| File đổi | chỉ `styles.css` (22 dòng) | `styles.css` (141) + `index.html` + `app.js` (170) + tokens/base.css |
| Phù hợp làm | Deal cho màn MỚI (greenfield) | Cổng kiểm tra đứng + redesign giữ brand |

**Điểm đồng ý giữa các bên:** cả 3 công cụ độc lập (Impeccable detector việc 65, Unslop việc 64, Hallmark) đều bắt pattern **viền trên 4px màu trên thẻ bo tròn** — Taste cũng bỏ nó trong bản redesign. Đây là điểm slop thật của màn gốc, không phải ý thích của 1 tool.

## 4. Đề xuất giữ 1 builder + 1 cổng chống slop

**Đề xuất (chờ Giám đốc/Chủ tịch quyết, chưa phải quyết định):**

1. **Giữ Hallmark làm cổng kiểm tra đứng (gate) cho Web:** `sloplint` tĩnh chạy được ngay trên VM/CI, không cần trình duyệt, không cần key; before/kept khớp đúng quy trình đội (ghi trước/sau, fail nếu mất wiring); bản redesign của nó **chứng minh được bằng số** (9F/6R/6W → 0/0/0, kept 2/2) và **giữ brand**. Đề nghị: chạy `sloplint` tĩnh trong CI ở chế độ report-only trước, rồi chuyển cổng cứng khi baseline sạch (giống đề xuất Impeccable việc 65).
2. **Giữ Taste làm nguồn deal cho màn MỚI, không làm chuẩn đứng cho màn đã có brand:** deal palette/type của Taste là art direction mạnh nhất bộ (đúng đánh giá), nhưng áp nguyên deal lên màn đã khóa brand sẽ đổi sáng + mất tím — chỉ dùng khi Chủ tịch quyết đổi brand hoặc làm màn mới chưa có brand. Phần kiểm tra trình duyệt của Taste (consistency/check/gate) chỉ tin được sau khi chạy được trên máy có Chrome thật.
3. **Về màn Việc hôm nay này: giữ bản Hallmark** (brand nguyên vẹn + lỗi thật đã sửa + gate sạch). Bản Taste giữ lại làm **phương án nền sáng** để Chủ tịch xem khi muốn đổi theme sáng — không gộp vào app khi chưa có quyết.
4. **Unslop (việc 64) không phải builder cạnh tranh:** nó là fixer từng pass trên màn gốc; vai của nó là sửa tay, còn Hallmark là cổng kiểm tra, Taste là deal. Nếu phải giữ đúng 1 cổng chống slop duy nhất thì giữ **Hallmark** (tự động, chạy được trong CI, có before/kept); Unslop giữ lại làm phương pháp sửa tay khi cần.

## 5. Tệp + lệnh đã chạy (để Kiểm thử độc lập chạy lại)

**Taste** (thư mục `thu-nghiem-taste/`; bằng chứng: `deal-output.txt`, `css-output.txt`, `gate-arm.txt`, `copy-lint.txt`, `consistency.txt`, `gate.txt`):

```bash
node <skill>/scripts/start.mjs deal --page software --trade saas --history .taste-skill/history.json
node <skill>/scripts/start.mjs css --page software --palette cool-white-slate --type urbanist --radius soft --history .taste-skill/history.json
node <skill>/scripts/gate.mjs --start wwwroot/index.html --kind software --category "construction task tracking" --primary "Bắt đầu việc"
node <skill>/scripts/copy-lint.mjs wwwroot/index.html --kind software
CHROME_PATH=/opt/meta-chromium/chrome node <skill>/scripts/consistency.mjs wwwroot/index.html --widths 1440,1024,820,768,390 --rhythm-widths 1440,820,768,390 --profile .taste-skill/chrome-check --page software --category "construction task tracking" --primary "Bắt đầu việc"
CHROME_PATH=/opt/meta-chromium/chrome node <skill>/scripts/gate.mjs wwwroot/index.html
```

**Hallmark** (thư mục `thu-nghiem-hallmark/`; bằng chứng: `theme-deal.txt`, `scaffold.txt`, `sloplint-before.txt`, `sloplint-kept.txt`, `sloplint-kept2.txt`, `sloplint-kept3.txt`, `sloplint-render.txt`, `.hallmark/before.{txt,json}`, `.hallmark/log.json`):

```bash
node <skill>/scripts/sloplint.mjs wwwroot --genre modern-minimal --scope app --before
node <skill>/scripts/theme.mjs deal --genre modern-minimal --prompt "phone task list for construction workers to see today's jobs and update them" --log .hallmark/log.json
node <skill>/scripts/theme.mjs scaffold console --dealt "3/3, seed phone-task-list-construction-8056·1c2ef0cb·2026-12-08·r0" --redesign full --scope app --dir wwwroot
node <skill>/scripts/theme.mjs log --entry '{...}' --log .hallmark/log.json
node <skill>/scripts/sloplint.mjs wwwroot --genre modern-minimal --scope app --kept            # x3 (sau mỗi vòng sửa)
CHROME_PATH=/opt/meta-chromium/chrome node <skill>/scripts/sloplint.mjs wwwroot --genre modern-minimal --scope app --kept --render  # render tier not run
```

**Cho Kiểm thử độc lập:** (1) chạy lại `sloplint --kept` trên bản sao Hallmark (phải ra clean 0/0/0) + `node --check` trên `app.js` 2 bản sao; (2) mở 2 bản sao trên điện thoại thật xem bằng mắt ở 360px (nhất là tab 7 mục xuống 2 hàng, chip tint mềm, số mono, nút disabled 3 kênh); (3) chạy Taste `consistency` + `gate` trên máy có Chrome thật để có verdict thật cho bản Taste; (4) xác nhận code đang ship không đổi (diff 2 bản sao chỉ đúng file đã nêu; code gốc không có file mới).

## 6. Quyết định của Giám đốc (đã quyết, ghi theo tin Giám đốc sau khi kiểm chứng trên đĩa)

Giám đốc đã tự kiểm chứng: bản Taste chỉ đổi `styles.css` đúng 22 dòng, `index.html`/`app.js` giống hệt gốc; bản Hallmark chỉ đổi `styles.css` + `index.html` + `app.js` và thêm `tokens.css`/`base.css`; `node --check` đạt cả 2 `app.js`; chạy lại `sloplint --kept` trên bản Hallmark: clean 0 FAIL, 0 REFLEX, 0 WARN, kept 2/2, exit 0 — khớp báo cáo.

1. **Giữ Hallmark làm cổng chống slop đứng cho Web** (sloplint tĩnh chạy được trên VM/CI, chứng minh bằng số, giữ brand). Render tier + finish review **vẫn chưa chứng minh được** (thiếu puppeteer-core, chưa có reviewer ngữ cảnh mới) — ghi rõ là chưa xong, không coi là đã xong.
2. **Builder chuẩn cho màn đã có brand là Hallmark; Taste giữ làm nguồn deal cho màn MỚI** (deal mạnh nhất bộ), KHÔNG làm chuẩn đứng (áp nguyên deal sẽ đổi sáng + mất tím).
3. **Màn Việc hôm nay giữ bản Hallmark** (chờ Kiểm thử độc lập kiểm tra); bản Taste giữ lại làm phương án nền sáng để Chủ tịch xem khi muốn đổi theme — **KHÔNG gộp vào app khi chưa có quyết**.
4. **Unslop là fixer tay, không phải cổng.** Về Impeccable detect: cổng chống slop duy nhất là Hallmark; Impeccable detect giữ làm kiểm tra rule tự động trong CI (chờ việc 70 cho URL scan + tab Security), không phải cổng thiết kế thứ hai.
5. Vòng polish sau này (chưa giao việc): gộp bản Hallmark + 2 sửa P1-1/P1-2 của Unslop. **Không áp bản Unslop lên code đang ship lúc này.**
