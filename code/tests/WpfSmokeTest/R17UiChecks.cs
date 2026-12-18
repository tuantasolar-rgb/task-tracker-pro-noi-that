// R17 — WpfSmokeTest: S17 Tài chính (P&L): lọc + 4 KPI + bảng P&L + khối tồn kho
// + nút [Xuất báo cáo (in/PDF)] / [Xuất Excel] / [Xem kho]; ẩn theo vai trò
// (Sale chỉ doanh thu, Thủ kho ẩn biên). Chỉ BUILD trên VM Linux (WPF cần
// Windows); check chạy thật trên CI runner. View dựng trực tiếp (trừ R17e mở
// qua MainWindow.Show để kiểm đường nối thật) rồi đặt vào ContentHost để đo/đọc
// UI thật. Việc 128 (SPEC-N10): HĐ ký qua service thật — seed file scan giả
// (JPEG 7 byte, mẫu R16) + RegisterAttachment rồi Sign, không còn backfill SQL;
// lịch mặc định 40/40/20 nên Sign qua được kiểm tra tổng 100%.
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R17UiChecks
{
    public static void RunR17Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R17a S17 mo duoc: 4 KPI + bang P&L (148,5M/20,5M/128M/86.2%) + ton kho + 3 nut", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R17Seed.InsertFinance(db));
            var view = UiChecks.Ui(window, () =>
            {
                var v = new FinanceView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var label in new[]
            {
                "Tài chính", "Tổng doanh thu", "Tổng giá vốn", "Lợi nhuận gộp", "Biên lợi nhuận TB",
                "148.500.000 đ", "20.500.000 đ", "128.000.000 đ", "86.2%",
                "Căn hộ R17A", "Doanh thu", "Giá vốn", "Lợi nhuận gộp", "Biên %", "Cờ",
                "Chưa có hợp đồng — chưa tính P&L", "Căn hộ R17D", "132.000.000 đ",
                "Giá trị tồn kho", "49.500.000 đ", "VAN-R17A",
            })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R17a: S17 thiếu '{label}'");
            // Việc 143 (gốc #7, việc 142 §2.7): "Tháng này"/"Quý này"/"Năm nay"/
            // "Tất cả" là item trong ComboBox kỳ báo cáo (FinanceView.cs:108-111),
            // không phải TextBlock — đọc TextBlock không bao giờ thấy.
            var periods = UiChecks.Ui(window, () =>
                UiChecks.Descendants<ComboBox>(view)
                    .First(c => c.Items.Contains("Tháng này"))
                    .Items.Cast<string>().ToList());
            foreach (var period in new[] { "Tháng này", "Quý này", "Năm nay", "Tất cả" })
                UiChecks.Assert(periods.Contains(period), $"R17a: S17 thiếu kỳ '{period}'");
            foreach (var button in new[] { "Xuất báo cáo (in/PDF)", "Xuất Excel", "Xem kho" })
                UiChecks.Assert(WpfDriver.FindButton(view, button) is not null, $"R17a: S17 thiếu nút '{button}'");
            return true;
        });

        runner.Check("R17f S17 Xuat PDF that tu RenderText that: file ghi duoc + header %PDF- + >100KB", () =>
        {
            // Việc 157 (R13e): RenderText nối Environment.NewLine ("\r\n" trên Windows)
            // — đường S17 chỉ khóa được bằng ExportPdf thật trên Windows. Với code cũ,
            // ExportPdf ném ArgumentException ('\r') → check FAIL.
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R17Seed.InsertFinance(db));
            var text = UiChecks.Ui(window, () =>
            {
                var report = new FinanceService(db).GetReport(AppState.Tasks!.CurrentUser, FinanceFilter.All);
                return FinanceService.RenderText(report);
            });
            UiChecks.Assert(text.Contains("BÁO CÁO TÀI CHÍNH (P&L)", StringComparison.Ordinal), "R17f: RenderText thiếu tiêu đề P&L");
            // File PDF thật qua PrintService.ExportPdf, mẫu R13e.
            var path = Path.Combine(Path.GetTempPath(), "R17f-" + Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                var ok = PrintService.ExportPdf("Báo cáo Tài chính (P&L)", text, path);
                UiChecks.Assert(ok && File.Exists(path), "R17f: ExportPdf không ghi được file");
                var bytes = File.ReadAllBytes(path);
                UiChecks.Assert(bytes.Length > 100_000,
                    $"R17f: file PDF phải >100KB do nhúng font, thực tế {bytes.Length}");
                UiChecks.Assert(Encoding.ASCII.GetString(bytes, 0, 5) == "%PDF-",
                    "R17f: file không có header %PDF-");
                var ascii = Encoding.ASCII.GetString(bytes);
                UiChecks.Assert(ascii.Contains("DejaVuSans", StringComparison.Ordinal)
                    && ascii.Contains("/ToUnicode", StringComparison.Ordinal),
                    "R17f: PDF phải nhúng font DejaVu + ToUnicode (giữ dấu)");
            }
            finally
            {
                try { File.Delete(path); } catch { /* file tạm, OS dọn sau */ }
            }

            return true;
        });

        runner.Check("R17b Thu kho xem duoc gia von, an bien loi nhuan", () =>
        {
            // Việc 138 (#3): user "Anh ThuKho R17" do seed InsertFinance của
            // R17a tạo — tự đảm bảo seed trước khi SwitchUser (không có user
            // thì SwitchUser ném "Sequence contains no matching element").
            // InsertFinance cũng là nguồn số P&L mà check này assert.
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R17Seed.EnsureFinance(db));
            UiChecks.SwitchUser(window, "Anh ThuKho R17", "Kho");
            var view = UiChecks.Ui(window, () =>
            {
                var v = new FinanceView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Tổng giá vốn", StringComparison.Ordinal)), "R17b: Thủ kho không thấy 'Tổng giá vốn'");
            UiChecks.Assert(texts.Any(t => t.Contains("20.500.000 đ", StringComparison.Ordinal)), "R17b: Thủ kho không thấy số giá vốn");
            UiChecks.Assert(texts.Any(t => t.Contains("Giá trị tồn kho", StringComparison.Ordinal)), "R17b: Thủ kho không thấy khối tồn kho");
            UiChecks.Assert(!texts.Any(t => t.Contains("Biên lợi nhuận", StringComparison.Ordinal)), "R17b: Thủ kho vẫn thấy 'Biên lợi nhuận'");
            UiChecks.Assert(!texts.Any(t => t.Contains("Biên %", StringComparison.Ordinal)), "R17b: Thủ kho vẫn thấy cột 'Biên %'");
            UiChecks.Assert(!texts.Any(t => t.Contains("86.2%", StringComparison.Ordinal)), "R17b: Thủ kho vẫn thấy số biên 86.2%");
            return true;
        });

        runner.Check("R17c Sale chi xem doanh thu: an gia von, lai-lo, ton kho", () =>
        {
            // Việc 138 (#3): như R17b — user "Anh Sale R17" do seed R17a tạo.
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R17Seed.EnsureFinance(db));
            UiChecks.SwitchUser(window, "Anh Sale R17", "Báo giá");
            var view = UiChecks.Ui(window, () =>
            {
                var v = new FinanceView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Tổng doanh thu", StringComparison.Ordinal)), "R17c: Sale không thấy 'Tổng doanh thu'");
            UiChecks.Assert(texts.Any(t => t.Contains("148.500.000 đ", StringComparison.Ordinal)), "R17c: Sale không thấy số doanh thu");
            UiChecks.Assert(!texts.Any(t => t.Contains("Tổng giá vốn", StringComparison.Ordinal)), "R17c: Sale vẫn thấy 'Tổng giá vốn'");
            UiChecks.Assert(!texts.Any(t => t.Contains("Lợi nhuận gộp", StringComparison.Ordinal)), "R17c: Sale vẫn thấy 'Lợi nhuận gộp'");
            UiChecks.Assert(!texts.Any(t => t.Contains("Giá trị tồn kho", StringComparison.Ordinal)), "R17c: Sale vẫn thấy khối tồn kho");
            UiChecks.Assert(WpfDriver.FindButton(view, "Xem kho") is null, "R17c: Sale vẫn thấy nút 'Xem kho'");
            // W6 (việc 130, bổ sung (c)): dòng mô tả tĩnh nhắc giá vốn/Lãi-Lỗ/biên
            // cũng ẩn với Sale (chỉ là chữ, không lộ số, nhưng ẩn cho nhất quán).
            UiChecks.Assert(!texts.Any(t => t.Contains("Lãi/lỗ từng công trình", StringComparison.Ordinal)), "R17c: Sale vẫn thấy dòng mô tả 'Lãi/lỗ từng công trình'");
            // Đối chứng: Quản lý vẫn thấy dòng mô tả đó.
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var managerView = UiChecks.Ui(window, () =>
            {
                var v = new FinanceView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => managerView.UpdateLayout());
            var managerTexts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(managerView).Select(t => t.Text).ToList());
            UiChecks.Assert(managerTexts.Any(t => t.Contains("Lãi/lỗ từng công trình", StringComparison.Ordinal)), "R17c: Quản lý không thấy dòng mô tả 'Lãi/lỗ từng công trình'");
            return true;
        });

        runner.Check("R17d Nut [Xem kho] goi mo S8 (Inventory)", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            string? opened = null;
            var view = UiChecks.Ui(window, () =>
            {
                var v = new FinanceView(db, () => AppState.Tasks!.CurrentUser, screen => opened = screen);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            UiChecks.Ui(window, () =>
                WpfDriver.FindButton(view, "Xem kho")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
            UiChecks.Assert(opened == Navigation.Inventory, $"R17d: [Xem kho] mở '{opened}' thay vì Inventory");
            return true;
        });

        runner.Check("R17e Bam dong P&L mo S14 dung HD cua du an do (ma HD trong chi tiet)", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            // Mã HĐ kỳ vọng của dự án R17A (seed R17a) — assert đúng MÃ, không chỉ
            // tên màn: bấm nhầm HĐ khác vẫn mở S14 nhưng chi tiết sẽ hiện mã khác.
            var expected = UiChecks.Ui(window, () => ContractOfQuote(db, "BG-R17A"));
            var view = UiChecks.Ui(window, () =>
            {
                // Mở S17 qua MainWindow.Show để đi đúng đường nối thật
                // (FinanceScreen truyền ShowContract) thay vì dựng FinanceView tay.
                window.Show(Navigation.Finance);
                return (FinanceView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            UiChecks.Ui(window, () =>
            {
                var row = UiChecks.Descendants<Grid>(view)
                    .First(g => g.MinHeight >= 56 && g.Children.OfType<TextBlock>()
                        .Any(t => t.Text.Contains("Căn hộ R17A", StringComparison.Ordinal)));
                UiChecks.Assert(row.Children.OfType<TextBlock>()
                        .Any(t => t.Text.Contains(expected.Code, StringComparison.Ordinal)),
                    $"R17e: dòng P&L phải hiện đúng mã HĐ {expected.Code}");
                row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseLeftButtonUpEvent,
                });
            });
            var host = UiChecks.Ui(window, () =>
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content);
            UiChecks.Assert(host is ContractsView, "R17e: bấm dòng phải mở S14 (ContractsView)");
            var contractsView = (ContractsView)host!;
            UiChecks.Ui(window, () => contractsView.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(contractsView).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains(expected.Code, StringComparison.Ordinal)),
                $"R17e: S14 phải mở đúng HĐ {expected.Code}, thực tế chi tiết không chứa mã này");
            return true;
        });
    }

    // (CurrentView không dùng — mỗi check tự dựng FinanceView mới với callback riêng.)

    /// <summary>Mã + Id HĐ của báo giá <paramref name="quoteCode"/> (R17e cần
    /// mã để assert S14 mở đúng HĐ sau khi bấm dòng P&L).</summary>
    private static (long Id, string Code) ContractOfQuote(AppDb db, string quoteCode)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "SELECT c.Id, c.Code FROM Contracts c JOIN Quotes q ON q.Id = c.QuoteId WHERE q.Code = $c;";
        cmd.Parameters.AddWithValue("$c", quoteCode);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            throw new InvalidOperationException($"R17e: chưa có HĐ cho báo giá {quoteCode} (seed R17a chưa chạy?)");
        return (reader.GetInt64(0), reader.GetString(1));
    }

    private static class R17Seed
    {
        /// <summary>Seed-if-missing cho R17b/c: user "Anh ThuKho R17" chỉ tồn
        /// tại khi InsertFinance của R17a đã chạy (nó tạo cả 2 user R17 + toàn
        /// bộ dữ liệu P&L). Có rồi → thôi (không chèn lại để tránh trùng mã
        /// BG-R17A/BG-R17D/DA-R17A/VAN-R17A); chưa có → chạy đủ seed.</summary>
        public static void EnsureFinance(AppDb db)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM Users WHERE Name = 'Anh ThuKho R17';";
            if ((long)cmd.ExecuteScalar()! > 0) return;
            InsertFinance(db);
        }

        public static void InsertFinance(AppDb db)
        {
            var manager = AppState.Tasks!.CurrentUser;
            new UserService(db).Add(manager, "Anh Sale R17", (long)Role.Sale);
            new UserService(db).Add(manager, "Anh ThuKho R17", (long)Role.ThuKho);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            // Vật tư VAN-R17A: AvgCost 50.000, tồn đầu 1000.
            var materialId = SharedSeed.InsertMaterial(db, "VAN-R17A", "Ván MDF R17A", 1000, 50000);

            // Dự án A: báo giá 132M + phụ lục duyệt 15M × 1,1 = 16,5M → DT 148,5M; việc 20M; xuất 10 tấm.
            var projectA = InsertProject(db, "DA-R17A", "Căn hộ R17A");
            var quoteA = InsertQuote(db, "BG-R17A", projectA);
            var quoteSvc = new QuoteService(db);
            var grandA = QuoteService.ComputeTotals(quoteSvc.GetQuote(quoteA)!, quoteSvc.ListItems(quoteA)).GrandTotal;
            quoteSvc.SaveSchedule(manager, quoteA, PaymentScheduleSettings.Default(), grandA);
            quoteSvc.Approve(manager, quoteA);
            var contractA = new ContractService(db).CreateFromQuote(manager, quoteA);
            var coAId = new ChangeOrderService(db).Create(manager, contractA.Id, "Phát sinh thêm tủ áo", 15_000_000, 10).Id;
            new ChangeOrderService(db).SubmitForApproval(manager, coAId);
            new ChangeOrderService(db).Approve(manager, coAId);
            SignViaService(db, manager, contractA.Id, today);
            long taskA;
            using (var cmd = db.Conn.CreateCommand())
            {
                var now = DateTime.UtcNow.ToString("o");
                cmd.CommandText = """
                    INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                        SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc, LaborCost, SampleBatchId)
                    VALUES ('TT-R17A1', 'Lắp tủ R17A', '', $p, 'Bếp', 1, $u, $u, NULL, 1, 0, NULL, $due, $now, $now, $done, 20000000, NULL);
                    SELECT last_insert_rowid();
                    """;
                cmd.Parameters.AddWithValue("$p", projectA);
                cmd.Parameters.AddWithValue("$u", manager.Id);
                cmd.Parameters.AddWithValue("$due", today.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("$now", now);
                cmd.Parameters.AddWithValue("$done", now);
                taskA = (long)cmd.ExecuteScalar()!;
            }

            var stock = new StockService(db);
            var slip = stock.Create(manager, SlipType.Xuat, materialId, 10, today, taskId: taskA, receiverId: manager.Id);
            stock.Complete(manager, slip.Id);

            // Dự án D: báo giá Đã duyệt 132M, chưa có HĐ — bảng riêng.
            var projectD = InsertProject(db, "DA-R17D", "Căn hộ R17D");
            var quoteD = InsertQuote(db, "BG-R17D", projectD);
            quoteSvc.Approve(manager, quoteD);
        }

        /// <summary>SPEC-N10: ký qua service thật như R16 (xUnit) — file scan giả
        /// là JPEG tối thiểu (7 byte: SOI + APP0, đủ qua kiểm magic bytes của
        /// RegisterAttachment), chép vào thư mục ảnh tạm riêng của check (không
        /// chạm thư mục Photos thật của máy chạy CI). Trạng thái sau ký = Đã ký
        /// (các đợt chưa thu) — giống hệt backfill cũ nên số P&L không đổi.</summary>
        private static void SignViaService(AppDb db, User manager, long contractId, DateOnly signDate)
        {
            var photoDir = Path.Combine(Path.GetTempPath(), "ttpro-r17-photos-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(photoDir);
            db.SetSetting("PhotoFolder", photoDir);
            var scan = Path.Combine(photoDir, "scan-hop-dong.jpg");
            File.WriteAllBytes(scan, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3 });
            var svc = new ContractService(db);
            svc.RegisterAttachment(manager, contractId, scan);
            svc.Sign(manager, contractId, signDate);
        }

        private static long InsertProject(AppDb db, string code, string name) =>
            SharedSeed.InsertProject(db, code, name);

        /// <summary>Báo giá chuẩn R17 (deal "Căn hộ R17", 2 hạng mục 80M/40M).
        /// Phần chèn SQL đã chuyển sang <see cref="SharedSeed"/> (STD-G1, việc 130 W1).</summary>
        private static long InsertQuote(AppDb db, string code, long projectId) =>
            SharedSeed.InsertQuote(db, code, QuoteStatus.Nhap,
                AppState.Tasks!.CurrentUser.Id, "Nguyễn Văn Mẫu", "Căn hộ R17",
                "Nguyễn Văn Mẫu", "Căn hộ R17", "0900000001", "Số 1 đường Mẫu",
                projectId, DealStage.BaoGia, null, 30,
                ("Tủ bếp gỗ công nghiệp", 80_000_000L), ("Kệ tivi + tủ áo", 40_000_000L));
    }
}
