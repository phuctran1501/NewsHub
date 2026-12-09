namespace NewsHub.Application.Tests.Features.Search.Queries;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Search.Queries.DiscoverEntities;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using Xunit;

public class DiscoverEntitiesQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();

    private DiscoverEntitiesQueryHandler CreateHandler() => new(_dbContextMock.Object);

    [Fact]
    public async Task Handle_WithMatchingQuery_ShouldReturnCategoriesAuthorsAndApprovedCompanies()
    {
        var categories = new List<Category>
        {
            new() { Id = Guid.NewGuid(), Name = "Công nghệ", Slug = "cong-nghe", Description = "AI & Phần mềm", GroupKey = "kinh-te-cong-nghe" },
            new() { Id = Guid.NewGuid(), Name = "Thể thao", Slug = "the-thao", Description = "Bóng đá", GroupKey = "van-hoa-the-thao" },
        };

        var activeJournalist = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Nguyễn Công Thành",
            Email = "thanh@newshub.vn",
            PasswordHash = "hash",
            Role = UserRole.Journalist,
            IsActive = true,
            Bio = "Chuyên gia công nghệ",
            Articles = new List<Article>
            {
                new() { Title = "Bài 1", Slug = "b1", ContentHtml = "<p>1</p>", Status = ArticleStatus.Published },
                new() { Title = "Bài 2", Slug = "b2", ContentHtml = "<p>2</p>", Status = ArticleStatus.Draft },
            },
        };

        var regularReaderWithoutArticles = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Phạm Công Minh",
            Email = "reader@newshub.vn",
            PasswordHash = "hash",
            Role = UserRole.User,
            IsActive = true,
            Articles = new List<Article>(),
        };

        var inactiveJournalist = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Lê Công Vinh",
            Email = "inactive@newshub.vn",
            PasswordHash = "hash",
            Role = UserRole.Journalist,
            IsActive = false,
            Articles = new List<Article>
            {
                new() { Title = "Bài cũ", Slug = "bc", ContentHtml = "<p>c</p>", Status = ArticleStatus.Published },
            },
        };

        var approvedCompany = new Company
        {
            Id = Guid.NewGuid(),
            Name = "Diễn Đàn Công Nghệ Mới",
            Code = "61749035",
            TaxCode = "0106174903",
            Status = CompanyStatus.Approved,
            Articles = new List<Article>
            {
                new() { Title = "Bài TS", Slug = "bts", ContentHtml = "<p>ts</p>", Status = ArticleStatus.Published },
            },
        };

        var pendingCompany = new Company
        {
            Id = Guid.NewGuid(),
            Name = "Tòa Soạn Công Nghệ Chờ Duyệt",
            Code = "99998888",
            TaxCode = "0909998881",
            Status = CompanyStatus.Pending,
        };

        _dbContextMock.Setup(db => db.Categories).Returns(categories.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Users).Returns(new List<User> { activeJournalist, regularReaderWithoutArticles, inactiveJournalist }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Companies).Returns(new List<Company> { approvedCompany, pendingCompany }.BuildMockDbSet().Object);

        var result = await CreateHandler().Handle(new DiscoverEntitiesQuery("công", 5), CancellationToken.None);

        Assert.Single(result.Categories);
        Assert.Equal("cong-nghe", result.Categories[0].Slug);

        Assert.Single(result.Authors);
        Assert.Equal(activeJournalist.Id, result.Authors[0].Id);
        Assert.Equal(1, result.Authors[0].PublishedArticleCount);

        Assert.Single(result.Companies);
        Assert.Equal("61749035", result.Companies[0].Code);
        Assert.Equal(1, result.Companies[0].PublishedArticleCount);
    }

    [Fact]
    public async Task Handle_WithAsciiSlugQuery_ShouldStillMatchVietnameseCategoryName()
    {
        var categories = new List<Category>
        {
            new() { Id = Guid.NewGuid(), Name = "Chứng khoán", Slug = "chung-khoan" },
        };

        _dbContextMock.Setup(db => db.Categories).Returns(categories.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Users).Returns(new List<User>().BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Companies).Returns(new List<Company>().BuildMockDbSet().Object);

        var result = await CreateHandler().Handle(new DiscoverEntitiesQuery("chung khoan", 5), CancellationToken.None);

        Assert.Single(result.Categories);
        Assert.Equal("Chứng khoán", result.Categories[0].Name);
    }

    [Fact]
    public async Task Handle_WhenQueryOnlyContainsLikeWildcards_ShouldReturnEmptyLists()
    {
        _dbContextMock.Setup(db => db.Categories).Returns(new List<Category> { new() { Name = "Thời sự", Slug = "thoi-su" } }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Users).Returns(new List<User>().BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Companies).Returns(new List<Company>().BuildMockDbSet().Object);

        var result = await CreateHandler().Handle(new DiscoverEntitiesQuery("%%%___\\", 5), CancellationToken.None);

        Assert.Empty(result.Categories);
        Assert.Empty(result.Authors);
        Assert.Empty(result.Companies);
    }

    [Fact]
    public void Validator_ShouldEnforceQueryAndLimitBounds()
    {
        var validator = new DiscoverEntitiesQueryValidator();

        Assert.False(validator.Validate(new DiscoverEntitiesQuery("", 5)).IsValid);
        Assert.False(validator.Validate(new DiscoverEntitiesQuery(new string('a', 101), 5)).IsValid);
        Assert.False(validator.Validate(new DiscoverEntitiesQuery("abc", 0)).IsValid);
        Assert.False(validator.Validate(new DiscoverEntitiesQuery("abc", 11)).IsValid);
        Assert.True(validator.Validate(new DiscoverEntitiesQuery("ai", 5)).IsValid);
    }
}
