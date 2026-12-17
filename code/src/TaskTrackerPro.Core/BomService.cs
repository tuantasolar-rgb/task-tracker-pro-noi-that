using System.Globalization;
using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

/// <summary>R12 — 1 dòng nhu cầu BOM đã gom theo mã vật tư: tổng định mức
/// (Σ NetQty × (1 + Waste%/100) — công thức V2.1 §C-S13, giống backfill R1).</summary>
public sealed record BomRequirement(long MaterialId, double RequiredQty);

/// <summary>R12 — 1 dòng bảng "Nhu cầu mua" S13: định mức + tồn cuối + tồn khả dụng
/// + số còn thiếu. Số còn thiếu = định mức − TỒN KHẢ DỤNG (không dùng tồn cuối — §C-S13).</summary>
public sealed record BomNeedRow(Material Material, double Required, double Stock, double Available, double Shortage);

/// <summary>
/// R12 — S13 Định mức vật tư (BOM), spec V2.1 §C-S13, kế hoạch §2.14.
/// Gom nhu cầu theo mã (<see cref="AggregateRequired"/>), nhu cầu mua dùng tồn khả dụng
/// (dùng lại <see cref="StockService.AvailableStock"/> của R10, không tính lại công thức),
/// trạng thái giữ chỗ + dòng tồn khả dụng trên thẻ S11.
/// BOM KHÔNG tự tạo phiếu nhập/PO — chỉ hiện nhu cầu + trạng thái giữ chỗ (§E/D17).
/// </summary>
public sealed class BomService
{
    private readonly AppDb _db;
    private readonly StockService _stock;

    public BomService(AppDb db)
    {
        _db = db;
        _stock = new StockService(db);
    }

    /// <summary>Ai được xem S13: key <c>bom.view</c> (Quản lý mặc định; Sale KHÔNG có — §B2).</summary>
    public bool CanView(User actor) =>
        Authorization.HasPermission(_db, actor, PermissionKeys.BomView);

    // ---------- Đọc BOM ----------

