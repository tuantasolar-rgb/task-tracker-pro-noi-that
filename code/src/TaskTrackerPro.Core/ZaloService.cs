using System.Text.RegularExpressions;

namespace TaskTrackerPro.Core;

/// <summary>Tin đã điền placeholder: Text không còn <c>{...}</c> (thiếu dữ liệu → ""),
/// MissingPlaceholders liệt kê các placeholder thiếu dữ liệu để UI tô vàng.
/// Segments giữ từng đoạn (Text, IsMissing) để view tô vàng đúng chỗ trống.</summary>
public sealed record FilledMessage(string Text, IReadOnlyList<string> MissingPlaceholders,
    IReadOnlyList<(string Text, bool IsMissing)> Segments);

/// <summary>
/// R14 — S16 Zalo Hub (spec V2.1 §C-S16, kế hoạch §2.17): tầng MIỄN PHÍ — soạn +
/// sao chép tay, KHÔNG tự gửi, KHÔNG tự tạo nhóm khi ký HĐ (K8), không OA/ZNS (R20),
/// không chuỗi 5 bước (R21). Mọi thao tác ghi kiểm quyền <c>zalo.manage</c> ở tầng
/// service (§1.3-A2); đọc cũng cần quyền này (màn S16 chỉ hiện với quyền đó).
/// Tên nhóm chuẩn Q-Z3, 5 mẫu Q-Z5, placeholder bắt buộc, mẫu 5 cuối ngày Q-T3,
/// phân quyền thành viên Q-Z4 (quyết việc 103 (2)).
/// </summary>
public sealed class ZaloService
{
    private static readonly Regex PlaceholderPattern = new(@"\{([^{}]+)\}", RegexOptions.Compiled);
    private static readonly Regex StandardNamePattern = new(@"^\[CT-\d{4}\] .+ - ", RegexOptions.Compiled);

    private readonly AppDb _db;

    public ZaloService(AppDb db) => _db = db;

    // ---------- Tên nhóm chuẩn (Q-Z3) ----------

    /// <summary>Tên chuẩn <c>[CT-yyyy] Tên dự án - Tên khách hàng</c> (yyyy = năm hiện tại).
    /// Chưa có tên KH thì để trống phần sau dấu "–" + nhắc vàng (xem
    /// <see cref="MissingCustomerWarning"/>).</summary>
    public static string StandardGroupName(string projectName, string customerName, int year) =>
        $"[CT-{year}] {(projectName ?? "").Trim()} - {(customerName ?? "").Trim()}";

    public static bool IsStandardName(string? name) =>
        name is not null && StandardNamePattern.IsMatch(name);

    /// <summary>Nhóm cũ không đúng chuẩn → hiện nút [Đổi tên] (view).</summary>
    public static bool NeedsRename(string? name) => !IsStandardName(name);

    /// <summary>Nhắc vàng khi chưa có tên KH; null khi đã có.</summary>
    public static string? MissingCustomerWarning(string? customerName) =>
        string.IsNullOrWhiteSpace(customerName)
            ? "Chưa có tên khách hàng — nhập tên KH để đặt tên nhóm đúng quy chuẩn."
            : null;

    // ---------- Phân quyền thành viên (Q-Z4 / quyết việc 103 (2)) ----------

    /// <summary>Danh sách chọn khi thêm thành viên: mọi vai trò TRỪ Designer3D
    /// (giữ giá trị đã lưu nhưng ẩn khỏi danh sách chọn).</summary>
    public static IReadOnlyList<ZaloMemberRole> SelectableRoles() =>
        Enum.GetValues<ZaloMemberRole>().Where(r => r != ZaloMemberRole.Designer3D).ToList();

    /// <summary>Map vai trò hệ thống → vai trò thành viên nhóm Zalo. Thủ kho không có
    /// vai trò tương ứng trong nhóm Zalo → null.</summary>
    public static ZaloMemberRole? MapAppRole(Role role) => role switch
    {
        Role.QuanLy => ZaloMemberRole.Manager,
        Role.Sale => ZaloMemberRole.Sales,
        Role.GiamSat => ZaloMemberRole.ProductionSupervisor,
        Role.Tho => ZaloMemberRole.Construction,
        _ => null,
    };

