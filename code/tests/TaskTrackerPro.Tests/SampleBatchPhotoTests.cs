// Lát O2 (việc 83, V2-13): CreateBatch không có hàm tạo ảnh → 0 dòng Photo giữ chỗ
// (không còn dòng trỏ file chưa tồn tại); đợt mẫu có generator vẫn đủ 9 ảnh.
// Đếm qua interface public (ListTasks + ListPhotos), không đếm bằng SQL.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class SampleBatchPhotoTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly PhotoService _photos;
    private readonly User _admin;

    public SampleBatchPhotoTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-o2-" + Guid.NewGuid().ToString("N")[..8]);
        _db = new AppDb(Path.Combine(_tmp, "test.db"));
        _admin = new TaskService(_db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
        _svc = new TaskService(_db, _admin);
        _photos = new PhotoService(_svc, Path.Combine(_tmp, "Photos"));
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    private int CountSamplePhotos()
    {
        var (tasks, _) = _svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 });
        return tasks.SelectMany(t => _svc.ListPhotos(t.Id)).Count();
    }

    private static string StubPng(string dir, string fileName, string label)
    {
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, fileName), new byte[] { 0x89, 0x50, 0x4E, 0x47 });
        return $"mau/{fileName}";
    }

    [Fact]
    public void CreateBatch_WithoutImageGenerator_CreatesZeroPlaceholderPhotos()
    {
        var samples = new SampleDataService(_db, _svc, _photos, null);
        var batch = samples.CreateBatch(_admin);
        var (_, total) = _svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 });
        Assert.Equal(12, total);
        Assert.Equal(0, CountSamplePhotos());
        _ = batch;
    }

    [Fact]
    public void CreateBatch_WithImageGenerator_CreatesNinePlaceholderPhotos()
    {
        var samples = new SampleDataService(_db, _svc, _photos, StubPng);
        samples.CreateBatch(_admin);
        Assert.Equal(9, CountSamplePhotos());
    }
}
