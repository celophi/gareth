using System.Globalization;
using Gareth.Api.Protocol;
using Gareth.Application.Identity;
using Gareth.Application.Players;
using Gareth.Domain.SharedKernel;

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

    private static async Task<IResult> GetHistoryAsync(HttpRequest request, IIdentityService identityService, IPlayerService playerService)
    {
        var offset = PageNumberOf(request, "offset");
        var limit = PageNumberOf(request, "limit");
        var account = await GglAuthEndpoints.AuthenticateAsync(request, identityService);
        var page = await playerService.GemSpendPageOfAsync(account.Number, offset, limit);

        return TypedResults.Json(
            new GglEntryResponseViewModel<TransactionHistoryEntryViewModel>(
                new TransactionHistoryEntryViewModel(page.Offset, page.Limit, page.HasNext, [.. page.Spends.Select(TransactionViewModel.From)])),
            GglJson.Options);
    }

    private static int? PageNumberOf(HttpRequest request, string name) =>
        !request.Query.TryGetValue(name, out var value) ? null
        : int.TryParse(value.ToString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ? number
        : throw new GameException(GameErrorType.PaymentHistoryPageInvalid, $"The {name} '{value}' is not a whole number.");
}
