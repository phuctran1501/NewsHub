namespace NewsHub.Application.Features.Seo.Queries.GetRssFeed;

using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Seo.Constants;
using NewsHub.Application.Features.Seo.DTOs;
using NewsHub.Application.Features.Seo.Helpers;
using NewsHub.Application.Features.Seo.Options;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record GetRssFeedQuery(string? CategorySlug = null, int Limit = 20) : IRequest<RssFeedDataDto>;

public sealed class GetRssFeedQueryHandler(
    IApplicationDbContext dbContext,
    ICacheService cacheService,
    IOptions<SeoOptions> seoOptions) : IRequestHandler<GetRssFeedQuery, RssFeedDataDto>
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    public async Task<RssFeedDataDto> Handle(GetRssFeedQuery request, CancellationToken cancellationToken)
    {
        var normalizedCategorySlug = string.IsNullOrWhiteSpace(request.CategorySlug)
            ? null
            : request.CategorySlug.Trim().ToLowerInvariant();
        var limit = Math.Clamp(request.Limit, 1, 50);

        var cacheKey = normalizedCategorySlug is null
            ? SeoCacheKeys.RssAll
            : SeoCacheKeys.RssByCategory(normalizedCategorySlug);

        if (limit == 20)
        {
            var cached = await cacheService.GetAsync<RssFeedDataDto>(cacheKey, cancellationToken);
            if (cached is not null)
            {
                return cached;
            }
        }

        var options = seoOptions.Value;
        var baseUrl = options.GetNormalizedBaseUrl();
        var channelTitle = $"{options.SiteName} — Tin mới nhất";
        var channelDescription = options.SiteDescription;
        var channelLink = baseUrl;

        Guid? categoryId = null;
        if (normalizedCategorySlug is not null)
        {
            var category = await dbContext.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Slug == normalizedCategorySlug, cancellationToken);

            if (category is null)
            {
                throw NotFoundException.WithErrorCode(
                    $"Không tìm thấy chuyên mục '{normalizedCategorySlug}'.",
                    ErrorCodes.CategoryNotFound);
            }

            categoryId = category.Id;
            channelTitle = $"{category.Name} — {options.SiteName}";
            channelDescription = string.IsNullOrWhiteSpace(category.Description)
                ? $"Tin tức mới nhất chuyên mục {category.Name} trên {options.SiteName}."
                : category.Description;
            channelLink = $"{baseUrl}/categories/{Uri.EscapeDataString(category.Slug)}";
        }

        var query = dbContext.Articles
            .AsNoTracking()
            .Where(a => a.Status == ArticleStatus.Published && a.PublishedAt.HasValue);

        if (categoryId.HasValue)
        {
            var targetCategoryId = categoryId.Value;
            query = query.Where(a => a.ArticleCategories.Any(ac => ac.CategoryId == targetCategoryId));
        }

        var rawItems = await query
            .OrderByDescending(a => a.PublishedAt)
            .ThenByDescending(a => a.CreatedAt)
            .Take(limit)
            .Select(a => new
            {
                a.Id,
                a.Title,
                a.Slug,
                a.ContentHtml,
                PublishedAt = a.PublishedAt!.Value,
                a.UpdatedAt,
                AuthorName = a.Author != null ? a.Author.FullName : options.SiteName,
                CoverImageUrl = a.CoverImage != null ? a.CoverImage.Url : null,
                CoverImageFormat = a.CoverImage != null ? a.CoverImage.Format : null,
                CoverImageBytes = a.CoverImage != null ? a.CoverImage.Bytes : 0L,
                PrimaryCategory = a.ArticleCategories
                    .Select(ac => new { ac.Category!.Name, ac.Category.Slug })
                    .FirstOrDefault(),
                AiBulletPoints = a.AiSummary != null ? a.AiSummary.BulletPoints : null,
                Tags = a.ArticleTags
                    .Where(at => at.Tag != null)
                    .Select(at => at.Tag!.Name)
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var items = rawItems.Select(a => new SeoArticleItemDto(
            a.Id,
            a.Title,
            a.Slug,
            SeoTextHelper.BuildDescription(a.AiBulletPoints, a.ContentHtml, 260),
            a.PublishedAt,
            a.UpdatedAt,
            a.AuthorName,
            a.CoverImageUrl,
            a.CoverImageFormat,
            a.CoverImageBytes,
            a.PrimaryCategory?.Name,
            a.PrimaryCategory?.Slug,
            a.Tags)).ToList();

        var lastBuildDate = items.Count > 0 ? items[0].PublishedAt : DateTimeOffset.UtcNow;

        var result = new RssFeedDataDto(
            channelTitle,
            channelDescription,
            channelLink,
            string.IsNullOrWhiteSpace(options.Language) ? "vi" : options.Language,
            lastBuildDate,
            items);

        if (limit == 20)
        {
            await cacheService.SetAsync(cacheKey, result, CacheTtl, cancellationToken);
        }

        return result;
    }
}
