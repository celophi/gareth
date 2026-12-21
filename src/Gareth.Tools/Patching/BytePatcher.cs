namespace Gareth.Tools.Patching;

public static class BytePatcher
{
    public static void Apply(byte[] data, IEnumerable<BytePatch> patches, string entryName)
    {
        foreach (var patch in patches)
        {
            var stock = patch.Stock;
            if (stock.Length != patch.Length)
            {
                throw new OperatorException($"{patch.Name}: the stock and patched bytes differ in length.");
            }

            if (patch.Offset < 0 || patch.Offset + stock.Length > data.Length)
            {
                throw new OperatorException($"{patch.Name}: offset 0x{patch.Offset:x} is outside {entryName}.");
            }

            var current = data.AsSpan(patch.Offset, stock.Length);
            if (!current.SequenceEqual(stock))
            {
                throw new OperatorException(
                    $"{patch.Name}: expected {patch.StockHex} at 0x{patch.Offset:x} in {entryName}, found {Convert.ToHexStringLower(current)}. Is this the supported APK?");
            }

            patch.Patched.CopyTo(data, patch.Offset);
        }
    }
}
