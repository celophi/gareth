using Gareth.Api.Limits;
using Gareth.Api.Protocol;
using Gareth.Application.Identity;
using Gareth.Domain.Identity;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Gareth.Api.Ggl;

public static class GglAuthEndpoints
{
    public static IEndpointRouteBuilder MapGglAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGglGroup("/auth").WithTags("GGL");

        auth.MapMethods("/initialize", [HttpMethods.Get, HttpMethods.Post], InitializeAsync).WithName("GglInitialize")
            .RequireRateLimiting(RequestLimits.NewAccountsPolicy);
        auth.MapMethods("/authorize", [HttpMethods.Get, HttpMethods.Post], AuthorizeAsync).WithName("GglAuthorize");
        auth.MapMethods("/x_uid", [HttpMethods.Get, HttpMethods.Post], GetXUidAsync).WithName("GglXUid");

        return app;
    }

    private static async Task<IResult> InitializeAsync(GglRequest<GglInitializeRequestViewModel> request, IIdentityService identityService)
    {
        var account = await identityService.RegisterAsync(request.Payload.DeviceId, request.Payload.Token);

        return TypedResults.Json(new GglUuidResponseViewModel(account.Uuid.Value), GglJson.Options);
    }

    private static async Task<IResult> AuthorizeAsync(HttpRequest request, IIdentityService identityService)
    {
        var account = await AuthenticateAsync(request, identityService);

        return TypedResults.Json(new GglUuidResponseViewModel(account.Uuid.Value), GglJson.Options);
    }

    private static async Task<IResult> GetXUidAsync(HttpRequest request, IIdentityService identityService, IOptions<GglOptions> options)
    {
        var account = await AuthenticateAsync(request, identityService);

        return TypedResults.Json(new GglXUidResponseViewModel(account.XUid.ToString(), options.Value.AppId), GglJson.Options);
    }

    internal static async Task<DeviceAccount> AuthenticateAsync(HttpRequest request, IIdentityService identityService) =>
        await identityService.AuthenticateAsync(
            OAuthHeader.RequestorId(request.Headers[HeaderNames.Authorization]),
            await GglRequestSignature.ReadAsync(request));
}
