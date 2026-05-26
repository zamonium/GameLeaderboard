using System.Security.Claims;
using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.DTOs.Admin;
using GameLeaderboard.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameLeaderboard.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService adminService;

    public AdminController(IAdminService adminService)
    {
        this.adminService = adminService;
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if(page < 1) page = 1;
        if(pageSize < 1 || pageSize > 100) pageSize = 20;

        var result = await adminService.GetUsersAsync(page, pageSize, ct);
        return Ok(result);
    }

    [HttpPost("users/{id:int}/role")]
    public async Task<IActionResult> ChangeUserRole(
        int id,
        [FromBody] ChangeUserRoleRequest request,
        CancellationToken ct)
    {
        var newRole = Enum.Parse<UserRole>(request.Role);
        var callerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var result = await adminService.ChangeUserRoleAsync(id, newRole, callerId, ct);

        if (!result.Success)
        {
            return result.Failure switch
            {
                AdminActionFailure.NotFound => NotFound(new {Error = result.Error}),
                _ => BadRequest(new {Error = result.Error})
            };
        }

        return NoContent();
    }
}