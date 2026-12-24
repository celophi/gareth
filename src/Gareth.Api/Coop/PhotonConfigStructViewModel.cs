namespace Gareth.Api.Coop;

public sealed record PhotonConfigStructViewModel(string AppId, string Server, bool IsCloud, bool IsServer)
{
    public static PhotonConfigStructViewModel Cloud(string appId) => new(appId, string.Empty, true, false);
}
