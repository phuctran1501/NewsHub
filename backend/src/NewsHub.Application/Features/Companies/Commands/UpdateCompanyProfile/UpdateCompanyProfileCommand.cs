namespace NewsHub.Application.Features.Companies.Commands.UpdateCompanyProfile;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Companies.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record UpdateCompanyProfileCommand(
    Guid CompanyId,
    string? AvatarUrl,
    string? Address) : IRequest<PublicCompanyDto>;

public sealed class UpdateCompanyProfileCommandValidator : AbstractValidator<UpdateCompanyProfileCommand>
{
    public UpdateCompanyProfileCommandValidator()
    {
        RuleFor(x => x.CompanyId)
            .NotEmpty().WithMessage("Định danh tòa soạn không được để trống.");

        When(x => !string.IsNullOrWhiteSpace(x.AvatarUrl), () =>
        {
            RuleFor(x => x.AvatarUrl!)
                .MaximumLength(500).WithMessage("Đường dẫn ảnh đại diện không được vượt quá 500 ký tự.")
                .Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                             uri.Scheme == Uri.UriSchemeHttps)
                .WithMessage("Đường dẫn ảnh đại diện phải là liên kết HTTPS hợp lệ.");
        });

        When(x => !string.IsNullOrWhiteSpace(x.Address), () =>
        {
            RuleFor(x => x.Address!)
                .MaximumLength(300).WithMessage("Địa chỉ tòa soạn không được vượt quá 300 ký tự.");
        });
    }
}

public sealed class UpdateCompanyProfileCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    ICacheService cacheService) : IRequestHandler<UpdateCompanyProfileCommand, PublicCompanyDto>
{
    public async Task<PublicCompanyDto> Handle(
        UpdateCompanyProfileCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException("Vui lòng đăng nhập để tiếp tục.", ErrorCodes.Unauthorized);
        }

        if (!currentUser.IsInRole(UserRole.Journalist))
        {
            throw new ForbiddenException("Chỉ nhà báo mới có quyền thực hiện thao tác này.", ErrorCodes.PermissionDenied);
        }

        var userId = currentUser.Id!.Value;
        var isOwner = await dbContext.CompanyMembers
            .AnyAsync(m => m.CompanyId == request.CompanyId && m.UserId == userId && m.Role == CompanyMemberRole.Owner, cancellationToken);

        if (!isOwner)
        {
            throw new ForbiddenException("Chỉ chủ sở hữu tòa soạn (Owner) mới có quyền cập nhật hồ sơ tòa soạn.", ErrorCodes.OnlyOwnerAllowed);
        }

        var company = await dbContext.Companies
            .Include(c => c.Owner)
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId && c.Status == CompanyStatus.Approved, cancellationToken);

        if (company is null)
        {
            throw NotFoundException.WithErrorCode("Không tìm thấy tòa soạn tương ứng.", ErrorCodes.CompanyNotFound);
        }

        if (request.AvatarUrl is not null)
        {
            company.AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim();
        }

        if (request.Address is not null)
        {
            company.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        }

        company.UpdatedAt = DateTimeOffset.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveByPrefixAsync("companies:public:", cancellationToken);

        var memberCount = await dbContext.CompanyMembers.CountAsync(m => m.CompanyId == company.Id, cancellationToken);
        var publishedArticleCount = await dbContext.Articles.CountAsync(a => a.CompanyId == company.Id && a.Status == ArticleStatus.Published, cancellationToken);
        var followerCount = await dbContext.CompanyFollowers.CountAsync(f => f.CompanyId == company.Id, cancellationToken);

        return new PublicCompanyDto(
            company.Id,
            company.Name,
            company.Code,
            company.Owner?.FullName,
            memberCount,
            publishedArticleCount,
            followerCount,
            company.CreatedAt,
            company.AvatarUrl,
            company.Address);
    }
}
