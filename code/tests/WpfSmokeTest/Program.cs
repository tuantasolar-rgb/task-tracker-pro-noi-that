// R0 — WpfSmokeTest skeleton: khung rỗng, 0 check.
// CHỈ CHẠY THẬT TRÊN WINDOWS (WPF không chạy trên Linux — trên Linux chỉ build).
// Harness thật (render MainWindow/Views với dữ liệu thật) viết ở R4.
// Seam: exit code — 0 = khung chạy được, khác 0 = lỗi khung.
// Dòng typeof dưới đây giữ liên kết biên dịch tới assembly Wpf (chứng minh
// WpfSmokeTest build cùng solution và thấy được App của app thật).
Console.WriteLine("Task Tracker Pro 3.0.0 - WpfSmokeTest skeleton (R0)");
Console.WriteLine("Checks: 0 - khung rong, harness that o R4");
Console.WriteLine("Wpf App type: " + typeof(TaskTrackerPro.Wpf.App).FullName);
return 0;
