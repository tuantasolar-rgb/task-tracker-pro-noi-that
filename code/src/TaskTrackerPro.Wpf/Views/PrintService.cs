using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>
/// R9 — In phiếu kho: render văn bản từ <see cref="TaskTrackerPro.Core.ExportTemplates"/>
/// thành FlowDocument (chữ đen trên nền trắng, ≥ 14px — cùng mẫu in của S4/S13, KHÔNG
/// dùng mẫu S12) rồi gọi PrintDialog. BuildDocument tách riêng để test/build được
/// mà không cần máy in.
/// </summary>
public static class PrintService
{
    public static FlowDocument BuildDocument(string title, string text)
    {
        var doc = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 14,
            Background = Brushes.White,
            Foreground = Brushes.Black,
        };
        doc.Blocks.Add(new Paragraph(new Run(title))
        {
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 12),
        });
        foreach (var line in text.Split(Environment.NewLine))
        {
            doc.Blocks.Add(new Paragraph(new Run(line)) { Margin = new Thickness(0, 0, 0, 4) });
        }

        return doc;
    }

    /// <summary>Mở hộp chọn máy in rồi in. Trả về false khi người dùng hủy hộp in.</summary>
    public static bool Print(string title, string text)
    {
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() != true) return false;
        dialog.PrintDocument(((IDocumentPaginatorSource)BuildDocument(title, text)).DocumentPaginator, title);
        return true;
    }
}
