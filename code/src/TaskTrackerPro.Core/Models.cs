// Task Tracker Pro Nội thất — V1
// Mô hình dữ liệu theo KE-HOACH.md mục 6 + mục 11 (đã chốt 02/12/2026).
// KHÔNG có ChangeNote ở V1 ("Ghi chú thay đổi" để V2).
// Mã việc TT-000001, trạng thái Mới → Đang làm → Chờ nghiệm thu → Hoàn thành / Hủy.
// Ngày so sánh theo ngày UTC (quy ước chung); hiển thị giờ VN.

namespace TaskTrackerPro.Core;

/// <summary>8 giai đoạn thi công (KE-HOACH mục 2.2). Cột Kanban = giai đoạn, KHÔNG phải trạng thái.</summary>
public enum Stage
{
    KhaoSat = 1,        // Khảo sát + đo đạc
    ThietKe = 2,        // Thiết kế
    BaoGia = 3,         // Báo giá + chốt vật tư
    DatHang = 4,        // Đặt hàng + sản xuất / xuất kho
    ThiCongTho = 5,     // Thi công thô (nề / điện nước đi ngầm) — VIỆC ẨN
    LapDatGo = 6,       // Lắp đặt nội thất gỗ
    HoanThien = 7,      // Hoàn thiện (sơn, vệ sinh)
    NghiemThu = 8       // Nghiệm thu + bàn giao
}

public static class StageNames
{
    public static readonly (Stage Stage, string Name)[] All =
    {
        (Stage.KhaoSat, "Khảo sát + đo đạc"),
        (Stage.ThietKe, "Thiết kế"),
        (Stage.BaoGia, "Báo giá + chốt vật tư"),
        (Stage.DatHang, "Đặt hàng + sản xuất / xuất kho"),
        (Stage.ThiCongTho, "Thi công thô"),
        (Stage.LapDatGo, "Lắp đặt nội thất gỗ"),
        (Stage.HoanThien, "Hoàn thiện"),
        (Stage.NghiemThu, "Nghiệm thu + bàn giao"),
    };

    public static string NameOf(Stage s) => All.First(a => a.Stage == s).Name;

    /// <summary>Việc ẩn = giai đoạn thi công thô (điện nước đi ngầm). Đã chốt theo đề xuất đội thiết kế 02/12.</summary>
    public static bool IsHiddenWork(Stage s) => s == Stage.ThiCongTho;
}

/// <summary>Trạng thái việc V1. "Chờ nghiệm thu" là trạng thái riêng của Task Tracker Pro.</summary>
public enum WorkTaskStatus
{
    Moi = 0,            // Mới (= Todo bên Giao việc)
    DangLam = 1,        // Đang làm (= InProgress)
    ChoNghiemThu = 2,   // Chờ nghiệm thu (mới — khi xuất sang ERP map tạm InProgress + cờ)
    HoanThanh = 3,      // Hoàn thành (= Done)
    Huy = 4             // Hủy (= Cancelled) — giữ lịch sử, không xóa
}

public static class TaskStatusNames
{
    public static string NameOf(WorkTaskStatus s) => s switch
    {
        WorkTaskStatus.Moi => "Mới",
        WorkTaskStatus.DangLam => "Đang làm",
        WorkTaskStatus.ChoNghiemThu => "Chờ nghiệm thu",
        WorkTaskStatus.HoanThanh => "Hoàn thành",
        WorkTaskStatus.Huy => "Hủy",
        _ => s.ToString()
    };
}

public enum Priority { Thap = 0, Thuong = 1, Cao = 2 }

/// <summary>Tên ưu tiên tiếng Việt — KHÔNG dùng Priority.ToString() ("Thuong"/"Thap" không dấu). F9.</summary>
public static class PriorityNames
{
    public static string NameOf(Priority p) => p switch
    {
        Priority.Thap => "Thấp",
        Priority.Thuong => "Thường",
        Priority.Cao => "Cao",
        _ => p.ToString()
    };

    public static Priority FromName(string name) => name switch
    {
        "Thấp" => Priority.Thap,
        "Thường" => Priority.Thuong,
        "Cao" => Priority.Cao,
        _ => Priority.Thuong
    };
}

public enum PhotoKind { Truoc = 0, Trong = 1, Sau = 2 }

public static class PhotoKindNames
{
    public static string NameOf(PhotoKind k) => k switch
    {
        PhotoKind.Truoc => "Trước",
        PhotoKind.Trong => "Trong",
        PhotoKind.Sau => "Sau",
        _ => k.ToString()
    };
}

