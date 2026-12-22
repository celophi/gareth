using Gareth.Tools.Providers;

namespace Gareth.Tools.Settings;

public sealed class ServerSettings
{
    public const string DefaultPath = ".env";
    public const string Address = "GARETH_ADDRESS";
    public const string Port = "GARETH_PORT";
    public const string AdminKey = "GARETH_ADMIN_KEY";
    public const string CatalogHash = "GARETH_CATALOG_HASH";
    public const string Data = "GARETH_DATA";
    public const string Apk = "GARETH_APK";
    public const string DashboardPort = "GARETH_DASHBOARD_PORT";
    public const string AdminPort = "GARETH_ADMIN_PORT";
    public const string Proxy = "GARETH_PROXY";
    public const string Domain = "GARETH_DOMAIN";
    public const string BindAddress = "GARETH_BIND_ADDRESS";
    public const string TrustedProxies = "GARETH_TRUSTED_PROXIES";
    public const string ComposeProfiles = "COMPOSE_PROFILES";
    public const string DatabasePassword = "GARETH_DATABASE_PASSWORD";

    private readonly IFileSystemProvider _files;
    private readonly string _path;
    private readonly List<string> _lines;

    private ServerSettings(IFileSystemProvider files, string path, List<string> lines)
    {
        _files = files;
        _path = path;
        _lines = lines;
    }

    public string? this[string name]
    {
        get
        {
            var line = _lines.FindLast(line => IsFor(line, name));
            var value = line is null ? string.Empty : Unquote(line[(line.IndexOf('=', StringComparison.Ordinal) + 1)..].Trim());
            return value.Length == 0 ? null : value;
        }

        set
        {
            var line = $"{name}={Quote(value ?? string.Empty)}";
            var index = _lines.FindLastIndex(existing => IsFor(existing, name));
            if (index < 0)
            {
                _lines.Add(line);
            }
            else
            {
                _lines[index] = line;
            }
        }
    }

    public void Remove(string name) => _lines.RemoveAll(line => IsFor(line, name));

    public static async Task<ServerSettings> LoadAsync(IFileSystemProvider files, string path, CancellationToken cancellationToken)
    {
        var text = files.FileExists(path) ? await files.ReadAllTextAsync(path, cancellationToken) : string.Empty;
        var lines = text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n').ToList();
        return new ServerSettings(files, path, lines is [""] ? [] : lines);
    }

    public Task SaveAsync(CancellationToken cancellationToken) =>
        _files.WriteAllTextAsync(_path, string.Join('\n', _lines) + "\n", cancellationToken);

    private static bool IsFor(string line, string name) =>
        line.TrimStart().StartsWith(name, StringComparison.Ordinal) && line.TrimStart()[name.Length..].TrimStart().StartsWith('=');

    private static string Quote(string value) =>
        value.All(character => char.IsAsciiLetterOrDigit(character) || "-_./:".Contains(character, StringComparison.Ordinal))
            ? value
            : $"'{value.Replace("'", "\\'", StringComparison.Ordinal)}'";

    private static string Unquote(string value) => value switch
    {
        ['\'', .. var inner, '\''] => inner.Replace("\\'", "'", StringComparison.Ordinal),
        ['"', .. var inner, '"'] => inner,
        _ => value,
    };
}
