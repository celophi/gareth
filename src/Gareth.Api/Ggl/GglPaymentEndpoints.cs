using Gareth.Api.Protocol;
using Gareth.Application.Players;

namespace Gareth.Api.Ggl;

public static class GglPaymentEndpoints
{
    public static IEndpointRouteBuilder MapGglPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        var payment = app.MapGglGroup("/payment").WithTags("GGL");

        payment.MapMethods("/balance", [HttpMethods.Get, HttpMethods.Post], GetBalanceAsync).WithName("GglPaymentBalance");
        payment.MapGet("/history", GetHistoryAsync).WithName("GglPaymentHistory");
        payment.MapMethods("/productlist", [HttpMethods.Get, HttpMethods.Post], GetProductList).WithName("GglPaymentProductList");
        payment.MapMethods("/refund/balance", [HttpMethods.Get, HttpMethods.Post], GetRefundBalance).WithName("GglRefundBalance");

        return app;
    }

    private static async Task<IResult> GetBalanceAsync(GglCaller caller, IPlayerService playerService)
    {
        var gems = await playerService.GemsOfAsync(caller.Account.Number);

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

    private static async Task<IResult> GetHistoryAsync(GglHistoryPageRequest request, GglCaller caller, IPlayerService playerService)
    {
        var page = await playerService.GemSpendPageOfAsync(caller.Account.Number, request.Offset, request.Limit);

        return TypedResults.Json(
            new GglEntryResponseViewModel<TransactionHistoryEntryViewModel>(
                new TransactionHistoryEntryViewModel(page.Offset, page.Limit, page.HasNext, [.. page.Spends.Select(TransactionViewModel.From)])),
            GglJson.Options);
    }
}
