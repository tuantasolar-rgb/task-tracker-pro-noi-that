// Web cho thợ trên điện thoại (V1): chỉ xem + cập nhật việc (S0, S3) —
// KHÔNG tạo việc mới trên điện thoại (đã chốt 02/12). Phục vụ từ app desktop
// qua HttpListener, cùng 1 DB SQLite, không server riêng, không đồng bộ cloud.
// Mở trên điện thoại bằng địa chỉ LAN của máy desktop, VD http://192.168.1.10:8080/

using System.Net;
using System.Text;
using System.Text.Json;

namespace TaskTrackerPro.Core;

public sealed class WebApi : IDisposable
{
    private readonly TaskService _svc;
    private readonly PhotoService _photos;
    private readonly string _webRoot;
    private HttpListener? _listener;
    private CancellationTokenSource? _cts;

    public WebApi(TaskService svc, PhotoService photos, string webRoot)
    {
        _svc = svc;
        _photos = photos;
        _webRoot = webRoot;
    }

    public void Start(string prefix = "http://localhost:8080/")
    {
        _listener = new HttpListener();
        _listener.Prefixes.Add(prefix);
        _listener.Start();
        _cts = new CancellationTokenSource();
        _ = Task.Run(() => Loop(_cts.Token));
    }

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

    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private void Handle(HttpListenerContext ctx)
    {
        var req = ctx.Request;
        var res = ctx.Response;
        try
        {
            var path = req.Url!.AbsolutePath;
            if (path is "/" or "/index.html") { SendFile(res, "index.html", "text/html; charset=utf-8"); return; }
            if (path is "/app.js") { SendFile(res, "app.js", "text/javascript; charset=utf-8"); return; }
            if (path is "/styles.css") { SendFile(res, "styles.css", "text/css; charset=utf-8"); return; }
            if (path.StartsWith("/photos/", StringComparison.Ordinal))
            {
                var rel = Uri.UnescapeDataString(path["/photos/".Length..]).Replace('/', Path.DirectorySeparatorChar);
                var full = Path.GetFullPath(Path.Combine(_svc.Settings.PhotoFolder, rel));
                var root = Path.GetFullPath(_svc.Settings.PhotoFolder);
                if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(full)) { res.StatusCode = 404; res.Close(); return; }
                res.ContentType = "image/jpeg";
                var bytes = File.ReadAllBytes(full);
                res.ContentLength64 = bytes.Length;
                res.OutputStream.Write(bytes, 0, bytes.Length);
                res.Close();
                return;
            }
            if (path.StartsWith("/api/", StringComparison.Ordinal)) { HandleApi(ctx); return; }
            res.StatusCode = 404;
            res.Close();
        }
        catch (RuleException ex) { SendJson(res, 400, new { error = ex.Message }); }
        catch (FormatException) { SendJson(res, 400, new { error = "Dữ liệu gửi lên sai định dạng." }); }
        catch (InvalidOperationException) { SendJson(res, 400, new { error = "Dữ liệu gửi lên thiếu trường bắt buộc." }); }
        catch (KeyNotFoundException) { SendJson(res, 400, new { error = "Dữ liệu gửi lên thiếu trường bắt buộc." }); }
        catch (Exception ex) { SendJson(res, 500, new { error = "Lỗi máy chủ: " + ex.Message }); }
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

