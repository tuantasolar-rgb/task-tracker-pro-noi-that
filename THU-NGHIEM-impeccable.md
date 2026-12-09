# Thử nghiệm Impeccable — detector + critique/audit trên Web Task Tracker Pro

- Skill/hệ thống: **Impeccable — pbakaus/impeccable**, giấy phép **Apache-2.0**, 123.721 sao, 154 release.
- Lệnh Chủ tịch 14:27 ngày 08/12/2026, việc bản đồ id 65.
- Màn hình so sánh: **"Việc hôm nay" (tên thật trong code Web: `todayView`, màn S0)** — cùng màn đang thử Taste/Hallmark (việc 63) và đã sửa bằng Unslop (việc 64).
- Phạm vi: detector 62 rule (không LLM, không key) + `/impeccable critique` + `/impeccable audit` trên màn Việc hôm nay; chuẩn bị thử detector trong CI.
- **Không đụng code đang ship, không sửa workflow thật `.github/workflows/build-installer.yml` trên main, không đẩy gì lên main, không mua gì.**

## 0. Trạng thái — ĐÃ CHẠY XONG PHẦN CHO PHÉP (14:37 ngày 08/12/2026)

- Gói npm **impeccable 4.13.2 ĐÃ QUA kiểm tra an toàn** (Giám đốc đọc tarball + cli/bin/cli.js, ghi trong AGENTS.md). Điều kiện: chỉ chạy các lệnh thử (telemetry off, detect source + URL, critique, audit, detect --sarif); KHÔNG chạy install (không hook), KHÔNG chạy live; tắt telemetry TRƯỚC lần chạy đầu bằng `DO_NOT_TRACK=1` cho mọi lệnh npx và/hoặc `.impeccable/config.json` với `"telemetry": false` — **không dùng lệnh `telemetry off` làm bước đầu**. Đã tuân thủ đủ.
- **Bản sao thử nghiệm:** `~/workspace/task-tracker-pro-noi-that/thu-nghiem-impeccable/` — `wwwroot/` (bản sao từ code Web gốc, đã kiểm giống hệt), `.impeccable/config.json`, các file kết quả `detect-*`. File workflow nháp `THU-NGHIEM-impeccable-workflow.yml` nằm ở **gốc workspace** `~/workspace/task-tracker-pro-noi-that/` (không nằm trong thư mục `thu-nghiem-impeccable/` — đính chính theo kiểm chứng của Giám đốc).
- Kết quả chính: detector quét source **chạy được và tìm đúng 1 lỗi thật**; quét URL **không chạy được trên VM này** (trình duyệt không khởi động được — xem §4); critique/audit qua CLI **không có** (xem §5 — đã làm bản review thủ công theo đúng tiêu chí đã ghi, ghi rõ không phải output của skill).

## 1. Telemetry — ĐÃ TẮT, có bằng chứng

- Trước lần chạy đầu: tạo `.impeccable/config.json` với `{"telemetry": false}` trong thư mục thử nghiệm + mọi lệnh npx đều có `DO_NOT_TRACK=1` (không dùng `telemetry off` làm bước đầu, đúng điều kiện kiểm tra).
- Sau đó chạy `telemetry off` (nằm trong danh sách lệnh thử được phép) + `telemetry status`, cả 2 exit 0, output giống nhau:
  `telemetry: off (DO_NOT_TRACK is set). Impeccable does not contact the roll API or check for updates: new designs get no catalog worlds, and no choice is sent.`
- Hệ quả khi tắt: không fetch catalog direction, không daily update check. Không gửi tên project/file/code đi (theo đánh giá; không có bằng chứng ngược trong lần chạy — không thấy traffic nào ngoài tải package).

## 2. Lệnh đã chạy (đúng chữ — ghim đúng bản 4.13.2 đã kiểm tra)

Thư mục chạy: `~/workspace/task-tracker-pro-noi-that/thu-nghiem-impeccable/` (mọi lệnh đều có `DO_NOT_TRACK=1`).

