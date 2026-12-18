using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

/// <summary>R9 — Lọc phiếu kho ở S9 (mẫu SlipFilter V2-15, thêm lọc theo trạng thái Q-K4).</summary>
public sealed class SlipFilter
{
    public SlipType? Type { get; set; }
    public SlipStatus? Status { get; set; }
    public long? MaterialId { get; set; }
    public long? TaskId { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? Search { get; set; }
    public static SlipFilter Default => new();
}

/// <summary>R9 — 1 dòng phiếu kho ở S9 (mẫu ListSlips V2-15).</summary>
public sealed record SlipRow(
    StockSlip Slip, string MaterialName, string MaterialUnit, string? TaskTitle,
    string CreatedByName, double StockAfter);

/// <summary>R10 — 1 dòng bảng vật tư ở S8: tồn + giữ chỗ + khả dụng + giá trị tồn
/// (giá trị = null khi vai trò hiện tại không được xem tiền — ẩn theo vai trò).</summary>
public sealed record MaterialStockRow(
    Material Material, double Stock, double Reserved, double Available, double? Value);

/// <summary>R10 — mức thiếu vật tư so với nhu cầu hợp đồng Đã ký: đủ / thiếu một phần
/// / thiếu hẳn (khả dụng ≤ 0 mà còn nhu cầu). Dùng cho 2 mức cảnh báo ở S8.</summary>
public enum PurchaseNeed { Du = 0, ThieuMotPhan = 1, ThieuHan = 2 }

/// <summary>R10 — 1 dòng khối "Đề xuất mua hàng (PO)" ở S8: chỉ GỢI Ý, không tự tạo đơn.
/// Shortage = Demand − Available (số còn thiếu = số đề xuất mua).</summary>
public sealed record PurchaseSuggestion(
    long MaterialId, string Code, string Name, string Unit,
    double Available, double Demand, double Shortage, string LastSupplier);

/// <summary>
/// R9 — Phiếu kho S9/S10 theo spec V2.1 §C-S9/S10, §D3, §D4 (quy tắc K3 cốt lõi):
/// phiếu mới tạo ở Lưu tạm (chưa trừ/cộng tồn); CHỈ khi chuyển sang Hoàn thành mới
/// trừ/cộng tồn + tính lại AvgCost (nhập) / snapshot UnitCost (xuất). Phiếu đã lưu
/// không sửa/không xóa — sai thì hủy (Lưu tạm → Đã hủy) hoặc tạo phiếu điều chỉnh
/// ngược (Hoàn thành → phiếu ngược, phiếu gốc giữ nguyên). Mọi thao tác đổi kho
/// cần key <c>inventory.manage</c> (Thủ kho / Quản lý / Giám sát mặc định).
/// </summary>
public sealed class StockService
{
    private readonly AppDb _db;

    public StockService(AppDb db) => _db = db;

    /// <summary>P-6 (V1.2): số lượng tối đa 2 thập phân, bỏ số 0 thừa.</summary>
    public static string FormatQty(double q) =>
        q == Math.Truncate(q) ? ((long)q).ToString() : q.ToString("0.##");

    public string NextSlipCode(SlipType type) => NextSlipCodeTx(null, type);

    private string NextSlipCodeTx(SqliteTransaction? tx, SlipType type)
    {
        var prefix = type == SlipType.Nhap ? "NK-" : "XK-";
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT Code FROM StockSlips WHERE Code LIKE $p ORDER BY Id DESC LIMIT 1;";
        cmd.Parameters.AddWithValue("$p", prefix + "%");
        var last = cmd.ExecuteScalar() as string;
        var n = 0;
        if (last != null && last.Length > 3 && int.TryParse(last[3..], out var v)) n = v;
        return $"{prefix}{(n + 1):D6}";
    }

    // ---------- Đọc ----------

    private const string SlipCols =
        "Id, Code, Type, MaterialId, Quantity, SlipDate, TaskId, ReceiverId, Supplier, " +
        "UnitPrice, Status, UnitCost, CompletedAtUtc, CompletedById, Note, CreatedById, CreatedAtUtc, QuoteId";

    private static StockSlip ReadSlip(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Code = r.GetString(1),
        Type = (SlipType)r.GetInt32(2),
        MaterialId = r.GetInt64(3),
        Quantity = r.GetDouble(4),
        SlipDate = DateOnly.Parse(r.GetString(5)),
        TaskId = r.IsDBNull(6) ? null : r.GetInt64(6),
        ReceiverId = r.IsDBNull(7) ? null : r.GetInt64(7),
        Supplier = r.GetString(8),
        UnitPrice = r.IsDBNull(9) ? null : r.GetDouble(9),
        Status = (SlipStatus)r.GetInt32(10),
        UnitCost = r.IsDBNull(11) ? null : r.GetDouble(11),
        CompletedAtUtc = r.IsDBNull(12) ? null : DateTime.Parse(r.GetString(12)),
        CompletedById = r.IsDBNull(13) ? null : r.GetInt64(13),
        Note = r.GetString(14),
        CreatedById = r.GetInt64(15),
        CreatedAtUtc = DateTime.Parse(r.GetString(16)),
        QuoteId = r.IsDBNull(17) ? null : r.GetInt64(17),
    };

