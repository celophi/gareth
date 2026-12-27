using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class PlayerSaveAnalyzerTests
{
    private const string PlayersSource = """
        using System.Collections.Generic;
        using System.Threading.Tasks;

        public sealed class Player
        {
            public int Gems { get; set; }
        }

        public interface IPlayerRepository
        {
            Task<Player?> GetByNumberAsync(long number);

            Task AddIfAbsentAsync(Player player);

            Task<bool> TryUpdateAsync(Player player);

            Task ReplaceAllAsync(IReadOnlyList<Player> players);

            Task RestoreAsync(Player[] players);
        }

        public static class PlayerRules
        {
            public static bool IsRich(Player player) => player.Gems > 100;
        }
        """;

    private readonly PlayerSaveAnalyzer _analyzer = new();

    [Theory(DisplayName = "Player save analyzer should report a service that ")]
    [InlineData("saves a player", "public async Task RunAsync(Player player) { await players.TryUpdateAsync(player); }", "TryUpdateAsync")]
    [InlineData("saves a player inside a lambda", "public Task RunAsync(Player player) { System.Func<Task> save = () => players.TryUpdateAsync(player); return save(); }", "TryUpdateAsync")]
    [InlineData("hands the save on without calling it", "public Task RunAsync(Player player) { System.Func<Player, Task> save = players.TryUpdateAsync; return save(player); }", "TryUpdateAsync")]
    [InlineData("saves a list of players", "public Task RunAsync(Player player) => players.ReplaceAllAsync([player]);", "ReplaceAllAsync")]
    [InlineData("saves an array of players", "public Task RunAsync(Player player) => players.RestoreAsync([player]);", "RestoreAsync")]
    public async Task Test1(string _, string method, string saved)
    {
        Given("such a service");
        var source = WithClass("GiftService", method);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect the save reported, pointing to IPlayerChanges");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"'GiftService' saves a player itself with 'IPlayerRepository.{saved}'. Make the change through IPlayerChanges, which saves it with the version check.");
    }

    [Theory(DisplayName = "Player save analyzer should not report ")]
    [InlineData("PlayerChanges itself", "PlayerChanges", "public async Task RunAsync(Player player) { await players.TryUpdateAsync(player); }")]
    [InlineData("a service that adds a new player", "PlayerService", "public Task RunAsync() => players.AddIfAbsentAsync(new Player());")]
    [InlineData("a service that only reads a player", "HomeService", "public Task RunAsync() => players.GetByNumberAsync(1);")]
    [InlineData("a service that passes a player to something else", "HomeService", "public async Task<bool> RunAsync() => PlayerRules.IsRich((await players.GetByNumberAsync(1))!);")]
    public async Task Test2(string _, string className, string method)
    {
        Given("that class");
        var source = WithClass(className, method);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Player save analyzer should not report a test project")]
    public async Task Test3()
    {
        Given("a class that saves a player, in a test project");
        var source = WithClass("PlayerRepositoryTests", "public Task RunAsync(Player player) => players.TryUpdateAsync(player);");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Player save analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test4()
    {
        Given("a service that saves a player");
        var source = WithClass("GiftService", "public Task RunAsync(Player player) => players.TryUpdateAsync(player);");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect an error for rule BSP0026, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0026");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0026");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    private static string WithClass(string name, string method) =>
        $$"""
        {{PlayersSource}}

        public sealed class {{name}}(IPlayerRepository players)
        {
            {{method}}
        }
        """;
}
