// SQLite — 1 máy 1 DB, offline-first, không đồng bộ ở V1.
// File DB: <AppData>\TaskTrackerPro\tasktracker.db (xem AppPaths).
// Ảnh lưu file ngoài DB, DB chỉ lưu đường dẫn + metadata.

using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

public static class AppPaths
{
    public static string BaseDir { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TaskTrackerPro");

    public static string DbPath => Path.Combine(BaseDir, "tasktracker.db");
    public static string PhotoDir => Path.Combine(BaseDir, "Photos");
    public static string BackupDir => Path.Combine(BaseDir, "Backups");
    public static string WebRoot => Path.Combine(AppContext.BaseDirectory, "wwwroot");

    public static void Ensure() => Directory.CreateDirectory(PhotoDir);
}

public sealed class AppDb : IDisposable
{
    private readonly SqliteConnection _conn;

    public AppDb(string dbPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        _conn = new SqliteConnection($"Data Source={dbPath}");
        _conn.Open();
        using var pragma = _conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL;";
        pragma.ExecuteNonQuery();
        CreateSchema();
    }

    public SqliteConnection Conn => _conn;

    /// <summary>Ghi toàn bộ WAL vào file .db chính rồi cắt WAL (F1). Phải gọi trước khi copy file DB đi sao lưu/khôi phục.</summary>
    public void WalCheckpoint()
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
        cmd.ExecuteNonQuery();
    }