```bash
DO_NOT_TRACK=1 npx -y impeccable@4.13.2 --help            # xem lệnh — exit 0
DO_NOT_TRACK=1 npx -y impeccable@4.13.2 telemetry off     # exit 0 (sau bước config, không phải bước đầu)
DO_NOT_TRACK=1 npx -y impeccable@4.13.2 telemetry status  # exit 0, xác nhận off
DO_NOT_TRACK=1 npx -y impeccable@4.13.2 detect --list-rules > detect-rules.txt
DO_NOT_TRACK=1 npx -y impeccable@4.13.2 detect --list-rules --json > detect-rules.json
DO_NOT_TRACK=1 npx -y impeccable@4.13.2 detect wwwroot --json > detect-source.json
DO_NOT_TRACK=1 npx -y impeccable@4.13.2 detect wwwroot --sarif > detect-source.sarif
# URL scan (server tĩnh python3 -m http.server 8130 --directory wwwroot):
IMPECCABLE_BROWSER=/opt/meta-chromium/chrome DO_NOT_TRACK=1 npx -y impeccable@4.13.2 detect http://127.0.0.1:8130 --sarif > detect-url.sarif
IMPECCABLE_BROWSER=/opt/meta-chromium/chrome DO_NOT_TRACK=1 npx -y impeccable@4.13.2 detect http://127.0.0.1:8130 --viewport 390x844 --json > detect-url-mobile.json
# (2 lệnh URL đều exit 1 — xem §4; server đã tắt sau khi chạy, cổng 8130 đã đóng)
```

Không chạy: `install`, `live`, `login`, `world`, `journeys`, `walkthrough` (ngoài phạm vi kiểm tra).

## 3. Detect quét source — CHẠY ĐƯỢC, 1 phát hiện thật

- Catalog rule: **62 rule** (đếm từ `detect-rules.json` — khớp con số trong đánh giá).
- `detect wwwroot --json`: **exit 2** (có phát hiện), đúng 1 finding:
  - `border-accent-on-rounded` (warning, category slop) — `wwwroot/styles.css` dòng 19: `.stat { ... border-top:4px solid var(--purple); border-radius:8px; ... }` — "Thick accent border on a rounded card — the border clashes with the rounded corners."
  - Đối tượng thật: 3 ô thống kê Quá hạn / Hôm nay / Chờ nghiệm thu, mỗi ô có viền trên 4px màu (tím mặc định, đỏ cho quá hạn, vàng cho chờ nghiệm thu) trên thẻ bo 8px.
- `detect wwwroot --sarif`: **exit 2**, file `detect-source.sarif` (1.681 byte, SARIF 2.1.0 hợp lệ, driver impeccable version 0.1.36, rule `border-accent-on-rounded`).
- **Câu hỏi mở từ lần chuẩn bị đã có đáp án: detector QUÉT ĐƯỢC HTML/CSS/JS thuần** (không chỉ JSX/TSX) — nó đọc `styles.css` và bắt đúng rule CSS. 2 file còn lại (`index.html`, `app.js`) không có phát hiện nào.
- **Đối chiếu độc lập:** thử Unslop (việc 64) đã tự phát hiện và bỏ đúng pattern này trong bản sao của nó ("bỏ viền trên 3 màu của ô thống kê") — detector và audit độc lập đồng ý với nhau ở điểm này. Đây là bằng chứng detector bắt được lỗi thật, không phải báo bừa.

## 4. Detect quét URL — KHÔNG CHẠY ĐƯỢC trên VM này (giới hạn môi trường, không phải lỗi detector)

- Lần 1 (không chỉ trình duyệt): `Error: No Chrome, Chromium, Edge, or Brave installation found for URL scanning. Install Google Chrome, or point IMPECCABLE_BROWSER at a Chromium-based browser executable.` — exit 1.
- Lần 2 (đã chỉ `IMPECCABLE_BROWSER=/opt/meta-chromium/chrome`, cả 2 viewport mặc định 1280x800 và mobile 390x844): `Error: Failed to launch the browser process! [1208/074005.236940:ERROR:chrome/app/chrome_main_delegate.cc:1292] Hatch WebGL domain policy is required for browser startup` — exit 1 cả 2 lần. File SARIF/JSON ghi ra rỗng (0 byte JSON, SARIF 806 byte không có kết quả).
- Kết luận: trình duyệt duy nhất trên VM (`/opt/meta-chromium/chrome`, Muse Browser 158.0.8127.123) **từ chối khởi động khi engine gọi trực tiếp** vì cần Hatch WebGL domain policy. Không phải detector hỏng — nó tìm và gọi trình duyệt đúng cách, nhưng binary này không chạy ngoài trình duyệt được quản lý của Muse.
- Hệ quả: rule cần render (tương phản thấp, chữ nhỏ, layout ở 390px) **chưa kiểm chứng được bằng URL scan trên VM**. Phần render chỉ kiểm chứng bằng đọc code + tính tương phản tay (xem §5).
- Nơi kiểm chứng được: **CI GitHub Actions** — runner `ubuntu-latest` có Chrome cài sẵn, engine gọi được (đã ghi chú trong file workflow thử). Đề nghị Đội Code chạy thử URL scan ở đó.

