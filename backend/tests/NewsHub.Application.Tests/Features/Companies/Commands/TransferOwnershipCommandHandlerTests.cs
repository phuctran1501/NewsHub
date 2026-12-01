namespace NewsHub.Application.Tests.Features.Companies.Commands;

using Microsoft.Extensions.Logging;
using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Companies.Commands.TransferOwnership;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class TransferOwnershipCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<INotificationService> _notificationServiceMock = new();
    private readonly Mock<ILogger<TransferOwnershipCommandHandler>> _loggerMock = new();

    private TransferOwnershipCommandHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object, _unitOfWorkMock.Object, _notificationServiceMock.Object, _loggerMock.Object);

    [Fact]
    public async Task Handle_WhenOwnerTransfersToExistingMember_ShouldSwapRolesAndNotifyNewOwner()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var newOwnerId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var company = new Company
        {
            Id = companyId,
            Name = "Báo Công Nghệ",
            Code = "87654321",
            TaxCode = "0109876543",
            OwnerId = ownerId,
            Status = CompanyStatus.Approved
        };
        var ownerMember = new CompanyMember { CompanyId = companyId, UserId = ownerId, Role = CompanyMemberRole.Owner };
        var targetMember = new CompanyMember { CompanyId = companyId, UserId = newOwnerId, Role = CompanyMemberRole.Member };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Journalist)).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(ownerId);

        _dbContextMock.Setup(d => d.Companies).Returns(new List<Company> { company }.BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.CompanyMembers).Returns(new List<CompanyMember> { ownerMember, targetMember }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        await handler.Handle(new TransferOwnershipCommand(companyId, newOwnerId), CancellationToken.None);

        // Assert
        Assert.Equal(CompanyMemberRole.Member, ownerMember.Role);
        Assert.Equal(CompanyMemberRole.Owner, targetMember.Role);
        Assert.Equal(newOwnerId, company.OwnerId);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        _notificationServiceMock.Verify(
            n => n.SendToUserAsync(newOwnerId, It.IsAny<NotificationDto>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenTransferringToSelf_ShouldThrowBadRequestException()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var ownerMember = new CompanyMember { CompanyId = companyId, UserId = ownerId, Role = CompanyMemberRole.Owner };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Journalist)).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(ownerId);
        _dbContextMock.Setup(d => d.CompanyMembers).Returns(new List<CompanyMember> { ownerMember }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new TransferOwnershipCommand(companyId, ownerId), CancellationToken.None));
    }
}
