using Xunit;

// R3 — tắt chạy song song các test collection trong assembly này.
// (Gốc race CI run 48299193423 attempt #2 — xem ghi chú đầy đủ ở
// R3TestIsolationTests.cs. Test body nhiều class vẫn đọc static AppState
// nên chỉ tắt song song mới chặn hết race; helper nguyên tử chỉ chặn
// được cửa sổ capture ở ctor.)
// Khóa bằng test R3TestIsolationTests.Assembly_DisablesTestParallelization.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
