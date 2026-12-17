// R16g — việc 139 (S14): test khóa lỗi "control dùng chung" _signDatePicker
// (R16f, CI Windows step 9 run 28 FAIL: InvalidOperationException "Specified
// element is already the logical child of another element" — RefreshDetail()
// thêm _signDatePicker vào attachRow mới mà không gỡ khỏi attachRow cũ).
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI step 9.
// Đỏ trên code cũ: DB dùng chung đã có HĐ ChuaKy; ShowContract(A) gọi Refresh()
// → SelectionChanged gọi RefreshDetail() lần 1 (gắn picker) rồi Refresh() gọi
// RefreshDetail() lần 2 ngay trong cùng 1 lần Refresh → ném ở lần thêm thứ 2
// (xem DANH-GIA-R16f.md §1.2). Sau sửa (gỡ khỏi cha cũ trước khi thêm lại),
// picker giữ nguyên instance nên ngày ký đã chọn không đổi qua mọi refresh.
using System.IO;
using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R16SignDateChecks
{
    public static void RunR16SignDateChecks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R16g S14 giu ngay ky qua refresh: chon lai A-B-A + thu tien + ky dung ngay da chon", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var manager = AppState.Tasks!.CurrentUser;
            var tempDir = Path.Combine(Path.GetTempPath(), "ttpro-r16g-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                var (contractAId, contractBId) = UiChecks.Ui(window, () => SeedTwoContracts(db, manager, tempDir));

                // Mở S14: trên code cũ, ShowContract(A) ném ngay ở RefreshDetail()
                // lần 2 trong cùng 1 lần Refresh() (xem ghi chú đầu file).
                var view = UiChecks.Ui(window, () =>
                {
                    var v = new ContractsView(db, () => AppState.Tasks!.CurrentUser);
                    WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                    return v;
                });
                UiChecks.Ui(window, () => view.ShowContract(contractBId));
                UiChecks.Ui(window, () => view.ShowContract(contractAId));
                UiChecks.Ui(window, () => view.UpdateLayout());
                AssertContractADetail(window, view);

                // Chọn lại A → B → A lần nữa: bất kỳ RefreshDetail() nào sau lần
                // đầu có picker cũng phải không ném (DANH-GIA-R16f.md §1.3).
                UiChecks.Ui(window, () => view.ShowContract(contractBId));
                UiChecks.Ui(window, () => view.ShowContract(contractAId));
                UiChecks.Ui(window, () => view.UpdateLayout());
                AssertContractADetail(window, view);

                // Ngày ký giữ nguyên qua Refresh(): đặt 15/12/2026 → Refresh() →
                // đọc lại phải vẫn 15/12/2026, không về hôm nay.
                var picker = UiChecks.Ui(window, () => UiChecks.Descendants<DatePicker>(view).FirstOrDefault());
                UiChecks.Assert(picker is not null, "R16g: S14 thiếu DatePicker ngày ký");
                var chosen = new DateTime(2026, 12, 15);
                UiChecks.Ui(window, () => { picker!.SelectedDate = chosen; });
                UiChecks.Ui(window, () => view.Refresh());
                UiChecks.Ui(window, () => view.UpdateLayout());
                var kept = UiChecks.Ui(window, () => picker!.SelectedDate);
                UiChecks.Assert(kept == chosen,
                    $"R16g: ngày ký sau Refresh là {(kept is null ? "null" : kept.Value.ToString("dd/MM/yyyy"))}, kỳ vọng 15/12/2026");

                // Refresh sau thao tác: bấm [Đã thu tiền] đợt đầu → hộp PromptDialog
                // (ô nhập đã có sẵn "Chuyển khoản") → [Lưu] → Run() → Refresh().
                var paidBtn = WpfDriver.FindButton(view, "Đã thu tiền");
                UiChecks.Assert(paidBtn is not null, "R16g: S14 thiếu nút 'Đã thu tiền'");
                WpfDriver.ClickBeginInvoke(paidBtn!);
                var dialog = UiChecks.WaitForWindow<PromptDialog>(window, "hộp đã thu tiền");
                UiChecks.Ui(window, () => dialog.UpdateLayout());
                var saveBtn = WpfDriver.FindButton(dialog, "Lưu");
                UiChecks.Assert(saveBtn is not null, "R16g: hộp đã thu tiền thiếu nút 'Lưu'");
                WpfDriver.ClickClose(dialog, saveBtn!);
                UiChecks.Ui(window, () => view.UpdateLayout());
                UiChecks.WaitFor(window,
                    () => new ContractService(db).ListInstallments(contractAId).First().Status == InstallmentStatus.DaThu,
                    "đợt 1 của HĐ A chuyển DaThu sau khi bấm 'Đã thu tiền'");
                var keptAfterPaid = UiChecks.Ui(window, () => picker!.SelectedDate);
                UiChecks.Assert(keptAfterPaid == chosen,
                    $"R16g: ngày ký sau khi thu tiền là {(keptAfterPaid is null ? "null" : keptAfterPaid.Value.ToString("dd/MM/yyyy"))}, kỳ vọng 15/12/2026");

                // Ký đúng ngày đã chọn: bấm [Đã ký] → SignDate phải là 15/12/2026.
                var sign = WpfDriver.FindButton(view, "Đã ký");
                // Việc 143 (gốc #2, việc 142 §2.2): IsEnabled là dependency
                // property — đọc ngoài Ui() ném trên luồng driver.
                var signEnabled = UiChecks.Ui(window, () => sign!.IsEnabled);
                UiChecks.Assert(sign is not null && signEnabled,
                    "R16g: nút 'Đã ký' thiếu hoặc mờ trước khi ký (HĐ A đã có đính kèm + lịch 100%)");
                WpfDriver.ClickBeginInvoke(sign!);
                UiChecks.WaitFor(window,
                    () => new ContractService(db).Get(contractAId)?.SignDate == new DateOnly(2026, 12, 15),
                    "HĐ A ký xong với SignDate 15/12/2026");
                return true;
            }
            finally
            {
                try { Directory.Delete(tempDir, recursive: true); } catch { /* file tạm, OS dọn sau */ }
            }
        });
    }

    private static void AssertContractADetail(MainWindow window, ContractsView view)
    {
        var texts = UiChecks.Ui(window, () =>
            UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
        UiChecks.Assert(texts.Any(t => t.Contains("Ngày ký:", StringComparison.Ordinal)),
            "R16g: chọn HĐ A (ChuaKy) mà S14 không hiện 'Ngày ký:'");
        var sign = WpfDriver.FindButton(view, "Đã ký");
        UiChecks.Assert(sign is not null, "R16g: chọn HĐ A (ChuaKy) mà S14 thiếu nút 'Đã ký'");
    }

    /// <summary>Seed riêng của R16g (KHÔNG dùng R16Seed — private trong
    /// R16UiChecks.cs): 2 HĐ ChuaKy từ 2 báo giá đã duyệt (lịch mặc định 100%,
    /// tổng 132M). B ký qua service thành Đã ký (ngày 10/12/2026) để làm HĐ
    /// đối chứng khi chọn lại; A được đính kèm scan trước để nút [Đã ký] sáng
    /// khi tới bước ký qua nút bấm.</summary>
    private static (long ContractAId, long ContractBId) SeedTwoContracts(AppDb db, User manager, string tempDir)
    {
        var quoteSvc = new QuoteService(db);
        var contractSvc = new ContractService(db);
        long Insert(string quoteCode, string projectCode)
        {
            var projectId = SharedSeed.InsertProject(db, projectCode, "Căn hộ R16G");
            var quoteId = SharedSeed.InsertQuote(db, quoteCode, QuoteStatus.Nhap,
                manager.Id, "Nguyễn Văn Mẫu", "Căn hộ R16G",
                "Nguyễn Văn Mẫu", "Căn hộ R16G", "0900000001", "Số 1 đường Mẫu",
                projectId, DealStage.BaoGia, null, 30,
                ("Tủ bếp gỗ công nghiệp", 80_000_000L), ("Kệ tivi + tủ áo", 40_000_000L));
            quoteSvc.SaveSchedule(manager, quoteId, PaymentScheduleSettings.Default(), 132_000_000);
            quoteSvc.Approve(manager, quoteId);
            return contractSvc.CreateFromQuote(manager, quoteId).Id;
        }

        var contractAId = Insert("BG-R16G", "DA-R16G");
        var contractBId = Insert("BG-R16H", "DA-R16H");
        contractSvc.RegisterAttachment(manager, contractBId, WriteScan(tempDir, "scan-b.jpg"));
        contractSvc.Sign(manager, contractBId, new DateOnly(2026, 12, 10));
        contractSvc.RegisterAttachment(manager, contractAId, WriteScan(tempDir, "scan-a.jpg"));
        return (contractAId, contractBId);
    }

    private static string WriteScan(string tempDir, string name)
    {
        var path = Path.Combine(tempDir, name);
        File.WriteAllBytes(path, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3 });
        return path;
    }
}
