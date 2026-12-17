// R12 — S11 Báo giá + S13 BOM (spec V2.1 §C-S11/§C-S13, §D3; kế hoạch §2.12/§2.14):
// lọc gộp 3 nút [Tất cả | Chưa chốt | Đã chốt]; tồn khả dụng trên thẻ báo giá;
// BOM dùng tồn khả dụng; vòng đời giữ chỗ (tạo khi Duyệt, giải phóng khi Từ chối/Hết hạn,
// giảm khi phiếu xuất Hoàn thành, KHÔNG tự hết hạn theo ngày).
// Test viết TRƯỚC code (đỏ): service-level qua AppDb thật trên DB tạm.
using System.Globalization;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

public sealed class R12QuoteBomTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly TaskState _tasks;
    private readonly User _manager;
    private readonly User _sale;
    private readonly User _tho;
    private readonly User _thuKho;

    public R12QuoteBomTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        _tasks = AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        var users = new UserService(_db);
        _sale = users.Add(_manager, "Anh Sale R12", (long)Role.Sale);
        _tho = users.Add(_manager, "Anh Thợ R12", (long)Role.Tho);
        _thuKho = users.Add(_manager, "Anh Thủ kho R12", (long)Role.ThuKho);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static string N(double v) => v.ToString(CultureInfo.InvariantCulture);

    private QuoteService Quotes() => new(_db);

    private BomService Bom() => new(_db);

    private ReservationService Reservations() => new(_db);

    private StockService Stock() => new(_db);

    private long SeedMaterial(string code, double openingStock, MaterialGroup group = MaterialGroup.Go,
        double avgCost = 0)
    {
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, CreatedAtUtc) " +
            $"VALUES ('{code}', 'Vật tư {code}', 'tấm', {(int)group}, {N(openingStock)}, 0, 0, {N(avgCost)}, '2026-12-15T00:00:00Z');");
        return TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM Materials WHERE Code = '{code}';");
    }

    private long SeedTask() => SeedProjectTask("R12").TaskId;

    /// <summary>Việc 132: seed 1 dự án + 1 việc theo tag (mã DA-/TT- duy nhất theo tag).
    /// Trả về (ProjectId, TaskId) để test gán Quote.ProjectId và tạo phiếu xuất.</summary>
    private (long ProjectId, long TaskId) SeedProjectTask(string tag)
    {
        TestDbHelper.Exec(_db.Conn,
            $"INSERT INTO Projects (Code, Name, Customer) VALUES ('DA-{tag}', 'Dự án {tag}', 'KH');");
        var projectId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM Projects WHERE Code = 'DA-{tag}';");
        var now = DateTime.UtcNow.ToString("o");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, " +
            "SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc, LaborCost, SampleBatchId) " +
            $"VALUES ('TT-{tag}', 'Lắp tủ {tag}', '', {projectId}, 'Bếp', 1, {_manager.Id}, {_tho.Id}, " +
            $"NULL, 1, 0, NULL, '{Today:yyyy-MM-dd}', '{now}', '{now}', NULL, 0, NULL);");
        var taskId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM Tasks WHERE Code = 'TT-{tag}';");
        return (projectId, taskId);
    }

    /// <summary>Việc 132: báo giá duyệt, giữ <paramref name="qty"/> của vật tư,
    /// gắn dự án <paramref name="projectId"/> (null = chưa tạo dự án).
    /// Đặt ProjectId TRƯỚC Approve (Approve không đụng ProjectId).</summary>
    private long SeedApprovedQuote(string tag, long materialId, double qty, long? projectId)
    {
        var q = SeedQuote(QuoteStatus.Nhap, tag);
        SeedBomLine(q, materialId, qty, 0);
        if (projectId is not null)
            TestDbHelper.Exec(_db.Conn, $"UPDATE Quotes SET ProjectId = {projectId.Value} WHERE Id = {q};");
        Quotes().Approve(_manager, q);
        return q;
    }

    /// <summary>Seed 1 báo giá ở trạng thái cho trước (Code duy nhất theo tag).</summary>
    private long SeedQuote(QuoteStatus status, string tag)
    {
        var now = DateTime.UtcNow.ToString("o");
        TestDbHelper.Exec(_db.Conn,
            $"INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) VALUES ('KH {tag}', 'DA {tag}', 0, '{now}', '{now}');");
        var dealId = TestDbHelper.ScalarLong(_db.Conn, "SELECT MAX(Id) FROM Deals;");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc) " +
            $"VALUES ('BG-{tag}', {dealId}, 'KH {tag}', 'DA {tag}', '{Today:yyyy-MM-dd}', {(int)status}, {_manager.Id}, '{now}', '{now}');");
        return TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM Quotes WHERE Code = 'BG-{tag}';");
    }

    /// <summary>Seed 1 dòng BOM cho báo giá (trả về QuoteItemId để AddLine dùng lại).</summary>
    private long SeedBomLine(long quoteId, long materialId, double netQty, double wastePercent)
    {
        TestDbHelper.Exec(_db.Conn,
            $"INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order]) VALUES ({quoteId}, 'Nhóm 1', 3, 0);");
        var groupId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT MAX(Id) FROM QuoteGroups WHERE QuoteId = {quoteId};");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], MaterialId) " +
            $"VALUES ({quoteId}, {groupId}, 'Hạng mục', 1, 'tấm', 100000, 0, 0, {materialId});");
        var itemId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT MAX(Id) FROM QuoteItems WHERE QuoteId = {quoteId};");
        TestDbHelper.Exec(_db.Conn,
            "INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice) " +
            $"VALUES ({quoteId}, {itemId}, {materialId}, {N(netQty)}, {N(wastePercent)}, 'tấm', 100000);");
        return itemId;
    }

    // ---------- Lọc gộp 3 nút S11 ----------

    [Fact]
    public void ListQuotes_All_ReturnsEveryStatus()
    {
        SeedQuote(QuoteStatus.Nhap, "R12A1");
        SeedQuote(QuoteStatus.DaGui, "R12A2");
        SeedQuote(QuoteStatus.Duyet, "R12A3");
        SeedQuote(QuoteStatus.TuChoi, "R12A4");
        SeedQuote(QuoteStatus.HetHan, "R12A5");
        Assert.Equal(5, Quotes().ListQuotes(QuoteListFilter.All).Count);
    }

    [Fact]
    public void ListQuotes_ChuaChot_IsNhapPlusDaGuiOnly()
    {
        SeedQuote(QuoteStatus.Nhap, "R12B1");
        SeedQuote(QuoteStatus.DaGui, "R12B2");
        SeedQuote(QuoteStatus.Duyet, "R12B3");
        SeedQuote(QuoteStatus.TuChoi, "R12B4");
        SeedQuote(QuoteStatus.HetHan, "R12B5");
        var list = Quotes().ListQuotes(QuoteListFilter.ChuaChot);
        Assert.Equal(2, list.Count);
        Assert.All(list, q => Assert.True(q.Status is QuoteStatus.Nhap or QuoteStatus.DaGui));
    }

    [Fact]
    public void ListQuotes_DaChot_IsDuyetPlusTuChoiPlusHetHan()
    {
        SeedQuote(QuoteStatus.Nhap, "R12C1");
        SeedQuote(QuoteStatus.DaGui, "R12C2");
        SeedQuote(QuoteStatus.Duyet, "R12C3");
        SeedQuote(QuoteStatus.TuChoi, "R12C4");
        SeedQuote(QuoteStatus.HetHan, "R12C5");
        var list = Quotes().ListQuotes(QuoteListFilter.DaChot);
        Assert.Equal(3, list.Count);
        Assert.All(list, q => Assert.True(q.Status is QuoteStatus.Duyet or QuoteStatus.TuChoi or QuoteStatus.HetHan));
    }

    // ---------- Quyền S11/S13 ở tầng service ----------

    [Fact]
    public void CanView_SaleSeesQuotes_NotBom_ThoSeesNeither()
    {
        Assert.True(Quotes().CanView(_sale));
        Assert.False(Bom().CanView(_sale));
        Assert.True(Bom().CanView(_manager));
        Assert.False(Quotes().CanView(_tho));
        Assert.False(Bom().CanView(_tho));
    }

    // ---------- % hao hụt mặc định theo nhóm (Q5) ----------

    [Fact]
    public void WasteDefaults_ByGroup_MatchSpec()
    {
        Assert.Equal(10, BomWasteDefaults.DefaultFor(MaterialGroup.Go));
        Assert.Equal(0, BomWasteDefaults.DefaultFor(MaterialGroup.PhuKien));
        Assert.Equal(4, BomWasteDefaults.DefaultFor(MaterialGroup.Son));
        Assert.Equal(5, BomWasteDefaults.DefaultFor(MaterialGroup.Keo));
        Assert.Equal(5, BomWasteDefaults.DefaultFor(MaterialGroup.DienNuoc));
        Assert.Equal(0, BomWasteDefaults.DefaultFor(MaterialGroup.Khac));
    }

    [Fact]
    public void AddLine_UsesGroupDefaultWaste_WhenNotGiven()
    {
        var go = SeedMaterial("GO-R12D", 10, MaterialGroup.Go);
        var son = SeedMaterial("SO-R12D", 10, MaterialGroup.Son);
        var q = SeedQuote(QuoteStatus.Nhap, "R12D");
        var itemId = SeedBomLine(q, go, 1, 0); // chỉ để có QuoteItemId; dòng BOM thật tạo qua AddLine
        _ = itemId;
        var itemId2 = TestDbHelper.ScalarLong(_db.Conn, $"SELECT MAX(Id) FROM QuoteItems WHERE QuoteId = {q};");
        var lineGo = Bom().AddLine(_manager, q, itemId2, go, 10, "tấm", 100000);
        var lineSon = Bom().AddLine(_manager, q, itemId2, son, 10, "tấm", 100000);
        Assert.Equal(10, lineGo.WastePercent);
        Assert.Equal(4, lineSon.WastePercent);
        Assert.Equal(11, lineGo.NormQty);
        Assert.Equal(10.4, lineSon.NormQty);
    }

    [Fact]
    public void AddLine_ExplicitWaste_OverridesDefault()
    {
        var go = SeedMaterial("GO-R12E", 10, MaterialGroup.Go);
        var q = SeedQuote(QuoteStatus.Nhap, "R12E");
        SeedBomLine(q, go, 1, 0);
        var itemId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT MAX(Id) FROM QuoteItems WHERE QuoteId = {q};");
        var line = Bom().AddLine(_manager, q, itemId, go, 10, "tấm", 100000, wastePercent: 20);
        Assert.Equal(20, line.WastePercent);
        Assert.Equal(12, line.NormQty);
    }

    // ---------- Gom nhu cầu BOM theo mã ----------

    [Fact]
    public void AggregateRequired_SumsNormQtyPerMaterial()
    {
        var go = SeedMaterial("GO-R12F", 100);
        var son = SeedMaterial("SO-R12F", 100, MaterialGroup.Son);
        var q = SeedQuote(QuoteStatus.Nhap, "R12F");
        SeedBomLine(q, go, 10, 10); // 10 × 1.1 = 11
        SeedBomLine(q, go, 5, 10);  // 5 × 1.1 = 5.5 → gộp 16.5
        SeedBomLine(q, son, 2, 4);  // 2 × 1.04 = 2.08
        var req = Bom().AggregateRequired(q);
        Assert.Equal(2, req.Count);
        Assert.Equal(16.5, req.First(r => r.MaterialId == go).RequiredQty);
        Assert.Equal(2.08, req.First(r => r.MaterialId == son).RequiredQty, precision: 5);
    }

    // ---------- Tồn khả dụng trên thẻ S11 + bảng nhu cầu S13 ----------

    [Fact]
    public void AvailabilityLine_NoBom_ReturnsNull()
    {
        var q = SeedQuote(QuoteStatus.Nhap, "R12G");
        Assert.Null(Bom().AvailabilityLine(q));
        Assert.Null(Bom().AvailabilitySummary(q));
    }

    [Fact]
    public void AvailabilityLine_EnoughStock_SaysDu()
    {
        var go = SeedMaterial("GO-R12H", 100);
        var q = SeedQuote(QuoteStatus.Nhap, "R12H");
        SeedBomLine(q, go, 10, 10); // cần 11, tồn 100
        Assert.Equal("Tồn khả dụng: đủ", Bom().AvailabilityLine(q));
    }

    [Fact]
    public void AvailabilityLine_ShortStock_CountsShortMaterials()
    {
        var go = SeedMaterial("GO-R12I", 5);
        var son = SeedMaterial("SO-R12I", 100, MaterialGroup.Son);
        var q = SeedQuote(QuoteStatus.Nhap, "R12I");
        SeedBomLine(q, go, 10, 10); // cần 11 > tồn 5 → thiếu
        SeedBomLine(q, son, 2, 4);  // cần 2.08, tồn 100 → đủ
        Assert.Equal("Tồn khả dụng: thiếu 1 mã", Bom().AvailabilityLine(q));
        var summary = Bom().AvailabilitySummary(q);
        Assert.NotNull(summary);
        Assert.Equal((2, 1), summary!.Value);
    }

    [Fact]
    public void NeedRows_UsesAvailableStock_NotFinalStock()
    {
        var go = SeedMaterial("GO-R12J", 10);
        var q = SeedQuote(QuoteStatus.Nhap, "R12J");
        SeedBomLine(q, go, 8, 0); // cần 8
        // Giữ chỗ 6 cho báo giá khác → tồn khả dụng = 10 − 6 = 4, còn thiếu 4
        // (dùng tồn cuối 10 thì sẽ ra "đủ" — sai).
        var other = SeedQuote(QuoteStatus.Duyet, "R12J2");
        Reservations().Create(_manager, go, 6, ReservationSource.BaoGia, other);
        var rows = Bom().NeedRows(q);
        Assert.Single(rows);
        Assert.Equal(10, rows[0].Stock);
        Assert.Equal(4, rows[0].Available);
        Assert.Equal(8, rows[0].Required);
        Assert.Equal(4, rows[0].Shortage);
    }

    // ---------- Vòng đời giữ chỗ §D3 ----------

    [Fact]
    public void Approve_FromNhap_CreatesReservationsByAggregateRequired()
    {
        var go = SeedMaterial("GO-R12K", 100);
        var son = SeedMaterial("SO-R12K", 100, MaterialGroup.Son);
        var q = SeedQuote(QuoteStatus.Nhap, "R12K");
        SeedBomLine(q, go, 10, 10); // 11
        SeedBomLine(q, go, 5, 10);  // 5.5 → gộp 16.5
        SeedBomLine(q, son, 2, 4);  // 2.08
        Quotes().Approve(_manager, q);
        Assert.Equal(QuoteStatus.Duyet, Quotes().GetQuote(q)!.Status);
        var held = Reservations().ListBySource(ReservationSource.BaoGia, q);
        Assert.Equal(2, held.Count);
        Assert.Equal(16.5, held.First(r => r.MaterialId == go).Qty);
        Assert.Equal(2.08, held.First(r => r.MaterialId == son).Qty, precision: 5);
    }

    [Fact]
    public void Approve_FromDaGui_CreatesReservations()
    {
        var go = SeedMaterial("GO-R12L", 100);
        var q = SeedQuote(QuoteStatus.DaGui, "R12L");
        SeedBomLine(q, go, 4, 0);
        Quotes().Approve(_sale, q); // Sale có quote.create → duyệt được
        Assert.Equal(QuoteStatus.Duyet, Quotes().GetQuote(q)!.Status);
        Assert.Single(Reservations().ListBySource(ReservationSource.BaoGia, q));
    }

    [Fact]
    public void Approve_EvenWhenAvailableNegative_StillReservesFullQty()
    {
        var go = SeedMaterial("GO-R12M", 0);
        var q = SeedQuote(QuoteStatus.Nhap, "R12M");
        SeedBomLine(q, go, 5, 10); // cần 5.5, tồn khả dụng 0 → âm là tín hiệu thiếu cho PO
        Quotes().Approve(_manager, q);
        var held = Reservations().ListBySource(ReservationSource.BaoGia, q);
        Assert.Single(held);
        Assert.Equal(5.5, held[0].Qty);
        Assert.Equal(-5.5, Stock().AvailableStock(go));
    }

    [Fact]
    public void Approve_WithoutQuoteCreate_Throws()
    {
        var q = SeedQuote(QuoteStatus.Nhap, "R12N");
        Assert.Throws<RuleException>(() => Quotes().Approve(_tho, q));
        Assert.Equal(QuoteStatus.Nhap, Quotes().GetQuote(q)!.Status);
    }

    [Fact]
    public void Approve_AlreadyApproved_Throws_AndDoesNotDuplicateReservations()
    {
        var go = SeedMaterial("GO-R12O", 100);
        var q = SeedQuote(QuoteStatus.Nhap, "R12O");
        SeedBomLine(q, go, 4, 0);
        Quotes().Approve(_manager, q);
        Assert.Throws<RuleException>(() => Quotes().Approve(_manager, q));
        Assert.Single(Reservations().ListBySource(ReservationSource.BaoGia, q));
    }

    [Fact]
    public void Reject_ApprovedQuote_ReleasesAllReservations()
    {
        var go = SeedMaterial("GO-R12P", 100);
        var q = SeedQuote(QuoteStatus.Nhap, "R12P");
        SeedBomLine(q, go, 4, 0);
        Quotes().Approve(_manager, q);
        Assert.Single(Reservations().ListBySource(ReservationSource.BaoGia, q));
        Quotes().Reject(_manager, q);
        Assert.Equal(QuoteStatus.TuChoi, Quotes().GetQuote(q)!.Status);
        Assert.Empty(Reservations().ListBySource(ReservationSource.BaoGia, q));
    }

    [Fact]
    public void Expire_SentQuote_ReleasesReservations()
    {
        var go = SeedMaterial("GO-R12Q", 100);
        var q = SeedQuote(QuoteStatus.DaGui, "R12Q");
        // Giữ chỗ tạo tay (trường hợp backfill/migration đã giữ trước khi hết hạn).
        Reservations().Create(_manager, go, 3, ReservationSource.BaoGia, q);
        Quotes().Expire(_manager, q);
        Assert.Equal(QuoteStatus.HetHan, Quotes().GetQuote(q)!.Status);
        Assert.Empty(Reservations().ListBySource(ReservationSource.BaoGia, q));
    }

    [Fact]
    public void Reject_WithoutQuoteCreate_Throws()
    {
        var q = SeedQuote(QuoteStatus.DaGui, "R12R");
        Assert.Throws<RuleException>(() => Quotes().Reject(_tho, q));
        Assert.Equal(QuoteStatus.DaGui, Quotes().GetQuote(q)!.Status);
    }

    [Fact]
    public void Reservation_NoExpiryDate_StaysUntilReleased()
    {
        var go = SeedMaterial("GO-R12S", 100);
        var q = SeedQuote(QuoteStatus.Duyet, "R12S");
        // Giữ chỗ tạo từ "rất lâu trước" — không có ngày hết hạn giữ chỗ (§D3.5).
        var old = DateTime.UtcNow.AddYears(-1).ToString("o");
        TestDbHelper.Exec(_db.Conn,
            $"INSERT INTO Reservations (MaterialId, Qty, SourceType, SourceId, CreatedAtUtc) VALUES ({go}, 2, 0, {q}, '{old}');");
        Assert.Single(Reservations().ListBySource(ReservationSource.BaoGia, q));
        Assert.Equal(98, Stock().AvailableStock(go));
    }

    [Fact]
    public void Complete_OutSlip_ReducesReservation()
    {
        var go = SeedMaterial("GO-R12T", 10, MaterialGroup.Go, avgCost: 100000);
        var q = SeedQuote(QuoteStatus.Nhap, "R12T");
        SeedBomLine(q, go, 6, 0); // giữ 6 khi duyệt
        Quotes().Approve(_manager, q);
        Assert.Equal(4, Stock().AvailableStock(go));
        var taskId = SeedTask();
        var slip = Stock().Create(_manager, SlipType.Xuat, go, 4, Today, taskId, _tho.Id);
        Stock().Complete(_manager, slip.Id);
        // Xuất 4 → giữ chỗ còn 2, tồn cuối 6, khả dụng 4.
        var held = Reservations().ListBySource(ReservationSource.BaoGia, q);
        Assert.Single(held);
        Assert.Equal(2, held[0].Qty);
        Assert.Equal(6, Stock().CurrentStock(go));
        Assert.Equal(4, Stock().AvailableStock(go));
    }

    [Fact]
    public void Complete_OutSlip_MoreThanReserved_ClearsReservationOnly()
    {
        var go = SeedMaterial("GO-R12U", 10, MaterialGroup.Go, avgCost: 100000);
        var q = SeedQuote(QuoteStatus.Nhap, "R12U");
        SeedBomLine(q, go, 2, 0); // giữ 2 khi duyệt
        Quotes().Approve(_manager, q);
        var taskId = SeedTask();
        var slip = Stock().Create(_manager, SlipType.Xuat, go, 5, Today, taskId, _tho.Id);
        Stock().Complete(_manager, slip.Id);
        Assert.Empty(Reservations().ListBySource(ReservationSource.BaoGia, q));
        Assert.Equal(5, Stock().CurrentStock(go));
    }

    [Fact]
    public void Complete_InSlip_DoesNotTouchReservations()
    {
        var go = SeedMaterial("GO-R12V", 10, MaterialGroup.Go, avgCost: 100000);
        var q = SeedQuote(QuoteStatus.Nhap, "R12V");
        SeedBomLine(q, go, 3, 0);
        Quotes().Approve(_manager, q);
        var slip = Stock().Create(_manager, SlipType.Nhap, go, 5, Today, unitPrice: 100000);
        Stock().Complete(_manager, slip.Id);
        var held = Reservations().ListBySource(ReservationSource.BaoGia, q);
        Assert.Single(held);
        Assert.Equal(3, held[0].Qty);
    }

    // ---------- Chuyển giữ chỗ Báo giá → Hợp đồng (API để lại cho R16) ----------

    [Fact]
    public void TransferSource_MovesReservationsToContract()
    {
        var go = SeedMaterial("GO-R12W", 100);
        var q = SeedQuote(QuoteStatus.Duyet, "R12W");
        Reservations().Create(_manager, go, 4, ReservationSource.BaoGia, q);
        using var tx = _db.Conn.BeginTransaction();
        Reservations().TransferSource(tx, ReservationSource.BaoGia, q, ReservationSource.HopDong, 777);
        tx.Commit();
        Assert.Empty(Reservations().ListBySource(ReservationSource.BaoGia, q));
        var moved = Reservations().ListBySource(ReservationSource.HopDong, 777);
        Assert.Single(moved);
        Assert.Equal(4, moved[0].Qty);
    }

    // ---------- Trạng thái giữ chỗ S13 ----------

    [Fact]
    public void ReservationStatusText_ShowsCountAndUnits()
    {
        var go = SeedMaterial("GO-R12X", 100);
        var q = SeedQuote(QuoteStatus.Nhap, "R12X");
        SeedBomLine(q, go, 4, 0);
        Assert.Equal("Chưa giữ chỗ cho báo giá BG-R12X.", Bom().ReservationStatusText(q));
        Quotes().Approve(_manager, q);
        Assert.Equal("Đã giữ chỗ cho báo giá BG-R12X: 1 mã, 4 đơn vị.", Bom().ReservationStatusText(q));
    }

    // ---------- STD-N5 (việc 128, vòng F-Guards): thêm dòng BOM sau duyệt ----------

    [Fact]
    public void AddLine_ApprovedQuote_Blocked()
    {
        // BOM thêm sau Duyet không sinh thêm giữ chỗ (giữ chỗ chỉ tạo 1 lần lúc
        // duyệt) — chặn, không thêm dòng.
        var go = SeedMaterial("GO-R12F1", 100);
        var q = SeedQuote(QuoteStatus.Nhap, "R12F1");
        var itemId = SeedBomLine(q, go, 4, 0);
        Quotes().Approve(_manager, q);
        Assert.Single(Bom().ListLines(q));
        Assert.Throws<RuleException>(() => Bom().AddLine(_manager, q, itemId, go, 1, "tấm", 100000));
        Assert.Single(Bom().ListLines(q));
    }

    [Fact]
    public void AddLine_SentQuote_Allowed()
    {
        // Nháp/Đã gửi vẫn sửa được bình thường — chỉ chặn sau Duyet.
        var go = SeedMaterial("GO-R12F2", 100);
        var q = SeedQuote(QuoteStatus.DaGui, "R12F2");
        var itemId = SeedBomLine(q, go, 1, 0);
        var line = Bom().AddLine(_manager, q, itemId, go, 2, "tấm", 100000);
        Assert.True(line.Id > 0);
        Assert.Equal(2, Bom().ListLines(q).Count);
    }

    // ---------- Q-01 (việc 128, vòng F-Guards): hủy phiếu xuất khôi phục giữ chỗ ----------

    [Fact]
    public void Cancel_CompletedOutSlip_RestoresReservations_Lifecycle()
    {
        // Vòng đời đủ 5 chuyển đổi §D3 + hủy phiếu (bằng chứng E2E R18):
        // duyệt → giữ 11 → xuất 5 Hoàn thành → giữ 6 → hủy phiếu xuất → giữ lại 11, tồn về như cũ.
        var go = SeedMaterial("GO-R12F3", 150, MaterialGroup.Go, avgCost: 100000);
        var q = SeedQuote(QuoteStatus.Nhap, "R12F3");
        SeedBomLine(q, go, 11, 0);
        Quotes().Approve(_manager, q);
        Assert.Equal(11, Reservations().ListBySource(ReservationSource.BaoGia, q).Single().Qty);
        Assert.Equal(139, Stock().AvailableStock(go));

        var taskId = SeedTask();
        var slip = Stock().Create(_manager, SlipType.Xuat, go, 5, Today, taskId, _tho.Id);
        Stock().Complete(_manager, slip.Id);
        Assert.Equal(6, Reservations().ListBySource(ReservationSource.BaoGia, q).Single().Qty);
        Assert.Equal(145, Stock().CurrentStock(go));
        Assert.Equal(139, Stock().AvailableStock(go));
        // Cơ chế ghi lại lúc Complete(): đúng 1 bản ghi giảm, đúng nguồn/số.
        Assert.Equal(1, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT COUNT(*) FROM ReservationReductions WHERE SlipId = {slip.Id};"));
        Assert.Equal(5, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT Qty FROM ReservationReductions WHERE SlipId = {slip.Id};"));
        Assert.Equal(q, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT SourceId FROM ReservationReductions WHERE SlipId = {slip.Id};"));

        var reverse = Stock().Cancel(_manager, slip.Id);
        Assert.Equal(SlipType.Nhap, reverse.Type);
        Assert.Equal(SlipStatus.HoanThanh, reverse.Status);
        Assert.Equal(5, reverse.Quantity);
        Assert.Equal(150, Stock().CurrentStock(go));
        var held = Reservations().ListBySource(ReservationSource.BaoGia, q);
        Assert.Single(held);
        Assert.Equal(11, held[0].Qty);
        Assert.Equal(139, Stock().AvailableStock(go));
        // Bản ghi giảm đã tiêu thụ — hủy lần 2 không khôi phục lại lần nữa.
        Assert.Equal(0, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT COUNT(*) FROM ReservationReductions WHERE SlipId = {slip.Id};"));
    }

    [Fact]
    public void Cancel_CompletedOutSlip_RestoresToContractSource()
    {
        // Giữ chỗ đã chuyển Báo giá → HĐ (R16) thì hủy phiếu xuất khôi phục
        // về đúng nguồn HĐ, không trả nhầm về báo giá.
        var go = SeedMaterial("GO-R12F4", 150, MaterialGroup.Go, avgCost: 100000);
        var q = SeedQuote(QuoteStatus.Nhap, "R12F4");
        SeedBomLine(q, go, 11, 0);
        Quotes().Approve(_manager, q);
        var contract = new ContractService(_db).CreateFromQuote(_manager, q);
        Assert.Empty(Reservations().ListBySource(ReservationSource.BaoGia, q));
        Assert.Equal(11, Reservations().ListBySource(ReservationSource.HopDong, contract.Id).Single().Qty);

        var taskId = SeedTask();
        var slip = Stock().Create(_manager, SlipType.Xuat, go, 5, Today, taskId, _tho.Id);
        Stock().Complete(_manager, slip.Id);
        Assert.Equal(6, Reservations().ListBySource(ReservationSource.HopDong, contract.Id).Single().Qty);
        Stock().Cancel(_manager, slip.Id);
        Assert.Equal(150, Stock().CurrentStock(go));
        var held = Reservations().ListBySource(ReservationSource.HopDong, contract.Id);
        Assert.Single(held);
        Assert.Equal(11, held[0].Qty);
    }

    [Fact]
    public void Cancel_CompletedOutSlip_DeadSource_Skipped()
    {
        // Nguồn đã chết (báo giá Từ chối → giữ chỗ đã giải phóng) thì không
        // khôi phục lại — khôi phục lại là hồi sinh giữ chỗ của nguồn đã chết.
        var go = SeedMaterial("GO-R12F5", 150, MaterialGroup.Go, avgCost: 100000);
        var q = SeedQuote(QuoteStatus.Nhap, "R12F5");
        SeedBomLine(q, go, 11, 0);
        Quotes().Approve(_manager, q);
        var taskId = SeedTask();
        var slip = Stock().Create(_manager, SlipType.Xuat, go, 5, Today, taskId, _tho.Id);
        Stock().Complete(_manager, slip.Id);
        Assert.Equal(6, Reservations().ListBySource(ReservationSource.BaoGia, q).Single().Qty);
        Quotes().Reject(_manager, q); // giải phóng 6 còn lại
        Assert.Empty(Reservations().ListBySource(ReservationSource.BaoGia, q));
        Stock().Cancel(_manager, slip.Id);
        Assert.Equal(150, Stock().CurrentStock(go));
        Assert.Empty(Reservations().ListBySource(ReservationSource.BaoGia, q));
    }

    [Fact]
    public void Cancel_DraftOutSlip_DoesNotRestoreReservations()
    {
        // Hủy phiếu Lưu tạm chưa từng giảm giữ chỗ nên không khôi phục gì.
        var go = SeedMaterial("GO-R12F6", 150, MaterialGroup.Go, avgCost: 100000);
        var q = SeedQuote(QuoteStatus.Nhap, "R12F6");
        SeedBomLine(q, go, 11, 0);
        Quotes().Approve(_manager, q);
        var taskId = SeedTask();
        var slip = Stock().Create(_manager, SlipType.Xuat, go, 5, Today, taskId, _tho.Id);
        var cancelled = Stock().Cancel(_manager, slip.Id);
        Assert.Equal(SlipStatus.DaHuy, cancelled.Status);
        Assert.Equal(150, Stock().CurrentStock(go));
        Assert.Equal(11, Reservations().ListBySource(ReservationSource.BaoGia, q).Single().Qty);
    }

    [Fact]
    public void Cancel_CompletedInSlip_DoesNotRestoreReservations()
    {
        // Phiếu nhập không đụng giữ chỗ — hủy phiếu nhập Hoàn thành cũng không khôi phục gì.
        var go = SeedMaterial("GO-R12F7", 150, MaterialGroup.Go, avgCost: 100000);
        var q = SeedQuote(QuoteStatus.Nhap, "R12F7");
        SeedBomLine(q, go, 11, 0);
        Quotes().Approve(_manager, q);
        var slip = Stock().Create(_manager, SlipType.Nhap, go, 5, Today, unitPrice: 100000);
        Stock().Complete(_manager, slip.Id);
        Assert.Equal(155, Stock().CurrentStock(go));
        Assert.Equal(11, Reservations().ListBySource(ReservationSource.BaoGia, q).Single().Qty);
        Stock().Cancel(_manager, slip.Id);
        Assert.Equal(150, Stock().CurrentStock(go));
        Assert.Equal(11, Reservations().ListBySource(ReservationSource.BaoGia, q).Single().Qty);
    }

    // ---------- Việc 132: phiếu xuất Hoàn thành ƯU TIÊN giữ chỗ cùng dự án ----------

    [Fact]
    public void Reduce_PrefersSameProject_BeforeOlderOtherProject()
    {
        // B giữ 10 TRƯỚC (Id nhỏ hơn), A giữ 10 SAU; phiếu của việc thuộc dự án A, số 6
        // → A còn 4, B vẫn 10. Code cũ (FIFO toàn cục) cho B còn 4, A vẫn 10 — FAIL.
        var go = SeedMaterial("GO-R132A", 100, MaterialGroup.Go, avgCost: 100000);
        var (projA, taskA) = SeedProjectTask("R132A");
        var (projB, _) = SeedProjectTask("R132B");
        var qB = SeedApprovedQuote("R132B", go, 10, projB);
        var qA = SeedApprovedQuote("R132A", go, 10, projA);
        var slip = Stock().Create(_manager, SlipType.Xuat, go, 6, Today, taskA, _tho.Id);
        Stock().Complete(_manager, slip.Id);
        Assert.Equal(4, Reservations().ListBySource(ReservationSource.BaoGia, qA).Single().Qty);
        Assert.Equal(10, Reservations().ListBySource(ReservationSource.BaoGia, qB).Single().Qty);
    }

    [Fact]
    public void Reduce_SpillsToOtherProject_WhenSameProjectExhausted()
    {
        // A giữ 4, B giữ 10 (B giữ trước); phiếu của A số 7 → A về 0, B còn 7;
        // ReservationReductions có đúng 2 dòng (A 4, B 3) đúng nguồn/số.
        var go = SeedMaterial("GO-R132C", 100, MaterialGroup.Go, avgCost: 100000);
        var (projA, taskA) = SeedProjectTask("R132C");
        var (projB, _) = SeedProjectTask("R132D");
        var qB = SeedApprovedQuote("R132D", go, 10, projB);
        var qA = SeedApprovedQuote("R132C", go, 4, projA);
        var slip = Stock().Create(_manager, SlipType.Xuat, go, 7, Today, taskA, _tho.Id);
        Stock().Complete(_manager, slip.Id);
        Assert.Empty(Reservations().ListBySource(ReservationSource.BaoGia, qA));
        Assert.Equal(7, Reservations().ListBySource(ReservationSource.BaoGia, qB).Single().Qty);
        Assert.Equal(2, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT COUNT(*) FROM ReservationReductions WHERE SlipId = {slip.Id};"));
        Assert.Equal(4, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT Qty FROM ReservationReductions WHERE SlipId = {slip.Id} AND SourceId = {qA};"));
        Assert.Equal(3, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT Qty FROM ReservationReductions WHERE SlipId = {slip.Id} AND SourceId = {qB};"));
    }

    [Fact]
    public void Cancel_AfterPriorityReduce_RestoresCorrectSources()
    {
        // Sau kịch bản ưu tiên (B giữ trước, phiếu của A số 6 → A 4, B 10),
        // hủy phiếu → A về lại 10, B vẫn 10 (Q-01 còn nguyên); bản ghi đã tiêu thụ.
        var go = SeedMaterial("GO-R132E", 100, MaterialGroup.Go, avgCost: 100000);
        var (projA, taskA) = SeedProjectTask("R132E");
        var (projB, _) = SeedProjectTask("R132F");
        var qB = SeedApprovedQuote("R132F", go, 10, projB);
        var qA = SeedApprovedQuote("R132E", go, 10, projA);
        var slip = Stock().Create(_manager, SlipType.Xuat, go, 6, Today, taskA, _tho.Id);
        Stock().Complete(_manager, slip.Id);
        Assert.Equal(4, Reservations().ListBySource(ReservationSource.BaoGia, qA).Single().Qty);
        Stock().Cancel(_manager, slip.Id);
        Assert.Equal(10, Reservations().ListBySource(ReservationSource.BaoGia, qA).Single().Qty);
        Assert.Equal(10, Reservations().ListBySource(ReservationSource.BaoGia, qB).Single().Qty);
        Assert.Equal(0, TestDbHelper.ScalarLong(_db.Conn,
            $"SELECT COUNT(*) FROM ReservationReductions WHERE SlipId = {slip.Id};"));
    }

    [Fact]
    public void Reduce_UnknownProjectSource_FallsBack_NotSkipped()
    {
        // Biên: báo giá ProjectId null (chưa tạo dự án) giữ 10; phiếu của dự án A
        // số 5 → dòng đó giảm còn 5 qua vòng fallback (không bị bỏ qua).
        var go = SeedMaterial("GO-R132G", 100, MaterialGroup.Go, avgCost: 100000);
        var (projA, taskA) = SeedProjectTask("R132G");
        var qNull = SeedApprovedQuote("R132H", go, 10, null);
        var slip = Stock().Create(_manager, SlipType.Xuat, go, 5, Today, taskA, _tho.Id);
        Stock().Complete(_manager, slip.Id);
        Assert.Equal(5, Reservations().ListBySource(ReservationSource.BaoGia, qNull).Single().Qty);
    }

    [Fact]
    public void Reduce_PrefersContractSource_OfSameProject()
    {
        // Giữ chỗ đã chuyển sang HĐ (báo giá của HĐ có ProjectId = A), B giữ 10
        // trước; phiếu của A số 5 → giữ chỗ HĐ của A giảm trước (còn 5), B vẫn 10
        // — chứng minh đường nối Contract.QuoteId → Quote.ProjectId chạy thật.
        var go = SeedMaterial("GO-R132I", 100, MaterialGroup.Go, avgCost: 100000);
        var (projA, taskA) = SeedProjectTask("R132I");
        var (projB, _) = SeedProjectTask("R132J");
        var qB = SeedApprovedQuote("R132J", go, 10, projB);
        var qA = SeedApprovedQuote("R132I", go, 10, projA);
        var contract = new ContractService(_db).CreateFromQuote(_manager, qA);
        Assert.Empty(Reservations().ListBySource(ReservationSource.BaoGia, qA));
        Assert.Equal(10, Reservations().ListBySource(ReservationSource.HopDong, contract.Id).Single().Qty);
        var slip = Stock().Create(_manager, SlipType.Xuat, go, 5, Today, taskA, _tho.Id);
        Stock().Complete(_manager, slip.Id);
        Assert.Equal(5, Reservations().ListBySource(ReservationSource.HopDong, contract.Id).Single().Qty);
        Assert.Equal(10, Reservations().ListBySource(ReservationSource.BaoGia, qB).Single().Qty);
    }

    // ---------- Việc 129 (S13 — vòng D): SPEC-N6 sửa % hao hụt từng dòng ----------

    [Fact]
    public void UpdateWaste_RecalculatesNormQty_AndPersists()
    {
        // Sửa % 1 dòng → NormQty tính lại đúng + ghi DB (AggregateRequired thấy số mới).
        var go = SeedMaterial("GO-R129A", 100);
        var q = SeedQuote(QuoteStatus.Nhap, "R129A");
        SeedBomLine(q, go, 10, 10); // 10 × 1.1 = 11
        var lineId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM BomLines WHERE QuoteId = {q};");
        var updated = Bom().UpdateWaste(_manager, lineId, 20);
        Assert.Equal(20, updated.WastePercent);
        Assert.Equal(12, updated.NormQty);
        var stored = Bom().ListLines(q).Single();
        Assert.Equal(20, stored.WastePercent);
        Assert.Equal(12, stored.NormQty);
        Assert.Equal(12, Bom().AggregateRequired(q).Single().RequiredQty);
    }

    [Fact]
    public void UpdateWaste_OutOfRange_Throws_AndKeepsOldValue()
    {
        var go = SeedMaterial("GO-R129B", 100);
        var q = SeedQuote(QuoteStatus.Nhap, "R129B");
        SeedBomLine(q, go, 10, 10);
        var lineId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM BomLines WHERE QuoteId = {q};");
        Assert.Throws<RuleException>(() => Bom().UpdateWaste(_manager, lineId, 101));
        Assert.Throws<RuleException>(() => Bom().UpdateWaste(_manager, lineId, -1));
        Assert.Equal(10, Bom().ListLines(q).Single().WastePercent);
    }

    [Fact]
    public void UpdateWaste_ApprovedQuote_Blocked()
    {
        // STD-N5/RequireEditable: báo giá đã Duyet thì không sửa BOM ở S13 —
        // sửa sau duyệt làm lệch giữ chỗ đã tạo lúc duyệt.
        var go = SeedMaterial("GO-R129C", 100);
        var q = SeedQuote(QuoteStatus.Nhap, "R129C");
        SeedBomLine(q, go, 10, 10);
        Quotes().Approve(_manager, q);
        var lineId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM BomLines WHERE QuoteId = {q};");
        Assert.Throws<RuleException>(() => Bom().UpdateWaste(_manager, lineId, 20));
        Assert.Equal(10, Bom().ListLines(q).Single().WastePercent);
    }

    [Fact]
    public void UpdateWaste_SentQuote_Allowed()
    {
        // Nháp/Đã gửi vẫn sửa được — chỉ chặn sau Duyet (giống AddLine).
        var go = SeedMaterial("GO-R129D", 100);
        var q = SeedQuote(QuoteStatus.DaGui, "R129D");
        SeedBomLine(q, go, 10, 10);
        var lineId = TestDbHelper.ScalarLong(_db.Conn, $"SELECT Id FROM BomLines WHERE QuoteId = {q};");
        var updated = Bom().UpdateWaste(_manager, lineId, 0);
        Assert.Equal(0, updated.WastePercent);
        Assert.Equal(10, updated.NormQty);
    }

    [Fact]
    public void UpdateWaste_MissingLine_Throws()
    {
        Assert.Throws<RuleException>(() => Bom().UpdateWaste(_manager, 999999, 20));
    }

    // ---------- Việc 129 (S13 — vòng D): L-05/SPEC-N8 khối "Tính nhanh" ----------

    [Fact]
    public void AggregateRequired_CommonWaste_OverridesPerLine()
    {
        // % chung áp cho TẤT CẢ dòng (port V2-15): 10 @10% + 5 @10% → 12 + 6 = 18.
        var go = SeedMaterial("GO-R129E", 100);
        var q = SeedQuote(QuoteStatus.Nhap, "R129E");
        SeedBomLine(q, go, 10, 10);
        SeedBomLine(q, go, 5, 10);
        Assert.Equal(16.5, Bom().AggregateRequired(q).Single().RequiredQty);
        Assert.Equal(18, Bom().AggregateRequired(q, 20).Single().RequiredQty);
        Assert.Throws<RuleException>(() => Bom().AggregateRequired(q, 101));
    }

    [Fact]
    public void PreviewEstimate_NullCommon_UsesStoredWaste()
    {
        // Để trống % chung = dùng % đã lưu từng dòng; shortfall = max(0, ước tính − tồn).
        var go = SeedMaterial("GO-R129F", 5);
        var son = SeedMaterial("SO-R129F", 100, MaterialGroup.Son);
        var q = SeedQuote(QuoteStatus.Nhap, "R129F");
        SeedBomLine(q, go, 10, 10); // cần 11, tồn 5 → thiếu 6
        SeedBomLine(q, son, 2, 4);  // cần 2.08, tồn 100 → đủ
        var rows = Bom().PreviewEstimate(q, null);
        Assert.Equal(2, rows.Count);
        var goRow = rows.First(r => r.Material.Id == go);
        Assert.Equal(11, goRow.Estimated);
        Assert.Equal(5, goRow.Stock);
        Assert.Equal(6, goRow.Shortfall);
        var sonRow = rows.First(r => r.Material.Id == son);
        Assert.Equal(2.08, sonRow.Estimated, precision: 5);
        Assert.Equal(0, sonRow.Shortfall);
    }

    [Fact]
    public void PreviewEstimate_CommonWaste_OverridesPerLine()
    {
        var go = SeedMaterial("GO-R129G", 100);
        var son = SeedMaterial("SO-R129G", 100, MaterialGroup.Son);
        var q = SeedQuote(QuoteStatus.Nhap, "R129G");
        SeedBomLine(q, go, 10, 10); // lưu 11 → với 20% thành 12
        SeedBomLine(q, son, 2, 4);  // lưu 2.08 → với 20% thành 2.4
        var rows = Bom().PreviewEstimate(q, 20);
        Assert.Equal(12, rows.First(r => r.Material.Id == go).Estimated);
        Assert.Equal(2.4, rows.First(r => r.Material.Id == son).Estimated, precision: 5);
    }

    [Fact]
    public void PreviewEstimate_InvalidCommon_Throws()
    {
        var go = SeedMaterial("GO-R129H", 100);
        var q = SeedQuote(QuoteStatus.Nhap, "R129H");
        SeedBomLine(q, go, 10, 10);
        Assert.Throws<RuleException>(() => Bom().PreviewEstimate(q, 101));
        Assert.Throws<RuleException>(() => Bom().PreviewEstimate(q, -5));
    }

    [Fact]
    public void PreviewEstimate_DoesNotWriteDb()
    {
        // "Tính nhanh" CHỈ tính nháp: không ghi BomLines, không giữ chỗ, không phiếu, không đổi tồn.
        var go = SeedMaterial("GO-R129I", 5);
        var q = SeedQuote(QuoteStatus.Nhap, "R129I");
        SeedBomLine(q, go, 10, 10);
        var bomBefore = TestDbHelper.ScalarLong(_db.Conn, "SELECT COUNT(*) FROM BomLines;");
        var resBefore = TestDbHelper.ScalarLong(_db.Conn, "SELECT COUNT(*) FROM Reservations;");
        var slipsBefore = TestDbHelper.ScalarLong(_db.Conn, "SELECT COUNT(*) FROM StockSlips;");
        var stockBefore = Stock().CurrentStock(go);
        var rows = Bom().PreviewEstimate(q, 20);
        Assert.Single(rows);
        Assert.Equal(12, rows[0].Estimated);
        Assert.Equal(bomBefore, TestDbHelper.ScalarLong(_db.Conn, "SELECT COUNT(*) FROM BomLines;"));
        Assert.Equal(resBefore, TestDbHelper.ScalarLong(_db.Conn, "SELECT COUNT(*) FROM Reservations;"));
        Assert.Equal(slipsBefore, TestDbHelper.ScalarLong(_db.Conn, "SELECT COUNT(*) FROM StockSlips;"));
        Assert.Equal(stockBefore, Stock().CurrentStock(go));
    }
}
