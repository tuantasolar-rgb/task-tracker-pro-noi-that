using Microsoft.Data.Sqlite;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R1 — seam: AppDb mở trên file DB 2.1.0 thật (schema lấy nguyên văn từ main).
// Test viết TRƯỚC code (đỏ): migration 1 lần phải giữ nguyên dữ liệu người dùng,
// backfill đúng Percent/Milestone/AvgCost/giữ chỗ, chạy 2 lần không trùng.
public sealed class R1MigrationTests : IDisposable
{
    // Schema 2.1.0 nguyên văn (khối CREATE TABLE trong AppDb.cs trên nhánh main,
    // commit 2.1.0) — KHÔNG dùng AppDb.cs V2-15 trên đĩa (đã có thêm ALTER Weight...).
    private const string LegacySchemaSql = """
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

        """;

    private readonly string _path;
    private readonly Dictionary<string, long> _beforeCounts = new();
    private readonly Dictionary<string, long> _beforeSums = new();

    public R1MigrationTests()
    {
        _path = TestDbHelper.NewTempPath();
        BuildLegacyDb();
        SnapshotBefore();
    }

    public void Dispose()
    {
        TestDbHelper.DeleteDbFiles(_path);
    }

    private void BuildLegacyDb()
    {
        using var conn = new SqliteConnection($"Data Source={_path}");
        conn.Open();
        TestDbHelper.Exec(conn, LegacySchemaSql);
        var now = "2026-12-09T00:00:00Z";
        // Người dùng.
        TestDbHelper.Exec(conn, "INSERT INTO Users (Id, Name, Role, IsActive) VALUES (1, 'Quản lý', 0, 1);");
        TestDbHelper.Exec(conn, "INSERT INTO Users (Id, Name, Role, IsActive) VALUES (2, 'Anh Thợ', 2, 1);");
        // Dự án + việc (cho checklist).
        TestDbHelper.Exec(conn, "INSERT INTO Projects (Id, Code, Name, Customer) VALUES (1, 'DA-000001', 'CT A', 'A');");
        TestDbHelper.Exec(conn,
            "INSERT INTO Tasks (Id, Code, Title, ProjectId, Location, AssignerId, AssigneeId, DueDate, CreatedAtUtc, UpdatedAtUtc) " +
            "VALUES (1, 'TT-000001', 'Đo đạc', 1, 'Bếp', 1, 2, '2026-12-20', '" + now + "', '" + now + "');");
        TestDbHelper.Exec(conn, "INSERT INTO ChecklistItems (Id, TaskId, Title, [Order]) VALUES (1, 1, 'Đo chiều dài', 0);");
        TestDbHelper.Exec(conn, "INSERT INTO ChecklistItems (Id, TaskId, Title, [Order]) VALUES (2, 1, 'Đo chiều rộng', 1);");
        // Vật tư.
        TestDbHelper.Exec(conn,
            "INSERT INTO Materials (Id, Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc) " +
            "VALUES (1, 'GO-001', 'Gỗ sồi', 'tấm', 0, 10, 0, 0, '" + now + "');");
        TestDbHelper.Exec(conn,
            "INSERT INTO Materials (Id, Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc) " +
            "VALUES (2, 'PK-001', 'Bản lề', 'cái', 1, 0, 0, 0, '" + now + "');");
        TestDbHelper.Exec(conn,
            "INSERT INTO Materials (Id, Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc) " +
            "VALUES (3, 'SON-001', 'Sơn PU', 'lít', 2, 5, 0, 0, '" + now + "');");
        // Phiếu kho: M1 nhập 10 @100k (01/01) → xuất 5 (03/01) → nhập 10 @200k (05/01) → nhập 5 không giá (10/01).
        // M2 nhập 4 @50k (02/01). M3 không phiếu.
        TestDbHelper.Exec(conn,
            "INSERT INTO StockSlips (Id, Code, Type, MaterialId, Quantity, SlipDate, Supplier, UnitPrice, Note, CreatedById, CreatedAtUtc) " +
            "VALUES (1, 'NK-000001', 0, 1, 10, '2026-01-01', 'NCC A', 100000, '', 1, '" + now + "');");
        TestDbHelper.Exec(conn,
            "INSERT INTO StockSlips (Id, Code, Type, MaterialId, Quantity, SlipDate, TaskId, ReceiverId, Supplier, UnitPrice, Note, CreatedById, CreatedAtUtc) " +
            "VALUES (2, 'XK-000001', 1, 1, 5, '2026-01-03', 1, 2, '', NULL, '', 1, '" + now + "');");
        TestDbHelper.Exec(conn,
            "INSERT INTO StockSlips (Id, Code, Type, MaterialId, Quantity, SlipDate, Supplier, UnitPrice, Note, CreatedById, CreatedAtUtc) " +
            "VALUES (3, 'NK-000002', 0, 1, 10, '2026-01-05', 'NCC A', 200000, '', 1, '" + now + "');");
        TestDbHelper.Exec(conn,
            "INSERT INTO StockSlips (Id, Code, Type, MaterialId, Quantity, SlipDate, Supplier, UnitPrice, Note, CreatedById, CreatedAtUtc) " +
            "VALUES (4, 'NK-000003', 0, 1, 5, '2026-01-10', 'NCC B', NULL, '', 1, '" + now + "');");
        TestDbHelper.Exec(conn,
            "INSERT INTO StockSlips (Id, Code, Type, MaterialId, Quantity, SlipDate, Supplier, UnitPrice, Note, CreatedById, CreatedAtUtc) " +
            "VALUES (5, 'NK-000004', 0, 2, 4, '2026-01-02', 'NCC A', 50000, '', 1, '" + now + "');");
        // Thương vụ + báo giá.
        for (var d = 1; d <= 5; d++)
        {
            TestDbHelper.Exec(conn,
                $"INSERT INTO Deals (Id, CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
                $"VALUES ({d}, 'KH {d}', 'CT {d}', 0, '{now}', '{now}');");
        }

        // Q1 BG-000001: Duyet, cọc 50%, ngày 01/11 — chưa có hợp đồng, có BOM (M1 10 hao 10% → 11; M2 2 hao 0% → 2).
        InsertQuote(conn, 1, 1, "BG-000001", "CT A", "2026-11-01", 50, 2);
        TestDbHelper.Exec(conn, "INSERT INTO QuoteGroups (Id, QuoteId, Name, Step, [Order]) VALUES (1, 1, 'Tủ bếp', 3, 0);");
        TestDbHelper.Exec(conn,
            "INSERT INTO QuoteItems (Id, QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order]) " +
            "VALUES (1, 1, 1, 'Tủ bếp trên', 2, 'cái', 1000000, 0, 0);");
        TestDbHelper.Exec(conn,
            "INSERT INTO BomLines (Id, QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice) " +
            "VALUES (1, 1, 1, 1, 10, 10, 'tấm', 100000);");
        TestDbHelper.Exec(conn,
            "INSERT INTO BomLines (Id, QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice) " +
            "VALUES (2, 1, 1, 2, 2, 0, 'cái', 50000);");
        // Q2 BG-000002: DaGui, cọc 40%, ngày 10/11 — chưa có hợp đồng, tổng 2.200.000 (2 × 1.000.000 + VAT 10%).
        InsertQuote(conn, 2, 2, "BG-000002", "CT B", "2026-11-10", 40, 1);
        TestDbHelper.Exec(conn, "INSERT INTO QuoteGroups (Id, QuoteId, Name, Step, [Order]) VALUES (2, 2, 'Tủ áo', 3, 0);");
        TestDbHelper.Exec(conn,
            "INSERT INTO QuoteItems (Id, QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order]) " +
            "VALUES (2, 2, 2, 'Tủ áo 2 cánh', 2, 'cái', 1000000, 0, 0);");
        // Q3 BG-000003: Duyet, cọc 50%, ngày 15/11 — ĐÃ có hợp đồng C1 (2 đợt 1.500.000).
        InsertQuote(conn, 3, 3, "BG-000003", "CT C", "2026-11-15", 50, 2);
        TestDbHelper.Exec(conn,
            "INSERT INTO Contracts (Id, Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
            "VALUES (1, 'HD-000001', 3, 'KH 3', 'CT C', 3000000, 0, 1, '" + now + "');");
        TestDbHelper.Exec(conn,
            "INSERT INTO PaymentInstallments (Id, ContractId, [Order], Amount, DueDate, Status) " +
            "VALUES (1, 1, 1, 1500000, '2026-11-15', 0);");
        TestDbHelper.Exec(conn,
            "INSERT INTO PaymentInstallments (Id, ContractId, [Order], Amount, DueDate, Status) " +
            "VALUES (2, 1, 2, 1500000, '2026-12-15', 0);");
        // Q4 BG-000004: Nhap, cọc 50% mặc định, ngày 20/11 — chưa có hợp đồng, không hạng mục (tổng 0).
        InsertQuote(conn, 4, 4, "BG-000004", "CT D", "2026-11-20", 50, 0);
        // Q5 BG-000005: Duyet, ngày 25/11 — ĐÃ có hợp đồng C2 (1 đợt duy nhất 1.000.000).
        InsertQuote(conn, 5, 5, "BG-000005", "CT E", "2026-11-25", 50, 2);
        TestDbHelper.Exec(conn,
            "INSERT INTO Contracts (Id, Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
            "VALUES (2, 'HD-000002', 5, 'KH 5', 'CT E', 1000000, 0, 1, '" + now + "');");
        TestDbHelper.Exec(conn,
            "INSERT INTO PaymentInstallments (Id, ContractId, [Order], Amount, DueDate, Status) " +
            "VALUES (3, 2, 1, 1000000, '2026-11-25', 0);");
        // Mẫu nhắc cũ: 3 mẫu mặc định V2-14 (mẫu 1 đã bị người dùng sửa tay) + 1 mẫu tự thêm.
        TestDbHelper.Exec(conn,
            "INSERT INTO ReminderTemplates (Id, Name, Text, IsDefault, CreatedAtUtc) VALUES (1, '⏰ Nhắc lịch đo đạc & chốt 3D', " +
            "'⏰ [NHẮC LỊCH] Văn bản do xưởng sửa tay.', 1, '" + now + "');");
        TestDbHelper.Exec(conn,
            "INSERT INTO ReminderTemplates (Id, Name, Text, IsDefault, CreatedAtUtc) VALUES (2, '🚚 Báo xuất xưởng & giao hàng', " +
            "'" + ZaloDefaults.OldDefaultTexts[1].Replace("'", "''") + "', 1, '" + now + "');");
        TestDbHelper.Exec(conn,
            "INSERT INTO ReminderTemplates (Id, Name, Text, IsDefault, CreatedAtUtc) VALUES (3, '💰 Nhắc thanh toán theo tiến độ', " +
            "'" + ZaloDefaults.OldDefaultTexts[2].Replace("'", "''") + "', 1, '" + now + "');");
        TestDbHelper.Exec(conn,
            "INSERT INTO ReminderTemplates (Id, Name, Text, IsDefault, CreatedAtUtc) VALUES (4, '🌟 Mẫu riêng của xưởng', " +
            "'🌟 Tin riêng của xưởng, không đụng vào.', 0, '" + now + "');");
    }

