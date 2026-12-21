using System.Reflection;
using System.Text.Json;

namespace Gareth.Api.Protocol;

public sealed record GameRequest<T>(T Payload)
{
    public static async ValueTask<GameRequest<T>?> BindAsync(HttpContext context, ParameterInfo parameter)
    {
        using var body = new MemoryStream();
        await context.Request.Body.CopyToAsync(body, context.RequestAborted);

        try
        {
            var payload = context.RequestServices.GetRequiredService<GameJsonSerializer>().Deserialize<T>(
                GameBodyCodec.Unpack(body.ToArray()),
                context.RequestServices.GetRequiredService<RequestCalendar>().Calendar);

            return payload is null || GamePayloadCheck.HasNullElement(payload) ? null : new GameRequest<T>(payload);
        }
        catch (Exception exception) when (exception is InvalidDataException or JsonException)
        {
            return null;
        }
    }
}
