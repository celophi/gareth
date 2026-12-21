using Gareth.Domain.Rankings;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record RankingScorePartySlotStructViewModel(
    RankingUnitStructViewModel MainCharacter,
    RankingMemoryGemStructViewModel MainMemoryGem,
    RankingUnitStructViewModel SubCharacter,
    RankingMemoryGemStructViewModel SubMemoryGem)
{
    public static RankingScorePartySlotStructViewModel From(RankingSlot slot) => new(
        RankingUnitStructViewModel.From(slot.MainCharacter),
        RankingMemoryGemStructViewModel.From(slot.MainMemoryGem),
        RankingUnitStructViewModel.From(slot.SubCharacter),
        RankingMemoryGemStructViewModel.From(slot.SubMemoryGem));
}
