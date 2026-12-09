# BÁO CÁO KIỂM THỬ ĐỘC LẬP — Bản sao thử ui-ux-pro-max (Dashboard S7)

> **Kết luận: ĐẠT — bản sao không vỡ gì, đủ điều kiện để Giám đốc quyết giữ hay bỏ.**
> **Ngày kiểm thử:** 08/12/2026 (chiều, giờ VN). **Người kiểm thử:** Phòng Kiểm thử độc lập.
> **Phạm vi:** bản sao `~/workspace/task-tracker-pro-noi-that/thu-nghiem-ui-ux-pro-max/code/` (rsync từ `code/` đang ship). Chỉ kiểm tra bản sao — không đụng code đang ship.
> **Không sửa code.** Chỉ kiểm chứng độc lập và báo cáo.

## 1. Tóm tắt

| Hạng mục | Kết quả |
|---|---|
| Diff với code đang ship (chỉ nguồn) | **PASS** — đúng 1 file đổi: `src/TaskTrackerPro.Wpf/Views/DashboardView.xaml` (thêm khối `ChartCard` + 6 dòng Border chuyển sang dùng style); chênh `bin/`/`obj/` chỉ là output build |
| Build bản sao trên VM | **PASS** — `dotnet build -c Release -p:EnableWindowsTargeting=true`: **0 Warning, 0 Error** |
| SmokeTest trên bản sao | **PASS** — **263/263**, 0 FAIL, exit 0 |
| DashboardWebProbe trên bản sao | **PASS** — **27/27**, 0 FAIL, exit 0 |
| Tính lại tương phản | **PASS** — cả 3 số brand đều khớp (17,14 / 9,79 / 5,70); khoảng 5,7–17,1:1 đúng; số deal của skill 4,76:1 khớp trên nền trắng |
| Xem bằng mắt trên Windows thật | **CHƯA KIỂM CHỨNG** — WPF không chạy được trên VM Linux; hiệu ứng hover chỉ kiểm bằng đọc code + build. Để dành cho máy thật của Chủ tịch (xem §5) |
| **Kết luận** | **ĐẠT** |

## 2. Bằng chứng đã kiểm chứng được

### 2.1 Diff — chỉ 1 file nguồn đổi, đúng như bàn giao

`diff -rq --exclude=bin --exclude=obj code/ thu-nghiem-ui-ux-pro-max/code/` chỉ ra đúng 1 file khác nhau:

- `src/TaskTrackerPro.Wpf/Views/DashboardView.xaml` — thêm khối `<UserControl.Resources>` với style `ChartCard` (TargetType `Border`) + 6 dòng `<Border ...>` (Grid 3 hàng × 2 cột = 6 thẻ biểu đồ BĐ1–BĐ6) chuyển từ thuộc tính inline sang `Style="{StaticResource ChartCard}"`.
- Không có file `.xaml.cs` nào đổi, không đổi csproj, không thêm thư viện, không đổi file khác.

Đối chiếu từng setter của `ChartCard` với thuộc tính inline gốc đã thay:

| Thuộc tính | Inline gốc (6 thẻ) | Style `ChartCard` | Khớp |
|---|---|---|---|
| Background | `{StaticResource CardBg}` (`#1E222D`) | `{StaticResource CardBg}` | ✓ |
| BorderBrush | `{StaticResource CardBorder}` (`#2A2F3F`) | `{StaticResource CardBorder}` | ✓ |
| BorderThickness | 1 | 1 | ✓ |
| CornerRadius | 8 | 8 | ✓ |
| Padding | 16 | 16 | ✓ |
| Margin | 8 | 8 | ✓ |
| Hover (`IsMouseOver`) | — (không có) | chỉ đổi `BorderBrush` → `#3A415A` | mới, đúng mô tả |

Hệ quả: khi không hover, 6 thẻ render **giống hệt bản gốc** (cùng token, cùng số); khi hover chỉ đổi màu viền, không nâng/không bóng/không đổi màu nền, chữ hay bố cục — đúng như báo cáo thử mô tả. `ChartCard`/`#3A415A` xuất hiện 8 lần trong file bản sao (1 định nghĩa style + 6 lần dùng + 1 lần trong comment) và **0 lần** trong file đang ship — code đang ship không bị sửa.

