// R4 — Chó canh MessageBox (bài học việc 92 run #35): ViewHelper.Run bắt lỗi
// rồi hiện MessageBox modal — nếu hộp mở ra trong lúc driver đang bấm nút thì
// cả driver lẫn luồng chính đều kẹt, không in được FAIL. Luồng riêng này định kỳ
// đóng hộp Win32 lớp #32770 tiêu đề "Task Tracker Pro" (PostMessage WM_CLOSE)
// để test FAIL gọn ở assert sau thay vì treo. Chỉ đóng lớp #32770 nên cửa sổ
// WPF không bị chạm tới.
using System.Runtime.InteropServices;
using System.Text;

namespace WpfSmokeTest;

public sealed class MessageBoxWatchdog
{
    private const int WmClose = 0x0010;

    private readonly EnumWindowsProc _callback;
    private Thread? _thread;
    private volatile bool _stop;

    public MessageBoxWatchdog() => _callback = CloseIfMessageBox;

    public void Start()
    {
        _thread = new Thread(Loop) { IsBackground = true, Name = "MessageBoxWatchdog" };
        _thread.Start();
    }

    public void Stop() => _stop = true;

    private void Loop()
    {
        while (!_stop)
        {
            try
            {
                EnumWindows(_callback, IntPtr.Zero);
            }
            catch
            {
                // Chó canh không được làm chết test — lỗi thì bỏ qua lượt này.
            }

            Thread.Sleep(500);
        }
    }

    private bool CloseIfMessageBox(IntPtr hWnd, IntPtr lParam)
    {
        var cls = new StringBuilder(64);
        GetClassName(hWnd, cls, cls.Capacity);
        if (cls.ToString() != "#32770") return true;
        var title = new StringBuilder(256);
        GetWindowText(hWnd, title, title.Capacity);
        if (title.ToString().StartsWith("Task Tracker Pro", StringComparison.Ordinal))
            PostMessage(hWnd, WmClose, IntPtr.Zero, IntPtr.Zero);
        return true;
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