    private const string MaterialCols =
        "Id, Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, AvgCost, SuggestedPrice, CreatedAtUtc";

    private static Material ReadMaterial(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Code = r.GetString(1),
        Name = r.GetString(2),
        Unit = r.GetString(3),
        Group = (MaterialGroup)r.GetInt32(4),
        OpeningStock = r.GetDouble(5),
        WarnLevel = r.GetDouble(6),
        CriticalLevel = r.GetDouble(7),
        AvgCost = r.GetDouble(8),
        SuggestedPrice = r.IsDBNull(9) ? null : r.GetInt64(9),
        CreatedAtUtc = DateTime.Parse(r.GetString(10)),
    };

    public Material? GetMaterial(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {MaterialCols} FROM Materials WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadMaterial(r) : null;
    }

    public List<Material> ListMaterials()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {MaterialCols} FROM Materials ORDER BY Name COLLATE NOCASE;";
        using var r = cmd.ExecuteReader();
        var list = new List<Material>();
        while (r.Read()) list.Add(ReadMaterial(r));
        return list;
    }

    public StockSlip? Get(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {SlipCols} FROM StockSlips WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadSlip(r) : null;
    }

    private StockSlip? GetTx(SqliteTransaction tx, long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = $"SELECT {SlipCols} FROM StockSlips WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadSlip(r) : null;
    }

    /// <summary>Tồn hiện tại = Tồn đầu + nhập − xuất — CHỈ tính phiếu Hoàn thành (quy tắc K3).
    /// Phiếu Lưu tạm/Đã hủy không đổi tồn.</summary>
    public double CurrentStock(long materialId)
    {
        var m = GetMaterial(materialId) ?? throw new RuleException("Vật tư không tồn tại.");
        return m.OpeningStock + SlipSumTx(null, materialId);
    }

    private double SlipSumTx(SqliteTransaction? tx, long materialId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT COALESCE(SUM(CASE WHEN Type = 0 THEN Quantity ELSE -Quantity END), 0) " +
            "FROM StockSlips WHERE MaterialId = $m AND Status = 1;";
        cmd.Parameters.AddWithValue("$m", materialId);
        return Convert.ToDouble(cmd.ExecuteScalar());
    }

    // ---------- R10 — S8 Kho: tồn khả dụng + giá trị tồn + PO gợi ý ----------

