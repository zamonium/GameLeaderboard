using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using GameLeaderboard.Infrastructure.DTOs.Auth;

namespace GameLeaderboard.IntegrationTests;

public class AuthEndpointsTests : IntegrationTestBase
{
    public AuthEndpointsTests(GameLeaderboardWebAppFactory factory) : base(factory) {}

    [Fact]
    public async Task Register_should_return_access_and_refresh_tokens()
    {
        var register = await Client.PostAsJsonAsync("/api/Auth/register",
            new RegisterRequest("test", "test@example.com", "Password1"));
        register.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await register.Content.ReadFromJsonAsync<AuthResponse>();
        body.Should().NotBeNull();
        body!.AccessToken.Should().NotBeNullOrWhiteSpace();
        body!.RefreshToken.Should().NotBeNullOrWhiteSpace();
        body!.ExpiresIn.Should().Be(60);
    }

    [Fact]
    public async Task Register_with_invalid_password_should_return_400()
    {
        var response = await Client.PostAsJsonAsync("api/Auth/register",
            new RegisterRequest("test", "test@example.com", "weak"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_should_return_access_and_refresh_tokens()
    {
        var register = await Client.PostAsJsonAsync("/api/Auth/register",
            new RegisterRequest("test", "test@example.com", "Password1"));
        register.StatusCode.Should().Be(HttpStatusCode.Created);

        var login  = await Client.PostAsJsonAsync("api/Auth/login",
            new LoginRequest("test@example.com", "Password1"));

        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await login.Content.ReadFromJsonAsync<AuthResponse>();
        body.Should().NotBeNull();
        body!.AccessToken.Should().NotBeNullOrWhiteSpace();
        body!.RefreshToken.Should().NotBeNullOrWhiteSpace();
        body!.ExpiresIn.Should().Be(60);
    }

    [Fact]
    public async Task Login_with_unknown_email_should_return_401()
    {
        var response = await Client.PostAsJsonAsync("api/Auth/login",
            new LoginRequest("nobody@example.com", "Password1"));
        
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_with_wrong_password_should_return_401()
    {
        var register = await Client.PostAsJsonAsync("api/Auth/register",
            new RegisterRequest("test", "test@example.com", "Password1"));
        register.StatusCode.Should().Be(HttpStatusCode.Created);

        var response = await Client.PostAsJsonAsync("api/Auth/login",
            new LoginRequest("test@example.com", "WrongPassword1"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_should_return_new_pair_and_invalidate_old_refresh_token()
    {
        var register = await Client.PostAsJsonAsync("api/Auth/register",
            new RegisterRequest("test", "test@example.com", "Password1"));
        register.StatusCode.Should().Be(HttpStatusCode.Created);

        var registerAuthResponse = await register.Content.ReadFromJsonAsync<AuthResponse>();
        var firstRefresh = await Client.PostAsJsonAsync("api/Auth/refresh",
            new RefreshRequest(registerAuthResponse!.RefreshToken));
        firstRefresh.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var refreshAuthResponse = await firstRefresh.Content.ReadFromJsonAsync<AuthResponse>();
        refreshAuthResponse!.AccessToken.Should().NotBe(registerAuthResponse.AccessToken);
        refreshAuthResponse.RefreshToken.Should().NotBe(registerAuthResponse.RefreshToken);

        var secondRefresh = await Client.PostAsJsonAsync("api/Auth/refresh",
            new RefreshRequest(registerAuthResponse.RefreshToken));
        secondRefresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_with_invalid_token_should_return_401()
    {
        var result = await Client.PostAsJsonAsync("api/Auth/refresh",
            new RefreshRequest("fake-token"));
        result.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_should_revoke_refresh_token()
    {
        var register = await Client.PostAsJsonAsync("api/Auth/register",
            new RegisterRequest("test", "test@example.com", "Password1"));
        register.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var registerResponse = await register.Content.ReadFromJsonAsync<AuthResponse>();
        
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", registerResponse!.AccessToken);

        var logout = await Client.PostAsJsonAsync("api/Auth/logout",
            new RefreshRequest(registerResponse!.RefreshToken));
        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var refreshAttempt = await Client.PostAsJsonAsync("api/Auth/refresh",
            new RefreshRequest(registerResponse.RefreshToken));
        refreshAttempt.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_without_authentication_should_return_401()
    {
        Client.DefaultRequestHeaders.Authorization = null;

        var logout = await Client.PostAsJsonAsync("api/Auth/logout",
            new RefreshRequest("fake-token"));
        logout.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task LogoutAll_should_revoke_all_user_refresh_tokens()
    {
        var register = await Client.PostAsJsonAsync("api/Auth/register",
            new RegisterRequest("test", "test@example.com", "Password1"));
        register.StatusCode.Should().Be(HttpStatusCode.Created);

        var registerResponse = await register.Content.ReadFromJsonAsync<AuthResponse>();

        var login = await Client.PostAsJsonAsync("api/Auth/login",
            new LoginRequest("test@example.com", "Password1"));
        
        var loginResponse = await login.Content.ReadFromJsonAsync<AuthResponse>();

        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", registerResponse!.AccessToken);

        var logoutAll = await Client.PostAsync("api/Auth/logout-all", null);
        logoutAll.StatusCode.Should().Be(HttpStatusCode.OK);
        var logoutAllResponse = await logoutAll.Content.ReadFromJsonAsync<JsonElement>();
        logoutAllResponse.GetProperty("revokedCount").GetInt32().Should().Be(2);

        var firstRefresh = await Client.PostAsJsonAsync("api/Auth/refresh",
            new RefreshRequest(registerResponse.RefreshToken));
        firstRefresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var secondRefresh = await Client.PostAsJsonAsync("api/Auth/refresh",
            new RefreshRequest(loginResponse!.RefreshToken));
        secondRefresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Reuse_detection_should_revoke_whole_token_family()
    {
        var register = await Client.PostAsJsonAsync("api/Auth/register",
            new RegisterRequest("test", "test@example.com", "Password1"));
        register.StatusCode.Should().Be(HttpStatusCode.Created);

        var registerResponse = await register.Content.ReadFromJsonAsync<AuthResponse>();

        var firstRefresh = await Client.PostAsJsonAsync("api/Auth/refresh",
            new RefreshRequest(registerResponse!.RefreshToken));
        var firstRefreshResponse = await firstRefresh.Content.ReadFromJsonAsync<AuthResponse>();

        var attackAttempt = await Client.PostAsJsonAsync("api/Auth/refresh",
            new RefreshRequest(registerResponse!.RefreshToken));
        attackAttempt.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var legitimateAttempt = await Client.PostAsJsonAsync("api/Auth/refresh",
            new RefreshRequest(firstRefreshResponse!.RefreshToken));
        legitimateAttempt.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
