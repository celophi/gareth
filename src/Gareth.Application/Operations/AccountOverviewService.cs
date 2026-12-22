using Gareth.Domain.Identity;
using Gareth.Domain.Players;

namespace Gareth.Application.Operations;

internal class AccountOverviewService(
    IDeviceAccountRepository deviceAccountRepository,
    IPlayerRepository playerRepository) : IAccountOverviewService
{
    public async Task<IReadOnlyList<AccountOverview>> ListAsync()
    {
        var players = (await playerRepository.ListNamesAsync()).ToDictionary(player => player.Number);

        return [.. (await deviceAccountRepository.ListAsync())
            .Select(account => new AccountOverview(account, players.GetValueOrDefault(account.Number)))];
    }

    public Task<int> CountAsync() => deviceAccountRepository.CountAsync();
}
