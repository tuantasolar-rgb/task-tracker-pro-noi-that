using System.Windows.Controls;

namespace TaskTrackerPro.Wpf.Views;

/// <summary>R3 — View placeholder tối thiểu cho màn chưa có (R5–R17 mới xây):
/// chỉ tiêu đề + mô tả 1 dòng + chữ "đang xây dựng theo ticket R..". KHÔNG logic nghiệp vụ.</summary>
public partial class PlaceholderView : UserControl
{
    public PlaceholderView(string title, string description, string ticketLabel)
    {
        InitializeComponent();
        TitleText.Text = title;
        DescriptionText.Text = description;
        NoteText.Text = "Màn này đang xây dựng theo ticket " + ticketLabel + " — chưa có tính năng ở đợt 1.";
    }
}
