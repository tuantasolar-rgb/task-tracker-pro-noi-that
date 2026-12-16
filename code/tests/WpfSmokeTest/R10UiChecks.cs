// R10 — WpfSmokeTest: S8 Kho (cột Đang giữ chỗ + Tồn khả dụng + Giá trị tồn +
// khối Cần mua/PO gợi ý + [Tạo phiếu nhập] mở S10 đã điền sẵn + ô chi tiết 3 tab +
// ẩn cột tiền với vai trò không được xem).
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// Dùng chung helper lái UI của UiChecks (internal static) + WpfDriver.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R10UiChecks
{
    public static void RunR10Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R10a S8 mo duoc: cot Dang giu cho + Ton kha dung + Gia tri ton; kha dung = ton - giu cho, am hien do", () =>
        {
            UiChecks.Ui(window, () =>
            {
                TestDbSeed.InsertMaterial(db, "GO-R10A", "Gỗ sồi R10a", 10);
                TestDbSeed.InsertMaterial(db, "GO-R10B", "Gỗ sồi R10b", 5);
                var svc = new StockService(db);
                var reservations = new ReservationService(db);
                var a = TestDbSeed.MaterialId(db, "GO-R10A");
                var b = TestDbSeed.MaterialId(db, "GO-R10B");
                reservations.Create(AppState.Tasks!.CurrentUser, a, 4, ReservationSource.BaoGia, 1);
                reservations.Create(AppState.Tasks!.CurrentUser, b, 8, ReservationSource.HopDong, 2);
                UiChecks.Assert(svc.AvailableStock(a) == 6, "R10a: khả dụng GO-R10A phải = 6");
                UiChecks.Assert(svc.AvailableStock(b) == -3, "R10a: khả dụng GO-R10B phải = -3");
            });
            UiChecks.Ui(window, () => window.Show(Navigation.Inventory));
            var view = UiChecks.Ui(window, () =>
                (InventoryView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var label in new[] { "Kho", "Đang giữ chỗ", "Tồn khả dụng", "Giá trị tồn", "GO-R10A", "GO-R10B", "6", "-3", "Cần mua", "Đề xuất mua hàng (PO)" })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R10a: S8 thiếu '{label}'");
            // Ô khả dụng -3 phải dùng RedText (đỏ khi ≤ 0).
            var negative = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).First(t => t.Text == "-3"));
            // Đọc Foreground phải ở trên luồng UI (CI 43d12fab: R10a FAIL luồng).
            var negativeIsRed = UiChecks.Ui(window, () =>
            {
                var red = TaskCard.Brush("RedText", "#DC2626");
                return negative.Foreground is SolidColorBrush nb && red is SolidColorBrush rb && nb.Color == rb.Color;
            });
            UiChecks.Assert(negativeIsRed,
                "R10a: ô tồn khả dụng -3 phải hiện màu RedText");
            return true;
        });

        runner.Check("R10b Khoi PO: hop dong Da ky thieu hang -> goi y 'Con thieu' + nut Tao phieu nhap mo S10 da dien san", () =>
        {
            UiChecks.Ui(window, () =>
            {
                TestDbSeed.InsertMaterial(db, "GO-R10C", "Gỗ sồi R10c", 2);
                TestDbSeed.InsertSignedDemand(db, "GO-R10C", 10, AppState.Tasks!.CurrentUser.Id);
            });
            UiChecks.Ui(window, () => window.Show(Navigation.Inventory));
            var view = UiChecks.Ui(window, () =>
                (InventoryView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("GO-R10C", StringComparison.Ordinal)), "R10b: khối PO thiếu mã GO-R10C");
            UiChecks.Assert(texts.Any(t => t.Contains("Còn thiếu: 8", StringComparison.Ordinal)), "R10b: khối PO phải ghi 'Còn thiếu: 8' (nhu cầu 10 − khả dụng 2)");
            var create = WpfDriver.FindButton(view, "Tạo phiếu nhập")
                ?? throw new InvalidOperationException("R10b: khối PO thiếu nút 'Tạo phiếu nhập'");
            WpfDriver.ClickBeginInvoke(create);
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")?.Content is SlipFormView,
                "form S10 mở từ khối PO");
            var form = UiChecks.Ui(window, () =>
                (SlipFormView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var boxTexts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(form).Select(t => t.Text).ToList());
            UiChecks.Assert(boxTexts.Contains("8"), "R10b: S10 mở từ PO phải điền sẵn số lượng 8 (số còn thiếu)");
            return true;
        });

        runner.Check("R10c O chi tiet vat tu: 3 tab Thong tin / Phieu nhap-xuat / Giu cho + AvgCost + nut Xoa", () =>
        {
            UiChecks.Ui(window, () => window.Show(Navigation.Inventory));
            var view = UiChecks.Ui(window, () =>
                (InventoryView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            // Bấm dòng vật tư GO-R10A để mở ô chi tiết.
            UiChecks.Ui(window, () =>
            {
                var row = UiChecks.Descendants<Grid>(view).First(g =>
                    UiChecks.Descendants<TextBlock>(g).Any(t => t.Text == "GO-R10A"));
                row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
            });
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.Contains("Chi tiết vật tư — GO-R10A", StringComparison.Ordinal)),
                "ô chi tiết GO-R10A mở");
            var tabHeaders = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TabItem>(view).Select(t => t.Header?.ToString() ?? "").ToList());
            foreach (var header in new[] { "Thông tin", "Phiếu nhập/xuất", "Giữ chỗ" })
                UiChecks.Assert(tabHeaders.Contains(header), $"R10c: ô chi tiết thiếu tab '{header}'");
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var label in new[] { "Giá vốn bình quân", "Đang giữ chỗ: 4", "Tồn khả dụng: 6", "Cảnh báo tồn" })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R10c: tab Thông tin thiếu '{label}'");
            UiChecks.Assert(WpfDriver.FindButton(view, "Xóa vật tư") is not null, "R10c: ô chi tiết thiếu nút 'Xóa vật tư'");
            return true;
        });

        runner.Check("R10d Tho mo S8: cot Gia tri ton an (khong thay so tien)", () =>
        {
            try
            {
                UiChecks.SwitchUser(window, "Anh Thợ", "Việc hôm nay");
                UiChecks.Ui(window, () => window.Show(Navigation.Inventory));
                var view = UiChecks.Ui(window, () =>
                    (InventoryView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
                var texts = UiChecks.Ui(window, () =>
                    UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
                UiChecks.Assert(!texts.Any(t => t.Contains("Giá trị tồn", StringComparison.Ordinal)),
                    "R10d: Thợ vẫn thấy cột 'Giá trị tồn' ở S8");
                UiChecks.Assert(texts.Any(t => t.Contains("GO-R10A", StringComparison.Ordinal)),
                    "R10d: Thợ phải vẫn thấy bảng vật tư ở S8");
            }
            finally
            {
                // Khôi phục Quản lý dù assert FAIL — không để user kẹt ở Thợ làm độc
                // các check sau (CI d99690c2: R11c cascade vì SetBaseline cần Quản lý).
                UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            }
            return true;
        });
    }

    private static class TestDbSeed
    {
        public static void InsertMaterial(AppDb db, string code, string name, double openingStock)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) " +
                $"VALUES ('{code}', '{name}', 'tấm', 0, {openingStock.ToString(System.Globalization.CultureInfo.InvariantCulture)}, 0, 0, 0, '2026-12-15T00:00:00Z');";
            cmd.ExecuteNonQuery();
        }

        public static long MaterialId(AppDb db, string code)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = $"SELECT Id FROM Materials WHERE Code = '{code}';";
            return (long)cmd.ExecuteScalar()!;
        }

        /// <summary>Seed 1 báo giá + 1 dòng BOM (lượng tinh = netQty) + 1 hợp đồng Đã ký
        /// cho vật tư — để khối PO ở S8 có nhu cầu.</summary>
        public static void InsertSignedDemand(AppDb db, string materialCode, double netQty, long managerId)
        {
            var now = DateTime.UtcNow.ToString("o");
            var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
            long Scalar(string sql)
            {
                using var cmd = db.Conn.CreateCommand();
                cmd.CommandText = sql;
                return Convert.ToInt64(cmd.ExecuteScalar()!);
            }

            void Exec(string sql)
            {
                using var cmd = db.Conn.CreateCommand();
                cmd.CommandText = sql;
                cmd.ExecuteNonQuery();
            }

            Exec($"INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) VALUES ('KH R10', 'DA R10', 0, '{now}', '{now}');");
            var dealId = Scalar("SELECT MAX(Id) FROM Deals;");
            Exec("INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc) " +
                $"VALUES ('BG-R10-{materialCode}', {dealId}, 'KH R10', 'DA R10', '{today}', 2, {managerId}, '{now}', '{now}');");
            var quoteId = Scalar($"SELECT Id FROM Quotes WHERE Code = 'BG-R10-{materialCode}';");
            Exec($"INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order]) VALUES ({quoteId}, 'Nhóm 1', 3, 0);");
            var groupId = Scalar($"SELECT MAX(Id) FROM QuoteGroups WHERE QuoteId = {quoteId};");
            var materialId = MaterialId(db, materialCode);
            Exec("INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], MaterialId) " +
                $"VALUES ({quoteId}, {groupId}, 'Hạng mục R10', 1, 'tấm', 100000, 0, 0, {materialId});");
            var itemId = Scalar($"SELECT MAX(Id) FROM QuoteItems WHERE QuoteId = {quoteId};");
            Exec("INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice) " +
                $"VALUES ({quoteId}, {itemId}, {materialId}, {netQty.ToString(System.Globalization.CultureInfo.InvariantCulture)}, 0, 'tấm', 100000);");
            Exec("INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
                $"VALUES ('HD-R10-{materialCode}', {quoteId}, 'KH R10', 'DA R10', 1000000, 1, {managerId}, '{now}');");
        }
    }
}
