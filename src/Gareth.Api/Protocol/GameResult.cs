using System.Globalization;
using Gareth.Infrastructure.Providers.Signing;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Protocol;

public sealed class GameResult(object payload) : IResult
{
    public object Payload { get; } = payload;

    public async Task ExecuteAsync(HttpContext httpContext)
    {
        var services = httpContext.RequestServices;
        var options = services.GetRequiredService<IOptions<GameProtocolOptions>>().Value;
        var timeProvider = services.GetRequiredService<TimeProvider>();
        var signer = services.GetRequiredService<IResponseSigningProvider>();
        var serializer = services.GetRequiredService<GameJsonSerializer>();
        var calendar = services.GetRequiredService<RequestCalendar>().Calendar;

        var wire = GameBodyCodec.Pack(serializer.Serialize(Payload, calendar));

        var response = httpContext.Response;
        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = GameHeaders.ContentType;
        response.ContentLength = wire.Length;
        response.Headers[GameHeaders.Signature] = signer.Sign(wire);
        response.Headers[GameHeaders.ServerTimestamp] = calendar.ShownAt(timeProvider.GetUtcNow()).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        response.Headers[GameHeaders.ServerHash] = options.ServerHash;

        if (!string.IsNullOrEmpty(options.CatalogHash))
        {
            response.Headers[GameHeaders.AssetHash] = options.CatalogHash;
        }

        await response.Body.WriteAsync(wire, httpContext.RequestAborted);
    }
}
