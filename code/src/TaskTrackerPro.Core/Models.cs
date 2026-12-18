// Task Tracker Pro Nội thất — BẢN XÂY LẠI v3.0.0 (nhánh rebuild, việc 112, ticket R1).
// Mô hình dữ liệu viết lại từ schema 2.1.0 (main): giữ nguyên mọi thực thể V1/V2/V2-14
// + bổ sung R1 (schema mới §3 kế hoạch 110): AvgCost, Slip Status/UnitCost, VatRate/
// MaterialId dòng báo giá, LaborCost, Role Sale/ThuKho + bảng Roles/RolePermissions,
// 4 bảng mới Reservations/ChangeOrders/Suppliers/ContractTemplates, PaymentInstallments
// mở rộng Percent/Milestone/QuoteId, ChecklistItem.Weight.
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

public enum Role { QuanLy = 0, GiamSat = 1, Tho = 2, Sale = 3, ThuKho = 4 }

public static class RoleNames
{
    public static string NameOf(Role r) => r switch
    {
        Role.QuanLy => "Quản lý",
        Role.GiamSat => "Giám sát",
        Role.Tho => "Thợ",
        Role.Sale => "Sale",
        Role.ThuKho => "Thủ kho",
        _ => r.ToString()
    };
}

public sealed class User
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public Role Role { get; set; } = Role.Tho;
    public bool IsActive { get; set; } = true;
    /// <summary>R1: vai trò theo bảng Roles (null = chưa gán — dùng Role enum).
    /// Vai trò tự thêm ở S6 chỉ tồn tại ở đây; Role enum không mở rộng được lúc chạy.</summary>
    public long? RoleId { get; set; }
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
    /// <summary>R1: chi phí nhân công của việc (VNĐ, §C-S3/S5 spec V2.1 — phục vụ P&amp;L S17).
    /// Nhập tổng tiền trực tiếp theo từng việc.</summary>
    public double LaborCost { get; set; }
    /// <summary>V1.1: Id đợt mẫu chứa dòng này; null = dữ liệu thật. Đánh dấu theo Id, không theo tên.</summary>
    public long? SampleBatchId { get; set; }
    public bool IsSample => SampleBatchId.HasValue;

    // Trường tính toán (không lưu DB)
    public int ChecklistTotal { get; set; }
    public int ChecklistDone { get; set; }
    public int PhotoCount { get; set; }
    public bool HasMaterialShortage { get; set; }
    /// <summary>R5: tên dự án + tên người làm hiển thị (đọc kèm trong SELECT của
    /// TaskService để S1 khỏi truy vấn N+1; không lưu DB).</summary>
    public string ProjectName { get; set; } = "";
    public string AssigneeName { get; set; } = "";
    // Việc 150 (F9/R11): "quá hạn" = hạn < hôm nay theo giờ VN (STD-N4).
    public bool IsOverdue => Status is not (WorkTaskStatus.HoanThanh or WorkTaskStatus.Huy)
        && DueDate < LocalDate.Today();

    /// <summary>
    /// % xong tính từ checklist, không nhập tay. 0 khi chưa có bước nào.
    /// Dùng công thức chung duy nhất <see cref="TaskService.WeightedChecklistPercent(int, int)"/>
    /// (§D4) — S0/S1/S2/S3/S4 không tính lại.
    /// </summary>
    public int ChecklistPercent => TaskService.WeightedChecklistPercent(ChecklistDone, ChecklistTotal);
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
    /// <summary>R1 (V2-15 §D4): trọng số bước checklist khi tính % xong theo trọng số.
    /// Mặc định 1 (mọi bước nặng như nhau); DB cũ migration nhận 1.</summary>
    public int Weight { get; set; } = 1;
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
    /// <summary>R6: tên người thực hiện — chỉ đọc kèm khi liệt kê lịch sử, không lưu DB.</summary>
    public string UserName { get; set; } = "";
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
    /// <summary>V2: thông tin công ty in đầu báo giá/hợp đồng (S12/S14). Nhập ở Cài đặt (S6);
    /// trống thì PDF hiện "Chưa nhập thông tin công ty — vào Cài đặt", không tự bịa.</summary>
    public string CompanyName { get; set; } = "";
    public string CompanyAddress { get; set; } = "";
    public string CompanyContact { get; set; } = "";
    public bool HasCompanyInfo => !string.IsNullOrWhiteSpace(CompanyName);

    /// <summary>R2 (Q4, spec V2.1 §C-S6/§F1): ngưỡng biên lợi nhuận vàng/đỏ là THAM SỐ S6,
    /// Admin sửa được. Giá trị mặc định duy nhất nằm ở 2 hằng này — code tính toán (R17)
    /// đọc từ AppSettings, KHÔNG được hard-code 22/10.</summary>
    public const int DefaultMarginWarnPercent = 22;
    public const int DefaultMarginRedPercent = 10;

    /// <summary>R2: biên dưới mức này thì cờ vàng (S17). Mặc định = DefaultMarginWarnPercent.</summary>
    public int MarginWarnPercent { get; set; } = DefaultMarginWarnPercent;
    /// <summary>R2: biên dưới mức này thì cờ đỏ — mức TẠM, chờ đối chiếu số liệu thật của
    /// xưởng (Q4). Mặc định = DefaultMarginRedPercent. Nhãn "TẠM" ở S6 hiện tới khi Chủ tịch chốt cứng.</summary>
    public int MarginRedPercent { get; set; } = DefaultMarginRedPercent;

    /// <summary>R3 (A6): % VAT mặc định của báo giá mới — tham số S6, không hard-code 10
    /// trong code tính toán. Giá trị 10% là mặc định duy nhất (quyết Giám đốc V2-12 điểm 1);
    /// báo giá đã lưu giữ VatPercent riêng của nó.</summary>
    public double DefaultVatPercent { get; set; } = 10;

    /// <summary>R3 (A6, N6): thời hạn bảo hành mặc định — kết cấu 24 tháng, phụ kiện 12 tháng.
    /// Tham số S6; ngày nghiệm thu bàn giao (Acceptance) là đầu vào, ticket bảo hành V2.1+.</summary>
    public int WarrantyMonthsStructure { get; set; } = 24;
    public int WarrantyMonthsAccessory { get; set; } = 12;

    /// <summary>Hạn bảo hành tính từ ngày nghiệm thu bàn giao theo loại hạng mục.</summary>
    public DateOnly WarrantyEndDate(DateOnly acceptanceDate, bool structure) =>
        acceptanceDate.AddMonths(structure ? WarrantyMonthsStructure : WarrantyMonthsAccessory);

    /// <summary>R5 (§D5 spec V2-15): ngưỡng tải Workload — số việc Đang làm tối đa
    /// của 1 người trong 1 ngày trước khi ô lưới vàng (vượt 1,5× thì đỏ).
    /// Mặc định 3, đổi được trong S6 (nhóm Chung, chỉ Quản lý).</summary>
    public int WorkloadDailyThreshold { get; set; } = Workload.DefaultDailyThreshold;

    /// <summary>R2: validation ngưỡng biên S6 — số nguyên 0–100, mức đỏ &lt; mức vàng.
    /// Trả null khi hợp lệ, ngược lại trả thông báo lỗi tiếng Việt (sai thì lỗi + không lưu).</summary>
    public static string? ValidateMarginThresholds(int warnPercent, int redPercent)
    {
        if (warnPercent < 0 || warnPercent > 100) return "Ngưỡng vàng phải là số nguyên từ 0 đến 100.";
        if (redPercent < 0 || redPercent > 100) return "Ngưỡng đỏ phải là số nguyên từ 0 đến 100.";
        if (redPercent >= warnPercent) return "Ngưỡng đỏ phải nhỏ hơn ngưỡng vàng.";
        return null;
    }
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
    /// <summary>R1: giá vốn bình quân gia quyền (VNĐ, §D4 spec V2.1 — mẫu KiotViet).
    /// Tính lại mỗi lần phiếu nhập Hoàn thành; phiếu nhập cũ không đơn giá không tham gia.</summary>
    public double AvgCost { get; set; }
    /// <summary>Việc 130 W4 (quyết Sóng 0 số 11 + L-09 mục R13): đơn giá đề xuất
    /// của vật tư (VNĐ, số nguyên). Chỉ là GỢI Ý — S12 dùng làm đơn giá gợi ý thay
    /// AvgCost; null = chưa nhập. Nhập/sửa ở S8 (ô "Đơn giá đề xuất" trong tab
    /// Thông tin); S6 không có chỗ sửa vật tư nên không có ô nhập ở đó.</summary>
    public long? SuggestedPrice { get; set; }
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

