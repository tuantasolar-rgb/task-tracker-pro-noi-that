using Microsoft.Data.Sqlite;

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

    // ---------- R12 — vòng đời giữ chỗ §D3 (trong transaction của bên gọi) ----------
    // Các method Tx KHÔNG kiểm quyền ở đây: bên gọi (QuoteService.Approve/Reject/Expire,
    // StockService.Complete, ContractService R16) đã kiểm quyền của nó trước khi mở
    // transaction. Giữ chỗ tự động khi Duyệt là quyền quote.create — Sale duyệt được
    // dù không có inventory.manage, nên không được gọi Create() (guard inventory.manage)
    // từ luồng Duyệt.

    /// <summary>R12 (§D3.1) — tạo giữ chỗ trong transaction có sẵn (bên gọi kiểm quyền).</summary>
    public void CreateTx(SqliteTransaction tx, long materialId, double qty,
        ReservationSource sourceType, long sourceId)
    {
        if (qty <= 0) throw new RuleException("Số lượng giữ chỗ phải lớn hơn 0.");
        using (var check = _db.Conn.CreateCommand())
        {
            check.Transaction = tx;
            check.CommandText = "SELECT COUNT(*) FROM Materials WHERE Id = $id;";
            check.Parameters.AddWithValue("$id", materialId);
            if ((long)check.ExecuteScalar()! == 0) throw new RuleException("Vật tư không tồn tại.");
        }

        using var ins = _db.Conn.CreateCommand();
        ins.Transaction = tx;
        ins.CommandText = """
            INSERT INTO Reservations (MaterialId, Qty, SourceType, SourceId, CreatedAtUtc)
            VALUES ($m, $q, $t, $s, $now);
            """;
        ins.Parameters.AddWithValue("$m", materialId);
        ins.Parameters.AddWithValue("$q", qty);
        ins.Parameters.AddWithValue("$t", (int)sourceType);
        ins.Parameters.AddWithValue("$s", sourceId);
        ins.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        ins.ExecuteNonQuery();
    }

    /// <summary>R12 (§D3.4) — giải phóng giữ chỗ theo nguồn, trong transaction có sẵn.</summary>
    public void ReleaseBySourceTx(SqliteTransaction tx, ReservationSource sourceType, long sourceId)
    {
        using var del = _db.Conn.CreateCommand();
        del.Transaction = tx;
        del.CommandText = "DELETE FROM Reservations WHERE SourceType = $t AND SourceId = $s;";
        del.Parameters.AddWithValue("$t", (int)sourceType);
        del.Parameters.AddWithValue("$s", sourceId);
        del.ExecuteNonQuery();
    }

    /// <summary>
    /// R12 (§D3.3) — phiếu xuất Hoàn thành → giảm giữ chỗ theo số lượng xuất của mã đó.
    /// Trừ dần theo thứ tự giữ chỗ cũ nhất (FIFO); dòng giữ hết thì xóa. Xuất vượt phần
    /// đang giữ thì chỉ giảm hết phần giữ (trả về số thực giảm ≤ qty) — tồn vẫn trừ đủ
    /// theo phiếu (StockService.Complete đã chặn xuất quá tồn cuối trước đó).
    /// Việc 128 (Q-01): GHI LẠI từng phần đã giảm vào ReservationReductions
    /// (phiếu xuất → nguồn giữ chỗ + số lượng) — vì giảm FIFO toàn cục theo mã,
    /// không thể suy ngược từ phiếu ngược; Cancel hủy phiếu xuất cộng lại đúng
    /// bản ghi này (bỏ qua nguồn đã chết), rồi xóa bản ghi đã tiêu thụ.
    /// Việc 132: ƯU TIÊN giữ chỗ CÙNG DỰ ÁN với phiếu — vòng 1 chỉ các dòng giữ chỗ
    /// có dự án bằng dự án của phiếu (qua việc thi công của phiếu), vòng 2 phần còn
    /// thiếu ăn sang các dòng còn lại (khác dự án + không xác định được dự án),
    /// đều FIFO theo Id. Phiếu không xác định được dự án → FIFO toàn cục như cũ.
    /// </summary>
    public double ReduceForCompletedSlip(SqliteTransaction tx, long slipId, long materialId, double qty)
    {
        var remaining = qty;
        var reduced = 0.0;
        var rows = new List<(long Id, double Qty, ReservationSource SourceType, long SourceId)>();
        using (var list = _db.Conn.CreateCommand())
        {
            list.Transaction = tx;
            list.CommandText = "SELECT Id, Qty, SourceType, SourceId FROM Reservations WHERE MaterialId = $m ORDER BY Id;";
            list.Parameters.AddWithValue("$m", materialId);
            using var r = list.ExecuteReader();
            while (r.Read())
                rows.Add((r.GetInt64(0), r.GetDouble(1), (ReservationSource)r.GetInt32(2), r.GetInt64(3)));
        }

        // Việc 132 — sắp 2 vòng, đều FIFO theo Id (rows đã ORDER BY Id nên
        // lọc giữ nguyên thứ tự): vòng 1 = cùng dự án với phiếu, vòng 2 = còn lại.
        var slipProjectId = SlipProjectIdTx(tx, slipId);
        var ordered = rows;
        if (slipProjectId is not null)
        {
            var withProject = rows
                .Select(row => (Row: row, ProjectId: SourceProjectIdTx(tx, row.SourceType, row.SourceId)))
                .ToList();
            ordered = withProject.Where(x => x.ProjectId == slipProjectId).Select(x => x.Row)
                .Concat(withProject.Where(x => x.ProjectId != slipProjectId).Select(x => x.Row))
                .ToList();
        }

        foreach (var (id, heldQty, sourceType, sourceId) in ordered)
        {
            if (remaining <= 0) break;
            var take = Math.Min(remaining, heldQty);
            if (take >= heldQty)
            {
                using var del = _db.Conn.CreateCommand();
                del.Transaction = tx;
                del.CommandText = "DELETE FROM Reservations WHERE Id = $id;";
                del.Parameters.AddWithValue("$id", id);
                del.ExecuteNonQuery();
            }
            else
            {
                using var upd = _db.Conn.CreateCommand();
                upd.Transaction = tx;
                upd.CommandText = "UPDATE Reservations SET Qty = Qty - $take WHERE Id = $id;";
                upd.Parameters.AddWithValue("$take", take);
                upd.Parameters.AddWithValue("$id", id);
                upd.ExecuteNonQuery();
            }

            // Q-01: ghi lại phần vừa giảm (mỗi câu INSERT dùng command mới —
            // bẫy tái dùng SqliteCommand, AGENTS.md).
            using var rec = _db.Conn.CreateCommand();
            rec.Transaction = tx;
            rec.CommandText = """
                INSERT INTO ReservationReductions (SlipId, SourceType, SourceId, MaterialId, Qty)
                VALUES ($s, $t, $src, $m, $q);
                """;
            rec.Parameters.AddWithValue("$s", slipId);
            rec.Parameters.AddWithValue("$t", (int)sourceType);
            rec.Parameters.AddWithValue("$src", sourceId);
            rec.Parameters.AddWithValue("$m", materialId);
            rec.Parameters.AddWithValue("$q", take);
            rec.ExecuteNonQuery();

            remaining -= take;
            reduced += take;
        }

        return reduced;
    }

    /// <summary>
    /// Việc 128 (Q-01) — hủy phiếu xuất Hoàn thành → khôi phục đúng phần giữ chỗ
    /// phiếu gốc đã giảm, theo bản ghi <see cref="ReservationReduction"/> lúc
    /// Complete(). Nguồn còn sống thì tạo lại giữ chỗ đúng nguồn/số đó
    /// (báo giá còn Duyet / HĐ chưa Hủy); nguồn đã chết thì bỏ qua phần đó
    /// (giữ chỗ của nó đã giải phóng rồi). Xóa các bản ghi đã tiêu thụ để hủy
    /// lần 2 không khôi phục lại lần nữa. Chạy trong transaction của bên gọi
    /// (StockService.Cancel) — bên gọi đã kiểm quyền inventory.manage.
    /// </summary>
    public void RestoreForCancelledSlip(SqliteTransaction tx, long slipId)
    {
        var rows = new List<(ReservationSource SourceType, long SourceId, long MaterialId, double Qty)>();
        using (var list = _db.Conn.CreateCommand())
        {
            list.Transaction = tx;
            list.CommandText = """
                SELECT SourceType, SourceId, MaterialId, Qty FROM ReservationReductions
                WHERE SlipId = $s ORDER BY Id;
                """;
            list.Parameters.AddWithValue("$s", slipId);
            using var r = list.ExecuteReader();
            while (r.Read())
                rows.Add(((ReservationSource)r.GetInt32(0), r.GetInt64(1), r.GetInt64(2), r.GetDouble(3)));
        }

        foreach (var (sourceType, sourceId, materialId, qty) in rows)
        {
            if (!IsSourceAliveTx(tx, sourceType, sourceId)) continue;
            // GỘP vào dòng giữ chỗ còn lại của cùng (mã, nguồn) nếu có — giữ bất biến
            // "1 dòng giữ chỗ / (mã, nguồn)" như lúc Approve tạo (tránh S13 đếm nhầm
            // số mã khi 1 mã có 2 dòng giữ chỗ); hết thì tạo dòng mới.
            using var find = _db.Conn.CreateCommand();
            find.Transaction = tx;
            find.CommandText = """
                SELECT Id FROM Reservations
                WHERE MaterialId = $m AND SourceType = $t AND SourceId = $s ORDER BY Id LIMIT 1;
                """;
            find.Parameters.AddWithValue("$m", materialId);
            find.Parameters.AddWithValue("$t", (int)sourceType);
            find.Parameters.AddWithValue("$s", sourceId);
            var existing = find.ExecuteScalar();
            if (existing is null)
            {
                CreateTx(tx, materialId, qty, sourceType, sourceId);
            }
            else
            {
                using var upd = _db.Conn.CreateCommand();
                upd.Transaction = tx;
                upd.CommandText = "UPDATE Reservations SET Qty = Qty + $q WHERE Id = $id;";
                upd.Parameters.AddWithValue("$q", qty);
                upd.Parameters.AddWithValue("$id", Convert.ToInt64(existing));
                upd.ExecuteNonQuery();
            }
        }

        using var del = _db.Conn.CreateCommand();
        del.Transaction = tx;
        del.CommandText = "DELETE FROM ReservationReductions WHERE SlipId = $s;";
        del.Parameters.AddWithValue("$s", slipId);
        del.ExecuteNonQuery();
    }

    /// <summary>Việc 132 — dự án của phiếu xuất: qua việc thi công của phiếu
    /// (StockSlips.TaskId → Tasks.ProjectId). Phiếu xuất bắt buộc có TaskId
    /// (StockService.Create ném lỗi nếu null) nên đường này tin cậy; phòng thủ:
    /// TaskId null hoặc việc đã mất → null → bỏ qua vòng ưu tiên, FIFO toàn cục.</summary>
    private long? SlipProjectIdTx(SqliteTransaction tx, long slipId)
    {
        long? taskId;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT TaskId FROM StockSlips WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", slipId);
            var v = cmd.ExecuteScalar();
            if (v is null || v is DBNull) return null;
            taskId = Convert.ToInt64(v);
        }

        using var task = _db.Conn.CreateCommand();
        task.Transaction = tx;
        task.CommandText = "SELECT ProjectId FROM Tasks WHERE Id = $id;";
        task.Parameters.AddWithValue("$id", taskId.Value);
        var p = task.ExecuteScalar();
        return p is null || p is DBNull ? null : Convert.ToInt64(p);
    }

    /// <summary>Việc 132 — dự án của 1 nguồn giữ chỗ (null = không xác định được):
    /// BaoGia → Quotes.ProjectId (nullable, null khi chưa tạo dự án);
    /// HopDong → qua Contract.QuoteId → Quotes.ProjectId (Contract không có
    /// TaskId/ProjectId riêng). Nguồn đã mất → null (vào vòng fallback).</summary>
    private long? SourceProjectIdTx(SqliteTransaction tx, ReservationSource sourceType, long sourceId)
    {
        var sql = sourceType == ReservationSource.BaoGia
            ? "SELECT ProjectId FROM Quotes WHERE Id = $id;"
            : "SELECT q.ProjectId FROM Contracts c LEFT JOIN Quotes q ON q.Id = c.QuoteId WHERE c.Id = $id;";
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$id", sourceId);
        var v = cmd.ExecuteScalar();
        return v is null || v is DBNull ? null : Convert.ToInt64(v);
    }

    /// <summary>Q-01: nguồn giữ chỗ còn sống không — báo giá còn Duyet thì còn sống
    /// (giữ chỗ chỉ tạo lúc duyệt, giải phóng khi Từ chối/Hết hạn); HĐ chưa Hủy
    /// thì còn sống (Chưa ký/Đã ký/Hoàn tất thanh toán đều giữ chỗ). Nguồn không
    /// còn trong bảng thì đã chết.</summary>
    private bool IsSourceAliveTx(SqliteTransaction tx, ReservationSource sourceType, long sourceId)
    {
        var sql = sourceType == ReservationSource.BaoGia
            ? "SELECT Status FROM Quotes WHERE Id = $id;"
            : "SELECT Status FROM Contracts WHERE Id = $id;";
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$id", sourceId);
        var v = cmd.ExecuteScalar();
        if (v is null) return false;
        var status = Convert.ToInt32(v);
        return sourceType == ReservationSource.BaoGia
            ? status == (int)QuoteStatus.Duyet
            : status != (int)ContractStatus.Huy;
    }

    /// <summary>
    /// R12 (§D3.2) — chuyển giữ chỗ Báo giá → Hợp đồng khi tạo HĐ: đổi SourceType sang
    /// Hợp đồng + SourceId sang Id hợp đồng mới, giữ nguyên số lượng từng mã.
    /// API để lại cho R16: ContractService gọi trong transaction tạo HĐ của nó
    /// (sau khi đã kiểm quyền contract.create) — KHÔNG gọi trực tiếp từ UI.
    /// </summary>
    public void TransferSource(SqliteTransaction tx, ReservationSource fromType, long fromId,
        ReservationSource toType, long toId)
    {
        using var upd = _db.Conn.CreateCommand();
        upd.Transaction = tx;
        upd.CommandText = """
            UPDATE Reservations SET SourceType = $t, SourceId = $s
            WHERE SourceType = $ft AND SourceId = $fs;
            """;
        upd.Parameters.AddWithValue("$t", (int)toType);
        upd.Parameters.AddWithValue("$s", toId);
        upd.Parameters.AddWithValue("$ft", (int)fromType);
        upd.Parameters.AddWithValue("$fs", fromId);
        upd.ExecuteNonQuery();
    }
}
