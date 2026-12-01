namespace NewsHub.Application.Features.Tags.Queries.SearchTags;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Tags.DTOs;
using NewsHub.Domain.Common;

public sealed record SearchTagsQuery(
    string? Query = null,
    int Limit = 10) : IRequest<IReadOnlyList<TagSummaryDto>>;

public sealed class SearchTagsQueryValidator : AbstractValidator<SearchTagsQuery>
{
    public SearchTagsQueryValidator()
    {
        RuleFor(x => x.Limit)
            .InclusiveBetween(1, 20).WithMessage("Số lượng kết quả gợi ý (limit) phải từ 1 đến 20.");

        When(x => !string.IsNullOrEmpty(x.Query), () =>
        {
            RuleFor(x => x.Query!)
                .MaximumLength(50).WithMessage("Từ khóa tìm kiếm thẻ không được vượt quá 50 ký tự.");
        });
    }
}

public sealed class SearchTagsQueryHandler(
    IApplicationDbContext dbContext) : IRequestHandler<SearchTagsQuery, IReadOnlyList<TagSummaryDto>>
{
    public async Task<IReadOnlyList<TagSummaryDto>> Handle(
        SearchTagsQuery request,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Tags.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            // Loại bỏ các ký tự LIKE wildcard (%, _, \) để tránh match toàn bảng khi người dùng gõ ký tự đặc biệt
            var sanitizedTerm = request.Query
                .Trim()
                .TrimStart('#')
                .Replace("\\", string.Empty, StringComparison.Ordinal)
                .Replace("%", string.Empty, StringComparison.Ordinal)
                .Replace("_", string.Empty, StringComparison.Ordinal)
                .Trim()
                .ToLowerInvariant();

            var slugTerm = SlugHelper.GenerateSlug(sanitizedTerm, 60);

            if (!string.IsNullOrWhiteSpace(sanitizedTerm) && !string.IsNullOrWhiteSpace(slugTerm))
            {
                query = query.Where(t =>
                    EF.Functions.Like(t.Name.ToLower(), $"%{sanitizedTerm}%") ||
                    EF.Functions.Like(t.Slug, $"%{slugTerm}%"));
            }
            else if (!string.IsNullOrWhiteSpace(sanitizedTerm))
            {
                query = query.Where(t => EF.Functions.Like(t.Name.ToLower(), $"%{sanitizedTerm}%"));
            }
            else
            {
                return [];
            }
        }

        return await query
            .OrderByDescending(t => t.UsageCount)
            .ThenBy(t => t.Name)
            .Take(request.Limit)
            .Select(t => new TagSummaryDto(t.Id, t.Name, t.Slug))
            .ToListAsync(cancellationToken);
    }
}
