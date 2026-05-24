using FluentAssertions;
using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.DTOs.Auth;
using GameLeaderboard.Infrastructure.Services;
using GameLeaderboard.Infrastructure.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace GameLeaderboard.UnitTests.Services;

public class AuthServiceTests
{
    private static IOptions<JwtSettings> JwtOptions() =>
        Options.Create(new JwtSettings
        {
            Secret = "test_long_enough_secret_for_hs256_!!!!!!!",
            Issuer = "GameLeaderboard.Tests",
            Audience = "GameLeaderboard.Tests",
            AccessTokenMinutes = 1
        });

    private static IOptions<RefreshTokenSettings> RefreshTokenOptions() =>
        Options.Create(new RefreshTokenSettings
        {
            ExpiryDays = 7
        });

    private static FakeTimeProvider TimeAt(DateTime utc) =>
        new (new DateTimeOffset(utc, TimeSpan.Zero));

    private static IRefreshTokenService RefreshTokenService(GameLeaderboardContext db, TimeProvider timeProvider) =>
        new RefreshTokenService(db, RefreshTokenOptions(), timeProvider, NullLogger<RefreshTokenService>.Instance);
    
    [Fact]
    public async Task RegisterAsync_should_fail_when_email_already_exist()
    {
        await using var db = TestDbContextFactory.Create();
        db.Users.Add(new User {Email = "test@example.com", Username = "test", PasswordHash = "test-hash"});
        await db.SaveChangesAsync();

        var hasher = new Mock<IPasswordHasher<User>>();
        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new AuthService(
            db,
            JwtOptions(),
            hasher.Object,
            RefreshTokenService(db, time),
            time,
            NullLogger<AuthService>.Instance
        );

        var request = new RegisterRequest("newTest", "test@example.com", "Password1");
        var result = await service.RegisterAsync(request, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be("Email already in use");
    }

    [Fact]
    public async Task RegisterAsync_should_persist_user_and_hash_password()
    {
        await using var db = TestDbContextFactory.Create();

        var hasher = new Mock<IPasswordHasher<User>>();
        hasher.Setup(h => h.HashPassword(It.IsAny<User>(), "Password1"))
            .Returns("HASHED");

        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new AuthService(
            db,
            JwtOptions(),
            hasher.Object,
            RefreshTokenService(db, time),
            time,
            NullLogger<AuthService>.Instance
        );

        var request = new RegisterRequest("test", "test@example.com", "Password1");
        var result = await service.RegisterAsync(request, CancellationToken.None);

        result.Success.Should().BeTrue();
        db.Users.Should().ContainSingle(u =>
            u.Email == "test@example.com" && u.PasswordHash == "HASHED");
    }

    [Fact]
    public async Task RegisterAsync_should_return_AuthResult_on_success()
    {
        await using var db = TestDbContextFactory.Create();

        var hasher = new Mock<IPasswordHasher<User>>();
        hasher.Setup(h => h.HashPassword(It.IsAny<User>(), "Password1"))
            .Returns("HASHED");

        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new AuthService(
            db,
            JwtOptions(),
            hasher.Object,
            RefreshTokenService(db, time),
            time,
            NullLogger<AuthService>.Instance
        );

        var request = new RegisterRequest("test", "test@example.com", "Password1");
        var result = await service.RegisterAsync(request, CancellationToken.None);

        result.Success.Should().BeTrue();
        result.Response.Should().NotBeNull();
        result.Response.AccessToken.Should().NotBeNullOrWhiteSpace();
        result.Response.RefreshToken.Should().NotBeNullOrWhiteSpace();
        result.Response.ExpiresIn.Should().Be(JwtOptions().Value.AccessTokenMinutes * 60);
    }

    [Fact]
    public async Task LoginAsync_should_fail_when_user_not_found()
    {
        await using var db = TestDbContextFactory.Create();

        var hasher = new Mock<IPasswordHasher<User>>();
        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new AuthService(
            db,
            JwtOptions(),
            hasher.Object,
            RefreshTokenService(db, time),
            time,
            NullLogger<AuthService>.Instance
        );

        var request = new LoginRequest("test@example.com", "Password1");
        var result = await service.LoginAsync(request, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be("Invalid credentials");
    }

    [Fact]
    public async Task LoginAsync_should_fail_when_password_is_invalid()
    {
        await using var db = TestDbContextFactory.Create();
        db.Users.Add(new User
        {
            Email = "test@example.com",
            Username = "test",
            PasswordHash = "HASHED"
        });
        await db.SaveChangesAsync();

        var hasher = new Mock<IPasswordHasher<User>>();
        hasher.Setup(h => h.VerifyHashedPassword(It.IsAny<User>(), "HASHED", "WrongPassword1"))
            .Returns(PasswordVerificationResult.Failed);

        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new AuthService(
            db,
            JwtOptions(),
            hasher.Object,
            RefreshTokenService(db, time),
            time,
            NullLogger<AuthService>.Instance
        );

        var request = new LoginRequest("test@example.com", "WrongPassword1");
        var result = await service.LoginAsync(request, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be("Invalid credentials");
    }

    [Fact]
    public async Task LoginAsync_should_return_AuthResult_on_success()
    {
        await using var db = TestDbContextFactory.Create();
        db.Users.Add(new User
        {
            Email = "test@example.com",
            Username = "test",
            PasswordHash = "HASHED"
        });
        await db.SaveChangesAsync();

        var hasher = new Mock<IPasswordHasher<User>>();
        hasher.Setup(h => h.VerifyHashedPassword(It.IsAny<User>(), "HASHED", "Password1"))
            .Returns(PasswordVerificationResult.Success);

        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new AuthService(
            db,
            JwtOptions(),
            hasher.Object,
            RefreshTokenService(db, time),
            time,
            NullLogger<AuthService>.Instance
        );

        var request = new LoginRequest("test@example.com", "Password1");
        var result = await service.LoginAsync(request, CancellationToken.None);

        result.Success.Should().BeTrue();
        result.Response.Should().NotBeNull();
        result.Response.AccessToken.Should().NotBeNullOrWhiteSpace();
        result.Response.RefreshToken.Should().NotBeNullOrWhiteSpace();
        result.Response.ExpiresIn.Should().Be(JwtOptions().Value.AccessTokenMinutes * 60);
    }

    [Fact]
    public async Task RefreshAsync_should_fail_when_refresh_token_is_invalid()
    {
        await using var db = TestDbContextFactory.Create();

        var hasher = new Mock<IPasswordHasher<User>>();
        hasher.Setup(h => h.HashPassword(It.IsAny<User>(), "Password1"))
            .Returns("HASHED");

        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new AuthService(
            db,
            JwtOptions(),
            hasher.Object,
            RefreshTokenService(db, time),
            time,
            NullLogger<AuthService>.Instance
        );

        var registerRequest = new RegisterRequest("test", "test@example.com", "Password1");
        var registerResult = await service.RegisterAsync(registerRequest, CancellationToken.None);

        var refreshRequest = new RefreshRequest("fake-token");
        var refreshResponse = await service.RefreshAsync(refreshRequest, CancellationToken.None);

        refreshResponse.Success.Should().BeFalse();
        refreshResponse.Error.Should().Be("Invalid refresh token");
    }

    [Fact]
    public async Task RefreshAsync_should_fail_when_refresh_token_is_revoked()
    {
        await using var db = TestDbContextFactory.Create();

        var hasher = new Mock<IPasswordHasher<User>>();
        hasher.Setup(h => h.HashPassword(It.IsAny<User>(), "Password1"))
            .Returns("HASHED");

        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new AuthService(
            db, 
            JwtOptions(),
            hasher.Object,
            RefreshTokenService(db, time),
            time,
            NullLogger<AuthService>.Instance
        );

        var registerRequest = new RegisterRequest("test", "test@example.com", "Password1");
        var registerResult = await service.RegisterAsync(registerRequest, CancellationToken.None);

        var refreshRequest = new RefreshRequest(registerResult.Response!.RefreshToken);
        var firstRefreshResult = await service.RefreshAsync(refreshRequest, CancellationToken.None);
        var secondRefreshResult = await service.RefreshAsync(refreshRequest, CancellationToken.None);

        secondRefreshResult.Success.Should().BeFalse();
        secondRefreshResult.Error.Should().Be("Invalid refresh token");
    }

    [Fact]
    public async Task RefreshAsync_should_fail_when_refresh_token_is_expired()
    {
        await using var db = TestDbContextFactory.Create();

        var hasher = new Mock<IPasswordHasher<User>>();
        hasher.Setup(h => h.HashPassword(It.IsAny<User>(), "Password1"))
            .Returns("HASHED");

        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new AuthService(
            db,
            JwtOptions(),
            hasher.Object,
            RefreshTokenService(db, time),
            time,
            NullLogger<AuthService>.Instance
        );

        var registerRequest = new RegisterRequest("test", "test@example.com", "Password1");
        var registerResult = await service.RegisterAsync(registerRequest, CancellationToken.None);

        time.Advance(TimeSpan.FromDays(8));
        
        var refreshRequest = new RefreshRequest(registerResult.Response!.RefreshToken);
        var refreshResult = await service.RefreshAsync(refreshRequest, CancellationToken.None);

        refreshResult.Success.Should().BeFalse();
        refreshResult.Error.Should().Be("Refresh token expired");
    }

    [Fact]
    public async Task RefreshAsync_should_return_AuthResult_on_success()
    {
        await using var db = TestDbContextFactory.Create();

        var hasher = new Mock<IPasswordHasher<User>>();
        hasher.Setup(h => h.HashPassword(It.IsAny<User>(), "Password1"))
            .Returns("HASHED");

        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new AuthService(
            db,
            JwtOptions(),
            hasher.Object,
            RefreshTokenService(db, time),
            time,
            NullLogger<AuthService>.Instance
        );

        var registerRequest = new RegisterRequest("test", "test@example.com", "Password1");
        var registerResult = await service.RegisterAsync(registerRequest, CancellationToken.None);
        var originalRefreshToken = registerResult.Response!.RefreshToken;

        var refreshRequest = new RefreshRequest(registerResult.Response!.RefreshToken);
        var refreshResult = await service.RefreshAsync(refreshRequest, CancellationToken.None);

        refreshResult.Success.Should().BeTrue();
        refreshResult.Response.Should().NotBeNull();
        refreshResult.Response.AccessToken.Should().NotBeNullOrWhiteSpace();
        refreshResult.Response.RefreshToken.Should().NotBeNullOrWhiteSpace();
        refreshResult.Response.RefreshToken.Should().NotBe(originalRefreshToken);
        refreshResult.Response.ExpiresIn.Should().Be(JwtOptions().Value.AccessTokenMinutes * 60);
    }
}
