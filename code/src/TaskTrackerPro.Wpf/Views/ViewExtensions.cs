namespace TaskTrackerPro.Wpf.Views;

/// <summary>Việc 130, vòng W1 (STD-G10): helper dùng chung cho các view — trước
/// đây giấu trong <c>ContractsView.cs</c> nhưng <c>FinanceView.cs</c> cũng dùng
/// (xem <c>ContractsView.cs:241</c>, <c>FinanceView.cs:320</c>). Đặt ở file
/// riêng cạnh các helper view đã có để người sau tìm được.</summary>
internal static class ViewExtensions
{
    public static T Also<T>(this T value, Action<T> action)
    {
        action(value);
        return value;
    }
}
