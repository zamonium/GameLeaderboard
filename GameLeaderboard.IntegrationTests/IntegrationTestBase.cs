using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.DTOs.Auth;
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

    protected void AuthorizeClient(string accessToken)
    {
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    }
}
