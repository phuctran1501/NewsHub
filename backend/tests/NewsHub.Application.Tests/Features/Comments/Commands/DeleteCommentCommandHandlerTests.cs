namespace NewsHub.Application.Tests.Features.Comments.Commands;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Comments.Commands.DeleteComment;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class DeleteCommentCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();

    private DeleteCommentCommandHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object);

    [Fact]
    public async Task Handle_WhenAuthorDeletesOwnComment_ShouldSucceed()
    {
        var userId = Guid.CreateVersion7();
        var comment = new Comment { Id = Guid.CreateVersion7(), UserId = userId, ArticleId = Guid.CreateVersion7(), Content = "Bình luận" };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(userId);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(false);

        var commentsDbSet = new List<Comment> { comment }.BuildMockDbSet();
        _dbContextMock.Setup(db => db.Comments).Returns(commentsDbSet.Object);

        var handler = CreateHandler();

        await handler.Handle(new DeleteCommentCommand(comment.Id), CancellationToken.None);

        commentsDbSet.Verify(d => d.Remove(comment), Times.Once);
        _dbContextMock.Verify(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCompanyOwnerDeletesCommentOnCompanyArticle_ShouldSucceed()
    {
        var ownerId = Guid.CreateVersion7();
        var companyId = Guid.CreateVersion7();
        var article = new Article { Id = Guid.CreateVersion7(), CompanyId = companyId, Title = "T", Slug = "s", ContentHtml = "<p>c</p>" };
        var comment = new Comment { Id = Guid.CreateVersion7(), UserId = Guid.CreateVersion7(), ArticleId = article.Id, Article = article, Content = "Vi phạm" };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(ownerId);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(false);

        var commentsDbSet = new List<Comment> { comment }.BuildMockDbSet();
        _dbContextMock.Setup(db => db.Comments).Returns(commentsDbSet.Object);
        _dbContextMock.Setup(db => db.CompanyMembers).Returns(new List<CompanyMember>
        {
            new() { CompanyId = companyId, UserId = ownerId, Role = CompanyMemberRole.Owner }
        }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        await handler.Handle(new DeleteCommentCommand(comment.Id), CancellationToken.None);

        commentsDbSet.Verify(d => d.Remove(comment), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenStrangerAttemptsToDelete_ShouldThrowForbidden()
    {
        var strangerId = Guid.CreateVersion7();
        var comment = new Comment { Id = Guid.CreateVersion7(), UserId = Guid.CreateVersion7(), ArticleId = Guid.CreateVersion7(), Content = "Bình luận" };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(strangerId);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(false);

        _dbContextMock.Setup(db => db.Comments).Returns(new List<Comment> { comment }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new DeleteCommentCommand(comment.Id), CancellationToken.None));

        Assert.Equal(ErrorCodes.CommentForbiddenDelete, ex.ErrorCode);
    }
}
