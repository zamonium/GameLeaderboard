namespace GameLeaderboard.Infrastructure.DTOs.Auth;

public class AuthResult
{
    public bool Success {get; private set;}
    public AuthResponse? Response {get; private set;}
    public string? Error {get; private set;}

    public static AuthResult Ok(AuthResponse response) => 
        new() {Success = true, Response = response};
    public static AuthResult Fail(string error) => new() {Success = false, Error = error};
}
