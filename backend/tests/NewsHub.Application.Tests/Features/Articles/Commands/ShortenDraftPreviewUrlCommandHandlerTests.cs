namespace NewsHub.Application.Tests.Features.Articles.Commands;

using Microsoft.Extensions.Caching.Memory;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Articles.Commands.ShortenDraftPreviewUrl;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Exceptions;
using Xunit;

public class ShortenDraftPreviewUrlCommandHandlerTests
{
    private readonly Mock<IDraftPreviewTokenService> _tokenServiceMock = new();
    private readonly Mock<ICacheService> _cacheServiceMock = new();

    private ShortenDraftPreviewUrlCommandHandler CreateHandler() =>
        new(_tokenServiceMock.Object, _cacheServiceMock.Object);

    [Fact]
    public async Task Handle_WhenTokenValidAndRedisOnline_ShouldStoreAndReturn8CharShortCode()
    {
        // Arrange
        var articleId = Guid.NewGuid();
        _tokenServiceMock
            .Setup(t => t.ValidatePreviewToken("valid.jwt.token", out articleId))
            .Returns(true);

        _cacheServiceMock
            .Setup(c => c.SetAsync(
                It.Is<string>(k => k.StartsWith("articles:preview:short:")),
                It.Is<ShortPreviewCacheEntry>(e => e.Token == "valid.jwt.token"),
                TimeSpan.FromHours(2),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new ShortenDraftPreviewUrlCommand("valid.jwt.token"), CancellationToken.None);

        // Assert
        Assert.NotNull(result.ShortCode);
        Assert.Equal(8, result.ShortCode!.Length);
        Assert.Equal($"/p/{result.ShortCode}", result.ShortPath);
    }

    [Fact]
    public async Task Handle_WhenTokenInvalid_ShouldThrowUnauthorizedExceptionWithoutWritingRedis()
    {
        // Arrange
        var empty = Guid.Empty;
        _tokenServiceMock
            .Setup(t => t.ValidatePreviewToken("bad.token", out empty))
            .Returns(false);

        var handler = CreateHandler();

        // Act & Assert
        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new ShortenDraftPreviewUrlCommand("bad.token"), CancellationToken.None));

        Assert.Equal(ErrorCodes.InvalidPreviewToken, ex.ErrorCode);
        _cacheServiceMock.Verify(
            c => c.SetAsync(It.IsAny<string>(), It.IsAny<ShortPreviewCacheEntry>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenRedisOfflineWithMemoryCacheFallback_ShouldStillReturnShortCode()
    {
        // Arrange
        var articleId = Guid.NewGuid();
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        _tokenServiceMock
            .Setup(t => t.ValidatePreviewToken("valid.jwt.token", out articleId))
            .Returns(true);
        _cacheServiceMock
            .Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<ShortPreviewCacheEntry>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new ShortenDraftPreviewUrlCommandHandler(_tokenServiceMock.Object, _cacheServiceMock.Object, memoryCache);

        // Act
        var result = await handler.Handle(new ShortenDraftPreviewUrlCommand("valid.jwt.token"), CancellationToken.None);

        // Assert
        Assert.NotNull(result.ShortCode);
        Assert.Equal(8, result.ShortCode!.Length);
        Assert.Equal($"/p/{result.ShortCode}", result.ShortPath);
    }

    [Fact]
    public async Task Handle_WhenBothRedisAndMemoryCacheUnavailable_ShouldReturnNullShortCode()
    {
        // Arrange
        var articleId = Guid.NewGuid();
        _tokenServiceMock
            .Setup(t => t.ValidatePreviewToken("valid.jwt.token", out articleId))
            .Returns(true);
        _cacheServiceMock
            .Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<ShortPreviewCacheEntry>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new ShortenDraftPreviewUrlCommand("valid.jwt.token"), CancellationToken.None);

        // Assert
        Assert.Null(result.ShortCode);
        Assert.Null(result.ShortPath);
    }
}
