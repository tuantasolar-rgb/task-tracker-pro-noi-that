// V1.3 — Kho pha 1: danh mục vật tư + phiếu nhập/xuất + tồn tự động.
// 1 kho xưởng duy nhất, 1 phiếu = 1 vật tư, phiếu đã lưu không sửa/xóa.
// Tồn hiện tại KHÔNG lưu — tính từ Tồn đầu + phiếu nhập − phiếu xuất.
// Chỉ Quản lý (Role.QuanLy) được nhập/xuất, sửa danh mục, import Excel (V1.3-11 điểm 3);
// thợ chỉ xem tồn + báo thiếu (quyền tối thiểu V1 giữ nguyên).

using System.Globalization;
using ClosedXML.Excel;
using Microsoft.Data.Sqlite;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Core;

public sealed class MaterialFilter
{
    public string? Search { get; set; }        // tìm theo mã/tên
    public MaterialGroup? Group { get; set; }
    public StockStatus? Status { get; set; }    // null = tất cả (kể cả đủ, không chip)
    public static MaterialFilter Default => new();
}

public sealed class SlipFilter
{
    public SlipType? Type { get; set; }
    public long? MaterialId { get; set; }
    public long? TaskId { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? Search { get; set; }         // tìm theo mã phiếu
    public static SlipFilter Default => new();
}

/// <summary>V1.3: 1 dòng Excel import hợp lệ / lỗi — xem trước trước khi nhập.</summary>
public sealed record ImportRow(int RowNumber, string Code, string Name, string Unit,
    MaterialGroup Group, double OpeningStock, double WarnLevel, double CriticalLevel);
public sealed record ImportError(int RowNumber, string Code, string Reason);
public sealed record ImportPreview(List<ImportRow> ValidRows, List<ImportError> Errors);

/// <summary>V1.3-6: 1 dòng trong danh sách Cần mua — vật tư có đề xuất Thiếu mà tổng cần > tồn.
/// TotalQuantity = số còn thiếu (tổng cần − tồn), không phải tổng cần.</summary>
public sealed record NeedToBuy(string Name, string Unit, double TotalQuantity,
    List<(long TaskId, string Title)> Tasks, int MoreTaskCount, long? MaterialId);

public sealed class InventoryService
{
    /// <summary>V1.3-7 (đã duyệt): import tối đa 2.000 dòng/lần.</summary>
    public const int MaxImportRows = 2000;

    private readonly AppDb _db;
    private readonly TaskService _svc;

    public InventoryService(AppDb db, TaskService svc)
    {
        _db = db;
        _svc = svc;
    }

    /// <summary>P-6 (V1.2): số lượng tối đa 2 thập phân, bỏ số 0 thừa — 2 → "2", 20,5 → "20,5".</summary>
    public static string FormatQty(double q) =>
        q == Math.Truncate(q) ? ((long)q).ToString() : q.ToString("0.##");

    private void RequireManager()
    {
        if (_svc.CurrentUser.Role != Role.QuanLy)
            throw new RuleException("Chỉ Quản lý mới nhập/xuất kho, sửa danh mục và import Excel.");
    }

    // ---------- Mã phiếu (theo mẫu NextTaskCode: TT-000001) ----------

    public string NextSlipCode(SlipType type)
    {
        var prefix = type == SlipType.Nhap ? "NK-" : "XK-";
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Code FROM StockSlips WHERE Code LIKE $p ORDER BY Id DESC LIMIT 1;";
        cmd.Parameters.AddWithValue("$p", prefix + "%");
        var last = cmd.ExecuteScalar() as string;
        var n = 0;
        if (last != null && last.Length > 3 && int.TryParse(last[3..], out var v)) n = v;
        return $"{prefix}{(n + 1):D6}";
    }

    // ---------- Danh mục vật tư ----------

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
        CreatedAtUtc = DateTime.Parse(r.GetString(8))
    };

    private const string MaterialCols =
        "Id, Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc";

    public Material? GetMaterial(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {MaterialCols} FROM Materials WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadMaterial(r) : null;
    }

