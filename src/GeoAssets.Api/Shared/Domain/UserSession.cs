namespace GeoAssets.Api.Shared.Domain;

/// <summary>A server-side sign-in session (data-model §user_sessions; ADR-007 v2.2).</summary>
public class UserSession
{
    public Guid Id { get; set; }
    /// <summary>Serialised authentication ticket, protected with Data Protection.</summary>
    public byte[] Ticket { get; set; } = [];
    public int UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}
