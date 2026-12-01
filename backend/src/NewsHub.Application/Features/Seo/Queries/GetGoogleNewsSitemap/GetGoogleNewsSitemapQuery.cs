namespace NewsHub.Application.Features.Seo.Queries.GetGoogleNewsSitemap;

using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Seo.Constants;
using NewsHub.Application.Features.Seo.DTOs;
using NewsHub.Application.Features.Seo.Options;
using NewsHub.Domain.Enums;

public sealed record GetGoogleNewsSitemapQuery(int WindowHours = 48, int MaxItems = 1000)
    : IRequest<GoogleNewsSitemapDataDto>;

public sealed class GetGoogleNewsSitemapQueryHandler(
    IApplicationDbContext dbContext,
    ICacheService cacheService,
    IOptions<SeoOptions> seoOptions) : IRequestHandler<GetGoogleNewsSitemapQuery, GoogleNewsSitemapDataDto>
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    public async Task<GoogleNewsSitemapDataDto> Handle(
        GetGoogleNewsSitemapQuery request,
        CancellationToken cancellationToken)
    {
        var windowHours = Math.Clamp(request.WindowHours, 1, 168);
        var maxItems = Math.Clamp(request.MaxItems, 1, 1000);
        var isDefault = windowHours == 48 && maxItems == 1000;

        if (isDefault)
        {
            var cached = await cacheService.GetAsync<GoogleNewsSitemapDataDto>(
                SeoCacheKeys.GoogleNewsSitemap,
                cancellationToken);
            if (cached is not null)
            {
                return cached;
            }
        }

        var options = seoOptions.Value;
        var cutoff = DateTimeOffset.UtcNow.AddHours(-windowHours);

        var rawItems = await dbContext.Articles
            .AsNoTracking()
            .Where(a => a.Status == ArticleStatus.Published
                        && a.PublishedAt.HasValue
                        && a.PublishedAt.Value >= cutoff)
            .OrderByDescending(a => a.PublishedAt)
            .ThenByDescending(a => a.CreatedAt)
            .Take(maxItems)
            .Select(a => new
            {
                a.Id,
                a.Title,
                a.Slug,
                PublishedAt = a.PublishedAt!.Value,
                a.UpdatedAt,
                AuthorName = a.Author != null ? a.Author.FullName : options.SiteName,
                CoverImageUrl = a.CoverImage != null ? a.CoverImage.Url : null,
                CoverImageFormat = a.CoverImage != null ? a.CoverImage.Format : null,
                CoverImageBytes = a.CoverImage != null ? a.CoverImage.Bytes : 0L,
                PrimaryCategory = a.ArticleCategories
                    .Select(ac => new { ac.Category!.Name, ac.Category.Slug })
                    .FirstOrDefault(),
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
            string.Empty,
            a.PublishedAt,
            a.UpdatedAt,
            a.AuthorName,
            a.CoverImageUrl,
            a.CoverImageFormat,
            a.CoverImageBytes,
            a.PrimaryCategory?.Name,
            a.PrimaryCategory?.Slug,
            a.Tags)).ToList();

        var result = new GoogleNewsSitemapDataDto(
            options.SiteName,
            options.GetNormalizedBaseUrl(),
            string.IsNullOrWhiteSpace(options.Language) ? "vi" : options.Language,
            items);

        if (isDefault)
        {
            await cacheService.SetAsync(SeoCacheKeys.GoogleNewsSitemap, result, CacheTtl, cancellationToken);
        }

        return result;
    }
}
