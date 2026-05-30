using System.Security.Claims;
using GameLeaderboard.Api.Extensions;
using GameLeaderboard.Infrastructure.DTOs.Leaderboard;
using GameLeaderboard.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GameLeaderboard.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class LeaderboardController : ControllerBase
    {
        private readonly ILeaderboardService leaderboardService;

        const string GetScoreEndpointName = "GetScore";

        public LeaderboardController(ILeaderboardService leaderboardService)
        {
            this.leaderboardService = leaderboardService;
        }

        [HttpGet("scores/{id}", Name = GetScoreEndpointName)]
        [AllowAnonymous]
        public async Task<IActionResult> GetScore([FromRoute] int id, CancellationToken ct)
        {
            var result = await leaderboardService.GetScoreAsync(id, ct);
            return Ok(result.Score);
        }

        [HttpGet("scores")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllScores([FromQuery] GetScoresRequest request, CancellationToken ct)
        {
            var result = await leaderboardService.GetAllScoresAsync(request, ct);
            if (!result.Success)
            {
                return BadRequest(result.Error);
            }
            return Ok(result.Data);
        }

        [HttpGet("scores/mine")]
        public async Task<IActionResult> GetUserScores([FromQuery] GetScoresRequest request, CancellationToken ct)
        {
            var userId = TryGetCurrentUserId();
            if(userId == null)
            {
                return Unauthorized();    
            }

            var result = await leaderboardService.GetUserScoresAsync(userId.Value, request, ct);
            if (!result.Success)
            {
                return BadRequest(result.Error);
            }

            return Ok(result.Data);
        }

        [HttpPost("scores")]
        [EnableRateLimiting(RateLimitingExtensions.SubmitScorePolicy)]
        public async Task<IActionResult> SubmitScore([FromBody] SubmitScoreRequest request, CancellationToken ct)
        {
            var userId = TryGetCurrentUserId();
            if(userId is null)
            {
                return Unauthorized("User identity could not be resolved");
            }

            var result = await leaderboardService.SubmitScoreAsync(userId.Value, request, ct);
            return CreatedAtAction(
                GetScoreEndpointName, 
                new {Id = result.Score!.Id}, 
                result.Score
            );
        }

        [HttpDelete("scores/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteScore(int id, CancellationToken ct)
        {
            var callerId = TryGetCurrentUserId();
            if(callerId is null)
            {
                return Unauthorized("User identity could not be resolved");
            }

            var result = await leaderboardService.DeleteScoreAsync(id, callerId.Value, ct);
            if (!result.Success)
            {
                return NotFound(result.Error);
            }

            return NoContent();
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
}
