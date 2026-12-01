namespace NewsHub.Application.Features.Seo.DTOs;

public sealed record SeoArticleItemDto(
    Guid Id,
    string Title,
    string Slug,
    string Description,
    DateTimeOffset PublishedAt,
    DateTimeOffset? UpdatedAt,
    string AuthorName,
    string? CoverImageUrl,
    string? CoverImageFormat,
    long CoverImageBytes,
    string? PrimaryCategoryName,
    string? PrimaryCategorySlug,
    IReadOnlyList<string> Tags);

public sealed record RssFeedDataDto(
    string ChannelTitle,
    string ChannelDescription,
    string ChannelLink,
    string Language,
    DateTimeOffset LastBuildDate,
    IReadOnlyList<SeoArticleItemDto> Items);

public sealed record GoogleNewsSitemapDataDto(
    string SiteName,
    string SiteBaseUrl,
    string Language,
    IReadOnlyList<SeoArticleItemDto> Items);

public sealed record OpenGraphMetadataDto(
    string Title,
    string Description,
    string? ImageUrl,
    string CanonicalUrl,
    string SiteName,
    string AuthorName,
    string? CategoryName,
    DateTimeOffset PublishedAt,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<string> Tags);
