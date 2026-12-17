using Microsoft.Data.Sqlite;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// Việc 128, vòng MIG — bổ sung (a): migration BackfillContractInstallments ghi
// Milestone đợt giữa dạng 'Đợt {Order}' thô 0-based → phải là Order+1 (số thứ tự
// đếm từ 1, khớp mọi chỗ hiển thị khác), + sửa lại các dòng đã ghi sai.
// Test viết TRƯỚC code (đỏ): dựng DB 2.1.0 thô bằng SQL rồi mở AppDb.
public sealed class Viec128MigrationTests : IDisposable
{
    // Schema 2.1.0 tối thiểu cho migration đợt hợp đồng: Users (để MigrateLegacy
    // chạy) + Deals/Quotes/Contracts + PaymentInstallments. Các bảng còn lại do
    // AppDb.CreateSchema tạo khi mở (trống) nên migration vẫn chạy đủ bước.
    private const string LegacySchemaSql = """
        CREATE TABLE IF NOT EXISTS Users (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL, Role INTEGER NOT NULL DEFAULT 2, IsActive INTEGER NOT NULL DEFAULT 1);
        CREATE TABLE IF NOT EXISTS Deals (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            CustomerName TEXT NOT NULL, ProjectName TEXT NOT NULL,
            Stage INTEGER NOT NULL DEFAULT 0,
            StageChangedAtUtc TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS Quotes (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Code TEXT NOT NULL UNIQUE, DealId INTEGER NOT NULL REFERENCES Deals(Id),
            CustomerName TEXT NOT NULL, ProjectName TEXT NOT NULL,
            QuoteDate TEXT NOT NULL, VatPercent REAL NOT NULL DEFAULT 10,
            DepositPercent REAL NOT NULL DEFAULT 50,
            Status INTEGER NOT NULL DEFAULT 0,
            CreatedById INTEGER NOT NULL REFERENCES Users(Id),
            CreatedAtUtc TEXT NOT NULL, UpdatedAtUtc TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS Contracts (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Code TEXT NOT NULL UNIQUE, QuoteId INTEGER NOT NULL UNIQUE REFERENCES Quotes(Id),
            CustomerName TEXT NOT NULL, ProjectName TEXT NOT NULL,
            TotalValue INTEGER NOT NULL DEFAULT 0, SignDate TEXT,
            Status INTEGER NOT NULL DEFAULT 0, CancelReason TEXT NOT NULL DEFAULT '',
            CreatedById INTEGER NOT NULL REFERENCES Users(Id), CreatedAtUtc TEXT NOT NULL);
        """;

    // Hình cũ của PaymentInstallments (2.1.0): chưa có Percent/Milestone —
    // RebuildPaymentInstallmentsIfNeeded dựng lại rồi backfill mới ghi Milestone.
    private const string LegacyInstallmentsSql = """
        CREATE TABLE IF NOT EXISTS PaymentInstallments (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            ContractId INTEGER NOT NULL REFERENCES Contracts(Id),
            [Order] INTEGER NOT NULL DEFAULT 0, Amount INTEGER NOT NULL DEFAULT 0,
            DueDate TEXT NOT NULL, Status INTEGER NOT NULL DEFAULT 0,
            PaidAtUtc TEXT, PaymentMethod TEXT NOT NULL DEFAULT '');
        """;

    // Hình mới của PaymentInstallments (đã migration): có Percent/Milestone —
    // dùng để dựng sẵn dòng ĐÃ ghi sai ('Đợt 1' ở Order 1) rồi kiểm bước sửa lại.
    private const string NewInstallmentsSql = """
        CREATE TABLE IF NOT EXISTS PaymentInstallments (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            ContractId INTEGER REFERENCES Contracts(Id),
            QuoteId INTEGER REFERENCES Quotes(Id),
            [Order] INTEGER NOT NULL DEFAULT 0,
            Percent REAL NOT NULL DEFAULT 0, Milestone TEXT NOT NULL DEFAULT '',
            Amount INTEGER NOT NULL DEFAULT 0,
            DueDate TEXT NOT NULL, Status INTEGER NOT NULL DEFAULT 0,
            PaidAtUtc TEXT, PaymentMethod TEXT NOT NULL DEFAULT '');
        """;

