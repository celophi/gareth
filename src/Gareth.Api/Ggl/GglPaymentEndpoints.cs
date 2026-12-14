namespace Gareth.Api.Ggl;

public static class GglPaymentEndpoints
{
    public static IEndpointRouteBuilder MapGglPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        var payment = app.MapGroup("/v1.0/payment").WithTags("GGL");

        payment.MapMethods("/balance", [HttpMethods.Get, HttpMethods.Post], GetBalance).WithName("GglPaymentBalance");
        payment.MapMethods("/refund/balance", [HttpMethods.Get, HttpMethods.Post], GetRefundBalance).WithName("GglRefundBalance");

        return app;
    }

    private static IResult GetBalance() =>
        TypedResults.Json(new GglEntryResponseViewModel<BalanceEntryViewModel>(new BalanceEntryViewModel(0, 0, 0)), GglJson.Options);

    private static IResult GetRefundBalance() =>
        TypedResults.Json(
            new GglEntryResponseViewModel<RefundBalanceEntryViewModel>(new RefundBalanceEntryViewModel(0, 0, 0, string.Empty)),
            GglJson.Options);
}
