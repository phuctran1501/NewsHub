namespace NewsHub.Application.Tests.Integration;

using Microsoft.Extensions.Options;
using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Auth.Commands.Login;
using NewsHub.Application.Features.Auth.Commands.RefreshToken;
using NewsHub.Application.Features.Auth.Commands.Register;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Exceptions;
using NewsHub.Infrastructure.Services;
using Xunit;

/// <summary>
/// Kiểm thử tích hợp chuỗi xác thực thực tế (Register -> Login -> Refresh Rotation -> Token Reuse Attack)
/// sử dụng PasswordHasher (BCrypt/PBKDF2) và JwtTokenGenerator thật.
/// </summary>
public class AuthFlowIntegrationTests
{
    private readonly List<User> _users = [];
    private readonly List<RefreshToken> _refreshTokens = [];
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly PasswordHasher _passwordHasher = new();
    private readonly JwtTokenGenerator _jwtTokenGenerator;

    public AuthFlowIntegrationTests()
    {
        var jwtOptions = Options.Create(new JwtOptions
        {
            SecretKey = "NewsHub_Super_Secret_Integration_Test_Key_32Bytes_Minimum!",
            Issuer = "NewsHubAPI",
            Audience = "NewsHubClients",
            AccessTokenExpirationMinutes = 15,
            RefreshTokenExpirationDays = 7
        });
        _jwtTokenGenerator = new JwtTokenGenerator(jwtOptions);

        var usersSet = _users.BuildMockDbSet();
        usersSet.Setup(s => s.Add(It.IsAny<User>())).Callback<User>(_users.Add);

        var tokensSet = _refreshTokens.BuildMockDbSet();
        tokensSet.Setup(s => s.Add(It.IsAny<RefreshToken>())).Callback<RefreshToken>(rt =>
        {
            rt.User ??= _users.First(u => u.Id == rt.UserId);
            _refreshTokens.Add(rt);
        });

        _dbContextMock.Setup(d => d.Users).Returns(usersSet.Object);
        _dbContextMock.Setup(d => d.RefreshTokens).Returns(tokensSet.Object);
    }

    [Fact]
    public async Task AuthLifecycle_RegisterLoginRefreshAndTokenReuseAttack_ShouldRevokeAllActiveTokens()
    {
        // 1. Register
        var registerHandler = new RegisterCommandHandler(_dbContextMock.Object, _passwordHasher);
        var registered = await registerHandler.Handle(
            new RegisterCommand("integration@newshub.vn", "Str0ngP@ssword!", "Độc Giả Tích Hợp", "0901234567"),
            CancellationToken.None);

        Assert.Single(_users);
        Assert.Equal("integration@newshub.vn", registered.Email);
        Assert.NotEqual("Str0ngP@ssword!", _users[0].PasswordHash);

        // 2. Login
        var loginHandler = new LoginCommandHandler(_dbContextMock.Object, _passwordHasher, _jwtTokenGenerator);
        var loginResult = await loginHandler.Handle(
            new LoginCommand("integration@newshub.vn", "Str0ngP@ssword!"),
            CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(loginResult.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(loginResult.RawRefreshToken));
        Assert.Single(_refreshTokens);
        var token1Raw = loginResult.RawRefreshToken;

        // 3. Refresh Token Rotation (tạo token 2, thu hồi token 1)
        var refreshHandler = new RefreshTokenCommandHandler(_dbContextMock.Object, _jwtTokenGenerator);
        var rotatedResult = await refreshHandler.Handle(new RefreshTokenCommand(token1Raw), CancellationToken.None);

        Assert.NotEqual(token1Raw, rotatedResult.RawRefreshToken);
        Assert.Equal(2, _refreshTokens.Count);
        Assert.True(_refreshTokens[0].IsRevoked);
        Assert.False(_refreshTokens[1].IsRevoked);

        // 4. Token Reuse Attack: Kẻ tấn công dùng lại token 1 đã bị thu hồi
        var reuseException = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            refreshHandler.Handle(new RefreshTokenCommand(token1Raw), CancellationToken.None));

        Assert.Equal(ErrorCodes.TokenReuseDetected, reuseException.ErrorCode);
        // Toàn bộ refresh token đang hoạt động (kể cả token 2 hợp pháp) phải bị thu hồi ngay lập tức
        Assert.All(_refreshTokens, rt =>
        {
            Assert.True(rt.IsRevoked);
            Assert.NotNull(rt.RevokedAt);
        });
    }

    [Fact]
    public async Task AuthLifecycle_WhenAccountIsLockedAfterRegister_LoginShouldThrowForbiddenAccountLocked()
    {
        // 1. Register
        var registerHandler = new RegisterCommandHandler(_dbContextMock.Object, _passwordHasher);
        await registerHandler.Handle(
            new RegisterCommand("locked.flow@newshub.vn", "Str0ngP@ssword!", "Tài Khoản Bị Khóa", null),
            CancellationToken.None);

        // 2. Admin khóa tài khoản
        _users[0].IsActive = false;

        // 3. Login với đúng mật khẩu phải trả về Forbidden (403) kèm AUTH_ACCOUNT_LOCKED
        var loginHandler = new LoginCommandHandler(_dbContextMock.Object, _passwordHasher, _jwtTokenGenerator);
        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            loginHandler.Handle(new LoginCommand("locked.flow@newshub.vn", "Str0ngP@ssword!"), CancellationToken.None));

        Assert.Equal(ErrorCodes.AuthAccountLocked, ex.ErrorCode);
    }
}