    private static void SendJson(HttpListenerResponse res, int status, object obj)
    {
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(obj, JsonOpts));
        res.StatusCode = status;
        res.ContentType = "application/json; charset=utf-8";
        res.ContentLength64 = bytes.Length;
        res.OutputStream.Write(bytes, 0, bytes.Length);
        res.Close();
    }

    private static JsonElement ReadBody(HttpListenerRequest req)
    {
        using var sr = new StreamReader(req.InputStream, Encoding.UTF8);
        var text = sr.ReadToEnd();
        return string.IsNullOrWhiteSpace(text) ? default : JsonDocument.Parse(text).RootElement;
    }

    /// <summary>Mã việc từ URL — sai định dạng thì lỗi nghiệp vụ 400 tiếng Việt, không phải 500 thô (O6).</summary>
    private static long ParseId(string s)
    {
        if (!long.TryParse(s, out var id)) throw new RuleException("Mã việc không hợp lệ.");
        return id;
    }

    /// <summary>Chỉ đọc body khi endpoint thật sự cần (checklist/vật tư/ảnh). F3: các endpoint không cần
    /// body (start/submit/reopen) KHÔNG được chạm vào InputStream — chạm vào là HttpListener trả 411
    /// khi request không có Content-Length, dù việc đã đổi trạng thái xong.</summary>
    private JsonElement ReadBodyIfNeeded(HttpListenerRequest req, bool needed)
        => needed ? ReadBody(req) : default;

    private void HandleApi(HttpListenerContext ctx)
    {
        var req = ctx.Request;
        var res = ctx.Response;
        var seg = req.Url!.AbsolutePath["/api/".Length..].Split('/', StringSplitOptions.RemoveEmptyEntries);
        // F3: chỉ đọc body với endpoint cần body (checklist / material / photo).
        var needsBody = seg is ["tasks", _, "checklist"] or ["tasks", _, "material"] or ["tasks", _, "photo"];
        var body = req.HttpMethod == "POST" ? ReadBodyIfNeeded(req, needsBody) : default;

        object TaskJson(WorkTask t) => new
        {
            t.Id, t.Code, t.Title, t.Description, t.Location,
            stage = StageNames.NameOf(t.Stage), stageId = (int)t.Stage,
            project = _svc.GetProject(t.ProjectId)?.Name ?? "",
            assignee = _svc.UserName(t.AssigneeId), assigner = _svc.UserName(t.AssignerId),
            priority = PriorityNames.NameOf(t.Priority), status = TaskStatusNames.NameOf(t.Status), statusId = (int)t.Status,
            dueDate = t.DueDate.ToString("dd/MM/yyyy"), overdue = t.IsOverdue,
            checklistPercent = t.ChecklistPercent, t.ChecklistTotal, t.ChecklistDone,
            hasMaterialShortage = t.HasMaterialShortage,
            isSample = t.IsSample, // V1.1: Web hiển thị chip MẪU; không có nút tạo/xóa mẫu trên Web
            checklist = _svc.ListChecklist(t.Id).Select(c => new { c.Id, c.Title, c.IsDone }),
            photos = _svc.ListPhotos(t.Id).Select(p => new
            {
                p.Id, kind = PhotoKindNames.NameOf(p.Kind),
                url = "/photos/" + p.RelativePath.Replace(Path.DirectorySeparatorChar, '/'),
                takenAt = p.TakenAtUtc.ToString("dd/MM/yyyy HH:mm"), by = _svc.UserName(p.TakenById), p.Note,
                isSample = p.IsSample // V1.1: ảnh mẫu hiển thị nhãn "Ảnh mẫu — giữ chỗ"
            }),
            materials = _svc.ListMaterials(t.Id).Select(m => new
            {
                m.Id, m.Name, m.Quantity, m.Unit, status = MaterialStatusNames.NameOf(m.Status)
            }),
            approvals = _svc.ListApprovals(t.Id).Select(a => new
            {
                by = _svc.UserName(a.ApproverId), approved = a.Approved, a.Reason,
                at = a.DecidedAtUtc.ToString("dd/MM/yyyy HH:mm")
            })
        };

        switch (seg)
        {
            case ["today"]:
            {
                // O6: mã người dùng sai định dạng thì 400 tiếng Việt, không 500 thô và không im lặng dùng người khác.
                var q = req.QueryString["userId"];
                long userId;
                if (q is null) userId = _svc.CurrentUser.Id;
                else if (!long.TryParse(q, out userId)) throw new RuleException("Mã người dùng không hợp lệ.");
                var (over, today, upcoming) = _svc.TodayFor(userId);
                // F6: tách nhóm Chờ nghiệm thu ra khỏi Sắp tới để Web hiện đủ 4 nhóm như WPF.
                var waiting = upcoming.Where(t => t.Status == WorkTaskStatus.ChoNghiemThu).ToList();
                var upcomingRest = upcoming.Where(t => t.Status != WorkTaskStatus.ChoNghiemThu).ToList();
                SendJson(res, 200, new
                {
                    overdue = over.Select(TaskJson), today = today.Select(TaskJson), upcoming = upcomingRest.Select(TaskJson),
                    waiting = waiting.Select(TaskJson)
                });
                return;
            }
            case ["projects"]:
                SendJson(res, 200, _svc.ListProjects().Select(p => new { p.Id, p.Code, p.Name, p.Customer, p.Address }));
                return;
            case ["users"]:
                SendJson(res, 200, _svc.ListUsers().Select(u => new { u.Id, u.Name, role = RoleNames.NameOf(u.Role) }));
                return;
            case ["reminders"]:
            {
                var r = _svc.GetReminders(_svc.CurrentUser.Id);
                SendJson(res, 200, new
                {
                    overdue = r.Overdue.Count, today = r.Today.Count, soon = r.Soon.Count,
                    waitingTooLong = r.WaitingTooLong.Select(TaskJson),
                    materialShortage = r.MaterialShortage.Select(TaskJson)
                });
                return;
            }
            case ["tasks"]:
            {
                var f = new TaskFilter
                {
                    ProjectId = long.TryParse(req.QueryString["projectId"], out var pj) ? pj : null,
                    Status = int.TryParse(req.QueryString["status"], out var st) ? (WorkTaskStatus)st : null,
                    Search = req.QueryString["search"],
                    Page = int.TryParse(req.QueryString["page"], out var pg) ? pg : 1,
                    PageSize = 50
                };
                var (items, total) = _svc.ListTasks(f);
                SendJson(res, 200, new { total, items = items.Select(TaskJson) });
                return;
            }
            case ["tasks", var idStr]:
            {
                var t = _svc.GetTask(ParseId(idStr)) ?? throw new RuleException("Việc không tồn tại.");
                SendJson(res, 200, TaskJson(t));
                return;
            }
            case ["tasks", var idStr, "start"]:
                _svc.StartTask(ParseId(idStr));
                SendJson(res, 200, new { ok = true });
                return;
            case ["tasks", var idStr, "reopen"]:
                // F8: nút "Mở lại việc" trên Web đã hiện nhưng không có endpoint (404).
                _svc.ReopenTask(ParseId(idStr));
                SendJson(res, 200, new { ok = true });
                return;
            case ["tasks", var idStr, "submit"]:
            {
                var reason = _svc.SubmitApprovalBlockReason(ParseId(idStr));
                if (reason is not null) throw new RuleException(reason);
                _svc.SubmitForApproval(ParseId(idStr));
                SendJson(res, 200, new { ok = true });
                return;
            }
            case ["tasks", var idStr, "checklist"]:
            {
                var itemId = body.GetProperty("itemId").GetInt64();
                var done = body.GetProperty("done").GetBoolean();
                _svc.SetChecklistDone(itemId, done);
                SendJson(res, 200, new { ok = true });
                return;
            }
            case ["tasks", var idStr, "material"]:
            {
                _svc.ReportMaterial(ParseId(idStr),
                    body.GetProperty("name").GetString()!,
                    body.GetProperty("quantity").GetDouble(),
                    body.TryGetProperty("unit", out var u) ? u.GetString()! : "",
                    body.TryGetProperty("shortage", out var s) && s.GetBoolean());
                SendJson(res, 200, new { ok = true });
                return;
            }
            case ["tasks", var idStr, "photo"]:
            {
                var kind = (PhotoKind)body.GetProperty("kind").GetInt32();
                var data = Convert.FromBase64String(body.GetProperty("data").GetString()!);
                var note = body.TryGetProperty("note", out var n) ? n.GetString()! : "";
                if (data.Length > _svc.Settings.MaxPhotoBytes)
                    throw new RuleException($"Ảnh {data.Length / 1024} KB vượt giới hạn {_svc.Settings.MaxPhotoBytes / 1024} KB — app đã nén ở máy trước khi gửi.");
                var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".jpg");
                File.WriteAllBytes(tmp, data);
                try { _photos.Store(ParseId(idStr), tmp, kind, note); }
                finally { File.Delete(tmp); }
                SendJson(res, 200, new { ok = true });
                return;
            }
            default:
                res.StatusCode = 404;
                res.Close();
                return;
        }
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _listener?.Stop();
        _listener?.Close();
    }
}
