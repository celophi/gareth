namespace Gareth.Tools.Originals;

public static class KnownApks
{
    public const string Package = "com.square_enix.android_googleplay.EchoesofManaww";

    public static IReadOnlyList<KnownApk> All { get; } =
    [
        new(
            "1.13.1 (7542)",
            $"{Package}_1.13.1-7542.apk",
            714_739_262,
            "30be8f83251c99dd7ec6aded634ae1f30c2a2dc2faae6b9ec2f33b7ee627f108"),
    ];
}
