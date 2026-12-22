using Gareth.Domain.Friends;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class HelperLogMapping
{
    public static PlayerDataModel WithHelperLog(this PlayerDataModel data, Player player) => data with
    {
        HelperUses = [.. player.HelperUses.Select(use => new HelperUseDataModel
        {
            Friend = use.Friend.Value,
            Count = use.Count,
            LastUsedAt = use.LastUsedAt.ToUnixTimeSeconds(),
        })],
    };

    public static HelperLog HelperLogOf(PlayerDataModel data) => new(data.HelperUses.Select(use =>
        new HelperUse(AccountNumber.From(use.Friend), use.Count, UnixTime.From(use.LastUsedAt))));
}
