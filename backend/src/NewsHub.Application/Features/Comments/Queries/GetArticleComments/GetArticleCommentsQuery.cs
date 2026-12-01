namespace NewsHub.Application.Features.Comments.Queries.GetArticleComments;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Comments.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record GetArticleCommentsQuery(
    Guid ArticleId,
    int PageNumber = 1,
    int PageSize = 10) : IRequest<PagedList<CommentDto>>;

public sealed class GetArticleCommentsQueryValidator : AbstractValidator<GetArticleCommentsQuery>
{
    public GetArticleCommentsQueryValidator()
    {
        RuleFor(x => x.ArticleId)
            .NotEmpty().WithMessage("Định danh bài viết không được để trống.");

        RuleFor(x => x.PageNumber)
            .GreaterThan(0).WithMessage("Số trang (pageNumber) phải lớn hơn 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50).WithMessage("Kích thước trang (pageSize) phải từ 1 đến 50.");
    }
}

public sealed class GetArticleCommentsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser) : IRequestHandler<GetArticleCommentsQuery, PagedList<CommentDto>>
{
    public async Task<PagedList<CommentDto>> Handle(
        GetArticleCommentsQuery request,
        CancellationToken cancellationToken)
    {
        var article = await dbContext.Articles
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == request.ArticleId, cancellationToken);

        if (article is null || article.Status != ArticleStatus.Published)
        {
            throw NotFoundException.WithErrorCode("Không tìm thấy bài viết yêu cầu.", ErrorCodes.ArticleNotFound);
        }

        var currentUserId = currentUser.IsAuthenticated ? currentUser.Id : null;

        // 1. Lấy các bình luận gốc (ParentCommentId == null) hiển thị công khai
        //    (riêng tác giả vẫn thấy bình luận PendingModeration của chính mình)
        var rootQuery = dbContext.Comments
            .AsNoTracking()
            .Where(c => c.ArticleId == request.ArticleId &&
                        c.ParentCommentId == null &&
                        (c.Status == CommentStatus.Visible ||
                         (currentUserId != null &&
                          c.UserId == currentUserId.Value &&
                          c.Status == CommentStatus.PendingModeration)));

        var totalCount = await rootQuery.CountAsync(cancellationToken);

        var offset = (long)(request.PageNumber - 1) * request.PageSize;
        if (offset > int.MaxValue)
        {
            return new PagedList<CommentDto>([], request.PageNumber, request.PageSize, totalCount);
        }

        var rootComments = await rootQuery
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Skip((int)offset)
            .Take(request.PageSize)
            .Include(c => c.User)
            .ToListAsync(cancellationToken);

        if (rootComments.Count == 0)
        {
            return new PagedList<CommentDto>([], request.PageNumber, request.PageSize, totalCount);
        }

        // 2. Lấy toàn bộ replies cấp 2 của các bình luận gốc trong 1 query duy nhất (chống N+1)
        var rootIds = rootComments.Select(c => c.Id).ToList();
        var replies = await dbContext.Comments
            .AsNoTracking()
            .Where(c => c.ParentCommentId != null &&
                        rootIds.Contains(c.ParentCommentId.Value) &&
                        (c.Status == CommentStatus.Visible ||
                         (currentUserId != null &&
                          c.UserId == currentUserId.Value &&
                          c.Status == CommentStatus.PendingModeration)))
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Include(c => c.User)
            .ToListAsync(cancellationToken);

        var repliesByParent = replies
            .GroupBy(r => r.ParentCommentId!.Value)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<CommentDto>)g.Select(r => new CommentDto(
                    r.Id,
                    r.ArticleId,
                    r.ParentCommentId,
                    r.Content,
                    r.Status.ToString(),
                    r.Status == CommentStatus.PendingModeration ? r.ModerationReason : null,
                    r.ReportCount,
                    new CommentAuthorDto(
                        r.UserId,
                        r.User?.FullName ?? "Độc giả NewsHub",
                        r.User?.AvatarUrl),
                    r.CreatedAt,
                    r.UpdatedAt,
                    [])).ToList());

        var items = rootComments.Select(root => new CommentDto(
            root.Id,
            root.ArticleId,
            root.ParentCommentId,
            root.Content,
            root.Status.ToString(),
            root.Status == CommentStatus.PendingModeration ? root.ModerationReason : null,
            root.ReportCount,
            new CommentAuthorDto(
                root.UserId,
                root.User?.FullName ?? "Độc giả NewsHub",
                root.User?.AvatarUrl),
            root.CreatedAt,
            root.UpdatedAt,
            repliesByParent.GetValueOrDefault(root.Id, []))).ToList();

        return new PagedList<CommentDto>(items, request.PageNumber, request.PageSize, totalCount);
    }
}
