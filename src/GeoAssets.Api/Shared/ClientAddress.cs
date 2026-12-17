using System.Net;

namespace GeoAssets.Api.Shared;

/// <summary>
/// "Client" of ADR-007 RV-SEC-35: the remote address after <c>ForwardedHeaders</c>, which is accepted only from
/// configured known proxies (T-04 Q3). IPv4-mapped IPv6 addresses are folded to IPv4 so one client has one key.
/// </summary>
public static class ClientAddress
{
    public static IPAddress Of(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress ?? IPAddress.None;
        return address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
    }
}
