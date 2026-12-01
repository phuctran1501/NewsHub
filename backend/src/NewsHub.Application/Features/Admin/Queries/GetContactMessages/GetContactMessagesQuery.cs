namespace NewsHub.Application.Features.Admin.Queries.GetContactMessages;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Admin.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record GetContactMessagesQuery(
    int PageNumber = 1,
    int PageSize = 10,
    ContactMessageStatus? Status = null) : IRequest<PagedList<AdminContactMessageDto>>;

public sealed class GetContactMessagesQueryValidator : AbstractValidator<GetContactMessagesQuery>
{
    public GetContactMessagesQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0).WithMessage("Số trang (pageNumber) phải lớn hơn 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50).WithMessage("Kích thước trang (pageSize) phải từ 1 đến 50.");
    }
}

public sealed class GetContactMessagesQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser) : IRequestHandler<GetContactMessagesQuery, PagedList<AdminContactMessageDto>>
{
    public async Task<PagedList<AdminContactMessageDto>> Handle(
        GetContactMessagesQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException("Vui lòng đăng nhập để tiếp tục.", ErrorCodes.Unauthorized);
        }

        if (!currentUser.IsInRole(UserRole.Admin))
        {
            throw new ForbiddenException("Chỉ quản trị viên mới có quyền xem hộp thư liên hệ.", ErrorCodes.PermissionDenied);
        }

        var query = dbContext.ContactMessages.AsNoTracking();

        if (request.Status.HasValue)
        {
            query = query.Where(c => c.Status == request.Status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(c => new AdminContactMessageDto(
                c.Id,
                c.UserId,
                c.SenderName,
                c.SenderEmail,
                c.Topic,
                c.Subject,
                c.Message,
                c.Status,
                c.AdminNote,
                c.CreatedAt,
                c.ResolvedAt,
                c.ResolvedBy))
            .ToListAsync(cancellationToken);

        return new PagedList<AdminContactMessageDto>(items, request.PageNumber, request.PageSize, totalCount);
    }
}
