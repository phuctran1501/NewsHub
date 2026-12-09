namespace NewsHub.Application.Tests.Features.Articles.Commands;

using Microsoft.EntityFrameworkCore;
using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Articles.Commands.CreateArticle;
using NewsHub.Application.Features.Tags.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class CreateArticleCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<IHtmlSanitizer> _htmlSanitizerMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    private CreateArticleCommandHandler CreateHandler() =>
        new(
            _dbContextMock.Object,
            _currentUserMock.Object,
            _htmlSanitizerMock.Object,
            _unitOfWorkMock.Object);

    [Fact]
    public async Task Handle_WithValidRequest_ShouldCreateArticleSuccessfully()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var author = new User { Id = userId, FullName = "Nhà Báo C", Email = "c@newshub.vn", PasswordHash = "hash" };
        var categoryId = Guid.NewGuid();
        var category = new Category { Id = categoryId, Name = "Kinh tế", Slug = "kinh-te" };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(userId);

        var users = new List<User> { author }.BuildMockDbSet();
        var categories = new List<Category> { category }.BuildMockDbSet();
        var articles = new List<Article>().BuildMockDbSet();
        var mediaFiles = new List<MediaFile>().BuildMockDbSet();

        _dbContextMock.Setup(db => db.Users).Returns(users.Object);
        _dbContextMock.Setup(db => db.Categories).Returns(categories.Object);
        _dbContextMock.Setup(db => db.Articles).Returns(articles.Object);
        _dbContextMock.Setup(db => db.MediaFiles).Returns(mediaFiles.Object);

        _htmlSanitizerMock
            .Setup(h => h.Sanitize(It.IsAny<string>()))
            .Returns("<p>Nội dung sạch và an toàn cho độc giả</p>");

        _unitOfWorkMock
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((action, ct) => action(ct));

        var handler = CreateHandler();
        var command = new CreateArticleCommand(
            "Tiêu đề kinh tế hôm nay",
            "<p>Nội dung chưa làm sạch</p>",
            null,
            new List<Guid> { categoryId });

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Tiêu đề kinh tế hôm nay", result.Title);
        Assert.Equal("Draft", result.Status);
        Assert.Equal(1, result.ReadingTimeMinutes);
        Assert.Single(result.Categories);
        Assert.Equal("Kinh tế", result.Categories[0].Name);
        _dbContextMock.Verify(db => db.Articles.Add(It.IsAny<Article>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenNonExistentCategoryProvided_ShouldThrowNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var author = new User { Id = userId, FullName = "Nhà Báo C", Email = "c@newshub.vn", PasswordHash = "hash" };
        var nonExistentCatId = Guid.NewGuid();

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(userId);

        var users = new List<User> { author }.BuildMockDbSet();
        var categories = new List<Category>().BuildMockDbSet(); // empty

        _dbContextMock.Setup(db => db.Users).Returns(users.Object);
        _dbContextMock.Setup(db => db.Categories).Returns(categories.Object);
        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article>().BuildMockDbSet().Object);

        _htmlSanitizerMock.Setup(h => h.Sanitize(It.IsAny<string>())).Returns("<p>Nội dung</p>");

        var handler = CreateHandler();
        var command = new CreateArticleCommand("Tiêu đề bài viết hợp lệ", "<p>Nội dung dài đủ 20 ký tự</p>", null, new List<Guid> { nonExistentCatId });

        // Act & Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(command, CancellationToken.None));
        Assert.Equal(ErrorCodes.CategoryNotFound, ex.ErrorCode);
    }

    [Fact]
    public async Task Handle_WithTagsProvided_ShouldSyncManualTagsAndReturnInDetailDto()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var author = new User { Id = userId, FullName = "Nhà Báo C", Email = "c@newshub.vn", PasswordHash = "hash" };
        var tagSyncMock = new Mock<ITagSyncService>();
        var expectedTags = new List<TagSummaryDto>
        {
            new(Guid.CreateVersion7(), "AFFCup", "affcup"),
            new(Guid.CreateVersion7(), "Bão số 3", "bao-so-3")
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(userId);
        _dbContextMock.Setup(db => db.Users).Returns(new List<User> { author }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Categories).Returns(new List<Category>().BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article>().BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.MediaFiles).Returns(new List<MediaFile>().BuildMockDbSet().Object);
        _htmlSanitizerMock.Setup(h => h.Sanitize(It.IsAny<string>())).Returns("<p>Nội dung bài viết hợp lệ dài hơn 20 ký tự</p>");
        _unitOfWorkMock
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((action, ct) => action(ct));

        tagSyncMock
            .Setup(s => s.SyncManualTagsAsync(It.IsAny<Guid>(), It.IsAny<IEnumerable<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedTags);

        var handler = new CreateArticleCommandHandler(
            _dbContextMock.Object,
            _currentUserMock.Object,
            _htmlSanitizerMock.Object,
            _unitOfWorkMock.Object,
            tagSyncMock.Object);

        var command = new CreateArticleCommand(
            "Tiêu đề bài viết có thẻ sự kiện",
            "<p>Nội dung bài viết hợp lệ dài hơn 20 ký tự</p>",
            Tags: new[] { "#AFFCup", "Bão số 3" });

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result.Tags);
        Assert.Equal(2, result.Tags!.Count);
        Assert.Equal("affcup", result.Tags[0].Slug);
        tagSyncMock.Verify(s => s.EnsureTagsExistAsync(command.Tags, It.IsAny<CancellationToken>()), Times.Once);
        tagSyncMock.Verify(s => s.SyncManualTagsAsync(result.Id, command.Tags, It.IsAny<CancellationToken>()), Times.Once);
        tagSyncMock.Verify(s => s.InvalidateTrendingCacheAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void Validator_WhenMoreThan10TagsOrOnlySymbols_ShouldFail()
    {
        var validator = new CreateArticleCommandValidator();
        var tooManyTags = Enumerable.Range(1, 11).Select(i => $"Tag {i}").ToList();
        var commandTooMany = new CreateArticleCommand(
            "Tiêu đề hợp lệ",
            "<p>Nội dung hợp lệ dài hơn 20 ký tự</p>",
            Tags: tooManyTags);

        var commandSymbols = new CreateArticleCommand(
            "Tiêu đề hợp lệ",
            "<p>Nội dung hợp lệ dài hơn 20 ký tự</p>",
            Tags: new[] { "---", "***" });

        Assert.False(validator.Validate(commandTooMany).IsValid);
        Assert.False(validator.Validate(commandSymbols).IsValid);
    }

    [Fact]
    public async Task Handle_WhenAuthorIsLocked_ShouldThrowForbiddenWithAccountLockedCode()
    {
        var userId = Guid.NewGuid();
        var lockedAuthor = new User
        {
            Id = userId,
            FullName = "Nhà Báo Bị Khóa",
            Email = "locked@newshub.vn",
            PasswordHash = "hash",
            Role = UserRole.Journalist,
            IsActive = false,
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(userId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(false);
        _dbContextMock.Setup(db => db.Users).Returns(new List<User> { lockedAuthor }.BuildMockDbSet().Object);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateHandler().Handle(new CreateArticleCommand("Tiêu đề hợp lệ", "<p>Nội dung dài hơn 20 ký tự</p>"), CancellationToken.None));

        Assert.Equal(ErrorCodes.AuthAccountLocked, ex.ErrorCode);
    }

    [Fact]
    public async Task Handle_WhenJournalistAssignsForeignCompany_ShouldThrowForbiddenWithNotCompanyMemberCode()
    {
        var userId = Guid.NewGuid();
        var foreignCompanyId = Guid.NewGuid();
        var author = new User
        {
            Id = userId,
            FullName = "Nhà Báo A",
            Email = "a@newshub.vn",
            PasswordHash = "hash",
            Role = UserRole.Journalist,
            IsActive = true,
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(userId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(false);
        _dbContextMock.Setup(db => db.Users).Returns(new List<User> { author }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.CompanyMembers).Returns(new List<CompanyMember>().BuildMockDbSet().Object);

        var command = new CreateArticleCommand(
            "Tiêu đề hợp lệ",
            "<p>Nội dung dài hơn 20 ký tự</p>",
            CompanyId: foreignCompanyId);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateHandler().Handle(command, CancellationToken.None));

        Assert.Equal(ErrorCodes.NotCompanyMember, ex.ErrorCode);
    }

    [Fact]
    public async Task Handle_WhenJournalistUsesAnotherUsersCoverImage_ShouldThrowForbidden()
    {
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var coverId = Guid.NewGuid();
        var author = new User
        {
            Id = userId,
            FullName = "Nhà Báo A",
            Email = "a@newshub.vn",
            PasswordHash = "hash",
            Role = UserRole.Journalist,
            IsActive = true,
        };
        var foreignMedia = new MediaFile
        {
            Id = coverId,
            PublicId = "other/cover",
            Url = "https://res.cloudinary.com/demo/image/upload/other.webp",
            OriginalFileName = "other.webp",
            Format = "webp",
            UploadedByUserId = otherUserId,
        };

        _currentUserMock.Setup(c => c.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(c => c.Id).Returns(userId);
        _currentUserMock.Setup(c => c.IsInRole(UserRole.Admin)).Returns(false);
        _dbContextMock.Setup(db => db.Users).Returns(new List<User> { author }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.MediaFiles).Returns(new List<MediaFile> { foreignMedia }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article>().BuildMockDbSet().Object);
        _htmlSanitizerMock.Setup(h => h.Sanitize(It.IsAny<string>())).Returns("<p>Nội dung hợp lệ dài hơn 20 ký tự</p>");

        var command = new CreateArticleCommand(
            "Tiêu đề hợp lệ",
            "<p>Nội dung dài hơn 20 ký tự</p>",
            CoverImageId: coverId);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateHandler().Handle(command, CancellationToken.None));

        Assert.Equal(ErrorCodes.Forbidden, ex.ErrorCode);
    }

    [Fact]
    public void Validator_WhenContentHtmlExceedsMaxLength_ShouldFail()
    {
        var validator = new CreateArticleCommandValidator();
        var oversizedHtml = new string('a', 200_001);
        var command = new CreateArticleCommand("Tiêu đề hợp lệ", oversizedHtml);

        Assert.False(validator.Validate(command).IsValid);
    }
}
