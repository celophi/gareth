using System.Text.RegularExpressions;
using Gareth.Tools.Commands;
using Gareth.Tools.Preparing;
using Gareth.Tools.Settings;

namespace Gareth.Tools.Tests.Settings;

public sealed partial class ComposeDefaultsTests
{
    private static readonly string[] ComposeOnly =
        ["GARETH_VERSION", "GARETH_DATABASE_PORT", "GARETH_CHARGE_STAMINA", "GARETH_NEW_ACCOUNTS_PER_HOUR", "GARETH_REQUESTS_PER_MINUTE", "GARETH_ASSET_MB_PER_DAY", "GARETH_DASHBOARD_PASSWORD", "GARETH_PHOTON_APP_ID", "GARETH_BLOCKED_WORDS"];

    [Fact(DisplayName = "Compose defaults should use only settings the tools know, or ones that only compose reads")]
    public void Test1()
    {
        Given("the repository's compose.yaml");
        var defaults = ComposeDefaults();

        When("I list the settings it reads");
        var names = defaults.Keys;

        Then("I expect each to be a tools setting or a compose-only one");
        var known = typeof(ServerSettings).GetFields()
            .Where(field => field.IsLiteral && field.Name != nameof(ServerSettings.DefaultPath))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Concat(ComposeOnly);
        names.Should().BeSubsetOf(known);
    }

    [Fact(DisplayName = "Compose defaults should match what the tools assume when a setting is missing")]
    public void Test2()
    {
        Given("the repository's compose.yaml");
        var defaults = ComposeDefaults();

        When("I read the defaults the tools also rely on");
        var expected = new Dictionary<string, string>
        {
            [ServerSettings.Port] = StartCommand.DefaultPort.ToString(System.Globalization.CultureInfo.InvariantCulture),
            [ServerSettings.DashboardPort] = StartCommand.DefaultDashboardPort.ToString(System.Globalization.CultureInfo.InvariantCulture),
            [ServerSettings.AdminPort] = StartCommand.DefaultAdminPort.ToString(System.Globalization.CultureInfo.InvariantCulture),
            [ServerSettings.Data] = $"./{ServerFolder.ServerDataDirectory}",
            [ServerSettings.CatalogHash] = ServerDataSources.Version1131.CatalogHash,
        };

        Then("I expect compose to give the same values");
        defaults.Should().Contain(expected);
    }

    private static Dictionary<string, string> ComposeDefaults()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Gareth.slnx")))
        {
            directory = directory.Parent;
        }

        var compose = File.ReadAllText(Path.Combine(directory!.FullName, "compose.yaml"));

        return DefaultPattern().Matches(compose)
            .GroupBy(match => match.Groups["name"].Value)
            .ToDictionary(group => group.Key, group => group.Select(match => match.Groups["value"].Value).Distinct().Single());
    }

    [GeneratedRegex(@"\$\{(?<name>GARETH_\w+):-(?<value>[^}]*)\}")]
    private static partial Regex DefaultPattern();
}
