// R18 — WpfSmokeTest: tích hợp điều hướng đợt 3–4 (việc 125).
// Mở 6 màn qua MainWindow.Show (không còn PlaceholderView) + đi bằng bấm tay:
// S11 → S12 (Mở báo giá) → S13 (Xem định mức BOM) → S8 (Xem giữ chỗ, lọc mã)
// và S12 [Tạo hợp đồng] → S14 đúng HĐ vừa tạo; R6 17:30 → S16 soạn sẵn mẫu 5.
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// Seed riêng mã R18 (không dùng chung seed R12/R16) trên DB smoke dùng chung.
using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R18UiChecks
{
    public static void RunR18Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R18a 4 man mo duoc qua MainWindow.Show: S11/S14/S17 (khong con PlaceholderView)", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R18Seed.InsertQuotes(db));
            UiChecks.Ui(window, () => window.Show(Navigation.Quotes));
            var host = WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!;
            UiChecks.Assert(UiChecks.Ui(window, () => host.Content is QuoteListView),
                "R18a: Show(Quotes) phải mở QuoteListView, không phải PlaceholderView");
            UiChecks.Assert(UiChecks.Ui(window, () =>
                    WpfDriver.FindNamed<TextBlock>(window, "ScreenTitle")!.Text == "Báo giá"),
                "R18a: tiêu đề sau Show(Quotes) phải là 'Báo giá'");
            UiChecks.Ui(window, () => window.Show(Navigation.Contracts));
            UiChecks.Assert(UiChecks.Ui(window, () => host.Content is ContractsView),
                "R18a: Show(Contracts) phải mở ContractsView, không phải PlaceholderView");
            UiChecks.Ui(window, () => window.Show(Navigation.Finance));
            UiChecks.Assert(UiChecks.Ui(window, () => host.Content is FinanceView),
                "R18a: Show(Finance) phải mở FinanceView, không phải PlaceholderView");
            return true;
        });

        runner.Check("R18b S11 -> S12 bang bam tay (bao gia Nhap khong co nut Tao hop dong) -> S13", () =>
        {
            // Việc 138 (#3): tự đảm bảo seed R18a (thẻ BG-R18A) thay vì trông
            // chờ R18a đã chạy — R18a fail ở SwitchUser thì S11 thiếu thẻ.
            UiChecks.Ui(window, () => R18Seed.EnsureQuotes(db));
            UiChecks.Ui(window, () => window.Show(Navigation.Quotes));
            var listView = CurrentView<QuoteListView>(window);
            UiChecks.Ui(window, () => listView.UpdateLayout());
            var openA = UiChecks.Ui(window, () => OpenQuoteButton(listView, "BG-R18A"));
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(openA));
            UiChecks.WaitFor(window, () => UiChecks.Ui(window, () =>
                    WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content is QuoteEditView),
                "bấm 'Mở báo giá' BG-R18A mở S12");
            var editView = CurrentView<QuoteEditView>(window);
            UiChecks.Assert(UiChecks.Ui(window, () => WpfDriver.FindButton(editView, "Tạo hợp đồng") is null),
                "R18b: báo giá Nháp không được có nút [Tạo hợp đồng]");
            var bomButton = UiChecks.Ui(window, () => WpfDriver.FindButton(editView, "Xem định mức (BOM)"));
            UiChecks.Assert(bomButton is not null, "R18b: S12 thiếu nút 'Xem định mức (BOM)'");
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(bomButton!));
            UiChecks.WaitFor(window, () => UiChecks.Ui(window, () =>
                    WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content is BomView),
                "bấm 'Xem định mức (BOM)' mở S13");
            var bomView = CurrentView<BomView>(window);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(bomView).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Báo giá chưa có dòng BOM nào.", StringComparison.Ordinal)),
                "R18b: S13 của BG-R18A phải báo 'chưa có dòng BOM nào'");
            return true;
        });

        runner.Check("R18c S13 -> S8 bang bam tay: Xem giu cho mo kho da loc ma GO-R18 + tab Giu cho", () =>
        {
            // Việc 138 (#3): tự đảm bảo seed R18a (thẻ BG-R18B Đã duyệt + giữ
            // chỗ GO-R18) — không có BG-R18B thì lọc "Đã chốt" không bao giờ
            // hiện thẻ để bấm.
            UiChecks.Ui(window, () => R18Seed.EnsureQuotes(db));
            UiChecks.Ui(window, () => window.Show(Navigation.Quotes));
            var listView = CurrentView<QuoteListView>(window);
            UiChecks.Ui(window, () => listView.UpdateLayout());
            var closed = WpfDriver.FindButton(listView, "Đã chốt")
                ?? throw new InvalidOperationException("R18c: S11 thiếu nút 'Đã chốt'");
            WpfDriver.ClickBeginInvoke(closed);
            UiChecks.WaitFor(window, () => UiChecks.Ui(window, () => UiChecks.Descendants<TextBlock>(listView)
                    .Any(t => t.Text.Contains("BG-R18B", StringComparison.Ordinal))
                    && !UiChecks.Descendants<TextBlock>(listView)
                        .Any(t => t.Text.Contains("BG-R18A", StringComparison.Ordinal))),
                "lọc Đã chốt hiện BG-R18B, ẩn BG-R18A");
            var openB = UiChecks.Ui(window, () => OpenQuoteButton(listView, "BG-R18B"));
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(openB));
            UiChecks.WaitFor(window, () => UiChecks.Ui(window, () =>
                    WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content is QuoteEditView),
                "bấm 'Mở báo giá' BG-R18B mở S12");
            var editView = CurrentView<QuoteEditView>(window);
            var bomButton = UiChecks.Ui(window, () => WpfDriver.FindButton(editView, "Xem định mức (BOM)"));
            UiChecks.Assert(bomButton is not null, "R18c: S12 thiếu nút 'Xem định mức (BOM)'");
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(bomButton!));
            UiChecks.WaitFor(window, () => UiChecks.Ui(window, () =>
                    WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content is BomView),
                "bấm 'Xem định mức (BOM)' mở S13");
            var bomView = CurrentView<BomView>(window);
            var seeButton = WpfDriver.FindButton(bomView, "Xem giữ chỗ")
                ?? throw new InvalidOperationException("R18c: S13 thiếu nút 'Xem giữ chỗ'");
            WpfDriver.ClickBeginInvoke(seeButton);
            UiChecks.WaitFor(window, () => UiChecks.Ui(window, () =>
                    WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content is InventoryView),
                "bấm 'Xem giữ chỗ' mở S8");
            var invView = CurrentView<InventoryView>(window);
            var search = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(invView).FirstOrDefault(t => t.Text == "GO-R18"));
            UiChecks.Assert(search is not null, "R18c: S8 phải đặt ô tìm kiếm theo mã GO-R18");
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(invView).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Chi tiết vật tư — GO-R18", StringComparison.Ordinal)),
                "R18c: S8 phải chọn dòng GO-R18 để xem chi tiết");
            var tabIndex = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TabControl>(invView).First().SelectedIndex);
            UiChecks.Assert(tabIndex == 2, $"R18c: S8 phải mở tab 'Giữ chỗ' (index 2), thực tế {tabIndex}");
            return true;
        });

        runner.Check("R18d S12 [Tao hop dong] bang bam tay -> S14 dung HD vua tao; mo lai S12 thi nut bien mat", () =>
        {
            // Việc 138 (#3): tự đảm bảo seed R18a TRƯỚC khi đọc QuoteId —
            // SharedSeed.QuoteId ném NullReferenceException khi BG-R18B chưa có.
            // LƯU Ý: phần bấm [Tạo hợp đồng] vẫn CHỜ sửa lỗi sản phẩm R16f
            // (việc 137) — MainWindow.ShowContract gọi Refresh() → RefreshDetail
            // lần 2 trên HĐ ChuaKy vừa tạo ném "already the logical child"
            // (xem bàn giao).
            UiChecks.Ui(window, () => R18Seed.EnsureQuotes(db));
            var quoteBId = UiChecks.Ui(window, () => SharedSeed.QuoteId(db, "BG-R18B"));
            UiChecks.Ui(window, () => window.Show(Navigation.Quotes));
            var listView = CurrentView<QuoteListView>(window);
            UiChecks.Ui(window, () => listView.UpdateLayout());
            var closed = WpfDriver.FindButton(listView, "Đã chốt")
                ?? throw new InvalidOperationException("R18d: S11 thiếu nút 'Đã chốt'");
            WpfDriver.ClickBeginInvoke(closed);
            UiChecks.WaitFor(window, () => UiChecks.Ui(window, () => UiChecks.Descendants<TextBlock>(listView)
                    .Any(t => t.Text.Contains("BG-R18B", StringComparison.Ordinal))),
                "lọc Đã chốt hiện BG-R18B");
            var openB = UiChecks.Ui(window, () => OpenQuoteButton(listView, "BG-R18B"));
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(openB));
            UiChecks.WaitFor(window, () => UiChecks.Ui(window, () =>
                    WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content is QuoteEditView),
                "bấm 'Mở báo giá' BG-R18B mở S12");
            var editView = CurrentView<QuoteEditView>(window);
            var createButton = UiChecks.Ui(window, () => WpfDriver.FindButton(editView, "Tạo hợp đồng"));
            UiChecks.Assert(createButton is not null, "R18d: báo giá Đã duyệt thiếu nút [Tạo hợp đồng]");
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(createButton!));
            UiChecks.WaitFor(window, () => UiChecks.Ui(window, () =>
                    WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content is ContractsView),
                "bấm [Tạo hợp đồng] mở S14");
            var contractCode = UiChecks.Ui(window, () =>
                new ContractService(db).List().First(c => c.QuoteId == quoteBId).Code);
            var contractsView = CurrentView<ContractsView>(window);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(contractsView).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains(contractCode, StringComparison.Ordinal)),
                $"R18d: S14 phải mở đúng HĐ vừa tạo ({contractCode})");
            UiChecks.Assert(texts.Any(t => t.Contains("132.000.000 đ", StringComparison.Ordinal)),
                "R18d: S14 của HĐ vừa tạo phải hiện tổng 132.000.000 đ");
            // Mở lại S12 của BG-R18B: đã có HĐ → nút [Tạo hợp đồng] không còn.
            UiChecks.Ui(window, () => window.Show(Navigation.Quotes));
            var listView2 = CurrentView<QuoteListView>(window);
            UiChecks.Ui(window, () => listView2.UpdateLayout());
            var openB2 = UiChecks.Ui(window, () => OpenQuoteButton(listView2, "BG-R18B"));
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(openB2));
            UiChecks.WaitFor(window, () => UiChecks.Ui(window, () =>
                    WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content is QuoteEditView),
                "mở lại S12 của BG-R18B");
            var editView2 = CurrentView<QuoteEditView>(window);
            UiChecks.Assert(UiChecks.Ui(window, () => WpfDriver.FindButton(editView2, "Tạo hợp đồng") is null),
                "R18d: báo giá đã có HĐ không được còn nút [Tạo hợp đồng]");
            return true;
        });

        runner.Check("R18e R6 17:30: Show(Zalo) qua MainWindow mo S16 da soan san mau 5", () =>
        {
            // Việc 138 (#3): OpenEndOfDayReport cần ≥1 nhóm Zalo bật quét —
            // tự đảm bảo có nhóm (thường là nhóm R14a; nếu R14a chưa seed thì
            // chèn nhóm dự phòng tối thiểu) thay vì trông chờ seed R14a.
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R18Seed.EnsureZaloGroup(db));
            UiChecks.Ui(window, () =>
            {
                new NotificationService(db).Create(NotificationKind.EndOfDayReport,
                    "Báo cáo cuối ngày — soạn mẫu 5 (17:30)", "Đã 17:30.", null,
                    AppState.Tasks!.CurrentUser.Id);
            });
            UiChecks.Ui(window, () => window.Show(Navigation.Zalo));
            var view = CurrentView<ZaloView>(window);
            UiChecks.Ui(window, () => view.UpdateLayout());
            // Việc 128 (SPEC-N10): tìm ô soạn theo Tag "ZaloComposeBox" (vòng
            // N10+L08 đã gắn Tag cho ô soạn tin ở ZaloView) thay vì theo kích thước —
            // tìm theo MinHeight nhận sai ô nếu thêm TextBox cao khác.
            var editor = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).First(t => (string?)t.Tag == "ZaloComposeBox"));
            var text = UiChecks.Ui(window, () => editor.Text);
            UiChecks.Assert(text.Contains("BÁO CÁO TIẾN ĐỘ CUỐI NGÀY", StringComparison.Ordinal),
                $"R18e: R6 phải soạn sẵn mẫu 5 khi mở S16, thực tế '{text}'");
            UiChecks.Assert(text.Contains("5. Đánh giá tiến độ:", StringComparison.Ordinal),
                "R18e: mẫu 5 phải đủ 5 mục");
            return true;
        });
    }

    private static T CurrentView<T>(MainWindow window) where T : class =>
        UiChecks.Ui(window, () =>
            (T)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);

    /// <summary>Nút "Mở báo giá" trên đúng thẻ có mã <paramref name="code"/> (S11
    /// có nhiều thẻ; FindButton toàn màn chỉ trả nút đầu tiên).</summary>
    private static Button OpenQuoteButton(QuoteListView view, string code)
    {
        var card = UiChecks.Descendants<Border>(view)
            .FirstOrDefault(b => (string?)b.Tag == "QuoteCard"
                && UiChecks.Descendants<TextBlock>(b).Any(t => t.Text.Contains(code, StringComparison.Ordinal)))
            ?? throw new InvalidOperationException($"R18: S11 thiếu thẻ báo giá {code}");
        return UiChecks.Descendants<Button>(card)
            .FirstOrDefault(b => (b.Content?.ToString() ?? "") == "Mở báo giá")
            ?? throw new InvalidOperationException($"R18: thẻ {code} thiếu nút 'Mở báo giá'");
    }

    private static class R18Seed
    {
        /// <summary>Seed-if-missing cho R18b/c/d: BG-R18A + BG-R18B chỉ tồn tại
        /// khi InsertQuotes của R18a đã chạy. Cả 2 có rồi → thôi; cả 2 chưa
        /// có → chạy đủ seed; chỉ 1 trong 2 có → seed dở dang → ném rõ thay
        /// vì chèn lại và vỡ UNIQUE trên BG-R18A/BG-R18B/GO-R18.</summary>
        public static void EnsureQuotes(AppDb db)
        {
            var hasA = QuoteExists(db, "BG-R18A");
            var hasB = QuoteExists(db, "BG-R18B");
            if (hasA && hasB) return;
            if (!hasA && !hasB)
            {
                InsertQuotes(db);
                return;
            }

            throw new InvalidOperationException(
                "R18: seed báo giá dở dang (chỉ có một trong BG-R18A/BG-R18B) — không chèn lại để tránh trùng mã.");
        }

        /// <summary>Seed-if-missing cho R18e: R6 cần ≥1 nhóm Zalo bật quét để
        /// soạn mẫu 5. Nhóm R14a có rồi → thôi; chưa có (R14a chưa seed) →
        /// chèn nhóm dự phòng tối thiểu trên dự án đầu tiên trong DB.</summary>
        public static void EnsureZaloGroup(AppDb db)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM ZaloGroups;";
            if ((long)cmd.ExecuteScalar()! > 0) return;
            var now = DateTime.UtcNow.ToString("o");
            cmd.CommandText = "INSERT INTO ZaloGroups (ProjectId, Name, CustomerName, CustomerPhone, IncludeInScan, CreatedAtUtc, CreatedById) " +
                "VALUES ((SELECT MIN(Id) FROM Projects), 'Nhóm Zalo R18e', 'KH R18', '', 1, $now, $u);";
            cmd.Parameters.AddWithValue("$now", now);
            cmd.Parameters.AddWithValue("$u", AppState.Tasks!.CurrentUser.Id);
            cmd.ExecuteNonQuery();
        }

        private static bool QuoteExists(AppDb db, string code)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "SELECT 1 FROM Quotes WHERE Code = $c LIMIT 1;";
            cmd.Parameters.AddWithValue("$c", code);
            return cmd.ExecuteScalar() is not null;
        }

        public static void InsertQuotes(AppDb db)
        {
            SharedSeed.InsertMaterial(db, "GO-R18", "Gỗ sồi R18", 5, 100000);
            var qA = SharedSeed.InsertQuote(db, "BG-R18A", QuoteStatus.Nhap,
                AppState.Tasks!.CurrentUser.Id, "KH R18", "DA R18", "KH R18", "DA R18",
                "", "", null, DealStage.TuVan, null, 30,
                ("Tủ bếp gỗ công nghiệp", 80_000_000L), ("Kệ tivi + tủ áo", 40_000_000L)); // Nháp, chưa có BOM
            var qB = SharedSeed.InsertQuote(db, "BG-R18B", QuoteStatus.Nhap,
                AppState.Tasks!.CurrentUser.Id, "KH R18", "DA R18", "KH R18", "DA R18",
                "", "", null, DealStage.TuVan, null, 30,
                ("Tủ bếp gỗ công nghiệp", 80_000_000L), ("Kệ tivi + tủ áo", 40_000_000L));
            SharedSeed.InsertBomLineForFirstItem(db, qB, "GO-R18", 10, 10, 100000); // cần 11 tấm, tồn 5 → thiếu
            var manager = AppState.Tasks!.CurrentUser;
            var quoteSvc = new QuoteService(db);
            quoteSvc.SaveSchedule(manager, qB, PaymentScheduleSettings.Default(), 132_000_000);
            quoteSvc.Approve(manager, qB); // Duyệt → giữ chỗ 11 tấm GO-R18
        }

    }
}
