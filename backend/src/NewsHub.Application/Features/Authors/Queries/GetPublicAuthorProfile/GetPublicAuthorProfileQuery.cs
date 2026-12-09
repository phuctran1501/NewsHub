namespace NewsHub.Application.Features.Authors.Queries.GetPublicAuthorProfile;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Authors.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record GetPublicAuthorProfileQuery(Guid AuthorId) : IRequest<PublicAuthorProfileDto>;

public sealed class GetPublicAuthorProfileQueryValidator : AbstractValidator<GetPublicAuthorProfileQuery>
{
    public GetPublicAuthorProfileQueryValidator()
    {
        RuleFor(x => x.AuthorId)
            .NotEmpty().WithMessage("Mã định danh tác giả không được để trống.");
    }
}

public sealed class GetPublicAuthorProfileQueryHandler(
    IApplicationDbContext dbContext,
    ICacheService cacheService) : IRequestHandler<GetPublicAuthorProfileQuery, PublicAuthorProfileDto>
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

    public async Task<PublicAuthorProfileDto> Handle(
        GetPublicAuthorProfileQuery request,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"authors:public:{request.AuthorId:N}";
        var cached = await cacheService.GetAsync<PublicAuthorProfileDto>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var profile = await dbContext.Users
            .AsNoTracking()
            .Where(u =>
                u.Id == request.AuthorId &&
                u.IsActive &&
                (u.Role == UserRole.Journalist || u.Articles.Any(a => a.Status == ArticleStatus.Published)))
            .Select(u => new PublicAuthorProfileDto(
                u.Id,
                u.FullName,
                u.AvatarUrl,
                u.Bio,
                u.Articles.Count(a => a.Status == ArticleStatus.Published),
                u.Articles
                    .Where(a => a.Status == ArticleStatus.Published)
                    .Select(a => (long?)a.ViewCount)
                    .Sum() ?? 0L,
                u.CreatedAt,
                u.CompanyMemberships
                    .Where(m => m.Company != null && m.Company.Status == CompanyStatus.Approved)
                    .OrderBy(m => m.Role == CompanyMemberRole.Owner ? 0 : 1)
                    .ThenBy(m => m.Company!.Name)
                    .Select(m => new AuthorAffiliatedCompanyDto(
                        m.Company!.Id,
                        m.Company.Name,
                        m.Company.Code,
                        m.Company.AvatarUrl,
                        m.Role == CompanyMemberRole.Owner ? "Chủ biên / Sở hữu" : "Phóng viên thành viên"))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        if (profile is null)
        {
            throw NotFoundException.WithErrorCode(
                "Không tìm thấy tác giả tương ứng.",
                ErrorCodes.UserNotFound);
        }

        await cacheService.SetAsync(cacheKey, profile, CacheTtl, cancellationToken);
        return profile;
    }
}
