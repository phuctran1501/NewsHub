namespace NewsHub.Application.Features.Admin.Commands.ResolveContactMessage;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Admin.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record ResolveContactMessageCommand(
    Guid Id,
    string? AdminNote = null) : IRequest<AdminContactMessageDto>;

public sealed class ResolveContactMessageCommandValidator : AbstractValidator<ResolveContactMessageCommand>
{
    public ResolveContactMessageCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Định danh tin nhắn liên hệ không được để trống.");

        When(x => !string.IsNullOrEmpty(x.AdminNote), () =>
        {
            RuleFor(x => x.AdminNote!)
                .MaximumLength(500).WithMessage("Ghi chú phản hồi không được vượt quá 500 ký tự.");
        });
    }
}

public sealed class ResolveContactMessageCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser,
    INotificationService notificationService) : IRequestHandler<ResolveContactMessageCommand, AdminContactMessageDto>
{
    public async Task<AdminContactMessageDto> Handle(
        ResolveContactMessageCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || !currentUser.Id.HasValue)
        {
            throw new UnauthorizedException("Vui lòng đăng nhập để tiếp tục.", ErrorCodes.Unauthorized);
        }

        if (!currentUser.IsInRole(UserRole.Admin))
        {
            throw new ForbiddenException("Chỉ quản trị viên mới có quyền xử lý tin nhắn liên hệ.", ErrorCodes.PermissionDenied);
        }

        var contact = await dbContext.ContactMessages
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (contact is null)
        {
            throw NotFoundException.WithErrorCode("Không tìm thấy tin nhắn liên hệ.", ErrorCodes.ResourceNotFound);
        }

        var wasPending = contact.Status == ContactMessageStatus.Pending;

        contact.Status = ContactMessageStatus.Resolved;
        contact.AdminNote = string.IsNullOrWhiteSpace(request.AdminNote) ? null : request.AdminNote.Trim();
        if (wasPending || !contact.ResolvedAt.HasValue)
        {
            contact.ResolvedAt = DateTimeOffset.UtcNow;
            contact.ResolvedBy = currentUser.Id.Value;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (wasPending && contact.UserId.HasValue)
        {
            try
            {
                var replyBody = string.IsNullOrWhiteSpace(contact.AdminNote)
                    ? $"Yêu cầu \"{contact.Subject}\" của bạn đã được Ban Quản trị tiếp nhận và xử lý."
                    : $"Phản hồi cho yêu cầu \"{contact.Subject}\": {contact.AdminNote}";

                var notification = new NotificationDto(
                    Guid.CreateVersion7(),
                    NotificationType.SystemBroadcast,
                    "Phản hồi từ Quản trị viên NewsHub",
                    replyBody,
                    contact.Id);

                await notificationService.SendToUserAsync(contact.UserId.Value, notification, cancellationToken);
            }
            catch
            {
                // Không chặn quy trình xử lý nếu gửi SignalR thất bại
            }
        }

        return new AdminContactMessageDto(
            contact.Id,
            contact.UserId,
            contact.SenderName,
            contact.SenderEmail,
            contact.Topic,
            contact.Subject,
            contact.Message,
            contact.Status,
            contact.AdminNote,
            contact.CreatedAt,
            contact.ResolvedAt,
            contact.ResolvedBy);
    }
}
