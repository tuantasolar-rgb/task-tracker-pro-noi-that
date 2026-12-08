// Test hồi quy WPF (07/12/2026) — lấp lỗ hổng test khiến lỗi 1 ship được:
// không test nào render TodayView với việc thật, nên InvalidOperationException
// "Specified element is already the logical child of another element" trong
// ViewHelper.TaskRow (dòng 87/91 cũ) nổ mỗi khi mở app trên máy có việc
// (crash 04/12, 06/12, 07/12 08:34:06) mà CI không bắt được.
//
// CHỈ CHẠY THẬT TRÊN WINDOWS: WPF không chạy trên Linux — trên Linux apphost từ
// chối chạy luôn vì không có Microsoft.WindowsDesktop.App (đó là hành vi đúng, không
// phải lỗi test). Trên CI (windows-latest) test này chạy thật, trên luồng STA riêng,
// KHÔNG mở cửa sổ nào (chỉ tạo control + gọi Refresh đồng bộ).
// Dữ liệu dùng DB tạm trong %TEMP% — không đụng DB thật của người dùng.

using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Wpf;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

internal static class Program
{
    private static int _failures;
    private static int _checks;

    private static int Main()
    {
        if (!OperatingSystem.IsWindows())
        {
            Console.WriteLine("WPF SMOKE TEST: SKIP (chi chay duoc tren Windows; Linux khong co WPF).");
            return 0;
        }
        var t = new Thread(() =>
        {
            try { Run(); }
            catch (Exception ex) { Fail("ngoai le khong bat duoc trong Run", ex); }
        })
        { Name = "WPF smoke test" };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        Console.WriteLine(_failures == 0
            ? $"WPF SMOKE TEST: TAT CA PASS ({_checks} check)"
            : $"WPF SMOKE TEST: {_failures}/{_checks} FAIL");
        return _failures == 0 ? 0 : 1;
    }

    private static void Check(string name, Action body)
    {
        _checks++;
        try
        {
            body();
            Console.WriteLine($"PASS: {name}");
        }
        catch (Exception ex)
        {
            Fail(name, ex);
        }
    }

    private static void Fail(string name, Exception ex)
    {
        _failures++;
        Console.WriteLine($"FAIL: {name}: {ex.GetType().Name}: {ex.Message}");
    }

    /// <summary>Gom toàn bộ chữ hiển thị trong cây LOGIC của 1 control (TextBlock.Text +
    /// Button.Content + TextBox.Text) để assert nội dung đã vẽ — dùng cho check F1/F2 (S12/S14).
    /// PHẢI đi cây logic, không đi cây visual: control headless chưa từng measure thì template
    /// (Expander/ContentPresenter/ScrollViewer) chưa áp dụng nên VisualTreeHelper trả 0 con —
    /// CI 2.0.0 run 47959528557 đỏ 2/14 đúng vì AllText cũ đi cây visual nên trả chuỗi rỗng,
    /// dù view đã tạo đủ TextBlock (đã đọc code QuoteEditView/ContractsView kiểm chứng).
    /// Cây logic có đủ nội dung ngay khi Refresh() build xong, không cần measure.</summary>
    private static string AllText(DependencyObject root)
    {
        var sb = new System.Text.StringBuilder();
        void Walk(DependencyObject d)
        {
            switch (d)
            {
                case TextBlock tb: sb.AppendLine(tb.Text); break;
                case Button b when b.Content is string s: sb.AppendLine(s); break;
                case TextBox tbx: sb.AppendLine(tbx.Text); break;
            }
            foreach (var child in LogicalTreeHelper.GetChildren(d))
                if (child is DependencyObject dep) Walk(dep);
        }
        Walk(root);
        return sb.ToString();
    }

    /// <summary>Tìm control theo x:Name trong cây logic (dùng cho check S7: Card1..Card6,
    /// Plot1, ChartGrid — field sinh từ x:Name là internal, test khác assembly không thấy).</summary>
    private static T? FindByName<T>(DependencyObject root, string name) where T : FrameworkElement
    {
        T? found = null;
        void Walk(DependencyObject d)
        {
            if (found is not null) return;
            if (d is T t && t.Name == name) { found = t; return; }
            foreach (var child in LogicalTreeHelper.GetChildren(d))
                if (child is DependencyObject dep) Walk(dep);
        }
        Walk(root);
        return found;
    }

    private static T? FindFirst<T>(DependencyObject root) where T : DependencyObject
    {
        T? found = null;
        void Walk(DependencyObject d)
        {
            if (found is not null) return;
            if (d is T t) { found = t; return; }
            foreach (var child in LogicalTreeHelper.GetChildren(d))
                if (child is DependencyObject dep) Walk(dep);
        }
        Walk(root);
        return found;
    }

    private static bool ContainsText(DependencyObject root, string text)
    {
        var found = false;
        void Walk(DependencyObject d)
        {
            if (found) return;
            if (d is TextBlock tb && tb.Text == text) { found = true; return; }
            foreach (var child in LogicalTreeHelper.GetChildren(d))
                if (child is DependencyObject dep) Walk(dep);
        }
        Walk(root);
        return found;
    }

    private static Button? FindButtonByContent(DependencyObject root, string content)
    {
        Button? found = null;
        void Walk(DependencyObject d)
        {
            if (found is not null) return;
            if (d is Button b && b.Content as string == content) { found = b; return; }
            foreach (var child in LogicalTreeHelper.GetChildren(d))
                if (child is DependencyObject dep) Walk(dep);
        }
        Walk(root);
        return found;
    }

    /// <summary>Tìm dòng danh sách S11 chứa mã báo giá rồi đọc ô ở cột cho trước.</summary>
    private static string? ListRowCellText(DependencyObject root, string code, int col)
    {
        Border? foundRow = null;
        void Walk(DependencyObject d)
        {
            if (foundRow is not null) return;
            if (d is Border b && b.Child is Grid g && g.Children.OfType<TextBlock>().Any(tb => tb.Text == code))
            { foundRow = b; return; }
            foreach (var child in LogicalTreeHelper.GetChildren(d))
                if (child is DependencyObject dep) Walk(dep);
        }
        Walk(root);
        if (foundRow?.Child is not Grid grid) return null;
        return grid.Children.OfType<TextBlock>().FirstOrDefault(tb => Grid.GetColumn(tb) == col)?.Text;
    }

