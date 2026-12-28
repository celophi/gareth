using Gareth.Application.Calendars;
using Gareth.Application.Identity;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Protocol;

public sealed class GameSignatureMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        IIdentityService identityService,
        IDataTransferService dataTransferService,
        ICalendarService calendarService,
        RequestCalendar requestCalendar)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<TransfersInMetadata>() is not null)
        {
            await dataTransferService.EnsureVerifiedAsync(GameSender.AccountNumberOf(context.Request));
        }
        else if (GameRoutes.IsGame(context.Request.Path))
        {
            await AuthenticateAsync(context, identityService, calendarService, requestCalendar);
        }

        await next(context);
    }

    private static async Task AuthenticateAsync(
        HttpContext context,
        IIdentityService identityService,
        ICalendarService calendarService,
        RequestCalendar requestCalendar)
    {
        var sender = GameSender.AccountNumberOf(context.Request);
        var signature = await GameRequestSignature.ReadAsync(context.Request);
        var metadata = context.GetEndpoint()?.Metadata;

        if (metadata?.GetMetadata<SentBeforeClockSyncMetadata>() is not null)
        {
            await identityService.AuthenticateAsync(sender, signature);
            return;
        }

        var current = await calendarService.CatchUpAsync();
        var sentAt = GameRequestSignature.SentAt(context.Request);
        var clock = sentAt is { } shown ? calendarService.ClockOf(shown) ?? current : current;
        requestCalendar.Calendar = clock;
        await identityService.AuthenticateOnceAsync(sender, signature, sentAt is { } sent ? clock.ActualAt(sent) : null);

        if (clock == current || metadata?.GetMetadata<FinishesBattleMetadata>() is not null)
        {
            return;
        }

        if (metadata?.GetMetadata<SignsInMetadata>() is not null)
        {
            requestCalendar.Calendar = current;
            return;
        }

        throw new GameException(GameErrorType.GameDateChanged);
    }
}
