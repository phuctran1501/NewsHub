namespace NewsHub.Application.Tests.Features.Companies.Commands;

using Microsoft.Extensions.Logging;
using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Companies.Commands.DissolveCompany;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class DissolveCompanyCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<ILogger<DissolveCompanyCommandHandler>> _loggerMock = new();

    private DissolveCompanyCommandHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object, _unitOfWorkMock.Object, _loggerMock.Object);

    [Fact]
    public async Task Handle_WhenOwnerIsOnlyMember_ShouldDissolveCompanyAndReleaseDrafts()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var company = new Company
        {
            Id = companyId,
            Name = "Tòa soạn Giải thể",
            Code = "12345678",
            TaxCode = "0101234567",
            OwnerId = ownerId,
            Status = CompanyStatus.Approved
        };
        var ownerMember = new CompanyMember { CompanyId = companyId, UserId = ownerId, Role = CompanyMemberRole.Owner };
        var members = new List<CompanyMember> { ownerMember };
        var membersSet = members.BuildMockDbSet();
        membersSet.Setup(m => m.Remove(It.IsAny<CompanyMember>())).Callback<CompanyMember>(m => members.Remove(m));

        var draftArticle = new Article
        {
            Id = Guid.NewGuid(),
            Title = "Nháp tòa soạn",
            Slug = "nhap-toa-soan",
            ContentHtml = "<p>Draft</p>",
            AuthorId = ownerId,
            CompanyId = companyId,
            Status = ArticleStatus.Draft
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Journalist)).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(ownerId);

        _dbContextMock.Setup(d => d.Companies).Returns(new List<Company> { company }.BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.CompanyMembers).Returns(membersSet.Object);
        _dbContextMock.Setup(d => d.CompanyRequests).Returns(new List<CompanyRequest>().BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.Articles).Returns(new List<Article> { draftArticle }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        await handler.Handle(new DissolveCompanyCommand(companyId), CancellationToken.None);

        // Assert
        Assert.Empty(members);
        Assert.Equal(CompanyStatus.Rejected, company.Status);
        Assert.NotNull(company.UpdatedAt);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCompanyStillHasOtherMembers_ShouldThrowBadRequestException()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var members = new List<CompanyMember>
        {
            new() { CompanyId = companyId, UserId = ownerId, Role = CompanyMemberRole.Owner },
            new() { CompanyId = companyId, UserId = Guid.NewGuid(), Role = CompanyMemberRole.Member }
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Journalist)).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(ownerId);
        _dbContextMock.Setup(d => d.CompanyMembers).Returns(members.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new DissolveCompanyCommand(companyId), CancellationToken.None));
    }
}
