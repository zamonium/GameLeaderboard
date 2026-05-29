using System.Security.Claims;
using GameLeaderboard.Infrastructure.DTOs.Users;
using GameLeaderboard.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameLeaderboard.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UsersController : ControllerBase
{
    private readonly IUserService userService;
    
    public UsersController(IUserService userService)
    {
        this.userService = userService;        
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetMe(CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var result = await userService.GetProfileAsync(userId, ct);
        if (!result.Success)
        {
            return NotFound(result.Error);
        }

        return Ok(result.Response);
    }

    [HttpPatch("me")]
    [Authorize]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateUserRequest request, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        
        var result = await userService.UpdateProfileAsync(userId, request, ct);
        if (!result.Success)
        {
            return result.Failure switch
            {
                UpdateUserFailure.Conflict => Conflict(new {error = result.Error}),
                UpdateUserFailure.NotFound => NotFound(new {error = result.Error}),
                _ => BadRequest(new {error = result.Error})
            };
        }

        return NoContent();
    }
}