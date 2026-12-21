namespace Gareth.Shared.MasterData;

public sealed record MasterTableLayout(string Name, IReadOnlyList<MasterColumn> Columns)
{
    public string AssetPath => $"Assets/AssetBundles/Master/{Name}.bytes";
}
