using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Gareth.Api.Limits;
using Gareth.Shared;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Tests.Behavioral.Protocol;

public sealed partial class GameRoutesSpecification : IDisposable
{
    private const string ApiNamespace = "Gareth.Api";
    private const string SpecificationNamespace = "Gareth.Api.Tests.Behavioral";
    private const string SpecificationSuffix = "Specification";
    private const string RoutesFile = "docs/routes.txt";
    private const string AnyMethod = "ANY";

    private const string AdminPrefix = "/admin/";

    private static readonly string[] RoutesWithoutARequestLimit = ["/assets/{**relativePath}", "/favicon.ico", "/maintenance"];
    private static readonly string[] RoutesOutsideTheGame = ["/admin", "/assets", "/favicon.ico", "/maintenance", "/openapi", "/web"];

    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "Every route should be a game route, a GGL route or one of the known routes outside the game")]
    public void Test1()
    {
        Given("the server's routes");
        var routes = RouteEndpoints()
            .Select(endpoint => "/" + endpoint.RoutePattern.RawText?.Trim('/'))
            .ToList();

        When("I look for a route outside /api and /v1.0");
        var strays = routes
            .Where(route => !route.StartsWith("/api/", StringComparison.Ordinal) && !route.StartsWith("/v1.0/", StringComparison.Ordinal))
            .Where(route => !RoutesOutsideTheGame.Any(prefix => route == prefix || route.StartsWith(prefix + "/", StringComparison.Ordinal)))
            .ToList();

        Then("I expect none, so no game route skips the signature check, the player turn or the request limits");
        routes.Should().Contain("/api/title/start").And.Contain("/v1.0/migration");
        strays.Should().BeEmpty();
    }

    [Fact(DisplayName = "Every route should have a name")]
    public void Test2()
    {
        Given("the server's own routes");
        var routes = ServerRoutes();

        When("I look for routes without a name");
        var unnamed = routes.Where(route => route.Name.Length == 0).Select(route => $"{route.Method} {route.Path}").ToList();

        Then("I expect none: give each one with WithName");
        string.Join(Environment.NewLine, unnamed).Should().BeEmpty();
    }

    [Fact(DisplayName = "Every route should be in the routes list, and the list should have no others")]
    public void Test3()
    {
        Given("the server's own routes");
        var routes = ServerRoutes();

        When("I write them out the way the routes list has them");
        var expected = RoutesListOf(routes);

        Then($"I expect {RoutesFile} to say the same");
        File.ReadAllText(Path.Combine(RepositoryRoot(), RoutesFile)).ReplaceLineEndings("\n")
            .Should().Be(expected, $"{RoutesFile} lists every route. If you changed a route, replace the file with this text");
    }

    [Fact(DisplayName = "Every route should have a specification named after it, in the folder of its endpoints")]
    public void Test4()
    {
        Given("the server's own routes and the specifications");
        var routes = ServerRoutes();
        var specifications = Specifications().ToDictionary(type => type.Name, type => type.Namespace);

        When("I look for the specification of each route");
        var missing = routes
            .Where(route => route.Name.Length > 0)
            .Select(route => (Name: route.Name + SpecificationSuffix, Namespace: SpecificationNamespaceOf(route.EndpointNamespace)))
            .Where(expected => !specifications.TryGetValue(expected.Name, out var actual) || actual != expected.Namespace)
            .Select(expected => $"{expected.Namespace}.{expected.Name}")
            .ToList();

        Then("I expect each to have one");
        string.Join(Environment.NewLine, missing).Should().BeEmpty();
    }

    [Fact(DisplayName = "Every specification should be named after a route, unless its folder has no endpoints")]
    public void Test5()
    {
        Given("the route names and the folders that have endpoints");
        var routes = ServerRoutes();
        var routeNames = routes.Select(route => route.Name).ToHashSet();
        var endpointFolders = routes.Select(route => SpecificationNamespaceOf(route.EndpointNamespace)).ToHashSet();
        var apiFolders = typeof(Program).Assembly.GetTypes()
            .Select(type => type.Namespace)
            .OfType<string>()
            .Select(SpecificationNamespaceOf)
            .ToHashSet();

        When("I look for specifications that are neither");
        var strays = Specifications()
            .Where(type => !routeNames.Contains(type.Name[..^SpecificationSuffix.Length]))
            .Where(type => endpointFolders.Contains(type.Namespace!) || !apiFolders.Contains(type.Namespace!))
            .Select(type => type.FullName)
            .ToList();

        Then("I expect none: a specification is about one route, or about the protocol in a folder of its own");
        string.Join(Environment.NewLine, strays).Should().BeEmpty();
    }

    [Fact(DisplayName = "Every test in a route's specification should start its name with the route")]
    public void Test6()
    {
        Given("the specifications named after a route");
        var routeNames = ServerRoutes().Select(route => route.Name).ToHashSet();
        var routeSpecifications = Specifications().Where(type => routeNames.Contains(type.Name[..^SpecificationSuffix.Length]));

        When("I read the names of their tests");
        var strays = routeSpecifications
            .SelectMany(type => type.GetMethods()
                .Select(method => method.GetCustomAttribute<FactAttribute>()?.DisplayName)
                .OfType<string>()
                .Where(displayName => !displayName.StartsWith(WordsOf(type.Name[..^SpecificationSuffix.Length]) + " should ", StringComparison.Ordinal))
                .Select(displayName => $"{type.Name}: {displayName}"))
            .ToList();

        Then("I expect each to begin with the route in words, so a test sits with the route it is about");
        string.Join(Environment.NewLine, strays).Should().BeEmpty();
    }

    [Fact(DisplayName = "Every behavioral test should be in a class whose name ends in Specification")]
    public void Test7()
    {
        Given("the classes in the behavioral folders that have tests");
        var testClasses = typeof(GameRoutesSpecification).Assembly.GetTypes()
            .Where(type => type.Namespace?.StartsWith(SpecificationNamespace, StringComparison.Ordinal) == true)
            .Where(type => type.GetMethods().Any(method => method.GetCustomAttribute<FactAttribute>() is not null));

        When("I look for other names");
        var strays = testClasses
            .Where(type => !type.Name.EndsWith(SpecificationSuffix, StringComparison.Ordinal))
            .Select(type => type.FullName)
            .ToList();

        Then("I expect none, since the checks that give each route its own specification only see classes with that name");
        string.Join(Environment.NewLine, strays).Should().BeEmpty();
    }

    [Fact(DisplayName = "Every public route should have a request limit, unless it is listed as cheap to answer or limited another way")]
    public void Test8()
    {
        Given("the server's own routes, without the admin routes, which need a key");
        var routes = ServerRoutes().Where(route => !route.Path.StartsWith(AdminPrefix, StringComparison.Ordinal));

        When("I look for the ones the request limit doesn't cover");
        var unlimited = routes.Where(route => !RequestLimits.Covers(route.Path)).Select(route => route.Path).Distinct().ToList();

        Then("I expect only the listed ones: assets have a daily limit by size, and the others never read the database");
        unlimited.Should().BeEquivalentTo(RoutesWithoutARequestLimit);
    }

    [Fact(DisplayName = "Every field an admin route reads from JSON should be required, or be nullable")]
    public void Test9()
    {
        Given("the types the admin routes read from JSON");
        var options = _context.Server.Services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        var bodies = RouteEndpoints()
            .Where(endpoint => $"/{endpoint.RoutePattern.RawText?.Trim('/')}".StartsWith(AdminPrefix, StringComparison.Ordinal))
            .Select(endpoint => endpoint.Metadata.GetMetadata<IAcceptsMetadata>()?.RequestType)
            .OfType<Type>()
            .Distinct()
            .ToList();

        When("I look for fields that can be left out without the code being able to tell");
        var strays = bodies.SelectMany(body => FieldsOf(body, options))
            .Where(field => field is { IsRequired: false, IsNullable: false })
            .Select(field => field.Name)
            .ToList();

        Then("I expect none, or a missing amount would quietly count as zero");
        bodies.Should().Contain(typeof(AccountBalanceChange)).And.Contain(typeof(NoticeChange));
        string.Join(Environment.NewLine, strays).Should().BeEmpty();
    }

    private IEnumerable<RouteEndpoint> RouteEndpoints() =>
        _context.Server.Services.GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>();

    private List<ServerRoute> ServerRoutes() =>
        [.. RouteEndpoints()
            .Select(endpoint => (Endpoint: endpoint, Handler: endpoint.Metadata.OfType<MethodInfo>().FirstOrDefault()))
            .Where(route => route.Handler?.DeclaringType?.Assembly == typeof(Program).Assembly)
            .Select(route => new ServerRoute(
                route.Endpoint.Metadata.GetMetadata<IHttpMethodMetadata>() is { } methods ? string.Join(",", methods.HttpMethods) : AnyMethod,
                "/" + route.Endpoint.RoutePattern.RawText?.Trim('/'),
                route.Endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName ?? string.Empty,
                route.Handler!.DeclaringType!.Namespace!))];

    private static string RoutesListOf(IReadOnlyList<ServerRoute> routes)
    {
        var methodWidth = routes.Max(route => route.Method.Length);
        var pathWidth = routes.Max(route => route.Path.Length);

        return string.Concat(routes
            .OrderBy(route => route.Path, StringComparer.Ordinal)
            .ThenBy(route => route.Method, StringComparer.Ordinal)
            .Select(route => $"{route.Method.PadRight(methodWidth)}  {route.Path.PadRight(pathWidth)}  {route.Name}".TrimEnd() + "\n"));
    }

    private static IEnumerable<BodyField> FieldsOf(Type type, JsonSerializerOptions options)
    {
        var contract = options.GetTypeInfo(type);
        if (contract.ElementType is { } elementType)
        {
            return FieldsOf(elementType, options);
        }

        return contract.Properties.SelectMany(property => FieldsOf(property.PropertyType, options)
            .Prepend(new BodyField($"{type.Name}.{property.Name}", property.IsRequired, property.IsSetNullable)));
    }

    private static IEnumerable<Type> Specifications() =>
        typeof(GameRoutesSpecification).Assembly.GetTypes()
            .Where(type => type.Namespace?.StartsWith(SpecificationNamespace, StringComparison.Ordinal) == true)
            .Where(type => type.Name.EndsWith(SpecificationSuffix, StringComparison.Ordinal) && !type.IsNested);

    private static string SpecificationNamespaceOf(string apiNamespace) =>
        apiNamespace == ApiNamespace ? SpecificationNamespace : SpecificationNamespace + apiNamespace[ApiNamespace.Length..];

    private static string WordsOf(string routeName)
    {
        var words = WordStart().Replace(routeName, " $1");
        return words[..1] + words[1..].ToLowerInvariant();
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Gareth.slnx")))
        {
            directory = directory.Parent;
        }

        return directory!.FullName;
    }

    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex WordStart();

    private sealed record BodyField(string Name, bool IsRequired, bool IsNullable);

    private sealed record ServerRoute(string Method, string Path, string Name, string EndpointNamespace);
}
