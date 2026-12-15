using Microsoft.Data.Sqlite;

namespace TaskTrackerPro.Core;

/// <summary>
/// R5 — Quản lý đợt dữ liệu mẫu (F-A2 §4.4): xóa đợt đang bật. Tạo đợt (Seed)
/// đã có ở <see cref="SampleDataV21"/> (R3); service này chỉ làm nửa còn lại
/// của câu chuyện "tạo lại dữ liệu mẫu".
///
/// Xóa = xóa mềm header đợt (Status = Deleted, DeletedAtUtc, DeletedCount — giữ
/// làm vết audit) + XÓA dòng mẫu mang SampleBatchId của đợt trong 1 transaction.
/// Các dòng mẫu không có cột trạng thái riêng trong schema nên không xóa mềm
/// được — theo đúng thiết kế V1.1 (code cũ SampleDataService.DeleteBatch).
/// Dữ liệu người dùng (SampleBatchId NULL) không bao giờ bị chạm: mọi lệnh xóa
/// đều có WHERE SampleBatchId = đợt, và CheckContamination chặn trước khi xóa
/// nếu có dòng THẬT gắn vào thực thể mẫu.
/// </summary>
public sealed class SampleService
{
    private readonly AppDb _db;

    public SampleService(AppDb db) => _db = db;

    /// <summary>Đợt mẫu đang bật (tối đa 1 đợt) — ủy quyền cho SampleDataV21.</summary>
    public SampleBatch? GetActiveBatch() => new SampleDataV21(_db).GetActiveBatch();