    private static void InsertQuote(SqliteConnection conn, long id, long dealId, string code,
        string project, string quoteDate, double deposit, int status)
    {
        var now = "2026-12-09T00:00:00Z";
        TestDbHelper.Exec(conn,
            $"INSERT INTO Quotes (Id, Code, DealId, CustomerName, ProjectName, QuoteDate, VatPercent, DepositPercent, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc) " +
            $"VALUES ({id}, '{code}', {dealId}, 'KH {dealId}', '{project}', '{quoteDate}', 10, {deposit}, {status}, 1, '{now}', '{now}');");
    }

    private void SnapshotBefore()
    {
        using var conn = new SqliteConnection($"Data Source={_path}");
        conn.Open();
        foreach (var t in new[] { "Users", "Projects", "Tasks", "ChecklistItems", "Materials", "StockSlips",
                     "Deals", "Quotes", "QuoteGroups", "QuoteItems", "BomLines", "Contracts",
                     "PaymentInstallments", "ReminderTemplates" })
        {
            _beforeCounts[t] = TestDbHelper.ScalarLong(conn, $"SELECT COUNT(*) FROM {t};");
        }

        _beforeSums["Contracts.TotalValue"] = TestDbHelper.ScalarLong(conn, "SELECT COALESCE(SUM(TotalValue), 0) FROM Contracts;");
        _beforeSums["Installments.ContractAmount"] = TestDbHelper.ScalarLong(conn, "SELECT COALESCE(SUM(Amount), 0) FROM PaymentInstallments;");
        _beforeSums["StockSlips.Qty"] = TestDbHelper.ScalarLong(conn, "SELECT COALESCE(SUM(Quantity), 0) FROM StockSlips;");
        _beforeSums["QuoteItems.Amount"] = TestDbHelper.ScalarLong(conn, "SELECT COALESCE(SUM(Quantity * UnitPrice), 0) FROM QuoteItems;");
    }

