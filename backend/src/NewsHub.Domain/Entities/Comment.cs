namespace NewsHub.Domain.Entities;

using NewsHub.Domain.Enums;
using NewsHub.Domain.Interfaces;

/// <summary>
/// Thực thể bình luận độc giả dưới bài báo (hỗ trợ phân cấp trả lời 2 tầng và kiểm duyệt).
/// </summary>
public class Comment : IHasCreatedAt, IHasUpdatedAt
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ArticleId { get; set; }
    public Guid UserId { get; set; }
    public Guid? ParentCommentId { get; set; }
    public required string Content { get; set; }
    public CommentStatus Status { get; set; } = CommentStatus.Visible;
    public string? ModerationReason { get; set; }
    public int ReportCount { get; set; } = 0;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }

    // Navigation properties
    public Article? Article { get; set; }
    public User? User { get; set; }
    public Comment? ParentComment { get; set; }
    public ICollection<Comment> Replies { get; set; } = new List<Comment>();
    public ICollection<CommentReport> Reports { get; set; } = new List<CommentReport>();
}
