using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.DTOs.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameLeaderboard.IntegrationTests;

public class IntegrationTestBase : IClassFixture<GameLeaderboardWebAppFactory>, IAsyncLifetime
{
    protected readonly GameLeaderboardWebAppFactory Factory;
    protected readonly HttpClient Client;

    protected IntegrationTestBase(GameLeaderboardWebAppFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    //Reset DB state between tests
    public async Task InitializeAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameLeaderboardContext>();
        db.Scores.RemoveRange(db.Scores);
        db.Users.RemoveRange(db.Users);
        await db.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    protected async Task<HttpResponseMessage> RegisterAsync(
        string username = "test",
        string email = "test@example.com",
        string password = "Password1")
    {
        var response = await Client.PostAsJsonAsync("api/Auth/register",
            new RegisterRequest(username, email, password));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return response;
    }

    protected async Task<AuthResponse> RegisterAndGetTokenAsync(
        string username = "test",
        string email = "test@example.com",
        string password = "Password1")
    {
        var response = await RegisterAsync(username, email, password);

        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    
    protected async Task<AuthResponse> RegisterAndPromoteToAdminAsync()
    {
        await RegisterAndGetTokenAsync(
            username: "admin-test",
            email: "admin-test@example.com",
            password: "Password1"
        );

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GameLeaderboardContext>();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == "admin-test@example.com");
            user!.Role = UserRole.Admin;
            await db.SaveChangesAsync();
        }

        var loginResponse = await Client.PostAsJsonAsync("api/Auth/login",
            new LoginRequest("admin-test@example.com", "Password1"));
        return (await loginResponse.Content.ReadFromJsonAsync<AuthResponse>())!;
    }


    protected void AuthorizeClient(string accessToken)
    {
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    }
}
