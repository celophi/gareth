namespace Gareth.Api.Protocol;

public static class GameRoutes
{
    public static PathString Game { get; } = "/api";

    public static PathString Ggl { get; } = "/v1.0";

    public static PathString GglMigration { get; } = Ggl.Add("/migration");

    public static bool IsGame(PathString path) => path.StartsWithSegments(Game);

    public static bool IsGgl(PathString path) => path.StartsWithSegments(Ggl);

    public static RouteGroupBuilder MapGameGroup(this IEndpointRouteBuilder app, string prefix) =>
        app.MapGroup(Game.Add(prefix).ToString());

    public static RouteGroupBuilder MapGglGroup(this IEndpointRouteBuilder app, string prefix) =>
        app.MapGroup(Ggl.Add(prefix).ToString());
}