    private readonly string _path;

    public Viec128MigrationTests()
    {
        _path = TestDbHelper.NewTempPath();
    }

    public void Dispose()
    {
        TestDbHelper.DeleteDbFiles(_path);
    }

    private void BuildLegacyDb(string installmentsSql, string installmentsSeed)
    {
        using var conn = new SqliteConnection($"Data Source={_path}");
        conn.Open();
        TestDbHelper.Exec(conn, LegacySchemaSql + installmentsSql);
        var now = "2026-12-09T00:00:00Z";
        TestDbHelper.Exec(conn, "INSERT INTO Users (Id, Name, Role, IsActive) VALUES (1, 'Quản lý', 0, 1);");
        TestDbHelper.Exec(conn,
            $"INSERT INTO Deals (Id, CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
            $"VALUES (1, 'KH 1', 'CT A', 0, '{now}', '{now}');");
        TestDbHelper.Exec(conn,
            $"INSERT INTO Quotes (Id, Code, DealId, CustomerName, ProjectName, QuoteDate, VatPercent, DepositPercent, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc) " +
            $"VALUES (1, 'BG-000001', 1, 'KH 1', 'CT A', '2026-11-15', 10, 50, 2, 1, '{now}', '{now}');");
        TestDbHelper.Exec(conn,
            $"INSERT INTO Contracts (Id, Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
            $"VALUES (1, 'HD-000001', 1, 'KH 1', 'CT A', 3000000, 0, 1, '{now}');");
        TestDbHelper.Exec(conn, installmentsSeed);
    }

    [Fact]
    public void Migration_MiddleInstallment_GetsBatchNumberOneBased()
    {
        // HĐ 3 đợt 1.000.000 (Order 0-based 0/1/2), Milestone còn trống → backfill.
        BuildLegacyDb(LegacyInstallmentsSql,
            "INSERT INTO PaymentInstallments (Id, ContractId, [Order], Amount, DueDate, Status) " +
            "VALUES (1, 1, 0, 1000000, '2026-11-15', 0), (2, 1, 1, 1000000, '2026-12-15', 0), (3, 1, 2, 1000000, '2027-01-15', 0);");
        using (var db = new AppDb(_path))
        {
            var conn = db.Conn;
            Assert.Equal("Tạm ứng", TestDbHelper.ScalarString(conn, "SELECT Milestone FROM PaymentInstallments WHERE Id = 1;"));
            // Đợt giữa: Order 1 → số thứ tự đếm từ 1 là "Đợt 2", KHÔNG phải "Đợt 1".
            Assert.Equal("Đợt 2", TestDbHelper.ScalarString(conn, "SELECT Milestone FROM PaymentInstallments WHERE Id = 2;"));
            Assert.Equal("Nghiệm thu", TestDbHelper.ScalarString(conn, "SELECT Milestone FROM PaymentInstallments WHERE Id = 3;"));
            Assert.Equal(33.33, TestDbHelper.ScalarDouble(conn, "SELECT Percent FROM PaymentInstallments WHERE Id = 2;"));
        }

        // Mở lại lần 2: không đổi gì (idempotent).
        using (var db2 = new AppDb(_path))
        {
            Assert.Equal("Đợt 2", TestDbHelper.ScalarString(db2.Conn, "SELECT Milestone FROM PaymentInstallments WHERE Id = 2;"));
        }
    }

