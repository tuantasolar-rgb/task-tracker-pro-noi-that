using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

/// <summary>
/// R5 — Sao lưu / khôi phục THẬT (thay chỗ giữ ở S6). Một nơi duy nhất cho cả
/// hai chiều (không nằm trong SampleService — sao lưu là về file DB, không phải
/// về dữ liệu mẫu).
///
/// Sao lưu = checkpoint WAL rồi copy file DB đang dùng ra file người dùng chọn +
/// ghi ngày giờ vào LastBackupAtUtc. Khôi phục = kiểm tra file sao lưu hợp lệ,
/// checkpoint + đóng AppDb hiện tại, copy đè file DB, mở lại AppDb mới — caller
/// (MainWindow) nhận AppDb mới và nối lại khung app qua AppState.Reinitialize.
/// Khôi phục GHI ĐÈ toàn bộ dữ liệu hiện tại nên chỉ người có
/// <c>settings.manage</c> (Quản lý mặc định) mới làm được; sao lưu (chỉ đọc +
/// ghi dấu thời gian) thì ai cũng làm được.
/// </summary>
public sealed class BackupService
{
    private readonly AppDb _db;

    public BackupService(AppDb db) => _db = db;

    /// <summary>
    /// Sao lưu DB đang dùng ra file đích (ghi đè nếu đã có). Trả về
    /// (đường dẫn, số byte, thời điểm sao lưu UTC). Ghi LastBackupAtUtc ngay.
    /// </summary>
    public (string Path, long Bytes, DateTime AtUtc) Backup(string destinationPath)
    {
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new RuleException("Chưa chọn file sao lưu.");
        _db.WalCheckpoint();
        File.Copy(_db.DbPath, destinationPath, overwrite: true);
        var at = DateTime.UtcNow;
        _db.SetSetting("LastBackupAtUtc", at.ToString("o"));
        return (destinationPath, new FileInfo(destinationPath).Length, at);
    }

    /// <summary>
    /// Khôi phục từ file sao lưu: kiểm tra file hợp lệ → checkpoint + ĐÓNG AppDb
    /// hiện tại → copy đè file DB → mở lại AppDb mới và trả về cho caller nối lại
    /// app. Service này (và AppDb cũ) không dùng được nữa sau khi gọi.
    /// </summary>
    public AppDb Restore(User actor, string backupPath)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        ValidateBackup(backupPath);
        var dbPath = _db.DbPath;
        if (string.Equals(Path.GetFullPath(backupPath), Path.GetFullPath(dbPath), StringComparison.OrdinalIgnoreCase))
            throw new RuleException("File sao lưu trùng với file DB đang dùng — chọn file khác.");
        _db.WalCheckpoint();
        _db.Dispose();
        // Đóng kết nối sạch sẽ xóa WAL; xóa tay phần còn sót (nếu có) để file WAL
        // cũ không áp lên file DB vừa copy đè.
        foreach (var suffix in new[] { "-wal", "-shm" })
        {
            try
            {
                var sidecar = dbPath + suffix;
                if (File.Exists(sidecar)) File.Delete(sidecar);
            }
            catch
            {
                // File tạm — mở lại DB vẫn an toàn vì WAL đã checkpoint trước khi đóng.
            }
        }

        File.Copy(backupPath, dbPath, overwrite: true);
        return new AppDb(dbPath);
    }

    /// <summary>File sao lưu hợp lệ = file tồn tại + mở được read-only + có bảng
    /// Users và Tasks của Task Tracker Pro (file 2.1.0 user_version 0 cũng hợp lệ —
    /// migration chạy khi mở lại). Không hợp lệ → RuleException.</summary>
    public static void ValidateBackup(string backupPath)
    {
        if (string.IsNullOrWhiteSpace(backupPath) || !File.Exists(backupPath))
            throw new RuleException("Không tìm thấy file sao lưu.");
        try
        {
            using var probe = new SqliteConnection($"Data Source={backupPath};Mode=ReadOnly");
            probe.Open();
            foreach (var table in new[] { "Users", "Tasks" })
            {
                using var cmd = probe.CreateCommand();
                cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $t;";
                cmd.Parameters.AddWithValue("$t", table);
                if ((long)cmd.ExecuteScalar()! == 0)
                    throw new RuleException("File sao lưu không phải dữ liệu Task Tracker Pro (thiếu bảng " + table + ").");
            }
        }
        catch (RuleException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new RuleException("File sao lưu không đọc được: " + ex.Message);
        }
    }
}
