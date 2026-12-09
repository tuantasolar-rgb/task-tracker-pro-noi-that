# Thử nghiệm ui-ux-pro-max — design system cho dashboard V1.2 (S7)

- Skill: **ui-ux-pro-max — nextlevelbuilder/ui-ux-pro-max-skill**, giấy phép **MIT**, 160.707 sao.
- Lệnh Chủ tịch 12:21 ngày 08/12/2026, việc bản đồ id 62. Màn hình: **dashboard V1.2 (S7)** — 6 biểu đồ cố định + lọc + nút Xuất báo cáo.
- **Điều kiện chạy đã được Giám đốc duyệt và ghi trong AGENTS.md:** chỉ chạy `search.py` trong `.claude/skills/ui-ux-pro-max/scripts/` (không chạy script khác trong repo, không chạy CLI/install); `--output-dir` luôn chỉ vào thư mục thử nghiệm (không vào code đang ship); ghi rõ lệnh đã chạy + output vào báo cáo này. Đã tuân thủ đủ 3 điều.
- Bản sao thử nghiệm: `~/workspace/task-tracker-pro-noi-that/thu-nghiem-ui-ux-pro-max/` — design system + bản dashboard đã áp design chỉ nằm trong này. **Không đụng code đang ship, không đẩy lên main, không mua Premium, không dùng logo generator.**

## 1. Lệnh đã chạy (đúng chữ)

Thư mục chạy: `~/workspace/nghien-cuu-repo/ui-ux-pro-max-skill/.claude/skills/ui-ux-pro-max/scripts/` (repo clone shallow, chỉ đọc).

```bash
# Kiểm tra cách dùng (đạt, --stack wpf có trong danh sách 22 stack)
python3 search.py --help

# Sinh design system cho dashboard, lưu vào thư mục thử nghiệm
python3 search.py "operations dashboard for construction project management" \
  --design-system --stack wpf -p "Task Tracker Pro" -f markdown \
  --persist --page dashboard \
  --output-dir ~/workspace/task-tracker-pro-noi-that/thu-nghiem-ui-ux-pro-max \
  --variance 3 --motion 2 --density 7 --tokens css --preview
# => exit 0. Ghi: design-system/task-tracker-pro/MASTER.md, pages/dashboard.md,
#    tokens.json, tokens.css, preview.html
```

Tra cứu bổ sung (chỉ đọc, lưu output làm bằng chứng vào `queries/`):

```bash
# Lần 1 sai: --domain KHÔNG kết hợp được với --stack (search.py báo lỗi, exit 2) — đã chạy lại đúng:
python3 search.py "operations dashboard for construction project management" --domain product -n 3
python3 search.py "operations dashboard for construction project management" --domain style -n 3
python3 search.py "operations dashboard for construction project management" --domain color -n 3
python3 search.py "operations dashboard for construction project management" --domain typography -n 3
python3 search.py "operations dashboard for construction project management" --domain ux -n 3
python3 search.py "operations dashboard for construction project management" --domain chart -n 3
python3 search.py "operations dashboard for construction project management" --stack wpf -n 3
# => cả 7 lệnh exit 0, tổng 309 dòng, lưu tại queries/{product,style,color,typography,ux,chart,stack-wpf}.txt
```

## 2. Skill sinh được gì (file gốc: `design-system/task-tracker-pro/MASTER.md`)

- **Phân loại đúng:** Construction/Architecture; style Minimalism & Swiss Style; pattern App Shell (Sidebar + Filterable Data Table + Detail Panel); chiến lược "internal app — tối ưu tốc độ quét, bàn phím, mật độ dữ liệu".
- **Palette (deal):** theme SÁNG — nền `#F8FAFC`, thẻ trắng `#FFFFFF`, viền `#E2E8F0`, primary xám `#64748B`, accent cam `#EA580C`, chữ `#334155`. Ghi chú: "Industrial grey + safety orange".
- **Typography (deal):** heading Inter, body **Playfair Display (serif)**; mood "editorial, poster, luxury, type-as-hero". Font tải từ Google Fonts.
- **Spacing:** thang 4/8/16/24/32/48/64; density 7/10.
- **Component:** button (primary cam + chữ đen, bo 8, padding 12×24), card (nền sáng, bo 12, lề 24, bóng, hover nâng), input, modal.
- **Motion:** GSAP scroll reveal (web-only).
- **Anti-pattern:** không gradient tím/hồng AI; không emoji làm icon; focus thấy được; tương phản ≥ 4,5:1; transition 150–300ms; không hover làm lệch layout.
- **Page override dashboard:** max-width 1400px, lưới 12 cột, section "Hero > metrics > How it works > CTA trial"; màu "Dark or neutral, status green/amber/red"; gợi ý hover tooltip, chart zoom on click, skeleton, z-index scale.
- **Chart lookup:** trả về bullet/gauge chart cho KPI-vs-target (không khớp loại biểu đồ nhà mình).
- **WPF lookup:** chỉ hướng dẫn code chung (async, code-behind tối giản, IProgress) — không phải nội dung thiết kế.

## 3. Giữ / sửa / bỏ theo brand nhà mình

