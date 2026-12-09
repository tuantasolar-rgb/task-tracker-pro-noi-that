# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Kiểm lại bản Hallmark đã sửa F-H1

> **Kết luận: ĐẠT — F-H1 đã hết, bản Hallmark render đúng thiết kế qua đúng WebApi của app.**
> **Ngày kiểm thử:** 08/12/2026 (chiều, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Nguồn:** `SUA-F-H1-hallmark.md` (việc 73, hướng (b) theo quyết của Giám đốc: nhúng toàn bộ `tokens.css` + `base.css` vào `styles.css`, không đổi `WebApi.cs`).
> **Bản kiểm:** `thu-nghiem-hallmark/wwwroot/` sau sửa. Chỉ kiểm tra — không sửa code, không đụng code đang ship.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Sửa F-H1 trên đĩa (kiểm lại độc lập) | **PASS** — `styles.css` 184 dòng, 0 dòng `@import`, ngoặc cân 140/140; khối tokens nhúng (dòng 6–27) == `tokens.css` gốc byte-exact; khối base nhúng (dòng 29–57) == `base.css` gốc byte-exact; thứ tự tokens → base → styles riêng giữ đúng cascade cũ; `index.html`/`app.js` không còn tham chiếu nào tới 2 file (chỉ còn tên file trong 2 comment đánh dấu sửa) |
| Render thật qua đúng WebApi (server test + jsdom, 360px) | **PASS** — body nền paper graphite, chữ ink nhạt, thẻ có nền + viền, nút chính tím chữ ink nhạt, số mono, chip tint mềm (đo bằng computed style thật, xem §2.2) |
| S0 tải đủ 8 việc; bấm "Bắt đầu" đổi trạng thái thật | **PASS** — Mới 2→1, Đang làm 4→5 (đo bằng API trực tiếp), 0 lỗi JS |
| Không còn lỗi "Could not load link" tokens.css/base.css | **PASS** — 0 lần trong log render |
| Chạy lại `sloplint --kept` | **PASS** — clean 0 FAIL / 0 REFLEX / 0 WARN, exit 0, kept script hooks 2/2 |
| `node --check` app.js | **PASS** |
| Code đang ship không đổi | **PASS** — `wwwroot` gốc vẫn đúng 3 file, mtime 07–08/12; diff bản sao chỉ đúng file đã nêu |
| Dọn dẹp kèm theo (việc 73) | **PASS 1/2** — file `sloplint-kept.json` cũ đã xóa thật. **Chưa dọn:** thư mục rỗng `.taste-skill/consistency/` trong bản sao Taste vẫn còn trên đĩa (xem §2.4) |
| Xem bằng mắt trên điện thoại thật ở 360px | **CHƯA KIỂM CHỨNG** — không làm được trên VM (xem §3) |
| **Kết luận** | **ĐẠT — đủ điều kiện để Giám đốc quyết áp bản Hallmark.** |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 Sửa F-H1 trên đĩa — đúng như báo cáo sửa đã ghi

- `styles.css` bản Hallmark: **184 dòng** (133 cũ − 2 dòng import + 22 tokens + 29 base + 2 comment đánh dấu), **0 dòng `@import`**, ngoặc cân **140 mở / 140 đóng**.
- So sánh byte trực tiếp: khối nhúng dòng 6–27 == file `tokens.css` gốc (**True**), khối nhúng dòng 29–57 == file `base.css` gốc (**True**). 2 file gốc vẫn nằm trên đĩa làm tham chiếu, không còn file nào tham chiếu tới chúng (grep `index.html`/`app.js`: 0 kết quả; 2 lần tên file còn lại trong `styles.css` nằm trong comment đánh dấu sửa, không phải tham chiếu tải).
- Thứ tự nhúng tokens → base → styles riêng giữ đúng cascade cũ (rule sau cùng specificity thì thắng — `body` của base vẫn bị rule `body` của styles riêng đè đúng như trước).

### 2.2 Render thật qua đúng WebApi — F-H1 ĐÃ HẾT

Server test: WebApi thật (cùng code `WebApi.cs` đang ship, danh sách trắng chỉ `/`, `/index.html`, `/app.js`, `/styles.css`) + DB tạm đợt mẫu V1.1, bản Hallmark đã sửa trên cổng 18088; mở bằng jsdom (chạy JS thật, fetch thật) ở viewport 360×800. Log: `test-team/evidence/taste-hallmark/jsdom-render-fh1-360-20261208.log`.

Computed style đo được trên bản render thật (jsdom giữ nguyên giá trị oklch, đối chiếu với token trong `tokens.css`):

| Thuộc tính | Trước sửa (việc 71) | Sau sửa (lần này) | Token mong muốn |
|---|---|---|---|
| `body` background | `rgba(0,0,0,0)` (trong suốt) | `oklch(0.17 0.008 250)` | paper — **khớp** (= rgb 13,16,19) |
| `body` color | `rgb(0,0,0)` (đen mặc định) | `oklch(0.95 0.005 250)` | ink — **khớp** (= rgb 236,239,242) |
| `.task-card` background | trong suốt | `oklch(0.21 0.009 250)` | paper-2 — **khớp** (= rgb 21,25,28) |
| `.task-card` border | 0px, không màu | `1px solid oklch(0.31 0.01 250)` | rule — **khớp**, radius 10px |
| `button.primary` background | tím `#7C3AED` (đúng, vì hex không qua token) | `rgb(124,58,237)` = `#7C3AED` | tím thương hiệu — **khớp** |
| `button.primary` color | đen | `oklch(0.95 0.005 250)` (ink nhạt) | chữ trên tím 5,7:1 — **khớp** |
| `.stat .num` font | system-ui (mono không áp) | `Atkinson Hyperlegible Mono, ui-monospace, monospace` | mặt mono số đo — **khớp**, màu `oklch(0.7 0.17 25)` = bad (số quá hạn) |
| `.chip.DangLam` | không nền tint | nền `oklch(0.29 0.05 245)` (cool-soft), chữ `oklch(0.77 0.12 245)` (cool) | chip tint mềm — **khớp** |

Không còn dòng `Could not load link: "...tokens.css"` / `"...base.css"` nào trong log (trước sửa có cả 2). `styles.css` phục vụ 200 qua WebApi.

### 2.3 Chức năng — PASS

- S0 tải đủ **8 việc** (quá hạn 2 + hôm nay 1 + sắp tới 3 + chờ nghiệm thu 2), **0 lỗi JS** trong toàn bộ lượt.
- Bấm "Bắt đầu" trên việc Mới đầu tiên, đo bằng API trực tiếp trước/sau: việc **Mới 2→1, Đang làm 4→5** — đổi trạng thái thật, không chỉ đổi giao diện.

### 2.4 Dọn dẹp kèm theo — 1/2

- **Đã xóa thật:** `thu-nghiem-hallmark/sloplint-kept.json` (file kết quả vòng 1 cũ, 11 FAIL) — `ls` không còn thấy.
- **Chưa dọn (đính chính báo cáo sửa):** thư mục rỗng `.taste-skill/consistency/` **vẫn còn** trong `thu-nghiem-taste/wwwroot/.taste-skill/` (0 file, mtime 07:45). Báo cáo sửa ghi "không có trên đĩa" — kiểm lại bằng `ls -la` thấy vẫn có; đội sửa có lẽ đã kiểm nhầm sang `.taste-skill/` ở gốc thư mục thử (nơi đó đúng là chỉ còn `build.json`, `gate/`, `gate.json`, `history.json` sau khi xóa `chrome-check/`). Đây chỉ là thư mục rỗng vô hại, không ảnh hưởng render hay cổng kiểm tra — ghi rõ để khỏi nhầm, dọn sau cũng được (1 lệnh `rmdir`).

### 2.5 Cổng kiểm tra + code ship — PASS

- Chạy lại `sloplint --kept` (đúng script đã qua kiểm tra an toàn): `sloplint: clean. 0 FAIL, 0 REFLEX, 0 WARN across 4 file(s).`, `kept: script hooks 2/2; before 9 FAIL, 6 REFLEX, now 0 FAIL, 0 REFLEX`, exit 0. Log: `test-team/evidence/taste-hallmark/sloplint-kept-rerun-fh1-20261208.log`.
- `node --check` trên `app.js` bản Hallmark: đạt (app.js không đổi trong vòng sửa này).
- Code đang ship không đổi: `code/src/TaskTrackerPro.Web/wwwroot/` vẫn đúng 3 file (`app.js`, `index.html`, `styles.css`), mtime 07–08/12; `diff -rq` bản sao với bản gốc chỉ đúng các file đã nêu (`styles.css`, `index.html`, `app.js` đổi + `tokens.css`/`base.css` mới làm tham chiếu).

## 3. Chưa kiểm chứng

- **Xem bằng mắt trên điện thoại thật ở 360px: CHƯA.** Không làm được trên VM: Chromium local từ chối khởi động (chính sách WebGL của Hatch); đường cài Playwright thì thẻ phê duyệt tải Chromium đã hết hạn và Giám đốc đã quyết không phê duyệt lại; đo qua trình duyệt đám mây cũng không làm được (cả 2 lần thử đều bị chặn mở muse.ai — đã ghi trong báo cáo Unslop, việc 66). Các số đo trên là computed style thật qua jsdom (chạy JS + CSS thật), không phải nhìn bằng mắt. Để dành máy thật của Chủ tịch.
- Render tier của Hallmark (`--render`, cần puppeteer-core) vẫn chưa chạy — không có puppeteer-core trên VM, không cài thêm ngoài phạm vi kiểm tra đã duyệt.

## 4. Đề nghị

1. **Đủ điều kiện để Giám đốc quyết áp bản Hallmark** — F-H1 đã hết, render thật qua đúng WebApi đúng thiết kế, cổng `sloplint` vẫn clean, code ship không đổi.
2. Dọn nốt thư mục rỗng `.taste-skill/consistency/` trong bản sao Taste khi tiện (không chặn).
3. Khi Chủ tịch test máy thật: mở bản Hallmark ở 360px xem bằng mắt (tab 2 hàng, chip tint mềm, số mono, nút disabled 3 kênh) để đóng mục xem bằng mắt còn mở.

## 5. Bằng chứng kèm theo

- `test-team/evidence/taste-hallmark/jsdom-render-fh1-360-20261208.log` — render thật bản Hallmark đã sửa ở 360px (computed style + bấm "Bắt đầu" đo bằng API).
- `test-team/evidence/taste-hallmark/sloplint-kept-rerun-fh1-20261208.log` — chạy lại `sloplint --kept`: clean 0/0/0, exit 0.
- `test-team/evidence/taste-hallmark/TasteHallmarkProbe.csproj` + `Program.cs` — probe server dùng cho lượt chạy (WebApi + DB tạm đợt mẫu, Hallmark 18088; đã tắt).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 08/12/2026.*
