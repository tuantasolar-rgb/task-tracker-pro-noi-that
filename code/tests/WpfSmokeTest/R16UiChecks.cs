// R16 — WpfSmokeTest: S14 Hợp đồng (bảng + chi tiết lịch N đợt + đính kèm +
// phụ lục + giữ chỗ + nút [Soạn hợp đồng]; tổng ≠ 100% → nút "Đã ký" mờ).
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// View được dựng trực tiếp (chưa nối vào MainWindow.Show — nối thuộc về
// điều phối viên, xem bàn giao R16) rồi đặt vào ContentHost để đo/đọc UI thật.
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R16UiChecks
{
    public static void RunR16Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R16a S14 mo duoc: bang HD + chi tiet lich 40/40/20 + giu cho 1 ma + phu luc + nut Soan/Ky/Huy", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R16Seed.InsertContracts(db));
            var view = UiChecks.Ui(window, () =>
            {
                var v = new ContractsView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            // Chọn HD-000002 theo mã (không đoán index — List() ORDER BY Id nên
            // HĐ HD-R10-GO-R10C của R10 đứng đầu, HD-000001 của R14 tiếp theo;
            // index 1 của bản cũ trỏ nhầm HD-000001 đã ký 120tr, trong khi các
            // assert dưới đây đều là nội dung của HD-000002: 132tr, lịch 40/40/20,
            // giữ chỗ 1 mã). Chọn qua SelectedIndex chỉ phát RefreshDetail 1 lần
            // nên không chạm lỗi _signDatePicker (R16f); không dùng ShowContract.
            SelectContract(window, view, "HD-000002");
            UiChecks.Ui(window, () => view.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var label in new[]
            {
                "Hợp đồng", "HD-000002", "132.000.000 đ",
                "Một trăm ba mươi hai triệu đồng chẵn",
                "Lịch thanh toán", "Tạm ứng", "Nghiệm thu",
                "Vật tư đang giữ chỗ cho hợp đồng này: 1 mã",
                "Phụ lục phát sinh", "PL-000001",
                "Đính kèm ảnh/scan: 0 file",
            })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R16a: S14 thiếu '{label}'");
            foreach (var button in new[]
            {
                "Soạn hợp đồng", "Đã ký", "Hủy", "Xem giữ chỗ",
                "+ Thêm phụ lục", "Đã thu tiền", "+ Thêm đợt",
            })
                UiChecks.Assert(WpfDriver.FindButton(view, button) is not null, $"R16a: S14 thiếu nút '{button}'");
            // Chưa có ảnh/scan đính kèm → nút [Đã ký] mờ + ghi rõ lý do.
            var sign = WpfDriver.FindButton(view, "Đã ký");
            // Việc 143 (gốc #2, việc 142 §2.2): IsEnabled là dependency
            // property — đọc ngoài Ui() ném trên luồng driver.
            var signEnabled = UiChecks.Ui(window, () => sign!.IsEnabled);
            UiChecks.Assert(sign is not null && !signEnabled, "R16a: chưa có đính kèm mà nút [Đã ký] vẫn bấm được");
            UiChecks.Assert(texts.Any(t => t.Contains("Chưa có ảnh/scan đính kèm", StringComparison.Ordinal)),
                "R16a: thiếu ghi chú 'chưa có ảnh/scan đính kèm'");
            return true;
        });

        runner.Check("R16b Lich tong 90% -> nut [Da ky] mo + bao loi 100%", () =>
        {
            // Việc 138 (#2+#3): tự đảm bảo seed R16a (EnsureContracts) rồi tự
            // dựng ContractsView mới thay vì ép kiểu ContentHost.Content do
            // R16a để lại; chọn HD-000003 theo mã (không đoán SelectedIndex —
            // danh sách còn HĐ HD-R10-GO-R10C của R10 đứng đầu + HD-000001 của
            // R14, nên index 2 của bản cũ trỏ nhầm HD-000002). Chọn qua
            // SelectedIndex chỉ phát RefreshDetail 1 lần nên không chạm lỗi
            // _signDatePicker (R16f); không dùng ShowContract (nó Refresh 2 lần).
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R16Seed.EnsureContracts(db));
            var view = UiChecks.Ui(window, () =>
            {
                var v = new ContractsView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            SelectContract(window, view, "HD-000003");
            UiChecks.Ui(window, () => view.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("HD-000003", StringComparison.Ordinal)), "R16b: chưa chọn được HD-000003");
            UiChecks.Assert(texts.Any(t => t.Contains("Tổng: 90%", StringComparison.Ordinal)), "R16b: thiếu dòng 'Tổng: 90%'");
            var sign = WpfDriver.FindButton(view, "Đã ký");
            // Việc 143 (gốc #2, việc 142 §2.2): như R16a — IsEnabled đọc trong Ui().
            var signEnabled = UiChecks.Ui(window, () => sign!.IsEnabled);
            UiChecks.Assert(sign is not null && !signEnabled, "R16b: lịch tổng 90% mà nút [Đã ký] vẫn bấm được");
            UiChecks.Assert(texts.Any(t => t.Contains("100%", StringComparison.Ordinal)), "R16b: thiếu báo lỗi tổng phải bằng 100%");
            return true;
        });

        runner.Check("R16c Hop [Soan hop dong] render A4 tu du lieu that + 3 nut Sua mau/Xuat PDF/Dong", () =>
        {
            // Việc 138 (#3): tự đảm bảo seed R16a (HĐ HD-000002 do
            // InsertContracts tạo) thay vì trông chờ R16a đã chạy — R16a fail
            // ở SwitchUser thì First(c => c.Code == "HD-000002") ném
            // "Sequence contains no matching element".
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R16Seed.EnsureContracts(db));
            var contractId = UiChecks.Ui(window, () =>
                new ContractService(db).List().First(c => c.Code == "HD-000002").Id);
            var draft = UiChecks.Ui(window, () =>
                new ContractDraftWindow(db, () => AppState.Tasks!.CurrentUser, contractId));
            var text = UiChecks.Ui(window, () => draft.RenderedText);
            foreach (var label in new[]
            {
                "HD-000002", "BG-R16A", "Nguyễn Văn Mẫu", "Căn hộ R16",
                "132.000.000 đ", "Một trăm ba mươi hai triệu đồng chẵn",
                "Tạm ứng", "Nghiệm thu", "Tủ bếp gỗ công nghiệp",
            })
                UiChecks.Assert(text.Contains(label, StringComparison.Ordinal), $"R16c: bản A4 thiếu '{label}'");
            UiChecks.Assert(!text.Contains("{Tên khách hàng}", StringComparison.Ordinal), "R16c: bản A4 còn '{Tên khách hàng}'");
            UiChecks.Assert(!text.Contains("{Tổng bằng chữ}", StringComparison.Ordinal), "R16c: bản A4 còn '{Tổng bằng chữ}'");
            // Việc 143 (gốc #7, việc 142 §2.7): FindButton đi cây visual
            // (VisualTreeHelper, WpfDriver.cs:38-47); cửa sổ chỉ new ra mà
            // chưa Show() thì chưa có cây visual → trả null ở nút đầu tiên.
            // Mở thật rồi mới tìm nút, như các hộp khác; đóng lại cuối check.
            UiChecks.Ui(window, () => draft.Show());
            foreach (var button in new[] { "Sửa mẫu", "Xuất PDF", "Đóng" })
                UiChecks.Assert(WpfDriver.FindButton(draft, button) is not null, $"R16c: hộp soạn HĐ thiếu nút '{button}'");
            UiChecks.Ui(window, () => draft.Close());
            return true;
        });

        runner.Check("R16h S14 Xuat PDF that tu ban A4 (RenderedText = _box.Text): file ghi duoc + header %PDF- + >100KB", () =>
        {
            // Việc 157 (R13e): đường duy nhất không khóa được ở tầng Core — _box là
            // TextBox WPF, đọc lại Text vẫn ra "\r\n" dù mẫu seed LF thuần; phải gọi
            // PrintService.ExportPdf thật trên Windows. Với code cũ, ExportPdf ném
            // ArgumentException ('\r') → check FAIL.
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R16Seed.EnsureContracts(db));
            var contractId = UiChecks.Ui(window, () =>
                new ContractService(db).List().First(c => c.Code == "HD-000002").Id);
            var draft = UiChecks.Ui(window, () =>
                new ContractDraftWindow(db, () => AppState.Tasks!.CurrentUser, contractId));
            var text = UiChecks.Ui(window, () => draft.RenderedText);
            UiChecks.Assert(text.Contains("HD-000002", StringComparison.Ordinal), "R16h: bản A4 thiếu 'HD-000002'");
            // File PDF thật qua PrintService.ExportPdf, mẫu R13e.
            var path = Path.Combine(Path.GetTempPath(), "R16h-" + Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                var ok = PrintService.ExportPdf("Hợp đồng HD-000002", text, path);
                UiChecks.Assert(ok && File.Exists(path), "R16h: ExportPdf không ghi được file");
                var bytes = File.ReadAllBytes(path);
                UiChecks.Assert(bytes.Length > 100_000,
                    $"R16h: file PDF phải >100KB do nhúng font, thực tế {bytes.Length}");
                UiChecks.Assert(Encoding.ASCII.GetString(bytes, 0, 5) == "%PDF-",
                    "R16h: file không có header %PDF-");
                var ascii = Encoding.ASCII.GetString(bytes);
                UiChecks.Assert(ascii.Contains("DejaVuSans", StringComparison.Ordinal)
                    && ascii.Contains("/ToUnicode", StringComparison.Ordinal),
                    "R16h: PDF phải nhúng font DejaVu + ToUnicode (giữ dấu)");
            }
            finally
            {
                try { File.Delete(path); } catch { /* file tạm, OS dọn sau */ }
            }

            return true;
        });

        runner.Check("R16d Phu luc Nhap -> [Gui duyet] -> Cho duyet -> [Duyet] -> Da duyet + nut Soan tin Zalo", () =>
        {
            // Việc 138 (#2+#3): như R16b — tự đảm bảo seed + tự dựng view +
            // chọn HD-000002 theo mã (index 1 của bản cũ trỏ nhầm HD-000001
            // của R14, HĐ đó không có phụ lục nên thiếu nút [Gửi duyệt]).
            // Việc 143: comment cũ "vẫn CHỜ sửa lỗi sản phẩm R16f" đã lỗi
            // thời — lỗi _signDatePicker sửa xong ở việc 139, R16f PASS trên
            // lần chạy 30; 2 cú bấm dưới đây fail vì race ClickBeginInvoke
            // (gốc #6, việc 142 §2.6) nên chờ bằng WaitFor sau mỗi cú bấm.
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R16Seed.EnsureContracts(db));
            var view = UiChecks.Ui(window, () =>
            {
                var v = new ContractsView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            SelectContract(window, view, "HD-000002");
            // Phụ lục Nháp: chỉ có [Gửi duyệt], chưa có [Duyệt]/[Từ chối] (R18 siết luồng §2.15).
            UiChecks.Assert(WpfDriver.FindButton(view, "Duyệt") is null, "R16d: phụ lục Nháp không được có nút [Duyệt]");
            UiChecks.Assert(WpfDriver.FindButton(view, "Từ chối") is null, "R16d: phụ lục Nháp không được có nút [Từ chối]");
            var submit = UiChecks.Ui(window, () => WpfDriver.FindButton(view, "Gửi duyệt"));
            UiChecks.Assert(submit is not null, "R16d: phụ lục Nháp thiếu nút [Gửi duyệt]");
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(submit!));
            // Việc 143 (gốc #6): click post ở mức Normal, đọc ngay ở mức Send
            // sẽ thấy trạng thái cũ — chờ "Chờ duyệt" hiện rồi mới đọc.
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.Contains("Chờ duyệt", StringComparison.Ordinal)),
                "phụ lục chuyển 'Chờ duyệt' sau khi bấm [Gửi duyệt]");
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Chờ duyệt", StringComparison.Ordinal)), "R16d: gửi duyệt xong vẫn chưa hiện 'Chờ duyệt'");
            var approve = UiChecks.Ui(window, () => WpfDriver.FindButton(view, "Duyệt"));
            UiChecks.Assert(approve is not null, "R16d: phụ lục Chờ duyệt thiếu nút [Duyệt]");
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(approve!));
            // Việc 143 (gốc #6): cùng mẫu — chờ "Đã duyệt" hiện rồi mới đọc.
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.Contains("Đã duyệt", StringComparison.Ordinal)),
                "phụ lục chuyển 'Đã duyệt' sau khi bấm [Duyệt]");
            var texts2 = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts2.Any(t => t.Contains("Đã duyệt", StringComparison.Ordinal)), "R16d: duyệt xong vẫn chưa hiện 'Đã duyệt'");
            UiChecks.Assert(WpfDriver.FindButton(view, "Soạn tin Zalo") is not null, "R16d: phụ lục Đã duyệt thiếu nút [Soạn tin Zalo]");
            return true;
        });

        runner.Check("R16e S14 nut [Xem giu cho] goi callback mo S8 voi ma vat tu dang giu (1 ma)", () =>
        {
            // Việc 138 (#3): tự đảm bảo seed R16a (vật tư VAN-R16 do
            // InsertContracts tạo — SELECT Id ... VAN-R16 trả null rồi unbox
            // ném NullReferenceException khi R16a chưa seed) thay vì trông chờ
            // R16a; chọn HD-000002 theo mã (index 1 của bản cũ trỏ nhầm
            // HD-000001 của R14, HĐ đó không giữ VAN-R16).
            // SPEC-N3: HĐ giữ đúng 1 mã → nút gọi callback với mã đó (MainWindow nối
            // callback này vào ShowInventoryForMaterial ở vòng nối dây; chưa nối thì
            // nút vẫn mở hộp liệt kê như cũ). HD-000002 giữ 1 mã VAN-R16.
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R16Seed.EnsureContracts(db));
            long? openedFor = null;
            long materialId = 0;
            var view = UiChecks.Ui(window, () =>
            {
                using var cmd = db.Conn.CreateCommand();
                cmd.CommandText = "SELECT Id FROM Materials WHERE Code = 'VAN-R16';";
                materialId = (long)cmd.ExecuteScalar()!;
                var v = new ContractsView(db, () => AppState.Tasks!.CurrentUser, id => openedFor = id);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            SelectContract(window, view, "HD-000002");
            UiChecks.Ui(window, () => view.UpdateLayout());
            var button = UiChecks.Ui(window, () => WpfDriver.FindButton(view, "Xem giữ chỗ"));
            UiChecks.Assert(button is not null, "R16e: S14 thiếu nút 'Xem giữ chỗ'");
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(button!));
            // Việc 143 (gốc #6, việc 142 §2.6): click post ở mức Normal, đọc
            // openedFor ngay sẽ thấy null — chờ callback chạy xong.
            UiChecks.WaitFor(window, () => openedFor == materialId,
                "callback [Xem giữ chỗ] gọi với mã VAN-R16");
            UiChecks.Assert(openedFor == materialId,
                $"R16e: callback không được gọi với mã VAN-R16 (nhận {(openedFor?.ToString() ?? "null")})");
            return true;
        });

        runner.Check("R16f S14 hop giu cho 2 ma: nut [Xem o kho] tung dong goi callback dung ma + dong hop", () =>
        {
            // SPEC-N3 (việc 128, vòng nối dây): HĐ giữ nhiều mã → nút "Xem giữ chỗ"
            // mở hộp liệt kê; mỗi dòng có nút "Xem ở kho" gọi callback với mã của
            // dòng đó rồi đóng hộp. HĐ giữ đúng 1 mã đã có check R16e (gọi thẳng
            // callback, không mở hộp). Bấm nút dòng VAN-R16C2 (dòng thứ 2) để
            // chứng minh nút gắn đúng mã của dòng mình, không phải nút đầu tiên.
            long? openedFor = null;
            var (contractId, _, mat2Id) = UiChecks.Ui(window, () => R16Seed.InsertTwoMaterialContract(db));
            var view = UiChecks.Ui(window, () =>
            {
                var v = new ContractsView(db, () => AppState.Tasks!.CurrentUser, id => openedFor = id);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.ShowContract(contractId));
            UiChecks.Ui(window, () => view.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Vật tư đang giữ chỗ cho hợp đồng này: 2 mã", StringComparison.Ordinal)),
                "R16f: HĐ 2 mã mà S14 không hiện 'Vật tư đang giữ chỗ cho hợp đồng này: 2 mã'");
            var viewHold = UiChecks.Ui(window, () => WpfDriver.FindButton(view, "Xem giữ chỗ"));
            UiChecks.Assert(viewHold is not null, "R16f: S14 thiếu nút 'Xem giữ chỗ'");
            // Nút mở hộp con → bấm bằng BeginInvoke (quy tắc 2 của driver).
            WpfDriver.ClickBeginInvoke(viewHold!);
            var dialog = UiChecks.WaitForWindow<ReservationListWindow>(window, "hộp giữ chỗ nhiều mã");
            UiChecks.Ui(window, () => dialog.UpdateLayout());
            // Mỗi dòng trong hộp có 1 nút "Xem ở kho"; tìm đúng dòng của VAN-R16C2
            // qua nhãn cùng hàng (không đoán theo thứ tự dòng).
            var target = UiChecks.Ui(window, () =>
            {
                var rows = UiChecks.Descendants<StackPanel>(dialog)
                    .Where(p => p.Children.OfType<Button>().Any(b => b.Content?.ToString() == "Xem ở kho"))
                    .ToList();
                UiChecks.Assert(rows.Count == 2, $"R16f: hộp giữ chỗ phải có 2 nút 'Xem ở kho', thấy {rows.Count}");
                foreach (var row in rows)
                {
                    var label = row.Children.OfType<TextBlock>().FirstOrDefault()?.Text ?? "";
                    if (label.Contains("VAN-R16C2", StringComparison.Ordinal))
                        return row.Children.OfType<Button>().First();
                }

                return null;
            });
            UiChecks.Assert(target is not null, "R16f: hộp giữ chỗ thiếu dòng vật tư VAN-R16C2");
            // Nút đóng hộp → bấm + chờ sự kiện Closed của đúng hộp (quy tắc 3).
            WpfDriver.ClickClose(dialog, target!);
            UiChecks.Assert(openedFor == mat2Id,
                $"R16f: callback không được gọi với mã VAN-R16C2 (nhận {(openedFor?.ToString() ?? "null")})");
            return true;
        });
    }

    /// <summary>Chọn HĐ theo mã trong danh sách S14 (không đoán index — HĐ R10
    /// HD-R10-GO-R10C đứng đầu danh sách, R14 HD-000001 tiếp theo; index 1/2
    /// của bản cũ trỏ nhầm HĐ khác). Chọn qua SelectedIndex chỉ phát
    /// RefreshDetail 1 lần nên không chạm lỗi _signDatePicker (R16f); KHÔNG
    /// dùng ShowContract ở đây (nó gọi Refresh() → RefreshDetail lần 2).</summary>
    private static void SelectContract(MainWindow window, ContractsView view, string code) =>
        UiChecks.Ui(window, () =>
        {
            var list = UiChecks.Descendants<ListBox>(view).First();
            var index = list.Items.OfType<string>().ToList()
                .FindIndex(s => s.StartsWith(code + " —", StringComparison.Ordinal));
            if (index < 0)
                throw new InvalidOperationException($"R16: S14 thiếu HĐ {code} trong danh sách");
            list.SelectedIndex = index;
        });

    private static class R16Seed
    {
        /// <summary>Seed-if-missing cho R16b/c/d/e: HĐ HD-000002 + HD-000003 chỉ
        /// tồn tại khi InsertContracts của R16a đã chạy. Cả 2 có rồi → thôi;
        /// cả 2 chưa có → chạy đủ seed; chỉ 1 trong 2 có → seed dở dang (lỗi
        /// giữa chừng trong InsertContracts) → ném rõ thay vì chèn lại và vỡ
        /// UNIQUE trên BG-R16A/BG-R16B.</summary>
        public static void EnsureContracts(AppDb db)
        {
            var hasA = ContractExists(db, "HD-000002");
            var hasB = ContractExists(db, "HD-000003");
            if (hasA && hasB) return;
            if (!hasA && !hasB)
            {
                InsertContracts(db);
                return;
            }

            throw new InvalidOperationException(
                "R16: seed hợp đồng dở dang (chỉ có một trong HD-000002/HD-000003) — không chèn lại để tránh trùng mã BG-R16A/BG-R16B.");
        }

        private static bool ContractExists(AppDb db, string code)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "SELECT 1 FROM Contracts WHERE Code = $c LIMIT 1;";
            cmd.Parameters.AddWithValue("$c", code);
            return cmd.ExecuteScalar() is not null;
        }

        public static void InsertContracts(AppDb db)
        {
            var manager = AppState.Tasks!.CurrentUser;
            var quoteA = InsertQuote(db, "BG-R16A", "DA-R16A", "Căn hộ R16", withBom: true);
            var quoteSvc = new QuoteService(db);
            var contractSvc = new ContractService(db);
            quoteSvc.SaveSchedule(manager, quoteA, PaymentScheduleSettings.Default(), 132_000_000);
            quoteSvc.Approve(manager, quoteA);
            var contractA = contractSvc.CreateFromQuote(manager, quoteA);
            new ChangeOrderService(db).Create(manager, contractA.Id, "Phát sinh thêm tủ áo", 15_000_000, 10);

            // HĐ thứ 2: lịch sai tổng 90% (ghi thẳng SQL để qua mặt Validate khi sửa lịch).
            var quoteB = InsertQuote(db, "BG-R16B", "DA-R16B", "Căn hộ R16B", withBom: false);
            quoteSvc.SaveSchedule(manager, quoteB, PaymentScheduleSettings.Default(), 132_000_000);
            quoteSvc.Approve(manager, quoteB);
            var contractB = contractSvc.CreateFromQuote(manager, quoteB);
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "UPDATE PaymentInstallments SET Percent = 30 WHERE ContractId = $c AND [Order] = 0;";
            cmd.Parameters.AddWithValue("$c", contractB.Id);
            cmd.ExecuteNonQuery();
        }

        /// <summary>Báo giá chuẩn R16 (dự án + deal + 2 hạng mục 80M/40M);
        /// withBom = true gắn thêm vật tư VAN-R16 (10 tấm, hao 0%) vào hạng mục đầu.
        /// Phần chèn SQL đã chuyển sang <see cref="SharedSeed"/> (STD-G1, việc 130 W1).</summary>
        private static long InsertQuote(AppDb db, string code, string projectCode, string projectName, bool withBom)
        {
            var projectId = SharedSeed.InsertProject(db, projectCode, projectName);
            var quoteId = SharedSeed.InsertQuote(db, code, QuoteStatus.Nhap,
                AppState.Tasks!.CurrentUser.Id, "Nguyễn Văn Mẫu", projectName,
                "Nguyễn Văn Mẫu", projectName, "0900000001", "Số 1 đường Mẫu",
                projectId, DealStage.BaoGia, null, 30,
                ("Tủ bếp gỗ công nghiệp", 80_000_000L), ("Kệ tivi + tủ áo", 40_000_000L));
            if (!withBom) return quoteId;
            SharedSeed.InsertMaterial(db, "VAN-R16", "Ván MDF R16", 100);
            SharedSeed.InsertBomLineForFirstItem(db, quoteId, "VAN-R16", 10, 0, 0);
            return quoteId;
        }

        /// <summary>HĐ giữ 2 mã (cho R16f): báo giá BG-R16C có 2 dòng BOM (2 mã khác
        /// nhau) → Approve giữ 2 mã → CreateFromQuote chuyển giữ chỗ sang HĐ.
        /// Tái dùng InsertQuote (withBom: false) rồi chèn thêm 2 mã + 2 dòng BOM
        /// trước khi Approve (không gọi lại InsertQuote với withBom: true vì
        /// Materials.Code UNIQUE — mã VAN-R16 đã dùng cho BG-R16A).</summary>
        public static (long ContractId, long Mat1Id, long Mat2Id) InsertTwoMaterialContract(AppDb db)
        {
            var manager = AppState.Tasks!.CurrentUser;
            var quoteId = InsertQuote(db, "BG-R16C", "DA-R16C", "Căn hộ R16C", withBom: false);
            var quoteSvc = new QuoteService(db);
            var contractSvc = new ContractService(db);
            var mat1Id = SharedSeed.InsertMaterial(db, "VAN-R16C1", "Ván MDF R16C1", 100);
            var mat2Id = SharedSeed.InsertMaterial(db, "VAN-R16C2", "Ván MDF R16C2", 100);

            // 2 dòng hạng mục có sẵn của InsertQuote (theo thứ tự Id): dòng 1 ↔ VAN-R16C1, dòng 2 ↔ VAN-R16C2.
            List<long> itemIds;
            using (var cmd = db.Conn.CreateCommand())
            {
                cmd.CommandText = "SELECT Id FROM QuoteItems WHERE QuoteId = $q ORDER BY Id;";
                cmd.Parameters.AddWithValue("$q", quoteId);
                using var r = cmd.ExecuteReader();
                itemIds = new List<long>();
                while (r.Read()) itemIds.Add(r.GetInt64(0));
            }

            foreach (var (itemId, matId) in new[] { (itemIds[0], mat1Id), (itemIds[1], mat2Id) })
            {
                using var cmd = db.Conn.CreateCommand();
                cmd.CommandText = "INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice) " +
                    "VALUES ($q, $i, $m, 10, 0, 'tấm', 0);";
                cmd.Parameters.AddWithValue("$q", quoteId);
                cmd.Parameters.AddWithValue("$i", itemId);
                cmd.Parameters.AddWithValue("$m", matId);
                cmd.ExecuteNonQuery();
            }

            quoteSvc.SaveSchedule(manager, quoteId, PaymentScheduleSettings.Default(), 132_000_000);
            quoteSvc.Approve(manager, quoteId);
            var contract = contractSvc.CreateFromQuote(manager, quoteId);
            return (contract.Id, mat1Id, mat2Id);
        }
    }
}
