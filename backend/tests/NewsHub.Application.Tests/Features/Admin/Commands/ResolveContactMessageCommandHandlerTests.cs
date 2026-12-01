namespace NewsHub.Application.Tests.Features.Admin.Commands;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Admin.Commands.ResolveContactMessage;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class ResolveContactMessageCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<INotificationService> _notificationServiceMock = new();

    private ResolveContactMessageCommandHandler CreateHandler() =>
        new(_dbContextMock.Object, _currentUserMock.Object, _notificationServiceMock.Object);

    [Fact]
    public async Task Handle_WhenAdminResolvesPendingContactWithUserId_ShouldMarkResolvedAndNotifyUser()
    {
        // Arrange
        var adminId = Guid.NewGuid();
        var senderUserId = Guid.NewGuid();
        var contact = new ContactMessage
        {
            Id = Guid.NewGuid(),
            UserId = senderUserId,
            SenderName = "Độc giả A",
            SenderEmail = "a@newshub.vn",
            Topic = "Góp ý",
            Subject = "Đề xuất tính năng",
            Message = "Nội dung góp ý chi tiết",
            Status = ContactMessageStatus.Pending
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(adminId);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(true);
        _dbContextMock.Setup(d => d.ContactMessages).Returns(new List<ContactMessage> { contact }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(new ResolveContactMessageCommand(contact.Id, "Cảm ơn bạn đã góp ý!"), CancellationToken.None);

        // Assert
        Assert.Equal(ContactMessageStatus.Resolved, result.Status);
        Assert.Equal(ContactMessageStatus.Resolved, contact.Status);
        Assert.Equal(adminId, contact.ResolvedBy);
        _dbContextMock.Verify(d => d.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _notificationServiceMock.Verify(
            n => n.SendToUserAsync(senderUserId, It.Is<NotificationDto>(dto => dto.Type == NotificationType.SystemBroadcast), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAlreadyResolved_ShouldNotSendDuplicateNotification()
    {
        // Arrange
        var adminId = Guid.NewGuid();
        var contact = new ContactMessage
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            SenderName = "Độc giả B",
            SenderEmail = "b@newshub.vn",
            Topic = "Góp ý",
            Subject = "Đã xử lý",
            Message = "Nội dung",
            Status = ContactMessageStatus.Resolved,
            ResolvedAt = DateTimeOffset.UtcNow.AddHours(-1),
            ResolvedBy = adminId
        };

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(adminId);
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(true);
        _dbContextMock.Setup(d => d.ContactMessages).Returns(new List<ContactMessage> { contact }.BuildMockDbSet().Object);

        var handler = CreateHandler();

        // Act
        await handler.Handle(new ResolveContactMessageCommand(contact.Id, "Ghi chú cập nhật"), CancellationToken.None);

        // Assert
        _notificationServiceMock.Verify(
            n => n.SendToUserAsync(It.IsAny<Guid>(), It.IsAny<NotificationDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenNonAdminAttemptsResolve_ShouldThrowForbiddenException()
    {
        // Arrange
        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(Guid.NewGuid());
        _currentUserMock.Setup(u => u.IsInRole(UserRole.Admin)).Returns(false);

        var handler = CreateHandler();

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new ResolveContactMessageCommand(Guid.NewGuid(), "Note"), CancellationToken.None));
    }
}
