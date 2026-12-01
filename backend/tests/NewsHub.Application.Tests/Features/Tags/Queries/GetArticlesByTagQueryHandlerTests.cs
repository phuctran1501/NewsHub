namespace NewsHub.Application.Tests.Features.Tags.Queries;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Tags.Queries.GetArticlesByTag;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class GetArticlesByTagQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();

    private GetArticlesByTagQueryHandler CreateHandler() => new(_dbContextMock.Object);

    [Fact]
    public async Task Handle_WhenTagExists_ShouldReturnOnlyPublishedArticlesPaginatedAndSorted()
    {
        // Arrange
        var author = new User { Id = Guid.CreateVersion7(), FullName = "Phóng viên A", Email = "a@newshub.vn", PasswordHash = "hash" };
        var tag = new Tag { Id = Guid.CreateVersion7(), Name = "AFFCup", Slug = "affcup", UsageCount = 3 };

        var publishedNew = new Article
        {
            Id = Guid.CreateVersion7(),
            AuthorId = author.Id,
            Author = author,
            Title = "Bài mới nhất AFFCup",
            Slug = "bai-moi-nhat-affcup",
            ContentHtml = "<p>Nội dung bài mới nhất về AFFCup</p>",
            Status = ArticleStatus.Published,
            ViewCount = 50,
            PublishedAt = DateTimeOffset.UtcNow.AddHours(-1)
        };
        publishedNew.ArticleTags.Add(new ArticleTag { ArticleId = publishedNew.Id, TagId = tag.Id, Tag = tag });

        var publishedPopular = new Article
        {
            Id = Guid.CreateVersion7(),
            AuthorId = author.Id,
            Author = author,
            Title = "Bài đọc nhiều AFFCup",
            Slug = "bai-doc-nhieu-affcup",
            ContentHtml = "<p>Nội dung bài đọc nhiều về AFFCup</p>",
            Status = ArticleStatus.Published,
            ViewCount = 900,
            PublishedAt = DateTimeOffset.UtcNow.AddHours(-5)
        };
        publishedPopular.ArticleTags.Add(new ArticleTag { ArticleId = publishedPopular.Id, TagId = tag.Id, Tag = tag });

        var draftArticle = new Article
        {
            Id = Guid.CreateVersion7(),
            AuthorId = author.Id,
            Author = author,
            Title = "Bài nháp AFFCup",
            Slug = "bai-nhap-affcup",
            ContentHtml = "<p>Bản nháp chưa xuất bản</p>",
            Status = ArticleStatus.Draft
        };
        draftArticle.ArticleTags.Add(new ArticleTag { ArticleId = draftArticle.Id, TagId = tag.Id, Tag = tag });

        _dbContextMock.Setup(db => db.Tags).Returns(new List<Tag> { tag }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article> { publishedNew, publishedPopular, draftArticle }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new GetArticlesByTagQuery("AFFCup", PageNumber: 1, PageSize: 10, SortBy: "mostread"), CancellationToken.None);

        // Assert
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal("bai-doc-nhieu-affcup", result.Items[0].Slug);
        Assert.Equal("bai-moi-nhat-affcup", result.Items[1].Slug);
    }

    [Fact]
    public async Task Handle_WhenTagDoesNotExist_ShouldThrowNotFoundWithTagNotFoundErrorCode()
    {
        // Arrange
        _dbContextMock.Setup(db => db.Tags).Returns(new List<Tag>().BuildMockDbSet().Object);
        var handler = CreateHandler();

        // Act & Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetArticlesByTagQuery("khong-ton-tai"), CancellationToken.None));

        Assert.Equal(ErrorCodes.TagNotFound, ex.ErrorCode);
    }

    [Fact]
    public void Validator_WhenInvalidParameters_ShouldFail()
    {
        var validator = new GetArticlesByTagQueryValidator();

        Assert.False(validator.Validate(new GetArticlesByTagQuery("", 1, 10)).IsValid);
        Assert.False(validator.Validate(new GetArticlesByTagQuery("affcup", 0, 10)).IsValid);
        Assert.False(validator.Validate(new GetArticlesByTagQuery("affcup", 1, 51)).IsValid);
        Assert.True(validator.Validate(new GetArticlesByTagQuery("affcup", 1, 10)).IsValid);
    }
}
