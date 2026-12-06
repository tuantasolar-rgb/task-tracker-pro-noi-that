# BÁO CÁO KIỂM NHANH — Sửa ghi log crash cho 1.2.1 (FormatExceptionChain)

> **Kết luận: ĐẠT — đủ điều kiện đóng gói 1.2.1.**
> **Ngày kiểm:** 06/12/2026 (chiều, giờ VN). **Người kiểm:** Phòng Kiểm thử độc lập.
> **Bối cảnh:** app 1.2.0 cài xong, selfcheck OK, nhưng tắt ngay khi mở cửa trên máy thật (3 lần crash cùng chữ ký: 04/12, 06/12 10:44, 06/12 14:48). Log cũ chỉ ghi `ex.Message + ex.StackTrace` của lớp ngoài nên không chẩn đoán được — lớp ngoài thường là `TargetInvocationException` với message vô nghĩa, nguyên nhân thật nằm ở `InnerException`. Đội Code sửa duy nhất `App.xaml.cs`: thêm `FormatExceptionChain` ghi toàn bộ chuỗi lỗi và nối vào cả 4 chỗ ghi log.

## 1. Phạm vi sửa — đúng 1 file, không đụng gì khác

- `find` file đổi sau giờ đóng gói 1.2.0 (12:30): **chỉ `code/src/TaskTrackerPro.Wpf/App.xaml.cs`**.
- `releases/` vẫn chỉ có v1.0.0–v1.2.0; `packaging/TaskTrackerPro.iss` vẫn `MyAppVersion "1.2.0"`; không file phiên bản nào đổi.
- Diff `App.xaml.cs` với commit 1.2.0 (`0590dd36`): chỉ thêm `using System.Text;`, thêm phương thức `FormatExceptionChain` (mới), và đổi **đúng 4 chỗ ghi log** — không đổi luồng điều khiển, không đổi nội dung MessageBox, không đổi mã thoát.

## 2. Đọc code — chuỗi lỗi ghi đủ các cấp

`FormatExceptionChain` (App.xaml.cs:63):
- Vòng lặp `for (var e = ex; e is not null; e = e.InnerException)` — đi hết chuỗi, kể cả `InnerException` của `TargetInvocationException` (trường hợp crash khi tạo MainWindow qua StartupUri).
- Mỗi cấp ghi `[Lỗi cấp {level}] {FullName}: {Message}` + stack trace (nếu có).
- Cắt sau cấp 10 (ghi tới cấp 10, 11 cấp tổng cộng) kèm dòng `[...] chuỗi lỗi quá dài, cắt ở cấp 10.` — chống log phình vô hạn khi chuỗi lỗi có vòng lặp.
- Không ném lỗi: đầu vào null trả `""` (vòng lặp không chạy); stack null thì bỏ qua.

4 chỗ ghi log đã nối (đủ 4/4):
1. `AppDomain.CurrentDomain.UnhandledException` — thay `ex?.StackTrace` bằng `FormatExceptionChain(ex)` (giữ guard null).
2. `DispatcherUnhandledException` — thay `args.Exception.StackTrace` bằng `FormatExceptionChain(args.Exception)`.
3. `catch` khởi động (`StartApp`) — thay `ex.Message + StackTrace` bằng `FormatExceptionChain(ex)`.
4. `catch` self-check — cả 2 nơi ghi (file `ttpro_selfcheck.log` + `LogStartupError`) đều dùng `FormatExceptionChain(ex)`.

## 3. Chạy lại — không hồi quy

- Build WPF Release: **0 warning / 0 error**.
- SmokeTest: **111/111 PASS**.
- DashboardWebProbe: **27/27 PASS**.

## 4. Kiểm chứng logic bằng chương trình mẫu — 9/9 PASS

Phương thức được **trích nguyên văn từ App.xaml.cs** (trích bằng brace-matching, không gõ lại — check T5 đối chiếu text PASS), chạy trong chương trình console vì WPF không chạy được trên VM:

| Check | Kết quả |
|---|---|
| T1 chuỗi 3 cấp (TargetInvocationException → InvalidOperationException → ArgumentNullException, mỗi cấp có stack thật) | Đủ tên type đầy đủ + message + stack 3 cấp |
| T1d chuỗi ngắn | Không có dòng cắt |
| T2 chuỗi 12 cấp | Ghi tới cấp 10 + dòng cắt; **không** ghi cấp 11 |
| T3 ngoại lệ chưa throw (không stack) | Ghi cấp 0, không ném lỗi |
| T4 đầu vào null | Trả `""`, không ném lỗi |

Mẫu output (chuỗi 3 cấp) — đúng thứ cần để chẩn đoán crash trên máy thật lần tới:
```
[Lỗi cấp 0] System.Reflection.TargetInvocationException: Exception has been thrown by the target of an invocation.
   at ...BuildChain() ...
[Lỗi cấp 1] System.InvalidOperationException: Không tạo được MainWindow: khởi tạo DB thất bại.
   at ...BuildChain() ...
[Lỗi cấp 2] System.ArgumentNullException: Đường dẫn DB null. (Parameter 'dbPath')
   at ...BuildChain() ...
```

## 5. Ghi nhận (không FAIL, không chặn đóng gói)

- **Giới hạn nhỏ:** `FormatExceptionChain` chỉ đi theo chuỗi `InnerException` đơn — `AggregateException` có nhiều inner cùng lúc (danh sách `InnerExceptions`) thì chỉ ghi inner đầu tiên. Các đường khởi động/self-check không sinh `AggregateException` nên không ảnh hưởng vòng này; nếu sau này có đường dùng `Task.WhenAll` thì bổ sung.
- **Không test được GUI trên VM** (WPF không chạy được trên Linux) — đúng như Giám đốc đã nói. Phần ghi log đã kiểm bằng chương trình mẫu; lần crash tới trên máy thật (nếu còn) sẽ là bằng chứng cuối.

## 6. Đề nghị

**Đủ điều kiện đóng gói 1.2.1** theo quy trình 1.1.1 (chỉ sửa log, không sửa hành vi). Sau khi CI xanh, Kiểm thử độc lập sẽ kiểm chứng bộ cài 1.2.1 như các vòng trước rồi mới trình Chủ tịch test máy thật.

## 7. Bằng chứng kèm theo

- `test-team/evidence/smoketest-111-20261206-121.log` — SmokeTest 111/111.
- `test-team/evidence/dashboard-web-probe-27-20261206-121.log` — DashboardWebProbe 27/27.
- `test-team/evidence/logchain-test-20261206.log` — kiểm chứng logic 9/9 PASS (code: `test-team/evidence/logchain-test/Program.cs` + `FormatExceptionChain.extracted.cs` trích nguyên văn từ App.xaml.cs).

---
*Hết báo cáo. Phòng Kiểm thử độc lập — 06/12/2026.*
