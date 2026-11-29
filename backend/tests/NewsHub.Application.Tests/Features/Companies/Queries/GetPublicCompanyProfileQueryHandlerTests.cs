namespace NewsHub.Application.Tests.Features.Companies.Queries;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Companies.DTOs;
using NewsHub.Application.Features.Companies.Queries.GetPublicCompanyProfile;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class GetPublicCompanyProfileQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICacheService> _cacheServiceMock = new();

    public GetPublicCompanyProfileQueryHandlerTests()
    {
        _cacheServiceMock
            .Setup(c => c.GetAsync<PublicCompanyDto>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PublicCompanyDto?)null);
    }

    [Fact]
    public async Task Handle_WhenFoundByCode_ShouldReturnApprovedPublicProfileAndCacheIt()
    {
        var company = new Company
        {
            Id = Guid.NewGuid(),
            Name = "Thời Báo Số Việt Nam",
            Code = "84920174",
            TaxCode = "0309998887",
            Address = "Quận 1, TP.HCM",
            AvatarUrl = "https://res.cloudinary.com/demo/image/upload/v1/logo.webp",
            Status = CompanyStatus.Approved,
            Owner = new User { Id = Guid.NewGuid(), FullName = "Nguyễn Hoàng Long", Email = "owner@test.vn", PasswordHash = "x" },
            Articles = new List<Article>
            {
                new() { Title = "Bài 1", Slug = "bai-1", ContentHtml = "<p>1</p>", Status = ArticleStatus.Published },
                new() { Title = "Bài 2", Slug = "bai-2", ContentHtml = "<p>2</p>", Status = ArticleStatus.Draft },
            },
            Members = new List<CompanyMember>
            {
                new() { UserId = Guid.NewGuid(), Role = CompanyMemberRole.Owner },
                new() { UserId = Guid.NewGuid(), Role = CompanyMemberRole.Member },
            },
            Followers = new List<CompanyFollower>
            {
                new() { UserId = Guid.NewGuid() },
            },
        };

        _dbContextMock
            .Setup(db => db.Companies)
            .Returns(new List<Company> { company }.BuildMockDbSet().Object);

        var handler = new GetPublicCompanyProfileQueryHandler(_dbContextMock.Object, _cacheServiceMock.Object);

        var result = await handler.Handle(new GetPublicCompanyProfileQuery("84920174"), CancellationToken.None);

        Assert.Equal(company.Id, result.Id);
        Assert.Equal("Thời Báo Số Việt Nam", result.Name);
        Assert.Equal("84920174", result.Code);
        Assert.Equal("Quận 1, TP.HCM", result.Address);
        Assert.Equal(company.AvatarUrl, result.AvatarUrl);
        Assert.Equal(1, result.PublishedArticleCount);
        Assert.Equal(2, result.MemberCount);
        Assert.Equal(1, result.FollowerCount);
        _cacheServiceMock.Verify(
            c => c.SetAsync(It.IsAny<string>(), It.IsAny<PublicCompanyDto>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenFoundByGuid_ShouldReturnApprovedPublicProfile()
    {
        var companyId = Guid.NewGuid();
        var company = new Company
        {
            Id = companyId,
            Name = "Kinh Tế & Dữ Liệu",
            Code = "39104822",
            TaxCode = "0102030405",
            Status = CompanyStatus.Approved,
        };

        _dbContextMock
            .Setup(db => db.Companies)
            .Returns(new List<Company> { company }.BuildMockDbSet().Object);

        var handler = new GetPublicCompanyProfileQueryHandler(_dbContextMock.Object, _cacheServiceMock.Object);

        var result = await handler.Handle(new GetPublicCompanyProfileQuery(companyId.ToString()), CancellationToken.None);

        Assert.Equal(companyId, result.Id);
        Assert.Equal("Kinh Tế & Dữ Liệu", result.Name);
    }

    [Fact]
    public async Task Handle_WhenCompanyIsPendingOrMissing_ShouldThrowNotFoundAndNotCacheNull()
    {
        var pendingCompany = new Company
        {
            Id = Guid.NewGuid(),
            Name = "Tòa soạn Chờ Duyệt",
            Code = "99990000",
            TaxCode = "0909090909",
            Status = CompanyStatus.Pending,
        };

        _dbContextMock
            .Setup(db => db.Companies)
            .Returns(new List<Company> { pendingCompany }.BuildMockDbSet().Object);

        var handler = new GetPublicCompanyProfileQueryHandler(_dbContextMock.Object, _cacheServiceMock.Object);

        var ex = await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetPublicCompanyProfileQuery("99990000"), CancellationToken.None));

        Assert.Equal(ErrorCodes.CompanyNotFound, ex.ErrorCode);
        _cacheServiceMock.Verify(
            c => c.SetAsync(It.IsAny<string>(), It.IsAny<PublicCompanyDto>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
