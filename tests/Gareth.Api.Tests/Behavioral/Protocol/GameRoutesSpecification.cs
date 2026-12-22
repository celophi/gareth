using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Api.Tests.Behavioral.Protocol;

public sealed class GameRoutesSpecification : IDisposable
{
    private static readonly string[] RoutesOutsideTheGame = ["/admin", "/assets", "/favicon.ico", "/maintenance", "/openapi", "/web"];

    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "Every route should be a game route, a GGL route or one of the known routes outside the game")]
    public void Test1()
    {
        Given("the server's routes");
        var routes = _context.Server.Services.GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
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
}
