namespace GameLeaderboard.Infrastructure.DTOs.Users;

public class UserProfileResult
{
    public bool Success {get; private set;}
    public UserProfileResponse? Response {get; private set;}
    public string? Error {get; private set;}

    public static UserProfileResult Ok(UserProfileResponse response) => new() {Success = true, Response = response};
    public static UserProfileResult Fail(string error) => new() {Success = false, Error = error};
}