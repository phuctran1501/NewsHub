namespace NewsHub.Application.Tests.Features.Articles.Commands;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Articles.Commands.UpdateArticle;
using NewsHub.Application.Features.Tags.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class UpdateArticleCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<IHtmlSanitizer> _htmlSanitizerMock = new();
    private readonly Mock<ICacheService> _cacheServiceMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    private UpdateArticleCommandHandler CreateHandler()
    {
        _htmlSanitizerMock
            .Setup(s => s.Sanitize(It.IsAny<string>()))
            .Returns<string>(html => html);

        _unitOfWorkMock
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((action, ct) => action(ct));

        _dbContextMock
            .Setup(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        return new UpdateArticleCommandHandler(
            _dbContextMock.Object,
            _currentUserMock.Object,
            _htmlSanitizerMock.Object,
            _cacheServiceMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_WhenCompanyMemberEditsPublishedCompanyArticle_ShouldRevertToPendingCompanyReviewAndPreserveSlug()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var articleId = Guid.NewGuid();
        var author = new User { Id = authorId, FullName = "Phóng Viên A", Email = "pv@newshub.vn", PasswordHash = "hashed" };
        var article = new Article
        {
            Id = articleId,
            AuthorId = authorId,
            Author = author,
            CompanyId = companyId,
            Title = "Tiêu đề cũ",
            Slug = "tieu-de-cu",
            ContentHtml = "<p>Nội dung cũ</p>",
            Status = ArticleStatus.Published,
            PublishedAt = DateTimeOffset.UtcNow.AddDays(-1)
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(authorId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(false);

        var articles = new List<Article> { article }.BuildMockDbSet();
        var members = new List<CompanyMember>
        {
            new() { CompanyId = companyId, UserId = authorId, Role = CompanyMemberRole.Member }
        }.BuildMockDbSet();

        _dbContextMock.Setup(db => db.Articles).Returns(articles.Object);
        _dbContextMock.Setup(db => db.CompanyMembers).Returns(members.Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(
            new UpdateArticleCommand(articleId, Title: "Tiêu đề mới", ContentHtml: "<p>Nội dung mới cập nhật</p>"),
            CancellationToken.None);

        // Assert
        Assert.Equal("PendingCompanyReview", result.Status);
        Assert.Equal("tieu-de-cu", result.Slug);
        Assert.Equal("Tiêu đề mới", result.Title);
    }

    [Theory]
    [InlineData(CompanyStatus.Approved)]
    [InlineData(CompanyStatus.Pending)]
    [InlineData(CompanyStatus.Rejected)]
    public async Task Handle_WhenOwnerUpdatesPublishedCompanyArticle_ShouldRequireApprovedCompany(CompanyStatus companyStatus)
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var articleId = Guid.NewGuid();
        var owner = new User
        {
            Id = ownerId,
            FullName = "Tổng Biên Tập",
            Email = "owner@newshub.vn",
            PasswordHash = "hashed",
            Role = UserRole.Journalist,
            PressCardNumber = "NB-2026-1001",
            IsPressCardVerified = true
        };
        var article = new Article
        {
            Id = articleId,
            AuthorId = ownerId,
            Author = owner,
            CompanyId = companyId,
            Company = new Company { Id = companyId, Name = "Tòa soạn", Code = "1", TaxCode = "2", Status = companyStatus },
            Title = "Tiêu đề gốc",
            Slug = "tieu-de-goc",
            ContentHtml = "<p>Nội dung gốc</p>",
            Status = ArticleStatus.Published,
            PublishedAt = DateTimeOffset.UtcNow.AddDays(-1)
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(ownerId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(false);

        var articles = new List<Article> { article }.BuildMockDbSet();
        var members = new List<CompanyMember>
        {
            new() { CompanyId = companyId, UserId = ownerId, Role = CompanyMemberRole.Owner }
        }.BuildMockDbSet();

        _dbContextMock.Setup(db => db.Articles).Returns(articles.Object);
        _dbContextMock.Setup(db => db.CompanyMembers).Returns(members.Object);

        var handler = CreateHandler();

        // Act
        var command = new UpdateArticleCommand(articleId, ContentHtml: "<p>Nội dung đã hiệu đính</p>");
        if (companyStatus != CompanyStatus.Approved)
        {
            var error = await Assert.ThrowsAsync<BadRequestException>(() => handler.Handle(command, CancellationToken.None));
            Assert.Equal(ErrorCodes.InvalidCompanyStatus, error.ErrorCode);
            Assert.Equal("<p>Nội dung gốc</p>", article.ContentHtml);
            _dbContextMock.Verify(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            return;
        }

        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal("Published", result.Status);
    }

    [Fact]
    public async Task Handle_WhenJournalistEditsPublishedFreelanceArticle_ShouldRemainPublished()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var articleId = Guid.NewGuid();
        var author = new User { Id = authorId, FullName = "Nhà Báo Tự Do", Email = "freelance@newshub.vn", PasswordHash = "hashed" };
        var article = new Article
        {
            Id = articleId,
            AuthorId = authorId,
            Author = author,
            CompanyId = null,
            Title = "Bài tự do",
            Slug = "bai-tu-do",
            ContentHtml = "<p>Nội dung tự do</p>",
            Status = ArticleStatus.Published,
            PublishedAt = DateTimeOffset.UtcNow.AddHours(-3)
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(authorId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(false);

        var articles = new List<Article> { article }.BuildMockDbSet();
        _dbContextMock.Setup(db => db.Articles).Returns(articles.Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(
            new UpdateArticleCommand(articleId, ContentHtml: "<p>Nội dung tự do sửa lại</p>"),
            CancellationToken.None);

        // Assert
        Assert.Equal("Published", result.Status);
    }

    [Fact]
    public async Task Handle_WhenTagsUpdated_ShouldSyncManualTagsAndReturnUpdatedTags()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var articleId = Guid.NewGuid();
        var author = new User { Id = authorId, FullName = "Nhà Báo Tự Do", Email = "free@newshub.vn", PasswordHash = "hash" };
        var article = new Article
        {
            Id = articleId,
            AuthorId = authorId,
            Author = author,
            Title = "Bài viết tự do",
            Slug = "bai-viet-tu-do",
            ContentHtml = "<p>Nội dung gốc</p>",
            Status = ArticleStatus.Draft
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(authorId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(false);

        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);
        _htmlSanitizerMock.Setup(s => s.Sanitize(It.IsAny<string>())).Returns<string>(h => h);
        _unitOfWorkMock
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((action, ct) => action(ct));

        var tagSyncMock = new Mock<ITagSyncService>();
        var syncedTags = new List<TagSummaryDto> { new(Guid.CreateVersion7(), "Bầu cử", "bau-cu") };
        tagSyncMock
            .Setup(s => s.SyncManualTagsAsync(articleId, It.IsAny<IEnumerable<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(syncedTags);

        var handler = new UpdateArticleCommandHandler(
            _dbContextMock.Object,
            _currentUserMock.Object,
            _htmlSanitizerMock.Object,
            _cacheServiceMock.Object,
            _unitOfWorkMock.Object,
            tagSyncService: tagSyncMock.Object);

        // Act
        var result = await handler.Handle(
            new UpdateArticleCommand(articleId, Tags: new[] { "#Bầu cử" }),
            CancellationToken.None);

        // Assert
        Assert.NotNull(result.Tags);
        Assert.Single(result.Tags!);
        Assert.Equal("bau-cu", result.Tags![0].Slug);
        tagSyncMock.Verify(s => s.SyncManualTagsAsync(articleId, It.IsAny<IEnumerable<string>?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAuthorIsLocked_ShouldThrowForbiddenWithAccountLockedCode()
    {
        var authorId = Guid.NewGuid();
        var articleId = Guid.NewGuid();
        var lockedAuthor = new User
        {
            Id = authorId,
            FullName = "Nhà Báo Bị Khóa",
            Email = "locked@newshub.vn",
            PasswordHash = "hash",
            IsActive = false,
        };
        var article = new Article
        {
            Id = articleId,
            AuthorId = authorId,
            Author = lockedAuthor,
            Title = "Bài viết cũ",
            Slug = "bai-viet-cu",
            ContentHtml = "<p>Nội dung bài viết hợp lệ</p>",
            Status = ArticleStatus.Draft,
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(authorId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(false);
        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateHandler().Handle(new UpdateArticleCommand(articleId, Title: "Tiêu đề mới"), CancellationToken.None));

        Assert.Equal(ErrorCodes.AuthAccountLocked, ex.ErrorCode);
    }

    [Fact]
    public async Task Handle_WhenUpdatingWithAnotherUsersCoverImage_ShouldThrowForbidden()
    {
        var authorId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var articleId = Guid.NewGuid();
        var foreignCoverId = Guid.NewGuid();
        var author = new User
        {
            Id = authorId,
            FullName = "Nhà Báo A",
            Email = "a@newshub.vn",
            PasswordHash = "hash",
            IsActive = true,
        };
        var article = new Article
        {
            Id = articleId,
            AuthorId = authorId,
            Author = author,
            Title = "Bài viết cũ",
            Slug = "bai-viet-cu",
            ContentHtml = "<p>Nội dung bài viết hợp lệ</p>",
            Status = ArticleStatus.Draft,
        };
        var foreignMedia = new MediaFile
        {
            Id = foreignCoverId,
            PublicId = "other/cover2",
            Url = "https://res.cloudinary.com/demo/image/upload/other2.webp",
            OriginalFileName = "other2.webp",
            Format = "webp",
            UploadedByUserId = otherUserId,
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(authorId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(false);
        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.MediaFiles).Returns(new List<MediaFile> { foreignMedia }.BuildMockDbSet().Object);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateHandler().Handle(new UpdateArticleCommand(articleId, CoverImageId: foreignCoverId), CancellationToken.None));

        Assert.Equal(ErrorCodes.Forbidden, ex.ErrorCode);
    }

    [Fact]
    public void Validator_WhenContentHtmlExceedsMaxLength_ShouldFail()
    {
        var validator = new UpdateArticleCommandValidator();
        var oversizedHtml = new string('b', 200_001);
        var command = new UpdateArticleCommand(Guid.NewGuid(), ContentHtml: oversizedHtml);

        Assert.False(validator.Validate(command).IsValid);
    }
}
