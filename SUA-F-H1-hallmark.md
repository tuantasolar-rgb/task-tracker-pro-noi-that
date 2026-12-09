# BÁO CÁO SỬA F-H1 — Bản Hallmark (việc 73)

**Ngày:** 08/12/2026 | **Nguồn lỗi:** báo cáo kiểm thử việc 71 (`test-team/BAO-CAO-KIEM-THU-TASTE-HALLMARK-20261208.md`, §2.5).
**Phạm vi:** chỉ bản sao `thu-nghiem-hallmark/wwwroot/`; không đụng code đang ship, không đẩy lên main, không đổi `WebApi.cs`.

## 1. Lỗi F-H1 (đã kiểm chứng lại trước khi sửa)

`styles.css` bản Hallmark mở đầu bằng 2 dòng `@import url("./tokens.css");` / `@import url("./base.css");`, nhưng `WebApi.cs` chỉ phục vụ trắng `/`, `/index.html`, `/app.js`, `/styles.css` (+ `/photos/*`) nên `tokens.css`/`base.css` trả 404 → mọi token `--color-*`/`--space-*` vô hiệu, giao diện sụp toàn bộ dù chức năng vẫn sống. Kiểm chứng trước sửa: `grep` thấy đúng 2 dòng `@import` ở dòng 5–6 của `styles.css`; `index.html`/`app.js` không tham chiếu gì tới 2 file này.

## 2. Cách sửa — hướng (b) theo quyết của Giám đốc

Nhúng toàn bộ nội dung `tokens.css` + `base.css` vào trong `styles.css`, giữ đúng thứ tự (tokens → base → styles riêng), giữ nguyên giá trị token, xóa 2 dòng `@import`. Không đổi `WebApi.cs`.

**Thứ tự trong file mới** (`styles.css`, 133 → 184 dòng):
1. Dòng 1–4: 2 comment đầu của Hallmark (giữ nguyên).
2. Dòng 5: comment đánh dấu "F-H1 fix (việc 73): nội dung tokens.css nhúng trực tiếp…".
3. Dòng 6–27: toàn bộ `tokens.css` (22 dòng).
4. Dòng 28: comment đánh dấu "F-H1 fix (việc 73): nội dung base.css nhúng trực tiếp…".
5. Dòng 29–57: toàn bộ `base.css` (29 dòng).
6. Dòng 58 trở đi: phần styles riêng cũ, từ dòng 7 cũ trở đi (không đổi 1 ký tự).

Thứ tự này giữ đúng cascade cũ: file import trước đứng trước rules riêng của `styles.css` (ví dụ `body` của base vẫn bị rule `body` của styles riêng đè đúng như trước — cùng specificity, rule sau thắng).

**Kiểm chứng nội dung nhúng bằng script (không gõ tay):**
- Khối tokens nhúng == file `tokens.css` gốc, byte-exact: **True**.
- Khối base nhúng == file `base.css` gốc, byte-exact: **True**.
- Số dòng: 184 = 133 − 2 dòng import + 22 + 29 + 2 comment đánh dấu.
- Ngoặc cân: 140 mở / 140 đóng. Còn 0 dòng `@import` trong file.
- 2 file `tokens.css`/`base.css` vẫn nằm trên đĩa trong `wwwroot/` làm tham chiếu nguồn (không còn file nào tham chiếu tới chúng).

**Dọn thêm 2 thứ phòng Kiểm thử nêu:**
- Đã xóa `thu-nghiem-hallmark/sloplint-kept.json` — file kết quả vòng 1 cũ (summary: 11 FAIL, 3 REFLEX, 1 WARN).
- Thư mục `.taste-skill/consistency/` trong bản sao Taste **không có trên đĩa** (đã kiểm bằng `ls` — không tồn tại). Thư mục rỗng còn lại từ lần chạy consistency là `.taste-skill/chrome-check/` (thư mục profile `--profile .taste-skill/chrome-check` của lệnh `consistency.mjs`, 0 file bên trong) — **đã xóa thư mục này**. `.taste-skill/` trong bản Taste nay chỉ còn `build.json`, `gate/`, `gate.json`, `history.json`.

## 3. Lệnh đã chạy + output

Chạy từ `~/workspace/task-tracker-pro-noi-that/thu-nghiem-hallmark/`:

```bash
node ~/workspace/nghien-cuu-repo/hallmark/skills/hallmark/scripts/sloplint.mjs wwwroot --genre modern-minimal --scope app --kept
```
Output nguyên văn, exit 0:
```
sloplint: clean. 0 FAIL, 0 REFLEX, 0 WARN across 4 file(s).
kept: script hooks 2/2; before 9 FAIL, 6 REFLEX, now 0 FAIL, 0 REFLEX
```

```bash
node --check wwwroot/app.js
```
Output: OK (không lỗi, `app.js` không đổi trong vòng này).

## 4. Kết luận + phần chưa kiểm chứng

- F-H1 đã sửa theo đúng hướng (b): `styles.css` nay tự chứa đủ token, không còn phụ thuộc file nào ngoài danh sách trắng của WebApi.
- `sloplint --kept` vẫn clean 0/0/0 sau khi nhúng (cổng kiểm tra đứng không bị ảnh hưởng); `node --check app.js` đạt.
- **Chưa kiểm chứng được trên VM này:** render thật qua đúng WebApi (cần server chạy code WebApi thật + trình duyệt) — đây là bước của Kiểm thử độc lập. Tới khi kiểm lại đạt mới quyết áp bản Hallmark lên app.
