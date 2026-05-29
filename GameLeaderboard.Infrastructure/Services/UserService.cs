using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.DTOs.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GameLeaderboard.Infrastructure.Services;

public class UserService : IUserService
{
    private readonly GameLeaderboardContext dbContext;
    private readonly ILogger<UserService> logger;

    public UserService(GameLeaderboardContext dbContext, ILogger<UserService> logger)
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

    public async Task<UpdateUserResult> UpdateProfileAsync(int userId, UpdateUserRequest request, CancellationToken ct)
    {
        var user = await dbContext.Users.FindAsync([userId], ct);
        if(user is null)
        {
            return UpdateUserResult.NotFound();
        }

        if(request.Username is not null && request.Username != user.Username)
        {
            var taken = await dbContext.Users
                .AnyAsync(u => u.Username == request.Username && u.Id != userId, ct);

            if (taken)
            {
                return UpdateUserResult.Conflict();
            }

            var oldUsername = user.Username;
            user.Username = request.Username;
            await dbContext.SaveChangesAsync(ct);

            logger.LogInformation("Username updated for {UserId} ({OldUsername} -> {NewUsername})",
                userId, oldUsername, user.Username);
        }

        return UpdateUserResult.Ok();
    }
}