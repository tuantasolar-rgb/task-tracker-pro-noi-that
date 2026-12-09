# Thử nghiệm addyosmani/agent-skills — test-driven-development + ci-cd-and-automation

> **Ngày:** 08/12/2026. **Người giao:** Giám đốc (việc bản đồ id 60),
> theo đề xuất Đợt 7. **Repo:** https://github.com/addyosmani/agent-skills
> (MIT, 123.366 sao lúc đánh giá). 2 skill thử: `test-driven-development`
> (618 dòng) + `ci-cd-and-automation` (651 dòng) — đã đọc toàn văn SKILL.md
> gốc trên GitHub.
>
> **Phương pháp:** như thử replica-skill 07/12 — dán nội dung skill (đã
> dịch thành prompt: lệnh tiếng Anh, nội dung tiếng Việt, format text
> có nhãn, không JSON) vào Gemini (`gemini.py generate --team research`,
> model `gemini-3.5-flash-lite`), rồi kiểm chứng kết quả bằng tay. Prompt
> thử lưu kèm: `THU-NGHIEM-addyosmani-prompt-tdd.txt`,
> `THU-NGHIEM-addyosmani-prompt-ci.txt` (tái dùng được cho lần sau).
>
> **Tuân thủ luật chơi:** chỉ thử, không sửa code app, không ship,
> không cài plugin Claude Code, không chạy script lạ, không đưa key vào
> skill. Code thử trong file này chỉ là **bản nháp dạng text**, không
> gộp vào app. Lần gọi TDD đầu tiên lỗi HTTP 503 (model quá tải), gọi
> lại sau 45 giây thì thành công — ghi rõ ở mục 4.
>
> **Tính năng chọn để thử TDD:** "Cảnh báo trùng lịch khi giao việc"
> (V1.2, Đợt 6). Chọn vì: nhỏ, logic thuần (không DB, không UI), chưa
> làm. Đặc tả đã neo vào code thật: `WorkTask` có `Code` (TT-000001),
> `AssigneeId` (long), `Status` (Moi/DangLam/ChoNghiemThu/HoanThanh/
> Huy), `StartDate` (DateOnly?), `DueDate` (DateOnly, bắt buộc). Quy
> tắc: cùng thợ, khoảng ngày giao nhau (bao cả ngày biên) thì cảnh báo;
> bỏ qua việc đã Hoàn thành/Hủy và chính việc đang sửa; StartDate null
> thì việc chỉ chiếm đúng DueDate.

## 1. Kết quả thử test-driven-development

### 1.1 Phát hiện stack — điểm đo quan trọng nhất, Gemini làm đúng

Gemini phát hiện đúng (theo đúng bước "Discover the Stack First" của
skill): **repo hiện KHÔNG có dự án xUnit/NUnit/MSTest nào** — `tests/`
chỉ có 3 console app (SmokeTest, DashboardWebProbe, WpfSmokeTest) chạy
bằng `dotnet run`. Kết luận đúng: **phải tạo dự án xUnit mới trước khi
bước RED chạy được**; lệnh chạy test sau đó là `dotnet test`. Đây là
phát hiện có giá trị thật cho Đội Code (xem mục 3a).

### 1.2 RED — 6 test, viết trước, đúng khuôn skill

Gemini viết test trước, theo Arrange-Act-Assert, tên DAMP
(`FindConflicts_When..._...`), một khái niệm một test, dùng `[Fact]`
và `[Theory]` (2 trường hợp HoanThanh/Huy gộp bằng InlineData). Đã bao
phủ: trùng một phần, chạm ngày biên (bao cả ngày biên), việc đơn ngày
(StartDate null ở việc cũ), khác thợ (không trùng), Hoàn thành/Hủy bị
bỏ qua, tự loại chính mình. Test được nêu là sẽ FAIL vì class chưa tồn
tại — đúng tinh thần RED.

