namespace NewsHub.Application.Features.Seo.Helpers;

using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

/// <summary>
/// Tiện ích làm sạch văn bản HTML, sinh trích đoạn mô tả ngắn cho RSS & OpenGraph.
/// </summary>
public static partial class SeoTextHelper
{
    [GeneratedRegex("<[^>]+>", RegexOptions.Compiled)]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex WhitespaceRegex();

    /// <summary>
    /// Ưu tiên lấy mô tả từ AI Summary (BulletPoints); nếu chưa có thì rút trích sạch từ ContentHtml.
    /// </summary>
    public static string BuildDescription(
        IReadOnlyList<string>? aiBulletPoints,
        string? contentHtml,
        int maxLength = 240)
    {
        if (aiBulletPoints is { Count: > 0 })
        {
            var cleanedPoints = aiBulletPoints
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => NormalizeWhitespace(p.Trim()))
                .ToList();

            if (cleanedPoints.Count > 0)
            {
                var joined = string.Join(" • ", cleanedPoints);
                return Truncate(joined, maxLength);
            }
        }

        return CreateExcerpt(contentHtml, maxLength);
    }

    public static string CreateExcerpt(string? html, int maxLength = 240)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        var withoutTags = HtmlTagRegex().Replace(html, " ");
        var decoded = WebUtility.HtmlDecode(withoutTags);
        var normalized = NormalizeWhitespace(decoded);

        return Truncate(normalized, maxLength);
    }

    /// <summary>
    /// Loại bỏ các ký tự điều khiển không hợp lệ trong chuẩn XML 1.0 (0x00-0x08, 0x0B, 0x0C, 0x0E-0x1F)
    /// để ngăn XmlWriter ném ArgumentException khi văn bản copy-paste từ Word/PDF.
    /// </summary>
    public static string SanitizeXmlText(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            if (XmlConvert.IsXmlChar(ch))
            {
                sb.Append(ch);
            }
        }

        return sb.ToString();
    }

    public static string GetImageMimeType(string? format)
    {
        return format?.Trim().ToLowerInvariant() switch
        {
            "jpg" or "jpeg" => "image/jpeg",
            "png" => "image/png",
            "gif" => "image/gif",
            "webp" => "image/webp",
            "avif" => "image/avif",
            _ => "image/jpeg"
        };
    }

    private static string NormalizeWhitespace(string input)
    {
        return WhitespaceRegex().Replace(input, " ").Trim();
    }

    private static string Truncate(string input, int maxLength)
    {
        if (maxLength <= 3 || input.Length <= maxLength)
        {
            return input;
        }

        var slice = input[..(maxLength - 1)].TrimEnd();
        var lastSpace = slice.LastIndexOf(' ');
        if (lastSpace > maxLength / 2)
        {
            slice = slice[..lastSpace].TrimEnd();
        }

        return $"{slice}…";
    }
}
