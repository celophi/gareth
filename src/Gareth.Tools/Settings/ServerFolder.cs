namespace Gareth.Tools.Settings;

public sealed record ServerFolder(string Root)
{
    public const string OriginalsDirectory = "data/originals";
    public const string ClientDirectory = "data/client";
    public const string ServerDataDirectory = "data/server";
    public const string ResponseKeyInDataFolder = "keys/response-signing.pem";
    public const string SigningKeyFile = "apk-signing.pem";
    public const string BackupsDirectory = "backups";

    public string Originals => Path.GetFullPath(OriginalsDirectory, Root);

    public string Client => Path.GetFullPath(ClientDirectory, Root);

    public string SigningKey => Path.Combine(Client, SigningKeyFile);

    public string Compose => Path.Combine(Root, "compose.yaml");

    public string Backups => Path.GetFullPath(BackupsDirectory, Root);

    public static ServerFolder Of(string settingsPath) => new(Path.GetDirectoryName(Path.GetFullPath(settingsPath))!);

    public string ServerData(ServerSettings settings) => Path.GetFullPath(settings[ServerSettings.Data] ?? ServerDataDirectory, Root);

    public string ResponseKey(ServerSettings settings) => Path.GetFullPath(ResponseKeyInDataFolder, ServerData(settings));
}
