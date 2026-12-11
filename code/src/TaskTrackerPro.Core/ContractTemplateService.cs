namespace TaskTrackerPro.Core;

/// <summary>R1 — CRUD mẫu hợp đồng A4 (S14/S6). Chỉ CRUD: soạn/xem trước/render PDF ở R16/R2.
/// Mẫu mặc định seed từ ContractTemplateDefaults.Standard; Admin sửa được, nút
/// [Khôi phục mẫu chuẩn] ở S6 ghi lại đúng hằng đó (R2).</summary>
public sealed class ContractTemplateService
{
    private readonly AppDb _db;

    public ContractTemplateService(AppDb db) => _db = db;

    public List<ContractTemplate> List()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, BodyText, IsDefault FROM ContractTemplates ORDER BY IsDefault DESC, Name;";
        using var r = cmd.ExecuteReader();
        var list = new List<ContractTemplate>();
        while (r.Read())
        {
            list.Add(new ContractTemplate
            {
                Id = r.GetInt64(0),
                Name = r.GetString(1),
                BodyText = r.GetString(2),
                IsDefault = r.GetInt32(3) == 1,
            });
        }

        return list;
    }

    public ContractTemplate? Get(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, BodyText, IsDefault FROM ContractTemplates WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new ContractTemplate
        {
            Id = r.GetInt64(0),
            Name = r.GetString(1),
            BodyText = r.GetString(2),
            IsDefault = r.GetInt32(3) == 1,
        };
    }

    public ContractTemplate? GetDefault()
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, BodyText, IsDefault FROM ContractTemplates WHERE IsDefault = 1 ORDER BY Id LIMIT 1;";
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new ContractTemplate
        {
            Id = r.GetInt64(0),
            Name = r.GetString(1),
            BodyText = r.GetString(2),
            IsDefault = r.GetInt32(3) == 1,
        };
    }

    /// <summary>Sửa mẫu hợp đồng (kể cả khôi phục mẫu chuẩn). Vòng sửa F-A2: chỉ người có
    /// <c>settings.manage</c> mới sửa được mẫu chuẩn toàn văn.</summary>
    public void Update(User actor, long id, string name, string bodyText)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        _ = Get(id) ?? throw new RuleException("Mẫu hợp đồng không tồn tại.");
        name = (name ?? "").Trim();
        if (name.Length == 0) throw new RuleException("Tên mẫu hợp đồng không được để trống.");
        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE ContractTemplates SET Name = $n, BodyText = $b WHERE Id = $id;";
        upd.Parameters.AddWithValue("$n", name);
        upd.Parameters.AddWithValue("$b", bodyText ?? "");
        upd.Parameters.AddWithValue("$id", id);
        upd.ExecuteNonQuery();
    }
}
