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
            var term = request.Query.Trim().TrimStart('#').ToLowerInvariant();
            var slugTerm = SlugHelper.GenerateSlug(term, 60);

            if (!string.IsNullOrWhiteSpace(slugTerm))
            {
                query = query.Where(t =>
                    EF.Functions.Like(t.Name.ToLower(), $"%{term}%") ||
                    EF.Functions.Like(t.Slug, $"%{slugTerm}%"));
            }
            else
            {
                query = query.Where(t => EF.Functions.Like(t.Name.ToLower(), $"%{term}%"));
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
