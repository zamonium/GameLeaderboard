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

    [Fact]
    public async Task PatchMe_update_username_successfully()
    {
        var user = await RegisterAndGetTokenAsync(username: "oldUsername");
        AuthorizeClient(user.AccessToken);

        var result = await Client.PatchAsJsonAsync("api/Users/me",
            new UpdateUserRequest("newUsername"));
        result.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var meResult = await Client.GetAsync("api/Users/me");
        var meResponse = await meResult.Content.ReadFromJsonAsync<UserProfileResponse>();
        meResponse!.Username.Should().Be("newUsername");
    }

    [Fact]
    public async Task PatchMe_with_taken_username_returns_409()
    {
        var firstUser = await RegisterAndGetTokenAsync(
            username: "first", email: "first@example.com", password: "Password1");
        AuthorizeClient(firstUser.AccessToken);

        var secondUser = await RegisterAndGetTokenAsync(
            username: "second", email: "second@example.com", password: "Password2");

        var result = await Client.PatchAsJsonAsync("api/Users/me",
            new UpdateUserRequest("second"));

        result.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task PatchMe_with_invalid_username_return_400()
    {
        var user = await RegisterAndGetTokenAsync(username: "validUsername");
        AuthorizeClient(user.AccessToken);

        var result = await Client.PatchAsJsonAsync("api/Users/me",
            new UpdateUserRequest("ab"));

        result.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PatchMe_with_same_username_is_idempotent()
    {
        var user = await RegisterAndGetTokenAsync(username: "test");
        AuthorizeClient(user.AccessToken);

        var result = await Client.PatchAsJsonAsync("api/Users/me",
            new UpdateUserRequest("test"));

        result.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var meResult = await Client.GetAsync("api/Users/me");
        var meResponse = await meResult.Content.ReadFromJsonAsync<UserProfileResponse>();
        meResponse!.Username.Should().Be("test");
    }

    [Fact]
    public async Task PatchMe_without_auth_return_401()
    {
        Client.DefaultRequestHeaders.Authorization = null;

        var result = await Client.PatchAsJsonAsync("api/Users/me",
            new UpdateUserRequest("newUsername"));
        
        result.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}