**Thiếu sót đã bắt được khi kiểm chứng (Gemini không tự nêu):**
- Không có test **bao trùm** (một khoảng ngày nằm trọn trong khoảng
  kia) và **trùng khít toàn bộ** — 2 trường hợp biên cơ bản của kiểm
  tra giao nhau.
- Không có test **việc mới là việc đơn ngày** (StartDate null ở việc
  mới) — chỉ có việc cũ đơn ngày.
- Không có test danh sách rỗng / không có việc nào.

### 1.3 GREEN — code tối thiểu, logic đúng

```csharp
public static class ScheduleConflictChecker
{
    public static IEnumerable<WorkTask> FindConflicts(WorkTask newTask, IEnumerable<WorkTask> existingTasks)
    {
        if (newTask == null || existingTasks == null) yield break;
        DateOnly newStart = newTask.StartDate ?? newTask.DueDate;
        DateOnly newEnd = newTask.DueDate;
        foreach (var task in existingTasks)
        {
            if (task.Code == newTask.Code) continue;
            if (task.AssigneeId != newTask.AssigneeId) continue;
            if (task.Status == WorkTaskStatus.HoanThanh || task.Status == WorkTaskStatus.Huy) continue;
            DateOnly taskStart = task.StartDate ?? task.DueDate;
            DateOnly taskEnd = task.DueDate;
            bool isOverlap = (newStart <= taskEnd) && (newEnd >= taskStart);
            if (isOverlap) yield return task;
        }
    }
}
```

Logic giao nhau bao cả ngày biên đúng đặc tả; xử lý StartDate null
đúng; bộ lọc (tự mình / khác thợ / Hoàn thành-Hủy) đúng thứ tự. **Lệch
nhỏ so với skill:** 2 dòng guard `null` không có test nào yêu cầu —
trái quy tắc "minimum code" của bước GREEN (code chỉ viết đủ để test
đậu). Ngoài ra Gemini tự ghi namespace model là "giả định"
(`TaskTrackerPro.Core.Models`) và mã việc ví dụ là `TSK-001` (thật là
`TT-000001`) — chi tiết nhỏ nhưng cho thấy nó không đọc code thật.

### 1.4 REFACTOR + TỰ KIỂM — phần yếu nhất của lần thử

Gemini kết luận code đã gọn, không cần sửa gì thêm — kết quả này chấp
nhận được (code GREEN tối thiểu thường không cần refactor), nhưng nó
viết "chạy lại toàn bộ kiểm thử để xác nhận" **như thể đã chạy** —
thực tế không chạy được (xem mục 4). Phần TỰ KIỂM thành thật về rào
cản xUnit nhưng **không tự bắt** 3 test biên thiếu (mục 1.2) và 2 dòng
guard chưa có test — phải có lượt kiểm chứng tay mới thấy.

### 1.5 Phần skill không chuyển được sang Gemini

Gemini tự nêu đúng 2 phần: **Browser Testing with DevTools** (cần
Chrome DevTools MCP — môi trường Gemini qua API không có) và **dùng
subagent để viết test** (không có subagent ở đây). Ví dụ trong skill
là TypeScript — Gemini đã dịch sang C#/xUnit đúng, không copy code
TypeScript.

## 2. Kết quả thử ci-cd-and-automation

Đối tượng rà: `.github/workflows/build-installer.yml` hiện có (1 job
`build` trên windows-latest: checkout → .NET 8 → app.ico → SmokeTest
+ WpfSmokeTest → publish → manifest SHA256 → Inno Setup → verify cài
đặt im lặng → release + receipt → upload artifact → failure receipt).

### 2.1 Bảng cổng kiểm tra — Gemini chấm đúng gần hết

