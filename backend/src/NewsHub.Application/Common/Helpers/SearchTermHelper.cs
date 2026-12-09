namespace NewsHub.Application.Common.Helpers;

/// <summary>
/// Tiện ích làm sạch từ khóa tìm kiếm, loại bỏ ký tự wildcard LIKE để tránh khớp ngoài ý muốn.
/// </summary>
public static class SearchTermHelper
{
    public static string Sanitize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        return raw
            .Trim()
            .Replace("\\", string.Empty, StringComparison.Ordinal)
            .Replace("%", string.Empty, StringComparison.Ordinal)
            .Replace("_", string.Empty, StringComparison.Ordinal)
            .Trim();
    }

    public static string SanitizeLower(string? raw) => Sanitize(raw).ToLowerInvariant();
}
