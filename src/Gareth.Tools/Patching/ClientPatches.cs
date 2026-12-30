namespace Gareth.Tools.Patching;

public static class ClientPatches
{
    public const string LibIl2CppEntry = "lib/arm64-v8a/libil2cpp.so";
    public const string MetadataEntry = "assets/bin/Data/Managed/Metadata/global-metadata.dat";
    public const string DexEntry = "classes.dex";
    public const string ManifestEntry = "AndroidManifest.xml";
    public const string SourceStampEntry = "stamp-cert-sha256";
    public const string BootConfigEntry = "assets/bin/Data/boot.config";

    private const string ReturnTrue = "20008052c0035fd6";
    private const string ReturnFalse = "e0031f2ac0035fd6";
    private const string StockResponsePublicKey =
        "MIGfMA0GCSqGSIb3DQEBAQUAA4GNADCBiQKBgQDZ/a6DTDFdKgtx9fb5eCm+OJpHaoTO7bsBfwxXu3G0q4vwjF84GqXNrrcTQoGXgAw+" +
        "up7VMPX/YorYhC5Kt+Fy7yb7drVMtM9Y9kpi6PhRQ0LMI7l1YuN6RfNAJyyEHZEKdfpOnGKkQ8MGBvJVuvyC+aQJAOIbcLxXjy8oSXWfSQIDAQAB";

    private static readonly string[] Regions = ["ap", "eu", "us"];

    public static ManifestAttributePatch Cleartext { get; } = new(
        "cleartext",
        "application",
        "usesCleartextTraffic",
        0x010104ec,
        Value: true,
        "Lets the Java side of the client use http://. The C# side does not need it.");

    public static IReadOnlyList<PackageQueryPatch> PackageQueries { get; } =
    [
        new("query_play_store", "com.android.vending",
            "Lets the client see the Play Store on Android 11 and later. Without it, billing never finishes starting and the title screen can hang."),
        new("query_play_services", "com.google.android.gms",
            "Lets the client see Google Play services on Android 11 and later, which it checks for at the same moment."),
    ];

    public static ClientPatchSet Version1131 { get; } = new(
        [
            new("Agreed_true", 0x354A634, "f30f1ef8fd7b01a9", ReturnTrue,
                "GarethPrologue.Agreed() returns true, so the boot skips the terms of service screen."),
            new("TitleState_IsServiceEnd_false", 0x33A8050, "f90f1bf8f85f01a9", ReturnFalse,
                "TitleState.IsServiceEnd() returns false. The master data says the service ended in 2023, which opens a refund dialog that never closes."),
            new("DataTransferInputModalState_IsServiceEnd_false", 0x3A34B98, "f85fbca9f65701a9", ReturnFalse,
                "DataTransferInputModalState.IsServiceEnd() returns false, so data transfer is not blocked by the end date."),
            new("SupportMenuModalState_IsServiceEnd_false", 0x3D088DC, "f85fbca9f65701a9", ReturnFalse,
                "SupportMenuModalState.IsServiceEnd() returns false, so the support menu is not blocked by the end date."),
        ],
        [
            new("GGL_skip_response_signature", 0x27AEB0, "38027301", "29007301",
                "SignedRequest.onPostRequest returns the response without checking its X-GREE-Authorization signature, which only the original servers could make."),
        ],
        [
            .. Regions.Select(region => new LiteralTemplate(
                $"api_host_{region}", $"https://api-{region}.seiken-eom.wfs.games/", LiteralTarget.Api, "The game API address, tagged with the region.", region)),
            new("maintenance_url",
                "https://storage.googleapis.com/seiken-eom-assets/maintenance/8d161e6058d5389e3d5ceed0e5faf61574b30e21",
                LiteralTarget.Maintenance,
                "The maintenance notice."),
            .. Regions.Select(region => new LiteralTemplate(
                $"cdn_host_{region}", $"https://seiken-eom-assets-{region}.akamaized.net/assets/", LiteralTarget.Assets, "The asset CDN.")),
            new("response_pubkey", StockResponsePublicKey, LiteralTarget.ResponseKey,
                "The key the client checks every game response's signature with."),
            .. Regions.Select(region => new LiteralTemplate(
                $"ggl_host_{region}", $"https://bn-payment-{region}.wrightflyer.net", LiteralTarget.Server, "The Gree Game Library address.")),
            new("ggl_host_default", "https://bn-payment.wrightflyer.net", LiteralTarget.Server, "The Gree Game Library address."),
        ],
        Cleartext,
        PackageQueries);

    public static IReadOnlyDictionary<string, ClientPatchSet> ByVersion { get; } = new Dictionary<string, ClientPatchSet>
    {
        ["1.13.1 (7542)"] = Version1131,
    };
}
