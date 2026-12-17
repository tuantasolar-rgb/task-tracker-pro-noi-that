// R16 — WpfSmokeTest: S14 Hợp đồng (bảng + chi tiết lịch N đợt + đính kèm +
// phụ lục + giữ chỗ + nút [Soạn hợp đồng]; tổng ≠ 100% → nút "Đã ký" mờ).
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// View được dựng trực tiếp (chưa nối vào MainWindow.Show — nối thuộc về
// điều phối viên, xem bàn giao R16) rồi đặt vào ContentHost để đo/đọc UI thật.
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
            // DB smoke dùng chung: HĐ đầu danh sách là HD-000001 của R14 (đã ký,
            // 120tr) — chọn rõ HD-000002 (index 1, như R16b/R16d) vì các assert
            // dưới đây đều là nội dung của HĐ đó (132tr, lịch 40/40/20, giữ chỗ 1 mã).
            UiChecks.Ui(window, () =>
            {
                var list = UiChecks.Descendants<ListBox>(view).First();
                list.SelectedIndex = 1; // HD-000002
            });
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
            UiChecks.Assert(sign is not null && !sign.IsEnabled, "R16a: chưa có đính kèm mà nút [Đã ký] vẫn bấm được");
            UiChecks.Assert(texts.Any(t => t.Contains("Chưa có ảnh/scan đính kèm", StringComparison.Ordinal)),
                "R16a: thiếu ghi chú 'chưa có ảnh/scan đính kèm'");
            return true;
        });

        runner.Check("R16b Lich tong 90% -> nut [Da ky] mo + bao loi 100%", () =>
        {
            var view = CurrentView(window);
            UiChecks.Ui(window, () =>
            {
                var list = UiChecks.Descendants<ListBox>(view).First();
                list.SelectedIndex = 2; // HD-000003 (lịch sai tổng 90%)
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("HD-000003", StringComparison.Ordinal)), "R16b: chưa chọn được HD-000003");
            UiChecks.Assert(texts.Any(t => t.Contains("Tổng: 90%", StringComparison.Ordinal)), "R16b: thiếu dòng 'Tổng: 90%'");
            var sign = WpfDriver.FindButton(view, "Đã ký");
            UiChecks.Assert(sign is not null && !sign.IsEnabled, "R16b: lịch tổng 90% mà nút [Đã ký] vẫn bấm được");
            UiChecks.Assert(texts.Any(t => t.Contains("100%", StringComparison.Ordinal)), "R16b: thiếu báo lỗi tổng phải bằng 100%");
            return true;
        });

        runner.Check("R16c Hop [Soan hop dong] render A4 tu du lieu that + 3 nut Sua mau/Xuat PDF/Dong", () =>
        {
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
            foreach (var button in new[] { "Sửa mẫu", "Xuất PDF", "Đóng" })
                UiChecks.Assert(WpfDriver.FindButton(draft, button) is not null, $"R16c: hộp soạn HĐ thiếu nút '{button}'");
            return true;
        });

        runner.Check("R16d Phu luc Nhap -> [Gui duyet] -> Cho duyet -> [Duyet] -> Da duyet + nut Soan tin Zalo", () =>
        {
            var view = CurrentView(window);
            UiChecks.Ui(window, () =>
            {
                var list = UiChecks.Descendants<ListBox>(view).First();
                list.SelectedIndex = 1; // HD-000002
            });
            // Phụ lục Nháp: chỉ có [Gửi duyệt], chưa có [Duyệt]/[Từ chối] (R18 siết luồng §2.15).
            UiChecks.Assert(WpfDriver.FindButton(view, "Duyệt") is null, "R16d: phụ lục Nháp không được có nút [Duyệt]");
            UiChecks.Assert(WpfDriver.FindButton(view, "Từ chối") is null, "R16d: phụ lục Nháp không được có nút [Từ chối]");
            var submit = UiChecks.Ui(window, () => WpfDriver.FindButton(view, "Gửi duyệt"));
            UiChecks.Assert(submit is not null, "R16d: phụ lục Nháp thiếu nút [Gửi duyệt]");
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(submit!));
            UiChecks.Ui(window, () => view.UpdateLayout());
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Chờ duyệt", StringComparison.Ordinal)), "R16d: gửi duyệt xong vẫn chưa hiện 'Chờ duyệt'");
            var approve = UiChecks.Ui(window, () => WpfDriver.FindButton(view, "Duyệt"));
            UiChecks.Assert(approve is not null, "R16d: phụ lục Chờ duyệt thiếu nút [Duyệt]");
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(approve!));
            UiChecks.Ui(window, () => view.UpdateLayout());
            var texts2 = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts2.Any(t => t.Contains("Đã duyệt", StringComparison.Ordinal)), "R16d: duyệt xong vẫn chưa hiện 'Đã duyệt'");
            UiChecks.Assert(WpfDriver.FindButton(view, "Soạn tin Zalo") is not null, "R16d: phụ lục Đã duyệt thiếu nút [Soạn tin Zalo]");
            return true;
        });

        runner.Check("R16e S14 nut [Xem giu cho] goi callback mo S8 voi ma vat tu dang giu (1 ma)", () =>
        {
            // SPEC-N3: HĐ giữ đúng 1 mã → nút gọi callback với mã đó (MainWindow nối
            // callback này vào ShowInventoryForMaterial ở vòng nối dây; chưa nối thì
            // nút vẫn mở hộp liệt kê như cũ). HD-000002 giữ 1 mã VAN-R16.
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
            UiChecks.Ui(window, () =>
            {
                var list = UiChecks.Descendants<ListBox>(view).First();
                list.SelectedIndex = 1; // HD-000002
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var button = UiChecks.Ui(window, () => WpfDriver.FindButton(view, "Xem giữ chỗ"));
            UiChecks.Assert(button is not null, "R16e: S14 thiếu nút 'Xem giữ chỗ'");
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(button!));
            UiChecks.Ui(window, () => view.UpdateLayout());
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

    private static ContractsView CurrentView(MainWindow window) =>
        UiChecks.Ui(window, () =>
            (ContractsView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content);

    private static class R16Seed
    {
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
