namespace NewsHub.Application.Common.Interfaces;

public sealed record ProfanityCheckResult(bool IsFlagged, string? Reason = null);

/// <summary>
/// Bộ lọc từ khóa vi phạm / ngôn từ nhạy cảm / spam độc hại cho bình luận độc giả.
/// </summary>
public interface ICommentProfanityFilter
{
    ProfanityCheckResult Check(string content);
}
