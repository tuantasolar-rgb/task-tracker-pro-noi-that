// V2 — Định mức vật tư (BOM) theo báo giá: 1 dòng BOM = 1 vật tư của 1 hạng mục.
// Định mức = lượng tinh × (1 + % hao hụt). % hao hụt sửa được từng dòng.
// BẢNG % HAO HỤT MẶC ĐỊNH ĐÃ KIỂM CHỨNG (từ bản kiểm chứng công nghệ trước thiết kế — V2-3):
//   Gỗ 10% (tủ chuẩn 8–12%), Phụ kiện 0% (đếm cái, không cắt), Sơn 4% (PU/UV 3–5%),
//   Keo 5% (TẠM — chưa có số kiểm chứng riêng), Điện nước 5% (TẠM — chưa có số kiểm chứng riêng),
//   Khác 0% (không có căn cứ).
// Đây là mapping nhóm vật tư kho (V1.3) → % hao hụt mặc định — quyết Giám đốc bổ sung 08/12.
// Các giá trị theo ỨNG DỤNG (tủ bếp 15%, cửa 18%, CNC 30%) người soạn sửa tay từng dòng,
// app KHÔNG tự đoán từ tên nhóm hạng mục (không nhìn tên mà suy ra tủ bếp hay cửa).

using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

/// <summary>Tấm ván chuẩn để gợi ý đổi tấm (V2-3): 1220×2440 mm = 2,98 m²/tấm;
/// 1220×2745 mm = 3,35 m²/tấm. Chỉ gợi ý khi vật tư tính theo m².</summary>
public static class SheetSizes
{
    public const double Panel1220x2440 = 2.98;
    public const double Panel1220x2745 = 3.35;

    /// <summary>"≈ X tấm (1220×2440 = 2,98 m²)" hoặc "" khi đơn vị không phải m² / định mức ≤ 0.</summary>
    public static string Hint(double normQty, string unit)
    {
        if (unit.Trim() != "m²" || normQty <= 0) return "";
        var p2440 = (int)Math.Ceiling(normQty / Panel1220x2440);
        return $"≈ {p2440} tấm 1220×2440 (2,98 m²/tấm)" +
            (normQty > Panel1220x2440 ? $" hoặc {(int)Math.Ceiling(normQty / Panel1220x2745)} tấm 1220×2745 (3,35 m²/tấm)" : "");
    }
}

public sealed class BomService
{
    private readonly AppDb _db;
    private readonly TaskService _svc;
    private readonly InventoryService _inv;

    public BomService(AppDb db, TaskService svc, InventoryService inv)
    {
        _db = db;
        _svc = svc;
        _inv = inv;
    }

    private void RequireManager()
    {
        if (_svc.CurrentUser.Role != Role.QuanLy)
            throw new RuleException("Chỉ Quản lý mới soạn báo giá, hợp đồng và định mức vật tư.");
    }

    /// <summary>Map nhóm vật tư kho → % hao hụt mặc định (quyết Giám đốc bổ sung 08/12).
    /// Keo và Điện nước là 5% TẠM (chưa kiểm chứng riêng) — nếu đội kiểm chứng sau cho số khác,
    /// chỉ sửa đúng 2 dòng này; mọi % mặc định chỉ áp lúc thêm dòng, sửa tay từng dòng không bị ghi đè.</summary>
    public static double DefaultWastePercent(MaterialGroup group) => group switch
    {
        MaterialGroup.Go => 10,
        MaterialGroup.PhuKien => 0,
        MaterialGroup.Son => 4,
        MaterialGroup.Keo => 5,        // TẠM — chưa có số kiểm chứng riêng
        MaterialGroup.DienNuoc => 5,   // TẠM — chưa có số kiểm chứng riêng
        _ => 0
    };