    /// <summary>Map tên hiển thị (chữ ticket) → vai trò Zalo. "Thiết kế 3D" vẫn map được
    /// để đọc giá trị đã lưu; danh sách chọn dùng <see cref="SelectableRoles"/>.</summary>
    public static ZaloMemberRole? RoleFromDisplayName(string? name) => (name ?? "").Trim() switch
    {
        "Quản lý" => ZaloMemberRole.Manager,
        "Kinh doanh" => ZaloMemberRole.Sales,
        "Giám sát SX" => ZaloMemberRole.ProductionSupervisor,
        "Thi công" => ZaloMemberRole.Construction,
        "Khách hàng" => ZaloMemberRole.Customer,
        "Thiết kế 3D" => ZaloMemberRole.Designer3D,
        _ => null,
    };

    // ---------- Placeholder (Q-Z5) ----------

    /// <summary>Tin còn chứa <c>{...}</c> → chưa được gửi (chặn ở service + UI).</summary>
    public static bool ContainsUnresolvedPlaceholder(string? text) =>
        text is not null && PlaceholderPattern.IsMatch(text);

    /// <summary>Điền placeholder từ dữ liệu: có dữ liệu → thay giá trị; thiếu dữ liệu →
    /// để trống + ghi vào MissingPlaceholders để UI tô vàng. Không bao giờ để lại
    /// <c>{...}</c> trong Text trả về.</summary>
    public static FilledMessage FillPlaceholders(string templateText,
        IReadOnlyDictionary<string, string?> values)
    {
        var missing = new List<string>();
        var segments = new List<(string Text, bool IsMissing)>();
        var sb = new System.Text.StringBuilder();
        var last = 0;
        foreach (Match m in PlaceholderPattern.Matches(templateText ?? ""))
        {
            if (m.Index > last)
            {
                var lit = (templateText ?? "")[last..m.Index];
                sb.Append(lit);
                segments.Add((lit, false));
            }
            var key = m.Groups[1].Value.Trim();
            if (values.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v))
            {
                sb.Append(v);
                segments.Add((v, false));
            }
            else
            {
                if (!missing.Contains(key, StringComparer.Ordinal)) missing.Add(key);
                segments.Add(("___", true));
            }
            last = m.Index + m.Length;
        }
        var tail = (templateText ?? "")[last..];
        sb.Append(tail);
        segments.Add((tail, false));
        return new FilledMessage(sb.ToString(), missing, segments);
    }

    // ---------- Nhóm ----------

    /// <summary>Đọc nhóm — yêu cầu quyền <c>zalo.manage</c> (STD-N2, §1.3-A2:
    /// đọc cũng cần quyền này, như doc comment đầu class). Bản không actor
    /// chỉ dùng nội bộ từ luồng đã kiểm quyền (ghi/soạn trong class này và
    /// <c>ContractService.ComposeChangeOrderApprovedMessage</c> — quyền đã
    /// kiểm ở <c>ComposeFromTemplate</c> cuối cùng luồng đó).</summary>
    public List<ZaloGroup> ListGroups(User actor)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        return ListGroups();
    }

    public List<ZaloGroup> ListGroups()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, ProjectId, Name, CustomerName, CustomerPhone, IncludeInScan, CreatedAtUtc, CreatedById " +
            "FROM ZaloGroups ORDER BY Id;";
        using var r = cmd.ExecuteReader();
        var list = new List<ZaloGroup>();
        while (r.Read()) list.Add(ReadGroup(r));
        return list;
    }

    /// <summary>Đọc 1 nhóm — yêu cầu quyền <c>zalo.manage</c> (STD-N2, §1.3-A2).
    /// Bản không actor chỉ dùng nội bộ từ luồng đã kiểm quyền.</summary>
    public ZaloGroup? GetGroup(User actor, long id)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        return GetGroup(id);
    }

    public ZaloGroup? GetGroup(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, ProjectId, Name, CustomerName, CustomerPhone, IncludeInScan, CreatedAtUtc, CreatedById " +
            "FROM ZaloGroups WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadGroup(r) : null;
    }

    /// <summary>Tạo tay nhóm (K8 — không tự tạo khi ký HĐ). Tên để trống thì tự điền tên
    /// chuẩn từ dự án; tên KH lấy từ tham số, trống thì lấy từ dự án.
    /// Việc 130, vòng W1 (STD-G8): 1 dự án → tối đa 1 nhóm — tạo nhóm thứ 2
    /// cùng dự án thì ném lỗi (nhóm soạn tin luôn là nhóm duy nhất đó).</summary>
    public ZaloGroup CreateGroup(User actor, long projectId, string name, string customerName, string customerPhone)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        var project = new TaskService(_db).GetProject(projectId)
            ?? throw new RuleException("Dự án không tồn tại.");
        using (var exists = _db.Conn.CreateCommand())
        {
            exists.CommandText = "SELECT COUNT(*) FROM ZaloGroups WHERE ProjectId = $p;";
            exists.Parameters.AddWithValue("$p", projectId);
            if ((long)exists.ExecuteScalar()! > 0)
                throw new RuleException("Dự án này đã có nhóm Zalo — 1 dự án chỉ có tối đa 1 nhóm.");
        }
        var customer = string.IsNullOrWhiteSpace(customerName) ? project.Customer : customerName.Trim();
        name = (name ?? "").Trim();
        if (name.Length == 0)
            name = StandardGroupName(project.Name, customer, DateTime.Now.Year);
        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = "INSERT INTO ZaloGroups (ProjectId, Name, CustomerName, CustomerPhone, IncludeInScan, CreatedAtUtc, CreatedById) " +
            "VALUES ($p, $n, $c, $ph, 1, $now, $by); SELECT last_insert_rowid();";
        ins.Parameters.AddWithValue("$p", projectId);
        ins.Parameters.AddWithValue("$n", name);
        ins.Parameters.AddWithValue("$c", customer);
        ins.Parameters.AddWithValue("$ph", (customerPhone ?? "").Trim());
        ins.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        ins.Parameters.AddWithValue("$by", actor.Id);
        var id = (long)ins.ExecuteScalar()!;
        return GetGroup(id)!;
    }

    /// <summary>Đổi tên nhóm cũ không đúng chuẩn: chỉ sửa cột Name — thành viên + tin
    /// nhắn giữ nguyên (cùng GroupId).</summary>
    public ZaloGroup RenameGroup(User actor, long groupId, string newName)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        newName = (newName ?? "").Trim();
        if (newName.Length == 0) throw new RuleException("Tên nhóm không được để trống.");
        _ = GetGroup(groupId) ?? throw new RuleException("Nhóm Zalo không tồn tại.");
        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE ZaloGroups SET Name = $n WHERE Id = $id;";
        upd.Parameters.AddWithValue("$n", newName);
        upd.Parameters.AddWithValue("$id", groupId);
        upd.ExecuteNonQuery();
        return GetGroup(groupId)!;
    }

    // ---------- SPEC-N7 (việc 129, vòng C-S16): tìm kiếm/lọc + toggle quét theo nhóm ----------

    /// <summary>Bật/tắt "Đưa nhóm vào Quét &amp; Nhắc" của 1 nhóm (port V2-15,
    /// quyết Giám đốc: theo từng nhóm, mặc định BẬT). Nhóm tắt thì lần quét sau
    /// bỏ qua dự án của nhóm đó (xem <see cref="ScanExcludedProjectIds"/>);
    /// tin đã soạn tay vẫn soạn/sao chép bình thường.</summary>
    public void SetIncludeInScan(User actor, long groupId, bool include)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE ZaloGroups SET IncludeInScan = $v WHERE Id = $id;";
        upd.Parameters.AddWithValue("$v", include ? 1 : 0);
        upd.Parameters.AddWithValue("$id", groupId);
        if (upd.ExecuteNonQuery() != 1) throw new RuleException("Nhóm Zalo không tồn tại.");
    }

    /// <summary>Dự án bị loại khỏi quét R1–R4/R6: có ≥1 nhóm VÀ mọi nhóm đều tắt quét.
    /// Dự án chưa có nhóm nào không bị loại (mặc định BẬT — khớp hành vi hiện tại).
    /// (STD-G8: 1 dự án → tối đa 1 nhóm nên "mọi nhóm" ở đây chỉ là nhóm duy nhất đó.)</summary>
    public HashSet<long> ScanExcludedProjectIds()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT ProjectId FROM ZaloGroups GROUP BY ProjectId HAVING SUM(IncludeInScan) = 0;";
        using var r = cmd.ExecuteReader();
        var set = new HashSet<long>();
        while (r.Read()) set.Add(r.GetInt64(0));
        return set;
    }

    /// <summary>Nhóm đầu tiên còn bật quét — R6 17:30 soạn báo cáo cho nhóm này;
    /// null khi mọi nhóm đã tắt (R6 không soạn cho nhóm nào).</summary>
    public static ZaloGroup? FirstIncludedGroup(IEnumerable<ZaloGroup> groups) =>
        groups.FirstOrDefault(g => g.IncludeInScan);

    /// <summary>Lọc tin nhắn theo chữ (nội dung hoặc tên người gửi, không phân biệt
    /// hoa/thường); ô tìm để trống thì trả toàn bộ — view dùng cho ô tìm chat S16.</summary>
    public static IReadOnlyList<ZaloMessage> FilterMessages(IEnumerable<ZaloMessage> messages, string? query)
    {
        var q = (query ?? "").Trim();
        if (q.Length == 0) return messages.ToList();
        return messages.Where(m =>
            (m.Text ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
            || (m.Sender ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>Lọc thành viên theo tên (không phân biệt hoa/thường); ô lọc để trống
    /// thì trả toàn bộ — view dùng cho ô lọc thành viên S16.</summary>
    public static IReadOnlyList<ZaloGroupMember> FilterMembers(IEnumerable<ZaloGroupMember> members, string? query)
    {
        var q = (query ?? "").Trim();
        if (q.Length == 0) return members.ToList();
        return members.Where(m => (m.Name ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    // ---------- Thành viên ----------

    /// <summary>Đọc thành viên — yêu cầu quyền <c>zalo.manage</c> (STD-N2, §1.3-A2).
    /// Bản không actor chỉ dùng nội bộ từ luồng đã kiểm quyền.</summary>
    public List<ZaloGroupMember> ListMembers(User actor, long groupId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        return ListMembers(groupId);
    }

    public List<ZaloGroupMember> ListMembers(long groupId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, GroupId, Name, Role, Phone FROM ZaloGroupMembers WHERE GroupId = $g ORDER BY Id;";
        cmd.Parameters.AddWithValue("$g", groupId);
        using var r = cmd.ExecuteReader();
        var list = new List<ZaloGroupMember>();
        while (r.Read())
        {
            list.Add(new ZaloGroupMember
            {
                Id = r.GetInt64(0),
                GroupId = r.GetInt64(1),
                Name = r.GetString(2),
                Role = (ZaloMemberRole)r.GetInt32(3),
                Phone = r.GetString(4),
            });
        }
        return list;
    }

    /// <summary>Thêm thành viên: vai trò chọn từ <see cref="SelectableRoles"/> —
    /// Designer3D không được thêm mới (chỉ giữ giá trị đã lưu). Khách hàng là vai trò
    /// ngoài hệ thống: thêm được, nhưng chỉ xem, không sửa (view ẩn nút sửa/xóa
    /// với hàng Khách hàng; service không có hàm sửa thành viên).</summary>
    public ZaloGroupMember AddMember(User actor, long groupId, string name, ZaloMemberRole role, string phone)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        name = (name ?? "").Trim();
        if (name.Length == 0) throw new RuleException("Tên thành viên không được để trống.");
        if (role == ZaloMemberRole.Designer3D)
            throw new RuleException("Vai trò Thiết kế 3D chưa có trong hệ thống — không thêm mới được.");
        _ = GetGroup(groupId) ?? throw new RuleException("Nhóm Zalo không tồn tại.");
        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = "INSERT INTO ZaloGroupMembers (GroupId, Name, Role, Phone) VALUES ($g, $n, $r, $p); SELECT last_insert_rowid();";
        ins.Parameters.AddWithValue("$g", groupId);
        ins.Parameters.AddWithValue("$n", name);
        ins.Parameters.AddWithValue("$r", (int)role);
        ins.Parameters.AddWithValue("$p", (phone ?? "").Trim());
        var id = (long)ins.ExecuteScalar()!;
        return ListMembers(groupId).First(m => m.Id == id);
    }

    public void RemoveMember(User actor, long memberId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        using var del = _db.Conn.CreateCommand();
        del.CommandText = "DELETE FROM ZaloGroupMembers WHERE Id = $id;";
        del.Parameters.AddWithValue("$id", memberId);
        if (del.ExecuteNonQuery() == 0) throw new RuleException("Thành viên không tồn tại.");
    }

    // ---------- Tin nhắn (soạn + sao chép tay, không tự gửi) ----------

    /// <summary>Đọc tin nhắn — yêu cầu quyền <c>zalo.manage</c> (STD-N2, §1.3-A2).
    /// Bản không actor chỉ dùng nội bộ từ luồng đã kiểm quyền.</summary>
    public List<ZaloMessage> ListMessages(User actor, long groupId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        return ListMessages(groupId);
    }

    public List<ZaloMessage> ListMessages(long groupId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, GroupId, Sender, Text, Kind, State, CreatedAtUtc, CreatedById " +
            "FROM ZaloMessages WHERE GroupId = $g ORDER BY Id;";
        cmd.Parameters.AddWithValue("$g", groupId);
        using var r = cmd.ExecuteReader();
        var list = new List<ZaloMessage>();
        while (r.Read())
        {
            list.Add(new ZaloMessage
            {
                Id = r.GetInt64(0),
                GroupId = r.GetInt64(1),
                Sender = r.GetString(2),
                Text = r.GetString(3),
                Kind = (ZaloMessageKind)r.GetInt32(4),
                State = (ZaloMessageState)r.GetInt32(5),
                CreatedAtUtc = DateTime.Parse(r.GetString(6), System.Globalization.CultureInfo.InvariantCulture),
                CreatedById = r.GetInt64(7),
            });
        }
        return list;
    }

    /// <summary>Lưu tin đã soạn (nháp). Tin lưu được phép còn <c>{...}</c> — chỉ chặn
    /// ở bước đánh dấu đã gửi (<see cref="MarkSent"/>).
    /// Việc 130, vòng W1 (STD-G3): bỏ tham số <c>templateId</c> — trước đây nhận
    /// mà không dùng (<c>_ = templateId;</c>), không có cột nào để ghi nhật ký.</summary>
    public ZaloMessage SaveDraft(User actor, long groupId, string text, ZaloMessageKind kind)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        if (string.IsNullOrWhiteSpace(text)) throw new RuleException("Nội dung tin không được để trống.");
        _ = GetGroup(groupId) ?? throw new RuleException("Nhóm Zalo không tồn tại.");
        using var ins = _db.Conn.CreateCommand();
        ins.CommandText = "INSERT INTO ZaloMessages (GroupId, Sender, Text, Kind, State, CreatedAtUtc, CreatedById) " +
            "VALUES ($g, $s, $t, $k, 0, $now, $by); SELECT last_insert_rowid();";
        ins.Parameters.AddWithValue("$g", groupId);
        ins.Parameters.AddWithValue("$s", actor.Name);
        ins.Parameters.AddWithValue("$t", text);
        ins.Parameters.AddWithValue("$k", (int)kind);
        ins.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("o"));
        ins.Parameters.AddWithValue("$by", actor.Id);
        var id = (long)ins.ExecuteScalar()!;
        return ListMessages(groupId).First(m => m.Id == id);
    }

    /// <summary>Đánh dấu đã gửi (người dùng tự gửi bằng Zalo của mình rồi quay lại đánh
    /// dấu — app không gửi thật). CHẶN: tin còn <c>{...}</c> thì không được đánh dấu.</summary>
    public ZaloMessage MarkSent(User actor, long messageId)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        var msg = GetMessage(messageId) ?? throw new RuleException("Tin nhắn không tồn tại.");
        if (ContainsUnresolvedPlaceholder(msg.Text))
            throw new RuleException("Tin còn placeholder {…} chưa điền — điền đủ trước khi đánh dấu đã gửi.");
        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE ZaloMessages SET State = 1 WHERE Id = $id;";
        upd.Parameters.AddWithValue("$id", messageId);
        upd.ExecuteNonQuery();
        return GetMessage(messageId)!;
    }

    // ---------- Mẫu nhắc ----------

    /// <summary>Đọc mẫu nhắc — yêu cầu quyền <c>zalo.manage</c> (STD-N2, §1.3-A2).
    /// Bản không actor chỉ dùng nội bộ từ luồng đã kiểm quyền.</summary>
    public List<ReminderTemplate> ListTemplates(User actor)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        return ListTemplates();
    }

    public List<ReminderTemplate> ListTemplates()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Text, Slug, IsDefault, CreatedAtUtc FROM ReminderTemplates ORDER BY Id;";
        using var r = cmd.ExecuteReader();
        var list = new List<ReminderTemplate>();
        while (r.Read())
        {
            list.Add(new ReminderTemplate
            {
                Id = r.GetInt64(0),
                Name = r.GetString(1),
                Text = r.GetString(2),
                Slug = r.GetString(3),
                IsDefault = r.GetInt32(4) == 1,
                CreatedAtUtc = DateTime.Parse(r.GetString(5), System.Globalization.CultureInfo.InvariantCulture),
            });
        }
        return list;
    }

    /// <summary>Đọc 1 mẫu — yêu cầu quyền <c>zalo.manage</c> (STD-N2, §1.3-A2).
    /// Bản không actor chỉ dùng nội bộ từ luồng đã kiểm quyền.</summary>
    public ReminderTemplate? GetTemplate(User actor, long id)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        return GetTemplate(id);
    }

    public ReminderTemplate? GetTemplate(long id) => ListTemplates().FirstOrDefault(t => t.Id == id);

    /// <summary>Nút "Khôi phục mẫu mặc định" (Q-Z5): đưa 5 mẫu chuẩn về chữ
    /// <see cref="ZaloDefaults.Templates"/> — mẫu người dùng tự thêm (tên khác) giữ nguyên.</summary>
    public void RestoreDefaultTemplates(User actor)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        var now = DateTime.UtcNow.ToString("o");
        foreach (var (name, text, slug) in ZaloDefaults.Templates)
        {
            using var upd = _db.Conn.CreateCommand();
            upd.CommandText = "UPDATE ReminderTemplates SET Text = $t, Slug = $s WHERE Name = $n;";
            upd.Parameters.AddWithValue("$t", text);
            upd.Parameters.AddWithValue("$s", slug);
            upd.Parameters.AddWithValue("$n", name);
            if (upd.ExecuteNonQuery() == 0)
            {
                using var ins = _db.Conn.CreateCommand();
                ins.CommandText = "INSERT INTO ReminderTemplates (Name, Text, Slug, IsDefault, CreatedAtUtc) VALUES ($n, $t, $s, 1, $now);";
                ins.Parameters.AddWithValue("$n", name);
                ins.Parameters.AddWithValue("$t", text);
                ins.Parameters.AddWithValue("$s", slug);
                ins.Parameters.AddWithValue("$now", now);
                ins.ExecuteNonQuery();
            }
        }
    }

    // ---------- Soạn tin theo mẫu ----------

    /// <summary>Soạn tin từ 1 mẫu: tự điền mọi placeholder từ dữ liệu nhóm đang mở
    /// (dự án, hợp đồng, lịch đợt, tiến độ). Thiếu dữ liệu → để trống + liệt kê
    /// để UI tô vàng. Lưu ý: <c>{Số đợt}</c> có 2 nghĩa theo mẫu — ở mẫu nhắc
    /// thanh toán (mẫu 3) là số thứ tự đợt sắp thu; ở mẫu tóm tắt hợp đồng (mẫu 4)
    /// là tổng số đợt — service điền theo đúng mẫu đang soạn.</summary>
    public FilledMessage ComposeFromTemplate(User actor, long groupId, long templateId, DateOnly today)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        var group = GetGroup(groupId) ?? throw new RuleException("Nhóm Zalo không tồn tại.");
        var template = GetTemplate(templateId) ?? throw new RuleException("Mẫu nhắc không tồn tại.");
        // STD-N8 (việc 128): mẫu 3 nhận diện bằng Slug ổn định — Admin đổi tên mẫu
        // thì vẫn nhận đúng (đổi tên không đổi Slug; xem ZaloDefaults).
        // Cùng họ: ContractService.cs tìm mẫu 4 bằng Slug + ComposeEndOfDayReport
        // dưới đây tìm mẫu 5 bằng Slug.
        var paymentReminder = string.Equals(template.Slug, ZaloDefaults.PaymentReminderSlug, StringComparison.Ordinal);
        return FillPlaceholders(template.Text, ValuesForGroup(group, today, paymentReminder));
    }

    /// <summary>Mẫu 5 "Báo cáo cuối ngày" (Q-T3 + R6 17:30): 5 mục, placeholder tự điền
    /// từ dữ liệu hôm nay — mục 4 để trống cho người dùng điền tay.</summary>
    public FilledMessage ComposeEndOfDayReport(User actor, long groupId, DateOnly today)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.ZaloManage);
        var group = GetGroup(groupId) ?? throw new RuleException("Nhóm Zalo không tồn tại.");
        var template = ListTemplates().FirstOrDefault(t => t.Slug == ZaloDefaults.EndOfDaySlug)
            ?? throw new RuleException("Chưa có mẫu báo cáo cuối ngày.");
        var values = ValuesForGroup(group, today, paymentReminder: false);
        values["Khối lượng hoàn thành hôm nay"] = CompletedTodaySummary(group.ProjectId, today);
        values["Kế hoạch ngày mai"] = DueTomorrowSummary(group.ProjectId, today);
        values["Vướng mắc / Tồn đọng & Giải pháp xử lý"] = "";
        values["Đánh giá tiến độ"] = EndOfDayProgressLabel(group.ProjectId, today);
        return FillPlaceholders(template.Text, values);
    }

    /// <summary>Nhãn mục 5 mẫu cuối ngày theo cờ Trễ Gantt (thực tế vs kế hoạch 10pp):
    /// có việc trễ hạn → "Trễ hạn"; có việc đến hạn hôm nay/ngày mai chưa xong →
    /// "Nguy cơ trễ"; còn lại "Đúng hạn". Gantt lỗi (STD-N3) → "Chưa xác định
    /// được tiến độ" — KHÔNG khẳng định "Đúng hạn" khi không tính được.</summary>
    public string EndOfDayProgressLabel(long projectId, DateOnly today)
    {
        var gantt = new GanttService(_db, new TaskService(_db));
        List<GanttRow> rows;
        try
        {
            rows = gantt.GetGantt(projectId, today);
        }
        catch (RuleException)
        {
            return "Chưa xác định được tiến độ";
        }
        if (rows.Any(r => r.Flag == GanttFlag.Late)) return "Trễ hạn";
        if (HasOverdueTask(projectId, today)) return "Trễ hạn";
        if (rows.Any(r => r.Task.Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)
            && r.Task.DueDate <= today.AddDays(1))) return "Nguy cơ trễ";
        return "Đúng hạn";
    }

    private Dictionary<string, string?> ValuesForGroup(ZaloGroup group, DateOnly today, bool paymentReminder)
    {
        var values = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Tên dự án"] = ProjectName(group),
            ["Tên khách hàng"] = string.IsNullOrWhiteSpace(group.CustomerName) ? null : group.CustomerName,
        };
        var contract = LatestContract(group.ProjectId);
        values["Mã hợp đồng"] = contract?.Code;
        values["Tổng giá trị"] = contract is null ? null : MoneyFormat.Vnd(contract.TotalValue);
        // L-09 (việc 130, vòng W1): số tiền phụ lục đã duyệt của HĐ (đã gồm VAT,
        // khớp ApprovedChangeOrderTotal) — điền cho mẫu 4; chưa có phụ lục duyệt
        // thì để trống để UI tô vàng (không bịa số 0).
        values["Số tiền phụ lục"] = contract is null ? null
            : new ContractService(_db).ApprovedChangeOrderTotal(contract.Id) is var coTotal and > 0
                ? MoneyFormat.Vnd(coTotal)
                : null;
        var installments = contract is null ? new List<PaymentInstallment>() : InstallmentsOfContract(contract.Id);
        values["Lịch đợt"] = installments.Count == 0 ? null : string.Join(", ",
            installments.Select(i => $"{i.Percent.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}% {i.Milestone}"));
        var next = installments.FirstOrDefault(i => i.Status == InstallmentStatus.ChuaThu);
        values["Số tiền đợt"] = next is null ? null : MoneyFormat.Vnd(next.Amount);
        // {Số đợt}: mẫu nhắc thanh toán → số thứ tự đợt sắp thu, đếm từ 1
        // (Order lưu 0-based — xem SaveScheduleTx/InsertInstallmentTx); mẫu khác → tổng số đợt.
        values["Số đợt"] = paymentReminder && next is not null
            ? (next.Order + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)
            : installments.Count == 0
                ? null
                : installments.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        values["% hoàn thiện"] = CompletionPercent(group.ProjectId) is { } p
            ? p.ToString(System.Globalization.CultureInfo.InvariantCulture) + "%"
            : null;
        return values;
    }

    private string ProjectName(ZaloGroup group)
    {
        var project = new TaskService(_db).GetProject(group.ProjectId);
        return project?.Name ?? "";
    }

    private int? CompletionPercent(long projectId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*), SUM(CASE WHEN Status = 3 THEN 1 ELSE 0 END) FROM Tasks " +
            "WHERE ProjectId = $p AND Status <> 4;";
        cmd.Parameters.AddWithValue("$p", projectId);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        var total = r.GetInt64(0);
        if (total == 0) return null;
        return (int)Math.Round(r.GetInt64(1) * 100.0 / total);
    }

    /// <summary>Việc hoàn thành "hôm nay": ngày hoàn thành cắt theo giờ VN —
    /// date(CompletedAtUtc, '+7 hours') (vòng F việc 129); việc hoàn thành
    /// 00:00–06:59 VN vẫn thuộc ngày hôm nay, việc 23:59 VN hôm trước thì không.</summary>
    private string? CompletedTodaySummary(long projectId, DateOnly today)
    {
        var titles = TaskTitles(projectId,
            "Status = 3 AND date(CompletedAtUtc, '+7 hours') = $d",
            ("$d", today.ToString("yyyy-MM-dd")));
        return titles.Count == 0 ? null : string.Join("; ", titles);
    }

    private string? DueTomorrowSummary(long projectId, DateOnly today)
    {
        var titles = TaskTitles(projectId,
            "Status <> 3 AND Status <> 4 AND DueDate = $d",
            ("$d", today.AddDays(1).ToString("yyyy-MM-dd")));
        return titles.Count == 0 ? null : string.Join("; ", titles);
    }

    private bool HasOverdueTask(long projectId, DateOnly today)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Tasks WHERE ProjectId = $p " +
            "AND Status <> 3 AND Status <> 4 AND DueDate < $d;";
        cmd.Parameters.AddWithValue("$p", projectId);
        cmd.Parameters.AddWithValue("$d", today.ToString("yyyy-MM-dd"));
        return (long)cmd.ExecuteScalar()! > 0;
    }

    private List<string> TaskTitles(long projectId, string where, params (string, string)[] pars)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = $"SELECT Title FROM Tasks WHERE ProjectId = $p AND {where} ORDER BY Id;";
        cmd.Parameters.AddWithValue("$p", projectId);
        foreach (var (k, v) in pars) cmd.Parameters.AddWithValue(k, v);
        using var r = cmd.ExecuteReader();
        var titles = new List<string>();
        while (r.Read()) titles.Add(r.GetString(0));
        return titles;
    }

    private sealed record ContractRow(long Id, string Code, long TotalValue);

    /// <summary>HĐ mới nhất CHƯA HỦY của dự án (STD-G9, việc 130 vòng W1:
    /// HĐ đã Hủy không dùng để điền mẫu — trước đây lấy mới nhất bất kể trạng thái).</summary>
    private ContractRow? LatestContract(long projectId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT c.Id, c.Code, c.TotalValue FROM Contracts c " +
            "JOIN Quotes q ON q.Id = c.QuoteId WHERE q.ProjectId = $p AND c.Status <> $huy ORDER BY c.Id DESC LIMIT 1;";
        cmd.Parameters.AddWithValue("$p", projectId);
        cmd.Parameters.AddWithValue("$huy", (int)ContractStatus.Huy);
        using var r = cmd.ExecuteReader();
        return r.Read() ? new ContractRow(r.GetInt64(0), r.GetString(1), r.GetInt64(2)) : null;
    }

    /// <summary>STD-G1 (việc 130, vòng W1): dùng chung
    /// <see cref="ContractService.ListInstallments"/> thay vì map tay lại
    /// (bản cũ thiếu <c>QuoteId</c>/<c>PaidAtUtc</c>/<c>PaymentMethod</c>).</summary>
    private List<PaymentInstallment> InstallmentsOfContract(long contractId) =>
        new ContractService(_db).ListInstallments(contractId);

    private ZaloGroup ReadGroup(System.Data.Common.DbDataReader r) => new()
    {
        Id = r.GetInt64(0),
        ProjectId = r.GetInt64(1),
        Name = r.GetString(2),
        CustomerName = r.GetString(3),
        CustomerPhone = r.GetString(4),
        IncludeInScan = r.GetInt32(5) == 1,
        CreatedAtUtc = DateTime.Parse(r.GetString(6), System.Globalization.CultureInfo.InvariantCulture),
        CreatedById = r.GetInt64(7),
    };

    private ZaloMessage? GetMessage(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, GroupId, Sender, Text, Kind, State, CreatedAtUtc, CreatedById " +
            "FROM ZaloMessages WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new ZaloMessage
        {
            Id = r.GetInt64(0),
            GroupId = r.GetInt64(1),
            Sender = r.GetString(2),
            Text = r.GetString(3),
            Kind = (ZaloMessageKind)r.GetInt32(4),
            State = (ZaloMessageState)r.GetInt32(5),
            CreatedAtUtc = DateTime.Parse(r.GetString(6), System.Globalization.CultureInfo.InvariantCulture),
            CreatedById = r.GetInt64(7),
        };
    }
}