    /// <summary>V1.3-6: tìm vật tư theo tên (cho luồng S3 → S8) — so tên đã trim,
    /// không phân biệt hoa thường (đề xuất/báo thiếu chỉ gắn theo tên).</summary>
    public Material? FindMaterialByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {MaterialCols} FROM Materials WHERE TRIM(LOWER(Name)) = TRIM(LOWER($n)) ORDER BY Id LIMIT 1;";
        cmd.Parameters.AddWithValue("$n", name.Trim());
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadMaterial(r) : null;
    }

    public List<string> ListMaterialCodes()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Code FROM Materials;";
        using var r = cmd.ExecuteReader();
        var list = new List<string>();
        while (r.Read()) list.Add(r.GetString(0));
        return list;
    }

    /// <summary>Tồn hiện tại = Tồn đầu + SUM(Nhập) − SUM(Xuất). Không lưu, tính tại chỗ.</summary>
    public double CurrentStock(long materialId)
    {
        var m = GetMaterial(materialId) ?? throw new RuleException("Vật tư không tồn tại.");
        return m.OpeningStock + SlipSum(materialId);
    }

    private double SlipSum(long materialId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(SUM(CASE WHEN Type=0 THEN Quantity ELSE -Quantity END),0) FROM StockSlips WHERE MaterialId=$m;";
        cmd.Parameters.AddWithValue("$m", materialId);
        return Convert.ToDouble(cmd.ExecuteScalar());
    }

    /// <summary>V2-3: đơn giá phiếu nhập gần nhất của 1 vật tư (đơn giá mặc định khi thêm dòng BOM).
    /// Trả về VNĐ nguyên (làm tròn); 0 khi chưa từng nhập hoặc phiếu nhập không ghi đơn giá.</summary>
    public long LatestPurchasePrice(long materialId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT UnitPrice FROM StockSlips WHERE MaterialId=$m AND Type=0 AND UnitPrice IS NOT NULL ORDER BY Id DESC LIMIT 1;";
        cmd.Parameters.AddWithValue("$m", materialId);
        var v = cmd.ExecuteScalar();
        return v is null ? 0 : (long)Math.Round(Convert.ToDouble(v));
    }

    /// <summary>Tổng đã nhập / đã xuất của 1 vật tư (để hộp chi tiết hiện đủ 3 số).</summary>
    public (double TotalIn, double TotalOut) SlipTotals(long materialId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(SUM(CASE WHEN Type=0 THEN Quantity ELSE 0 END),0), COALESCE(SUM(CASE WHEN Type=1 THEN Quantity ELSE 0 END),0) FROM StockSlips WHERE MaterialId=$m;";
        cmd.Parameters.AddWithValue("$m", materialId);
        using var r = cmd.ExecuteReader();
        r.Read();
        return (r.GetDouble(0), r.GetDouble(1));
    }

    /// <summary>V1.3-5: trạng thái tồn theo 2 mức (chỉ mức > 0 mới tính).
    /// Tồn = 0 → Hết hàng; 0 &lt; tồn ≤ mức nguy cấp → Nguy cấp;
    /// mức nguy cấp &lt; tồn ≤ mức cảnh báo → Tồn thấp; còn lại → Đủ.</summary>
    public static StockStatus StatusOf(double stock, double warnLevel, double criticalLevel)
    {
        if (stock <= 0) return StockStatus.HetHang;
        if (criticalLevel > 0 && stock <= criticalLevel) return StockStatus.NguyCap;
        if (warnLevel > 0 && stock <= warnLevel) return StockStatus.TonThap;
        return StockStatus.Du;
    }

    public StockStatus StockStatusOf(Material m) => StatusOf(CurrentStock(m.Id), m.WarnLevel, m.CriticalLevel);

    /// <summary>V1.3-2: lọc mã/tên + nhóm + trạng thái; xếp Nguy cấp/Hết hàng trước,
    /// rồi Tồn thấp, rồi đủ; trong cùng 1 nhóm xếp tên A–Z.</summary>
    public List<(Material Material, double Stock, StockStatus Status)> ListMaterials(MaterialFilter f)
    {
        using var cmd = _db.Conn.CreateCommand();
        var where = new List<string>();
        // O-3 (V2-13): KHÔNG lọc từ tìm bằng LIKE ... COLLATE NOCASE trong SQL nữa
        // (NOCASE chỉ gấp chữ hoa ASCII — gõ "GIẢM" không khớp "giảm", "ONG" không
        // khớp "Ống"). Lọc trong bộ nhớ sau khi đọc, chuẩn hóa cả 2 phía.
        if (f.Group is not null)
        {
            where.Add("[Group] = $g");
            cmd.Parameters.AddWithValue("$g", (int)f.Group.Value);
        }
        cmd.CommandText = $"SELECT {MaterialCols} FROM Materials" +
            (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "") + " ORDER BY Name COLLATE NOCASE;";
        var rows = new List<(Material, double, StockStatus)>();
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                var m = ReadMaterial(r);
                var stock = m.OpeningStock + SlipSum(m.Id);
                rows.Add((m, stock, StatusOf(stock, m.WarnLevel, m.CriticalLevel)));
            }
        }
        // O-3 (V2-13): lọc từ tìm trong bộ nhớ sau khi chuẩn hóa cả 2 phía
        // (mã + tên) — giữ tìm từng phần (Contains) như LIKE %...% trước đây.
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var q = TextNormalize.Normalize(f.Search.Trim());
            rows = rows.Where(x => TextNormalize.Normalize(x.Item1.Code).Contains(q, StringComparison.Ordinal)
                || TextNormalize.Normalize(x.Item1.Name).Contains(q, StringComparison.Ordinal)).ToList();
        }
        if (f.Status is not null) rows = rows.Where(x => x.Item3 == f.Status.Value).ToList();
        // Mức nghiêm trọng: Hết hàng 0 · Nguy cấp 1 · Tồn thấp 2 · Đủ 3 — rồi tên A–Z.
        static int Severity(StockStatus s) => s switch
        {
            StockStatus.HetHang => 0,
            StockStatus.NguyCap => 1,
            StockStatus.TonThap => 2,
            _ => 3
        };
        return rows.OrderBy(x => Severity(x.Item3))
            .ThenBy(x => x.Item1.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>V1.3-2: dòng tóm tắt S8 — "N vật tư · M tồn thấp · K nguy cấp/hết hàng".</summary>
    public (int Total, int Low, int CriticalOrOut) Summary()
    {
        var all = ListMaterials(MaterialFilter.Default);
        return (all.Count,
            all.Count(x => x.Status == StockStatus.TonThap),
            all.Count(x => x.Status is StockStatus.NguyCap or StockStatus.HetHang));
    }

    private static void ValidateLevels(double warn, double critical)
    {
        if (warn < 0 || critical < 0) throw new RuleException("Mức cảnh báo / mức nguy cấp không được âm.");
        if (warn > 0 && critical > 0 && warn <= critical)
            throw new RuleException("Mức cảnh báo phải lớn hơn mức nguy cấp.");
    }

    public Material AddMaterial(string code, string name, string unit, MaterialGroup group,
        double openingStock, double warnLevel, double criticalLevel)
    {
        RequireManager();
        code = code.Trim();
        name = name.Trim();
        unit = unit.Trim();
        if (string.IsNullOrWhiteSpace(code)) throw new RuleException("Mã vật tư không được để trống.");
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên vật tư không được để trống.");
        if (string.IsNullOrWhiteSpace(unit)) throw new RuleException("Đơn vị không được để trống.");
        if (openingStock < 0) throw new RuleException("Tồn đầu không được âm.");
        ValidateLevels(warnLevel, criticalLevel);
        using (var chk = _db.Conn.CreateCommand())
        {
            chk.CommandText = "SELECT Name FROM Materials WHERE Code = $c COLLATE NOCASE;";
            chk.Parameters.AddWithValue("$c", code);
            if (chk.ExecuteScalar() is string existing)
                throw new RuleException($"Mã này đã có ({existing}).");
        }
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc)
            VALUES ($c, $n, $u, $g, $o, $w, $cr, $at); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$u", unit);
        cmd.Parameters.AddWithValue("$g", (int)group);
        cmd.Parameters.AddWithValue("$o", openingStock);
        cmd.Parameters.AddWithValue("$w", warnLevel);
        cmd.Parameters.AddWithValue("$cr", criticalLevel);
        cmd.Parameters.AddWithValue("$at", DateTime.UtcNow.ToString("o"));
        var id = (long)cmd.ExecuteScalar()!;
        Audit(null, "thêm vật tư", $"{code} — {name}");
        return GetMaterial(id)!;
    }

    /// <summary>V1.3-5: sửa được tên/nhóm/đơn vị/2 mức. Mã và tồn đầu KHÔNG sửa được
    /// (mã là khóa liên kết, tồn đầu đã chốt lúc tạo).</summary>
    public Material UpdateMaterial(long id, string name, string unit, MaterialGroup group,
        double warnLevel, double criticalLevel)
    {
        RequireManager();
        var m = GetMaterial(id) ?? throw new RuleException("Vật tư không tồn tại.");
        name = name.Trim();
        unit = unit.Trim();
        if (string.IsNullOrWhiteSpace(name)) throw new RuleException("Tên vật tư không được để trống.");
        if (string.IsNullOrWhiteSpace(unit)) throw new RuleException("Đơn vị không được để trống.");
        ValidateLevels(warnLevel, criticalLevel);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Materials SET Name=$n, Unit=$u, [Group]=$g, WarnLevel=$w, CriticalLevel=$cr WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$u", unit);
        cmd.Parameters.AddWithValue("$g", (int)group);
        cmd.Parameters.AddWithValue("$w", warnLevel);
        cmd.Parameters.AddWithValue("$cr", criticalLevel);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
        Audit(null, "sửa vật tư", $"{m.Code} — {name}");
        return GetMaterial(id)!;
    }

    /// <summary>V1.3-5 (F2) + V2: vật tư đã dùng chưa — 3 kiểm tra (có phiếu kho / có đề xuất-báo
    /// thiếu gắn theo tên / có dòng BOM gắn vào). Chỉ đọc, không đổi logic xóa;
    /// giao diện dùng để ẨN nút "Xóa" thay vì hiện rồi mới chặn.</summary>
    public bool IsMaterialInUse(long id)
    {
        var m = GetMaterial(id) ?? throw new RuleException("Vật tư không tồn tại.");
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM StockSlips WHERE MaterialId=$m;";
            cmd.Parameters.AddWithValue("$m", id);
            if ((long)cmd.ExecuteScalar()! > 0) return true;
        }
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM MaterialRequests WHERE TRIM(LOWER(Name)) = TRIM(LOWER($n));";
            cmd.Parameters.AddWithValue("$n", m.Name);
            if ((long)cmd.ExecuteScalar()! > 0) return true;
        }
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM BomLines WHERE MaterialId=$m;";
            cmd.Parameters.AddWithValue("$m", id);
            if ((long)cmd.ExecuteScalar()! > 0) return true;
        }
        return false;
    }

    /// <summary>V1.3-5: chỉ xóa khi chưa có phiếu nào VÀ chưa có đề xuất/báo thiếu nào gắn vào
    /// (đề xuất gắn theo TÊN — MaterialRequests chỉ có Name — so tên đã trim, không phân biệt
    /// hoa thường). Đã dùng thì báo rõ, không xóa.</summary>
    public void DeleteMaterial(long id)
    {
        RequireManager();
        var m = GetMaterial(id) ?? throw new RuleException("Vật tư không tồn tại.");
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM StockSlips WHERE MaterialId=$m;";
            cmd.Parameters.AddWithValue("$m", id);
            if ((long)cmd.ExecuteScalar()! > 0)
                throw new RuleException("Đã có phiếu kho gắn vào vật tư này — không xóa được.");
        }
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM MaterialRequests WHERE TRIM(LOWER(Name)) = TRIM(LOWER($n));";
            cmd.Parameters.AddWithValue("$n", m.Name);
            if ((long)cmd.ExecuteScalar()! > 0)
                throw new RuleException("Đã có đề xuất/báo thiếu gắn vào vật tư này — không xóa được.");
        }
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM BomLines WHERE MaterialId=$m;";
            cmd.Parameters.AddWithValue("$m", id);
            if ((long)cmd.ExecuteScalar()! > 0)
                throw new RuleException("Đã có định mức vật tư (BOM) gắn vào vật tư này — không xóa được.");
        }
        using var del = _db.Conn.CreateCommand();
        del.CommandText = "DELETE FROM Materials WHERE Id=$id;";
        del.Parameters.AddWithValue("$id", id);
        del.ExecuteNonQuery();
        Audit(null, "xóa vật tư", $"{m.Code} — {m.Name}");
    }

    // ---------- Phiếu nhập/xuất ----------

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
        Note = r.GetString(10),
        CreatedById = r.GetInt64(11),
        CreatedAtUtc = DateTime.Parse(r.GetString(12)),
        PoCode = r.IsDBNull(13) ? null : r.GetString(13),
        QuoteCode = r.IsDBNull(14) ? null : r.GetString(14)
    };

    private const string SlipCols =
        "Id, Code, Type, MaterialId, Quantity, SlipDate, TaskId, ReceiverId, Supplier, UnitPrice, Note, CreatedById, CreatedAtUtc, PoCode, QuoteCode";

    public StockSlip? GetSlip(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT {SlipCols} FROM StockSlips WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadSlip(r) : null;
    }

    /// <summary>V1.3-3: tồn của vật tư ngay sau khi phiếu này được lưu (để đối chiếu trong
    /// hộp chi tiết phiếu). Phiếu chỉ thêm mới (không sửa/xóa) nên "ngay sau khi lưu" =
    /// tồn tính tới phiếu này theo thứ tự tạo (Id).</summary>
    public double StockAfterSlip(StockSlip slip)
    {
        var m = GetMaterial(slip.MaterialId) ?? throw new RuleException("Vật tư không tồn tại.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(SUM(CASE WHEN Type=0 THEN Quantity ELSE -Quantity END),0) FROM StockSlips WHERE MaterialId=$m AND Id<=$id;";
        cmd.Parameters.AddWithValue("$m", slip.MaterialId);
        cmd.Parameters.AddWithValue("$id", slip.Id);
        return m.OpeningStock + Convert.ToDouble(cmd.ExecuteScalar());
    }

    /// <summary>V1.3-4: tạo 1 phiếu trong transaction. Chặn cứng xuất quá tồn (quy tắc cứng,
    /// V1.3-11 điểm 2): số lượng xuất &gt; tồn hiện tại → RuleException đúng câu chữ thiết kế.
    /// Mã tự sinh, không cho sửa. Ghi AuditLog.</summary>
    public StockSlip CreateSlip(SlipType type, long materialId, double quantity, DateOnly slipDate,
        long? taskId = null, long? receiverId = null, string supplier = "", double? unitPrice = null, string note = "")
    {
        RequireManager();
        var m = GetMaterial(materialId) ?? throw new RuleException("Vật tư không tồn tại.");
        if (quantity <= 0) throw new RuleException("Số lượng phiếu phải lớn hơn 0.");
        WorkTask? task = null;
        if (type == SlipType.Xuat)
        {
            if (taskId is null) throw new RuleException("Phiếu xuất phải chọn việc thi công.");
            task = _svc.GetTask(taskId.Value) ?? throw new RuleException("Việc không tồn tại.");
            if (task.Status is WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)
                throw new RuleException("Chỉ xuất kho cho việc chưa hoàn thành, chưa hủy.");
            if (receiverId is null) throw new RuleException("Phiếu xuất phải chọn người nhận.");
            if (!_svc.ListUsers().Any(u => u.Id == receiverId.Value))
                throw new RuleException("Người nhận không tồn tại.");
        }
        if (unitPrice is not null && unitPrice < 0) throw new RuleException("Đơn giá nhập không được âm.");

        using var tx = _db.Conn.BeginTransaction();
        try
        {
            var id = CreateSlipTx(type, materialId, quantity, slipDate, taskId, receiverId, supplier, unitPrice, note, task, tx);
            tx.Commit();
            return GetSlip(id)!;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>Tạo 1 phiếu trong 1 transaction có sẵn (dùng khi tạo dự án từ báo giá V2:
    /// phiếu xuất tự sinh phải commit hoặc rollback cùng dự án + việc).
    /// Kiểm tra tồn TRONG transaction (cùng kết nối) rồi mới ghi — không cho lưu phiếu âm tồn.
    /// Ghi AuditLog trong cùng transaction. Không commit — caller commit. Trả về Id phiếu.
    /// V2-14-1: quoteId = báo giá sinh ra phiếu (phiếu XK tự sinh từ V2-4 / máy tính BOM);
    /// phiếu nhập tay / xuất tay để null.</summary>
    internal long CreateSlipTx(SlipType type, long materialId, double quantity, DateOnly slipDate,
        long? taskId, long? receiverId, string supplier, double? unitPrice, string note,
        WorkTask? task, SqliteTransaction tx, long? quoteId = null)
    {
        var m = GetMaterial(materialId) ?? throw new RuleException("Vật tư không tồn tại.");
        double stock;
        using (var sc = _db.Conn.CreateCommand())
        {
            sc.Transaction = tx;
            sc.CommandText = "SELECT COALESCE(SUM(CASE WHEN Type=0 THEN Quantity ELSE -Quantity END),0) FROM StockSlips WHERE MaterialId=$m;";
            sc.Parameters.AddWithValue("$m", materialId);
            stock = m.OpeningStock + Convert.ToDouble(sc.ExecuteScalar());
        }
        if (type == SlipType.Xuat && quantity > stock)
            throw new RuleException($"Tồn chỉ còn {FormatQty(stock)} {m.Unit}, không xuất được {FormatQty(quantity)}.");

        var code = NextSlipCode(type);
        long id;
        using (var ins = _db.Conn.CreateCommand())
        {
            ins.Transaction = tx;
            ins.CommandText = """
                INSERT INTO StockSlips (Code, Type, MaterialId, Quantity, SlipDate, TaskId, ReceiverId,
                    Supplier, UnitPrice, Note, CreatedById, CreatedAtUtc, QuoteId)
                VALUES ($c, $t, $m, $q, $d, $task, $recv, $sup, $price, $n, $by, $at, $qid);
                SELECT last_insert_rowid();
                """;
            ins.Parameters.AddWithValue("$c", code);
            ins.Parameters.AddWithValue("$t", (int)type);
            ins.Parameters.AddWithValue("$m", materialId);
            ins.Parameters.AddWithValue("$q", quantity);
            ins.Parameters.AddWithValue("$d", slipDate.ToString("yyyy-MM-dd"));
            ins.Parameters.AddWithValue("$task", (object?)taskId ?? DBNull.Value);
            ins.Parameters.AddWithValue("$recv", (object?)receiverId ?? DBNull.Value);
            ins.Parameters.AddWithValue("$sup", supplier.Trim());
            ins.Parameters.AddWithValue("$price", (object?)unitPrice ?? DBNull.Value);
            ins.Parameters.AddWithValue("$n", note.Trim());
            ins.Parameters.AddWithValue("$by", _svc.CurrentUser.Id);
            ins.Parameters.AddWithValue("$at", DateTime.UtcNow.ToString("o"));
            ins.Parameters.AddWithValue("$qid", (object?)quoteId ?? DBNull.Value);
            id = (long)ins.ExecuteScalar()!;
        }
        var detail = $"{code}: {FormatQty(quantity)} {m.Unit} {m.Name}" +
            (type == SlipType.Xuat && task is not null ? $" — việc {task.Code}" : "");
        using (var au = _db.Conn.CreateCommand())
        {
            au.Transaction = tx;
            au.CommandText = "INSERT INTO AuditLog (TaskId, UserId, Action, Detail, AtUtc) VALUES ($t, $u, $a, $d, $now);";
            au.Parameters.AddWithValue("$t", (object?)taskId ?? DBNull.Value);
            au.Parameters.AddWithValue("$u", _svc.CurrentUser.Id);
            au.Parameters.AddWithValue("$a", type == SlipType.Nhap ? "nhập kho" : "xuất kho");
            au.Parameters.AddWithValue("$d", detail);
            au.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
            au.ExecuteNonQuery();
        }
        return id;
    }

    /// <summary>V1.3-3: lọc loại/vật tư/việc/khoảng ngày/tìm theo mã; mới nhất trước.</summary>
    public List<(StockSlip Slip, string MaterialName, string MaterialUnit, string? TaskTitle, string CreatedByName, double StockAfter)> ListSlips(SlipFilter f)
    {
        using var cmd = _db.Conn.CreateCommand();
        var where = new List<string>();
        if (f.Type is not null) { where.Add("s.Type = $t"); cmd.Parameters.AddWithValue("$t", (int)f.Type.Value); }
        if (f.MaterialId is not null) { where.Add("s.MaterialId = $m"); cmd.Parameters.AddWithValue("$m", f.MaterialId.Value); }
        if (f.TaskId is not null) { where.Add("s.TaskId = $task"); cmd.Parameters.AddWithValue("$task", f.TaskId.Value); }
        if (f.From is not null) { where.Add("s.SlipDate >= $from"); cmd.Parameters.AddWithValue("$from", f.From.Value.ToString("yyyy-MM-dd")); }
        if (f.To is not null) { where.Add("s.SlipDate <= $to"); cmd.Parameters.AddWithValue("$to", f.To.Value.ToString("yyyy-MM-dd")); }
        if (!string.IsNullOrWhiteSpace(f.Search)) { where.Add("s.Code LIKE $q COLLATE NOCASE"); cmd.Parameters.AddWithValue("$q", "%" + f.Search.Trim() + "%"); }
        cmd.CommandText = "SELECT s.Id, s.Code, s.Type, s.MaterialId, s.Quantity, s.SlipDate, s.TaskId, " +
            "s.ReceiverId, s.Supplier, s.UnitPrice, s.Note, s.CreatedById, s.CreatedAtUtc, s.PoCode, s.QuoteCode " +
            "FROM StockSlips s" +
            (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "") +
            " ORDER BY s.SlipDate DESC, s.Id DESC;";
        var slips = new List<StockSlip>();
        using (var r = cmd.ExecuteReader())
            while (r.Read()) slips.Add(ReadSlip(r));
        var result = new List<(StockSlip, string, string, string?, string, double)>();
        foreach (var s in slips)
        {
            var mat = GetMaterial(s.MaterialId);
            var taskTitle = s.TaskId is null ? null : _svc.GetTask(s.TaskId.Value)?.Title;
            result.Add((s, mat?.Name ?? "?", mat?.Unit ?? "", taskTitle,
                _svc.UserName(s.CreatedById), StockAfterSlip(s)));
        }
        return result;
    }

    /// <summary>V1.3-2: 5 phiếu gần nhất của 1 vật tư (hộp chi tiết vật tư).</summary>
    public List<StockSlip> RecentSlips(long materialId, int limit = 5) =>
        ListSlips(new SlipFilter { MaterialId = materialId }).Take(limit).Select(x => x.Slip).ToList();

    // ---------- Cần mua (V1.3-6) ----------

    /// <summary>Vật tư đang có đề xuất Thiếu mà tổng cần > tồn (kể cả tên chưa có trong danh mục —
    /// tồn coi như 0): tên + số còn thiếu (tổng cần − tồn) + tối đa 3 việc đang chờ.
    /// Đổi ở V2 (quyết Giám đốc 08/12, theo V2-4): trước đây chỉ hiện khi tồn = 0; nay hiện cả
    /// thiếu một phần, chỉ loại khi tồn ≥ tổng cần.</summary>
    public List<NeedToBuy> GetNeedsToBuy()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT TaskId, Name, Quantity, Unit FROM MaterialRequests WHERE Status=3 ORDER BY RequestedAtUtc;";
        var groups = new Dictionary<string, (string DisplayName, string Unit, double Total, List<long> TaskIds)>(StringComparer.OrdinalIgnoreCase);
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                var taskId = r.GetInt64(0);
                var name = r.GetString(1).Trim();
                var qty = r.GetDouble(2);
                var unit = r.GetString(3);
                var key = name.ToLowerInvariant();
                if (!groups.TryGetValue(key, out var g))
                    g = (name, unit, 0, new List<long>());
                g.Total += qty;
                if (!g.TaskIds.Contains(taskId)) g.TaskIds.Add(taskId);
                if (string.IsNullOrWhiteSpace(g.Unit) && !string.IsNullOrWhiteSpace(unit)) g.Unit = unit;
                groups[key] = g;
            }
        }
        var result = new List<NeedToBuy>();
        foreach (var g in groups.Values)
        {
            var mat = FindMaterialByName(g.DisplayName);
            var stock = mat is null ? 0 : mat.OpeningStock + SlipSum(mat.Id);
            var shortfall = g.Total - stock;
            if (shortfall <= 1e-9) continue; // Tồn đủ tổng cần (chênh < 1e-9 chỉ là sai số double) → không cần mua.
            var tasks = g.TaskIds.Take(3)
                .Select(id => (id, _svc.GetTask(id)?.Title ?? $"Việc #{id}")).ToList();
            result.Add(new NeedToBuy(g.DisplayName, g.Unit, shortfall, tasks,
                Math.Max(0, g.TaskIds.Count - 3), mat?.Id));
        }
        return result.OrderBy(n => n.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>V1.3-6/V1.3-8: kết quả kiểm tra tồn khi thợ báo thiếu 1 vật tư.
    /// (Found, Stock, Unit) — Found=false nghĩa là tên chưa có trong danh mục (tồn = 0).</summary>
    public (bool Found, double Stock, string Unit) CheckStockByName(string name)
    {
        var mat = FindMaterialByName(name);
        if (mat is null) return (false, 0, "");
        return (true, mat.OpeningStock + SlipSum(mat.Id), mat.Unit);
    }

    // ---------- Import Excel (V1.3-7) ----------

    /// <summary>Đọc file .xlsx, trả xem trước: dòng hợp lệ + toàn bộ dòng lỗi kèm lý do.
    /// Quá 2.000 dòng dữ liệu thì dừng + báo chia nhỏ (V1.3-7, đã duyệt).</summary>
    public ImportPreview PreviewImport(Stream xlsx)
    {
        XLWorkbook wb;
        try { wb = new XLWorkbook(xlsx); }
        catch (Exception ex) { throw new RuleException("Không đọc được file Excel — chọn file .xlsx đúng định dạng. (" + ex.Message + ")"); }
        using (wb)
        {
            IXLWorksheet ws;
            try { ws = wb.Worksheet(1); }
            catch { throw new RuleException("File Excel không có trang tính nào."); }
            var header = ws.Row(1).Cell(1).GetValue<string>().Trim();
            if (!string.Equals(header, "Mã", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(header, "Ma", StringComparison.OrdinalIgnoreCase))
                throw new RuleException("File không đúng mẫu — bấm “Tải file mẫu” rồi điền theo 7 cột Mã | Tên | Đơn vị | Nhóm | Tồn đầu | Mức cảnh báo | Mức nguy cấp.");

            var rows = ws.RowsUsed().Where(r => r.RowNumber() > 1).ToList();
            var dataRows = rows.Where(r => Enumerable.Range(1, 7).Any(c => !r.Cell(c).IsEmpty())).ToList();
            if (dataRows.Count > MaxImportRows)
                throw new RuleException($"File quá {MaxImportRows:N0} dòng — chia nhỏ file rồi import từng phần.");

            var existingCodes = new HashSet<string>(ListMaterialCodes(), StringComparer.OrdinalIgnoreCase);
            var seenInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var valid = new List<ImportRow>();
            var errors = new List<ImportError>();
            foreach (var row in dataRows)
            {
                var n = row.RowNumber();
                var code = row.Cell(1).GetValue<string>().Trim();
                var name = row.Cell(2).GetValue<string>().Trim();
                var unit = row.Cell(3).GetValue<string>().Trim();
                var group = MaterialGroupNames.ParseOrOther(row.Cell(4).GetValue<string>());
                string? err = null;
                double opening = 0, warn = 0, critical = 0;
                if (string.IsNullOrWhiteSpace(code)) err = "Mã trống";
                else if (string.IsNullOrWhiteSpace(name)) err = "Tên trống";
                else if (string.IsNullOrWhiteSpace(unit)) err = "Đơn vị trống";
                else if (!seenInFile.Add(code)) err = "Mã trùng trong file";
                else if (existingCodes.Contains(code)) err = "Mã đã có trong kho";
                else if (!TryReadNumber(row.Cell(5), out opening) || !TryReadNumber(row.Cell(6), out warn) || !TryReadNumber(row.Cell(7), out critical)) err = "Số không hợp lệ";
                else if (opening < 0 || warn < 0 || critical < 0) err = "Số âm";
                else if (warn > 0 && critical > 0 && warn <= critical) err = "Mức cảnh báo phải lớn hơn mức nguy cấp.";
                if (err is not null) { errors.Add(new ImportError(n, code, err)); continue; }
                valid.Add(new ImportRow(n, code, name, unit, group, opening, warn, critical));
            }
            return new ImportPreview(valid, errors);
        }
    }

    private static bool TryReadNumber(IXLCell cell, out double value)
    {
        value = 0;
        if (cell.IsEmpty()) return true; // Ô trống → 0 (V1.3-7).
        if (cell.DataType == XLDataType.Number) { value = cell.GetDouble(); return true; }
        var text = cell.GetValue<string>().Trim();
        if (string.IsNullOrEmpty(text)) return true;
        if (double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out value)) return true;
        return double.TryParse(text, NumberStyles.Any, new CultureInfo("vi-VN"), out value);
    }

    /// <summary>Import chỉ dòng hợp lệ, bỏ qua dòng lỗi (V1.3-7 — 1 dòng lỗi không chặn cả đợt).
    /// Trả (số đã nhập, số bỏ qua vì mã đã có trong kho từ lúc xem trước tới lúc nhập).
    /// KHÔNG tự tạo phiếu nhập từ Tồn đầu.</summary>
    public (int Inserted, int Skipped) ImportValidRows(List<ImportRow> rows)
    {
        RequireManager();
        var inserted = 0;
        var skipped = 0;
        using var tx = _db.Conn.BeginTransaction();
        try
        {
            foreach (var row in rows)
            {
                using var chk = _db.Conn.CreateCommand();
                chk.Transaction = tx;
                chk.CommandText = "SELECT COUNT(*) FROM Materials WHERE Code = $c COLLATE NOCASE;";
                chk.Parameters.AddWithValue("$c", row.Code);
                if ((long)chk.ExecuteScalar()! > 0) { skipped++; continue; }
                using var ins = _db.Conn.CreateCommand();
                ins.Transaction = tx;
                ins.CommandText = """
                    INSERT INTO Materials (Code, Name, Unit, [Group], OpeningStock, WarnLevel, CriticalLevel, CreatedAtUtc)
                    VALUES ($c, $n, $u, $g, $o, $w, $cr, $at);
                    """;
                ins.Parameters.AddWithValue("$c", row.Code);
                ins.Parameters.AddWithValue("$n", row.Name);
                ins.Parameters.AddWithValue("$u", row.Unit);
                ins.Parameters.AddWithValue("$g", (int)row.Group);
                ins.Parameters.AddWithValue("$o", row.OpeningStock);
                ins.Parameters.AddWithValue("$w", row.WarnLevel);
                ins.Parameters.AddWithValue("$cr", row.CriticalLevel);
                ins.Parameters.AddWithValue("$at", DateTime.UtcNow.ToString("o"));
                ins.ExecuteNonQuery();
                inserted++;
            }
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
        Audit(null, "import Excel danh mục", $"Đã nhập {inserted} vật tư, bỏ qua {skipped} dòng");
        return (inserted, skipped);
    }

    /// <summary>V1.3-7: file .xlsx mẫu 7 cột cho nút "Tải file mẫu" (kèm 2 dòng ví dụ).</summary>
    public void BuildTemplate(string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("VatTu");
        var headers = new[] { "Mã", "Tên", "Đơn vị", "Nhóm", "Tồn đầu", "Mức cảnh báo", "Mức nguy cấp" };
        for (var c = 0; c < headers.Length; c++)
        {
            ws.Cell(1, c + 1).Value = headers[c];
            ws.Cell(1, c + 1).Style.Font.Bold = true;
        }
        ws.Cell(2, 1).Value = "GACH-6060"; ws.Cell(2, 2).Value = "Gạch men 60×60"; ws.Cell(2, 3).Value = "m²"; ws.Cell(2, 4).Value = "Khác"; ws.Cell(2, 5).Value = 100; ws.Cell(2, 6).Value = 20; ws.Cell(2, 7).Value = 5;
        ws.Cell(3, 1).Value = "GO-SOI-18"; ws.Cell(3, 2).Value = "Gỗ sồi 18mm"; ws.Cell(3, 3).Value = "tấm"; ws.Cell(3, 4).Value = "Gỗ"; ws.Cell(3, 5).Value = 50; ws.Cell(3, 6).Value = 10; ws.Cell(3, 7).Value = 2;
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
    }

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
}
