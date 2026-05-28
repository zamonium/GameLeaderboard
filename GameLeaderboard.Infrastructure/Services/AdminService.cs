using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.DTOs;
using GameLeaderboard.Infrastructure.DTOs.Admin;
using GameLeaderboard.Infrastructure.Pagination;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GameLeaderboard.Infrastructure.Services;

public class AdminService : IAdminService
{
    private readonly GameLeaderboardContext dbContext;
    private readonly ILogger<IAdminService> logger;

    public AdminService(GameLeaderboardContext dbContext, ILogger<IAdminService> logger)
    {
        this.dbContext = dbContext;
        this.logger = logger;
    }

    public async Task<PagedResult<AdminUserResponse>> GetUsersAsync(PaginationRequest pagination, CancellationToken ct)
    {
        return await dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => new AdminUserResponse(
                u.Id,
                u.Email,
                u.Username,
                u.Role.ToString()))
            .ToPagedResponseAsync(pagination.Page, pagination.PageSize, ct);
    }

    public async Task<AdminActionResult> ChangeUserRoleAsync(int userId, UserRole role, int callerUserId, CancellationToken ct)
    {
        if(userId == callerUserId)
        {
            return AdminActionResult.Fail("Admins cannot change their own role.", AdminActionFailure.BadRequest);
        }

        //check user id exist
        var user = await dbContext.Users.FindAsync([userId], ct);
        if(user is null)
        {
            return AdminActionResult.Fail("User not found.", AdminActionFailure.NotFound);
        }

        if(user.Role == role)
        {
            return AdminActionResult.Ok();
        }

        var previousRole = user.Role;
        user.Role = role;
        await dbContext.SaveChangesAsync(ct);

        logger.LogInformation("User {UserId} role changed from {Previous} to {New} by admin {CallerId}",
            userId, previousRole, role, callerUserId);
        
        return AdminActionResult.Ok();
    }
}