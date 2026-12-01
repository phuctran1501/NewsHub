namespace NewsHub.Application.Tests.Features.Comments.Commands;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Comments.Commands.ModerateComment;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class ModerateCommentCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();

    private ModerateCommentCommandHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object);

    [Fact]
    public async Task Handle_WhenAdminApprovesComment_ShouldSetVisibleAndDismissPendingReports()
    {
        var adminId = Guid.CreateVersion7();
        var comment = new Comment
        {
            Id = Guid.CreateVersion7(),
            UserId = Guid.CreateVersion7(),
            ArticleId = Guid.CreateVersion7(),
            Content = "Bình luận chờ duyệt",
            Status = CommentStatus.PendingModeration,
            ModerationReason = "Tự động lọc"
        };
        var pendingReport = new CommentReport { CommentId = comment.Id, Status = ReportStatus.Pending, Reason = ReportReason.Spam };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(adminId);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(true);

        _dbContextMock.Setup(db => db.Comments).Returns(new List<Comment> { comment }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.CommentReports).Returns(new List<CommentReport> { pendingReport }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        await handler.Handle(new ModerateCommentCommand(comment.Id, CommentModerationAction.Approve), CancellationToken.None);

        Assert.Equal(CommentStatus.Visible, comment.Status);
        Assert.Null(comment.ModerationReason);
        Assert.Equal(ReportStatus.Dismissed, pendingReport.Status);
        Assert.Equal(adminId, pendingReport.ResolvedBy);
    }

    [Fact]
    public async Task Handle_WhenNonOwnerJournalistModerates_ShouldThrowForbidden()
    {
        var journalistId = Guid.CreateVersion7();
        var companyId = Guid.CreateVersion7();
        var article = new Article { Id = Guid.CreateVersion7(), CompanyId = companyId, Title = "T", Slug = "s", ContentHtml = "<p>c</p>" };
        var comment = new Comment { Id = Guid.CreateVersion7(), UserId = Guid.CreateVersion7(), ArticleId = article.Id, Article = article, Content = "Test" };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(journalistId);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(false);

        _dbContextMock.Setup(db => db.Comments).Returns(new List<Comment> { comment }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.CompanyMembers).Returns(new List<CompanyMember>
        {
            new() { CompanyId = companyId, UserId = journalistId, Role = CompanyMemberRole.Member }
        }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new ModerateCommentCommand(comment.Id, CommentModerationAction.Hide, "Vi phạm"), CancellationToken.None));

        Assert.Equal(ErrorCodes.CommentForbiddenModerate, ex.ErrorCode);
    }
}
