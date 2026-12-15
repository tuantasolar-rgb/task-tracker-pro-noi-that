namespace TaskTrackerPro.Core;

/// <summary>4 cột Kanban hiển thị (§C S2 spec V2-15).</summary>
public enum KanbanColumn
{
    ChuanBi = 0,
    SanXuat = 1,
    ThiCong = 2,
    HoanThienVaBanGiao = 3
}

/// <summary>
/// R5 — S2 Kanban: gộp 8 giai đoạn thi công thành 4 cột HIỂN THỊ (§C S2).
/// Chỉ gộp hiển thị, không đổi dữ liệu: giai đoạn thật của thẻ vẫn giữ 8 giá trị
/// trong DB. Kéo-thả vào nhóm con trong cột đổi đúng giai đoạn của nhóm đó;
/// thả vào khoảng trống của cột đổi về giai đoạn đầu của cột.
/// Logic thuần, không chạm DB (viết lại sạch từ V2-15, giữ nguyên ý).
/// </summary>
public static class KanbanColumns
{
    public static readonly (KanbanColumn Column, string Name, Stage[] Stages)[] All =
    {
        (KanbanColumn.ChuanBi, "Chuẩn bị", new[] { Stage.KhaoSat, Stage.ThietKe }),
        (KanbanColumn.SanXuat, "Sản xuất", new[] { Stage.BaoGia, Stage.DatHang }),
        (KanbanColumn.ThiCong, "Thi công", new[] { Stage.ThiCongTho, Stage.LapDatGo }),
        (KanbanColumn.HoanThienVaBanGiao, "Hoàn thiện & bàn giao", new[] { Stage.HoanThien, Stage.NghiemThu }),
    };

    public static KanbanColumn ColumnOf(Stage stage) =>
        All.First(c => c.Stages.Contains(stage)).Column;

    public static string NameOf(KanbanColumn column) =>
        All.First(c => c.Column == column).Name;

    /// <summary>Giai đoạn đích khi thả thẻ vào khoảng trống của cột (giai đoạn đầu cột).</summary>
    public static Stage DefaultStage(KanbanColumn column) =>
        All.First(c => c.Column == column).Stages[0];
}
