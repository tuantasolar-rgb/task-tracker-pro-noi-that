namespace TaskTrackerPro.Core;

/// <summary>R1 — CRUD giữ chỗ vật tư (§D3). Chỉ CRUD: vòng đời giữ chỗ (tạo khi duyệt báo giá,
/// chuyển sang hợp đồng, giải phóng khi từ chối/hết hạn/hủy) thuộc ticket màn (R12/R13/R16).</summary>
public sealed class ReservationService
{
    private readonly AppDb _db;

    public ReservationService(AppDb db) => _db = db;

    /// <summary>Tạo giữ chỗ vật tư. Vòng sửa F-A2: chỉ người có <c>inventory.manage</c>
    /// (Quản lý / Giám sát / Thủ kho mặc định).</summary>
    public Reservation Create(User actor, long materialId, double qty, ReservationSource sourceType, long sourceId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.InventoryManage);
        if (qty <= 0) throw new RuleException("Số lượng giữ chỗ phải lớn hơn 0.");
        using (var check = _db.Conn.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(*) FROM Materials WHERE Id = $id;";
            check.Parameters.AddWithValue("$id", materialId);
            if ((long)check.ExecuteScalar()! == 0) throw new RuleException("Vật tư không tồn tại.");
        }

        var now = DateTime.UtcNow.ToString("o");
        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = """
            INSERT INTO Reservations (MaterialId, Qty, SourceType, SourceId, CreatedAtUtc)
            VALUES ($m, $q, $t, $s, $now); SELECT last_insert_rowid();
            """;
        ins.Parameters.AddWithValue("$m", materialId);
        ins.Parameters.AddWithValue("$q", qty);
        ins.Parameters.AddWithValue("$t", (int)sourceType);
        ins.Parameters.AddWithValue("$s", sourceId);
        ins.Parameters.AddWithValue("$now", now);
        var id = (long)ins.ExecuteScalar()!;
        return new Reservation
        {
            Id = id,
            MaterialId = materialId,
            Qty = qty,
            SourceType = sourceType,
            SourceId = sourceId,
            CreatedAtUtc = DateTime.Parse(now, System.Globalization.CultureInfo.InvariantCulture),
        };
    }

    /// <summary>R10 — giữ chỗ của 1 vật tư (ô chi tiết S8, tab "Giữ chỗ").</summary>
    public List<Reservation> ListByMaterial(long materialId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, MaterialId, Qty, SourceType, SourceId, CreatedAtUtc FROM Reservations
            WHERE MaterialId = $m ORDER BY Id;
            """;
        cmd.Parameters.AddWithValue("$m", materialId);
        using var r = cmd.ExecuteReader();
        var list = new List<Reservation>();
        while (r.Read())
        {
            list.Add(new Reservation
            {
                Id = r.GetInt64(0),
                MaterialId = r.GetInt64(1),
                Qty = r.GetDouble(2),
                SourceType = (ReservationSource)r.GetInt32(3),
                SourceId = r.GetInt64(4),
                CreatedAtUtc = DateTime.Parse(r.GetString(5), System.Globalization.CultureInfo.InvariantCulture),
            });
        }

        return list;
    }

    public List<Reservation> ListBySource(ReservationSource sourceType, long sourceId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, MaterialId, Qty, SourceType, SourceId, CreatedAtUtc FROM Reservations
            WHERE SourceType = $t AND SourceId = $s ORDER BY Id;
            """;
        cmd.Parameters.AddWithValue("$t", (int)sourceType);
        cmd.Parameters.AddWithValue("$s", sourceId);
        using var r = cmd.ExecuteReader();
        var list = new List<Reservation>();
        while (r.Read())
        {
            list.Add(new Reservation
            {
                Id = r.GetInt64(0),
                MaterialId = r.GetInt64(1),
                Qty = r.GetDouble(2),
                SourceType = (ReservationSource)r.GetInt32(3),
                SourceId = r.GetInt64(4),
                CreatedAtUtc = DateTime.Parse(r.GetString(5), System.Globalization.CultureInfo.InvariantCulture),
            });
        }

        return list;
    }

    /// <summary>Giải phóng giữ chỗ theo nguồn. Vòng sửa F-A2: cùng guard <c>inventory.manage</c>.</summary>
    public void ReleaseBySource(User actor, ReservationSource sourceType, long sourceId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.InventoryManage);
        using var del = _db.Conn.CreateCommand();
        del.CommandText = "DELETE FROM Reservations WHERE SourceType = $t AND SourceId = $s;";
        del.Parameters.AddWithValue("$t", (int)sourceType);
        del.Parameters.AddWithValue("$s", sourceId);
        del.ExecuteNonQuery();
    }
}