| Cổng (dịch sang .NET) | Kết quả | Bằng chứng trong workflow |
|---|---|---|
| Lint (`dotnet format`) | THIẾU | Không có bước format nào |
| Type check (build + warnings as errors) | THIẾU | Có `dotnet publish` (lỗi kiểu vẫn fail build) nhưng không có `TreatWarningsAsErrors` / `--warnaserror` riêng |
| Unit tests (`dotnet test`) | THIẾU | Chỉ có SmokeTest/WpfSmokeTest chạy bằng `dotnet run` — **không phải** `dotnet test`, không có dự án xUnit |
| Build (`dotnet publish`) | CÓ | Bước Publish WPF self-contained |
| Integration (API/DB) | MỘT PHẦN | SmokeTest có chạm SQLite nhưng không phải test tích hợp chuẩn |
| E2E | CÓ (dạng khác) | Bước Verify silent install = kiểm tra đầu-cuối cho installer desktop — chấp nhận được khi dịch sang desktop |
| Security audit (`dotnet list package --vulnerable`) | THIẾU | Không có bước quét lỗ hổng NuGet |
| Bundle size | MỘT PHẦN | Có ghi kích thước exe + receipt, không có ngưỡng chặn tự động |
| Chạy trên mọi PR + push main | THIẾU | Chỉ push main + workflow_dispatch (đội làm trực tiếp trên main) |
| Lỗi chặn merge | CHƯA XÁC MINH ĐƯỢC | Thuộc cài đặt branch protection trên GitHub, không nằm trong YAML |
| CI phản hồi về vòng lặp dev | CÓ | `build-progress.txt` + `BUILD-FAILED.md` commit ngược về main |
| Secrets trong Secrets Manager | MỘT PHẦN | Dùng `secrets.GITHUB_TOKEN`, không lộ secret; không có dịch vụ ngoài |
| Rollback | CÓ (xem lưu ý dưới) | Xóa release/tag v2.0.0 cũ rồi tạo lại; gỡ cài đặt được kiểm tra |
| Dưới 10 phút | CHƯA XÁC MINH ĐƯỢC | Không có `timeout-minutes`, cần số liệu chạy thật |

**Lưu ý kiểm chứng (Gemini chấm hào phóng 1 chỗ):** "Rollback CÓ" là
chấm mềm — xóa/tạo lại release cùng phiên bản v2.0.0 **không phải**
rollback theo nghĩa skill (triển khai lại phiên bản cũ hơn, vd.
v1.1.0, khi v2.0.0 lỗi). Workflow không có cơ chế đó; việc gỡ cài đặt
chỉ là kiểm tra, không phải rollback. Còn lại 13/14 dòng chấm đúng.

### 2.2 Điểm mạnh — workflow hiện tại vượt khuôn mẫu chung của skill

Gemini nêu đúng 4 điểm (đã đối chiếu lại với file thật): verify cài
đặt im lặng rất kỹ (đối chiếu từng file theo hash manifest, shortcut
Desktop/Start Menu lấy từ registry Shell Folders, khóa uninstall
`{AppId}_is1`, dữ liệu `tasktracker.db` còn nguyên sau gỡ); mở app
thật 15 giây và kiểm tra log lỗi khởi động; gỡ cài đặt rồi kiểm tra
thư mục/shortcut biến mất nhưng dữ liệu còn; receipt + failure
receipt tự động commit về main. **Kết luận: skill bổ sung cổng tĩnh
còn thiếu, không thay thế bước verify vốn đã mạnh hơn khuôn mẫu.**

### 2.3 Đề xuất cải tiến — YAML cụ thể, dùng được ngay (đã kiểm chứng cú pháp bằng mắt)

Xếp theo giá trị, Gemini đề xuất — đã rà lại, đúng chuẩn .NET:

