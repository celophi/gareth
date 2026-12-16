using System.CommandLine;
using Gareth.Tools.Settings;

namespace Gareth.Tools.Commands;

public static class SettingsOption
{
    public static Option<string> Create() => new("--settings")
    {
        Description = "The file start keeps the server's settings in, next to compose.yaml.",
        DefaultValueFactory = _ => ServerSettings.DefaultPath,
    };
}