    /// <summary>
    /// Xóa đợt mẫu đang bật. Guard <c>settings.manage</c> ở đầu (mẫu F-A2 — chỉ
    /// Quản lý). Không có đợt đang bật → RuleException. Còn dữ liệu thật gắn vào
    /// thực thể mẫu → RuleException liệt kê từng điểm chặn (không tự xóa dòng thật).
    /// Trả về số dòng mẫu đã xóa.
    /// </summary>
    public int DeleteBatch(User actor)
    {
        Authorization.RequirePermission(_db, actor, PermissionKeys.SettingsManage);
        var batch = GetActiveBatch() ?? throw new RuleException("Không có đợt mẫu đang bật để xóa.");
        var blocks = CheckContamination(batch.Id);
        if (blocks.Count > 0)
            throw new RuleException("Không thể xóa dữ liệu mẫu vì còn dữ liệu thật gắn vào:\n" + string.Join("\n", blocks));

        using var tx = _db.Conn.BeginTransaction();
        try
        {
            var deleted = 0;
            deleted += Exec(tx, "DELETE FROM Approvals WHERE SampleBatchId = $b;", batch.Id);
            deleted += Exec(tx, "DELETE FROM Photos WHERE SampleBatchId = $b;", batch.Id);
            deleted += Exec(tx, "DELETE FROM ChecklistItems WHERE SampleBatchId = $b;", batch.Id);
            deleted += Exec(tx, "DELETE FROM MaterialRequests WHERE SampleBatchId = $b;", batch.Id);
            // Báo giá mẫu liên kết qua Quote.ProjectId (schema không có SampleBatchId
            // ở Deals/Quotes): xóa đợt thanh toán → hạng mục → nhóm → báo giá → thương vụ.
            deleted += Exec(tx, "DELETE FROM PaymentInstallments WHERE QuoteId IN (SELECT Id FROM Quotes WHERE ProjectId IN (SELECT Id FROM Projects WHERE SampleBatchId = $b));", batch.Id);
            deleted += Exec(tx, "DELETE FROM QuoteItems WHERE QuoteId IN (SELECT Id FROM Quotes WHERE ProjectId IN (SELECT Id FROM Projects WHERE SampleBatchId = $b));", batch.Id);
            deleted += Exec(tx, "DELETE FROM QuoteGroups WHERE QuoteId IN (SELECT Id FROM Quotes WHERE ProjectId IN (SELECT Id FROM Projects WHERE SampleBatchId = $b));", batch.Id);
            // Thương vụ mẫu đi cùng báo giá mẫu: lấy Id TRƯỚC khi xóa báo giá
            // (Quotes.DealId FK nên không xóa Deal khi Quote còn trỏ tới; xóa Quote
            // trước rồi xóa đúng các Deal mẫu đã lấy — không dùng NOT IN để khỏi
            // chạm thương vụ thật nào chẳng may chưa có báo giá).
            var sampleDealIds = new List<long>();
            using (var q = _db.Conn.CreateCommand())
            {
                q.Transaction = tx;
                q.CommandText = "SELECT DealId FROM Quotes WHERE ProjectId IN (SELECT Id FROM Projects WHERE SampleBatchId = $b);";
                q.Parameters.AddWithValue("$b", batch.Id);
                using var r = q.ExecuteReader();
                while (r.Read()) sampleDealIds.Add(r.GetInt64(0));
            }

            deleted += Exec(tx, "DELETE FROM Quotes WHERE ProjectId IN (SELECT Id FROM Projects WHERE SampleBatchId = $b);", batch.Id);
            foreach (var dealId in sampleDealIds)
                deleted += Exec(tx, "DELETE FROM Deals WHERE Id = $b;", dealId);
            deleted += Exec(tx, "DELETE FROM Tasks WHERE SampleBatchId = $b;", batch.Id);
            deleted += Exec(tx, "DELETE FROM Projects WHERE SampleBatchId = $b;", batch.Id);
            using (var cmd = _db.Conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "UPDATE SampleBatches SET Status = 1, DeletedAtUtc = $t, DeletedCount = $n WHERE Id = $b;";
                cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("O"));
                cmd.Parameters.AddWithValue("$n", deleted);
                cmd.Parameters.AddWithValue("$b", batch.Id);
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            return deleted;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Kiểm tra nhiễm trước khi xóa: dòng THẬT nào tham chiếu tới thực thể mẫu thì
    /// chặn xóa. Trả về danh sách chặn cụ thể (không bao giờ tự xóa dòng thật).
    /// Rỗng = xóa được.
    /// </summary>
    public IReadOnlyList<string> CheckContamination(long batchId)
    {
        var blocks = new List<string>();
        Check(blocks, batchId,
            "SELECT p.Name, COUNT(*) FROM Tasks t JOIN Projects p ON p.Id = t.ProjectId WHERE p.SampleBatchId = $b AND t.SampleBatchId IS NULL GROUP BY p.Name;",
            (name, n) => $"Dự án mẫu “{name}” đang chứa {n} việc thật — xóa việc thật khỏi dự án mẫu trước.");
        Check(blocks, batchId,
            "SELECT t.Title, COUNT(*) FROM Photos ph JOIN Tasks t ON t.Id = ph.TaskId WHERE t.SampleBatchId = $b AND ph.SampleBatchId IS NULL GROUP BY t.Title;",
            (name, n) => $"Việc mẫu “{name}” đang có {n} ảnh thật — xóa ảnh thật trước.");
        Check(blocks, batchId,
            "SELECT t.Title, COUNT(*) FROM MaterialRequests m JOIN Tasks t ON t.Id = m.TaskId WHERE t.SampleBatchId = $b AND m.SampleBatchId IS NULL GROUP BY t.Title;",
            (name, n) => $"Việc mẫu “{name}” đang có {n} vật tư thật — xóa vật tư thật trước.");
        Check(blocks, batchId,
            "SELECT t.Title, COUNT(*) FROM Approvals a JOIN Tasks t ON t.Id = a.TaskId WHERE t.SampleBatchId = $b AND a.SampleBatchId IS NULL GROUP BY t.Title;",
            (name, n) => $"Việc mẫu “{name}” đang có {n} nghiệm thu thật — xóa nghiệm thu thật trước.");
        Check(blocks, batchId,
            "SELECT t.Title, COUNT(*) FROM ChecklistItems c JOIN Tasks t ON t.Id = c.TaskId WHERE t.SampleBatchId = $b AND c.SampleBatchId IS NULL GROUP BY t.Title;",
            (name, n) => $"Việc mẫu “{name}” đang có {n} checklist thật — xóa checklist thật trước.");
        Check(blocks, batchId,
            "SELECT t.Title, COUNT(*) FROM StockSlips s JOIN Tasks t ON t.Id = s.TaskId WHERE t.SampleBatchId = $b GROUP BY t.Title;",
            (name, n) => $"Việc mẫu “{name}” đang có {n} phiếu kho — xóa phiếu kho trước.");
        Check(blocks, batchId,
            "SELECT p.Name, COUNT(*) FROM ZaloGroups z JOIN Projects p ON p.Id = z.ProjectId WHERE p.SampleBatchId = $b GROUP BY p.Name;",
            (name, n) => $"Dự án mẫu “{name}” đang có {n} nhóm Zalo — xóa nhóm Zalo trước.");
        Check(blocks, batchId,
            "SELECT q.Code, COUNT(*) FROM Contracts c JOIN Quotes q ON q.Id = c.QuoteId WHERE q.ProjectId IN (SELECT Id FROM Projects WHERE SampleBatchId = $b) GROUP BY q.Code;",
            (name, n) => $"Báo giá mẫu “{name}” đã có {n} hợp đồng — xóa hợp đồng trước.");
        return blocks;
    }

    private void Check(List<string> blocks, long batchId, string sql, Func<string, long, string> format)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$b", batchId);
        using var r = cmd.ExecuteReader();
        while (r.Read()) blocks.Add(format(r.GetString(0), r.GetInt64(1)));
    }

    private int Exec(SqliteTransaction tx, string sql, long batchId)
    {
        using var cmd = tx.Connection!.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$b", batchId);
        return cmd.ExecuteNonQuery();
    }
}
