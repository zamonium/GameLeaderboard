namespace GameLeaderboard.Infrastructure.DTOs.Leaderboard;

public class DeleteScoreResult
{
    public bool Success {get; private set;}
    public string? Error {get; private set;}

    public static DeleteScoreResult Ok() => new DeleteScoreResult() {Success = true};
    public static DeleteScoreResult Fail(string error) => 
        new DeleteScoreResult() {Success = false, Error = error};
}