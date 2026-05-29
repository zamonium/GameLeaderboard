using GameLeaderboard.Infrastructure.DTOs.Users;

namespace GameLeaderboard.Infrastructure.Services;

public interface IUserService
{
    public Task<UserProfileResult> GetProfileAsync(int userId, CancellationToken ct);
    public Task<UpdateUserResult> UpdateProfileAsync(int userId, UpdateUserRequest request, CancellationToken ct);
}