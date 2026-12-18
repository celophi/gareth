using Gareth.Application.Identity;

namespace Gareth.Api.Protocol;

public sealed class GameSignatureMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IIdentityService identityService)
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            await AuthenticateAsync(context, identityService);
        }

        await next(context);
    }

    private static async Task AuthenticateAsync(HttpContext context, IIdentityService identityService)
    {
        var sender = GameSender.AccountNumberOf(context.Request);
        var signature = await GameRequestSignature.ReadAsync(context.Request);

        if (context.GetEndpoint()?.Metadata.GetMetadata<SentBeforeClockSyncMetadata>() is not null)
        {
            await identityService.AuthenticateAsync(sender, signature);
            return;
        }

        await identityService.AuthenticateOnceAsync(sender, signature, GameRequestSignature.SentAt(context.Request));
    }
}