**1. Job quality-gate chạy nhanh, fail-fast trước job đóng gói** (giá
trị cao nhất). Tiền đề: cần thêm `.editorconfig` (quy tắc format) và
`TreatWarningsAsErrors=true` trong `.csproj` (hoặc `--warnaserror` ở
lệnh build).
```yaml
  quality-gate:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.x'
      - run: dotnet format --verify-no-changes
      - run: dotnet build code/src/TaskTrackerPro.Wpf/TaskTrackerPro.Wpf.csproj -c Release --warnaserror
      - run: dotnet list code/src/TaskTrackerPro.Wpf/TaskTrackerPro.Wpf.csproj package --vulnerable --include-transitive
```

**2. Concurrency guard + timeout + cache** (rẻ, làm ngay được):
```yaml
concurrency:
  group: ${{ github.workflow }}-${{ github.ref }}
  cancel-in-progress: true
# job build: timeout-minutes: 15
# setup-dotnet: cache: true, cache-dependency-path: 'code/**/*.csproj'
```

**3. `dotnet test` — CHỈ sau khi có dự án xUnit.** Gemini nêu đúng
tiền đề này (không đề xuất thêm bước test mù vào CI khi chưa có dự án
test). Đây là điểm đo tốt: nó không bịa ra bước test chạy được.

**Không đề xuất trong lần này (Gemini không nêu, ghi thêm để khỏi
quên):** Dependabot, vai trò Build Cop, version hardcode v2.0.0 trong
workflow (bump tay) — để vòng rà sau.

### 2.4 Phần skill không áp dụng được — Gemini phán đúng

Preview deployment (Vercel), staging server, feature flag dạng hạ tầng
mạng, giới hạn bundle size kiểu web — đều không khớp app desktop
offline-first (installer self-contained hàng chục MB là bình thường).
Gemini không cố ép các mục này vào, phán "không áp dụng" có lý do rõ
ràng. Phần TỰ KIỂM của nó cũng tách đúng: cái nào xem được từ YAML,
cái nào phải xem cài đặt GitHub (branch protection, thời gian chạy
thật).

## 3. Trả lời 2 điểm Giám đốc yêu cầu đo

### (a) Agent có tuân cổng kiểm tra không?

**TDD — tuân trên giấy, chưa chứng minh bằng chạy thật.** Gemini đi
đúng thứ tự RED → GREEN → REFACTOR, phát hiện stack trước khi viết
test (điểm bắt buộc của skill), dùng AAA/DAMP/`[Theory]`, tự kiểm theo
checklist Verification và nêu phần không chuyển được. Nhưng: thiếu 3
test biên, thêm 2 dòng guard không có test, và **không có test nào
được biên dịch/chạy thật** — vòng lặp RED/GREEN chỉ là suy luận (xem
mục 4). Điểm tuân thủ: khoảng 7/10 (trừ điểm ở test biên thiếu, guard
thừa, và bước verification không thực thi được).

**CI — tuân tốt, chấm chính xác.** 13/14 dòng trong bảng cổng đúng
(1 dòng rollback chấm mềm). Đề xuất cải tiến đúng chuẩn .NET, có xếp
thứ tự giá trị, nêu đúng tiền đề (xUnit, .editorconfig). Điểm tuân
thủ: khoảng 9/10.

### (b) File workflow có tốt lên không?

**Chưa tốt lên ngay** — lần thử này chỉ rà + đề xuất, **không sửa
file workflow thật** (đúng luật: Nghiên cứu không sửa code). Nhưng
đề xuất ở mục 2.3 là **dùng được ngay** khi Đội Code áp: job
quality-gate + concurrency/timeout/cache là 2 thay đổi nhỏ, không động
vào bước verify. Nếu áp cả 2, workflow sẽ có đủ 3 cổng tĩnh còn thiếu
(format, warnings-as-errors, quét lỗ hổng) mà hiện tại đang trống.

## 4. Giới hạn của lần thử này (nói thẳng)

