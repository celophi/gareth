using System.Diagnostics;
using Gareth.Domain.Operations;

namespace Gareth.Api.Protocol;

public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, IRequestLogService requestLogService, TimeProvider timeProvider)
    {
        if (context.Request.Path.StartsWithSegments("/admin") || context.Request.Path.StartsWithSegments("/openapi"))
        {
            await next(context);
            return;
        }

        var at = timeProvider.GetUtcNow();
        var started = Stopwatch.GetTimestamp();

        try
        {
            await next(context);
        }
        finally
        {
            var record = new RequestRecord(
                at,
                context.Request.Method,
                context.Request.Path.Value ?? "/",
                context.Response.StatusCode,
                Stopwatch.GetElapsedTime(started),
                context.Request.Headers[GameHeaders.PlayerId].FirstOrDefault());

            logger.LogInformation(
                "{Method} {Path} -> {StatusCode} ({PlayerId})",
                record.Method,
                record.Path,
                record.StatusCode,
                record.PlayerId);

            await requestLogService.RecordAsync(record);
        }
    }
}
