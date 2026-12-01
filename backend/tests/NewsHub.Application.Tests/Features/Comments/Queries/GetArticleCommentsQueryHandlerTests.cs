namespace NewsHub.Application.Tests.Features.Comments.Queries;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Comments.Queries.GetArticleComments;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using Xunit;

public class GetArticleCommentsQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();

    private GetArticleCommentsQueryHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object);

    [Fact]
    public async Task Handle_ShouldReturnTwoLevelTreeAndShowPendingOnlyToOwnAuthor()
    {
        // Arrange
        var authorA = new User { Id = Guid.CreateVersion7(), FullName = "Độc giả A", Email = "a@newshub.vn", PasswordHash = "hash" };
        var authorB = new User { Id = Guid.CreateVersion7(), FullName = "Độc giả B", Email = "b@newshub.vn", PasswordHash = "hash" };
        var article = new Article { Id = Guid.CreateVersion7(), Title = "Bài báo", Slug = "bai-bao", ContentHtml = "<p>c</p>", Status = ArticleStatus.Published };

        var rootVisible = new Comment
        {
            Id = Guid.CreateVersion7(),
            ArticleId = article.Id,
            UserId = authorA.Id,
            User = authorA,
            Content = "Bình luận gốc công khai",
            Status = CommentStatus.Visible,
            CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-10)
        };
        var replyVisible = new Comment
        {
            Id = Guid.CreateVersion7(),
            ArticleId = article.Id,
            UserId = authorB.Id,
            User = authorB,
            ParentCommentId = rootVisible.Id,
            Content = "Trả lời cấp 2",
            Status = CommentStatus.Visible,
            CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-5)
        };
        var ownPending = new Comment
        {
            Id = Guid.CreateVersion7(),
            ArticleId = article.Id,
            UserId = authorA.Id,
            User = authorA,
            Content = "Bình luận đang chờ duyệt của A",
            Status = CommentStatus.PendingModeration,
            ModerationReason = "Chờ duyệt",
            CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-2)
        };
        var otherPending = new Comment
        {
            Id = Guid.CreateVersion7(),
            ArticleId = article.Id,
            UserId = authorB.Id,
            User = authorB,
            Content = "Bình luận đang chờ duyệt của B",
            Status = CommentStatus.PendingModeration,
            CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-1)
        };
        var hiddenComment = new Comment
        {
            Id = Guid.CreateVersion7(),
            ArticleId = article.Id,
            UserId = authorA.Id,
            User = authorA,
            Content = "Bình luận đã ẩn",
            Status = CommentStatus.Hidden,
            CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-3)
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(authorA.Id);

        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Comments).Returns(new List<Comment>
        {
            rootVisible, replyVisible, ownPending, otherPending, hiddenComment
        }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new GetArticleCommentsQuery(article.Id, 1, 10), CancellationToken.None);

        // Assert — A thấy rootVisible (+ 1 reply) và ownPending; không thấy otherPending và hiddenComment
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(ownPending.Id, result.Items[0].Id);
        Assert.Equal("PendingModeration", result.Items[0].Status);
        Assert.Equal(rootVisible.Id, result.Items[1].Id);
        Assert.Single(result.Items[1].Replies);
        Assert.Equal(replyVisible.Id, result.Items[1].Replies[0].Id);
    }
}
