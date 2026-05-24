using GameLeaderboard.Infrastructure.DTOs.Auth;

namespace GameLeaderboard.Infrastructure.Services;

public interface IRefreshTokenService
{
    Task<RefreshTokenResult> IssueAsync(int userId, CancellationToken ct);
    Task<RefreshTokenResult> RotateAsync(string incomingToken, CancellationToken ct);
    Task<bool> RevokeIfOwnedByUserAsync(string incomingToken, int userId, CancellationToken ct);
    Task<int> RevokeAllForUserAsync(int userId, CancellationToken ct);
}