using FluentAssertions;
using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace GameLeaderboard.UnitTests.Services;

public class AdminServiceTests
{
    [Fact]
    public async Task ChangeUserRoleAsync_should_promote_user_to_admin()
    {
        await using var db = TestDbContextFactory.Create();

        var user = new User
        {
            Email = "test@example.com", Username = "test", PasswordHash = "hash", Role = UserRole.User
        };

        var admin = new User
        {
            Email = "admin@example.com", Username = "admin", PasswordHash = "hash", Role = UserRole.Admin
        };
        db.Users.AddRange(user, admin);
        await db.SaveChangesAsync();

        var service = new AdminService(db, NullLogger<AdminService>.Instance);

        var result = await service.ChangeUserRoleAsync(user.Id, UserRole.Admin, admin.Id, CancellationToken.None);

        result.Success.Should().BeTrue();
        var refreshed = await db.Users.FindAsync(user.Id);
        refreshed!.Role.Should().Be(UserRole.Admin);
    }

    [Fact]
    public async Task ChangeUserRoleAsync_should_prevent_self_demotion()
    {
        await using var db = TestDbContextFactory.Create();

        var admin = new User
        {
            Email = "admin@example.com", Username = "admin", PasswordHash = "hash", Role = UserRole.Admin
        };
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        var service = new AdminService(db, NullLogger<AdminService>.Instance);

        var result = await service.ChangeUserRoleAsync(admin.Id, UserRole.User, admin.Id, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be("Admins cannot change their own role.");

        var refreshed = await db.Users.FindAsync(admin.Id);
        refreshed!.Role.Should().Be(UserRole.Admin);
    }
}