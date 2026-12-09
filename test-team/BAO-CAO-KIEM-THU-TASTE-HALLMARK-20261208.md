# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Kiểm tra 2 bản sao Taste vs Hallmark (màn "Việc hôm nay" Web)

> **Kết luận: các số liệu của bản thử đều ĐÚNG khi kiểm lại — nhưng bản Hallmark có 1 lỗi chặn việc áp dụng thật (F-H1).**
> **Ngày kiểm thử:** 08/12/2026 (chiều, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Nguồn:** `THU-NGHIEM-taste-vs-hallmark.md` §5 (việc bản đồ id 63) + quyết của Giám đốc đã có: Hallmark = cổng chống slop đứng cho Web, Taste = nguồn deal cho màn mới, màn Việc hôm nay giữ bản Hallmark.
> **Bản kiểm:** `thu-nghiem-taste/wwwroot/` và `thu-nghiem-hallmark/wwwroot/` (màn S0, todayView). Chỉ kiểm tra — không sửa code, không đụng code đang ship.
> **Không sửa code.**

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Chạy lại `sloplint --kept` trên bản Hallmark | **PASS** — clean 0 FAIL / 0 REFLEX / 0 WARN, exit 0, kept script hooks 2/2 (khớp đúng vòng 3 đã báo) |
| `node --check` app.js 2 bản sao | **PASS** — cả 2 đều đạt |
| Diff 2 bản sao với code đang ship | **PASS** — Taste chỉ đổi `styles.css` (đúng như báo cáo); Hallmark đúng `styles.css` + `index.html` + `app.js` đổi và `tokens.css`/`base.css` mới (đúng như báo cáo) |
| Tương phản Taste (11 số) | **PASS** — tính lại khớp hết (ink 12,93 / muted 5,22 / trắng trên teal 5,49 / đỏ sáng 5,64 / vàng sáng 6,18 / cyan sáng 4,67 / xanh lá sáng 6,22 / 4 màu tối gốc rớt 3,28–1,87) |
| Tương phản Hallmark (13 số) | **PASS** — tính lại khớp hết bằng chuyển oklch→sRGB (ink 16,53 / muted 7,43 / cool 8,64 / ok 8,74 / bad 6,15 / accent 10,0 / 4 tint mềm 6,86–8,0 / accent-ink trên accent 10,64 / trắng trên tím 5,7 / tím làm chữ trên paper-2 3,11) |
| Các điểm Hallmark đã sửa (grep) | **PASS** — có `@import` tokens/base, `overflow-x: clip`, `:active` nhiều chỗ, disabled 3 kênh (nền + chữ + `cursor:not-allowed`), `tabular-nums`; dấu "·" hết sạch (0, bản gốc có 35); tím không bao giờ làm màu chữ (grep 0) |
| Chạy thật 2 bản sao trên server test (jsdom, 360px) | **Taste PASS** — render đúng thiết kế (nền sáng, nút teal, số đỏ sáng), S0 đủ 8 việc, bấm "Bắt đầu" đổi Mới 2→1 / Đang làm 4→5, 0 lỗi JS. **Hallmark: F-H1** — xem §2.5 |
| Xem bằng mắt trên điện thoại thật ở 360px | **CHƯA KIỂM CHỨNG** — không làm được trên VM (xem §3) |
| Chạy Taste `consistency` + `gate` trên máy có Chrome thật | **CHƯA KIỂM CHỨNG** — không làm được trên VM (xem §3) |
| Code đang ship không đổi | **PASS** — diff 2 bản sao chỉ đúng file đã nêu; file gốc không có file mới |
| **Kết luận** | **ĐẠT CÓ ĐIỀU KIỆN** — mọi số liệu bản thử đều đúng; quyết giữ Hallmark làm cổng + Taste làm nguồn deal vẫn đứng được. Nhưng **F-H1 chặn việc áp bản Hallmark lên app thật** cho tới khi sửa xong (xem §2.5). Cổng `sloplint` tĩnh không bị ảnh hưởng (nó đọc file, không cần server chạy). |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 `sloplint --kept` chạy lại — PASS

Lệnh (từ `thu-nghiem-hallmark/`, đúng script đã qua kiểm tra an toàn):

```bash
node ~/workspace/nghien-cuu-repo/hallmark/skills/hallmark/scripts/sloplint.mjs wwwroot --genre modern-minimal --scope app --kept
```

Kết quả: `sloplint: clean. 0 FAIL, 0 REFLEX, 0 WARN across 4 file(s).` — `kept: script hooks 2/2; before 9 FAIL, 6 REFLEX, now 0 FAIL, 0 REFLEX`, exit 0. Khớp đúng file `sloplint-kept3.txt` của đội. Log: `test-team/evidence/taste-hallmark/sloplint-kept-rerun-20261208.log`.

Lưu ý nhỏ (không chặn): file `sloplint-kept.json` trên đĩa vẫn là kết quả vòng 1 (11 FAIL, 3 REFLEX, 1 WARN) — file này cũ, không phải kết quả cuối; kết quả cuối nằm ở `sloplint-kept3.txt` + lần chạy lại này. Nên đổi tên/xóa để khỏi nhầm khi đối chiếu sau.

### 2.2 `node --check` — PASS

`node --check` đạt cho cả `thu-nghiem-taste/wwwroot/app.js` và `thu-nghiem-hallmark/wwwroot/app.js`.

### 2.3 Diff với code đang ship — PASS

- **Taste:** chỉ `styles.css` khác với bản gốc (nền sáng `#f7f9fa`, teal `#0d7480` thay tím, màu trạng thái bản sáng, bỏ viền trên 4px ô thống kê). `index.html`/`app.js` giống hệt gốc. Có thêm 1 thư mục rỗng `.taste-skill/consistency/` nằm trong `wwwroot` của bản sao (thư mục tạm của skill, không có file trong đó; history thật nằm ở `thu-nghiem-taste/.taste-skill/history.json`) — vô hại, nhưng nếu sau này áp bản sao thì nên xóa thư mục rỗng này đi cho sạch.
- **Hallmark:** `styles.css` (133 dòng) + `index.html` + `app.js` (810 dòng) đổi, thêm `tokens.css` + `base.css`. Đúng như báo cáo. Không thêm file nào khác.

### 2.4 Tương phản tính lại — PASS (24/24 số)

- **Taste (11 số, công thức WCAG từ mã hex thật):** ink 12,93 / muted 5,22 / trắng trên teal 5,49 / đỏ sáng 5,64 / vàng sáng 6,18 / cyan sáng 4,67 / xanh lá sáng 6,22 — tất cả ≥4,5:1. 4 màu tối gốc trên nền sáng rớt đúng như báo cáo: đỏ 3,28 / vàng 1,87 / cyan 2,12 / xanh lá 1,99 (vàng 1,87 gần như không đọc được — phát hiện này đúng và quan trọng, đội đã chỉnh sang bản sáng).
- **Hallmark (13 số, chuyển oklch→sRGB rồi công thức WCAG):** ink 16,53 / muted 7,43 trên paper; cool 8,64 / ok 8,74 / bad 6,15 / accent 10,0 trên paper-2; cool 6,86 / ok 7,93 / bad 5,69 / accent 8,0 trên tint mềm; accent-ink trên accent (chip MẪU) 10,64; trắng trên tím 5,7. Tất cả ≥4,5:1. Số tím làm chữ 3,11:1 tính lại khớp khi lấy nền paper-2 (thẻ) — trên nền paper thì là 3,35:1; cả 2 đều dưới 4,5:1 nên kết luận "tím không làm chữ" vẫn đúng. Grep xác nhận: tím (`--purple`/`#7C3AED`) không xuất hiện ở vị trí màu chữ nào trong `styles.css` Hallmark — chỉ làm nền nút/viền.

### 2.5 F-H1 (CHẶN ÁP DỤNG) — Bản Hallmark không chạy được trên server thật của app

**Phát hiện:** `styles.css` của Hallmark mở đầu bằng:

```css
@import url("./tokens.css");
@import url("./base.css");
```

Nhưng `WebApi.cs` của app (dòng 80–82) chỉ phục vụ file tĩnh theo danh sách trắng đúng 3 file: `/`, `/index.html`, `/app.js`, `/styles.css`. **`tokens.css` và `base.css` trả về 404** — đã kiểm bằng curl trực tiếp trên server test chạy đúng code WebApi thật.

**Hậu quả (đã đo bằng computed style thật trên bản render):** mọi token `--color-*` / `--space-*` đều không xác định → mọi thuộc tính dùng `var()` đều vô hiệu:

| Thuộc tính (bản Hallmark render thật) | Giá trị đo được | Thiết kế mong muốn |
|---|---|---|
| `body` background | `rgba(0,0,0,0)` (trong suốt) | paper graphite |
| `body` color | `rgb(0,0,0)` (đen mặc định) | ink nhạt |
| `.task-card` background | trong suốt, không viền | paper-2 + viền hairline |
| `button.primary` background | tím `#7C3AED` (vì `--purple` là hex, không qua token) | tím — đúng màu nhưng… |
| `button.primary` color | đen (chữ `var(--color-ink)` vô hiệu) | trắng/ink nhạt |

jsdom cũng báo rõ: `Could not load link: "http://localhost:18088/tokens.css"` và `base.css`. Chức năng thì vẫn sống (JS không đụng token: S0 tải đủ 8 việc, bấm "Bắt đầu" đổi trạng thái, 0 lỗi JS) — **chỉ giao diện sụp đổ**, nhưng sụp đổ toàn bộ: chữ đen trên nền mặc định, thẻ không nền/không viền, số mono không áp (font về system-ui), chip tint mềm không áp.

**Vì sao bản thử không bắt được:** đội chỉ chạy `sloplint` tĩnh (đọc file, không cần server) và không render bản Hallmark qua đúng WebApi của app. Render tier của Hallmark cũng chưa chạy (thiếu puppeteer-core) nên không có bước nào mở trang thật.

**Cách sửa (đề xuất, chưa làm — cần Giám đốc/Đội Code quyết):** một trong hai hướng — (a) mở rộng danh sách trắng trong `WebApi.cs` để phục vụ thêm `tokens.css`/`base.css` (đổi code server đang ship, cần kiểm thử lại vòng Web); hoặc (b) nhúng toàn bộ nội dung `tokens.css` + `base.css` vào trong `styles.css` (không đổi server, giữ đúng danh sách trắng hiện tại). Hướng (b) ít rủi ro hơn cho app đang chạy. Tới khi sửa xong và kiểm lại bằng render thật, **không áp bản Hallmark lên app**.

**Phạm vi ảnh hưởng:** chỉ việc áp bản redesign Hallmark lên app. Quyết giữ Hallmark làm **cổng kiểm tra đứng** (`sloplint` tĩnh) không bị ảnh hưởng — cổng này đọc file trực tiếp, không qua server, đã chứng minh chạy được (0/0/0, exit 0).

### 2.6 Chạy thật 2 bản sao — Taste PASS, Hallmark chức năng PASS / giao diện F-H1

Server test: WebApi + DB tạm đợt mẫu V1.1, bản Taste cổng 18087, bản Hallmark cổng 18088, jsdom viewport 360×800. Log: `test-team/evidence/taste-hallmark/jsdom-render-360-20261208.log`.

- **Taste:** S0 tải đủ 8 việc, 0 lỗi JS; computed style đúng thiết kế (nền `#f7f9fa`, chữ `#1f3038`, thẻ `#ecf0f2`, nút chính teal `#0d7480` chữ trắng, số quá hạn đỏ sáng `#B91C1C`). Bấm "Bắt đầu" trên DB mới: việc Mới 2→1, Đang làm 4→5, 0 lỗi JS — nút hoạt động thật.
- **Hallmark:** S0 tải đủ 8 việc, 0 lỗi JS; bấm "Bắt đầu" đổi trạng thái thật (nút Bắt đầu biến mất sau khi bấm — việc đã sang Đang làm). Nhưng giao diện sụp như §2.5 (F-H1).
- Ghi chú về lần kiểm Taste đầu: lượt bấm đầu cho kết quả khó đọc vì 2 server dùng chung 1 DB tạm (việc Mới còn lại sau lượt Hallmark) — đã chạy lại trên DB mới sạch và đo bằng API trực tiếp (`/api/tasks?status=0` và `?status=1` trước/sau), kết quả rõ ràng như trên. Lỗi là do cách kiểm của phòng, không phải do bản sao.

### 2.7 Dấu "—" / "·" trong bản Hallmark — PASS với 1 đính chính nhỏ

- Dấu "·": **0** trong cả `index.html` lẫn `app.js` Hallmark (bản gốc có 3 + 32) — đã đổi hết sang "," đúng như báo cáo.
- Dấu "—": còn **3** trong `app.js` Hallmark (bản gốc có 14 + 63). Cả 3 đều không phải copy kiểu FAIL 19 đã bắt: 1 cái nằm trong comment code (dòng 26), 2 cái là ký tự giữ chỗ "chưa có ngày ký" (`'—'` trong dòng meta hợp đồng, dòng 735/751). `sloplint --kept` không bắt 3 chỗ này và chạy clean. Câu "đổi trong toàn bộ copy hiển thị" trong báo cáo hơi quá — chính xác là: đổi hết dấu "—" trong copy hiển thị **trừ ký tự giữ chỗ "chưa có giá trị"**. Không phải lỗi; ghi rõ để khỏi nhầm khi đối chiếu.

### 2.8 Tab 7 mục ở 360px — chỉ kiểm ở mức CSS

Cả 2 bản sao đều giữ `.tabs { flex-wrap:wrap }` như bản gốc (Hallmark đổi sang token, Taste giữ nguyên số) — 7 tab xuống 2 hàng trên màn hẹp, không tràn ngang, không cần vuốt. Kết luận này suy từ CSS; chưa nhìn bằng mắt trên máy thật (xem §3).

## 3. Chưa kiểm chứng

- **Xem bằng mắt trên điện thoại thật ở 360px (cả 2 bản): CHƯA.** Không làm được trên VM: Chromium local từ chối khởi động (chính sách WebGL của Hatch); đường cài Playwright để chụp ảnh thật thì thẻ phê duyệt tải Chromium đã hết hạn và Giám đốc đã quyết không phê duyệt lại; đo qua trình duyệt đám mây cũng không làm được — cả 2 lần thử đều bị chặn vì chính sách tổ chức không cho mở muse.ai (đã ghi trong báo cáo Unslop, việc 66). Để dành máy thật của Chủ tịch.
- **Chạy Taste `consistency` + `gate` trên máy có Chrome thật: CHƯA.** Cùng lý do trên — trên VM này `consistency.mjs`/`check.mjs` đều lỗi "Chrome did not start", gate kết `GATE: ERROR` (đã ghi trong bản thử). Cần máy có Chrome thật (máy Windows của Chủ tịch hoặc runner CI) mới có verdict thật cho bản Taste.
- Render tier của Hallmark (`--render`, cần puppeteer-core): chưa chạy — không có puppeteer-core trên VM, không cài thêm ngoài phạm vi kiểm tra đã duyệt.

## 4. Đề nghị

1. **Giữ quyết của Giám đốc:** Hallmark làm cổng chống slop đứng (sloplint tĩnh đã chứng minh chạy được, 0/0/0, kept 2/2); Taste làm nguồn deal cho màn mới. Quyết này vẫn đứng được sau kiểm lại.
2. **F-H1 phải sửa trước khi áp bản Hallmark lên app:** chọn hướng (a) mở danh sách trắng WebApi hoặc (b) nhúng tokens/base vào styles.css (phòng đề nghị hướng b vì ít rủi ro), rồi kiểm lại bằng render thật qua đúng WebApi trước khi áp.
3. **Không áp bản Taste lên màn đã có brand** (nền sáng + teal thay tím) khi chưa có quyết đổi brand — giữ làm phương án nền sáng.
4. Dọn file `sloplint-kept.json` cũ (vòng 1) và thư mục rỗng `.taste-skill/consistency/` trong bản sao Taste để khỏi nhầm khi đối chiếu sau.
5. Khi Chủ tịch test máy thật: mở 2 bản sao ở 360px xem bằng mắt (tab 2 hàng, chip tint mềm Hallmark, số mono, nút disabled 3 kênh, nền sáng Taste) và chạy Taste consistency/gate trên máy có Chrome thật nếu muốn verdict đầy đủ cho bản Taste.

## 5. Bằng chứng kèm theo

- `test-team/evidence/taste-hallmark/sloplint-kept-rerun-20261208.log` — chạy lại `sloplint --kept`: clean 0/0/0, exit 0.
- `test-team/evidence/taste-hallmark/jsdom-render-360-20261208.log` — render + bấm thật 2 bản sao ở 360px (gồm cả lần đo lại nút Bắt đầu trên DB mới).
- `test-team/evidence/taste-hallmark/TasteHallmarkProbe.csproj` + `Program.cs` — probe server dùng cho lượt chạy (WebApi + DB tạm đợt mẫu, Taste 18087 / Hallmark 18088; đã tắt).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 08/12/2026.*
