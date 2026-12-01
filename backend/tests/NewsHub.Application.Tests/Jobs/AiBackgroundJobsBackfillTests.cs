namespace NewsHub.Application.Tests.Jobs;

using Microsoft.Extensions.Logging;
using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Ai.DTOs;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Infrastructure.Jobs;
using Pgvector;
using Xunit;

public class AiBackgroundJobsBackfillTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<IAiService> _aiServiceMock = new();
    private readonly Mock<INotificationService> _notificationServiceMock = new();
    private readonly Mock<ILogger<AiBackgroundJobs>> _loggerMock = new();

    [Fact]
    public async Task BackfillMissingArticleAiCoreAsync_ShouldOnlyProcessPublishedArticlesMissingSummaryOrEmbedding()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var missingBoth = new Article
        {
            Id = Guid.NewGuid(),
            Title = "Bài viết thiếu cả Summary và Embedding",
            Slug = "bai-thieu-ca-hai",
            ContentHtml = "<p>Nội dung bài viết một</p>",
            AuthorId = authorId,
            Status = ArticleStatus.Published,
            PublishedAt = DateTimeOffset.UtcNow
        };
        var alreadyComplete = new Article
        {
            Id = Guid.NewGuid(),
            Title = "Bài viết đã đầy đủ AI",
            Slug = "bai-day-du",
            ContentHtml = "<p>Nội dung đã xử lý</p>",
            AuthorId = authorId,
            Status = ArticleStatus.Published,
            PublishedAt = DateTimeOffset.UtcNow.AddHours(-1)
        };
        var draftArticle = new Article
        {
            Id = Guid.NewGuid(),
            Title = "Bản nháp chưa xuất bản",
            Slug = "ban-nhap",
            ContentHtml = "<p>Draft</p>",
            AuthorId = authorId,
            Status = ArticleStatus.Draft
        };

        var articles = new List<Article> { missingBoth, alreadyComplete, draftArticle };
        var summaries = new List<AiSummary>
        {
            new()
            {
                Id = Guid.NewGuid(),
                ArticleId = alreadyComplete.Id,
                BulletPoints = ["Ý 1"],
                Sentiment = ArticleSentiment.Neutral,
                ExtractedTags = ["tech"],
                AiModel = "gemini"
            }
        };
        var embeddings = new List<ArticleEmbedding>
        {
            new()
            {
                Id = Guid.NewGuid(),
                ArticleId = alreadyComplete.Id,
                Embedding = new Vector(new float[768])
            }
        };

        var articlesSet = articles.BuildMockDbSet();
        var summariesSet = summaries.BuildMockDbSet();
        summariesSet.Setup(s => s.Add(It.IsAny<AiSummary>())).Callback<AiSummary>(summaries.Add);
        var embeddingsSet = embeddings.BuildMockDbSet();
        embeddingsSet.Setup(e => e.Add(It.IsAny<ArticleEmbedding>())).Callback<ArticleEmbedding>(embeddings.Add);

        _dbContextMock.Setup(d => d.Articles).Returns(articlesSet.Object);
        _dbContextMock.Setup(d => d.AiSummaries).Returns(summariesSet.Object);
        _dbContextMock.Setup(d => d.ArticleEmbeddings).Returns(embeddingsSet.Object);

        _aiServiceMock
            .Setup(a => a.GenerateSummaryAndSentimentAsync(missingBoth.Title, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiSummaryResultDto(["Ý 1", "Ý 2"], "Positive", ["ai"], 0.92f, "gemini-2.5-flash"));

        _aiServiceMock
            .Setup(a => a.GenerateEmbeddingAsync(It.IsAny<string>(), EmbeddingTaskType.RetrievalDocument, missingBoth.Title, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new float[768]);

        var job = new AiBackgroundJobs(
            _dbContextMock.Object,
            _aiServiceMock.Object,
            _notificationServiceMock.Object,
            _loggerMock.Object);

        // Act
        await job.BackfillMissingArticleAiCoreAsync(batchSize: 10, delayBetweenCalls: TimeSpan.Zero);

        // Assert
        Assert.Equal(2, summaries.Count);
        Assert.Equal(2, embeddings.Count);
        Assert.Contains(summaries, s => s.ArticleId == missingBoth.Id);
        Assert.Contains(embeddings, e => e.ArticleId == missingBoth.Id);
        _aiServiceMock.Verify(
            a => a.GenerateSummaryAndSentimentAsync(alreadyComplete.Title, It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _aiServiceMock.Verify(
            a => a.GenerateSummaryAndSentimentAsync(draftArticle.Title, It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task BackfillMissingArticleAiCoreAsync_WhenOneArticleFails_ShouldIsolateErrorAndContinueBatch()
    {
        // Arrange
        var failingArticle = new Article
        {
            Id = Guid.NewGuid(),
            Title = "Bài lỗi Gemini",
            Slug = "bai-loi",
            ContentHtml = "<p>Error</p>",
            AuthorId = Guid.NewGuid(),
            Status = ArticleStatus.Published,
            PublishedAt = DateTimeOffset.UtcNow
        };
        var healthyArticle = new Article
        {
            Id = Guid.NewGuid(),
            Title = "Bài thành công",
            Slug = "bai-thanh-cong",
            ContentHtml = "<p>OK</p>",
            AuthorId = Guid.NewGuid(),
            Status = ArticleStatus.Published,
            PublishedAt = DateTimeOffset.UtcNow.AddMinutes(-5)
        };

        var articles = new List<Article> { failingArticle, healthyArticle };
        var summaries = new List<AiSummary>();
        var embeddings = new List<ArticleEmbedding>
        {
            new() { Id = Guid.NewGuid(), ArticleId = failingArticle.Id, Embedding = new Vector(new float[768]) },
            new() { Id = Guid.NewGuid(), ArticleId = healthyArticle.Id, Embedding = new Vector(new float[768]) }
        };

        var summariesSet = summaries.BuildMockDbSet();
        summariesSet.Setup(s => s.Add(It.IsAny<AiSummary>())).Callback<AiSummary>(summaries.Add);

        _dbContextMock.Setup(d => d.Articles).Returns(articles.BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.AiSummaries).Returns(summariesSet.Object);
        _dbContextMock.Setup(d => d.ArticleEmbeddings).Returns(embeddings.BuildMockDbSet().Object);

        _aiServiceMock
            .Setup(a => a.GenerateSummaryAndSentimentAsync(failingArticle.Title, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Gemini 429"));
        _aiServiceMock
            .Setup(a => a.GenerateSummaryAndSentimentAsync(healthyArticle.Title, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiSummaryResultDto(["Ý 1"], "Neutral", ["news"], 0.85f, "gemini-2.5-flash"));

        var job = new AiBackgroundJobs(
            _dbContextMock.Object,
            _aiServiceMock.Object,
            _notificationServiceMock.Object,
            _loggerMock.Object);

        // Act
        await job.BackfillMissingArticleAiCoreAsync(batchSize: 10, delayBetweenCalls: TimeSpan.Zero);

        // Assert
        Assert.Single(summaries);
        Assert.Equal(healthyArticle.Id, summaries[0].ArticleId);
    }
}
