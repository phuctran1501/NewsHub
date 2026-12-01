namespace NewsHub.Application.Tests.Features.Companies.Commands;

using Microsoft.Extensions.Logging;
using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Companies.Commands.RespondToJoinRequest;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class RespondToJoinRequestCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<INotificationService> _notificationServiceMock = new();
    private readonly Mock<ILogger<RespondToJoinRequestCommandHandler>> _loggerMock = new();

    private RespondToJoinRequestCommandHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object, _unitOfWorkMock.Object, _notificationServiceMock.Object, _loggerMock.Object);

    [Fact]
    public async Task Handle_WhenOwnerRejectsJoinRequest_ShouldMarkRejectedWithoutSendingApprovalNotification()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var applicantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var company = new Company
        {
            Id = companyId,
            Name = "Tòa soạn Thời Đại",
            Code = "11223344",
            TaxCode = "0101122334",
            OwnerId = ownerId,
            Status = CompanyStatus.Approved
        };
        var ownerMember = new CompanyMember { CompanyId = companyId, UserId = ownerId, Role = CompanyMemberRole.Owner };
        var joinRequest = new CompanyRequest
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            JournalistId = applicantId,
            Type = CompanyRequestType.JoinRequest,
            Status = CompanyRequestStatus.Pending
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Journalist)).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(ownerId);

        _dbContextMock.Setup(d => d.Companies).Returns(new List<Company> { company }.BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.CompanyMembers).Returns(new List<CompanyMember> { ownerMember }.BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.CompanyRequests).Returns(new List<CompanyRequest> { joinRequest }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        await handler.Handle(new RespondToJoinRequestCommand(companyId, joinRequest.Id, Approve: false), CancellationToken.None);

        // Assert
        Assert.Equal(CompanyRequestStatus.Rejected, joinRequest.Status);
        Assert.NotNull(joinRequest.RespondedAt);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _notificationServiceMock.Verify(
            n => n.SendToUserAsync(It.IsAny<Guid>(), It.IsAny<NotificationDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenApplicantAlreadyInFiveCompanies_ShouldThrowBadRequestException()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var applicantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var company = new Company
        {
            Id = companyId,
            Name = "Tòa soạn 6",
            Code = "66666666",
            TaxCode = "0106666666",
            OwnerId = ownerId,
            Status = CompanyStatus.Approved
        };
        var members = new List<CompanyMember>
        {
            new() { CompanyId = companyId, UserId = ownerId, Role = CompanyMemberRole.Owner },
            new() { CompanyId = Guid.NewGuid(), UserId = applicantId, Role = CompanyMemberRole.Member },
            new() { CompanyId = Guid.NewGuid(), UserId = applicantId, Role = CompanyMemberRole.Member },
            new() { CompanyId = Guid.NewGuid(), UserId = applicantId, Role = CompanyMemberRole.Member },
            new() { CompanyId = Guid.NewGuid(), UserId = applicantId, Role = CompanyMemberRole.Member },
            new() { CompanyId = Guid.NewGuid(), UserId = applicantId, Role = CompanyMemberRole.Member },
        };
        var joinRequest = new CompanyRequest
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            JournalistId = applicantId,
            Type = CompanyRequestType.JoinRequest,
            Status = CompanyRequestStatus.Pending
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Journalist)).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(ownerId);

        _dbContextMock.Setup(d => d.Companies).Returns(new List<Company> { company }.BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.CompanyMembers).Returns(members.BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.CompanyRequests).Returns(new List<CompanyRequest> { joinRequest }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new RespondToJoinRequestCommand(companyId, joinRequest.Id, Approve: true), CancellationToken.None));
    }
}
