namespace NewsHub.Application.Features.Tags.Queries.GetTagBySlug;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Tags.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record GetTagBySlugQuery(string Slug) : IRequest<TagDetailDto>;

public sealed class GetTagBySlugQueryValidator : AbstractValidator<GetTagBySlugQuery>
{
    public GetTagBySlugQueryValidator()
    {
        RuleFor(x => x.Slug)
            .NotEmpty().WithMessage("Đường dẫn (slug) của thẻ sự kiện không được để trống.")
            .MaximumLength(60).WithMessage("Đường dẫn (slug) của thẻ sự kiện không được vượt quá 60 ký tự.");
    }
}

public sealed class GetTagBySlugQueryHandler(
    IApplicationDbContext dbContext) : IRequestHandler<GetTagBySlugQuery, TagDetailDto>
{
    public async Task<TagDetailDto> Handle(
        GetTagBySlugQuery request,
        CancellationToken cancellationToken)
    {
        var cleanSlug = request.Slug.Trim().ToLowerInvariant();

        var tag = await dbContext.Tags
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Slug == cleanSlug, cancellationToken);

        if (tag is null)
        {
            throw NotFoundException.WithErrorCode(
                $"Không tìm thấy thẻ sự kiện '{cleanSlug}'.",
                ErrorCodes.TagNotFound);
        }

        var publishedCount = await dbContext.ArticleTags
            .AsNoTracking()
            .CountAsync(
                at => at.TagId == tag.Id &&
                      at.Article != null &&
                      at.Article.Status == ArticleStatus.Published,
                cancellationToken);

        return new TagDetailDto(
            tag.Id,
            tag.Name,
            tag.Slug,
            tag.UsageCount,
            publishedCount);
    }
}
