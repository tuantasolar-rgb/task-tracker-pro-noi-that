// SQLite — 1 máy 1 DB, offline-first, không đồng bộ ở V1.
// File DB: <AppData>\TaskTrackerPro\tasktracker.db (xem AppPaths).
// Ảnh lưu file ngoài DB, DB chỉ lưu đường dẫn + metadata.
// BẢN XÂY LẠI v3.0.0 (nhánh rebuild, việc 112, ticket R1): schema mới đủ bảng/cột ngay
// trong CreateSchema() + PRAGMA user_version + migration 1 lần từ DB cũ 2.1.0 (§3.4).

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
    /// <summary>R1: phiên bản schema bản xây lại (ghi vào PRAGMA user_version).
    /// DB cũ 2.1.0 không có versioning nên user_version = 0 → nhận biết để migration.</summary>
    public const int SchemaVersion = 3;

    private readonly SqliteConnection _conn;

    /// <summary>R5: đường dẫn file DB đang mở (BackupService copy/khôi phục đúng file này).</summary>
    public string DbPath { get; }

    public AppDb(string dbPath)
    {
        DbPath = dbPath;
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        // Pooling=False (R5): app chỉ dùng 1 kết nối duy nhất nên pooling không
        // có ích, mà còn giữ handle + file -wal mở sau Dispose — (a) test mở hàng
        // trăm DB tạm trong 1 process sẽ rò rỉ -wal (~800KB schema+seed chưa
        // checkpoint/DB) tới khi tmpfs 512M đầy giữa chừng (SQLITE_FULL ở lần mở
        // AppDb thứ ~170 của harness); (b) Restore: AppDb mới mở cùng đường dẫn
        // sẽ nhận lại handle cũ trong pool và thấy dữ liệu TRƯỚC khi khôi phục.
        // Tắt pooling thì Dispose đóng thật + checkpoint + xóa -wal.
        _conn = new SqliteConnection($"Data Source={dbPath};Pooling=False");
        _conn.Open();
        using var pragma = _conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL;";
        pragma.ExecuteNonQuery();
        EnsureSchema();
    }

    public SqliteConnection Conn => _conn;

    /// <summary>Ghi toàn bộ WAL vào file .db chính rồi cắt WAL (F1). Phải gọi trước khi copy file DB đi sao lưu/khôi phục.</summary>
    public void WalCheckpoint()
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
        cmd.ExecuteNonQuery();
    }

    private void EnsureSchema()
    {
        var version = GetUserVersion();
        var legacy = version < SchemaVersion && TableExists("Users");
        CreateSchema();
        // R9: 2 cột ngày/người hoàn thành phiếu kho (§C-S9: hộp chi tiết hiện trạng thái +
        // ngày hoàn thành + người hoàn thành). Chạy LUÔN trên mọi DB (kể cả DB v3 đã có —
        // MigrateLegacy chỉ chạy cho DB 2.1.0 nên không chạm được DB v3; EnsureColumn có
        // guard nên chạy lại không lỗi). DB mới đã có 2 cột này trong CREATE TABLE.
        EnsureR9Columns();
        // R13: cờ "Hiện khi xuất PDF" của nhóm hạng mục (§C-S12). Chạy LUÔN như
        // EnsureR9Columns (DB v3 đã tạo trước R13 thiếu cột → tự thêm, mặc định 1).
        EnsureR13Columns();
        // Việc 128 (STD-N8): cột Slug ổn định cho ReminderTemplates (DB đã có thiếu
        // cột → tự thêm, mặc định '' — seed dưới đây backfill Slug theo tên).
        EnsureViec128Columns();
        // Việc 130, W5 (SPEC-G8): phiếu ngược nối về phiếu gốc (DB đã có thiếu
        // cột → tự thêm, mặc định NULL — phiếu ngược cũ không nối được, không backfill).
        EnsureViec130W5Columns();
        // Việc 130, W4 (SuggestedPrice): đơn giá đề xuất của vật tư (DB đã có thiếu
        // cột → tự thêm, mặc định NULL = chưa nhập — không backfill từ AvgCost,
        // vì SuggestedPrice chỉ là gợi ý do người dùng nhập, không suy ra từ giá vốn).
        EnsureSuggestedPriceColumn();
        // Roles phải có TRƯỚC MigrateLegacy: BackfillUsersRoleId gán Users.RoleId = Role,
        // FK Users.RoleId → Roles(Id) sẽ chết nếu bảng Roles còn trống.
        SeedRoles();
        if (legacy)
        {
            MigrateLegacy();
        }

        // Việc 127 (STD-C4 + SPEC-N1): backfill 1 lần, có cờ setting — DB đã backfill
        // rồi thì bỏ qua (không chạy lại mỗi lần mở app). Chạy sau MigrateLegacy để
        // DB cũ 2.1.0 đã có đúng hình bảng trước khi backfill chạm vào.
        EnsureViec127Backfills();
        // Việc 128 (bổ sung (a)): sửa lại các dòng Milestone đã ghi sai bởi
        // BackfillContractInstallments cũ ('Đợt {Order}' 0-based) — chạy sau
        // MigrateLegacy để DB cũ mở lần đầu cũng được sửa ngay trong lượt mở đó.
        EnsureViec128MilestoneBackfill();
        CreateDeferredIndexes();
        SeedDefaults();
        if (version < SchemaVersion)
        {
            SetUserVersion(SchemaVersion);
        }
    }

    private long GetUserVersion()
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "PRAGMA user_version;";
        return (long)cmd.ExecuteScalar()!;
    }

    private void SetUserVersion(int version)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = $"PRAGMA user_version = {version};";
        cmd.ExecuteNonQuery();
    }

    private bool TableExists(string table)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $t;";
        cmd.Parameters.AddWithValue("$t", table);
        return (long)cmd.ExecuteScalar()! > 0;
    }

    private void CreateSchema()
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = """
                        -- R1: vai trò + quyền theo vai trò (spec V2.1 §B2). Id khớp enum Role (0–4).
                        CREATE TABLE IF NOT EXISTS Roles (
                            Id INTEGER PRIMARY KEY,
                            Name TEXT NOT NULL, IsBuiltIn INTEGER NOT NULL DEFAULT 1,
                            SortOrder INTEGER NOT NULL DEFAULT 0);
                        CREATE TABLE IF NOT EXISTS RolePermissions (
                            RoleId INTEGER NOT NULL REFERENCES Roles(Id),
                            PermissionKey TEXT NOT NULL, Granted INTEGER NOT NULL DEFAULT 1,
                            PRIMARY KEY (RoleId, PermissionKey));
                        CREATE TABLE IF NOT EXISTS Users (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Name TEXT NOT NULL, Role INTEGER NOT NULL DEFAULT 2, IsActive INTEGER NOT NULL DEFAULT 1,
                            RoleId INTEGER REFERENCES Roles(Id));
                        CREATE TABLE IF NOT EXISTS Projects (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Code TEXT NOT NULL UNIQUE, Name TEXT NOT NULL, Customer TEXT NOT NULL DEFAULT '',
                            Address TEXT NOT NULL DEFAULT '', StartDate TEXT, EndDate TEXT,
                            Manager TEXT NOT NULL DEFAULT '', Status TEXT NOT NULL DEFAULT 'Đang làm',
                            SampleBatchId INTEGER REFERENCES SampleBatches(Id));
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
                            CreatedAtUtc TEXT NOT NULL, UpdatedAtUtc TEXT NOT NULL, CompletedAtUtc TEXT,
                            LaborCost REAL NOT NULL DEFAULT 0, SampleBatchId INTEGER REFERENCES SampleBatches(Id));
                        CREATE INDEX IF NOT EXISTS IX_Tasks_Project ON Tasks(ProjectId);
                        CREATE INDEX IF NOT EXISTS IX_Tasks_Assignee ON Tasks(AssigneeId);
                        CREATE INDEX IF NOT EXISTS IX_Tasks_Status ON Tasks(Status);
                        CREATE TABLE IF NOT EXISTS ChecklistItems (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            TaskId INTEGER NOT NULL REFERENCES Tasks(Id),
                            Title TEXT NOT NULL, [Order] INTEGER NOT NULL DEFAULT 0,
                            IsDone INTEGER NOT NULL DEFAULT 0, DoneAtUtc TEXT, DoneById INTEGER REFERENCES Users(Id),
                            Weight INTEGER NOT NULL DEFAULT 1, SampleBatchId INTEGER REFERENCES SampleBatches(Id));
                        CREATE TABLE IF NOT EXISTS Photos (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            TaskId INTEGER NOT NULL REFERENCES Tasks(Id),
                            RelativePath TEXT NOT NULL, ThumbnailPath TEXT NOT NULL DEFAULT '',
                            Kind INTEGER NOT NULL, TakenAtUtc TEXT NOT NULL,
                            TakenById INTEGER NOT NULL REFERENCES Users(Id),
                            Note TEXT NOT NULL DEFAULT '', FileSizeBytes INTEGER NOT NULL DEFAULT 0,
                            SampleBatchId INTEGER REFERENCES SampleBatches(Id));
                        CREATE TABLE IF NOT EXISTS MaterialRequests (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            TaskId INTEGER NOT NULL REFERENCES Tasks(Id),
                            Name TEXT NOT NULL, Quantity REAL NOT NULL DEFAULT 1, Unit TEXT NOT NULL DEFAULT '',
                            Status INTEGER NOT NULL DEFAULT 0,
                            RequestedById INTEGER NOT NULL REFERENCES Users(Id), RequestedAtUtc TEXT NOT NULL,
                            SampleBatchId INTEGER REFERENCES SampleBatches(Id));
                        CREATE TABLE IF NOT EXISTS Approvals (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            TaskId INTEGER NOT NULL REFERENCES Tasks(Id),
                            ApproverId INTEGER NOT NULL REFERENCES Users(Id),
                            Approved INTEGER NOT NULL, Reason TEXT NOT NULL DEFAULT '',
                            DecidedAtUtc TEXT NOT NULL, SampleBatchId INTEGER REFERENCES SampleBatches(Id));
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
                            AvgCost REAL NOT NULL DEFAULT 0,
                            SuggestedPrice INTEGER,
                            CreatedAtUtc TEXT NOT NULL);
                        CREATE TABLE IF NOT EXISTS StockSlips (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Code TEXT NOT NULL UNIQUE, Type INTEGER NOT NULL,
                            MaterialId INTEGER NOT NULL REFERENCES Materials(Id),
                            Quantity REAL NOT NULL, SlipDate TEXT NOT NULL,
                            TaskId INTEGER REFERENCES Tasks(Id), ReceiverId INTEGER REFERENCES Users(Id),
                            Supplier TEXT NOT NULL DEFAULT '', UnitPrice REAL,
                            Status INTEGER NOT NULL DEFAULT 1, UnitCost REAL,
                            CompletedAtUtc TEXT, CompletedById INTEGER REFERENCES Users(Id),
                            Note TEXT NOT NULL DEFAULT '',
                            QuoteId INTEGER REFERENCES Quotes(Id),
                            ReversesSlipId INTEGER REFERENCES StockSlips(Id),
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
                            Name TEXT NOT NULL, Step INTEGER NOT NULL DEFAULT 3, [Order] INTEGER NOT NULL DEFAULT 0,
                            ShowInPdf INTEGER NOT NULL DEFAULT 1);
                        CREATE INDEX IF NOT EXISTS IX_QuoteGroups_Quote ON QuoteGroups(QuoteId);
                        CREATE TABLE IF NOT EXISTS QuoteItems (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            QuoteId INTEGER NOT NULL REFERENCES Quotes(Id),
                            GroupId INTEGER NOT NULL REFERENCES QuoteGroups(Id),
                            Description TEXT NOT NULL, Quantity REAL NOT NULL DEFAULT 1,
                            Unit TEXT NOT NULL DEFAULT '', UnitPrice INTEGER NOT NULL DEFAULT 0,
                            Type INTEGER NOT NULL DEFAULT 0, [Order] INTEGER NOT NULL DEFAULT 0,
                            VatRate REAL NOT NULL DEFAULT 10, MaterialId INTEGER REFERENCES Materials(Id));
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
                        -- R1: mở rộng — thêm Percent/Milestone/QuoteId; ContractId NULL được (đợt của
                        -- báo giá chưa có hợp đồng); CHECK đúng 1 trong 2 FK có giá trị; giữ [Order]/
                        -- PaidAtUtc/Amount (quyết việc 103 (4)).
                        CREATE TABLE IF NOT EXISTS PaymentInstallments (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            ContractId INTEGER REFERENCES Contracts(Id),
                            QuoteId INTEGER REFERENCES Quotes(Id),
                            [Order] INTEGER NOT NULL DEFAULT 0,
                            Percent REAL NOT NULL DEFAULT 0, Milestone TEXT NOT NULL DEFAULT '',
                            Amount INTEGER NOT NULL DEFAULT 0,
                            DueDate TEXT NOT NULL, Status INTEGER NOT NULL DEFAULT 0,
                            PaidAtUtc TEXT, PaymentMethod TEXT NOT NULL DEFAULT '',
                            CHECK ((ContractId IS NULL) <> (QuoteId IS NULL)));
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
                        -- V2-14: Zalo Hub — nhóm Zalo từng công trình, tin soạn sẵn, mẫu nhắc, nhật ký nhắc.
                        -- KHÔNG có cột trạng thái "đang hoạt động/không" ở ZaloGroups: nhóm đã tạo
                        -- thì tính là đang hoạt động; vòng này KHÔNG làm xóa nhóm, KHÔNG làm lưu trữ nhóm.
                        CREATE TABLE IF NOT EXISTS ZaloGroups (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            ProjectId INTEGER NOT NULL REFERENCES Projects(Id),
                            Name TEXT NOT NULL, CustomerName TEXT NOT NULL DEFAULT '',
                            CustomerPhone TEXT NOT NULL DEFAULT '',
                            IncludeInScan INTEGER NOT NULL DEFAULT 1,
                            CreatedAtUtc TEXT NOT NULL, CreatedById INTEGER NOT NULL REFERENCES Users(Id));
                        CREATE INDEX IF NOT EXISTS IX_ZaloGroups_Project ON ZaloGroups(ProjectId);
                        CREATE TABLE IF NOT EXISTS ZaloGroupMembers (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            GroupId INTEGER NOT NULL REFERENCES ZaloGroups(Id),
                            Name TEXT NOT NULL, Role INTEGER NOT NULL DEFAULT 0,
                            Phone TEXT NOT NULL DEFAULT '');
                        CREATE INDEX IF NOT EXISTS IX_ZaloGroupMembers_Group ON ZaloGroupMembers(GroupId);
                        CREATE TABLE IF NOT EXISTS ZaloMessages (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            GroupId INTEGER NOT NULL REFERENCES ZaloGroups(Id),
                            Sender TEXT NOT NULL, Text TEXT NOT NULL,
                            Kind INTEGER NOT NULL DEFAULT 0, State INTEGER NOT NULL DEFAULT 0,
                            CreatedAtUtc TEXT NOT NULL, CreatedById INTEGER NOT NULL REFERENCES Users(Id));
                        CREATE INDEX IF NOT EXISTS IX_ZaloMessages_Group ON ZaloMessages(GroupId);
                        CREATE TABLE IF NOT EXISTS ReminderTemplates (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Name TEXT NOT NULL, Text TEXT NOT NULL,
                            Slug TEXT NOT NULL DEFAULT '',
                            IsDefault INTEGER NOT NULL DEFAULT 0, CreatedAtUtc TEXT NOT NULL);
                        CREATE TABLE IF NOT EXISTS ReminderLog (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            GroupId INTEGER NOT NULL REFERENCES ZaloGroups(Id),
                            Kind INTEGER NOT NULL DEFAULT 0,
                            TemplateId INTEGER REFERENCES ReminderTemplates(Id),
                            MessageId INTEGER NOT NULL REFERENCES ZaloMessages(Id),
                            Summary TEXT NOT NULL DEFAULT '',
                            CreatedById INTEGER NOT NULL REFERENCES Users(Id), CreatedAtUtc TEXT NOT NULL);
                        CREATE INDEX IF NOT EXISTS IX_ReminderLog_Group ON ReminderLog(GroupId);

                        -- R1: 4 bảng MỚI (§3.1 kế hoạch 110 / §D1 spec V2.1).
                        CREATE TABLE IF NOT EXISTS Reservations (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            MaterialId INTEGER NOT NULL REFERENCES Materials(Id),
                            Qty REAL NOT NULL,
                            SourceType INTEGER NOT NULL, SourceId INTEGER NOT NULL,
                            CreatedAtUtc TEXT NOT NULL);
                        CREATE INDEX IF NOT EXISTS IX_Reservations_Material ON Reservations(MaterialId);
                        CREATE INDEX IF NOT EXISTS IX_Reservations_Source ON Reservations(SourceType, SourceId);
                        -- Việc 128 (Q-01): phần giữ chỗ 1 phiếu xuất đã giảm lúc Hoàn thành,
                        -- ghi lại để Cancel hủy phiếu xuất cộng lại đúng nguồn/số đó.
                        -- Không suy ngược được từ phiếu ngược (giảm FIFO toàn cục theo mã).
                        CREATE TABLE IF NOT EXISTS ReservationReductions (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            SlipId INTEGER NOT NULL REFERENCES StockSlips(Id),
                            SourceType INTEGER NOT NULL, SourceId INTEGER NOT NULL,
                            MaterialId INTEGER NOT NULL REFERENCES Materials(Id),
                            Qty REAL NOT NULL);
                        CREATE INDEX IF NOT EXISTS IX_ReservationReductions_Slip ON ReservationReductions(SlipId);
                        CREATE TABLE IF NOT EXISTS ChangeOrders (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            ContractId INTEGER NOT NULL REFERENCES Contracts(Id),
                            Code TEXT NOT NULL UNIQUE, Title TEXT NOT NULL,
                            Amount INTEGER NOT NULL DEFAULT 0, VatRate REAL NOT NULL DEFAULT 10,
                            Status INTEGER NOT NULL DEFAULT 0, RejectReason TEXT NOT NULL DEFAULT '',
                            Reason TEXT NOT NULL DEFAULT '',
                            CreatedAtUtc TEXT NOT NULL, ApprovedAtUtc TEXT);
                        CREATE INDEX IF NOT EXISTS IX_ChangeOrders_Contract ON ChangeOrders(ContractId);
                        -- Việc 127 (SPEC-N1): hạng mục dòng của phụ lục (như QuoteItem).
                        CREATE TABLE IF NOT EXISTS ChangeOrderLines (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            ChangeOrderId INTEGER NOT NULL REFERENCES ChangeOrders(Id),
                            Description TEXT NOT NULL, Quantity REAL NOT NULL DEFAULT 1,
                            Unit TEXT NOT NULL DEFAULT '', UnitPrice INTEGER NOT NULL DEFAULT 0,
                            VatRate REAL NOT NULL DEFAULT 10, [Order] INTEGER NOT NULL DEFAULT 0);
                        CREATE INDEX IF NOT EXISTS IX_ChangeOrderLines_ChangeOrder ON ChangeOrderLines(ChangeOrderId);
                        CREATE TABLE IF NOT EXISTS Suppliers (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Name TEXT NOT NULL UNIQUE, Phone TEXT NOT NULL DEFAULT '',
                            Note TEXT NOT NULL DEFAULT '');
                        CREATE TABLE IF NOT EXISTS ContractTemplates (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Name TEXT NOT NULL, BodyText TEXT NOT NULL DEFAULT '',
                            IsDefault INTEGER NOT NULL DEFAULT 0);
                        -- R8 (§D1 spec V2.1 / §2.21 kế hoạch 110): trung tâm thông báo.
                        -- PHÁT HIỆN: R1 đợt 1 KHÔNG tạo bảng này trong schema xây lại
                        -- (chỉ tạo Reservations/ChangeOrders/Suppliers/ContractTemplates)
                        -- dù ticket R8 ghi "Blocked by: R1 (schema Notifications)".
                        -- Thêm đúng DDL đã duyệt ở V2-15 T1 (không thêm cột mới, không
                        -- sửa bảng cũ): CREATE TABLE IF NOT EXISTS nên DB cũ mở lên
                        -- cũng có bảng mà không mất dữ liệu; RelatedId nullable —
                        -- loại suy ra từ Kind (R1/R2→Task, R3→Quote, R4→Material,
                        -- R6→không có).
                        CREATE TABLE IF NOT EXISTS Notifications (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Kind INTEGER NOT NULL, Title TEXT NOT NULL, Body TEXT NOT NULL DEFAULT '',
                            RelatedId INTEGER, CreatedAtUtc TEXT NOT NULL,
                            IsRead INTEGER NOT NULL DEFAULT 0,
                            UserId INTEGER NOT NULL REFERENCES Users(Id));
                        CREATE INDEX IF NOT EXISTS IX_Notifications_User ON Notifications(UserId);
                        CREATE INDEX IF NOT EXISTS IX_Notifications_UserUnread ON Notifications(UserId, IsRead);
            """;
        cmd.ExecuteNonQuery();
    }

    /// <summary>Index trên cột chỉ có sau migration ở DB cũ (QuoteId/SampleBatchId) —
    /// tạo ở bước riêng SAU CreateSchema + MigrateLegacy, nếu không CreateSchema chết
    /// "no such column" khi mở DB 2.1.0. DB mới cũng tạo ở đây (IF NOT EXISTS).</summary>
    private void CreateDeferredIndexes()
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = """
            CREATE INDEX IF NOT EXISTS IX_Installments_Quote ON PaymentInstallments(QuoteId);
            CREATE INDEX IF NOT EXISTS IX_Tasks_Sample ON Tasks(SampleBatchId);
            CREATE INDEX IF NOT EXISTS IX_Projects_Sample ON Projects(SampleBatchId);
            CREATE INDEX IF NOT EXISTS IX_Photos_Sample ON Photos(SampleBatchId);
            CREATE INDEX IF NOT EXISTS IX_Materials_Sample ON MaterialRequests(SampleBatchId);
            CREATE INDEX IF NOT EXISTS IX_StockSlips_Quote ON StockSlips(QuoteId);
            """;
        cmd.ExecuteNonQuery();
    }

    // ---------- Migration 1 lần từ DB cũ 2.1.0 (§3.4 kế hoạch 110 / §D spec V2.1) ----------
    //
    // Chỉ chạy khi DB đã có bảng mà user_version < 3 (DB 2.1.0 không versioning).
    // Mọi bước trong 1 transaction: lỗi giữa chừng → rollback toàn bộ, DB cũ còn nguyên.
    // Idempotent: chạy lại lần 2 không lỗi/không trùng — mỗi backfill chỉ chạm dòng chưa
    // được backfill (dấu hiệu: Milestone = '' / chưa có đợt / chưa có giữ chỗ / RoleId NULL).

    private void MigrateLegacy()
    {
        using var tx = _conn.BeginTransaction();
        try
        {
            EnsureColumn(tx, "Materials", "AvgCost", "REAL NOT NULL DEFAULT 0");
            EnsureColumn(tx, "StockSlips", "Status", "INTEGER NOT NULL DEFAULT 1");
            EnsureColumn(tx, "StockSlips", "UnitCost", "REAL");
            EnsureColumn(tx, "StockSlips", "QuoteId", "INTEGER REFERENCES Quotes(Id)");
            EnsureColumn(tx, "QuoteItems", "VatRate", "REAL NOT NULL DEFAULT 10");
            EnsureColumn(tx, "QuoteItems", "MaterialId", "INTEGER REFERENCES Materials(Id)");
            EnsureColumn(tx, "Tasks", "LaborCost", "REAL NOT NULL DEFAULT 0");
            EnsureColumn(tx, "Users", "RoleId", "INTEGER REFERENCES Roles(Id)");
            // ChecklistItem.Weight là cột V2-15 (§D4) — DB 2.1.0 CHƯA có (kế hoạch §3.4 ghi
            // "đã có" là sai với DB 2.1.0; đã kiểm chứng trên main). Thêm có guard như mọi cột khác.
            EnsureColumn(tx, "ChecklistItems", "Weight", "INTEGER NOT NULL DEFAULT 1");
            // SampleBatchId: DB 2.1.0 thật đã có (app 2.1.0 tự ALTER lúc mở); chỉ thêm khi thiếu
            // (DB dựng từ fixture thô) để code đọc SampleBatchId không lỗi sau migration.
            foreach (var table in new[] { "Projects", "Tasks", "ChecklistItems", "Photos", "MaterialRequests", "Approvals" })
            {
                EnsureColumn(tx, table, "SampleBatchId", "INTEGER REFERENCES SampleBatches(Id)");
            }

            RebuildPaymentInstallmentsIfNeeded(tx);
            BackfillUsersRoleId(tx);
            BackfillContractInstallments(tx);
            CreateQuoteInstallments(tx);
            BackfillReservations(tx);
            BackfillAvgCost(tx);
            SetSettingTx(tx, "R1.MigratedAtUtc", DateTime.UtcNow.ToString("o"));
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>R9: thêm 2 cột hoàn thành phiếu kho cho DB đã có (xem EnsureSchema).
    /// Idempotent: cột đã có thì bỏ qua.</summary>
    private void EnsureR9Columns()
    {
        using var tx = _conn.BeginTransaction();
        try
        {
            EnsureColumn(tx, "StockSlips", "CompletedAtUtc", "TEXT");
            EnsureColumn(tx, "StockSlips", "CompletedById", "INTEGER REFERENCES Users(Id)");
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>R13: thêm cờ "Hiện khi xuất PDF" cho nhóm hạng mục đã có
    /// (xem EnsureSchema). Idempotent: cột đã có thì bỏ qua.</summary>
    private void EnsureR13Columns()
    {
        using var tx = _conn.BeginTransaction();
        try
        {
            EnsureColumn(tx, "QuoteGroups", "ShowInPdf", "INTEGER NOT NULL DEFAULT 1");
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>Việc 128 (STD-N8): thêm cột Slug cho ReminderTemplates ở DB đã có
    /// (xem EnsureSchema). Idempotent: cột đã có thì bỏ qua.</summary>
    private void EnsureViec128Columns()
    {
        using var tx = _conn.BeginTransaction();
        try
        {
            EnsureColumn(tx, "ReminderTemplates", "Slug", "TEXT NOT NULL DEFAULT ''");
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>Việc 130, W5 (SPEC-G8): thêm cột nối phiếu ngược về phiếu gốc cho
    /// DB đã có (xem EnsureSchema). Idempotent: cột đã có thì bỏ qua.
    /// Không bump SchemaVersion (theo mẫu EnsureColumn: R9/R13/việc 128 đều không bump).</summary>
    private void EnsureViec130W5Columns()
    {
        using var tx = _conn.BeginTransaction();
        try
        {
            EnsureColumn(tx, "StockSlips", "ReversesSlipId", "INTEGER REFERENCES StockSlips(Id)");
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>Việc 130, W4 (SuggestedPrice): thêm cột đơn giá đề xuất cho vật tư
    /// ở DB đã có (xem EnsureSchema). Idempotent: cột đã có thì bỏ qua.
    /// Không bump SchemaVersion (theo mẫu EnsureColumn: R9/R13/việc 128/W5 đều không bump).
    /// Không backfill: NULL = chưa nhập; giá đề xuất do người dùng nhập, không suy ra từ AvgCost.</summary>
    private void EnsureSuggestedPriceColumn()
    {
        using var tx = _conn.BeginTransaction();
        try
        {
            EnsureColumn(tx, "Materials", "SuggestedPrice", "INTEGER");
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>Việc 127: cột lý do phát sinh của phụ lục (SPEC-N1) cho DB đã có +
    /// backfill 1 lần (STD-C4: HĐ kẹt ở Đã ký; SPEC-N1: phụ lục cũ → 1 dòng).
    /// Cờ setting "Viec127.BackfillDone" = 1 thì bỏ qua — không chạy lại mỗi lần mở app.
    /// Hai backfill đều idempotent nên cờ chỉ là để khỏi chạy lại, không phải để đúng.</summary>
    private void EnsureViec127Backfills()
    {
        using var tx = _conn.BeginTransaction();
        try
        {
            EnsureColumn(tx, "ChangeOrders", "Reason", "TEXT NOT NULL DEFAULT ''");
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }

        if (GetSetting("Viec127.BackfillDone", "") == "1") return;
        ContractService.BackfillStuckSignedContracts(this);
        ChangeOrderService.BackfillLegacyLines(this);
        SetSetting("Viec127.BackfillDone", "1");
    }

    /// <summary>Việc 128 (bổ sung (a)): sửa lại các dòng Milestone đã ghi sai bởi
    /// BackfillContractInstallments cũ — đợt giữa mang 'Đợt {Order}' thô 0-based
    /// (VD Order 1 → 'Đợt 1') thành 'Đợt {Order + 1}' (VD 'Đợt 2').
    /// Chỉ chạm dòng Milestone đúng bằng 'Đợt {Order}' cũ — dòng 'Đợt N' khác
    /// (người dùng gõ tay, N không khớp Order lẫn Order+1 — VD 'Đợt 5' ở Order 1)
    /// giữ nguyên, không đoán ý người dùng. Cờ setting "Viec128.MilestoneBackfillDone"
    /// = 1 thì bỏ qua — không chạy lại mỗi lần mở app.</summary>
    private void EnsureViec128MilestoneBackfill()
    {
        if (GetSetting("Viec128.MilestoneBackfillDone", "") == "1") return;
        using var upd = _conn.CreateCommand();
        upd.CommandText = "UPDATE PaymentInstallments SET Milestone = 'Đợt ' || ([Order] + 1) WHERE Milestone = 'Đợt ' || [Order];";
        upd.ExecuteNonQuery();
        SetSetting("Viec128.MilestoneBackfillDone", "1");
    }

    private bool ColumnExists(SqliteTransaction? tx, string table, string column)
    {
        using var info = _conn.CreateCommand();
        info.Transaction = tx;
        info.CommandText = $"PRAGMA table_info({table});";
        using var r = info.ExecuteReader();
        while (r.Read())
            if (r.GetString(1) == column) return true;
        return false;
    }

    private void EnsureColumn(SqliteTransaction tx, string table, string column, string definition)
    {
        if (ColumnExists(tx, table, column)) return;
        using var add = _conn.CreateCommand();
        add.Transaction = tx;
        add.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {definition};";
        add.ExecuteNonQuery();
    }

    /// <summary>Dựng lại PaymentInstallments sang hình mới (ContractId/QuoteId NULL được +
    /// Percent/Milestone + CHECK đúng 1 FK) khi bảng cũ còn hình V2 (chưa có cột Percent).
    /// Copy giữ nguyên Id + số tiền + hạn + trạng thái; Percent/Milestone backfill ở bước sau.</summary>
    private void RebuildPaymentInstallmentsIfNeeded(SqliteTransaction tx)
    {
        if (ColumnExists(tx, "PaymentInstallments", "Percent")) return;
        using var rebuild = _conn.CreateCommand();
        rebuild.Transaction = tx;
        rebuild.CommandText = """
            CREATE TABLE PaymentInstallments_New (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ContractId INTEGER REFERENCES Contracts(Id),
                QuoteId INTEGER REFERENCES Quotes(Id),
                [Order] INTEGER NOT NULL DEFAULT 0,
                Percent REAL NOT NULL DEFAULT 0, Milestone TEXT NOT NULL DEFAULT '',
                Amount INTEGER NOT NULL DEFAULT 0,
                DueDate TEXT NOT NULL, Status INTEGER NOT NULL DEFAULT 0,
                PaidAtUtc TEXT, PaymentMethod TEXT NOT NULL DEFAULT '',
                CHECK ((ContractId IS NULL) <> (QuoteId IS NULL)));
            INSERT INTO PaymentInstallments_New
                (Id, ContractId, [Order], Amount, DueDate, Status, PaidAtUtc, PaymentMethod)
                SELECT Id, ContractId, [Order], Amount, DueDate, Status, PaidAtUtc, PaymentMethod
                FROM PaymentInstallments;
            DROP TABLE PaymentInstallments;
            ALTER TABLE PaymentInstallments_New RENAME TO PaymentInstallments;
            CREATE INDEX IF NOT EXISTS IX_Installments_Contract ON PaymentInstallments(ContractId);
            CREATE INDEX IF NOT EXISTS IX_Installments_Quote ON PaymentInstallments(QuoteId);
            """;
        rebuild.ExecuteNonQuery();
    }

    private void BackfillUsersRoleId(SqliteTransaction tx)
    {
        using var cmd = _conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "UPDATE Users SET RoleId = Role WHERE RoleId IS NULL;";
        cmd.ExecuteNonQuery();
    }

    /// <summary>Đợt hợp đồng cũ: Percent = Amount / TotalValue × 100 (làm tròn 2 chữ số);
    /// Milestone: đợt 1 "Tạm ứng", đợt cuối "Nghiệm thu", 1 đợt duy nhất → "Nghiệm thu",
    /// đợt giữa → "Đợt {Order + 1}" (số thứ tự đếm từ 1 — Order lưu 0-based, khớp
    /// mọi chỗ hiển thị khác; việc 128 sửa từ "Đợt {Order}" thô 0-based).
    /// Chỉ chạm đợt Milestone = ''.</summary>
    private void BackfillContractInstallments(SqliteTransaction tx)
    {
        var contractIds = new List<long>();
        using (var list = _conn.CreateCommand())
        {
            list.Transaction = tx;
            list.CommandText = "SELECT Id FROM Contracts ORDER BY Id;";
            using var r = list.ExecuteReader();
            while (r.Read()) contractIds.Add(r.GetInt64(0));
        }

        foreach (var contractId in contractIds)
        {
            long total;
            using (var get = _conn.CreateCommand())
            {
                get.Transaction = tx;
                get.CommandText = "SELECT TotalValue FROM Contracts WHERE Id = $id;";
                get.Parameters.AddWithValue("$id", contractId);
                total = (long)get.ExecuteScalar()!;
            }

            var rows = new List<(long Id, int Order, long Amount)>();
            using (var list = _conn.CreateCommand())
            {
                list.Transaction = tx;
                list.CommandText = """
                    SELECT Id, [Order], Amount FROM PaymentInstallments
                    WHERE ContractId = $id AND Milestone = '' ORDER BY [Order], Id;
                    """;
                list.Parameters.AddWithValue("$id", contractId);
                using var r = list.ExecuteReader();
                while (r.Read()) rows.Add((r.GetInt64(0), r.GetInt32(1), r.GetInt64(2)));
            }

            for (var i = 0; i < rows.Count; i++)
            {
                var percent = total > 0 ? Math.Round(rows[i].Amount * 100.0 / total, 2) : 0;
                var milestone = rows.Count == 1 ? "Nghiệm thu"
                    : i == 0 ? "Tạm ứng"
                    : i == rows.Count - 1 ? "Nghiệm thu"
                    : $"Đợt {rows[i].Order + 1}";
                using var upd = _conn.CreateCommand();
                upd.Transaction = tx;
                upd.CommandText = "UPDATE PaymentInstallments SET Percent = $p, Milestone = $m WHERE Id = $id;";
                upd.Parameters.AddWithValue("$p", percent);
                upd.Parameters.AddWithValue("$m", milestone);
                upd.Parameters.AddWithValue("$id", rows[i].Id);
                upd.ExecuteNonQuery();
            }
        }
    }

    /// <summary>Báo giá cũ chưa có hợp đồng → 2 đợt theo DepositPercent THỰC của báo giá
    /// (quyết việc 103 (7)): đợt 1 Percent = DepositPercent, hạn QuoteDate; đợt 2
    /// Percent = 100 − DepositPercent, hạn QuoteDate + 30 ngày. Amount chia theo cùng
    /// công thức tạo đợt của ContractService V2 (làm tròn đợt 1, đợt 2 = phần còn lại).
    /// Luôn 2 đợt (khác CreateContract gộp 1 đợt khi cọc 0%/100%) — đúng chữ ticket R1/T1.</summary>
    private void CreateQuoteInstallments(SqliteTransaction tx)
    {
        var quotes = new List<(long Id, double Deposit, string QuoteDate)>();
        using (var list = _conn.CreateCommand())
        {
            list.Transaction = tx;
            list.CommandText = """
                SELECT q.Id, q.DepositPercent, q.QuoteDate FROM Quotes q
                WHERE NOT EXISTS (SELECT 1 FROM Contracts c WHERE c.QuoteId = q.Id)
                  AND NOT EXISTS (SELECT 1 FROM PaymentInstallments p WHERE p.QuoteId = q.Id)
                ORDER BY q.Id;
                """;
            using var r = list.ExecuteReader();
            while (r.Read()) quotes.Add((r.GetInt64(0), r.GetDouble(1), r.GetString(2)));
        }

        foreach (var (quoteId, deposit, quoteDate) in quotes)
        {
            var grand = ComputeQuoteGrandTotal(tx, quoteId);
            var firstAmount = (long)Math.Round(grand * deposit / 100.0);
            var day1 = DateOnly.Parse(quoteDate, System.Globalization.CultureInfo.InvariantCulture);
            var day2 = day1.AddDays(30);
            InsertInstallment(tx, null, quoteId, 1, deposit, "Tạm ứng", firstAmount, day1);
            InsertInstallment(tx, null, quoteId, 2, 100 - deposit, "Nghiệm thu", grand - firstAmount, day2);
        }
    }

    private void InsertInstallment(SqliteTransaction tx, long? contractId, long? quoteId,
        int order, double percent, string milestone, long amount, DateOnly dueDate)
    {
        using var ins = _conn.CreateCommand();
        ins.Transaction = tx;
        ins.CommandText = """
            INSERT INTO PaymentInstallments (ContractId, QuoteId, [Order], Percent, Milestone, Amount, DueDate, Status)
            VALUES ($c, $q, $o, $p, $m, $a, $d, 0);
            """;
        ins.Parameters.AddWithValue("$c", contractId is null ? DBNull.Value : contractId.Value);
        ins.Parameters.AddWithValue("$q", quoteId is null ? DBNull.Value : quoteId.Value);
        ins.Parameters.AddWithValue("$o", order);
        ins.Parameters.AddWithValue("$p", percent);
        ins.Parameters.AddWithValue("$m", milestone);
        ins.Parameters.AddWithValue("$a", amount);
        ins.Parameters.AddWithValue("$d", dueDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        ins.ExecuteNonQuery();
    }

    /// <summary>Tổng cộng báo giá theo đúng công thức V2 (QuoteService.ComputeTotals):
    /// tổng dòng → chiết khấu (số tiền, nếu không thì % — kẹp 0..tổng) → VAT theo % cấp báo giá.
    /// Chỉ dùng trong migration để chia Amount cho 2 đợt của báo giá chưa có hợp đồng.</summary>
    private long ComputeQuoteGrandTotal(SqliteTransaction tx, long quoteId)
    {
        double vatPercent;
        double? discountPercent;
        long? discountAmount;
        using (var get = _conn.CreateCommand())
        {
            get.Transaction = tx;
            get.CommandText = "SELECT VatPercent, DepositPercent, DiscountPercent, DiscountAmount FROM Quotes WHERE Id = $id;";
            get.Parameters.AddWithValue("$id", quoteId);
            using var r = get.ExecuteReader();
            if (!r.Read()) return 0;
            vatPercent = r.GetDouble(0);
            discountPercent = r.IsDBNull(2) ? null : r.GetDouble(2);
            discountAmount = r.IsDBNull(3) ? null : r.GetInt64(3);
        }

        long subtotal;
        using (var sum = _conn.CreateCommand())
        {
            sum.Transaction = tx;
            sum.CommandText = "SELECT COALESCE(SUM(Quantity * UnitPrice), 0) FROM QuoteItems WHERE QuoteId = $id;";
            sum.Parameters.AddWithValue("$id", quoteId);
            subtotal = Convert.ToInt64(sum.ExecuteScalar());
        }

        var discount = discountAmount ?? (discountPercent.HasValue
            ? (long)Math.Round(subtotal * discountPercent.Value / 100.0) : 0);
        discount = Math.Clamp(discount, 0, subtotal);
        var afterDiscount = subtotal - discount;
        var vat = (long)Math.Round(afterDiscount * vatPercent / 100.0);
        return afterDiscount + vat;
    }

    /// <summary>Backfill giữ chỗ cho báo giá Duyet chưa có hợp đồng (quyết việc 103 (13)):
    /// 1 giữ chỗ cho mỗi mã vật tư, số lượng = tổng định mức BOM gom theo mã
    /// (NetQty × (1 + WastePercent/100)). Chỉ làm khi báo giá chưa có giữ chỗ nào.</summary>
    private void BackfillReservations(SqliteTransaction tx)
    {
        var quoteIds = new List<long>();
        using (var list = _conn.CreateCommand())
        {
            list.Transaction = tx;
            list.CommandText = """
                SELECT q.Id FROM Quotes q
                WHERE q.Status = 2
                  AND NOT EXISTS (SELECT 1 FROM Contracts c WHERE c.QuoteId = q.Id)
                  AND NOT EXISTS (SELECT 1 FROM Reservations r WHERE r.SourceType = 0 AND r.SourceId = q.Id)
                ORDER BY q.Id;
                """;
            using var r = list.ExecuteReader();
            while (r.Read()) quoteIds.Add(r.GetInt64(0));
        }

        var now = DateTime.UtcNow.ToString("o");
        foreach (var quoteId in quoteIds)
        {
            var lines = new List<(long MaterialId, double Qty)>();
            using (var agg = _conn.CreateCommand())
            {
                agg.Transaction = tx;
                agg.CommandText = """
                    SELECT MaterialId, SUM(NetQty * (1 + WastePercent / 100.0))
                    FROM BomLines WHERE QuoteId = $q GROUP BY MaterialId ORDER BY MaterialId;
                    """;
                agg.Parameters.AddWithValue("$q", quoteId);
                using var r = agg.ExecuteReader();
                while (r.Read()) lines.Add((r.GetInt64(0), r.GetDouble(1)));
            }

            foreach (var (materialId, qty) in lines)
            {
                using var ins = _conn.CreateCommand();
                ins.Transaction = tx;
                ins.CommandText = """
                    INSERT INTO Reservations (MaterialId, Qty, SourceType, SourceId, CreatedAtUtc)
                    VALUES ($m, $qty, 0, $q, $now);
                    """;
                ins.Parameters.AddWithValue("$m", materialId);
                ins.Parameters.AddWithValue("$qty", qty);
                ins.Parameters.AddWithValue("$q", quoteId);
                ins.Parameters.AddWithValue("$now", now);
                ins.ExecuteNonQuery();
            }
        }
    }

    /// <summary>Backfill AvgCost từ phiếu nhập cũ có UnitPrice (§D4, quyết việc 103 (5)):
    /// duyệt phiếu theo SlipDate tăng dần; Tồn cũ = tồn trước phiếu đó (tồn đầu + nhập
    /// trước − xuất trước); AvgMới = (Tồn cũ × Avg cũ + Số nhập × Đơn giá) / (Tồn cũ + Số nhập);
    /// Tồn cũ + Số nhập ≤ 0 → AvgMới = Đơn giá nhập. Phiếu không đơn giá bỏ qua (chỉ cộng tồn).</summary>
    private void BackfillAvgCost(SqliteTransaction tx)
    {
        var materials = new List<(long Id, double OpeningStock)>();
        using (var list = _conn.CreateCommand())
        {
            list.Transaction = tx;
            list.CommandText = "SELECT Id, OpeningStock FROM Materials ORDER BY Id;";
            using var r = list.ExecuteReader();
            while (r.Read()) materials.Add((r.GetInt64(0), r.GetDouble(1)));
        }

        foreach (var (materialId, openingStock) in materials)
        {
            var slips = new List<(int Type, double Qty, double? Price)>();
            using (var list = _conn.CreateCommand())
            {
                list.Transaction = tx;
                list.CommandText = """
                    SELECT Type, Quantity, UnitPrice FROM StockSlips
                    WHERE MaterialId = $m ORDER BY SlipDate ASC, Id ASC;
                    """;
                list.Parameters.AddWithValue("$m", materialId);
                using var r = list.ExecuteReader();
                while (r.Read())
                    slips.Add((r.GetInt32(0), r.GetDouble(1), r.IsDBNull(2) ? null : r.GetDouble(2)));
            }

            var stock = openingStock;
            var avg = 0.0;
            foreach (var (type, qty, price) in slips)
            {
                if (type == 0)
                {
                    if (price.HasValue)
                    {
                        var denom = stock + qty;
                        avg = denom <= 0 ? price.Value : (stock * avg + qty * price.Value) / denom;
                    }

                    stock += qty;
                }
                else
                {
                    stock -= qty;
                }
            }

            using var upd = _conn.CreateCommand();
            upd.Transaction = tx;
            upd.CommandText = "UPDATE Materials SET AvgCost = $a WHERE Id = $id;";
            upd.Parameters.AddWithValue("$a", avg);
            upd.Parameters.AddWithValue("$id", materialId);
            upd.ExecuteNonQuery();
        }
    }

    // ---------- Seed mặc định (idempotent — chạy mỗi lần mở, không ghi đè dữ liệu người dùng) ----------

    private void SeedDefaults()
    {
        SeedRoles();
        SeedReminderTemplates();
        SeedContractTemplate();
        SeedDefaultUser();
    }

    private void SeedRoles()
    {
        foreach (var role in Enum.GetValues<Role>())
        {
            using var ins = _conn.CreateCommand();
            ins.CommandText = """
                INSERT INTO Roles (Id, Name, IsBuiltIn, SortOrder)
                SELECT $id, $n, 1, $o WHERE NOT EXISTS (SELECT 1 FROM Roles WHERE Id = $id);
                """;
            ins.Parameters.AddWithValue("$id", (int)role);
            ins.Parameters.AddWithValue("$n", RoleNames.NameOf(role));
            ins.Parameters.AddWithValue("$o", (int)role);
            ins.ExecuteNonQuery();
        }

        foreach (var (role, keys) in PermissionKeys.DefaultsByRole)
        {
            foreach (var key in keys)
            {
                using var ins = _conn.CreateCommand();
                ins.CommandText = """
                    INSERT INTO RolePermissions (RoleId, PermissionKey, Granted)
                    SELECT $r, $k, 1 WHERE NOT EXISTS
                        (SELECT 1 FROM RolePermissions WHERE RoleId = $r AND PermissionKey = $k);
                    """;
                ins.Parameters.AddWithValue("$r", (int)role);
                ins.Parameters.AddWithValue("$k", key);
                ins.ExecuteNonQuery();
            }
        }
    }

    /// <summary>Seed/cập nhật 5 mẫu nhắc mới (Q-Z5): mẫu chưa có thì chèn (kèm Slug);
    /// mẫu đã có mà Text còn đúng 1 trong 5 chữ mặc định cũ (3 chữ V2-14 + mẫu 4/5 cũ,
    /// việc 130) thì cập nhật sang chữ mới; mẫu đã có mà Slug còn trống (DB cũ) thì backfill Slug theo
    /// tên — nhận diện bằng tên CHỈ ở bước seed này; mẫu người dùng đã sửa tay /
    /// tự thêm thì giữ nguyên Text, không ghi đè.</summary>
    private void SeedReminderTemplates()
    {
        var now = DateTime.UtcNow.ToString("o");
        foreach (var (name, text, slug) in ZaloDefaults.Templates)
        {
            string? current;
            string currentSlug;
            using (var get = _conn.CreateCommand())
            {
                get.CommandText = "SELECT Text, Slug FROM ReminderTemplates WHERE Name = $n;";
                get.Parameters.AddWithValue("$n", name);
                using var r = get.ExecuteReader();
                if (!r.Read())
                {
                    current = null;
                    currentSlug = "";
                }
                else
                {
                    current = r.GetString(0);
                    currentSlug = r.GetString(1);
                }
            }

            if (current is null)
            {
                using var ins = _conn.CreateCommand();
                ins.CommandText = """
                    INSERT INTO ReminderTemplates (Name, Text, Slug, IsDefault, CreatedAtUtc)
                    VALUES ($n, $t, $s, 1, $now);
                    """;
                ins.Parameters.AddWithValue("$n", name);
                ins.Parameters.AddWithValue("$t", text);
                ins.Parameters.AddWithValue("$s", slug);
                ins.Parameters.AddWithValue("$now", now);
                ins.ExecuteNonQuery();
            }
            else if (ZaloDefaults.OldDefaultTexts.Contains(current))
            {
                using var upd = _conn.CreateCommand();
                upd.CommandText = "UPDATE ReminderTemplates SET Text = $t, Slug = $s WHERE Name = $n;";
                upd.Parameters.AddWithValue("$t", text);
                upd.Parameters.AddWithValue("$s", slug);
                upd.Parameters.AddWithValue("$n", name);
                upd.ExecuteNonQuery();
            }
            else if (currentSlug == "")
            {
                using var upd = _conn.CreateCommand();
                upd.CommandText = "UPDATE ReminderTemplates SET Slug = $s WHERE Name = $n;";
                upd.Parameters.AddWithValue("$s", slug);
                upd.Parameters.AddWithValue("$n", name);
                upd.ExecuteNonQuery();
            }
        }
    }

    private void SeedContractTemplate()
    {
        using var count = _conn.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM ContractTemplates WHERE IsDefault = 1;";
        if ((long)count.ExecuteScalar()! > 0) return;
        using var ins = _conn.CreateCommand();
        ins.CommandText = """
            INSERT INTO ContractTemplates (Name, BodyText, IsDefault)
            VALUES ($n, $b, 1);
            """;
        ins.Parameters.AddWithValue("$n", ContractTemplateDefaults.StandardName);
        ins.Parameters.AddWithValue("$b", ContractTemplateDefaults.Standard);
        ins.ExecuteNonQuery();
    }

    // Người dùng mặc định duy nhất khi mở app lần đầu (không phải dữ liệu mẫu nghiệp vụ):
    // 1 tài khoản Quản lý để đăng nhập / giao việc. Đổi tên + thêm người ở Cài đặt (S6).
    private void SeedDefaultUser()
    {
        using var count = _conn.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM Users;";
        if ((long)count.ExecuteScalar()! == 0)
        {
            using var seed = _conn.CreateCommand();
            seed.CommandText = "INSERT INTO Users (Name, Role, RoleId, IsActive) VALUES ('Quản lý', 0, 0, 1);";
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

    private void SetSettingTx(SqliteTransaction tx, string key, string value)
    {
        using var cmd = _conn.CreateCommand();
        cmd.Transaction = tx;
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
        // R2: ngưỡng biên — giá trị lưu không phải số hoặc ngoài 0–100 thì về mặc định.
        MarginWarnPercent = ParseMargin(GetSetting("MarginWarnPercent", ""), AppSettings.DefaultMarginWarnPercent),
        MarginRedPercent = ParseMargin(GetSetting("MarginRedPercent", ""), AppSettings.DefaultMarginRedPercent),
        // R3 (A6): VAT mặc định + bảo hành — giá trị lưu không hợp lệ thì về mặc định.
        DefaultVatPercent = double.TryParse(GetSetting("DefaultVatPercent", ""), out var v) && v >= 0 && v <= 100 ? v : 10,
        WarrantyMonthsStructure = ParsePositiveInt(GetSetting("WarrantyMonthsStructure", ""), 24),
        WarrantyMonthsAccessory = ParsePositiveInt(GetSetting("WarrantyMonthsAccessory", ""), 12),
        // R5 (§D5): ngưỡng tải Workload — giá trị lưu không hợp lệ (< 1) thì về mặc định 3.
        WorkloadDailyThreshold = ParsePositiveInt(GetSetting("WorkloadDailyThreshold", ""), Workload.DefaultDailyThreshold),
    };

    private static int ParseMargin(string raw, int fallback) =>
        int.TryParse(raw, out var v) && v >= 0 && v <= 100 ? v : fallback;

    private static int ParsePositiveInt(string raw, int fallback) =>
        int.TryParse(raw, out var v) && v > 0 ? v : fallback;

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
        SetSetting("MarginWarnPercent", s.MarginWarnPercent.ToString());
        SetSetting("MarginRedPercent", s.MarginRedPercent.ToString());
        SetSetting("DefaultVatPercent", s.DefaultVatPercent.ToString());
        SetSetting("WarrantyMonthsStructure", s.WarrantyMonthsStructure.ToString());
        SetSetting("WarrantyMonthsAccessory", s.WarrantyMonthsAccessory.ToString());
        SetSetting("WorkloadDailyThreshold", s.WorkloadDailyThreshold.ToString());
    }

    public void Dispose()
    {
        // Ghi WAL vào file chính trước khi đóng để không còn -wal sót lại sau
        // khi connection đóng (kể cả khi ai đó bật lại pooling sau này).
        try { WalCheckpoint(); } catch { /* đóng vẫn phải tiếp tục */ }
        _conn.Dispose();
    }
}
