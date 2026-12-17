using Microsoft.Data.Sqlite;
using TaskTrackerPro.Core;
using Xunit;

namespace TaskTrackerPro.Tests;

// R14 — S16 Zalo Hub (spec V2.1 §C-S16, kế hoạch §2.17, ticket việc 125):
// tên nhóm chuẩn + [Đổi tên]; 5 mẫu + migration giữ mẫu user đã sửa; placeholder
// tự điền + thiếu dữ liệu → để trống + không gửi {...}; mẫu 3 không còn
// "đợt 2"/"100%" cứng; map vai trò Zalo (KTS 3D ẩn khỏi danh sách chọn).
// Test viết TRƯỚC code (đỏ): service-level qua AppDb thật trên DB tạm.
public sealed class R14ZaloTests : IDisposable
{
    private readonly string _path;
    private readonly AppDb _db;
    private readonly User _manager;
    private readonly User _tho;

    public R14ZaloTests()
    {
        _path = TestDbHelper.NewTempPath();
        _db = new AppDb(_path);
        AppState.InitializeForTests(_db);
        _manager = TestDbHelper.SeededManager(_db);
        _tho = new UserService(_db).Add(_manager, "Anh Thợ R14", (long)Role.Tho);
    }

    public void Dispose()
    {
        AppState.ResetForTests();
        _db.Dispose();
        TestDbHelper.DeleteDbFiles(_path);
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private ZaloService Svc() => new(_db);

    private long SeedProject(string name = "Căn hộ Sunrise", string customer = "Nguyễn Văn A")
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer, Address, Status) " +
            "VALUES ('DA-000001', $n, $c, 'Số 1 đường Mẫu', 'Đang làm'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$c", customer);
        return (long)cmd.ExecuteScalar()!;
    }

    private ZaloGroup SeedGroup(long projectId, string name = "", string customer = "Nguyễn Văn A") =>
        Svc().CreateGroup(_manager, projectId, name, customer, "0900000001");

    /// <summary>Báo giá + hợp đồng + 2 đợt (40% / 60%) cho dự án — dùng SQL trực tiếp
    /// (ContractService thuộc R16, chưa có).</summary>
    private void SeedContract(long projectId, string projectName = "Căn hộ Sunrise")
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
            "VALUES ('Nguyễn Văn A', $p, 2, $now, $now); " +
            "INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, VatPercent, DepositPercent, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId) " +
            "VALUES ('BG-000001', 1, 'Nguyễn Văn A', $p, '2026-12-01', 10, 40, 2, 1, $now, $now, $pj); " +
            "INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
            "VALUES ('HD-000001', 1, 'Nguyễn Văn A', $p, 120000000, 1, 1, $now); " +
            "INSERT INTO PaymentInstallments (ContractId, [Order], Percent, Milestone, Amount, DueDate, Status) " +
            "VALUES (1, 0, 40, 'Tạm ứng', 48000000, '2027-01-15', 0), (1, 1, 60, 'Nghiệm thu', 72000000, '2027-02-15', 0);";
        cmd.Parameters.AddWithValue("$p", projectName);
        cmd.Parameters.AddWithValue("$pj", projectId);
        cmd.Parameters.AddWithValue("$now", now);
        cmd.ExecuteNonQuery();
    }

    private void SeedTask(long projectId, string code, string title, WorkTaskStatus status,
        DateOnly due, DateTime? completedAtUtc)
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, " +
            "AssignerId, AssigneeId, Priority, Status, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc, LaborCost) " +
            "VALUES ($code, $t, '', $p, '', 1, 1, 1, 1, $s, $due, $now, $now, $done, 0);";
        cmd.Parameters.AddWithValue("$code", code);
        cmd.Parameters.AddWithValue("$t", title);
        cmd.Parameters.AddWithValue("$p", projectId);
        cmd.Parameters.AddWithValue("$s", (int)status);
        cmd.Parameters.AddWithValue("$due", due.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$now", now);
        cmd.Parameters.AddWithValue("$done", completedAtUtc is null ? DBNull.Value : completedAtUtc.Value.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Việc 130, vòng W1 (STD-G9): HĐ mới hơn đã Hủy (HD-000002, 200M) —
    /// dùng sau SeedContract (đã có Deal/Quote/HĐ Id 1).</summary>
    private void SeedCancelledNewerContract(long projectId, string projectName = "Căn hộ Sunrise")
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
            "VALUES ('Nguyễn Văn A', $p, 2, $now, $now); " +
            "INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, VatPercent, DepositPercent, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId) " +
            "VALUES ('BG-000002', 2, 'Nguyễn Văn A', $p, '2026-12-02', 10, 40, 2, 1, $now, $now, $pj); " +
            "INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
            "VALUES ('HD-000002', 2, 'Nguyễn Văn A', $p, 200000000, 3, 1, $now);";
        cmd.Parameters.AddWithValue("$p", projectName);
        cmd.Parameters.AddWithValue("$pj", projectId);
        cmd.Parameters.AddWithValue("$now", now);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Việc 130, vòng W1 (L-09 mẫu 4): 1 phụ lục Đã duyệt trên HĐ 1
    /// (mặc định 15M, VAT 10% → gồm VAT 16,5M = ApprovedChangeOrderTotal).</summary>
    private long SeedApprovedChangeOrder(long contractId = 1, long amount = 15_000_000, double vatRate = 10)
    {
        var now = DateTime.UtcNow.ToString("o");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO ChangeOrders (ContractId, Code, Title, Amount, VatRate, Status, RejectReason, CreatedAtUtc, ApprovedAtUtc) " +
            "VALUES ($c, 'PL-000001', 'Phát sinh thêm tủ áo', $a, $v, 2, '', $now, $now); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", contractId);
        cmd.Parameters.AddWithValue("$a", amount);
        cmd.Parameters.AddWithValue("$v", vatRate);
        cmd.Parameters.AddWithValue("$now", now);
        return (long)cmd.ExecuteScalar()!;
    }

    // ---------- Tên nhóm chuẩn (Q-Z3) ----------

    [Fact]
    public void StandardGroupName_WithCustomer_HasYearProjectCustomer()
    {
        var name = ZaloService.StandardGroupName("Căn hộ Sunrise", "Nguyễn Văn A", 2026);
        Assert.Equal("[CT-2026] Căn hộ Sunrise - Nguyễn Văn A", name);
    }

    [Fact]
    public void StandardGroupName_WithoutCustomer_LeavesAfterDashEmpty_AndWarnsYellow()
    {
        var name = ZaloService.StandardGroupName("Căn hộ Sunrise", "", 2026);
        Assert.Equal("[CT-2026] Căn hộ Sunrise - ", name);
        Assert.True(ZaloService.IsStandardName(name));
        var warn = ZaloService.MissingCustomerWarning("");
        Assert.NotNull(warn);
        Assert.Contains("Chưa có tên khách hàng", warn);
        Assert.Null(ZaloService.MissingCustomerWarning("Nguyễn Văn A"));
    }

    [Fact]
    public void NeedsRename_OldFreeName_True_StandardName_False()
    {
        Assert.True(ZaloService.NeedsRename("Nhóm Zalo dự án A"));
        Assert.True(ZaloService.NeedsRename(""));
        Assert.False(ZaloService.NeedsRename("[CT-2026] Căn hộ Sunrise - Nguyễn Văn A"));
    }

    [Fact]
    public void CreateGroup_BlankName_UsesStandardNameFromProject()
    {
        var projectId = SeedProject();
        var g = Svc().CreateGroup(_manager, projectId, "", "Nguyễn Văn A", "0900000001");
        Assert.Equal("[CT-2026] Căn hộ Sunrise - Nguyễn Văn A", g.Name);
        Assert.Equal("Nguyễn Văn A", g.CustomerName);
    }

    [Fact]
    public void CreateGroup_RequiresZaloManage_ThoThrows()
    {
        var projectId = SeedProject();
        Assert.Throws<RuleException>(() =>
            Svc().CreateGroup(_tho, projectId, "x", "Nguyễn Văn A", ""));
    }

    // ---------- Việc 130, vòng W1 (STD-G8): 1 dự án → tối đa 1 nhóm ----------

    [Fact]
    public void CreateGroup_SecondGroupSameProject_Throws()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        var ex = Assert.Throws<RuleException>(() =>
            Svc().CreateGroup(_manager, projectId, "", "Nguyễn Văn A", "0900000001"));
        Assert.Contains("tối đa 1 nhóm", ex.Message);
        // Nhóm đầu vẫn là nhóm duy nhất và vẫn dùng được.
        Assert.Single(Svc().ListGroups());
        Assert.Equal(g.Id, Svc().ListGroups()[0].Id);
    }

    [Fact]
    public void RenameGroup_KeepsMembersAndMessages()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId, "Nhóm cũ tự đặt");
        var m = Svc().AddMember(_manager, g.Id, "Anh Sale", ZaloMemberRole.Sales, "0900000002");
        var draft = Svc().SaveDraft(_manager, g.Id, "Tin cũ", ZaloMessageKind.Manual);
        var renamed = Svc().RenameGroup(_manager, g.Id, "[CT-2026] Căn hộ Sunrise - Nguyễn Văn A");
        Assert.Equal("[CT-2026] Căn hộ Sunrise - Nguyễn Văn A", renamed.Name);
        Assert.Single(Svc().ListMembers(g.Id));
        Assert.Equal(m.Id, Svc().ListMembers(g.Id)[0].Id);
        Assert.Single(Svc().ListMessages(g.Id));
        Assert.Equal(draft.Id, Svc().ListMessages(g.Id)[0].Id);
        Assert.Equal("Tin cũ", Svc().ListMessages(g.Id)[0].Text);
    }

    [Fact]
    public void RenameGroup_EmptyName_Throws()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId, "Nhóm cũ");
        Assert.Throws<RuleException>(() => Svc().RenameGroup(_manager, g.Id, "   "));
    }

    // ---------- 5 mẫu + migration (Q-Z5) ----------

    [Fact]
    public void ListTemplates_SeededFive_InTicketOrder()
    {
        var names = Svc().ListTemplates().Select(t => t.Name).ToList();
        Assert.Equal(ZaloDefaults.Templates.Select(t => t.Name).ToList(), names);
        Assert.Equal(5, names.Count);
    }

    [Fact]
    public void Template3_HasNoHardcodedBatch2Or100Percent()
    {
        var t3 = Svc().ListTemplates()[2];
        Assert.DoesNotContain("đợt 2", t3.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("100%", t3.Text, StringComparison.Ordinal);
        Assert.Contains("{Số đợt}", t3.Text, StringComparison.Ordinal);
        Assert.Contains("{% hoàn thiện}", t3.Text, StringComparison.Ordinal);
        Assert.Contains("{Số tiền đợt}", t3.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Template5_HasFiveItems_AndItem4HasPlaceholder()
    {
        var t5 = Svc().ListTemplates()[4];
        foreach (var item in new[]
        {
            "1. Công trình:", "2. Khối lượng hoàn thành hôm nay:",
            "3. Kế hoạch ngày mai:", "4. Vướng mắc / Tồn đọng & Giải pháp xử lý:",
            "5. Đánh giá tiến độ:",
        })
            Assert.Contains(item, t5.Text, StringComparison.Ordinal);
        Assert.Contains("{Vướng mắc / Tồn đọng & Giải pháp xử lý}", t5.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void RestoreDefaultTemplates_ResetsEditedDefaults_KeepsCustomTemplate()
    {
        var svc = Svc();
        var t1 = svc.ListTemplates()[0];
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE ReminderTemplates SET Text = 'Xưởng sửa tay' WHERE Id = $id; " +
                "INSERT INTO ReminderTemplates (Name, Text, IsDefault, CreatedAtUtc) " +
                "VALUES ('🌟 Mẫu riêng của xưởng', 'Tin riêng, không đụng vào.', 0, '2026-12-17T00:00:00Z');";
            cmd.Parameters.AddWithValue("$id", t1.Id);
            cmd.ExecuteNonQuery();
        }
        svc.RestoreDefaultTemplates(_manager);
        var after = svc.ListTemplates();
        Assert.Equal(ZaloDefaults.Templates[0].Text, after.First(t => t.Name == t1.Name).Text);
        Assert.Contains(after, t => t.Name == "🌟 Mẫu riêng của xưởng");
        Assert.Equal(6, after.Count);
    }

    /// <summary>BẰNG CHỨNG quyết đổi tên mẫu 1–3 (việc 125): migration nhận hàng bằng
    /// Name (Title) — AppDb.cs SeedReminderTemplates SELECT ... WHERE Name = $n,
    /// rồi mới kiểm Text cũ bằng OldDefaultTexts.Contains. Đổi Title sẽ mồ côi
    /// hàng cũ (thừa mẫu, không cập nhật) nên R14 KHÔNG đổi tên 3 mẫu đầu;
    /// giữ chữ spec V2.1 §C-S16 (mẫu 1/2 "giữ"). Test này khóa hành vi đó lại.</summary>
    [Fact]
    public void Migration_IdentifiesOldTemplatesByName_ThenByOldText()
    {
        var legacyPath = TestDbHelper.NewTempPath();
        try
        {
            using (var conn = new SqliteConnection($"Data Source={legacyPath};Pooling=False"))
            {
                conn.Open();
                TestDbHelper.Exec(conn,
                    "CREATE TABLE ReminderTemplates (Id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                    "Name TEXT NOT NULL, Text TEXT NOT NULL, IsDefault INTEGER NOT NULL DEFAULT 0, " +
                    "CreatedAtUtc TEXT NOT NULL);");
                var now = "2026-12-09T00:00:00Z";
                // Mẫu 1 đã sửa tay (Text khác chữ cũ) → giữ nguyên; mẫu 2/3 còn chữ cũ → cập nhật.
                TestDbHelper.Exec(conn,
                    "INSERT INTO ReminderTemplates (Id, Name, Text, IsDefault, CreatedAtUtc) VALUES (1, '⏰ Nhắc lịch đo đạc & chốt 3D', " +
                    "'⏰ [NHẮC LỊCH] Văn bản do xưởng sửa tay.', 1, '" + now + "');");
                TestDbHelper.Exec(conn,
                    "INSERT INTO ReminderTemplates (Id, Name, Text, IsDefault, CreatedAtUtc) VALUES (2, '🚚 Báo xuất xưởng & giao hàng', " +
                    "'" + ZaloDefaults.OldDefaultTexts[1].Replace("'", "''") + "', 1, '" + now + "');");
                TestDbHelper.Exec(conn,
                    "INSERT INTO ReminderTemplates (Id, Name, Text, IsDefault, CreatedAtUtc) VALUES (3, '💰 Nhắc thanh toán theo tiến độ', " +
                    "'" + ZaloDefaults.OldDefaultTexts[2].Replace("'", "''") + "', 1, '" + now + "');");
                TestDbHelper.Exec(conn,
                    "INSERT INTO ReminderTemplates (Id, Name, Text, IsDefault, CreatedAtUtc) VALUES (4, '🌟 Mẫu riêng của xưởng', " +
                    "'🌟 Tin riêng của xưởng, không đụng vào.', 0, '" + now + "');");
            }
            using var legacyDb = new AppDb(legacyPath);
            var templates = new ZaloService(legacyDb).ListTemplates();
            Assert.Equal(6, templates.Count);
            // Hàng cũ NHẬN BẰNG NAME: tên cũ giữ nguyên, text cũ được cập nhật sang chữ mới.
            Assert.Equal("⏰ [NHẮC LỊCH] Văn bản do xưởng sửa tay.",
                templates.First(t => t.Name == "⏰ Nhắc lịch đo đạc & chốt 3D").Text);
            Assert.Equal(ZaloDefaults.Templates[1].Text,
                templates.First(t => t.Name == "🚚 Báo xuất xưởng & giao hàng").Text);
            Assert.Equal(ZaloDefaults.Templates[2].Text,
                templates.First(t => t.Name == "💰 Nhắc thanh toán theo tiến độ").Text);
            Assert.Contains(templates, t => t.Name == "🌟 Mẫu riêng của xưởng");
            // Không có hàng nào mang tên mới mà không có trong seed — đổi Title sẽ sinh hàng thừa.
            Assert.DoesNotContain(templates, t => t.Name == "⏰ Nhắc lịch thi công");
        }
        finally
        {
            TestDbHelper.DeleteDbFiles(legacyPath);
        }
    }

    // ---------- Placeholder (Q-Z5) ----------

    [Fact]
    public void FillPlaceholders_FillsKnown_LeavesMissingEmpty_AndListsThem()
    {
        var filled = ZaloService.FillPlaceholders(
            "Công trình {Tên dự án} — đợt {Số đợt} ({Số tiền đợt}).",
            new Dictionary<string, string?> { ["Tên dự án"] = "Căn hộ Sunrise" });
        Assert.Equal("Công trình Căn hộ Sunrise — đợt  ().", filled.Text);
        Assert.DoesNotContain("{Tên dự án}", filled.Text, StringComparison.Ordinal);
        Assert.Contains("Số đợt", filled.MissingPlaceholders);
        Assert.Contains("Số tiền đợt", filled.MissingPlaceholders);
        Assert.False(ZaloService.ContainsUnresolvedPlaceholder("Tin đã điền xong."));
        Assert.True(ZaloService.ContainsUnresolvedPlaceholder("Tin còn {Tên dự án}."));
    }

    [Fact]
    public void ComposeFromTemplate_Template3_FillsBatch1Amount_NoHardcodedBatch2()
    {
        var projectId = SeedProject();
        SeedContract(projectId);
        var g = SeedGroup(projectId);
        var t3 = Svc().ListTemplates()[2];
        var filled = Svc().ComposeFromTemplate(_manager, g.Id, t3.Id, Today);
        // Mẫu 3 không có placeholder {Tên dự án} — chỉ kiểm đợt + số tiền điền đúng.
        Assert.Contains("Hàng nội thất đã hoàn thiện", filled.Text, StringComparison.Ordinal);
        Assert.Contains("đợt 1", filled.Text, StringComparison.Ordinal);
        Assert.Contains("48.000.000 đ", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("đợt 2", filled.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("100%", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("{", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("}", filled.Text, StringComparison.Ordinal);
        // % hoàn thiện: chưa có việc nào → thiếu dữ liệu, liệt kê để UI tô vàng.
        Assert.Contains("% hoàn thiện", filled.MissingPlaceholders);
    }

    /// <summary>STD-C3 (việc 127): seed 0-based — sau khi đợt 1 đã thu, mẫu 3 phải
    /// nhắc "đợt 2" (60%, 72.000.000 đ), không còn "đợt 1". Đánh dấu đã thu bằng SQL
    /// trực tiếp như SeedContract (ContractService thuộc R16, chưa có).</summary>
    [Fact]
    public void ComposeFromTemplate_Template3_AfterFirstPaid_FillsBatch2()
    {
        var projectId = SeedProject();
        SeedContract(projectId);
        var g = SeedGroup(projectId);
        var t3 = Svc().ListTemplates()[2];
        var first = Svc().ComposeFromTemplate(_manager, g.Id, t3.Id, Today);
        Assert.Contains("đợt 1", first.Text, StringComparison.Ordinal);
        Assert.Contains("48.000.000 đ", first.Text, StringComparison.Ordinal);
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE PaymentInstallments SET Status = 1 WHERE ContractId = 1 AND [Order] = 0;";
            cmd.ExecuteNonQuery();
        }
        var second = Svc().ComposeFromTemplate(_manager, g.Id, t3.Id, Today);
        Assert.Contains("đợt 2", second.Text, StringComparison.Ordinal);
        Assert.Contains("72.000.000 đ", second.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("đợt 1", second.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("{", second.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeFromTemplate_Template4_FillsContractSummary_ForR16()
    {
        var projectId = SeedProject();
        SeedContract(projectId);
        _ = SeedApprovedChangeOrder();
        var g = SeedGroup(projectId);
        var t4 = Svc().ListTemplates()[3];
        var filled = Svc().ComposeFromTemplate(_manager, g.Id, t4.Id, Today);
        Assert.Contains("HD-000001", filled.Text, StringComparison.Ordinal);
        Assert.Contains("120.000.000 đ", filled.Text, StringComparison.Ordinal);
        Assert.Contains("2 đợt", filled.Text, StringComparison.Ordinal);
        Assert.Contains("40% Tạm ứng", filled.Text, StringComparison.Ordinal);
        // L-09 (việc 130, vòng W1): mẫu 4 có số tiền phụ lục đã duyệt (gồm VAT).
        Assert.Contains("16.500.000 đ", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("{", filled.Text, StringComparison.Ordinal);
        Assert.Empty(filled.MissingPlaceholders);
    }

    // ---------- Việc 130, vòng W1: STD-G9 + L-09 mẫu 4 ----------

    [Fact]
    public void ComposeFromTemplate_Template4_IgnoresCancelledLatestContract()
    {
        // STD-G9: HĐ mới nhất đã Hủy thì không dùng — lấy HĐ mới nhất CHƯA HỦY.
        var projectId = SeedProject();
        SeedContract(projectId);
        SeedCancelledNewerContract(projectId);
        var g = SeedGroup(projectId);
        var t4 = Svc().ListTemplates()[3];
        var filled = Svc().ComposeFromTemplate(_manager, g.Id, t4.Id, Today);
        Assert.Contains("HD-000001", filled.Text, StringComparison.Ordinal);
        Assert.Contains("120.000.000 đ", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("HD-000002", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("200.000.000", filled.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeFromTemplate_Template4_AfterApprovedChangeOrder_ContainsAmount()
    {
        // L-09 (mục R16 tin mẫu 4): tin mẫu 4 chứa số tiền phụ lục đã duyệt
        // (đã gồm VAT, khớp ApprovedChangeOrderTotal = 15M × 1,1 = 16,5M).
        var projectId = SeedProject();
        SeedContract(projectId);
        _ = SeedApprovedChangeOrder();
        var g = SeedGroup(projectId);
        var t4 = Svc().ListTemplates()[3];
        Assert.Contains("{Số tiền phụ lục}", t4.Text, StringComparison.Ordinal);
        var filled = Svc().ComposeFromTemplate(_manager, g.Id, t4.Id, Today);
        Assert.Contains("16.500.000 đ", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("{", filled.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeFromTemplate_Template4_NoApprovedChangeOrder_AmountMissing()
    {
        // Chưa có phụ lục duyệt → placeholder thiếu dữ liệu, liệt kê để UI tô vàng.
        var projectId = SeedProject();
        SeedContract(projectId);
        var g = SeedGroup(projectId);
        var t4 = Svc().ListTemplates()[3];
        var filled = Svc().ComposeFromTemplate(_manager, g.Id, t4.Id, Today);
        Assert.Contains("Số tiền phụ lục", filled.MissingPlaceholders);
    }

    [Fact]
    public void ComposeFromTemplate_RequiresZaloManage_ThoThrows()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        var t3 = Svc().ListTemplates()[2];
        Assert.Throws<RuleException>(() => Svc().ComposeFromTemplate(_tho, g.Id, t3.Id, Today));
    }

    // ---------- Mẫu 5 báo cáo cuối ngày (Q-T3) + R6 ----------

    [Fact]
    public void ComposeEndOfDayReport_FillsFiveItems_FromTodayData()
    {
        var today = Today;
        var projectId = SeedProject();
        SeedTask(projectId, "TT-000001", "Lắp tủ bếp", WorkTaskStatus.HoanThanh, today,
            today.ToDateTime(new TimeOnly(10, 0)));
        SeedTask(projectId, "TT-000002", "Lắp cửa phòng ngủ", WorkTaskStatus.Moi, today.AddDays(1), null);
        SeedTask(projectId, "TT-000003", "Sơn tường phòng khách", WorkTaskStatus.DangLam, today.AddDays(-1), null);
        var g = SeedGroup(projectId);
        var filled = Svc().ComposeEndOfDayReport(_manager, g.Id, today);
        Assert.Contains("1. Công trình: Căn hộ Sunrise", filled.Text, StringComparison.Ordinal);
        Assert.Contains("Lắp tủ bếp", filled.Text, StringComparison.Ordinal);
        Assert.Contains("Lắp cửa phòng ngủ", filled.Text, StringComparison.Ordinal);
        Assert.Contains("5. Đánh giá tiến độ: Trễ hạn", filled.Text, StringComparison.Ordinal);
        // Mục 4 để trống cho người dùng điền tay → liệt kê thiếu để UI tô vàng.
        Assert.Contains("Vướng mắc / Tồn đọng & Giải pháp xử lý", filled.MissingPlaceholders);
        Assert.DoesNotContain("{", filled.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeEndOfDayReport_NoTasks_OnTrack_AndMissingItemsListed()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        var filled = Svc().ComposeEndOfDayReport(_manager, g.Id, Today);
        Assert.Contains("5. Đánh giá tiến độ: Đúng hạn", filled.Text, StringComparison.Ordinal);
        Assert.Contains("Khối lượng hoàn thành hôm nay", filled.MissingPlaceholders);
        Assert.Contains("Kế hoạch ngày mai", filled.MissingPlaceholders);
        Assert.DoesNotContain("{", filled.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeEndOfDayReport_DueSoonButNotOverdue_RiskOfDelay()
    {
        var today = Today;
        var projectId = SeedProject();
        SeedTask(projectId, "TT-000001", "Lắp kệ TV", WorkTaskStatus.DangLam, today, null);
        var g = SeedGroup(projectId);
        var filled = Svc().ComposeEndOfDayReport(_manager, g.Id, today);
        Assert.Contains("5. Đánh giá tiến độ: Nguy cơ trễ", filled.Text, StringComparison.Ordinal);
    }

    // ---------- Vòng F (việc 129, (c)): đếm việc hoàn thành trong ngày theo giờ VN ----------

    // Mốc biên VN (mẫu STD-N4 việc 128): 17:00 UTC 31/12/2026 = 00:00 VN 01/01/2027;
    // 23:59 UTC 31/12 = 06:59 VN 01/01; 16:59 UTC 31/12 = 23:59 VN 31/12.
    // date(CompletedAtUtc) UTC cũ xếp cả 3 mốc vào 31/12; cắt theo giờ VN thì
    // 2 mốc đầu thuộc 01/01, chỉ mốc 16:59 ở lại 31/12.

    [Fact]
    public void ComposeEndOfDayReport_CompletedToday_CutByVietnamDate()
    {
        var today = new DateOnly(2027, 1, 1);
        var projectId = SeedProject();
        SeedTask(projectId, "TT-000001", "Lắp tủ bếp nửa đêm VN", WorkTaskStatus.HoanThanh, today,
            new DateTime(2026, 12, 31, 17, 0, 0, DateTimeKind.Utc));
        SeedTask(projectId, "TT-000002", "Lắp kệ sáng sớm VN", WorkTaskStatus.HoanThanh, today,
            new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc));
        SeedTask(projectId, "TT-000003", "Sơn tường đêm trước VN", WorkTaskStatus.HoanThanh, today,
            new DateTime(2026, 12, 31, 16, 59, 0, DateTimeKind.Utc));
        var g = SeedGroup(projectId);
        var filled = Svc().ComposeEndOfDayReport(_manager, g.Id, today);
        Assert.Contains("Lắp tủ bếp nửa đêm VN", filled.Text, StringComparison.Ordinal);
        Assert.Contains("Lắp kệ sáng sớm VN", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Sơn tường đêm trước VN", filled.Text, StringComparison.Ordinal);

        // Chiều ngược: ngày 31/12 VN chỉ có việc hoàn thành 23:59 VN 31/12.
        var dec31 = new DateOnly(2026, 12, 31);
        var filledDec = Svc().ComposeEndOfDayReport(_manager, g.Id, dec31);
        Assert.Contains("Sơn tường đêm trước VN", filledDec.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Lắp tủ bếp nửa đêm VN", filledDec.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Lắp kệ sáng sớm VN", filledDec.Text, StringComparison.Ordinal);
    }

    // ---------- STD-N2 (việc 128, vòng C-S16): đọc Zalo yêu cầu quyền zalo.manage
    // (§1.3-A2, đúng doc comment đầu class ZaloService). ----------

    [Fact]
    public void ReadMethods_RequireZaloManage_ThoThrows()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        var m = Svc().AddMember(_manager, g.Id, "Anh Sale", ZaloMemberRole.Sales, "");
        var draft = Svc().SaveDraft(_manager, g.Id, "Tin", ZaloMessageKind.Manual);
        var template = Svc().ListTemplates()[0];
        Assert.Throws<RuleException>(() => Svc().ListGroups(_tho));
        Assert.Throws<RuleException>(() => Svc().GetGroup(_tho, g.Id));
        Assert.Throws<RuleException>(() => Svc().ListMembers(_tho, g.Id));
        Assert.Throws<RuleException>(() => Svc().ListMessages(_tho, g.Id));
        Assert.Throws<RuleException>(() => Svc().ListTemplates(_tho));
        Assert.Throws<RuleException>(() => Svc().GetTemplate(_tho, template.Id));
        // Dữ liệu vẫn còn nguyên sau các lần đọc bị chặn (không xóa/sửa gì).
        Assert.Equal(m.Id, Svc().ListMembers(g.Id)[0].Id);
        Assert.Equal(draft.Id, Svc().ListMessages(g.Id)[0].Id);
    }

    [Fact]
    public void ReadMethods_ManagerCanRead()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        Assert.Single(Svc().ListGroups(_manager));
        Assert.NotNull(Svc().GetGroup(_manager, g.Id));
        Assert.Empty(Svc().ListMembers(_manager, g.Id));
        Assert.Empty(Svc().ListMessages(_manager, g.Id));
        Assert.Equal(5, Svc().ListTemplates(_manager).Count);
        Assert.NotNull(Svc().GetTemplate(_manager, Svc().ListTemplates()[0].Id));
    }

    // ---------- STD-N3 (việc 128, vòng C-S16): Gantt lỗi → nhãn KHÔNG được
    // khẳng định "Đúng hạn" — phải nói rõ chưa xác định được tiến độ. ----------

    [Fact]
    public void EndOfDayProgressLabel_GanttFails_ReturnsUnknown_NotOnTrack()
    {
        // Dự án không tồn tại → GanttService.GetGantt ném RuleException.
        var label = Svc().EndOfDayProgressLabel(999999, Today);
        Assert.Equal("Chưa xác định được tiến độ", label);
    }

    // ---------- Không gửi tin còn {...} ----------

    [Fact]
    public void MarkSent_RefusesMessageWithUnresolvedPlaceholder()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        var draft = Svc().SaveDraft(_manager, g.Id, "Công trình {Tên dự án} — đợt {Số đợt}.",
            ZaloMessageKind.Template);
        Assert.Throws<RuleException>(() => Svc().MarkSent(_manager, draft.Id));
        Assert.Equal(ZaloMessageState.Draft, Svc().ListMessages(g.Id)[0].State);
    }

    [Fact]
    public void MarkSent_FilledDraft_BecomesSent()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        var draft = Svc().SaveDraft(_manager, g.Id, "Công trình Căn hộ Sunrise — đợt 1.",
            ZaloMessageKind.Template);
        var sent = Svc().MarkSent(_manager, draft.Id);
        Assert.Equal(ZaloMessageState.Sent, sent.State);
    }

    [Fact]
    public void SaveDraft_RequiresZaloManage_ThoThrows()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        Assert.Throws<RuleException>(() =>
            Svc().SaveDraft(_tho, g.Id, "Tin", ZaloMessageKind.Manual));
    }

    // ---------- Phân quyền thành viên (Q-Z4 / quyết việc 103 (2)) ----------

    [Fact]
    public void SelectableRoles_ExcludesDesigner3D_IncludesManager()
    {
        var roles = ZaloService.SelectableRoles();
        Assert.DoesNotContain(ZaloMemberRole.Designer3D, roles);
        Assert.Contains(ZaloMemberRole.Manager, roles);
        Assert.Contains(ZaloMemberRole.Sales, roles);
        Assert.Contains(ZaloMemberRole.ProductionSupervisor, roles);
        Assert.Contains(ZaloMemberRole.Construction, roles);
        Assert.Contains(ZaloMemberRole.Customer, roles);
        Assert.Equal("Quản lý", ZaloMemberRoleNames.NameOf(ZaloMemberRole.Manager));
    }

    [Fact]
    public void MapAppRole_MapsSystemRolesToZaloRoles()
    {
        Assert.Equal(ZaloMemberRole.Manager, ZaloService.MapAppRole(Role.QuanLy));
        Assert.Equal(ZaloMemberRole.Sales, ZaloService.MapAppRole(Role.Sale));
        Assert.Equal(ZaloMemberRole.ProductionSupervisor, ZaloService.MapAppRole(Role.GiamSat));
        Assert.Equal(ZaloMemberRole.Construction, ZaloService.MapAppRole(Role.Tho));
        Assert.Null(ZaloService.MapAppRole(Role.ThuKho));
    }

    [Fact]
    public void RoleFromDisplayName_MapsTicketNames()
    {
        Assert.Equal(ZaloMemberRole.Sales, ZaloService.RoleFromDisplayName("Kinh doanh"));
        Assert.Equal(ZaloMemberRole.ProductionSupervisor, ZaloService.RoleFromDisplayName("Giám sát SX"));
        Assert.Equal(ZaloMemberRole.Construction, ZaloService.RoleFromDisplayName("Thi công"));
        Assert.Equal(ZaloMemberRole.Customer, ZaloService.RoleFromDisplayName("Khách hàng"));
        Assert.Equal(ZaloMemberRole.Manager, ZaloService.RoleFromDisplayName("Quản lý"));
        Assert.Equal(ZaloMemberRole.Designer3D, ZaloService.RoleFromDisplayName("Thiết kế 3D"));
        Assert.Null(ZaloService.RoleFromDisplayName("Không có"));
    }

    [Fact]
    public void AddMember_Designer3D_Throws_StoredDesigner3DValueStillReadable()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        Assert.Throws<RuleException>(() =>
            Svc().AddMember(_manager, g.Id, "Chị KTS", ZaloMemberRole.Designer3D, ""));
        // Giá trị đã lưu từ trước vẫn đọc được (giữ giá trị, chỉ ẩn khỏi danh sách chọn).
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO ZaloGroupMembers (GroupId, Name, Role, Phone) VALUES ($g, 'Chị KTS cũ', 2, '');";
        cmd.Parameters.AddWithValue("$g", g.Id);
        cmd.ExecuteNonQuery();
        var members = Svc().ListMembers(g.Id);
        Assert.Single(members);
        Assert.Equal(ZaloMemberRole.Designer3D, members[0].Role);
        Assert.Equal("Thiết kế 3D", ZaloMemberRoleNames.NameOf(members[0].Role));
    }

    [Fact]
    public void AddMember_Customer_IsReadOnlyMember()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        var m = Svc().AddMember(_manager, g.Id, "Nguyễn Văn A", ZaloMemberRole.Customer, "0900000001");
        Assert.Equal(ZaloMemberRole.Customer, m.Role);
        // Khách hàng chỉ xem, không sửa: service không có sửa thành viên — xóa cần zalo.manage,
        // và view ẩn nút sửa/xóa với hàng Khách hàng (kiểm ở R14UiChecks).
        Assert.Single(Svc().ListMembers(g.Id));
    }

    [Fact]
    public void RemoveMember_RequiresZaloManage_ThoThrows()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        var m = Svc().AddMember(_manager, g.Id, "Anh Thợ", ZaloMemberRole.Construction, "");
        Assert.Throws<RuleException>(() => Svc().RemoveMember(_tho, m.Id));
        Svc().RemoveMember(_manager, m.Id);
        Assert.Empty(Svc().ListMembers(g.Id));
    }

    // ---------- STD-N8 (việc 128, vòng MIG): nhận diện mẫu bằng Slug ổn định,
    // không bằng tên — Admin đổi tên mẫu thì logic soạn tin vẫn đúng. ----------

    private void RenameTemplate(int index, string newName)
    {
        var t = Svc().ListTemplates()[index];
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE ReminderTemplates SET Name = $n WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$n", newName);
        cmd.Parameters.AddWithValue("$id", t.Id);
        cmd.ExecuteNonQuery();
    }

    [Fact]
    public void Templates_HaveStableSlugs_SeededInOrder()
    {
        var slugs = Svc().ListTemplates().Select(t => t.Slug).ToList();
        Assert.Equal(new[]
        {
            "nhac-lich-do-dac", "bao-xuat-xuong", "nhac-thanh-toan", "tom-tat-hop-dong", "bao-cao-cuoi-ngay",
        }, slugs);
        Assert.Equal(5, slugs.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void ComposeFromTemplate_Template3_Renamed_StillPaymentReminder()
    {
        var projectId = SeedProject();
        SeedContract(projectId);
        var g = SeedGroup(projectId);
        RenameTemplate(2, "💰 Nhắc thu tiền (đổi tên)");
        var t3 = Svc().ListTemplates()[2];
        Assert.Equal("nhac-thanh-toan", t3.Slug);
        var filled = Svc().ComposeFromTemplate(_manager, g.Id, t3.Id, Today);
        Assert.Contains("đợt 1", filled.Text, StringComparison.Ordinal);
        Assert.Contains("48.000.000 đ", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("đợt 2", filled.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("{", filled.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeFromTemplate_Template4_Renamed_StillContractSummary()
    {
        var projectId = SeedProject();
        SeedContract(projectId);
        var g = SeedGroup(projectId);
        RenameTemplate(3, "📄 Tóm tắt HĐ (đổi tên)");
        var t4 = Svc().ListTemplates()[3];
        Assert.Equal("tom-tat-hop-dong", t4.Slug);
        var filled = Svc().ComposeFromTemplate(_manager, g.Id, t4.Id, Today);
        Assert.Contains("HD-000001", filled.Text, StringComparison.Ordinal);
        Assert.Contains("120.000.000 đ", filled.Text, StringComparison.Ordinal);
        Assert.Contains("2 đợt", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("{", filled.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeEndOfDayReport_RenamedTemplate5_StillFound()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        RenameTemplate(4, "📋 Báo cáo ngày (đổi tên)");
        var t5 = Svc().ListTemplates()[4];
        Assert.Equal("bao-cao-cuoi-ngay", t5.Slug);
        var filled = Svc().ComposeEndOfDayReport(_manager, g.Id, Today);
        Assert.Contains("1. Công trình: Căn hộ Sunrise", filled.Text, StringComparison.Ordinal);
        Assert.Contains("5. Đánh giá tiến độ: Đúng hạn", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("{", filled.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeChangeOrderApprovedMessage_RenamedTemplate4_StillFound()
    {
        var projectId = SeedProject();
        SeedContract(projectId);
        SeedGroup(projectId);
        RenameTemplate(3, "📄 Tóm tắt HĐ (đổi tên)");
        var now = DateTime.UtcNow.ToString("o");
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "INSERT INTO ChangeOrders (ContractId, Code, Title, Amount, VatRate, Status, RejectReason, CreatedAtUtc, ApprovedAtUtc) " +
                "VALUES (1, 'PL-000001', 'Phát sinh thêm tủ áo', 15000000, 10, 2, '', $now, $now);";
            cmd.Parameters.AddWithValue("$now", now);
            cmd.ExecuteNonQuery();
        }
        var coId = TestDbHelper.ScalarLong(_db.Conn, "SELECT Id FROM ChangeOrders WHERE Code = 'PL-000001';");
        var filled = new ContractService(_db).ComposeChangeOrderApprovedMessage(_manager, coId, Today);
        Assert.Contains("HD-000001", filled.Text, StringComparison.Ordinal);
        Assert.Contains("120.000.000 đ", filled.Text, StringComparison.Ordinal);
        Assert.Contains("2 đợt", filled.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("{", filled.Text, StringComparison.Ordinal);
    }

    // ---------- SPEC-N7 (việc 129, vòng C-S16): tìm kiếm chat + lọc thành viên +
    // toggle quét theo nhóm + bổ sung (b) R6 dùng ComposeEndOfDayReport.
    // Test khóa viết TRƯỚC code (đỏ): các API mới chưa tồn tại nên build đỏ. ----------

    private long InsertProject2(string code, string name)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer, Address, Status) " +
            "VALUES ($c, $n, 'KH', 'Số 1 đường Mẫu', 'Đang làm'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$c", code);
        cmd.Parameters.AddWithValue("$n", name);
        return (long)cmd.ExecuteScalar()!;
    }

    [Fact]
    public void FilterMessages_ByContentOrSender_CaseInsensitive_EmptyQueryReturnsAll()
    {
        var messages = new[]
        {
            new ZaloMessage { Sender = "Anh Sale", Text = "Lắp tủ bếp xong rồi, mai nghiệm thu." },
            new ZaloMessage { Sender = "Chị Thu", Text = "Chuyển khoản đợt 1 nhé." },
        };
        Assert.Single(ZaloService.FilterMessages(messages, "tủ bếp"));
        Assert.Single(ZaloService.FilterMessages(messages, "TỦ BẾP"));
        Assert.Single(ZaloService.FilterMessages(messages, "anh sale"));
        Assert.Equal(2, ZaloService.FilterMessages(messages, "").Count);
        Assert.Equal(2, ZaloService.FilterMessages(messages, null).Count);
        Assert.Empty(ZaloService.FilterMessages(messages, "zzz không khớp"));
    }

    [Fact]
    public void FilterMembers_ByName_CaseInsensitive_EmptyQueryReturnsAll()
    {
        var members = new[]
        {
            new ZaloGroupMember { Name = "Anh Sale", Role = ZaloMemberRole.Sales },
            new ZaloGroupMember { Name = "Nguyễn Văn A", Role = ZaloMemberRole.Customer },
        };
        Assert.Single(ZaloService.FilterMembers(members, "sale"));
        Assert.Single(ZaloService.FilterMembers(members, "NGUYỄN"));
        Assert.Equal(2, ZaloService.FilterMembers(members, "").Count);
        Assert.Empty(ZaloService.FilterMembers(members, "zzz không khớp"));
    }

    [Fact]
    public void SetIncludeInScan_DefaultOn_ToggleOffAndOn_UnknownGroupThrows_ThoThrows()
    {
        var projectId = SeedProject();
        var g = SeedGroup(projectId);
        Assert.True(g.IncludeInScan);
        Svc().SetIncludeInScan(_manager, g.Id, false);
        Assert.False(Svc().GetGroup(g.Id)!.IncludeInScan);
        Svc().SetIncludeInScan(_manager, g.Id, true);
        Assert.True(Svc().GetGroup(g.Id)!.IncludeInScan);
        Assert.Throws<RuleException>(() => Svc().SetIncludeInScan(_manager, 999999, false));
        Assert.Throws<RuleException>(() => Svc().SetIncludeInScan(_tho, g.Id, false));
        // Nhóm không tồn tại thì không sửa gì — nhóm thật vẫn BẬT sau các lần lỗi.
        Assert.True(Svc().GetGroup(g.Id)!.IncludeInScan);
    }

    [Fact]
    public void ScanExcludedProjectIds_OnlyProjectsWithAllGroupsOff()
    {
        var offId = InsertProject2("DA-R129-OFF", "CT tắt quét");
        var onId = InsertProject2("DA-R129-ON", "CT bật quét");
        var noneId = InsertProject2("DA-R129-NONE", "CT chưa có nhóm");
        var gOff = SeedGroup(offId);
        var gOn = SeedGroup(onId);
        Svc().SetIncludeInScan(_manager, gOff.Id, false);
        var excluded = Svc().ScanExcludedProjectIds();
        Assert.Contains(offId, excluded);
        Assert.DoesNotContain(onId, excluded);
        Assert.DoesNotContain(noneId, excluded);
        // Bật lại thì dự án ra khỏi danh sách loại.
        Svc().SetIncludeInScan(_manager, gOff.Id, true);
        Assert.DoesNotContain(offId, Svc().ScanExcludedProjectIds());
    }

    [Fact]
    public void Engine_SkipsOverdueTask_OfExcludedProject_R1()
    {
        var localToday = DateOnly.FromDateTime(DateTime.Now);
        var offId = InsertProject2("DA-R129-OFF", "CT tắt quét");
        var onId = InsertProject2("DA-R129-ON", "CT bật quét");
        var gOff = SeedGroup(offId);
        SeedGroup(onId);
        Svc().SetIncludeInScan(_manager, gOff.Id, false);
        SeedTask(offId, "TT-R129-A", "Việc quá hạn nhóm tắt", WorkTaskStatus.Moi,
            localToday.AddDays(-2), null);
        SeedTask(onId, "TT-R129-B", "Việc quá hạn nhóm bật", WorkTaskStatus.Moi,
            localToday.AddDays(-2), null);
        // SeedTask gán AssigneeId = 1 (Quản lý) — chuyển người làm sang Thợ để R1
        // nhắc cả 2 người nhận (người làm + Quản lý) như test R8.
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE Tasks SET AssigneeId = $u WHERE Code IN ('TT-R129-A', 'TT-R129-B');";
            cmd.Parameters.AddWithValue("$u", _tho.Id);
            cmd.ExecuteNonQuery();
        }
        var clock = DateTime.Today.AddHours(7);
        var engine = new NotificationEngine(_db, new TaskService(_db),
            new NotificationService(_db), () => clock);
        // Chỉ việc của dự án còn bật được nhắc: 2 thông báo (người làm + Quản lý).
        Assert.Equal(2, engine.Run());
        var titles = new NotificationService(_db).ListUnread(_manager.Id)
            .Select(n => n.Title).ToList();
        Assert.Contains(titles, t => t.Contains("TT-R129-B", StringComparison.Ordinal));
        Assert.DoesNotContain(titles, t => t.Contains("TT-R129-A", StringComparison.Ordinal));
        // Bật lại nhóm đã tắt → lần quét sau nhắc việc của nó (không mất nhắc vĩnh viễn).
        Svc().SetIncludeInScan(_manager, gOff.Id, true);
        Assert.Equal(2, engine.Run());
        titles = new NotificationService(_db).ListUnread(_manager.Id).Select(n => n.Title).ToList();
        Assert.Contains(titles, t => t.Contains("TT-R129-A", StringComparison.Ordinal));
    }

    [Fact]
    public void Engine_R6_DoesNotFire_WhenAllGroupsExcluded()
    {
        var projectId = InsertProject2("DA-R129-OFF", "CT tắt quét");
        var g = SeedGroup(projectId);
        Svc().SetIncludeInScan(_manager, g.Id, false);
        var clock = DateTime.Today.AddHours(17).AddMinutes(30);
        var engine = new NotificationEngine(_db, new TaskService(_db),
            new NotificationService(_db), () => clock);
        Assert.Equal(0, engine.Run());
        Assert.False(engine.EveningReminderFired);
    }

    [Fact]
    public void Engine_R6_Fires_WhenAGroupIncluded()
    {
        var projectId = InsertProject2("DA-R129-ON", "CT bật quét");
        SeedGroup(projectId);
        var clock = DateTime.Today.AddHours(17).AddMinutes(30);
        var engine = new NotificationEngine(_db, new TaskService(_db),
            new NotificationService(_db), () => clock);
        Assert.Equal(1, engine.Run());
        Assert.True(engine.EveningReminderFired);
    }

    /// <summary>Bổ sung (b): đường R6 cũ Compose(template5) để trống mục 2/3/5
    /// ("___"), đường mới ComposeEndOfDayReport điền đủ từ dữ liệu hôm nay —
    /// test này khóa sự khác nhau đó ở tầng service (view chỉ đổi đường gọi).</summary>
    [Fact]
    public void ComposeEndOfDayReport_FillsItems_Template5ComposeLeavesThemBlank()
    {
        var today = Today;
        var projectId = SeedProject();
        SeedTask(projectId, "TT-000001", "Lắp tủ bếp", WorkTaskStatus.HoanThanh, today,
            today.ToDateTime(new TimeOnly(10, 0)));
        SeedTask(projectId, "TT-000002", "Lắp cửa phòng ngủ", WorkTaskStatus.Moi, today.AddDays(1), null);
        var g = SeedGroup(projectId);
        var t5 = Svc().ListTemplates()[4];
        var oldPath = Svc().ComposeFromTemplate(_manager, g.Id, t5.Id, today);
        Assert.Contains("Khối lượng hoàn thành hôm nay", oldPath.MissingPlaceholders);
        Assert.Contains("Kế hoạch ngày mai", oldPath.MissingPlaceholders);
        Assert.Contains("Đánh giá tiến độ", oldPath.MissingPlaceholders);
        var newPath = Svc().ComposeEndOfDayReport(_manager, g.Id, today);
        Assert.Contains("Lắp tủ bếp", newPath.Text, StringComparison.Ordinal);
        Assert.Contains("Lắp cửa phòng ngủ", newPath.Text, StringComparison.Ordinal);
        // Việc đến hạn ngày mai, chưa xong → "Nguy cơ trễ" (không phải "Đúng hạn").
        Assert.Contains("5. Đánh giá tiến độ: Nguy cơ trễ", newPath.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Khối lượng hoàn thành hôm nay", newPath.MissingPlaceholders);
        Assert.DoesNotContain("Kế hoạch ngày mai", newPath.MissingPlaceholders);
    }
}