### 2.2 Build bản sao — 0 Warning, 0 Error

Lệnh: `dotnet build src/TaskTrackerPro.Wpf/TaskTrackerPro.Wpf.csproj -c Release -p:EnableWindowsTargeting=true` (chạy trong thư mục bản sao). Kết quả: `Build succeeded. 0 Warning(s), 0 Error(s)`. XAML biên dịch được — style `ChartCard` hợp lệ, `StaticResource CardBg/CardBorder` giải quyết được (đã kiểm trong `App.xaml`: `CardBg #1E222D`, `CardBorder #2A2F3F`).

### 2.3 SmokeTest + DashboardWebProbe trên bản sao — không vỡ gì

Chạy trong thư mục bản sao (dùng code của bản sao qua project reference):

- **SmokeTest: 263 PASS, 0 FAIL**, exit 0, dòng cuối `SMOKE TEST: TẤT CẢ PASS`. Log: `test-team/evidence/uiuxpromax/smoketest-copy-20261208.log`.
- **DashboardWebProbe: 27 PASS, 0 FAIL**, exit 0, dòng cuối `DASHBOARD WEB PROBE: TẤT CẢ PASS`. Log: `test-team/evidence/uiuxpromax/dashboard-web-probe-copy-20261208.log`.

**Ghi chú trung thực về lần chạy SmokeTest đầu tiên:** lần chạy đầu dừng ở check 149/263 với `ObjectDisposedException` ở `WebApi.Dispose` (dòng `Program.cs:810`, mục "V1.3 Web live"). Nguyên nhân là **do phía kiểm thử, không phải do bản sao**: server thử Unslop của phòng vẫn đang chạy nền và chiếm đúng 2 cổng `18083`/`18084` mà SmokeTest dùng cho mục Web live, nên `WebApi.Start` ở cổng đã bị chiếm lỗi và `Dispose` gọi 2 lần ném lỗi (đúng O-2 đã ghi từ V1.2). Đã tắt server thử Unslop, kiểm tra 2 cổng đã trống, chạy lại SmokeTest trên bản sao: **263/263 PASS, exit 0**. Không giấu lần chạy lỗi đầu — ghi rõ để tránh hiểu nhầm bản sao làm vỡ test.

### 2.4 Tính lại tương phản — cả 3 số brand đều khớp

Tính lại bằng công thức WCAG (relative luminance) từ đúng mã màu trong `DESIGN-SYSTEM-DASHBOARD-S7.md`:

| Cặp màu | Báo cáo thử ghi | Tính lại | Kết quả |
|---|---|---|---|
| Chữ chính `#F2F4F8` trên nền `#0F1117` | 17,14:1 | **17,14:1** | KHỚP |
| Chữ phụ `#C6CBD8` trên thẻ `#1E222D` | 9,79:1 | **9,79:1** | KHỚP |
| Chữ trắng trên nút tím `#7C3AED` | 5,7:1 | **5,70:1** | KHỚP |
| Skill deal: primary xám `#64748B` trên trắng `#FFFFFF` | 4,76:1 | **4,76:1** | KHỚP |
| Skill deal: primary xám `#64748B` trên nền của chính skill `#F8FAFC` | — (không ghi) | **4,55:1** | Bổ sung |

Nhận xét:

- Khoảng brand **5,7–17,1:1** đúng: thấp nhất là nút tím 5,70:1, cao nhất là chữ chính 17,14:1. Cả 3 cặp chữ đều **vượt ngưỡng WCAG AA 4,5:1** cho chữ thường.
- Số deal của skill **4,76:1 là đúng trên nền trắng tinh** (`#FFFFFF`, tức trên thẻ trắng của theme sáng). Nhưng trên nền `#F8FAFC` của chính theme skill thì chỉ còn **4,55:1** — vẫn đạt 4,5:1 nhưng sát ngưỡng. Quyết định bỏ theme sáng của skill vẫn đúng hướng: nút chính xám làm mất thứ bậc so với tím nhà mình (5,70:1).
- Tham chiếu thêm (không phải lỗi của bản sao): accent cam `#EA580C` của skill nếu dùng làm chữ trắng chỉ đạt **3,56:1** — dưới 4,5:1. Đây là lý do phụ nữa để bỏ accent cam (đã bỏ trong bảng giữ/sửa/bỏ).
- Lưu ý: `#3A415A` (viền hover) trên thẻ `#1E222D` chỉ đạt 1,58:1 — nhưng đây là **viền trang trí khi hover, không phải chữ**, nên không áp ngưỡng tương phản chữ. Không tính là lỗi.