/// <summary>R1: trạng thái phiếu kho (Q-K4 spec V2.1). Lưu tạm = chưa trừ/cộng tồn;
/// Hoàn thành = đã trừ/cộng tồn; Đã hủy = phiếu hủy (giữ lịch sử).
/// R9: mặc định tạo mới là Lưu tạm (chưa trừ/cộng tồn — quy tắc K3);
/// phiếu cũ migration thành Hoàn thành (giữ nguyên số tồn đã tính).</summary>
public enum SlipStatus { LuuTam = 0, HoanThanh = 1, DaHuy = 2 }

public static class SlipStatusNames
{
    public static string NameOf(SlipStatus s) => s switch
    {
        SlipStatus.LuuTam => "Lưu tạm",
        SlipStatus.HoanThanh => "Hoàn thành",
        SlipStatus.DaHuy => "Đã hủy",
        _ => s.ToString()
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
    /// <summary>R1: trạng thái phiếu. Phiếu cũ migration thành Hoàn thành.
    /// R9: phiếu mới tạo ở Lưu tạm (chưa trừ/cộng tồn — quy tắc K3).</summary>
    public SlipStatus Status { get; set; } = SlipStatus.LuuTam;
    /// <summary>R1: snapshot giá vốn tại lúc phiếu xuất Hoàn thành (= AvgCost lúc đó),
    /// dùng cho P&amp;L, không tính lại sau. Phiếu nhập để null.</summary>
    public double? UnitCost { get; set; }
    /// <summary>R9: ngày hoàn thành phiếu (bấm [Hoàn thành] ở S9) — hộp chi tiết S9
    /// hiện "ngày hoàn thành + người hoàn thành (nếu có)". Null khi còn Lưu tạm/Đã hủy.</summary>
    public DateTime? CompletedAtUtc { get; set; }
    /// <summary>R9: người bấm [Hoàn thành] (Id Users). Null khi chưa hoàn thành.</summary>
    public long? CompletedById { get; set; }
    public string Note { get; set; } = "";
    public long CreatedById { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    /// <summary>V2-14: báo giá sinh ra phiếu XK này (tự sinh từ báo giá / máy tính BOM);
    /// phiếu nhập tay / xuất tay để null.</summary>
    public long? QuoteId { get; set; }
    public string? PoCode { get; set; }         // Pha 2 — luôn null ở pha 1
    public string? QuoteCode { get; set; }      // Pha 2 — luôn null ở pha 1
}

// ---------- V2: Báo giá / hợp đồng pha 1 ----------

/// <summary>V2-4: trạng thái báo giá. Nháp → Đã gửi → Duyệt/Từ chối/Hết hạn.
/// Đã gửi quá ngày hiệu lực → app tự chuyển Hết hạn khi mở màn. Duyệt/Từ chối/Hết hạn
/// là trạng thái cuối (chỉ nhân bản sang nháp mới). "Đã tạo dự án" KHÔNG phải trạng thái
/// riêng — chỉ là ghi chú trên báo giá (Quote.ProjectId != null), trạng thái vẫn Duyệt.</summary>
public enum QuoteStatus { Nhap = 0, DaGui = 1, Duyet = 2, TuChoi = 3, HetHan = 4 }

public static class QuoteStatusNames
{
    public static string NameOf(QuoteStatus s) => s switch
    {
        QuoteStatus.Nhap => "Nháp",
        QuoteStatus.DaGui => "Đã gửi",
        QuoteStatus.Duyet => "Đã duyệt",
        QuoteStatus.TuChoi => "Từ chối",
        QuoteStatus.HetHan => "Hết hạn",
        _ => s.ToString()
    };
}

/// <summary>V2-2: 5 giai đoạn pipeline bán hàng (theo Đợt 6 #3).</summary>
public enum DealStage { TuVan = 0, KhaoSat = 1, BaoGia = 2, KyHopDong = 3, BanGiao = 4 }

public static class DealStageNames
{
    public static readonly (DealStage Stage, string Name)[] All =
    {
        (DealStage.TuVan, "Tư vấn"),
        (DealStage.KhaoSat, "Khảo sát"),
        (DealStage.BaoGia, "Báo giá"),
        (DealStage.KyHopDong, "Ký hợp đồng"),
        (DealStage.BanGiao, "Bàn giao"),
    };

    public static string NameOf(DealStage s) => All.First(a => a.Stage == s).Name;
}

/// <summary>V2-7: 5 bước mẫu (Đo đạc → Sản xuất → Vận chuyển → Lắp đặt → Nghiệm thu).
/// Dùng cho mẫu dự án/mẫu việc ở S5 và cho giai đoạn từng nhóm hạng mục ở S12.</summary>
public enum TemplateStep { DoDac = 0, SanXuat = 1, VanChuyen = 2, LapDat = 3, NghiemThu = 4 }

public static class TemplateStepNames
{
    public static string NameOf(TemplateStep s) => s switch
    {
        TemplateStep.DoDac => "Đo đạc",
        TemplateStep.SanXuat => "Sản xuất",
        TemplateStep.VanChuyen => "Vận chuyển",
        TemplateStep.LapDat => "Lắp đặt",
        TemplateStep.NghiemThu => "Nghiệm thu",
        _ => s.ToString()
    };
}

/// <summary>V2-7: mẫu 5 bước — 5 việc + checklist mặc định từng bước (sửa được).
/// Mẫu chỉ tạo cấu trúc (việc + checklist), KHÔNG gán ngày — quản lý đặt ngày trong S4/Gantt.
/// Khi tạo tự động từ báo giá thì việc vẫn cần hạn xong (DueDate bắt buộc) nên dùng hạn giữ chỗ
/// hôm nay + 30 ngày (quyết Giám đốc bổ sung 08/12) — xem QuoteService.CreateProjectFromQuote.</summary>
public static class TemplateSteps
{
    public static readonly (TemplateStep Step, string[] Checklist)[] All =
    {
        (TemplateStep.DoDac, new[] { "Đo kích thước hiện trạng", "Chụp ảnh hiện trạng", "Xác nhận mặt bằng với khách" }),
        (TemplateStep.SanXuat, new[] { "Cắt ván theo BOM", "Dán cạnh", "Lắp phụ kiện" }),
        (TemplateStep.VanChuyen, new[] { "Đóng gói", "Giao đến công trình" }),
        (TemplateStep.LapDat, new[] { "Lắp theo bản vẽ", "Căn chỉnh", "Vệ sinh" }),
        (TemplateStep.NghiemThu, new[] { "Chụp ảnh Sau", "Khách xác nhận" }),
    };

    /// <summary>Map bước mẫu → giai đoạn thi công của việc (quyết Giám đốc bổ sung 08/12 —
    /// 2 điểm còn mở khi nhận việc V2): DoDac→KhaoSat, SanXuat→DatHang, VanChuyen→DatHang,
    /// LapDat→LapDatGo, NghiemThu→NghiemThu. Sản xuất và Vận chuyển cùng về giai đoạn Đặt hàng
    /// (đặt hàng + sản xuất / xuất kho) vì 8 giai đoạn V1 không tách 2 bước này.</summary>
    public static Stage ToStage(TemplateStep s) => s switch
    {
        TemplateStep.DoDac => Stage.KhaoSat,
        TemplateStep.SanXuat => Stage.DatHang,
        TemplateStep.VanChuyen => Stage.DatHang,
        TemplateStep.LapDat => Stage.LapDatGo,
        TemplateStep.NghiemThu => Stage.NghiemThu,
        _ => Stage.KhaoSat
    };
}

/// <summary>V2-3: loại hạng mục báo giá — tách riêng Vật liệu / Nhân công trong cùng 1 bảng.</summary>
public enum QuoteItemType { VatLieu = 0, NhanCong = 1 }

public static class QuoteItemTypeNames
{
    public static string NameOf(QuoteItemType t) => t switch
    {
        QuoteItemType.VatLieu => "Vật liệu",
        QuoteItemType.NhanCong => "Nhân công",
        _ => t.ToString()
    };
}

/// <summary>V2-6: trạng thái hợp đồng. Chưa ký → Đã ký → Hoàn tất thanh toán (tự chuyển khi
/// mọi đợt đã thu đủ). Hủy chỉ khi Chưa ký.</summary>
public enum ContractStatus { ChuaKy = 0, DaKy = 1, HoanTatThanhToan = 2, Huy = 3 }

public static class ContractStatusNames
{
    public static string NameOf(ContractStatus s) => s switch
    {
        ContractStatus.ChuaKy => "Chưa ký",
        ContractStatus.DaKy => "Đã ký",
        ContractStatus.HoanTatThanhToan => "Hoàn tất thanh toán",
        ContractStatus.Huy => "Hủy",
        _ => s.ToString()
    };
}

public enum InstallmentStatus { ChuaThu = 0, DaThu = 1 }

public static class InstallmentStatusNames
{
    public static string NameOf(InstallmentStatus s) => s switch
    {
        InstallmentStatus.ChuaThu => "Chưa thu",
        InstallmentStatus.DaThu => "Đã thu",
        _ => s.ToString()
    };
}

/// <summary>Tiền VNĐ: số nguyên, không thập phân, dấu phân cách hàng nghìn (VD "125.000.000 đ").</summary>
public static class MoneyFormat
{
    public static string Vnd(long v) =>
        v.ToString("N0", new System.Globalization.CultureInfo("vi-VN")) + " đ";
    public static string Vnd(double v) => Vnd((long)Math.Round(v));
}

/// <summary>Việc 130 W4 — parse số người dùng gõ theo kiểu VN (dùng cho ô nhập
/// SuggestedPrice ở S8; vòng S12 dùng chung, KHÔNG tạo helper trùng).
/// Quy tắc: trim; chứa cả "," và "." → bỏ "." rồi đổi "," thành "." rồi parse
/// Invariant ("1.234,5" → 1234.5); chỉ chứa "," → đổi thành "." rồi parse
/// Invariant ("1,5" → 1.5); chỉ chứa "." và mọi nhóm sau dấu chấm đầu tiên
/// đều đúng 3 chữ số → bỏ hết "." rồi parse (phân cách nghìn kiểu VN,
/// "1.500" → 1500, "1.500.000" → 1500000 — việc 134, quyết Giám đốc);
/// còn lại parse Invariant ("1.5" → 1.5, "1.50" → 1.5, "1.500.5" →
/// không parse được).</summary>
public static class NumberParsing
{
    public static bool TryParseVn(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var t = text.Trim();
        string normalized;
        if (t.Contains(',') && t.Contains('.')) normalized = t.Replace(".", "").Replace(',', '.');
        else if (t.Contains(',')) normalized = t.Replace(',', '.');
        else if (t.Contains('.') && IsThousandsSeparated(t)) normalized = t.Replace(".", "");
        else normalized = t;
        return double.TryParse(normalized, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out value);
    }

    /// <summary>Việc 134: chuỗi chỉ chứa "." và mọi nhóm sau dấu chấm đầu tiên
    /// đều đúng 3 chữ số ("1.500", "1.500.000") → dấu chấm là phân cách nghìn
    /// kiểu VN. Nhóm đầu phải là số (không rỗng, chỉ chữ số) để ".500" không
    /// bị đọc thành 500; số âm ("-1.500") giữ parse Invariant như trước.
    /// "1.500.5" không qua nhánh này vì nhóm cuối "5" chỉ 1 chữ số → rơi về
    /// parse Invariant thì không parse được; "1.5"/"1.50" cũng vậy (nhóm sau
    /// chấm 1–2 chữ số).</summary>
    private static bool IsThousandsSeparated(string t)
    {
        var parts = t.Split('.');
        if (parts.Length < 2 || parts[0].Length == 0 || !parts[0].All(char.IsDigit)) return false;
        return parts.Skip(1).All(p => p.Length == 3 && p.All(char.IsDigit));
    }

    /// <summary>W3 (việc 130, S12): ô tiền VNĐ là số nguyên — parse kiểu VN rồi
    /// chỉ nhận khi là số nguyên ("1,5"/"1.5" → false để ô báo lỗi đỏ như trước,
    /// không lặng lẽ thành 15 hay làm tròn thành 2).</summary>
    public static bool TryParseVnLong(string? text, out long value)
    {
        value = 0;
        if (!TryParseVn(text, out var v) || v != Math.Truncate(v)
            || v < long.MinValue || v > long.MaxValue) return false;
        value = (long)v;
        return true;
    }
}

/// <summary>V2-3: 1 báo giá. Mã tự sinh BG-000001, tăng dần, không sửa tay.
/// Tổng tiền KHÔNG lưu — tính từ hạng mục lúc đọc (tạm tính → chiết khấu → VAT → tổng cộng).
/// DepositPercent: % đặt cọc nhập trong báo giá (mặc định 50% — quyết Giám đốc V2-12 điểm 2).
/// Chỉ còn là dữ liệu migration/backfill — lịch thanh toán đọc từ S6
/// (PaymentScheduleSettings); logic S12 KHÔNG đọc trường này nữa (F7, việc 129).
/// TermsText là điều khoản chữ, không tự parse % từ đó.</summary>
public sealed class Quote
{
    public long Id { get; set; }
    public string Code { get; set; } = "";      // BG-000001
    public long DealId { get; set; }            // Thương vụ chứa báo giá này (tạo cùng lúc)
    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public string CustomerAddress { get; set; } = "";
    public string ProjectName { get; set; } = "";
    public DateOnly QuoteDate { get; set; }
    public int ValidDays { get; set; } = 30;    // Hiệu lực mặc định 30 ngày
    public double VatPercent { get; set; } = 10; // % VAT mặc định 10% (quyết Giám đốc V2-12 điểm 1)
    public double DepositPercent { get; set; } = 50; // % đặt cọc mặc định 50% (quyết Giám đốc V2-12 điểm 2)
    public double? DiscountPercent { get; set; } // Chiết khấu % — nhập 1 bên, bên kia tự tính
    public long? DiscountAmount { get; set; }    // Chiết khấu số tiền
    public string TermsText { get; set; } = "";
    public string Exclusions { get; set; } = "";
    public string ExtraUnitPriceNote { get; set; } = "";
    public QuoteStatus Status { get; set; } = QuoteStatus.Nhap;
    public long CreatedById { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    /// <summary>Dự án đã tạo từ báo giá này (null = chưa tạo). Tạo 1 lần duy nhất.</summary>
    public long? ProjectId { get; set; }

    public DateOnly ValidUntil => QuoteDate.AddDays(ValidDays);
    // Việc 154 (e): "hết hạn" theo ngày VN (STD-N4) — code chết (0 caller), sửa kèm để khỏi thành bẫy sau này.
    public bool IsExpired => LocalDate.Today() > ValidUntil;
}

/// <summary>V2-3: 1 nhóm hạng mục trong báo giá (VD "Tủ bếp"). 1 nhóm = 1 việc khi tạo dự án.
/// R13: ShowInPdf — checkbox "Hiện khi xuất PDF" ở tiêu đề nhóm (Q-B3 spec V2.1):
/// nhóm tắt → ẩn khỏi PDF/Excel nhưng vẫn tính vào tổng tiền. Mặc định true.</summary>
public sealed class QuoteGroup
{
    public long Id { get; set; }
    public long QuoteId { get; set; }
    public string Name { get; set; } = "";
    public TemplateStep Step { get; set; } = TemplateStep.LapDat; // Giai đoạn mặc định: Lắp đặt
    public int Order { get; set; }
    public bool ShowInPdf { get; set; } = true;
}

/// <summary>V2-3: 1 dòng hạng mục báo giá. Thành tiền = số lượng × đơn giá, tự tính lúc đọc.</summary>
public sealed class QuoteItem
{
    public long Id { get; set; }
    public long QuoteId { get; set; }
    public long GroupId { get; set; }
    public string Description { get; set; } = "";
    public double Quantity { get; set; }
    public string Unit { get; set; } = "";
    public long UnitPrice { get; set; }         // VNĐ, số nguyên
    public QuoteItemType Type { get; set; } = QuoteItemType.VatLieu;
    public int Order { get; set; }
    /// <summary>R1: VAT theo dòng (10/8, mặc định 10 — Q-B2 spec V2.1). Dòng cũ migration VatRate = 10.</summary>
    public double VatRate { get; set; } = 10;
    /// <summary>R1: link kho khi chọn gợi ý vật tư (Q-B4). Null = dòng không gắn vật tư kho.</summary>
    public long? MaterialId { get; set; }

    public long Amount => (long)Math.Round(Quantity * UnitPrice);
}

public sealed class QuoteStatusHistory
{
    public long Id { get; set; }
    public long QuoteId { get; set; }
    public QuoteStatus FromStatus { get; set; }
    public QuoteStatus ToStatus { get; set; }
    public long ChangedById { get; set; }
    public DateTime ChangedAtUtc { get; set; }
    public string Reason { get; set; } = "";
}

/// <summary>V2-2: 1 thương vụ = 1 khách hàng + 1 công trình. Tạo báo giá mới là tạo 1 thương vụ
/// ở giai đoạn Tư vấn. Báo giá của thương vụ tra qua Quotes.DealId (1 thương vụ có thể có nhiều
/// báo giá khi nhân bản lại — lấy báo giá mới nhất để hiện trên thẻ pipeline).</summary>
public sealed class Deal
{
    public long Id { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public string CustomerAddress { get; set; } = "";
    public string ProjectName { get; set; } = "";
    public DealStage Stage { get; set; } = DealStage.TuVan;
    public DateTime StageChangedAtUtc { get; set; } // Để hiện "số ngày ở giai đoạn này"
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>V2-5: 1 dòng BOM = 1 vật tư của 1 hạng mục báo giá.
/// Định mức = lượng tinh × (1 + % hao hụt), tự tính lúc đọc; thành tiền = định mức × đơn giá.</summary>
public sealed class BomLine
{
    public long Id { get; set; }
    public long QuoteId { get; set; }
    public long QuoteItemId { get; set; }
    public long MaterialId { get; set; }
    public double NetQty { get; set; }          // Lượng tinh (số lượng vật tư dùng thật)
    public double WastePercent { get; set; }    // % hao hụt riêng từng dòng, sửa được
    public string Unit { get; set; } = "";
    public long UnitPrice { get; set; }         // VNĐ, lấy từ phiếu nhập gần nhất hoặc nhập tay

    public double NormQty => NetQty * (1 + WastePercent / 100.0);
    public long Amount => (long)Math.Round(NormQty * UnitPrice);
}

/// <summary>V2-6: 1 hợp đồng. Tạo từ báo giá Đã duyệt, tối đa 1 hợp đồng/báo giá.
/// Giá trị = tổng cộng của báo giá (tự điền, không gõ tay).</summary>
public sealed class Contract
{
    public long Id { get; set; }
    public string Code { get; set; } = "";      // HD-000001
    public long QuoteId { get; set; }
    public string CustomerName { get; set; } = "";
    public string ProjectName { get; set; } = "";
    public long TotalValue { get; set; }        // VNĐ, = tổng cộng báo giá
    public DateOnly? SignDate { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.ChuaKy;
    public string? CancelReason { get; set; }   // null = chưa hủy
    public long CreatedById { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>V2-6: 1 đợt thanh toán của hợp đồng. Đợt 1 = đặt cọc (hạn = ngày ký),
/// đợt còn lại = khi nghiệm thu bàn giao. Sửa được tiền + hạn trước khi ký.</summary>
/// <summary>R1: 1 đợt thanh toán — của hợp đồng (ContractId) HOẶC của báo giá chưa có
/// hợp đồng (QuoteId). Đúng 1 trong 2 FK có giá trị (CHECK ở schema).
/// Đợt 1 = đặt cọc (hạn = ngày ký / ngày báo giá), đợt cuối = khi nghiệm thu bàn giao.
/// Percent + Amount nhất quán (quyết việc 103 (4)).</summary>
public sealed class PaymentInstallment
{
    public long Id { get; set; }
    public long? ContractId { get; set; }
    public long? QuoteId { get; set; }
    public int Order { get; set; }
    /// <summary>% đợt trên tổng giá trị (VD 50). Đợt hợp đồng cũ backfill = Amount/TotalValue.</summary>
    public double Percent { get; set; }
    /// <summary>Mốc thi công của đợt (VD "Tạm ứng" / "Nghiệm thu").</summary>
    public string Milestone { get; set; } = "";
    public long Amount { get; set; }            // VNĐ, số nguyên
    public DateOnly DueDate { get; set; }
    public InstallmentStatus Status { get; set; } = InstallmentStatus.ChuaThu;
    public DateTime? PaidAtUtc { get; set; }
    public string? PaymentMethod { get; set; }   // null = chưa thu (tiền mặt/chuyển khoản khi đã thu)
}

/// <summary>V2-6: 1 file ảnh/scan hợp đồng đã ký đính kèm — lưu file ngoài DB như ảnh tiến độ V1,
/// tối đa 1MB/ảnh, xem được, xóa được.</summary>
public sealed class ContractAttachment
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    public string RelativePath { get; set; } = ""; // Tương đối so với thư mục ảnh (HD-000001/...)
    public string FileName { get; set; } = "";
    public long FileSizeBytes { get; set; }
    public long UploadedById { get; set; }
    public DateTime UploadedAtUtc { get; set; }
}

/// <summary>V2-7: 1 lần khách xác nhận nghiệm thu tại hiện trường (quản lý bấm cùng khách).
/// 1 việc chỉ có 1 biên bản xác nhận — ghi lại thì cập nhật bản ghi cũ (giờ + người xác nhận mới).</summary>
public sealed class Acceptance
{
    public long Id { get; set; }
    public long TaskId { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public long ConfirmedByManagerId { get; set; }
    public DateTime ConfirmedAtUtc { get; set; }
}

/// <summary>V2-8: 1 dòng baseline Gantt — ngày bắt đầu/kết thúc dự kiến đã chốt của 1 việc.
/// Chốt lại thì thay toàn bộ baseline cũ của dự án.</summary>
public sealed class ProjectBaseline
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public long TaskId { get; set; }
    public DateOnly? PlannedStart { get; set; }
    public DateOnly PlannedEnd { get; set; }
    public DateTime SetAtUtc { get; set; }
    public long SetById { get; set; }
}

/// <summary>V2-14: vai trò thành viên nhóm Zalo — đúng 5 lựa chọn của demo.
/// R14 (quyết việc 103 (2)): thêm Quản lý; Designer3D giữ giá trị đã lưu nhưng
/// ẩn khỏi danh sách chọn (xem <see cref="ZaloService.SelectableRoles"/>).</summary>
public enum ZaloMemberRole { Customer = 0, Sales = 1, Designer3D = 2, ProductionSupervisor = 3, Construction = 4, Manager = 5 }

/// <summary>Tên hiển thị của vai trò thành viên nhóm Zalo (đúng chữ demo).</summary>
public static class ZaloMemberRoleNames
{
    public static string NameOf(ZaloMemberRole r) => r switch
    {
        ZaloMemberRole.Customer => "Khách hàng",
        ZaloMemberRole.Sales => "Kinh doanh",
        ZaloMemberRole.Designer3D => "Thiết kế 3D",
        ZaloMemberRole.ProductionSupervisor => "Giám sát SX",
        ZaloMemberRole.Construction => "Thi công",
        ZaloMemberRole.Manager => "Quản lý",
        _ => "Khách hàng",
    };
}

/// <summary>Tên hiển thị của loại nhật ký nhắc (để hiện trên S7).</summary>
public static class ReminderLogKindNames
{
    public static string NameOf(ReminderLogKind k) => k switch
    {
        ReminderLogKind.Template => "Mẫu nhắc",
        ReminderLogKind.ProgressReport => "Báo cáo tiến độ",
        ReminderLogKind.ScanReminder => "Quét nhắc",
        _ => "Mẫu nhắc",
    };
}

/// <summary>V2-14: loại tin trong khung chat Zalo Hub.
/// Tin "Hệ thống" là ghi chú app tự thêm, không phải tin nhắn soạn.</summary>
public enum ZaloMessageKind { Manual = 0, Template = 1, ProgressReport = 2, ScanReminder = 3, System = 4 }

/// <summary>V2-14: trạng thái tin đã soạn — app không gửi thật, chỉ đánh dấu
/// người dùng đã tự gửi bằng Zalo của mình.</summary>
public enum ZaloMessageState { Draft = 0, Sent = 1 }

/// <summary>V2-14: loại nhật ký nhắc — khớp 3 nguồn soạn tin (mẫu / báo cáo / quét).</summary>
public enum ReminderLogKind { Template = 0, ProgressReport = 1, ScanReminder = 2 }

/// <summary>V2-14: 1 nhóm Zalo của 1 công trình. Không có cột trạng thái
/// "đang hoạt động/không" — nhóm đã tạo thì tính là đang hoạt động;
/// vòng này KHÔNG làm xóa nhóm, KHÔNG làm lưu trữ nhóm.</summary>
public sealed class ZaloGroup
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public string Name { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public bool IncludeInScan { get; set; } = true; // đưa nhóm vào Quét & Nhắc
    public DateTime CreatedAtUtc { get; set; }
    public long CreatedById { get; set; }
}

public sealed class ZaloGroupMember
{
    public long Id { get; set; }
    public long GroupId { get; set; }
    public string Name { get; set; } = "";
    public ZaloMemberRole Role { get; set; }
    public string Phone { get; set; } = "";
}

public sealed class ZaloMessage
{
    public long Id { get; set; }
    public long GroupId { get; set; }
    public string Sender { get; set; } = ""; // tên người soạn, hoặc "Hệ thống"
    public string Text { get; set; } = "";
    public ZaloMessageKind Kind { get; set; }
    public ZaloMessageState State { get; set; } = ZaloMessageState.Draft;
    public DateTime CreatedAtUtc { get; set; }
    public long CreatedById { get; set; }
}

/// <summary>V2-14: 1 mẫu nhắc dùng chung toàn app (không theo nhóm).
/// IsDefault = mẫu mặc định seed từ demo (giữ nguyên chữ demo).
/// Slug = khóa ổn định nhận diện mẫu (STD-N8, việc 128): KHÔNG đổi khi Admin
/// đổi tên mẫu — mọi chỗ nhận diện mẫu 3/4/5 so bằng Slug, không so Name.
/// Mẫu người dùng tự thêm có Slug = '' (không nhận diện bằng Slug).</summary>
public sealed class ReminderTemplate
{
    public long Id { get; set; }
    public string Name { get; set; } = ""; // tên ngắn hiện trên nút
    public string Text { get; set; } = ""; // nội dung đầy đủ
    public string Slug { get; set; } = ""; // khóa ổn định, xem ZaloDefaults
    public bool IsDefault { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>V2-14: 1 dòng nhật ký nhắc. Trạng thái Đã soạn/Đã gửi lấy từ
/// ZaloMessages.State của MessageId trỏ tới (không lưu trùng).
/// Summary = dòng đầu nội dung, tối đa 80 ký tự.</summary>
public sealed class ReminderLog
{
    public long Id { get; set; }
    public long GroupId { get; set; }
    public ReminderLogKind Kind { get; set; }
    public long? TemplateId { get; set; } // chỉ khi Kind = Mẫu nhắc
    public long MessageId { get; set; }
    public string Summary { get; set; } = "";
    public long CreatedById { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

// ---------- R8: Trung tâm thông báo N1 + engine nhắc R1–R6 (§2.21 kế hoạch 110 / §D1 spec V2.1) ----------

/// <summary>R8: loại thông báo. RelatedId suy ra từ Kind: Overdue/DueToday/
/// PendingAcceptance → Task; QuoteExpiring → Quote; StockLow/MaterialShortage →
/// Material; ContractSigning → Contract; EndOfDayReport → null (nhắc chung).
/// MaterialShortage + ContractSigning chỉ định tuyến ở panel (R8) — engine tạo
/// chúng thuộc ticket màn kho/hợp đồng sau này, engine R8 chỉ tạo 5 quy tắc
/// R1–R5 + R6 (xem <see cref="NotificationEngine"/>).</summary>
public enum NotificationKind
{
    Overdue = 0,
    DueToday = 1,
    PendingAcceptance = 2,
    QuoteExpiring = 3,
    StockLow = 4,
    MaterialShortage = 5,
    ContractSigning = 6,
    EndOfDayReport = 7,
}

/// <summary>Tên hiển thị của loại thông báo (dùng ở nhật ký nhắc S7/R11).</summary>
public static class NotificationKindNames
{
    public static string NameOf(NotificationKind k) => k switch
    {
        NotificationKind.Overdue => "Việc quá hạn",
        NotificationKind.DueToday => "Việc hết hạn hôm nay",
        NotificationKind.PendingAcceptance => "Chờ nghiệm thu",
        NotificationKind.QuoteExpiring => "Báo giá sắp hết hạn",
        NotificationKind.StockLow => "Tồn kho thấp",
        NotificationKind.MaterialShortage => "Vật tư thiếu",
        NotificationKind.ContractSigning => "Hợp đồng sắp ký",
        NotificationKind.EndOfDayReport => "Báo cáo cuối ngày",
        _ => k.ToString(),
    };
}

/// <summary>R8: 1 thông báo trong app (chuông ở thanh trên). Giữ tối đa 100
/// thông báo/tài khoản, cũ hơn tự xóa (<see cref="NotificationService.Prune"/>).
/// 1 mục = 1 dòng lịch sử — engine chống trùng 1 mục/ngày theo Kind + RelatedId.</summary>
public sealed class Notification
{
    public long Id { get; set; }
    public NotificationKind Kind { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public long? RelatedId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public bool IsRead { get; set; }
    public long UserId { get; set; }
}

// ---------- R1: Bảng mới (§3.1 kế hoạch 110 / §D1 spec V2.1) ----------

/// <summary>R1: nguồn giữ chỗ vật tư — báo giá (khi khách duyệt) hoặc hợp đồng (khi tạo HĐ).</summary>
public enum ReservationSource { BaoGia = 0, HopDong = 1 }

public static class ReservationSourceNames
{
    public static string NameOf(ReservationSource s) => s switch
    {
        ReservationSource.BaoGia => "Báo giá",
        ReservationSource.HopDong => "Hợp đồng",
        _ => s.ToString()
    };
}

/// <summary>R1: 1 dòng giữ chỗ vật tư theo BOM (§D3). Vòng đời giữ chỗ (tạo/chuyển/giải phóng)
/// thuộc ticket màn (R12/R13/R16); ticket này chỉ CRUD.</summary>
public sealed class Reservation
{
    public long Id { get; set; }
    public long MaterialId { get; set; }
    public double Qty { get; set; }
    public ReservationSource SourceType { get; set; }
    public long SourceId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>Việc 128 (Q-01): 1 phần giữ chỗ mà 1 phiếu xuất đã giảm lúc Hoàn thành —
/// ghi lại lúc <c>Complete()</c> gọi <c>ReduceForCompletedSlip</c> (phiếu xuất → nguồn
/// giữ chỗ + số lượng đã giảm). <c>Cancel</c> hủy phiếu xuất thì cộng lại đúng bản ghi
/// này (bỏ qua nguồn đã chết), rồi xóa bản ghi đã tiêu thụ.</summary>
public sealed class ReservationReduction
{
    public long Id { get; set; }
    public long SlipId { get; set; }
    public ReservationSource SourceType { get; set; }
    public long SourceId { get; set; }
    public long MaterialId { get; set; }
    public double Qty { get; set; }
}

/// <summary>R1: trạng thái phụ lục phát sinh (S14).</summary>
public enum ChangeOrderStatus { Nhap = 0, ChoDuyet = 1, DaDuyet = 2, TuChoi = 3 }

public static class ChangeOrderStatusNames
{
    public static string NameOf(ChangeOrderStatus s) => s switch
    {
        ChangeOrderStatus.Nhap => "Nháp",
        ChangeOrderStatus.ChoDuyet => "Chờ duyệt",
        ChangeOrderStatus.DaDuyet => "Đã duyệt",
        ChangeOrderStatus.TuChoi => "Từ chối",
        _ => s.ToString()
    };
}

/// <summary>R1: 1 phụ lục phát sinh của hợp đồng (S14). Mã PL-000001 dãy TOÀN CỤC
/// (quyết việc 103 (3)), không khởi động lại theo từng hợp đồng. Duyệt/từ chối ở R16.
/// Việc 127 (SPEC-N1): phụ lục có hạng mục dòng như S12 + lý do phát sinh; Amount
/// là tổng đã tính từ các dòng (giữ làm tổng cache — phụ lục cũ vẫn đọc được).</summary>
public sealed class ChangeOrder
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    public string Code { get; set; } = "";      // PL-000001, tự sinh tăng tuần tự toàn cục
    public string Title { get; set; } = "";
    public long Amount { get; set; }            // VNĐ, +/− (tăng hoặc giảm so với HĐ gốc) — tiền chưa VAT; doanh thu cộng Amount × (1 + VatRate/100)
    public double VatRate { get; set; } = 10;
    public ChangeOrderStatus Status { get; set; } = ChangeOrderStatus.Nhap;
    public string RejectReason { get; set; } = "";
    public string Reason { get; set; } = "";    // Việc 127 (SPEC-N1): lý do phát sinh (khác lý do từ chối)
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
}

/// <summary>Việc 127 (SPEC-N1): 1 hạng mục dòng của phụ lục phát sinh — như
/// <see cref="QuoteItem"/> (mô tả + số lượng + đơn vị + đơn giá + VAT theo dòng).
/// Phụ lục cũ (1 số + 1 VAT) chuyển thành 1 dòng duy nhất (xem
/// <c>ChangeOrderService.BackfillLegacyLines</c>).</summary>
public sealed class ChangeOrderLine
{
    public long Id { get; set; }
    public long ChangeOrderId { get; set; }
    public string Description { get; set; } = "";
    public double Quantity { get; set; }
    public string Unit { get; set; } = "";
    public long UnitPrice { get; set; }         // VNĐ, số nguyên (âm được — dòng giảm tiền)
    public double VatRate { get; set; } = 10;
    public int Order { get; set; }
    /// <summary>Thành tiền dòng chưa VAT = số lượng × đơn giá (làm tròn về số nguyên).</summary>
    public long Amount => (long)Math.Round(Quantity * UnitPrice);
}

/// <summary>R1: 1 nhà cung cấp (S6/S8/S10). Tên duy nhất toàn hệ thống.</summary>
public sealed class Supplier
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Note { get; set; } = "";
}

/// <summary>R1: 1 mẫu hợp đồng A4 (S14/S6). BodyText chứa placeholder {…};
/// placeholder nào không có dữ liệu thì bỏ cả dòng khi render (theo MAU-HOP-DONG).</summary>
public sealed class ContractTemplate
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string BodyText { get; set; } = "";
    public bool IsDefault { get; set; }
}

/// <summary>R1: 1 vai trò trong bảng Roles. Id khớp enum Role với 5 vai trò built-in
/// (0 Quản lý, 1 Giám sát, 2 Thợ, 3 Sale, 4 Thủ kho); vai trò tự thêm ở S6 có Id &gt; 4.
/// Đặt tên RoleDefinition để không đụng enum Role.</summary>
public sealed class RoleDefinition
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public bool IsBuiltIn { get; set; } = true;
    public int SortOrder { get; set; }
}

/// <summary>R1: 1 dòng quyền của 1 vai trò (RolePermissions). Granted = 1 là được phép.
/// Key quyền xem PermissionKeys (chuỗi cố định, dùng chung cho R2/R3).</summary>
public sealed class RolePermission
{
    public long RoleId { get; set; }
    public string PermissionKey { get; set; } = "";
    public bool Granted { get; set; } = true;
}