/// <summary>Trạng thái vật tư V1: chỉ xem + đề xuất / báo thiếu, KHÔNG sửa kho.</summary>
public enum MaterialStatus { DeXuat = 0, DaDuyet = 1, DaXuatKho = 2, Thieu = 3 }

public static class MaterialStatusNames
{
    public static string NameOf(MaterialStatus s) => s switch
    {
        MaterialStatus.DeXuat => "Đề xuất",
        MaterialStatus.DaDuyet => "Đã duyệt",
        MaterialStatus.DaXuatKho => "Đã xuất kho",
        MaterialStatus.Thieu => "Thiếu",
        _ => s.ToString()
    };
}

public enum Role { QuanLy = 0, GiamSat = 1, Tho = 2 }

public static class RoleNames
{
    public static string NameOf(Role r) => r switch
    {
        Role.QuanLy => "Quản lý",
        Role.GiamSat => "Giám sát",
        Role.Tho => "Thợ",
        _ => r.ToString()
    };
}

public sealed class User
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public Role Role { get; set; } = Role.Tho;
    public bool IsActive { get; set; } = true;
}

public sealed class Project
{
    public long Id { get; set; }
    public string Code { get; set; } = "";      // VD: DA-000001 (tự sinh, dãy riêng của dự án)
    public string Name { get; set; } = "";
    public string Customer { get; set; } = "";
    public string Address { get; set; } = "";
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Manager { get; set; } = "";
    public string Status { get; set; } = "Đang làm";
    /// <summary>V1.1: Id đợt mẫu chứa dòng này; null = dữ liệu thật. Đánh dấu theo Id, không theo tên.</summary>
    public long? SampleBatchId { get; set; }
    public bool IsSample => SampleBatchId.HasValue;
}

public sealed class WorkTask
{
    public long Id { get; set; }
    public string Code { get; set; } = "";      // TT-000001, tự sinh tăng tuần tự, không sửa tay
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public long ProjectId { get; set; }
    public string Location { get; set; } = "";  // Vị trí: phòng / khu vực
    public Stage Stage { get; set; } = Stage.KhaoSat;
    public long AssignerId { get; set; }        // Người giao = tài khoản đăng nhập
    public long AssigneeId { get; set; }        // Người làm chính (link tài khoản, không gõ text)
    public long? SupporterId { get; set; }     // Người hỗ trợ (tùy chọn)
    public Priority Priority { get; set; } = Priority.Thuong;
    public WorkTaskStatus Status { get; set; } = WorkTaskStatus.Moi;
    public DateOnly? StartDate { get; set; }
    public DateOnly DueDate { get; set; }       // Hạn xong bắt buộc
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    /// <summary>V1.1: Id đợt mẫu chứa dòng này; null = dữ liệu thật. Đánh dấu theo Id, không theo tên.</summary>
    public long? SampleBatchId { get; set; }
    public bool IsSample => SampleBatchId.HasValue;

    // Trường tính toán (không lưu DB)
    public int ChecklistTotal { get; set; }
    public int ChecklistDone { get; set; }
    public int PhotoCount { get; set; }
    public bool HasMaterialShortage { get; set; }
    public bool IsOverdue => Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)
        && DueDate < DateOnly.FromDateTime(DateTime.UtcNow);

    /// <summary>% xong tính từ checklist, không nhập tay. 0 khi chưa có bước nào.</summary>
    public int ChecklistPercent => ChecklistTotal == 0 ? 0
        : (int)Math.Round(100.0 * ChecklistDone / ChecklistTotal);
}

public sealed class ChecklistItem
{
    public long Id { get; set; }
    public long TaskId { get; set; }
    public string Title { get; set; } = "";
    public int Order { get; set; }
    public bool IsDone { get; set; }
    public DateTime? DoneAtUtc { get; set; }
    public long? DoneById { get; set; }
    /// <summary>V1.1: Id đợt mẫu chứa dòng này; null = dữ liệu thật. Kế thừa từ việc cha.</summary>
    public long? SampleBatchId { get; set; }
    public bool IsSample => SampleBatchId.HasValue;
}

