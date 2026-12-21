using Gareth.Domain.Rankings;

namespace Gareth.Api.Quests;

public sealed record RankingScorePartyStructViewModel(IReadOnlyList<RankingScorePartySlotStructViewModel> Slots)
{
    public static RankingScorePartyStructViewModel From(IReadOnlyList<RankingSlot> slots) =>
        new([.. slots.Select(RankingScorePartySlotStructViewModel.From)]);
}
