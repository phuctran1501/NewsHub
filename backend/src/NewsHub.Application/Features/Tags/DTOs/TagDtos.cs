namespace NewsHub.Application.Features.Tags.DTOs;

/// <summary>
/// DTO tóm tắt thẻ dòng sự kiện gắn trên bài viết hoặc trả về từ autocomplete.
/// </summary>
public sealed record TagSummaryDto(
    Guid Id,
    string Name,
    string Slug);

/// <summary>
/// DTO thẻ dòng sự kiện nổi bật trong 7 ngày qua.
/// </summary>
public sealed record TrendingTagDto(
    Guid Id,
    string Name,
    string Slug,
    int UsageCount,
    int RecentArticleCount);
