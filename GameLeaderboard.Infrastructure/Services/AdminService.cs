using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.DTOs;
using GameLeaderboard.Infrastructure.DTOs.Admin;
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

    public async Task<PagedResult<AdminUserResponse>> GetUsersAsync(int page, int pageSize, CancellationToken ct)
    {
        var totalCount = await dbContext.Users.CountAsync(ct);

        var users = await dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new AdminUserResponse(
                u.Id,
                u.Email,
                u.Username,
                u.Role.ToString()))
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedResult<AdminUserResponse>
        {
            Items = users,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            TotalCount = totalCount
        };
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