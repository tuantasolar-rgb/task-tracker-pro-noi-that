# Đánh giá free-claude-code (FCC) — Đội Nghiên cứu, công ty Nội thất

> **Ngày:** 06/12/2026. **Repo:** https://github.com/Alishahryar1/free-claude-code
> (commit `88a00ba0388e7658b4bfe4bb36ac66418dd5ce62`, 77.614 sao, 12.127
> fork, 1.315 commit, tạo 28/01/2026, 177 release). **Phạm vi:** chỉ
> Task Tracker Pro. **Người hỏi:** Chủ tịch (qua Giám đốc) — có áp dụng
> được cho các đội không.
>
> **Phạm vi kiểm chứng:** đã đọc README (toàn bộ), file LICENSE (toàn
> bộ), `pyproject.toml` (toàn bộ), `scripts/install.sh` (phần lớn), code
> giữ key (`config/api_keys.py`, `config/paths.py`,
> `config/admin/credentials.py`) và đầu file Gemini provider
> (`providers/gemini/client.py`). **Không đọc hết toàn bộ code**
> (repo lớn) và **không chạy thử** — xem mục "Test thật" về lý do.

## Repo là gì

FCC là **proxy nội bộ chạy trên máy mình** (Python + FastAPI, mặc định
chỉ nghe `127.0.0.1:8082`): các harness code agent (Claude Code, Codex,
Antigravity CLI, OpenCode, Pi, Cline, Aider, Muse Code, Grok Build,
DeepSeek Harness, Hermes, VS Code Chat — 12 harness) nối vào proxy,
proxy chuyển yêu cầu sang model của 61 nhà cung cấp, trong đó có
**Google AI Studio (Gemini) dùng `GEMINI_API_KEY`** — tức key Gemini
các đội đang dùng vẫn dùng được. Model nhập tay theo dạng
`<provider-id>/<model-id>` nên dùng được `gemini-3.5-flash-lite` (model
đội đang dùng), không bị kẹt ở model ví dụ trong README
(`gemini-3.1-flash-lite`).

## Kết luận: ÁP DỤNG CÓ ĐIỀU KIỆN — chờ test thật

**Áp dụng có điều kiện** cho Đội Code và Đội Kiểm thử (xem mục đội),
với 8 điều kiện ở mục "Điều kiện bắt buộc". **Chưa áp dụng ngay** cho
tới khi test thật xong (test đang kẹt — xem mục "Test thật").

## Đánh giá theo 6 tiêu chí quen thuộc

| Tiêu chí | Kết quả |
|---|---|
| Miễn phí mặc định | **ĐẠT, có điều kiện.** FCC miễn phí (AGPL). Model dùng hạn mức free của từng nhà cung cấp (Gemini free tier có giới hạn theo phút/ngày — connector Gemini đã ghi). FCC **không tạo thêm hạn mức**. Con số "1.3B+ token free/tháng" trong README là tổng gộp quảng cáo của 61 nhà cung cấp, không phải hạn mức thật của 1 đội — README tự ghi "Free-tier availability and limits are controlled by each provider and may change". |
| Giấy phép sạch | **ĐẠT cho dùng nội bộ, CẤM nhúng vào app bán.** File LICENSE đã kiểm chứng: toàn văn GNU AGPL v3, `SPDX-License-Identifier: AGPL-3.0-only`, `license = "AGPL-3.0-only"` trong `pyproject.toml`. (GitHub hiện "Other (NOASSERTION)" chỉ vì máy nhận diện không đọc được file — nội dung file mới là căn cứ.) Dùng làm công cụ dev nội bộ: được, không phải mở mã. Nhúng code FCC vào Task Tracker Pro (app bán key) hoặc mở proxy cho người ngoài dùng: **cấm** — AGPL bắt mở mã toàn bộ chương trình đi kèm. |
| Chạy máy yếu | **ĐẠT.** Proxy nhẹ (Python server localhost, tính toán ở cloud). Nhưng yêu cầu khắt khe: `requires-python = "==3.14.10"` (đúng bản 3.14.10, không phải "từ 3.14 trở lên") + `uv >= 0.13.7`. Máy Trần (12GB RAM) chạy được sau khi cài Python 3.14. |
| Offline-first | **KHÔNG ĐẠT — nhưng không áp cho trường hợp này.** FCC cần mạng tới API nhà cung cấp; mất mạng thì không sinh code. Đây là **công cụ dev**, không phải thành phần của Task Tracker Pro — sản phẩm vẫn offline-first như cũ. Ghi rõ để không ai tưởng FCC làm app chạy offline. |
| Không cào vượt captcha | **Không liên quan.** FCC không cào web — gọi API chính thức bằng key của đội. |
| Không clone giọng người thật | **Không liên quan.** Công cụ code, không xử lý giọng nói (tính năng voice note qua Discord/Telegram + Whisper: không bật — xem điều kiện 5). |

