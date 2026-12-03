// Cầu nối P3 — độc lập trước, gộp sau (KE-HOACH mục 8, THIET-KE-UI mục 8).
// V1 chỉ xuất / nhập file JSON theo định dạng chung, KHÔNG đồng bộ 2 chiều,
// KHÔNG tự nhận đã nối. Trạng thái "Chờ nghiệm thu" không có bên Giao việc:
// khi xuất sang ERP thì map tạm thành InProgress + cờ ChoNghiemThu=true.

using System.Text.Json;

namespace TaskTrackerPro.Core;

public sealed class BridgeTask
{
    public string Code { get; set; } = "";          // TT-000001
    public string? ExternalCode { get; set; }       // NV-000001 khi đã map sang ERP
    public string Title { get; set; } = "";
    public string Project { get; set; } = "";
    public string Location { get; set; } = "";
    public string Assignee { get; set; } = "";
    public string Assigner { get; set; } = "";
    public string DueDate { get; set; } = "";
    public string Status { get; set; } = "";        // Mới / Đang làm / Chờ nghiệm thu / Hoàn thành / Hủy
    public string ErpStatus { get; set; } = "";     // Todo / InProgress / Done / Cancelled (map)
    public bool ChoNghiemThu { get; set; }
    public int ChecklistPercent { get; set; }
    public string Priority { get; set; } = "";      // Thấp / Thường / Cao (tiếng Việt)
    public string Stage { get; set; } = "";         // Tên giai đoạn thi công
    public List<string> PhotoPaths { get; set; } = new();
}

public static class BridgeExport
{
    /// <summary>Map trạng thái Task Tracker → Giao việc ERP.</summary>
    public static string ToErpStatus(WorkTaskStatus s) => s switch
    {
        WorkTaskStatus.Moi => "Todo",
        WorkTaskStatus.DangLam => "InProgress",
        WorkTaskStatus.ChoNghiemThu => "InProgress",   // tạm + cờ ChoNghiemThu
        WorkTaskStatus.HoanThanh => "Done",
        WorkTaskStatus.Huy => "Cancelled",
        _ => "Todo"
    };

    public static WorkTaskStatus FromErpStatus(string erp, bool choNghiemThu) => erp switch
    {
        "Todo" => WorkTaskStatus.Moi,
        "InProgress" => choNghiemThu ? WorkTaskStatus.ChoNghiemThu : WorkTaskStatus.DangLam,
        "Done" => WorkTaskStatus.HoanThanh,
        "Cancelled" => WorkTaskStatus.Huy,
        _ => WorkTaskStatus.Moi
    };

