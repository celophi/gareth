namespace Gareth.Tools.Unity;

public sealed class AssetBundle
{
    private const int ObjectReferenceLength = sizeof(int) + sizeof(long);

    private readonly Dictionary<long, UnityObject> _objects;
    private readonly Dictionary<string, long> _container;

    private AssetBundle(Dictionary<long, UnityObject> objects, Dictionary<string, long> container)
    {
        _objects = objects;
        _container = container;
    }

    public static AssetBundle Read(byte[] bundle)
    {
        var objects = UnityBundle.ReadFiles(bundle).Values
            .SelectMany(SerializedFile.ReadObjects)
            .ToList();

        var manifest = objects.FirstOrDefault(item => item.ClassId == UnityObject.AssetBundleClass)
            ?? throw new InvalidDataException("The bundle has no list of its assets.");

        return new AssetBundle(objects.ToDictionary(item => item.PathId), ReadContainer(manifest.Data));
    }

    public bool Contains(string assetPath) => _container.ContainsKey(assetPath);

    public byte[] ReadTextAsset(string assetPath)
    {
        if (!_container.TryGetValue(assetPath, out var pathId)
            || !_objects.TryGetValue(pathId, out var asset)
            || asset.ClassId != UnityObject.TextAssetClass)
        {
            throw new InvalidDataException($"The bundle has no text asset {assetPath}.");
        }

        var reader = new UnityReader(asset.Data, bigEndian: false);
        _ = reader.AlignedBytes();
        return reader.AlignedBytes().ToArray();
    }

    private static Dictionary<string, long> ReadContainer(byte[] manifest)
    {
        var reader = new UnityReader(manifest, bigEndian: false);
        _ = reader.AlignedBytes();
        reader.Skip((long)reader.Int32() * ObjectReferenceLength);

        var container = new Dictionary<string, long>();
        var count = reader.Int32();
        for (var index = 0; index < count; index++)
        {
            var path = reader.AlignedText();
            reader.Skip(sizeof(int) * 3);
            container.TryAdd(path, reader.Int64());
        }

        return container;
    }
}
