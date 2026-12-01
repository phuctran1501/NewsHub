namespace NewsHub.Application.Features.Tags.Queries.GetArticlesByTag;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Helpers;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Articles.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record GetArticlesByTagQuery(
    string Slug,
    int PageNumber = 1,
    int PageSize = 10,
    string? SortBy = "latest") : IRequest<PagedList<ArticleSummaryDto>>;

public sealed class GetArticlesByTagQueryValidator : AbstractValidator<GetArticlesByTagQuery>
{
    public GetArticlesByTagQueryValidator()
    {
        RuleFor(x => x.Slug)
            .NotEmpty().WithMessage("Đường dẫn (slug) của thẻ sự kiện không được để trống.")
            .MaximumLength(60).WithMessage("Đường dẫn (slug) của thẻ sự kiện không được vượt quá 60 ký tự.");

        RuleFor(x => x.PageNumber)
            .GreaterThan(0).WithMessage("Số trang (pageNumber) phải lớn hơn 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50).WithMessage("Kích thước trang (pageSize) phải từ 1 đến 50.");
    }
}

public sealed class GetArticlesByTagQueryHandler(
    IApplicationDbContext dbContext) : IRequestHandler<GetArticlesByTagQuery, PagedList<ArticleSummaryDto>>
{
    public async Task<PagedList<ArticleSummaryDto>> Handle(
        GetArticlesByTagQuery request,
        CancellationToken cancellationToken)
    {
        var cleanSlug = request.Slug.Trim().ToLowerInvariant();

        var tag = await dbContext.Tags
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Slug == cleanSlug, cancellationToken);

        if (tag is null)
        {
            throw NotFoundException.WithErrorCode(
                $"Không tìm thấy thẻ sự kiện '{cleanSlug}'.",
                ErrorCodes.TagNotFound);
        }

        var query = dbContext.Articles
            .AsNoTracking()
            .Where(a => a.Status == ArticleStatus.Published &&
                        a.ArticleTags.Any(at => at.TagId == tag.Id));

        var totalCount = await query.CountAsync(cancellationToken);

        query = request.SortBy?.ToLowerInvariant() switch
        {
            "oldest" => query.OrderBy(a => a.PublishedAt).ThenBy(a => a.Id),
            "mostread" => query.OrderByDescending(a => a.ViewCount).ThenByDescending(a => a.Id),
            _ => query.OrderByDescending(a => a.PublishedAt).ThenByDescending(a => a.Id)
        };

        var offset = (long)(request.PageNumber - 1) * request.PageSize;
        if (offset > int.MaxValue)
        {
            return new PagedList<ArticleSummaryDto>(
                new List<ArticleSummaryDto>(),
                request.PageNumber,
                request.PageSize,
                totalCount);
        }

        var articles = await query
            .Skip((int)offset)
            .Take(request.PageSize)
            .Include(a => a.Author)
            .Include(a => a.Company)
            .Include(a => a.CoverImage)
            .Include(a => a.ArticleCategories)
                .ThenInclude(ac => ac.Category)
            .ToListAsync(cancellationToken);

        var items = articles.Select(a =>
        {
            var author = a.Author!;
            var cover = a.CoverImage;
            var categories = a.ArticleCategories
                .Select(ac => ac.Category!)
                .Where(c => c != null)
                .ToList();

            return new ArticleSummaryDto(
                a.Id,
                a.Title,
                a.Slug,
                HtmlExcerptHelper.ExtractExcerpt(a.ContentHtml),
                a.Status.ToString(),
                new AuthorSummaryDto(author.Id, author.FullName, author.AvatarUrl),
                a.CompanyId,
                cover is null ? null : new CoverImageDto(cover.Id, cover.Url, cover.Width, cover.Height, cover.Format),
                a.ReadingTimeMinutes,
                a.ViewCount,
                categories.Select(c => new CategorySummaryDto(c.Id, c.Name, c.Slug)).ToList(),
                a.PublishedAt,
                a.CreatedAt,
                a.Company?.Name);
        }).ToList();

        return new PagedList<ArticleSummaryDto>(items, request.PageNumber, request.PageSize, totalCount);
    }
}
