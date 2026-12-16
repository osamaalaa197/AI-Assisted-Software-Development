using System.Net;

namespace GeoAssets.Api.Shared.Domain;

/// <summary>One failed sign-in, counted per username and client (data-model §login_failures; TC-009).</summary>
public class LoginFailure
{
    public long Id { get; set; }
    public string UsernameNorm { get; set; } = "";
    public IPAddress ClientIp { get; set; } = IPAddress.None;
    public DateTime FailedAt { get; set; }
}
