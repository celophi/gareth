using Gareth.Domain.Rankings;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record RankingScorePartyStructViewModel(IReadOnlyList<RankingScorePartySlotStructViewModel> Slots)
{
    public static RankingScorePartyStructViewModel From(IReadOnlyList<RankingSlot> slots) =>
        new([.. slots.Select(RankingScorePartySlotStructViewModel.From)]);
}
