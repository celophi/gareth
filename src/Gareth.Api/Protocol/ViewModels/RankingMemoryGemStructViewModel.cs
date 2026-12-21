using Gareth.Domain.Rankings;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record RankingMemoryGemStructViewModel(long MasterMemoryGemId, int Rarity, int Level)
{
    public static RankingMemoryGemStructViewModel From(RankingUnit unit) => new(unit.MasterId, unit.Rarity, unit.Level);
}
