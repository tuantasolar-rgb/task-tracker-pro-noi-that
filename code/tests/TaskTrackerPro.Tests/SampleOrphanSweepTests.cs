// Lát O1 (việc 83, V2-13): quét dọn file mau_* mồ côi khi mở app + vòng xóa file
// sau commit của DeleteBatch chịu lỗi từng file.
// Đếm/đọc qua interface public (ListTasks + ListPhotos); file mồ côi tạo trực
// tiếp trên đĩa như khi app chết giữa commit → xóa file.
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class SampleOrphanSweepTests : IDisposable
{
    private readonly string _tmp;
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly PhotoService _photos;
    private readonly User _admin;

    public SampleOrphanSweepTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-o1-" + Guid.NewGuid().ToString("N")[..8]);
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

    private static string StubPng(string dir, string fileName, string label)
    {
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, fileName), new byte[] { 0x89, 0x50, 0x4E, 0x47 });
        return $"mau/{fileName}";
    }

    [Fact]
    public void SweepOrphanSamplePhotos_DeletesOnlyUnreferencedMauFiles()
    {
        var samples = new SampleDataService(_db, _svc, _photos, StubPng);
        samples.CreateBatch(_admin);
        var mauDir = Path.Combine(_tmp, "Photos", "mau");
        // File mồ côi: tên mau_* nhưng không dòng Photo nào trỏ tới.
        var orphan = Path.Combine(mauDir, "mau_truoc_99.png");
        File.WriteAllBytes(orphan, new byte[] { 1 });
        // File không mang tiền tố mau_*: không được đụng.
        var other = Path.Combine(mauDir, "anh-that.png");
        File.WriteAllBytes(other, new byte[] { 2 });
        // File mẫu thật (đang được 1 dòng Photo trỏ): phải còn.
        var (tasks, _) = _svc.ListTasks(new TaskFilter { Sample = SampleFilter.OnlySamples, PageSize = 1000 });
        var allPhotos = tasks.SelectMany(t => _svc.ListPhotos(t.Id)).ToList();
        var kept = Path.Combine(_tmp, "Photos", allPhotos[0].RelativePath);

        var deleted = samples.SweepOrphanSamplePhotos();

        Assert.Equal(1, deleted);
        Assert.False(File.Exists(orphan));
        Assert.True(File.Exists(other));
        Assert.True(File.Exists(kept));
    }

    [Fact]
    public void SweepOrphanSamplePhotos_MissingMauDir_ReturnsZeroWithoutThrowing()
    {
        var samples = new SampleDataService(_db, _svc, _photos, StubPng);
        Assert.Equal(0, samples.SweepOrphanSamplePhotos());
    }

    [Fact]
    public void DeleteBatch_PoisonedPhotoPath_DoesNotThrow()
    {
        var samples = new SampleDataService(_db, _svc, _photos, StubPng);
        var batch = samples.CreateBatch(_admin);
        // Làm hỏng 1 đường dẫn ảnh đã lưu (ký tự NUL) — PhotoService không bắt
        // được ArgumentException từ GetFullPath; vòng xóa file sau commit phải
        // chịu lỗi từng file thì lần xóa đợt vẫn xong.
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE Photos SET RelativePath = $p WHERE Id = (SELECT MIN(Id) FROM Photos WHERE SampleBatchId = $b)";
            cmd.Parameters.AddWithValue("$p", "mau/bad\0name.png");
            cmd.Parameters.AddWithValue("$b", batch.Id);
            cmd.ExecuteNonQuery();
        }
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT RelativePath FROM Photos WHERE Id = (SELECT MIN(Id) FROM Photos WHERE SampleBatchId = $b)";
            cmd.Parameters.AddWithValue("$b", batch.Id);
            Assert.Contains('\0', (string)cmd.ExecuteScalar()!);
        }

        var deleted = samples.DeleteBatch(_admin, batch.Id);

        Assert.True(deleted > 0);
        Assert.Equal(SampleBatchStatus.Deleted, samples.GetBatch(batch.Id)!.Status);
    }
}
