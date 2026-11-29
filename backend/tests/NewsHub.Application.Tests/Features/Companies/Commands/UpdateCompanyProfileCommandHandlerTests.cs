namespace NewsHub.Application.Tests.Features.Companies.Commands;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Companies.Commands.UpdateCompanyProfile;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class UpdateCompanyProfileCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<ICacheService> _cacheServiceMock = new();

    private UpdateCompanyProfileCommandHandler CreateHandler() => new(
        _dbContextMock.Object,
        _currentUserMock.Object,
        _unitOfWorkMock.Object,
        _cacheServiceMock.Object);

    [Fact]
    public async Task Handle_WhenUserIsNotOwner_ShouldThrowForbiddenException()
    {
        var userId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Journalist)).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(userId);

        var member = new CompanyMember { CompanyId = companyId, UserId = userId, Role = CompanyMemberRole.Member };
        _dbContextMock.Setup(db => db.CompanyMembers).Returns(new List<CompanyMember> { member }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new UpdateCompanyProfileCommand(companyId, null, "Hà Nội"), CancellationToken.None));

        Assert.Equal(ErrorCodes.OnlyOwnerAllowed, ex.ErrorCode);
    }

    [Fact]
    public async Task Handle_WhenCompanyIsNotApproved_ShouldThrowNotFoundException()
    {
        var ownerId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Journalist)).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(ownerId);

        var ownerMember = new CompanyMember { CompanyId = companyId, UserId = ownerId, Role = CompanyMemberRole.Owner };
        var pendingCompany = new Company
        {
            Id = companyId,
            Name = "Pending Co",
            Code = "12345678",
            TaxCode = "0101010101",
            Status = CompanyStatus.Pending,
            OwnerId = ownerId,
        };

        _dbContextMock.Setup(db => db.CompanyMembers).Returns(new List<CompanyMember> { ownerMember }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Companies).Returns(new List<Company> { pendingCompany }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        var ex = await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateCompanyProfileCommand(companyId, null, "TP.HCM"), CancellationToken.None));

        Assert.Equal(ErrorCodes.CompanyNotFound, ex.ErrorCode);
    }

    [Fact]
    public async Task Handle_WhenValidOwner_ShouldUpdateAvatarAddressAndInvalidateCache()
    {
        var ownerId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Journalist)).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(ownerId);

        var ownerMember = new CompanyMember { CompanyId = companyId, UserId = ownerId, Role = CompanyMemberRole.Owner };
        var company = new Company
        {
            Id = companyId,
            Name = "Nhịp Sống Công Nghệ",
            Code = "66202601",
            TaxCode = "0316620261",
            Status = CompanyStatus.Approved,
            OwnerId = ownerId,
            Owner = new User { Id = ownerId, FullName = "Owner", Email = "o@test.vn", PasswordHash = "x" },
        };

        _dbContextMock.Setup(db => db.CompanyMembers).Returns(new List<CompanyMember> { ownerMember }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Companies).Returns(new List<Company> { company }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article>().BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.CompanyFollowers).Returns(new List<CompanyFollower>().BuildMockDbSet().Object);

        var handler = CreateHandler();
        var avatarUrl = "https://res.cloudinary.com/demo/image/upload/v1/avatar.webp";

        var result = await handler.Handle(
            new UpdateCompanyProfileCommand(companyId, avatarUrl, "  Quận 1, TP.HCM  "),
            CancellationToken.None);

        Assert.Equal(avatarUrl, company.AvatarUrl);
        Assert.Equal("Quận 1, TP.HCM", company.Address);
        Assert.Equal(avatarUrl, result.AvatarUrl);
        Assert.Equal("Quận 1, TP.HCM", result.Address);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _cacheServiceMock.Verify(c => c.RemoveByPrefixAsync("companies:public:", It.IsAny<CancellationToken>()), Times.Once);
    }
}
