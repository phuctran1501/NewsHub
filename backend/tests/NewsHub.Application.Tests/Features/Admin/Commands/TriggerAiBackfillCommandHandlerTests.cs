namespace NewsHub.Application.Tests.Features.Admin.Commands;

using System.Linq.Expressions;
using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Admin.Commands.TriggerAiBackfill;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class TriggerAiBackfillCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<IBackgroundJobService> _backgroundJobServiceMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();

    private TriggerAiBackfillCommandHandler CreateHandler() =>
        new(_dbContextMock.Object, _backgroundJobServiceMock.Object, _currentUserMock.Object);

    [Fact]
    public async Task Handle_WhenAdminAndMissingAiArticlesExist_ShouldEnqueueBackfillJob()
    {
        // Arrange
        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(true);

        var published = new Article
        {
            Id = Guid.NewGuid(),
            Title = "Bài thiếu AI",
            Slug = "bai-thieu-ai",
            ContentHtml = "<p>Nội dung</p>",
            AuthorId = Guid.NewGuid(),
            Status = ArticleStatus.Published
        };
        _dbContextMock.Setup(d => d.Articles).Returns(new List<Article> { published }.BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.AiSummaries).Returns(new List<AiSummary>().BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.ArticleEmbeddings).Returns(new List<ArticleEmbedding>().BuildMockDbSet().Object);

        _backgroundJobServiceMock
            .Setup(b => b.Enqueue(It.IsAny<Expression<Func<IAiBackgroundJobs, Task>>>()))
            .Returns("job-backfill-123");

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new TriggerAiBackfillCommand(10), CancellationToken.None);

        // Assert
        Assert.Equal("job-backfill-123", result.JobId);
        Assert.Equal(1, result.MissingSummariesCount);
        Assert.Equal(1, result.MissingEmbeddingsCount);
        _backgroundJobServiceMock.Verify(b => b.Enqueue(It.IsAny<Expression<Func<IAiBackgroundJobs, Task>>>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenNoMissingArticles_ShouldNotEnqueueJob()
    {
        // Arrange
        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(true);

        _dbContextMock.Setup(d => d.Articles).Returns(new List<Article>().BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.AiSummaries).Returns(new List<AiSummary>().BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.ArticleEmbeddings).Returns(new List<ArticleEmbedding>().BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new TriggerAiBackfillCommand(10), CancellationToken.None);

        // Assert
        Assert.Null(result.JobId);
        _backgroundJobServiceMock.Verify(b => b.Enqueue(It.IsAny<Expression<Func<IAiBackgroundJobs, Task>>>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenNotAdmin_ShouldThrowForbiddenException()
    {
        // Arrange
        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(false);

        var handler = CreateHandler();

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new TriggerAiBackfillCommand(10), CancellationToken.None));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(25)]
    public void Validator_WhenBatchSizeOutOfRange_ShouldFail(int batchSize)
    {
        var validator = new TriggerAiBackfillCommandValidator();
        var result = validator.Validate(new TriggerAiBackfillCommand(batchSize));
        Assert.False(result.IsValid);
    }
}
