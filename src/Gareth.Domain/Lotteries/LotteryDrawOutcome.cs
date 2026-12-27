using Gareth.Domain.Characters;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Missions;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Lotteries;

public sealed record LotteryDrawOutcome(
    LotteryRecord Lottery,
    IReadOnlyList<LotteryDrawItem> Results,
    IReadOnlyList<CharacterRecord> GrantedCharacters,
    bool IsRecorded,
    IReadOnlyList<Balance> Items,
    int? Gems,
    IReadOnlyList<GiftRecord> Gifts) : IReportsMissions<LotteryDrawOutcome>
{
    public IReadOnlyList<MemoryGemRecord> MemoryGems { get; init; } = [];

    public OwnedWeapons OwnedWeapons { get; init; } = OwnedWeapons.None;

    public required GameRegion Region { get; init; }

    public required DateTimeOffset DrawnAt { get; init; }

    public IReadOnlyList<MissionProgress> Missions { get; init; } = [];

    public LotteryDrawOutcome WithMissions(IReadOnlyList<MissionProgress> missions) => this with { Missions = missions };
}
