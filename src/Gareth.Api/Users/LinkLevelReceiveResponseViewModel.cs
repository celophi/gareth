using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Characters;

namespace Gareth.Api.Users;

public sealed record LinkLevelReceiveResponseViewModel(int Code, LinkLevelStructViewModel? LinkLevel, RewardStructViewModel Reward)
{
    public static LinkLevelReceiveResponseViewModel From(LinkLevelReceipt receipt) => new(
        0,
        receipt.LinkLevels is [var level, ..] ? LinkLevelStructViewModel.From(level) : null,
        RewardStructViewModel.Empty.WithRewards(receipt.Granted));
}
