namespace Gareth.Tools.Originals;

public static class KnownOriginals
{
    public const string Package = "com.square_enix.android_googleplay.EchoesofManaww";

    public static IReadOnlyList<KnownOriginal> All { get; } =
    [
        new(
            OriginalKind.Apk,
            "1.13.1 (7542)",
            $"{Package}_1.13.1-7542.apk",
            714_739_262,
            "30be8f83251c99dd7ec6aded634ae1f30c2a2dc2faae6b9ec2f33b7ee627f108"),
        new(
            OriginalKind.DeviceData,
            "1.13.1 (7542)",
            $"{Package}_1.13.1-7542_device-data.zip",
            6_167_637_392,
            "abb11135ca878b32d0e58981aa76b74d5f11a30ff778e23f0b47b5830367d6ce"),
    ];
}
