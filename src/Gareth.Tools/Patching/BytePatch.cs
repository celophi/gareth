namespace Gareth.Tools.Patching;

public sealed record BytePatch(string Name, int Offset, string StockHex, string PatchedHex, string Description)
{
    public byte[] Stock => Convert.FromHexString(StockHex);

    public byte[] Patched => Convert.FromHexString(PatchedHex);

    public int Length => PatchedHex.Length / 2;
}
