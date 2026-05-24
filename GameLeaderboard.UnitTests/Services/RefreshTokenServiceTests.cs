using FluentAssertions;
using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.Services;
using GameLeaderboard.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace GameLeaderboard.UnitTests.Services;

public class RefreshTokenServiceTests
{
    private static IOptions<RefreshTokenSettings> Settings(int expiryDays = 7) =>
        Options.Create(new RefreshTokenSettings
        {
            ExpiryDays = expiryDays
        });

    private static FakeTimeProvider TimeAt(DateTime utc) =>
        new (new DateTimeOffset(utc, TimeSpan.Zero));

    private static async Task<User> SeedUserAsync(GameLeaderboardContext db)
    {
        var user = new User
        {
            Email = "test@example.com",
            Username = "test",
            PasswordHash = "Hash"
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return user;
    }

    [Fact]
    public async Task IssueAsync_should_return_plaintext_token_and_persist_only_hash()
    {
        await using var db = TestDbContextFactory.Create();
        var user = await SeedUserAsync(db);
        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new RefreshTokenService(
            db, Settings(), time, NullLogger<RefreshTokenService>.Instance);

        var result = await service.IssueAsync(user.Id, CancellationToken.None);

        result.Success.Should().BeTrue();
        result.Token.Should().NotBeNullOrEmpty();
        result.ExpiresAt.Should().Be(new DateTime(2026, 1, 8, 12, 0, 0));

        var persisted = db.RefreshTokens.Single();

        persisted.TokenHash.Should().NotBe(result.Token);
        persisted.TokenHash.Should().NotBeNullOrEmpty();
        persisted.RevokedAt.Should().BeNull();
        persisted.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task RotateAsync_should_revoke_old_token_and_issue_new_one_in_same_family()
    {
        await using var db = TestDbContextFactory.Create();
        var user = await SeedUserAsync(db);
        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new RefreshTokenService(
            db, Settings(), time, NullLogger<RefreshTokenService>.Instance);

        var issued = await service.IssueAsync(user.Id, CancellationToken.None);
        var originalFamilyId = issued.FamilyId;

        time.Advance(TimeSpan.FromMinutes(1));
        var rotated = await service.RotateAsync(issued.Token!, CancellationToken.None);

        rotated.Success.Should().BeTrue();
        rotated.Token.Should().NotBe(issued.Token);
        rotated.Token.Should().NotBeNullOrEmpty();
        rotated.FamilyId.Should().Be(originalFamilyId);

        var tokens = db.RefreshTokens.ToList();
        tokens.Should().HaveCount(2);
        tokens.Should().Contain(rt => rt.RevokedAt == null);
        tokens.Should().Contain(rt => rt.RevokedAt != null);
        tokens.Should().OnlyContain(rt => rt.FamilyId == originalFamilyId);
    }

    [Fact]
    public async Task RotateAsync_should_fail_when_token_is_unknown()
    {
        await using var db = TestDbContextFactory.Create();
        var time = TimeAt(new DateTime(2026, 1, 1));
        var service = new RefreshTokenService(
            db, Settings(), time, NullLogger<RefreshTokenService>.Instance);

        var result = await service.RotateAsync("fake-token", CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be("Invalid refresh token");
        db.RefreshTokens.Should().BeEmpty();
    }

    [Fact]
    public async Task RotateAsync_should_fail_when_token_is_expired()
    {
        await using var db = TestDbContextFactory.Create();
        var user = await SeedUserAsync(db);
        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new RefreshTokenService(
            db, Settings(expiryDays: 7), time, NullLogger<RefreshTokenService>.Instance);

        var issued = await service.IssueAsync(user.Id, CancellationToken.None);

        time.Advance(TimeSpan.FromDays(8));
        var result = await service.RotateAsync(issued.Token!, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be("Refresh token expired");
    }

    [Fact]
    public async Task RotateAsync_should_fail_when_token_already_revoked()
    {
        await using var db = TestDbContextFactory.Create();
        var user = await SeedUserAsync(db);
        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new RefreshTokenService(
            db, Settings(), time, NullLogger<RefreshTokenService>.Instance);

        var issued = await service.IssueAsync(user.Id, CancellationToken.None);
        await service.RotateAsync(issued.Token!, CancellationToken.None);

        var result = await service.RotateAsync(issued.Token!, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be("Invalid refresh token");
    }

    [Fact]
    public async Task RotateAsync_should_revoke_whole_famili_when_revoked_token_is_reused()
    {
        await using var db = TestDbContextFactory.Create();
        var user = await SeedUserAsync(db);
        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new RefreshTokenService(
            db, Settings(), time, NullLogger<RefreshTokenService>.Instance);

        var firstIssue = await service.IssueAsync(user.Id, CancellationToken.None);
        time.Advance(TimeSpan.FromMinutes(1));
        var firstRefresh = await service.RotateAsync(firstIssue.Token!, CancellationToken.None);
        time.Advance(TimeSpan.FromMinutes(1));
        var secondRefresh = await service.RotateAsync(firstRefresh.Token!, CancellationToken.None);

        var attackResult = await service.RotateAsync(firstRefresh.Token!, CancellationToken.None);

        attackResult.Success.Should().BeFalse();
        attackResult.Error.Should().Be("Invalid refresh token");

        var allTokensFamily = db.RefreshTokens
            .AsNoTracking()
            .Where(rt => rt.FamilyId == firstIssue.FamilyId)
            .ToList();
        allTokensFamily.Should().HaveCount(3);
        allTokensFamily.Should().OnlyContain(rt => rt.RevokedAt != null);
    }

    [Fact]
    public async Task RevokeIfOwnedByUser_should_revoke_token()
    {
        await using var db = TestDbContextFactory.Create();
        var user = await SeedUserAsync(db);
        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new RefreshTokenService(
            db, Settings(), time, NullLogger<RefreshTokenService>.Instance);

        var issued = await service.IssueAsync(user.Id, CancellationToken.None);

        time.Advance(TimeSpan.FromMinutes(1));
        var result = await service.RevokeIfOwnedByUserAsync(issued.Token!, user.Id, CancellationToken.None);

        result.Should().BeTrue();
        var token = db.RefreshTokens.Single();
        token.RevokedAt.Should().Be(new DateTime(2026, 1, 1, 12, 1, 0));
    }

    [Fact]
    public async Task RevokeIfOwnedByUser_should_fail_for_other_users_token()
    {
        await using var db = TestDbContextFactory.Create();
        var user = await SeedUserAsync(db);
        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new RefreshTokenService(
            db, Settings(), time, NullLogger<RefreshTokenService>.Instance);

        var issued = await service.IssueAsync(user.Id, CancellationToken.None);

        var result = await service.RevokeIfOwnedByUserAsync(issued.Token!, 999, CancellationToken.None);

        result.Should().BeFalse();
        db.RefreshTokens.Single().RevokedAt.Should().BeNull();
    }

    [Fact]
    public async Task RevokeAllForUserAsync_should_revoke_only_active_tokens_for_that_user()
    {
        await using var db = TestDbContextFactory.Create();
        var user1 = await SeedUserAsync(db);
        var user2 = new User{Email = "test2@example.com", Username = "test2", PasswordHash = "test"};
        db.Users.Add(user2);
        await db.SaveChangesAsync();

        var time = TimeAt(new DateTime(2026, 1, 1, 12, 0, 0));
        var service = new RefreshTokenService(
            db, Settings(), time, NullLogger<RefreshTokenService>.Instance);

        await service.IssueAsync(user1.Id, CancellationToken.None);
        await service.IssueAsync(user1.Id, CancellationToken.None);
        await service.IssueAsync(user2.Id, CancellationToken.None);

        var revoked = await service.RevokeAllForUserAsync(user1.Id, CancellationToken.None);

        revoked.Should().Be(2);
        db.RefreshTokens.Count(rt => rt.UserId == user1.Id && rt.RevokedAt != null)
            .Should().Be(2);
        db.RefreshTokens.Single(rt => rt.UserId == user2.Id).RevokedAt.Should().BeNull();
    }
}