    private void CreateSchema()
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL, Role INTEGER NOT NULL DEFAULT 2, IsActive INTEGER NOT NULL DEFAULT 1);
            CREATE TABLE IF NOT EXISTS Projects (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL UNIQUE, Name TEXT NOT NULL, Customer TEXT NOT NULL DEFAULT '',
                Address TEXT NOT NULL DEFAULT '', StartDate TEXT, EndDate TEXT,
                Manager TEXT NOT NULL DEFAULT '', Status TEXT NOT NULL DEFAULT 'Đang làm');
            CREATE TABLE IF NOT EXISTS Tasks (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL UNIQUE, Title TEXT NOT NULL, Description TEXT NOT NULL DEFAULT '',
                ProjectId INTEGER NOT NULL REFERENCES Projects(Id),
                Location TEXT NOT NULL, Stage INTEGER NOT NULL DEFAULT 1,
                AssignerId INTEGER NOT NULL REFERENCES Users(Id),
                AssigneeId INTEGER NOT NULL REFERENCES Users(Id),
                SupporterId INTEGER REFERENCES Users(Id),
                Priority INTEGER NOT NULL DEFAULT 1, Status INTEGER NOT NULL DEFAULT 0,
                StartDate TEXT, DueDate TEXT NOT NULL,
                CreatedAtUtc TEXT NOT NULL, UpdatedAtUtc TEXT NOT NULL, CompletedAtUtc TEXT);
            CREATE INDEX IF NOT EXISTS IX_Tasks_Project ON Tasks(ProjectId);
            CREATE INDEX IF NOT EXISTS IX_Tasks_Assignee ON Tasks(AssigneeId);
            CREATE INDEX IF NOT EXISTS IX_Tasks_Status ON Tasks(Status);
            CREATE TABLE IF NOT EXISTS ChecklistItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TaskId INTEGER NOT NULL REFERENCES Tasks(Id),
                Title TEXT NOT NULL, [Order] INTEGER NOT NULL DEFAULT 0,
                IsDone INTEGER NOT NULL DEFAULT 0, DoneAtUtc TEXT, DoneById INTEGER REFERENCES Users(Id));
            CREATE TABLE IF NOT EXISTS Photos (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TaskId INTEGER NOT NULL REFERENCES Tasks(Id),
                RelativePath TEXT NOT NULL, ThumbnailPath TEXT NOT NULL DEFAULT '',
                Kind INTEGER NOT NULL, TakenAtUtc TEXT NOT NULL,
                TakenById INTEGER NOT NULL REFERENCES Users(Id),
                Note TEXT NOT NULL DEFAULT '', FileSizeBytes INTEGER NOT NULL DEFAULT 0);
            CREATE TABLE IF NOT EXISTS MaterialRequests (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TaskId INTEGER NOT NULL REFERENCES Tasks(Id),
                Name TEXT NOT NULL, Quantity REAL NOT NULL DEFAULT 1, Unit TEXT NOT NULL DEFAULT '',
                Status INTEGER NOT NULL DEFAULT 0,
                RequestedById INTEGER NOT NULL REFERENCES Users(Id), RequestedAtUtc TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS Approvals (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TaskId INTEGER NOT NULL REFERENCES Tasks(Id),
                ApproverId INTEGER NOT NULL REFERENCES Users(Id),
                Approved INTEGER NOT NULL, Reason TEXT NOT NULL DEFAULT '',
                DecidedAtUtc TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS AuditLog (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TaskId INTEGER, UserId INTEGER NOT NULL REFERENCES Users(Id),
                Action TEXT NOT NULL, Detail TEXT NOT NULL DEFAULT '', AtUtc TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS Settings (
                Key TEXT PRIMARY KEY, Value TEXT NOT NULL DEFAULT '');
            CREATE TABLE IF NOT EXISTS SampleBatches (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL,
                CreatedById INTEGER NOT NULL REFERENCES Users(Id),
                Status INTEGER NOT NULL DEFAULT 0, DeletedAtUtc TEXT,
                RootCount INTEGER NOT NULL DEFAULT 0, DeletedCount INTEGER NOT NULL DEFAULT 0);
            -- V1.3: kho pha 1 — danh mục vật tư + phiếu nhập/xuất (1 kho xưởng, 1 phiếu = 1 vật tư).
            -- KHÔNG có cột SampleBatchId: không có vật tư mẫu (quyết Giám đốc V1.3-11 điểm 4).
            CREATE TABLE IF NOT EXISTS Materials (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL UNIQUE, Name TEXT NOT NULL, Unit TEXT NOT NULL DEFAULT '',
                [Group] INTEGER NOT NULL DEFAULT 5,
                OpeningStock REAL NOT NULL DEFAULT 0,
                WarnLevel REAL NOT NULL DEFAULT 0, CriticalLevel REAL NOT NULL DEFAULT 0,
                CreatedAtUtc TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS StockSlips (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL UNIQUE, Type INTEGER NOT NULL,
                MaterialId INTEGER NOT NULL REFERENCES Materials(Id),
                Quantity REAL NOT NULL, SlipDate TEXT NOT NULL,
                TaskId INTEGER REFERENCES Tasks(Id), ReceiverId INTEGER REFERENCES Users(Id),
                Supplier TEXT NOT NULL DEFAULT '', UnitPrice REAL,
                Note TEXT NOT NULL DEFAULT '',
                CreatedById INTEGER NOT NULL REFERENCES Users(Id), CreatedAtUtc TEXT NOT NULL,
                PoCode TEXT, QuoteCode TEXT);
            CREATE INDEX IF NOT EXISTS IX_StockSlips_Material ON StockSlips(MaterialId);
            CREATE INDEX IF NOT EXISTS IX_StockSlips_Type ON StockSlips(Type);
            CREATE INDEX IF NOT EXISTS IX_StockSlips_Date ON StockSlips(SlipDate);
            CREATE INDEX IF NOT EXISTS IX_StockSlips_Task ON StockSlips(TaskId);
            -- V2: báo giá / hợp đồng pha 1 — thương vụ + báo giá + nhóm/hạng mục + lịch sử trạng thái
            -- + BOM + hợp đồng + đợt thanh toán + đính kèm + nghiệm thu + baseline Gantt.
            -- KHÔNG có cột SampleBatchId: không có dữ liệu mẫu V2 (quyết Giám đốc V2-12 điểm 4).
            CREATE TABLE IF NOT EXISTS Deals (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CustomerName TEXT NOT NULL, CustomerPhone TEXT NOT NULL DEFAULT '',
                CustomerAddress TEXT NOT NULL DEFAULT '', ProjectName TEXT NOT NULL,
                Stage INTEGER NOT NULL DEFAULT 0,
                StageChangedAtUtc TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL);
            CREATE INDEX IF NOT EXISTS IX_Deals_Stage ON Deals(Stage);
            CREATE TABLE IF NOT EXISTS Quotes (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL UNIQUE, DealId INTEGER NOT NULL REFERENCES Deals(Id),
                CustomerName TEXT NOT NULL, CustomerPhone TEXT NOT NULL DEFAULT '',
                CustomerAddress TEXT NOT NULL DEFAULT '', ProjectName TEXT NOT NULL,
                QuoteDate TEXT NOT NULL, ValidDays INTEGER NOT NULL DEFAULT 30,
                VatPercent REAL NOT NULL DEFAULT 10, DepositPercent REAL NOT NULL DEFAULT 50,
                DiscountPercent REAL, DiscountAmount REAL,
                TermsText TEXT NOT NULL DEFAULT '', Exclusions TEXT NOT NULL DEFAULT '',
                ExtraUnitPriceNote TEXT NOT NULL DEFAULT '',
                Status INTEGER NOT NULL DEFAULT 0,
                CreatedById INTEGER NOT NULL REFERENCES Users(Id),
                CreatedAtUtc TEXT NOT NULL, UpdatedAtUtc TEXT NOT NULL,
                ProjectId INTEGER REFERENCES Projects(Id));
            CREATE INDEX IF NOT EXISTS IX_Quotes_Deal ON Quotes(DealId);
            CREATE INDEX IF NOT EXISTS IX_Quotes_Status ON Quotes(Status);
            CREATE TABLE IF NOT EXISTS QuoteGroups (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                QuoteId INTEGER NOT NULL REFERENCES Quotes(Id),
                Name TEXT NOT NULL, Step INTEGER NOT NULL DEFAULT 3, [Order] INTEGER NOT NULL DEFAULT 0);
            CREATE INDEX IF NOT EXISTS IX_QuoteGroups_Quote ON QuoteGroups(QuoteId);
            CREATE TABLE IF NOT EXISTS QuoteItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                QuoteId INTEGER NOT NULL REFERENCES Quotes(Id),
                GroupId INTEGER NOT NULL REFERENCES QuoteGroups(Id),
                Description TEXT NOT NULL, Quantity REAL NOT NULL DEFAULT 1,
                Unit TEXT NOT NULL DEFAULT '', UnitPrice INTEGER NOT NULL DEFAULT 0,
                Type INTEGER NOT NULL DEFAULT 0, [Order] INTEGER NOT NULL DEFAULT 0);
            CREATE INDEX IF NOT EXISTS IX_QuoteItems_Quote ON QuoteItems(QuoteId);
            CREATE INDEX IF NOT EXISTS IX_QuoteItems_Group ON QuoteItems(GroupId);
            CREATE TABLE IF NOT EXISTS QuoteStatusHistory (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                QuoteId INTEGER NOT NULL REFERENCES Quotes(Id),
                FromStatus INTEGER NOT NULL, ToStatus INTEGER NOT NULL,
                ChangedById INTEGER NOT NULL REFERENCES Users(Id),
                ChangedAtUtc TEXT NOT NULL, Reason TEXT NOT NULL DEFAULT '');
            CREATE TABLE IF NOT EXISTS BomLines (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                QuoteId INTEGER NOT NULL REFERENCES Quotes(Id),
                QuoteItemId INTEGER NOT NULL REFERENCES QuoteItems(Id),
                MaterialId INTEGER NOT NULL REFERENCES Materials(Id),
                NetQty REAL NOT NULL, WastePercent REAL NOT NULL DEFAULT 0,
                Unit TEXT NOT NULL DEFAULT '', UnitPrice INTEGER NOT NULL DEFAULT 0);
            CREATE INDEX IF NOT EXISTS IX_BomLines_Quote ON BomLines(QuoteId);
            CREATE INDEX IF NOT EXISTS IX_BomLines_Item ON BomLines(QuoteItemId);
            CREATE TABLE IF NOT EXISTS Contracts (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL UNIQUE, QuoteId INTEGER NOT NULL UNIQUE REFERENCES Quotes(Id),
                CustomerName TEXT NOT NULL, ProjectName TEXT NOT NULL,
                TotalValue INTEGER NOT NULL DEFAULT 0, SignDate TEXT,
                Status INTEGER NOT NULL DEFAULT 0, CancelReason TEXT NOT NULL DEFAULT '',
                CreatedById INTEGER NOT NULL REFERENCES Users(Id), CreatedAtUtc TEXT NOT NULL);
            CREATE INDEX IF NOT EXISTS IX_Contracts_Status ON Contracts(Status);
            CREATE TABLE IF NOT EXISTS PaymentInstallments (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ContractId INTEGER NOT NULL REFERENCES Contracts(Id),
                [Order] INTEGER NOT NULL DEFAULT 0, Amount INTEGER NOT NULL DEFAULT 0,
                DueDate TEXT NOT NULL, Status INTEGER NOT NULL DEFAULT 0,
                PaidAtUtc TEXT, PaymentMethod TEXT NOT NULL DEFAULT '');
            CREATE INDEX IF NOT EXISTS IX_Installments_Contract ON PaymentInstallments(ContractId);
            CREATE TABLE IF NOT EXISTS ContractAttachments (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ContractId INTEGER NOT NULL REFERENCES Contracts(Id),
                RelativePath TEXT NOT NULL, FileName TEXT NOT NULL DEFAULT '',
                FileSizeBytes INTEGER NOT NULL DEFAULT 0,
                UploadedById INTEGER NOT NULL REFERENCES Users(Id), UploadedAtUtc TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS Acceptances (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TaskId INTEGER NOT NULL REFERENCES Tasks(Id),
                CustomerName TEXT NOT NULL, CustomerPhone TEXT NOT NULL DEFAULT '',
                ConfirmedByManagerId INTEGER NOT NULL REFERENCES Users(Id),
                ConfirmedAtUtc TEXT NOT NULL);
            CREATE INDEX IF NOT EXISTS IX_Acceptances_Task ON Acceptances(TaskId);
            CREATE TABLE IF NOT EXISTS ProjectBaselines (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProjectId INTEGER NOT NULL REFERENCES Projects(Id),
                TaskId INTEGER NOT NULL REFERENCES Tasks(Id),
                PlannedStart TEXT, PlannedEnd TEXT NOT NULL,
                SetAtUtc TEXT NOT NULL, SetById INTEGER NOT NULL REFERENCES Users(Id));
            CREATE INDEX IF NOT EXISTS IX_Baselines_Project ON ProjectBaselines(ProjectId);
            """;
        cmd.ExecuteNonQuery();

        // V1.1: cột SampleBatchId cho DB đã có từ V1 (migrate tại chỗ, không tạo DB mới).
        // Thêm cột chỉ khi chưa có — ALTER TABLE trên SQLite không có IF NOT EXISTS.
        foreach (var table in new[] { "Projects", "Tasks", "ChecklistItems", "Photos", "MaterialRequests", "Approvals" })
        {
            using var info = _conn.CreateCommand();
            info.CommandText = $"PRAGMA table_info({table});";
            var has = false;
            using (var r = info.ExecuteReader())
                while (r.Read())
                    if (r.GetString(1) == "SampleBatchId") { has = true; break; }
            if (has) continue;
            using var add = _conn.CreateCommand();
            add.CommandText = $"ALTER TABLE {table} ADD COLUMN SampleBatchId INTEGER REFERENCES SampleBatches(Id);";
            add.ExecuteNonQuery();
        }
        using (var idx = _conn.CreateCommand())
        {
            idx.CommandText = """
                CREATE INDEX IF NOT EXISTS IX_Tasks_Sample ON Tasks(SampleBatchId);
                CREATE INDEX IF NOT EXISTS IX_Projects_Sample ON Projects(SampleBatchId);
                CREATE INDEX IF NOT EXISTS IX_Photos_Sample ON Photos(SampleBatchId);
                CREATE INDEX IF NOT EXISTS IX_Materials_Sample ON MaterialRequests(SampleBatchId);
                """;
            idx.ExecuteNonQuery();
        }

        // Người dùng mặc định duy nhất khi mở app lần đầu (không phải dữ liệu mẫu nghiệp vụ):
        // 1 tài khoản Quản lý để đăng nhập / giao việc. Đổi tên + thêm người ở Cài đặt (S6).
        using var count = _conn.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM Users;";
        if ((long)count.ExecuteScalar()! == 0)
        {
            using var seed = _conn.CreateCommand();
            seed.CommandText = "INSERT INTO Users (Name, Role, IsActive) VALUES ('Quản lý', 0, 1);";
            seed.ExecuteNonQuery();
        }
    }

    public string GetSetting(string key, string fallback)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "SELECT Value FROM Settings WHERE Key = $k;";
        cmd.Parameters.AddWithValue("$k", key);
        return cmd.ExecuteScalar() as string ?? fallback;
    }

    public void SetSetting(string key, string value)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Settings (Key, Value) VALUES ($k, $v) " +
                          "ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;";
        cmd.Parameters.AddWithValue("$k", key);
        cmd.Parameters.AddWithValue("$v", value);
        cmd.ExecuteNonQuery();
    }

    public AppSettings LoadSettings() => new()
    {
        MaxPhotoBytes = long.TryParse(GetSetting("MaxPhotoBytes", "1048576"), out var m) ? m : 1_048_576,
        ProjectPhotoWarnBytes = long.TryParse(GetSetting("ProjectPhotoWarnBytes", "524288000"), out var w) ? w : 524_288_000,
        BackupWarnDays = int.TryParse(GetSetting("BackupWarnDays", "7"), out var d) ? d : 7,
        PhotoFolder = GetSetting("PhotoFolder", AppPaths.PhotoDir),
        BackupFolder = GetSetting("BackupFolder", AppPaths.BackupDir),
        LastBackupAtUtc = DateTime.TryParse(GetSetting("LastBackupAtUtc", ""), out var t) ? t : null,
        CompanyName = GetSetting("CompanyName", ""),
        CompanyAddress = GetSetting("CompanyAddress", ""),
        CompanyContact = GetSetting("CompanyContact", ""),
    };

    public void SaveSettings(AppSettings s)
    {
        SetSetting("MaxPhotoBytes", s.MaxPhotoBytes.ToString());
        SetSetting("ProjectPhotoWarnBytes", s.ProjectPhotoWarnBytes.ToString());
        SetSetting("BackupWarnDays", s.BackupWarnDays.ToString());
        SetSetting("PhotoFolder", s.PhotoFolder);
        SetSetting("BackupFolder", s.BackupFolder);
        SetSetting("LastBackupAtUtc", s.LastBackupAtUtc?.ToString("o") ?? "");
        SetSetting("CompanyName", s.CompanyName);
        SetSetting("CompanyAddress", s.CompanyAddress);
        SetSetting("CompanyContact", s.CompanyContact);
    }

    public void Dispose() => _conn.Dispose();
}
