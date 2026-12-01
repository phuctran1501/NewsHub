namespace NewsHub.Application.Features.Comments.Services;

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using NewsHub.Application.Common.Interfaces;

/// <summary>
/// Bộ lọc từ khóa cấm cơ bản (tiếng Việt không dấu + tiếng Anh + spam cờ bạc/lừa đảo).
/// Sử dụng ranh giới từ (word boundary) sau khi chuẩn hóa Unicode để hạn chế false positive.
/// </summary>
public sealed partial class CommentProfanityFilter : ICommentProfanityFilter
{
    private static readonly string[] BannedPhrases =
    [
        // Ngôn từ xúc phạm / thô tục phổ biến (đã bỏ dấu)
        "dm", "dcm", "dkm", "vkl", "vcl", "vl", "clgt", "cc",
        "du ma", "dit me", "dit cu", "con cac", "cai lon", "mat day", "do ngu", "oc cho",
        "fuck", "shit", "bitch", "asshole", "bastard",
        // Spam cờ bạc / cá độ / lừa đảo phổ biến
        "ca do bong da", "nha cai uy tin", "tai xiu online", "no hu", "lo de truc tuyen",
        "vay tien nong", "ban do choi nguoi lon", "link sex", "web sex"
    ];

    private static readonly Regex BannedRegex = BuildRegex();

    public ProfanityCheckResult Check(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return new ProfanityCheckResult(false);
        }

        var normalized = NormalizeForFilter(content);
        if (BannedRegex.IsMatch(normalized))
        {
            return new ProfanityCheckResult(
                true,
                "Hệ thống tự động phát hiện ngôn từ nhạy cảm hoặc nội dung spam cần kiểm duyệt.");
        }

        return new ProfanityCheckResult(false);
    }

    private static string NormalizeForFilter(string input)
    {
        var preprocessed = input
            .Trim()
            .Replace("đ", "d", StringComparison.OrdinalIgnoreCase)
            .Replace("Đ", "d", StringComparison.OrdinalIgnoreCase);

        var formD = preprocessed.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (var ch in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch);
            }
        }

        var ascii = sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        ascii = NonAlphanumericRegex().Replace(ascii, " ");
        return MultiWhitespaceRegex().Replace(ascii, " ").Trim();
    }

    private static Regex BuildRegex()
    {
        var pattern = string.Join("|", BannedPhrases.Select(Regex.Escape));
        return new Regex($@"(?<![a-z0-9])(?:{pattern})(?![a-z0-9])", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    }

    [GeneratedRegex(@"[^a-z0-9\s]")]
    private static partial Regex NonAlphanumericRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiWhitespaceRegex();
}
