namespace TaskTrackerPro.Core;

/// <summary>
/// R3 — Dữ liệu mẫu mới V2.1 (kế hoạch 110 §0-Q6): KH "Nguyễn Văn Mẫu", tổng
/// cộng 132.000.000đ (120M chưa VAT + VAT 10% theo dòng), lịch thanh toán 40/40/20
/// (đọc từ <see cref="PaymentScheduleSettings"/> — không hard-code tỉ lệ).
/// E-S17 (L-04): lịch seed tính từ tổng cộng <see cref="QuoteService.ComputeTotals"/>
/// (52,8/52,8/26,4tr) — trước đây tính từ <see cref="QuoteTotal"/> (120M chưa VAT)
/// nên HĐ tạo từ dữ liệu mẫu thu đủ 3 đợt vẫn thiếu 12.000.000đ so với tổng HĐ.
/// làm hồ sơ, KHÔNG seed mặc định — đợt này cũng vậy: chỉ tạo khi gọi <see cref="Seed"/>,
/// tối đa 1 đợt đang bật. Mọi dòng mẫu mang SampleBatchId (ràng buộc V1.1-R3), trừ
/// Deals/Quotes (schema R1 không có cột SampleBatchId — liên kết qua Quote.ProjectId).
/// </summary>
public sealed class SampleDataV21
{
    public const string CustomerName = "Nguyễn Văn Mẫu";

    /// <summary>Tổng giá trị báo giá mẫu (VNĐ, trước VAT/chiết khấu) — Q6.</summary>
    public const long QuoteTotal = 120_000_000;

    private const int RootCount = 6; // 1 dự án + 3 việc + 1 thương vụ + 1 báo giá

    private readonly AppDb _db;

    public SampleDataV21(AppDb db) => _db = db;

