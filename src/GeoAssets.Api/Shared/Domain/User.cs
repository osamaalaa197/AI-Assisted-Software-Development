namespace GeoAssets.Api.Shared.Domain;

/// <summary>A person who signs in (data-model §users; FR-02, FR-04, FR-05, FR-08).</summary>
public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    /// <summary>Compared case-insensitively by the database (citext, C-02).</summary>
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = UserRoles.Viewer;
    public bool IsActive { get; set; } = true;
    /// <summary>New value on role change, (de)activation and password set (FR-08).</summary>
    public Guid SecurityStamp { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; }
}

/// <summary>The two roles of FR-02, as stored in <c>users.role</c>.</summary>
public static class UserRoles
{
    public const string Admin = "ADMIN";
    public const string Viewer = "VIEWER";
}
