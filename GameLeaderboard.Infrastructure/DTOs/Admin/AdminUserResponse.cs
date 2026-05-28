namespace GameLeaderboard.Infrastructure.DTOs.Admin;

public record AdminUserResponse(
    int Id,
    string Email,
    string Username,
    string Role
);