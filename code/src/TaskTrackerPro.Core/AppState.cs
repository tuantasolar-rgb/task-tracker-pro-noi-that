namespace TaskTrackerPro.Core;

/// <summary>
/// R3 — Composition root của app (kế hoạch 110 §1.3-A1): NƠI DUY NHẤT gán
/// <see cref="Tasks"/> (khởi tạo app trong App.xaml.cs) + test setup. Mọi view/service
/// chỉ ĐỌC AppState.Tasks.CurrentUser, không tự tạo TaskState riêng.
/// </summary>
public static class AppState
{
    private static readonly object _sync = new();

    public static AppDb? Db { get; private set; }

    public static TaskState? Tasks { get; private set; }

    /// <summary>Khởi tạo 1 lần lúc mở app (lũy đẳng — gọi lại không thay instance).</summary>
    public static void Initialize(AppDb db)
    {
        lock (_sync)
        {
            Db ??= db;
            Tasks ??= new TaskState(db);
        }
    }

    /// <summary>Chỉ dùng trong test: reset + khởi tạo NGUYÊN TỬ rồi TRẢ VỀ TaskState
    /// vừa tạo — test capture giá trị trả về, KHÔNG đọc lại static sau đó.
    /// (Gốc race CI run 48299193423 attempt #2 — xem ghi chú đầy đủ ở
    /// R3TestIsolationTests.cs. Kèm [assembly: CollectionBehavior
    /// (DisableTestParallelization)] ở test project.)</summary>
    public static TaskState InitializeForTests(AppDb db)
    {
        lock (_sync)
        {
            Db = db;
            Tasks = new TaskState(db);
            return Tasks;
        }
    }

    /// <summary>
    /// R5 — Mở lại DB sau khôi phục sao lưu: thay AppDb + TaskState đang chạy bằng
    /// DB vừa mở lại (đọc live CurrentUser từ TaskState mới). Chỉ MainWindow gọi,
    /// trên luồng UI, sau khi AppDb cũ đã Dispose. Không dùng trong test thường
    /// (test dùng <see cref="InitializeForTests"/>).
    /// </summary>
    public static TaskState Reinitialize(AppDb db)
    {
        lock (_sync)
        {
            Db = db;
            Tasks = new TaskState(db);
            return Tasks;
        }
    }

    /// <summary>Chỉ dùng trong test (harness tạo DB tạm mới mỗi test) — reset static state.</summary>
    public static void ResetForTests()
    {
        lock (_sync)
        {
            Db = null;
            Tasks = null;
        }
    }
}
