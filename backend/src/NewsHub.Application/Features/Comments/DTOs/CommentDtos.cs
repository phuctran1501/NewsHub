namespace NewsHub.Application.Features.Comments.DTOs;

using NewsHub.Domain.Enums;

public sealed record CommentAuthorDto(
    Guid Id,
    string FullName,
    string? AvatarUrl);

public sealed record CommentDto(
    Guid Id,
    Guid ArticleId,
    Guid? ParentCommentId,
    string Content,
    string Status,
    string? ModerationReason,
    int ReportCount,
    CommentAuthorDto Author,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<CommentDto> Replies);

public sealed record ModerationCommentDto(
    Guid Id,
    Guid ArticleId,
    string ArticleTitle,
    string ArticleSlug,
    Guid? CompanyId,
    Guid? ParentCommentId,
    string Content,
    string Status,
    string? ModerationReason,
    int ReportCount,
    IReadOnlyList<string> ReportReasons,
    CommentAuthorDto Author,
    DateTimeOffset CreatedAt);

public sealed record CreateCommentRequest(
    string Content,
    Guid? ParentCommentId = null);

public sealed record ReportCommentRequest(
    ReportReason Reason,
    string? Details = null);

public sealed record ModerateCommentRequest(
    CommentModerationAction Action,
    string? Reason = null);