    public SampleBatch? GetActiveBatch()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Code, CreatedAtUtc, CreatedById, Status, DeletedAtUtc, RootCount, DeletedCount FROM SampleBatches WHERE Status = 0 ORDER BY Id DESC LIMIT 1;";
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new SampleBatch
        {
            Id = r.GetInt64(0),
            Code = r.GetString(1),
            CreatedAtUtc = DateTime.Parse(r.GetString(2)),
            CreatedById = r.GetInt64(3),
            Status = (SampleBatchStatus)r.GetInt32(4),
            DeletedAtUtc = r.IsDBNull(5) ? null : DateTime.Parse(r.GetString(5)),
            RootCount = r.GetInt32(6),
            DeletedCount = r.GetInt32(7),
        };
    }

    /// <summary>Tạo đợt mẫu V2.1 — chỉ người có quyền <c>settings.manage</c>
    /// (vai trò tùy chỉnh có key này cũng được, không riêng Quản lý).</summary>
    public SampleBatch Seed(User admin)
    {
        Authorization.RequirePermission(_db, admin, PermissionKeys.SettingsManage);
        if (GetActiveBatch() is not null)
            throw new RuleException("Đã có dữ liệu mẫu, xóa trước khi tạo lại.");

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(DateTime.Now);
        var settings = _db.LoadSettings();
        var schedule = PaymentScheduleSettings.Parse(_db.GetSetting(PaymentScheduleSettings.SettingsKey, ""));
        var datePart = today.ToString("yyyyMMdd");
        var code = $"MAU-V21-{datePart}-01";

        using var tx = _db.Conn.BeginTransaction();
        try
        {
            long batchId;
            using (var cmd = _db.Conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO SampleBatches (Code, CreatedAtUtc, CreatedById, Status, RootCount, DeletedCount) VALUES ($c, $t, $u, 0, $n, 0); SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("$c", code);
                cmd.Parameters.AddWithValue("$t", now.ToString("O"));
                cmd.Parameters.AddWithValue("$u", admin.Id);
                cmd.Parameters.AddWithValue("$n", RootCount);
                batchId = (long)cmd.ExecuteScalar()!;
            }

            var projectId = InsertProject(tx, batchId, NextCode(tx, "Projects", "DA-"),
                "[MẪU V2.1] Căn hộ — Nguyễn Văn Mẫu", CustomerName, "Số 1 đường Mẫu",
                today.AddDays(-12), today.AddDays(18), admin, now);
            var dealId = InsertDeal(tx, CustomerName, "[MẪU V2.1] Căn hộ — Nguyễn Văn Mẫu", now);
            var quoteId = InsertQuote(tx, dealId, projectId, settings, admin, today, now);
            InsertQuoteItems(tx, quoteId, settings);
            // E-S17 (L-04): tiền đợt tính từ tổng cộng (ComputeTotals, gồm VAT theo
            // dòng) — không dùng QuoteTotal (120M, chưa VAT). Đọc qua cùng connection
            // nên thấy các dòng vừa chèn trong transaction này.
            var quoteSvc = new QuoteService(_db);
            var grandTotal = QuoteService.ComputeTotals(
                quoteSvc.GetQuote(quoteId)!, quoteSvc.ListItems(quoteId)).GrandTotal;
            InsertInstallments(tx, quoteId, schedule, today, grandTotal);
            InsertTasks(tx, batchId, projectId, admin, today, now);

            tx.Commit();
            return GetActiveBatch()!;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private long InsertProject(Microsoft.Data.Sqlite.SqliteTransaction tx, long batchId, string code,
        string name, string customer, string address, DateOnly start, DateOnly end, User admin, DateTime now)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO Projects (Code, Name, Customer, Address, StartDate, EndDate, Manager, Status, SampleBatchId)
            VALUES ($c, $n, $cu, $a, $s, $e, $m, 'Đang làm', $b); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$cu", customer);
        cmd.Parameters.AddWithValue("$a", address);
        cmd.Parameters.AddWithValue("$s", start.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$e", end.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$m", admin.Name);
        cmd.Parameters.AddWithValue("$b", batchId);
        return (long)cmd.ExecuteScalar()!;
    }

    private long InsertDeal(Microsoft.Data.Sqlite.SqliteTransaction tx, string customer, string projectName, DateTime now)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc)
            VALUES ($cu, $pn, 0, $t, $t); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$cu", customer);
        cmd.Parameters.AddWithValue("$pn", projectName);
        cmd.Parameters.AddWithValue("$t", now.ToString("O"));
        return (long)cmd.ExecuteScalar()!;
    }

    private long InsertQuote(Microsoft.Data.Sqlite.SqliteTransaction tx, long dealId, long projectId,
        AppSettings settings, User admin, DateOnly today, DateTime now)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, ValidDays,
                VatPercent, DepositPercent, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId)
            VALUES ($c, $d, $cu, $pn, $q, 30, $v, $dep, 0, $u, $t, $t, $p); SELECT last_insert_rowid();
            """;
        // DepositPercent cũ = % đợt đầu của lịch mặc định (40) — chỉ giữ tương thích cột cũ;
        // lịch thanh toán thật nằm ở PaymentInstallments (N đợt, R13/R14 dùng).
        var schedule = PaymentScheduleSettings.Default();
        cmd.Parameters.AddWithValue("$c", NextCode(tx, "Quotes", "BG-"));
        cmd.Parameters.AddWithValue("$d", dealId);
        cmd.Parameters.AddWithValue("$cu", CustomerName);
        cmd.Parameters.AddWithValue("$pn", "[MẪU V2.1] Căn hộ — Nguyễn Văn Mẫu");
        cmd.Parameters.AddWithValue("$q", today.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$v", settings.DefaultVatPercent);
        cmd.Parameters.AddWithValue("$dep", schedule[0].Percent);
        cmd.Parameters.AddWithValue("$u", admin.Id);
        cmd.Parameters.AddWithValue("$t", now.ToString("O"));
        cmd.Parameters.AddWithValue("$p", projectId);
        return (long)cmd.ExecuteScalar()!;
    }

    private void InsertQuoteItems(Microsoft.Data.Sqlite.SqliteTransaction tx, long quoteId, AppSettings settings)
    {
        long groupId;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO QuoteGroups (QuoteId, Name, Step, [Order]) VALUES ($q, 'Tủ bếp', 3, 0); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$q", quoteId);
            groupId = (long)cmd.ExecuteScalar()!;
        }

        var items = new[] { ("Tủ bếp gỗ công nghiệp", 80_000_000L), ("Kệ tivi + tủ áo", 40_000_000L) };
        for (var i = 0; i < items.Length; i++)
        {
            using var cmd = _db.Conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO QuoteItems (QuoteId, GroupId, Description, Quantity, Unit, UnitPrice, Type, [Order], VatRate)
                VALUES ($q, $g, $d, 1, 'bộ', $p, 0, $o, $v);
                """;
            cmd.Parameters.AddWithValue("$q", quoteId);
            cmd.Parameters.AddWithValue("$g", groupId);
            cmd.Parameters.AddWithValue("$d", items[i].Item1);
            cmd.Parameters.AddWithValue("$p", items[i].Item2);
            cmd.Parameters.AddWithValue("$o", i);
            cmd.Parameters.AddWithValue("$v", settings.DefaultVatPercent);
            cmd.ExecuteNonQuery();
        }
    }

    /// <summary>Lịch thanh toán của báo giá mẫu: tiền từng đợt tính từ tổng cộng
    /// <paramref name="grandTotal"/> (gồm VAT — E-S17 L-04), đợt cuối nhận phần dư
    /// để Σ đợt đúng bằng tổng cộng.</summary>
    private void InsertInstallments(Microsoft.Data.Sqlite.SqliteTransaction tx, long quoteId,
        List<PaymentInstallmentDraft> schedule, DateOnly quoteDate, long grandTotal)
    {
        long paid = 0;
        for (var i = 0; i < schedule.Count; i++)
        {
            var last = i == schedule.Count - 1;
            var amount = last ? grandTotal - paid : (long)Math.Round(grandTotal * schedule[i].Percent / 100.0);
            paid += amount;
            using var cmd = _db.Conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO PaymentInstallments (ContractId, QuoteId, [Order], Percent, Milestone, Amount, DueDate, Status)
                VALUES (NULL, $q, $o, $p, $m, $a, $d, 0);
                """;
            cmd.Parameters.AddWithValue("$q", quoteId);
            cmd.Parameters.AddWithValue("$o", i);
            cmd.Parameters.AddWithValue("$p", schedule[i].Percent);
            cmd.Parameters.AddWithValue("$m", schedule[i].Milestone);
            cmd.Parameters.AddWithValue("$a", amount);
            cmd.Parameters.AddWithValue("$d", quoteDate.AddDays(30 * i).ToString("yyyy-MM-dd"));
            cmd.ExecuteNonQuery();
        }
    }

    private void InsertTasks(Microsoft.Data.Sqlite.SqliteTransaction tx, long batchId, long projectId,
        User admin, DateOnly today, DateTime now)
    {
        var defs = new[]
        {
            ("[MẪU V2.1] Khảo sát + đo đạc căn hộ", "Phòng khách", Stage.KhaoSat, WorkTaskStatus.Moi, today.AddDays(-2), 0),
            ("[MẪU V2.1] Đóng tủ bếp gỗ công nghiệp", "Bếp", Stage.LapDatGo, WorkTaskStatus.DangLam, today, 1),
            ("[MẪU V2.1] Lắp kệ tivi + tủ áo", "Phòng khách", Stage.LapDatGo, WorkTaskStatus.Moi, today.AddDays(3), 2),
        };
        for (var i = 0; i < defs.Length; i++)
        {
            var (title, location, stage, status, due, done) = defs[i];
            long taskId;
            using (var cmd = _db.Conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = """
                    INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId,
                        SupporterId, Priority, Status, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc, SampleBatchId)
                    VALUES ($c, $t, '', $p, $l, $st, $a, $a, NULL, 1, $s, $sd, $dd, $now, $now, NULL, $b);
                    SELECT last_insert_rowid();
                    """;
                cmd.Parameters.AddWithValue("$c", NextCode(tx, "Tasks", "TT-"));
                cmd.Parameters.AddWithValue("$t", title);
                cmd.Parameters.AddWithValue("$p", projectId);
                cmd.Parameters.AddWithValue("$l", location);
                cmd.Parameters.AddWithValue("$st", (int)stage);
                cmd.Parameters.AddWithValue("$a", admin.Id);
                cmd.Parameters.AddWithValue("$s", (int)status);
                cmd.Parameters.AddWithValue("$sd", due.AddDays(-3).ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("$dd", due.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("$now", now.ToString("O"));
                cmd.Parameters.AddWithValue("$b", batchId);
                taskId = (long)cmd.ExecuteScalar()!;
            }

            var steps = new[] { "Chuẩn bị vật tư", "Thi công", "Kiểm tra + bàn giao" };
            for (var s = 0; s < steps.Length; s++)
            {
                using var cmd = _db.Conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = """
                    INSERT INTO ChecklistItems (TaskId, Title, [Order], IsDone, DoneAtUtc, DoneById, Weight, SampleBatchId)
                    VALUES ($t, $ti, $o, $d, $da, $u, 1, $b);
                    """;
                cmd.Parameters.AddWithValue("$t", taskId);
                cmd.Parameters.AddWithValue("$ti", steps[s]);
                cmd.Parameters.AddWithValue("$o", s);
                cmd.Parameters.AddWithValue("$d", s < done ? 1 : 0);
                cmd.Parameters.AddWithValue("$da", s < done ? (object)now.ToString("O") : DBNull.Value);
                cmd.Parameters.AddWithValue("$u", admin.Id);
                cmd.Parameters.AddWithValue("$b", batchId);
                cmd.ExecuteNonQuery();
            }
        }
    }

    private string NextCode(Microsoft.Data.Sqlite.SqliteTransaction tx, string table, string prefix)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = $"SELECT COALESCE(MAX(CAST(SUBSTR(Code, {prefix.Length + 1}) AS INTEGER)), 0) + 1 FROM {table} WHERE Code LIKE $p;";
        cmd.Parameters.AddWithValue("$p", prefix + "%");
        var next = Convert.ToInt64(cmd.ExecuteScalar()!);
        return $"{prefix}{next:D6}";
    }
}
