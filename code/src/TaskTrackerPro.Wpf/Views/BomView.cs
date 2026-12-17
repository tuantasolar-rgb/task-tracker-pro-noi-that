using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R12 — S13 Định mức vật tư (BOM), spec V2.1 §C-S13, kế hoạch §2.14:
/// bảng BOM (lượng tinh × (1 + % hao hụt) từng dòng; % mặc định theo nhóm vật tư,
/// xem <see cref="BomWasteDefaults"/>) + bảng "Nhu cầu mua" (số còn thiếu =
/// định mức − TỒN KHẢ DỤNG, thêm cột "Tồn khả dụng" cạnh "Tồn cuối") + dòng
/// trạng thái giữ chỗ + nút "Xem giữ chỗ" từng mã (mở S8 đã lọc mã đó — qua
/// callback <paramref name="onViewReservations"/>, MainWindow nối sang
/// ShowInventoryForMaterial ở R18).
/// BOM KHÔNG tự tạo phiếu nhập/PO (§E/D17) — chỉ hiện nhu cầu + trạng thái giữ chỗ.
/// Quyền: Sale KHÔNG thấy S13 (không có key bom.view — §B2).
/// Nối vào MainWindow ở R18 (OpenBom — mở từ S12 [Xem định mức (BOM)]).
/// Việc 129 (vòng D, SPEC-N6): ô sửa % hao hụt từng dòng + nút thêm dòng BOM —
/// chỉ khi báo giá còn sửa được (<see cref="QuoteService.RequireEditable"/>:
/// đã Duyet/đã có HĐ thì khóa sửa, vì giữ chỗ + tổng HĐ đã chốt).
/// Việc 129 (L-05/SPEC-N8): khối "Tính nhanh vật tư" (chỉ tính nháp, không ghi
/// DB, không giữ chỗ) + nút "Tạo phiếu XK" PrimaryButton 48px — mở S10 đã điền
/// sẵn mã thiếu đầu tiên + số còn thiếu (qua callback <paramref name="onCreateOutSlip"/>,
/// đúng mẫu khối PO ở S8; MainWindow nối sang OpenSlipForm). Nút chỉ MỞ phiếu,
/// không tự tạo phiếu, không tự trừ tồn — phiếu mới ở trạng thái Lưu tạm.
/// Khối "Tính nhanh" + nút "Tạo phiếu XK" làm việc cả khi báo giá đã khóa
/// (port V2-15: phiếu XK là thao tác kho, không phải sửa dòng BOM).
/// </summary>
public sealed class BomView : UserControl
{
    private readonly AppDb _db;
    private readonly Func<User> _currentUser;
    private readonly long _quoteId;
    private readonly Action<long>? _onViewReservations;
    private readonly Action<long, double>? _onCreateOutSlip;
    private readonly BomService _svc;
    private readonly StockService _stock;
    private readonly StackPanel _stack = new() { Margin = new Thickness(16) };

    // Việc 129: % hao hụt chung của khối "Tính nhanh" (null = dùng % đã lưu từng dòng).
    private double? _commonWaste;
    private StackPanel? _quickCalcPreview;
    private TextBlock? _quickCalcError;
    private TextBlock _formError = new();
    private bool _refreshing;

    public BomView(AppDb db, Func<User> currentUser, long quoteId, Action<long>? onViewReservations = null,
        Action<long, double>? onCreateOutSlip = null)
    {
        _db = db;
        _currentUser = currentUser;
        _quoteId = quoteId;
        _onViewReservations = onViewReservations;
        _onCreateOutSlip = onCreateOutSlip;
        _svc = new BomService(db);
        _stock = new StockService(db);
        Build();
    }

    private static string Qty(double v) => StockService.FormatQty(v);

