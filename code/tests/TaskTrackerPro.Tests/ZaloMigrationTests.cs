// Lát T1 (việc 90, V2-14): migration 5 bảng Zalo + StockSlips.QuoteId
// + seed 3 mẫu nhắc mặc định + backfill QuoteId cho phiếu XK cũ.
// Test qua interface public; backfill kiểm bằng cách mở lại DB (mô phỏng
// nâng cấp từ DB cũ — migration chạy trong constructor AppDb).
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Tests;

public class ZaloMigrationTests : IDisposable
{
    private readonly string _tmp;
    private readonly string _dbPath;
    private readonly AppDb _db;

    public ZaloMigrationTests()
    {
        _tmp = Path.Combine(Path.GetTempPath(), "ttpro-xunit-v214-t1-" + Guid.NewGuid().ToString("N")[..8]);
        _dbPath = Path.Combine(_tmp, "test.db");
        _db = new AppDb(_dbPath);
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_tmp, true); } catch { /* bỏ qua khi dọn */ }
    }

    private static User Admin(AppDb db) =>
        new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];

    private bool TableExists(AppDb db, string name)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $n;";
        cmd.Parameters.AddWithValue("$n", name);
        return (long)cmd.ExecuteScalar()! == 1;
    }

    private bool ColumnExists(AppDb db, string table, string column)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info({table});";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            if (r.GetString(1) == column) return true;
        return false;
    }

    [Fact]
    public void Schema_FiveZaloTablesAndQuoteIdColumnExist()
    {
        foreach (var t in new[] { "ZaloGroups", "ZaloGroupMembers", "ZaloMessages", "ReminderTemplates", "ReminderLog" })
            Assert.True(TableExists(_db, t), $"Thiếu bảng {t}");
        Assert.True(ColumnExists(_db, "StockSlips", "QuoteId"));
        // ZaloGroups KHÔNG có cột trạng thái hoạt động (nhóm đã tạo thì tính là đang hoạt động).
        Assert.False(ColumnExists(_db, "ZaloGroups", "IsActive"));
        Assert.False(ColumnExists(_db, "ZaloGroups", "Status"));
    }

    [Fact]
    public void SeedTemplates_ThreeDefaultsWithExactDemoText()
    {
        var zalo = new ZaloService(_db, new TaskService(_db, Admin(_db)));
        var templates = zalo.ListTemplates();
        Assert.Equal(3, templates.Count);
        Assert.Equal("⏰ Nhắc lịch đo đạc & chốt 3D", templates[0].Name);
        Assert.Equal("⏰ [NHẮC LỊCH ĐO ĐẠC] KTS & Giám sát vui lòng có mặt đúng giờ tại công trình để kiểm tra kích thước thực tế trước khi sản xuất.", templates[0].Text);
        Assert.Equal("🚚 Báo xuất xưởng & giao hàng", templates[1].Name);
        Assert.Equal("🚚 [THÔNG BÁO GIAO HÀNG] Xe tải xưởng đã xuất phát chở hàng nội thất tới công trình. Nhờ đội lắp đặt chuẩn bị mặt bằng!", templates[1].Text);
        Assert.Equal("💰 Nhắc thanh toán theo tiến độ", templates[2].Name);
        Assert.Equal("💰 [NHẮC THANH TOÁN ĐỢT 2] Hàng nội thất đã hoàn thiện 100% tại xưởng, kính nhờ Quý khách thanh toán đợt 2 để tiến hành lắp đặt.", templates[2].Text);
        Assert.All(templates, t => Assert.True(t.IsDefault));
    }

    [Fact]
    public void SeedTemplates_IdempotentOnReopen()
    {
        var zalo = new ZaloService(_db, new TaskService(_db, Admin(_db)));
        Assert.Equal(3, zalo.ListTemplates().Count);
        _db.Dispose();
        using var db2 = new AppDb(_dbPath);
        var zalo2 = new ZaloService(db2, new TaskService(db2, Admin(db2)));
        Assert.Equal(3, zalo2.ListTemplates().Count);
    }

    private void InsertLegacySlip(long materialId, string note)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO StockSlips (Code, Type, MaterialId, Quantity, SlipDate, Note, CreatedById, CreatedAtUtc)
            VALUES ($c, 1, $m, 10, '2026-12-09', $n, 1, '2026-12-08T00:00:00Z');
            """;
        cmd.Parameters.AddWithValue("$c", "XK-" + Guid.NewGuid().ToString("N")[..6]);
        cmd.Parameters.AddWithValue("$m", materialId);
        cmd.Parameters.AddWithValue("$n", note);
        cmd.ExecuteNonQuery();
    }

    private long? SlipQuoteId(AppDb db, string note)
    {
        using var cmd = db.Conn.CreateCommand();
        cmd.CommandText = "SELECT QuoteId FROM StockSlips WHERE Note = $n;";
        cmd.Parameters.AddWithValue("$n", note);
        var v = cmd.ExecuteScalar();
        return v is null or DBNull ? null : (long)v;
    }

    [Fact]
    public void Backfill_AssignsQuoteIdFromNoteOnReopen()
    {
        var admin = Admin(_db);
        var svc = new TaskService(_db, admin);
        var inv = new InventoryService(_db, svc);
        var bom = new BomService(_db, svc, inv);
        var quotes = new QuoteService(_db, svc, inv, bom);
        var q = quotes.CreateQuote("Khách A", "0900000000", "Hà Nội", "Nhà mẫu");
        var mat = inv.AddMaterial("MDF-01", "Ván MDF", "tấm", MaterialGroup.Go, 0, 0, 0);
        var note = $"Tự sinh từ báo giá {q.Code}";
        InsertLegacySlip(mat.Id, note);
        Assert.Null(SlipQuoteId(_db, note)); // trước khi mở lại: chưa backfill

        _db.Dispose();
        using var db2 = new AppDb(_dbPath);
        Assert.Equal(q.Id, SlipQuoteId(db2, note));
    }

    [Fact]
    public void Backfill_UnmatchedNoteStaysNullAndCounted()
    {
        var admin = Admin(_db);
        var svc = new TaskService(_db, admin);
        var inv = new InventoryService(_db, svc);
        var mat = inv.AddMaterial("MDF-01", "Ván MDF", "tấm", MaterialGroup.Go, 0, 0, 0);
        var note = "Tự sinh từ báo giá BG-999999"; // không có báo giá nào mang mã này
        InsertLegacySlip(mat.Id, note);
        // Phiếu nhập tay (không mang ghi chú tự sinh) không được backfill, không được đếm.
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = """
                INSERT INTO StockSlips (Code, Type, MaterialId, Quantity, SlipDate, Note, CreatedById, CreatedAtUtc)
                VALUES ('NK-000001', 0, $m, 5, '2026-12-09', 'Nhập tay', 1, '2026-12-08T00:00:00Z');
                """;
            cmd.Parameters.AddWithValue("$m", mat.Id);
            cmd.ExecuteNonQuery();
        }

        _db.Dispose();
        using var db2 = new AppDb(_dbPath);
        Assert.Null(SlipQuoteId(db2, note));
        Assert.Equal("1", db2.GetSetting("V214.BackfillUnmatchedSlips", "-1"));
    }
}
