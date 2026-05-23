namespace GameLeaderboard.Infrastructure.DTOs.Auth;

public record AuthResponse (
    string AccessToken,
    string RefreshToken,
    int ExpiresIn
);