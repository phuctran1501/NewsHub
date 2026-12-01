namespace NewsHub.Application.Tests.Features.Comments.Commands;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Comments.Commands.ReportComment;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class ReportCommentCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();

    private ReportCommentCommandHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object);

    [Fact]
    public async Task Handle_WhenThirdPendingReportArrives_ShouldAutoFlagPendingModeration()
    {
        var reporterId = Guid.CreateVersion7();
        var comment = new Comment
        {
            Id = Guid.CreateVersion7(),
            UserId = Guid.CreateVersion7(),
            ArticleId = Guid.CreateVersion7(),
            Content = "Bình luận spam",
            Status = CommentStatus.Visible,
            ReportCount = 2
        };

        var existingPending = new List<CommentReport>
        {
            new() { CommentId = comment.Id, ReporterId = Guid.CreateVersion7(), Status = ReportStatus.Pending, Reason = ReportReason.Spam },
            new() { CommentId = comment.Id, ReporterId = Guid.CreateVersion7(), Status = ReportStatus.Pending, Reason = ReportReason.Spam }
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(reporterId);

        _dbContextMock.Setup(db => db.Comments).Returns(new List<Comment> { comment }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.CommentReports).Returns(existingPending.BuildMockDbSet().Object);

        var handler = CreateHandler();

        await handler.Handle(new ReportCommentCommand(comment.Id, ReportReason.Spam, "Spam link"), CancellationToken.None);

        Assert.Equal(3, comment.ReportCount);
        Assert.Equal(CommentStatus.PendingModeration, comment.Status);
        Assert.NotNull(comment.ModerationReason);
    }

    [Fact]
    public async Task Handle_WhenPreviousReportsWereDismissed_ShouldNotAutoFlagOnSingleNewReport()
    {
        var reporterId = Guid.CreateVersion7();
        var comment = new Comment
        {
            Id = Guid.CreateVersion7(),
            UserId = Guid.CreateVersion7(),
            ArticleId = Guid.CreateVersion7(),
            Content = "Bình luận đã được duyệt lại",
            Status = CommentStatus.Visible,
            ReportCount = 3
        };

        var dismissedReports = new List<CommentReport>
        {
            new() { CommentId = comment.Id, ReporterId = Guid.CreateVersion7(), Status = ReportStatus.Dismissed, Reason = ReportReason.Spam },
            new() { CommentId = comment.Id, ReporterId = Guid.CreateVersion7(), Status = ReportStatus.Dismissed, Reason = ReportReason.Spam },
            new() { CommentId = comment.Id, ReporterId = Guid.CreateVersion7(), Status = ReportStatus.Dismissed, Reason = ReportReason.Spam }
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(reporterId);

        _dbContextMock.Setup(db => db.Comments).Returns(new List<Comment> { comment }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.CommentReports).Returns(dismissedReports.BuildMockDbSet().Object);

        var handler = CreateHandler();

        await handler.Handle(new ReportCommentCommand(comment.Id, ReportReason.Spam), CancellationToken.None);

        Assert.Equal(4, comment.ReportCount);
        Assert.Equal(CommentStatus.Visible, comment.Status);
    }

    [Fact]
    public async Task Handle_WhenReportingOwnComment_ShouldThrowBadRequest()
    {
        var userId = Guid.CreateVersion7();
        var comment = new Comment { Id = Guid.CreateVersion7(), UserId = userId, ArticleId = Guid.CreateVersion7(), Content = "Tự báo cáo" };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(userId);
        _dbContextMock.Setup(db => db.Comments).Returns(new List<Comment> { comment }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new ReportCommentCommand(comment.Id, ReportReason.Spam), CancellationToken.None));

        Assert.Equal(ErrorCodes.CannotReportOwnComment, ex.ErrorCode);
    }

    [Fact]
    public async Task Handle_WhenDuplicatePendingReport_ShouldThrowConflict()
    {
        var reporterId = Guid.CreateVersion7();
        var comment = new Comment { Id = Guid.CreateVersion7(), UserId = Guid.CreateVersion7(), ArticleId = Guid.CreateVersion7(), Content = "Bình luận" };
        var existingReport = new CommentReport { CommentId = comment.Id, ReporterId = reporterId, Status = ReportStatus.Pending, Reason = ReportReason.Spam };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(reporterId);
        _dbContextMock.Setup(db => db.Comments).Returns(new List<Comment> { comment }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.CommentReports).Returns(new List<CommentReport> { existingReport }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new ReportCommentCommand(comment.Id, ReportReason.Spam), CancellationToken.None));

        Assert.Equal(ErrorCodes.CommentReportAlreadySubmitted, ex.ErrorCode);
    }
}
