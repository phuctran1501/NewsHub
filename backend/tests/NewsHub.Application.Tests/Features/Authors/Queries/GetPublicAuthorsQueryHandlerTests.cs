namespace NewsHub.Application.Tests.Features.Authors.Queries;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Authors.DTOs;
using NewsHub.Application.Features.Authors.Queries.GetPublicAuthors;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using Xunit;

public class GetPublicAuthorsQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();

    [Fact]
    public async Task Handle_ShouldFilterActiveAuthorsSortByPublishedCountAndHideSensitiveFields()
    {
        var approvedCompany = new Company
        {
            Id = Guid.NewGuid(),
            Name = "VnExpress",
            Code = "10293841",
            TaxCode = "0101029381",
            Status = CompanyStatus.Approved,
        };
        var pendingCompany = new Company
        {
            Id = Guid.NewGuid(),
            Name = "Tòa soạn ẩn",
            Code = "99991111",
            TaxCode = "0909991111",
            Status = CompanyStatus.Pending,
        };

        var topAuthor = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Nguyễn Thành Trung",
            Email = "trung@secret.vn",
            PhoneNumber = "+84901234567",
            PressCardNumber = "NB-SECRET-01",
            PasswordHash = "hash",
            Role = UserRole.Journalist,
            IsActive = true,
            Articles = new List<Article>
            {
                new() { Title = "A1", Slug = "a1", ContentHtml = "<p>1</p>", Status = ArticleStatus.Published },
                new() { Title = "A2", Slug = "a2", ContentHtml = "<p>2</p>", Status = ArticleStatus.Published },
            },
            CompanyMemberships = new List<CompanyMember>
            {
                new() { CompanyId = approvedCompany.Id, Company = approvedCompany, Role = CompanyMemberRole.Owner },
                new() { CompanyId = pendingCompany.Id, Company = pendingCompany, Role = CompanyMemberRole.Member },
            },
        };

        var secondAuthor = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Trần Minh Anh",
            Email = "anh@secret.vn",
            PasswordHash = "hash",
            Role = UserRole.Journalist,
            IsActive = true,
            Articles = new List<Article>(),
            CompanyMemberships = new List<CompanyMember>(),
        };

        var readerWithNoArticles = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Độc giả thường",
            Email = "reader@secret.vn",
            PasswordHash = "hash",
            Role = UserRole.User,
            IsActive = true,
            Articles = new List<Article>(),
        };

        _dbContextMock
            .Setup(db => db.Users)
            .Returns(new List<User> { secondAuthor, readerWithNoArticles, topAuthor }.BuildMockDbSet().Object);

        var handler = new GetPublicAuthorsQueryHandler(_dbContextMock.Object);

        var result = await handler.Handle(new GetPublicAuthorsQuery(null, 1, 12), CancellationToken.None);

        Assert.Equal(2, result.TotalCount);
        Assert.Equal("Nguyễn Thành Trung", result.Items[0].FullName);
        Assert.Equal(2, result.Items[0].PublishedArticleCount);
        Assert.Equal("VnExpress", result.Items[0].PrimaryCompanyName);
        Assert.Equal("10293841", result.Items[0].PrimaryCompanyCode);
        Assert.Equal("Trần Minh Anh", result.Items[1].FullName);
        Assert.Null(typeof(PublicAuthorDto).GetProperty("Email"));
        Assert.Null(typeof(PublicAuthorDto).GetProperty("PhoneNumber"));
        Assert.Null(typeof(PublicAuthorDto).GetProperty("PressCardNumber"));
    }

    [Fact]
    public async Task Handle_WithSearchTermAndWildcard_ShouldFilterSafely()
    {
        var author = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Lê Hoàng Minh",
            Email = "minh@newshub.vn",
            PasswordHash = "hash",
            Role = UserRole.Journalist,
            IsActive = true,
            CompanyMemberships = new List<CompanyMember>(),
            Articles = new List<Article>(),
        };

        _dbContextMock
            .Setup(db => db.Users)
            .Returns(new List<User> { author }.BuildMockDbSet().Object);

        var handler = new GetPublicAuthorsQueryHandler(_dbContextMock.Object);

        var matched = await handler.Handle(new GetPublicAuthorsQuery("Hoàng Minh", 1, 12), CancellationToken.None);
        Assert.Single(matched.Items);

        var wildcardOnly = await handler.Handle(new GetPublicAuthorsQuery("%%%", 1, 12), CancellationToken.None);
        Assert.Empty(wildcardOnly.Items);
        Assert.Equal(0, wildcardOnly.TotalCount);
    }
}
