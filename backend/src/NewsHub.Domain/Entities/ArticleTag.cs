namespace NewsHub.Domain.Entities;

using NewsHub.Domain.Interfaces;

/// <summary>
/// Thực thể quan hệ nhiều-nhiều giữa Bài viết và Thẻ dòng sự kiện (Tag).
/// </summary>
public class ArticleTag : IHasCreatedAt
{
    public Guid ArticleId { get; set; }
    public Guid TagId { get; set; }
    public bool IsAiAssigned { get; set; } = false;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public Article? Article { get; set; }
    public Tag? Tag { get; set; }
}
