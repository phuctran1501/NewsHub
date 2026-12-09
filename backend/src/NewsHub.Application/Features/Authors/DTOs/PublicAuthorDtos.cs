namespace NewsHub.Application.Features.Authors.DTOs;

/// <summary>
/// Thông tin tóm tắt công khai của Tác giả / Nhà báo (tuyệt đối ẩn Email, SĐT, Số thẻ nhà báo).
/// </summary>
public sealed record PublicAuthorDto(
    Guid Id,
    string FullName,
    string? AvatarUrl,
    string? Bio,
    int PublishedArticleCount,
    string? PrimaryCompanyName = null,
    string? PrimaryCompanyCode = null);

/// <summary>
/// Thông tin Tòa soạn đã phê duyệt mà tác giả đang tham gia.
/// </summary>
public sealed record AuthorAffiliatedCompanyDto(
    Guid Id,
    string Name,
    string Code,
    string? AvatarUrl,
    string Role);

/// <summary>
/// Hồ sơ công khai đầy đủ của một Tác giả dành cho Độc giả.
/// </summary>
public sealed record PublicAuthorProfileDto(
    Guid Id,
    string FullName,
    string? AvatarUrl,
    string? Bio,
    int PublishedArticleCount,
    long TotalViews,
    DateTimeOffset JoinedAt,
    IReadOnlyList<AuthorAffiliatedCompanyDto> Companies);
