using GameLeaderboard.Infrastructure.DTOs.Auth;

namespace GameLeaderboard.Infrastructure.Services;

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<AuthResult> RefreshAsync(RefreshRequest request, CancellationToken ct);
}
