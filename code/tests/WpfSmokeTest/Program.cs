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
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
        // Chó canh MessageBox (run #35): ViewHelper.Run bắt mọi lỗi rồi hiện hộp
        // thoại modal — nếu hộp mở ra trong lúc driver đang bấm nút thì cả driver
        // lẫn luồng chính đều kẹt (không in được FAIL). Chó canh chạy trên luồng
        // riêng, cứ 500ms lại đóng hộp thoại Win32 nào có tiêu đề "Task Tracker Pro"
        // (lớp #32770 — hộp WPF không dùng lớp này nên không bị đóng nhầm). Hộp bị
        // đóng thì thao tác lỗi đó FAIL gọn ở assert sau, không treo.
        var watchdogCts = new CancellationTokenSource();
        _ = Task.Run(() => WatchMessageBoxes(watchdogCts.Token));
        t.Start();
        // Lưới an toàn CI (run #31): nếu luồng test kẹt (vd. ShowDialog không ai
        // đóng) thì fail nhanh sau 5 phút thay vì để job treo tới timeout 15 phút
        // của GitHub — xem check PASS cuối cùng in ra để biết check nào kẹt.
        if (!t.Join(TimeSpan.FromMinutes(5)))
        {
            Console.WriteLine("WPF SMOKE TEST: TIMEOUT sau 5 phut — luong test ket.");
            Environment.Exit(1);
        }
        watchdogCts.Cancel();
        Console.WriteLine(_failures == 0
            ? $"WPF SMOKE TEST: TAT CA PASS ({_checks} check)"
            : $"WPF SMOKE TEST: {_failures}/{_checks} FAIL");
        return _failures == 0 ? 0 : 1;
    }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowW(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    /// <summary>Chó canh MessageBox: đóng hộp thoại Win32 "Task Tracker Pro"
    /// (ViewHelper.Run hiện khi thao tác lỗi) để test FAIL gọn thay vì treo.
    /// Chỉ đóng lớp #32770 nên cửa sổ WPF (kể cả MainWindow cùng tiêu đề) không
    /// bị chạm tới. Ghi log mỗi lần đóng để biết thao tác nào đã lỗi.</summary>
    private static void WatchMessageBoxes(CancellationToken token)
    {
        const uint WM_CLOSE = 0x0010;
        while (!token.IsCancellationRequested)
        {
            try
            {
                var h = FindWindowW("#32770", "Task Tracker Pro");
                if (h != IntPtr.Zero)
                {
                    Console.WriteLine("[watchdog] Dong hop thoai MessageBox 'Task Tracker Pro' (loi da bi ViewHelper.Run bat).");
                    PostMessageW(h, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                }
            }
            catch { }
            Thread.Sleep(500);
        }
    }

    private static void Check(string name, Action body)
    {
        _checks++;
        // In check nào đang chạy: nếu test treo thì log dừng ở dòng START này
        // (không có PASS/FAIL tương ứng) — biết ngay check nào kẹt (run #35).
        Console.WriteLine($"START: {name}");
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

    /// <summary>V2-15 T13: nút chỉ tính là "nhìn thấy" khi chính nó và mọi tổ tiên
    /// trong cây logic đều Visible (nút trong panel Collapsed không tính — VD nút
    /// "+ Tạo nhóm Zalo" trong GroupEmptyPanel khi đã có nhóm).</summary>
    private static bool IsEffectivelyVisible(DependencyObject d)
    {
        var cur = d;
        while (cur is not null)
        {
            if (cur is UIElement el && el.Visibility != Visibility.Visible) return false;
            cur = LogicalTreeHelper.GetParent(cur);
        }
        return true;
    }

    /// <summary>Đóng hộp ĐÃ LÁI theo đúng instance (fix8 — thay CloseOpenWindows).
    /// Bấm nút đóng theo tên (BeginInvoke, như ClickClose); nếu nút thiếu thì đóng
    /// cưỡng bức đúng instance này. Sau đó CHỜ sự kiện Closed của đúng instance đó
    /// (tối đa 10s) trước khi trả về — không để lệnh đóng nào tồn đọng sang lần mở sau.
    ///
    /// Vì sao CloseOpenWindows cũ gây treo (run #37/#38): nó là BeginInvoke bắn-quên,
    /// đóng MỌI cửa sổ đúng kiểu, không chờ hoàn thành. Sau khi bấm Lưu, hộp đóng bằng
    /// DialogResult nên vòng dispatcher lồng nhau thoát TRƯỚC khi lệnh đóng cưỡng bức
    /// kịp chạy → lệnh tồn đọng sang lần mở sau, đóng NHẦM hộp vừa mở → ShowDialog trả
    /// về → luồng chính kẹt ở GetResult() không còn vòng lồng nào bơm → driver treo.
    /// Đóng theo instance thì lệnh tồn đọng (nếu có) cũng chỉ chạm đúng hộp đã đóng
    /// rồi, không bao giờ chạm hộp của lần mở sau.
    ///
    /// Chỉ gọi khi hộp chắc chắn còn mở (đầu finally của driver — hộp chỉ đóng khi
    /// driver bấm nút): lúc đó vòng lồng còn bơm nên Invoke tìm nút trả về ngay.
    /// Invoke đồng bộ SAU KHI hộp đã đóng sẽ kẹt (luồng chính đang chờ driver ở
    /// GetResult mà không bơm dispatcher — run #32), nên nơi nào hộp có thể đã đóng
    /// thì phải kiểm tra cờ Closed trước rồi mới gọi (xem finally của
    /// DriveManageTemplatesDialog). Hết 10s hộp chưa đóng thì xếp thêm 1 lệnh đóng
    /// đúng instance này (để ShowDialog thoát) rồi ném TimeoutException cho check
    /// FAIL gọn thay vì treo.</summary>
    private static void CloseDialog(Window dlg, string buttonContent)
    {
        var closed = new ManualResetEventSlim(false);
        var btn = Application.Current.Dispatcher.Invoke(() =>
        {
            dlg.Closed += (_, _) => closed.Set();
            return FindAll<Button>(dlg, b => b.Content as string == buttonContent).SingleOrDefault();
        });
        Application.Current.Dispatcher.BeginInvoke(new Action(() =>
        {
            // Chỉ bấm/đóng khi hộp còn mở: cú BeginInvoke xếp hàng có thể chạy sau khi
            // hộp đã đóng (lệnh đóng khác chạy trước) — bấm nút trên hộp đã đóng sẽ
            // chạy handler trên dispatcher rồi ném, làm treo/crash test.
            if (!dlg.IsVisible) return;
            if (btn is not null) btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            else
            {
                try { dlg.Close(); } catch { }
            }
        }));
        if (!closed.Wait(TimeSpan.FromSeconds(10)))
        {
            // Hộp vẫn mở (luồng chính còn kẹt trong ShowDialog): xếp thêm 1 lệnh đóng
            // đúng instance này để ShowDialog thoát, rồi mới ném để check FAIL gọn.
            try
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    try { dlg.Close(); } catch { }
                }));
            }
            catch { }
            throw new TimeoutException($"Dong hop {dlg.GetType().Name} khong xong trong 10s.");
        }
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
            var ok = false;
            try
            {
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
                    ok = save;
                });
            }
            finally
            {
                // Đóng đúng hộp đã lái + chờ Closed của nó (fix8): bấm Lưu vật tư/Hủy,
                // nút thiếu thì đóng cưỡng bức đúng instance này. Không dùng
                // CloseOpenWindows bắn-quên theo kiểu — lệnh đóng tồn đọng của nó đã
                // đóng nhầm hộp lần mở sau ở run #37/#38.
                CloseDialog(dlg, ok ? "Lưu vật tư" : "Hủy");
            }
        });
    }

    /// <summary>Lái hộp CreateZaloGroupDialog đang mở trên CI (T2): chọn công trình
    /// theo index (kích SelectionChanged → tự điền tên/khách/SĐT), kiểm tra tự điền
    /// đúng, rồi bấm "Tạo nhóm" hoặc "Hủy". Luôn bấm 1 nút trước khi thoát
    /// (kể cả khi assert lỗi) để luồng chính không kẹt trong ShowDialog.</summary>
    private static Task DriveCreateZaloGroupDialog(int projectIndex, bool save)
    {
        return Task.Run(() =>
        {
            CreateZaloGroupDialog? dlg = null;
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (dlg is null && DateTime.UtcNow < deadline)
            {
                dlg = Application.Current.Dispatcher.Invoke(() =>
                    Application.Current.Windows.OfType<CreateZaloGroupDialog>().FirstOrDefault());
                if (dlg is null) Thread.Sleep(100);
            }
            if (dlg is null) throw new TimeoutException("Khong thay hop CreateZaloGroupDialog mo ra (T2).");
            var ok = false;
            try
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var combo = FindAll<ComboBox>(dlg).Single();
                    combo.SelectedIndex = projectIndex;
                    var boxes = FindAll<TextBox>(dlg);
                    if (boxes.Count < 3) throw new InvalidOperationException("Hop tao nhom thieu o nhap.");
                    if (boxes[0].Text != $"[CT-{DateTime.Now.Year}] Nhà mẫu WPF")
                        throw new InvalidOperationException($"Ten nhom tu dien sai: '{boxes[0].Text}'.");
                    if (boxes[1].Text != "Khách A")
                        throw new InvalidOperationException($"Ten chu dau tu tu dien sai: '{boxes[1].Text}'.");
                    ok = save;
                });
            }
            finally
            {
                // Đóng đúng hộp đã lái + chờ Closed của nó (fix8): bấm "Tạo nhóm"/"Hủy",
                // nút thiếu thì đóng cưỡng bức đúng instance này. Không dùng
                // CloseOpenWindows bắn-quên theo kiểu (xem CloseDialog).
                CloseDialog(dlg, ok ? "Tạo nhóm" : "Hủy");
            }
        });
    }

    /// <summary>Lái hộp AddZaloMemberDialog đang mở trên CI (T2): điền họ tên + SĐT,
    /// chọn vai trò theo index, rồi bấm "Thêm" hoặc "Hủy". Luôn bấm 1 nút trước khi thoát.</summary>
    private static Task DriveAddZaloMemberDialog(string name, int roleIndex, string phone, bool save)
    {
        return Task.Run(() =>
        {
            AddZaloMemberDialog? dlg = null;
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (dlg is null && DateTime.UtcNow < deadline)
            {
                dlg = Application.Current.Dispatcher.Invoke(() =>
                    Application.Current.Windows.OfType<AddZaloMemberDialog>().FirstOrDefault());
                if (dlg is null) Thread.Sleep(100);
            }
            if (dlg is null) throw new TimeoutException("Khong thay hop AddZaloMemberDialog mo ra (T2).");
            var ok = false;
            try
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var boxes = FindAll<TextBox>(dlg);
                    if (boxes.Count < 2) throw new InvalidOperationException("Hop them thanh vien thieu o nhap.");
                    boxes[0].Text = name;
                    boxes[1].Text = phone;
                    var combo = FindAll<ComboBox>(dlg).Single();
                    combo.SelectedIndex = roleIndex;
                    ok = save;
                });
            }
            finally
            {
                // Đóng đúng hộp đã lái + chờ Closed của nó (fix8): bấm Thêm/Hủy,
                // nút thiếu thì đóng cưỡng bức đúng instance này. Không dùng
                // CloseOpenWindows bắn-quên theo kiểu (xem CloseDialog).
                CloseDialog(dlg, ok ? "Thêm" : "Hủy");
            }
        });
    }

    /// <summary>Lái hộp QuickCalcConfirmDialog đang mở trên CI (T5): kiểm tra hộp có
    /// ghi cảnh báo % chung khi expectedWarning khác null, rồi bấm "Tạo phiếu"
    /// hoặc "Hủy". Luôn bấm 1 nút trước khi thoát để luồng chính không kẹt trong ShowDialog.</summary>
    private static Task DriveQuickCalcConfirmDialog(bool confirm, string? expectedWarning = null)
    {
        return Task.Run(() =>
        {
            QuickCalcConfirmDialog? dlg = null;
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (dlg is null && DateTime.UtcNow < deadline)
            {
                dlg = Application.Current.Dispatcher.Invoke(() =>
                    Application.Current.Windows.OfType<QuickCalcConfirmDialog>().FirstOrDefault());
                if (dlg is null) Thread.Sleep(100);
            }
            if (dlg is null) throw new TimeoutException("Khong thay hop QuickCalcConfirmDialog mo ra (T5).");
            var ok = false;
            try
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    if (expectedWarning is not null && !AllText(dlg).Contains(expectedWarning))
                        throw new InvalidOperationException($"Hop xac nhan thieu canh bao % chung: '{expectedWarning}'.");
                    ok = confirm;
                });
            }
            finally
            {
                // Đóng đúng hộp đã lái + chờ Closed của nó (fix8): bấm "Tạo phiếu"/"Hủy",
                // nút thiếu thì đóng cưỡng bức đúng instance này. Không dùng
                // CloseOpenWindows bắn-quên theo kiểu (xem CloseDialog).
                CloseDialog(dlg, ok ? "Tạo phiếu" : "Hủy");
            }
        });
    }

    /// <summary>Lái hộp ManageTemplatesDialog đang mở trên CI (T3) qua 1 lượt đầy đủ:
    /// xóa mẫu đầu → khôi phục mặc định → thêm mẫu mới → sửa tên mẫu mới → đóng hộp.
    /// Luôn đóng hộp trước khi thoát để luồng chính không kẹt trong ShowDialog.</summary>
    private static Task DriveManageTemplatesDialog()
    {
        return Task.Run(() =>
        {
            // Tìm hộp đang mở + đăng ký cờ Closed của đúng instance đó (fix8): cờ này
            // cho finally biết hộp còn mở không mà không cần chạm dispatcher (Invoke
            // sau khi hộp đã đóng sẽ kẹt vì luồng chính đang chờ driver ở GetResult
            // mà không bơm dispatcher — run #32).
            T WaitForWindow<T>(out ManualResetEventSlim closed) where T : Window
            {
                T? w = null;
                var deadline = DateTime.UtcNow.AddSeconds(10);
                while (w is null && DateTime.UtcNow < deadline)
                {
                    w = Application.Current.Dispatcher.Invoke(() =>
                        Application.Current.Windows.OfType<T>().FirstOrDefault());
                    if (w is null) Thread.Sleep(100);
                }
                // Không bao giờ trả null: hết 10s không thấy hộp thì ném lỗi.
                var found = w ?? throw new TimeoutException($"Khong thay hop {typeof(T).Name} mo ra (T3).");
                closed = new ManualResetEventSlim(false);
                var flag = closed;
                Application.Current.Dispatcher.Invoke(() => found.Closed += (_, _) => flag.Set());
                return found;
            }

            void Click(Window dlg, string content)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var btn = FindAll<Button>(dlg, b => b.Content as string == content).SingleOrDefault()
                        ?? throw new InvalidOperationException($"Hop {dlg.GetType().Name} thieu nut '{content}'.");
                    btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                });
            }

            // Bấm nút MỞ HỘP CON (vd. "+ Thêm mẫu mới", "Sửa" mở EditTemplateDialog):
            // BẮT BUỘC BeginInvoke cho cú bấm, KHÔNG dùng Invoke đồng bộ — handler
            // của nút này gọi ShowDialog của hộp con, Invoke đồng bộ sẽ chờ hộp con
            // đóng trong khi chính driver là luồng duy nhất lái hộp con đó → deadlock
            // (run #31 và #34 treo đúng check quản lý mẫu, không in FAIL). Tìm nút thì
            // vẫn Invoke đồng bộ để báo lỗi ngay nếu nút thiếu; chỉ cú bấm là bất đồng bộ.
            void ClickAsync(Window dlg, string content)
            {
                var btn = Application.Current.Dispatcher.Invoke(() =>
                    FindAll<Button>(dlg, b => b.Content as string == content).SingleOrDefault()
                        ?? throw new InvalidOperationException($"Hop {dlg.GetType().Name} thieu nut '{content}'."));
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    // Chỉ bấm khi hộp còn mở (xem chú thích ở CloseDialog).
                    if (dlg.IsVisible) btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }));
            }

            // Bấm nút ĐÓNG HỘP ("Lưu" ở hộp con, "Đóng" ở hộp cha): BẮT BUỘC
            // BeginInvoke cho cú bấm + chờ sự kiện Closed, KHÔNG dùng Invoke đồng bộ
            // — Invoke đồng bộ đóng hộp có thể kẹt khi vòng dispatcher lồng nhau thoát
            // quanh cú bấm (run #37 treo đúng chỗ này ở hộp báo cáo T4, lần Hủy).
            // Chờ bằng Closed event (ManualResetEventSlim) nên không cần gọi dispatcher
            // sau khi hộp đã đóng — không tái hiện deadlock run #32. Hết 10s hộp chưa
            // đóng thì xếp thêm 1 lệnh đóng đúng instance này (để ShowDialog thoát)
            // rồi mới ném TimeoutException để check FAIL gọn thay vì treo (fix8).
            void ClickClose(Window dlg, string content)
            {
                var closed = new ManualResetEventSlim(false);
                var btn = Application.Current.Dispatcher.Invoke(() =>
                {
                    dlg.Closed += (_, _) => closed.Set();
                    return FindAll<Button>(dlg, b => b.Content as string == content).SingleOrDefault()
                        ?? throw new InvalidOperationException($"Hop {dlg.GetType().Name} thieu nut '{content}'.");
                });
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    // Chỉ bấm khi hộp còn mở (xem chú thích ở CloseDialog).
                    if (dlg.IsVisible) btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }));
                if (!closed.Wait(TimeSpan.FromSeconds(10)))
                {
                    try
                    {
                        Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                        {
                            try { dlg.Close(); } catch { }
                        }));
                    }
                    catch { }
                    throw new TimeoutException($"Bam nut '{content}' xong hop {dlg.GetType().Name} khong dong trong 10s.");
                }
            }

            // Instance đã lái + cờ Closed của nó, để finally biết hộp nào còn mở
            // (xem WaitForWindow): hộp con (thêm/sửa mẫu) và hộp cha quản lý mẫu.
            ManageTemplatesDialog? manageRef = null;
            ManualResetEventSlim? manageClosed = null;
            EditTemplateDialog? childRef = null;
            ManualResetEventSlim? childClosed = null;
            try
            {
                var manage = WaitForWindow<ManageTemplatesDialog>(out manageClosed);
                manageRef = manage;
                // Nút "Xóa" phải dùng chữ đỏ #F87171 (RedText) trên nền thẻ, không phải
                // #EF4444 của DangerTextButton (chỉ đạt 4,22:1 — xem App.xaml).
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var delBtn = FindAll<Button>(manage, b => b.Content as string == "Xóa").FirstOrDefault()
                        ?? throw new InvalidOperationException("Hop quan ly mau thieu nut 'Xóa'.");
                    if (delBtn.Foreground is not SolidColorBrush fg || fg.Color.ToString() != "#FFF87171")
                        throw new InvalidOperationException($"Nut 'Xóa' trong hop quan ly mau phai dung chu do #F87171 (RedText), hien tai: {delBtn.Foreground}.");
                });
                // Xóa mẫu đầu tiên trong danh sách.
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var del = FindAll<Button>(manage, b => b.Content as string == "Xóa").FirstOrDefault()
                        ?? throw new InvalidOperationException("Hop quan ly mau thieu nut 'Xóa'.");
                    del.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                });
                if (AppState.Zalo.ListTemplates().Count != 2)
                    throw new InvalidOperationException("Xoa 1 mau xong phai con 2 mau.");
                Click(manage, "Khôi phục mẫu mặc định");
                if (AppState.Zalo.ListTemplates().Count != 3)
                    throw new InvalidOperationException("Khoi phuc xong phai du 3 mau mac dinh.");
                // Thêm mẫu mới qua hộp con — bấm mở hộp con phải dùng ClickAsync
                // (Invoke đồng bộ kẹt trong ShowDialog của hộp con, xem helper trên).
                ClickAsync(manage, "+ Thêm mẫu mới");
                var add = WaitForWindow<EditTemplateDialog>(out childClosed);
                childRef = add;
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var boxes = FindAll<TextBox>(add);
                    if (boxes.Count < 2) throw new InvalidOperationException("Hop them mau thieu o nhap.");
                    boxes[0].Text = "Mẫu test T3";
                    boxes[1].Text = "Nội dung test T3";
                });
                ClickClose(add, "Lưu");
                if (AppState.Zalo.ListTemplates().Count != 4)
                    throw new InvalidOperationException("Them mau moi xong phai co 4 mau.");
                // Sửa tên mẫu vừa thêm — nút "Sửa" mở hộp con nên cú bấm phải
                // BeginInvoke như "+ Thêm mẫu mới" (xem ClickAsync): tìm nút thì
                // Invoke đồng bộ, bấm thì bất đồng bộ.
                var editBtn = Application.Current.Dispatcher.Invoke(() =>
                {
                    var row = FindAll<Border>(manage).FirstOrDefault(b =>
                            FindAll<TextBlock>(b).Any(tb => tb.Text == "Mẫu test T3"))
                        ?? throw new InvalidOperationException("Khong tim thay hang mau 'Mẫu test T3'.");
                    return FindButtonByContent(row, "Sửa")
                        ?? throw new InvalidOperationException("Hang mau thieu nut 'Sửa'.");
                });
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    // Chỉ bấm khi hộp cha còn mở (xem chú thích ở CloseDialog).
                    if (manage.IsVisible) editBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }));
                var editDlg = WaitForWindow<EditTemplateDialog>(out childClosed);
                childRef = editDlg;
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var boxes = FindAll<TextBox>(editDlg);
                    boxes[0].Text = "Mẫu test T3 (sửa)";
                });
                ClickClose(editDlg, "Lưu");
                if (!AppState.Zalo.ListTemplates().Any(t => t.Name == "Mẫu test T3 (sửa)"))
                    throw new InvalidOperationException("Sua xong phai co mau 'Mẫu test T3 (sửa)'.");
                ClickClose(manage, "Đóng");
            }
            finally
            {
                // Đóng hộp con trước rồi mới đóng hộp cha — driver ném lỗi giữa chừng
                // thì luồng chính không kẹt trong ShowDialog mà check chỉ FAIL gọn.
                // Chỉ đóng instance nào cờ Closed chưa đặt (fix8): hộp đã đóng thì
                // luồng chính có thể đang chờ driver ở GetResult mà không bơm
                // dispatcher, Invoke lúc đó sẽ kẹt (run #32). Không dùng
                // CloseOpenWindows bắn-quên theo kiểu — lệnh tồn đọng của nó đã đóng
                // nhầm hộp lần mở sau (run #37/#38).
                if (childRef is not null && childClosed is not null && !childClosed.IsSet) CloseDialog(childRef, "Lưu");
                if (manageRef is not null && manageClosed is not null && !manageClosed.IsSet) CloseDialog(manageRef, "Đóng");
            }
        });
    }

    /// <summary>Lái hộp ProgressReportDialog đang mở trên CI (T4): kiểm tra nội dung
    /// điền sẵn đúng báo cáo của nhóm đang chọn, đổi nhóm thì điền lại theo nhóm
    /// mới, sửa thêm 1 dòng rồi bấm "Lưu vào nhóm" hoặc "Hủy". Luôn bấm 1 nút
    /// trước khi thoát để luồng chính không kẹt trong ShowDialog.</summary>
    private static Task DriveProgressReportDialog(string groupName, string projectName, string appendText, bool save)
    {
        return Task.Run(() =>
        {
            ProgressReportDialog? dlg = null;
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (dlg is null && DateTime.UtcNow < deadline)
            {
                dlg = Application.Current.Dispatcher.Invoke(() =>
                    Application.Current.Windows.OfType<ProgressReportDialog>().FirstOrDefault());
                if (dlg is null) Thread.Sleep(100);
            }
            if (dlg is null) throw new TimeoutException("Khong thay hop ProgressReportDialog mo ra (T4).");
            Console.WriteLine("[trace] T4-report: hop mo, bat dau kiem tra.");
            var ok = false;
            try
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var combo = FindAll<ComboBox>(dlg).Single();
                    if (combo.SelectedItem as string != groupName)
                        throw new InvalidOperationException($"Hop bao cao phai chon nhom '{groupName}', hien tai: '{combo.SelectedItem}'.");
                    var box = FindAll<TextBox>(dlg).Single();
                    if (!box.Text.Contains("📊 [BÁO CÁO TIẾN ĐỘ]") || !box.Text.Contains($"Công trình: {projectName}"))
                        throw new InvalidOperationException("Hop bao cao thieu noi dung dien san dung du lieu that.");
                    if (!box.Text.Contains("Tiến độ trung bình:"))
                        throw new InvalidOperationException("Hop bao cao thieu dong 'Tiến độ trung bình:'.");
                    // Đổi sang nhóm khác thì nội dung điền lại theo nhóm mới, rồi đổi về.
                    if (combo.Items.Count > 1)
                    {
                        var other = combo.SelectedIndex == 0 ? 1 : 0;
                        combo.SelectedIndex = other;
                        var groups = AppState.Zalo.ListGroups();
                        var otherProject = AppState.Tasks.GetProject(groups[other].Group.ProjectId)?.Name ?? "";
                        if (!box.Text.Contains($"Công trình: {otherProject}"))
                            throw new InvalidOperationException("Doi nhom thi noi dung bao cao phai dien lai theo nhom moi.");
                        combo.SelectedIndex = combo.Items.IndexOf(groupName);
                        if (!box.Text.Contains($"Công trình: {projectName}"))
                            throw new InvalidOperationException("Doi ve nhom cu thi noi dung phai dien lai theo nhom cu.");
                    }
                    if (save && appendText.Length > 0) box.Text += appendText;
                    ok = save;
                });
                Console.WriteLine($"[trace] T4-report: kiem tra xong, ok={ok}.");
            }
            finally
            {
                // Đóng đúng hộp đã lái + chờ Closed của nó (fix8) — xem CloseDialog.
                Console.WriteLine("[trace] T4-report: bam nut dong hop.");
                CloseDialog(dlg, ok ? "Lưu vào nhóm" : "Hủy");
                Console.WriteLine("[trace] T4-report: da bam nut, dong hop.");
            }
        });
    }

    /// <summary>Lái hộp PreviewReportDialog đang mở (T11, D3): kiểm tra khung giả
    /// điện thoại đúng 320px, bong bóng chứa ĐÚNG nội dung báo cáo (13px) + tên
    /// người gửi, đủ 2 nút đúng thứ tự J11 — [Sao chép để gửi] trước, [Sửa lại]
    /// sau — rồi bấm "Sửa lại" để quay về hộp soạn. Mẫu DriveProgressReportDialog
    /// (T4): luồng chính kẹt trong ShowDialog, driver chạy trên luồng phụ.
    /// Bấm nút đóng hộp BẮT BUỘC BeginInvoke (run #37) + CloseOpenWindows dự phòng;
    /// finally không bao giờ được ném.</summary>
    private static Task DrivePreviewReportDialog(string expectedText, string expectedSender)
    {
        return Task.Run(() =>
        {
            PreviewReportDialog? dlg = null;
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (dlg is null && DateTime.UtcNow < deadline)
            {
                dlg = Application.Current.Dispatcher.Invoke(() =>
                    Application.Current.Windows.OfType<PreviewReportDialog>().FirstOrDefault());
                if (dlg is null) Thread.Sleep(100);
            }
            if (dlg is null) throw new TimeoutException("Khong thay hop PreviewReportDialog mo ra (T11).");
            // Đăng ký chờ sự kiện Closed của ĐÚNG hộp đã lái ngay khi tìm thấy
            // (lúc hộp còn mở, vòng dispatcher đang bơm nên Invoke an toàn).
            var closed = new ManualResetEventSlim(false);
            Application.Current.Dispatcher.Invoke(() => { dlg.Closed += (_, _) => closed.Set(); });
            try
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    if (dlg.Title != "Xem trước báo cáo")
                        throw new InvalidOperationException($"Hop xem truoc phai co tieu de 'Xem trước báo cáo', hien tai: '{dlg.Title}'.");
                    if (FindAll<Border>(dlg, b => b.Width == 320).SingleOrDefault() is null)
                        throw new InvalidOperationException("Hop xem truoc thieu khung gia dien thoai rong 320px (D3).");
                    var bubble = FindAll<TextBlock>(dlg, tb => tb.Text == expectedText).SingleOrDefault()
                        ?? throw new InvalidOperationException("Bong bong trong hop xem truoc phai chua dung noi dung bao cao (D3).");
                    if (bubble.FontSize != 13)
                        throw new InvalidOperationException($"Bong bong bao cao phai co 13px, hien tai: {bubble.FontSize} (D3).");
                    if (FindAll<TextBlock>(dlg, tb => tb.Text == expectedSender).SingleOrDefault() is null)
                        throw new InvalidOperationException($"Hop xem truoc thieu ten nguoi gui '{expectedSender}' (D3).");
                    var buttons = FindAll<Button>(dlg);
                    if (buttons.Count != 2 || buttons[0].Content as string != "Sao chép để gửi" || buttons[1].Content as string != "Sửa lại")
                        throw new InvalidOperationException($"Hop xem truoc phai co dung 2 nut theo J11 [Sao chép để gửi][Sửa lại], hien tai: {string.Join(", ", buttons.Select(b => b.Content as string))}.");
                });
            }
            finally
            {
                // Đóng ĐÚNG hộp đã lái + chờ sự kiện Closed của đúng hộp đó (10s).
                // Bấm "Sửa lại" bằng BeginInvoke (Invoke đồng bộ đóng hộp có thể kẹt
                // khi vòng dispatcher lồng nhau thoát quanh cú bấm — run #37).
                // KHÔNG gọi CloseOpenWindows bắn-quên sau khi đã bấm nút đóng: lệnh
                // đóng tồn đọng sẽ đóng NHẦM hộp mở sau → ShowDialog trả về → luồng
                // chính kẹt ở GetResult() → treo 5 phút (gốc treo T4 run #37 + #38).
                // Chỉ đóng cưỡng bức đúng instance này khi không tìm thấy nút.
                // Hết 10s hộp chưa đóng thì ném TimeoutException để check FAIL gọn
                // thay vì treo.
                var clicked = false;
                try
                {
                    clicked = Application.Current.Dispatcher.Invoke(() =>
                    {
                        var btn = FindAll<Button>(dlg, b => b.Content as string == "Sửa lại").SingleOrDefault();
                        if (btn is null) return false;
                        Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                            btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent))));
                        return true;
                    });
                }
                catch { clicked = false; }
                if (!clicked)
                {
                    try
                    {
                        Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                        {
                            try { dlg.Close(); } catch { }
                        }));
                    }
                    catch { }
                }
                if (!closed.Wait(TimeSpan.FromSeconds(10)))
                    throw new TimeoutException("Hop PreviewReportDialog khong dong trong 10s sau khi bam 'Sửa lại' (T11).");
            }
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
            // V2-14: dịch vụ Zalo Hub — PHẢI gán trước new MainWindow()
            // vì MainWindow tạo sẵn ZaloView và RefreshAll() gọi Refresh() của nó.
            AppState.Zalo = new ZaloService(db, svc);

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
            // T2 (V2-14): sidebar 12 mục, Zalo Hub giữa Hợp đồng và Cài đặt;
            // chỉ Quản lý thấy — Thợ/Giám sát không thấy.
            Check("MainWindow sidebar 12 muc, Zalo Hub giua Hop dong va Cai dat + an voi Tho (T2)", () =>
            {
                var w = new MainWindow();
                var expected = new[] { "Today", "Dashboard", "Kanban", "Gantt", "List", "Projects", "Inventory", "Slips", "Quotes", "Contracts", "ZaloHub", "Settings" };
                var navTags = FindAll<Button>(w)
                    .Select(b => b.Tag as string)
                    .Where(t => t is not null && expected.Contains(t))
                    .ToList();
                if (!navTags.SequenceEqual(expected))
                    throw new InvalidOperationException($"Sidebar sai thu tu/so muc: {string.Join(",", navTags)} (can 12 muc, ZaloHub giua Contracts va Settings).");
                var navZalo = FindAll<Button>(w, b => (b.Tag as string) == "ZaloHub").Single();
                if (navZalo.Visibility != Visibility.Visible)
                    throw new InvalidOperationException("Quan ly phai thay nut Zalo Hub.");
                var tho = svc.AddUser("Thợ A", Role.Tho);
                AppState.SwitchUser(tho);
                if (navZalo.Visibility != Visibility.Collapsed)
                    throw new InvalidOperationException("Tho khong duoc thay nut Zalo Hub.");
                AppState.SwitchUser(admin);
                if (navZalo.Visibility != Visibility.Visible)
                    throw new InvalidOperationException("Doi lai Quan ly thi nut Zalo Hub phai hien lai.");
            });
            // T2 (V2-14): Zalo Hub chưa có nhóm — trạng thái trống + nút tạo nhóm;
            // nút Quét sáng từ T4 (quét được cả khi chưa có nhóm → báo không có việc
            // quá hạn); nút Báo cáo vẫn mờ vì chưa chọn nhóm.
            Check("ZaloView trong: 'Chua co nhom Zalo nao.' + nut tao nhom (T2)", () =>
            {
                var v = new ZaloView();
                v.Refresh();
                if (!AllText(v).Contains("Chưa có nhóm Zalo nào."))
                    throw new InvalidOperationException("Hub trong phai hien 'Chưa có nhóm Zalo nào.'.");
                if (FindButtonByContent(v, "+ Tạo nhóm Zalo") is null)
                    throw new InvalidOperationException("Hub trong thieu nut '+ Tạo nhóm Zalo'.");
                var scan = FindButtonByContent(v, "Quét & Nhắc Việc Quá Hạn")
                    ?? throw new InvalidOperationException("Hub thieu nut Quet & Nhac (T2 dat cho).");
                if (!scan.IsEnabled) throw new InvalidOperationException("Nut Quet & Nhac phai sang o T4.");
                var report = FindButtonByContent(v, "Soạn Báo Cáo Tiến Độ")
                    ?? throw new InvalidOperationException("Khung chat thieu nut Soan Bao Cao Tien Do (T2 dat cho).");
                if (report.IsEnabled) throw new InvalidOperationException("Chua chon nhom thi nut Soan Bao Cao phai mo.");
            });
            // T2 (V2-14): Zalo Hub với nhóm thật — 3 cột, hàng nhóm (tên + huy hiệu TV +
            // tin cuối + giờ cập nhật), bong bóng tin Hệ thống đầu tiên, cột thành viên.
            Check("ZaloView voi nhom that: 3 cot + hang nhom + bong bong he thong (T2)", () =>
            {
                var g = AppState.Zalo.CreateGroup(project.Id, "[CT-2026] Nhà mẫu WPF", "Khách A", "0900000000");
                var v = new ZaloView();
                v.Refresh();
                var text = AllText(v);
                if (!text.Contains("Danh sách Nhóm Zalo (1)")) throw new InvalidOperationException("Cot trai thieu tieu de dem nhom.");
                if (!text.Contains("[CT-2026] Nhà mẫu WPF")) throw new InvalidOperationException("Hang nhom thieu ten nhom.");
                if (!text.Contains("1 TV")) throw new InvalidOperationException("Hang nhom thieu huy hieu '1 TV'.");
                if (!text.Contains("🎉 Nhóm [CT-2026] Nhà mẫu WPF đã được tạo. Soạn tin nhắn ở đây rồi tự gửi bằng Zalo của mình."))
                    throw new InvalidOperationException("Khung chat thieu tin He thong dau tien dung chu.");
                if (!text.Contains("Cập nhật:")) throw new InvalidOperationException("Hang nhom thieu dong 'Cập nhật:'.");
                if (!text.Contains("Thành viên Nhóm (1)")) throw new InvalidOperationException("Cot phai thieu tieu de thanh vien.");
                if (!text.Contains("Đưa nhóm vào Quét & Nhắc: Bật")) throw new InvalidOperationException("Khung chat thieu dong Quet & Nhac: Bat.");
                if (!text.Contains("Mẫu Nhắc việc Nhanh (1 chạm)")) throw new InvalidOperationException("Cot phai thieu khoi mau nhac (T2 dat cho).");
                _ = g;
            });
            // T2 (V2-14): soạn tay — nhập + bấm "Soạn tin" → tin mới State Đã soạn,
            // có nút "Sao chép" + "Đánh dấu đã gửi"; bấm đánh dấu → hiện "✓ Đã gửi bằng Zalo".
            Check("ZaloView soan tay + danh dau da gui (T2)", () =>
            {
                var g = AppState.Zalo.ListGroups().First().Group;
                var v = new ZaloView();
                v.Refresh(g.Id);
                var input = FindByName<TextBox>(v, "InputBox")
                    ?? throw new InvalidOperationException("Khung chat thieu o nhap InputBox.");
                input.Text = "Chào cả nhóm.";
                var compose = FindButtonByContent(v, "Soạn tin")
                    ?? throw new InvalidOperationException("Khung chat thieu nut 'Soạn tin'.");
                if (!compose.IsEnabled) throw new InvalidOperationException("Nhap chu xong nut 'Soạn tin' phai sang.");
                compose.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (!AllText(v).Contains("Chào cả nhóm."))
                    throw new InvalidOperationException("Soan xong tin moi phai hien trong khung chat.");
                var msg = AppState.Zalo.ListMessages(g.Id).Last();
                if (msg.Text != "Chào cả nhóm." || msg.Kind != ZaloMessageKind.Manual || msg.State != ZaloMessageState.Draft)
                    throw new InvalidOperationException("Tin soan tay phai la Kind=Soạn tay, State=Đã soạn.");
                if (FindButtonByContent(v, "Sao chép") is null)
                    throw new InvalidOperationException("Tin da soan thieu nut 'Sao chép'.");
                var mark = FindButtonByContent(v, "Đánh dấu đã gửi")
                    ?? throw new InvalidOperationException("Tin da soan thieu nut 'Đánh dấu đã gửi'.");
                mark.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (!AllText(v).Contains("✓ Đã gửi bằng Zalo"))
                    throw new InvalidOperationException("Danh dau xong phai hien '✓ Đã gửi bằng Zalo'.");
                if (AppState.Zalo.ListMessages(g.Id).Last().State != ZaloMessageState.Sent)
                    throw new InvalidOperationException("Danh dau xong State phai la Đã gửi bằng Zalo.");
            });
            // T2 (V2-14): hộp tạo nhóm — chọn công trình thì tự điền tên/khách/SĐT,
            // lưu xong nhóm mới được chọn trong Hub.
            Check("ZaloView hop tao nhom tu dien + luu xong chon nhom moi (T2)", () =>
            {
                var before = AppState.Zalo.ListGroups().Count;
                var v = new ZaloView();
                v.Refresh();
                var topBtn = FindButtonByContent(v, "+ Tạo Nhóm Zalo Dự Án Mới")
                    ?? throw new InvalidOperationException("Thanh tren Hub thieu nut tao nhom.");
                var driver = DriveCreateZaloGroupDialog(0, save: true);
                topBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                driver.GetAwaiter().GetResult();
                var after = AppState.Zalo.ListGroups();
                if (after.Count != before + 1)
                    throw new InvalidOperationException($"Tao nhom xong phai them 1 nhom ({before} -> {after.Count}).");
                var newest = after[0].Group;
                v.Refresh(newest.Id);
                if (!AllText(v).Contains(newest.Name))
                    throw new InvalidOperationException("Luu xong Hub phai chon nhom moi tao.");
            });
            // T2 (V2-14): thêm thành viên qua hộp — hiện đúng vai trò + SĐT, có tin Hệ thống;
            // bấm "Xóa" thì thành viên biến mất (không hộp xác nhận).
            Check("ZaloView them/xoa thanh vien + tin He thong (T2)", () =>
            {
                var g = AppState.Zalo.ListGroups().First().Group;
                var v = new ZaloView();
                v.Refresh(g.Id);
                var addBtn = FindButtonByContent(v, "+ Thêm")
                    ?? throw new InvalidOperationException("Cot phai thieu nut '+ Thêm' thanh vien.");
                var driver = DriveAddZaloMemberDialog("KTS Lan", 2, "0900000002", save: true);
                addBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                driver.GetAwaiter().GetResult();
                if (!AllText(v).Contains("Thiết kế 3D • 0900000002"))
                    throw new InvalidOperationException("Them xong phai hien thanh vien 'Thiết kế 3D • 0900000002'.");
                if (!AllText(v).Contains("➕ Đã thêm KTS Lan (Thiết kế 3D) vào nhóm dự án."))
                    throw new InvalidOperationException("Them xong phai co tin He thong 'Đã thêm KTS Lan'.");
                // Hàng thành viên là Border chứa trực tiếp 1 Grid (tên + nút Xóa);
                // thẻ phải ngoài cùng cũng chứa "KTS Lan" trong cây con nên phải lọc
                // theo Child là Grid để không bấm nhầm nút Xóa của thành viên khác.
                var row = FindAll<Border>(v).FirstOrDefault(b => b.Child is Grid
                        && FindAll<TextBlock>(b).Any(tb => tb.Text == "KTS Lan"))
                    ?? throw new InvalidOperationException("Khong tim thay hang thanh vien KTS Lan.");
                var del = FindButtonByContent(row, "Xóa")
                    ?? throw new InvalidOperationException("Hang thanh vien thieu nut 'Xóa'.");
                if (del.Foreground is not SolidColorBrush fgDel || fgDel.Color.ToString() != "#FFF87171")
                    throw new InvalidOperationException("Nut 'Xóa' thanh vien phai dung chu do #F87171 (RedText, tieu chi T2).");
                del.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (AllText(v).Contains("Thiết kế 3D • 0900000002"))
                    throw new InvalidOperationException("Xoa xong thanh vien phai bien mat.");
            });
            // T3 (V2-14-3): 3 nút mẫu mặc định nguyên văn demo + chú thích trung thực;
            // bấm 1 mẫu soạn ngay tin (Mẫu nhắc / Đã soạn, Sender = tên mẫu) + 1 dòng log.
            Check("ZaloView mau nhac 1 cham: 3 nut + soan tin + log (T3)", () =>
            {
                var g = AppState.Zalo.CreateGroup(project.Id, "[CT-2026] Nhóm mẫu T3", "Khách T3", "0900000003");
                var v = new ZaloView();
                v.Refresh(g.Id);
                foreach (var name in new[] { "⏰ Nhắc lịch đo đạc & chốt 3D", "🚚 Báo xuất xưởng & giao hàng", "💰 Nhắc thanh toán theo tiến độ" })
                {
                    var btn = FindButtonByContent(v, name)
                        ?? throw new InvalidOperationException($"Zalo Hub thieu nut mau '{name}'.");
                    if (!btn.IsEnabled) throw new InvalidOperationException($"Nut mau '{name}' bi mo khi da chon nhom.");
                }
                if (!AllText(v).Contains("Kiểm tra lại nội dung trước khi gửi — số đợt/số tiền trong mẫu là chữ mặc định."))
                    throw new InvalidOperationException("Khoi mau thieu chu thich trung thuc ve so dot/so tien.");
                var template = AppState.Zalo.ListTemplates().First(t => t.Name == "🚚 Báo xuất xưởng & giao hàng");
                var btn2 = FindButtonByContent(v, template.Name)!;
                btn2.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var messages = AppState.Zalo.ListMessages(g.Id);
                if (messages.Count != 2 || messages[1].Text != template.Text || messages[1].Kind != ZaloMessageKind.Template
                    || messages[1].State != ZaloMessageState.Draft || messages[1].Sender != template.Name)
                    throw new InvalidOperationException("Bam mau phai soan ngay tin 'Mẫu nhắc / Đã soạn' vao nhom dang mo.");
                if (!AllText(v).Contains(template.Text))
                    throw new InvalidOperationException("Khung chat khong hien tin mau vua soan.");
                var logs = AppState.Zalo.ListRecentLogs(5);
                // Summary theo spec V2-14-1: dòng đầu, tối đa 80 ký tự (xem WriteLogTx +
                // xUnit Logs_WriteTruncatesSummaryToFirstLineMax80Chars) — mẫu này dài
                // 118 ký tự nên Summary là 80 ký tự đầu, KHÔNG bằng toàn bộ template.Text.
                var firstLine = template.Text.Split('\n')[0].TrimEnd('\r');
                var expectedSummary = firstLine.Length > 80 ? firstLine[..80] : firstLine;
                if (logs.Count != 1 || logs[0].Kind != ReminderLogKind.Template || logs[0].TemplateId != template.Id
                    || logs[0].MessageId != messages[1].Id || logs[0].Summary != expectedSummary)
                    throw new InvalidOperationException("Bam mau phai ghi 1 dong ReminderLog (Mẫu nhắc, dung TemplateId/MessageId).");
            });
            // T3 (V2-14-3): hộp quản lý mẫu — xóa → khôi phục mặc định → thêm → sửa → đóng;
            // mẫu vừa sửa hiện thành nút 1 chạm mới và bấm được ngay.
            Check("ZaloView quan ly mau: xoa/khoi phuc/them/sua/dong (T3)", () =>
            {
                var g = AppState.Zalo.CreateGroup(project.Id, "[CT-2026] Nhóm quản lý mẫu", "Khách T3b", "0900000004");
                var v = new ZaloView();
                v.Refresh(g.Id);
                var driver = DriveManageTemplatesDialog();
                var manageBtn = FindButtonByContent(v, "Quản lý mẫu...")
                    ?? throw new InvalidOperationException("Zalo Hub thieu nut 'Quản lý mẫu...'.");
                manageBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                driver.GetAwaiter().GetResult();
                v.Refresh(g.Id);
                var custom = FindButtonByContent(v, "Mẫu test T3 (sửa)")
                    ?? throw new InvalidOperationException("Mau vua them/sua phai hien thanh nut 1 cham trong Hub.");
                custom.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var messages = AppState.Zalo.ListMessages(g.Id);
                if (messages.Count != 2 || messages[1].Text != "Nội dung test T3" || messages[1].Sender != "Mẫu test T3 (sửa)")
                    throw new InvalidOperationException("Nut mau vua sua phai soan tin dung noi dung va ten mau.");
            });
            // T4 (V2-14-2): quét — quét lần đầu không có việc quá hạn → dòng xanh
            // "Không có..."; có việc quá hạn → soạn đúng 1 nháp (đúng chữ mẫu) + log;
            // nút bật/tắt đổi trạng thái nhóm, nhóm tắt quét thì bỏ qua.
            Check("ZaloView quet & nhac: tom tat + nhap dung chu + nhom tat bo qua (T4)", () =>
            {
                var today = DateOnly.FromDateTime(DateTime.Today);
                var pScan = svc.AddProject("Dự án quét T4", "Khách Q", "Quận 1", today, today.AddDays(30), "Quản lý");
                var gScan = AppState.Zalo.CreateGroup(pScan.Id, "[CT-2026] Dự án quét T4", "Khách Q", "0900000005");
                // Tắt quét ở mọi nhóm cũ để lần quét này chỉ chạm nhóm mới (DB dùng chung cả Run()).
                foreach (var old in AppState.Zalo.ListGroups().Where(g => g.Group.Id != gScan.Id))
                    AppState.Zalo.SetIncludeInScan(old.Group.Id, false);
                var v = new ZaloView();
                v.Refresh(gScan.Id);
                var scan = FindButtonByContent(v, "Quét & Nhắc Việc Quá Hạn")
                    ?? throw new InvalidOperationException("Thanh tren Hub thieu nut Quet & Nhac.");
                if (!scan.IsEnabled) throw new InvalidOperationException("Nut Quet & Nhac phai sang o T4.");
                var toast = FindByName<TextBlock>(v, "ToastLine")
                    ?? throw new InvalidOperationException("Khung chat thieu dong ToastLine.");
                // Chưa có việc quá hạn.
                scan.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (toast.Visibility != Visibility.Visible || toast.Text != "Không có đầu việc nào quá hạn cần nhắc.")
                    throw new InvalidOperationException($"Quet khong co viec qua han phai hien dong xanh 'Không có đầu việc nào quá hạn cần nhắc.', hien tai: '{toast.Text}'.");
                // Thêm việc: 1 quá hạn, 1 hạn hôm nay, 1 hạn mai, 1 đã xong dù quá hạn.
                svc.AddTask("Lắp tủ bếp T4", pScan.Id, "Phòng khách", admin.Id, today.AddDays(-1), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
                svc.AddTask("Hạn hôm nay", pScan.Id, "Phòng khách", admin.Id, today, null, Priority.Thuong, Stage.LapDatGo, "", null, null);
                svc.AddTask("Hạn ngày mai", pScan.Id, "Phòng khách", admin.Id, today.AddDays(1), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
                var done = svc.AddTask("Đã xong dù quá hạn", pScan.Id, "Phòng khách", admin.Id, today.AddDays(-3), null, Priority.Thuong, Stage.LapDatGo, "", null, null);
                svc.ForceStatus(done.Id, WorkTaskStatus.HoanThanh);
                scan = FindButtonByContent(v, "Quét & Nhắc Việc Quá Hạn")!;
                scan.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (toast.Text != "Đã soạn 1 bản nháp nhắc cho 1 nhóm — mở từng nhóm để sao chép và tự gửi bằng Zalo.")
                    throw new InvalidOperationException($"Tom tat sau quet sai: '{toast.Text}'.");
                var messages = AppState.Zalo.ListMessages(gScan.Id);
                if (messages.Count != 2)
                    throw new InvalidOperationException($"Quet phai soan dung 1 nhap (tong 2 tin), hien co {messages.Count}.");
                var expected = $"🔔 [NHẮC VIỆC] Công việc \"Lắp tủ bếp T4\" (Hạn: {today.AddDays(-1):dd/MM/yyyy}) đang ở trạng thái \"Mới\". Nhờ @{admin.Name} cập nhật tiến độ ngay!";
                if (messages[1].Text != expected || messages[1].Kind != ZaloMessageKind.ScanReminder || messages[1].State != ZaloMessageState.Draft || messages[1].Sender != "Quét & Nhắc")
                    throw new InvalidOperationException("Tin nhap quet sai noi dung/loai/trang thai/nguoi soan.");
                if (!AllText(v).Contains(expected))
                    throw new InvalidOperationException("Khung chat phai hien tin nhap quet vua soan.");
                var logs = AppState.Zalo.ListRecentLogs(5);
                // ListRecentLogs là toàn cục: các check T3 trước đã ghi 2 dòng log (bấm
                // mẫu + bấm mẫu vừa sửa) nên tổng số dòng không còn là 1 — chỉ khẳng
                // định dòng MỚI NHẤT là log quét này (cùng mẫu robust như check T4 báo cáo).
                if (logs.Count == 0 || logs[0].Kind != ReminderLogKind.ScanReminder || logs[0].MessageId != messages[1].Id)
                    throw new InvalidOperationException("Quet phai ghi 1 dong ReminderLog (Quét nhắc).");
                // Nút bật/tắt: bấm → nhóm tắt quét, quét lại không soạn thêm.
                // V2-15 T13: T11 (G3) đã đổi nút thành ToggleButton 32px, nhãn
                // "Đã bật quét & nhắc"/"Bật quét & nhắc" — check cũ vẫn tìm Button
                // với nhãn cũ "Đưa nhóm vào Quét & Nhắc: Bật/Tắt" nên sẽ FAIL.
                var toggle = FindByName<ToggleButton>(v, "ChatScanToggle")
                    ?? throw new InvalidOperationException("Khung chat thieu nut bat/tat Quet & Nhac.");
                if ((toggle.Content as string) != "Đã bật quét & nhắc")
                    throw new InvalidOperationException($"Nut bat/tat phai ghi 'Đã bật quét & nhắc', hien tai: '{toggle.Content}'.");
                toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                toggle = FindByName<ToggleButton>(v, "ChatScanToggle")!;
                if ((toggle.Content as string) != "Bật quét & nhắc")
                    throw new InvalidOperationException("Bam nut bat/tat xong phai hien 'Bật quét & nhắc'.");
                if (AppState.Zalo.GetGroup(gScan.Id)?.IncludeInScan != false)
                    throw new InvalidOperationException("Bam nut bat/tat phai doi IncludeInScan thanh false.");
                scan = FindButtonByContent(v, "Quét & Nhắc Việc Quá Hạn")!;
                scan.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (toast.Text != "Không có đầu việc nào quá hạn cần nhắc.")
                    throw new InvalidOperationException("Nhom tat quet thi quet lai phai bao 'Không có đầu việc nào quá hạn cần nhắc.'.");
                if (AppState.Zalo.ListMessages(gScan.Id).Count != 2)
                    throw new InvalidOperationException("Nhom tat quet thi quet lai khong duoc soan them nhap.");
                // Bật lại để các check sau không bị ảnh hưởng.
                toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            });
            // T4 (V2-14-2): hộp báo cáo — điền sẵn đúng việc thật + thứ tự 5 bước,
            // đổi nhóm điền lại, sửa thêm dòng rồi lưu → tin Báo cáo + log + dòng xanh;
            // bấm Hủy thì không lưu gì.
            Check("ZaloView hop bao cao tien do: dien san + doi nhom + luu/huy (T4)", () =>
            {
                var today = DateOnly.FromDateTime(DateTime.Today);
                var pRep = svc.AddProject("Dự án báo cáo T4", "Khách B", "Quận 2", today, today.AddDays(30), "Quản lý");
                var gRep = AppState.Zalo.CreateGroup(pRep.Id, "[CT-2026] Dự án báo cáo T4", "Khách B", "0900000006");
                var lapDat = svc.AddTask("Lắp tủ bếp B", pRep.Id, "Phòng khách", admin.Id, today.AddDays(3), null, Priority.Thuong, Stage.LapDatGo, "", null, new[] { "Lắp theo bản vẽ", "Căn chỉnh" });
                svc.SetChecklistDone(svc.ListChecklist(lapDat.Id)[0].Id, true);
                svc.AddTask("Đo kích thước B", pRep.Id, "Phòng khách", admin.Id, today.AddDays(1), null, Priority.Thuong, Stage.KhaoSat, "", null, null);
                var v = new ZaloView();
                v.Refresh(gRep.Id);
                var reportBtn = FindButtonByContent(v, "Soạn Báo Cáo Tiến Độ")
                    ?? throw new InvalidOperationException("Khung chat thieu nut 'Soạn Báo Cáo Tiến Độ'.");
                if (!reportBtn.IsEnabled) throw new InvalidOperationException("Da chon nhom thi nut 'Soạn Báo Cáo Tiến Độ' phai sang.");
                var before = AppState.Zalo.ListMessages(gRep.Id).Count;
                var driver = DriveProgressReportDialog(gRep.Name, pRep.Name, "\nGhi chú thêm của quản lý.", save: true);
                reportBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                driver.GetAwaiter().GetResult();
                var messages = AppState.Zalo.ListMessages(gRep.Id);
                if (messages.Count != before + 1)
                    throw new InvalidOperationException("Luu bao cao xong phai them 1 tin vao khung chat.");
                var saved = messages[^1];
                if (saved.Kind != ZaloMessageKind.ProgressReport || saved.State != ZaloMessageState.Draft || saved.Sender != admin.Name)
                    throw new InvalidOperationException("Tin bao cao phai la Kind=Báo cáo tiến độ, State=Đã soạn, Sender=người dùng.");
                if (!saved.Text.Contains("📊 [BÁO CÁO TIẾN ĐỘ]") || !saved.Text.Contains("• Đo kích thước B: 0%")
                    || !saved.Text.Contains("• Lắp tủ bếp B: 50%") || !saved.Text.Contains("Tiến độ trung bình: 25%")
                    || !saved.Text.Contains("Ghi chú thêm của quản lý."))
                    throw new InvalidOperationException("Noi dung bao cao da luu sai (thieu dong/dung thu tu/%/ghi chu them).");
                if (saved.Text.IndexOf("• Đo kích thước B: 0%") > saved.Text.IndexOf("• Lắp tủ bếp B: 50%"))
                    throw new InvalidOperationException("Bao cao phai xep viec theo 5 buoc (Đo đạc truoc Lap dat).");
                var logs = AppState.Zalo.ListRecentLogs(5);
                if (logs.Count == 0 || logs[0].Kind != ReminderLogKind.ProgressReport || logs[0].MessageId != saved.Id)
                    throw new InvalidOperationException("Luu bao cao phai ghi 1 dong ReminderLog (Báo cáo tiến độ).");
                var toast = FindByName<TextBlock>(v, "ToastLine")
                    ?? throw new InvalidOperationException("Khung chat thieu dong ToastLine.");
                if (toast.Visibility != Visibility.Visible || toast.Text != "Đã soạn báo cáo vào nhóm — sao chép rồi tự gửi bằng Zalo.")
                    throw new InvalidOperationException($"Luu bao cao xong phai hien dong xanh 'Đã soạn báo cáo vào nhóm — sao chép rồi tự gửi bằng Zalo.', hien tai: '{toast.Text}'.");
                // Bấm Hủy thì không lưu gì.
                reportBtn = FindButtonByContent(v, "Soạn Báo Cáo Tiến Độ")!;
                var driverCancel = DriveProgressReportDialog(gRep.Name, pRep.Name, "", save: false);
                reportBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                driverCancel.GetAwaiter().GetResult();
                if (AppState.Zalo.ListMessages(gRep.Id).Count != before + 1)
                    throw new InvalidOperationException("Huy hop bao cao thi khong duoc luu them tin.");
            });
            // T5 (V2-14-4): S13 khối "Tính nhanh" — ô % + hộp công thức + bảng xem trước;
            // báo giá chưa có dự án thì nút "Tạo phiếu XK" mờ + đúng ghi chú.
            Check("BomView S13 khoi Tinh nhanh: o % + bang xem truoc + nut mo khi chua co du an (T5)", () =>
            {
                var q = AppState.Quotes.CreateQuote("Khách T5", "0900000005", "Hà Nội", "Nhà T5");
                var g = AppState.Quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
                var item = AppState.Quotes.AddItem(q.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
                var mat = AppState.Inventory.AddMaterial("GO-T5", "Gỗ sồi T5", "m3", MaterialGroup.Go, 0, 2, 1);
                AppState.Bom.AddBomLine(q.Id, item.Id, mat.Id, 10, 10, "m3", 0);
                var v = new BomView();
                v.Refresh(q.Id);
                var text = AllText(v);
                if (!text.Contains("Tính nhanh vật tư")) throw new InvalidOperationException("S13 thieu khoi 'Tính nhanh vật tư'.");
                if (!text.Contains("Định mức = Lượng tinh × (1 + % hao hụt). % hao hụt mặc định theo nhóm: Gỗ 10% · Phụ kiện 0% · Sơn 4% · Keo 5% · Điện nước 5% · Khác 0% (sửa được từng dòng)."))
                    throw new InvalidOperationException("Hop cong thuc phai dung chu V2-5, khong co so demo.");
                if (!text.Contains("Để trống = dùng % hao hụt đã lưu từng dòng."))
                    throw new InvalidOperationException("Khoi Tinh nhanh thieu ghi chu placeholder % chung.");
                if (FindByName<TextBox>(v, "CommonWasteBox") is null)
                    throw new InvalidOperationException("Khoi Tinh nhanh thieu o nhap % hao hut chung.");
                if (ListRowCellText(v, "Gỗ sồi T5", 1) != "11 m3")
                    throw new InvalidOperationException("Bang xem truoc: de trong % chung thi dinh muc phai dung % da luu (11 m3).");
                var btn = FindButtonByContent(v, "Tạo phiếu XK")
                    ?? throw new InvalidOperationException("Khoi Tinh nhanh thieu nut 'Tạo phiếu XK'.");
                if (btn.IsEnabled) throw new InvalidOperationException("Chua co du an thi nut 'Tạo phiếu XK' phai mo.");
                if (!text.Contains("Báo giá chưa tạo dự án — bấm 'Tạo dự án' ở S11/S12 trước (mục V2-4), rồi mới tạo phiếu xuất kho cho các việc của dự án."))
                    throw new InvalidOperationException("Chua co du an phai hien dung ghi chu V2-14-4.");
            });
            // T5 (V2-14-4): nhập % chung → bảng xem trước đổi ngay (không nút "Tính").
            Check("BomView S13 nhap % chung -> bang xem truoc doi ngay (T5)", () =>
            {
                var q = AppState.Quotes.ListQuotes(QuoteFilter.Default).First(x => x.CustomerName == "Khách T5");
                AppState.Quotes.SendQuote(q.Id);
                AppState.Quotes.MarkApproved(q.Id);
                AppState.Quotes.CreateProjectFromQuote(q.Id);
                var mat = AppState.Inventory.ListMaterials(new MaterialFilter { Search = "Gỗ sồi T5" }).First().Material;
                AppState.Inventory.CreateSlip(SlipType.Nhap, mat.Id, 100, today);
                var v = new BomView();
                v.Refresh(q.Id);
                if (ListRowCellText(v, "Gỗ sồi T5", 1) != "11 m3")
                    throw new InvalidOperationException("Truoc khi nhap % chung, dinh muc phai la 11 m3.");
                var pct = FindByName<TextBox>(v, "CommonWasteBox")
                    ?? throw new InvalidOperationException("S13 thieu o nhap % chung.");
                pct.Text = "20";
                if (ListRowCellText(v, "Gỗ sồi T5", 1) != "12 m3")
                    throw new InvalidOperationException("Nhap 20% thi dinh muc phai doi ngay thanh 12 m3.");
                pct.Text = "";
                if (ListRowCellText(v, "Gỗ sồi T5", 1) != "11 m3")
                    throw new InvalidOperationException("Xoa % chung thi dinh muc phai ve % da luu (11 m3).");
            });
            // Code-review vòng (T7): chữ đỏ trên nền thẻ phải dùng RedText #F87171 (H-1),
            // không dùng Red #EF4444 — cả dòng lỗi % chung lẫn trạng thái "Thiếu" trong bảng.
            Check("BomView S13 code-review: chu do H-1 (loi % + trang thai Thieu dung RedText)", () =>
            {
                var q = AppState.Quotes.CreateQuote("Khách CR", "0900000009", "Hà Nội", "Nhà CR");
                var g = AppState.Quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
                var item = AppState.Quotes.AddItem(q.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
                var mat = AppState.Inventory.AddMaterial("GO-CR", "Gỗ sồi CR", "m3", MaterialGroup.Go, 0, 2, 1);
                AppState.Bom.AddBomLine(q.Id, item.Id, mat.Id, 10, 10, "m3", 0);
                var v = new BomView();
                v.Refresh(q.Id);
                var redText = (SolidColorBrush)Application.Current.Resources["RedText"];
                TextBlock? FindText(DependencyObject root, Func<TextBlock, bool> pred)
                {
                    if (root is TextBlock tb && pred(tb)) return tb;
                    foreach (var child in LogicalTreeHelper.GetChildren(root))
                        if (child is DependencyObject dep && FindText(dep, pred) is TextBlock found) return found;
                    return null;
                }
                var thieu = FindText(v, tb => tb.Text.StartsWith("Thiếu ", StringComparison.Ordinal))
                    ?? throw new InvalidOperationException("Bang xem truoc phai co trang thai 'Thiếu ...' khi ton 0.");
                if (thieu.Foreground is not SolidColorBrush fg1 || fg1.Color != redText.Color)
                    throw new InvalidOperationException("Trang thai 'Thiếu' phai dung chu do RedText #F87171 (H-1).");
                var pct = FindByName<TextBox>(v, "CommonWasteBox")!;
                pct.Text = "abc";
                var err = FindText(v, tb => tb.Text == "Nhập số 0–100, tối đa 2 chữ số thập phân.")
                    ?? throw new InvalidOperationException("Nhap % sai phai hien dong loi.");
                if (err.Visibility != Visibility.Visible) throw new InvalidOperationException("Dong loi % chung phai hien khi nhap sai.");
                if (err.Foreground is not SolidColorBrush fg2 || fg2.Color != redText.Color)
                    throw new InvalidOperationException("Dong loi % chung phai dung chu do RedText #F87171 (H-1).");
            });
            // T5 (V2-14-4): tạo phiếu lần 1 qua hộp xác nhận (đúng số lượng/việc, có cảnh
            // báo % chung khi đã nhập) + lần 2 không xuất trùng (nút mờ + service trả 0 phiếu).
            Check("BomView S13 tao phieu lan 1 dung + lan 2 khong trung (T5)", () =>
            {
                var q = AppState.Quotes.ListQuotes(QuoteFilter.Default).First(x => x.CustomerName == "Khách T5");
                var v = new BomView();
                v.Refresh(q.Id);
                var btn = FindButtonByContent(v, "Tạo phiếu XK")
                    ?? throw new InvalidOperationException("S13 thieu nut 'Tạo phiếu XK'.");
                if (!btn.IsEnabled) throw new InvalidOperationException("Da co du an + nhu cau con lai > 0 thi nut phai sang.");
                // Hủy trước: không tạo phiếu nào.
                var driverCancel = DriveQuickCalcConfirmDialog(confirm: false);
                btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                driverCancel.GetAwaiter().GetResult();
                if (AppState.Bom.AlreadyIssued(q.Id, AppState.Inventory.ListMaterials(new MaterialFilter { Search = "Gỗ sồi T5" }).First().Material.Id) != 0)
                    throw new InvalidOperationException("Huy hop xac nhan thi khong duoc tao phieu.");
                // Tạo thật với % chung 20% (hộp phải ghi cảnh báo áp % chung).
                var pct = FindByName<TextBox>(v, "CommonWasteBox")!;
                pct.Text = "20";
                // FIX9 (việc 92): kỳ vọng "N vật tư thiếu" KHÔNG hardcode nữa — check
                // T5 giữa đã nhập 100 m3 tồn "Gỗ sồi T5" (CreateSlip Nhập 100) trong
                // khi nhu cầu còn lại chỉ 12 m3 (10 × 1,2) nên PlanSlips cho
                // Shortage=false và câu kết quả thật là "0 vật tư thiếu", không phải
                // "1 vật tư thiếu" như assert cũ. Tính kỳ vọng từ chính PlanSlips
                // (cùng % chung 20 như hộp xác nhận sẽ dùng) rồi assert đúng câu đó —
                // vẫn kiểm view hiện đúng số service trả về. Cách này chắc hơn làm
                // check tự chứa (báo giá+vật tư+dự án riêng, tồn 0): không phải dựng
                // lại toàn bộ fixture dùng chung của 3 check T5, không đổi luồng hủy/
                // tạo/lần-2 của check hiện tại, và kỳ vọng bám đúng luật tạo phiếu
                // (tồn ≥ nhu cầu còn lại → tạo phiếu, ngược lại mới thiếu).
                var plan = AppState.Bom.PlanSlips(q.Id, 20);
                if (plan.Count == 0) throw new InvalidOperationException("Khong co nhu cau con lai de tao phieu (PlanSlips rong).");
                var expectedSlips = plan.Count(p => !p.Shortage);
                var expectedShortage = plan.Count(p => p.Shortage);
                var driver = DriveQuickCalcConfirmDialog(confirm: true,
                    expectedWarning: "Áp dụng 20% hao hụt cho tất cả dòng BOM của báo giá này rồi mới tạo phiếu.");
                btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                driver.GetAwaiter().GetResult();
                var mat = AppState.Inventory.ListMaterials(new MaterialFilter { Search = "Gỗ sồi T5" }).First().Material;
                if (AppState.Bom.AlreadyIssued(q.Id, mat.Id) != 12)
                    throw new InvalidOperationException("Tao phieu lan 1 phai xuat 12 m3 (10 × 1,2) cho bao gia nay.");
                if (!AllText(v).Contains($"Đã tạo {expectedSlips} phiếu XK, {expectedShortage} vật tư thiếu vào Cần mua."))
                    throw new InvalidOperationException($"Tao xong phai hien ket qua 'Đã tạo {expectedSlips} phiếu XK, {expectedShortage} vật tư thiếu vào Cần mua.' (tinh tu PlanSlips).");
                if (ListRowCellText(v, "Gỗ sồi T5", 3) != "Đã xuất đủ")
                    throw new InvalidOperationException("Xuat xong hang phai hien 'Đã xuất đủ'.");
                // Refresh() sau khi tạo đã dựng lại toàn màn — tìm lại nút mới rồi mới kiểm.
                btn = FindButtonByContent(v, "Tạo phiếu XK")
                    ?? throw new InvalidOperationException("S13 thieu nut 'Tạo phiếu XK' sau khi tao.");
                if (btn.IsEnabled) throw new InvalidOperationException("Xuat du roi nut 'Tạo phiếu XK' phai mo.");
                if (!AllText(v).Contains("Đã xuất đủ theo định mức hiện tại."))
                    throw new InvalidOperationException("Xuat du roi phai hien ghi chu 'Đã xuất đủ theo định mức hiện tại.'.");
                var (slips2, _) = AppState.Bom.CreateSlipsFromEstimate(q.Id, null);
                if (slips2 != 0) throw new InvalidOperationException("Lan 2 khong duoc tao them phieu XK nao.");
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
                // SO LUONG TINH TU SERVICE (run #36): DB dung chung ca Run() nen
                // so cung khong duoc hardcode — check T4 quet tao 3 viec mo + 1 xong,
                // check T4 bao cao tao 2 viec mo, lam lech moi so cung ("Mo 3 viec",
                // "Qua han 1 viec", "Xong 1 viec") so voi DB that. Tinh ky vong tu
                // DashboardService (cung filter mac dinh nhu view) theo dung cong
                // thuc RenderChart1-6 — van kiem view hien dung so service, khong
                // con phu thuoc thu tu/so luong viec cac check truoc tao ra.
                var dashData = new DashboardService(db, svc).GetDashboard(DashboardFilter.Default);
                var openRows = dashData.ByStatus.Where(s => s.Status != WorkTaskStatus.HoanThanh).OrderByDescending(s => s.Count).ToList();
                var topOpen = openRows.FirstOrDefault();
                var exp1 = topOpen is not null && openRows.Sum(s => s.Count) > 0
                    ? $"Mở {openRows.Sum(s => s.Count)} việc — nhiều nhất {TaskStatusNames.NameOf(topOpen.Status)} ({topOpen.Count})" : "";
                if (exp1.Length > 0 && !text.Contains(exp1)) throw new InvalidOperationException($"Thieu tom tat BĐ1 (can '{exp1}').");
                var odRows = dashData.OverdueByPerson.OrderByDescending(p => p.Count).ToList();
                var exp2 = odRows.Count > 0 ? $"Quá hạn {odRows.Sum(p => p.Count)} việc — nhiều nhất {odRows[0].UserName} ({odRows[0].Count})" : "";
                if (exp2.Length > 0 && !text.Contains(exp2)) throw new InvalidOperationException($"Thieu tom tat BĐ2 (can '{exp2}').");
                var wkRows = dashData.CompletedByWeek.OrderBy(w => w.WeekStart).ToList();
                var exp3 = wkRows.Count > 0 ? $"Xong {wkRows.Sum(w => w.Count)} việc trong {wkRows.Count} tuần — tuần cao nhất {wkRows.Max(w => w.Count)} ({wkRows.OrderByDescending(w => w.Count).First().WeekStart:dd/MM})" : "";
                if (exp3.Length > 0 && !text.Contains(exp3)) throw new InvalidOperationException($"Thieu tom tat BĐ3 (can '{exp3}').");
                var exp4 = dashData.WaitingTop.Count > 0 ? $"Chờ lâu nhất {dashData.WaitingTop.Max(w => w.DaysWaiting)} ngày" : "";
                if (exp4.Length > 0 && !text.Contains(exp4)) throw new InvalidOperationException($"Thieu tom tat BĐ4 (can '{exp4}').");
                var exp5 = dashData.ByProject.Count > 0 ? $"Tiến độ trung bình {(int)Math.Round(dashData.ByProject.Average(p => p.Percent))}% — {dashData.ByProject.Count(p => p.OverdueCount > 0)} dự án có việc quá hạn" : "";
                if (exp5.Length > 0 && !text.Contains(exp5)) throw new InvalidOperationException($"Thieu tom tat BĐ5 (can '{exp5}').");
                var exp6 = $"Đề xuất {dashData.MaterialProposed} · Đã duyệt {dashData.MaterialApproved} · Thiếu {dashData.MaterialShortage}";
                if (!text.Contains(exp6)) throw new InvalidOperationException($"Thieu tom tat BĐ6 (can '{exp6}').");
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
                // FIX9 (việc 92): số dòng BĐ4 = WaitingTop của service — RenderChart4
                // dựng 1 Border focusable cho mỗi việc trong WaitingTop (tối đa 5,
                // TabIndex 14+i); DB dùng chung nên số việc chờ không hardcode được.
                var waitingPanel = FindByName<StackPanel>(v, "WaitingPanel")
                    ?? throw new InvalidOperationException("Khong tim thay WaitingPanel.");
                var waitingRows = waitingPanel.Children.OfType<Border>().Where(b => b.Focusable).ToList();
                if (waitingRows.Count != dashData.WaitingTop.Count) throw new InvalidOperationException($"BĐ4 can {dashData.WaitingTop.Count} dong focusable, thay {waitingRows.Count}.");
                if (waitingRows.Count == 0) throw new InvalidOperationException("BĐ4 phai co it nhat 1 dong focusable (DB co viec cho nghiem thu).");
                if (KeyboardNavigation.GetTabIndex(waitingRows[0]) != 14) throw new InvalidOperationException("Dong BĐ4 TabIndex phai la 14.");
                // FIX9 (việc 92): số dòng BĐ5 = số dự án của service — RenderChart5
                // dựng 1 Border focusable cho mỗi dự án trong ByProject (TabIndex
                // 20+i); DB dùng chung lúc này có 4 dự án nên 4 dòng là đúng hành vi
                // sản phẩm, check cũ hardcode "can 1 dong" là sai (cùng lớp lỗi fix6
                // đã sửa ở BĐ1 — kỳ vọng số đếm phải tính từ service, không hardcode
                // trên DB dùng chung).
                var projectPanel = FindByName<StackPanel>(v, "ProjectPanel")
                    ?? throw new InvalidOperationException("Khong tim thay ProjectPanel.");
                var projectRows = projectPanel.Children.OfType<Border>().Where(b => b.Focusable).ToList();
                if (projectRows.Count != dashData.ByProject.Count) throw new InvalidOperationException($"BĐ5 can {dashData.ByProject.Count} dong focusable, thay {projectRows.Count}.");
                if (projectRows.Count == 0) throw new InvalidOperationException("BĐ5 phai co it nhat 1 dong focusable (DB co du an).");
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
            // T6 (V2-14-5): hàng KPI 4 thẻ + khối nhật ký — giá trị đúng service, không có
            // "giá trị tồn kho", responsive KPI, Thợ không thấy hàng KPI/khối nhật ký.
            Check("DashboardView S7 KPI T6: 4 the + gia tri dung + khoi nhat ky + role", () =>
            {
                // Thêm 1 vật tư hết hàng để KPI 3 có số chắc chắn (DB dùng chung, số tuyệt đối
                // đọc từ service chứ không hardcode).
                AppState.Inventory.AddMaterial("T6-HET", "Vật tư hết T6", "cái", MaterialGroup.Khac, 0, 10, 5);
                var dash = new DashboardService(db, svc);
                var expected = dash.GetKpis(null);
                var v = new DashboardView();
                v.Refresh();
                var text = AllText(v);
                foreach (var label in new[] { "Doanh thu hợp đồng đã ký", "Nhóm Zalo đang hoạt động", "Vật tư dưới định mức", "Tiến độ thi công trung bình", "Nhật ký nhắc gần đây" })
                    if (!text.Contains(label)) throw new InvalidOperationException($"S7 thieu nhan '{label}' (T6).");
                if (text.Contains("giá trị tồn kho")) throw new InvalidOperationException("S7 khong duoc hien 'giá trị tồn kho' (quyết 2).");
                var kpi1 = FindByName<TextBlock>(v, "Kpi1Value") ?? throw new InvalidOperationException("Thieu Kpi1Value.");
                var expectedMoney = expected.RevenueTotal == 0 ? "0đ" : MoneyFormat.Vnd(expected.RevenueTotal);
                if (kpi1.Text != expectedMoney) throw new InvalidOperationException($"KPI 1 hien '{kpi1.Text}', can '{expectedMoney}'.");
                var kpi2 = FindByName<TextBlock>(v, "Kpi2Value") ?? throw new InvalidOperationException("Thieu Kpi2Value.");
                if (kpi2.Text != expected.ZaloGroupCount.ToString()) throw new InvalidOperationException($"KPI 2 hien {kpi2.Text}, can {expected.ZaloGroupCount}.");
                var kpi3 = FindByName<TextBlock>(v, "Kpi3Value") ?? throw new InvalidOperationException("Thieu Kpi3Value.");
                if (kpi3.Text != expected.BelowLevelCount.ToString()) throw new InvalidOperationException($"KPI 3 hien {kpi3.Text}, can {expected.BelowLevelCount}.");
                var kpi3Sub = FindByName<TextBlock>(v, "Kpi3Sub") ?? throw new InvalidOperationException("Thieu Kpi3Sub.");
                if (expected.BelowLevelCount > 0)
                {
                    if (!kpi3Sub.Text.Contains("mã Hết hàng")) throw new InvalidOperationException("KPI 3 co ma duoi dinh muc phai liet ke 'mã Hết hàng'.");
                    var redText = (SolidColorBrush)Application.Current.Resources["RedText"];
                    if (kpi3Sub.Foreground is not SolidColorBrush fg || fg.Color != redText.Color)
                        throw new InvalidOperationException("Dong duoi KPI 3 co ma duoi dinh muc phai dung chu do #F87171.");
                }
                var kpi4 = FindByName<TextBlock>(v, "Kpi4Value") ?? throw new InvalidOperationException("Thieu Kpi4Value.");
                var expectedP4 = expected.AvgProgress is null ? "—" : $"{expected.AvgProgress}%";
                if (kpi4.Text != expectedP4) throw new InvalidOperationException($"KPI 4 hien {kpi4.Text}, can {expectedP4}.");
                // 4 thẻ KPI: style ChartCard, focusable, vòng focus tím, TabIndex 9
                // (cùng 1 giá trị — thứ tự Tab theo cây, sau nút Tạo việc (8), trước BĐ1 (10)).
                var chartCard = (Style)v.Resources["ChartCard"];
                var purpleFocus = Application.Current.Resources["PurpleFocusVisual"];
                foreach (var name in new[] { "KpiCard1", "KpiCard2", "KpiCard3", "KpiCard4" })
                {
                    var card = FindByName<Border>(v, name) ?? throw new InvalidOperationException($"Khong tim thay {name}.");
                    if (card.Style != chartCard) throw new InvalidOperationException($"{name} khong dung style ChartCard.");
                    if (!card.Focusable) throw new InvalidOperationException($"{name} khong Focusable (H-2).");
                    if (card.FocusVisualStyle != purpleFocus) throw new InvalidOperationException($"{name} thieu vong focus tim.");
                    if (KeyboardNavigation.GetTabIndex(card) != 9) throw new InvalidOperationException($"{name} TabIndex phai la 9.");
                }
                // Khối nhật ký: có dòng (T3/T4 đã ghi log trong DB dùng chung) + nút "Mở Zalo Hub →".
                var logPanel = FindByName<StackPanel>(v, "LogPanel") ?? throw new InvalidOperationException("Thieu LogPanel.");
                if (logPanel.Children.Count == 0) throw new InvalidOperationException("Khoi nhat ky phai co dong (DB da co log T3/T4).");
                if (FindButtonByContent(v, "Mở Zalo Hub →") is null) throw new InvalidOperationException("Khoi nhat ky thieu nut 'Mở Zalo Hub →'.");
                // Dòng nhật ký nhận focus, TabIndex từ 30.
                var logRows = logPanel.Children.OfType<Border>().Where(b => b.Focusable).ToList();
                if (logRows.Count == 0) throw new InvalidOperationException("Dong nhat ky phai Focusable.");
                if (KeyboardNavigation.GetTabIndex(logRows[0]) != 30) throw new InvalidOperationException("Dong nhat ky dau phai TabIndex 30.");
                // Responsive KPI: 800px → 2 cột × 2 hàng; 1200px → 4 cột × 1 hàng.
                v.ApplyResponsiveLayout(800);
                var kpiGrid = FindByName<Grid>(v, "KpiGrid") ?? throw new InvalidOperationException("Thieu KpiGrid.");
                if (kpiGrid.ColumnDefinitions.Count != 2 || kpiGrid.RowDefinitions.Count != 2) throw new InvalidOperationException("800px: KPI phai 2 cot x 2 hang.");
                var kpiCard4 = FindByName<Border>(v, "KpiCard4")!;
                if (Grid.GetRow(kpiCard4) != 1 || Grid.GetColumn(kpiCard4) != 1) throw new InvalidOperationException("800px: KPI 4 phai o hang 2, cot 2.");
                v.ApplyResponsiveLayout(1200);
                if (kpiGrid.ColumnDefinitions.Count != 4 || kpiGrid.RowDefinitions.Count != 1) throw new InvalidOperationException("1200px: KPI phai 4 cot x 1 hang.");
                // Quyền: Thợ không thấy hàng KPI + khối nhật ký; trả lại Quản lý sau khi kiểm.
                // FIX10 — gốc 2 FAIL T6/T7 ĐÃ RÕ (CI lần 10): các view đọc
                // AppState.Tasks.CurrentUser, còn test đặt user lên svc cục bộ — 2 instance
                // khác nhau (trace: sameTasks=False, AppState.Tasks=Quản lý, svc=Thợ) nên
                // view hiện Visible là đúng với user app đang thấy. Đặt user lên AppState.Tasks.
                var adminUser = AppState.Tasks.CurrentUser;
                var tho = svc.AddUser("Thợ test T6", Role.Tho);
                try
                {
                    AppState.Tasks.CurrentUser = tho;
                    var vTho = new DashboardView();
                    vTho.Refresh();
                    // FIX9 — trace chẩn đoán T6 (gốc chưa rõ, KHÔNG đoán mò, KHÔNG sửa
                    // code sản phẩm): CI lần 9 in CurrentUser=Thợ mà KpiGrid vẫn Visible,
                    // dù RenderKpis đọc đúng AppState.Tasks.CurrentUser.Role. Chụp
                    // visibility ngay sau Refresh lần 1 rồi assert trên giá trị đã chụp;
                    // in thêm AppState.Tasks vs svc (cùng instance? CurrentUser mỗi bên?)
                    // để phân biệt: (a) hai TaskService khác nhau, (b) CurrentUser bị
                    // đổi lại giữa chừng, (c) Refresh lần 2 mới áp quyền. XAML đã kiểm
                    // tra trên main: KpiGrid/LogCard không có Visibility binding, Style
                    // trigger hay Loaded handler nào — chỉ code-behind RenderKpis gán.
                    var kpiVis1 = FindByName<Grid>(vTho, "KpiGrid")?.Visibility;
                    var logVis1 = FindByName<Border>(vTho, "LogCard")?.Visibility;
                    Console.WriteLine($"[trace] T6-role #1: AppState.Tasks.CurrentUser={AppState.Tasks.CurrentUser.Name}/{AppState.Tasks.CurrentUser.Role} (Id={AppState.Tasks.CurrentUser.Id}), svc.CurrentUser={svc.CurrentUser.Name}/{svc.CurrentUser.Role} (Id={svc.CurrentUser.Id}), sameTasks={object.ReferenceEquals(AppState.Tasks, svc)}, KpiGrid={kpiVis1}, LogCard={logVis1}.");
                    vTho.Refresh();
                    var kpiVis2 = FindByName<Grid>(vTho, "KpiGrid")?.Visibility;
                    var logVis2 = FindByName<Border>(vTho, "LogCard")?.Visibility;
                    Console.WriteLine($"[trace] T6-role #2 (sau Refresh lan 2): KpiGrid={kpiVis2}, LogCard={logVis2}.");
                    if (kpiVis1 != Visibility.Collapsed) throw new InvalidOperationException("Tho khong duoc thay hang KPI.");
                    if (logVis1 != Visibility.Collapsed) throw new InvalidOperationException("Tho khong duoc thay khoi nhat ky.");
                }
                finally { AppState.Tasks.CurrentUser = adminUser; }
            });
            // T6: bấm thẻ KPI drill-down đúng màn; bấm dòng nhật ký mở S16 đúng nhóm.
            Check("DashboardView S7 KPI T6: drill-down + dong nhat ky mo S16", () =>
            {
                var w = new MainWindow();
                w.Show("Dashboard");
                w.Show();
                try
                {
                    var view = FindFirst<DashboardView>(w) ?? throw new InvalidOperationException("Khong tim thay DashboardView trong MainWindow.");
                    var host = FindByName<ContentControl>(w, "MainContent") ?? throw new InvalidOperationException("Khong tim thay MainContent.");
                    PressMouse(FindByName<Border>(view, "KpiCard1")!, UIElement.MouseLeftButtonUpEvent);
                    if (host.Content is not ContractsView) throw new InvalidOperationException("Bam KPI 1 phai sang Hop dong.");
                    w.Show("Dashboard");
                    view = FindFirst<DashboardView>(w)!;
                    PressMouse(FindByName<Border>(view, "KpiCard2")!, UIElement.MouseLeftButtonUpEvent);
                    if (host.Content is not ZaloView) throw new InvalidOperationException("Bam KPI 2 phai sang Zalo Hub.");
                    w.Show("Dashboard");
                    view = FindFirst<DashboardView>(w)!;
                    PressKey(FindByName<Border>(view, "KpiCard3")!, Key.Return);
                    if (host.Content is not InventoryView) throw new InvalidOperationException("Enter tren KPI 3 phai sang Kho.");
                    w.Show("Dashboard");
                    view = FindFirst<DashboardView>(w)!;
                    PressMouse(FindByName<Border>(view, "KpiCard4")!, UIElement.MouseLeftButtonUpEvent);
                    if (host.Content is not ProjectOverviewView) throw new InvalidOperationException("Bam KPI 4 phai sang Du an.");
                    // Dòng nhật ký: bấm dòng đầu → S16 với nhóm đó đang chọn (ChatGroupName).
                    w.Show("Dashboard");
                    view = FindFirst<DashboardView>(w)!;
                    var logPanel = FindByName<StackPanel>(view, "LogPanel")!;
                    var firstRow = logPanel.Children.OfType<Border>().FirstOrDefault()
                        ?? throw new InvalidOperationException("Khoi nhat ky khong co dong de bam.");
                    var firstLog = new DashboardService(db, svc).GetRecentReminderLogs(5)[0];
                    PressMouse(firstRow, UIElement.MouseLeftButtonUpEvent);
                    if (host.Content is not ZaloView) throw new InvalidOperationException("Bam dong nhat ky phai sang Zalo Hub.");
                    var zalo = (ZaloView)host.Content;
                    var header = FindByName<TextBlock>(zalo, "ChatGroupName") ?? throw new InvalidOperationException("Thieu ChatGroupName trong Zalo Hub.");
                    if (header.Text != firstLog.GroupName) throw new InvalidOperationException($"Mo S16 tu dong nhat ky phai chon nhom '{firstLog.GroupName}', hien tai: '{header.Text}'.");
                }
                finally { w.Close(); }
            });
            // T7 (V2-14-6): trạng thái lỗi S16 — DB hỏng thì Hub hiện lỗi thật + nút Thử lại
            // (giữ tiêu đề màn); sửa DB xong thì Thử lại tải lại được.
            Check("ZaloView T7: loi tai hien loi that + Thu lai", () =>
            {
                var origZalo = AppState.Zalo;
                var brokenDb = new AppDb(Path.Combine(tmp, "broken-t7.db"));
                brokenDb.Dispose(); // đóng kết nối: mọi truy vấn sau đó ném lỗi thật
                try
                {
                    AppState.Zalo = new ZaloService(brokenDb, svc);
                    var v = new ZaloView();
                    v.Refresh();
                    var panel = FindByName<StackPanel>(v, "LoadErrorPanel") ?? throw new InvalidOperationException("Thieu LoadErrorPanel.");
                    if (panel.Visibility != Visibility.Visible) throw new InvalidOperationException("Tai S16 loi phai hien panel loi.");
                    var errText = FindByName<TextBlock>(v, "LoadErrorText") ?? throw new InvalidOperationException("Thieu LoadErrorText.");
                    if (string.IsNullOrWhiteSpace(errText.Text)) throw new InvalidOperationException("Panel loi phai hien loi that.");
                    if (FindByName<Grid>(v, "MainGrid")!.Visibility != Visibility.Collapsed) throw new InvalidOperationException("Tai S16 loi thi noi dung Hub phai an.");
                    if (!AllText(v).Contains("Zalo Hub")) throw new InvalidOperationException("Tai S16 loi phai giu tieu de man.");
                    // Thử lại khi DB vẫn hỏng → vẫn lỗi.
                    var retry = FindButtonByContent(v, "Thử lại") ?? throw new InvalidOperationException("Panel loi thieu nut 'Thử lại'.");
                    retry.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if (panel.Visibility != Visibility.Visible) throw new InvalidOperationException("Thu lai khi DB van hong phai van hien loi.");
                    // Sửa DB xong → Thử lại tải lại được.
                    AppState.Zalo = origZalo;
                    retry.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if (panel.Visibility != Visibility.Collapsed) throw new InvalidOperationException("Sua DB xong, Thu lai phai tai lai duoc.");
                    if (FindByName<Grid>(v, "MainGrid")!.Visibility != Visibility.Visible) throw new InvalidOperationException("Sua DB xong, noi dung Hub phai hien lai.");
                }
                finally { AppState.Zalo = origZalo; }
            });
            // T7: S7 tải KPI lỗi → thẻ lỗi KPI + Thử lại; sửa DB xong thì view mới tải lại được.
            Check("DashboardView S7 KPI T7: loi tai KPI hien the loi + Thu lai", () =>
            {
                var origDb = AppState.Db;
                var brokenDb = new AppDb(Path.Combine(tmp, "broken-t7-dash.db"));
                brokenDb.Dispose();
                try
                {
                    AppState.Db = brokenDb;
                    var v = new DashboardView();
                    v.Refresh();
                    var errCard = FindByName<Border>(v, "KpiErrorCard") ?? throw new InvalidOperationException("Thieu KpiErrorCard.");
                    if (errCard.Visibility != Visibility.Visible) throw new InvalidOperationException("Tai KPI loi phai hien the loi KPI.");
                    var errText = FindByName<TextBlock>(v, "KpiErrorText") ?? throw new InvalidOperationException("Thieu KpiErrorText.");
                    if (string.IsNullOrWhiteSpace(errText.Text)) throw new InvalidOperationException("The loi KPI phai hien loi that.");
                    if (FindByName<Grid>(v, "KpiGrid")!.Visibility != Visibility.Collapsed) throw new InvalidOperationException("Tai KPI loi thi hang KPI phai an.");
                    var logErr = FindByName<TextBlock>(v, "LogError") ?? throw new InvalidOperationException("Thieu LogError.");
                    if (logErr.Visibility != Visibility.Visible) throw new InvalidOperationException("Tai KPI loi thi khoi nhat ky phai bao loi.");
                    // Thử lại khi DB vẫn hỏng → vẫn lỗi (không crash).
                    var retry = FindByName<Button>(v, "KpiRetryButton") ?? throw new InvalidOperationException("The loi KPI thieu nut 'Thử lại'.");
                    retry.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if (errCard.Visibility != Visibility.Visible) throw new InvalidOperationException("Thu lai khi DB van hong phai van hien the loi.");
                    // Sửa DB xong → view mới (service gắn DB lúc tạo) tải lại được.
                    AppState.Db = origDb;
                    var v2 = new DashboardView();
                    v2.Refresh();
                    if (FindByName<Border>(v2, "KpiErrorCard")!.Visibility != Visibility.Collapsed) throw new InvalidOperationException("Sua DB xong, the loi KPI phai an.");
                    if (FindByName<Grid>(v2, "KpiGrid")!.Visibility != Visibility.Visible) throw new InvalidOperationException("Sua DB xong, hang KPI phai hien lai.");
                }
                finally { AppState.Db = origDb; }
            });
            // T7: nhóm chưa có tin nhắn → hiện đúng chữ trạng thái trống (không nút).
            Check("ZaloView T7: nhom chua co tin hien dung chu trong", () =>
            {
                var p = svc.ListProjects()[0];
                var g = AppState.Zalo.CreateGroup(p.Id, "[CT-2026] Nhóm trống T7", "Khách T", "0900000007");
                using (var cmd = db.Conn.CreateCommand())
                {
                    cmd.CommandText = "DELETE FROM ZaloMessages WHERE GroupId = $g;";
                    cmd.Parameters.AddWithValue("$g", g.Id);
                    cmd.ExecuteNonQuery();
                }
                var v = new ZaloView();
                v.Refresh(g.Id);
                if (!AllText(v).Contains("Chưa có tin nhắn — soạn tin nhắn đầu tiên hoặc bấm 1 mẫu nhắc."))
                    throw new InvalidOperationException("Nhom chua co tin phai hien dung chu trong.");
            });
            // T7: Thợ không thấy mục Báo giá/Hợp đồng/Zalo Hub trong sidebar.
            Check("MainWindow T7: Tho khong thay NavQuotes/NavContracts/NavZaloHub", () =>
            {
                // FIX10 — như check T6 ở trên: đặt user lên AppState.Tasks (instance các
                // view đọc), không đặt lên svc cục bộ (xem ghi chú FIX10 ở check T6).
                var adminUser = AppState.Tasks.CurrentUser;
                var tho = svc.ListUsers().FirstOrDefault(u => u.Role == Role.Tho)
                    ?? svc.AddUser("Thợ test T7", Role.Tho);
                try
                {
                    AppState.Tasks.CurrentUser = tho;
                    var w = new MainWindow();
                    // FIX9 — trace chẩn đoán T7 (gốc chưa rõ, KHÔNG đoán mò, KHÔNG sửa
                    // code sản phẩm): CI lần 9 in CurrentUser=Thợ mà NavQuotes/
                    // NavContracts/NavZaloHub vẫn Visible, dù RefreshUserPicker đọc
                    // đúng AppState.Tasks.CurrentUser.Role. Chụp visibility ngay sau
                    // ctor rồi assert trên giá trị đã chụp; in thêm AppState.Tasks vs
                    // svc, UserPicker.SelectedItem (ComboBox tự chọn mục đầu khi gán
                    // ItemsSource — xem run #36 — nên cần biết picker đang chọn ai),
                    // rồi RefreshAll() + in lại để xem quyền có được áp sau lần
                    // refresh thứ hai không. XAML đã kiểm tra trên main: 3 nút nav
                    // không có Visibility binding hay Style trigger nào — chỉ
                    // code-behind RefreshUserPicker gán.
                    var navQ1 = FindByName<Button>(w, "NavQuotes")?.Visibility;
                    var navC1 = FindByName<Button>(w, "NavContracts")?.Visibility;
                    var navZ1 = FindByName<Button>(w, "NavZaloHub")?.Visibility;
                    var picked = FindByName<ComboBox>(w, "UserPicker")?.SelectedItem as User;
                    Console.WriteLine($"[trace] T7-role #1: AppState.Tasks.CurrentUser={AppState.Tasks.CurrentUser.Name}/{AppState.Tasks.CurrentUser.Role} (Id={AppState.Tasks.CurrentUser.Id}), svc.CurrentUser={svc.CurrentUser.Name}/{svc.CurrentUser.Role} (Id={svc.CurrentUser.Id}), sameTasks={object.ReferenceEquals(AppState.Tasks, svc)}, UserPicker.SelectedItem={(picked is null ? "<null>" : $"{picked.Name}/{picked.Role} (Id={picked.Id})")}, NavQuotes={navQ1}, NavContracts={navC1}, NavZaloHub={navZ1}.");
                    try
                    {
                        w.RefreshAll();
                        Console.WriteLine($"[trace] T7-role #2 (sau RefreshAll): CurrentUser={AppState.Tasks.CurrentUser.Name}/{AppState.Tasks.CurrentUser.Role}, NavQuotes={FindByName<Button>(w, "NavQuotes")?.Visibility}, NavContracts={FindByName<Button>(w, "NavContracts")?.Visibility}, NavZaloHub={FindByName<Button>(w, "NavZaloHub")?.Visibility}.");
                        if (navQ1 != Visibility.Collapsed) throw new InvalidOperationException("Tho khong duoc thay muc Bao gia.");
                        if (navC1 != Visibility.Collapsed) throw new InvalidOperationException("Tho khong duoc thay muc Hop dong.");
                        if (navZ1 != Visibility.Collapsed) throw new InvalidOperationException("Tho khong duoc thay muc Zalo Hub.");
                    }
                    finally { w.Close(); }
                }
                finally { AppState.Tasks.CurrentUser = adminUser; }
            });
            // V2-15 T13 (ra soat cuoi vong): Tho mo truc tiep S12/S13/S16 bi chan
            // (guard trong Refresh, cung mau S11/S14); Quan ly mo lai binh thuong.
            Check("V2-15 T13: Tho mo truc tiep S12/S13/S16 bi chan, Quan ly mo duoc", () =>
            {
                var tho = svc.ListUsers().FirstOrDefault(u => u.Role == Role.Tho)
                    ?? svc.AddUser("Thợ test T13", Role.Tho);
                // V2-15 T13: guard S12/S13/S16 doc AppState.Tasks.CurrentUser (giong T6/T7 fix10)
                // — dat user tren svc cuc bo se khong toi view, phai dat tren AppState.Tasks.
                var adminUser = AppState.Tasks.CurrentUser;
                try
                {
                    AppState.Tasks.CurrentUser = tho;
                    var q = AppState.Quotes.ListQuotes(QuoteFilter.Default).First();
                    var qv = new QuoteEditView();
                    qv.Refresh(q.Id);
                    if (!AllText(qv).Contains("Chỉ Quản lý mới xem được báo giá."))
                        throw new InvalidOperationException("Tho mo truc tiep S12 phai thay cau chan quyen.");
                    var bv = new BomView();
                    bv.Refresh(q.Id);
                    if (!AllText(bv).Contains("Chỉ Quản lý mới xem được định mức vật tư."))
                        throw new InvalidOperationException("Tho mo truc tiep S13 phai thay cau chan quyen.");
                    var zv = new ZaloView();
                    zv.Refresh();
                    if (!AllText(zv).Contains("Chỉ Quản lý mới xem được Zalo Hub."))
                        throw new InvalidOperationException("Tho mo truc tiep S16 phai thay cau chan quyen.");
                }
                finally { AppState.Tasks.CurrentUser = adminUser; }
                var q2 = AppState.Quotes.ListQuotes(QuoteFilter.Default).First();
                var qv2 = new QuoteEditView();
                qv2.Refresh(q2.Id);
                if (AllText(qv2).Contains("Chỉ Quản lý mới xem được báo giá."))
                    throw new InvalidOperationException("Quan ly mo S12 khong duoc thay cau chan quyen.");
            });
            // V2-15 T13: Kanban 4 cot du 8 giai doan (T4, §H-9) — ten cot hien that.
            Check("V2-15 T13: Kanban 4 cot du 8 giai doan", () =>
            {
                var v = new KanbanView();
                v.Refresh();
                var text = AllText(v);
                foreach (var name in new[] { "Chuẩn bị", "Sản xuất", "Thi công", "Hoàn thiện & bàn giao" })
                    if (!text.Contains(name))
                        throw new InvalidOperationException($"Kanban thieu cot '{name}' (§H-9).");
            });
            // V2-15 T13: S1 co 3 che do xem + S2 co che do Workload (T10, §D5).
            Check("V2-15 T13: S1 co 3 che do xem, S2 co che do Workload", () =>
            {
                var list = new TaskListView();
                list.Refresh();
                if (FindButtonByContent(list, "Danh sách") is null
                    || FindButtonByContent(list, "Bảng") is null
                    || FindButtonByContent(list, "Eisenhower") is null)
                    throw new InvalidOperationException("S1 thieu nut chuyen che do [Danh sách | Bảng | Eisenhower] (§D5).");
                var kanban = new KanbanView();
                kanban.Refresh();
                if (FindButtonByContent(kanban, "Kanban") is null
                    || FindButtonByContent(kanban, "Tải theo người") is null)
                    throw new InvalidOperationException("S2 thieu nut chuyen che do [Kanban | Tải theo người] (§D5).");
            });
            // V2-15 T13: S12 co hang tieu de cot (E2, §H-8).
            Check("V2-15 T13: S12 co hang tieu de cot", () =>
            {
                var q = AppState.Quotes.CreateQuote("Khách T13", "0900000009", "Hà Nội", "Nhà T13");
                var g = AppState.Quotes.AddGroup(q.Id, "Lắp đặt", TemplateStep.LapDat);
                AppState.Quotes.AddItem(q.Id, g.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
                var v = new QuoteEditView();
                v.Refresh(q.Id);
                var text = AllText(v);
                foreach (var h in new[] { "Mô tả", "Số lượng", "Đơn vị", "Đơn giá", "Loại", "Thành tiền" })
                    if (!text.Contains(h))
                        throw new InvalidOperationException($"S12 thieu tieu de cot '{h}' (E2).");
            });
            // V2-15 T13: S16 chi 1 nut chinh khi co nhom (G2, §H-10) + het emoji 🔔 (G6).
            Check("V2-15 T13: S16 chi 1 nut chinh khi co nhom + het emoji chuong", () =>
            {
                var v = new ZaloView();
                v.Refresh();
                var primary = (Style)Application.Current.Resources["PrimaryButton"];
                var visible = FindAll<Button>(v, b => b.Style == primary && IsEffectivelyVisible(b));
                if (visible.Count != 1 || visible[0].Content as string != "Soạn Báo Cáo Tiến Độ")
                    throw new InvalidOperationException($"S16 co nhom phai co dung 1 nut chinh 'Soạn Báo Cáo Tiến Độ', hien tai: {visible.Count} ({string.Join(", ", visible.Select(b => b.Content as string))}) (G2).");
                if (FindAll<Button>(v).Any(b => (b.Content as string)?.Contains("🔔") == true))
                    throw new InvalidOperationException("S16 khong duoc con emoji 🔔 trong nut (G6).");
            });
            // V2-15 T13: S3 chip trong so ×N hien khi Weight > 1 (D4, §H-7).
            Check("V2-15 T13: S3 chip trong so xN hien khi Weight > 1", () =>
            {
                var items = svc.ListChecklist(todayTask.Id);
                if (items.Count == 0) throw new InvalidOperationException("Viec test thieu checklist.");
                try
                {
                    svc.SetChecklistWeight(items[0].Id, 3);
                    var v = new TaskDetailView();
                    v.Refresh(todayTask.Id);
                    if (!AllText(v).Contains("×3"))
                        throw new InvalidOperationException("S3 phai hien chip '×3' khi muc checklist co trong so 3 (§D4).");
                }
                finally { svc.SetChecklistWeight(items[0].Id, 1); }
            });
            // V2-15 T13: chuông thông báo + panel 360px (T8, §D1) — badge đếm đúng
            // số chưa đọc, bấm chuông mở panel hiện đúng tiêu đề thông báo vừa tạo.
            // AppState.Notifications chưa được gán trong Run() (chỉ StartApp thật mới
            // gán) nên check tự gán NotificationService trước khi new MainWindow();
            // MainWindow ctor đã gọi RefreshNotificationBell() nhưng vẫn gọi lại
            // Refresh trước khi assert vì badge/panel cập nhật qua Refresh đó.
            Check("V2-15 T13: Chuong thong bao + panel 360px hien dung tieu de + badge dem chua doc (T8)", () =>
            {
                if (AppState.Notifications is null) AppState.Notifications = new NotificationService(db);
                var userId = svc.CurrentUser.Id;
                var before = AppState.Notifications.ListUnread(userId).Count;
                var title = "Chuông T13: việc quá hạn";
                AppState.Notifications.Create(NotificationKind.Overdue, title,
                    "Việc 'Việc hôm nay có checklist' đã quá hạn.", todayTask.Id, userId);
                var w = new MainWindow();
                try
                {
                    w.RefreshNotificationBell();
                    var badgeText = FindByName<TextBlock>(w, "NotificationBadgeText")
                        ?? throw new InvalidOperationException("MainWindow thieu NotificationBadgeText.");
                    if (badgeText.Text != (before + 1).ToString())
                        throw new InvalidOperationException($"Badge chuong phai dem {before + 1} chua doc, hien tai: '{badgeText.Text}' (T8).");
                    var badge = FindByName<Border>(w, "NotificationBadge")
                        ?? throw new InvalidOperationException("MainWindow thieu NotificationBadge.");
                    if (badge.Visibility != Visibility.Visible)
                        throw new InvalidOperationException("Co thong bao chua doc thi badge chuong phai hien (T8).");
                    var bell = FindByName<Button>(w, "NotificationBellButton")
                        ?? throw new InvalidOperationException("MainWindow thieu nut chuong NotificationBellButton.");
                    bell.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var popup = FindByName<Popup>(w, "NotificationPopup")
                        ?? throw new InvalidOperationException("MainWindow thieu NotificationPopup.");
                    if (!popup.IsOpen)
                        throw new InvalidOperationException("Bam chuong thi panel thong bao phai mo (T8).");
                    if (popup.Child is not Border panel || panel.Width != 360)
                        throw new InvalidOperationException($"Panel thong bao phai rong 360px, hien tai: {(popup.Child as Border)?.Width} (T8).");
                    if (!AllText(popup).Contains(title))
                        throw new InvalidOperationException("Panel thong bao phai hien dung tieu de thong bao vua tao (T8).");
                    // Đóng panel lại (bấm chuông lần nữa) cho sạch trước khi đóng cửa sổ.
                    bell.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
                finally { w.Close(); }
            });
            // V2-15 T13: hộp xem trước báo cáo D3 (T11) + S16 vừa màn 768px (§H-10).
            // (i) Lái PreviewReportDialog trực tiếp theo mẫu DriveProgressReportDialog
            // (ShowDialog trên luồng chính + driver luồng phụ): khung 320px, bong bóng
            // đúng nội dung 13px, đủ 2 nút đúng thứ tự J11; bấm "Sửa lại" trả false.
            // (ii) S16 ở cửa sổ cao 768px: chọn nhóm trống mới tạo (ít nội dung nhất —
            // cột phải chỉ còn 4 mẫu nhắc, khung chat về MinHeight 400) để phép đo
            // không phụ thuộc số tin nhắn/thành viên của các nhóm tạo ở check trước;
            // ô nhập phải nhìn thấy được và nằm trong bounds cửa sổ. GIỚI HẠN: đây là
            // kiểm "vừa màn" với nhóm trống — nhóm đông thành viên/tin nhắn vẫn cuộn
            // được qua ScrollViewer ngoài (thiết kế G1: cuộn khi cửa sổ thấp hơn ~700px),
            // không assert nhóm đông cũng vừa khít 768px.
            Check("V2-15 T13: Hop xem truoc D3 dung 320px + S16 vua man 768px (T11)", () =>
            {
                // (i) Hộp xem trước.
                var sender = svc.CurrentUser.Name;
                var report = "📊 [BÁO CÁO TIẾN ĐỘ]\nCông trình: Nhà mẫu WPF\nTiến độ trung bình: 50%\nGhi chú thêm của quản lý.";
                var dlg = new PreviewReportDialog(sender, report);
                var driver = DrivePreviewReportDialog(report, sender);
                var result = dlg.ShowDialog();
                driver.GetAwaiter().GetResult();
                if (result != false)
                    throw new InvalidOperationException("Bam 'Sửa lại' trong hop xem truoc phai tra DialogResult=false (quay ve hop soan, khong luu).");
                // (ii) S16 ở cửa sổ cao 768px.
                var p = svc.ListProjects()[0];
                var g = AppState.Zalo.CreateGroup(p.Id, "[CT-2026] Nhóm T13 768px", "Khách T13", "0900000013");
                var w = new MainWindow();
                w.Height = 768;
                w.Show("ZaloHub");
                w.Show();
                try
                {
                    var zalo = FindFirst<ZaloView>(w)
                        ?? throw new InvalidOperationException("Khong tim thay ZaloView trong MainWindow.");
                    zalo.Refresh(g.Id);
                    w.UpdateLayout();
                    var input = FindByName<TextBox>(zalo, "InputBox")
                        ?? throw new InvalidOperationException("S16 thieu o nhap InputBox.");
                    if (!IsEffectivelyVisible(input))
                        throw new InvalidOperationException("S16 o 768px: o nhap (compose) phai nhin thay duoc (§H-10).");
                    if (input.ActualHeight <= 0 || input.ActualWidth <= 0)
                        throw new InvalidOperationException("S16 o 768px: o nhap chua duoc do kich thuoc sau layout.");
                    var pt = input.TransformToVisual(w).Transform(new Point(0, 0));
                    if (pt.Y < 0 || pt.Y + input.ActualHeight > w.ActualHeight
                        || pt.X < 0 || pt.X + input.ActualWidth > w.ActualWidth)
                        throw new InvalidOperationException($"S16 o 768px: o nhap phai nam trong cua so (Y={pt.Y:0}, cao={input.ActualHeight:0}, cua so cao={w.ActualHeight:0}) (§H-10).");
                }
                finally { w.Close(); }
            });
            _ = upcoming; // đã dùng để kiểm TodayFor ở trên (upc.Count == 2).
        }
        finally
        {
            try { Directory.Delete(tmp, true); } catch { /* bỏ qua khi dọn DB tạm */ }
        }
    }
}
