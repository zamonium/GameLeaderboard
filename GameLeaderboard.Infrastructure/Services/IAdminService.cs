using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.DTOs;
using GameLeaderboard.Infrastructure.DTOs.Admin;
using GameLeaderboard.Infrastructure.Pagination;

namespace GameLeaderboard.Infrastructure.Services;

public interface IAdminService
{
    Task<PagedResult<AdminUserResponse>> GetUsersAsync(PaginationRequest pagination, CancellationToken ct);
    Task<AdminActionResult> ChangeUserRoleAsync(int userId, UserRole role, int callerUserId, CancellationToken ct);
}