### 2.5 Nguồn số liệu đã đối chiếu

- Token `#64748B` (primary), `#EA580C` (accent), `#F8FAFC` (nền) đều có trong file skill sinh ra (`design-system/task-tracker-pro/tokens.json`, `tokens.css`) — số 4,76:1 không phải số bịa, tính từ đúng token skill đã sinh.
- File `DESIGN-SYSTEM-DASHBOARD-S7.md` (bản đã điều chỉnh theo brand) là file đã đọc để tính lại; không dùng số trong file nháp chưa điều chỉnh.

## 3. Ghi nhận (không chặn)

- O-2 (từ V1.2, vẫn mở): `WebApi.Dispose` gọi lần hai ném `ObjectDisposedException`. Lần chạy SmokeTest đầu của vòng này đã chạm đúng O-2 qua cổng bị chiếm — app thật chỉ Dispose một lần nên không chặn, nhưng đây là bằng chứng nữa O-2 vẫn còn.
- Quyết định giữ/bỏ trong bảng của Đội Thiết kế là hợp lý theo số liệu: giữ card hover (chỉ đổi viền), giữ thang spacing, bỏ theme sáng + font serif + KPI strip + hero/CTA (sai loại màn hình).

## 4. Chưa kiểm chứng

- **Xem bằng mắt trên máy Windows thật: CHƯA KIỂM CHỨNG.** WPF không chạy được trên VM Linux này (thiếu `Microsoft.WindowsDesktop.App`), nên không thể mở Dashboard S7 để nhìn 6 thẻ + hover viền bằng mắt. Hiệu ứng hover chỉ được kiểm bằng đọc code (trigger `IsMouseOver` đổi đúng 1 thuộc tính `BorderBrush`) + build 0 lỗi.
- WpfSmokeTest (14 check, có render Dashboard thật) cũng chỉ build được trên VM, lần chạy thật là CI — nhưng bản sao này **không đẩy lên CI**, nên không có kết quả WpfSmokeTest cho bản sao. Nếu Giám đốc muốn chắc chắn hơn trước khi quyết, cần chạy WpfSmokeTest trên CI với bản sao hoặc xem trên máy Windows thật.

## 5. Đề nghị

1. **Giữ kết quả này để Giám đốc quyết** cùng với kết quả kiểm tra bản sao Unslop (việc 66) và Hallmark (việc 63): ui-ux-pro-max sinh design system dùng được, bản áp lên S7 chỉ đổi viền khi hover, không vỡ chức năng, số tương phản khớp.
2. **Không áp `ChartCard` lên code đang ship** cho tới khi Giám đốc quyết — bản sao vẫn nằm riêng tại `thu-nghiem-ui-ux-pro-max/code/`.
3. Khi Chủ tịch test máy thật bản 2.0.0, có thể mở Dashboard S7 để xem bằng mắt 6 thẻ (bản đang ship chưa có hover) rồi đối chiếu với mô tả hover này nếu cần.

## 6. Bằng chứng kèm theo

- `test-team/evidence/uiuxpromax/smoketest-copy-20261208.log` — SmokeTest 263/263 trên bản sao.
- `test-team/evidence/uiuxpromax/dashboard-web-probe-copy-20261208.log` — DashboardWebProbe 27/27 trên bản sao.
- Bản sao: `thu-nghiem-ui-ux-pro-max/code/`; design system: `thu-nghiem-ui-ux-pro-max/DESIGN-SYSTEM-DASHBOARD-S7.md`.

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 08/12/2026.*