    private void Audit(long? taskId, string action, string detail)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO AuditLog (TaskId, UserId, Action, Detail, AtUtc) VALUES ($t, $u, $a, $d, $now);";
        cmd.Parameters.AddWithValue("$t", (object?)taskId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$u", _svc.CurrentUser.Id);
        cmd.Parameters.AddWithValue("$a", action);
        cmd.Parameters.AddWithValue("$d", detail);
        cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    private static BomLine ReadBom(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        QuoteId = r.GetInt64(1),
        QuoteItemId = r.GetInt64(2),
        MaterialId = r.GetInt64(3),
        NetQty = r.GetDouble(4),
        WastePercent = r.GetDouble(5),
        Unit = r.GetString(6),
        UnitPrice = r.GetInt64(7)
    };

    private const string BomCols = "Id, QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice";

    public BomLine? GetBomLine(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {BomCols} FROM BomLines WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadBom(r) : null;
    }

    public List<BomLine> ListBomLines(long quoteId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {BomCols} FROM BomLines WHERE QuoteId=$q ORDER BY QuoteItemId, Id;";
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        var list = new List<BomLine>();
        while (r.Read()) list.Add(ReadBom(r));
        return list;
    }

    /// <summary>Nhóm hạng mục chứa 1 hạng mục (để biết dòng BOM này thuộc việc nào khi tạo dự án).</summary>
    public long GetItemGroupId(long quoteItemId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT GroupId FROM QuoteItems WHERE Id=$i;";
        cmd.Parameters.AddWithValue("$i", quoteItemId);
        var v = cmd.ExecuteScalar();
        return v is null ? -1 : (long)v;
    }

    /// <summary>Gom theo mã vật tư: tổng định mức cần cho cả báo giá (để tự sinh phiếu XK / Cần mua).</summary>
    public List<(long MaterialId, double TotalRequired)> AggregateRequired(long quoteId)
    {
        var byMaterial = new Dictionary<long, double>();
        foreach (var l in ListBomLines(quoteId))
        {
            byMaterial.TryGetValue(l.MaterialId, out var cur);
            byMaterial[l.MaterialId] = cur + l.NormQty;
        }
        return byMaterial.OrderBy(kv => kv.Key).Select(kv => (kv.Key, kv.Value)).ToList();
    }

    /// <summary>Nhu cầu mua cuối màn BOM (V2-3): gom theo mã vật tư, tổng định mức − tồn kho.
    /// Đủ → còn lại 0; Thiếu X → còn lại X (số cần mua thêm).</summary>
    public List<(Material Material, double TotalRequired, double Stock, double Shortfall)> NeedsSummary(long quoteId)
    {
        var list = new List<(Material, double, double, double)>();
        foreach (var (materialId, required) in AggregateRequired(quoteId))
        {
            var mat = _inv.GetMaterial(materialId);
            if (mat is null) continue;
            var stock = _inv.CurrentStock(materialId);
            list.Add((mat, required, stock, Math.Max(0, required - stock)));
        }
        return list;
    }

    /// <summary>Thêm dòng BOM. Chỉ sửa được khi báo giá còn Nháp (như hạng mục báo giá).
    /// - wastePercent null → lấy mặc định theo nhóm vật tư (xem DefaultWastePercent);
    /// - unit null → lấy đơn vị của vật tư trong danh mục kho;
    /// - unitPrice null → lấy đơn giá phiếu nhập gần nhất của vật tư (0 nếu chưa từng nhập).</summary>
    public BomLine AddBomLine(long quoteId, long quoteItemId, long materialId, double netQty,
        double? wastePercent = null, string? unit = null, long? unitPrice = null)
    {
        RequireManager();
        var quote = GetQuote(quoteId);
        if (quote is null) throw new RuleException("Báo giá không tồn tại.");
        if (quote.Status != QuoteStatus.Nhap)
            throw new RuleException("Báo giá đã gửi thì khóa sửa định mức vật tư — thu hồi về nháp trước.");
        var mat = _inv.GetMaterial(materialId) ?? throw new RuleException("Vật tư không tồn tại trong kho.");
        if (netQty <= 0) throw new RuleException("Lượng tinh phải lớn hơn 0.");
        var wp = wastePercent ?? DefaultWastePercent(mat.Group);
        if (wp < 0 || wp > 100) throw new RuleException("% hao hụt phải từ 0 đến 100.");
        var price = unitPrice ?? _inv.LatestPurchasePrice(materialId);
        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = """
            INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice)
            VALUES ($q, $i, $m, $qty, $wp, $u, $p); SELECT last_insert_rowid();
            """;
        ins.Parameters.AddWithValue("$q", quoteId);
        ins.Parameters.AddWithValue("$i", quoteItemId);
        ins.Parameters.AddWithValue("$m", materialId);
        ins.Parameters.AddWithValue("$qty", netQty);
        ins.Parameters.AddWithValue("$wp", wp);
        ins.Parameters.AddWithValue("$u", (unit ?? mat.Unit).Trim());
        ins.Parameters.AddWithValue("$p", price);
        var id = (long)ins.ExecuteScalar()!;
        Audit(null, "thêm dòng BOM", $"{quote.Code} — {mat.Name} (lượng tinh {netQty}, hao hụt {wp}%)");
        return GetBomLine(id)!;
    }

    public void UpdateBomLine(long bomLineId, double netQty, double wastePercent, string unit, long unitPrice)
    {
        RequireManager();
        var line = GetBomLine(bomLineId) ?? throw new RuleException("Dòng BOM không tồn tại.");
        var quote = GetQuote(line.QuoteId);
        if (quote is null || quote.Status != QuoteStatus.Nhap)
            throw new RuleException("Báo giá đã gửi thì khóa sửa định mức vật tư — thu hồi về nháp trước.");
        if (netQty <= 0) throw new RuleException("Lượng tinh phải lớn hơn 0.");
        if (wastePercent < 0 || wastePercent > 100) throw new RuleException("% hao hụt phải từ 0 đến 100.");
        if (unitPrice < 0) throw new RuleException("Đơn giá không được âm.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE BomLines SET NetQty=$qty, WastePercent=$wp, Unit=$u, UnitPrice=$p WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$qty", netQty);
        cmd.Parameters.AddWithValue("$wp", wastePercent);
        cmd.Parameters.AddWithValue("$u", unit.Trim());
        cmd.Parameters.AddWithValue("$p", unitPrice);
        cmd.Parameters.AddWithValue("$id", bomLineId);
        cmd.ExecuteNonQuery();
    }

    public void DeleteBomLine(long bomLineId)
    {
        RequireManager();
        var line = GetBomLine(bomLineId) ?? throw new RuleException("Dòng BOM không tồn tại.");
        var quote = GetQuote(line.QuoteId);
        if (quote is null || quote.Status != QuoteStatus.Nhap)
            throw new RuleException("Báo giá đã gửi thì khóa sửa định mức vật tư — thu hồi về nháp trước.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "DELETE FROM BomLines WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", bomLineId);
        cmd.ExecuteNonQuery();
    }

    private Quote? GetQuote(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Code, DealId, CustomerName, CustomerPhone, CustomerAddress, ProjectName, QuoteDate, ValidDays, VatPercent, DepositPercent, DiscountPercent, DiscountAmount, TermsText, Exclusions, ExtraUnitPriceNote, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId FROM Quotes WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Quote
        {
            Id = r.GetInt64(0),
            Code = r.GetString(1),
            DealId = r.GetInt64(2),
            CustomerName = r.GetString(3),
            CustomerPhone = r.GetString(4),
            CustomerAddress = r.GetString(5),
            ProjectName = r.GetString(6),
            QuoteDate = DateOnly.Parse(r.GetString(7)),
            ValidDays = r.GetInt32(8),
            VatPercent = r.GetDouble(9),
            DepositPercent = r.GetDouble(10),
            DiscountPercent = r.IsDBNull(11) ? null : r.GetDouble(11),
            DiscountAmount = r.IsDBNull(12) ? null : r.GetInt64(12),
            TermsText = r.GetString(13),
            Exclusions = r.GetString(14),
            ExtraUnitPriceNote = r.GetString(15),
            Status = (QuoteStatus)r.GetInt32(16),
            CreatedById = r.GetInt64(17),
            CreatedAtUtc = DateTime.Parse(r.GetString(18)),
            UpdatedAtUtc = DateTime.Parse(r.GetString(19)),
            ProjectId = r.IsDBNull(20) ? null : r.GetInt64(20)
        };
    }
}
