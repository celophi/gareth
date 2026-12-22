namespace Gareth.Api.Protocol;

public sealed class PlayerTurnMiddleware(RequestDelegate next, PlayerTurns turns)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!GameRoutes.IsGame(context.Request.Path))
        {
            await next(context);
            return;
        }

        using var turn = await turns.WaitAsync(GameSender.AccountNumberOf(context.Request), context.RequestAborted);
        await next(context);
    }
}
