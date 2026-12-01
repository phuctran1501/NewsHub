namespace NewsHub.Application.Tests.Features.Companies.Queries;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Companies.Queries.GetCompanyMembers;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using NewsHub.Domain.ValueObjects;
using Xunit;

public class GetCompanyMembersQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();

    private GetCompanyMembersQueryHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object);

    [Fact]
    public async Task Handle_WhenAdminQueriesAnyCompany_ShouldReturnMembersWithoutBeingOwner()
    {
        // Arrange
        var companyId = Guid.NewGuid();
        var memberUserId = Guid.NewGuid();
        var memberUser = new User
        {
            Id = memberUserId,
            Email = new Email("member@newshub.vn"),
            FullName = "Phóng Viên A",
            PasswordHash = "hash",
            PressCardNumber = "NB-2026-9999",
            Role = UserRole.Journalist,
            IsActive = true
        };

        var members = new List<CompanyMember>
        {
            new()
            {
                CompanyId = companyId,
                UserId = memberUserId,
                User = memberUser,
                Role = CompanyMemberRole.Member,
                JoinedAt = DateTimeOffset.UtcNow.AddDays(-5)
            }
        }.BuildMockDbSet();

        var articles = new List<Article>().BuildMockDbSet();

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Journalist)).Returns(false);

        _dbContextMock.Setup(db => db.CompanyMembers).Returns(members.Object);
        _dbContextMock.Setup(db => db.Articles).Returns(articles.Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new GetCompanyMembersQuery(companyId), CancellationToken.None);

        // Assert
        Assert.Single(result);
        Assert.Equal(memberUserId, result[0].UserId);
        Assert.Equal("Phóng Viên A", result[0].FullName);
        Assert.Equal(CompanyMemberRole.Member, result[0].Role);
    }

    [Fact]
    public async Task Handle_WhenReaderQueriesMembers_ShouldThrowForbiddenException()
    {
        // Arrange
        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(false);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Journalist)).Returns(false);

        var handler = CreateHandler();

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new GetCompanyMembersQuery(Guid.NewGuid()), CancellationToken.None));
        Assert.Equal(ErrorCodes.PermissionDenied, ex.ErrorCode);
    }
}
