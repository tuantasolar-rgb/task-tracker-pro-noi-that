// Ảnh lưu file ngoài DB — DB chỉ lưu đường dẫn + metadata (KE-HOACH mục 6).
// Nén ảnh về ≤ giới hạn đã chốt (~500KB–1MB) do lớp gọi thực hiện TRƯỚC khi
// gọi Store: WPF dùng ImageCompressor (BitmapEncoder), Web dùng canvas ở app.js.
// Core chỉ kiểm tra lại kích thước + ghi file + metadata, không bao giờ tin
// kích thước do client tự khai.

namespace TaskTrackerPro.Core;

public sealed class PhotoService
{
    private readonly TaskService _tasks;
    private readonly string _photoRoot;

    public PhotoService(TaskService tasks, string? photoRoot = null)
    {
        _tasks = tasks;
        _photoRoot = string.IsNullOrWhiteSpace(photoRoot)
            ? (string.IsNullOrWhiteSpace(tasks.Settings.PhotoFolder) ? AppPaths.PhotoDir : tasks.Settings.PhotoFolder)
            : photoRoot;
    }

    /// <summary>Lưu 1 ảnh đã nén vào Photos/TT-000001/, trả về bản ghi Photo. takenAtUtc lấy từ máy, không cho sửa tay.</summary>
    public Photo Store(long taskId, string sourcePath, PhotoKind kind, string note = "")
    {
        var task = _tasks.GetTask(taskId) ?? throw new RuleException("Việc không tồn tại.");
        var info = new FileInfo(sourcePath);
        if (!info.Exists) throw new RuleException("Không tìm thấy file ảnh.");
        if (info.Length > _tasks.Settings.MaxPhotoBytes)
            throw new RuleException($"Ảnh {info.Length / 1024} KB vượt giới hạn {_tasks.Settings.MaxPhotoBytes / 1024} KB — nén lại rồi lưu lại.");
        if (info.Length == 0) throw new RuleException("File ảnh rỗng.");

        var dir = Path.Combine(_photoRoot, task.Code);
        Directory.CreateDirectory(dir);
        // F2: tên file phải duy nhất tuyệt đối — mili-giây + 8 ký tự GUID. Chụp 2 ảnh cùng loại
        // trong cùng 1 giây là thao tác bình thường, không được lỗi trùng tên.
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
        var ext = info.Extension.ToLowerInvariant() is ".jpg" or ".jpeg" or ".png" ? info.Extension.ToLowerInvariant() : ".jpg";
        var fileName = $"{stamp}-{kind}-{Guid.NewGuid().ToString("N")[..8]}{ext}";
        var dest = Path.Combine(dir, fileName);
        try { File.Copy(sourcePath, dest, overwrite: false); }
        catch (IOException) { throw new RuleException("Không lưu được ảnh (trùng tên file) — chụp lại ảnh này."); }

        // Thumbnail: V1 dùng chung file đã nén (đã ≤1 MB); WPF hiển thị thu nhỏ bằng DecodePixelWidth,
        // không render lại mỗi lần cuộn. ThumbnailPath ghi cùng file để S3 hiển thị ngay.
        var relative = Path.GetRelativePath(_photoRoot, dest);
        return _tasks.AddPhoto(taskId, relative, relative, kind, info.Length, note, DateTime.UtcNow);
    }

    public string FullPath(Photo photo) => Path.Combine(_photoRoot, photo.RelativePath);

    public bool Exists(Photo photo) => File.Exists(FullPath(photo));

    /// <summary>V1.1: thư mục gốc kho ảnh (để hàm tạo ảnh giữ chỗ biết ghi file vào đâu).</summary>
    public string PhotoRoot => _photoRoot;

    /// <summary>V1.1: xóa file theo đường dẫn tương đối trong kho ảnh (không đụng DB).
    /// Đường dẫn phải nằm trong kho ảnh — từ chối đường dẫn thoát ra ngoài (chống path traversal).</summary>
    public void DeleteFileByRelativePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;
        var full = Path.GetFullPath(Path.Combine(_photoRoot, relativePath));
        if (!full.StartsWith(_photoRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            && !string.Equals(full, _photoRoot, StringComparison.Ordinal)) return;
        try { File.Delete(full); }
        catch (IOException) { /* file đang mở — bỏ qua, DB vẫn xóa */ }
        catch (UnauthorizedAccessException) { /* không có quyền xóa file — bỏ qua, DB vẫn xóa */ }
    }
}
