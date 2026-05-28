namespace GameLeaderboard.Infrastructure.DTOs.Admin;

public class AdminActionResult
{
    public bool Success {get; private set;}
    public string? Error {get; private set;}
    public AdminActionFailure? Failure {get; private set;}

    public static AdminActionResult Ok() => new() {Success = true};
    public static AdminActionResult Fail(string error, AdminActionFailure failure) =>
        new() {Success = false, Error = error, Failure = failure};
}

public enum AdminActionFailure
{
    NotFound,
    BadRequest
}