namespace TaskTrackerPro.Core;

/// <summary>Lỗi vi phạm quy tắc nghiệp vụ (dữ liệu không hợp lệ / thao tác bị chặn).
/// Service ném loại này để tầng UI hiện đúng chữ, không hiện lỗi hệ thống.</summary>
public sealed class RuleException : Exception
{
    public RuleException(string message) : base(message)
    {
    }
}
