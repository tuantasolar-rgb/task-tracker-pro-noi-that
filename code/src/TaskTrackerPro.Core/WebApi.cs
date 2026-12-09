// Web cho thợ trên điện thoại (V1): chỉ xem + cập nhật việc (S0, S3) —
// KHÔNG tạo việc mới trên điện thoại (đã chốt 02/12). Phục vụ từ app desktop
// qua HttpListener, cùng 1 DB SQLite, không server riêng, không đồng bộ cloud.
// Mở trên điện thoại bằng địa chỉ LAN của máy desktop, VD http://192.168.1.10:8080/

using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

namespace TaskTrackerPro.Core;

public sealed class WebApi : IDisposable
{
    private readonly TaskService _svc;
    private readonly PhotoService _photos;
    private readonly string _webRoot;
    // V1.2: DashboardService do app desktop (composition root) truyền vào — WebApi không giữ
    // AppDb nên không tự tạo được (TaskService._db là private, cố tạo TaskService mới cũng
    // thiếu AppDb). App.xaml.cs phải truyền `new DashboardService(AppState.Db, AppState.Tasks)`
    // làm tham số thứ 4; tham số tùy chọn để các call-site cũ (selfcheck, SmokeTest) vẫn biên
    // dịch. Khi chưa được truyền, endpoint dashboard trả 503 tiếng Việt thay vì 500 thô.
    private readonly DashboardService? _dashboard;
    // V1.3: InventoryService do app desktop truyền vào (như DashboardService ở V1.2) —
    // WebApi không giữ AppDb nên không tự tạo được. Khi chưa được truyền, endpoint kho
    // trả 503 tiếng Việt thay vì 500 thô.
    private readonly InventoryService? _inventory;
    // V2: 4 service báo giá/hợp đồng/BOM/Gantt do app desktop truyền vào (như trên).
    // Khi chưa được truyền, endpoint V2 tương ứng trả 503 tiếng Việt thay vì 500 thô.
    private readonly QuoteService? _quotes;
    private readonly BomService? _bom;
    private readonly ContractService? _contracts;
    private readonly GanttService? _gantt;
    private HttpListener? _listener;
    private CancellationTokenSource? _cts;

    public WebApi(TaskService svc, PhotoService photos, string webRoot, DashboardService? dashboard = null, InventoryService? inventory = null,
        QuoteService? quotes = null, BomService? bom = null, ContractService? contracts = null, GanttService? gantt = null)
    {
        _svc = svc;
        _photos = photos;
        _webRoot = webRoot;
        _dashboard = dashboard;
        _inventory = inventory;
        _quotes = quotes;
        _bom = bom;
        _contracts = contracts;
        _gantt = gantt;
    }

    /// <summary>F5 (việc 104): trạng thái thật của listener — S6 hiện "đang chạy/dừng".</summary>
    public bool IsRunning => _listener?.IsListening == true;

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

    /// <summary>Mã từ URL — sai định dạng thì lỗi nghiệp vụ 400 tiếng Việt, không phải 500 thô (O6).</summary>
    private static long ParseId(string s, string label = "Mã việc")
    {
        if (!long.TryParse(s, out var id)) throw new RuleException($"{label} không hợp lệ.");
        return id;
    }

    /// <summary>Chỉ đọc body khi endpoint thật sự cần (checklist/vật tư/ảnh). F3: các endpoint không cần
    /// body (start/submit/reopen) KHÔNG được chạm vào InputStream — chạm vào là HttpListener trả 411
    /// khi request không có Content-Length, dù việc đã đổi trạng thái xong.</summary>
    private JsonElement ReadBodyIfNeeded(HttpListenerRequest req, bool needed)
        => needed ? ReadBody(req) : default;