## 5. Critique / audit — CLI KHÔNG CÓ 2 lệnh này (đã làm bản thủ công, ghi rõ)

- `npx impeccable --help` liệt kê: `detect, ignores, help, install, link, update, check, telemetry, login, logout, taste, context, whoami, status, walkthrough, world, health, foundations, journeys` — **không có `critique`/`audit`**. 2 lệnh đó là lệnh của *skill* (chạy trong agent đã cài skill); cài skill (`install`) và lấy repo skill về đều ngoài phạm vi kiểm tra an toàn đã duyệt cho gói npm.
- **Phần dưới đây là review THỦ CÔNG của Trưởng phòng Thiết kế, áp dụng đúng tiêu chí critique/audit đã ghi trong file đánh giá** (critique: review UX có chấm điểm, xếp thứ tự sửa; audit: accessibility, performance, theming, responsive, xếp P0 chặn → P3 polish) lên màn Việc hôm nay **gốc** (chưa sửa). **Đây KHÔNG phải output của skill** — skill chưa chạy được 2 lệnh này trong phạm vi đã duyệt. Ghi rõ để Giám đốc không nhầm.
- Đối chiếu: audit Unslop (việc 64) đã kiểm màn này độc lập — các điểm dưới đây khớp hoặc bổ sung cho audit đó.

### Critique (UX) — điểm 7/10 cho màn gốc

Điểm mạnh: bố cục 1 cột cho điện thoại; nút bấm cao 48px; mỗi thẻ việc 1 nút chính đứng đầu; số liệu hiện sẵn trên cột (không cần hover); tab rõ ràng.
Thứ tự sửa (đã xếp):

1. **Ô thống kê là `<button>` nhưng bấm không làm gì** (index.html:30–32, app.js không có handler cho `statOverdue/statToday/statWaiting`) — nút chết, bấm vào im lặng. Sửa: đổi thành `div` hiển thị, hoặc gắn lọc tương ứng. (P1)
2. **Tab "Chi tiết việc" bấm khi chưa chọn việc thì im lặng** (app.js:263: `if (currentTask) showDetail(...)`, không có phản hồi) — người dùng tưởng tab hỏng. Sửa: mờ tab khi chưa chọn việc + gợi ý chọn việc trước. (P1 — bản Unslop đã làm đúng điểm này)
3. **Viền trên 4px màu trên thẻ bo tròn** — phát hiện của detector (§3), Unslop cũng bỏ. Sửa: bỏ viền trên, dùng nền mờ/icon để phân biệt. (P2)
4. **"Thiếu vật tư" chỉ hiện cờ, không ghi thiếu cái gì/bao nhiêu** — dữ liệu thẻ chỉ có boolean, muốn chi tiết phải đổi API. (P2)
5. **Tab 5–7 trên điện thoại hẹp phải vuốt ngang** (bản gốc: 7 tab, `flex:1` xuống 2 hàng theo comment V2) — chấp nhận được, chỉ là đánh đổi nhỏ. (P3)

### Audit (kỹ thuật) — P0→P3

- **Accessibility:** focus thấy được ĐÃ CÓ (`styles.css:61`: `outline:2px solid var(--purple)` cho button/select/input — đã kiểm bằng grep, không phải đoán). Mục bấm 48px đạt. **Lỗi thật:** chữ đỏ 14px `.meta.overdue` trên nền thẻ `#1E222D` chỉ **4,22:1 < 4,5:1** (đã tính lại bằng công thức WCAG) — chữ quá hạn nhỏ không đủ tương phản; số đỏ 28px đậm trong ô thống kê thì đạt chuẩn chữ lớn (3:1). Các màu còn lại trên thẻ đều đạt: cyan 6,54:1, vàng 7,4:1, xanh lá 6,97:1, chữ phụ 9,79:1. Chip có chữ kèm màu nên không bị lỗi "chỉ dùng màu". (P1: sửa màu đỏ cho chữ nhỏ — đậm hơn hoặc dùng nền mờ đỏ + chữ sáng.)
- **Performance:** không ảnh, 1 lần fetch, app.js 810 dòng — không có vấn đề. (Không lỗi.)
- **Theming:** token dark nhất quán qua `var()`; điểm lệch duy nhất là viền trên 4px của ô thống kê (§3). (P2)
- **Responsive:** 1 cột, tab xuống 2 hàng, thống kê co đều — đọc code thấy ổn; **chưa kiểm bằng render thật** vì URL scan không chạy được (§4). (Chưa kết luận.)
- **P0 (chặn): không có. P1:** nút thống kê chết; tab chi tiết im lặng; chữ đỏ 14px thiếu tương phản. **P2:** viền trên thẻ thống kê; cờ thiếu vật tư không chi tiết. **P3:** tab hẹp.

