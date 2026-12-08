namespace NewsHub.Application.Tests.Features.Articles.Commands;

using System.Linq.Expressions;
using Microsoft.Extensions.Logging;
using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Articles.Commands.PublishArticle;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class PublishArticleCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<ICacheService> _cacheServiceMock = new();
    private readonly Mock<INotificationService> _notificationServiceMock = new();
    private readonly Mock<ILogger<PublishArticleCommandHandler>> _loggerMock = new();

    private PublishArticleCommandHandler CreateHandler() =>
        new(
            _dbContextMock.Object,
            _currentUserMock.Object,
            _cacheServiceMock.Object,
            _notificationServiceMock.Object,
            _loggerMock.Object);

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task Handle_WhenPublishingJournalistDraft_ShouldRequireApprovedPressCard(
        bool isVerified,
        bool requestedByAdmin)
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var articleId = Guid.NewGuid();
        var author = new User
        {
            Id = authorId,
            FullName = "Nhà Báo A",
            Email = "author@newshub.vn",
            PasswordHash = "hashed",
            Role = UserRole.Journalist,
            PressCardNumber = "NB-2026-1001",
            IsPressCardVerified = isVerified
        };
        var article = new Article
        {
            Id = articleId,
            AuthorId = authorId,
            Author = author,
            Title = "Tin nóng",
            Slug = "tin-nong",
            ContentHtml = "<p>Nội dung bài viết</p>",
            Status = ArticleStatus.Draft
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(requestedByAdmin ? Guid.NewGuid() : authorId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(requestedByAdmin);

        var articles = new List<Article> { article }.BuildMockDbSet();
        _dbContextMock.Setup(db => db.Articles).Returns(articles.Object);
        _dbContextMock.Setup(db => db.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = CreateHandler();

        if (!isVerified)
        {
            var error = await Assert.ThrowsAsync<ForbiddenException>(
                () => handler.Handle(new PublishArticleCommand(articleId), CancellationToken.None));
            Assert.Equal(ErrorCodes.PressCardNotVerified, error.ErrorCode);
            Assert.Equal(ArticleStatus.Draft, article.Status);
            _dbContextMock.Verify(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            return;
        }

        // Act
        var result = await handler.Handle(new PublishArticleCommand(articleId), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Published", result.Status);
        Assert.NotNull(result.PublishedAt);
        _dbContextMock.Verify(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _notificationServiceMock.Verify(n => n.NotifyArticleStatusChangedAsync(authorId, articleId, "Published", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(CompanyStatus.Pending, true, false, ErrorCodes.InvalidCompanyStatus)]
    [InlineData(CompanyStatus.Pending, true, true, ErrorCodes.InvalidCompanyStatus)]
    [InlineData(CompanyStatus.Rejected, true, false, ErrorCodes.InvalidCompanyStatus)]
    [InlineData(CompanyStatus.Approved, false, false, ErrorCodes.NotCompanyMember)]
    [InlineData(CompanyStatus.Approved, true, false, null)]
    public async Task Handle_WhenPublishingForCompany_ShouldRequireCompanyApprovalAndMembership(
        CompanyStatus companyStatus,
        bool isMember,
        bool requestedByAdmin,
        string? expectedError)
    {
        var author = new User
        {
            FullName = "Nhà báo",
            Email = "author@newshub.vn",
            PasswordHash = "hashed",
            Role = UserRole.Journalist,
            PressCardNumber = "NB-2026-1001",
            IsPressCardVerified = true
        };
        var company = new Company { Name = "Tòa soạn", Code = "1", TaxCode = "2", Status = companyStatus };
        var article = new Article
        {
            AuthorId = author.Id,
            Author = author,
            CompanyId = company.Id,
            Company = company,
            Title = "Bản nháp",
            Slug = "ban-nhap",
            ContentHtml = "<p>Nội dung</p>"
        };
        var members = new List<CompanyMember>();
        if (isMember)
        {
            members.Add(new CompanyMember { CompanyId = company.Id, UserId = author.Id });
        }

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(requestedByAdmin ? Guid.NewGuid() : author.Id);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(requestedByAdmin);
        _dbContextMock.Setup(db => db.Articles).Returns(new[] { article }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.CompanyMembers).Returns(members.BuildMockDbSet().Object);

        var handler = CreateHandler();
        var command = new PublishArticleCommand(article.Id);
        if (expectedError is not null)
        {
            var error = await Assert.ThrowsAnyAsync<AppException>(() => handler.Handle(command, CancellationToken.None));
            Assert.Equal(expectedError, error.ErrorCode);
            Assert.Equal(ArticleStatus.Draft, article.Status);
            Assert.Null(article.PublishedAt);
            _dbContextMock.Verify(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            return;
        }

        var result = await handler.Handle(command, CancellationToken.None);
        Assert.Equal("Published", result.Status);
        _dbContextMock.Verify(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenArticleAlreadyPublished_ShouldBeIdempotentWithoutResendingNotifications()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var articleId = Guid.NewGuid();
        var initialPublishedAt = DateTimeOffset.UtcNow.AddHours(-2);
        var author = new User { Id = authorId, FullName = "Nhà Báo A", Email = "author@newshub.vn", PasswordHash = "hashed" };
        var article = new Article
        {
            Id = articleId,
            AuthorId = authorId,
            Author = author,
            Title = "Tin nóng đã xuất bản",
            Slug = "tin-nong-da-xuat-ban",
            ContentHtml = "<p>Nội dung</p>",
            Status = ArticleStatus.Published,
            PublishedAt = initialPublishedAt
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(authorId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(false);

        var articles = new List<Article> { article }.BuildMockDbSet();
        _dbContextMock.Setup(db => db.Articles).Returns(articles.Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new PublishArticleCommand(articleId), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Published", result.Status);
        Assert.Equal(initialPublishedAt, result.PublishedAt); // Does not overwrite PublishedAt
        _dbContextMock.Verify(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _notificationServiceMock.Verify(n => n.NotifyArticleStatusChangedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenSignalRThrows_ShouldCatchAndSucceed()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var articleId = Guid.NewGuid();
        var author = new User { Id = authorId, FullName = "Nhà Báo A", Email = "author@newshub.vn", PasswordHash = "hashed" };
        var article = new Article
        {
            Id = articleId,
            AuthorId = authorId,
            Author = author,
            Title = "Tin nóng",
            Slug = "tin-nong",
            ContentHtml = "<p>Nội dung</p>",
            Status = ArticleStatus.Draft
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(authorId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(false);

        var articles = new List<Article> { article }.BuildMockDbSet();
        _dbContextMock.Setup(db => db.Articles).Returns(articles.Object);
        _dbContextMock.Setup(db => db.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        _notificationServiceMock
            .Setup(n => n.NotifyArticleStatusChangedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SignalR hub disconnected"));

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new PublishArticleCommand(articleId), CancellationToken.None);

        // Assert - Command succeeds despite SignalR transient failure
        Assert.NotNull(result);
        Assert.Equal("Published", result.Status);
        _dbContextMock.Verify(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenUserIsNotAuthorAndNotAdmin_ShouldThrowForbiddenException()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var strangerId = Guid.NewGuid();
        var articleId = Guid.NewGuid();
        var author = new User { Id = authorId, FullName = "Nhà Báo A", Email = "author@newshub.vn", PasswordHash = "hashed" };
        var article = new Article
        {
            Id = articleId,
            AuthorId = authorId,
            Author = author,
            Title = "Tin nóng",
            Slug = "tin-nong",
            ContentHtml = "<p>Nội dung</p>",
            Status = ArticleStatus.Draft
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(strangerId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(false);

        var articles = new List<Article> { article }.BuildMockDbSet();
        _dbContextMock.Setup(db => db.Articles).Returns(articles.Object);

        var handler = CreateHandler();

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new PublishArticleCommand(articleId), CancellationToken.None));
        Assert.Equal(ErrorCodes.ArticleForbiddenEdit, ex.ErrorCode);
    }
}
