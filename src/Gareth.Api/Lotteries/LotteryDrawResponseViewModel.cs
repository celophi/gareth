using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Lotteries;
using Gareth.Domain.Players;

namespace Gareth.Api.Lotteries;

public sealed record LotteryDrawResponseViewModel
{
    public int Code { get; init; }

    public required LotteryStructViewModel Lottery { get; init; }

    public required IReadOnlyList<LotteryResultStructViewModel> LotteryResults { get; init; }

    public required RewardStructViewModel Reward { get; init; }

    public IReadOnlyList<MissionStructViewModel> Missions { get; init; } = [];

    public long MasterOgcLotteryBonusId { get; init; }

    public IReadOnlyList<GemStructViewModel> Gems { get; init; } = [];

    public IReadOnlyList<ItemStructViewModel> Items { get; init; } = [];
}
