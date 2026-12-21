using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class WalletMapping
{
    public static PlayerDataModel WithWallet(this PlayerDataModel data, Player player) => data with
    {
        Gems = player.Gems,
        Items = BalanceMapping.ToData(player.Items),
        Points = BalanceMapping.ToData(player.Points),
    };

    public static Wallet WalletOf(PlayerDataModel data) =>
        new(data.Gems, data.Items.Select(BalanceMapping.BalanceOf), data.Points.Select(BalanceMapping.BalanceOf));
}
