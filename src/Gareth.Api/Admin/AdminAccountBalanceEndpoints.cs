using Gareth.Application.Inventories;
using Gareth.Shared;

namespace Gareth.Api.Admin;

public static class AdminAccountBalanceEndpoints
{
    public static IEndpointRouteBuilder MapAccountBalanceAdminEndpoints(this IEndpointRouteBuilder admin)
    {
        admin.MapGet(AdminRoutes.Account, GetAsync).WithName("AdminAccount");
        admin.MapPut(AdminRoutes.AccountLucre, SetLucreAsync).WithName("AdminSetAccountLucre");
        admin.MapPut(AdminRoutes.AccountCrystals, SetCrystalsAsync).WithName("AdminSetAccountCrystals");
        admin.MapPut(AdminRoutes.AccountSpellShards, SetSpellShardsAsync).WithName("AdminSetAccountSpellShards");
        admin.MapPut(AdminRoutes.AccountLoginDays, SetLoginDaysAsync).WithName("AdminSetAccountLoginDays");
        admin.MapPut(AdminRoutes.AccountTraderPoints, SetTraderPointsAsync).WithName("AdminSetAccountTraderPoints");
        admin.MapPut(AdminRoutes.AccountEventPoints, SetEventPointsAsync).WithName("AdminSetAccountEventPoints");
        admin.MapPut(AdminRoutes.AccountInventoryItem, SetInventoryItemAsync).WithName("AdminSetAccountInventoryItem");

        return admin;
    }

    private static async Task<IResult> GetAsync(long userId, IPlayerBalanceService playerBalanceService)
    {
        var balances = await playerBalanceService.GetAsync(userId);

        return TypedResults.Ok(balances.ToSummary());
    }

    private static async Task<IResult> SetLucreAsync(
        long userId, AccountBalanceChange change, IPlayerBalanceService playerBalanceService)
    {
        var balances = await playerBalanceService.SetLucreAsync(userId, change.ToEdit());

        return TypedResults.Ok(balances.ToSummary());
    }

    private static async Task<IResult> SetCrystalsAsync(
        long userId, AccountBalanceChange change, IPlayerBalanceService playerBalanceService)
    {
        var balances = await playerBalanceService.SetFreeCrystalsAsync(userId, change.ToEdit());

        return TypedResults.Ok(balances.ToSummary());
    }

    private static async Task<IResult> SetSpellShardsAsync(
        long userId, AccountBalanceChange change, IPlayerBalanceService playerBalanceService)
    {
        var balances = await playerBalanceService.SetSpellShardsAsync(userId, change.ToEdit());

        return TypedResults.Ok(balances.ToSummary());
    }

    private static async Task<IResult> SetLoginDaysAsync(
        long userId, AccountBalanceChange change, IPlayerBalanceService playerBalanceService)
    {
        var balances = await playerBalanceService.SetLoginDaysAsync(userId, change.ToEdit());

        return TypedResults.Ok(balances.ToSummary());
    }

    private static async Task<IResult> SetTraderPointsAsync(
        long userId, long masterLotteryPointItemId, AccountBalanceChange change, IPlayerBalanceService playerBalanceService)
    {
        var balances = await playerBalanceService.SetTraderPointsAsync(userId, masterLotteryPointItemId, change.ToEdit());

        return TypedResults.Ok(balances.ToSummary());
    }

    private static async Task<IResult> SetInventoryItemAsync(
        long userId, long masterItemId, AccountBalanceChange change, IPlayerBalanceService playerBalanceService)
    {
        var balances = await playerBalanceService.SetInventoryItemAsync(userId, masterItemId, change.ToEdit());

        return TypedResults.Ok(balances.ToSummary());
    }

    private static async Task<IResult> SetEventPointsAsync(
        long userId, long masterPointId, AccountBalanceChange change, IPlayerBalanceService playerBalanceService)
    {
        var balances = await playerBalanceService.SetEventPointsAsync(userId, masterPointId, change.ToEdit());

        return TypedResults.Ok(balances.ToSummary());
    }
}