    private void Build()
    {
        _refreshing = true;
        try
        {
            _stack.Children.Clear();
            var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            root.Content = _stack;
            Content = root;

            var quote = new QuoteService(_db).GetQuote(_quoteId);
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(new TextBlock { Text = "Định mức vật tư (BOM)", FontSize = 22, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
            titleRow.Children.Add(new TextBlock
            {
                Text = quote is null ? "" : "  " + quote.Code,
                FontSize = 22,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            });
            _stack.Children.Add(titleRow);

            if (!_svc.CanView(_currentUser()))
            {
                var denied = new TextBlock
                {
                    Text = "Bạn không có quyền xem định mức vật tư.",
                    FontSize = 14,
                    Margin = new Thickness(0, 12, 0, 0),
                };
                denied.Foreground = TaskCard.Brush("RedText", "#DC2626");
                _stack.Children.Add(denied);
                return;
            }

            if (quote is null)
            {
                var err = new TextBlock
                {
                    Text = "Không tìm thấy báo giá — mở từ danh sách báo giá (S11) để xem BOM.",
                    FontSize = 14,
                    Margin = new Thickness(0, 12, 0, 0),
                };
                err.Foreground = TaskCard.Brush("RedText", "#DC2626");
                _stack.Children.Add(err);
                return;
            }

            // Dòng trạng thái giữ chỗ (§C-S13).
            var reservationText = new TextBlock
            {
                Tag = "ReservationStatus",
                Text = _svc.ReservationStatusText(_quoteId),
                FontSize = 13,
                Margin = new Thickness(0, 8, 0, 12),
            };
            reservationText.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            _stack.Children.Add(reservationText);

            // Việc 129 (SPEC-N6): chỉ sửa BOM khi báo giá còn sửa được — cùng
            // 1 cổng chặn với service (RequireEditable), không đoán lại bằng status.
            bool editable;
            try
            {
                new QuoteService(_db).RequireEditable(_quoteId);
                editable = true;
            }
            catch (RuleException)
            {
                editable = false;
            }

            _stack.Children.Add(new TextBlock { Text = "Bảng định mức", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
            _stack.Children.Add(BuildBomTable(editable));
            _formError = new TextBlock
            {
                FontSize = 13,
                Margin = new Thickness(0, 8, 0, 0),
                TextWrapping = TextWrapping.Wrap,
            };
            _formError.Foreground = TaskCard.Brush("RedText", "#DC2626");
            _stack.Children.Add(_formError);
            if (editable)
            {
                var items = new QuoteService(_db).ListItems(_quoteId);
                var materials = _stock.ListMaterials();
                if (items.Count == 0)
                {
                    var note = new TextBlock
                    {
                        Text = "Báo giá chưa có hạng mục — thêm hạng mục ở S12 trước.",
                        FontSize = 14,
                        Margin = new Thickness(0, 8, 0, 0),
                    };
                    note.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
                    _stack.Children.Add(note);
                }
                else if (materials.Count == 0)
                {
                    var note = new TextBlock
                    {
                        Text = "Chưa có vật tư trong kho — thêm vật tư ở S8 trước.",
                        FontSize = 14,
                        Margin = new Thickness(0, 8, 0, 0),
                    };
                    note.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
                    _stack.Children.Add(note);
                }
                else
                {
                    _stack.Children.Add(BuildAddForm(items, materials));
                }
            }
            else
            {
                var locked = new TextBlock
                {
                    Text = "Báo giá đã duyệt hoặc đã có hợp đồng nên không sửa được định mức ở đây.",
                    FontSize = 13,
                    Margin = new Thickness(0, 8, 0, 0),
                };
                locked.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
                _stack.Children.Add(locked);
            }

            // Việc 129 (L-05/SPEC-N8): khối "Tính nhanh" — chỉ tính nháp.
            _stack.Children.Add(BuildQuickCalc());

            _stack.Children.Add(new TextBlock { Text = "Nhu cầu mua", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 16, 0, 4) });
            var needDesc = new TextBlock
            {
                Text = "Số còn thiếu = tổng định mức − tồn khả dụng. Chỉ gợi ý — không tự tạo phiếu nhập hay đơn đặt hàng.",
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 8),
            };
            needDesc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            _stack.Children.Add(needDesc);
            var needRows = _svc.NeedRows(_quoteId);
            _stack.Children.Add(BuildNeedTable(needRows));
            _stack.Children.Add(BuildCreateSlipSection(needRows));
        }
        finally
        {
            _refreshing = false;
        }
    }

    private Grid BuildBomTable(bool editable)
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        var header = new TextBlock { Text = "Mã VT", FontSize = 13, FontWeight = FontWeights.Bold };
        Grid.SetColumn(header, 0);
        grid.Children.Add(header);
        var nameH = new TextBlock { Text = "Tên vật tư", FontSize = 13, FontWeight = FontWeights.Bold };
        Grid.SetColumn(nameH, 1);
        grid.Children.Add(nameH);
        var netH = new TextBlock { Text = "Lượng tinh", FontSize = 13, FontWeight = FontWeights.Bold };
        Grid.SetColumn(netH, 2);
        grid.Children.Add(netH);
        var wasteH = new TextBlock { Text = "% hao hụt", FontSize = 13, FontWeight = FontWeights.Bold };
        Grid.SetColumn(wasteH, 3);
        grid.Children.Add(wasteH);
        var normH = new TextBlock { Text = "Định mức", FontSize = 13, FontWeight = FontWeights.Bold };
        Grid.SetColumn(normH, 4);
        grid.Children.Add(normH);

        var lines = _svc.ListLines(_quoteId);
        if (lines.Count == 0)
        {
            var empty = new TextBlock { Text = "Báo giá chưa có dòng BOM nào.", FontSize = 14, Margin = new Thickness(0, 8, 0, 0) };
            empty.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            var wrap = new StackPanel();
            wrap.Children.Add(grid);
            wrap.Children.Add(empty);
            var outer = new Grid();
            outer.Children.Add(wrap);
            return outer;
        }

        var rows = new StackPanel();
        rows.Children.Add(grid);
        foreach (var line in lines)
        {
            var material = _stock.GetMaterial(line.MaterialId);
            var row = new Grid { Tag = "BomLineRow", Margin = new Thickness(0, 4, 0, 0) };
            foreach (var def in grid.ColumnDefinitions) row.ColumnDefinitions.Add(new ColumnDefinition { Width = def.Width });
            var code = new TextBlock { Text = material?.Code ?? $"#{line.MaterialId}", FontSize = 14 };
            Grid.SetColumn(code, 0);
            row.Children.Add(code);
            var name = new TextBlock { Text = material?.Name ?? "", FontSize = 14 };
            Grid.SetColumn(name, 1);
            row.Children.Add(name);
            var net = new TextBlock { Text = $"{Qty(line.NetQty)} {line.Unit}", FontSize = 14 };
            Grid.SetColumn(net, 2);
            row.Children.Add(net);
            if (editable)
            {
                // Việc 129 (SPEC-N6): ô sửa % hao hụt từng dòng — lưu khi rời ô/Enter.
                var wasteBox = new TextBox
                {
                    Text = line.WastePercent.ToString("0.##", CultureInfo.InvariantCulture),
                    FontSize = 14,
                    Width = 70,
                    Tag = $"BomWaste:{line.Id}",
                    ToolTip = "% hao hụt (sửa được từng dòng)",
                };
                var captured = line;
                wasteBox.LostFocus += (_, _) => SaveWaste(wasteBox, captured);
                wasteBox.KeyDown += (_, e) =>
                {
                    if (e.Key == Key.Enter) SaveWaste(wasteBox, captured);
                };
                Grid.SetColumn(wasteBox, 3);
                row.Children.Add(wasteBox);
            }
            else
            {
                var waste = new TextBlock { Text = $"{line.WastePercent.ToString("0.##", CultureInfo.InvariantCulture)}%", FontSize = 14 };
                Grid.SetColumn(waste, 3);
                row.Children.Add(waste);
            }

            var norm = new TextBlock { Text = $"{Qty(line.NormQty)} {line.Unit}", FontSize = 14 };
            Grid.SetColumn(norm, 4);
            row.Children.Add(norm);
            rows.Children.Add(row);
        }

        var outerGrid = new Grid();
        outerGrid.Children.Add(rows);
        return outerGrid;
    }

    /// <summary>Việc 129 (SPEC-N6): lưu % hao hụt 1 dòng khi rời ô/Enter.
    /// Sai định dạng hoặc ngoài 0–100 → báo lỗi + trả ô về số cũ, không ghi DB.</summary>
    private void SaveWaste(TextBox box, BomLine line)
    {
        if (_refreshing) return;
        var text = box.Text.Trim();
        if (!NumberParsing.TryParseVn(text, out var v)
            || v is < 0 or > 100)
        {
            _formError.Text = "Nhập % hao hụt 0–100.";
            box.Text = line.WastePercent.ToString("0.##", CultureInfo.InvariantCulture);
            return;
        }

        if (Math.Abs(v - line.WastePercent) < 0.000001) return;
        try
        {
            _svc.UpdateWaste(_currentUser(), line.Id, v);
            _formError.Text = "";
            Build();
        }
        catch (RuleException ex)
        {
            _formError.Text = ex.Message;
            box.Text = line.WastePercent.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Việc 129 (SPEC-N6): hàng thêm dòng BOM mới — chọn hạng mục + vật tư
    /// + lượng tinh, gọi <see cref="BomService.AddLine"/> (% hao hụt lấy mặc định
    /// theo nhóm vật tư, sửa được từng dòng sau đó). Port V2-15.</summary>
    private StackPanel BuildAddForm(List<QuoteItem> items, List<Material> materials)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        panel.Children.Add(new TextBlock { Text = "Thêm dòng BOM", FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var itemBox = new ComboBox
        {
            Width = 260,
            FontSize = 14,
            Margin = new Thickness(0, 0, 8, 0),
            Tag = "BomAddItemBox",
            ItemsSource = items.Select(i => $"{i.Description} × {Qty(i.Quantity)} {i.Unit}").ToList(),
        };
        row.Children.Add(itemBox);
        var matBox = new ComboBox
        {
            Width = 260,
            FontSize = 14,
            Margin = new Thickness(0, 0, 8, 0),
            Tag = "BomAddMaterialBox",
            ItemsSource = materials.Select(m => $"{m.Code} — {m.Name} ({m.Unit})").ToList(),
        };
        row.Children.Add(matBox);
        var qtyBox = new TextBox { Width = 90, FontSize = 14, Margin = new Thickness(0, 0, 8, 0), Text = "1", Tag = "BomAddQtyBox" };
        row.Children.Add(qtyBox);
        var addButton = new Button { Content = "Thêm dòng BOM", Style = TaskCard.TryStyle("SecondaryButton") };
        addButton.Click += (_, _) =>
        {
            if (_refreshing) return;
            try
            {
                if (itemBox.SelectedIndex < 0) throw new RuleException("Chọn hạng mục trước.");
                if (matBox.SelectedIndex < 0) throw new RuleException("Chọn vật tư trước.");
                var qtyText = qtyBox.Text.Trim();
                if (!NumberParsing.TryParseVn(qtyText, out var qty) || qty <= 0)
                    throw new RuleException("Lượng tinh phải lớn hơn 0.");
                var material = materials[matBox.SelectedIndex];
                _svc.AddLine(_currentUser(), _quoteId, items[itemBox.SelectedIndex].Id, material.Id,
                    qty, material.Unit, (long)Math.Round(material.AvgCost));
                _formError.Text = "";
                Build();
            }
            catch (RuleException ex)
            {
                _formError.Text = ex.Message;
            }
        };
        row.Children.Add(addButton);
        panel.Children.Add(row);
        var note = new TextBlock
        {
            Text = "% hao hụt mặc định theo nhóm vật tư (Gỗ 10% · Phụ kiện 0% · Sơn 4% · Keo 5% · Điện nước 5% · Khác 0%) — sửa được từng dòng.",
            FontSize = 13,
            Margin = new Thickness(0, 4, 0, 0),
        };
        note.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        panel.Children.Add(note);
        return panel;
    }

    /// <summary>Việc 129 (L-05/SPEC-N8): khối "Tính nhanh vật tư" (port V2-15) —
    /// ô nhập % hao hụt chung + hộp công thức 13px + bảng xem trước ước tính.
    /// CHỈ tính nháp: không giữ chỗ, không ghi DB.</summary>
    private StackPanel BuildQuickCalc()
    {
        var panel = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
        panel.Children.Add(new TextBlock { Text = "Tính nhanh vật tư", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
        var desc = new TextBlock
        {
            Text = "Nhập % hao hụt chung để ước tính nhu cầu — chỉ tính nháp, không giữ chỗ, không ghi vào cơ sở dữ liệu.",
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 8),
            TextWrapping = TextWrapping.Wrap,
        };
        desc.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        panel.Children.Add(desc);
        var inputRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        inputRow.Children.Add(new TextBlock { Text = "% hao hụt chung", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        var commonBox = new TextBox { Width = 120, FontSize = 14, Tag = "CommonWasteBox" };
        if (_commonWaste.HasValue)
            commonBox.Text = _commonWaste.Value.ToString("0.##", CultureInfo.InvariantCulture);
        commonBox.TextChanged += (_, _) => OnCommonWasteChanged(commonBox);
        inputRow.Children.Add(commonBox);
        inputRow.Children.Add(new TextBlock { Text = "%", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) });
        panel.Children.Add(inputRow);
        var hint = new TextBlock
        {
            Text = "Để trống = dùng % hao hụt đã lưu từng dòng.",
            FontSize = 13,
            Margin = new Thickness(0, 0, 0, 8),
        };
        hint.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        panel.Children.Add(hint);
        _quickCalcError = new TextBlock
        {
            FontSize = 13,
            Margin = new Thickness(0, 0, 0, 8),
            Visibility = Visibility.Collapsed,
        };
        _quickCalcError.Foreground = TaskCard.Brush("RedText", "#DC2626");
        panel.Children.Add(_quickCalcError);
        var formula = new TextBlock
        {
            Text = "Định mức = Lượng tinh × (1 + % hao hụt). % hao hụt mặc định theo nhóm: Gỗ 10% · Phụ kiện 0% · Sơn 4% · Keo 5% · Điện nước 5% · Khác 0% (sửa được từng dòng).",
            FontSize = 13,
            Margin = new Thickness(0, 0, 0, 8),
            TextWrapping = TextWrapping.Wrap,
        };
        formula.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        panel.Children.Add(formula);
        _quickCalcPreview = new StackPanel();
        panel.Children.Add(_quickCalcPreview);
        RenderQuickCalcPreview();
        return panel;
    }

    private void OnCommonWasteChanged(TextBox box)
    {
        if (_refreshing) return;
        var text = box.Text.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            _commonWaste = null;
            if (_quickCalcError is not null) _quickCalcError.Visibility = Visibility.Collapsed;
            RenderQuickCalcPreview();
            return;
        }

        if (NumberParsing.TryParseVn(text, out var v)
            && v is >= 0 and <= 100 && DecimalPlaces(text) <= 2)
        {
            _commonWaste = v;
            if (_quickCalcError is not null) _quickCalcError.Visibility = Visibility.Collapsed;
            RenderQuickCalcPreview();
        }
        else if (_quickCalcError is not null)
        {
            _quickCalcError.Text = "Nhập số 0–100, tối đa 2 chữ số thập phân.";
            _quickCalcError.Visibility = Visibility.Visible;
        }
    }

    private static int DecimalPlaces(string text)
    {
        var t = text.Replace(",", ".");
        var i = t.IndexOf('.');
        return i < 0 ? 0 : t.Length - i - 1;
    }

    private void RenderQuickCalcPreview()
    {
        if (_quickCalcPreview is null) return;
        _quickCalcPreview.Children.Clear();
        var lines = _svc.ListLines(_quoteId);
        if (lines.Count == 0)
        {
            var empty = new TextBlock { Text = "Chưa có dòng BOM nào — thêm dòng BOM ở trên trước.", FontSize = 14, Margin = new Thickness(0, 8, 0, 0) };
            empty.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            _quickCalcPreview.Children.Add(empty);
            return;
        }

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
        var headers = new[] { "Vật tư", "Định mức (ước tính)", "Tồn kho", "Đủ/Thiếu" };
        for (var i = 0; i < headers.Length; i++)
        {
            var h = new TextBlock { Text = headers[i], FontSize = 13, FontWeight = FontWeights.Bold };
            Grid.SetColumn(h, i);
            header.Children.Add(h);
        }

        _quickCalcPreview.Children.Add(header);
        foreach (var estimate in _svc.PreviewEstimate(_quoteId, _commonWaste))
        {
            var r = new Grid { Tag = "QuickCalcRow", Margin = new Thickness(0, 4, 0, 0) };
            foreach (var def in header.ColumnDefinitions) r.ColumnDefinitions.Add(new ColumnDefinition { Width = def.Width });
            var name = new TextBlock { Text = $"{estimate.Material.Code} — {estimate.Material.Name}", FontSize = 14 };
            Grid.SetColumn(name, 0);
            r.Children.Add(name);
            var est = new TextBlock { Text = $"{Qty(estimate.Estimated)} {estimate.Material.Unit}", FontSize = 14 };
            Grid.SetColumn(est, 1);
            r.Children.Add(est);
            var stock = new TextBlock { Text = $"{Qty(estimate.Stock)} {estimate.Material.Unit}", FontSize = 14 };
            Grid.SetColumn(stock, 2);
            r.Children.Add(stock);
            var status = new TextBlock
            {
                Text = estimate.Shortfall > 0 ? $"Thiếu {Qty(estimate.Shortfall)} {estimate.Material.Unit}" : "Đủ",
                FontSize = 14,
            };
            if (estimate.Shortfall > 0) status.Foreground = TaskCard.Brush("RedText", "#DC2626");
            Grid.SetColumn(status, 3);
            r.Children.Add(status);
            _quickCalcPreview.Children.Add(r);
        }
    }

    private Grid BuildNeedTable(List<BomNeedRow> rows)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });

        var headers = new[] { "Mã VT", "Tên vật tư", "Định mức", "Tồn cuối", "Tồn khả dụng", "Còn thiếu", "" };
        for (var i = 0; i < headers.Length; i++)
        {
            var h = new TextBlock { Text = headers[i], FontSize = 13, FontWeight = FontWeights.Bold };
            Grid.SetColumn(h, i);
            grid.Children.Add(h);
        }

        var panel = new StackPanel();
        panel.Children.Add(grid);
        if (rows.Count == 0)
        {
            var empty = new TextBlock { Text = "Chưa có nhu cầu mua — báo giá chưa có dòng BOM nào.", FontSize = 14, Margin = new Thickness(0, 8, 0, 0) };
            empty.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
            panel.Children.Add(empty);
            var outerEmpty = new Grid();
            outerEmpty.Children.Add(panel);
            return outerEmpty;
        }

        foreach (var row in rows)
        {
            var r = new Grid { Tag = "BomNeedRow", Margin = new Thickness(0, 4, 0, 0) };
            foreach (var def in grid.ColumnDefinitions) r.ColumnDefinitions.Add(new ColumnDefinition { Width = def.Width });
            var code = new TextBlock { Text = row.Material.Code, FontSize = 14 };
            Grid.SetColumn(code, 0);
            r.Children.Add(code);
            var name = new TextBlock { Text = row.Material.Name, FontSize = 14 };
            Grid.SetColumn(name, 1);
            r.Children.Add(name);
            var required = new TextBlock { Text = $"{Qty(row.Required)} {row.Material.Unit}", FontSize = 14 };
            Grid.SetColumn(required, 2);
            r.Children.Add(required);
            var stock = new TextBlock { Text = $"{Qty(row.Stock)} {row.Material.Unit}", FontSize = 14 };
            Grid.SetColumn(stock, 3);
            r.Children.Add(stock);
            var available = new TextBlock { Text = $"{Qty(row.Available)} {row.Material.Unit}", FontSize = 14 };
            if (row.Available <= 0) available.Foreground = TaskCard.Brush("RedText", "#DC2626");
            Grid.SetColumn(available, 4);
            r.Children.Add(available);
            var shortage = new TextBlock
            {
                Text = row.Shortage > 0 ? $"{Qty(row.Shortage)} {row.Material.Unit}" : "Đủ",
                FontSize = 14,
            };
            if (row.Shortage > 0) shortage.Foreground = TaskCard.Brush("RedText", "#DC2626");
            Grid.SetColumn(shortage, 5);
            r.Children.Add(shortage);
            var viewButton = new Button
            {
                Content = "Xem giữ chỗ",
                Style = TaskCard.TryStyle("TextButton"),
                IsEnabled = _onViewReservations is not null,
            };
            var materialId = row.Material.Id;
            viewButton.Click += (_, _) => _onViewReservations?.Invoke(materialId);
            Grid.SetColumn(viewButton, 6);
            r.Children.Add(viewButton);
            panel.Children.Add(r);
        }

        var outer = new Grid();
        outer.Children.Add(panel);
        return outer;
    }

    /// <summary>Việc 129 (L-05/SPEC-N8): nút "Tạo phiếu XK" PrimaryButton 48px —
    /// mở S10 đã điền sẵn mã thiếu đầu tiên + số còn thiếu theo bảng nhu cầu mua
    /// (đúng mẫu khối PO ở S8). Chỉ MỞ phiếu: không tự tạo phiếu, không tự trừ
    /// tồn — phiếu mới ở trạng thái Lưu tạm. Làm việc cả khi báo giá đã khóa.</summary>
    private StackPanel BuildCreateSlipSection(List<BomNeedRow> needRows)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
        var firstShortage = needRows.FirstOrDefault(r => r.Shortage > 0);
        var shortageCount = needRows.Count(r => r.Shortage > 0);
        var button = new Button
        {
            Content = "Tạo phiếu XK",
            Style = TaskCard.TryStyle("PrimaryButton"),
            Height = 48,
            Tag = "CreateOutSlipButton",
            IsEnabled = _onCreateOutSlip is not null && firstShortage is not null,
        };
        button.Click += (_, _) =>
        {
            if (_onCreateOutSlip is null || firstShortage is null) return;
            _onCreateOutSlip(firstShortage.Material.Id, firstShortage.Shortage);
        };
        panel.Children.Add(button);
        var note = new TextBlock
        {
            FontSize = 13,
            Margin = new Thickness(0, 8, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        };
        note.Foreground = TaskCard.Brush("TextSub", "#5E6E83");
        note.Text = _onCreateOutSlip is null
            ? "Chưa nối màn tạo phiếu (S10) — sau khi nối, nút này mở phiếu xuất đã điền sẵn vật tư + số còn thiếu."
            : firstShortage is null
                ? "Đã đủ vật tư — không cần tạo phiếu xuất kho."
                : $"Mở phiếu xuất cho mã thiếu đầu tiên: {firstShortage.Material.Code} — thiếu {Qty(firstShortage.Shortage)} {firstShortage.Material.Unit}." +
                  (shortageCount > 1 ? $" Còn thiếu {shortageCount} mã — tạo phiếu cho từng mã." : "") +
                  " Chỉ mở phiếu để kiểm tra rồi lưu — không tự tạo phiếu, không tự trừ tồn.";
        panel.Children.Add(note);
        return panel;
    }
}
