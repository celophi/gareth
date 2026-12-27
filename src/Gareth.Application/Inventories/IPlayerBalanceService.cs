using Gareth.Domain.Inventories;

namespace Gareth.Application.Inventories;

public interface IPlayerBalanceService
{
    Task<PlayerBalances> GetAsync(long userId);

    Task<PlayerBalances> SetLucreAsync(long userId, BalanceEdit edit);

    Task<PlayerBalances> SetFreeCrystalsAsync(long userId, BalanceEdit edit);

    Task<PlayerBalances> SetSpellShardsAsync(long userId, BalanceEdit edit);
    Task<PlayerBalances> SetLoginDaysAsync(long userId, BalanceEdit edit);

    Task<PlayerBalances> SetAllyEchoHarvestTicketsAsync(long userId, BalanceEdit edit);

    Task<PlayerBalances> SetTraderPointsAsync(long userId, long masterLotteryPointItemId, BalanceEdit edit);

    Task<PlayerBalances> SetEventPointsAsync(long userId, long masterPointId, BalanceEdit edit);

    Task<PlayerBalances> SetUpgradeItemAsync(long userId, long masterItemId, BalanceEdit edit);
}
