namespace Gareth.Tools.Unity;

public sealed record UnityObject(long PathId, int ClassId, byte[] Data)
{
    public const int TextAssetClass = 49;
    public const int AssetBundleClass = 142;
}
