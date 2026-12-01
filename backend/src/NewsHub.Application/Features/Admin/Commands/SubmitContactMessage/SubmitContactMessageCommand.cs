namespace NewsHub.Application.Features.Admin.Commands.SubmitContactMessage;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Admin.DTOs;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;

public sealed record SubmitContactMessageCommand(
    string Topic,
    string Subject,
    string Message,
    string? ContactEmail = null) : IRequest<AdminContactMessageDto>;

public sealed class SubmitContactMessageCommandValidator : AbstractValidator<SubmitContactMessageCommand>
{
    public SubmitContactMessageCommandValidator()
    {
        RuleFor(x => x.Topic)
            .NotEmpty().WithMessage("Chủ đề liên hệ không được để trống.")
            .MaximumLength(100).WithMessage("Chủ đề liên hệ không được vượt quá 100 ký tự.");

        RuleFor(x => x.Subject)
            .NotEmpty().WithMessage("Tiêu đề không được để trống.")
            .MaximumLength(150).WithMessage("Tiêu đề không được vượt quá 150 ký tự.");

        RuleFor(x => x.Message)
            .NotEmpty().WithMessage("Nội dung chi tiết không được để trống.")
            .MinimumLength(10).WithMessage("Nội dung chi tiết phải có ít nhất 10 ký tự.")
            .MaximumLength(1500).WithMessage("Nội dung chi tiết không được vượt quá 1500 ký tự.");

        When(x => !string.IsNullOrEmpty(x.ContactEmail), () =>
        {
            RuleFor(x => x.ContactEmail!)
                .MaximumLength(255).WithMessage("Email liên hệ không được vượt quá 255 ký tự.");
        });
    }
}

public sealed class SubmitContactMessageCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser) : IRequestHandler<SubmitContactMessageCommand, AdminContactMessageDto>
{
    public async Task<AdminContactMessageDto> Handle(
        SubmitContactMessageCommand request,
        CancellationToken cancellationToken)
    {
        Guid? userId = null;
        var senderName = "Người dùng NewsHub";
        var senderEmail = string.IsNullOrWhiteSpace(request.ContactEmail)
            ? "Khách vãng lai"
            : request.ContactEmail.Trim();

        if (currentUser.IsAuthenticated && currentUser.Id.HasValue)
        {
            var user = await dbContext.Users
                .AsNoTracking()
                .Where(u => u.Id == currentUser.Id.Value)
                .Select(u => new { u.Id, u.FullName, Email = (string)u.Email })
                .FirstOrDefaultAsync(cancellationToken);

            if (user is not null)
            {
                userId = user.Id;
                senderName = user.FullName;
                senderEmail = user.Email;
            }
        }

        var entity = new ContactMessage
        {
            UserId = userId,
            SenderName = senderName,
            SenderEmail = senderEmail,
            Topic = request.Topic.Trim(),
            Subject = request.Subject.Trim(),
            Message = request.Message.Trim(),
            Status = ContactMessageStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        dbContext.ContactMessages.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AdminContactMessageDto(
            entity.Id,
            entity.UserId,
            entity.SenderName,
            entity.SenderEmail,
            entity.Topic,
            entity.Subject,
            entity.Message,
            entity.Status,
            entity.AdminNote,
            entity.CreatedAt,
            entity.ResolvedAt,
            entity.ResolvedBy);
    }
}
