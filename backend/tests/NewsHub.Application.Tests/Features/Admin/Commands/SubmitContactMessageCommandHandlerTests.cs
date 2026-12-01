namespace NewsHub.Application.Tests.Features.Admin.Commands;

using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Admin.Commands.SubmitContactMessage;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using Xunit;

public class SubmitContactMessageCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();

    [Fact]
    public async Task Handle_WhenAuthenticatedUserSubmitsContact_ShouldAttachUserIdentityAndSave()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = "reader@newshub.vn",
            PasswordHash = "h",
            FullName = "Độc giả Nguyễn A"
        };
        var contacts = new List<ContactMessage>();
        var contactsSet = contacts.BuildMockDbSet();
        contactsSet.Setup(s => s.Add(It.IsAny<ContactMessage>())).Callback<ContactMessage>(contacts.Add);

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.Setup(u => u.Id).Returns(userId);
        _dbContextMock.Setup(d => d.Users).Returns(new List<User> { user }.BuildMockDbSet().Object);
        _dbContextMock.Setup(d => d.ContactMessages).Returns(contactsSet.Object);

        var handler = new SubmitContactMessageCommandHandler(_dbContextMock.Object, _currentUserMock.Object);

        // Act
        var result = await handler.Handle(
            new SubmitContactMessageCommand("Hỗ trợ kỹ thuật", "Lỗi hiển thị bài viết", "Chi tiết sự cố gặp phải trên trình duyệt."),
            CancellationToken.None);

        // Assert
        Assert.Single(contacts);
        Assert.Equal(userId, result.UserId);
        Assert.Equal("Độc giả Nguyễn A", result.SenderName);
        Assert.Equal("reader@newshub.vn", result.SenderEmail);
        Assert.Equal(ContactMessageStatus.Pending, contacts[0].Status);
        _dbContextMock.Verify(d => d.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAnonymousUserSubmitsContactWithEmail_ShouldUseProvidedContactEmail()
    {
        // Arrange
        var contacts = new List<ContactMessage>();
        var contactsSet = contacts.BuildMockDbSet();
        contactsSet.Setup(s => s.Add(It.IsAny<ContactMessage>())).Callback<ContactMessage>(contacts.Add);

        _currentUserMock.Setup(u => u.IsAuthenticated).Returns(false);
        _dbContextMock.Setup(d => d.ContactMessages).Returns(contactsSet.Object);

        var handler = new SubmitContactMessageCommandHandler(_dbContextMock.Object, _currentUserMock.Object);

        // Act
        var result = await handler.Handle(
            new SubmitContactMessageCommand("Tài khoản bị khóa", "Khiếu nại mở khóa", "Vui lòng kiểm tra giúp tài khoản của tôi.", "locked@newshub.vn"),
            CancellationToken.None);

        // Assert
        Assert.Null(result.UserId);
        Assert.Equal("locked@newshub.vn", result.SenderEmail);
        Assert.Single(contacts);
    }
}
