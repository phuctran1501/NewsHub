namespace NewsHub.Application.Tests.Features.Authors.Queries;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Authors.DTOs;
using NewsHub.Application.Features.Authors.Queries.GetPublicAuthorProfile;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class GetPublicAuthorProfileQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICacheService> _cacheServiceMock = new();

    public GetPublicAuthorProfileQueryHandlerTests()
    {
        _cacheServiceMock
            .Setup(c => c.GetAsync<PublicAuthorProfileDto>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PublicAuthorProfileDto?)null);
    }

    [Fact]
    public async Task Handle_WhenAuthorExists_ShouldReturnProfileStatsAndApprovedCompanies()
    {
        var authorId = Guid.NewGuid();
        var approvedCompany = new Company
        {
            Id = Guid.NewGuid(),
            Name = "Báo Tuổi Trẻ",
            Code = "10293842",
            TaxCode = "0301029382",
            Status = CompanyStatus.Approved,
            AvatarUrl = "https://example.com/tt.png",
        };
        var pendingCompany = new Company
        {
            Id = Guid.NewGuid(),
            Name = "Tòa soạn chờ duyệt",
            Code = "99992222",
            TaxCode = "0909992222",
            Status = CompanyStatus.Pending,
        };

        var author = new User
        {
            Id = authorId,
            FullName = "Lê Hoàng Minh",
            Email = "minh@newshub.vn",
            PasswordHash = "hash",
            Bio = "Phóng viên điều tra.",
            Role = UserRole.Journalist,
            IsActive = true,
            Articles = new List<Article>
            {
                new() { Title = "P1", Slug = "p1", ContentHtml = "<p>1</p>", Status = ArticleStatus.Published, ViewCount = 1200 },
                new() { Title = "P2", Slug = "p2", ContentHtml = "<p>2</p>", Status = ArticleStatus.Published, ViewCount = 800 },
                new() { Title = "Draft", Slug = "d1", ContentHtml = "<p>d</p>", Status = ArticleStatus.Draft, ViewCount = 5000 },
            },
            CompanyMemberships = new List<CompanyMember>
            {
                new() { CompanyId = approvedCompany.Id, Company = approvedCompany, Role = CompanyMemberRole.Owner },
                new() { CompanyId = pendingCompany.Id, Company = pendingCompany, Role = CompanyMemberRole.Member },
            },
        };

        _dbContextMock.Setup(db => db.Users).Returns(new List<User> { author }.BuildMockDbSet().Object);

        var handler = new GetPublicAuthorProfileQueryHandler(_dbContextMock.Object, _cacheServiceMock.Object);
        var result = await handler.Handle(new GetPublicAuthorProfileQuery(authorId), CancellationToken.None);

        Assert.Equal(authorId, result.Id);
        Assert.Equal("Lê Hoàng Minh", result.FullName);
        Assert.Equal(2, result.PublishedArticleCount);
        Assert.Equal(2000L, result.TotalViews);
        Assert.Single(result.Companies);
        Assert.Equal("10293842", result.Companies[0].Code);
        Assert.Equal("Chủ biên / Sở hữu", result.Companies[0].Role);

        _cacheServiceMock.Verify(
            c => c.SetAsync(It.IsAny<string>(), It.IsAny<PublicAuthorProfileDto>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAuthorInactiveOrMissing_ShouldThrowNotFoundAndNotCache()
    {
        var inactiveId = Guid.NewGuid();
        var inactiveUser = new User
        {
            Id = inactiveId,
            FullName = "Locked User",
            Email = "locked@newshub.vn",
            PasswordHash = "hash",
            Role = UserRole.Journalist,
            IsActive = false,
            Articles = new List<Article>(),
            CompanyMemberships = new List<CompanyMember>(),
        };

        _dbContextMock.Setup(db => db.Users).Returns(new List<User> { inactiveUser }.BuildMockDbSet().Object);

        var handler = new GetPublicAuthorProfileQueryHandler(_dbContextMock.Object, _cacheServiceMock.Object);

        var ex = await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(new GetPublicAuthorProfileQuery(inactiveId), CancellationToken.None));

        Assert.Equal(ErrorCodes.UserNotFound, ex.ErrorCode);
        _cacheServiceMock.Verify(
            c => c.SetAsync(It.IsAny<string>(), It.IsAny<PublicAuthorProfileDto>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
