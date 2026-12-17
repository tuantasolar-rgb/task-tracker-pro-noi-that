using System.Net;
using System.Text;
using System.Text.Json;

namespace TaskTrackerPro.Core;

/// <summary>R3 — Kết quả 1 lần điều phối Web (mã HTTP + JSON đã serialize).</summary>
public sealed record WebResponse(int Status, string Json);

/// <summary>
/// R3 — Web thợ (kế hoạch 110 §2.19, §1.2 A-K7): thợ xem + cập nhật việc trên điện thoại,
/// cùng 1 DB SQLite qua HttpListener (`http://localhost:8080/`), không server riêng.
/// Router thuần (không socket) để test được bằng xUnit trên VM: <see cref="WebApi"/>
/// chỉ là adapter HttpListener mỏng quanh router này.
/// Quy tắc: thợ chỉ xem + cập nhật VIỆC (bắt đầu/gửi nghiệm thu/mở lại/tick checklist);
/// báo giá/BOM/hợp đồng/kho CHỈ XEM, không tạo/sửa trên Web (POST → 403).
/// </summary>
public sealed class WebApiRouter
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        // Tiếng Việt không escape \uXXXX — client Web đọc trực tiếp, log dễ đọc.
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly AppDb _db;
    private readonly TaskState _tasks;

    public WebApiRouter(AppDb db, TaskState tasks)
    {
        // Fail-fast: _tasks null thì Viewer (dòng 73) sẽ NRE ở lần Route đầu tiên
        // thay vì báo rõ — bài học CI run 48299193423 attempt #2 (race test setup
        // capture AppState.Tasks null). Không bao giờ nuốt NRE bằng catch chung.
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
    }

    public WebResponse Route(string method, string path, IReadOnlyDictionary<string, string?> query, string? bodyJson)
    {
        try
        {
            var seg = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (seg is ["api", "users"] && method == "GET") return Ok(UsersJson());
            if (seg is ["api", "today"] && method == "GET") return Ok(TodayJson(Viewer(query)));
            if (seg is ["api", "tasks"] && method == "GET") return Ok(TasksJson(query));
            if (seg is ["api", "tasks", var idStr] && method == "GET") return Ok(TaskJson(GetTaskRow(ParseId(idStr))));
            if (seg is ["api", "tasks", var tid, "start"] && method == "POST") return Ok(ChangeStatus(tid, query, WorkTaskStatus.Moi, WorkTaskStatus.DangLam, "Việc không ở trạng thái Mới."));
            if (seg is ["api", "tasks", var sid, "submit"] && method == "POST") return Ok(ChangeStatus(sid, query, WorkTaskStatus.DangLam, WorkTaskStatus.ChoNghiemThu, "Việc không ở trạng thái Đang làm."));
            if (seg is ["api", "tasks", var rid, "reopen"] && method == "POST") return Ok(ReopenTask(rid, query));
            if (seg is ["api", "tasks", var cid, "checklist"] && method == "POST") return Ok(ToggleChecklist(cid, query, bodyJson));
            if (seg is ["api", "inventory"] && method == "GET") return Ok(InventoryJson(Viewer(query)));
            if (seg is ["api", "dashboard"] && method == "GET") return Ok(DashboardJson());
            if (seg is ["api", "quotes"] && method == "GET") return Ok(QuotesJson(Viewer(query)));
            if (seg is ["api", "contracts"] && method == "GET") return Ok(ContractsJson(Viewer(query)));
            if (seg is ["api", "bom"] && method == "GET") return Ok(BomJson(query, Viewer(query)));
            if (seg.Length >= 2 && seg[0] == "api" && seg[1] is "quotes" or "contracts" or "bom" && method == "POST")
                return Forbidden("Web chỉ xem báo giá/BOM/hợp đồng, không sửa trên Web.");
            return NotFound();
        }
        catch (RuleException ex) { return BadRequest(ex.Message); }
        catch (WebForbiddenException ex) { return Forbidden(ex.Message); }
        catch (FormatException) { return BadRequest("Dữ liệu gửi lên sai định dạng."); }
        catch (InvalidOperationException) { return BadRequest("Dữ liệu gửi lên thiếu trường bắt buộc."); }
        catch (KeyNotFoundException) { return BadRequest("Dữ liệu gửi lên thiếu trường bắt buộc."); }
    }

    // ---------- Người xem + quyền ----------

    private User Viewer(IReadOnlyDictionary<string, string?> query)
    {
        if (!query.TryGetValue("userId", out var raw) || string.IsNullOrWhiteSpace(raw))
            return _tasks.CurrentUser;
        if (!long.TryParse(raw, out var id))
            throw new RuleException("Mã người dùng không hợp lệ.");
        return _tasks.GetUser(id) ?? throw new RuleException("Người dùng không tồn tại.");
    }

    private static bool CanUpdateTask(User viewer, long assigneeId) =>
        viewer.Id == assigneeId || viewer.Role is Role.QuanLy or Role.GiamSat;

    private void RequireCanUpdateTask(User viewer, TaskRow task)
    {
        if (!CanUpdateTask(viewer, task.AssigneeId))
            throw new WebForbiddenException("Không có quyền cập nhật việc này — chỉ người được giao việc hoặc Quản lý/Giám sát.");
    }

    private void RequirePermission(User viewer, string key)
    {
        if (!Authorization.HasPermission(_db, viewer, key))
            throw new WebForbiddenException($"Không có quyền xem mục này ({key}).");
    }

    // ---------- Việc hôm nay / danh sách / chi tiết ----------

    private static string TodayText => DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd");

    private object UsersJson() => new
    {
        total = _tasks.ListUsers().Count,
        items = _tasks.ListUsers().Select(u => new { u.Id, u.Name, role = RoleNames.NameOf(u.Role) }),
    };

    private object TodayJson(User viewer)
    {
        var tasks = ListTaskRows($"AssigneeId = {viewer.Id}");
        return new
        {
            overdue = tasks.Where(t => t.IsOverdue).Select(TaskJson),
            today = tasks.Where(t => t.DueDate == TodayText && !t.IsOverdue && t.Status != WorkTaskStatus.ChoNghiemThu).Select(TaskJson),
            upcoming = tasks.Where(t => string.CompareOrdinal(t.DueDate, TodayText) > 0 && t.Status != WorkTaskStatus.ChoNghiemThu).Select(TaskJson),
            waiting = tasks.Where(t => t.Status == WorkTaskStatus.ChoNghiemThu).Select(TaskJson),
        };
    }

    private object TasksJson(IReadOnlyDictionary<string, string?> query)
    {
        var where = new List<string>();
        if (query.TryGetValue("assigneeId", out var a) && long.TryParse(a, out var assignee))
            where.Add($"AssigneeId = {assignee}");
        if (query.TryGetValue("status", out var s) && int.TryParse(s, out var status))
            where.Add($"Status = {status}");
        var tasks = ListTaskRows(where.Count == 0 ? null : string.Join(" AND ", where));
        return new { total = tasks.Count, items = tasks.Select(TaskJson) };
    }

    private object ChangeStatus(string idStr, IReadOnlyDictionary<string, string?> query,
        WorkTaskStatus from, WorkTaskStatus to, string wrongStateMessage)
    {
        var task = GetTaskRow(ParseId(idStr));
        var viewer = Viewer(query);
        RequireCanUpdateTask(viewer, task);
        if (task.Status != from) throw new RuleException(wrongStateMessage);
        UpdateTaskStatus(task.Id, to, clearCompleted: false);
        return new { ok = true };
    }

    private object ReopenTask(string idStr, IReadOnlyDictionary<string, string?> query)
    {
        var task = GetTaskRow(ParseId(idStr));
        var viewer = Viewer(query);
        RequireCanUpdateTask(viewer, task);
        if (task.Status is not (WorkTaskStatus.ChoNghiemThu or WorkTaskStatus.HoanThanh))
            throw new RuleException("Việc không ở trạng thái Chờ nghiệm thu hoặc Hoàn thành.");
        UpdateTaskStatus(task.Id, WorkTaskStatus.DangLam, clearCompleted: true);
        return new { ok = true };
    }

    private object ToggleChecklist(string idStr, IReadOnlyDictionary<string, string?> query, string? bodyJson)
    {
        var task = GetTaskRow(ParseId(idStr));
        var viewer = Viewer(query);
        RequireCanUpdateTask(viewer, task);
        if (string.IsNullOrWhiteSpace(bodyJson)) throw new RuleException("Thiếu dữ liệu checklist.");
        using var doc = JsonDocument.Parse(bodyJson);
        var itemId = doc.RootElement.GetProperty("itemId").GetInt64();
        var done = doc.RootElement.GetProperty("done").GetBoolean();
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM ChecklistItems WHERE Id = $i AND TaskId = $t;";
        cmd.Parameters.AddWithValue("$i", itemId);
        cmd.Parameters.AddWithValue("$t", task.Id);
        if ((long)cmd.ExecuteScalar()! == 0) throw new RuleException("Bước checklist không thuộc việc này.");
        using var upd = _db.Conn.CreateCommand();
        upd.CommandText = "UPDATE ChecklistItems SET IsDone = $d, DoneAtUtc = $a, DoneById = $u WHERE Id = $i;";
        upd.Parameters.AddWithValue("$d", done ? 1 : 0);
        upd.Parameters.AddWithValue("$a", done ? (object)DateTime.UtcNow.ToString("O") : DBNull.Value);
        upd.Parameters.AddWithValue("$u", viewer.Id);
        upd.Parameters.AddWithValue("$i", itemId);
        upd.ExecuteNonQuery();
        return new { ok = true };
    }

    // ---------- Kho / Dashboard / Báo giá / Hợp đồng / BOM — CHỈ XEM ----------

    private object InventoryJson(User viewer)
    {
        var canSeeCost = Authorization.HasPermission(_db, viewer, PermissionKeys.InventoryCostView);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT m.Id, m.Code, m.Name, m.Unit, m.[Group], m.OpeningStock, m.WarnLevel, m.CriticalLevel, m.AvgCost,
                m.OpeningStock + COALESCE((SELECT SUM(CASE WHEN s.Type = 0 THEN s.Quantity ELSE -s.Quantity END)
                    FROM StockSlips s WHERE s.MaterialId = m.Id AND s.Status = 1), 0)
            FROM Materials m ORDER BY m.Name;
            """;
        using var r = cmd.ExecuteReader();
        var items = new List<Dictionary<string, object?>>();
        while (r.Read())
        {
            var item = new Dictionary<string, object?>
            {
                ["id"] = r.GetInt64(0),
                ["code"] = r.GetString(1),
                ["name"] = r.GetString(2),
                ["unit"] = r.GetString(3),
                ["group"] = MaterialGroupNames.NameOf((MaterialGroup)r.GetInt32(4)),
                ["openingStock"] = r.GetDouble(5),
                ["warnLevel"] = r.GetDouble(6),
                ["criticalLevel"] = r.GetDouble(7),
                ["stock"] = r.GetDouble(9),
            };
            // Giá vốn chỉ hiện với người có quyền xem giá nhập (K7) — Thợ/Giám sát không thấy.
            if (canSeeCost) item["avgCost"] = r.GetDouble(8);
            items.Add(item);
        }
        return new { total = items.Count, items };
    }

    private object DashboardJson()
    {
        int Scalar(string sql)
        {
            using var cmd = _db.Conn.CreateCommand();
            cmd.CommandText = sql;
            return Convert.ToInt32(cmd.ExecuteScalar()!);
        }
        var today = TodayText;
        var chart = new List<object>();
        for (var d = 6; d >= 0; d--)
        {
            var day = DateOnly.FromDateTime(DateTime.Now).AddDays(-d).ToString("yyyy-MM-dd");
            chart.Add(new
            {
                date = day,
                done = Scalar($"SELECT COUNT(*) FROM Tasks WHERE Status = 3 AND date(CompletedAtUtc, '+7 hours') = '{day}';"),
            });
        }
        return new
        {
            open = Scalar("SELECT COUNT(*) FROM Tasks WHERE Status NOT IN (3, 4);"),
            overdue = Scalar($"SELECT COUNT(*) FROM Tasks WHERE Status NOT IN (3, 4) AND DueDate < '{today}';"),
            done = Scalar("SELECT COUNT(*) FROM Tasks WHERE Status = 3;"),
            chart,
        };
    }

    private object QuotesJson(User viewer)
    {
        RequirePermission(viewer, PermissionKeys.QuoteView);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT q.Id, q.Code, q.CustomerName, q.ProjectName, q.QuoteDate, q.Status,
                COALESCE((SELECT SUM(Quantity * UnitPrice) FROM QuoteItems WHERE QuoteId = q.Id), 0)
            FROM Quotes q ORDER BY q.Id DESC;
            """;
        using var r = cmd.ExecuteReader();
        var items = new List<object>();
        while (r.Read())
        {
            items.Add(new
            {
                id = r.GetInt64(0),
                code = r.GetString(1),
                customer = r.GetString(2),
                project = r.GetString(3),
                date = r.GetString(4),
                status = QuoteStatusNames.NameOf((QuoteStatus)r.GetInt32(5)),
                total = Convert.ToInt64(r.GetValue(6)),
            });
        }
        return new { total = items.Count, items };
    }

    private object ContractsJson(User viewer)
    {
        RequirePermission(viewer, PermissionKeys.ContractCreate);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Code, CustomerName, ProjectName, TotalValue, Status FROM Contracts ORDER BY Id DESC;";
        using var r = cmd.ExecuteReader();
        var items = new List<object>();
        while (r.Read())
        {
            items.Add(new
            {
                id = r.GetInt64(0),
                code = r.GetString(1),
                customer = r.GetString(2),
                project = r.GetString(3),
                total = r.GetInt64(4),
                status = r.GetInt32(5),
            });
        }
        return new { total = items.Count, items };
    }

    private object BomJson(IReadOnlyDictionary<string, string?> query, User viewer)
    {
        RequirePermission(viewer, PermissionKeys.BomView);
        if (!query.TryGetValue("quoteId", out var raw) || !long.TryParse(raw, out var quoteId))
            throw new RuleException("Thiếu mã báo giá.");
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = """
            SELECT b.Id, m.Name, m.Unit, b.NetQty, b.WastePercent, b.UnitPrice
            FROM BomLines b JOIN Materials m ON m.Id = b.MaterialId WHERE b.QuoteId = $q ORDER BY b.Id;
            """;
        cmd.Parameters.AddWithValue("$q", quoteId);
        using var r = cmd.ExecuteReader();
        var items = new List<object>();
        while (r.Read())
        {
            items.Add(new
            {
                id = r.GetInt64(0),
                material = r.GetString(1),
                unit = r.GetString(2),
                netQty = r.GetDouble(3),
                wastePercent = r.GetDouble(4),
                unitPrice = r.GetInt64(5),
            });
        }
        return new { total = items.Count, items };
    }

    // ---------- Đọc DB ----------

    private sealed record TaskRow(long Id, string Code, string Title, long ProjectId, long AssigneeId,
        WorkTaskStatus Status, string DueDate, DateTime? CompletedAtUtc)
    {
        public bool IsOverdue => Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)
            && string.CompareOrdinal(DueDate, TodayText) < 0;
    }

    private TaskRow GetTaskRow(long id)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Code, Title, ProjectId, AssigneeId, Status, DueDate, CompletedAtUtc FROM Tasks WHERE Id = $t;";
        cmd.Parameters.AddWithValue("$t", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) throw new RuleException("Việc không tồn tại.");
        return ReadTaskRow(r);
    }

    private List<TaskRow> ListTaskRows(string? where)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Code, Title, ProjectId, AssigneeId, Status, DueDate, CompletedAtUtc FROM Tasks"
            + (where is null ? "" : " WHERE " + where) + " ORDER BY DueDate, Id;";
        using var r = cmd.ExecuteReader();
        var list = new List<TaskRow>();
        while (r.Read()) list.Add(ReadTaskRow(r));
        return list;
    }

    private static TaskRow ReadTaskRow(System.Data.Common.DbDataReader r) => new(
        r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetInt64(3), r.GetInt64(4),
        (WorkTaskStatus)r.GetInt32(5), r.GetString(6),
        r.IsDBNull(7) ? null : DateTime.Parse(r.GetString(7)));

    private object TaskJson(TaskRow t)
    {
        var checklist = new List<object>();
        var done = 0;
        using (var cmd = _db.Conn.CreateCommand())
        {
            cmd.CommandText = "SELECT Id, Title, IsDone FROM ChecklistItems WHERE TaskId = $t ORDER BY [Order];";
            cmd.Parameters.AddWithValue("$t", t.Id);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var isDone = r.GetInt32(2) == 1;
                if (isDone) done++;
                checklist.Add(new { id = r.GetInt64(0), title = r.GetString(1), isDone });
            }
        }
        return new
        {
            t.Id,
            t.Code,
            t.Title,
            project = ProjectName(t.ProjectId),
            assignee = UserName(t.AssigneeId),
            status = TaskStatusNames.NameOf(t.Status),
            statusId = (int)t.Status,
            dueDate = DateOnly.Parse(t.DueDate).ToString("dd/MM/yyyy"),
            overdue = t.IsOverdue,
            checklistPercent = checklist.Count == 0 ? 0 : (int)Math.Round(100.0 * done / checklist.Count),
            checklistTotal = checklist.Count,
            checklistDone = done,
            checklist,
        };
    }

    private string ProjectName(long projectId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Name FROM Projects WHERE Id = $p;";
        cmd.Parameters.AddWithValue("$p", projectId);
        return cmd.ExecuteScalar() as string ?? "";
    }

    private string UserName(long userId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT Name FROM Users WHERE Id = $u;";
        cmd.Parameters.AddWithValue("$u", userId);
        return cmd.ExecuteScalar() as string ?? "";
    }

    private void UpdateTaskStatus(long taskId, WorkTaskStatus to, bool clearCompleted)
    {
        var completedAt = clearCompleted ? null : ReadCompletedAt(taskId);
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "UPDATE Tasks SET Status = $s, UpdatedAtUtc = $u, CompletedAtUtc = $c WHERE Id = $t;";
        cmd.Parameters.AddWithValue("$s", (int)to);
        cmd.Parameters.AddWithValue("$u", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("$c", (object?)completedAt ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$t", taskId);
        cmd.ExecuteNonQuery();
    }

    private string? ReadCompletedAt(long taskId)
    {
        using var cmd = _db.Conn.CreateCommand();
        cmd.CommandText = "SELECT CompletedAtUtc FROM Tasks WHERE Id = $t;";
        cmd.Parameters.AddWithValue("$t", taskId);
        return cmd.ExecuteScalar() as string;
    }

    private static long ParseId(string raw) =>
        long.TryParse(raw, out var id) ? id : throw new RuleException("Mã không hợp lệ.");

    // ---------- Serialize / mã lỗi ----------

    private WebResponse Ok(object obj) => new(200, JsonSerializer.Serialize(obj, JsonOpts));

    private static WebResponse BadRequest(string message) =>
        new(400, JsonSerializer.Serialize(new { error = message }, JsonOpts));

    private static WebResponse Forbidden(string message) =>
        new(403, JsonSerializer.Serialize(new { error = message }, JsonOpts));

    private static WebResponse NotFound() =>
        new(404, JsonSerializer.Serialize(new { error = "Không tìm thấy." }, JsonOpts));

    private sealed class WebForbiddenException(string message) : Exception(message);
}

/// <summary>
/// R3 — HttpListener adapter quanh <see cref="WebApiRouter"/> (kế hoạch 110 §1.2 A-K7):
/// prefix `http://localhost:8080/`, phục vụ wwwroot tĩnh 1 file + `/api/…`, cùng 1 DB.
/// </summary>
public sealed class WebApi : IDisposable
{
    private readonly WebApiRouter _router;
    private readonly string _webRoot;
    private HttpListener? _listener;
    private CancellationTokenSource? _cts;

    public WebApi(AppDb db, TaskState tasks, string webRoot)
    {
        _router = new WebApiRouter(db, tasks);
        _webRoot = webRoot;
    }

    /// <summary>Trạng thái thật của listener — S6 hiện "đang chạy/dừng" (F5, việc 104).</summary>
    public bool IsRunning => _listener?.IsListening == true;

    public void Start(string prefix = "http://localhost:8080/")
    {
        _listener = new HttpListener();
        _listener.Prefixes.Add(prefix);
        _listener.Start();
        _cts = new CancellationTokenSource();
        _ = Task.Run(() => Loop(_cts.Token));
    }

    public void Stop()
    {
        try { _cts?.Cancel(); } catch { }
        try { _listener?.Stop(); } catch { }
        _listener = null;
    }

    public void Dispose() => Stop();

    private async Task Loop(CancellationToken token)
    {
        while (!token.IsCancellationRequested && _listener!.IsListening)
        {
            HttpListenerContext ctx;
            try { ctx = await _listener.GetContextAsync(); }
            catch { break; }
            _ = Task.Run(() => Handle(ctx));
        }
    }

    private void Handle(HttpListenerContext ctx)
    {
        var req = ctx.Request;
        var res = ctx.Response;
        try
        {
            var path = req.Url!.AbsolutePath;
            if (path is "/" or "/index.html") { SendFile(res, "index.html", "text/html; charset=utf-8"); return; }
            if (path.StartsWith("/api/", StringComparison.Ordinal))
            {
                var query = new Dictionary<string, string?>(StringComparer.Ordinal);
                foreach (string? key in req.QueryString.Keys)
                    if (key is not null) query[key] = req.QueryString[key];
                string? body = null;
                if (req.HttpMethod == "POST" && req.HasEntityBody)
                {
                    using var reader = new StreamReader(req.InputStream, req.ContentEncoding);
                    body = reader.ReadToEnd();
                }
                var result = _router.Route(req.HttpMethod, path, query, body);
                var bytes = Encoding.UTF8.GetBytes(result.Json);
                res.StatusCode = result.Status;
                res.ContentType = "application/json; charset=utf-8";
                res.ContentLength64 = bytes.Length;
                res.OutputStream.Write(bytes, 0, bytes.Length);
                res.Close();
                return;
            }
            res.StatusCode = 404;
            res.Close();
        }
        catch (Exception ex)
        {
            try
            {
                var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { error = "Lỗi máy chủ: " + ex.Message },
                    new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
                res.StatusCode = 500;
                res.ContentType = "application/json; charset=utf-8";
                res.ContentLength64 = bytes.Length;
                res.OutputStream.Write(bytes, 0, bytes.Length);
                res.Close();
            }
            catch { }
        }
    }

    private void SendFile(HttpListenerResponse res, string name, string contentType)
    {
        var full = Path.Combine(_webRoot, name);
        if (!File.Exists(full)) { res.StatusCode = 404; res.Close(); return; }
        var bytes = File.ReadAllBytes(full);
        res.ContentType = contentType;
        res.ContentLength64 = bytes.Length;
        res.OutputStream.Write(bytes, 0, bytes.Length);
        res.Close();
    }
}
