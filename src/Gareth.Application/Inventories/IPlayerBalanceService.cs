using Gareth.Domain.Inventories;

namespace Gareth.Application.Inventories;

public interface IPlayerBalanceService
{
    Task<PlayerBalances> GetAsync(long userId);

    Task<PlayerBalances> SetLucreAsync(long userId, BalanceEdit edit);

    Task<PlayerBalances> SetFreeCrystalsAsync(long userId, BalanceEdit edit);

    Task<PlayerBalances> SetTraderPointsAsync(long userId, long masterLotteryPointItemId, BalanceEdit edit);

    Task<PlayerBalances> SetUpgradeItemAsync(long userId, long masterItemId, BalanceEdit edit);
}
