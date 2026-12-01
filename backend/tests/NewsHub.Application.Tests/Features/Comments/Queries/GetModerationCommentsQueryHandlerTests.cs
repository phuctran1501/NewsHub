namespace NewsHub.Application.Tests.Features.Comments.Queries;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Comments.Queries.GetModerationComments;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using Xunit;

public class GetModerationCommentsQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();

    private GetModerationCommentsQueryHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object);

    [Fact]
    public async Task Handle_WhenCompanyOwner_ShouldOnlyReturnCommentsBelongingToOwnedCompanies()
    {
        var ownerId = Guid.CreateVersion7();
        var ownedCompanyId = Guid.CreateVersion7();
        var otherCompanyId = Guid.CreateVersion7();
        var reader = new User { Id = Guid.CreateVersion7(), FullName = "Độc giả", Email = "r@newshub.vn", PasswordHash = "hash" };

        var ownedArticle = new Article { Id = Guid.CreateVersion7(), CompanyId = ownedCompanyId, Title = "Bài tòa soạn A", Slug = "bai-a", ContentHtml = "<p>c</p>" };
        var otherArticle = new Article { Id = Guid.CreateVersion7(), CompanyId = otherCompanyId, Title = "Bài tòa soạn B", Slug = "bai-b", ContentHtml = "<p>c</p>" };

        var ownedFlagged = new Comment
        {
            Id = Guid.CreateVersion7(),
            ArticleId = ownedArticle.Id,
            Article = ownedArticle,
            UserId = reader.Id,
            User = reader,
            Content = "Bình luận nghi vấn A",
            Status = CommentStatus.PendingModeration,
            ReportCount = 1
        };
        var otherFlagged = new Comment
        {
            Id = Guid.CreateVersion7(),
            ArticleId = otherArticle.Id,
            Article = otherArticle,
            UserId = reader.Id,
            User = reader,
            Content = "Bình luận nghi vấn B",
            Status = CommentStatus.PendingModeration,
            ReportCount = 2
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(ownerId);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(false);

        _dbContextMock.Setup(db => db.CompanyMembers).Returns(new List<CompanyMember>
        {
            new() { CompanyId = ownedCompanyId, UserId = ownerId, Role = CompanyMemberRole.Owner }
        }.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Comments).Returns(new List<Comment> { ownedFlagged, otherFlagged }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        var result = await handler.Handle(new GetModerationCommentsQuery(1, 15), CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(ownedFlagged.Id, result.Items[0].Id);
        Assert.Equal("Bài tòa soạn A", result.Items[0].ArticleTitle);
    }

    [Fact]
    public async Task Handle_WhenCommentApprovedWithDismissedReports_ShouldNotReappearInDefaultModerationQueue()
    {
        var adminId = Guid.CreateVersion7();
        var reader = new User { Id = Guid.CreateVersion7(), FullName = "Độc giả", Email = "r@newshub.vn", PasswordHash = "hash" };
        var article = new Article { Id = Guid.CreateVersion7(), Title = "Bài A", Slug = "bai-a", ContentHtml = "<p>c</p>" };

        var approvedComment = new Comment
        {
            Id = Guid.CreateVersion7(),
            ArticleId = article.Id,
            Article = article,
            UserId = reader.Id,
            User = reader,
            Content = "Đã được duyệt hiển thị",
            Status = CommentStatus.Visible,
            ReportCount = 2,
            Reports =
            [
                new CommentReport { Status = ReportStatus.Dismissed, Reason = ReportReason.Spam }
            ]
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(adminId);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(true);
        _dbContextMock.Setup(db => db.Comments).Returns(new List<Comment> { approvedComment }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        var result = await handler.Handle(new GetModerationCommentsQuery(1, 15), CancellationToken.None);

        Assert.Empty(result.Items);
    }
}
