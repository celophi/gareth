using Gareth.Application.Identity;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Protocol;

public sealed class GameSignatureMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IIdentityService identityService, GameCalendar calendar)
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            await AuthenticateAsync(context, identityService, calendar);
        }

        await next(context);
    }

    private static async Task AuthenticateAsync(HttpContext context, IIdentityService identityService, GameCalendar calendar)
    {
        var sender = GameSender.AccountNumberOf(context.Request);
        var signature = await GameRequestSignature.ReadAsync(context.Request);

        if (context.GetEndpoint()?.Metadata.GetMetadata<SentBeforeClockSyncMetadata>() is not null)
        {
            await identityService.AuthenticateAsync(sender, signature);
            return;
        }

        var sentAt = GameRequestSignature.SentAt(context.Request);
        await identityService.AuthenticateOnceAsync(sender, signature, sentAt is { } shown ? calendar.ActualAt(shown) : null);
    }
}
