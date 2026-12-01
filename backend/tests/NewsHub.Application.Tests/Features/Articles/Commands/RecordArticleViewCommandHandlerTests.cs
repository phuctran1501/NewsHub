namespace NewsHub.Application.Tests.Features.Articles.Commands;

using Microsoft.Extensions.Logging;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Articles.Commands.RecordArticleView;
using NewsHub.Application.Features.Articles.Constants;
using Xunit;

public class RecordArticleViewCommandHandlerTests
{
    private readonly Mock<ICacheService> _cacheServiceMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<ILogger<RecordArticleViewCommandHandler>> _loggerMock = new();

    private RecordArticleViewCommandHandler CreateHandler() =>
        new(_cacheServiceMock.Object, _currentUserMock.Object, _loggerMock.Object);

    [Fact]
    public async Task Handle_WhenAuthenticatedUserFirstViewInWindow_ShouldIncrementBufferAndMarkDirty()
    {
        // Arrange
        var articleId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(userId);

        var expectedDebounceKey = ArticleCacheKeys.ViewDebounce(articleId, $"u:{userId:N}");
        _cacheServiceMock
            .Setup(c => c.SetIfNotExistsAsync(expectedDebounceKey, "1", TimeSpan.FromMinutes(30), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = CreateHandler();

        // Act
        await handler.Handle(new RecordArticleViewCommand(articleId), CancellationToken.None);

        // Assert
        _cacheServiceMock.Verify(
            c => c.IncrementAsync(ArticleCacheKeys.ViewsBuffer(articleId), null, It.IsAny<CancellationToken>()),
            Times.Once);
        _cacheServiceMock.Verify(
            c => c.AddToSetAsync(ArticleCacheKeys.DirtyViewsSet, articleId.ToString(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenUserSpamsF5Within30Minutes_ShouldNotIncrementViewBuffer()
    {
        // Arrange
        var articleId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(userId);

        _cacheServiceMock
            .Setup(c => c.SetIfNotExistsAsync(It.IsAny<string>(), "1", TimeSpan.FromMinutes(30), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = CreateHandler();

        // Act
        await handler.Handle(new RecordArticleViewCommand(articleId), CancellationToken.None);

        // Assert
        _cacheServiceMock.Verify(
            c => c.IncrementAsync(It.IsAny<string>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _cacheServiceMock.Verify(
            c => c.AddToSetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenGuestWithIpAddress_ShouldUseHashedIpFingerprintWithoutRawIpPii()
    {
        // Arrange
        var articleId = Guid.NewGuid();
        const string rawIp = "203.113.152.42";
        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(false);
        _currentUserMock.Setup(u => u.IpAddress).Returns(rawIp);

        string? capturedKey = null;
        _cacheServiceMock
            .Setup(c => c.SetIfNotExistsAsync(It.IsAny<string>(), "1", TimeSpan.FromMinutes(30), It.IsAny<CancellationToken>()))
            .Callback<string, string, TimeSpan, CancellationToken>((k, _, _, _) => capturedKey = k)
            .ReturnsAsync(true);

        var handler = CreateHandler();

        // Act
        await handler.Handle(new RecordArticleViewCommand(articleId), CancellationToken.None);

        // Assert
        Assert.NotNull(capturedKey);
        Assert.Contains(":viewed:ip:", capturedKey);
        Assert.DoesNotContain(rawIp, capturedKey);
        _cacheServiceMock.Verify(
            c => c.IncrementAsync(ArticleCacheKeys.ViewsBuffer(articleId), null, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenRedisThrowsException_ShouldSwallowGracefully()
    {
        // Arrange
        var articleId = Guid.NewGuid();
        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(false);
        _currentUserMock.Setup(u => u.IpAddress).Returns("127.0.0.1");

        _cacheServiceMock
            .Setup(c => c.SetIfNotExistsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("Redis timeout"));

        var handler = CreateHandler();

        // Act & Assert
        var ex = await Record.ExceptionAsync(() =>
            handler.Handle(new RecordArticleViewCommand(articleId), CancellationToken.None));
        Assert.Null(ex);
    }
}
