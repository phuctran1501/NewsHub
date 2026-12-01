namespace NewsHub.Application.Features.Comments.Queries.GetModerationComments;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Comments.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record GetModerationCommentsQuery(
    int PageNumber = 1,
    int PageSize = 15,
    CommentStatus? Status = null,
    Guid? CompanyId = null) : IRequest<PagedList<ModerationCommentDto>>;

public sealed class GetModerationCommentsQueryValidator : AbstractValidator<GetModerationCommentsQuery>
{
    public GetModerationCommentsQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0).WithMessage("Số trang (pageNumber) phải lớn hơn 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50).WithMessage("Kích thước trang (pageSize) phải từ 1 đến 50.");

        When(x => x.Status.HasValue, () =>
        {
            RuleFor(x => x.Status!.Value)
                .IsInEnum().WithMessage("Trạng thái bình luận không hợp lệ.");
        });
    }
}

public sealed class GetModerationCommentsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser) : IRequestHandler<GetModerationCommentsQuery, PagedList<ModerationCommentDto>>
{
    public async Task<PagedList<ModerationCommentDto>> Handle(
        GetModerationCommentsQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || !currentUser.Id.HasValue)
        {
            throw new UnauthorizedException("Vui lòng đăng nhập để xem hàng đợi kiểm duyệt bình luận.", ErrorCodes.Unauthorized);
        }

        var userId = currentUser.Id.Value;
        var isAdmin = currentUser.IsInRole(UserRole.Admin);

        List<Guid>? ownedCompanyIds = null;
        if (!isAdmin)
        {
            ownedCompanyIds = await dbContext.CompanyMembers
                .AsNoTracking()
                .Where(m => m.UserId == userId && m.Role == CompanyMemberRole.Owner)
                .Select(m => m.CompanyId)
                .ToListAsync(cancellationToken);

            if (ownedCompanyIds.Count == 0)
            {
                throw new ForbiddenException(
                    "Chỉ quản trị viên hoặc chủ tòa soạn mới có quyền truy cập hàng đợi kiểm duyệt bình luận.",
                    ErrorCodes.CommentForbiddenModerate);
            }
        }

        var query = dbContext.Comments
            .AsNoTracking()
            .Include(c => c.User)
            .Include(c => c.Article)
            .Include(c => c.Reports)
            .AsQueryable();

        // Giới hạn phạm vi theo tòa soạn nếu là Company Owner
        if (!isAdmin && ownedCompanyIds is not null)
        {
            query = query.Where(c =>
                c.Article != null &&
                c.Article.CompanyId != null &&
                ownedCompanyIds.Contains(c.Article.CompanyId.Value));
        }

        if (request.CompanyId.HasValue)
        {
            if (!isAdmin && (ownedCompanyIds is null || !ownedCompanyIds.Contains(request.CompanyId.Value)))
            {
                throw new ForbiddenException(
                    "Bạn không có quyền kiểm duyệt bình luận của tòa soạn này.",
                    ErrorCodes.CommentForbiddenModerate);
            }

            query = query.Where(c => c.Article != null && c.Article.CompanyId == request.CompanyId.Value);
        }

        // Lọc theo trạng thái cụ thể hoặc mặc định lấy toàn bộ hàng đợi cần xử lý (PendingModeration hoặc còn báo cáo Pending)
        if (request.Status.HasValue)
        {
            query = query.Where(c => c.Status == request.Status.Value);
        }
        else
        {
            query = query.Where(c =>
                c.Status == CommentStatus.PendingModeration ||
                c.Reports.Any(r => r.Status == ReportStatus.Pending));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var offset = (long)(request.PageNumber - 1) * request.PageSize;
        if (offset > int.MaxValue)
        {
            return new PagedList<ModerationCommentDto>([], request.PageNumber, request.PageSize, totalCount);
        }

        var comments = await query
            .OrderByDescending(c => c.Status == CommentStatus.PendingModeration)
            .ThenByDescending(c => c.ReportCount)
            .ThenByDescending(c => c.CreatedAt)
            .Skip((int)offset)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var items = comments.Select(c => new ModerationCommentDto(
            c.Id,
            c.ArticleId,
            c.Article?.Title ?? string.Empty,
            c.Article?.Slug ?? string.Empty,
            c.Article?.CompanyId,
            c.ParentCommentId,
            c.Content,
            c.Status.ToString(),
            c.ModerationReason,
            c.ReportCount,
            c.Reports
                .Where(r => r.Status == ReportStatus.Pending)
                .Select(r => r.Reason.ToString())
                .Distinct()
                .ToList(),
            new CommentAuthorDto(
                c.UserId,
                c.User?.FullName ?? "Độc giả NewsHub",
                c.User?.AvatarUrl),
            c.CreatedAt)).ToList();

        return new PagedList<ModerationCommentDto>(items, request.PageNumber, request.PageSize, totalCount);
    }
}
