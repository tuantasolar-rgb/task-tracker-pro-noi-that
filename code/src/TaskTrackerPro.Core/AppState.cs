namespace TaskTrackerPro.Core;

/// <summary>
/// R3 — Composition root của app (kế hoạch 110 §1.3-A1): NƠI DUY NHẤT gán
/// <see cref="Tasks"/> (khởi tạo app trong App.xaml.cs) + test setup. Mọi view/service
/// chỉ ĐỌC AppState.Tasks.CurrentUser, không tự tạo TaskState riêng.
/// </summary>
public static class AppState
{
    public static AppDb? Db { get; private set; }

    public static TaskState? Tasks { get; private set; }

    /// <summary>Khởi tạo 1 lần lúc mở app (lũy đẳng — gọi lại không thay instance).</summary>
    public static void Initialize(AppDb db)
    {
        Db ??= db;
        Tasks ??= new TaskState(db);
    }

    /// <summary>Chỉ dùng trong test (harness tạo DB tạm mới mỗi test) — reset static state.</summary>
    public static void ResetForTests()
    {
        Db = null;
        Tasks = null;
    }
}
