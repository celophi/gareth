using Gareth.Api.Protocol;
using Gareth.Application.Identity;
using Gareth.Application.Players;

namespace Gareth.Api.Ggl;

public static class GglPaymentEndpoints
{
    public static IEndpointRouteBuilder MapGglPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        var payment = app.MapGglGroup("/payment").WithTags("GGL");

        payment.MapMethods("/balance", [HttpMethods.Get, HttpMethods.Post], GetBalanceAsync).WithName("GglPaymentBalance");
        payment.MapMethods("/productlist", [HttpMethods.Get, HttpMethods.Post], GetProductList).WithName("GglPaymentProductList");
        payment.MapMethods("/refund/balance", [HttpMethods.Get, HttpMethods.Post], GetRefundBalance).WithName("GglRefundBalance");

        return app;
    }

    private static async Task<IResult> GetBalanceAsync(HttpRequest request, IIdentityService identityService, IPlayerService playerService)
    {
        var account = await GglAuthEndpoints.AuthenticateAsync(request, identityService);
        var gems = await playerService.GemsOfAsync(account.Number);

        return TypedResults.Json(
            new GglEntryResponseViewModel<BalanceEntryViewModel>(new BalanceEntryViewModel(0, gems, gems)), GglJson.Options);
    }

    private static IResult GetRefundBalance() =>
        TypedResults.Json(
            new GglEntryResponseViewModel<RefundBalanceEntryViewModel>(new RefundBalanceEntryViewModel(0, 0, 0, string.Empty)),
            GglJson.Options);

    private static IResult GetProductList() =>
        TypedResults.Json(
            new GglEntryResponseViewModel<ProductListEntryViewModel>(new ProductListEntryViewModel([], 0)),
            GglJson.Options);
}
