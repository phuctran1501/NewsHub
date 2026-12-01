namespace NewsHub.Application.Features.Articles.Queries.GetDraftArticleByPreviewToken;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Articles.Commands.ShortenDraftPreviewUrl;
using NewsHub.Application.Features.Articles.Constants;
using NewsHub.Application.Features.Articles.DTOs;
using NewsHub.Application.Features.Tags.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Exceptions;

public sealed record GetDraftArticleByPreviewTokenQuery(string Token) : IRequest<ArticleDetailDto>;

public sealed class GetDraftArticleByPreviewTokenQueryValidator : AbstractValidator<GetDraftArticleByPreviewTokenQuery>
{
    public GetDraftArticleByPreviewTokenQueryValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Preview token không được để trống.");
    }
}

public sealed class GetDraftArticleByPreviewTokenQueryHandler(
    IApplicationDbContext dbContext,
    IDraftPreviewTokenService draftPreviewTokenService,
    ICacheService? cacheService = null,
    IMemoryCache? memoryCache = null) : IRequestHandler<GetDraftArticleByPreviewTokenQuery, ArticleDetailDto>
{
    public async Task<ArticleDetailDto> Handle(
        GetDraftArticleByPreviewTokenQuery request,
        CancellationToken cancellationToken)
    {
        var effectiveToken = request.Token.Trim();

        // Hỗ trợ giải mã mã rút gọn 8 ký tự (/p/{code}) từ Redis hoặc IMemoryCache fallback sang JWT gốc
        if (!effectiveToken.Contains('.'))
        {
            var cacheKey = ArticleCacheKeys.DraftPreviewShort(effectiveToken);
            string? resolvedToken = null;

            if (cacheService is not null)
            {
                var cached = await cacheService.GetAsync<ShortPreviewCacheEntry>(cacheKey, cancellationToken);
                resolvedToken = cached?.Token;
            }

            if (string.IsNullOrWhiteSpace(resolvedToken) &&
                memoryCache is not null &&
                memoryCache.TryGetValue<string>(cacheKey, out var memToken))
            {
                resolvedToken = memToken;
            }

            if (string.IsNullOrWhiteSpace(resolvedToken))
            {
                throw new UnauthorizedException(
                    "Liên kết xem thử rút gọn không tồn tại hoặc đã hết hạn hiệu lực (2 giờ).",
                    ErrorCodes.InvalidPreviewToken);
            }

            effectiveToken = resolvedToken;
        }

        if (!draftPreviewTokenService.ValidatePreviewToken(effectiveToken, out var articleId))
        {
            throw new UnauthorizedException(
                "Liên kết xem thử bài viết không hợp lệ hoặc đã hết hạn hiệu lực (2 giờ).",
                ErrorCodes.InvalidPreviewToken);
        }

        var article = await dbContext.Articles
            .AsNoTracking()
            .Include(a => a.Author)
            .Include(a => a.Company)
            .Include(a => a.CoverImage)
            .Include(a => a.ArticleCategories)
                .ThenInclude(ac => ac.Category)
            .Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag)
            .FirstOrDefaultAsync(a => a.Id == articleId, cancellationToken);

        if (article is null)
        {
            throw NotFoundException.WithErrorCode("Không tìm thấy bài viết yêu cầu.", ErrorCodes.ArticleNotFound);
        }

        var author = article.Author!;
        var cover = article.CoverImage;
        var categories = article.ArticleCategories.Select(ac => ac.Category!).Where(c => c != null).ToList();
        var tags = article.ArticleTags
            .Where(at => at.Tag != null)
            .OrderBy(at => at.IsAiAssigned)
            .ThenBy(at => at.Tag!.Name)
            .Select(at => new TagSummaryDto(at.Tag!.Id, at.Tag.Name, at.Tag.Slug))
            .ToList();

        return new ArticleDetailDto(
            article.Id,
            article.Title,
            article.Slug,
            article.ContentHtml,
            article.Status.ToString(),
            new AuthorSummaryDto(author.Id, author.FullName, author.AvatarUrl),
            article.CompanyId,
            article.SourceName,
            article.SourceUrl,
            cover is null ? null : new CoverImageDto(cover.Id, cover.Url, cover.Width, cover.Height, cover.Format),
            article.ReadingTimeMinutes,
            article.ViewCount,
            categories.Select(c => new CategorySummaryDto(c.Id, c.Name, c.Slug)).ToList(),
            article.PublishedAt,
            article.CreatedAt,
            article.UpdatedAt,
            article.Company?.Name,
            tags);
    }
}
