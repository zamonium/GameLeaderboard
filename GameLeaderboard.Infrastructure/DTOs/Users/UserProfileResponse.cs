namespace GameLeaderboard.Infrastructure.DTOs.Users;

public record UserProfileResponse(
    int Id,
    string Username,
    string Email,
    string Role
);