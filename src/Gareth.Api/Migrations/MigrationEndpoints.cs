using Gareth.Api.Protocol;
using Gareth.Application.Players;
using Gareth.Domain.Players;

namespace Gareth.Api.Migrations;

public static class MigrationEndpoints
{
    public static IEndpointRouteBuilder MapMigrationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGameGroup("/migration").MapPost("/name/gets", GetNameAsync)
            .WithTags("Migration")
            .WithName("MigrationNameGets")
            .WithMetadata(new TransfersInMetadata());

        return app;
    }

    private static async Task<GameResult> GetNameAsync(HttpRequest httpRequest, IPlayerService playerService)
    {
        var userId = UserId.For(GameSender.AccountNumberOf(httpRequest));
        var name = await playerService.GetNameAsync(userId.AccountNumber);

        return new GameResult(new MigrationNameResponseViewModel(0, name, userId.Value));
    }
}
