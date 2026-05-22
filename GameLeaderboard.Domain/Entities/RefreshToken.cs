using GameLeaderboard.Domain.Entities;

namespace GameLeaderboard.Domain;

public class RefreshToken
{
    public int Id {get; set;}
    public string TokenHash {get; set;} = string.Empty;
    public Guid FamilyId {get; set;}
    public int UserId {get; set;}
    public User? User {get; set;}
    public DateTime ExpiresAt {get; set;}
    public DateTime? RevokedAt {get; set;}
    public bool IsActive => RevokedAt is null && DateTime.UtcNow < ExpiresAt;
}