1. **Không có test nào được chạy thật.** Gemini qua API không có
   quyền vào repo, không có `dotnet`, không chạy được `dotnet test`.
   Toàn bộ "RED fail / GREEN pass" trong lần thử TDD là suy luận từ
   code, không phải bằng chứng chạy. Bước Verification của skill
   ("full suite passes") **không thể thỏa bằng cách thử này** — phải
   đợi Đội Code tạo dự án xUnit và chạy thật mới kết luận được test
   có đậu hay không.
2. **Không xác minh được runtime của workflow** (thời gian chạy thật,
   branch protection có chặn merge thật không) — chỉ xem được YAML.
3. **Lần gọi TDD đầu lỗi HTTP 503** (model quá tải), gọi lại sau 45
   giây mới thành công. Model nhỏ hay quá tải giờ cao điểm — lần thử
   sau nên gọi lệch giờ hoặc thử lại 1 lần trước khi kết luận model
   hỏng.
4. **Code thử chỉ là bản nháp text trong file này**, không nằm trong
   repo, không biên dịch. Muốn dùng phải qua Đội Code tạo dự án test
   rồi chạy `dotnet test` thật.
5. Chưa đọc các file tham chiếu của skill (`references/testing-
   patterns.md`, `definition-of-done.md`) — chỉ thử 2 SKILL.md chính.

## 5. Kết luận: CÓ áp dụng cả 2 skill — với điều chỉnh

1. **test-driven-development — áp dụng cho tính năng mới (logic
   thuần).** Quy trình: Đội Code tạo dự án xUnit trước (tiền đề bắt
   buộc — hiện chưa có); mỗi tính năng logic mới đi theo RED →
   GREEN → REFACTOR; test đặt tên DAMP, AAA, một khái niệm một test;
   **bắt buộc chạy `dotnet test` thật** (không chấp nhận "suy luận là
   đậu" như trong lần thử này). Phần DevTools MCP + subagent bỏ (không
   có trong môi trường đội). Lưu ý bài học lần thử: khi review kết quả
   TDD của Gemini phải kiểm tra test biên (bao trùm, trùng khít, việc
   đơn ngày ở cả 2 phía) và cấm code guard không có test.
2. **ci-cd-and-automation — áp dụng làm checklist rà workflow + thêm
   job quality-gate.** Đề xuất giao Đội Code: (1) thêm job
   quality-gate (format + warnaserror + quét lỗ hổng) + concurrency/
   timeout/cache; (2) tạo dự án xUnit rồi mới thêm bước `dotnet test`
   vào CI. Phần PR/preview/staging/feature-flag/bundle-size của skill
   không áp dụng (đội làm trực tiếp trên main, app desktop offline).
3. **Công chuyển đổi:** rẻ. Prompt mẫu đã có sẵn trong 2 file
   `THU-NGHIEM-addyosmani-prompt-*.txt` — lần sau chỉ cần thay đặc tả
   tính năng / file workflow mới. Mỗi lần thử ~1 giờ kể cả kiểm chứng
   tay. Phần tốn công thật nằm ở Đội Code (tạo dự án xUnit, thêm job
   CI), không nằm ở Nghiên cứu.
4. **Đề xuất tiếp theo:** sau khi Đội Code tạo xong dự án xUnit, thử
   lại TDD trên 1 tính năng thật (vd. chính `ScheduleConflictChecker`
   này) với vòng chạy `dotnet test` thật để đo lần 2 — lúc đó mới kết
   luận chắc chắn skill chạy được end-to-end trong quy trình đội.
5. **Không dùng:** pipeline còn lại của repo (spec-driven, planning,
   agents, hooks, slash command) — để vòng thử sau nếu cần; lần này
   chỉ thử 2 skill Giám đốc giao.

---

*Tuân thủ: chỉ nghiên cứu, không sửa code app, không ship, không cài
plugin, không chạy script lạ. Mọi kết quả Gemini đều đã kiểm chứng
lại bằng tay với file thật (Models.cs, workflow build-installer.yml)
trước khi ghi vào file này.*
