using System.Reflection;
using System.Text.Json;

namespace Gareth.Api.Ggl;

public sealed record GglRequest<T>(T Payload)
{
    public static async ValueTask<GglRequest<T>?> BindAsync(HttpContext context, ParameterInfo parameter)
    {
        try
        {
            var payload = await JsonSerializer.DeserializeAsync<T>(context.Request.Body, GglJson.Options, context.RequestAborted);

            return payload is null ? null : new GglRequest<T>(payload);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
