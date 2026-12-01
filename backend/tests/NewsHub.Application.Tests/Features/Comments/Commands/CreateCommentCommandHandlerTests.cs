namespace NewsHub.Application.Tests.Features.Comments.Commands;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Comments.Commands.CreateComment;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class CreateCommentCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<ICommentProfanityFilter> _profanityFilterMock = new();

    private CreateCommentCommandHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object, _profanityFilterMock.Object);

    [Fact]
    public async Task Handle_WithCleanRootComment_ShouldCreateVisibleComment()
    {
        // Arrange
        var userId = Guid.CreateVersion7();
        var articleId = Guid.CreateVersion7();
        var user = new User { Id = userId, FullName = "Độc giả A", Email = "a@newshub.vn", PasswordHash = "hash" };
        var article = new Article { Id = articleId, Title = "Bài báo", Slug = "bai-bao", ContentHtml = "<p>c</p>", Status = ArticleStatus.Published };
        var commentList = new List<Comment>();

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(userId);
        _profanityFilterMock.Setup(f => f.Check(It.IsAny<string>())).Returns(new ProfanityCheckResult(false));

        _dbContextMock.Setup(db => db.Users).Returns(new List<User> { user }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);
        var commentsDbSet = commentList.BuildMockDbSet();
        commentsDbSet.Setup(d => d.Add(It.IsAny<Comment>())).Callback<Comment>(c => commentList.Add(c));
        _dbContextMock.Setup(db => db.Comments).Returns(commentsDbSet.Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new CreateCommentCommand(articleId, "Bài viết rất hữu ích!"), CancellationToken.None);

        // Assert
        Assert.Equal("Visible", result.Status);
        Assert.Equal("Độc giả A", result.Author.FullName);
        Assert.Single(commentList);
    }

    [Fact]
    public async Task Handle_WithProfanity_ShouldAutoMarkPendingModeration()
    {
        // Arrange
        var userId = Guid.CreateVersion7();
        var articleId = Guid.CreateVersion7();
        var user = new User { Id = userId, FullName = "Độc giả B", Email = "b@newshub.vn", PasswordHash = "hash" };
        var article = new Article { Id = articleId, Title = "Bài báo", Slug = "bai-bao", ContentHtml = "<p>c</p>", Status = ArticleStatus.Published };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(userId);
        _profanityFilterMock.Setup(f => f.Check(It.IsAny<string>())).Returns(new ProfanityCheckResult(true, "Chứa từ ngữ nhạy cảm"));

        _dbContextMock.Setup(db => db.Users).Returns(new List<User> { user }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Comments).Returns(new List<Comment>().BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new CreateCommentCommand(articleId, "Nội dung vi phạm"), CancellationToken.None);

        // Assert
        Assert.Equal("PendingModeration", result.Status);
        Assert.Equal("Chứa từ ngữ nhạy cảm", result.ModerationReason);
    }

    [Fact]
    public async Task Handle_WhenReplyingToLevel2Comment_ShouldThrowBadRequestMaxDepthExceeded()
    {
        // Arrange
        var userId = Guid.CreateVersion7();
        var articleId = Guid.CreateVersion7();
        var rootId = Guid.CreateVersion7();
        var replyId = Guid.CreateVersion7();

        var user = new User { Id = userId, FullName = "Độc giả C", Email = "c@newshub.vn", PasswordHash = "hash" };
        var article = new Article { Id = articleId, Title = "Bài báo", Slug = "bai-bao", ContentHtml = "<p>c</p>", Status = ArticleStatus.Published };
        var level2Comment = new Comment
        {
            Id = replyId,
            ArticleId = articleId,
            UserId = userId,
            ParentCommentId = rootId,
            Content = "Trả lời cấp 2",
            Status = CommentStatus.Visible
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(userId);

        _dbContextMock.Setup(db => db.Users).Returns(new List<User> { user }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Comments).Returns(new List<Comment> { level2Comment }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act & Assert
        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new CreateCommentCommand(articleId, "Trả lời cấp 3", replyId), CancellationToken.None));

        Assert.Equal(ErrorCodes.CommentMaxDepthExceeded, ex.ErrorCode);
    }

    [Fact]
    public async Task Handle_WhenAccountIsLocked_ShouldThrowForbiddenAuthAccountLocked()
    {
        var userId = Guid.CreateVersion7();
        var articleId = Guid.CreateVersion7();
        var lockedUser = new User
        {
            Id = userId,
            FullName = "Tài khoản bị khóa",
            Email = "locked@newshub.vn",
            PasswordHash = "hash",
            IsActive = false
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(userId);
        _dbContextMock.Setup(db => db.Users).Returns(new List<User> { lockedUser }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new CreateCommentCommand(articleId, "Bình luận từ tài khoản bị khóa"), CancellationToken.None));

        Assert.Equal(ErrorCodes.AuthAccountLocked, ex.ErrorCode);
    }
}
