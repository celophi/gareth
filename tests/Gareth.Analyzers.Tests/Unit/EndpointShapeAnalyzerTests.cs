using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class EndpointShapeAnalyzerTests
{
    private const string ApplicationSource = """
        namespace Gareth.Application.Players
        {
            public sealed record PlayerCard(string Name, int Level);

            public interface IPlayerService
            {
                int Count { get; }

                PlayerCard Get(int id);

                System.Threading.Tasks.Task<PlayerCard> GetAsync(int id);
            }

            public interface IGiftService
            {
                int CountOf(int id);
            }
        }
        """;

    private const string FrameworkSource = """
        namespace Microsoft.AspNetCore.Http
        {
            public abstract class HttpContext
            {
                public abstract System.IServiceProvider RequestServices { get; }
            }

            public delegate System.Threading.Tasks.Task RequestDelegate(HttpContext context);
        }

        namespace Microsoft.AspNetCore.Builder
        {
            public interface IApplication;

            public static class EndpointRouteBuilderExtensions
            {
                public static IApplication MapGet(this IApplication app, string pattern, System.Delegate handler) => app;

                public static IApplication MapPost(this IApplication app, string pattern, System.Delegate handler) => app;

                public static IApplication MapGet(this IApplication app, string pattern, Microsoft.AspNetCore.Http.RequestDelegate handler) => app;
            }
        }

        namespace Microsoft.Extensions.Options
        {
            public interface IOptions<T>
            {
                T Value { get; }
            }
        }

        namespace Microsoft.Extensions.DependencyInjection
        {
            public static class ServiceProviderServiceExtensions
            {
                public static T GetRequiredService<T>(this System.IServiceProvider services) => default!;
            }
        }
        """;

    private static readonly (string AssemblyName, string Source)[] Layers =
        [("Gareth.Application", ApplicationSource), ("Framework", FrameworkSource)];

    private readonly EndpointShapeAnalyzer _analyzer = new();

    [Theory(DisplayName = "Endpoint shape analyzer should report an endpoint that ")]
    [InlineData("branches", "Card Get(int id, IPlayerService players) { if (id > 0) { } return Card.From(players.Get(id)); }", "has a 'if' statement|decides something with '>'")]
    [InlineData("loops", "Card Get(int id, IPlayerService players) { foreach (var _ in new int[id]) { } return Card.From(players.Get(id)); }", "has a 'foreach' statement")]
    [InlineData("picks between two answers", "Card? Get(bool isKnown) => isKnown ? new Card(\"a\") : null;", "decides something with '? :'")]
    [InlineData("picks with a switch", "int Get(int id) => id switch { _ => 1 };", "decides something with 'switch'")]
    [InlineData("tests what the service found", "bool Get(int id, IPlayerService players) => players.Get(id) is { Level: 1 };", "decides something with 'is'")]
    [InlineData("compares", "bool Get(int id, IPlayerService players) => players.Get(id).Level == 1;", "decides something with '=='")]
    [InlineData("negates", "bool Get(bool isOn) => !isOn;", "decides something with '!'")]
    [InlineData("refuses part way through", "Card Get(string? name) => new Card(name ?? throw new Exception());", "refuses the request part way through")]
    [InlineData("calls its service twice", "int Get(int id, IPlayerService players) => players.Get(id).Level + players.Get(id).Level;", "calls services more than once")]
    [InlineData("calls its service and reads a property of it", "int Get(int id, IPlayerService players) => players.Get(id).Level + players.Count;", "calls services more than once")]
    [InlineData("calls its service for each item", "PlayerCard[] Get(int[] ids, IPlayerService players) => [.. ids.Select(id => players.Get(id))];", "calls 'Get' once for each item")]
    [InlineData("passes its service's method on", "PlayerCard[] Get(int[] ids, IPlayerService players) => [.. ids.Select(players.Get)];", "passes 'Get' on instead of calling it")]
    [InlineData("takes two services", "int Get(IPlayerService players, IGiftService gifts) => gifts.CountOf(1);", "takes more than one service")]
    [InlineData("passes its service on", "string? Get(IPlayerService players) => Convert.ToString(players);", "passes 'players' on instead of calling it")]
    [InlineData("passes its service on through a variable", "string? Get(IPlayerService players) { var same = players; return Convert.ToString(same); }", "passes 'players' on instead of calling it|passes 'same' on instead of calling it")]
    [InlineData("passes its work to a helper", "int Get(int id) => Helper(id);", "passes its work to 'Helper'")]
    [InlineData("passes a helper on", "int[] Get(int[] ids) => [.. ids.Select(Helper)];", "passes its work to 'Helper'")]
    [InlineData("takes the clock", "long Get(TimeProvider clock) => clock.GetTimestamp();", "takes 'TimeProvider', which isn't the request, a setting or an application service")]
    [InlineData("takes another interface", "int Get(IComparer<int> comparer) => comparer.Compare(1, 2);", "takes 'IComparer', which isn't the request, a setting or an application service")]
    [InlineData("takes a class that isn't a record", "int Get(Counter counter) => counter.Next();", "takes 'Counter', which isn't the request, a setting or an application service")]
    [InlineData("looks up a service", "int Get(HttpContext context) => context.RequestServices.GetRequiredService<IPlayerService>().Count;", "looks up its own services")]
    public async Task Test1(string _, string endpoint, string problems)
    {
        Given("such an endpoint, mapped by name");
        var source = Endpoints("app.MapGet(\"/\", Get);", endpoint);

        When("I analyze the file");
        var messages = await MessagesOfAsync(source);

        Then("I expect each problem reported once");
        messages.Should().BeEquivalentTo(problems.Split('|').Select(problem => Message("Get", problem)));
    }

    [Theory(DisplayName = "Endpoint shape analyzer should not report an endpoint that ")]
    [InlineData("calls its service and maps the result", "Card Get(int id, IPlayerService players) => Card.From(players.Get(id));")]
    [InlineData("awaits its service", "async Task<Card> Get(int id, IPlayerService players) { var player = await players.GetAsync(id); return Card.From(player); }")]
    [InlineData("fills in a missing value of the request", "Card Get(int? id, IPlayerService players) => Card.From(players.Get(id ?? 0));")]
    [InlineData("passes a setting to its service", "Card Get(IOptions<Settings> settings, IPlayerService players) => Card.From(players.Get(settings.Value.Id));")]
    [InlineData("reads the request's own type", "Card Get(CardRequest request, IPlayerService players) => Card.From(players.Get(request.Id));")]
    [InlineData("only reads the request", "Card Get(HttpContext context, string name) => new Card(name + context);")]
    [InlineData("needs no service", "Card Get() => new Card(\"empty\");")]
    [InlineData("always refuses", "Card Get(string name) => throw new Exception(name);")]
    [InlineData("always refuses in a block", "Card Get(string name) { throw new Exception(name); }")]
    public async Task Test2(string _, string endpoint)
    {
        Given("such an endpoint, mapped by name");
        var source = Endpoints("app.MapGet(\"/\", Get);", endpoint);

        When("I analyze the file");
        var messages = await MessagesOfAsync(source);

        Then("I expect nothing reported");
        messages.Should().BeEmpty();
    }

    [Theory(DisplayName = "Endpoint shape analyzer should check an endpoint given as ")]
    [InlineData("a lambda", "app.MapGet(\"/\", (bool isOn) => !isOn);", "MapGet lambda", "decides something with '!'")]
    [InlineData("a lambda that calls a helper", "app.MapPost(\"/\", (int id) => Helper(id));", "MapPost lambda", "passes its work to 'Helper'")]
    [InlineData("a request delegate", "app.MapGet(\"/\", (HttpContext context) => { while (true) { } });", "MapGet lambda", "has a 'while' statement")]
    [InlineData("a variable, which hides it", "Delegate handler = Helper; app.MapGet(\"/\", handler);", "MapGet lambda", "isn't a method or lambda in the file that maps its route")]
    [InlineData("a method of another library, which hides it", "app.MapGet(\"/\", Guid.NewGuid);", "NewGuid", "isn't a method or lambda in the file that maps its route")]
    [InlineData("one method for two routes, once", "app.MapGet(\"/a\", Twice); app.MapPost(\"/b\", Twice);", "Twice", "decides something with '!'")]
    public async Task Test3(string _, string mapping, string name, string problem)
    {
        Given("a route mapped that way");
        var source = Endpoints(mapping, "bool Twice(bool isOn) => !isOn;");

        When("I analyze the file");
        var messages = await MessagesOfAsync(source);

        Then("I expect the endpoint reported");
        messages.Should().Equal(Message(name, problem));
    }

    [Theory(DisplayName = "Endpoint shape analyzer should not report ")]
    [InlineData("a method that isn't mapped", "", false, true)]
    [InlineData("a test project's endpoint", "app.MapGet(\"/\", Get);", true, true)]
    [InlineData("an endpoint of a project that doesn't use the application layer", "app.MapGet(\"/\", Get);", false, false)]
    public async Task Test4(string _, string mapping, bool referenceTestFrameworks, bool usesApplication)
    {
        Given("a method that decides something");
        var source = Endpoints(mapping, "bool Get(bool isOn) => !isOn;");
        source = usesApplication ? source : source.Replace("using Gareth.Application.Players;", string.Empty, StringComparison.Ordinal)
            .Replace("PlayerCard", "Exception", StringComparison.Ordinal).Replace("player.Name", "player.Message", StringComparison.Ordinal);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, "CardEndpoints.cs", referenceTestFrameworks: referenceTestFrameworks, externalAssemblies: usesApplication ? Layers : [Layers[1]]);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Endpoint shape analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test5()
    {
        Given("an endpoint that decides something");
        var source = Endpoints("app.MapGet(\"/\", Get);", "bool Get(bool isOn) => !isOn;");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "CardEndpoints.cs", referenceTestFrameworks: false, externalAssemblies: Layers);

        Then("I expect a single error for rule BSP0023, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0023");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0023");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    private async Task<IReadOnlyList<string>> MessagesOfAsync(string source) =>
        [.. (await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "CardEndpoints.cs", referenceTestFrameworks: false, externalAssemblies: Layers))
            .Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture))];

    private static string Message(string name, string problem) =>
        $"'{name}' {problem}. An endpoint takes the request, calls one application service once, and returns a view model of what it gets.";

    private static string Endpoints(string mapping, string endpoint) => $$"""
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading.Tasks;
        using Gareth.Application.Players;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Http;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Options;

        namespace Gareth.Api.Cards;

        public sealed record CardRequest(int Id);

        public sealed record Settings(int Id);

        public sealed record Card(string Name)
        {
            public static Card From(PlayerCard player) => new(player.Name);
        }

        public sealed class Counter
        {
            public int Next() => 1;
        }

        public static class CardEndpoints
        {
            public static void MapCardEndpoints(this IApplication app)
            {
                {{mapping}}
            }

            private static int Helper(int id) => id;

            private static {{endpoint}}
        }
        """;
}
