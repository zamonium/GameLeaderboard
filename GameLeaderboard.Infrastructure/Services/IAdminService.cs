using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.DTOs;
using GameLeaderboard.Infrastructure.DTOs.Admin;

namespace GameLeaderboard.Infrastructure.Services;

public interface IAdminService
{
    Task<PagedResult<AdminUserResponse>> GetUsersAsync(int page, int pageSize, CancellationToken ct);
    Task<AdminActionResult> ChangeUserRoleAsync(int userId, UserRole role, int callerUserId, CancellationToken ct);
}