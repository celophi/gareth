using System.Diagnostics;
using Gareth.Api.Proxies;
using Gareth.Application.Operations;
using Gareth.Domain.Operations;

namespace Gareth.Api.Protocol;

public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    private const int MaxCapturedBytes = 256 * 1024;

    private const int MaxBodyLength = 600;

    private const string RedactedBody = "(not recorded: GGL request)";

    private const string UnreadableBody = "(not recorded: the body did not arrive whole)";

    public async Task InvokeAsync(HttpContext context, IRequestLogService requestLogService, TimeProvider timeProvider)
    {
        if (context.Request.Path.StartsWithSegments("/admin") || context.Request.Path.StartsWithSegments("/openapi"))
        {
            await next(context);
            return;
        }

        var body = BodyHandlingOf(context.Request);
        if (body == BodyHandling.Capture)
        {
            context.Request.EnableBuffering();
        }

        var at = timeProvider.GetUtcNow();
        var started = Stopwatch.GetTimestamp();

        try
        {
            await next(context);
        }
        finally
        {
            await RecordAsync(context, requestLogService, at, started, body);
        }
    }

    private async Task RecordAsync(
        HttpContext context,
        IRequestLogService requestLogService,
        DateTimeOffset at,
        long started,
        BodyHandling bodyHandling)
    {
        try
        {
            var body = bodyHandling switch
            {
                BodyHandling.Capture => await ReadBodyAsync(context.Request),
                BodyHandling.Redact => RedactedBody,
                _ => null,
            };

            var record = new RequestRecord(
                at,
                context.Request.Method,
                context.Request.Path.Value ?? "/",
                context.Response.StatusCode,
                Stopwatch.GetElapsedTime(started),
                context.Request.Headers[GameHeaders.PlayerId].FirstOrDefault(),
                body,
                ClientAddress.Of(context.Connection));

            logger.LogInformation(
                "{Method} {Path} -> {StatusCode} ({PlayerId}) {Body}",
                record.Method,
                record.Path,
                record.StatusCode,
                record.PlayerId,
                record.Body);

            await requestLogService.RecordAsync(record);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not record {Method} {Path}", context.Request.Method, context.Request.Path);
        }
    }

    private static BodyHandling BodyHandlingOf(HttpRequest request) =>
        !HttpMethods.IsPost(request.Method) ? BodyHandling.None
        : request.Path.StartsWithSegments("/v1.0") ? BodyHandling.Redact
        : BodyHandling.Capture;

    private static async Task<string?> ReadBodyAsync(HttpRequest request)
    {
        if (!request.Body.CanSeek)
        {
            return null;
        }

        using var buffer = new MemoryStream();
        try
        {
            request.Body.Position = 0;
            var chunk = new byte[16 * 1024];
            int read;
            while (buffer.Length < MaxCapturedBytes
                && (read = await request.Body.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, MaxCapturedBytes - buffer.Length)))) > 0)
            {
                buffer.Write(chunk, 0, read);
            }
        }
        catch (BadHttpRequestException)
        {
            return UnreadableBody;
        }

        if (buffer.Length == 0)
        {
            return null;
        }

        var captured = buffer.ToArray();
        var isGameBody = (request.ContentType ?? string.Empty).StartsWith(GameHeaders.ContentType, StringComparison.Ordinal);

        try
        {
            return isGameBody
                ? Truncate(System.Text.Encoding.UTF8.GetString(GameBodyCodec.Unpack(captured)))
                : Truncate(System.Text.Encoding.UTF8.GetString(captured));
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException)
        {
            return Truncate(System.Text.Encoding.UTF8.GetString(captured));
        }
    }

    private static string Truncate(string body) => body.Length <= MaxBodyLength ? body : body[..MaxBodyLength] + "…";

    private enum BodyHandling
    {
        None,
        Capture,
        Redact,
    }
}
