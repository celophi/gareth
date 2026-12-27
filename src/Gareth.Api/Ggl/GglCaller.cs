using Gareth.Application.Identity;
using Gareth.Domain.Identity;
using Microsoft.Net.Http.Headers;

namespace Gareth.Api.Ggl;

public sealed record GglCaller(DeviceAccount Account)
{
    public static async ValueTask<GglCaller?> BindAsync(HttpContext context)
    {
        var request = context.Request;
        request.EnableBuffering();
        var signature = await GglRequestSignature.ReadAsync(request);
        request.Body.Position = 0;

        return new GglCaller(await context.RequestServices.GetRequiredService<IIdentityService>()
            .AuthenticateAsync(OAuthHeader.RequestorId(request.Headers[HeaderNames.Authorization]), signature));
    }
}
