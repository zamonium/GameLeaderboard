namespace GameLeaderboard.Infrastructure.DTOs.Auth;

public class RefreshTokenResult
{
    public bool Success {get; private set;}
    public string? Token {get; private set;}
    public DateTime? ExpiresAt {get; private set;}
    public Guid? FamilyId {get; private set;}
    public string? Error {get; private set;}

    public static RefreshTokenResult Ok(string token, DateTime expiresAt, Guid familyId) 
        => new RefreshTokenResult {Success = true, Token = token, ExpiresAt = expiresAt, FamilyId = familyId};

    public static RefreshTokenResult Fail(string error)
        => new RefreshTokenResult {Success = false, Error = error};
}