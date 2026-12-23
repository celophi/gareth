using System.Globalization;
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

    private static async Task<IResult> GetHistoryAsync(
        HttpRequest request,
        IIdentityService identityService,
        IPlayerService playerService,
        TimeProvider timeProvider)
    {
        var offset = 0;
        if (request.Query.TryGetValue("offset", out var requestedOffset)
            && (!int.TryParse(requestedOffset.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out offset) || offset < 0))
        {
            return TypedResults.BadRequest();
        }

        var limit = 20;
        if (request.Query.TryGetValue("limit", out var requestedLimit)
            && (!int.TryParse(requestedLimit.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out limit) || limit <= 0))
        {
            return TypedResults.BadRequest();
        }

        var account = await GglAuthEndpoints.AuthenticateAsync(request, identityService);
        var oldest = timeProvider.GetUtcNow().AddMonths(-3);
        var spends = (await playerService.GemSpendsOfAsync(account.Number))
            .Where(spend => spend.SpentAt >= oldest)
            .OrderByDescending(spend => spend.SpentAt)
            .ToArray();
        var transactions = spends
            .Skip(offset)
            .Take(limit)
            .Select(TransactionViewModel.From)
            .ToArray();

        return TypedResults.Json(
            new GglEntryResponseViewModel<TransactionHistoryEntryViewModel>(
                new TransactionHistoryEntryViewModel(offset, limit, spends.Length > (long)offset + limit, transactions)),
            GglJson.Options);
    }
}
