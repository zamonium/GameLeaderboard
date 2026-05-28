using GameLeaderboard.Infrastructure.DTOs.Leaderboard;

namespace GameLeaderboard.Infrastructure.Services;

public interface ILeaderboardService
{
    Task<GetScoreResult> GetScoreAsync(int id, CancellationToken ct);
    Task<GetScoresResult> GetAllScoresAsync(GetScoresRequest request, CancellationToken ct);
    Task<GetScoresResult> GetUserScoresAsync(int userId, GetScoresRequest request, CancellationToken ct);
    Task<SubmitScoreResult> SubmitScoreAsync(int userId, SubmitScoreRequest request, CancellationToken ct);
    Task<DeleteScoreResult> DeleteScoreAsync(int scoreId, int callerId, CancellationToken ct);
}
