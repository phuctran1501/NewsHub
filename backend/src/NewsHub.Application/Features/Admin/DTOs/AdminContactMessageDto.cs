namespace NewsHub.Application.Features.Admin.DTOs;

using NewsHub.Domain.Enums;

public sealed record AdminContactMessageDto(
    Guid Id,
    Guid? UserId,
    string SenderName,
    string SenderEmail,
    string Topic,
    string Subject,
    string Message,
    ContactMessageStatus Status,
    string? AdminNote,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt,
    Guid? ResolvedBy);
