using Gareth.Shared.MasterData;

namespace Gareth.Tools.Preparing;

public static class ServerDataSources
{
    public static ServerDataSource Version1131 { get; } = new(
        "assets/assetpack/724169d84a5dce6fd5079f9cde4822b9/749f61b610b0e42b3889f0f93ca3159c.bundle",
        0x8292DF,
        MasterTableLayouts.Version1131,
        "8b15e1f81b5f6b218e99abd024476b40",
        "1fd45abed3086babd285ed7dc74a1f26")
    {
        GameTextFolder = "f44427ab884947386d0626ed58628a45",
    };

    public static IReadOnlyDictionary<string, ServerDataSource> ByVersion { get; } = new Dictionary<string, ServerDataSource>
    {
        ["1.13.1 (7542)"] = Version1131,
    };
}
