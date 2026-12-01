namespace NewsHub.Domain.Entities;

using NewsHub.Domain.Interfaces;

/// <summary>
/// Thực thể thẻ dòng sự kiện / chủ đề độc lập (ví dụ: #AFFCup, #BaoSo3).
/// </summary>
public class Tag : IHasCreatedAt
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Name { get; set; }
    public required string Slug { get; set; }
    public int UsageCount { get; set; } = 0;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public ICollection<ArticleTag> ArticleTags { get; set; } = new HashSet<ArticleTag>();
}