    public List<BomLine> ListLines(long quoteId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice
            FROM BomLines WHERE QuoteId = $q ORDER BY Id;
            """;
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        var list = new List<BomLine>();
        while (r.Read())
        {
            list.Add(new BomLine
            {
                Id = r.GetInt64(0),
                QuoteId = r.GetInt64(1),
                QuoteItemId = r.GetInt64(2),
                MaterialId = r.GetInt64(3),
                NetQty = r.GetDouble(4),
                WastePercent = r.GetDouble(5),
                Unit = r.GetString(6),
                UnitPrice = r.GetInt64(7),
            });
        }

        return list;
    }

    /// <summary>
    /// Gom nhu cầu BOM theo mã vật tư: Σ NetQty × (1 + Waste%/100) theo MaterialId
    /// từ BomLines của báo giá. Dùng cho giữ chỗ khi Duyệt (§D3.1) + bảng nhu cầu S13.
    /// </summary>
    public List<BomRequirement> AggregateRequired(long quoteId) => AggregateRequired(quoteId, null);

    /// <summary>
    /// Việc 129 — gom nhu cầu với % hao hụt đang dùng (khối "Tính nhanh" S13, port
    /// V2-15): <paramref name="commonWastePercent"/> có giá trị thì áp cho TẤT CẢ
    /// dòng, để trống thì dùng % đã lưu từng dòng (<see cref="BomLine.NormQty"/>).
    /// </summary>
    public List<BomRequirement> AggregateRequired(long quoteId, double? commonWastePercent)
    {
        if (commonWastePercent is not null && (commonWastePercent < 0 || commonWastePercent > 100))
            throw new RuleException("% hao hụt chung phải từ 0 đến 100.");
        var byMaterial = new Dictionary<long, double>();
        foreach (var line in ListLines(quoteId))
        {
            var norm = commonWastePercent.HasValue
                ? line.NetQty * (1 + commonWastePercent.Value / 100.0)
                : line.NormQty;
            byMaterial.TryGetValue(line.MaterialId, out var cur);
            byMaterial[line.MaterialId] = cur + norm;
        }

        return byMaterial.OrderBy(kv => kv.Key)
            .Select(kv => new BomRequirement(kv.Key, kv.Value)).ToList();
    }

    /// <summary>
    /// Bảng "Nhu cầu mua" S13: 1 dòng/mã vật tư — định mức gộp + tồn cuối + tồn khả dụng
    /// + số còn thiếu (định mức − tồn khả dụng; âm nghĩa là thừa, view hiện "Đủ").
    /// </summary>
    public List<BomNeedRow> NeedRows(long quoteId)
    {
        var rows = new List<BomNeedRow>();
        foreach (var req in AggregateRequired(quoteId))
        {
            var material = _stock.GetMaterial(req.MaterialId);
            if (material is null) continue;
            var stock = _stock.CurrentStock(material.Id);
            var available = _stock.AvailableStock(material.Id);
            rows.Add(new BomNeedRow(material, req.RequiredQty, stock, available, req.RequiredQty - available));
        }

        return rows;
    }

    // ---------- Tồn khả dụng trên thẻ S11 ----------

    /// <summary>
    /// Tóm tắt tồn khả dụng của báo giá (dùng cho dòng nhỏ trên thẻ S11):
    /// null khi báo giá chưa có BOM (view không hiện dòng — §C-S11).
    /// Item1 = số mã vật tư trong BOM; Item2 = số mã đang thiếu (khả dụng &lt; định mức).
    /// </summary>
    public (int MaterialCount, int ShortageCount)? AvailabilitySummary(long quoteId)
    {
        var rows = NeedRows(quoteId);
        if (rows.Count == 0) return null;
        return (rows.Count, rows.Count(r => r.Available < r.Required));
    }

    /// <summary>Dòng nhỏ trên thẻ S11: "Tồn khả dụng: đủ" / "Tồn khả dụng: thiếu {N} mã";
    /// null khi báo giá chưa có BOM.</summary>
    public string? AvailabilityLine(long quoteId)
    {
        var summary = AvailabilitySummary(quoteId);
        if (summary is null) return null;
        return summary.Value.ShortageCount == 0
            ? "Tồn khả dụng: đủ"
            : $"Tồn khả dụng: thiếu {summary.Value.ShortageCount} mã";
    }

    // ---------- Trạng thái giữ chỗ S13 ----------

    /// <summary>Dòng trạng thái giữ chỗ dưới bảng BOM (§C-S13):
    /// "Đã giữ chỗ cho báo giá {mã}: {N} mã, {X} đơn vị" hoặc "Chưa giữ chỗ cho báo giá {mã}."</summary>
    public string ReservationStatusText(long quoteId)
    {
        var code = new QuoteService(_db).GetQuote(quoteId)?.Code ?? $"#{quoteId}";
        var held = new ReservationService(_db).ListBySource(ReservationSource.BaoGia, quoteId);
        if (held.Count == 0) return $"Chưa giữ chỗ cho báo giá {code}.";
        var total = held.Sum(r => r.Qty);
        var qtyText = total == Math.Truncate(total)
            ? ((long)total).ToString(CultureInfo.InvariantCulture)
            : total.ToString("0.##", CultureInfo.InvariantCulture);
        return $"Đã giữ chỗ cho báo giá {code}: {held.Count} mã, {qtyText} đơn vị.";
    }

    // ---------- Tạo dòng BOM ----------

    /// <summary>
    /// Thêm 1 dòng BOM. Không truyền <paramref name="wastePercent"/> → lấy mặc định
    /// theo nhóm vật tư (<see cref="BomWasteDefaults"/> — Q5); truyền rồi thì giữ số đó.
    /// </summary>
    public BomLine AddLine(User actor, long quoteId, long quoteItemId, long materialId,
        double netQty, string unit, long unitPrice, double? wastePercent = null)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.QuoteCreate);
        // STD-N5 (việc 128): báo giá đã Duyet/đã có HĐ thì không thêm dòng BOM —
        // dòng thêm sau duyệt không sinh giữ chỗ, làm lệch giữ chỗ + tổng HĐ.
        // (RequireEditable cũng ném "Báo giá không tồn tại." khi không thấy báo giá.)
        new QuoteService(_db).RequireEditable(quoteId);
        var material = _stock.GetMaterial(materialId) ?? throw new RuleException("Vật tư không tồn tại.");
        if (netQty <= 0) throw new RuleException("Lượng tinh phải lớn hơn 0.");
        if (unitPrice < 0) throw new RuleException("Đơn giá không được âm.");
        var waste = wastePercent ?? BomWasteDefaults.DefaultFor(material.Group);
        if (waste is < 0 or > 100) throw new RuleException("% hao hụt phải từ 0 đến 100.");
        using (var check = _db.Conn.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(*) FROM QuoteItems WHERE Id = $i AND QuoteId = $q;";
            check.Parameters.AddWithValue("$i", quoteItemId);
            check.Parameters.AddWithValue("$q", quoteId);
            if ((long)check.ExecuteScalar()! == 0) throw new RuleException("Hạng mục báo giá không tồn tại.");
        }

        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = """
            INSERT INTO BomLines (QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice)
            VALUES ($q, $i, $m, $n, $w, $u, $p); SELECT last_insert_rowid();
            """;
        ins.Parameters.AddWithValue("$q", quoteId);
        ins.Parameters.AddWithValue("$i", quoteItemId);
        ins.Parameters.AddWithValue("$m", materialId);
        ins.Parameters.AddWithValue("$n", netQty);
        ins.Parameters.AddWithValue("$w", waste);
        ins.Parameters.AddWithValue("$u", unit);
        ins.Parameters.AddWithValue("$p", unitPrice);
        var id = (long)ins.ExecuteScalar()!;
        return new BomLine
        {
            Id = id,
            QuoteId = quoteId,
            QuoteItemId = quoteItemId,
            MaterialId = materialId,
            NetQty = netQty,
            WastePercent = waste,
            Unit = unit,
            UnitPrice = unitPrice,
        };
    }

    // ---------- Việc 129 (S13 — vòng D): SPEC-N6 + L-05/SPEC-N8 ----------

    /// <summary>
    /// Việc 129 — S13 sửa % hao hụt từng dòng (SPEC-N6): đổi % của 1 dòng BOM,
    /// NormQty tính lại theo công thức (NetQty × (1 + %/100)) + ghi DB.
    /// Chặn sau duyệt qua <see cref="QuoteService.RequireEditable"/> (STD-N5):
    /// báo giá đã Duyet/đã có HĐ thì không sửa — giữ chỗ đã tạo lúc duyệt + tổng
    /// HĐ đã chốt sẽ lệch nếu sửa thêm.
    /// </summary>
    public BomLine UpdateWaste(User actor, long lineId, double wastePercent)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.QuoteCreate);
        BomLine line;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT Id, QuoteId, QuoteItemId, MaterialId, NetQty, WastePercent, Unit, UnitPrice
                FROM BomLines WHERE Id = $id;
                """;
            cmd.Parameters.AddWithValue("$id", lineId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) throw new RuleException("Dòng BOM không tồn tại.");
            line = new BomLine
            {
                Id = r.GetInt64(0),
                QuoteId = r.GetInt64(1),
                QuoteItemId = r.GetInt64(2),
                MaterialId = r.GetInt64(3),
                NetQty = r.GetDouble(4),
                WastePercent = r.GetDouble(5),
                Unit = r.GetString(6),
                UnitPrice = r.GetInt64(7),
            };
        }

