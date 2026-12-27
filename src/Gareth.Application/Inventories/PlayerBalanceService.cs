using Gareth.Application.Players;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Inventories;

internal class PlayerBalanceService(
    IPlayerRepository playerRepository,
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IPlayerBalanceService
{
    public async Task<PlayerBalances> GetAsync(long userId) =>
        BalancesOf(await playerRepository.GetByNumberAsync(IdOf(userId).AccountNumber) ?? throw NotFound(userId));

    public Task<PlayerBalances> SetLucreAsync(long userId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditLucre(edit));

    public Task<PlayerBalances> SetFreeCrystalsAsync(long userId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditFreeCrystals(edit));

    public Task<PlayerBalances> SetSpellShardsAsync(long userId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditSpellShards(edit));

    public Task<PlayerBalances> SetAllyEchoHarvestTicketsAsync(long userId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditAllyEchoHarvestTickets(edit));

    public Task<PlayerBalances> SetLoginDaysAsync(long userId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditLoginDays(edit, masterDataProvider));

    public Task<PlayerBalances> SetTraderPointsAsync(long userId, long masterLotteryPointItemId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditTraderPoints(masterLotteryPointItemId, edit, masterDataProvider));

    public Task<PlayerBalances> SetEventPointsAsync(long userId, long masterPointId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditEventPoints(masterPointId, edit, masterDataProvider));

    public Task<PlayerBalances> SetUpgradeItemAsync(long userId, long masterItemId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditUpgradeItem(masterItemId, edit, masterDataProvider));

    private static UserId IdOf(long userId) => UserId.From(userId) ?? throw NotFound(userId);

    private static GameException NotFound(long userId) => new(GameErrorType.PlayerNotFound, $"No player has user id {userId}.");

    private async Task<PlayerBalances> EditAsync(long userId, Func<Player, bool> edit)
    {
        var (balances, _) = await playerChanges.ApplyAsync(
            IdOf(userId),
            player =>
            {
                var isChanged = edit(player);

                return (Balances: BalancesOf(player), IsChanged: isChanged);
            },
            result => result.IsChanged);

        return balances;
    }

    private PlayerBalances BalancesOf(Player player)
    {
        var now = timeProvider.GetUtcNow();

        return new PlayerBalances(
            player.UserId.Value,
            string.IsNullOrWhiteSpace(player.Profile.Name) ? null : player.Profile.Name,
            player.Points.Of(Balances.LucrePointId).Quantity,
            player.Gems,
            [
                .. masterDataProvider.LotteryPointItems.Select(item => new TraderPointBalance(
                    item.MasterLotteryPointItemId,
                    item.ReleaseLabel,
                    player.Items.Of(item.MasterLotteryPointItemId).Quantity,
                    player.Items.LimitOf(item.MaxLimit),
                    item.IsEarnedAt(now, player.Region))),
            ],
            [
                .. masterDataProvider.UpgradeItems.Select(item => new UpgradeItemBalance(
                    item.MasterItemId,
                    player.Items.Of(item.MasterItemId).Quantity,
                    player.Items.LimitOf(item.MaxLimit),
                    item.Release.IsOpenAt(now, player.Region))),
            ])
        {
            SpellShards = player.Points.Of(Balances.SpellShardPointId).Quantity,
            AllyEchoHarvestTickets = player.Items.Of(Balances.AllyEchoHarvestTicketItemId).Quantity,
            LoginDays = player.LoginDays(masterDataProvider),
            EventPoints =
            [
                .. masterDataProvider.EventPoints.Select(point => new EventPointBalance(
                    point.MasterPointId,
                    player.Points.Of(point.MasterPointId).Quantity,
                    Balances.PointLimit,
                    point.IsSpendableAt(now, player.Region))),
            ],
            PlayerVersion = player.Version,
        };
    }
}
