namespace NewsHub.Application.Tests.Features.Tags.Queries;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Tags.Queries.SearchTags;
using NewsHub.Domain.Entities;
using Xunit;

public class SearchTagsQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();

    private SearchTagsQueryHandler CreateHandler() => new(_dbContextMock.Object);

    [Fact]
    public async Task Handle_WithoutQuery_ShouldReturnTopTagsOrderedByUsageCount()
    {
        // Arrange
        var tags = new List<Tag>
        {
            new() { Id = Guid.CreateVersion7(), Name = "Bão số 3", Slug = "bao-so-3", UsageCount = 15 },
            new() { Id = Guid.CreateVersion7(), Name = "AFFCup", Slug = "affcup", UsageCount = 30 },
            new() { Id = Guid.CreateVersion7(), Name = "AI 2026", Slug = "ai-2026", UsageCount = 5 }
        };

        _dbContextMock.Setup(db => db.Tags).Returns(tags.BuildMockDbSet().Object);
        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new SearchTagsQuery(null, 2), CancellationToken.None);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("affcup", result[0].Slug);
        Assert.Equal("bao-so-3", result[1].Slug);
    }

    [Fact]
    public async Task Handle_WhenQueryOnlyContainsLikeWildcards_ShouldReturnEmpty()
    {
        // Arrange
        var tags = new List<Tag>
        {
            new() { Id = Guid.CreateVersion7(), Name = "AFFCup", Slug = "affcup", UsageCount = 30 }
        };

        _dbContextMock.Setup(db => db.Tags).Returns(tags.BuildMockDbSet().Object);
        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new SearchTagsQuery("%%%___", 10), CancellationToken.None);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public void Validator_WhenLimitOutOfRangeOrQueryTooLong_ShouldFail()
    {
        var validator = new SearchTagsQueryValidator();

        Assert.False(validator.Validate(new SearchTagsQuery("aff", 0)).IsValid);
        Assert.False(validator.Validate(new SearchTagsQuery("aff", 21)).IsValid);
        Assert.False(validator.Validate(new SearchTagsQuery(new string('a', 51), 10)).IsValid);
        Assert.True(validator.Validate(new SearchTagsQuery("#AFF", 10)).IsValid);
    }
}
