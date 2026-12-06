namespace NewsHub.Application.Features.Admin.Commands.ApprovePressCard;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record ApprovePressCardCommand(Guid UserId, string PressCardNumber) : IRequest;

public sealed class ApprovePressCardCommandValidator : AbstractValidator<ApprovePressCardCommand>
{
    public ApprovePressCardCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.PressCardNumber).NotEmpty().MaximumLength(50);
    }
}

public sealed class ApprovePressCardCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser,
    ILogger<ApprovePressCardCommandHandler> logger) : IRequestHandler<ApprovePressCardCommand>
{
    public async Task Handle(ApprovePressCardCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || !currentUser.IsInRole(UserRole.Admin))
        {
            throw new ForbiddenException("Chỉ quản trị viên mới có quyền duyệt thẻ nhà báo.", ErrorCodes.PermissionDenied);
        }

        var journalist = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == request.UserId && u.Role == UserRole.Journalist, cancellationToken);

        if (journalist is null)
        {
            throw NotFoundException.WithErrorCode("Không tìm thấy tài khoản nhà báo.", ErrorCodes.UserNotFound);
        }

        if (string.IsNullOrWhiteSpace(journalist.PressCardNumber) || journalist.PressCardNumber != request.PressCardNumber)
        {
            throw new ConflictException("Số thẻ nhà báo đã thay đổi. Vui lòng tải lại danh sách để kiểm tra.", ErrorCodes.Conflict);
        }

        if (journalist.IsPressCardVerified)
        {
            return;
        }

        journalist.IsPressCardVerified = true;
        journalist.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Hồ sơ nhà báo vừa được cập nhật. Vui lòng tải lại danh sách để kiểm tra.", ErrorCodes.Conflict);
        }

        logger.LogInformation("Admin {AdminId} approved the press card of journalist {UserId}", currentUser.Id, journalist.Id);
    }
}
