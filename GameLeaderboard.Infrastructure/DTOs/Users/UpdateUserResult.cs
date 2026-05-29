namespace GameLeaderboard.Infrastructure.DTOs.Users;

public class UpdateUserResult
{
    public bool Success {get; private set;}
    public string? Error {get; private set;}
    public UpdateUserFailure? Failure {get; private set;}

    public static UpdateUserResult Ok() => new() {Success = true};
    public static UpdateUserResult Conflict() =>
        new() {Success = false, Error = "Username already taken.", Failure = UpdateUserFailure.Conflict};

    public static UpdateUserResult NotFound() =>
        new() {Success = false, Error = "User not found.", Failure = UpdateUserFailure.NotFound};
}

public enum UpdateUserFailure
{
    Conflict,
    NotFound
}