namespace NewsHub.Application.Tests.Features.Tags.Queries;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Tags.Constants;
using NewsHub.Application.Features.Tags.DTOs;
using NewsHub.Application.Features.Tags.Queries.GetTrendingTags;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using Xunit;

public class GetTrendingTagsQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICacheService> _cacheServiceMock = new();

    private GetTrendingTagsQueryHandler CreateHandler() =>
        new(_dbContextMock.Object, _cacheServiceMock.Object);

    [Fact]
    public async Task Handle_WhenCacheHit_ShouldReturnCachedTrendingTagsWithoutQueryingDb()
    {
        // Arrange
        var cached = new List<TrendingTagDto>
        {
            new(Guid.CreateVersion7(), "AFFCup", "affcup", 12, 5),
            new(Guid.CreateVersion7(), "Bão số 3", "bao-so-3", 9, 3),
            new(Guid.CreateVersion7(), "Bầu cử", "bau-cu", 7, 1)
        };

        _cacheServiceMock
            .Setup(c => c.GetAsync<List<TrendingTagDto>>(TagCacheKeys.TrendingTop15, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cached);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new GetTrendingTagsQuery(2), CancellationToken.None);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("affcup", result[0].Slug);
        Assert.Equal("bao-so-3", result[1].Slug);
        _dbContextMock.Verify(db => db.ArticleTags, Times.Never);
    }

    [Fact]
    public async Task Handle_WhenCacheMiss_ShouldRankByLast7DaysPublishedArticlesAndCacheForOneHour()
    {
        // Arrange
        _cacheServiceMock
            .Setup(c => c.GetAsync<List<TrendingTagDto>>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<TrendingTagDto>?)null);

        var hotTag = new Tag { Id = Guid.CreateVersion7(), Name = "Bão số 3", Slug = "bao-so-3", UsageCount = 4 };
        var warmTag = new Tag { Id = Guid.CreateVersion7(), Name = "AFFCup", Slug = "affcup", UsageCount = 10 };
        var oldTag = new Tag { Id = Guid.CreateVersion7(), Name = "Sự kiện cũ", Slug = "su-kien-cu", UsageCount = 20 };

        var recentPublished1 = new Article { Id = Guid.CreateVersion7(), Title = "A1", Slug = "a1", ContentHtml = "<p>c</p>", Status = ArticleStatus.Published, PublishedAt = DateTimeOffset.UtcNow.AddDays(-1) };
        var recentPublished2 = new Article { Id = Guid.CreateVersion7(), Title = "A2", Slug = "a2", ContentHtml = "<p>c</p>", Status = ArticleStatus.Published, PublishedAt = DateTimeOffset.UtcNow.AddDays(-2) };
        var recentDraft = new Article { Id = Guid.CreateVersion7(), Title = "D1", Slug = "d1", ContentHtml = "<p>c</p>", Status = ArticleStatus.Draft, PublishedAt = null };
        var oldPublished = new Article { Id = Guid.CreateVersion7(), Title = "O1", Slug = "o1", ContentHtml = "<p>c</p>", Status = ArticleStatus.Published, PublishedAt = DateTimeOffset.UtcNow.AddDays(-20) };

        var linkHot1 = new ArticleTag { ArticleId = recentPublished1.Id, TagId = hotTag.Id, Article = recentPublished1, Tag = hotTag };
        var linkHot2 = new ArticleTag { ArticleId = recentPublished2.Id, TagId = hotTag.Id, Article = recentPublished2, Tag = hotTag };
        var linkWarm1 = new ArticleTag { ArticleId = recentPublished1.Id, TagId = warmTag.Id, Article = recentPublished1, Tag = warmTag };
        var linkWarmDraft = new ArticleTag { ArticleId = recentDraft.Id, TagId = warmTag.Id, Article = recentDraft, Tag = warmTag };
        var linkOld = new ArticleTag { ArticleId = oldPublished.Id, TagId = oldTag.Id, Article = oldPublished, Tag = oldTag };

        hotTag.ArticleTags.Add(linkHot1);
        hotTag.ArticleTags.Add(linkHot2);
        warmTag.ArticleTags.Add(linkWarm1);
        warmTag.ArticleTags.Add(linkWarmDraft);
        oldTag.ArticleTags.Add(linkOld);

        _dbContextMock.Setup(db => db.Tags).Returns(new List<Tag> { hotTag, warmTag, oldTag }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.ArticleTags).Returns(new List<ArticleTag> { linkHot1, linkHot2, linkWarm1, linkWarmDraft, linkOld }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new GetTrendingTagsQuery(10), CancellationToken.None);

        // Assert
        Assert.Equal(3, result.Count);
        Assert.Equal("bao-so-3", result[0].Slug);
        Assert.Equal(2, result[0].RecentArticleCount);
        Assert.Equal("affcup", result[1].Slug);
        Assert.Equal(1, result[1].RecentArticleCount);
        // Fallback tag có bài Published cũ hơn 7 ngày xếp sau cùng với RecentArticleCount = 0
        Assert.Equal("su-kien-cu", result[2].Slug);
        Assert.Equal(0, result[2].RecentArticleCount);

        _cacheServiceMock.Verify(
            c => c.SetAsync(TagCacheKeys.TrendingTop15, It.IsAny<List<TrendingTagDto>>(), TimeSpan.FromHours(1), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public void Validator_WhenLimitOutOfRange_ShouldFail()
    {
        var validator = new GetTrendingTagsQueryValidator();

        Assert.False(validator.Validate(new GetTrendingTagsQuery(0)).IsValid);
        Assert.False(validator.Validate(new GetTrendingTagsQuery(16)).IsValid);
        Assert.True(validator.Validate(new GetTrendingTagsQuery(10)).IsValid);
        Assert.True(validator.Validate(new GetTrendingTagsQuery(15)).IsValid);
    }
}
