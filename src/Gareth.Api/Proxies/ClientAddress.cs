namespace Gareth.Api.Proxies;

public static class ClientAddress
{
    public static string? Of(ConnectionInfo connection) =>
        connection.RemoteIpAddress is { } address
            ? (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString()
            : null;
}