File design system đã điều chỉnh: `DESIGN-SYSTEM-DASHBOARD-S7.md` (cùng thư mục thử nghiệm). Tóm tắt:

| Skill sinh ra | Quyết định | Lý do |
|---|---|---|
| Phân loại + App Shell + chiến lược scan/keyboard/density | Giữ | Đúng loại sản phẩm |
| Thang spacing 4/8/16/24/32/48/64 | Giữ | Đã khớp sẵn nhịp 8px nhà mình |
| Card hover, focus thấy được, transition, tương phản ≥ 4,5:1 | Giữ (dịch sang WPF) | Hover = đổi viền `#3A415A`; focus tím 2px đã có; tương phản nhà mình 5,7–17,1:1 (đã tính lại, cao hơn bản deal của skill: primary xám trên trắng chỉ 4,76:1) |
| Hover tooltip, drill-down, skeleton | Giữ phần đúng | Drill-down đã có; nhãn giá trị hiện sẵn trên cột tốt hơn tooltip; skeleton đã có ở Web |
| Theme sáng + primary xám + accent cam | Bỏ | Trái brand dark đã chốt; primary xám mất thứ bậc; cam đụng vàng cảnh báo |
| Body Playfair Display serif + Inter qua Google Fonts | Bỏ | Serif cho dashboard dữ liệu dày là sai; app offline-first không tải font web |
| Card bo 12, lề 24, bóng, hover nâng | Bỏ | Trái chốt V1.2 (bo 8, lề 16, phẳng); nâng thẻ vi phạm chính rule "không lệch layout" của skill |
| Page override Hero > How it works > CTA trial; checklist responsive web | Bỏ | Mẫu landing, không phải dashboard nội bộ; không áp cho WPF desktop |
| Bullet/gauge chart, motion GSAP | Bỏ | Không có target để so; GSAP web-only |
| Rule "không gradient tím/hồng AI" | Giữ đúng nghĩa | Chỉ cấm gradient — tím nhà mình là màu phẳng đặc, không phải gradient |
| Hướng dẫn code WPF | Không thuộc thiết kế | Đúng kỹ thuật, Đội Code đã làm đúng — ghi nhận, không sửa |

## 4. Đã áp lên bản sao như thế nào

- Bản sao code: `thu-nghiem-ui-ux-pro-max/code/` (rsync từ `code/`, trừ `bin`/`obj`, chỉ 1,1 MB source). Chỉ 1 file đổi: `src/TaskTrackerPro.Wpf/Views/DashboardView.xaml`.
- Đổi duy nhất: thêm style `ChartCard` (6 thẻ biểu đồ dùng chung) — hover đổi màu viền `#2A2F3F` → `#3A415A`, không đổi gì khác (không nâng, không bóng, không đổi màu/chữ/bố cục). Diff gốc–bản sao đúng 1 khối Resources + 6 dòng Border.
- **Không áp:** đổi theme sáng, đổi font, thêm dải KPI, thêm hero/CTA — tất cả đều trái thiết kế V1.2 đã chốt hoặc trái brand.
- Kiểm chứng: XAML parse đạt; `dotnet build` bản sao (Release, `-p:EnableWindowsTargeting=true`) — **Build succeeded, 0 Warning, 0 Error** (8,68 giây). Code gốc không đổi (không có `ChartCard` trong file gốc).

## 5. Kết luận — có giữ design mới không?

- **Giữ bản design đã điều chỉnh** (`DESIGN-SYSTEM-DASHBOARD-S7.md`): nó là brand nhà mình + những phần skill xác nhận/bổ sung được (thang spacing, hover viền thẻ, nguyên tắc focus/transition/tương phản).
- **Không giữ nguyên bản deal của skill** (theme sáng, xám + cam, serif, card bo 12/lề 24/bóng/nâng): áp nguyên sẽ lật toàn bộ brand dark và phá chốt V1.2.
- **Đánh giá skill:** có ích làm điểm xuất phát cho màn hình mới/greenfield (phân loại ngành đúng, pattern đúng, checklist tốt), nhưng **giá trị retrofit lên brand đã khóa là thấp** — phần lớn output phải sửa/bỏ; lookup chart trả sai loại biểu đồ cho dữ liệu nhà mình; lookup WPF chỉ ra hướng dẫn code chung, không ra guidance thiết kế WPF.
- Đề xuất: **không lấy ui-ux-pro-max làm chuẩn đứng cho Task Tracker Pro**; giữ file design đã điều chỉnh + MASTER.md gốc làm tài liệu tham khảo cho màn mới sau này. Việc quyết builder chuẩn vẫn chờ so sánh với Taste/Hallmark/Impeccable (việc 63/65 đang chờ Giám đốc quyết cho chạy).
- **Cho Kiểm thử độc lập:** build lại bản sao trên máy Windows thật + xem bằng mắt (hover viền 6 thẻ BĐ1–BĐ6). Lưu ý: `preview.html` trong thư mục thử nghiệm là bản deal GỐC của skill (theme sáng) — chỉ để xem skill deal ra sao, **không phải** design đã duyệt.