## 6. So sánh 3 builder (Taste / Hallmark / Impeccable) trên cùng màn Việc hôm nay

- **Chưa hoàn thành** — Taste/Hallmark (việc 63) vẫn chờ Giám đốc quyết cho chạy (repo + script chưa qua kiểm tra an toàn). Chỉ có 2 mảnh so sánh được:
  - **Impeccable detector vs Unslop audit:** đồng ý ở điểm viền trên thẻ thống kê (cả 2 bắt cùng 1 pattern, độc lập). Unslop sửa tay từng pass trên bản sao; Impeccable bắt bằng rule xác định + chạy được trong CI — 2 vai khác nhau (fixer vs cổng kiểm tra), bổ sung cho nhau thay vì thay nhau.
  - **Impeccable vs ui-ux-pro-max (việc 62):** khác bề mặt (Web Việc hôm nay vs WPF Dashboard S7) nên không so trực tiếp được; ui-ux-pro-max sinh design system (deal lệch brand nhiều), Impeccable kiểm tra bằng rule (bắt lỗi thật).
- Sẽ bổ sung sau khi việc 63 chạy xong.

## 7. Thử detector trong CI — kết quả local + chế độ áp dụng

- **Local `--sarif` đã chạy:** `detect-source.sarif` (1.681 byte, SARIF 2.1.0, exit 2 = có phát hiện) — đủ điều kiện đưa vào workflow thử. File workflow thử: `THU-NGHIEM-impeccable-workflow.yml` (bản nháp ngoài `.github/`, chỉ chạy bằng tay `workflow_dispatch` trên nhánh riêng, `continue-on-error` report-only).
- **Chế độ "chỉ fail với phát hiện MỚI trong PR": KHÔNG áp được — đã được Giám đốc xác nhận trong kết luận kiểm tra an toàn** (khớp phân tích ở lần chuẩn bị): đội đẩy thẳng lên main, không có PR để so mới/cũ. Chỉ còn 2 chế độ khả thi: **(a)** cổng cứng trên main (fail với bất kỳ phát hiện nào, kể cả cũ) hoặc **(b)** report-only trước (ghi SARIF, xem alert, không làm đỏ run) rồi chuyển sang (a) khi baseline sạch. File workflow nháp đã soạn theo (b).
- **Cập nhật file workflow nháp sau lần chạy thật:** ghim đúng `impeccable@4.13.2` (bản đã kiểm tra) + `DO_NOT_TRACK=1` cho mọi lệnh npx; ghi chú URL scan cần Chrome trên runner (ubuntu-latest có sẵn — khác VM này, xem §4).

## 8. Đề xuất cổng chuẩn đứng

- **Detector (quét source) ĐÁNG GIỮ làm cổng kiểm tra:** chạy được, không cần key/LLM, 62 rule xác định, bắt lỗi thật (đã đối chiếu với audit độc lập), SARIF hợp lệ, exit code rõ (0 sạch / 2 có phát hiện / 1 không quét được). Đề xuất thử tiếp trong CI theo chế độ report-only (b), rồi chuyển cổng cứng (a) khi baseline sạch.
- **URL scan chưa chứng minh được trên VM** — phải chạy thử trên CI (runner có Chrome) trước khi tin vào nó; không kết luận detector "quét URL tốt" từ lần thử này.
- **Critique/audit của skill chưa chứng minh được** — cần cài skill hoặc lấy repo skill về, ngoài phạm vi kiểm tra đã duyệt. Chưa nên quyết Impeccable làm cổng chuẩn đứng *toàn diện* (builder + reviewer + gate) cho tới khi 2 lệnh này chạy được hoặc có kiểm tra riêng cho skill. Tạm thời: Impeccable làm **cổng detector** (phần đã chứng minh), Taste/Hallmark cạnh tranh vai builder (chờ việc 63).
- **Cho Kiểm thử độc lập:** kiểm tra lại 3 điểm P1 ở §5 trên điện thoại thật (nút thống kê chết, tab chi tiết im lặng, chữ đỏ 14px) + xác nhận file SARIF mở được trong tab Security của GitHub khi Đội Code chạy thử workflow trên nhánh riêng.
