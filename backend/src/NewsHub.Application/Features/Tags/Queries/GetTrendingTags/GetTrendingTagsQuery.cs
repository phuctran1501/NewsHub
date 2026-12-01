namespace NewsHub.Application.Features.Tags.Queries.GetTrendingTags;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Tags.Constants;
using NewsHub.Application.Features.Tags.DTOs;
using NewsHub.Domain.Enums;

public sealed record GetTrendingTagsQuery(int Limit = 10) : IRequest<IReadOnlyList<TrendingTagDto>>;

public sealed class GetTrendingTagsQueryValidator : AbstractValidator<GetTrendingTagsQuery>
{
    public GetTrendingTagsQueryValidator()
    {
        RuleFor(x => x.Limit)
            .InclusiveBetween(1, 15).WithMessage("Số lượng thẻ nổi bật (limit) phải từ 1 đến 15.");
    }
}

public sealed class GetTrendingTagsQueryHandler(
    IApplicationDbContext dbContext,
    ICacheService cacheService) : IRequestHandler<GetTrendingTagsQuery, IReadOnlyList<TrendingTagDto>>
{
    private const int MaxCachedTrendingCount = 15;
    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(1);

    public async Task<IReadOnlyList<TrendingTagDto>> Handle(
        GetTrendingTagsQuery request,
        CancellationToken cancellationToken)
    {
        var cached = await cacheService.GetAsync<List<TrendingTagDto>>(TagCacheKeys.TrendingTop15, cancellationToken);
        if (cached is not null)
        {
            return cached.Take(request.Limit).ToList();
        }

        var since = DateTimeOffset.UtcNow.AddDays(-7);

        // 1. Lấy top 15 thẻ nổi bật dựa trên số bài viết Published trong 7 ngày qua
        var recentStats = await dbContext.ArticleTags
            .AsNoTracking()
            .Where(at => at.Article != null &&
                         at.Article.Status == ArticleStatus.Published &&
                         at.Article.PublishedAt != null &&
                         at.Article.PublishedAt >= since)
            .GroupBy(at => at.TagId)
            .Select(g => new
            {
                TagId = g.Key,
                RecentArticleCount = g.Count()
            })
            .ToListAsync(cancellationToken);

        var recentCountsByTagId = recentStats.ToDictionary(x => x.TagId, x => x.RecentArticleCount);

        var top15 = new List<TrendingTagDto>();

        if (recentCountsByTagId.Count > 0)
        {
            var recentTagIds = recentCountsByTagId.Keys.ToList();
            var recentTags = await dbContext.Tags
                .AsNoTracking()
                .Where(t => recentTagIds.Contains(t.Id))
                .ToListAsync(cancellationToken);

            top15.AddRange(
                recentTags
                    .Select(t => new TrendingTagDto(
                        t.Id,
                        t.Name,
                        t.Slug,
                        t.UsageCount,
                        recentCountsByTagId.GetValueOrDefault(t.Id, 0)))
                    .OrderByDescending(t => t.RecentArticleCount)
                    .ThenByDescending(t => t.UsageCount)
                    .ThenBy(t => t.Name)
                    .Take(MaxCachedTrendingCount));
        }

        // 2. Nếu 7 ngày qua chưa đủ 15 thẻ, bổ sung thêm các tag phổ biến nhất có bài Published
        if (top15.Count < MaxCachedTrendingCount)
        {
            var existingIds = top15.Select(r => r.Id).ToHashSet();
            var remaining = MaxCachedTrendingCount - top15.Count;

            var fallbackTags = await dbContext.Tags
                .AsNoTracking()
                .Where(t => !existingIds.Contains(t.Id) &&
                            t.ArticleTags.Any(at => at.Article != null && at.Article.Status == ArticleStatus.Published))
                .OrderByDescending(t => t.UsageCount)
                .ThenBy(t => t.Name)
                .Take(remaining)
                .Select(t => new TrendingTagDto(t.Id, t.Name, t.Slug, t.UsageCount, 0))
                .ToListAsync(cancellationToken);

            top15.AddRange(fallbackTags);
        }

        await cacheService.SetAsync(TagCacheKeys.TrendingTop15, top15, CacheTtl, cancellationToken);

        return top15.Take(request.Limit).ToList();
    }
}
