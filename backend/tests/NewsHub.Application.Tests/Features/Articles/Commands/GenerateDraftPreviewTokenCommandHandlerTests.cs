namespace NewsHub.Application.Tests.Features.Articles.Commands;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Articles.Commands.GenerateDraftPreviewToken;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class GenerateDraftPreviewTokenCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<IDraftPreviewTokenService> _tokenServiceMock = new();

    private GenerateDraftPreviewTokenCommandHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object, _tokenServiceMock.Object);

    [Fact]
    public async Task Handle_WhenAuthorRequestsPreviewToken_ShouldReturnTokenAndPreviewUrl()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var article = new Article
        {
            Id = Guid.NewGuid(),
            Title = "Bản nháp",
            Slug = "ban-nhap",
            ContentHtml = "<p>Draft</p>",
            AuthorId = authorId,
            Status = ArticleStatus.Draft
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(authorId);
        _dbContextMock.Setup(d => d.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);
        _tokenServiceMock
            .Setup(t => t.GeneratePreviewToken(article.Id, TimeSpan.FromHours(2)))
            .Returns("signed-preview-jwt");

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new GenerateDraftPreviewTokenCommand(article.Id), CancellationToken.None);

        // Assert
        Assert.Equal("signed-preview-jwt", result.Token);
        Assert.Equal("/articles/preview?token=signed-preview-jwt", result.PreviewUrl);
        Assert.True(result.ExpiresAt > DateTimeOffset.UtcNow.AddHours(1.5));
    }

    [Fact]
    public async Task Handle_WhenStrangerRequestsPreviewToken_ShouldThrowForbiddenException()
    {
        // Arrange
        var article = new Article
        {
            Id = Guid.NewGuid(),
            Title = "Bản nháp bí mật",
            Slug = "bi-mat",
            ContentHtml = "<p>Secret</p>",
            AuthorId = Guid.NewGuid(),
            Status = ArticleStatus.Draft
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(Guid.NewGuid());
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(false);
        _dbContextMock.Setup(d => d.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new GenerateDraftPreviewTokenCommand(article.Id), CancellationToken.None));
    }
}
