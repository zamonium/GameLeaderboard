using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.DTOs;
using GameLeaderboard.Infrastructure.DTOs.Leaderboard;
using GameLeaderboard.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GameLeaderboard.Infrastructure.Services;

public class LeaderboardService : ILeaderboardService
{
    private readonly GameLeaderboardContext dbContext;
    private readonly ILogger<LeaderboardService> logger;

    public LeaderboardService(GameLeaderboardContext dbContext, ILogger<LeaderboardService> logger)
    {
        this.dbContext = dbContext;
        this.logger = logger;
    }

    public async Task<GetScoreResult> GetScoreAsync(int id, CancellationToken ct)
    {
        var score = await dbContext.Scores.FirstOrDefaultAsync(s => s.Id == id, ct);

        if(score == null)
        {
            throw new KeyNotFoundException($"No score found with id {id}");
        }

        var scoreDetails = new ScoreDetails(
            score.Id,
            score.Amount,
            score.CreatedAt
        );

        return GetScoreResult.Ok(scoreDetails);
    }

    public async Task<GetScoresResult> GetAllScoresAsync(GetScoresRequest request, CancellationToken ct)
    {
        var query = dbContext.Scores
            .AsNoTracking()
            .AsQueryable();

        int totalCount = await query.CountAsync(ct);

        query = request.SortBy?.ToLower() switch
        {
            "amount" => request.Desc ? query.OrderByDescending(s => s.Amount) : query.OrderBy(s => s.Amount),
            "createdat" => request.Desc ? query.OrderByDescending(s => s.CreatedAt) : query.OrderBy(s => s.CreatedAt),
            "username" => request.Desc ? query.OrderByDescending(s => s.User!.Username) : query.OrderBy(s => s.User!.Username),
            _ => query.OrderByDescending(s => s.Amount)
        };

        var scores = await query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(s => new ScoreSummary(s.User!.Username, s.Amount, s.CreatedAt))
            .ToListAsync(ct);

        var pagedResult = new PagedResult<ScoreSummary>
        {
            Items = scores,
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize)
        };

        return GetScoresResult.Ok(pagedResult);
    }

    public async Task<GetScoresResult> GetUserScoresAsync(string username, GetScoresRequest request, CancellationToken ct)
    {
        var query = dbContext.Scores
            .AsNoTracking()
            .Where(s => s.User!.Username == username);
        
        int totalCount = await query.CountAsync(ct);

        query = request.SortBy?.ToLower() switch
        {
            "amount" => request.Desc ? query.OrderByDescending(s => s.Amount) : query.OrderBy(s => s.Amount),
            "createdat" => request.Desc ? query.OrderByDescending(s => s.CreatedAt) : query.OrderBy(s => s.CreatedAt),
            _ => query.OrderByDescending(s => s.Amount)
        };

        var scores = await query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(s => new ScoreSummary(s.User!.Username, s.Amount, s.CreatedAt))
            .ToListAsync(ct);

        var pagedResult = new PagedResult<ScoreSummary>
        {
            Items = scores,
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize)
        };

        return GetScoresResult.Ok(pagedResult);
    }

    public async Task<SubmitScoreResult> SubmitScore(int userId, SubmitScoreRequest request, CancellationToken ct)
    {
        if(userId <= 0)
        {
            throw new ArgumentException("userId must be greater than 0", nameof(userId));
        }

        var score = new Score
        {
            UserId = userId,
            Amount = request.Amount,
            CreatedAt = request.CreatedAt
        };

        dbContext.Scores.Add(score);
        await dbContext.SaveChangesAsync(ct);

        logger.LogInformation("Score {Amount} submitted for user {UserId}", request.Amount, userId);

        ScoreDetails scoreDto = new(
            score.Id,
            score.Amount,
            score.CreatedAt
        );

        return SubmitScoreResult.Ok(scoreDto);
    }

    public async Task<DeleteScoreResult> DeleteScore(int scoreId, int callerId, CancellationToken ct)
    {
        var score = await dbContext.Scores.FindAsync(scoreId, ct);
        if(score is null)
        {
            return DeleteScoreResult.Fail("Score not found.");
        }

        dbContext.Scores.Remove(score);
        await dbContext.SaveChangesAsync(ct);

        logger.LogInformation("Score {ScoreId} deleted by {UserId}", score.Id, callerId);
        return DeleteScoreResult.Ok();
    }
}
