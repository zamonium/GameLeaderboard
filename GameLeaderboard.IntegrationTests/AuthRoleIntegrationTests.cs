using System.IdentityModel.Tokens.Jwt;
using FluentAssertions;

namespace GameLeaderboard.IntegrationTests;

public class AuthRoleIntegrationTests : IntegrationTestBase
{
    public AuthRoleIntegrationTests(GameLeaderboardWebAppFactory factory) : base(factory) {}

    [Fact]
    public async Task Register_should_issue_token_with_user_role_claim()
    {
        var register = await RegisterAndGetTokenAsync();
        var roleClaim = ReadRoleFromToken(register.AccessToken);

        roleClaim.Should().Be("User");
    }

    private static string? ReadRoleFromToken(string accessToken)
    {
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(accessToken);
        return jwt.Claims
            .FirstOrDefault(c => 
            c.Type == "role" ||
            c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/role")
            ?.Value;
    }
}