namespace NewsHub.Application.Features.Authors.Queries.GetPublicAuthors;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Helpers;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Authors.DTOs;
using NewsHub.Domain.Enums;

public sealed record GetPublicAuthorsQuery(
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 12) : IRequest<PagedList<PublicAuthorDto>>;

public sealed class GetPublicAuthorsQueryValidator : AbstractValidator<GetPublicAuthorsQuery>
{
    public GetPublicAuthorsQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0).WithMessage("Số trang phải lớn hơn 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50).WithMessage("Kích thước trang phải từ 1 đến 50.");

        When(x => !string.IsNullOrEmpty(x.SearchTerm), () =>
        {
            RuleFor(x => x.SearchTerm!)
                .MaximumLength(100).WithMessage("Từ khóa tìm kiếm tác giả không được vượt quá 100 ký tự.");
        });
    }
}

public sealed class GetPublicAuthorsQueryHandler(
    IApplicationDbContext dbContext) : IRequestHandler<GetPublicAuthorsQuery, PagedList<PublicAuthorDto>>
{
    public async Task<PagedList<PublicAuthorDto>> Handle(
        GetPublicAuthorsQuery request,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Users
            .AsNoTracking()
            .Where(u =>
                u.IsActive &&
                (u.Role == UserRole.Journalist || u.Articles.Any(a => a.Status == ArticleStatus.Published)));

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var sanitized = SearchTermHelper.SanitizeLower(request.SearchTerm);
            if (string.IsNullOrWhiteSpace(sanitized))
            {
                return new PagedList<PublicAuthorDto>([], request.PageNumber, request.PageSize, 0);
            }

            query = query.Where(u => u.FullName.ToLower().Contains(sanitized));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var offset = (long)(request.PageNumber - 1) * request.PageSize;
        if (offset > int.MaxValue || totalCount == 0)
        {
            return new PagedList<PublicAuthorDto>([], request.PageNumber, request.PageSize, totalCount);
        }

        var items = await query
            .OrderByDescending(u => u.Articles.Count(a => a.Status == ArticleStatus.Published))
            .ThenBy(u => u.FullName)
            .ThenBy(u => u.Id)
            .Skip((int)offset)
            .Take(request.PageSize)
            .Select(u => new PublicAuthorDto(
                u.Id,
                u.FullName,
                u.AvatarUrl,
                u.Bio,
                u.Articles.Count(a => a.Status == ArticleStatus.Published),
                u.CompanyMemberships
                    .Where(m => m.Company != null && m.Company.Status == CompanyStatus.Approved)
                    .OrderBy(m => m.Role == CompanyMemberRole.Owner ? 0 : 1)
                    .ThenBy(m => m.Company!.Name)
                    .Select(m => m.Company!.Name)
                    .FirstOrDefault(),
                u.CompanyMemberships
                    .Where(m => m.Company != null && m.Company.Status == CompanyStatus.Approved)
                    .OrderBy(m => m.Role == CompanyMemberRole.Owner ? 0 : 1)
                    .ThenBy(m => m.Company!.Name)
                    .Select(m => m.Company!.Code)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return new PagedList<PublicAuthorDto>(items, request.PageNumber, request.PageSize, totalCount);
    }
}