    [Fact]
    public void Migration_RepairsOldWrongBatchMilestone_FromOrder()
    {
        // Dòng ĐÃ ghi sai bởi backfill cũ: đợt giữa Order 1 mang Milestone 'Đợt 1'
        // (0-based). Mở AppDb phải sửa thành 'Đợt 2'. Dòng 'Đợt 5' (người dùng gõ
        // tay — không khớp Order lẫn Order+1) và dòng đã đúng 'Đợt 2' giữ nguyên.
        BuildLegacyDb(NewInstallmentsSql,
            "INSERT INTO PaymentInstallments (Id, ContractId, [Order], Percent, Milestone, Amount, DueDate, Status) " +
            "VALUES (1, 1, 0, 33.33, 'Tạm ứng', 1000000, '2026-11-15', 0), " +
            "(2, 1, 1, 33.33, 'Đợt 1', 1000000, '2026-12-15', 0), " +
            "(3, 1, 2, 33.33, 'Nghiệm thu', 1000000, '2027-01-15', 0);");
        using (var conn = new SqliteConnection($"Data Source={_path}"))
        {
            conn.Open();
            // Đợt giữa thứ hai trên cùng HĐ là không thể qua service (1 HĐ chỉ có 1
            // đợt giữa Order 1) — dựng thêm HĐ thứ hai để có dòng 'Đợt 5' gõ tay.
            TestDbHelper.Exec(conn,
                "INSERT INTO Deals (Id, CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
                "VALUES (2, 'KH 2', 'CT B', 0, '2026-12-09T00:00:00Z', '2026-12-09T00:00:00Z');");
            TestDbHelper.Exec(conn,
                "INSERT INTO Quotes (Id, Code, DealId, CustomerName, ProjectName, QuoteDate, VatPercent, DepositPercent, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc) " +
                "VALUES (2, 'BG-000002', 2, 'KH 2', 'CT B', '2026-11-15', 10, 50, 2, 1, '2026-12-09T00:00:00Z', '2026-12-09T00:00:00Z');");
            TestDbHelper.Exec(conn,
                "INSERT INTO Contracts (Id, Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
                "VALUES (2, 'HD-000002', 2, 'KH 2', 'CT B', 3000000, 0, 1, '2026-12-09T00:00:00Z');");
            TestDbHelper.Exec(conn,
                "INSERT INTO PaymentInstallments (Id, ContractId, [Order], Percent, Milestone, Amount, DueDate, Status) " +
                "VALUES (4, 2, 0, 33.33, 'Tạm ứng', 1000000, '2026-11-15', 0), " +
                "(5, 2, 1, 33.33, 'Đợt 5', 1000000, '2026-12-15', 0), " +
                "(6, 2, 2, 33.33, 'Nghiệm thu', 1000000, '2027-01-15', 0);");
        }

        using (var db = new AppDb(_path))
        {
            var c = db.Conn;
            Assert.Equal("Đợt 2", TestDbHelper.ScalarString(c, "SELECT Milestone FROM PaymentInstallments WHERE Id = 2;"));
            Assert.Equal("Đợt 5", TestDbHelper.ScalarString(c, "SELECT Milestone FROM PaymentInstallments WHERE Id = 5;"));
            Assert.Equal("Tạm ứng", TestDbHelper.ScalarString(c, "SELECT Milestone FROM PaymentInstallments WHERE Id = 1;"));
            Assert.Equal("Nghiệm thu", TestDbHelper.ScalarString(c, "SELECT Milestone FROM PaymentInstallments WHERE Id = 3;"));
        }

        // Mở lại lần 2: không đổi gì (cờ 1 lần + idempotent).
        using (var db2 = new AppDb(_path))
        {
            Assert.Equal("Đợt 2", TestDbHelper.ScalarString(db2.Conn, "SELECT Milestone FROM PaymentInstallments WHERE Id = 2;"));
            Assert.Equal("Đợt 5", TestDbHelper.ScalarString(db2.Conn, "SELECT Milestone FROM PaymentInstallments WHERE Id = 5;"));
        }
    }
}