        if (wastePercent is < 0 or > 100) throw new RuleException("% hao hụt phải từ 0 đến 100.");
        new QuoteService(_db).RequireEditable(line.QuoteId);
        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE BomLines SET WastePercent = $w WHERE Id = $id;";
        upd.Parameters.AddWithValue("$w", wastePercent);
        upd.Parameters.AddWithValue("$id", lineId);
        upd.ExecuteNonQuery();
        line.WastePercent = wastePercent;
        return line;
    }

    /// <summary>Việc 129 — 1 dòng bảng xem trước của khối "Tính nhanh" S13:
    /// định mức ước tính theo % hao hụt đang dùng + tồn cuối + số còn thiếu
    /// (max(0, ước tính − tồn)).</summary>
    public sealed record BomEstimateRow(Material Material, double Estimated, double Stock, double Shortfall);

    /// <summary>
    /// Việc 129 — bảng xem trước ước tính theo % hao hụt chung (port V2-15):
    /// % chung áp cho tất cả dòng, để trống thì dùng % đã lưu từng dòng.
    /// CHỈ tính nháp — không ghi DB, không giữ chỗ (đúng chữ spec V2.1 §C-S13).
    /// </summary>
    public List<BomEstimateRow> PreviewEstimate(long quoteId, double? commonWastePercent)
    {
        var list = new List<BomEstimateRow>();
        foreach (var (materialId, required) in AggregateRequired(quoteId, commonWastePercent))
        {
            var material = _stock.GetMaterial(materialId);
            if (material is null) continue;
            var stock = _stock.CurrentStock(materialId);
            list.Add(new BomEstimateRow(material, required, stock, Math.Max(0, required - stock)));
        }

        return list;
    }
}
