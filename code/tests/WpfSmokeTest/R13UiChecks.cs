// R13 — WpfSmokeTest: S12 Soạn báo giá (VAT dòng + gợi ý kho + ẩn/hiện PDF +
// lịch N đợt + hàng hạng mục 996px ở cửa sổ 1280).
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// View được dựng trực tiếp (chưa nối vào MainWindow.Show — nối thuộc về
// điều phối viên, xem bàn giao R13) rồi đặt vào ContentHost để đo/đọc UI thật.
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R13UiChecks
{
    public static void RunR13Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R13a S12 mo duoc: VAT dong + goi y kho + an/hien PDF + lich N dot, khong con VAT tong/dat coc 50%, hang 996px o cua so 1280", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var quoteId = UiChecks.Ui(window, () =>
            {
                // Việc 143 nhóm B (gốc #5): seed mẫu R5a đã chiếm BG-000001 trước
                // (SampleDataV21 chèn mã NextCode đầu tiên) → R13a dùng mã riêng.
                var id = R13Seed.InsertQuote(db, "BG-R13A");
                // Việc 143 nhóm B (gốc #4): lưu lịch 40/40/20 theo báo giá để
                // check tự chứa — không phụ thuộc Settings DefaultPaymentSchedule
                // (W5 đã đổi thành 50/30/20; nhóm A khôi phục sau W5, nhưng lịch
                // lưu theo báo giá thì R13a xanh dù thứ tự/tiền đề đổi).
                new QuoteService(db).SaveSchedule(AppState.Tasks!.CurrentUser, id,
                    PaymentScheduleSettings.Default(), 131_200_000);
                return id;
            });
            var view = UiChecks.Ui(window, () =>
            {
                var v = new QuoteEditView(db, () => AppState.Tasks!.CurrentUser, quoteId);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var label in new[]
            {
                "Soạn báo giá", "Lịch thanh toán",
                "Xuất 2/2 nhóm hạng mục.", "Tổng cộng:", "Tạm tính:", "VAT (theo dòng):",
                "Mức giảm 8% theo NQ 204/2025/QH15 + NĐ 174/2025/NĐ-CP",
            })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R13a: S12 thiếu '{label}'");
            // Việc 156 (gốc B): 'Gửi báo giá' là Button.Content, 'Hiện khi xuất PDF' là
            // CheckBox.Content — không bao giờ xuất hiện trong Descendants<TextBlock>
            // (cây logical). Assert riêng, cả hai trong một lần (nếu không vòng nhãn
            // chết tiếp ở 'Hiện khi xuất PDF').
            var sendButton = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).FirstOrDefault(b => b.Content?.ToString() == "Gửi báo giá"));
            UiChecks.Assert(sendButton is not null, "R13a: S12 thiếu nút 'Gửi báo giá'");
            var pdfChecks = UiChecks.Ui(window, () =>
                UiChecks.Descendants<CheckBox>(view).Where(c => (string?)c.Content == "Hiện khi xuất PDF").ToList());
            UiChecks.Assert(pdfChecks.Count == 2, $"R13a: S12 thiếu checkbox 'Hiện khi xuất PDF', thực tế {pdfChecks.Count}");
            // F7: không còn ô VAT cấp báo giá / logic cọc 50% trong S12 (chuỗi kiểm
            // trong 2 assert dưới là oracle của test, không phải chữ trên màn).
            UiChecks.Assert(!texts.Any(t => t.Contains("VAT tổng", StringComparison.OrdinalIgnoreCase)),
                "R13a: S12 vẫn còn chữ 'VAT tổng'");
            UiChecks.Assert(!texts.Any(t => t.Contains("đặt cọc", StringComparison.OrdinalIgnoreCase)),
                "R13a: S12 vẫn còn chữ 'đặt cọc'");
            // Tổng tiền VAT dòng: 80tr@10% + 40tr@8% = 131.200.000 đ.
            UiChecks.Assert(texts.Any(t => t.Contains("131.200.000 đ", StringComparison.Ordinal)),
                "R13a: tổng cộng S12 phải là '131.200.000 đ'");
            // Lịch mặc định 40/40/20: đợt 1 = 52.480.000 đ, tổng 100%.
            UiChecks.Assert(texts.Any(t => t.Contains("52.480.000 đ", StringComparison.Ordinal)),
                "R13a: đợt 1 phải là '52.480.000 đ'");
            UiChecks.Assert(texts.Any(t => t.Contains("Tổng: 100%", StringComparison.Ordinal)),
                "R13a: lịch phải hiện 'Tổng: 100%'");
            // Hàng hạng mục đo bằng code ở cửa sổ 1280 (spec §C-S12: ≈996px).
            // Việc 148 (N-04, cùng họ gốc #2): window.ActualWidth đọc ngoài
            // luồng UI (chỉ để in chẩn đoán) sẽ ném "calling thread" khi chạy
            // thật — đưa vào lambda Ui() (trả tuple) như mẫu R13b.
            var (rowWidth, windowWidth) = UiChecks.Ui(window, () =>
            {
                view.UpdateLayout();
                var row = UiChecks.Descendants<Grid>(view).First(g => (string?)g.Tag == "ItemRow");
                return (row.ActualWidth, window.ActualWidth);
            });
            Console.WriteLine($"R13a: hang hang muc ActualWidth={rowWidth} (cua so {windowWidth})");
            UiChecks.Assert(rowWidth >= 990 && rowWidth <= 1000,
                $"R13a: hàng hạng mục phải ≈996px ở cửa sổ 1280, thực tế {rowWidth}");
            return true;
        });

        runner.Check("R13b Lich N dot: tong sai -> nut Gui mo + tong do; sua ve 100% -> nut sang; dot cuoi khoa Nghiem thu", () =>
        {
            // Việc 138 (#2): tự dựng S12 của riêng mình (báo giá BG-R13B mới,
            // cùng dữ liệu như seed R13a) thay vì ép kiểu ContentHost.Content
            // do R13a để lại — R13a fail thì ContentHost vẫn giữ TaskListView
            // của R11d và ép kiểu ném InvalidCastException.
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var quoteId = UiChecks.Ui(window, () =>
            {
                var id = R13Seed.InsertQuote(db, "BG-R13B");
                // Việc 143 nhóm B (gốc #4): lưu lịch 40/40/20 theo báo giá để
                // check tự chứa (xem R13a) — sửa ô % đầu 40→30 thì tổng là 90%.
                new QuoteService(db).SaveSchedule(AppState.Tasks!.CurrentUser, id,
                    PaymentScheduleSettings.Default(), 131_200_000);
                return id;
            });
            var view = UiChecks.Ui(window, () => OpenView(window, db, quoteId));
            var pctBoxes = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).Where(t => (string?)t.Tag == "SchedPct").ToList());
            UiChecks.Assert(pctBoxes.Count == 3, $"R13b: lịch phải có 3 ô %, thực tế {pctBoxes.Count}");
            var sendButton = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).First(b => b.Content?.ToString() == "Gửi báo giá"));
            UiChecks.Ui(window, () => { pctBoxes[0].Text = "30"; });
            var (enabled, totalText, totalRed) = UiChecks.Ui(window, () =>
            {
                var total = UiChecks.Descendants<TextBlock>(view)
                    .First(t => t.Text.StartsWith("Tổng:", StringComparison.Ordinal));
                // So màu theo giá trị Color (không so tham chiếu brush — Brush()
                // tạo mới khi resource chưa nạp).
                var red = TaskCard.Brush("RedText", "#DC2626").Color;
                return (sendButton.IsEnabled, total.Text,
                    total.Foreground is SolidColorBrush b && b.Color == red);
            });
            UiChecks.Assert(!enabled, "R13b: tổng 90% mà nút 'Gửi báo giá' vẫn sáng");
            UiChecks.Assert(totalText.Contains("90%", StringComparison.Ordinal),
                $"R13b: tổng phải hiện 90%, thực tế '{totalText}'");
            UiChecks.Assert(totalRed, "R13b: tổng sai phải hiện RedText");
            UiChecks.Ui(window, () => { pctBoxes[0].Text = "40"; });
            enabled = UiChecks.Ui(window, () => sendButton.IsEnabled);
            UiChecks.Assert(enabled, "R13b: tổng về 100% mà nút 'Gửi báo giá' vẫn mờ");
            // Đợt cuối luôn gắn mốc "Nghiệm thu": ô mốc chỉ đọc + nút Xóa mờ.
            var (lastMilestone, lastReadOnly, lastDeleteEnabled) = UiChecks.Ui(window, () =>
            {
                var boxes = UiChecks.Descendants<TextBox>(view)
                    .Where(t => (string?)t.Tag == "SchedMilestone").ToList();
                var last = boxes[^1];
                var row = (StackPanel)LogicalTreeHelper.GetParent(last)!;
                var del = row.Children.OfType<Button>().First(b => b.Content?.ToString() == "Xóa");
                return (last.Text, last.IsReadOnly, del.IsEnabled);
            });
            UiChecks.Assert(lastMilestone == "Nghiệm thu",
                $"R13b: mốc đợt cuối phải là 'Nghiệm thu', thực tế '{lastMilestone}'");
            UiChecks.Assert(lastReadOnly, "R13b: ô mốc đợt cuối phải chỉ đọc");
            UiChecks.Assert(!lastDeleteEnabled, "R13b: nút Xóa đợt cuối phải mờ");
            return true;
        });

        runner.Check("R13c Goi y kho: go >= 2 ky tu -> toi da 5 goi y; chon -> gan MaterialId + chip Ma VT + ton kha dung", () =>
        {
            // Việc 138 (#2): như R13b — tự dựng S12 của riêng mình (BG-R13C).
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var quoteId = UiChecks.Ui(window, () => R13Seed.InsertQuote(db, "BG-R13C"));
            var view = UiChecks.Ui(window, () => OpenView(window, db, quoteId));
            var descBoxes = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).Where(t => (string?)t.Tag == "Desc").ToList());
            UiChecks.Assert(descBoxes.Count >= 2, $"R13c: S12 phải có ≥2 ô mô tả, thực tế {descBoxes.Count}");
            // Gõ 1 ký tự → không gợi ý.
            UiChecks.Ui(window, () => { descBoxes[0].Text = "G"; });
            var suggestVisible = UiChecks.Ui(window, () =>
                UiChecks.Descendants<ListBox>(view).First(l => (string?)l.Tag == "Suggestions").Visibility);
            UiChecks.Assert(suggestVisible == Visibility.Collapsed, "R13c: gõ 1 ký tự vẫn hiện gợi ý");
            // Gõ "Gỗ" → tối đa 5 gợi ý (đã seed 6 vật tư khớp "Gỗ").
            UiChecks.Ui(window, () => { descBoxes[0].Text = "Gỗ"; });
            var (count, visible) = UiChecks.Ui(window, () =>
            {
                var box = UiChecks.Descendants<ListBox>(view).First(l => (string?)l.Tag == "Suggestions");
                return (box.Items.Count, box.Visibility);
            });
            UiChecks.Assert(visible == Visibility.Visible, "R13c: gõ 'Gỗ' không hiện gợi ý");
            UiChecks.Assert(count == 5, $"R13c: gợi ý phải tối đa 5, thực tế {count}");
            // Chọn gợi ý đầu → chip mã VT + tồn khả dụng + đơn giá đề xuất điền vào ô.
            UiChecks.Ui(window, () =>
            {
                var box = UiChecks.Descendants<ListBox>(view).First(l => (string?)l.Tag == "Suggestions");
                box.SelectedIndex = 0;
            });
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.StartsWith("Mã VT: GO-", StringComparison.Ordinal)),
                "R13c: chọn gợi ý phải hiện chip mã VT");
            UiChecks.Assert(texts.Any(t => t.Contains("Tồn khả dụng:", StringComparison.Ordinal)),
                "R13c: dòng gắn mã kho phải hiện tồn khả dụng");
            var price = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).First(t => (string?)t.Tag == "Price").Text);
            UiChecks.Assert(price == "250000",
                $"R13c: đơn giá đề xuất phải điền 250000, thực tế '{price}'");
            // Nhập tự do ở dòng 2 (không chọn gợi ý) → không có chip mã VT thứ 2.
            UiChecks.Ui(window, () => { descBoxes[1].Text = "Hạng mục tự làm"; });
            var chips = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view)
                    .Where(t => t.Text.StartsWith("Mã VT:", StringComparison.Ordinal) && t.Visibility == Visibility.Visible)
                    .ToList());
            UiChecks.Assert(chips.Count == 1,
                $"R13c: nhập tự do không được gắn chip mã VT, thực tế {chips.Count} chip hiện");
            return true;
        });

        runner.Check("R13d VAT 8% + an/hien PDF: chon 8% -> hien ghi chu NĐ 174/2025; bo tick -> tom tat doi 1/2", () =>
        {
            // Việc 138 (#2): như R13b — tự dựng S12 của riêng mình (BG-R13D).
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var quoteId = UiChecks.Ui(window, () => R13Seed.InsertQuote(db, "BG-R13D"));
            var view = UiChecks.Ui(window, () => OpenView(window, db, quoteId));
            // Dòng 2 seed sẵn VAT 8% → ghi chú đã hiện; chuyển dòng 1 sang 8% → 2 ghi chú.
            var vatBoxes = UiChecks.Ui(window, () =>
                UiChecks.Descendants<ComboBox>(view).Where(c => (string?)c.Tag == "Vat").ToList());
            UiChecks.Assert(vatBoxes.Count >= 2, $"R13d: S12 phải có ≥2 ô VAT, thực tế {vatBoxes.Count}");
            UiChecks.Ui(window, () => { vatBoxes[0].SelectedIndex = 1; });
            // Việc 143 nhóm B (gốc #7): chỉ đếm ghi chú VAT dòng — mỗi dòng 8%
            // có VatNoteText = "Mức giảm 8% theo NQ 204/2025/QH15 + NĐ 174/2025…"
            // (QuoteEditView.cs:489, QuoteService.Vat8Note). Đếm mọi TextBlock
            // chứa "174/2025" thì đếm lẫn dòng thông tin tĩnh đầu S12
            // ("…Nghị định 174/2025.", QuoteEditView.cs:151, luôn Visible) → 3.
            var notes = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view)
                    .Where(t => t.Text.StartsWith("Mức giảm 8%", StringComparison.Ordinal) && t.Visibility == Visibility.Visible)
                    .ToList());
            UiChecks.Assert(notes.Count == 2,
                $"R13d: 2 dòng 8% phải hiện 2 ghi chú NĐ 174/2025, thực tế {notes.Count}");
            // Bỏ tick "Hiện khi xuất PDF" ở nhóm đầu → tóm tắt xuất đổi 2/2 → 1/2.
            var pdfChecks = UiChecks.Ui(window, () =>
                UiChecks.Descendants<CheckBox>(view)
                    .Where(c => (string?)c.Content == "Hiện khi xuất PDF").ToList());
            UiChecks.Assert(pdfChecks.Count == 2, $"R13d: phải có 2 checkbox PDF, thực tế {pdfChecks.Count}");
            UiChecks.Ui(window, () => { pdfChecks[0].IsChecked = false; });
            var summary = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view)
                    // Việc 156 (gốc B): selector cũ First(StartsWith("Xuất ")) bắt nhầm
                    // TextBlock tiêu đề mục "Xuất PDF" (QuoteEditView.cs:170) — tóm tắt
                    // thật chứa "nhóm hạng mục".
                    .First(t => t.Text.Contains("nhóm hạng mục", StringComparison.Ordinal)).Text);
            UiChecks.Assert(summary == "Xuất 1/2 nhóm hạng mục.",
                $"R13d: bỏ tick phải đổi tóm tắt thành 'Xuất 1/2 nhóm hạng mục.', thực tế '{summary}'");
            return true;
        });

        runner.Check("R13e S12 Da gui: nut 'Xuat PDF' sang + bam mo hop luu file; PDF co dau, khong ma VT/ton kha dung, nhom tat ShowInPdf khong xuat", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var quoteId = UiChecks.Ui(window, () => R13eSeed.InsertQuote(db));
            // Bấm "Gửi báo giá" thật trên S12 Nháp (SaveDraft lưu lịch 40/40/20 rồi SendQuote).
            var draftView = UiChecks.Ui(window, () => OpenView(window, db, quoteId));
            var sendButton = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(draftView).First(b => b.Content?.ToString() == "Gửi báo giá"));
            WpfDriver.ClickBeginInvoke(sendButton);
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBlock>(draftView).Any(t => t.Text.Contains("Đã gửi báo giá.", StringComparison.Ordinal)),
                "S12 báo 'Đã gửi báo giá.' sau khi bấm Gửi");
            // Mở lại S12 của báo giá Đã gửi: nút chính phải là "Xuất PDF", sáng.
            var view = UiChecks.Ui(window, () => OpenView(window, db, quoteId));
            var exportButton = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).FirstOrDefault(b => b.Content?.ToString() == "Xuất PDF"));
            UiChecks.Assert(exportButton is not null, "R13e: S12 Đã gửi thiếu nút 'Xuất PDF'");
            // Việc 143 nhóm B (gốc #2): Button.IsEnabled là dependency property —
            // đọc ngoài luồng UI ném VerifyAccess; đọc trong Ui() như mẫu
            // R13UiChecks.cs:99 (sendButton.IsEnabled).
            var exportEnabled = UiChecks.Ui(window, () => exportButton!.IsEnabled);
            UiChecks.Assert(exportEnabled, "R13e: nút 'Xuất PDF' ở S12 Đã gửi phải sáng");
            UiChecks.Assert(!UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).Any(b => (b.Content?.ToString() ?? "").Contains("chờ R15", StringComparison.Ordinal))),
                "R13e: S12 còn nút chữ 'chờ R15'");
            // Bấm Xuất PDF → hộp lưu file Win32 thật mở (tiêu đề "Xuất báo giá PDF") → hủy.
            // exportButton đã assert non-null ở trên (Assert ném nếu null).
            UiChecks.ClickAndCancelNativeDialog(exportButton!, "Xuất báo giá PDF");
            // Nội dung PDF render từ view: có dấu, đủ tổng (nhóm ẩn vẫn tính),
            // không mã VT/tồn khả dụng/nhóm ẩn.
            var text = UiChecks.Ui(window, () => view.RenderPdfText());
            foreach (var label in new[] { "Tủ bếp gỗ sồi", "Nguyễn Văn Mẫu", "131.200.000 đ" })
                UiChecks.Assert(text.Contains(label, StringComparison.Ordinal), $"R13e: PDF thiếu '{label}'");
            foreach (var banned in new[] { "Giường gỗ tần bì", "Mã VT", "Tồn khả dụng", "GO-001" })
                UiChecks.Assert(!text.Contains(banned, StringComparison.Ordinal), $"R13e: PDF phải ẩn '{banned}'");
            // File PDF thật qua PrintService.ExportPdf: header %PDF + font DejaVu nhúng.
            var path = Path.Combine(Path.GetTempPath(), "R13e-" + Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                var ok = PrintService.ExportPdf("Báo giá BG-R13E", text, path);
                UiChecks.Assert(ok && File.Exists(path), "R13e: ExportPdf không ghi được file");
                var bytes = File.ReadAllBytes(path);
                UiChecks.Assert(bytes.Length > 100_000,
                    $"R13e: file PDF phải >100KB do nhúng font, thực tế {bytes.Length}");
                UiChecks.Assert(Encoding.ASCII.GetString(bytes, 0, 5) == "%PDF-",
                    "R13e: file không có header %PDF-");
                var ascii = Encoding.ASCII.GetString(bytes);
                UiChecks.Assert(ascii.Contains("DejaVuSans", StringComparison.Ordinal)
                    && ascii.Contains("/ToUnicode", StringComparison.Ordinal),
                    "R13e: PDF phải nhúng font DejaVu + ToUnicode (giữ dấu)");
            }
            finally
            {
                try { File.Delete(path); } catch { /* file tạm, OS dọn sau */ }
            }

            return true;
        });

        runner.Check("R13f STD-N12: nhap so sai o S12 -> o to do + bao loi + tong tien KHONG tinh theo so cu; nhap lai dung -> het do + tong doi", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var quoteId = UiChecks.Ui(window, () => R13fSeed.InsertQuote(db));
            var view = UiChecks.Ui(window, () => OpenView(window, db, quoteId));
            var qtyBoxes = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).Where(t => (string?)t.Tag == "Qty").ToList());
            var priceBoxes = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).Where(t => (string?)t.Tag == "Price").ToList());
            UiChecks.Assert(qtyBoxes.Count >= 2, $"R13f: S12 phải có ≥2 ô số lượng, thực tế {qtyBoxes.Count}");
            UiChecks.Assert(priceBoxes.Count >= 2, $"R13f: S12 phải có ≥2 ô đơn giá, thực tế {priceBoxes.Count}");
            // Tổng ban đầu: 80tr@10% + 40tr@8% = 131.200.000 đ (đọc trên mọi TextBlock
            // của view như R13a — nhãn "Tổng cộng:" và con số nằm ở 2 TextBlock riêng).
            UiChecks.Assert(UiChecks.Ui(window, () =>
                    UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.Contains("131.200.000 đ", StringComparison.Ordinal))),
                "R13f: tổng ban đầu phải là '131.200.000 đ'");
            // Nhập chữ vào ô số lượng → ô tô đỏ + có thông báo lỗi + tổng KHÔNG đổi.
            UiChecks.Ui(window, () => { qtyBoxes[0].Text = "abc"; });
            var (qtyRed, qtyError, totalAfterBadQty) = UiChecks.Ui(window, () =>
            {
                var red = TaskCard.Brush("RedText", "#DC2626").Color;
                var isRed = qtyBoxes[0].BorderBrush is SolidColorBrush b && b.Color == red;
                var err = UiChecks.Descendants<TextBlock>(view)
                    .Where(t => (string?)t.Tag == "NumError" && t.Visibility == Visibility.Visible)
                    .Select(t => t.Text).ToList();
                var totalOk = UiChecks.Descendants<TextBlock>(view)
                    .Any(t => t.Text.Contains("131.200.000 đ", StringComparison.Ordinal));
                return (isRed, err, totalOk);
            });
            UiChecks.Assert(qtyRed, "R13f: nhập 'abc' vào số lượng mà ô không tô đỏ");
            UiChecks.Assert(qtyError.Any(t => t.Contains("Số lượng", StringComparison.Ordinal)),
                "R13f: nhập 'abc' vào số lượng mà không có thông báo lỗi 'Số lượng…'");
            UiChecks.Assert(totalAfterBadQty, "R13f: nhập số sai mà tổng đổi theo số cũ/sai");
            // Nhập số âm vào ô đơn giá → ô tô đỏ + có thông báo lỗi + tổng KHÔNG đổi.
            UiChecks.Ui(window, () => { priceBoxes[0].Text = "-5"; });
            var (priceRed, priceError, totalAfterBadPrice) = UiChecks.Ui(window, () =>
            {
                var red = TaskCard.Brush("RedText", "#DC2626").Color;
                var isRed = priceBoxes[0].BorderBrush is SolidColorBrush b && b.Color == red;
                var err = UiChecks.Descendants<TextBlock>(view)
                    .Where(t => (string?)t.Tag == "NumError" && t.Visibility == Visibility.Visible)
                    .Select(t => t.Text).ToList();
                var totalOk = UiChecks.Descendants<TextBlock>(view)
                    .Any(t => t.Text.Contains("131.200.000 đ", StringComparison.Ordinal));
                return (isRed, err, totalOk);
            });
            UiChecks.Assert(priceRed, "R13f: nhập '-5' vào đơn giá mà ô không tô đỏ");
            UiChecks.Assert(priceError.Any(t => t.Contains("Đơn giá", StringComparison.Ordinal)),
                "R13f: nhập '-5' vào đơn giá mà không có thông báo lỗi 'Đơn giá…'");
            UiChecks.Assert(totalAfterBadPrice, "R13f: nhập đơn giá âm mà tổng đổi");
            // Nhập lại đúng cả 2 ô → hết đỏ, hết lỗi, tổng tính theo số mới
            // (2 × 80tr@10% + 40tr@8% = 219.200.000 đ).
            UiChecks.Ui(window, () => { qtyBoxes[0].Text = "2"; priceBoxes[0].Text = "80000000"; });
            var (qtyRedAfter, priceRedAfter, errorsAfter, totalAfterFix) = UiChecks.Ui(window, () =>
            {
                var red = TaskCard.Brush("RedText", "#DC2626").Color;
                bool IsRed(TextBox box) => box.BorderBrush is SolidColorBrush b && b.Color == red;
                var err = UiChecks.Descendants<TextBlock>(view)
                    .Where(t => (string?)t.Tag == "NumError" && t.Visibility == Visibility.Visible)
                    .Select(t => t.Text).ToList();
                var totalOk = UiChecks.Descendants<TextBlock>(view)
                    .Any(t => t.Text.Contains("219.200.000 đ", StringComparison.Ordinal));
                return (IsRed(qtyBoxes[0]), IsRed(priceBoxes[0]), err, totalOk);
            });
            UiChecks.Assert(!qtyRedAfter, "R13f: nhập lại số lượng đúng mà ô vẫn đỏ");
            UiChecks.Assert(!priceRedAfter, "R13f: nhập lại đơn giá đúng mà ô vẫn đỏ");
            UiChecks.Assert(errorsAfter.Count == 0,
                $"R13f: nhập lại đúng mà còn {errorsAfter.Count} thông báo lỗi số hiện");
            UiChecks.Assert(totalAfterFix, "R13f: nhập lại đúng mà tổng không phải '219.200.000 đ'");
            return true;
        });

        runner.Check("R13g SPEC-N4 bo sung (a): PDF bao gia in lich thanh toan cua chinh bao gia (mac dinh 40/40/20), tien tung dot khop ComputeTotals", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var quoteId = UiChecks.Ui(window, () =>
            {
                var id = R13N4Seed.InsertQuote(db, "BG-R13G", 0, withBom: false);
                // Việc 143 nhóm B (gốc #4): lưu lịch 40/40/20 theo báo giá để
                // check tự chứa (xem R13a) — RenderPdfText in lịch đã lưu.
                new QuoteService(db).SaveSchedule(AppState.Tasks!.CurrentUser, id,
                    PaymentScheduleSettings.Default(), 131_200_000);
                return id;
            });
            var view = UiChecks.Ui(window, () => OpenView(window, db, quoteId));
            var text = UiChecks.Ui(window, () => view.RenderPdfText());
            foreach (var label in new[]
            {
                "Lịch thanh toán:",
                "Đợt 1: Tạm ứng — 40% — 52.480.000 đ",
                "Đợt 2: Giao hàng tại xưởng — 40% — 52.480.000 đ",
                "Đợt 3: Nghiệm thu — 20% — 26.240.000 đ",
            })
                UiChecks.Assert(text.Contains(label, StringComparison.Ordinal), $"R13g: PDF thiếu '{label}'");
            return true;
        });

        runner.Check("R13h SPEC-N4: S12 Da duyet — nut chinh 'Tao du an' Primary, 'Tao hop dong' + 'Xuat PDF' Secondary (viec 130 W3, quyet §H #2)", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var quoteId = UiChecks.Ui(window, () => R13N4Seed.InsertQuote(db, "BG-R13H", 2, withBom: false));
            var view = UiChecks.Ui(window, () => OpenView(window, db, quoteId));
            var (projectButton, contractButton, exportButton, primaryCount) = UiChecks.Ui(window, () =>
            {
                var buttons = UiChecks.Descendants<Button>(view).ToList();
                Button? Find(string content) => buttons.FirstOrDefault(b => b.Content?.ToString() == content);
                var primaries = buttons.Where(b => b.IsVisible
                    && ReferenceEquals(b.Style, TaskCard.TryStyle("PrimaryButton"))).ToList();
                return (Find("Tạo dự án"), Find("Tạo hợp đồng"), Find("Xuất PDF"), primaries.Count);
            });
            UiChecks.Assert(projectButton is not null, "R13h: S12 Đã duyệt thiếu nút 'Tạo dự án'");
            UiChecks.Assert(ReferenceEquals(projectButton!.Style, TaskCard.TryStyle("PrimaryButton")),
                "R13h: nút 'Tạo dự án' phải là PrimaryButton");
            UiChecks.Assert(contractButton is not null, "R13h: S12 Đã duyệt thiếu nút 'Tạo hợp đồng'");
            UiChecks.Assert(ReferenceEquals(contractButton!.Style, TaskCard.TryStyle("SecondaryButton")),
                "R13h: nút 'Tạo hợp đồng' phải xuống SecondaryButton");
            UiChecks.Assert(exportButton is not null
                && ReferenceEquals(exportButton.Style, TaskCard.TryStyle("SecondaryButton")),
                "R13h: nút 'Xuất PDF' ở Đã duyệt phải xuống SecondaryButton (quyết §H #2, việc 130 W3)");
            // §H #2 (1 nút chính/trạng thái): Đã duyệt chỉ còn đúng 1 Primary ("Tạo dự án").
            UiChecks.Assert(primaryCount == 1,
                $"R13h: S12 Đã duyệt phải có đúng 1 nút Primary, đang có {primaryCount}");
            Console.WriteLine($"R13h: S12 Da duyet co {primaryCount} nut Primary dang hien ('Tao du an')");
            return true;
        });

        runner.Check("R13i SPEC-N4: tu luu nhap — sua o Khach hang / Ngay bao gia roi roi khoi o (LostFocus) -> DB luu, dong trang thai bao 'Da tu luu nhap'", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var quoteId = UiChecks.Ui(window, () => R13N4Seed.InsertQuote(db, "BG-R13I", 0, withBom: false));
            var view = UiChecks.Ui(window, () => OpenView(window, db, quoteId));
            var customerBox = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).First(t => (string?)t.Tag == "CustomerName"));
            UiChecks.Ui(window, () =>
            {
                customerBox.Text = "Khách Tự Lưu";
                customerBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            });
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.Contains("Đã tự lưu nháp", StringComparison.Ordinal)),
                "S12 báo 'Đã tự lưu nháp' sau khi rời ô Khách hàng");
            var savedName = UiChecks.Ui(window, () => new QuoteService(db).GetQuote(quoteId)!.CustomerName);
            UiChecks.Assert(savedName == "Khách Tự Lưu",
                $"R13i: tự lưu không ghi tên khách, DB còn '{savedName}'");
            // Đổi ngày báo giá rồi rời ô → tự lưu ngày mới.
            var dateBox = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).First(t => (string?)t.Tag == "QuoteDate"));
            var newDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
            UiChecks.Ui(window, () =>
            {
                dateBox.Text = newDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                dateBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            });
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.Contains("Đã tự lưu nháp", StringComparison.Ordinal)),
                "S12 báo 'Đã tự lưu nháp' sau khi rời ô Ngày báo giá");
            var savedDate = UiChecks.Ui(window, () => new QuoteService(db).GetQuote(quoteId)!.QuoteDate);
            UiChecks.Assert(savedDate == newDate,
                $"R13i: tự lưu không ghi ngày mới, DB còn {savedDate:yyyy-MM-dd}");
            return true;
        });

        runner.Check("R13j SPEC-N4: bam 'Tao du an' -> hop xac nhan xem truoc (2 viec/1 phieu/1 thieu) -> Yes -> hop ket qua -> DB co du an/viec/phieu/de xuat Thieu, bao gia ghi ProjectId", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var quoteId = UiChecks.Ui(window, () => R13N4Seed.InsertQuote(db, "BG-R13J", 2, withBom: true));
            var view = UiChecks.Ui(window, () => OpenView(window, db, quoteId));
            // Việc 143 nhóm B (gốc #8): DB chung đã có 8 dự án từ các seed chạy
            // trước (R5a/R6/R7/R8/R11) nên đếm toàn DB ra 9 — đếm DELTA trước/sau
            // khi bấm (cùng cách cho cả 4 assert sau, vì tasks/slips/requests
            // cũng đếm toàn DB và sẽ fail tiếp nếu chỉ sửa dòng projects).
            var (projectsBefore, tasksBefore, slipsBefore, requestsBefore) = UiChecks.Ui(window, () => (
                UiChecks.Scalar(db, "SELECT COUNT(*) FROM Projects;"),
                UiChecks.Scalar(db, "SELECT COUNT(*) FROM Tasks;"),
                UiChecks.Scalar(db, "SELECT COUNT(*) FROM StockSlips WHERE Type = 1 AND Status = 0;"),
                UiChecks.Scalar(db, "SELECT COUNT(*) FROM MaterialRequests WHERE Status = 3;")));
            var projectButton = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).First(b => b.Content?.ToString() == "Tạo dự án"));
            WpfDriver.ClickBeginInvoke(projectButton);
            var confirm = WaitNativeMessageBox("Tạo dự án từ báo giá");
            foreach (var label in new[] { "2 việc", "1 phiếu xuất kho", "1 vật tư thiếu" })
                UiChecks.Assert(confirm.Contains(label, StringComparison.Ordinal),
                    $"R13j: hộp xác nhận thiếu '{label}', thực tế '{confirm}'");
            ClickNativeButton("Tạo dự án từ báo giá", "Yes");
            var dialog = UiChecks.WaitForWindow<ProjectCreatedDialog>(window, "hộp Đã tạo dự án");
            var dialogText = UiChecks.Ui(dialog, () =>
                UiChecks.Descendants<TextBlock>(dialog).Select(t => t.Text).ToList());
            UiChecks.Assert(dialogText.Any(t => t.Contains("DA-", StringComparison.Ordinal)),
                "R13j: hộp kết quả thiếu mã dự án DA-…");
            UiChecks.Assert(dialogText.Any(t => t.Contains("2 việc", StringComparison.Ordinal)),
                "R13j: hộp kết quả thiếu '2 việc'");
            WpfDriver.ClickClose(dialog, WpfDriver.FindButton(dialog, "Đóng")
                ?? throw new InvalidOperationException("R13j: hộp kết quả thiếu nút Đóng"));
            // DB: 1 dự án + 2 việc + 1 phiếu XK Lưu tạm + 1 đề xuất Thiếu; báo giá ghi ProjectId.
            var (projectId, projects, tasks, slips, requests, buttonHidden) = UiChecks.Ui(window, () =>
            {
                var pid = new QuoteService(db).GetQuote(quoteId)!.ProjectId;
                return (pid,
                    UiChecks.Scalar(db, "SELECT COUNT(*) FROM Projects;"),
                    UiChecks.Scalar(db, "SELECT COUNT(*) FROM Tasks;"),
                    UiChecks.Scalar(db, "SELECT COUNT(*) FROM StockSlips WHERE Type = 1 AND Status = 0;"),
                    UiChecks.Scalar(db, "SELECT COUNT(*) FROM MaterialRequests WHERE Status = 3;"),
                    projectButton.Visibility == Visibility.Collapsed);
            });
            UiChecks.Assert(projectId is not null, "R13j: báo giá chưa ghi ProjectId sau khi tạo dự án");
            UiChecks.Assert(projects == projectsBefore + 1, $"R13j: phải thêm 1 dự án, thực tế {projects} (trước {projectsBefore})");
            UiChecks.Assert(tasks == tasksBefore + 2, $"R13j: phải thêm 2 việc, thực tế {tasks} (trước {tasksBefore})");
            UiChecks.Assert(slips == slipsBefore + 1, $"R13j: phải thêm 1 phiếu XK Lưu tạm, thực tế {slips} (trước {slipsBefore})");
            UiChecks.Assert(requests == requestsBefore + 1, $"R13j: phải thêm 1 đề xuất Thiếu, thực tế {requests} (trước {requestsBefore})");
            UiChecks.Assert(buttonHidden, "R13j: tạo xong mà nút 'Tạo dự án' vẫn hiện");
            return true;
        });

        runner.Check("R13k NOI-DAY S12: hop ket qua 'Tao du an' — nut 'Xem du an' mo S4, nut 'Xem kho' mo S8", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            // "Xem dự án": mở S12 qua MainWindow.OpenQuote (đã nối 2 callback) rồi bấm.
            var quoteId = UiChecks.Ui(window, () => R13N4Seed.InsertQuote(db, "BG-R13K", 2, withBom: true));
            UiChecks.Ui(window, () => window.OpenQuote(quoteId));
            var view = CurrentView(window);
            var projectButton = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view).First(b => b.Content?.ToString() == "Tạo dự án"));
            WpfDriver.ClickBeginInvoke(projectButton);
            var confirm = WaitNativeMessageBox("Tạo dự án từ báo giá");
            UiChecks.Assert(confirm.Contains("2 việc", StringComparison.Ordinal),
                "R13k: hộp xác nhận thiếu '2 việc'");
            ClickNativeButton("Tạo dự án từ báo giá", "Yes");
            var dialog = UiChecks.WaitForWindow<ProjectCreatedDialog>(window, "hộp Đã tạo dự án");
            WpfDriver.ClickClose(dialog, WpfDriver.FindButton(dialog, "Xem dự án")
                ?? throw new InvalidOperationException("R13k: hộp kết quả thiếu nút 'Xem dự án'"));
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")?.Content is ProjectOverviewView,
                "bấm 'Xem dự án' mở S4");
            // "Xem kho": báo giá thứ 2 (mỗi báo giá chỉ tạo dự án 1 lần).
            var quoteId2 = UiChecks.Ui(window, () => R13N4Seed.InsertQuote(db, "BG-R13K2", 2, withBom: true));
            UiChecks.Ui(window, () => window.OpenQuote(quoteId2));
            var view2 = CurrentView(window);
            var projectButton2 = UiChecks.Ui(window, () =>
                UiChecks.Descendants<Button>(view2).First(b => b.Content?.ToString() == "Tạo dự án"));
            WpfDriver.ClickBeginInvoke(projectButton2);
            var confirm2 = WaitNativeMessageBox("Tạo dự án từ báo giá");
            UiChecks.Assert(confirm2.Contains("2 việc", StringComparison.Ordinal),
                "R13k: hộp xác nhận (lần 2) thiếu '2 việc'");
            ClickNativeButton("Tạo dự án từ báo giá", "Yes");
            var dialog2 = UiChecks.WaitForWindow<ProjectCreatedDialog>(window, "hộp Đã tạo dự án");
            WpfDriver.ClickClose(dialog2, WpfDriver.FindButton(dialog2, "Xem kho")
                ?? throw new InvalidOperationException("R13k: hộp kết quả thiếu nút 'Xem kho'"));
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")?.Content is InventoryView,
                "bấm 'Xem kho' mở S8");
            return true;
        });
    }

    private static QuoteEditView CurrentView(MainWindow window) =>
        UiChecks.Ui(window, () =>
            (QuoteEditView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);

    /// <summary>Mở S12 của 1 báo giá rồi đặt vào ContentHost (dùng chung cho R13e:
    /// mở lần 1 ở Nháp để gửi, mở lần 2 ở Đã gửi để kiểm nút Xuất PDF).</summary>
    private static QuoteEditView OpenView(MainWindow window, AppDb db, long quoteId)
    {
        var v = new QuoteEditView(db, () => AppState.Tasks!.CurrentUser, quoteId);
        WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
        v.UpdateLayout();
        return v;
    }

    /// <summary>Chờ hộp Win32 #32770 theo tiêu đề tối đa 10s, trả text trong hộp
    /// (như ClickAndCancelNativeDialog nhưng KHÔNG đóng — để test bấm nút Yes/No).</summary>
    private static string WaitNativeMessageBox(string title)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            var box = UiChecks.FindNativeMessageBox(title);
            if (box is not null) return box.Value.Text;
            Thread.Sleep(50);
        }

        throw new TimeoutException($"Chờ quá 10 giây: hộp Win32 '{title}'");
    }

    /// <summary>Bấm 1 nút trong hộp Win32 #32770 theo chữ nút (bỏ dấu &amp; khi so;
    /// nút Yes trên Windows tiếng Việt hiện "Có"). Không khớp chữ nào thì bấm nút
    /// đầu tiên (hộp Yes/No: Yes đứng trước No).</summary>
    private static void ClickNativeButton(string title, string buttonText)
    {
        var box = UiChecks.FindNativeMessageBox(title)
            ?? throw new InvalidOperationException($"Không thấy hộp Win32 '{title}' để bấm '{buttonText}'");
        IntPtr? target = null;
        IntPtr? firstButton = null;
        EnumChildWindows(box.Hwnd, (child, _) =>
        {
            var cls = new StringBuilder(64);
            GetClassName(child, cls, cls.Capacity);
            if (cls.ToString() != "Button") return true;
            firstButton ??= child;
            var text = new StringBuilder(256);
            GetWindowText(child, text, text.Capacity);
            var label = text.ToString().Replace("&", "", StringComparison.Ordinal);
            if (label.Equals(buttonText, StringComparison.OrdinalIgnoreCase)
                || (buttonText == "Yes" && label == "Có"))
            {
                target = child;
                return false;
            }

            return true;
        }, IntPtr.Zero);
        var button = target ?? firstButton
            ?? throw new InvalidOperationException($"Hộp '{title}' không có nút bấm nào");
        SendMessage(button, BmClick, IntPtr.Zero, IntPtr.Zero);
    }

    private const int BmClick = 0x00F5;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr hWndParent, EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    /// <summary>Seed SPEC-N4: báo giá mã riêng (Quotes.Code UNIQUE — mỗi check 1 mã),
    /// 2 nhóm (80tr@10% + 40tr@8% = 131.200.000 đ). status: 0 Nháp / 2 Duyet (chèn
    /// thẳng trạng thái, không đi qua Approve — check UI chỉ cần màn Đã duyệt).
    /// withBom: chèn BOM (gỗ sồi cần 5 × 1,1 = 5,5 / tồn 10 → đủ; bản lề cần 8 /
    /// tồn 0 → thiếu) để hộp xem trước đếm 2 việc / 1 phiếu / 1 thiếu.</summary>
    private static class R13N4Seed
    {
        public static long InsertQuote(AppDb db, string code, int status, bool withBom)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var now = DateTime.UtcNow.ToString("o");
            long dealId;
            using (var cmd = db.Conn.CreateCommand())
            {
                cmd.CommandText = "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
                    $"VALUES ('Nguyễn Văn Mẫu', 'Căn hộ mẫu', 0, '{now}', '{now}'); SELECT last_insert_rowid();";
                dealId = (long)cmd.ExecuteScalar()!;
            }

            long quoteId;
            using (var cmd = db.Conn.CreateCommand())
            {
                cmd.CommandText = """
                    INSERT INTO Quotes (Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                        QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount,
                        TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId)
                    VALUES ($c, $d, 'Nguyễn Văn Mẫu', '', '', 'Căn hộ mẫu',
                        $q, 30, 10, 50, NULL, NULL, '', '', '', $st, $u, $now, $now, NULL);
                    SELECT last_insert_rowid();
                    """;
                cmd.Parameters.AddWithValue("$c", code);
                cmd.Parameters.AddWithValue("$d", dealId);
                cmd.Parameters.AddWithValue("$q", today.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("$st", status);
                cmd.Parameters.AddWithValue("$u", AppState.Tasks!.CurrentUser.Id);
                cmd.Parameters.AddWithValue("$now", now);
                quoteId = (long)cmd.ExecuteScalar()!;
            }

            var item1 = InsertGroup(db, quoteId, "Sản xuất tủ bếp", 0, "Tủ bếp gỗ sồi", 1, 80_000_000, 10, step: 1);
            var item2 = InsertGroup(db, quoteId, "Lắp đặt tủ bếp", 1, "Lắp tủ bếp", 1, 40_000_000, 8, step: 3);
            if (!withBom) return quoteId;
            var goId = InsertMaterial(db, "GO-N4", "Gỗ sồi", 10);
            var banLeId = InsertMaterial(db, "PK-N4", "Bản lề", 0);
            InsertBomLine(db, quoteId, item1, goId, 5, 10);
            InsertBomLine(db, quoteId, item2, banLeId, 8, 0);
            return quoteId;
        }

        private static long InsertGroup(AppDb db, long quoteId, string name, int order,
            string desc, double qty, long price, double vatRate, int step)
        {
            long groupId;
            using (var cmd = db.Conn.CreateCommand())
            {
                cmd.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order], ShowInPdf) " +
                    "VALUES ($q, $n, $s, $o, 1); SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("$q", quoteId);
                cmd.Parameters.AddWithValue("$n", name);
                cmd.Parameters.AddWithValue("$s", step);
                cmd.Parameters.AddWithValue("$o", order);
                groupId = (long)cmd.ExecuteScalar()!;
            }

            using var itemCmd = db.Conn.CreateCommand();
            itemCmd.CommandText = """
                INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], VatRate, MaterialId)
                VALUES ($q, $g, $d, $qty, 'cái', $p, 0, 0, $v, NULL); SELECT last_insert_rowid();
                """;
            itemCmd.Parameters.AddWithValue("$q", quoteId);
            itemCmd.Parameters.AddWithValue("$g", groupId);
            itemCmd.Parameters.AddWithValue("$d", desc);
            itemCmd.Parameters.AddWithValue("$qty", qty);
            itemCmd.Parameters.AddWithValue("$p", price);
            itemCmd.Parameters.AddWithValue("$v", vatRate);
            return (long)itemCmd.ExecuteScalar()!;
        }

        private static long InsertMaterial(AppDb db, string code, string name, double openingStock)
        {
            using (var cmd = db.Conn.CreateCommand())
            {
                cmd.CommandText = "INSERT OR IGNORE INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) " +
                    "VALUES ($c, $n, 'tấm', 0, $s, 0, 0, 250000, '2026-12-15T00:00:00Z');";
                cmd.Parameters.AddWithValue("$c", code);
                cmd.Parameters.AddWithValue("$n", name);
                cmd.Parameters.AddWithValue("$s", openingStock);
                cmd.ExecuteNonQuery();
            }

            using var q = db.Conn.CreateCommand();
            q.CommandText = "SELECT Id FROM Materials WHERE Code = $c;";
            q.Parameters.AddWithValue("$c", code);
            return (long)q.ExecuteScalar()!;
        }

        private static void InsertBomLine(AppDb db, long quoteId, long itemId, long materialId,
            double netQty, double wastePercent)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice)
                VALUES ($q, $i, $m, $n, $w, 'tấm', 0);
                """;
            cmd.Parameters.AddWithValue("$q", quoteId);
            cmd.Parameters.AddWithValue("$i", itemId);
            cmd.Parameters.AddWithValue("$m", materialId);
            cmd.Parameters.AddWithValue("$n", netQty);
            cmd.Parameters.AddWithValue("$w", wastePercent);
            cmd.ExecuteNonQuery();
        }
    }

    /// <summary>Seed R13e: báo giá BG-R13E (Nháp) — nhóm "Tủ bếp" hiện PDF, dòng gắn
    /// vật tư GO-001 (để PDF phải ẩn chip mã VT); nhóm "Giường ngủ" tắt ShowInPdf
    /// (để PDF phải ẩn cả nhóm nhưng tổng vẫn tính đủ 131.200.000 đ).</summary>
    private static class R13eSeed
    {
        public static long InsertQuote(AppDb db)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var now = DateTime.UtcNow.ToString("o");
            using (var cmd = db.Conn.CreateCommand())
            {
                cmd.CommandText = "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
                    $"VALUES ('Nguyễn Văn Mẫu', 'Căn hộ mẫu', 0, '{now}', '{now}'); SELECT last_insert_rowid();";
                var dealId = (long)cmd.ExecuteScalar()!;
                cmd.CommandText = """
                    INSERT INTO Quotes (Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                        QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount,
                        TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId)
                    VALUES ('BG-R13E', $d, 'Nguyễn Văn Mẫu', '', '', 'Căn hộ mẫu',
                        $q, 30, 10, 50, NULL, NULL, '', '', '', 0, $u, $now, $now, NULL);
                    SELECT last_insert_rowid();
                    """;
                cmd.Parameters.AddWithValue("$d", dealId);
                cmd.Parameters.AddWithValue("$q", today.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("$u", AppState.Tasks!.CurrentUser.Id);
                cmd.Parameters.AddWithValue("$now", now);
                var quoteId = (long)cmd.ExecuteScalar()!;
                // Vật tư GO-001 đã có từ seed R13a — chèn chịu trùng để check chạy độc lập.
                cmd.CommandText = "INSERT OR IGNORE INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) " +
                    "VALUES ('GO-001', 'Gỗ sồi', 'tấm', 0, 10, 0, 0, 250000, '2026-12-15T00:00:00Z');";
                cmd.ExecuteNonQuery();
                cmd.CommandText = "SELECT Id FROM Materials WHERE Code = 'GO-001';";
                var materialId = (long)cmd.ExecuteScalar()!;
                InsertGroup(db, quoteId, "Tủ bếp", 0, "Tủ bếp gỗ sồi", 1, 80_000_000, 10, showInPdf: 1, materialId);
                InsertGroup(db, quoteId, "Giường ngủ", 1, "Giường gỗ tần bì", 1, 40_000_000, 8, showInPdf: 0, materialId: null);
                return quoteId;
            }
        }

        private static void InsertGroup(AppDb db, long quoteId, string name, int order,
            string desc, double qty, long price, double vatRate, int showInPdf, long? materialId)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order], ShowInPdf) " +
                "VALUES ($q, $n, 3, $o, $s); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$q", quoteId);
            cmd.Parameters.AddWithValue("$n", name);
            cmd.Parameters.AddWithValue("$o", order);
            cmd.Parameters.AddWithValue("$s", showInPdf);
            var groupId = (long)cmd.ExecuteScalar()!;
            cmd.CommandText = """
                INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], VatRate, MaterialId)
                VALUES ($q, $g, $d, $qty, 'cái', $p, 0, 0, $v, $m);
                """;
            cmd.Parameters.AddWithValue("$g", groupId);
            cmd.Parameters.AddWithValue("$d", desc);
            cmd.Parameters.AddWithValue("$qty", qty);
            cmd.Parameters.AddWithValue("$p", price);
            cmd.Parameters.AddWithValue("$v", vatRate);
            cmd.Parameters.AddWithValue("$m", materialId is null ? DBNull.Value : materialId.Value);
            cmd.ExecuteNonQuery();
        }
    }

    /// <summary>Seed R13f (STD-N12): báo giá BG-R13F (Nháp) — 2 dòng như seed R13a
    /// (80tr@10% + 40tr@8% = 131.200.000 đ) nhưng mã riêng để check chạy độc lập
    /// sau R13a (Quotes.Code UNIQUE); không chèn vật tư (check không cần gợi ý kho).</summary>
    private static class R13fSeed
    {
        public static long InsertQuote(AppDb db)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var now = DateTime.UtcNow.ToString("o");
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
                $"VALUES ('Nguyễn Văn Mẫu', 'Căn hộ mẫu', 0, '{now}', '{now}'); SELECT last_insert_rowid();";
            var dealId = (long)cmd.ExecuteScalar()!;
            using var quoteCmd = db.Conn.CreateCommand();
            quoteCmd.CommandText = """
                INSERT INTO Quotes (Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                    QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount,
                    TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId)
                VALUES ('BG-R13F', $d, 'Nguyễn Văn Mẫu', '', '', 'Căn hộ mẫu',
                    $q, 30, 10, 50, NULL, NULL, '', '', '', 0, $u, $now, $now, NULL);
                SELECT last_insert_rowid();
                """;
            quoteCmd.Parameters.AddWithValue("$d", dealId);
            quoteCmd.Parameters.AddWithValue("$q", today.ToString("yyyy-MM-dd"));
            quoteCmd.Parameters.AddWithValue("$u", AppState.Tasks!.CurrentUser.Id);
            quoteCmd.Parameters.AddWithValue("$now", now);
            var quoteId = (long)quoteCmd.ExecuteScalar()!;
            InsertGroup(db, quoteId, "Tủ bếp", 0, "Tủ bếp gỗ sồi", 1, 80_000_000, 10);
            InsertGroup(db, quoteId, "Giường ngủ", 1, "Giường gỗ tần bì", 1, 40_000_000, 8);
            return quoteId;
        }

        private static void InsertGroup(AppDb db, long quoteId, string name, int order,
            string desc, double qty, long price, double vatRate)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order], ShowInPdf) " +
                "VALUES ($q, $n, 3, $o, 1); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$q", quoteId);
            cmd.Parameters.AddWithValue("$n", name);
            cmd.Parameters.AddWithValue("$o", order);
            var groupId = (long)cmd.ExecuteScalar()!;
            using var itemCmd = db.Conn.CreateCommand();
            itemCmd.CommandText = """
                INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], VatRate, MaterialId)
                VALUES ($q, $g, $d, $qty, 'cái', $p, 0, 0, $v, NULL);
                """;
            itemCmd.Parameters.AddWithValue("$q", quoteId);
            itemCmd.Parameters.AddWithValue("$g", groupId);
            itemCmd.Parameters.AddWithValue("$d", desc);
            itemCmd.Parameters.AddWithValue("$qty", qty);
            itemCmd.Parameters.AddWithValue("$p", price);
            itemCmd.Parameters.AddWithValue("$v", vatRate);
            itemCmd.ExecuteNonQuery();
        }
    }

    /// <summary>Seed dữ liệu R13 trên DB smoke (chạy trên luồng UI — AppDb 1 connection).
    /// Việc 138 (#2) + việc 143 nhóm B (gốc #5): mỗi check dùng 1 mã báo giá riêng
    /// (BG-R13A/B/C/D — Quotes.Code UNIQUE; mã mặc định BG-000001 đã bị seed mẫu
    /// R5a chiếm trước nên không còn dùng); vật tư GO-001..006 chèn chịu trùng để
    /// check chạy độc lập dù R13a đã seed rồi (mẫu INSERT OR IGNORE của R13eSeed).</summary>
    private static class R13Seed
    {
        public static long InsertQuote(AppDb db, string code)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var now = DateTime.UtcNow.ToString("o");
            using (var cmd = db.Conn.CreateCommand())
            {
                cmd.CommandText = "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
                    $"VALUES ('Nguyễn Văn Mẫu', 'Căn hộ mẫu', 0, '{now}', '{now}'); SELECT last_insert_rowid();";
                var dealId = (long)cmd.ExecuteScalar()!;
                cmd.CommandText = """
                    INSERT INTO Quotes (Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName,
                        QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount,
                        TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId)
                    VALUES ($c, $d, 'Nguyễn Văn Mẫu', '', '', 'Căn hộ mẫu',
                        $q, 30, 10, 50, NULL, NULL, '', '', '', 0, $u, $now, $now, NULL);
                    SELECT last_insert_rowid();
                    """;
                cmd.Parameters.AddWithValue("$c", code);
                cmd.Parameters.AddWithValue("$d", dealId);
                cmd.Parameters.AddWithValue("$q", today.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("$u", AppState.Tasks!.CurrentUser.Id);
                cmd.Parameters.AddWithValue("$now", now);
                var quoteId = (long)cmd.ExecuteScalar()!;
                InsertGroup(db, quoteId, "Tủ bếp", 0, "Tủ bếp gỗ sồi", 1, 80_000_000, 10);
                InsertGroup(db, quoteId, "Giường ngủ", 1, "Giường gỗ tần bì", 1, 40_000_000, 8);
                foreach (var (matCode, name) in new[]
                {
                    ("GO-001", "Gỗ sồi"), ("GO-002", "Gỗ tần bì"), ("GO-003", "Gỗ óc chó"),
                    ("GO-004", "Gỗ thông"), ("GO-005", "Gỗ cao su"), ("GO-006", "Gỗ me tây"),
                })
                    InsertMaterial(db, matCode, name);
                return quoteId;
            }
        }

        private static void InsertGroup(AppDb db, long quoteId, string name, int order,
            string desc, double qty, long price, double vatRate)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order], ShowInPdf) " +
                "VALUES ($q, $n, 3, $o, 1); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$q", quoteId);
            cmd.Parameters.AddWithValue("$n", name);
            cmd.Parameters.AddWithValue("$o", order);
            var groupId = (long)cmd.ExecuteScalar()!;
            cmd.CommandText = """
                INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], VatRate, MaterialId)
                VALUES ($q, $g, $d, $qty, 'cái', $p, 0, 0, $v, NULL);
                """;
            cmd.Parameters.AddWithValue("$g", groupId);
            cmd.Parameters.AddWithValue("$d", desc);
            cmd.Parameters.AddWithValue("$qty", qty);
            cmd.Parameters.AddWithValue("$p", price);
            cmd.Parameters.AddWithValue("$v", vatRate);
            cmd.ExecuteNonQuery();
        }

        private static void InsertMaterial(AppDb db, string code, string name)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "INSERT OR IGNORE INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) " +
                "VALUES ($c, $n, 'tấm', 0, 10, 0, 0, 250000, '2026-12-15T00:00:00Z');";
            cmd.Parameters.AddWithValue("$c", code);
            cmd.Parameters.AddWithValue("$n", name);
            cmd.ExecuteNonQuery();
        }
    }
}
