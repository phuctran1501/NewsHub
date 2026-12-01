namespace NewsHub.Application.Tests.Features.Tags.Queries;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Tags.Queries.GetTagBySlug;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class GetTagBySlugQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();

    private GetTagBySlugQueryHandler CreateHandler() => new(_dbContextMock.Object);

    [Fact]
    public async Task Handle_WhenTagExists_ShouldReturnDetailWithPublishedArticleCount()
    {
        // Arrange
        var tag = new Tag { Id = Guid.CreateVersion7(), Name = "Bão số 3", Slug = "bao-so-3", UsageCount = 3 };
        var published = new Article { Id = Guid.CreateVersion7(), Title = "P1", Slug = "p1", ContentHtml = "<p>c</p>", Status = ArticleStatus.Published };
        var draft = new Article { Id = Guid.CreateVersion7(), Title = "D1", Slug = "d1", ContentHtml = "<p>c</p>", Status = ArticleStatus.Draft };

        var links = new List<ArticleTag>
        {
            new() { ArticleId = published.Id, TagId = tag.Id, Article = published, Tag = tag },
            new() { ArticleId = draft.Id, TagId = tag.Id, Article = draft, Tag = tag }
        };

        _dbContextMock.Setup(db => db.Tags).Returns(new List<Tag> { tag }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.ArticleTags).Returns(links.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new GetTagBySlugQuery("bao-so-3"), CancellationToken.None);

        // Assert
        Assert.Equal(tag.Id, result.Id);
        Assert.Equal("Bão số 3", result.Name);
        Assert.Equal("bao-so-3", result.Slug);
        Assert.Equal(3, result.UsageCount);
        Assert.Equal(1, result.PublishedArticleCount);
    }

    [Fact]
    public async Task Handle_WhenTagDoesNotExist_ShouldThrowNotFoundWithTagNotFoundErrorCode()
    {
        _dbContextMock.Setup(db => db.Tags).Returns(new List<Tag>().BuildMockDbSet().Object);
        var handler = CreateHandler();

        var ex = await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetTagBySlugQuery("khong-ton-tai"), CancellationToken.None));

        Assert.Equal(ErrorCodes.TagNotFound, ex.ErrorCode);
    }
}
