using Gareth.Domain.Rankings;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record RankingUnitStructViewModel(long MasterCharacterId, int Rarity, int Level)
{
    public static RankingUnitStructViewModel From(RankingUnit unit) => new(unit.MasterId, unit.Rarity, unit.Level);
}
