using System.Text;

public static class ChainFormatter
{
    public static string FormatExceptionChain(Exception ex)
    {
        var sb = new StringBuilder();
        var level = 0;
        for (var e = ex; e is not null; e = e.InnerException)
        {
            sb.AppendLine($"[Lỗi cấp {level}] {e.GetType().FullName}: {e.Message}");
            if (!string.IsNullOrWhiteSpace(e.StackTrace))
                sb.AppendLine(e.StackTrace);
            level++;
            if (level > 10) { sb.AppendLine("[...] chuỗi lỗi quá dài, cắt ở cấp 10."); break; }
        }
        return sb.ToString();
    }
}
