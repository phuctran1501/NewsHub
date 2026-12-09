namespace NewsHub.Application.Features.Search.DTOs;

public sealed record DiscoverCategoryItemDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? GroupKey);

public sealed record DiscoverAuthorItemDto(
    Guid Id,
    string FullName,
    string? AvatarUrl,
    string? Bio,
    int PublishedArticleCount);

public sealed record DiscoverCompanyItemDto(
    Guid Id,
    string Name,
    string Code,
    string? AvatarUrl,
    int PublishedArticleCount);

public sealed record DiscoverEntitiesDto(
    IReadOnlyList<DiscoverCategoryItemDto> Categories,
    IReadOnlyList<DiscoverAuthorItemDto> Authors,
    IReadOnlyList<DiscoverCompanyItemDto> Companies);
