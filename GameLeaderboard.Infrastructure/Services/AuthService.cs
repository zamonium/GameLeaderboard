using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.DTOs.Auth;
using GameLeaderboard.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
using GameLeaderboard.Infrastructure.Settings;
using Microsoft.Extensions.Logging;

namespace GameLeaderboard.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly GameLeaderboardContext dbContext;
    private readonly JwtSettings jwtOptions;
    private readonly IPasswordHasher<User> passwordHasher;
    private readonly IRefreshTokenService refreshTokenService;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<AuthService> logger;

    public AuthService(GameLeaderboardContext dbContext, 
        IOptions<JwtSettings> jwtOptions, 
        IPasswordHasher<User> passwordHasher,
        IRefreshTokenService refreshTokenService,
        TimeProvider timeProvider,
        ILogger<AuthService> logger)
    {
        this.dbContext = dbContext;
        this.jwtOptions = jwtOptions.Value;
        this.passwordHasher = passwordHasher;
        this.refreshTokenService = refreshTokenService;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }
    
    public async Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var exist = await dbContext.Users.AnyAsync(user => user.Email == request.Email, ct);

        if(exist)
        {
            logger.LogWarning("Registration failed for {Email} - email already in use", request.Email);
            return AuthResult.Fail("Email already in use");
        }

        var user = new User
        {
            Email = request.Email,
            Username = request.Username
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        dbContext.Users.Add(user);

        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            logger.LogWarning("Recistration race detected for {Email} - unique constraint rejected the insert",
                request.Email);
            return AuthResult.Fail("Email or username already in use");
        }

        logger.LogInformation("User {Email} registered successfully", request.Email);
        return await IssueTokenPairAsync(user, ct);
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(user => user.Email == request.Email, ct);

        if(user == null)
        {
            logger.LogWarning("Login failed for {Email} - user not found", request.Email);
            return AuthResult.Fail("Invalid credentials");
        }

        var passwordVerification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if(passwordVerification == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Login failed for {Email} - wrong password", request.Email);
            return AuthResult.Fail("Invalid credentials");
        }

        logger.LogInformation("User {Email} logged in successfully", request.Email);
        return await IssueTokenPairAsync(user, ct);
    }

    public async Task<AuthResult> RefreshAsync(RefreshRequest request, CancellationToken ct)
    {
        var rotateResult = await refreshTokenService.RotateAsync(request.RefreshToken, ct);

        if (!rotateResult.Success)
        {
            return AuthResult.Fail(rotateResult.Error ?? "Invalid refresh token");
        }

        var user = await dbContext.RefreshTokens
            .Where(rt => rt.FamilyId == rotateResult.FamilyId && rt.RevokedAt == null)
            .OrderByDescending(rt => rt.Id)
            .Select(rt => rt.User)
            .FirstAsync(ct);

        var accessToken = GenerateAccessToken(user!);
        var response = new AuthResponse(
            AccessToken: accessToken,
            RefreshToken: rotateResult.Token!,
            ExpiresIn: jwtOptions.AccessTokenMinutes * 60
        );

        return AuthResult.Ok(response);
    }

    private async Task<AuthResult> IssueTokenPairAsync(User user, CancellationToken ct)
    {
        var accessToken = GenerateAccessToken(user);
        var refreshResult = await refreshTokenService.IssueAsync(user.Id, ct);

        if (!refreshResult.Success)
        {
            logger.LogError("Failed to issue refresh token for user {UserId}", user.Id);
            return AuthResult.Fail("Authentication failed");
        }

        var response = new AuthResponse(
            AccessToken: accessToken,
            RefreshToken: refreshResult.Token!,
            ExpiresIn: jwtOptions.AccessTokenMinutes * 60
        );

        return AuthResult.Ok(response);
    }

    private string GenerateAccessToken(User user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtOptions.Secret));
        int expirationMinutes = jwtOptions.AccessTokenMinutes;

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtOptions.Issuer,
            audience: jwtOptions.Audience,
            expires: timeProvider.GetUtcNow().UtcDateTime.AddMinutes(expirationMinutes),
            claims: claims,
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
