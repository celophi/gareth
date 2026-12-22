using Gareth.Tools.Patching;

namespace Gareth.Tools.Settings;

public sealed record ServerProxy(ProxyKind Kind, string? Domain)
{
    public const string BundledProfile = "https";
    public const string OwnValue = "own";
    public const string Loopback = "127.0.0.1";
    public const string AnyAddress = "0.0.0.0";
    public const string PrivateNetworks = "10.0.0.0/8,172.16.0.0/12,192.168.0.0/16,127.0.0.0/8,::1/128,fc00::/7";

    private const int HttpsPort = 443;

    public static ServerProxy For(ServerAddress server, bool? ownProxy, ServerSettings settings)
    {
        var isOwn = ownProxy ?? settings[ServerSettings.Proxy] == OwnValue;
        if (isOwn)
        {
            return new ServerProxy(ProxyKind.Own, null);
        }

        if (!server.IsHttps)
        {
            return new ServerProxy(ProxyKind.None, null);
        }

        var uri = new Uri(server.BaseUrl);
        if (uri.Port != HttpsPort)
        {
            throw new OperatorException(
                $"Gareth's own proxy answers https on port {HttpsPort}, so give the address without a port, such as https://{uri.Host}. "
                + "If your own proxy answers on that port, add --own-proxy.");
        }

        return new ServerProxy(ProxyKind.Bundled, uri.IdnHost);
    }

    public static bool WasBundled(ServerSettings settings) => settings[ServerSettings.ComposeProfiles] == BundledProfile;

    public void WriteTo(ServerSettings settings)
    {
        Set(settings, ServerSettings.Proxy, Kind == ProxyKind.Own ? OwnValue : null);
        Set(settings, ServerSettings.Domain, Domain);
        Set(settings, ServerSettings.ComposeProfiles, Kind == ProxyKind.Bundled ? BundledProfile : null);
        Default(settings, ServerSettings.BindAddress, Loopback);
        Default(settings, ServerSettings.TrustedProxies, PrivateNetworks);
    }

    public static string TargetFor(ServerSettings settings, int port) =>
        BoundAddress(settings) is { } address ? $"http://{address}:{port}" : $"port {port} of this computer";

    public static string LocalUrlFor(ServerSettings settings, int port) => $"http://{BoundAddress(settings) ?? Loopback}:{port}";

    private static string? BoundAddress(ServerSettings settings) =>
        settings[ServerSettings.BindAddress] is { } address && address != AnyAddress ? address : null;

    private void Default(ServerSettings settings, string name, string value)
    {
        if (Kind != ProxyKind.None)
        {
            settings[name] ??= value;
        }
        else if (settings[name] == value)
        {
            settings.Remove(name);
        }
    }

    private static void Set(ServerSettings settings, string name, string? value)
    {
        if (value is null)
        {
            settings.Remove(name);
        }
        else
        {
            settings[name] = value;
        }
    }
}
