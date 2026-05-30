using System.Security.Claims;
using GameLeaderboard.Api.Extensions;
using GameLeaderboard.Infrastructure.DTOs.Auth;
using GameLeaderboard.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GameLeaderboard.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly IAuthService authService;
    private readonly IRefreshTokenService refreshTokenService;

    public AuthController(IAuthService authService, IRefreshTokenService refreshTokenService)
    {
        this.authService = authService;
        this.refreshTokenService = refreshTokenService;
    }

    [HttpPost("register")]
    [EnableRateLimiting(RateLimitingExtensions.AuthPolicy)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var result = await authService.RegisterAsync(request, ct);
        if (!result.Success)
        {
            return Conflict(result.Error);
        }
        
        return Created(string.Empty, result.Response);
    }

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitingExtensions.AuthPolicy)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request, ct);
        if (!result.Success)
        {
            return Unauthorized(result.Error);
        }

        return Ok(result.Response);
    }

    [HttpPost("refresh")]
    [EnableRateLimiting(RateLimitingExtensions.AuthPolicy)]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var result = await authService.RefreshAsync(request, ct);
        if (!result.Success)
        {
            return Unauthorized(result.Error);
        }

        return Ok(result.Response);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var userId = TryGetCurrentUserId();
        if(userId is null)
        {
            return Unauthorized("User identity could not be resolved");
        }

        await refreshTokenService.RevokeIfOwnedByUserAsync(request.RefreshToken, userId.Value, ct);

        return NoContent();
    }

    [HttpPost("logout-all")]
    [Authorize]
    public async Task<IActionResult> LogoutAll(CancellationToken ct)
    {
        var userId = TryGetCurrentUserId();
        if(userId is null)
        {
            return Unauthorized("User identity could not be resolved");
        }

        var count = await refreshTokenService.RevokeAllForUserAsync(userId.Value, ct);
        return Ok(new {revokedCount = count});
    }
    
    private int? TryGetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        if(claim == null || !int.TryParse(claim.Value, out var id))
        {
            return null;
        }
        return id;
    }
}
