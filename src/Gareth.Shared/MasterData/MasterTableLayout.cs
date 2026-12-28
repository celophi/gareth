namespace Gareth.Shared.MasterData;

public sealed record MasterTableLayout(string Name, IReadOnlyList<MasterColumn> Columns)
{
    public bool IsGameText { get; init; }

    public string AssetPath => IsGameText ? $"Assets/AssetBundles/L10NMaster/En/{Name}.bytes" : $"Assets/AssetBundles/Master/{Name}.bytes";
}
