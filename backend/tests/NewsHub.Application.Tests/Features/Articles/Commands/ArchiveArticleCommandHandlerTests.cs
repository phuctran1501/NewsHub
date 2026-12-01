namespace NewsHub.Application.Tests.Features.Articles.Commands;

using Microsoft.Extensions.Logging;
using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Articles.Commands.ArchiveArticle;
using NewsHub.Application.Features.Articles.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class ArchiveArticleCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<ICacheService> _cacheServiceMock = new();
    private readonly Mock<INotificationService> _notificationServiceMock = new();
    private readonly Mock<ILogger<ArchiveArticleCommandHandler>> _loggerMock = new();

    private ArchiveArticleCommandHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object, _cacheServiceMock.Object, _notificationServiceMock.Object, _loggerMock.Object);

    [Fact]
    public async Task Handle_WhenAuthorArchivesPublishedArticle_ShouldArchiveInvalidateCachesAndNotify()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var article = new Article
        {
            Id = Guid.NewGuid(),
            Title = "Tin tức cần lưu trữ",
            Slug = "tin-tuc-can-luu-tru",
            ContentHtml = "<p>Nội dung</p>",
            AuthorId = authorId,
            Author = new User { Id = authorId, Email = "author@newshub.vn", PasswordHash = "h", FullName = "Nhà báo A" },
            Status = ArticleStatus.Published
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(authorId);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(false);

        _dbContextMock.Setup(d => d.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new ArchiveArticleCommand(article.Id), CancellationToken.None);

        // Assert
        Assert.Equal("Archived", result.Status);
        Assert.Equal(ArticleStatus.Archived, article.Status);
        _dbContextMock.Verify(d => d.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _cacheServiceMock.Verify(c => c.RemoveAsync(ArticleCacheKeys.ArticleSlug(article.Slug), It.IsAny<CancellationToken>()), Times.Once);
        _cacheServiceMock.Verify(c => c.RemoveAsync(ArticleCacheKeys.ArticleDetail(article.Id), It.IsAny<CancellationToken>()), Times.Once);
        _notificationServiceMock.Verify(
            n => n.NotifyArticleStatusChangedAsync(authorId, article.Id, "Archived", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenOtherJournalistAttemptsToArchive_ShouldThrowForbiddenException()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var article = new Article
        {
            Id = Guid.NewGuid(),
            Title = "Bài của người khác",
            Slug = "bai-khac",
            ContentHtml = "<p>Text</p>",
            AuthorId = authorId,
            Author = new User { Id = authorId, Email = "a@newshub.vn", PasswordHash = "h", FullName = "A" },
            Status = ArticleStatus.Published
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(otherUserId);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(false);

        _dbContextMock.Setup(d => d.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new ArchiveArticleCommand(article.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WhenAlreadyArchived_ShouldReturnIdempotentlyWithoutResaving()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var article = new Article
        {
            Id = Guid.NewGuid(),
            Title = "Đã lưu trữ",
            Slug = "da-luu-tru",
            ContentHtml = "<p>Text</p>",
            AuthorId = authorId,
            Author = new User { Id = authorId, Email = "a@newshub.vn", PasswordHash = "h", FullName = "A" },
            Status = ArticleStatus.Archived
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(authorId);
        _dbContextMock.Setup(d => d.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new ArchiveArticleCommand(article.Id), CancellationToken.None);

        // Assert
        Assert.Equal("Archived", result.Status);
        _dbContextMock.Verify(d => d.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
