using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.DTOs.Admin;
using GameLeaderboard.Infrastructure.DTOs.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameLeaderboard.IntegrationTests;

public class AdminEndpointsTests : IntegrationTestBase
{
    public AdminEndpointsTests(GameLeaderboardWebAppFactory factory) : base(factory) {}

    [Fact]
    public async Task GetUsers_without_auth_should_return_401()
    {
        var response = await Client.GetAsync("api/Admin/users");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetUsers_as_regular_user_should_return_403()
    {
        var tokens = await RegisterAndGetTokenAsync();
        AuthorizeClient(tokens.AccessToken);

        var response = await Client.GetAsync("api/Admin/users");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetUsers_as_admin_should_return_user_list()
    {
        var adminTokens = await RegisterAndPromoteToAdminAsync();
        AuthorizeClient(adminTokens.AccessToken);

        var response = await Client.GetAsync("api/Admin/users");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ChangeUserRole_should_promote_user()
    {
        var adminTokens = await RegisterAndPromoteToAdminAsync();
        AuthorizeClient(adminTokens.AccessToken);

        await RegisterAndGetTokenAsync(username: "target", email: "target@example.com");
        var targetId = await GetUserIdByEmail("target@example.com");

        var response = await Client.PostAsJsonAsync($"api/Admin/users/{targetId}/role",
            new ChangeUserRoleRequest(UserRole.Admin.ToString()));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ChangeUserRole_cannot_change_own_role()
    {
        var adminTokens = await RegisterAndPromoteToAdminAsync();
        var adminUserId = await GetUserIdByEmail("admin-test@example.com");
        AuthorizeClient(adminTokens.AccessToken);

        var response = await Client.PostAsJsonAsync($"api/Admin/users/{adminUserId}/role",
            new ChangeUserRoleRequest(UserRole.User.ToString()));
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #region Helpers

    private async Task<AuthResponse> RegisterAndPromoteToAdminAsync()
    {
        await RegisterAndGetTokenAsync(
            username: "admin-test",
            email: "admin-test@example.com",
            password: "Password1"
        );

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GameLeaderboardContext>();
            var user = await db.Users.FirstAsync(u => u.Email == "admin-test@example.com");
            user.Role = Domain.Entities.UserRole.Admin;
            await db.SaveChangesAsync();
        }

        var loginResponse = await Client.PostAsJsonAsync("api/Auth/login",
            new LoginRequest("admin-test@example.com", "Password1"));
        return (await loginResponse.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private async Task<int> GetUserIdByEmail(string email)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameLeaderboardContext>();
        return (await db.Users.FirstAsync(u => u.Email == email)).Id;
    }

    #endregion
}