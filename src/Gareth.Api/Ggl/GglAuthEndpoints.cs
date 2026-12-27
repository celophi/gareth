using Gareth.Api.Limits;
using Gareth.Api.Protocol;
using Gareth.Application.Identity;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Ggl;

public static class GglAuthEndpoints
{
    public static IEndpointRouteBuilder MapGglAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGglGroup("/auth").WithTags("GGL");

        auth.MapMethods("/initialize", [HttpMethods.Get, HttpMethods.Post], InitializeAsync).WithName("GglInitialize")
            .RequireRateLimiting(RequestLimits.NewAccountsPolicy);
        auth.MapMethods("/authorize", [HttpMethods.Get, HttpMethods.Post], Authorize).WithName("GglAuthorize");
        auth.MapMethods("/x_uid", [HttpMethods.Get, HttpMethods.Post], GetXUid).WithName("GglXUid");

        return app;
    }

    private static async Task<IResult> InitializeAsync(GglRequest<GglInitializeRequestViewModel> request, IIdentityService identityService)
    {
        var account = await identityService.RegisterAsync(request.Payload.DeviceId, request.Payload.Token);

        return TypedResults.Json(new GglUuidResponseViewModel(account.Uuid.Value), GglJson.Options);
    }

    private static IResult Authorize(GglCaller caller) =>
        TypedResults.Json(new GglUuidResponseViewModel(caller.Account.Uuid.Value), GglJson.Options);

    private static IResult GetXUid(GglCaller caller, IOptions<GglOptions> options) =>
        TypedResults.Json(new GglXUidResponseViewModel(caller.Account.XUid.ToString(), options.Value.AppId), GglJson.Options);
}