## Đội nào áp dụng được

- **Đội Code — ÁP DỤNG (chính).** Viết/sửa code WPF + C#, chạy probe/test qua harness + key Gemini của đội (`custom.gemini-code`). Code gửi lên Google AI Studio (nhà cung cấp đã tin dùng từ 02/12) — chấp nhận được.
- **Đội Kiểm thử độc lập — ÁP DỤNG CÓ ĐIỀU KIỆN.** Viết probe/test script qua harness, cùng điều kiện provider. Probe chạy local, không gửi dữ liệu khách hàng/thật qua proxy.
- **Đội Thiết kế UI — KHÔNG ƯU TIÊN.** Việc chính là tài liệu thiết kế + mẫu XAML; harness code giúp ít (cùng lắm thử nhanh đoạn XAML). Tiếp tục dùng `gemini.py` trực tiếp.
- **Đội Nghiên cứu — KHÔNG ƯU TIÊN.** Việc chính là đọc + kiểm chứng; harness không giúp nhiều. Tiếp tục dùng `gemini.py` trực tiếp. (Key Research chỉ dùng làm phương tiện test lần này.)
- **Giám đốc/Muse — không áp dụng** (đã có công cụ riêng).

## Điều kiện bắt buộc (8 điều)

1. **Chỉ dùng nội bộ làm công cụ dev.** Không nhúng FCC vào app bán, không mở proxy cho người ngoài (AGPL).
2. **Chỉ dùng nhà cung cấp đáng tin đã có key chính thức:** Google AI Studio (Gemini), Groq, DeepSeek, OpenRouter, GitHub Copilot (đăng nhập riêng)... **CẤM** dùng các free aggregator lạ trong danh sách 61 cho code công ty: Chutes, Featherless, Agnes, ZenMux, LLM7, NaraRoute, TokenRouter, xKiro, OrcaRouter, Cheaper Inference, Kilo... — code là tài sản, gửi qua endpoint lạ là rò rỉ.
3. **Không bật fallback tự động sang nhà cung cấp khác.** README tự ghi: request lỗi "may reach and consume usage from more than one provider" — fallback vừa đốt hạn mức nhiều nơi vừa gửi code sang nơi chưa duyệt. Cấu hình 1 provider + 1 model; nếu cần dự phòng thì chỉ fallback trong cùng Google (key số 2).
4. **Key lưu trong `~/.fcc/.env` trên máy dev** (file text, UI che bằng `********`, code giữ key bằng `SecretStr` để khỏi lộ ra log). Máy dev phải là máy riêng của người làm, không dùng chung tài khoản; không commit file `.env`; giữ mặc định chỉ nghe `127.0.0.1:8082`, bật Proxy Authentication nếu mở thêm.
5. **Không bật Discord/Telegram bot, không bật voice.** Bot cho chạy việc code từ chat + thư mục được phép trên máy — không cần, không mở thêm mặt tấn công.
6. **Ưu tiên harness mở/miễn phí** (OpenCode, Aider, Pi, Cline) khi chạy bằng Gemini. Claude Code/Codex qua FCC nằm trong **vùng xám điều khoản của hãng** — README tự ghi "FCC follows provider TOS and removes integrations if they stop being allowed", tức hãng có thể cấm bất cứ lúc nào. Dùng thì chấp nhận rủi ro hãng đổi ý.
7. **Cài đặt chỉ từ repo chính chủ** `Alishahryar1/free-claude-code` (đúng tên, đúng sao như đầu file). Có repo giả mạo "Claude Opus 5" phát tán malware — không cài từ tên na ná. Lưu ý installer chính thức (`scripts/install.sh`) tải thêm installer của ~10 hãng khác (Claude Code, Codex, Pi, OpenCode, Hermes, Grok, Muse, Antigravity...) + `uv` + binary RTK (RTK có kiểm tra SHA-256 cố định — điểm tốt). Cài trên máy dev của đội, không cài trên máy Chủ tịch.
8. **Không kỳ vọng tăng hạn mức.** Hết free tier Gemini thì vẫn hết — FCC chỉ đổi đường đi, không đổi hạn mức. 4 key theo đội vẫn giữ nguyên cách chia hạn mức như hiện tại.

