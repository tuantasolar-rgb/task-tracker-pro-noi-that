// R12 — WpfSmokeTest: S11 Báo giá (lọc gộp 3 nút + tồn khả dụng trên thẻ) +
// S13 BOM (bảng định mức + nhu cầu mua dùng tồn khả dụng + trạng thái giữ chỗ +
// nút "Xem giữ chỗ") + quyền Sale (thấy S11, không thấy S13).
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// View được dựng trực tiếp (chưa nối vào MainWindow.Show — nối thuộc về
// điều phối viên, xem bàn giao R12) rồi đặt vào ContentHost, như R13.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R12UiChecks
{
    public static void RunR12Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R12a S11 mo duoc: 3 nut loc gop + the bao gia co dong ton kha dung (thieu/du)", () =>
        {
            UiChecks.Ui(window, () => R12Seed.InsertQuotes(db));
            var view = UiChecks.Ui(window, () =>
            {
                var v = new QuoteListView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            var buttons = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).Select(b => b.Content?.ToString() ?? "").ToList());
            foreach (var label in new[] { "Báo giá", "BG-R12A1", "BG-R12A2", "BG-R12A3" })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R12a: S11 thiếu '{label}'");
            foreach (var label in new[] { "Tất cả", "Chưa chốt", "Đã chốt" })
                UiChecks.Assert(buttons.Contains(label), $"R12a: S11 thiếu nút lọc '{label}'");
            // Q1 cần 11 tấm, tồn 5 → thiếu 1 mã; Q3 cần 2, tồn 100 → đủ.
            UiChecks.Assert(texts.Any(t => t.Contains("Tồn khả dụng: thiếu 1 mã", StringComparison.Ordinal)),
                "R12a: thẻ Q1 phải có 'Tồn khả dụng: thiếu 1 mã'");
            UiChecks.Assert(texts.Any(t => t.Contains("Tồn khả dụng: đủ", StringComparison.Ordinal)),
                "R12a: thẻ Q3 phải có 'Tồn khả dụng: đủ'");
            // Q2 chưa có BOM → không có dòng tồn khả dụng thứ ba.
            // Chỉ đếm trong các thẻ BG-R12A* (seed của chính R12a): DB chung còn
            // có thẻ BG-R10-GO-R10C (seed R10b) + BG-R16C (seed R16f, chạy trước
            // R12a vì R16 chạy trước R12) cũng có BOM nên đếm toàn view ra 4.
            var availCount = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Border>(view)
                    .Where(b => (string?)b.Tag == "QuoteCard"
                        && UiChecks.Descendants<TextBlock>(b)
                            .Any(t => t.Text.StartsWith("BG-R12A", StringComparison.Ordinal)))
                    .SelectMany(b => UiChecks.Descendants<TextBlock>(b))
                    .Count(t => (string?)t.Tag == "AvailabilityLine"));
            UiChecks.Assert(availCount == 2, $"R12a: chỉ 2 thẻ BG-R12A* có BOM mới hiện dòng tồn khả dụng, thực tế {availCount}");
            return true;
        });

        runner.Check("R12b Loc gop: Chua chot chi hien Nhap/Da gui; Da chot chi hien Duyet/Tu choi/Het han", () =>
        {
            var view = CurrentListView(window);
            var open = WpfDriver.FindButton(view, "Chưa chốt")
                ?? throw new InvalidOperationException("R12b: S11 thiếu nút 'Chưa chốt'");
            WpfDriver.ClickBeginInvoke(open);
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => UiChecks.Descendants<TextBlock>(view)
                    .Any(t => t.Text.Contains("BG-R12A1", StringComparison.Ordinal))
                    && !UiChecks.Descendants<TextBlock>(view)
                        .Any(t => t.Text.Contains("BG-R12A3", StringComparison.Ordinal))),
                "lọc Chưa chốt hiện BG-R12A1, ẩn BG-R12A3");
            var closed = WpfDriver.FindButton(view, "Đã chốt")
                ?? throw new InvalidOperationException("R12b: S11 thiếu nút 'Đã chốt'");
            WpfDriver.ClickBeginInvoke(closed);
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => UiChecks.Descendants<TextBlock>(view)
                    .Any(t => t.Text.Contains("BG-R12A3", StringComparison.Ordinal))
                    && !UiChecks.Descendants<TextBlock>(view)
                        .Any(t => t.Text.Contains("BG-R12A1", StringComparison.Ordinal))),
                "lọc Đã chốt hiện BG-R12A3, ẩn BG-R12A1");
            return true;
        });

        runner.Check("R12c S13 mo duoc: bang BOM + nhu cau mua dung ton kha dung + trang thai giu cho + nut Xem giu cho", () =>
        {
            var quoteId = UiChecks.Ui(window, () => SharedSeed.QuoteId(db, "BG-R12A1"));
            long? viewedMaterial = null;
            var view = UiChecks.Ui(window, () =>
            {
                var v = new BomView(db, () => AppState.Tasks!.CurrentUser, quoteId, m => viewedMaterial = m);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var label in new[]
            {
                "Định mức vật tư (BOM)", "Bảng định mức", "Nhu cầu mua", "Tồn khả dụng",
                "Còn thiếu", "Chưa giữ chỗ cho báo giá BG-R12A1.", "GO-R12A",
            })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R12c: S13 thiếu '{label}'");
            // Cần 11, tồn cuối 5, khả dụng 5 → còn thiếu 6.
            UiChecks.Assert(texts.Any(t => t.Contains("6 tấm", StringComparison.Ordinal)),
                "R12c: bảng nhu cầu phải hiện còn thiếu '6 tấm' (11 − khả dụng 5)");
            var seeButton = WpfDriver.FindButton(view, "Xem giữ chỗ")
                ?? throw new InvalidOperationException("R12c: S13 thiếu nút 'Xem giữ chỗ'");
            WpfDriver.ClickBeginInvoke(seeButton);
            UiChecks.WaitFor(window, () => UiChecks.Ui(window, () => viewedMaterial is not null),
                "bấm 'Xem giữ chỗ' gọi callback");
            var materialId = UiChecks.Ui(window, () => SharedSeed.MaterialId(db, "GO-R12A"));
            UiChecks.Assert(viewedMaterial == materialId,
                $"R12c: 'Xem giữ chỗ' phải mở đúng mã GO-R12A (Id {materialId}), thực tế {viewedMaterial}");
            // Duyệt báo giá → S13 hiện đã giữ chỗ đúng số AggregateRequired (11).
            UiChecks.Ui(window, () => new QuoteService(db).Approve(AppState.Tasks!.CurrentUser, quoteId));
            var view2 = UiChecks.Ui(window, () =>
            {
                var v = new BomView(db, () => AppState.Tasks!.CurrentUser, quoteId);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view2.UpdateLayout());
            var texts2 = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view2).Select(t => t.Text).ToList());
            UiChecks.Assert(texts2.Any(t => t.Contains("Đã giữ chỗ cho báo giá BG-R12A1: 1 mã, 11 đơn vị.", StringComparison.Ordinal)),
                "R12c: sau khi Duyệt, S13 phải hiện 'Đã giữ chỗ cho báo giá BG-R12A1: 1 mã, 11 đơn vị.'");
            return true;
        });

        runner.Check("R12d Quyen: Sale thay S11 nhung khong thay S13", () =>
        {
            UiChecks.Ui(window, () =>
                new UserService(db).Add(AppState.Tasks!.CurrentUser, "Anh Sale R12", (long)Role.Sale));
            UiChecks.SwitchUser(window, "Anh Sale R12", "Báo giá");
            var listView = UiChecks.Ui(window, () =>
            {
                var v = new QuoteListView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => listView.UpdateLayout());
            var listTexts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(listView).Select(t => t.Text).ToList());
            UiChecks.Assert(listTexts.Any(t => t.Contains("Báo giá", StringComparison.Ordinal)),
                "R12d: Sale phải thấy S11");
            var quoteId = UiChecks.Ui(window, () => SharedSeed.QuoteId(db, "BG-R12A2"));
            var bomView = UiChecks.Ui(window, () =>
            {
                var v = new BomView(db, () => AppState.Tasks!.CurrentUser, quoteId);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => bomView.UpdateLayout());
            var bomTexts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(bomView).Select(t => t.Text).ToList());
            UiChecks.Assert(bomTexts.Any(t => t.Contains("Bạn không có quyền xem định mức vật tư.", StringComparison.Ordinal)),
                "R12d: Sale phải bị chặn ở S13");
            UiChecks.Assert(!bomTexts.Any(t => t.Contains("Bảng định mức", StringComparison.Ordinal)),
                "R12d: Sale không được thấy bảng BOM");
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            return true;
        });

        runner.Check("R12e STD-N11 S11 bao gia loi tinh tong hien 'loi du lieu' do, khong hien '—'", () =>
        {
            UiChecks.Ui(window, () => R12Seed.InsertBadVatQuote(db));
            var view = UiChecks.Ui(window, () =>
            {
                var v = new QuoteListView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var (totalText, totalRed, hasDash) = UiChecks.Ui(window, () =>
            {
                var cards = UiChecks.Descendants<Border>(view)
                    .Where(b => (string?)b.Tag == "QuoteCard").ToList();
                var card = cards.First(b => UiChecks.Descendants<TextBlock>(b)
                    .Any(t => t.Text.Contains("BG-R12A4", StringComparison.Ordinal)));
                var total = UiChecks.Descendants<TextBlock>(card)
                    .First(t => t.Text.StartsWith("Tổng cộng:", StringComparison.Ordinal));
                var red = TaskCard.Brush("RedText", "#DC2626").Color;
                var dash = UiChecks.Descendants<TextBlock>(view)
                    .Any(t => t.Text.Contains("Tổng cộng: —", StringComparison.Ordinal));
                return (total.Text, total.Foreground is SolidColorBrush b && b.Color == red, dash);
            });
            UiChecks.Assert(totalText == "Tổng cộng: lỗi dữ liệu",
                $"R12e: thẻ báo giá lỗi phải hiện 'Tổng cộng: lỗi dữ liệu', thực tế '{totalText}'");
            UiChecks.Assert(totalRed, "R12e: dòng tổng lỗi phải hiện RedText");
            UiChecks.Assert(!hasDash, "R12e: S11 không được còn thẻ nào hiện 'Tổng cộng: —'");
            return true;
        });

        runner.Check("R12f L-07 S11 giu bo loc khi mo lai + nut 'Xoa bo loc' ve 'Tat ca'", () =>
        {
            UiChecks.Ui(window, () => window.Show(Navigation.Quotes));
            var view = CurrentListView(window);
            UiChecks.Ui(window, () => view.UpdateLayout());
            var clearButton = WpfDriver.FindButton(view, "Xóa bộ lọc")
                ?? throw new InvalidOperationException("R12f: S11 thiếu nút 'Xóa bộ lọc'");
            var open = WpfDriver.FindButton(view, "Chưa chốt")
                ?? throw new InvalidOperationException("R12f: S11 thiếu nút 'Chưa chốt'");
            // Vị ngữ lọc dùng BG-R12A2 (vẫn Đã gửi → thuộc "Chưa chốt"), KHÔNG
            // dùng BG-R12A1 như R12b: R12c đã Duyệt BG-R12A1 nên tới lượt R12f
            // A1 đã là "Đã chốt" và vị ngữ "Chưa chốt hiện A1" không bao giờ
            // đúng — đó chính là nguyên nhân timeout ở lần chạy 28 (xem §R12f).
            WpfDriver.ClickBeginInvoke(open);
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => UiChecks.Descendants<TextBlock>(view)
                    .Any(t => t.Text.Contains("BG-R12A2", StringComparison.Ordinal))
                    && !UiChecks.Descendants<TextBlock>(view)
                        .Any(t => t.Text.Contains("BG-R12A3", StringComparison.Ordinal))),
                "lọc Chưa chốt hiện BG-R12A2, ẩn BG-R12A3");
            // Đóng S11 rồi mở lại: view phải giữ nguyên (lazy + Refresh), bộ lọc không reset.
            UiChecks.Ui(window, () => window.Show(Navigation.Dashboard));
            UiChecks.Ui(window, () => window.Show(Navigation.Quotes));
            var viewAfter = CurrentListView(window);
            UiChecks.Assert(ReferenceEquals(view, viewAfter),
                "R12f: mở lại S11 phải giữ nguyên view (lazy + Refresh), không dựng mới");
            UiChecks.Ui(window, () => viewAfter.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(viewAfter).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("BG-R12A2", StringComparison.Ordinal)),
                "R12f: mở lại S11 phải giữ bộ lọc 'Chưa chốt' (còn BG-R12A2)");
            UiChecks.Assert(!texts.Any(t => t.Contains("BG-R12A3", StringComparison.Ordinal)),
                "R12f: mở lại S11 phải giữ bộ lọc 'Chưa chốt' (ẩn BG-R12A3)");
            // Nút "Xóa bộ lọc" đặt lại về "Tất cả" (khác với giữ nguyên bộ lọc khi mở lại).
            WpfDriver.ClickBeginInvoke(clearButton);
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => UiChecks.Descendants<TextBlock>(viewAfter)
                    .Any(t => t.Text.Contains("BG-R12A3", StringComparison.Ordinal))),
                "bấm 'Xóa bộ lọc' hiện lại BG-R12A3 (về 'Tất cả')");
            return true;
        });
        runner.Check("R12l S13 sua % hao hut tung dong + them dong BOM; bao gia Duyet khoa sua", () =>
        {
            var (quoteId, matA, matB) = UiChecks.Ui(window, () => R12Seed.InsertS13Quote(db, "L1", QuoteStatus.Nhap));
            var view = UiChecks.Ui(window, () =>
            {
                var v = new BomView(db, () => AppState.Tasks!.CurrentUser, quoteId);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            // Sửa % hao hụt dòng GO-R12SL1A: 10% → 20% → định mức 10 × 1.2 = 12.
            var wasteBox = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view)
                    .First(t => ((string?)t.Tag)?.StartsWith("BomWaste:", StringComparison.Ordinal) == true));
            UiChecks.Ui(window, () =>
            {
                wasteBox.Text = "20";
                wasteBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            });
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => UiChecks.Descendants<TextBlock>(view)
                    .Any(t => t.Text == "12 tấm")),
                "sửa % hao hụt 10→20 hiện định mức '12 tấm'");
            var stored = UiChecks.Ui(window, () => new BomService(db).ListLines(quoteId).Single());
            UiChecks.Assert(stored.WastePercent == 20,
                $"R12l: % hao hụt đã lưu phải là 20, thực tế {stored.WastePercent}");
            var wasteBoxAfter = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view)
                    .First(t => ((string?)t.Tag)?.StartsWith("BomWaste:", StringComparison.Ordinal) == true));
            UiChecks.Assert(UiChecks.Ui(window, () => wasteBoxAfter.Text) == "20",
                "R12l: ô % hao hụt sau khi lưu phải vẫn hiện '20'");
            // SaveWaste gọi BomView.Build() — dựng ScrollViewer MỚI (BomView.cs:71-73)
            // nên template chưa áp dụng, cây visual bên dưới trống → FindButton
            // (đi cây visual) trả null. Ép layout trước khi tìm nút "Thêm dòng BOM".
            UiChecks.Ui(window, () => view.UpdateLayout());
            // Thêm dòng BOM mới: hạng mục đầu tiên + vật tư GO-R12SL1B + lượng tinh 10
            // → % mặc định nhóm Gỗ 10% → định mức 11 tấm.
            UiChecks.Ui(window, () =>
            {
                var itemBox = UiChecks.Descendants<ComboBox>(view).First(c => (string?)c.Tag == "BomAddItemBox");
                itemBox.SelectedIndex = 0;
                var matBox = UiChecks.Descendants<ComboBox>(view).First(c => (string?)c.Tag == "BomAddMaterialBox");
                matBox.SelectedIndex = matBox.Items.Cast<string>().ToList()
                    .FindIndex(s => s.Contains("GO-R12SL1B", StringComparison.Ordinal));
                var qtyBox = UiChecks.Descendants<TextBox>(view).First(t => (string?)t.Tag == "BomAddQtyBox");
                qtyBox.Text = "10";
            });
            var addButton = WpfDriver.FindButton(view, "Thêm dòng BOM")
                ?? throw new InvalidOperationException("R12l: S13 thiếu nút 'Thêm dòng BOM'");
            WpfDriver.ClickBeginInvoke(addButton);
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => new BomService(db).ListLines(quoteId).Count == 2),
                "thêm dòng BOM mới vào ListLines");
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("GO-R12SL1B", StringComparison.Ordinal)),
                "R12l: bảng BOM sau khi thêm phải hiện mã GO-R12SL1B");
            var newLine = UiChecks.Ui(window, () =>
                new BomService(db).ListLines(quoteId).First(l => l.MaterialId == matB));
            UiChecks.Assert(newLine.WastePercent == 10 && newLine.NormQty == 11,
                $"R12l: dòng mới phải có % mặc định nhóm Gỗ 10% + định mức 11, thực tế {newLine.WastePercent}% / {newLine.NormQty}");
            // Báo giá đã Duyet: khóa sửa — không ô % nào, không nút thêm dòng, có ghi chú khóa.
            var (lockedId, _, _) = UiChecks.Ui(window, () => R12Seed.InsertS13Quote(db, "L2", QuoteStatus.Duyet));
            var lockedView = UiChecks.Ui(window, () =>
            {
                var v = new BomView(db, () => AppState.Tasks!.CurrentUser, lockedId);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => lockedView.UpdateLayout());
            var lockedWasteBoxes = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(lockedView)
                    .Count(t => ((string?)t.Tag)?.StartsWith("BomWaste:", StringComparison.Ordinal) == true));
            UiChecks.Assert(lockedWasteBoxes == 0,
                $"R12l: báo giá Duyet không được có ô sửa % hao hụt, thực tế {lockedWasteBoxes} ô");
            var lockedButtons = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(lockedView).Select(b => b.Content?.ToString() ?? "").ToList());
            UiChecks.Assert(!lockedButtons.Contains("Thêm dòng BOM"),
                "R12l: báo giá Duyet không được có nút 'Thêm dòng BOM'");
            var lockedTexts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(lockedView).Select(t => t.Text).ToList());
            UiChecks.Assert(lockedTexts.Any(t => t.Contains("không sửa được định mức", StringComparison.Ordinal)),
                "R12l: báo giá Duyet phải có ghi chú khóa sửa định mức");
            return true;
        });

        runner.Check("R12m S13 nut Tao phieu XK mo S10 dien san loai Xuat kho (khong tao phieu, khong tru ton) + khoi Tinh nhanh chi tinh nhap", () =>
        {
            var (quoteId, matA, _) = UiChecks.Ui(window, () => R12Seed.InsertS13Quote(db, "M1", QuoteStatus.Nhap));
            (long MaterialId, double Qty)? createdSlip = null;
            var view = UiChecks.Ui(window, () =>
            {
                var v = new BomView(db, () => AppState.Tasks!.CurrentUser, quoteId,
                    m => { }, (id, qty) => createdSlip = (id, qty));
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            // GO-R12SM1A cần 11, tồn 5 → thiếu 6.
            var slipsBefore = UiChecks.Ui(window, () => new StockService(db).ListSlips(new SlipFilter()).Count);
            var stockBefore = UiChecks.Ui(window, () => new StockService(db).CurrentStock(matA));
            var xkButton = WpfDriver.FindButton(view, "Tạo phiếu XK")
                ?? throw new InvalidOperationException("R12m: S13 thiếu nút 'Tạo phiếu XK'");
            UiChecks.Assert(UiChecks.Ui(window, () => xkButton.Height) == 48,
                "R12m: nút 'Tạo phiếu XK' phải cao 48px");
            UiChecks.Assert(UiChecks.Ui(window, () =>
                    ReferenceEquals(xkButton.Style, TaskCard.TryStyle("PrimaryButton"))),
                "R12m: nút 'Tạo phiếu XK' phải là PrimaryButton");
            WpfDriver.ClickBeginInvoke(xkButton);
            UiChecks.WaitFor(window, () => createdSlip is not null,
                "bấm 'Tạo phiếu XK' gọi callback mở S10");
            UiChecks.Assert(createdSlip!.Value.MaterialId == matA,
                $"R12m: 'Tạo phiếu XK' phải mở đúng mã GO-R12SM1A (Id {matA}), thực tế {createdSlip.Value.MaterialId}");
            UiChecks.Assert(createdSlip.Value.Qty == 6,
                $"R12m: 'Tạo phiếu XK' phải điền số còn thiếu 6, thực tế {createdSlip.Value.Qty}");
            // Không tự tạo phiếu, không trừ tồn.
            UiChecks.Assert(UiChecks.Ui(window, () => new StockService(db).ListSlips(new SlipFilter()).Count) == slipsBefore,
                "R12m: bấm 'Tạo phiếu XK' không được tự tạo phiếu kho");
            UiChecks.Assert(UiChecks.Ui(window, () => new StockService(db).CurrentStock(matA)) == stockBefore,
                "R12m: bấm 'Tạo phiếu XK' không được trừ tồn");
            // Khối "Tính nhanh": nhập % chung 20 → ước tính 10 × 1.2 = 12; không ghi DB, không giữ chỗ.
            var commonBox = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).First(t => (string?)t.Tag == "CommonWasteBox"));
            UiChecks.Ui(window, () => commonBox.Text = "20");
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => UiChecks.Descendants<TextBlock>(view)
                    .Any(t => t.Text == "12 tấm")),
                "nhập % chung 20 hiện ước tính '12 tấm'");
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Tính nhanh vật tư", StringComparison.Ordinal)),
                "R12m: S13 thiếu khối 'Tính nhanh vật tư'");
            UiChecks.Assert(texts.Any(t => t.Contains("Định mức = Lượng tinh × (1 + % hao hụt)", StringComparison.Ordinal)),
                "R12m: khối 'Tính nhanh' thiếu hộp công thức 13px");
            UiChecks.Assert(UiChecks.Ui(window, () => new BomService(db).ListLines(quoteId).Count) == 1,
                "R12m: 'Tính nhanh' không được ghi thêm dòng BOM");
            UiChecks.Assert(UiChecks.Ui(window, () =>
                    new ReservationService(db).ListBySource(ReservationSource.BaoGia, quoteId).Count) == 0,
                "R12m: 'Tính nhanh' không được giữ chỗ");
            // Đã nối S10 qua MainWindow (việc 129 vòng nối dây): mở S13 từ MainWindow,
            // bấm "Tạo phiếu XK" → S10 mở sẵn loại Xuất kho + đúng mã/số thiếu.
            var wiredView = UiChecks.Ui(window, () =>
            {
                window.OpenBom(quoteId);
                return (BomView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!;
            });
            UiChecks.Ui(window, () => wiredView.UpdateLayout());
            var wiredButton = WpfDriver.FindButton(wiredView, "Tạo phiếu XK")
                ?? throw new InvalidOperationException("R12m: S13 thiếu nút 'Tạo phiếu XK' (đã nối MainWindow)");
            UiChecks.Assert(UiChecks.Ui(window, () => wiredButton.IsEnabled),
                "R12m: đã nối S10 thì nút 'Tạo phiếu XK' phải sáng");
            WpfDriver.ClickBeginInvoke(wiredButton);
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")?.Content is SlipFormView,
                "bấm 'Tạo phiếu XK' mở S10");
            var form = UiChecks.Ui(window, () =>
                (SlipFormView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var (outPrimary, inSecondary) = UiChecks.Ui(window, () =>
            {
                var outBtn = UiChecks.Descendants<Button>(form).First(b => b.Content?.ToString() == "Xuất kho");
                var inBtn = UiChecks.Descendants<Button>(form).First(b => b.Content?.ToString() == "Nhập kho");
                return (ReferenceEquals(outBtn.Style, TaskCard.TryStyle("PrimaryButton")),
                    ReferenceEquals(inBtn.Style, TaskCard.TryStyle("SecondaryButton")));
            });
            UiChecks.Assert(outPrimary, "R12m: S10 mở từ S13 phải mở sẵn loại 'Xuất kho'");
            UiChecks.Assert(inSecondary, "R12m: S10 mở từ S13 thì nút 'Nhập kho' phải là SecondaryButton");
            var (matText, qtyTexts) = UiChecks.Ui(window, () =>
            {
                var matBox = UiChecks.Descendants<ComboBox>(form).First();
                var boxes = UiChecks.Descendants<TextBox>(form).Select(t => t.Text).ToList();
                return (matBox.SelectedItem?.ToString() ?? "", boxes);
            });
            UiChecks.Assert(matText.Contains("GO-R12SM1A", StringComparison.Ordinal),
                $"R12m: S10 mở từ S13 phải chọn sẵn mã GO-R12SM1A, thực tế '{matText}'");
            UiChecks.Assert(qtyTexts.Contains("6"),
                "R12m: S10 mở từ S13 phải điền sẵn số còn thiếu 6");
            UiChecks.Assert(UiChecks.Ui(window, () => new StockService(db).ListSlips(new SlipFilter()).Count) == slipsBefore,
                "R12m: mở S10 từ S13 không được tự tạo phiếu kho");
            UiChecks.Assert(UiChecks.Ui(window, () => new StockService(db).CurrentStock(matA)) == stockBefore,
                "R12m: mở S10 từ S13 không được trừ tồn");
            // Chưa nối S10 (callback null) → nút mờ, không bấm được.
            var unwiredView = UiChecks.Ui(window, () =>
            {
                var v = new BomView(db, () => AppState.Tasks!.CurrentUser, quoteId);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => unwiredView.UpdateLayout());
            var unwiredButton = WpfDriver.FindButton(unwiredView, "Tạo phiếu XK")
                ?? throw new InvalidOperationException("R12m: S13 thiếu nút 'Tạo phiếu XK' (view chưa nối)");
            UiChecks.Assert(UiChecks.Ui(window, () => !unwiredButton.IsEnabled),
                "R12m: chưa nối S10 thì nút 'Tạo phiếu XK' phải mờ");
            return true;
        });

        runner.Check("R12g SPEC-N5 S11 che do Pipeline: 5 cot dung ten/thu tu + the theo giai doan + nut dang chon tim", () =>
        {
            var view = UiChecks.Ui(window, () =>
            {
                var v = new QuoteListView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var pipelineButton = WpfDriver.FindButton(view, "Pipeline")
                ?? throw new InvalidOperationException("R12g: S11 thiếu nút 'Pipeline'");
            WpfDriver.ClickBeginInvoke(pipelineButton);
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => UiChecks.Descendants<Border>(view)
                    .Count(b => b.Tag is DealStage) == 5),
                "bấm 'Pipeline' hiện 5 cột");
            var (columns, pipelineStyle, listStyle) = UiChecks.Ui(window, () =>
            {
                var cols = UiChecks.Descendants<Border>(view).Where(b => b.Tag is DealStage)
                    .Select(b => (DealStage)b.Tag!).ToList();
                var pipe = UiChecks.Descendants<Button>(view)
                    .First(b => b.Content?.ToString() == "Pipeline");
                var list = UiChecks.Descendants<Button>(view)
                    .First(b => b.Content?.ToString() == "Danh sách");
                return (cols, pipe.Style, list.Style);
            });
            var expected = DealStageNames.All.Select(a => a.Stage).ToList();
            UiChecks.Assert(columns.SequenceEqual(expected),
                $"R12g: 5 cột phải đúng thứ tự Tư vấn → Khảo sát → Báo giá → Ký hợp đồng → Bàn giao, thực tế {string.Join(", ", columns)}");
            UiChecks.Assert(pipelineStyle == TaskCard.TryStyle("PrimaryButton"),
                "R12g: nút 'Pipeline' đang chọn phải dùng PrimaryButton (tím)");
            UiChecks.Assert(listStyle == TaskCard.TryStyle("SecondaryButton"),
                "R12g: nút 'Danh sách' không chọn phải dùng SecondaryButton");
            // Thẻ theo giai đoạn của thương vụ: A1 Tư vấn, A2 Khảo sát, A3 Báo giá (seed R12a).
            foreach (var (code, stage) in new[]
                     {
                         ("BG-R12A1", DealStage.TuVan), ("BG-R12A2", DealStage.KhaoSat),
                         ("BG-R12A3", DealStage.BaoGia),
                     })
            {
                var inColumn = UiChecks.Ui(window, () =>
                {
                    var col = UiChecks.Descendants<Border>(view)
                        .First(b => b.Tag is DealStage s && s == stage);
                    return UiChecks.Descendants<TextBlock>(col)
                        .Any(t => t.Text.Contains(code, StringComparison.Ordinal));
                });
                UiChecks.Assert(inColumn,
                    $"R12g: thẻ {code} phải nằm ở cột {DealStageNames.NameOf(stage)}");
            }

            // Về lại Danh sách: cột pipeline biến mất, thẻ danh sách hiện lại.
            // Sản phẩm chỉ đổi Visibility (_cardsPanel hiện, _pipelineScroll ẩn
            // — QuoteListView.cs RenderList) chứ KHÔNG xóa cột khỏi cây logic:
            // đếm Border Tag DealStage trong cây logic không bao giờ về 0
            // (bẫy Visibility, cùng họ R7a/R11b đợt 2). Assert theo Visibility
            // của _pipelineScroll — ScrollViewer duy nhất có thanh ngang Auto
            // (root + cột pipeline đều chỉ có thanh dọc Auto) — + thẻ hiện lại.
            var listButton = WpfDriver.FindButton(view, "Danh sách")
                ?? throw new InvalidOperationException("R12g: S11 thiếu nút 'Danh sách'");
            WpfDriver.ClickBeginInvoke(listButton);
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => UiChecks.Descendants<ScrollViewer>(view)
                    .First(s => s.HorizontalScrollBarVisibility == ScrollBarVisibility.Auto
                        && s.VerticalScrollBarVisibility == ScrollBarVisibility.Disabled)
                    .Visibility == Visibility.Collapsed
                    && UiChecks.Descendants<TextBlock>(view)
                        .Any(t => t.Text.Contains("BG-R12A1", StringComparison.Ordinal))),
                "bấm 'Danh sách' về dạng danh sách");
            var (listStyleBack, pipelineStyleBack) = UiChecks.Ui(window, () =>
            {
                var list = UiChecks.Descendants<Button>(view)
                    .First(b => b.Content?.ToString() == "Danh sách");
                var pipe = UiChecks.Descendants<Button>(view)
                    .First(b => b.Content?.ToString() == "Pipeline");
                return (list.Style, pipe.Style);
            });
            UiChecks.Assert(listStyleBack == TaskCard.TryStyle("PrimaryButton"),
                "R12g: nút 'Danh sách' đang chọn phải dùng PrimaryButton (tím)");
            UiChecks.Assert(pipelineStyleBack == TaskCard.TryStyle("SecondaryButton"),
                "R12g: nút 'Pipeline' không chọn phải dùng SecondaryButton");
            return true;
        });

        runner.Check("R12h SPEC-N5 S11 loc ngay: khoang ngay loc dung theo QuoteDate + khoang sai bao loi + Xoa bo loc", () =>
        {
            var view = UiChecks.Ui(window, () =>
            {
                var v = new QuoteListView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            // Việc 143 nhóm B (gốc #8): SelectedDateChanged chỉ Refresh khi view
            // đã Loaded (QuoteListView.cs:133,136). Gán ngày ngay sau khi dựng
            // view thì IsLoaded còn false → Refresh bị nuốt, WaitFor sau đó
            // timeout 10s (run 30). Chờ Loaded xong (WaitFor poll + Sleep(50)
            // để dispatcher xử lý sự kiện Loaded) rồi mới gán ngày.
            UiChecks.WaitFor(window, () => view.IsLoaded,
                "S11 tải xong trước khi lọc ngày");
            var a2Date = UiChecks.Ui(window, () =>
            {
                using var cmd = db.Conn.CreateCommand();
                cmd.CommandText = "SELECT QuoteDate FROM Quotes WHERE Code = 'BG-R12A2';";
                return DateOnly.Parse((string)cmd.ExecuteScalar()!);
            });
            var (fromPicker, toPicker) = UiChecks.Ui(window, () =>
            {
                var pickers = UiChecks.Descendants<DatePicker>(view).ToList();
                return (pickers.First(p => (string?)p.Tag == "DateFrom"),
                    pickers.First(p => (string?)p.Tag == "DateTo"));
            });
            UiChecks.Ui(window, () =>
                fromPicker.SelectedDate = a2Date.AddDays(-1).ToDateTime(TimeOnly.MinValue));
            UiChecks.Ui(window, () =>
                toPicker.SelectedDate = a2Date.AddDays(1).ToDateTime(TimeOnly.MinValue));
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => UiChecks.Descendants<TextBlock>(view)
                    .Any(t => t.Text.Contains("BG-R12A2", StringComparison.Ordinal))
                    && !UiChecks.Descendants<TextBlock>(view)
                        .Any(t => t.Text.Contains("BG-R12A1", StringComparison.Ordinal))
                    && !UiChecks.Descendants<TextBlock>(view)
                        .Any(t => t.Text.Contains("BG-R12A3", StringComparison.Ordinal))),
                "lọc ngày quanh BG-R12A2 chỉ hiện BG-R12A2, ẩn BG-R12A1/BG-R12A3");
            // Khoảng sai: Từ > Đến → báo lỗi đỏ nội tuyến.
            UiChecks.Ui(window, () =>
                fromPicker.SelectedDate = a2Date.AddDays(1).ToDateTime(TimeOnly.MinValue));
            UiChecks.Ui(window, () =>
                toPicker.SelectedDate = a2Date.AddDays(-1).ToDateTime(TimeOnly.MinValue));
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => UiChecks.Descendants<TextBlock>(view)
                    .Any(t => t.Text.Contains("Khoảng ngày chưa đúng", StringComparison.Ordinal))),
                "Từ > Đến hiện lỗi 'Khoảng ngày chưa đúng'");
            // "Xóa bộ lọc" xóa cả 2 ô ngày + hiện lại tất cả.
            var clearButton = WpfDriver.FindButton(view, "Xóa bộ lọc")
                ?? throw new InvalidOperationException("R12h: S11 thiếu nút 'Xóa bộ lọc'");
            WpfDriver.ClickBeginInvoke(clearButton);
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => fromPicker.SelectedDate is null
                    && toPicker.SelectedDate is null
                    && UiChecks.Descendants<TextBlock>(view)
                        .Any(t => t.Text.Contains("BG-R12A1", StringComparison.Ordinal))
                    && UiChecks.Descendants<TextBlock>(view)
                        .Any(t => t.Text.Contains("BG-R12A3", StringComparison.Ordinal))),
                "bấm 'Xóa bộ lọc' xóa ô ngày + hiện lại BG-R12A1/BG-R12A3");
            return true;
        });

        runner.Check("R12i SPEC-N5 S11 dong ti le thang: Da gui/Khach duyet/ti le theo cong thuc V2-15", () =>
        {
            var view = UiChecks.Ui(window, () =>
            {
                var v = new QuoteListView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var expected = UiChecks.Ui(window, () =>
            {
                var all = new QuoteService(db).ListQuotes(QuoteListFilter.All);
                var sent = all.Count(q => q.Status is QuoteStatus.DaGui or QuoteStatus.Duyet
                    or QuoteStatus.TuChoi or QuoteStatus.HetHan);
                var approved = all.Count(q => q.Status == QuoteStatus.Duyet);
                var winRate = sent == 0 ? 0 : (int)Math.Round(100.0 * approved / sent);
                return $"Đã gửi {sent} · Khách duyệt {approved} · Tỉ lệ thắng {winRate}%";
            });
            var summary = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).First(t => (string?)t.Tag == "WinRateLine").Text);
            UiChecks.Assert(summary == expected,
                $"R12i: dòng tỉ lệ thắng phải là '{expected}', thực tế '{summary}'");
            return true;
        });

        runner.Check("R12j SPEC-N5 S11 tu het han khi mo man: het han Nhap/Da gui qua han + dong dem + khong dong Duyet/Tu choi/Het han + giai phong giu cho", () =>
        {
            UiChecks.Ui(window, () => R12Seed.InsertAutoExpireQuotes(db));
            var view = UiChecks.Ui(window, () =>
            {
                // Constructor gọi Refresh() → quét tự hết hạn chạy ngay khi mở màn.
                var v = new QuoteListView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var notice = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).First(t => (string?)t.Tag == "ExpireNotice").Text);
            UiChecks.Assert(notice == "Đã chuyển 2 báo giá sang Hết hạn",
                $"R12j: mở S11 phải hiện 'Đã chuyển 2 báo giá sang Hết hạn', thực tế '{notice}'");
            var statuses = UiChecks.Ui(window, () =>
            {
                var svc = new QuoteService(db);
                var result = new Dictionary<string, QuoteStatus>();
                foreach (var code in new[]
                         {
                             "BG-R12E1", "BG-R12E2", "BG-R12E3", "BG-R12E4",
                             "BG-R12E5", "BG-R12E6", "BG-R12E7",
                         })
                    result[code] = svc.GetQuote(SharedSeed.QuoteId(db, code))!.Status;
                return result;
            });
            foreach (var (code, want) in new[]
                     {
                         ("BG-R12E1", QuoteStatus.HetHan), ("BG-R12E2", QuoteStatus.HetHan),
                         ("BG-R12E3", QuoteStatus.Duyet), ("BG-R12E4", QuoteStatus.TuChoi),
                         ("BG-R12E5", QuoteStatus.HetHan), ("BG-R12E6", QuoteStatus.Nhap),
                         ("BG-R12E7", QuoteStatus.Nhap),
                     })
                UiChecks.Assert(statuses[code] == want,
                    $"R12j: {code} phải ở trạng thái {want}, thực tế {statuses[code]}");
            var held = UiChecks.Ui(window, () =>
                new ReservationService(db).ListBySource(ReservationSource.BaoGia,
                    SharedSeed.QuoteId(db, "BG-R12E2")).Count);
            UiChecks.Assert(held == 0,
                $"R12j: giữ chỗ của BG-R12E2 phải được giải phóng khi tự hết hạn, thực tế còn {held}");
            return true;
        });
        runner.Check("R12k SPEC-N5 S11 keo-tha doi giai doan: cot AllowDrop + dinh dang du lieu + TryMoveDealStage doi Stage that + ghi audit", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var view = UiChecks.Ui(window, () =>
            {
                var v = new QuoteListView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var pipelineButton = WpfDriver.FindButton(view, "Pipeline")
                ?? throw new InvalidOperationException("R12k: S11 thiếu nút 'Pipeline'");
            WpfDriver.ClickBeginInvoke(pipelineButton);
            UiChecks.WaitFor(window, () =>
                UiChecks.Ui(window, () => UiChecks.Descendants<Border>(view)
                    .Count(b => b.Tag is DealStage) == 5),
                "bấm 'Pipeline' hiện 5 cột");
            var allDrop = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Border>(view).Where(b => b.Tag is DealStage).All(b => b.AllowDrop));
            UiChecks.Assert(allDrop, "R12k: cả 5 cột pipeline phải AllowDrop");
            UiChecks.Assert(QuoteListView.TryParseDragData("quote:123", out var parsedId) && parsedId == 123,
                "R12k: TryParseDragData('quote:123') phải trả 123");
            UiChecks.Assert(!QuoteListView.TryParseDragData("deal:5", out _),
                "R12k: dữ liệu kéo 'deal:5' (dạng V2-15 cũ) phải bị từ chối");
            UiChecks.Assert(!QuoteListView.TryParseDragData(null, out _),
                "R12k: dữ liệu kéo null phải bị từ chối");
            // Đổi giai đoạn thật qua service (việc 129 vòng nối dây): trả true,
            // Stage đổi trong DB + ghi audit "đổi giai đoạn thương vụ".
            var a1Deal = UiChecks.Ui(window, () =>
            {
                using var cmd = db.Conn.CreateCommand();
                cmd.CommandText = "SELECT DealId FROM Quotes WHERE Code = 'BG-R12A1';";
                return (long)cmd.ExecuteScalar()!;
            });
            var a1Id = UiChecks.Ui(window, () => SharedSeed.QuoteId(db, "BG-R12A1"));
            var moved = UiChecks.Ui(window, () => view.TryMoveDealStage(a1Id, DealStage.KhaoSat));
            UiChecks.Assert(moved, "R12k: TryMoveDealStage phải trả true khi đã có service MoveDealStage");
            var stageAfter = UiChecks.Ui(window, () =>
            {
                using var cmd = db.Conn.CreateCommand();
                cmd.CommandText = "SELECT Stage FROM Deals WHERE Id = $d;";
                cmd.Parameters.AddWithValue("$d", a1Deal);
                // Việc 143 nhóm B (gốc #3): cột Stage INTEGER → SQLite trả boxed
                // Int64; (int) trực tiếp trên ExecuteScalar ném InvalidCastException
                // (run 30). Convert.ToInt32 như UiChecks.Scalar dùng Convert.ToInt64.
                return Convert.ToInt32(cmd.ExecuteScalar()!);
            });
            UiChecks.Assert(stageAfter == (int)DealStage.KhaoSat,
                $"R12k: Stage thương vụ của BG-R12A1 phải đổi sang Khảo sát (1), thực tế {stageAfter}");
            var audits = UiChecks.Ui(window, () => UiChecks.Scalar(db,
                "SELECT COUNT(*) FROM AuditLog WHERE Action = 'đổi giai đoạn thương vụ';"));
            UiChecks.Assert(audits == 1,
                $"R12k: đổi giai đoạn phải ghi 1 dòng audit, thực tế {audits}");
            return true;
        });

    }

    private static QuoteListView CurrentListView(MainWindow window) =>
        UiChecks.Ui(window, () =>
            (QuoteListView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);

    private static class R12Seed
    {
        public static void InsertQuotes(AppDb db)
        {
            SharedSeed.InsertMaterial(db, "GO-R12A", "Gỗ sồi R12", 5, 100000);
            SharedSeed.InsertMaterial(db, "GO-R12B", "Gỗ tần bì R12", 100, 100000);
            // D-S11 (SPEC-N5): ngày + giai đoạn riêng từng báo giá để khóa R12g
            // (pipeline: A1 Tư vấn, A2 Khảo sát, A3 Báo giá) + R12h (lọc ngày theo
            // QuoteDate). Ngày đều trong hạn 30 ngày nên quét tự hết hạn không động vào.
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var q1 = SharedSeed.InsertQuote(db, "BG-R12A1", QuoteStatus.Nhap,
                AppState.Tasks!.CurrentUser.Id, "KH BG-R12A1", "DA BG-R12A1", "KH", "DA",
                stage: DealStage.TuVan, quoteDate: today.AddDays(-10));
            SharedSeed.InsertBomLine(db, q1, "GO-R12A", 10, 10); // cần 11, tồn 5 → thiếu
            _ = SharedSeed.InsertQuote(db, "BG-R12A2", QuoteStatus.DaGui,
                AppState.Tasks!.CurrentUser.Id, "KH BG-R12A2", "DA BG-R12A2", "KH", "DA",
                stage: DealStage.KhaoSat, quoteDate: today.AddDays(-5)); // chưa có BOM
            var q3 = SharedSeed.InsertQuote(db, "BG-R12A3", QuoteStatus.Duyet,
                AppState.Tasks!.CurrentUser.Id, "KH BG-R12A3", "DA BG-R12A3", "KH", "DA",
                stage: DealStage.BaoGia, quoteDate: today);
            SharedSeed.InsertBomLine(db, q3, "GO-R12B", 2, 0); // cần 2, tồn 100 → đủ
        }

        /// <summary>D-S11 (SPEC-N5, R12j): 7 báo giá để khóa tự hết hạn khi mở màn.
        /// Ngày tính từ <see cref="LocalDate.Today"/> (giờ VN) như view: E1 Nháp +
        /// E2 Đã gửi quá hạn 10 ngày → Hết hạn (E2 có giữ chỗ tạo tay để khóa giải
        /// phóng); E3 Duyet / E4 Từ chối / E5 đã Hết hạn quá hạn → không động vào;
        /// E6 Nháp còn hạn → không động vào; E7 Nháp, ValidUntil đúng hôm nay (biên
        /// &lt; hôm nay mới hết hạn) → không động vào.</summary>
        public static void InsertAutoExpireQuotes(AppDb db)
        {
            SharedSeed.InsertMaterial(db, "GO-R12E", "Gỗ sồi R12E", 100, 100000);
            var today = LocalDate.Today();
            _ = SharedSeed.InsertQuote(db, "BG-R12E1", QuoteStatus.Nhap,
                AppState.Tasks!.CurrentUser.Id, "KH BG-R12E1", "DA BG-R12E1", "KH", "DA",
                stage: DealStage.TuVan, quoteDate: today.AddDays(-40));
            var e2 = SharedSeed.InsertQuote(db, "BG-R12E2", QuoteStatus.DaGui,
                AppState.Tasks!.CurrentUser.Id, "KH BG-R12E2", "DA BG-R12E2", "KH", "DA",
                stage: DealStage.TuVan, quoteDate: today.AddDays(-40));
            _ = SharedSeed.InsertQuote(db, "BG-R12E3", QuoteStatus.Duyet,
                AppState.Tasks!.CurrentUser.Id, "KH BG-R12E3", "DA BG-R12E3", "KH", "DA",
                stage: DealStage.TuVan, quoteDate: today.AddDays(-40));
            _ = SharedSeed.InsertQuote(db, "BG-R12E4", QuoteStatus.TuChoi,
                AppState.Tasks!.CurrentUser.Id, "KH BG-R12E4", "DA BG-R12E4", "KH", "DA",
                stage: DealStage.TuVan, quoteDate: today.AddDays(-40));
            _ = SharedSeed.InsertQuote(db, "BG-R12E5", QuoteStatus.HetHan,
                AppState.Tasks!.CurrentUser.Id, "KH BG-R12E5", "DA BG-R12E5", "KH", "DA",
                stage: DealStage.TuVan, quoteDate: today.AddDays(-40));
            _ = SharedSeed.InsertQuote(db, "BG-R12E6", QuoteStatus.Nhap,
                AppState.Tasks!.CurrentUser.Id, "KH BG-R12E6", "DA BG-R12E6", "KH", "DA",
                stage: DealStage.TuVan, quoteDate: today.AddDays(-10));
            _ = SharedSeed.InsertQuote(db, "BG-R12E7", QuoteStatus.Nhap,
                AppState.Tasks!.CurrentUser.Id, "KH BG-R12E7", "DA BG-R12E7", "KH", "DA",
                stage: DealStage.TuVan, quoteDate: today.AddDays(-30));
            // Giữ chỗ tạo tay cho E2 (mẫu test Expire_SentQuote_ReleasesReservations):
            // Đã gửi chưa qua Approve nên chưa có giữ chỗ tự tạo.
            new ReservationService(db).Create(AppState.Tasks!.CurrentUser,
                SharedSeed.MaterialId(db, "GO-R12E"), 3, ReservationSource.BaoGia, e2);
        }

        /// <summary>D-S11 (STD-N11): báo giá có 1 dòng VAT lạ (5% — ngoài 8/10)
        /// để ComputeTotals ném RuleException khi BuildCard tính tổng.</summary>
        public static long InsertBadVatQuote(AppDb db)
        {
            var quoteId = SharedSeed.InsertQuote(db, "BG-R12A4", QuoteStatus.Nhap,
                AppState.Tasks!.CurrentUser.Id, "KH BG-R12A4", "DA BG-R12A4", "KH", "DA");
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order]) VALUES ($q, 'Nhóm 1', 3, 0); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$q", quoteId);
            var groupId = (long)cmd.ExecuteScalar()!;
            using var itemCmd = db.Conn.CreateCommand();
            itemCmd.CommandText = "INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], VatRate) " +
                "VALUES ($q, $g, 'Hạng mục VAT lạ', 1, 'cái', 100000, 0, 0, 5);";
            itemCmd.Parameters.AddWithValue("$q", quoteId);
            itemCmd.Parameters.AddWithValue("$g", groupId);
            itemCmd.ExecuteNonQuery();
            return quoteId;
        }

        /// <summary>Việc 129 (vòng D): báo giá có 1 dòng BOM GO-R12S{tag}A
        /// (10 @10% → cần 11, tồn 5 → thiếu 6) + 1 vật tư GO-R12S{tag}B (tồn 100)
        /// để thêm dòng. Trả về (quoteId, materialAId, materialBId).</summary>
        public static (long QuoteId, long MaterialAId, long MaterialBId) InsertS13Quote(AppDb db, string tag, QuoteStatus status)
        {
            SharedSeed.InsertMaterial(db, $"GO-R12S{tag}A", $"Gỗ S13 {tag}A", 5, 100000);
            SharedSeed.InsertMaterial(db, $"GO-R12S{tag}B", $"Gỗ S13 {tag}B", 100, 100000);
            var q = SharedSeed.InsertQuote(db, $"BG-R12S{tag}", status,
                AppState.Tasks!.CurrentUser.Id, $"KH BG-R12S{tag}", $"DA BG-R12S{tag}", "KH", "DA");
            SharedSeed.InsertBomLine(db, q, $"GO-R12S{tag}A", 10, 10);
            return (q, SharedSeed.MaterialId(db, $"GO-R12S{tag}A"), SharedSeed.MaterialId(db, $"GO-R12S{tag}B"));
        }
    }
}
