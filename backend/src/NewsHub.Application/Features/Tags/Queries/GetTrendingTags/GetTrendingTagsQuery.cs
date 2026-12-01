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
    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(1);

    public async Task<IReadOnlyList<TrendingTagDto>> Handle(
        GetTrendingTagsQuery request,
        CancellationToken cancellationToken)
    {
        var cacheKey = TagCacheKeys.Trending(request.Limit);
        var cached = await cacheService.GetAsync<List<TrendingTagDto>>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var since = DateTimeOffset.UtcNow.AddDays(-7);

        // 1. Lấy top thẻ nổi bật dựa trên số bài viết Published trong 7 ngày qua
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

        var result = new List<TrendingTagDto>();

        if (recentCountsByTagId.Count > 0)
        {
            var recentTagIds = recentCountsByTagId.Keys.ToList();
            var recentTags = await dbContext.Tags
                .AsNoTracking()
                .Where(t => recentTagIds.Contains(t.Id))
                .ToListAsync(cancellationToken);

            result.AddRange(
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
                    .Take(request.Limit));
        }

        // 2. Nếu 7 ngày qua chưa đủ số lượng limit, bổ sung thêm các tag phổ biến nhất có bài Published
        if (result.Count < request.Limit)
        {
            var existingIds = result.Select(r => r.Id).ToHashSet();
            var remaining = request.Limit - result.Count;

            var fallbackTags = await dbContext.Tags
                .AsNoTracking()
                .Where(t => !existingIds.Contains(t.Id) &&
                            t.ArticleTags.Any(at => at.Article != null && at.Article.Status == ArticleStatus.Published))
                .OrderByDescending(t => t.UsageCount)
                .ThenBy(t => t.Name)
                .Take(remaining)
                .Select(t => new TrendingTagDto(t.Id, t.Name, t.Slug, t.UsageCount, 0))
                .ToListAsync(cancellationToken);

            result.AddRange(fallbackTags);
        }

        await cacheService.SetAsync(cacheKey, result, CacheTtl, cancellationToken);

        return result;
    }
}
