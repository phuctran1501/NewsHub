namespace NewsHub.Application.Features.Seo.Queries.GetArticleOpenGraph;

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

public sealed record GetArticleOpenGraphQuery(string Slug) : IRequest<OpenGraphMetadataDto>;

public sealed class GetArticleOpenGraphQueryHandler(
    IApplicationDbContext dbContext,
    ICacheService cacheService,
    IOptions<SeoOptions> seoOptions) : IRequestHandler<GetArticleOpenGraphQuery, OpenGraphMetadataDto>
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(15);

    public async Task<OpenGraphMetadataDto> Handle(
        GetArticleOpenGraphQuery request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Slug))
        {
            throw NotFoundException.WithErrorCode("Không tìm thấy bài viết yêu cầu.", ErrorCodes.ArticleNotFound);
        }

        var cleanSlug = request.Slug.Trim().ToLowerInvariant();
        var cacheKey = SeoCacheKeys.ArticleOpenGraph(cleanSlug);

        var cached = await cacheService.GetAsync<OpenGraphMetadataDto>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var options = seoOptions.Value;

        var article = await dbContext.Articles
            .AsNoTracking()
            .Where(a => a.Slug == cleanSlug && a.Status == ArticleStatus.Published)
            .Select(a => new
            {
                a.Title,
                a.Slug,
                a.ContentHtml,
                PublishedAt = a.PublishedAt ?? a.CreatedAt,
                a.UpdatedAt,
                AuthorName = a.Author != null ? a.Author.FullName : options.SiteName,
                CoverImageUrl = a.CoverImage != null ? a.CoverImage.Url : null,
                CategoryName = a.ArticleCategories
                    .Select(ac => ac.Category!.Name)
                    .FirstOrDefault(),
                AiBulletPoints = a.AiSummary != null ? a.AiSummary.BulletPoints : null,
                Tags = a.ArticleTags
                    .Where(at => at.Tag != null)
                    .Select(at => at.Tag!.Name)
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (article is null)
        {
            throw NotFoundException.WithErrorCode("Không tìm thấy bài viết đã xuất bản.", ErrorCodes.ArticleNotFound);
        }

        var baseUrl = options.GetNormalizedBaseUrl();
        var canonicalUrl = $"{baseUrl}/articles/{Uri.EscapeDataString(article.Slug)}";
        var description = SeoTextHelper.BuildDescription(article.AiBulletPoints, article.ContentHtml, 200);
        if (string.IsNullOrWhiteSpace(description))
        {
            description = options.SiteDescription;
        }

        var imageUrl = !string.IsNullOrWhiteSpace(article.CoverImageUrl)
            ? article.CoverImageUrl
            : options.DefaultOgImageUrl;

        var metadata = new OpenGraphMetadataDto(
            article.Title,
            description,
            imageUrl,
            canonicalUrl,
            options.SiteName,
            article.AuthorName,
            article.CategoryName,
            article.PublishedAt,
            article.UpdatedAt,
            article.Tags);

        await cacheService.SetAsync(cacheKey, metadata, CacheTtl, cancellationToken);

        return metadata;
    }
}
