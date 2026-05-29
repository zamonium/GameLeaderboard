using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.DTOs.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GameLeaderboard.Infrastructure.Services;

public class UserService : IUserService
{
    private readonly GameLeaderboardContext dbContext;
    private readonly ILogger logger;

    public UserService(GameLeaderboardContext dbContext, ILogger logger)
    {
        this.dbContext = dbContext;
        this.logger = logger;
    }

    public async Task<UserProfileResult> GetProfileAsync(int userId, CancellationToken ct)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserProfileResponse(
                u.Id,
                u.Username,
                u.Email,
                u.Role.ToString()
            ))
            .FirstOrDefaultAsync(ct);

        if(user is null)
        {
            return UserProfileResult.Fail("User not found.");
        }

        return UserProfileResult.Ok(user);
    }
}