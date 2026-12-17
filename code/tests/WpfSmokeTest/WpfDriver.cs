// R4 — Driver lái UI WPF, đúng mẫu đã rút ra từ việc 92 (xem ~/AGENTS.md).
// QUY TẮC BẮT BUỘC (mọi ticket sau dùng driver này đều phải giữ):
//  1. Mọi lệnh dispatcher SAU bước đóng hộp bắt buộc BeginInvoke (run #32:
//     Invoke đồng bộ sau khi vòng dispatcher lồng thoát = deadlock).
//  2. Bấm nút MỞ HỘP CON bắt buộc BeginInvoke (run #31/#34: Invoke đồng bộ
//     chờ hộp con đóng trong khi chính driver là luồng duy nhất lái hộp con).
//  3. Cú bấm ĐÓNG hộp (Lưu/Hủy/Đóng) bắt buộc BeginInvoke + chờ sự kiện Closed
//     của ĐÚNG hộp đó, timeout 10s, hết hạn ném TimeoutException để FAIL gọn
//     (run #37). KHÔNG dùng CloseOpenWindows bắn-quên (run #37/#38: lệnh đóng
//     tồn đọng sang lần mở sau, đóng NHẦM hộp vừa mở rồi treo ở GetResult).
//  4. Tìm nút thì dùng Invoke đồng bộ (báo lỗi ngay nếu nút thiếu) — chỉ cú
//     BẤM mới dùng BeginInvoke.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace WpfSmokeTest;

public static class WpfDriver
{
    /// <summary>Tìm control theo x:Name — chạy được cả từ luồng driver lẫn luồng UI.</summary>
    public static T? FindNamed<T>(Window window, string name)
        where T : class
    {
        if (window.Dispatcher.CheckAccess())
            return window.FindName(name) as T;
        return (T?)window.Dispatcher.Invoke(() => window.FindName(name) as T);
    }

    /// <summary>Tìm nút theo chữ hiển thị (tìm đồng bộ để báo lỗi ngay nếu nút thiếu).</summary>
    public static Button? FindButton(DependencyObject root, string content)
    {
        return (Button?)root.Dispatcher.Invoke(() => FindButtonCore(root, content));
    }

    private static Button? FindButtonCore(DependencyObject node, string content)
    {
        if (node is Button button && button.Content?.ToString() == content)
            return button;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            var found = FindButtonCore(VisualTreeHelper.GetChild(node, i), content);
            if (found is not null) return found;
        }

        return null;
    }

    /// <summary>Bấm nút bằng BeginInvoke — dùng cho nút MỞ HỘP CON và nút ĐÓNG hộp
    /// (quy tắc 2 + 3). Nút không mở hộp cũng nên bấm bằng hàm này cho an toàn.</summary>
    public static void ClickBeginInvoke(Button button)
    {
        button.Dispatcher.BeginInvoke(
            new Action(() => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent))),
            DispatcherPriority.Normal);
    }

    /// <summary>Bấm nút đóng hộp rồi CHỜ sự kiện Closed của ĐÚNG hộp đó (tối đa 10s).
    /// Hết hạn ném TimeoutException để FAIL gọn thay vì treo (quy tắc 3).</summary>
    public static void ClickClose(Window dialog, Button closeButton)
    {
        var closed = new ManualResetEventSlim(false);
        // Việc 148 (N-05, cùng họ gốc #2): dialog.Title đọc ngoài luồng UI
        // trong nhánh timeout sẽ ném "calling thread" thay vì TimeoutException
        // (sai loại lỗi, mất tên hộp) — đọc title trên luồng UI trước khi chờ.
        var title = (string)dialog.Dispatcher.Invoke(() => dialog.Title);
        dialog.Dispatcher.Invoke(() => { dialog.Closed += (_, _) => closed.Set(); });
        ClickBeginInvoke(closeButton);
        if (!closed.Wait(TimeSpan.FromSeconds(10)))
            throw new TimeoutException("Hop '" + title + "' khong dong sau 10 giay.");
    }
}