    /// <summary>V1.2: ngày yyyy-MM-dd từ query string — sai định dạng thì 400 tiếng Việt.</summary>
    private static DateOnly? ParseQueryDate(string? s, string label)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        if (!DateOnly.TryParseExact(s.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            throw new RuleException($"Ngày {label} không hợp lệ (định dạng yyyy-MM-dd).");
        return d;
    }

    /// <summary>V1.2: bộ lọc dashboard từ query string — GET không đọc body (F3).
    /// range: thisweek / last4weeks / last8weeks / custom (mặc định last4weeks); from/to
    /// yyyy-MM-dd chỉ dùng khi custom. userId sai định dạng → 400 tiếng Việt như /today.</summary>
    private (DashboardFilter Filter, User Viewer) ParseDashboardQuery(HttpListenerRequest req)
    {
        var q = req.QueryString["userId"];
        long userId;
        if (q is null) userId = _svc.CurrentUser.Id;
        else if (!long.TryParse(q, out userId)) throw new RuleException("Mã người dùng không hợp lệ.");
        // Viewer cho phạm vi quyền: DashboardService tự dùng viewerOverride (Quản lý thấy tất
        // cả, người khác chỉ việc mình tham gia) — không tạo TaskService mới (thiếu AppDb).
        var viewer = _svc.ListUsers().FirstOrDefault(u => u.Id == userId) ?? _svc.CurrentUser;
        var range = req.QueryString["range"]?.ToLowerInvariant() switch
        {
            "thisweek" => DashboardDateRange.ThisWeek,
            "last8weeks" => DashboardDateRange.Last8Weeks,
            "custom" => DashboardDateRange.Custom,
            _ => DashboardDateRange.Last4Weeks,
        };
        var filter = new DashboardFilter
        {
            ProjectId = long.TryParse(req.QueryString["projectId"], out var pj) ? pj : null,
            AssigneeId = long.TryParse(req.QueryString["assigneeId"], out var ae) ? ae : null,
            Range = range,
            From = ParseQueryDate(req.QueryString["from"], "bắt đầu"),
            To = ParseQueryDate(req.QueryString["to"], "kết thúc"),
        };
        return (filter, viewer);
    }

    /// <summary>V1.2: mô tả bộ lọc in kèm PDF (DashboardPdfWriter strip dấu khi in).</summary>
    private string DashboardFilterDescription(DashboardFilter f)
    {
        var project = f.ProjectId is null ? "Tất cả dự án" : _svc.GetProject(f.ProjectId.Value)?.Name ?? $"Dự án #{f.ProjectId.Value}";
        var person = f.AssigneeId is null ? "Tất cả người làm" : _svc.UserName(f.AssigneeId.Value);
        var (from, to) = f.ResolveRange(DateOnly.FromDateTime(DateTime.Now));
        var range = f.Range switch
        {
            DashboardDateRange.ThisWeek => "Tuần này",
            DashboardDateRange.Last8Weeks => "8 tuần qua",
            DashboardDateRange.Custom => $"Tùy chọn {from:dd/MM/yyyy}–{to:dd/MM/yyyy}",
            _ => "4 tuần qua",
        };
        return $"{project} · {person} · {range}";
    }

    /// <summary>V1.2: DashboardData → JSON camelCase như các endpoint khác.</summary>
    private static object DashboardJson(DashboardData d) => new
    {
        computedAt = d.ComputedAtUtc.ToString("o"),
        d.IsEmpty,
        d.HasActiveSampleBatch,
        d.OpenTotal,
        byStatus = d.ByStatus.Select(s => new { statusId = (int)s.Status, status = TaskStatusNames.NameOf(s.Status), s.Count, s.Percent }),
        overdueByPerson = d.OverdueByPerson.Select(p => new { p.UserId, name = p.UserName, p.Count }),
        completedByWeek = d.CompletedByWeek.Select(w => new { weekStart = w.WeekStart.ToString("yyyy-MM-dd"), w.Count }),
        d.WaitingTotal,
        waitingTop = d.WaitingTop.Select(w => new { w.TaskId, w.Title, project = w.ProjectName, w.DaysWaiting, w.TooLong }),
        byProject = d.ByProject.Select(p => new { p.ProjectId, name = p.ProjectName, p.Percent, p.OverdueCount }),
        shortages = d.Shortages.Select(s => new { s.Name, s.Count, s.TaskId }),
        materialSummary = new { proposed = d.MaterialProposed, approved = d.MaterialApproved, shortage = d.MaterialShortage },
    };

    // ---------- V2: báo giá/hợp đồng/BOM/Gantt trên Web — CHỈ XEM ----------

    /// <summary>V2: người xem trên Web (từ ?userId=, như /today và /dashboard) — sai định dạng thì 400 tiếng Việt.</summary>
    private User ParseViewer(HttpListenerRequest req)
    {
        var q = req.QueryString["userId"];
        if (q is null) return _svc.CurrentUser;
        if (!long.TryParse(q, out var userId)) throw new RuleException("Mã người dùng không hợp lệ.");
        return _svc.ListUsers().FirstOrDefault(u => u.Id == userId) ?? _svc.CurrentUser;
    }

    /// <summary>V2: báo giá/hợp đồng/BOM chỉ Quản lý (thợ không thấy giá/BOM/hợp đồng — ẩn hẳn trên Web UI,
    /// API chặn 403 làm backstop). Trả false + đã gửi 403 khi không phải Quản lý.</summary>
    private static bool RequireManagerViewer(HttpListenerResponse res, User viewer)
    {
        if (viewer.Role == Role.QuanLy) return true;
        SendJson(res, 403, new { error = "Chỉ Quản lý mới xem được báo giá, hợp đồng và định mức vật tư." });
        return false;
    }

    /// <summary>V2: service chưa được app desktop truyền vào thì 503 tiếng Việt (như dashboard/kho).</summary>
    private bool NeedQuotes(HttpListenerResponse res)
    {
        if (_quotes is not null) return true;
        SendJson(res, 503, new { error = "Báo giá chưa sẵn sàng — app desktop chưa khởi tạo dịch vụ báo giá." });
        return false;
    }

    private bool NeedBom(HttpListenerResponse res)
    {
        if (_bom is not null && _quotes is not null) return true;
        SendJson(res, 503, new { error = "Định mức vật tư chưa sẵn sàng — app desktop chưa khởi tạo dịch vụ báo giá." });
        return false;
    }

    private bool NeedContracts(HttpListenerResponse res)
    {
        if (_contracts is not null) return true;
        SendJson(res, 503, new { error = "Hợp đồng chưa sẵn sàng — app desktop chưa khởi tạo dịch vụ hợp đồng." });
        return false;
    }

    private bool NeedGantt(HttpListenerResponse res)
    {
        if (_gantt is not null) return true;
        SendJson(res, 503, new { error = "Gantt chưa sẵn sàng — app desktop chưa khởi tạo dịch vụ Gantt." });
        return false;
    }

    private object QuoteJson(Quote q) => new
    {
        q.Id,
        q.Code,
        q.CustomerName,
        q.CustomerPhone,
        q.CustomerAddress,
        q.ProjectName,
        quoteDate = q.QuoteDate.ToString("dd/MM/yyyy"),
        validUntil = q.ValidUntil.ToString("dd/MM/yyyy"),
        q.ValidDays,
        vatPercent = q.VatPercent,
        depositPercent = q.DepositPercent,
        q.DiscountPercent,
        q.DiscountAmount,
        q.TermsText,
        q.Exclusions,
        q.ExtraUnitPriceNote,
        status = QuoteStatusNames.NameOf(q.Status),
        statusId = (int)q.Status,
        isExpired = q.IsExpired,
        hasProject = q.ProjectId is not null,
        projectId = q.ProjectId,
        grandTotal = _quotes!.ComputeTotals(q.Id).GrandTotal,
        dealId = q.DealId,
    };

    private object QuoteDetailJson(QuoteDetail d)
    {
        var contract = _contracts?.GetContractByQuoteId(d.Quote.Id);
        return new
        {
            quote = QuoteJson(d.Quote),
            deal = new
            {
                d.Deal.Id,
                d.Deal.CustomerName,
                d.Deal.ProjectName,
                stage = DealStageNames.NameOf(d.Deal.Stage),
                stageId = (int)d.Deal.Stage
            },
            groups = d.Groups.Select(g => new
            {
                g.Id,
                g.Name,
                step = TemplateStepNames.NameOf(g.Step),
                stepId = (int)g.Step,
                g.Order
            }),
            items = d.Items.Select(i => new
            {
                i.Id,
                i.GroupId,
                i.Description,
                i.Quantity,
                i.Unit,
                i.UnitPrice,
                type = QuoteItemTypeNames.NameOf(i.Type),
                typeId = (int)i.Type,
                amount = i.Amount,
                i.Order
            }),
            totals = new
            {
                subtotal = d.Totals.Subtotal,
                discount = d.Totals.Discount,
                vat = d.Totals.Vat,
                grandTotal = d.Totals.GrandTotal,
                groupTotals = d.Totals.GroupTotals.Select(gt => new
                {
                    gt.GroupId,
                    gt.Name,
                    materialTotal = gt.MaterialTotal,
                    laborTotal = gt.LaborTotal,
                    total = gt.Total
                })
            },
            history = d.History.Select(h => new
            {
                from = QuoteStatusNames.NameOf(h.FromStatus),
                to = QuoteStatusNames.NameOf(h.ToStatus),
                by = _svc.UserName(h.ChangedById),
                at = h.ChangedAtUtc.ToString("dd/MM/yyyy HH:mm"),
                h.Reason
            }),
            contract = contract is null ? null : new { contract.Id, contract.Code },
        };
    }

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
            t.Id,
            t.Code,
            t.Title,
            t.Description,
            t.Location,
            stage = StageNames.NameOf(t.Stage),
            stageId = (int)t.Stage,
            project = _svc.GetProject(t.ProjectId)?.Name ?? "",
            assignee = _svc.UserName(t.AssigneeId),
            assigner = _svc.UserName(t.AssignerId),
            priority = PriorityNames.NameOf(t.Priority),
            status = TaskStatusNames.NameOf(t.Status),
            statusId = (int)t.Status,
            dueDate = t.DueDate.ToString("dd/MM/yyyy"),
            overdue = t.IsOverdue,
            checklistPercent = t.ChecklistPercent,
            t.ChecklistTotal,
            t.ChecklistDone,
            hasMaterialShortage = t.HasMaterialShortage,
            isSample = t.IsSample, // V1.1: Web hiển thị chip MẪU; không có nút tạo/xóa mẫu trên Web
            checklist = _svc.ListChecklist(t.Id).Select(c => new { c.Id, c.Title, c.IsDone }),
            photos = _svc.ListPhotos(t.Id).Select(p => new
            {
                p.Id,
                kind = PhotoKindNames.NameOf(p.Kind),
                url = "/photos/" + p.RelativePath.Replace(Path.DirectorySeparatorChar, '/'),
                takenAt = p.TakenAtUtc.ToString("dd/MM/yyyy HH:mm"),
                by = _svc.UserName(p.TakenById),
                p.Note,
                isSample = p.IsSample // V1.1: ảnh mẫu hiển thị nhãn "Ảnh mẫu — giữ chỗ"
            }),
            materials = _svc.ListMaterials(t.Id).Select(m => new
            {
                m.Id,
                m.Name,
                m.Quantity,
                m.Unit,
                status = MaterialStatusNames.NameOf(m.Status)
            }),
            approvals = _svc.ListApprovals(t.Id).Select(a => new
            {
                by = _svc.UserName(a.ApproverId),
                approved = a.Approved,
                a.Reason,
                at = a.DecidedAtUtc.ToString("dd/MM/yyyy HH:mm")
            }),
            // V2-7: có biên bản nghiệm thu (khách đã xác nhận) thì Web hiện nút tải PDF biên bản (chỉ Quản lý).
            hasAcceptance = _svc.GetAcceptance(t.Id) is not null,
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
                        overdue = over.Select(TaskJson),
                        today = today.Select(TaskJson),
                        upcoming = upcomingRest.Select(TaskJson),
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
                        overdue = r.Overdue.Count,
                        today = r.Today.Count,
                        soon = r.Soon.Count,
                        waitingTooLong = r.WaitingTooLong.Select(TaskJson),
                        materialShortage = r.MaterialShortage.Select(TaskJson)
                    });
                    return;
                }
            case ["dashboard"]:
                {
                    if (_dashboard is null) { SendJson(res, 503, new { error = "Dashboard chưa sẵn sàng — app desktop chưa khởi tạo dịch vụ dashboard." }); return; }
                    var (filter, viewer) = ParseDashboardQuery(req);
                    SendJson(res, 200, DashboardJson(_dashboard.GetDashboard(filter, viewer)));
                    return;
                }
            case ["dashboard", "export"]:
                {
                    // V1.2: bản PDF web CHỈ có bảng số (không có hình biểu đồ) và chữ không dấu —
                    // giới hạn của PDF tự viết (font Helvetica WinAnsi). Tải file về máy, không mở
                    // cửa sổ in của trình duyệt. GET không đọc body (F3).
                    if (_dashboard is null) { SendJson(res, 503, new { error = "Dashboard chưa sẵn sàng — app desktop chưa khởi tạo dịch vụ dashboard." }); return; }
                    var (filter, viewer) = ParseDashboardQuery(req);
                    var data = _dashboard.GetDashboard(filter, viewer);
                    var pdf = DashboardPdfWriter.Build(data, DashboardFilterDescription(filter), DateTime.Now);
                    res.StatusCode = 200;
                    res.ContentType = "application/pdf";
                    res.AddHeader("Content-Disposition", $"attachment; filename=dashboard-{DateTime.Now:yyyyMMdd}.pdf");
                    res.ContentLength64 = pdf.Length;
                    res.OutputStream.Write(pdf, 0, pdf.Length);
                    res.Close();
                    return;
                }
            case ["tasks"]:
                {
                    var f = new TaskFilter
                    {
                        ProjectId = long.TryParse(req.QueryString["projectId"], out var pj) ? pj : null,
                        AssigneeId = long.TryParse(req.QueryString["assigneeId"], out var ae) ? ae : null,
                        Status = int.TryParse(req.QueryString["status"], out var st) ? (WorkTaskStatus)st : null,
                        // V1.2: drill-down từ dashboard web — lọc quá hạn / hoàn thành trong khoảng
                        // ngày / thiếu vật tư. Không có tham số mới thì hành vi như cũ.
                        Overdue = bool.TryParse(req.QueryString["overdue"], out var od) && od ? true : null,
                        CompletedFrom = ParseQueryDate(req.QueryString["completedFrom"], "hoàn thành từ"),
                        CompletedTo = ParseQueryDate(req.QueryString["completedTo"], "hoàn thành đến"),
                        MaterialShortage = bool.TryParse(req.QueryString["materialShortage"], out var ms) && ms ? true : null,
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
                    var matName = body.GetProperty("name").GetString()!;
                    var isShortage = body.TryGetProperty("shortage", out var s) && s.GetBoolean();
                    _svc.ReportMaterial(ParseId(idStr),
                        matName,
                        body.GetProperty("quantity").GetDouble(),
                        body.TryGetProperty("unit", out var u) ? u.GetString()! : "",
                        isShortage);
                    // V1.3-8: báo thiếu xong hiện ngay 1 dòng kết quả kiểm tra tồn
                    // ("Kho còn X — quản lý sẽ xuất kho cho việc này." / "Kho đã hết — đã đưa
                    // vào danh sách Cần mua."). Chỉ khi báo thiếu và đã có InventoryService.
                    object? stock = null;
                    if (isShortage && _inventory is not null)
                    {
                        var (found, qty, unit) = _inventory.CheckStockByName(matName);
                        stock = new { found, stock = qty, unit };
                    }
                    SendJson(res, 200, new { ok = true, stock });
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
            // ---------- V1.3: kho trên Web — CHỈ XEM, không tạo phiếu/sửa danh mục ----------
            case ["inventory"]:
                {
                    if (_inventory is null) { SendJson(res, 503, new { error = "Kho chưa sẵn sàng — app desktop chưa khởi tạo dịch vụ kho." }); return; }
                    var group = req.QueryString["group"];
                    var status = req.QueryString["status"];
                    var filter = new MaterialFilter
                    {
                        Search = req.QueryString["search"],
                        Group = Enum.TryParse<MaterialGroup>(group, true, out var g) ? g : null,
                        Status = Enum.TryParse<StockStatus>(status, true, out var st) ? st : null,
                    };
                    var items = _inventory.ListMaterials(filter);
                    var (total, low, criticalOrOut) = _inventory.Summary();
                    SendJson(res, 200, new
                    {
                        total,
                        low,
                        criticalOrOut,
                        items = items.Select(x => new
                        {
                            id = x.Material.Id,
                            code = x.Material.Code,
                            name = x.Material.Name,
                            unit = x.Material.Unit,
                            group = MaterialGroupNames.NameOf(x.Material.Group),
                            groupId = (int)x.Material.Group,
                            stock = x.Stock,
                            status = StockStatusNames.NameOf(x.Status),
                            statusId = (int)x.Status,
                            openingStock = x.Material.OpeningStock,
                            warnLevel = x.Material.WarnLevel,
                            criticalLevel = x.Material.CriticalLevel
                        })
                    });
                    return;
                }
            case ["inventory", "needs"]:
                {
                    if (_inventory is null) { SendJson(res, 503, new { error = "Kho chưa sẵn sàng — app desktop chưa khởi tạo dịch vụ kho." }); return; }
                    SendJson(res, 200, _inventory.GetNeedsToBuy().Select(n => new
                    {
                        n.Name,
                        n.Unit,
                        totalQuantity = n.TotalQuantity,
                        tasks = n.Tasks.Select(t => new { taskId = t.TaskId, title = t.Title }),
                        n.MoreTaskCount,
                        materialId = n.MaterialId
                    }));
                    return;
                }
            case ["slips"]:
                {
                    if (_inventory is null) { SendJson(res, 503, new { error = "Kho chưa sẵn sàng — app desktop chưa khởi tạo dịch vụ kho." }); return; }
                    var filter = new SlipFilter
                    {
                        Type = Enum.TryParse<SlipType>(req.QueryString["type"], true, out var tp) ? tp : null,
                        MaterialId = long.TryParse(req.QueryString["materialId"], out var mid) ? mid : null,
                        TaskId = long.TryParse(req.QueryString["taskId"], out var tid) ? tid : null,
                        From = ParseQueryDate(req.QueryString["from"], "bắt đầu"),
                        To = ParseQueryDate(req.QueryString["to"], "kết thúc"),
                        Search = req.QueryString["search"],
                    };
                    var slips = _inventory.ListSlips(filter);
                    SendJson(res, 200, new
                    {
                        total = slips.Count,
                        items = slips.Select(x => new
                        {
                            id = x.Slip.Id,
                            code = x.Slip.Code,
                            type = SlipTypeNames.NameOf(x.Slip.Type),
                            typeId = (int)x.Slip.Type,
                            material = x.MaterialName,
                            materialId = x.Slip.MaterialId,
                            quantity = x.Slip.Quantity,
                            unit = x.MaterialUnit,
                            date = x.Slip.SlipDate.ToString("dd/MM/yyyy"),
                            task = x.TaskTitle,
                            taskId = x.Slip.TaskId,
                            supplier = x.Slip.Supplier,
                            receiver = x.Slip.ReceiverId is null ? "" : _svc.UserName(x.Slip.ReceiverId.Value),
                            createdBy = x.CreatedByName,
                            note = x.Slip.Note,
                            stockAfter = x.StockAfter
                        })
                    });
                    return;
                }
            // ---------- V2: báo giá/hợp đồng/BOM/Gantt trên Web — CHỈ XEM, không tạo/sửa ----------
            case ["quotes"]:
                {
                    if (!NeedQuotes(res)) return;
                    var viewer = ParseViewer(req);
                    if (!RequireManagerViewer(res, viewer)) return;
                    var filter = new QuoteFilter
                    {
                        Status = Enum.TryParse<QuoteStatus>(req.QueryString["status"], true, out var st) ? st : null,
                        Search = req.QueryString["search"],
                    };
                    var list = _quotes!.ListQuotes(filter);
                    SendJson(res, 200, new { total = list.Count, items = list.Select(QuoteJson) });
                    return;
                }
            case ["quotes", var idStr, "pdf"]:
                {
                    if (!NeedQuotes(res)) return;
                    var viewer = ParseViewer(req);
                    if (!RequireManagerViewer(res, viewer)) return;
                    var detail = _quotes!.GetQuoteDetail(ParseId(idStr, "Mã báo giá"));
                    var pdf = QuotePdfWriter.Build(detail.Quote, detail.Groups, detail.Items, detail.Totals, _svc.Settings, DateTime.Now);
                    res.StatusCode = 200;
                    res.ContentType = "application/pdf";
                    res.AddHeader("Content-Disposition", $"attachment; filename={detail.Quote.Code}.pdf");
                    res.ContentLength64 = pdf.Length;
                    res.OutputStream.Write(pdf, 0, pdf.Length);
                    res.Close();
                    return;
                }
            case ["quotes", var idStr, "bom"]:
                {
                    if (!NeedBom(res)) return;
                    var viewer = ParseViewer(req);
                    if (!RequireManagerViewer(res, viewer)) return;
                    var id = ParseId(idStr, "Mã báo giá");
                    var quote = _quotes!.GetQuote(id) ?? throw new RuleException("Báo giá không tồn tại.");
                    var lines = _bom!.ListBomLines(id);
                    var needs = _bom.NeedsSummary(id);
                    SendJson(res, 200, new
                    {
                        quote = QuoteJson(quote),
                        lines = lines.Select(l => new
                        {
                            l.Id,
                            l.QuoteItemId,
                            materialId = l.MaterialId,
                            material = _inventory?.GetMaterial(l.MaterialId)?.Name ?? $"Vật tư #{l.MaterialId}",
                            l.NetQty,
                            l.WastePercent,
                            normQty = l.NormQty,
                            l.Unit,
                            l.UnitPrice,
                            amount = l.Amount,
                            sheetHint = SheetSizes.Hint(l.NormQty, l.Unit)
                        }),
                        needs = needs.Select(n => new
                        {
                            materialId = n.Material.Id,
                            name = n.Material.Name,
                            unit = n.Material.Unit,
                            totalRequired = n.TotalRequired,
                            stock = n.Stock,
                            shortfall = n.Shortfall,
                            enough = n.Shortfall <= 0
                        })
                    });
                    return;
                }
            case ["quotes", var idStr]:
                {
                    if (!NeedQuotes(res)) return;
                    var viewer = ParseViewer(req);
                    if (!RequireManagerViewer(res, viewer)) return;
                    SendJson(res, 200, QuoteDetailJson(_quotes!.GetQuoteDetail(ParseId(idStr, "Mã báo giá"))));
                    return;
                }
            case ["deals"]:
                {
                    if (!NeedQuotes(res)) return;
                    var viewer = ParseViewer(req);
                    if (!RequireManagerViewer(res, viewer)) return;
                    var deals = _quotes!.ListDeals(new DealFilter
                    {
                        Stage = Enum.TryParse<DealStage>(req.QueryString["stage"], true, out var st) ? st : null,
                        Search = req.QueryString["search"],
                    });
                    SendJson(res, 200, deals.Select(x => new
                    {
                        id = x.Deal.Id,
                        customer = x.Deal.CustomerName,
                        phone = x.Deal.CustomerPhone,
                        project = x.Deal.ProjectName,
                        stage = DealStageNames.NameOf(x.Deal.Stage),
                        stageId = (int)x.Deal.Stage,
                        daysInStage = x.DaysInStage,
                        quote = x.LatestQuote is null ? null : new
                        {
                            id = x.LatestQuote.Id,
                            code = x.LatestQuote.Code,
                            status = QuoteStatusNames.NameOf(x.LatestQuote.Status),
                            statusId = (int)x.LatestQuote.Status,
                            grandTotal = _quotes.ComputeTotals(x.LatestQuote.Id).GrandTotal
                        }
                    }));
                    return;
                }
            case ["contracts"]:
                {
                    if (!NeedContracts(res)) return;
                    var viewer = ParseViewer(req);
                    if (!RequireManagerViewer(res, viewer)) return;
                    SendJson(res, 200, _contracts!.ListContracts().Select(x => new
                    {
                        id = x.Contract.Id,
                        code = x.Contract.Code,
                        customer = x.Contract.CustomerName,
                        project = x.Contract.ProjectName,
                        totalValue = x.Contract.TotalValue,
                        signDate = x.Contract.SignDate?.ToString("dd/MM/yyyy"),
                        status = ContractStatusNames.NameOf(x.Contract.Status),
                        statusId = (int)x.Contract.Status,
                        cancelReason = x.Contract.CancelReason,
                        paidTotal = x.PaidTotal,
                        remainingTotal = x.RemainingTotal,
                        nextDueDate = x.NextDueDate?.ToString("dd/MM/yyyy")
                    }));
                    return;
                }
            case ["contracts", var idStr]:
                {
                    if (!NeedContracts(res)) return;
                    var viewer = ParseViewer(req);
                    if (!RequireManagerViewer(res, viewer)) return;
                    var c = _contracts!.GetContract(ParseId(idStr, "Mã hợp đồng")) ?? throw new RuleException("Hợp đồng không tồn tại.");
                    var quote = _quotes?.GetQuote(c.QuoteId);
                    var installments = _contracts.ListInstallments(c.Id);
                    var attachments = _contracts.ListAttachments(c.Id);
                    SendJson(res, 200, new
                    {
                        id = c.Id,
                        code = c.Code,
                        quoteId = c.QuoteId,
                        quoteCode = quote?.Code,
                        customer = c.CustomerName,
                        project = c.ProjectName,
                        totalValue = c.TotalValue,
                        signDate = c.SignDate?.ToString("dd/MM/yyyy"),
                        status = ContractStatusNames.NameOf(c.Status),
                        statusId = (int)c.Status,
                        cancelReason = c.CancelReason,
                        paidTotal = installments.Where(i => i.Status == InstallmentStatus.DaThu).Sum(i => i.Amount),
                        remainingTotal = installments.Where(i => i.Status == InstallmentStatus.ChuaThu).Sum(i => i.Amount),
                        installments = installments.Select(i => new
                        {
                            i.Id,
                            i.Order,
                            i.Amount,
                            dueDate = i.DueDate.ToString("dd/MM/yyyy"),
                            status = InstallmentStatusNames.NameOf(i.Status),
                            statusId = (int)i.Status,
                            paidAt = i.PaidAtUtc?.ToString("dd/MM/yyyy HH:mm"),
                            paymentMethod = i.PaymentMethod
                        }),
                        attachments = attachments.Select(a => new
                        {
                            a.Id,
                            a.FileName,
                            fileSize = a.FileSizeBytes,
                            url = "/photos/" + a.RelativePath.Replace(Path.DirectorySeparatorChar, '/'),
                            uploadedAt = a.UploadedAtUtc.ToString("dd/MM/yyyy HH:mm"),
                            uploadedBy = _svc.UserName(a.UploadedById)
                        })
                    });
                    return;
                }
            case ["contracts", var idStr, "pdf"]:
                {
                    // V2: tải PDF hợp đồng trên Web (chỉ xem — cùng file như nút "Xuất hợp đồng (PDF)" trên desktop).
                    if (!NeedContracts(res)) return;
                    var viewer = ParseViewer(req);
                    if (!RequireManagerViewer(res, viewer)) return;
                    var c = _contracts!.GetContract(ParseId(idStr, "Mã hợp đồng")) ?? throw new RuleException("Hợp đồng không tồn tại.");
                    var quote = _quotes?.GetQuote(c.QuoteId) ?? throw new RuleException("Báo giá gốc không tồn tại.");
                    var pdf = ContractPdfWriter.Build(c, quote, _contracts.ListInstallments(c.Id), _svc.Settings, DateTime.Now);
                    res.StatusCode = 200;
                    res.ContentType = "application/pdf";
                    res.AddHeader("Content-Disposition", $"attachment; filename={c.Code}.pdf");
                    res.ContentLength64 = pdf.Length;
                    res.OutputStream.Write(pdf, 0, pdf.Length);
                    res.Close();
                    return;
                }
            case ["gantt"]:
                {
                    if (!NeedGantt(res)) return;
                    var viewer = ParseViewer(req);
                    if (!long.TryParse(req.QueryString["projectId"], out var projectId))
                        throw new RuleException("Thiếu mã dự án (projectId).");
                    var project = _svc.GetProject(projectId) ?? throw new RuleException("Dự án không tồn tại.");
                    var rows = _gantt!.GetGantt(projectId);
                    // Thợ chỉ thấy việc mình tham gia (như VisibleToUserId ở /tasks); Quản lý thấy tất cả.
                    if (viewer.Role != Role.QuanLy)
                        rows = rows.Where(r => r.Task.AssigneeId == viewer.Id || r.Task.AssignerId == viewer.Id || r.Task.SupporterId == viewer.Id).ToList();
                    SendJson(res, 200, new
                    {
                        project = new { project.Id, project.Code, project.Name, project.Customer },
                        hasBaseline = _gantt.HasBaseline(projectId),
                        rows = rows.Select(r => new
                        {
                            taskId = r.Task.Id,
                            code = r.Task.Code,
                            title = r.Task.Title,
                            stage = StageNames.NameOf(r.Task.Stage),
                            stageId = (int)r.Task.Stage,
                            assignee = _svc.UserName(r.Task.AssigneeId),
                            baselineStart = r.BaselineStart?.ToString("dd/MM/yyyy"),
                            baselineEnd = r.BaselineEnd?.ToString("dd/MM/yyyy"),
                            dueDate = r.Task.DueDate.ToString("dd/MM/yyyy"),
                            actualPercent = r.ActualPercent,
                            plannedPercent = r.PlannedPercent,
                            flag = GanttFlagNames.NameOf(r.Flag),
                            flagId = (int)r.Flag
                        })
                    });
                    return;
                }
            case ["tasks", var idStr, "acceptance.pdf"]:
                {
                    var viewer = ParseViewer(req);
                    if (!RequireManagerViewer(res, viewer)) return;
                    var t = _svc.GetTask(ParseId(idStr)) ?? throw new RuleException("Việc không tồn tại.");
                    var acc = _svc.GetAcceptance(t.Id) ?? throw new RuleException("Việc này chưa có biên bản nghiệm thu — quản lý ghi nhận khách xác nhận trước.");
                    var project = _svc.GetProject(t.ProjectId) ?? throw new RuleException("Dự án không tồn tại.");
                    var pdf = AcceptancePdfWriter.Build(project, t, _svc.ListChecklist(t.Id), _svc.ListPhotos(t.Id),
                        acc, _svc.UserName(acc.ConfirmedByManagerId), DateTime.Now);
                    res.StatusCode = 200;
                    res.ContentType = "application/pdf";
                    res.AddHeader("Content-Disposition", $"attachment; filename=bien-ban-nghiem-thu-{t.Code}.pdf");
                    res.ContentLength64 = pdf.Length;
                    res.OutputStream.Write(pdf, 0, pdf.Length);
                    res.Close();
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