    private static List<T> FindAll<T>(DependencyObject root, Func<T, bool>? pred = null) where T : DependencyObject
    {
        var list = new List<T>();
        void Walk(DependencyObject d)
        {
            if (d is T t && (pred is null || pred(t))) list.Add(t);
            foreach (var child in LogicalTreeHelper.GetChildren(d))
                if (child is DependencyObject dep) Walk(dep);
        }
        Walk(root);
        return list;
    }

    /// <summary>Lái hộp MaterialDialog đang mở trên CI: chờ hộp xuất hiện, điền 3 trường
    /// bắt buộc theo thứ tự Mã/Tên/Đơn vị, rồi bấm Lưu hoặc Hủy. Chạy trên luồng phụ
    /// trong khi luồng chính đang kẹt trong ShowDialog (khung dispatcher lồng nhau
    /// vẫn bơm Invoke nên lái được). Hết 10s không thấy hộp thì ném TimeoutException.</summary>
    private static Task DriveMaterialDialog(string code, string name, bool save)
    {
        return Task.Run(() =>
        {
            MaterialDialog? dlg = null;
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (dlg is null && DateTime.UtcNow < deadline)
            {
                dlg = Application.Current.Dispatcher.Invoke(() =>
                    Application.Current.Windows.OfType<MaterialDialog>().FirstOrDefault());
                if (dlg is null) Thread.Sleep(100);
            }
            if (dlg is null) throw new TimeoutException("Khong thay hop MaterialDialog mo ra (N9).");
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (save)
                {
                    var boxes = FindAll<TextBox>(dlg);
                    if (boxes.Count < 3) throw new InvalidOperationException("Hop MaterialDialog thieu o nhap.");
                    boxes[0].Text = code;
                    boxes[1].Text = name;
                    boxes[2].Text = "cái";
                }
                var btn = FindAll<Button>(dlg, b => b.Content as string == (save ? "Lưu vật tư" : "Hủy")).SingleOrDefault()
                    ?? throw new InvalidOperationException("Hop MaterialDialog thieu nut Luu/Huy.");
                btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            });
        });
    }

    /// <summary>Giả lập phím bấm trên 1 control. KeyEventArgs bắt buộc PresentationSource
    /// khác null (truyền null ném ArgumentNullException "inputSource") nên lấy source
    /// từ cửa sổ đang hiện — check này Show MainWindow trước nên element đã có source.</summary>
    private static void PressKey(UIElement el, Key key)
    {
        var source = PresentationSource.FromVisual(el)
            ?? (Application.Current.MainWindow is not null ? PresentationSource.FromVisual(Application.Current.MainWindow) : null)
            ?? Keyboard.PrimaryDevice.ActiveSource
            ?? throw new InvalidOperationException("Khong co PresentationSource de gia lap phim.");
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
        {
            RoutedEvent = Keyboard.KeyDownEvent
        };
        el.RaiseEvent(args);
    }

    private static void PressMouse(UIElement el, RoutedEvent routedEvent)
    {
        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = routedEvent
        };
        el.RaiseEvent(args);
    }

    private static void Run()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ttpro-wpf-smoke-" + Guid.NewGuid().ToString("N")[..8]);
        AppPaths.BaseDir = tmp;
        AppPaths.Ensure();
        try
        {
            using var db = new AppDb(AppPaths.DbPath);
            var admin = new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
            var svc = new TaskService(db, admin);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var project = svc.AddProject("Nhà mẫu WPF", "Khách A", "Hà Nội", today, today.AddDays(30), "Quản lý");

            // Đủ 4 nhóm TodayView hiện: quá hạn / hôm nay / sắp tới / chờ nghiệm thu.
            var overdue = svc.AddTask("Việc quá hạn", project.Id, "Phòng khách", admin.Id,
                today.AddDays(-2), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
            var todayTask = svc.AddTask("Việc hôm nay có checklist", project.Id, "Bếp", admin.Id,
                today, null, Priority.Thuong, Stage.LapDatGo, "", null, new[] { "Bước 1", "Bước 2" });
            var upcoming = svc.AddTask("Việc sắp tới", project.Id, "Phòng ngủ", admin.Id,
                today.AddDays(2), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
            var waiting = svc.AddTask("Việc chờ nghiệm thu hạn xa", project.Id, "Bếp", admin.Id,
                today.AddDays(10), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
            svc.ForceStatus(waiting.Id, WorkTaskStatus.ChoNghiemThu);

            var (over, tod, upc) = svc.TodayFor(admin.Id);
            if (over.Count != 1 || tod.Count != 1 || upc.Count != 2)
                throw new InvalidOperationException($"Du lieu mau sai: qua han={over.Count}, hom nay={tod.Count}, sap toi={upc.Count} (can 1/1/2).");

            AppState.Db = db;
            AppState.Tasks = svc;
            AppState.Photos = new PhotoService(svc);
            AppState.Samples = new SampleDataService(db, svc, AppState.Photos, null);
            AppState.Inventory = new InventoryService(db, svc);
            // V2: dịch vụ báo giá/hợp đồng/BOM/Gantt — PHẢI gán trước new MainWindow()
            // vì MainWindow tạo sẵn các view V2 và RefreshAll() gọi Refresh() của chúng.
            AppState.Bom = new BomService(db, svc, AppState.Inventory);
            AppState.Quotes = new QuoteService(db, svc, AppState.Inventory, AppState.Bom);
            AppState.Contracts = new ContractService(db, svc, AppState.Quotes);
            AppState.Gantt = new GanttService(db, svc);

            // Nạp App.xaml (tài nguyên AppBg/CardBg/TextSub...) để TaskRow/MainWindow
            // chạy đúng như app thật: new App() KHÔNG nạp App.xaml — chỉ
            // InitializeComponent() (mà Main tự sinh gọi trước Run()) mới nạp.
            // Không gọi Run() nên StartupUri không tạo cửa sổ.
            var app = new App();
            app.InitializeComponent();

            Check("TaskRow voi viec that (qua han) — loi 1 cu no o day", () =>
            {
                var row = ViewHelper.TaskRow(overdue, svc);
                if (row.Child is not StackPanel body || body.Children.Count < 1)
                    throw new InvalidOperationException("TaskRow tra ve Border rong.");
            });
            // N2 (V2-13): chip trang thai phai o mep phai (Dock.Right) — hien tai
            // SetDock gan cho 1 chip roi vo, chip duoc them vao khong co Dock.
            Check("TaskRow chip trang thai nam mep phai (N2)", () =>
            {
                var row = ViewHelper.TaskRow(overdue, svc);
                if (row.Child is not StackPanel body || body.Children.Count < 1 || body.Children[0] is not DockPanel top)
                    throw new InvalidOperationException("TaskRow khong co DockPanel top.");
                var chip = top.Children.OfType<Border>().SingleOrDefault()
                    ?? throw new InvalidOperationException("TaskRow khong co chip trang thai.");
                if (((TextBlock)chip.Child).Text != TaskStatusNames.NameOf(overdue.Status))
                    throw new InvalidOperationException("Chip tim duoc khong phai chip trang thai.");
                if (DockPanel.GetDock(chip) != Dock.Right)
                    throw new InvalidOperationException("Chip trang thai phai o mep phai (Dock.Right), hien tai: " + DockPanel.GetDock(chip) + " (N2).");
                if (top.Children.Count != 2)
                    throw new InvalidOperationException("TaskRow top phai co dung 2 con (chip + trai).");
            });
            Check("TaskRow voi viec co checklist + nut hanh dong (showActions)", () =>
            {
                var row = ViewHelper.TaskRow(todayTask, svc, showActions: true);
                if (row.Child is not StackPanel body || body.Children.Count < 2)
                    throw new InvalidOperationException("TaskRow thieu thanh tien do / hang nut.");
            });
            Check("TaskRow voi viec cho nghiem thu han xa", () =>
            {
                _ = ViewHelper.TaskRow(svc.GetTask(waiting.Id)!, svc);
            });
            Check("TodayView.Refresh voi viec that o ca 4 nhom — duong crash 08:34:06", () =>
            {
                var v = new TodayView();
                v.Refresh();
                if (v.Content is null) throw new InvalidOperationException("TodayView rong sau Refresh.");
            });
            Check("MainWindow ctor voi viec that (Show Today ngay trong ctor)", () =>
            {
                var w = new MainWindow();
                if (w.Content is null) throw new InvalidOperationException("MainWindow rong sau ctor.");
                w.RefreshAll();
            });
            // V1.3: màn kho mới — khởi tạo + Refresh với vật tư thật (bắt lỗi XAML
            // StaticResource ở màn mới ngay trên CI, như vụ TodayView 07/12).
            Check("InventoryView.Refresh voi vat tu that + loc theo ten (S3 -> S8)", () =>
            {
                var inv = new InventoryService(db, svc);
                var mat = inv.AddMaterial("GACH-6060", "Gạch men 60×60", "m²", MaterialGroup.Khac, 100, 20, 5);
                var v = new InventoryView();
                v.Refresh();
                if (v.Content is null) throw new InvalidOperationException("InventoryView rong sau Refresh.");
                v.ShowForMaterial("Gạch men 60×60", overdue.Id);
                _ = mat;
            });
            Check("SlipEditView khoi tao + Refresh Nhap/Xuat da chon san vat tu + viec", () =>
            {
                var inv = new InventoryService(db, svc);
                var mat = inv.ListMaterials(MaterialFilter.Default).First().Material;
                var v = new SlipEditView();
                v.Refresh(SlipType.Nhap, mat.Id, null);
                if (v.Content is null) throw new InvalidOperationException("SlipEditView rong sau Refresh Nhap.");
                v.Refresh(SlipType.Xuat, mat.Id, overdue.Id);
                if (v.Content is null) throw new InvalidOperationException("SlipEditView rong sau Refresh Xuat.");
            });
            // V2: 5 màn mới — khởi tạo + Refresh với dữ liệu thật (bắt lỗi XAML
            // StaticResource ở màn mới ngay trên CI, như vụ TodayView 07/12).
            Check("QuotesView khoi tao + Refresh voi bao gia that (S11)", () =>
            {
                var q = AppState.Quotes.CreateQuote("Khách WPF", "0900000000", "Hà Nội", "Nhà mẫu WPF");
                var g = AppState.Quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
                AppState.Quotes.AddItem(q.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
                var v = new QuotesView();
                v.Refresh();
                if (v.Content is null) throw new InvalidOperationException("QuotesView rong sau Refresh.");
            });
            // N5 (V2-13): S11 loc khoang ngay — 2 o ngay 150px, loc dung/loai dung,
            // Tu > Den hien cau loi trong vung danh sach, Xoa bo loc xoa ca 4,
            // Pipeline mo 2 o ngay + tooltip, ve Danh sach ngay van con (Q3).
            Check("QuotesView S11 loc khoang ngay (N5)", () =>
            {
                var q = AppState.Quotes.CreateQuote("Khách lọc ngày", "0900000001", "Hà Nội", "Nhà lọc ngày");
                var today = DateOnly.FromDateTime(DateTime.Now);
                var v = new QuotesView();
                v.Refresh();
                var from = FindByName<DatePicker>(v, "FromPicker")
                    ?? throw new InvalidOperationException("S11 thieu o chon Tu ngay (N5).");
                var to = FindByName<DatePicker>(v, "ToPicker")
                    ?? throw new InvalidOperationException("S11 thieu o chon Den ngay (N5).");
                if (from.Width != 150 || to.Width != 150)
                    throw new InvalidOperationException("2 o chon ngay phai rong 150 (N5).");
                if (!from.IsEnabled || !to.IsEnabled)
                    throw new InvalidOperationException("O Danh sach, 2 o chon ngay phai bat (N5).");
                from.SelectedDate = today.AddDays(-1).ToDateTime(TimeOnly.MinValue);
                to.SelectedDate = today.AddDays(1).ToDateTime(TimeOnly.MinValue);
                v.Refresh();
                if (!ContainsText(v, q.Code))
                    throw new InvalidOperationException("Loc khoang ngay phai hien bao gia trong khoang (N5).");
                from.SelectedDate = today.AddDays(1).ToDateTime(TimeOnly.MinValue);
                to.SelectedDate = today.AddDays(2).ToDateTime(TimeOnly.MinValue);
                v.Refresh();
                if (ContainsText(v, q.Code))
                    throw new InvalidOperationException("Loc khoang ngay phai an bao gia ngoai khoang (N5).");
                from.SelectedDate = today.AddDays(2).ToDateTime(TimeOnly.MinValue);
                to.SelectedDate = today.AddDays(1).ToDateTime(TimeOnly.MinValue);
                v.Refresh();
                var emptyText = FindByName<TextBlock>(v, "EmptyText")
                    ?? throw new InvalidOperationException("S11 thieu TextBlock EmptyText.");
                if (emptyText.Text != "Khoảng ngày chưa đúng — ngày bắt đầu phải trước ngày kết thúc.")
                    throw new InvalidOperationException("Tu > Den phai hien cau loi trong vung danh sach (N5).");
                var emptyClear = FindByName<Button>(v, "EmptyClearButton")
                    ?? throw new InvalidOperationException("S11 thieu nut EmptyClearButton.");
                if (emptyClear.Visibility != Visibility.Visible)
                    throw new InvalidOperationException("Tu > Den: nut Xoa bo loc trong vung trong phai hien (N5).");
                var clear = FindButtonByContent(v, "Xóa bộ lọc")
                    ?? throw new InvalidOperationException("S11 thieu nut Xoa bo loc.");
                clear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (from.SelectedDate is not null || to.SelectedDate is not null)
                    throw new InvalidOperationException("Xoa bo loc phai xoa ca Tu ngay + Den ngay (N5).");
                if (FindByName<ComboBox>(v, "StatusFilter")!.SelectedIndex != 0 || FindByName<TextBox>(v, "SearchBox")!.Text != "")
                    throw new InvalidOperationException("Xoa bo loc phai xoa ca Trang thai + Tim (N5).");
                from.SelectedDate = today.AddDays(-1).ToDateTime(TimeOnly.MinValue);
                to.SelectedDate = today.AddDays(1).ToDateTime(TimeOnly.MinValue);
                var pipelineBtn = FindByName<Button>(v, "PipelineModeButton")
                    ?? throw new InvalidOperationException("S11 thieu nut PipelineModeButton.");
                pipelineBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (from.IsEnabled || to.IsEnabled)
                    throw new InvalidOperationException("O Pipeline, 2 o chon ngay phai mo (N5).");
                if (from.ToolTip as string != "Lọc khoảng ngày chỉ áp dụng ở chế độ Danh sách." ||
                    to.ToolTip as string != "Lọc khoảng ngày chỉ áp dụng ở chế độ Danh sách.")
                    throw new InvalidOperationException("O Pipeline, 2 o ngay phai co tooltip dung (N5).");
                var listBtn = FindByName<Button>(v, "ListModeButton")
                    ?? throw new InvalidOperationException("S11 thieu nut ListModeButton.");
                listBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (!from.IsEnabled || !to.IsEnabled)
                    throw new InvalidOperationException("Ve Danh sach, 2 o ngay phai bat lai (N5).");
                if (from.SelectedDate is null || to.SelectedDate is null)
                    throw new InvalidOperationException("Ngay da chon phai giu khi doi che do (Q3).");
                _ = q;
            });
            // N6 (V2-13): cot "Ngày gửi" = ngày gửi lần đầu trong history — gửi rồi
            // duyệt thì vẫn hiện ngày gửi đầu (khác ngày duyệt, phân biệt bằng cách dời
            // lần gửi đầu về 3 ngày trước); Nháp hiện "—".
            Check("QuotesView S11 cot Ngay gui la ngay gui lan dau (N6)", () =>
            {
                var q = AppState.Quotes.CreateQuote("Khách ngày gửi", "0900000002", "Hà Nội", "Nhà ngày gửi");
                var g = AppState.Quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
                AppState.Quotes.AddItem(q.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
                var v = new QuotesView();
                v.Refresh();
                if (ListRowCellText(v, q.Code, 5) != "—")
                    throw new InvalidOperationException("Bao gia Nhap phai hien '—' o cot Ngay gui (N6).");
                AppState.Quotes.SendQuote(q.Id);
                using (var cmd = AppState.Db.Conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE QuoteStatusHistory SET ChangedAtUtc = strftime('%Y-%m-%dT%H:%M:%SZ', 'now', '-3 days') WHERE QuoteId = $q AND FromStatus = $f AND ToStatus = $t";
                    cmd.Parameters.AddWithValue("$q", q.Id);
                    cmd.Parameters.AddWithValue("$f", (int)QuoteStatus.Nhap);
                    cmd.Parameters.AddWithValue("$t", (int)QuoteStatus.DaGui);
                    cmd.ExecuteNonQuery();
                }
                AppState.Quotes.MarkApproved(q.Id);
                v.Refresh();
                var firstSent = DateOnly.FromDateTime(DateTime.Now.AddDays(-3)).ToString("dd/MM/yyyy");
                if (ListRowCellText(v, q.Code, 5) != firstSent)
                    throw new InvalidOperationException($"Bao gia Duyet phai hien ngay gui lan dau {firstSent} o cot Ngay gui, hien tai: {ListRowCellText(v, q.Code, 5)} (N6).");
                _ = g;
            });
            // N7 (V2-13): cot pipeline trong (0 thương vụ) hiện đúng chữ "Kéo thương vụ
            // vào đây." ngay dưới dòng đếm; cột có thẻ thì không hiện dòng này.
            Check("QuotesView pipeline cot trong hien 'Kéo thương vụ vào đây.' (N7)", () =>
            {
                var v = new QuotesView();
                v.Refresh();
                var pipelineBtn = FindByName<Button>(v, "PipelineModeButton")
                    ?? throw new InvalidOperationException("S11 thieu nut PipelineModeButton.");
                pipelineBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var columns = FindAll<Border>(v, b => b.Tag is DealStage);
                if (columns.Count != 5)
                    throw new InvalidOperationException($"Pipeline phai co 5 cot, hien tai: {columns.Count} (N7).");
                var emptyCount = 0;
                foreach (var col in columns)
                {
                    var cards = FindAll<Border>(col, b => b.Tag is long);
                    var hints = FindAll<TextBlock>(col, tb => tb.Text == "Kéo thương vụ vào đây.");
                    if (cards.Count == 0)
                    {
                        emptyCount++;
                        if (hints.Count != 1)
                            throw new InvalidOperationException($"Cot trong {(DealStage)col.Tag!} phai co dung 1 dong 'Kéo thương vụ vào đây.', hien tai: {hints.Count} (N7).");
                        var stack = ((ScrollViewer)col.Child).Content as StackPanel
                            ?? throw new InvalidOperationException("Cot pipeline thieu StackPanel.");
                        if (stack.Children.Count < 3 || stack.Children[2] is not TextBlock hint || hint.Text != "Kéo thương vụ vào đây.")
                            throw new InvalidOperationException("Dong 'Kéo thương vụ vào đây.' phai nam ngay duoi dong dem (N7).");
                        if (hint.FontSize != 13)
                            throw new InvalidOperationException("Dong 'Kéo thương vụ vào đây.' phai co 13px (N7).");
                    }
                    else if (hints.Count != 0)
                    {
                        throw new InvalidOperationException($"Cot {(DealStage)col.Tag!} co the thi khong duoc hien dong 'Kéo thương vụ vào đây.' (N7).");
                    }
                }
                if (emptyCount == 0)
                    throw new InvalidOperationException("Can it nhat 1 cot trong de kiem N7.");
            });
            Check("QuoteEditView khoi tao + Refresh voi bao gia Nhap (S12)", () =>
            {
                var q = AppState.Quotes.ListQuotes(QuoteFilter.Default).First(x => x.Status == QuoteStatus.Nhap);
                var v = new QuoteEditView();
                v.Refresh(q.Id);
                if (v.Content is null) throw new InvalidOperationException("QuoteEditView rong sau Refresh.");
            });
            // N8 (V2-13): nut ↑ dong dau va nut ↓ dong cuoi trong moi nhom phai mo di
            // (disabled); cac nut giua van bat. Quyet Giam doc: giu nut ↑/↓, khong keo-tha.
            Check("QuoteEditView S12 nut len/xuong mo o dau/cuoi nhom (N8)", () =>
            {
                var q = AppState.Quotes.CreateQuote("Khách đổi thứ tự", "0900000003", "Hà Nội", "Nhà đổi thứ tự");
                var g = AppState.Quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
                AppState.Quotes.AddItem(q.Id, g.Id, "Hạng mục 1", 1, "cái", 1_000_000, QuoteItemType.VatLieu);
                AppState.Quotes.AddItem(q.Id, g.Id, "Hạng mục 2", 1, "cái", 2_000_000, QuoteItemType.VatLieu);
                AppState.Quotes.AddItem(q.Id, g.Id, "Hạng mục 3", 1, "cái", 3_000_000, QuoteItemType.VatLieu);
                var v = new QuoteEditView();
                v.Refresh(q.Id);
                var ups = FindAll<Button>(v, b => b.Content as string == "↑");
                var downs = FindAll<Button>(v, b => b.Content as string == "↓");
                if (ups.Count != 3 || downs.Count != 3)
                    throw new InvalidOperationException($"Can dung 3 nut ↑ + 3 nut ↓ (3 hang muc), hien tai: {ups.Count} ↑ / {downs.Count} ↓ (N8).");
                if (ups[0].IsEnabled)
                    throw new InvalidOperationException("Nut ↑ dong dau phai mo di (N8).");
                if (!ups[1].IsEnabled || !ups[2].IsEnabled)
                    throw new InvalidOperationException("Nut ↑ cac dong giua/cuoi phai bat (N8).");
                if (downs[2].IsEnabled)
                    throw new InvalidOperationException("Nut ↓ dong cuoi phai mo di (N8).");
                if (!downs[0].IsEnabled || !downs[1].IsEnabled)
                    throw new InvalidOperationException("Nut ↓ cac dong dau/giua phai bat (N8).");
            });
            Check("BomView khoi tao + Refresh voi bao gia that (S13)", () =>
            {
                var q = AppState.Quotes.ListQuotes(QuoteFilter.Default).First(x => x.Status == QuoteStatus.Nhap);
                var v = new BomView();
                v.Refresh(q.Id);
                if (v.Content is null) throw new InvalidOperationException("BomView rong sau Refresh.");
            });
            // N9 (V2-13): S13 "＋ Thêm vật tư mới…" — mục thêm mới ở cuối ô chọn; chọn thì mở
            // MaterialDialog; lưu xong nạp lại ô chọn + chọn sẵn vật tư vừa thêm, ở yên S13
            // (ô số lượng vẫn giữ nguyên — không Refresh lại toàn màn); hủy thì về lựa chọn cũ.
            Check("BomView S13 '＋ Thêm vật tư mới…' mo MaterialDialog (N9)", () =>
            {
                var q = AppState.Quotes.CreateQuote("Khách BOM mới", "0900000004", "Hà Nội", "Nhà BOM mới");
                var g = AppState.Quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
                AppState.Quotes.AddItem(q.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
                AppState.Inventory.AddMaterial("GO-SOI", "Gỗ sồi", "m3", MaterialGroup.Go, 10, 2, 1);
                var v = new BomView();
                v.Refresh(q.Id);
                var matBox = FindByName<ComboBox>(v, "MatBox")
                    ?? throw new InvalidOperationException("S13 thieu o chon vat tu MatBox (N9).");
                var items = matBox.Items.OfType<ComboBoxItem>().ToList();
                var addItem = items[^1];
                if (addItem.Content as string != "＋ Thêm vật tư mới…" || addItem.Tag is not null)
                    throw new InvalidOperationException("Muc cuoi o chon vat tu phai la '＋ Thêm vật tư mới…' (N9).");
                var qtyBox = FindAll<TextBox>(v, tb => tb.Width == 90).SingleOrDefault()
                    ?? throw new InvalidOperationException("S13 thieu o so luong.");
                qtyBox.Text = "7";
                var driver = DriveMaterialDialog("VLT-N9", "Vật tư mới N9", save: true);
                matBox.SelectedIndex = matBox.Items.Count - 1;
                driver.GetAwaiter().GetResult();
                var afterSave = matBox.Items.OfType<ComboBoxItem>().ToList();
                var saved = afterSave.FirstOrDefault(i => i.Content as string == "VLT-N9 — Vật tư mới N9 (cái)");
                if (saved is null)
                    throw new InvalidOperationException("Luu xong, o chon vat tu phai co vat tu vua them (N9).");
                if (matBox.SelectedItem != saved)
                    throw new InvalidOperationException("Luu xong, o chon phai chon san vat tu vua them (N9).");
                if (qtyBox.Text != "7")
                    throw new InvalidOperationException("Luu xong phai o yen S13 — o so luong khong duoc reset (N9).");
                var driver2 = DriveMaterialDialog("", "", save: false);
                matBox.SelectedIndex = matBox.Items.Count - 1;
                driver2.GetAwaiter().GetResult();
                if (matBox.SelectedItem != saved)
                    throw new InvalidOperationException("Huy hop thi o chon phai ve lua chon truoc do (N9).");
            });
            Check("ContractsView khoi tao + Refresh voi hop dong that (S14)", () =>
            {
                var q = AppState.Quotes.ListQuotes(QuoteFilter.Default).First(x => x.Status == QuoteStatus.Nhap);
                AppState.Quotes.SendQuote(q.Id);
                AppState.Quotes.MarkApproved(q.Id);
                var c = AppState.Contracts.CreateContract(q.Id);
                var v = new ContractsView();
                v.Refresh();
                if (v.Content is null) throw new InvalidOperationException("ContractsView rong sau Refresh.");
                v.Refresh(c.Id);
                if (v.Content is null) throw new InvalidOperationException("ContractsView rong sau Refresh chi tiet.");
            });
            // F1: S12 nhóm (1) hiện lịch sử đổi trạng thái + thông tin công ty.
            Check("QuoteEditView hien lich su doi trang thai + thong tin cong ty trong nhom (1) (S12, F1)", () =>
            {
                var svc = AppState.Tasks;
                var origName = svc.Settings.CompanyName;
                var origAddr = svc.Settings.CompanyAddress;
                var origContact = svc.Settings.CompanyContact;
                try
                {
                    // Nhánh trống: chưa nhập thông tin công ty, báo giá mới tạo chưa có lịch sử.
                    svc.Settings.CompanyName = "";
                    svc.Settings.CompanyAddress = "";
                    svc.Settings.CompanyContact = "";
                    svc.SaveSettings(svc.Settings);
                    var q = AppState.Quotes.CreateQuote("Khách F1", "0900000002", "Hà Nội", "Nhà F1");
                    var g = AppState.Quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
                    AppState.Quotes.AddItem(q.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
                    var v = new QuoteEditView();
                    v.Refresh(q.Id);
                    var text = AllText(v);
                    if (!text.Contains("Chưa nhập thông tin công ty — vào Cài đặt")) throw new InvalidOperationException("Thieu cau bao trong thong tin cong ty khi chua nhap.");
                    if (!text.Contains("Chưa có lần đổi trạng thái nào.")) throw new InvalidOperationException("Thieu cau lich su trong khi bao gia moi tao.");
                    // Nhánh có dữ liệu: nhập thông tin công ty + tạo lịch sử gửi/thu hồi/gửi lại.
                    svc.Settings.CompanyName = "Công ty WPF Test";
                    svc.Settings.CompanyAddress = "123 Đường Test";
                    svc.Settings.CompanyContact = "0900000001";
                    svc.SaveSettings(svc.Settings);
                    AppState.Quotes.SendQuote(q.Id);
                    AppState.Quotes.RecallQuote(q.Id, "Sửa lại hạng mục");
                    AppState.Quotes.SendQuote(q.Id);
                    v.Refresh(q.Id);
                    text = AllText(v);
                    if (!text.Contains("Công ty WPF Test")) throw new InvalidOperationException("Thieu ten cong ty.");
                    if (!text.Contains("123 Đường Test")) throw new InvalidOperationException("Thieu dia chi cong ty.");
                    if (!text.Contains("Lịch sử đổi trạng thái")) throw new InvalidOperationException("Thieu tieu de lich su.");
                    if (!text.Contains("Nháp → Đã gửi")) throw new InvalidOperationException("Thieu dong lich su gui.");
                    if (!text.Contains("Đã gửi → Nháp")) throw new InvalidOperationException("Thieu dong lich su thu hoi.");
                    if (!text.Contains("Sửa lại hạng mục")) throw new InvalidOperationException("Thieu ly do thu hoi trong lich su.");
                }
                finally
                {
                    svc.Settings.CompanyName = origName;
                    svc.Settings.CompanyAddress = origAddr;
                    svc.Settings.CompanyContact = origContact;
                    svc.SaveSettings(svc.Settings);
                }
            });
            // F2: S14 hiện đúng số đợt 1/2, không lệch +1.
            Check("ContractsView hien dung so dot 1/2, khong lech +1 (S14, F2)", () =>
            {
                var q = AppState.Quotes.CreateQuote("Khách F2", "0900000003", "Hà Nội", "Nhà F2");
                var g = AppState.Quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
                AppState.Quotes.AddItem(q.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
                AppState.Quotes.SendQuote(q.Id);
                AppState.Quotes.MarkApproved(q.Id);
                var c = AppState.Contracts.CreateContract(q.Id);
                var v = new ContractsView();
                v.Refresh();
                v.Refresh(c.Id);
                var text = AllText(v);
                if (!text.Contains("Đợt 1:") || !text.Contains("Đợt 2:")) throw new InvalidOperationException("Thieu dong dot 1/2.");
                if (text.Contains("Đợt 3:")) throw new InvalidOperationException("Van con 'Đợt 3:' — lech +1 chua sua het.");
                // Ký hợp đồng → nút chính phải là "Ghi nhận đã thu (đợt 1)".
                _ = AppState.Contracts.MarkSigned(c.Id, DateOnly.FromDateTime(DateTime.Today));
                v.Refresh(c.Id);
                text = AllText(v);
                if (!text.Contains("Ghi nhận đã thu (đợt 1)")) throw new InvalidOperationException("Nut chinh sau khi ky phai la dot 1.");
                if (text.Contains("Ghi nhận đã thu (đợt 2)")) throw new InvalidOperationException("Nut chinh lech +1.");
                // Tiêu đề hộp thu tiền.
                var inst = AppState.Contracts.ListInstallments(c.Id)[0];
                var dlg = new PaymentDialog(inst);
                if (!dlg.Title.Contains("đợt 1")) throw new InvalidOperationException("Tieu de hop thu tien phai la dot 1.");
            });
            Check("GanttView khoi tao + Refresh voi du an that (S15)", () =>
            {
                var v = new GanttView();
                v.Refresh();
                if (v.Content is null) throw new InvalidOperationException("GanttView rong sau Refresh.");
            });
            // N10 (V2-13): hộp xác nhận "Cập nhật baseline" — đúng chữ thiết kế, 2 nút
            // [Hủy] [Chốt lại] ("Chốt lại" Primary, "Hủy" Secondary), focus mặc định Hủy, Esc = Hủy.
            Check("Hop xac nhan baseline dung chu + nut + focus Huy (N10)", () =>
            {
                var dlg = new BaselineConfirmDialog();
                if (dlg.Title != "Cập nhật baseline")
                    throw new InvalidOperationException("Hop baseline phai co tieu de 'Cập nhật baseline' (N10).");
                var body = FindAll<TextBlock>(dlg, tb => tb.Text == "Chốt lại sẽ thay baseline cũ — các so sánh trước đây mất hiệu lực.");
                if (body.Count != 1)
                    throw new InvalidOperationException("Hop baseline phai co dung noi dung thiet ke (N10).");
                var cancel = FindAll<Button>(dlg, b => b.Content as string == "Hủy").SingleOrDefault()
                    ?? throw new InvalidOperationException("Hop baseline thieu nut Huy (N10).");
                var confirm = FindAll<Button>(dlg, b => b.Content as string == "Chốt lại").SingleOrDefault()
                    ?? throw new InvalidOperationException("Hop baseline thieu nut Chot lai (N10).");
                if (cancel.Style != (Style)Application.Current.Resources["SecondaryButton"])
                    throw new InvalidOperationException("Nut Huy phai dung SecondaryButton (N10).");
                if (confirm.Style != (Style)Application.Current.Resources["PrimaryButton"])
                    throw new InvalidOperationException("Nut Chot lai phai dung PrimaryButton (N10).");
                if (!cancel.IsCancel)
                    throw new InvalidOperationException("Nut Huy phai la IsCancel de Esc = Huy (N10).");
                if (FocusManager.GetFocusedElement(dlg) != cancel)
                    throw new InvalidOperationException("Focus mac dinh phai o nut Huy (N10).");
            });
            // Polish S7 (viec 72): tom tat + M-1 + focus/TabIndex + truc 13px + responsive.
            // Du lieu: hoan thanh 1 viec (BĐ3 co 1 tuan) + cho viec cho nghiem thu lui 5 ngay
            // (DaysWaiting > 3 nen TooLong — BĐ4 co dong "quá 3 ngày"). Chay sau check
            // TodayFor o tren (da xong) nen doi trang thai o day khong anh huong check cu.
            Check("DashboardView S7 polish: tom tat + M-1 + H-1 + focus/TabIndex + truc 13px + responsive", () =>
            {
                svc.ForceStatus(todayTask.Id, WorkTaskStatus.HoanThanh);
                using (var cmd = db.Conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE Tasks SET UpdatedAtUtc = datetime('now', '-5 days') WHERE Id = $id";
                    cmd.Parameters.AddWithValue("$id", waiting.Id);
                    cmd.ExecuteNonQuery();
                }
                var v = new DashboardView();
                v.Refresh();
                if (v.Content is null) throw new InvalidOperationException("DashboardView rong sau Refresh.");
                var text = AllText(v);
                // M-4: 6 dong tom tat mang so chinh (cau hoi van giu lam mo ta).
                if (!text.Contains("Mở 3 việc — nhiều nhất Mới (2)")) throw new InvalidOperationException("Thieu tom tat BĐ1.");
                if (!text.Contains("Quá hạn 1 việc — nhiều nhất Quản lý (1)")) throw new InvalidOperationException("Thieu tom tat BĐ2.");
                if (!text.Contains("Xong 1 việc trong") || !text.Contains("tuần cao nhất 1")) throw new InvalidOperationException("Thieu tom tat BĐ3.");
                if (!text.Contains("Chờ lâu nhất")) throw new InvalidOperationException("Thieu tom tat BĐ4.");
                if (!text.Contains("Tiến độ trung bình") || !text.Contains("dự án có việc quá hạn")) throw new InvalidOperationException("Thieu tom tat BĐ5.");
                if (!text.Contains("Đề xuất 0")) throw new InvalidOperationException("Thieu tom tat BĐ6.");
                // M-1: dong cho qua 3 ngay co them chu, khong chi khac mau.
                if (!text.Contains("quá 3 ngày")) throw new InvalidOperationException("Thieu dau hieu 'quá 3 ngày' (M-1).");
                // H-1: chu do "Quá hạn" dung RedText #F87171, khong con Run nao dung Red #EF4444.
                var redText = (SolidColorBrush)Application.Current.Resources["RedText"];
                var red = (SolidColorBrush)Application.Current.Resources["Red"];
                var foundRedText = false;
                void WalkRuns(DependencyObject d)
                {
                    if (d is TextBlock tb)
                        foreach (var run in tb.Inlines.OfType<Run>())
                        {
                            if (run.Foreground is not SolidColorBrush b) continue;
                            if (b.Color == red.Color) throw new InvalidOperationException("Van con chu dung Red #EF4444 (H-1).");
                            if (b.Color == redText.Color) foundRedText = true;
                        }
                    foreach (var child in LogicalTreeHelper.GetChildren(d))
                        if (child is DependencyObject dep) WalkRuns(dep);
                }
                WalkRuns(v);
                if (!foundRedText) throw new InvalidOperationException("Khong thay chu do RedText #F87171 (H-1).");
                // H-2 + ChartCard: 6 the dung style, focusable, vong focus tim, TabIndex dung thu tu doc.
                var chartCard = (Style)v.Resources["ChartCard"];
                var purpleFocus = Application.Current.Resources["PurpleFocusVisual"];
                var cardNames = new[] { "Card1", "Card2", "Card3", "Card4", "Card5", "Card6" };
                var cardTabs = new[] { 10, 11, 12, 13, 19, 25 };
                for (var i = 0; i < cardNames.Length; i++)
                {
                    var card = FindByName<Border>(v, cardNames[i])
                        ?? throw new InvalidOperationException($"Khong tim thay {cardNames[i]}.");
                    if (card.Style != chartCard) throw new InvalidOperationException($"{cardNames[i]} khong dung style ChartCard.");
                    if (!card.Focusable) throw new InvalidOperationException($"{cardNames[i]} khong Focusable (H-2).");
                    if (card.FocusVisualStyle != purpleFocus) throw new InvalidOperationException($"{cardNames[i]} thieu vong focus tim.");
                    if (KeyboardNavigation.GetTabIndex(card) != cardTabs[i])
                        throw new InvalidOperationException($"{cardNames[i]} TabIndex sai (can {cardTabs[i]}).");
                }
                // PlotView trong the khong phai diem dung Tab (the moi la diem dung).
                void WalkPlots(DependencyObject d)
                {
                    if (d is PlotView pv && pv.Focusable)
                        throw new InvalidOperationException($"PlotView {pv.Name} van Focusable — Tab se dung 2 lan.");
                    foreach (var child in LogicalTreeHelper.GetChildren(d))
                        if (child is DependencyObject dep) WalkPlots(dep);
                }
                WalkPlots(v);
                // Dong BĐ4/BĐ5 nhan focus, TabIndex 14 / 20.
                var waitingPanel = FindByName<StackPanel>(v, "WaitingPanel")
                    ?? throw new InvalidOperationException("Khong tim thay WaitingPanel.");
                var waitingRows = waitingPanel.Children.OfType<Border>().Where(b => b.Focusable).ToList();
                if (waitingRows.Count != 1) throw new InvalidOperationException($"BĐ4 can 1 dong focusable, thay {waitingRows.Count}.");
                if (KeyboardNavigation.GetTabIndex(waitingRows[0]) != 14) throw new InvalidOperationException("Dong BĐ4 TabIndex phai la 14.");
                var projectPanel = FindByName<StackPanel>(v, "ProjectPanel")
                    ?? throw new InvalidOperationException("Khong tim thay ProjectPanel.");
                var projectRows = projectPanel.Children.OfType<Border>().Where(b => b.Focusable).ToList();
                if (projectRows.Count != 1) throw new InvalidOperationException($"BĐ5 can 1 dong focusable, thay {projectRows.Count}.");
                if (KeyboardNavigation.GetTabIndex(projectRows[0]) != 20) throw new InvalidOperationException("Dong BĐ5 TabIndex phai la 20.");
                // M-2: nhan truc 13px, nhan danh muc chi con ten (khong con " — so").
                var plot1 = FindByName<PlotView>(v, "Plot1")
                    ?? throw new InvalidOperationException("Khong tim thay Plot1.");
                var model1 = plot1.Model ?? throw new InvalidOperationException("Plot1 chua co Model.");
                var cat = model1.Axes.OfType<CategoryAxis>().First();
                if (cat.FontSize != 13) throw new InvalidOperationException($"Nhan truc danh muc {cat.FontSize}px, can 13px (M-2).");
                if (cat.Labels.Any(l => l.Contains('—'))) throw new InvalidOperationException("Nhan danh muc van chua so (M-2).");
                var lin = model1.Axes.OfType<LinearAxis>().First();
                if (lin.FontSize != 13) throw new InvalidOperationException($"Nhan truc so {lin.FontSize}px, can 13px (M-2).");
                // M-3: duoi ~900px luoi 1 cot x 6 hang; tren thi 2 cot x 3 hang, dung thu tu BĐ1–BĐ6.
                v.ApplyResponsiveLayout(800);
                var grid = FindByName<Grid>(v, "ChartGrid")
                    ?? throw new InvalidOperationException("Khong tim thay ChartGrid.");
                if (grid.ColumnDefinitions.Count != 1 || grid.RowDefinitions.Count != 6)
                    throw new InvalidOperationException("800px: luoi phai 1 cot x 6 hang (M-3).");
                var card6 = FindByName<Border>(v, "Card6")!;
                if (Grid.GetRow(card6) != 5 || Grid.GetColumn(card6) != 0)
                    throw new InvalidOperationException("800px: BĐ6 phai o hang 6, cot 1 (M-3).");
                v.ApplyResponsiveLayout(1200);
                if (grid.ColumnDefinitions.Count != 2 || grid.RowDefinitions.Count != 3)
                    throw new InvalidOperationException("1200px: luoi phai 2 cot x 3 hang (M-3).");
                var card2 = FindByName<Border>(v, "Card2")!;
                if (Grid.GetRow(card2) != 0 || Grid.GetColumn(card2) != 1)
                    throw new InvalidOperationException("1200px: BĐ2 phai o hang 1, cot 2 (M-3).");
                if (Grid.GetRow(card6) != 2 || Grid.GetColumn(card6) != 1)
                    throw new InvalidOperationException("1200px: BĐ6 phai o hang 3, cot 2 (M-3).");
            });
            // H-2 + M-6: Enter/Space drill-down dung man da loc; nhan chuot doi mau nen/vien.
            Check("DashboardView S7: Tab/Enter/Space drill-down + trang thai nhan (H-2, M-6)", () =>
            {
                var w = new MainWindow();
                w.Show("Dashboard");
                // Mo cua so THAT: MainWindow.Show(string) chi doi man hinh, khong mo cua
                // so nen chua co HWND/PresentationSource — KeyEventArgs bat buoc source
                // khac null (loi run #27: PressKey nem "Khong co PresentationSource").
                // Runner mo duoc app that 15 giay o buoc Verify nen Show() chay duoc.
                w.Show();
                try
                {
                var view = FindFirst<DashboardView>(w)
                    ?? throw new InvalidOperationException("Khong tim thay DashboardView trong MainWindow.");
                var host = FindByName<ContentControl>(w, "MainContent")
                    ?? throw new InvalidOperationException("Khong tim thay MainContent.");
                var card1 = FindByName<Border>(view, "Card1")!;
                PressKey(card1, Key.Return);
                if (host.Content is not TaskListView)
                    throw new InvalidOperationException("Enter tren BĐ1 phai sang Danh sach viec (H-2).");
                var card6 = FindByName<Border>(view, "Card6")!;
                PressKey(card6, Key.Space);
                if (host.Content is not InventoryView)
                    throw new InvalidOperationException("Space tren BĐ6 phai sang Kho (H-2).");
                var waitingPanel = FindByName<StackPanel>(view, "WaitingPanel")!;
                var waitingRow = waitingPanel.Children.OfType<Border>().First(b => b.Focusable);
                PressKey(waitingRow, Key.Return);
                if (host.Content is not TaskDetailView)
                    throw new InvalidOperationException("Enter tren dong BĐ4 phai sang Chi tiet viec (H-2).");
                var projectPanel = FindByName<StackPanel>(view, "ProjectPanel")!;
                var projectRow = projectPanel.Children.OfType<Border>().First(b => b.Focusable);
                PressKey(projectRow, Key.Return);
                if (host.Content is not ProjectOverviewView)
                    throw new InvalidOperationException("Enter tren dong BĐ5 phai sang Du an (H-2).");
                // M-6: nhan chuot xuong — nen #0F1117 + vien #3A415A; tha ra — tro ve nen the.
                var appBg = (SolidColorBrush)Application.Current.Resources["AppBg"];
                var cardBg = (SolidColorBrush)Application.Current.Resources["CardBg"];
                PressMouse(card1, UIElement.MouseLeftButtonDownEvent);
                if (((SolidColorBrush)card1.Background).Color != appBg.Color)
                    throw new InvalidOperationException("Nhan the phai doi nen sang #0F1117 (M-6).");
                if (((SolidColorBrush)card1.BorderBrush).Color != Color.FromRgb(0x3A, 0x41, 0x5A))
                    throw new InvalidOperationException("Nhan the phai doi vien sang #3A415A (M-6).");
                PressMouse(card1, UIElement.MouseLeftButtonUpEvent);
                if (((SolidColorBrush)card1.Background).Color != cardBg.Color)
                    throw new InvalidOperationException("Tha chuot phai tra nen ve #1E222D (M-6).");
                }
                finally
                {
                    w.Close();
                }
            });
            _ = upcoming; // đã dùng để kiểm TodayFor ở trên (upc.Count == 2).
        }
        finally
        {
            try { Directory.Delete(tmp, true); } catch { /* bỏ qua khi dọn DB tạm */ }
        }
    }
}