    /// <summary>R10 (K4) — tổng số đang giữ chỗ của vật tư (bảng Reservations, R1).</summary>
    public double ReservedQty(long materialId)
    {
        _ = GetMaterial(materialId) ?? throw new RuleException("Vật tư không tồn tại.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(SUM(Qty), 0) FROM Reservations WHERE MaterialId = $m;";
        cmd.Parameters.AddWithValue("$m", materialId);
        return Convert.ToDouble(cmd.ExecuteScalar());
    }

    /// <summary>R10 (K4) — helper DÙNG CHUNG cho R12 (S13 BOM): tồn khả dụng =
    /// tồn hiện tại (chỉ phiếu Hoàn thành — <see cref="CurrentStock"/>) − tổng giữ chỗ.
    /// KHÔNG tính lại tồn ở đây. Âm khi giữ vượt tồn / tồn âm tạm thời (quyết 103 (11)).</summary>
    public double AvailableStock(long materialId) => CurrentStock(materialId) - ReservedQty(materialId);

    /// <summary>R11 — tổng giá trị tồn kho = Σ(Tồn cuối × AvgCost) toàn kho (helper
    /// dùng chung do T3 định nghĩa; S17 dùng lại, không tự tính riêng ở view).
    /// null khi chưa có vật tư nào có AvgCost &gt; 0 (chưa đủ dữ liệu đơn giá nhập)
    /// — không trả 0 để tránh hiểu lầm là kho không có giá trị.</summary>
    public double? TotalStockValue()
    {
        var materials = ListMaterials();
        if (!materials.Any(m => m.AvgCost > 0)) return null;
        return materials.Sum(m => CurrentStock(m.Id) * m.AvgCost);
    }

    /// <summary>R10 — giá trị tồn = Tồn cuối × AvgCost (giá vốn bình quân gia quyền, §D4).</summary>
    public double StockValue(long materialId)
    {
        var m = GetMaterial(materialId) ?? throw new RuleException("Vật tư không tồn tại.");
        return CurrentStock(materialId) * m.AvgCost;
    }

    /// <summary>R10 — ai được xem cột tiền ở S8: Quản lý/Admin + Thủ kho
    /// (<see cref="FinanceVisibility.CanSeeCost"/> — inventory.cost.view / finance.view).
    /// Sale/Giám sát/Thợ ẩn cột "Giá trị tồn" (§B2).</summary>
    public bool CanSeeStockValue(User actor) =>
        FinanceVisibility.CanSeeCost(Authorization.PermissionsFor(_db, actor));

    /// <summary>R10 — bảng vật tư S8: tồn + giữ chỗ + khả dụng + giá trị tồn
    /// (Value = null khi vai trò không được xem tiền).</summary>
    public List<MaterialStockRow> ListMaterialStock(User actor)
    {
        var canSeeValue = CanSeeStockValue(actor);
        return ListMaterials().Select(m =>
        {
            var stock = m.OpeningStock + SlipSumTx(null, m.Id);
            var reserved = ReservedQty(m.Id);
            return new MaterialStockRow(m, stock, reserved, stock - reserved,
                canSeeValue ? stock * m.AvgCost : null);
        }).ToList();
    }

    /// <summary>R10 — trạng thái tồn theo 2 mức cảnh báo của vật tư (chỉ mức &gt; 0 mới tính):
    /// Tồn = 0 → Hết hàng; 0 &lt; tồn ≤ mức nguy cấp → Nguy cấp;
    /// mức nguy cấp &lt; tồn ≤ mức cảnh báo → Tồn thấp; còn lại → Đủ.</summary>
    public StockStatus StockStatusFor(long materialId)
    {
        var m = GetMaterial(materialId) ?? throw new RuleException("Vật tư không tồn tại.");
        var stock = CurrentStock(materialId);
        if (stock <= 0) return StockStatus.HetHang;
        if (m.CriticalLevel > 0 && stock <= m.CriticalLevel) return StockStatus.NguyCap;
        if (m.WarnLevel > 0 && stock <= m.WarnLevel) return StockStatus.TonThap;
        return StockStatus.Du;
    }

    /// <summary>R10 — tổng nhu cầu BOM của vật tư từ các hợp đồng Đang thi công
    /// ("Hợp đồng đang thi công" = CHỈ Đã ký — quyết việc 103 (12)). Định mức =
    /// lượng tinh × (1 + % hao hụt). Dedupe theo QuoteId: cộng theo từng
    /// (QuoteId, MaterialId) trước rồi mới cộng gộp (1 báo giá chỉ có tối đa
    /// 1 hợp đồng — Contracts.QuoteId UNIQUE — nên không nhân đôi).</summary>
    public double DemandQty(long materialId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT COALESCE(SUM(PerQuoteQty), 0) FROM (
                SELECT b.MaterialId, b.QuoteId,
                    SUM(b.NetQty * (1 + b.WastePercent / 100.0)) AS PerQuoteQty
                FROM BomLines b JOIN Contracts c ON c.QuoteId = b.QuoteId
                WHERE c.Status = 1 AND b.MaterialId = $m
                GROUP BY b.MaterialId, b.QuoteId);
            """;
        cmd.Parameters.AddWithValue("$m", materialId);
        return Convert.ToDouble(cmd.ExecuteScalar());
    }

    /// <summary>R10 — 2 mức cảnh báo thiếu so với nhu cầu hợp đồng Đã ký:
    /// không nhu cầu hoặc khả dụng ≥ nhu cầu → Đủ; 0 &lt; khả dụng &lt; nhu cầu →
    /// thiếu một phần; khả dụng ≤ 0 mà còn nhu cầu → thiếu hẳn.</summary>
    public PurchaseNeed NeedStatus(long materialId)
    {
        var demand = DemandQty(materialId);
        if (demand <= 0) return PurchaseNeed.Du;
        var available = AvailableStock(materialId);
        if (available <= 0) return PurchaseNeed.ThieuHan;
        return available < demand ? PurchaseNeed.ThieuMotPhan : PurchaseNeed.Du;
    }

    /// <summary>R10 (K5) — khối "Đề xuất mua hàng (PO)": CHỈ GỢI Ý, không tự tạo đơn.
    /// Liệt kê vật tư có tồn khả dụng &lt; nhu cầu (cả thiếu một phần, không chỉ
    /// thiếu hẳn). Số còn thiếu = nhu cầu − tồn khả dụng (= số đề xuất mua).
    /// Nhà cung cấp gần nhất = NCC trên phiếu nhập Hoàn thành mới nhất của mã.</summary>
    public List<PurchaseSuggestion> ListPurchaseSuggestions()
    {
        var suggestions = new List<PurchaseSuggestion>();
        foreach (var m in ListMaterials())
        {
            var stock = m.OpeningStock + SlipSumTx(null, m.Id);
            var reserved = ReservedQty(m.Id);
            var available = stock - reserved;
            var demand = DemandQty(m.Id);
            if (demand <= 0 || available >= demand) continue;
            suggestions.Add(new PurchaseSuggestion(m.Id, m.Code, m.Name, m.Unit,
                available, demand, demand - available, LastSupplier(m.Id)));
        }

        return suggestions;
    }

    private string LastSupplier(long materialId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Supplier FROM StockSlips WHERE MaterialId = $m AND Type = 0 " +
            "AND Status = 1 AND Supplier <> '' ORDER BY SlipDate DESC, Id DESC LIMIT 1;";
        cmd.Parameters.AddWithValue("$m", materialId);
        return cmd.ExecuteScalar() as string ?? "";
    }

    /// <summary>R10 — xóa vật tư (chỉ người có <c>inventory.manage</c>). Chặn khi vật tư
    /// đang giữ chỗ hoặc đã có phiếu kho (giữ lịch sử kiểm toán); vật tư chỉ còn
    /// tồn đầu mà chưa có phiếu/giữ chỗ thì xóa được — UI hỏi xác nhận trước khi
    /// xóa vật tư còn tồn.</summary>
    public void DeleteMaterial(User actor, long materialId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.InventoryManage);
        _ = GetMaterial(materialId) ?? throw new RuleException("Vật tư không tồn tại.");
        using (var check = _db.Conn.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(*) FROM Reservations WHERE MaterialId = $m;";
            check.Parameters.AddWithValue("$m", materialId);
            if ((long)check.ExecuteScalar()! > 0)
                throw new RuleException("Vật tư đang giữ chỗ cho báo giá/hợp đồng nên không xóa được.");
        }

        using (var check = _db.Conn.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(*) FROM StockSlips WHERE MaterialId = $m;";
            check.Parameters.AddWithValue("$m", materialId);
            if ((long)check.ExecuteScalar()! > 0)
                throw new RuleException("Vật tư đã có phiếu kho nên không xóa được.");
        }

        using var del = _db.Conn.CreateCommand();
        del.CommandText = "DELETE FROM Materials WHERE Id = $m;";
        del.Parameters.AddWithValue("$m", materialId);
        del.ExecuteNonQuery();
    }

    /// <summary>Tồn của vật tư ngay sau khi phiếu này được ghi (chỉ phiếu Hoàn thành mới
    /// tính — phiếu Lưu tạm hiện tồn chưa gồm nó).</summary>
    public double StockAfterSlip(StockSlip slip)
    {
        var m = GetMaterial(slip.MaterialId) ?? throw new RuleException("Vật tư không tồn tại.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(SUM(CASE WHEN Type = 0 THEN Quantity ELSE -Quantity END), 0) " +
            "FROM StockSlips WHERE MaterialId = $m AND Status = 1 AND Id <= $id;";
        cmd.Parameters.AddWithValue("$m", slip.MaterialId);
        cmd.Parameters.AddWithValue("$id", slip.Id);
        return m.OpeningStock + Convert.ToDouble(cmd.ExecuteScalar());
    }

    public List<SlipRow> ListSlips(SlipFilter f)
    {
        using var cmd = _db.Conn.CreateCommand();
        var where = new List<string>();
        if (f.Type is not null) { where.Add("s.Type = $t"); cmd.Parameters.AddWithValue("$t", (int)f.Type.Value); }
        if (f.Status is not null) { where.Add("s.Status = $st"); cmd.Parameters.AddWithValue("$st", (int)f.Status.Value); }
        if (f.MaterialId is not null) { where.Add("s.MaterialId = $m"); cmd.Parameters.AddWithValue("$m", f.MaterialId.Value); }
        if (f.TaskId is not null) { where.Add("s.TaskId = $task"); cmd.Parameters.AddWithValue("$task", f.TaskId.Value); }
        if (f.From is not null) { where.Add("s.SlipDate >= $from"); cmd.Parameters.AddWithValue("$from", f.From.Value.ToString("yyyy-MM-dd")); }
        if (f.To is not null) { where.Add("s.SlipDate <= $to"); cmd.Parameters.AddWithValue("$to", f.To.Value.ToString("yyyy-MM-dd")); }
        if (!string.IsNullOrWhiteSpace(f.Search)) { where.Add("s.Code LIKE $q COLLATE NOCASE"); cmd.Parameters.AddWithValue("$q", "%" + f.Search.Trim() + "%"); }
        cmd.CommandText = "SELECT s.Id, s.Code, s.Type, s.MaterialId, s.Quantity, s.SlipDate, s.TaskId, " +
            "s.ReceiverId, s.Supplier, s.UnitPrice, s.Status, s.UnitCost, s.CompletedAtUtc, s.CompletedById, " +
            "s.Note, s.CreatedById, s.CreatedAtUtc, s.QuoteId, m.Name, m.Unit, t.Title, u.Name " +
            "FROM StockSlips s JOIN Materials m ON m.Id = s.MaterialId " +
            "LEFT JOIN Tasks t ON t.Id = s.TaskId LEFT JOIN Users u ON u.Id = s.CreatedById" +
            (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "") +
            " ORDER BY s.SlipDate DESC, s.Id DESC;";
        var rows = new List<SlipRow>();
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                var slip = new StockSlip
                {
                    Id = r.GetInt64(0),
                    Code = r.GetString(1),
                    Type = (SlipType)r.GetInt32(2),
                    MaterialId = r.GetInt64(3),
                    Quantity = r.GetDouble(4),
                    SlipDate = DateOnly.Parse(r.GetString(5)),
                    TaskId = r.IsDBNull(6) ? null : r.GetInt64(6),
                    ReceiverId = r.IsDBNull(7) ? null : r.GetInt64(7),
                    Supplier = r.GetString(8),
                    UnitPrice = r.IsDBNull(9) ? null : r.GetDouble(9),
                    Status = (SlipStatus)r.GetInt32(10),
                    UnitCost = r.IsDBNull(11) ? null : r.GetDouble(11),
                    CompletedAtUtc = r.IsDBNull(12) ? null : DateTime.Parse(r.GetString(12)),
                    CompletedById = r.IsDBNull(13) ? null : r.GetInt64(13),
                    Note = r.GetString(14),
                    CreatedById = r.GetInt64(15),
                    CreatedAtUtc = DateTime.Parse(r.GetString(16)),
                    QuoteId = r.IsDBNull(17) ? null : r.GetInt64(17),
                };
                rows.Add(new SlipRow(slip, r.GetString(18), r.GetString(19),
                    r.IsDBNull(20) ? null : r.GetString(20),
                    r.IsDBNull(21) ? "?" : r.GetString(21), 0));
            }
        }

        // Tồn sau từng phiếu (tính riêng — chỉ phiếu Hoàn thành mới đổi tồn).
        return rows.Select(row => row with { StockAfter = StockAfterSlip(row.Slip) }).ToList();
    }

    // ---------- Tạo phiếu (luôn Lưu tạm) ----------

    /// <summary>Tạo phiếu mới ở trạng thái Lưu tạm (chưa trừ/cộng tồn — quy tắc K3).
    /// Phiếu nhập bắt buộc đơn giá nhập &gt; 0 (§H-7/Q-D2); phiếu xuất bắt buộc việc +
    /// người nhận. Tạo Lưu tạm KHÔNG chặn xuất quá tồn — chặn ở lúc Hoàn thành.
    /// <paramref name="quoteId"/>: phiếu xuất tự sinh từ báo giá duyệt (R13) — vẫn
    /// Lưu tạm, không trừ tồn ngay (quyết việc 103 (1)).</summary>
    public StockSlip Create(User actor, SlipType type, long materialId, double quantity, DateOnly slipDate,
        long? taskId = null, long? receiverId = null, string supplier = "", double? unitPrice = null,
        string note = "", long? quoteId = null)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.InventoryManage);
        var m = GetMaterial(materialId) ?? throw new RuleException("Vật tư không tồn tại.");
        if (quantity <= 0) throw new RuleException("Số lượng phiếu phải lớn hơn 0.");
        if (type == SlipType.Xuat)
        {
            if (taskId is null) throw new RuleException("Phiếu xuất phải chọn việc thi công.");
            var taskStatus = TaskStatusOf(taskId.Value) ?? throw new RuleException("Việc không tồn tại.");
            if (taskStatus is WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)
                throw new RuleException("Chỉ xuất kho cho việc chưa hoàn thành, chưa hủy.");
            if (receiverId is null) throw new RuleException("Phiếu xuất phải chọn người nhận.");
            if (!UserExists(receiverId.Value)) throw new RuleException("Người nhận không tồn tại.");
        }
        else
        {
            if (unitPrice is null or <= 0)
                throw new RuleException("Phiếu nhập phải ghi đơn giá nhập để tính giá vốn bình quân.");
        }

        if (quoteId is not null && !QuoteExists(quoteId.Value))
            throw new RuleException("Báo giá không tồn tại.");

        var code = NextSlipCode(type);
        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = """
            INSERT INTO StockSlips (Code, Type, MaterialId, Quantity, SlipDate, TaskId, ReceiverId,
                Supplier, UnitPrice, Status, UnitCost, Note, CreatedById, CreatedAtUtc, QuoteId)
            VALUES ($c, $t, $m, $q, $d, $task, $recv, $sup, $price, $st, NULL, $n, $by, $at, $qid);
            SELECT last_insert_rowid();
            """;
        ins.Parameters.AddWithValue("$c", code);
        ins.Parameters.AddWithValue("$t", (int)type);
        ins.Parameters.AddWithValue("$m", materialId);
        ins.Parameters.AddWithValue("$q", quantity);
        ins.Parameters.AddWithValue("$d", slipDate.ToString("yyyy-MM-dd"));
        ins.Parameters.AddWithValue("$task", (object?)taskId ?? DBNull.Value);
        ins.Parameters.AddWithValue("$recv", (object?)receiverId ?? DBNull.Value);
        ins.Parameters.AddWithValue("$sup", type == SlipType.Nhap ? (supplier ?? "").Trim() : "");
        ins.Parameters.AddWithValue("$price", type == SlipType.Nhap ? (object?)unitPrice : DBNull.Value);
        ins.Parameters.AddWithValue("$st", (int)SlipStatus.LuuTam);
        ins.Parameters.AddWithValue("$n", (note ?? "").Trim());
        ins.Parameters.AddWithValue("$by", actor.Id);
        ins.Parameters.AddWithValue("$at", DateTime.UtcNow.ToString("o"));
        ins.Parameters.AddWithValue("$qid", (object?)quoteId ?? DBNull.Value);
        var id = (long)ins.ExecuteScalar()!;
        return Get(id)!;
    }

    private WorkTaskStatus? TaskStatusOf(long taskId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Status FROM Tasks WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", taskId);
        var v = cmd.ExecuteScalar();
        return v is null ? null : (WorkTaskStatus)Convert.ToInt32(v);
    }

    private bool UserExists(long userId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Users WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", userId);
        return (long)cmd.ExecuteScalar()! > 0;
    }

    private bool QuoteExists(long quoteId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Quotes WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", quoteId);
        return (long)cmd.ExecuteScalar()! > 0;
    }

    // ---------- Hoàn thành (ghi kho thật) ----------

    /// <summary>Hoàn thành phiếu Lưu tạm: ghi tồn thật + (nhập) tính lại AvgCost bình quân
    /// gia quyền (§D4) / (xuất) snapshot UnitCost = AvgCost lúc đó (§D4, R17 đọc).
    /// Chặn xuất quá tồn ở đây ("Tồn chỉ còn X, không xuất được Y.").</summary>
    public StockSlip Complete(User actor, long slipId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.InventoryManage);
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            var slip = GetTx(tx, slipId) ?? throw new RuleException("Phiếu không tồn tại.");
            if (slip.Status != SlipStatus.LuuTam)
                throw new RuleException("Chỉ hoàn thành phiếu đang Lưu tạm.");
            var m = GetMaterial(slip.MaterialId) ?? throw new RuleException("Vật tư không tồn tại.");
            var stockBefore = m.OpeningStock + SlipSumTx(tx, slip.MaterialId);
            if (slip.Type == SlipType.Xuat && slip.Quantity > stockBefore)
                throw new RuleException($"Tồn chỉ còn {FormatQty(stockBefore)} {m.Unit}, không xuất được {FormatQty(slip.Quantity)}.");
            ApplyCompletion(tx, slip, actor, stockBefore, m.AvgCost);
            // R12 (§D3.3) — ĐIỂM GỌI DUY NHẤT: phiếu xuất Hoàn thành → giảm giữ chỗ
            // theo số lượng xuất của mã đó (FIFO, hết thì xóa dòng). Phiếu nhập không đụng
            // giữ chỗ; hủy phiếu Hoàn thành đi qua Cancel/phiếu ngược, không qua đây.
            // Việc 128 (Q-01): truyền slip.Id để ghi lại phần đã giảm vào
            // ReservationReductions (Cancel cộng lại đúng bản ghi này).
            if (slip.Type == SlipType.Xuat)
                new ReservationService(_db).ReduceForCompletedSlip(tx, slip.Id, slip.MaterialId, slip.Quantity);
            tx.Commit();
            return Get(slipId)!;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>Ghi phiếu thành Hoàn thành trong transaction có sẵn: cập nhật Status +
    /// ngày/người hoàn thành + UnitCost snapshot (xuất) / tính lại AvgCost (nhập có giá).
    /// <paramref name="stockBefore"/>: tồn trước phiếu (chỉ phiếu Hoàn thành);
    /// <paramref name="avgBefore"/>: AvgCost trước phiếu.</summary>
    private void ApplyCompletion(SqliteTransaction tx, StockSlip slip, User actor,
        double stockBefore, double avgBefore)
    {
        double? unitCost = null;
        if (slip.Type == SlipType.Xuat) unitCost = avgBefore;
        using (var upd = _db.Conn.CreateCommand())
        {
            upd.Transaction = tx;
            upd.CommandText = "UPDATE StockSlips SET Status = 1, UnitCost = $uc, " +
                "CompletedAtUtc = $at, CompletedById = $by WHERE Id = $id;";
            upd.Parameters.AddWithValue("$uc", (object?)unitCost ?? DBNull.Value);
            upd.Parameters.AddWithValue("$at", DateTime.UtcNow.ToString("o"));
            upd.Parameters.AddWithValue("$by", actor.Id);
            upd.Parameters.AddWithValue("$id", slip.Id);
            upd.ExecuteNonQuery();
        }

        // §D4: phiếu nhập Hoàn thành → AvgMới = (Tồn cũ×Avg cũ + Số nhập×Đơn giá)/(Tồn cũ+Số nhập);
        // Tồn cũ + Số nhập ≤ 0 → AvgMới = Đơn giá nhập. Phiếu nhập cũ không đơn giá
        // không tham gia (AvgCost giữ nguyên).
        if (slip.Type == SlipType.Nhap && slip.UnitPrice.HasValue)
        {
            var denom = stockBefore + slip.Quantity;
            var avgNew = denom <= 0
                ? slip.UnitPrice.Value
                : (stockBefore * avgBefore + slip.Quantity * slip.UnitPrice.Value) / denom;
            using var updAvg = _db.Conn.CreateCommand();
            updAvg.Transaction = tx;
            updAvg.CommandText = "UPDATE Materials SET AvgCost = $a WHERE Id = $m;";
            updAvg.Parameters.AddWithValue("$a", avgNew);
            updAvg.Parameters.AddWithValue("$m", slip.MaterialId);
            updAvg.ExecuteNonQuery();
        }
    }

    // ---------- Hủy ----------

    /// <summary>Hủy phiếu. Lưu tạm → Đã hủy (không đổi tồn, không phiếu ngược).
    /// Hoàn thành → tạo phiếu điều chỉnh ngược (loại ngược, Hoàn thành ngay, ghi chú
    /// "Hoàn tác phiếu {mã}") — phiếu gốc KHÔNG sửa (giữ lịch sử kiểm toán).
    /// Trả về phiếu ngược (khi hủy Hoàn thành) hoặc chính phiếu đã hủy (khi hủy Lưu tạm).
    /// Hủy phiếu nhập Hoàn thành mà tồn đã xuất bớt → MIỄN chặn xuất quá tồn
    /// (quyết việc 103 (11)); tồn âm tạm thời hiện đỏ ở S8 (R10).</summary>
    public StockSlip Cancel(User actor, long slipId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.InventoryManage);
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            var slip = GetTx(tx, slipId) ?? throw new RuleException("Phiếu không tồn tại.");
            if (slip.Status == SlipStatus.DaHuy)
                throw new RuleException("Phiếu đã hủy rồi.");
            if (slip.Status == SlipStatus.LuuTam)
            {
                using var upd = _db.Conn.CreateCommand();
                upd.Transaction = tx;
                upd.CommandText = "UPDATE StockSlips SET Status = 2 WHERE Id = $id;";
                upd.Parameters.AddWithValue("$id", slip.Id);
                upd.ExecuteNonQuery();
                tx.Commit();
                return Get(slipId)!;
            }

            // Hoàn thành → phiếu điều chỉnh ngược (không sửa phiếu gốc).
            var reverseType = slip.Type == SlipType.Nhap ? SlipType.Xuat : SlipType.Nhap;
            var m = GetMaterial(slip.MaterialId) ?? throw new RuleException("Vật tư không tồn tại.");
            var stockBefore = m.OpeningStock + SlipSumTx(tx, slip.MaterialId);
            var reverse = new StockSlip
            {
                Code = NextSlipCodeTx(tx, reverseType),
                Type = reverseType,
                MaterialId = slip.MaterialId,
                Quantity = slip.Quantity,
                // Việc 154 (c): ngày phiếu đảo = ngày VN (STD-N4) — ngày nghiệp vụ
                // hiển thị trên chứng từ, không phải ngày lưu trữ (CreatedAtUtc
                // ngay dưới vẫn giữ UTC). Ngày UTC lệch 1 ngày trong khung
                // 00:00–07:00 VN → phiếu in/lọc sai ngày.
                SlipDate = LocalDate.Today(),
                // Phiếu ngược là điều chỉnh kho, không gắn việc/người nhận.
                Supplier = reverseType == SlipType.Nhap ? slip.Supplier : "",
                // Hàng xuất trả lại kho theo đúng giá vốn lúc xuất (giữ AvgCost đúng);
                // phiếu ngược loại Xuất không có đơn giá nhập.
                UnitPrice = reverseType == SlipType.Nhap ? slip.UnitCost : null,
                Status = SlipStatus.HoanThanh,
                Note = $"Hoàn tác phiếu {slip.Code}",
                CreatedById = actor.Id,
                CreatedAtUtc = DateTime.UtcNow,
            };
            using (var ins = _db.Conn.CreateCommand())
            {
                ins.Transaction = tx;
                ins.CommandText = """
                    INSERT INTO StockSlips (Code, Type, MaterialId, Quantity, SlipDate, TaskId, ReceiverId,
                        Supplier, UnitPrice, Status, UnitCost, Note, CreatedById, CreatedAtUtc, QuoteId, ReversesSlipId)
                    VALUES ($c, $t, $m, $q, $d, NULL, NULL, $sup, $price, 1, NULL, $n, $by, $at, NULL, $rev);
                    SELECT last_insert_rowid();
                    """;
                ins.Parameters.AddWithValue("$c", reverse.Code);
                ins.Parameters.AddWithValue("$t", (int)reverse.Type);
                ins.Parameters.AddWithValue("$m", reverse.MaterialId);
                ins.Parameters.AddWithValue("$q", reverse.Quantity);
                ins.Parameters.AddWithValue("$d", reverse.SlipDate.ToString("yyyy-MM-dd"));
                ins.Parameters.AddWithValue("$sup", reverse.Supplier);
                ins.Parameters.AddWithValue("$price", (object?)reverse.UnitPrice ?? DBNull.Value);
                ins.Parameters.AddWithValue("$n", reverse.Note);
                ins.Parameters.AddWithValue("$by", actor.Id);
                ins.Parameters.AddWithValue("$at", DateTime.UtcNow.ToString("o"));
                ins.Parameters.AddWithValue("$rev", slip.Id);
                reverse.Id = (long)ins.ExecuteScalar()!;
            }

            // Phiếu ngược Hoàn thành ngay: ghi tồn + snapshot/AvgCost như Complete —
            // KHÔNG chặn xuất quá tồn (quyết việc 103 (11)).
            ApplyCompletion(tx, reverse, actor, stockBefore, m.AvgCost);
            // Việc 128 (Q-01): hủy phiếu xuất Hoàn thành → khôi phục đúng phần giữ chỗ
            // phiếu gốc đã giảm (ghi lại lúc Complete). Phiếu nhập không đụng giữ chỗ
            // nên không khôi phục; hủy phiếu Lưu tạm đã return ở trên nên không tới đây.
            // Việc 130, W5 (SPEC-G8): phiếu ngược nối về phiếu gốc bằng ReversesSlipId
            // để FinanceService trừ lại giá vốn (phiếu ngược vẫn TaskId NULL — khi
            // hiển thị vẫn "không gắn việc"). Phiếu ngược tạo TRƯỚC vòng này có
            // ReversesSlipId NULL nên không được trừ (không backfill — như giới hạn
            // việc 128: phiếu hoàn thành trước vòng đó bị hủy không khôi phục giữ chỗ).
            if (slip.Type == SlipType.Xuat)
                new ReservationService(_db).RestoreForCancelledSlip(tx, slip.Id);
            tx.Commit();
            return Get(reverse.Id)!;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    // ---------- Sửa/xóa: phiếu đã lưu không sửa/không xóa ----------

    /// <summary>Phiếu đã lưu không sửa được — kể cả Lưu tạm (sai thì Hủy rồi tạo phiếu mới,
    /// hoặc tạo phiếu điều chỉnh ngược). Luôn ném RuleException.</summary>
    public void Update(User actor, long slipId, double quantity, string note)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.InventoryManage);
        _ = Get(slipId) ?? throw new RuleException("Phiếu không tồn tại.");
        throw new RuleException("Phiếu đã lưu không sửa được — nhập sai thì tạo phiếu điều chỉnh ngược.");
    }

    /// <summary>Phiếu đã lưu không xóa được — kể cả Lưu tạm (hủy phiếu Lưu tạm bằng nút
    /// [Hủy] ở S9; phiếu Hoàn thành hủy bằng phiếu điều chỉnh ngược). Luôn ném RuleException.</summary>
    public void Delete(User actor, long slipId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.InventoryManage);
        _ = Get(slipId) ?? throw new RuleException("Phiếu không tồn tại.");
        throw new RuleException("Phiếu đã lưu không xóa được — hủy phiếu Lưu tạm hoặc tạo phiếu điều chỉnh ngược.");
    }
}
