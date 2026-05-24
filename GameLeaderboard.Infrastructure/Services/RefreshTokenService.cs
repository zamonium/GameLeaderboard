using System.Security.Cryptography;
using System.Text;
using GameLeaderboard.Domain;
using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.DTOs.Auth;
using GameLeaderboard.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GameLeaderboard.Infrastructure.Services;

public class RefreshTokenService : IRefreshTokenService
{
    private readonly GameLeaderboardContext dbContext;
    private readonly RefreshTokenSettings settings;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<RefreshTokenService> logger;

    public RefreshTokenService(
        GameLeaderboardContext dbContext,
        IOptions<RefreshTokenSettings> settings,
        TimeProvider timeProvider,
        ILogger<RefreshTokenService> logger)
    {
        this.dbContext = dbContext;
        this.settings = settings.Value;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }

    public async Task<RefreshTokenResult> IssueAsync(int userId, CancellationToken ct)
    {
        var familyId = Guid.NewGuid();
        return await CreateAndPersistAsync(userId, familyId, ct);
    }

    public async Task<RefreshTokenResult> RotateAsync(string incomingToken, CancellationToken ct)
    {
        var incomingHash = Hash(incomingToken);

        var existing = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == incomingHash, ct);
        
        if(existing is null)
        {
            logger.LogWarning("Refresh attempt with unknown token");
            return RefreshTokenResult.Fail("Invalid refresh token");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if(existing.RevokedAt is not null)
        {
            logger.LogWarning(
                "Reuse detected for refresh token (UserId={UserId}, FamilyId={FamilyId}) " +
                "Revoking entire token family",
                existing.UserId, existing.FamilyId);

            await dbContext.RefreshTokens
                .Where(rt => rt.FamilyId == existing.FamilyId && rt.RevokedAt == null)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(rt => rt.RevokedAt, now),
                    ct
                );

            return RefreshTokenResult.Fail("Invalid refresh token");
        }

        if(existing.ExpiresAt <= now)
        {
            logger.LogWarning("Refresh attempt with expired token (UserId={UserId})", existing.UserId);
            return RefreshTokenResult.Fail("Refresh token expired");
        }

        existing.RevokedAt = now;
        await dbContext.SaveChangesAsync(ct);

        return await CreateAndPersistAsync(existing.UserId, existing.FamilyId, ct);
    }

    public async Task<bool> RevokeIfOwnedByUserAsync(string incomingToken, int userId, CancellationToken ct)
    {
        var incomingHash = Hash(incomingToken);

        var existing = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == incomingHash, ct);

        if(existing is null || existing.UserId != userId)
        {
            return false;
        }

        existing.RevokedAt = timeProvider.GetUtcNow().UtcDateTime;
        await dbContext.SaveChangesAsync(ct);

        return true;
    }

    public async Task<int> RevokeAllForUserAsync(int userId, CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        return await dbContext.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
            .ExecuteUpdateAsync(
                s => s.SetProperty(rt => rt.RevokedAt, now), 
                ct);
    }

    #region Helpers

    private async Task<RefreshTokenResult> CreateAndPersistAsync(
        int userId, Guid familyId, CancellationToken ct)
    {
        var plainText = GenerateRawToken();
        var hash = Hash(plainText);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddDays(settings.ExpiryDays);

        var refreshToken = new RefreshToken
        {
            TokenHash = hash,
            FamilyId = familyId,
            UserId = userId,
            ExpiresAt = expiresAt,
            RevokedAt = null
        };

        dbContext.RefreshTokens.Add(refreshToken);
        await dbContext.SaveChangesAsync(ct);

        return RefreshTokenResult.Ok(plainText, expiresAt, familyId);
    }

    private static string GenerateRawToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Base64UrlEncode(bytes);
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string Hash(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(bytes);
    }

    #endregion
}