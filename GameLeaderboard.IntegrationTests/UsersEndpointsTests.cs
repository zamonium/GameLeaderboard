using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using GameLeaderboard.Infrastructure.DTOs.Users;

namespace GameLeaderboard.IntegrationTests;

public class UsersEndpointsTests : IntegrationTestBase
{
    public UsersEndpointsTests(GameLeaderboardWebAppFactory factory) : base(factory) {}

    [Fact]
    public async Task GetMe_return_current_user_info()
    {
        var user = await RegisterAndGetTokenAsync(
            username: "meuser", email: "meuser@example.com");
        AuthorizeClient(user.AccessToken);

        var response = await Client.GetAsync("api/Users/me");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var profile = await response.Content.ReadFromJsonAsync<UserProfileResponse>();
        profile.Should().NotBeNull();
        profile.Username.Should().Be("meuser");
        profile.Email.Should().Be("meuser@example.com");
        profile.Role.Should().Be("User");
    }

    [Fact]
    public async Task GetMe_without_auth_return_401()
    {
        Client.DefaultRequestHeaders.Authorization = null;

        var response = await Client.GetAsync("api/Users/me");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}