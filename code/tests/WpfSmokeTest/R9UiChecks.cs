// R9 — WpfSmokeTest: S9 Phiếu kho (cột Trạng thái + lọc trạng thái + [Hoàn thành]
// trừ tồn + AvgCost + [Hủy] tạo phiếu ngược) + S10 form (đơn giá nhập bắt buộc,
// nút chính "Lưu phiếu tạm").
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// Dùng chung helper lái UI của UiChecks (internal static) + WpfDriver.
using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R9UiChecks
{
    public static void RunR9Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        runner.Check("R9a S9 mo duoc: cot Trang thai + loc trang thai + nut Tao phieu; phieu Luu tam hien 'Luu tam'", () =>
        {
            var materialId = UiChecks.Ui(window, () =>
            {
                TestDbSeed.InsertMaterial(db, "GO-R9A", "Gỗ sồi R9a", 10);
                return TestDbSeed.MaterialId(db, "GO-R9A");
            });
            UiChecks.Ui(window, () =>
            {
                var svc = new StockService(db);
                svc.Create(AppState.Tasks!.CurrentUser, SlipType.Nhap, materialId, 5,
                    DateOnly.FromDateTime(DateTime.UtcNow), unitPrice: 100_000);
            });
            UiChecks.Ui(window, () => window.Show(Navigation.Slips));
            var view = UiChecks.Ui(window, () =>
                (SlipsView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var label in new[] { "Phiếu kho", "Mã phiếu", "Trạng thái", "Lưu tạm", "Gỗ sồi R9a", "+ Tạo phiếu" })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R9a: S9 thiếu '{label}'");
            var statusItems = UiChecks.Ui(window, () =>
                UiChecks.Descendants<ComboBox>(view).SelectMany(c => c.Items.OfType<string>()).ToList());
            foreach (var item in new[] { "Tất cả", "Lưu tạm", "Hoàn thành", "Đã hủy" })
                UiChecks.Assert(statusItems.Contains(item), $"R9a: lọc trạng thái thiếu '{item}'");
            return true;
        });

        runner.Check("R9b Bam Hoan thanh tren phieu Luu tam -> tru/cong ton + AvgCost + trang thai Hoan thanh", () =>
        {
            UiChecks.Ui(window, () => window.Show(Navigation.Slips));
            var view = UiChecks.Ui(window, () =>
                (SlipsView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var complete = WpfDriver.FindButton(view, "Hoàn thành")
                ?? throw new InvalidOperationException("R9b: S9 thiếu nút 'Hoàn thành' trên phiếu Lưu tạm");
            UiChecks.Assert(UiChecks.Ui(window, () => complete.IsEnabled),
                "R9b: nút 'Hoàn thành' phải bật trên phiếu Lưu tạm");
            WpfDriver.ClickBeginInvoke(complete);
            var materialId = UiChecks.Ui(window, () => TestDbSeed.MaterialId(db, "GO-R9A"));
            UiChecks.WaitFor(window, () =>
            {
                var svc = new StockService(db);
                return svc.CurrentStock(materialId) == 15
                    && svc.GetMaterial(materialId)!.AvgCost == 100_000;
            }, "Hoàn thành phiếu nhập R9a: tồn 10 -> 15, AvgCost = 100.000");
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            UiChecks.Assert(texts.Any(t => t.Contains("Hoàn thành", StringComparison.Ordinal)), "R9b: phiếu phải hiện 'Hoàn thành' sau khi bấm");
            return true;
        });

        runner.Check("R9c S10 form: nut Luu phieu tam mo khi thieu don gia nhap; nhap gia + luu -> phieu Luu tam moi", () =>
        {
            UiChecks.Ui(window, () => window.Show(Navigation.Slips));
            var listView = UiChecks.Ui(window, () =>
                (SlipsView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            WpfDriver.ClickBeginInvoke(WpfDriver.FindButton(listView, "+ Tạo phiếu")
                ?? throw new InvalidOperationException("R9c: S9 thiếu nút '+ Tạo phiếu'"));
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")?.Content is SlipFormView,
                "form S10 mở");
            var form = UiChecks.Ui(window, () =>
                (SlipFormView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(form).Select(t => t.Text).ToList());
            foreach (var label in new[] { "Tạo phiếu kho", "Vật tư", "Số lượng", "Đơn giá nhập (VNĐ)", "Nhà cung cấp", "Lưu phiếu tạm" })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R9c: S10 thiếu '{label}'");
            var save = WpfDriver.FindButton(form, "Lưu phiếu tạm")!;
            UiChecks.Assert(!UiChecks.Ui(window, () => save.IsEnabled),
                "R9c: nút 'Lưu phiếu tạm' phải mờ khi phiếu nhập chưa có đơn giá");
            UiChecks.Assert(texts.Any(t => t.Contains("Phiếu nhập phải ghi đơn giá nhập", StringComparison.Ordinal)),
                "R9c: S10 thiếu dòng lỗi đơn giá nhập bắt buộc");
            UiChecks.Ui(window, () =>
            {
                ControlAfterLabel<ComboBox>(form, "Vật tư").SelectedIndex = 0;
                ControlAfterLabel<TextBox>(form, "Số lượng").Text = "3";
                ControlAfterLabel<TextBox>(form, "Đơn giá nhập (VNĐ)").Text = "120000";
            });
            UiChecks.Assert(UiChecks.Ui(window, () => save.IsEnabled),
                "R9c: nút 'Lưu phiếu tạm' phải sáng sau khi nhập đủ đơn giá");
            WpfDriver.ClickBeginInvoke(save);
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")?.Content is SlipsView,
                "lưu xong về S9");
            var created = UiChecks.Ui(window, () =>
                new StockService(db).ListSlips(new SlipFilter { Status = SlipStatus.LuuTam })
                    .Any(r => r.Slip.Quantity == 3 && r.Slip.UnitPrice == 120_000));
            UiChecks.Assert(created, "R9c: phiếu nhập 3 tấm @120.000 phải được lưu ở Lưu tạm");
            return true;
        });

        runner.Check("R9d Huy phieu Hoan thanh -> phieu dieu chinh nguoc 'Hoan tac phieu', ton tra lai", () =>
        {
            var materialId = UiChecks.Ui(window, () =>
            {
                TestDbSeed.InsertMaterial(db, "GO-R9D", "Gỗ sồi R9d", 0);
                return TestDbSeed.MaterialId(db, "GO-R9D");
            });
            var slipCode = UiChecks.Ui(window, () =>
            {
                var svc = new StockService(db);
                var slip = svc.Create(AppState.Tasks!.CurrentUser, SlipType.Nhap, materialId, 10,
                    DateOnly.FromDateTime(DateTime.UtcNow), unitPrice: 50_000);
                svc.Complete(AppState.Tasks!.CurrentUser, slip.Id);
                return slip.Code;
            });
            UiChecks.Ui(window, () => window.Show(Navigation.Slips));
            var view = UiChecks.Ui(window, () =>
                (SlipsView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);
            // Lọc "Hoàn thành" để phiếu R9d (mới nhất) được chọn — phiếu Lưu tạm R9c
            // vẫn đang được chọn từ check trước.
            UiChecks.Ui(window, () => ControlAfterLabel<ComboBox>(view, "Trạng thái:").SelectedIndex = 2);
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBlock>(view).Any(t => t.Text.Contains(slipCode, StringComparison.Ordinal)),
                "S9 lọc Hoàn thành hiện phiếu R9d");
            var cancel = WpfDriver.FindButton(view, "Hủy")
                ?? throw new InvalidOperationException("R9d: S9 thiếu nút 'Hủy' trên phiếu Hoàn thành");
            WpfDriver.ClickBeginInvoke(cancel);
            UiChecks.WaitFor(window, () =>
            {
                var svc = new StockService(db);
                return svc.CurrentStock(materialId) == 0
                    && svc.ListSlips(SlipFilter.Default)
                        .Any(r => r.Slip.Note == $"Hoàn tác phiếu {slipCode}" && r.Slip.Status == SlipStatus.HoanThanh);
            }, "hủy phiếu Hoàn thành: phiếu ngược 'Hoàn tác' + tồn về 0");
            var original = UiChecks.Ui(window, () =>
                new StockService(db).ListSlips(new SlipFilter { Status = SlipStatus.HoanThanh })
                    .First(r => r.Slip.Code == slipCode));
            UiChecks.Assert(original.Slip.Status == SlipStatus.HoanThanh,
                "R9d: phiếu gốc phải giữ Hoàn thành (không sửa phiếu gốc)");
            return true;
        });
    }

    /// <summary>Control đầu tiên loại T sau nhãn TextBlock cho trước (đi cây logic theo thứ tự) — mẫu R6UiChecks.</summary>
    private static T ControlAfterLabel<T>(DependencyObject root, string label) where T : DependencyObject
    {
        var all = AllDescendants(root).ToList();
        var idx = all.FindIndex(d => d is TextBlock t && t.Text == label);
        if (idx < 0) throw new InvalidOperationException($"Thiếu nhãn '{label}'");
        return all.Skip(idx + 1).OfType<T>().FirstOrDefault()
            ?? throw new InvalidOperationException($"Thiếu control sau nhãn '{label}'");
    }

    private static IEnumerable<DependencyObject> AllDescendants(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is not DependencyObject dep) continue;
            yield return dep;
            foreach (var nested in AllDescendants(dep)) yield return nested;
        }
    }

    /// <summary>Seed vật tư trực tiếp qua SQL cho smoke test (không qua service — tránh phụ thuộc quyền).</summary>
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
    }
}
