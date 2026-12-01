namespace NewsHub.Application.Tests.Features.Tags.Services;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Tags.Constants;
using NewsHub.Application.Features.Tags.Services;
using NewsHub.Domain.Entities;
using Xunit;

public class TagSyncServiceTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICacheService> _cacheServiceMock = new();

    private TagSyncService CreateService() =>
        new(_dbContextMock.Object, _cacheServiceMock.Object);

    [Fact]
    public void NormalizeTags_ShouldStripHashPrefixDeduplicateBySlugAndGenerateVietnameseSlugs()
    {
        // Arrange
        var raw = new[] { " #AFFCup ", "affcup", "#Bão   số 3", "bão số 3", " ", "#", "a", "Bầu cử 2026" };

        // Act
        var result = TagSyncService.NormalizeTags(raw);

        // Assert
        Assert.Equal(3, result.Count);
        Assert.Equal(("AFFCup", "affcup"), result[0]);
        Assert.Equal(("Bão số 3", "bao-so-3"), result[1]);
        Assert.Equal(("Bầu cử 2026", "bau-cu-2026"), result[2]);
    }

    [Fact]
    public async Task SyncManualTagsAsync_WhenNewAndExistingTagsProvided_ShouldCreateMissingAndIncrementUsageCount()
    {
        // Arrange
        var articleId = Guid.CreateVersion7();
        var existingTag = new Tag { Id = Guid.CreateVersion7(), Name = "AFFCup", Slug = "affcup", UsageCount = 3 };
        var tagList = new List<Tag> { existingTag };
        var articleTagList = new List<ArticleTag>();

        var tagsDbSet = tagList.BuildMockDbSet();
        tagsDbSet.Setup(d => d.Add(It.IsAny<Tag>())).Callback<Tag>(t => tagList.Add(t));

        var articleTagsDbSet = articleTagList.BuildMockDbSet();
        articleTagsDbSet.Setup(d => d.Add(It.IsAny<ArticleTag>())).Callback<ArticleTag>(at => articleTagList.Add(at));

        _dbContextMock.Setup(db => db.Tags).Returns(tagsDbSet.Object);
        _dbContextMock.Setup(db => db.ArticleTags).Returns(articleTagsDbSet.Object);

        var service = CreateService();

        // Act
        var result = await service.SyncManualTagsAsync(articleId, new[] { "#AFFCup", "Bão số 3", "affcup" }, CancellationToken.None);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal(2, tagList.Count);
        Assert.Equal(2, articleTagList.Count);
        Assert.All(articleTagList, at => Assert.False(at.IsAiAssigned));
        Assert.Equal(4, existingTag.UsageCount);

        var newTag = tagList.Single(t => t.Slug == "bao-so-3");
        Assert.Equal("Bão số 3", newTag.Name);
        Assert.Equal(1, newTag.UsageCount);
    }

    [Fact]
    public async Task SyncManualTagsAsync_WhenManualTagRemoved_ShouldDecrementUsageCountAndKeepAiTags()
    {
        // Arrange
        var articleId = Guid.CreateVersion7();
        var manualTag = new Tag { Id = Guid.CreateVersion7(), Name = "AFFCup", Slug = "affcup", UsageCount = 2 };
        var aiTag = new Tag { Id = Guid.CreateVersion7(), Name = "Bóng đá", Slug = "bong-da", UsageCount = 5 };

        var tagList = new List<Tag> { manualTag, aiTag };
        var articleTagList = new List<ArticleTag>
        {
            new() { ArticleId = articleId, TagId = manualTag.Id, Tag = manualTag, IsAiAssigned = false },
            new() { ArticleId = articleId, TagId = aiTag.Id, Tag = aiTag, IsAiAssigned = true }
        };

        var tagsDbSet = tagList.BuildMockDbSet();
        var articleTagsDbSet = articleTagList.BuildMockDbSet();
        articleTagsDbSet.Setup(d => d.Remove(It.IsAny<ArticleTag>())).Callback<ArticleTag>(at => articleTagList.Remove(at));

        _dbContextMock.Setup(db => db.Tags).Returns(tagsDbSet.Object);
        _dbContextMock.Setup(db => db.ArticleTags).Returns(articleTagsDbSet.Object);

        var service = CreateService();

        // Act — tác giả xóa hết tag thủ công
        var result = await service.SyncManualTagsAsync(articleId, Array.Empty<string>(), CancellationToken.None);

        // Assert — tag thủ công bị gỡ và giảm UsageCount, tag AI vẫn được giữ nguyên
        Assert.Single(result);
        Assert.Equal("bong-da", result[0].Slug);
        Assert.Equal(1, manualTag.UsageCount);
        Assert.Equal(5, aiTag.UsageCount);
        Assert.Single(articleTagList);
        Assert.True(articleTagList[0].IsAiAssigned);
    }

    [Fact]
    public async Task SyncManualTagsAsync_WhenManualTagMatchesAiTag_ShouldUpgradeToManualWithoutDuplicate()
    {
        // Arrange
        var articleId = Guid.CreateVersion7();
        var sharedTag = new Tag { Id = Guid.CreateVersion7(), Name = "Bão số 3", Slug = "bao-so-3", UsageCount = 4 };
        var aiLink = new ArticleTag { ArticleId = articleId, TagId = sharedTag.Id, Tag = sharedTag, IsAiAssigned = true };

        var tagsDbSet = new List<Tag> { sharedTag }.BuildMockDbSet();
        var articleTagsDbSet = new List<ArticleTag> { aiLink }.BuildMockDbSet();

        _dbContextMock.Setup(db => db.Tags).Returns(tagsDbSet.Object);
        _dbContextMock.Setup(db => db.ArticleTags).Returns(articleTagsDbSet.Object);

        var service = CreateService();

        // Act
        var result = await service.SyncManualTagsAsync(articleId, new[] { "#Bão số 3" }, CancellationToken.None);

        // Assert
        Assert.Single(result);
        Assert.False(aiLink.IsAiAssigned);
        Assert.Equal(4, sharedTag.UsageCount); // Không tăng trùng
        articleTagsDbSet.Verify(d => d.Add(It.IsAny<ArticleTag>()), Times.Never);
    }

    [Fact]
    public async Task SyncAiTagsAsync_ShouldAttachOnlyMissingTagsWithIsAiAssignedTrueAndNotDuplicateManualTags()
    {
        // Arrange
        var articleId = Guid.CreateVersion7();
        var existingManualTag = new Tag { Id = Guid.CreateVersion7(), Name = "AFFCup", Slug = "affcup", UsageCount = 2 };
        var tagList = new List<Tag> { existingManualTag };
        var articleTagList = new List<ArticleTag>
        {
            new() { ArticleId = articleId, TagId = existingManualTag.Id, Tag = existingManualTag, IsAiAssigned = false }
        };

        var tagsDbSet = tagList.BuildMockDbSet();
        tagsDbSet.Setup(d => d.Add(It.IsAny<Tag>())).Callback<Tag>(t => tagList.Add(t));

        var articleTagsDbSet = articleTagList.BuildMockDbSet();
        articleTagsDbSet.Setup(d => d.Add(It.IsAny<ArticleTag>())).Callback<ArticleTag>(at => articleTagList.Add(at));

        _dbContextMock.Setup(db => db.Tags).Returns(tagsDbSet.Object);
        _dbContextMock.Setup(db => db.ArticleTags).Returns(articleTagsDbSet.Object);

        var service = CreateService();

        // Act
        await service.SyncAiTagsAsync(articleId, new[] { "#AFFCup", "Đội tuyển Việt Nam", "Đội tuyển Việt Nam" }, CancellationToken.None);

        // Assert
        Assert.Equal(2, tagList.Count);
        Assert.Equal(2, articleTagList.Count);
        Assert.Equal(2, existingManualTag.UsageCount); // Không tăng trùng
        Assert.False(articleTagList[0].IsAiAssigned); // Giữ nguyên cờ thủ công

        var aiTag = tagList.Single(t => t.Slug == "doi-tuyen-viet-nam");
        Assert.Equal(1, aiTag.UsageCount);
        Assert.True(articleTagList[1].IsAiAssigned);
    }

    [Fact]
    public async Task DecrementUsageCountsForArticleAsync_ShouldDecrementSafelyWithoutGoingNegative()
    {
        // Arrange
        var articleId = Guid.CreateVersion7();
        var tagA = new Tag { Id = Guid.CreateVersion7(), Name = "Tag A", Slug = "tag-a", UsageCount = 2 };
        var tagB = new Tag { Id = Guid.CreateVersion7(), Name = "Tag B", Slug = "tag-b", UsageCount = 0 };

        var tagsDbSet = new List<Tag> { tagA, tagB }.BuildMockDbSet();
        var articleTagsDbSet = new List<ArticleTag>
        {
            new() { ArticleId = articleId, TagId = tagA.Id, Tag = tagA },
            new() { ArticleId = articleId, TagId = tagB.Id, Tag = tagB }
        }.BuildMockDbSet();

        _dbContextMock.Setup(db => db.Tags).Returns(tagsDbSet.Object);
        _dbContextMock.Setup(db => db.ArticleTags).Returns(articleTagsDbSet.Object);

        var service = CreateService();

        // Act
        await service.DecrementUsageCountsForArticleAsync(articleId, CancellationToken.None);

        // Assert
        Assert.Equal(1, tagA.UsageCount);
        Assert.Equal(0, tagB.UsageCount);
    }

    [Fact]
    public async Task SyncAiTagsAsync_WhenSaveChangesFails_ShouldRollbackPendingLinksAndUsageCount()
    {
        // Arrange
        var articleId = Guid.CreateVersion7();
        var existingTag = new Tag { Id = Guid.CreateVersion7(), Name = "AFFCup", Slug = "affcup", UsageCount = 2 };
        var tagList = new List<Tag> { existingTag };
        var articleTagList = new List<ArticleTag>();

        var tagsDbSet = tagList.BuildMockDbSet();
        var articleTagsDbSet = articleTagList.BuildMockDbSet();
        articleTagsDbSet.Setup(d => d.Add(It.IsAny<ArticleTag>())).Callback<ArticleTag>(at => articleTagList.Add(at));
        articleTagsDbSet.Setup(d => d.Remove(It.IsAny<ArticleTag>())).Callback<ArticleTag>(at => articleTagList.Remove(at));

        _dbContextMock.Setup(db => db.Tags).Returns(tagsDbSet.Object);
        _dbContextMock.Setup(db => db.ArticleTags).Returns(articleTagsDbSet.Object);
        _dbContextMock
            .Setup(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Simulated DB failure"));

        var service = CreateService();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SyncAiTagsAsync(articleId, new[] { "AFFCup" }, CancellationToken.None));

        Assert.Empty(articleTagList);
        Assert.Equal(2, existingTag.UsageCount);
    }

    [Fact]
    public async Task InvalidateTrendingCacheAsync_ShouldRemoveSingleTrendingTop15Key()
    {
        var service = CreateService();

        await service.InvalidateTrendingCacheAsync(CancellationToken.None);

        _cacheServiceMock.Verify(c => c.RemoveAsync(TagCacheKeys.TrendingTop15, It.IsAny<CancellationToken>()), Times.Once);
    }
}
