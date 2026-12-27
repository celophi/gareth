using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class ApiThroughServicesAnalyzerTests
{
    private const string DomainSource = """
        namespace Gareth.Domain.Providers
        {
            public interface IMasterDataProvider
            {
                long DefineValueOf(string name);
            }

            public static class Defines
            {
                public const string PartyHpCoefficient = "PARTY_HP_COEFFICIENT";
            }

            public sealed record QuestRewardMasterInfo(long MasterRewardId);
        }

        namespace Gareth.Domain.Players
        {
            public sealed record UserId(long AccountNumber);

            public interface IPlayerRepository
            {
                void Save(UserId userId);
            }
        }

        namespace Gareth.Domain.Equipments
        {
            public interface IEquipmentLotteryService
            {
                int Roll();
            }

            public sealed class EquipmentLotteryService : IEquipmentLotteryService
            {
                public int Roll() => 4;
            }
        }
        """;

    private const string ApplicationSource = """
        namespace Gareth.Application.Players
        {
            public interface IPlayerService
            {
                Gareth.Domain.Players.UserId Find(long accountNumber);

                System.Collections.Generic.IReadOnlyList<Gareth.Domain.Providers.QuestRewardMasterInfo> ClearRewards();
            }
        }
        """;

    private const string InfrastructureSource = """
        namespace Gareth.Infrastructure
        {
            public static class DependencyInjection
            {
                public static int AddInfrastructure(this int services) => services;
            }
        }

        namespace Gareth.Infrastructure.Settings
        {
            public sealed record ContentPaths(string Root);
        }

        namespace Gareth.Infrastructure.Providers.Cdn
        {
            public interface ICdnFileProvider
            {
                bool FileExists(string path);
            }
        }

        namespace Gareth.Infrastructure.Providers.Signing
        {
            public interface IResponseSigningProvider
            {
                string Sign(string body);
            }
        }

        namespace Gareth.Infrastructure.Providers.Database
        {
            public sealed class GameDatabaseProvider
            {
                public int Count() => 0;
            }
        }

        namespace Gareth.Infrastructure.Repositories
        {
            public sealed class PlayerRepository : Gareth.Domain.Players.IPlayerRepository
            {
                public void Save(Gareth.Domain.Players.UserId userId)
                {
                }
            }
        }
        """;

    private static readonly (string AssemblyName, string Source)[] Layers =
    [
        ("Gareth.Domain", DomainSource),
        ("Gareth.Application", ApplicationSource),
        ("Gareth.Infrastructure", InfrastructureSource),
    ];

    private static readonly (string AssemblyName, string Source)[] LayersBelowTheApplication =
    [
        ("Gareth.Domain", DomainSource),
        ("Gareth.Infrastructure", InfrastructureSource),
    ];

    private readonly ApiThroughServicesAnalyzer _analyzer = new();

    [Theory(DisplayName = "Api through services analyzer should report an endpoint that uses ")]
    [InlineData("the game data as a parameter", "public long Power(IMasterDataProvider masterDataProvider) => masterDataProvider.DefineValueOf(Defines.PartyHpCoefficient);", "Power", "IMasterDataProvider", "IMasterDataProvider", "from the domain's providers (game data, calendar, randomness, ids)")]
    [InlineData("a constant from the game data's defines", "public string Name() => Defines.PartyHpCoefficient;", "Name", "Defines", "Defines", "from the domain's providers (game data, calendar, randomness, ids)")]
    [InlineData("a domain repository as a field", "private readonly IPlayerRepository? _playerRepository = null;", "_playerRepository", "IPlayerRepository", "IPlayerRepository", "a repository")]
    [InlineData("a domain service it makes", "public int Roll() => new EquipmentLotteryService().Roll();", "Roll", "EquipmentLotteryService", "EquipmentLotteryService", "a domain service")]
    [InlineData("an infrastructure repository", "public void Save(UserId userId) => new PlayerRepository().Save(userId);", "Save", "PlayerRepository", "PlayerRepository", "infrastructure that only services use")]
    [InlineData("the database provider in a lambda", "public int Count() { System.Func<int> count = () => new GameDatabaseProvider().Count(); return count(); }", "Count", "GameDatabaseProvider", "GameDatabaseProvider", "infrastructure that only services use")]
    [InlineData("the game's files", "public bool Serve(ICdnFileProvider cdnFileProvider) => cdnFileProvider.FileExists(\"a\");", "Serve", "ICdnFileProvider", "ICdnFileProvider", "infrastructure that only services use")]
    [InlineData("an array of game data providers", "public int Count(IMasterDataProvider[] providers) => providers.Length;", "Count", "IMasterDataProvider", "IMasterDataProvider", "from the domain's providers (game data, calendar, randomness, ids)")]
    public async Task Test1(string _, string member, string memberName, string reported, string typeName, string kind)
    {
        Given("an endpoint class in a project built on the application layer with that member");
        var source = EndpointClass(member);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "PartyEndpoints.cs", referenceTestFrameworks: false, externalAssemblies: Layers);

        Then("I expect the member reported once, at its first use");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"'{memberName}' uses '{typeName}', {kind}. The Api goes through application services: call one, and let it gather what the domain needs.");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be(reported);
    }

    [Theory(DisplayName = "Api through services analyzer should not report ")]
    [InlineData("an endpoint that calls an application service", "public UserId Find(IPlayerService playerService) => playerService.Find(1);", false, true)]
    [InlineData("an endpoint that reads the game data a service returned", "public long[] Rewards(IPlayerService playerService) => [.. System.Linq.Enumerable.Select(playerService.ClearRewards(), (QuestRewardMasterInfo reward) => reward.MasterRewardId)];", false, true)]
    [InlineData("an endpoint that sets up the infrastructure", "public int Wire() => 1.AddInfrastructure();", false, true)]
    [InlineData("an endpoint that reads the content paths", "public string Root(ContentPaths paths) => paths.Root;", false, true)]
    [InlineData("an endpoint that signs a response", "public string Sign(IResponseSigningProvider signingProvider) => signingProvider.Sign(\"{}\");", false, true)]
    [InlineData("a test that uses the game data", "public long Power(IMasterDataProvider masterDataProvider) => masterDataProvider.DefineValueOf(Defines.PartyHpCoefficient);", true, true)]
    [InlineData("a project below the application layer that uses a repository", "public void Save(IPlayerRepository playerRepository) => playerRepository.Save(new UserId(1));", false, false)]
    public async Task Test2(string _, string member, bool referenceTestFrameworks, bool buildOnTheApplication)
    {
        Given("such a class");
        var source = buildOnTheApplication ? EndpointClass(member) : EndpointClass(member).Replace("using Gareth.Application.Players;", string.Empty, StringComparison.Ordinal);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer,
            source,
            "PartyEndpoints.cs",
            referenceTestFrameworks: referenceTestFrameworks,
            externalAssemblies: buildOnTheApplication ? Layers : LayersBelowTheApplication);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Api through services analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test3()
    {
        Given("an endpoint that uses a domain repository");
        var source = EndpointClass("public void Save(IPlayerRepository playerRepository) => playerRepository.Save(new UserId(1));");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "PartyEndpoints.cs", referenceTestFrameworks: false, externalAssemblies: Layers);

        Then("I expect a single error for rule BSP0019, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0019");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0019");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    private static string EndpointClass(string member) => $$"""
        using Gareth.Application.Players;
        using Gareth.Domain.Equipments;
        using Gareth.Domain.Players;
        using Gareth.Domain.Providers;
        using Gareth.Infrastructure;
        using Gareth.Infrastructure.Providers.Cdn;
        using Gareth.Infrastructure.Providers.Database;
        using Gareth.Infrastructure.Providers.Signing;
        using Gareth.Infrastructure.Repositories;
        using Gareth.Infrastructure.Settings;

        namespace Gareth.Api.Parties;

        public class PartyEndpoints
        {
            {{member}}
        }
        """;
}