public sealed class Photo
{
    public long Id { get; set; }
    public long TaskId { get; set; }
    /// <summary>Đường dẫn file ngoài DB (tương đối so với thư mục ảnh). DB KHÔNG chứa bytes ảnh.</summary>
    public string RelativePath { get; set; } = "";
    public string ThumbnailPath { get; set; } = "";
    public PhotoKind Kind { get; set; }
    public DateTime TakenAtUtc { get; set; }    // Lấy từ máy, không cho sửa tay
    public long TakenById { get; set; }
    public string Note { get; set; } = "";
    public long FileSizeBytes { get; set; }
    /// <summary>V1.1: Id đợt mẫu chứa dòng này; null = dữ liệu thật. Ảnh mẫu là ảnh giữ chỗ do code tạo.</summary>
    public long? SampleBatchId { get; set; }
    public bool IsSample => SampleBatchId.HasValue;
}

public sealed class MaterialRequest
{
    public long Id { get; set; }
    public long TaskId { get; set; }
    public string Name { get; set; } = "";
    public double Quantity { get; set; }
    public string Unit { get; set; } = "";
    public MaterialStatus Status { get; set; } = MaterialStatus.DeXuat;
    public long RequestedById { get; set; }
    public DateTime RequestedAtUtc { get; set; }
    /// <summary>V1.1: Id đợt mẫu chứa dòng này; null = dữ liệu thật.</summary>
    public long? SampleBatchId { get; set; }
    public bool IsSample => SampleBatchId.HasValue;
}

public sealed class Approval
{
    public long Id { get; set; }
    public long TaskId { get; set; }
    public long ApproverId { get; set; }
    public bool Approved { get; set; }          // true = Duyệt, false = Trả lại sửa
    public string Reason { get; set; } = "";    // Bắt buộc khi trả lại sửa
    public DateTime DecidedAtUtc { get; set; }
    /// <summary>V1.1: Id đợt mẫu chứa dòng này; null = dữ liệu thật.</summary>
    public long? SampleBatchId { get; set; }
    public bool IsSample => SampleBatchId.HasValue;
}

/// <summary>V1.1: trạng thái đợt mẫu. Đã xóa vẫn giữ header làm vết audit, không xóa header.</summary>
public enum SampleBatchStatus { Active = 0, Deleted = 1 }

/// <summary>V1.1: 1 đợt dữ liệu mẫu (tối đa 1 đợt đang bật tại 1 thời điểm).
/// Mã đợt MAU-YYYYMMDD-NN (NN = số thứ tự đợt trong ngày, đợt đầu là 01).</summary>
public sealed class SampleBatch
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public long CreatedById { get; set; }
    public SampleBatchStatus Status { get; set; } = SampleBatchStatus.Active;
    public DateTime? DeletedAtUtc { get; set; }
    /// <summary>Số dòng gốc của đợt (dự án + việc + vật tư). V1.1: 18.</summary>
    public int RootCount { get; set; }
    /// <summary>Số dòng đã xóa khi xóa đợt (để đối chiếu tóm tắt). 0 khi chưa xóa.</summary>
    public int DeletedCount { get; set; }
    public bool IsActive => Status == SampleBatchStatus.Active;
}

public sealed class AuditLog
{
    public long Id { get; set; }
    public long? TaskId { get; set; }
    public long UserId { get; set; }
    public string Action { get; set; } = "";    // tạo / bắt đầu / hoàn thành / nghiệm thu / hủy / mở lại / ...
    public string Detail { get; set; } = "";
    public DateTime AtUtc { get; set; }
}

/// <summary>Cài đặt máy (S6): thư mục, giới hạn ảnh, nhắc sao lưu. Số mặc định đã chốt 02/12: ảnh ~500KB–1MB, nhắc sao lưu 7 ngày.</summary>
public sealed class AppSettings
{
    /// <summary>Ảnh nén tối đa sau khi chụp (bytes). Mặc định 1 MB — đã chốt 02/12 ("~500KB–1MB").</summary>
    public long MaxPhotoBytes { get; set; } = 1_048_576;
    /// <summary>Cảnh báo khi tổng ảnh của 1 dự án vượt ngưỡng (bytes). Mặc định 500 MB, chỉnh được ở Cài đặt.</summary>
    public long ProjectPhotoWarnBytes { get; set; } = 500L * 1024 * 1024;
    /// <summary>Số ngày chưa sao lưu thì hiện cờ vàng. Mặc định 7 — đã chốt 02/12.</summary>
    public int BackupWarnDays { get; set; } = 7;
    public string PhotoFolder { get; set; } = "";
    public string BackupFolder { get; set; } = "";
    public DateTime? LastBackupAtUtc { get; set; }
}

// ---------- V1.3: Kho pha 1 — danh mục vật tư + phiếu nhập/xuất + tồn tự động ----------

