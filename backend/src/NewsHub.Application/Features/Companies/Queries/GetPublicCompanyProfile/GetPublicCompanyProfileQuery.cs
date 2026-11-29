namespace NewsHub.Application.Features.Companies.Queries.GetPublicCompanyProfile;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Companies.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record GetPublicCompanyProfileQuery(string IdOrCode) : IRequest<PublicCompanyDto>;

public sealed class GetPublicCompanyProfileQueryValidator : AbstractValidator<GetPublicCompanyProfileQuery>
{
    public GetPublicCompanyProfileQueryValidator()
    {
        RuleFor(x => x.IdOrCode)
            .NotEmpty().WithMessage("Mã định danh tòa soạn không được để trống.")
            .MaximumLength(64).WithMessage("Mã định danh tòa soạn không hợp lệ.");
    }
}

public sealed record CachedPublicCompanyProfile(PublicCompanyDto? Profile);

public sealed class GetPublicCompanyProfileQueryHandler(
    IApplicationDbContext dbContext,
    ICacheService cacheService) : IRequestHandler<GetPublicCompanyProfileQuery, PublicCompanyDto>
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

    public async Task<PublicCompanyDto> Handle(
        GetPublicCompanyProfileQuery request,
        CancellationToken cancellationToken)
    {
        var normalizedKey = request.IdOrCode.Trim();
        var cacheKey = $"companies:public:profile:{normalizedKey.ToLowerInvariant()}";

        var cached = await cacheService.GetOrCreateAsync(
            cacheKey,
            async ct => new CachedPublicCompanyProfile(await FetchProfileAsync(normalizedKey, ct)),
            CacheTtl,
            cancellationToken);

        if (cached.Profile is null)
        {
            throw NotFoundException.WithErrorCode(
                "Không tìm thấy tòa soạn công khai tương ứng.",
                ErrorCodes.CompanyNotFound);
        }

        return cached.Profile;
    }

    private async Task<PublicCompanyDto?> FetchProfileAsync(
        string idOrCode,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Companies
            .AsNoTracking()
            .Where(c => c.Status == CompanyStatus.Approved);

        if (Guid.TryParse(idOrCode, out var companyId))
        {
            query = query.Where(c => c.Id == companyId);
        }
        else
        {
            query = query.Where(c => c.Code == idOrCode);
        }

        return await query
            .Select(c => new PublicCompanyDto(
                c.Id,
                c.Name,
                c.Code,
                c.Owner != null ? c.Owner.FullName : null,
                c.Members.Count,
                c.Articles.Count(a => a.Status == ArticleStatus.Published),
                c.Followers.Count,
                c.CreatedAt,
                c.AvatarUrl,
                c.Address))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
