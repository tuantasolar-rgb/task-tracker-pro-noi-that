// R8 (§2.21 kế hoạch 110): panel trung tâm thông báo — rộng 360px, mỗi mục
// có tiêu đề + thời gian + nút "Mở" đi đúng màn; "Xem tất cả" mở S0 đã lọc
// attention; "Đánh dấu đã đọc" xóa badge. Code-behind thuần (không XAML mới),
// màu/chữ lấy từ theme qua TaskCard (cặp đã kiểm tương phản ≥ 4,5:1).
// Panel KHÔNG giữ AppDb: đọc qua provider để MainWindow đổi DB sau Restore
// (R5) vẫn đúng. Không tự chạy engine — MainWindow chạy engine + gọi Refresh.

using System.Windows;
using System.Windows.Controls;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public sealed class NotificationPanel : UserControl
{
    /// <summary>Rộng panel chuông theo spec §2.21 (360px).</summary>
    public const double PanelWidth = 360;

    /// <summary>Số mục mới nhất hiện trong panel (còn lại xem qua "Xem tất cả").</summary>
    public const int MaxShown = 10;

    private readonly Func<AppDb> _db;
    private readonly Func<long> _currentUserId;
    private readonly Action<Notification> _openAction;
    private readonly Action _viewAllAction;
    private readonly Action _badgeRefresh;
    private readonly StackPanel _items = new();
    private readonly TextBlock _emptyText = new()
    {
        Text = "Chưa có thông báo nào.",
        FontSize = 13,
        Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
        Margin = new Thickness(12, 8, 12, 12),
    };

    public NotificationPanel(Func<AppDb> db, Func<long> currentUserId,
        Action<Notification> openAction, Action viewAllAction, Action badgeRefresh)
    {
        _db = db;
        _currentUserId = currentUserId;
        _openAction = openAction;
        _viewAllAction = viewAllAction;
        _badgeRefresh = badgeRefresh;
        Width = PanelWidth;

        var root = new StackPanel();
        var header = new Grid { Margin = new Thickness(12, 10, 12, 6) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = new TextBlock
        {
            Text = "Thông báo",
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = TaskCard.Brush("TextMain", "#0F172A"),
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(title, 0);
        header.Children.Add(title);
        var markAll = new Button
        {
            Content = "Đánh dấu đã đọc",
            Style = TaskCard.TryStyle("TextButton"),
            Margin = new Thickness(4, 0, 4, 0),
        };
        markAll.Click += (_, _) => MarkAllRead();
        Grid.SetColumn(markAll, 1);
        header.Children.Add(markAll);
        var close = new Button { Content = "Đóng", Style = TaskCard.TryStyle("TextButton") };
        close.Click += (_, _) => Visibility = Visibility.Collapsed;
        Grid.SetColumn(close, 2);
        header.Children.Add(close);
        root.Children.Add(header);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = 400,
            Content = _items,
        };
        root.Children.Add(scroll);
        root.Children.Add(_emptyText);

        var viewAll = new Button
        {
            Content = "Xem tất cả",
            Style = TaskCard.TryStyle("SecondaryButton"),
            Margin = new Thickness(12, 4, 12, 12),
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        viewAll.Click += (_, _) => _viewAllAction();
        root.Children.Add(viewAll);

        Content = root;
        Refresh();
    }

    /// <summary>Nạp lại N mục mới nhất của người đang đăng nhập.</summary>
    public void Refresh()
    {
        _items.Children.Clear();
        List<Notification> items;
        try
        {
            items = new NotificationService(_db()).ListRecent(_currentUserId(), MaxShown);
        }
        catch
        {
            items = new List<Notification>();
        }

        _emptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var n in items) _items.Children.Add(ItemRow(n));
    }

    private Border ItemRow(Notification n)
    {
        var row = new Border
        {
            BorderBrush = TaskCard.Brush("CardBorder", "#E2E8F0"),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(12, 8, 12, 8),
        };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var text = new StackPanel();
        var title = new TextBlock
        {
            Text = n.Title,
            FontSize = 14,
            FontWeight = n.IsRead ? FontWeights.Normal : FontWeights.Bold,
            Foreground = TaskCard.Brush("TextMain", "#0F172A"),
            TextWrapping = TextWrapping.Wrap,
        };
        text.Children.Add(title);
        if (!string.IsNullOrWhiteSpace(n.Body))
        {
            text.Children.Add(new TextBlock
            {
                Text = n.Body,
                FontSize = 13,
                Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0),
            });
        }

        text.Children.Add(new TextBlock
        {
            Text = n.CreatedAtUtc.ToLocalTime().ToString("HH:mm dd/MM/yyyy"),
            FontSize = 12,
            Foreground = TaskCard.Brush("TextSub", "#5E6E83"),
            Margin = new Thickness(0, 2, 0, 0),
        });
        Grid.SetColumn(text, 0);
        grid.Children.Add(text);
        var open = new Button
        {
            Content = "Mở",
            Style = TaskCard.TryStyle("TextButton"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0),
        };
        open.Click += (_, _) => Open(n);
        Grid.SetColumn(open, 1);
        grid.Children.Add(open);
        row.Child = grid;
        return row;
    }

    private void Open(Notification n)
    {
        try
        {
            new NotificationService(_db()).MarkRead(n.Id);
        }
        catch
        {
            // Đánh dấu đã đọc lỗi thì vẫn mở màn (không chặn người dùng).
        }

        _badgeRefresh();
        _openAction(n);
    }

    private void MarkAllRead()
    {
        try
        {
            new NotificationService(_db()).MarkAllRead(_currentUserId());
        }
        catch
        {
            // Lỗi thì panel giữ nguyên, badge không đổi.
        }

        Refresh();
        _badgeRefresh();
    }
}