/// <summary>V1.3-5: nhóm vật tư trong danh mục kho. Hiện bằng chữ, không dùng icon riêng.</summary>
public enum MaterialGroup { Go = 0, PhuKien = 1, Son = 2, Keo = 3, DienNuoc = 4, Khac = 5 }

public static class MaterialGroupNames
{
    public static string NameOf(MaterialGroup g) => g switch
    {
        MaterialGroup.Go => "Gỗ",
        MaterialGroup.PhuKien => "Phụ kiện",
        MaterialGroup.Son => "Sơn",
        MaterialGroup.Keo => "Keo",
        MaterialGroup.DienNuoc => "Điện nước",
        _ => "Khác"
    };

    /// <summary>Nhóm từ ô Excel: trống hoặc không nhận ra → "Khác" (V1.3-7).</summary>
    public static MaterialGroup ParseOrOther(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return MaterialGroup.Khac;
        var t = text.Trim();
        foreach (MaterialGroup g in Enum.GetValues<MaterialGroup>())
            if (string.Equals(NameOf(g), t, StringComparison.OrdinalIgnoreCase)) return g;
        return MaterialGroup.Khac;
    }
}

/// <summary>V1.3-5: 1 vật tư trong danh mục kho (1 kho xưởng duy nhất, pha 1).
/// Tồn hiện tại KHÔNG lưu — tính từ Tồn đầu + phiếu nhập − phiếu xuất.</summary>
public sealed class Material
{
    public long Id { get; set; }
    public string Code { get; set; } = "";      // VD: GACH-6060 — bắt buộc, duy nhất, không sửa sau khi tạo
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";      // m², tấm, lít, kg, cái…
    public MaterialGroup Group { get; set; } = MaterialGroup.Khac;
    public double OpeningStock { get; set; }     // Tồn đầu — chỉ nhập lúc tạo mới, không sửa sau đó
    public double WarnLevel { get; set; }        // Mức cảnh báo (Tồn thấp). 0 = không đặt mức này
    public double CriticalLevel { get; set; }    // Mức nguy cấp. 0 = không đặt mức này
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>V1.3-5: trạng thái tồn theo 2 mức cảnh báo (chỉ mức > 0 mới tính).
/// Tồn = 0 → Hết hàng; 0 < tồn ≤ mức nguy cấp → Nguy cấp;
/// mức nguy cấp < tồn ≤ mức cảnh báo → Tồn thấp; còn lại → Đủ (không gắn chip).</summary>
public enum StockStatus { Du = 0, TonThap = 1, NguyCap = 2, HetHang = 3 }

public static class StockStatusNames
{
    public static string NameOf(StockStatus s) => s switch
    {
        StockStatus.TonThap => "Tồn thấp",
        StockStatus.NguyCap => "Nguy cấp",
        StockStatus.HetHang => "Hết hàng",
        _ => "Đủ"
    };
}

/// <summary>V1.3-4: loại phiếu kho. 1 phiếu = 1 vật tư (pha 1).</summary>
public enum SlipType { Nhap = 0, Xuat = 1 }

public static class SlipTypeNames
{
    public static string NameOf(SlipType t) => t switch
    {
        SlipType.Nhap => "Nhập",
        SlipType.Xuat => "Xuất",
        _ => t.ToString()
    };
}

/// <summary>V1.3-4: 1 phiếu nhập/xuất kho. Mã tự sinh NK-/XK-000001, không sửa tay.
/// Phiếu đã lưu không sửa/xóa — nhập sai thì tạo phiếu ngược điều chỉnh.
/// PoCode / QuoteCode luôn null ở pha 1, để dành V2 (không hiện trên form).</summary>
public sealed class StockSlip
{
    public long Id { get; set; }
    public string Code { get; set; } = "";      // NK-000001 / XK-000001
    public SlipType Type { get; set; }
    public long MaterialId { get; set; }
    public double Quantity { get; set; }
    public DateOnly SlipDate { get; set; }
    public long? TaskId { get; set; }           // Phiếu xuất: việc thi công (bắt buộc)
    public long? ReceiverId { get; set; }       // Phiếu xuất: người nhận (bắt buộc)
    public string Supplier { get; set; } = "";  // Phiếu nhập: nhà cung cấp (text, không bắt buộc)
    public double? UnitPrice { get; set; }      // Phiếu nhập: đơn giá VND (số nguyên, không bắt buộc)
    public string Note { get; set; } = "";
    public long CreatedById { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string? PoCode { get; set; }         // Pha 2 — luôn null ở pha 1
    public string? QuoteCode { get; set; }      // Pha 2 — luôn null ở pha 1
}
