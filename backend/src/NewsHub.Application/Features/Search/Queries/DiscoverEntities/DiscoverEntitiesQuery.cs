namespace NewsHub.Application.Features.Search.Queries.DiscoverEntities;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Helpers;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Search.DTOs;
using NewsHub.Domain.Common;
using NewsHub.Domain.Enums;

public sealed record DiscoverEntitiesQuery(
    string Query,
    int Limit = 5) : IRequest<DiscoverEntitiesDto>;

public sealed class DiscoverEntitiesQueryValidator : AbstractValidator<DiscoverEntitiesQuery>
{
    public DiscoverEntitiesQueryValidator()
    {
        RuleFor(x => x.Query)
            .NotEmpty().WithMessage("Từ khóa tìm kiếm không được để trống.")
            .MaximumLength(100).WithMessage("Từ khóa tìm kiếm không được vượt quá 100 ký tự.");

        RuleFor(x => x.Limit)
            .InclusiveBetween(1, 10).WithMessage("Số lượng gợi ý (limit) phải từ 1 đến 10.");
    }
}

public sealed class DiscoverEntitiesQueryHandler(
    IApplicationDbContext dbContext) : IRequestHandler<DiscoverEntitiesQuery, DiscoverEntitiesDto>
{
    public async Task<DiscoverEntitiesDto> Handle(
        DiscoverEntitiesQuery request,
        CancellationToken cancellationToken)
    {
        var sanitized = SearchTermHelper.Sanitize(request.Query);
        var sanitizedLower = sanitized.ToLowerInvariant();
        var slugTerm = SlugHelper.GenerateSlug(sanitized, 80);

        if (string.IsNullOrWhiteSpace(sanitizedLower) && string.IsNullOrWhiteSpace(slugTerm))
        {
            return new DiscoverEntitiesDto([], [], []);
        }

        // 1. Chuyên mục khớp tên hoặc slug (hỗ trợ cả tiếng Việt có dấu lẫn không dấu qua SlugHelper)
        var categoryQuery = dbContext.Categories.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(sanitizedLower) && !string.IsNullOrWhiteSpace(slugTerm))
        {
            categoryQuery = categoryQuery.Where(c =>
                c.Name.ToLower().Contains(sanitizedLower) ||
                c.Slug.Contains(slugTerm));
        }
        else if (!string.IsNullOrWhiteSpace(sanitizedLower))
        {
            categoryQuery = categoryQuery.Where(c => c.Name.ToLower().Contains(sanitizedLower));
        }

        var categories = await categoryQuery
            .OrderBy(c => c.Name)
            .Take(request.Limit)
            .Select(c => new DiscoverCategoryItemDto(
                c.Id,
                c.Name,
                c.Slug,
                c.Description,
                c.GroupKey))
            .ToListAsync(cancellationToken);

        // 2. Tác giả (chỉ tài khoản đang hoạt động là nhà báo hoặc có bài xuất bản)
        var authors = string.IsNullOrWhiteSpace(sanitizedLower)
            ? []
            : await dbContext.Users
                .AsNoTracking()
                .Where(u =>
                    u.IsActive &&
                    (u.Role == UserRole.Journalist || u.Articles.Any(a => a.Status == ArticleStatus.Published)) &&
                    u.FullName.ToLower().Contains(sanitizedLower))
                .OrderByDescending(u => u.Articles.Count(a => a.Status == ArticleStatus.Published))
                .ThenBy(u => u.FullName)
                .Take(request.Limit)
                .Select(u => new DiscoverAuthorItemDto(
                    u.Id,
                    u.FullName,
                    u.AvatarUrl,
                    u.Bio,
                    u.Articles.Count(a => a.Status == ArticleStatus.Published)))
                .ToListAsync(cancellationToken);

        // 3. Tòa soạn đã phê duyệt (khớp tên hoặc mã định danh 8 số)
        var companies = string.IsNullOrWhiteSpace(sanitizedLower)
            ? []
            : await dbContext.Companies
                .AsNoTracking()
                .Where(c =>
                    c.Status == CompanyStatus.Approved &&
                    (c.Code == sanitized || c.Name.ToLower().Contains(sanitizedLower)))
                .OrderByDescending(c => c.Articles.Count(a => a.Status == ArticleStatus.Published))
                .ThenBy(c => c.Name)
                .Take(request.Limit)
                .Select(c => new DiscoverCompanyItemDto(
                    c.Id,
                    c.Name,
                    c.Code,
                    c.AvatarUrl,
                    c.Articles.Count(a => a.Status == ArticleStatus.Published)))
                .ToListAsync(cancellationToken);

        return new DiscoverEntitiesDto(categories, authors, companies);
    }
}
