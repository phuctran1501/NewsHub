namespace NewsHub.Application.Tests.Features.Admin.Commands;

using Microsoft.Extensions.Logging.Abstractions;
using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Admin.Commands.ApprovePressCard;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class ApprovePressCardCommandHandlerTests
{
    [Theory]
    [InlineData(false, "NB-2026-1001", ErrorCodes.PermissionDenied)]
    [InlineData(true, "NB-2026-0001", ErrorCodes.Conflict)]
    [InlineData(true, "NB-2026-1001", null)]
    public async Task Handle_ShouldApproveOnlyTheCurrentCardWithAnAdmin(
        bool isAdmin,
        string reviewedCard,
        string? expectedError)
    {
        var journalist = new User
        {
            Email = "journalist@example.com",
            FullName = "Journalist",
            PasswordHash = "hash",
            Role = UserRole.Journalist,
            PressCardNumber = "NB-2026-1001"
        };
        var dbContext = new Mock<IApplicationDbContext>();
        dbContext.Setup(db => db.Users).Returns(new[] { journalist }.BuildMockDbSet().Object);
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(user => user.IsAuthenticated).Returns(true);
        currentUser.Setup(user => user.IsInRole(UserRole.Admin)).Returns(isAdmin);
        var handler = new ApprovePressCardCommandHandler(
            dbContext.Object, currentUser.Object, NullLogger<ApprovePressCardCommandHandler>.Instance);
        var command = new ApprovePressCardCommand(journalist.Id, reviewedCard);

        if (expectedError is null)
        {
            await handler.Handle(command, CancellationToken.None);
        }
        else
        {
            var error = await Assert.ThrowsAnyAsync<AppException>(() => handler.Handle(command, CancellationToken.None));
            Assert.Equal(expectedError, error.ErrorCode);
        }

        Assert.Equal(expectedError is null, journalist.IsPressCardVerified);
        dbContext.Verify(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()),
            expectedError is null ? Times.Once() : Times.Never());
    }
}