    private AppDb Migrate()
    {
        return new AppDb(_path);
    }

    [Fact]
    public void Migration_RunsTwice_WithoutError_AndNoDuplicates()
    {
        using (Migrate()) { }
        using (Migrate()) { }
        using var conn = new SqliteConnection($"Data Source={_path}");
        conn.Open();
        Assert.Equal(3, TestDbHelper.UserVersion(conn));
        // Đợt báo giá không nhân đôi, giữ chỗ không nhân đôi, mẫu nhắc không nhân đôi.
        Assert.Equal(2, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM PaymentInstallments WHERE QuoteId = 2;"));
        Assert.Equal(2, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM Reservations WHERE SourceType = 0 AND SourceId = 1;"));
        Assert.Equal(6, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM ReminderTemplates;"));
        Assert.Equal(5, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM Roles;"));
        Assert.Equal(1, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM ContractTemplates WHERE IsDefault = 1;"));
    }

    [Fact]
    public void Migration_PreservesUserRowCounts_AndMoneyTotals()
    {
        using var db = Migrate();
        var conn = db.Conn;
        // Mọi bảng dữ liệu người dùng giữ nguyên số dòng — TRỪ 2 bảng migration cố tình thêm dòng:
        // PaymentInstallments (+6 đợt của 3 báo giá chưa có HĐ) và ReminderTemplates (+2 mẫu mới).
        foreach (var (table, before) in _beforeCounts)
        {
            if (table is "PaymentInstallments" or "ReminderTemplates") continue;
            Assert.Equal(before, TestDbHelper.ScalarLong(conn, $"SELECT COUNT(*) FROM {table};"));
        }

        Assert.Equal(_beforeCounts["PaymentInstallments"] + 6,
            TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM PaymentInstallments;"));
        Assert.Equal(_beforeCounts["ReminderTemplates"] + 2,
            TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM ReminderTemplates;"));

        Assert.Equal(_beforeSums["Contracts.TotalValue"],
            TestDbHelper.ScalarLong(conn, "SELECT COALESCE(SUM(TotalValue), 0) FROM Contracts;"));
        Assert.Equal(_beforeSums["StockSlips.Qty"],
            TestDbHelper.ScalarLong(conn, "SELECT COALESCE(SUM(Quantity), 0) FROM StockSlips;"));
        Assert.Equal(_beforeSums["QuoteItems.Amount"],
            TestDbHelper.ScalarLong(conn, "SELECT COALESCE(SUM(Quantity * UnitPrice), 0) FROM QuoteItems;"));
        // Đợt của hợp đồng cũ giữ nguyên số tiền (chỉ thêm Percent/Milestone).
        Assert.Equal(_beforeSums["Installments.ContractAmount"],
            TestDbHelper.ScalarLong(conn, "SELECT COALESCE(SUM(Amount), 0) FROM PaymentInstallments WHERE ContractId IS NOT NULL;"));
    }

    [Fact]
    public void Migration_SlipsBecomeHoanThanh()
    {
        using var db = Migrate();
        var notDone = TestDbHelper.ScalarLong(db.Conn,
            "SELECT COUNT(*) FROM StockSlips WHERE Status <> 1;");
        Assert.Equal(0, notDone);
    }

    [Fact]
    public void Migration_ContractInstallments_BackfillPercentMilestone()
    {
        using var db = Migrate();
        var conn = db.Conn;
        // C1: 2 đợt 1.500.000 / 3.000.000 → 50/50, đợt 1 "Tạm ứng", đợt cuối "Nghiệm thu".
        var p1 = TestDbHelper.ScalarDouble(conn, "SELECT Percent FROM PaymentInstallments WHERE Id = 1;");
        var p2 = TestDbHelper.ScalarDouble(conn, "SELECT Percent FROM PaymentInstallments WHERE Id = 2;");
        Assert.Equal(50, p1);
        Assert.Equal(50, p2);
        Assert.Equal("Tạm ứng", TestDbHelper.ScalarString(conn, "SELECT Milestone FROM PaymentInstallments WHERE Id = 1;"));
        Assert.Equal("Nghiệm thu", TestDbHelper.ScalarString(conn, "SELECT Milestone FROM PaymentInstallments WHERE Id = 2;"));
        // C2: 1 đợt duy nhất → 100%, "Nghiệm thu".
        Assert.Equal(100, TestDbHelper.ScalarDouble(conn, "SELECT Percent FROM PaymentInstallments WHERE Id = 3;"));
        Assert.Equal("Nghiệm thu", TestDbHelper.ScalarString(conn, "SELECT Milestone FROM PaymentInstallments WHERE Id = 3;"));
    }

    [Fact]
    public void Migration_QuoteWithoutContract_GetsTwoInstallments_ByRealDepositPercent()
    {
        using var db = Migrate();
        var conn = db.Conn;
        // Q2: cọc 40% thật, tổng 2.200.000 → 880.000 hạn 10/11 + 1.320.000 hạn 10/12.
        Assert.Equal(2, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM PaymentInstallments WHERE QuoteId = 2;"));
        var q2a = TestDbHelper.ScalarDouble(conn, "SELECT Percent FROM PaymentInstallments WHERE QuoteId = 2 AND [Order] = 1;");
        var q2b = TestDbHelper.ScalarDouble(conn, "SELECT Percent FROM PaymentInstallments WHERE QuoteId = 2 AND [Order] = 2;");
        Assert.Equal(40, q2a);
        Assert.Equal(60, q2b);
        Assert.Equal(880000, TestDbHelper.ScalarLong(conn, "SELECT Amount FROM PaymentInstallments WHERE QuoteId = 2 AND [Order] = 1;"));
        Assert.Equal(1320000, TestDbHelper.ScalarLong(conn, "SELECT Amount FROM PaymentInstallments WHERE QuoteId = 2 AND [Order] = 2;"));
        Assert.Equal("2026-11-10", TestDbHelper.ScalarString(conn, "SELECT DueDate FROM PaymentInstallments WHERE QuoteId = 2 AND [Order] = 1;"));
        Assert.Equal("2026-12-10", TestDbHelper.ScalarString(conn, "SELECT DueDate FROM PaymentInstallments WHERE QuoteId = 2 AND [Order] = 2;"));
        Assert.Equal("Tạm ứng", TestDbHelper.ScalarString(conn, "SELECT Milestone FROM PaymentInstallments WHERE QuoteId = 2 AND [Order] = 1;"));
        Assert.Equal("Nghiệm thu", TestDbHelper.ScalarString(conn, "SELECT Milestone FROM PaymentInstallments WHERE QuoteId = 2 AND [Order] = 2;"));
        // Q1 (Duyet, chưa có HĐ) cũng có 2 đợt 50/50 theo tổng 2.200.000.
        Assert.Equal(2, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM PaymentInstallments WHERE QuoteId = 1;"));
        Assert.Equal(1100000, TestDbHelper.ScalarLong(conn, "SELECT Amount FROM PaymentInstallments WHERE QuoteId = 1 AND [Order] = 1;"));
        // Q4 (Nháp, tổng 0): 2 đợt 50/50, Amount 0, hạn 20/11 + 20/12.
        Assert.Equal(2, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM PaymentInstallments WHERE QuoteId = 4;"));
        Assert.Equal("2026-11-20", TestDbHelper.ScalarString(conn, "SELECT DueDate FROM PaymentInstallments WHERE QuoteId = 4 AND [Order] = 1;"));
        Assert.Equal("2026-12-20", TestDbHelper.ScalarString(conn, "SELECT DueDate FROM PaymentInstallments WHERE QuoteId = 4 AND [Order] = 2;"));
        // Q3/Q5 đã có hợp đồng → không tạo đợt theo báo giá.
        Assert.Equal(0, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM PaymentInstallments WHERE QuoteId = 3;"));
        Assert.Equal(0, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM PaymentInstallments WHERE QuoteId = 5;"));
    }

    [Fact]
    public void Migration_DuyetQuoteWithoutContract_GetsReservations_FromBom()
    {
        using var db = Migrate();
        var conn = db.Conn;
        // Q1 Duyet chưa có HĐ: giữ chỗ theo BOM gom theo mã (M1 10 × 1.10 = 11; M2 2 × 1.0 = 2).
        Assert.Equal(2, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM Reservations WHERE SourceType = 0 AND SourceId = 1;"));
        Assert.Equal(11, TestDbHelper.ScalarDouble(conn, "SELECT Qty FROM Reservations WHERE SourceType = 0 AND SourceId = 1 AND MaterialId = 1;"));
        Assert.Equal(2, TestDbHelper.ScalarDouble(conn, "SELECT Qty FROM Reservations WHERE SourceType = 0 AND SourceId = 1 AND MaterialId = 2;"));
        // Q4 Nháp, Q3/Q5 đã có HĐ → không giữ chỗ.
        Assert.Equal(0, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM Reservations WHERE SourceId IN (3, 4, 5);"));
    }

    [Fact]
    public void Migration_AvgCost_Backfilled_BySlipDateAscending()
    {
        using var db = Migrate();
        var conn = db.Conn;
        // M1: tồn đầu 10, avg 0 → nhập 10 @100k (tồn 10→20, avg 50k) → xuất 5 (tồn 15, avg giữ 50k)
        // → nhập 10 @200k (tồn 15→25, avg (15×50k + 10×200k)/25 = 110k) → nhập 5 không giá (avg giữ 110k).
        Assert.Equal(110000, TestDbHelper.ScalarDouble(conn, "SELECT AvgCost FROM Materials WHERE Id = 1;"));
        // M2: tồn đầu 0 → nhập 4 @50k → avg 50k.
        Assert.Equal(50000, TestDbHelper.ScalarDouble(conn, "SELECT AvgCost FROM Materials WHERE Id = 2;"));
        // M3: không phiếu → avg 0.
        Assert.Equal(0, TestDbHelper.ScalarDouble(conn, "SELECT AvgCost FROM Materials WHERE Id = 3;"));
    }

    [Fact]
    public void Migration_ReminderTemplates_UpdatedToFive_KeepUserEditedAndAdded()
    {
        using var db = Migrate();
        var conn = db.Conn;
        Assert.Equal(6, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM ReminderTemplates;"));
        Assert.Equal(5, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM ReminderTemplates WHERE IsDefault = 1;"));
        // Mẫu 1 người dùng đã sửa tay → giữ nguyên chữ sửa.
        Assert.Equal("⏰ [NHẮC LỊCH] Văn bản do xưởng sửa tay.",
            TestDbHelper.ScalarString(conn, "SELECT Text FROM ReminderTemplates WHERE Name = '⏰ Nhắc lịch đo đạc & chốt 3D';"));
        // Mẫu 2/3 chưa sửa → cập nhật sang chữ mới có placeholder.
        var t2 = TestDbHelper.ScalarString(conn, "SELECT Text FROM ReminderTemplates WHERE Name = '🚚 Báo xuất xưởng & giao hàng';");
        Assert.Contains("{Tên dự án}", t2);
        var t3 = TestDbHelper.ScalarString(conn, "SELECT Text FROM ReminderTemplates WHERE Name = '💰 Nhắc thanh toán theo tiến độ';");
        Assert.Contains("{Số đợt}", t3);
        // Mẫu 4/5 mới được thêm.
        Assert.Equal(1, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM ReminderTemplates WHERE Name = '📄 Gửi tóm tắt hợp đồng';"));
        Assert.Equal(1, TestDbHelper.ScalarLong(conn, "SELECT COUNT(*) FROM ReminderTemplates WHERE Name = '📋 Báo cáo tiến độ cuối ngày';"));
        // Mẫu tự thêm giữ nguyên.
        Assert.Equal("🌟 Tin riêng của xưởng, không đụng vào.",
            TestDbHelper.ScalarString(conn, "SELECT Text FROM ReminderTemplates WHERE Name = '🌟 Mẫu riêng của xưởng';"));
    }

    [Fact]
    public void Migration_Users_RoleIdBackfilled_AndQuoteItemsVat10()
    {
        using var db = Migrate();
        var conn = db.Conn;
        Assert.Equal(0, TestDbHelper.ScalarLong(conn, "SELECT RoleId FROM Users WHERE Id = 1;"));
        Assert.Equal(2, TestDbHelper.ScalarLong(conn, "SELECT RoleId FROM Users WHERE Id = 2;"));
        Assert.Equal(10, TestDbHelper.ScalarDouble(conn, "SELECT VatRate FROM QuoteItems WHERE Id = 1;"));
        Assert.Equal(10, TestDbHelper.ScalarDouble(conn, "SELECT VatRate FROM QuoteItems WHERE Id = 2;"));
        Assert.Equal(1, TestDbHelper.ScalarLong(conn, "SELECT Weight FROM ChecklistItems WHERE Id = 1;"));
        Assert.Equal(1, TestDbHelper.ScalarLong(conn, "SELECT Weight FROM ChecklistItems WHERE Id = 2;"));
    }

    [Fact]
    public void Migration_RestartOnMigratedDb_KeepsData()
    {
        using (Migrate()) { }
        using var db = new AppDb(_path);
        Assert.Equal(3, TestDbHelper.UserVersion(db.Conn));
        Assert.Equal(110000, TestDbHelper.ScalarDouble(db.Conn, "SELECT AvgCost FROM Materials WHERE Id = 1;"));
        Assert.Equal(2, TestDbHelper.ScalarLong(db.Conn, "SELECT COUNT(*) FROM Reservations WHERE SourceId = 1;"));
        Assert.Equal(2, TestDbHelper.ScalarLong(db.Conn, "SELECT COUNT(*) FROM PaymentInstallments WHERE QuoteId = 2;"));
    }

    // ---------- Việc 130 W4 — SuggestedPrice (quyết Sóng 0 số 11 + L-09 mục R13) ----------

    [Fact]
    public void Migration_SuggestedPrice_ColumnAdded_AndRoundTrip()
    {
        using var db = Migrate();
        var conn = db.Conn;
        // Cột INTEGER nullable, mặc định null (chưa nhập) — vật tư cũ không bị gán giá.
        var defs = TestDbHelper.ColumnDefs(conn, "Materials");
        Assert.Contains("SuggestedPrice", defs.Keys);
        Assert.Equal("INTEGER", defs["SuggestedPrice"].Type);
        Assert.False(defs["SuggestedPrice"].NotNull);
        Assert.Equal(0, TestDbHelper.ScalarLong(conn,
            "SELECT COUNT(*) FROM Materials WHERE SuggestedPrice IS NOT NULL;"));
        // Round-trip: có giá trị + null.
        TestDbHelper.Exec(conn, "UPDATE Materials SET SuggestedPrice = 150000 WHERE Id = 1;");
        Assert.Equal(150000, TestDbHelper.ScalarLong(conn,
            "SELECT SuggestedPrice FROM Materials WHERE Id = 1;"));
        TestDbHelper.Exec(conn, "UPDATE Materials SET SuggestedPrice = NULL WHERE Id = 2;");
        Assert.Null(TestDbHelper.ScalarDouble(conn,
            "SELECT SuggestedPrice FROM Materials WHERE Id = 2;"));
        // Mở lại lần 2: giá đã lưu không bị xóa, cột không nhân đôi.
        using var db2 = new AppDb(_path);
        Assert.Equal(150000, TestDbHelper.ScalarLong(db2.Conn,
            "SELECT SuggestedPrice FROM Materials WHERE Id = 1;"));
        Assert.Equal(1, TestDbHelper.ScalarLong(db2.Conn,
            "SELECT COUNT(*) FROM pragma_table_info('Materials') WHERE name = 'SuggestedPrice';"));
    }

    [Fact]
    public void FreshDb_SuggestedPrice_ColumnExists_DefaultNull()
    {
        var freshPath = TestDbHelper.NewTempPath();
        try
        {
            using var db = new AppDb(freshPath);
            Assert.Contains("SuggestedPrice", TestDbHelper.Columns(db.Conn, "Materials"));
            TestDbHelper.Exec(db.Conn,
                "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc) " +
                "VALUES ('MOI-001', 'Vật tư mới', 'cái', 5, 0, 0, 0, '2026-12-17T00:00:00Z');");
            Assert.Null(TestDbHelper.ScalarDouble(db.Conn,
                "SELECT SuggestedPrice FROM Materials WHERE Code = 'MOI-001';"));
        }
        finally
        {
            TestDbHelper.DeleteDbFiles(freshPath);
        }
    }

    [Fact]
    public void NumberParsing_TryParseVn_VietnameseFormats()
    {
        Assert.True(NumberParsing.TryParseVn("1,5", out var v1));
        Assert.Equal(1.5, v1);
        Assert.True(NumberParsing.TryParseVn("1.234,5", out var v2));
        Assert.Equal(1234.5, v2);
        Assert.True(NumberParsing.TryParseVn("1500000", out var v3));
        Assert.Equal(1500000, v3);
        Assert.True(NumberParsing.TryParseVn(" 2,5 ", out var v4));
        Assert.Equal(2.5, v4);
        Assert.True(NumberParsing.TryParseVn("1.5", out var v5));
        Assert.Equal(1.5, v5);
        Assert.False(NumberParsing.TryParseVn("", out _));
        Assert.False(NumberParsing.TryParseVn(null, out _));
        Assert.False(NumberParsing.TryParseVn("abc", out _));
    }

    // ---------- Việc 130 W4 — L-09 mục R14: mẫu 5 cũ thiếu placeholder mục 4 ----------
    //
    // Text mẫu 5 cũ (việc 125 seed trước khi thêm placeholder mục 4 — xem
    // viec-125/r14/NOTES.md "Placeholder mục 4 mẫu 5"): giống hệt text mới, chỉ
    // khác mục 4 không có " {Vướng mắc / Tồn đọng & Giải pháp xử lý}".

    private const string OldTemplate5Text =
        "📋 [BÁO CÁO TIẾN ĐỘ CUỐI NGÀY]\n1. Công trình: {Tên dự án}\n2. Khối lượng hoàn thành hôm nay: {Khối lượng hoàn thành hôm nay}\n3. Kế hoạch ngày mai: {Kế hoạch ngày mai}\n4. Vướng mắc / Tồn đọng & Giải pháp xử lý:\n5. Đánh giá tiến độ: {Đánh giá tiến độ}";

    private static string BuildTemplate5LegacyDb(string text)
    {
        var legacyPath = TestDbHelper.NewTempPath();
        using (var conn = new SqliteConnection($"Data Source={legacyPath};Pooling=False"))
        {
            conn.Open();
            TestDbHelper.Exec(conn,
                "CREATE TABLE ReminderTemplates (Id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                "Name TEXT NOT NULL, Text TEXT NOT NULL, IsDefault INTEGER NOT NULL DEFAULT 0, " +
                "CreatedAtUtc TEXT NOT NULL);");
            var now = "2026-12-09T00:00:00Z";
            TestDbHelper.Exec(conn,
                "INSERT INTO ReminderTemplates (Id, Name, Text, IsDefault, CreatedAtUtc) VALUES (1, " +
                "'📋 Báo cáo tiến độ cuối ngày', '" + text.Replace("'", "''") + "', 1, '" + now + "');");
            TestDbHelper.Exec(conn,
                "INSERT INTO ReminderTemplates (Id, Name, Text, IsDefault, CreatedAtUtc) VALUES (2, '🌟 Mẫu riêng của xưởng', " +
                "'🌟 Tin riêng của xưởng, không đụng vào.', 0, '" + now + "');");
        }

        return legacyPath;
    }

    [Fact]
    public void Migration_Template5OldText_UpdatedToNewWithItem4Placeholder()
    {
        // Chữ cũ phải nằm trong danh sách migration nhận biết — nếu không, seed
        // giữ nguyên text cũ mãi (đúng lỗi L-09 ghi nhận).
        Assert.Contains(OldTemplate5Text, ZaloDefaults.OldDefaultTexts);
        var legacyPath = BuildTemplate5LegacyDb(OldTemplate5Text);
        try
        {
            using var db = new AppDb(legacyPath);
            var after = TestDbHelper.ScalarString(db.Conn,
                "SELECT Text FROM ReminderTemplates WHERE Name = '📋 Báo cáo tiến độ cuối ngày';");
            Assert.Equal(ZaloDefaults.Templates[4].Text, after);
            Assert.Contains("{Vướng mắc / Tồn đọng & Giải pháp xử lý}", after, StringComparison.Ordinal);
            // Mẫu riêng không đụng vào; đủ 5 mẫu mặc định + 1 mẫu riêng.
            Assert.Equal("🌟 Tin riêng của xưởng, không đụng vào.",
                TestDbHelper.ScalarString(db.Conn,
                    "SELECT Text FROM ReminderTemplates WHERE Name = '🌟 Mẫu riêng của xưởng';"));
            Assert.Equal(6, TestDbHelper.ScalarLong(db.Conn, "SELECT COUNT(*) FROM ReminderTemplates;"));
        }
        finally
        {
            TestDbHelper.DeleteDbFiles(legacyPath);
        }
    }

    [Fact]
    public void Migration_Template5HandEdited_Kept()
    {
        const string edited =
            "📋 [BÁO CÁO TIẾN ĐỘ CUỐI NGÀY]\n1. Công trình: {Tên dự án}\n2. Khối lượng hoàn thành hôm nay: {Khối lượng hoàn thành hôm nay}\n3. Kế hoạch ngày mai: {Kế hoạch ngày mai}\n4. Vướng mắc: xưởng tự ghi tay\n5. Đánh giá tiến độ: {Đánh giá tiến độ}";
        var legacyPath = BuildTemplate5LegacyDb(edited);
        try
        {
            using var db = new AppDb(legacyPath);
            Assert.Equal(edited, TestDbHelper.ScalarString(db.Conn,
                "SELECT Text FROM ReminderTemplates WHERE Name = '📋 Báo cáo tiến độ cuối ngày';"));
        }
        finally
        {
            TestDbHelper.DeleteDbFiles(legacyPath);
        }
    }
}
