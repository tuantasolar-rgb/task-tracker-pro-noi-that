# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Vòng polish Web S0 (việc 75)

> **Kết luận: ĐẠT — đủ điều kiện áp vòng polish Web S0.**
> **Ngày kiểm thử:** 08/12/2026 (chiều, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Nguồn:** báo cáo bàn giao việc 75 (Đội Code) + quyết của Giám đốc (áp bản Hallmark đã sửa F-H1 + 2 sửa P1-1/P1-2 của Unslop).
> **Bản kiểm:** `code/src/TaskTrackerPro.Web/wwwroot/` trên đĩa, chưa đẩy main. Chỉ kiểm tra — không sửa code.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Diff wwwroot đang ship với bản Hallmark `thu-nghiem-hallmark/wwwroot/` | **PASS** — đúng 2 sửa P1, không lẫn gì khác (xem §2) |
| `tokens.css`/`base.css` KHÔNG có trong wwwroot đang ship; `index.html` chỉ link `styles.css` | **PASS** — wwwroot đang ship đúng 3 file (`app.js`, `index.html`, `styles.css`); 2 file token chỉ còn trong bản sao thử làm tham chiếu |
| Render thật qua đúng WebApi ở 360px (jsdom) | **PASS** — S0 đủ 8 việc, 3 ô thống kê là DIV, tab Chi tiết mờ khi chưa chọn + hết mờ khi mở chi tiết, chữ đỏ quá hạn đúng token bad, bấm "Bắt đầu" đổi trạng thái thật, 0 lỗi JS (xem §3) |
| Tương phản chữ đỏ quá hạn (tính lại độc lập) | **PASS** — trên nền thẻ **6,15:1**, trên nền trang **6,63:1**, chip critical **5,70:1** (đều ≥ 4,5:1; khớp số Code báo 6,15 / 6,63 / 5,69 — lệch 0,01 ở chip là làm tròn) |
| `sloplint` tĩnh trên wwwroot đang ship | **PASS** — clean **0 FAIL, 0 REFLEX, 0 WARN**, exit 0 |
| `sloplint --kept` | **PASS CÓ GHI CHÚ** — chạy đúng quy trình: 0 FAIL, 0 REFLEX, 1 WARN (xem §4); bản sao thử chạy lại vẫn clean + kept 2/2 |
| `node --check app.js` | **PASS** |
| Không còn chuỗi `F87171` trong wwwroot | **PASS** — grep: 0 kết quả |
| Build WPF | **PASS** — **0 Warning, 0 Error** (lỗi thoáng qua 1 Error của Giám đốc KHÔNG tái hiện — xem §5) |
| SmokeTest | **PASS** — **263/263** |
| DashboardWebProbe | **PASS** — **27/27** |
| Xem bằng mắt trên điện thoại thật | **CHƯA KIỂM CHỨNG** — không làm được trên VM (xem §6) |
| **Kết luận** | **ĐẠT — đủ điều kiện áp vòng polish Web S0.** |

## 2. Diff wwwroot đang ship với bản Hallmark — đúng 2 sửa P1

`diff -r thu-nghiem-hallmark/wwwroot/ code/src/TaskTrackerPro.Web/wwwroot/`:

- **`index.html` (P1-1):** đúng 3 dòng đổi — 3 ô thống kê `<button class="stat red|yellow">` → `<div class="stat red|yellow">`, giữ nguyên class `red`/`yellow` và id `statOverdue`/`statToday`/`statWaiting`. Không đổi gì khác trong file.
- **`app.js` (P1-2):** đúng 3 chỗ thêm — định nghĩa `updateDetailTab()` (toggle class `disabled` trên `#tabDetail` theo `!currentTask`), 1 lần gọi trong `showDetail`, 1 lần gọi cuối file (lúc tải trang, `currentTask` chưa có nên tab mờ ngay từ đầu). Không đổi logic gọi API nào.
- **`styles.css` (P1-2):** đúng 2 dòng thêm — comment đánh dấu + rule `.tabs button.disabled { opacity:.45; }`.
- **Không lẫn gì khác:** không lấy icon SVG, skeleton, đổi thứ tự nút hay chip nền của Unslop (đúng như báo cáo bàn giao); phần Hallmark (tokens/base đã nhúng trong `styles.css`, 184 dòng) giữ nguyên.
- `tokens.css`/`base.css` chỉ còn trong bản sao thử (`thu-nghiem-hallmark/wwwroot/`), **không có** trong wwwroot đang ship; `index.html` chỉ có 1 dòng `<link rel="stylesheet" href="styles.css">`.

## 3. Render thật qua đúng WebApi — PASS

Server test: WebApi thật (cùng code đang ship) + DB tạm đợt mẫu V1.1, wwwroot đang ship trên cổng **18089** (tránh 18083/18084 của SmokeTest theo quy tắc đã ghi vào `AGENTS.md`); mở bằng jsdom ở viewport 360×800. Probe server tại `test-team/evidence/web-s0-polish/ShipWebProbe/` (đã tắt sau khi kiểm). Log: `test-team/evidence/web-s0-polish/jsdom-render-77-360-20261208.log`.

| Hạng mục | Kết quả đo được |
|---|---|
| S0 tải việc | Đủ **8 thẻ** (quá hạn 2 + hôm nay 1 + sắp tới 3 + chờ nghiệm thu 2) |
| Ô thống kê (P1-1) | Cả 3 đều là `DIV#statOverdue`, `DIV#statToday`, `DIV#statWaiting`; còn `button.stat`: **0** |
| Tab Chi tiết (P1-2) | Lúc mới tải: class `disabled`, opacity **0,45**; sau khi mở Chi tiết trên 1 thẻ: class `active`, opacity **1**, `#detailView` hiển thị `block` |
| Chữ đỏ quá hạn | Text "Quá hạn: hạn 06/12/2026", computed color đúng `oklch(0.7 0.17 25)` = token `--color-bad`, cỡ 14px |
| Bấm "Bắt đầu" | Việc Mới **2→1**, Đang làm **4→5** (đo bằng API trực tiếp) |
| Lỗi JS | **0** đầu và cuối lượt |

## 4. `sloplint` — PASS, có 1 ghi chú về `--kept`

- **Quét tĩnh trên wwwroot đang ship** (không cờ `--kept`): `sloplint: clean. 0 FAIL, 0 REFLEX, 0 WARN across 2 file(s).`, exit 0. Log: `test-team/evidence/web-s0-polish/sloplint-plain-20261208.log`.
- **`--kept` chạy đúng quy trình** (cwd = `thu-nghiem-hallmark/`, nơi có `.hallmark/before.json` — script lấy before record theo cwd, không theo thư mục đích): `0 FAIL, 1 WARN`, exit 0; `kept: nothing recorded; before 9 FAIL, 6 REFLEX, now 0 FAIL, 0 REFLEX`. WARN duy nhất: `not compared, because this run did not read them: wwwroot/index.html | fix: Run --kept on the same target as --before` — vì `--before` ghi trên bản sao thử, còn đích lần này là wwwroot đang ship (đường dẫn khác) nên 1 file không được so theo đường dẫn. Đây là giới hạn của cơ chế `--kept` (gắn với đích đã ghi `--before`), không phải lỗi của bản đang ship: số lỗi vẫn 0/0 so với baseline 9 FAIL/6 REFLEX.
- **Đối chứng:** chạy lại `--kept` trên đúng bản sao thử (cùng đích với `--before`): `clean. 0 FAIL, 0 REFLEX, 0 WARN`, `kept: script hooks 2/2; before 9 FAIL, 6 REFLEX, now 0 FAIL, 0 REFLEX`, exit 0 — cổng kiểm tra vẫn đứng.
- Lần chạy `--kept` đầu tiên của phòng đặt sai cwd (từ gốc workspace, nơi không có `.hallmark/before.json`) nên báo `FAIL kept: no before record here` — lỗi cách chạy của phòng, không phải lỗi bản ship; đã chạy lại đúng cwd và ghi rõ ở đây để khỏi nhầm.

## 5. Build + test đã chạy

- Build WPF: **0 Warning, 0 Error** ngay lượt đầu. Lỗi thoáng qua 1 Error trong lượt kiểm chứng của Giám đốc (nghi restore) **không tái hiện** trong lượt này — không có bằng chứng lỗi còn tồn tại; nếu tái hiện ở lần đóng gói thì ghi riêng.
- **SmokeTest: 263/263 PASS, exit 0** (log `test-team/evidence/web-s0-polish/smoketest-263-polish-web-s0-20261208.log`). Chạy sau khi kiểm tra trước tất cả cổng 18081–18089 đều trống; server test của phòng dùng cổng 18089 nên không chiếm cổng SmokeTest.
- **DashboardWebProbe: 27/27 PASS, exit 0** (log `test-team/evidence/web-s0-polish/dashboard-web-probe-27-polish-web-s0-20261208.log`).
- `node --check` trên `app.js` đang ship: đạt.

## 6. Chưa kiểm chứng

- **Xem bằng mắt trên điện thoại thật ở 360px: CHƯA.** Không làm được trên VM: Chromium local từ chối khởi động (chính sách WebGL của Hatch); đường cài Playwright thì thẻ phê duyệt tải Chromium đã hết hạn và Giám đốc đã quyết không phê duyệt lại; đo qua trình duyệt đám mây cũng không làm được (đã thử 2 lần ở việc 66, đều bị chặn mở muse.ai; trình duyệt đám mây cũng không mở được `localhost` ở việc 75). Các số đo trên là computed style thật qua jsdom (chạy JS + CSS thật), không phải nhìn bằng mắt. Để dành máy thật của Chủ tịch.

## 7. Bằng chứng kèm theo

- `test-team/evidence/web-s0-polish/jsdom-render-77-360-20261208.log` — render thật wwwroot đang ship ở 360px.
- `test-team/evidence/web-s0-polish/sloplint-plain-20261208.log` — quét tĩnh clean 0/0/0.
- `test-team/evidence/web-s0-polish/sloplint-kept-rerun-20261208.log` — `--kept` đúng cwd: 0 FAIL/0 REFLEX, 1 WARN (ghi chú §4).
- `test-team/evidence/web-s0-polish/smoketest-263-polish-web-s0-20261208.log` — SmokeTest 263/263.
- `test-team/evidence/web-s0-polish/dashboard-web-probe-27-polish-web-s0-20261208.log` — DashboardWebProbe 27/27.
- `test-team/evidence/web-s0-polish/ShipWebProbe/` (`ShipWebProbe.csproj` + `Program.cs`) — probe server dùng cho lượt chạy (WebApi + DB tạm đợt mẫu, cổng 18089; đã tắt).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 08/12/2026.*