    public static string ExportTasks(TaskService svc, IEnumerable<WorkTask> tasks, string path)
    {
        var items = tasks.Select(t => new BridgeTask
        {
            Code = t.Code,
            Title = t.Title,
            Project = svc.GetProject(t.ProjectId)?.Name ?? "",
            Location = t.Location,
            Assignee = svc.UserName(t.AssigneeId),
            Assigner = svc.UserName(t.AssignerId),
            DueDate = t.DueDate.ToString("yyyy-MM-dd"),
            Status = TaskStatusNames.NameOf(t.Status),
            ErpStatus = ToErpStatus(t.Status),
            ChoNghiemThu = t.Status == WorkTaskStatus.ChoNghiemThu,
            ChecklistPercent = t.ChecklistPercent,
            Priority = PriorityNames.NameOf(t.Priority),
            Stage = StageNames.NameOf(t.Stage),
            PhotoPaths = svc.ListPhotos(t.Id).Select(p => p.RelativePath).ToList()
        }).ToList();
        var json = JsonSerializer.Serialize(new { format = "tasktracker-bridge-v1", exportedAtUtc = DateTime.UtcNow, tasks = items },
            new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
        return path;
    }

    /// <summary>Nhập việc từ file JSON cầu nối (F4 — trước đây chỉ có xuất). Việc đã có mã TT-... thì bỏ qua
    /// (không ghi đè, không trùng mã); dự án/người chưa có thì tạo mới theo tên trong file; ảnh chỉ nhập
    /// đường dẫn trong file (file ảnh phải tự copy sang thư mục ảnh của máy này trước). Trả về (đã nhập, đã bỏ qua).</summary>
    public static (int Imported, int Skipped) ImportTasks(TaskService svc, string path)
    {
        if (!File.Exists(path)) throw new RuleException("Không tìm thấy file nhập cầu nối.");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var root = doc.RootElement;
        if (!root.TryGetProperty("format", out var fmt) || fmt.GetString() != "tasktracker-bridge-v1")
            throw new RuleException("File không phải định dạng cầu nối Task Tracker (tasktracker-bridge-v1).");
        if (!root.TryGetProperty("tasks", out var tasksEl))
            throw new RuleException("File cầu nối không có danh sách việc.");
        var imported = 0;
        var skipped = 0;
        foreach (var el in tasksEl.EnumerateArray())
        {
            var code = el.TryGetProperty("Code", out var c) ? c.GetString() ?? "" : "";
            if (string.IsNullOrWhiteSpace(code)) { skipped++; continue; }
            var (existing, _) = svc.ListTasks(new TaskFilter { Search = code, PageSize = 5 });
            if (existing.Any(t => t.Code == code)) { skipped++; continue; }

            var projectName = el.TryGetProperty("Project", out var p) ? p.GetString() ?? "" : "";
            var project = svc.ListProjects().FirstOrDefault(x => x.Name.Equals(projectName, StringComparison.OrdinalIgnoreCase))
                ?? svc.AddProject(string.IsNullOrWhiteSpace(projectName) ? "Dự án nhập cầu nối" : projectName, "", "", null, null, "");
            var assignee = FindOrCreateUser(svc, el.TryGetProperty("Assignee", out var a) ? a.GetString() ?? "" : "", Role.Tho);
            var title = el.TryGetProperty("Title", out var ti) ? ti.GetString() ?? "" : "";
            if (string.IsNullOrWhiteSpace(title)) { skipped++; continue; }
            var location = el.TryGetProperty("Location", out var l) ? l.GetString() ?? "" : "";
            var due = el.TryGetProperty("DueDate", out var d) && DateOnly.TryParse(d.GetString(), out var dd) ? dd : DateOnly.FromDateTime(DateTime.UtcNow);
            var priority = el.TryGetProperty("Priority", out var pr) ? PriorityNames.FromName(pr.GetString() ?? "") : Priority.Thuong;
            var stage = Stage.KhaoSat;
            if (el.TryGetProperty("Stage", out var st))
            {
                var stageName = st.GetString() ?? "";
                var match = StageNames.All.FirstOrDefault(x => x.Name == stageName);
                if (match != default) stage = match.Stage;
            }
            var choNt = el.TryGetProperty("ChoNghiemThu", out var cn) && cn.GetBoolean();
            var erp = el.TryGetProperty("ErpStatus", out var e) ? e.GetString() ?? "Todo" : "Todo";
            var status = FromErpStatus(erp, choNt);

            var task = svc.AddTask(title, project.Id, string.IsNullOrWhiteSpace(location) ? "Chưa rõ vị trí" : location,
                assignee.Id, due, null, priority, stage, "", null, null, codeOverride: code);
            if (status != WorkTaskStatus.Moi)
            {
                // Nhập giữ đúng trạng thái gốc (không đi qua cổng ảnh/nghiệm thu — dữ liệu nhập đã được duyệt ở bên xuất).
                svc.ForceStatus(task.Id, status);
            }
            imported++;
        }
        return (imported, skipped);
    }

    private static User FindOrCreateUser(TaskService svc, string name, Role role)
    {
        if (string.IsNullOrWhiteSpace(name)) return svc.CurrentUser;
        return svc.ListUsers(activeOnly: false).FirstOrDefault(u => u.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?? svc.AddUser(name.Trim(), role);
    }
}
