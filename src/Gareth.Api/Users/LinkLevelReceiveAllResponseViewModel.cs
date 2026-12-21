using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Characters;

namespace Gareth.Api.Users;

public sealed record LinkLevelReceiveAllResponseViewModel(int Code, IReadOnlyList<LinkLevelStructViewModel> LinkLevels, RewardStructViewModel Reward)
{
    public static LinkLevelReceiveAllResponseViewModel From(LinkLevelReceipt receipt) => new(
        0,
        [.. receipt.LinkLevels.Select(LinkLevelStructViewModel.From)],
        RewardStructViewModel.Empty.WithRewards(receipt.Granted));
}
