namespace NewsHub.Application.Features.Companies.Queries.GetPublicCompanyProfile;

using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Companies.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record GetPublicCompanyProfileQuery(string IdOrCode) : IRequest<PublicCompanyDto>;

public sealed partial class GetPublicCompanyProfileQueryValidator : AbstractValidator<GetPublicCompanyProfileQuery>
{
    [GeneratedRegex(@"^\d{8}$")]
    private static partial Regex EightDigitCodeRegex();

    public GetPublicCompanyProfileQueryValidator()
    {
        RuleFor(x => x.IdOrCode)
            .NotEmpty().WithMessage("Mã định danh tòa soạn không được để trống.")
            .Must(val =>
            {
                var trimmed = val?.Trim() ?? string.Empty;
                return Guid.TryParse(trimmed, out _) || EightDigitCodeRegex().IsMatch(trimmed);
            })
            .WithMessage("Mã định danh tòa soạn phải là mã 8 chữ số hoặc định danh hợp lệ.");
    }
}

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

        var cached = await cacheService.GetAsync<PublicCompanyDto>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var profile = await FetchProfileAsync(normalizedKey, cancellationToken);
        if (profile is null)
        {
            throw NotFoundException.WithErrorCode(
                "Không tìm thấy tòa soạn công khai tương ứng.",
                ErrorCodes.CompanyNotFound);
        }

        await cacheService.SetAsync(cacheKey, profile, CacheTtl, cancellationToken);
        return profile;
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