## Test thật — CHƯA LÀM ĐƯỢC, đang kẹt 3 điểm

Lệnh là test 1 việc code nhỏ bằng key Gemini riêng của phòng Nghiên cứu
qua FCC. **Chưa test được:**

1. **Code clone về đã bị kiểm tra an toàn chặn chạy.** Hệ thống đánh dấu nội dung clone có thể chạy code trong quá trình xử lý (FCC là server + trình cài đặt) nên cấm chạy/import/cài từ bản clone đó nếu chưa có lệnh cho phép rõ ràng. Muốn chạy phải có Chủ tịch/Giám đốc đồng ý rõ ràng rồi mới làm.
2. **Máy ảo này không đủ điều kiện chạy FCC:** cần Python đúng bản 3.14.10, máy chỉ có Python 3.12.3, chưa có `uv`. Cài thêm Python 3.14 + `uv` là "cài đặt" — lệnh đánh giá cấm cài. Test đúng chỗ là trên **máy Windows của đội/trên máy test riêng** có Python 3.14, không phải máy ảo này.
3. **Key Gemini đội Research nằm trong Secure Vault — em không nhìn thấy giá trị key.** FCC cần key thật trong cấu hình của nó (`GEMINI_API_KEY` hoặc nhập ở Admin UI). Bước này phải do **Trần/Giám đốc tự dán key vào Admin UI của FCC trên máy test** — em không thể lấy key từ Vault ra để đưa cho FCC.

**Đề xuất test (khi được duyệt):** trên máy test riêng, cài FCC từ repo chính chủ → dán key Gemini đội Research vào Admin UI (chỉ dùng Gemini, không fallback) → gọi endpoint local `http://127.0.0.1:8082/v1/chat/completions` với 1 việc code nhỏ (VD: viết hàm Python kiểm tra số điện thoại VN + 3 test, rồi chạy test kiểm chứng) → ghi kết quả pass/fail + thời gian + token. Không cài harness ở bước test này (harness cài riêng sau, khi đã duyệt).

**Quyết định 07/12/2026 (Trợ lý Chủ tịch, qua Giám đốc):** KHÔNG chạy test thật trên VM này. Các đội áp dụng kết luận "áp dụng có điều kiện" trong bản đánh giá mà không chờ test thật. Test thật chỉ làm sau trên máy test riêng, khi có người có thẩm quyền đồng ý và tự dán key vào Admin UI FCC. Việc đánh giá (id 38) hoàn thành; không còn việc chờ về FCC trên VM này.

## Rủi ro đã nêu (tóm tắt)

- **AGPL:** chỉ dùng nội bộ, không nhúng vào app bán.
- **Nhà cung cấp free không đáng tin thì loại:** chỉ dùng hãng đã tin (Google/Groq/DeepSeek...); aggregator lạ = rò rỉ code.
- **"Miễn phí" là hạn mức free của từng nhà cung cấp, không tạo thêm hạn mức.**
- **ToS hãng harness:** Claude Code/Codex qua FCC có thể bị hãng cấm bất cứ lúc nào; ưu tiên harness mở.
- **Repo giả mạo:** chỉ dùng đúng repo chính chủ; installer tải thêm nhiều installer hãng khác.
- **Key lưu file text trên máy dev:** máy dùng chung tài khoản là lộ key.
- **Chưa kiểm chứng hết:** chưa đọc toàn bộ code (repo lớn), chưa kiểm tra telemetry của FCC (chỉ biết RTK kèm theo có telemetry và installer tự tắt bằng `RTK_TELEMETRY_DISABLED=1`); chưa test chạy thật (kẹt như trên).

---

*Ghi chú kiểm chứng: README + LICENSE + pyproject.toml đọc toàn bộ ngày
06/12/2026; commit đã xem `88a00ba0388e7658b4bfe4bb36ac66418dd5ce62`.
Bản clone đọc xong đã xóa khỏi máy ảo (không giữ code chưa chạy).*
